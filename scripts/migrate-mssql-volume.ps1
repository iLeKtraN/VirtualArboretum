#Requires -Version 7.4
<#
.SYNOPSIS
    Moves the local SQL Server container onto a named Docker volume, keeping all data.

.DESCRIPTION
    Docker cannot add a volume to an existing container, so this script recreates it:

      1. Backs up every user database (BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM)
         and copies the .bak files to the host.
      2. Stops the container and copies /var/opt/mssql to the host as a second backup.
      3. Creates the named volume and loads /var/opt/mssql into it, keeping file
         ownership (streamed as a tar archive).
      4. Renames the old container to <name>-old and runs a new one from the same
         image ID, hostname, port and settings, adding the volume and
         --restart unless-stopped.
      5. Waits for SQL Server, checks that every database is ONLINE, and leaves the
         old container stopped (not deleted) so you can roll back.

    The SA password is read from the old container's MSSQL_SA_PASSWORD setting at run
    time and handed to docker through the environment, never on a command line or in a file.

    Use -WhatIf to see every step without changing anything. The script stops at the
    first error and prints how to roll back.

.EXAMPLE
    ./scripts/migrate-mssql-volume.ps1 -WhatIf

.EXAMPLE
    ./scripts/migrate-mssql-volume.ps1

.NOTES
    Rollback (if anything fails after the rename):
        docker rm -f SQLServer2025
        docker rename SQLServer2025-old SQLServer2025
        docker start SQLServer2025
    After you are happy with the new container:
        docker rm SQLServer2025-old
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [string] $ContainerName = 'SQLServer2025',
    [string] $VolumeName = 'mssql2025-data',
    [string] $BackupRoot = (Join-Path $HOME 'mssql-migration'),
    [int] $HostPort = 1433,
    [int] $StartupTimeoutSeconds = 120
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true   # a failing docker/sqlcmd call stops the script

$oldName = "$ContainerName-old"
$dataDir = '/var/opt/mssql'
$bakDirInContainer = "$dataDir/backup"
$sqlcmd = '/opt/mssql-tools18/bin/sqlcmd'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupDir = Join-Path $BackupRoot $stamp
$renamed = $false
$stopped = $false

