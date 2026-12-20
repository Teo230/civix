FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props LICENSE THIRD-PARTY-NOTICES.md ./
COPY src/Civix.Web/Civix.Web.csproj src/Civix.Web/
COPY src/Civix.UI/Civix.UI.csproj src/Civix.UI/
RUN dotnet restore src/Civix.Web/Civix.Web.csproj
COPY src/ src/
RUN dotnet publish src/Civix.Web/Civix.Web.csproj -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
LABEL org.opencontainers.image.licenses="AGPL-3.0-only" \
      org.opencontainers.image.source="https://github.com/Teo230/civix"
WORKDIR /app
COPY --from=build /out/ ./
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /data/files \
    && chown app:app /home/app/.aspnet/DataProtection-Keys /data/files
ENV ASPNETCORE_HTTP_PORTS=8080
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Civix.Web.dll"]
