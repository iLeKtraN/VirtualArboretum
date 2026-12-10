#Requires -Version 7.4
<#
.SYNOPSIS
    Upgrades the local SQL Server container to a newer image, keeping its data volume.

.DESCRIPTION
    Run this only after migrate-mssql-volume.ps1, once the container keeps its data in
    the named volume. The script:

      1. Checks the container uses the data volume and that the target image is different.
      2. Backs up every user database (COPY_ONLY, CHECKSUM, verified) and copies the
         .bak files to the host.
      3. Pulls the target image.
      4. Stops the container and snapshots the whole data volume into a second volume
         (<volume>-pre-<timestamp>). This is the rollback point: the database upgrade is
         one-way, so the old image cannot open the upgraded files.
      5. Renames the old container to <name>-old, turns off its restart policy, and runs a
         new container from the target image on the same volume, port, hostname,
         settings and restart policy.
      6. Waits for SQL Server, checks the version changed and every database is ONLINE.

    The SA password is read from the current container's MSSQL_SA_PASSWORD setting at
    run time and handed to docker through the environment, never on a command line or in a file.

    Pin a specific CU tag (for example 2025-CU11-GDR1-ubuntu-24.04) rather than
    2025-latest, so the version only changes when you run this script.

.PARAMETER Tag
    Image tag to upgrade to, from mcr.microsoft.com/mssql/server. See -ListTags.

.PARAMETER ListTags
    Lists the published SQL Server 2025 Ubuntu 24.04 tags and exits.

.EXAMPLE
    ./scripts/upgrade-mssql-image.ps1 -ListTags

.EXAMPLE
    ./scripts/upgrade-mssql-image.ps1 -Tag 2025-CU11-GDR1-ubuntu-24.04 -WhatIf

.NOTES
    Do NOT start <name>-old after the upgrade: it points at the upgraded volume, which
    its older engine cannot open. To roll back, run the old image on the snapshot volume
    (the script prints the exact commands), or restore the .bak files on the old image.