function Write-Step([string] $text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

# Runs a query through sqlcmd inside a container. The password is expanded by the
# container's own shell from its environment, so it never appears here.
function Invoke-ContainerSql([string] $container, [string] $query) {
    $script = "$sqlcmd -S localhost -U sa -P `"`$MSSQL_SA_PASSWORD`" -C -b -h -1 -W -Q `"SET NOCOUNT ON; $query`""
    docker exec $container sh -c $script
}

function Show-Rollback {
    Write-Host "`nTo roll back:" -ForegroundColor Yellow
    Write-Host "  docker rm -f $ContainerName"
    Write-Host "  docker rename $oldName $ContainerName"
    Write-Host "  docker start $ContainerName"
}

try {
    # ---- Preflight (read-only) -----------------------------------------------
    Write-Step 'Checking the current container'
    $info = docker inspect $ContainerName | ConvertFrom-Json
    if (-not $info) { throw "Container '$ContainerName' not found." }
    $info = $info[0]

    if ($info.Mounts | Where-Object Destination -eq $dataDir) {
        throw "$ContainerName already has a mount at $dataDir. Nothing to do."
    }
    if (docker ps -a --filter "name=^$oldName$" --format '{{.Names}}') {
        throw "A container named '$oldName' already exists. Remove or rename it first."
    }
    if (docker volume ls --filter "name=^$VolumeName$" --format '{{.Name}}') {
        throw "Volume '$VolumeName' already exists. Remove it or pick another -VolumeName."
    }
    if (-not $info.State.Running) {
        throw "$ContainerName is not running. Start it first (docker start $ContainerName) so the databases can be backed up."
    }

    $imageId = $info.Image                    # exact image, not a fresh :latest pull
    $imageTag = $info.Config.Image
    $hostname = $info.Config.Hostname         # keeps @@SERVERNAME the same
    $envMap = @{}
    foreach ($e in $info.Config.Env) { $k, $v = $e -split '=', 2; $envMap[$k] = $v }
    if (-not $envMap['MSSQL_SA_PASSWORD']) { throw 'MSSQL_SA_PASSWORD is not set on the container.' }
    $passEnv = 'ACCEPT_EULA', 'MSSQL_PID', 'MSSQL_RPC_PORT', 'MSSQL_COLLATION', 'MSSQL_AGENT_ENABLED', 'TZ' |
        Where-Object { $envMap.ContainsKey($_) }

    $databases = @(Invoke-ContainerSql $ContainerName 'SELECT name FROM sys.databases WHERE database_id > 4 ORDER BY name' |
        Where-Object { $_ })

    Write-Host "  Image:     $imageTag ($($imageId.Substring(7, 12)))"
    Write-Host "  Hostname:  $hostname"
    Write-Host "  Databases: $($databases -join ', ')"
    Write-Host "  Backups:   $backupDir"
    Write-Host "  Volume:    $VolumeName"

    # ---- 1. Back up the user databases ---------------------------------------
    Write-Step '1. Backing up user databases'
    if ($PSCmdlet.ShouldProcess("$($databases.Count) databases", 'BACKUP DATABASE and copy .bak files to the host')) {
        New-Item -ItemType Directory -Force (Join-Path $backupDir 'bak') | Out-Null
        docker exec $ContainerName mkdir -p $bakDirInContainer
        foreach ($db in $databases) {
            $quoted = $db.Replace(']', ']]')
            $file = "$bakDirInContainer/$($db)_$stamp.bak"
            Write-Host "  $db"
            Invoke-ContainerSql $ContainerName "BACKUP DATABASE [$quoted] TO DISK = N'$file' WITH COPY_ONLY, CHECKSUM, INIT" | Out-Null
            Invoke-ContainerSql $ContainerName "RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM" | Out-Null
            docker cp "${ContainerName}:$file" (Join-Path $backupDir 'bak') | Out-Null
        }
    }

    # ---- 2. Stop and copy the data folder ------------------------------------
    Write-Step "2. Stopping $ContainerName and copying $dataDir to the host"
    if ($PSCmdlet.ShouldProcess($ContainerName, "Stop and copy $dataDir to $backupDir\mssql")) {
        docker stop -t 60 $ContainerName | Out-Null   # give SQL Server time to shut down cleanly
        $stopped = $true
        docker cp "${ContainerName}:$dataDir" (Join-Path $backupDir 'mssql') | Out-Null
    }

    # ---- 3. Create the volume and load the data ------------------------------
    Write-Step "3. Creating volume $VolumeName and loading the data"
    if ($PSCmdlet.ShouldProcess($VolumeName, "Create volume and copy $dataDir into it")) {
        docker volume create $VolumeName | Out-Null
        # docker cp to stdout is a tar archive that keeps owners and modes; PowerShell 7.4+
        # pipes the bytes unchanged between native commands. The helper runs the same image as root.
        docker cp "${ContainerName}:$dataDir" - |
            docker run -i --rm -u 0 --entrypoint tar -v "${VolumeName}:/dst" $imageId -x -C /dst --strip-components=1
        Write-Host '  Volume contents:'
        docker run --rm -u 0 --entrypoint ls -v "${VolumeName}:/dst" $imageId -la /dst
    }

    # ---- 4. Recreate the container -------------------------------------------
    Write-Step "4. Recreating $ContainerName on the volume"
    if ($PSCmdlet.ShouldProcess($ContainerName, "Rename to $oldName and run a new container with -v ${VolumeName}:$dataDir --restart unless-stopped")) {
        docker rename $ContainerName $oldName
        $renamed = $true

        $runArgs = @('run', '-d', '--name', $ContainerName, '--hostname', $hostname,
            '-p', "${HostPort}:1433", '-v', "${VolumeName}:$dataDir", '--restart', 'unless-stopped')
        foreach ($k in $passEnv) { $runArgs += '-e', "$k=$($envMap[$k])" }
        # "-e NAME" with no value makes docker take the value from this process's environment.
        $runArgs += '-e', 'MSSQL_SA_PASSWORD', $imageId

        $env:MSSQL_SA_PASSWORD = $envMap['MSSQL_SA_PASSWORD']
        try { docker @runArgs | Out-Null }
        finally { Remove-Item Env:MSSQL_SA_PASSWORD -ErrorAction SilentlyContinue }
    }

    # ---- 5. Verify -------------------------------------------------------------
    Write-Step '5. Verifying the new container'
    if ($PSCmdlet.ShouldProcess($ContainerName, 'Wait for SQL Server and check every database is ONLINE')) {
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
                Start-Sleep -Seconds 3
            }
        }

        Invoke-ContainerSql $ContainerName 'SELECT @@VERSION' | Select-Object -First 1 | ForEach-Object { Write-Host "  $_" }
        $states = Invoke-ContainerSql $ContainerName 'SELECT name + ''|'' + state_desc COLLATE DATABASE_DEFAULT FROM sys.databases WHERE database_id > 4 ORDER BY name' |
            Where-Object { $_ }
        $online = @{}
        foreach ($s in $states) { $n, $st = $s -split '\|', 2; $online[$n] = $st; Write-Host "  $n : $st" }
        $problems = $databases | Where-Object { $online[$_] -ne 'ONLINE' }
        if ($problems) { throw "Not ONLINE after the move: $($problems -join ', ')" }

        $mount = (docker inspect $ContainerName | ConvertFrom-Json)[0].Mounts | Where-Object Destination -eq $dataDir
        if (-not $mount -or $mount.Name -ne $VolumeName) { throw "New container is not using volume $VolumeName." }

        Write-Host "`nDone. $ContainerName now stores its data in volume '$VolumeName' and restarts automatically." -ForegroundColor Green
        Write-Host "The old container is kept, stopped, as '$oldName'. Backups are in $backupDir."
        Write-Host "When you are sure everything works:  docker rm $oldName"
    }
}
catch {
    Write-Host "`nFAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($renamed) { Show-Rollback }
    elseif ($stopped) {
        Write-Host "The original container was not renamed. Start it again with: docker start $ContainerName" -ForegroundColor Yellow
    }
    exit 1
}
