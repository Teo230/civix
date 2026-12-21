FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props LICENSE THIRD-PARTY-NOTICES.md ./
COPY src/Civix.Domain/Civix.Domain.csproj src/Civix.Domain/
COPY src/Civix.Application/Civix.Application.csproj src/Civix.Application/
COPY src/Civix.Infrastructure/Civix.Infrastructure.csproj src/Civix.Infrastructure/
COPY src/Migrators/Civix.Migrators.PostgreSQL/Civix.Migrators.PostgreSQL.csproj src/Migrators/Civix.Migrators.PostgreSQL/
COPY src/Civix.Web/Civix.Web.csproj src/Civix.Web/
COPY src/Civix.UI/Civix.UI.csproj src/Civix.UI/
RUN dotnet restore src/Civix.Web/Civix.Web.csproj
COPY src/ src/
RUN dotnet publish src/Civix.Web/Civix.Web.csproj -c Release --no-restore -o /out -p:UseAppHost=false
RUN test -s /out/wwwroot/_framework/blazor.web.js
RUN mkdir -p /volumes/home/app/.aspnet/DataProtection-Keys /volumes/data/files

FROM mcr.microsoft.com/dotnet/aspnet:10.0
LABEL org.opencontainers.image.licenses="AGPL-3.0-only" \
      org.opencontainers.image.source="https://github.com/Teo230/civix"
WORKDIR /app
COPY --from=build /out/ ./
COPY --from=build --chown=app:app /volumes/data/ /data/
COPY --from=build --chown=app:app /volumes/home/app/.aspnet/ /home/app/.aspnet/
ENV ASPNETCORE_HTTP_PORTS=8080
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Civix.Web.dll"]
