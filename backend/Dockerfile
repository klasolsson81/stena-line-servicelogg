# The API image. docker compose builds it, and Render (#47) runs it.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src

# Restore before the code is copied, so that the layer with the packages is reused until a project or lock file changes.
COPY Directory.Build.props ./
COPY src/Servicelogg.Api/Servicelogg.Api.csproj src/Servicelogg.Api/packages.lock.json src/Servicelogg.Api/
RUN dotnet restore src/Servicelogg.Api --locked-mode

COPY src/Servicelogg.Api/ src/Servicelogg.Api/
RUN dotnet publish src/Servicelogg.Api --no-restore -c Release -o /app

# NuGetAudit does not check the runtime in the image, so it is pinned to a patch without known vulnerabilities.
# This Ubuntu image has tzdata and ICU, which Europe/Stockholm needs. The chiseled-extra image has them too, but no
# shell and no apt, so a fixed OS package cannot be installed there, and the Alpine and plain chiseled images lack them.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .

# The image is rebuilt from the base image's last release, so libc6 is raised to the fixed version of the OS package
# (CVE-2026-136270, high). Remove this when the base image has it. It has to run as root, so before USER.
RUN apt-get update \
    && apt-get install -y --no-install-recommends --only-upgrade libc6 \
    && rm -rf /var/lib/apt/lists/*

# The base image sets ASPNETCORE_HTTP_PORTS=8080 and the non-root user APP_UID.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Servicelogg.Api.dll"]
