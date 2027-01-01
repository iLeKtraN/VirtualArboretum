#!/bin/bash
# Gives the API a login that can read and write data, remove a guest who left, and nothing else (ADR 0026, H6). Safe to run again: it also takes over
# a changed password, and joins the login to its user again after a restore.
set -euo pipefail

password=${API_PASSWORD//\'/\'\'}
/opt/mssql-tools18/bin/sqlcmd -C -S database -U sa -d VirtualArboretum -b -x <<SQL
SET NOCOUNT ON;
IF SUSER_ID(N'arboretum_api') IS NULL
    CREATE LOGIN arboretum_api WITH PASSWORD = N'$password', DEFAULT_DATABASE = VirtualArboretum;
ELSE
    ALTER LOGIN arboretum_api WITH PASSWORD = N'$password';

IF DATABASE_PRINCIPAL_ID(N'arboretum_api') IS NULL
    CREATE USER arboretum_api FOR LOGIN arboretum_api;
ELSE
    ALTER USER arboretum_api WITH LOGIN = arboretum_api;

ALTER ROLE db_datareader ADD MEMBER arboretum_api;
ALTER ROLE db_datawriter ADD MEMBER arboretum_api;
GRANT EXECUTE ON dbo.remove_gardener TO arboretum_api;
GO
SQL
echo "The API's login is ready."