#>
[CmdletBinding(SupportsShouldProcess, DefaultParameterSetName = 'Upgrade')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Upgrade')]
    [string] $Tag,

    [Parameter(Mandatory, ParameterSetName = 'List')]
    [switch] $ListTags,

    [Parameter(ParameterSetName = 'Upgrade')] [string] $ContainerName = 'SQLServer2025',
    [Parameter(ParameterSetName = 'Upgrade')] [string] $VolumeName = 'mssql2025-data',
    [Parameter(ParameterSetName = 'Upgrade')] [string] $Repository = 'mcr.microsoft.com/mssql/server',
    [Parameter(ParameterSetName = 'Upgrade')] [string] $BackupRoot = (Join-Path $HOME 'mssql-upgrade'),
    [Parameter(ParameterSetName = 'Upgrade')] [int] $StartupTimeoutSeconds = 300
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true   # a failing docker/sqlcmd call stops the script

if ($ListTags) {
    $tags = (Invoke-RestMethod 'https://mcr.microsoft.com/v2/mssql/server/tags/list').tags |
        Where-Object { $_ -match '^2025-CU\d+.*ubuntu-24\.04$' } |
        Sort-Object { [int]($_ -replace '^2025-CU(\d+).*', '$1') }, { $_ }
    $tags
    return
}

$oldName = "$ContainerName-old"
$dataDir = '/var/opt/mssql'
$bakDirInContainer = "$dataDir/backup"
$sqlcmd = '/opt/mssql-tools18/bin/sqlcmd'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupDir = Join-Path $BackupRoot $stamp
$snapshotVolume = "$VolumeName-pre-$stamp"
$targetImage = "${Repository}:$Tag"
$stopped = $false
$snapshotted = $false
$renamed = $false

function Write-Step([string] $text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

# Runs a query through sqlcmd inside a container. The password is expanded by the
# container's own shell from its environment, so it never appears here.
function Invoke-ContainerSql([string] $container, [string] $query) {
    $script = "$sqlcmd -S localhost -U sa -P `"`$MSSQL_SA_PASSWORD`" -C -b -h -1 -W -Q `"SET NOCOUNT ON; $query`""
    docker exec $container sh -c $script
}

function Show-Rollback {
    Write-Host "`nTo roll back to the old image (the upgraded volume cannot be opened by it):" -ForegroundColor Yellow
    Write-Host "  docker rm -f $ContainerName"
    Write-Host "  docker rename $oldName $ContainerName-upgrade-failed   # old container, points at the upgraded volume; do not start it"
    Write-Host "  docker run -d --name $ContainerName --hostname $hostname -p ${hostPort}:1433 ``"
    Write-Host "    -v ${snapshotVolume}:$dataDir --restart $restartPolicy ``"
    Write-Host "    $(($passEnv | ForEach-Object { "-e $_=$($envMap[$_])" }) -join ' ') -e MSSQL_SA_PASSWORD $oldImageId"
    Write-Host "  (set `$env:MSSQL_SA_PASSWORD first; the value is in: docker inspect $oldName)"
    Write-Host "The .bak files in $backupDir can also be restored on the old image."
}

try {
    # ---- Preflight (read-only) -----------------------------------------------
    Write-Step 'Checking the current container'
    if ($Tag -match 'latest') {
        Write-Warning "'$Tag' is a moving tag. Pin a CU tag (see -ListTags) so upgrades only happen when you choose."
    }

    $info = (docker inspect $ContainerName | ConvertFrom-Json)[0]
    $mount = $info.Mounts | Where-Object Destination -eq $dataDir
    if (-not $mount -or $mount.Type -ne 'volume' -or $mount.Name -ne $VolumeName) {
        throw "$ContainerName does not keep $dataDir in volume '$VolumeName'. Run migrate-mssql-volume.ps1 first."
    }
    if (-not $info.State.Running) {
        throw "$ContainerName is not running. Start it first (docker start $ContainerName) so the databases can be backed up."
    }
    if (docker ps -a --filter "name=^$oldName$" --format '{{.Names}}') {
        throw "A container named '$oldName' already exists (from the volume move?). Remove it first: docker rm $oldName"
    }

    $oldImageId = $info.Image
    $hostname = $info.Config.Hostname
    $restartPolicy = $info.HostConfig.RestartPolicy.Name
    if (-not $restartPolicy -or $restartPolicy -eq 'no') { $restartPolicy = 'unless-stopped' }
    $binding = $info.HostConfig.PortBindings.'1433/tcp'
    $hostPort = if ($binding) { $binding[0].HostPort } else { '1433' }
    $envMap = @{}
    foreach ($e in $info.Config.Env) { $k, $v = $e -split '=', 2; $envMap[$k] = $v }
    if (-not $envMap['MSSQL_SA_PASSWORD']) { throw 'MSSQL_SA_PASSWORD is not set on the container.' }
    $passEnv = 'ACCEPT_EULA', 'MSSQL_PID', 'MSSQL_RPC_PORT', 'MSSQL_COLLATION', 'MSSQL_AGENT_ENABLED', 'TZ' |
        Where-Object { $envMap.ContainsKey($_) }

    $oldVersion = (Invoke-ContainerSql $ContainerName 'SELECT @@VERSION' | Select-Object -First 1).Trim()
    $databases = @(Invoke-ContainerSql $ContainerName 'SELECT name FROM sys.databases WHERE database_id > 4 ORDER BY name' |
        Where-Object { $_ })

    Write-Host "  Current:   $oldVersion"
    Write-Host "  Image:     $($info.Config.Image) ($($oldImageId.Substring(7, 12)))"
    Write-Host "  Target:    $targetImage"
    Write-Host "  Databases: $($databases -join ', ')"
    Write-Host "  Backups:   $backupDir"
    Write-Host "  Snapshot:  volume $snapshotVolume"

    # ---- 1. Back up the user databases ---------------------------------------
    Write-Step '1. Backing up user databases'
    if ($PSCmdlet.ShouldProcess("$($databases.Count) databases", 'BACKUP DATABASE, verify, and copy .bak files to the host')) {
        New-Item -ItemType Directory -Force $backupDir | Out-Null
        docker exec $ContainerName mkdir -p $bakDirInContainer
        foreach ($db in $databases) {
            $quoted = $db.Replace(']', ']]')
            $file = "$bakDirInContainer/$($db)_$stamp.bak"
            Write-Host "  $db"
            Invoke-ContainerSql $ContainerName "BACKUP DATABASE [$quoted] TO DISK = N'$file' WITH COPY_ONLY, CHECKSUM, INIT" | Out-Null
            Invoke-ContainerSql $ContainerName "RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM" | Out-Null
            docker cp "${ContainerName}:$file" $backupDir | Out-Null
        }
    }

    # ---- 2. Pull the target image --------------------------------------------
    Write-Step "2. Pulling $targetImage"
    if ($PSCmdlet.ShouldProcess($targetImage, 'docker pull')) {
        docker pull $targetImage
        $newImageId = docker image inspect $targetImage --format '{{.Id}}'
        if ($newImageId -eq $oldImageId) { throw "$targetImage is the image the container already runs. Nothing to upgrade." }
    }

    # ---- 3. Stop and snapshot the volume -------------------------------------
    Write-Step "3. Stopping $ContainerName and snapshotting volume $VolumeName"
    if ($PSCmdlet.ShouldProcess($VolumeName, "Stop $ContainerName and copy the volume to $snapshotVolume")) {
        docker stop -t 60 $ContainerName | Out-Null   # give SQL Server time to shut down cleanly
        $stopped = $true
        docker volume create $snapshotVolume | Out-Null
        docker run --rm -u 0 --entrypoint sh -v "${VolumeName}:/src:ro" -v "${snapshotVolume}:/dst" $oldImageId `
            -c 'cp -a /src/. /dst/'
        $snapshotted = $true
    }

    # ---- 4. Recreate the container on the new image ---------------------------
    Write-Step "4. Recreating $ContainerName from $targetImage"
    if ($PSCmdlet.ShouldProcess($ContainerName, "Rename to $oldName and run $targetImage on volume $VolumeName")) {
        docker rename $ContainerName $oldName
        $renamed = $true
        docker update --restart no $oldName | Out-Null   # it must never start against the upgraded volume

        $runArgs = @('run', '-d', '--name', $ContainerName, '--hostname', $hostname,
            '-p', "${hostPort}:1433", '-v', "${VolumeName}:$dataDir", '--restart', $restartPolicy)
        foreach ($k in $passEnv) { $runArgs += '-e', "$k=$($envMap[$k])" }
        # "-e NAME" with no value makes docker take the value from this process's environment.
        $runArgs += '-e', 'MSSQL_SA_PASSWORD', $targetImage

        $env:MSSQL_SA_PASSWORD = $envMap['MSSQL_SA_PASSWORD']
        try { docker @runArgs | Out-Null }
        finally { Remove-Item Env:MSSQL_SA_PASSWORD -ErrorAction SilentlyContinue }
    }

    # ---- 5. Verify -------------------------------------------------------------
    Write-Step '5. Verifying the upgrade (the first start upgrades the databases and can take a few minutes)'
    if ($PSCmdlet.ShouldProcess($ContainerName, 'Wait for SQL Server, check the version changed and every database is ONLINE')) {
        $deadline = (Get-Date).AddSeconds($StartupTimeoutSeconds)
        $ready = $false
        while (-not $ready) {
            try {
                $PSNativeCommandUseErrorActionPreference = $false
                $out = Invoke-ContainerSql $ContainerName 'SELECT 1' 2>$null
                $ready = ($LASTEXITCODE -eq 0) -and ($out -contains '1')
            }
            finally { $PSNativeCommandUseErrorActionPreference = $true }
            if (-not $ready) {
                if ((Get-Date) -gt $deadline) { throw "SQL Server did not answer within $StartupTimeoutSeconds seconds. See: docker logs $ContainerName" }
                Start-Sleep -Seconds 5
            }
        }

        $newVersion = (Invoke-ContainerSql $ContainerName 'SELECT @@VERSION' | Select-Object -First 1).Trim()
        Write-Host "  Before: $oldVersion"
        Write-Host "  After:  $newVersion"
        if ($newVersion -eq $oldVersion) { throw 'The version did not change.' }

        # Databases can still be upgrading just after startup, so give them time to come online.
        $problems = $databases
        while ($problems) {
            $states = Invoke-ContainerSql $ContainerName 'SELECT name + ''|'' + state_desc COLLATE DATABASE_DEFAULT FROM sys.databases WHERE database_id > 4' |
                Where-Object { $_ }
            $online = @{}
            foreach ($s in $states) { $n, $st = $s -split '\|', 2; $online[$n] = $st }
            $problems = @($databases | Where-Object { $online[$_] -ne 'ONLINE' })
            if ($problems) {
                if ((Get-Date) -gt $deadline) {
                    throw "Not ONLINE after the upgrade: $(($problems | ForEach-Object { "$_ ($($online[$_]))" }) -join ', ')"
                }
                Start-Sleep -Seconds 5
            }
        }
        $databases | ForEach-Object { Write-Host "  $_ : ONLINE" }

        Write-Host "`nDone. $ContainerName runs $targetImage on volume '$VolumeName'." -ForegroundColor Green
        Write-Host "Kept for rollback: container '$oldName' (stopped, do not start it), volume '$snapshotVolume', backups in $backupDir."
        Show-Rollback
        Write-Host "`nWhen you are sure everything works:  docker rm $oldName; docker volume rm $snapshotVolume"
    }
}
catch {
    Write-Host "`nFAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($renamed -and $snapshotted) { Show-Rollback }
    elseif ($stopped) {
        Write-Host "The container was not renamed and its volume was not changed. Start it again with: docker start $ContainerName" -ForegroundColor Yellow
    }
    exit 1
}
