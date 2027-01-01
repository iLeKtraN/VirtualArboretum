# The API with its page, and the migration runner (ADR 0026). Built from the repository's root:
#   docker compose -f deploy/compose.yaml build

FROM node:24-alpine AS page
WORKDIR /repo/web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
# Written to /repo/src/VirtualArboretum.Api/wwwroot
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY Directory.Build.props nuget.config global.json ./
COPY catalogue/ catalogue/
COPY regions/ regions/
COPY rules/ rules/
COPY shelf/ shelf/
COPY src/ src/
COPY wild/ wild/
COPY --from=page /repo/src/VirtualArboretum.Api/wwwroot/ src/VirtualArboretum.Api/wwwroot/
RUN dotnet publish src/VirtualArboretum.Api -c Release -o /out/api \
 && dotnet publish src/VirtualArboretum.Migrations -c Release -o /out/migrations

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS migrations
WORKDIR /app
COPY --from=build /out/migrations ./
COPY db/migrations/ db/migrations/
COPY catalogue/ catalogue/
COPY founders/ founders/
USER $APP_UID
ENTRYPOINT ["dotnet", "VirtualArboretum.Migrations.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /out/api ./
# New volumes take over these folders' owner.
RUN mkdir -p /data/keys /data/logs && chown -R $APP_UID /data
USER $APP_UID
ENTRYPOINT ["dotnet", "VirtualArboretum.Api.dll"]
