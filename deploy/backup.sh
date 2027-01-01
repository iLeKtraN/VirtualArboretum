#!/bin/bash
# Backs up the database and proves each backup by restoring it under another name (ADR 0026, H2).
#
#   nightly          back up once a day after BACKUP_HOUR, also when that hour was missed (what the container does)
#   now              back up now
#   restore <file>   put a backup from the backups folder in place of the database, after backing up what is there
#   is-recent        succeed if the last good backup is less than 26 hours old (the container's health check)
set -euo pipefail

database=VirtualArboretum
check=VirtualArboretum_restore_check
data=/var/opt/mssql/data

# -r1: errors go where they are seen even when the answer isn't wanted.
sql() { /opt/mssql-tools18/bin/sqlcmd -C -S database -U sa -b -r1 -x -h -1 -W -s '|' -Q "SET NOCOUNT ON; $1"; }
say() { echo "$(date '+%Y-%m-%d %H:%M:%S') $*"; }

# restore_as <file> <name>: restores into its own files, whatever the backup's were called.
restore_as() {
    local file=$1 name=$2 moves='' logical type extension rest
    while IFS='|' read -r logical _ type rest; do
        case $type in
            D) extension=mdf ;;
            L) extension=ldf ;;
            *) say "The backup has a kind of file this script doesn't know: $type"; return 1 ;;
        esac
        [[ $moves != *".$extension'"* ]] || { say 'The backup has more files than this script knows.'; return 1; }
        moves+=", MOVE N'${logical//\'/\'\'}' TO N'$data/$name.$extension'"
    done < <(sql "RESTORE FILELISTONLY FROM DISK = N'/backups/$file'")
    [[ -n $moves ]] || { say "$file can't be read as a backup."; return 1; }
    sql "RESTORE DATABASE [$name] FROM DISK = N'/backups/$file' WITH CHECKSUM, REPLACE$moves" >/dev/null
}

drop_check() { sql "IF DB_ID(N'$check') IS NOT NULL DROP DATABASE [$check]"; }

# back_up <file name without extension>
back_up() {
    local file=$1.bak plants
    chown mssql /backups # SQL Server writes the file itself
    rm -f /backups/*.unproved
    sql "BACKUP DATABASE [$database] TO DISK = N'/backups/$file.unproved' WITH INIT, CHECKSUM" >/dev/null

    # A backup only gets its name once it has been restored and read.
    drop_check
    restore_as "$file.unproved" "$check"
    sql "DBCC CHECKDB ([$check]) WITH NO_INFOMSGS"
    plants=$(sql "SELECT COUNT(*) FROM [$check].dbo.plant")
    drop_check
    mv "/backups/$file.unproved" "/backups/$file"

    cp "/backups/$file" "/copy/$file.part"
    mv "/copy/$file.part" "/copy/$file"
    # Without the numbers of removed gardens, a restore on another computer would bring those back.
    if [[ -f /backups/removed/removed-gardens.txt ]]; then
        mkdir -p /copy/removed
        cp /backups/removed/removed-gardens.txt /copy/removed/removed-gardens.txt
    fi
    touch /backups/last-good
    say "Backed up to $file and restored it as a check: $plants plant(s)."
}

remove_old() {
    find /backups /copy -maxdepth 1 -name "$database-*.bak" -mtime "+$BACKUP_DAYS" -print -delete
}

case ${1:-} in
    nightly)
        mkdir -p /backups/removed
        chmod a+rwx /backups/removed # the API writes there, and isn't root
        while true; do
            due=$(date -d "today $BACKUP_HOUR:00" +%s)
            (( due <= $(date +%s) )) || due=$(date -d "yesterday $BACKUP_HOUR:00" +%s)
            if (( $(stat -c %Y /backups/last-good 2>/dev/null || echo 0) < due )); then
                # In its own shell, so that a failure is tried again and doesn't end the container.
                if bash "$0" now; then remove_old; else say 'The backup failed. Trying again in 10 minutes.'; fi
            fi
            sleep 600
        done
        ;;
    now)
        back_up "$database-$(date +%Y%m%d-%H%M%S)"
        ;;
    restore)
        file=$(basename "${2:?Name a file in the backups folder}")
        [[ -f /backups/$file ]] || { say "There is no $file in the backups folder."; exit 1; }
        # Try it under another name first: a broken backup must not cost the database that is there.
        drop_check
        restore_as "$file" "$check"
        sql "DBCC CHECKDB ([$check]) WITH NO_INFOMSGS"
        drop_check
        if [[ $(sql "SELECT COALESCE(DB_ID(N'$database'), 0)") != 0 ]]; then
            back_up "$database-$(date +%Y%m%d-%H%M%S)-before-restore"
            sql "ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE"
        fi
        restore_as "$file" "$database"
        sql "ALTER DATABASE [$database] SET MULTI_USER"
        say "Restored $file. Now run: docker compose up -d"
        ;;
    is-recent)
        [[ -n $(find /backups/last-good -mmin -1560 2>/dev/null) ]]
        ;;
    *)
        sed -n '2,8p' "$0"
        exit 1
        ;;
esac
