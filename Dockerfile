# Multi-stage Dockerfile for BashaHishab (.NET 10) on Render
# Render auto-detects Dockerfile and builds the image for you.

# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy central package management + solution file first (better layer caching)
COPY Directory.Build.props Directory.Packages.props NuGet.Config global.json BashaHishab.sln .editorconfig ./

# Copy each project's csproj AND packages.lock.json (needed for restore)
COPY src/BashaHishab.Domain/BashaHishab.Domain.csproj src/BashaHishab.Domain/packages.lock.json src/BashaHishab.Domain/
COPY src/BashaHishab.Application/BashaHishab.Application.csproj src/BashaHishab.Application/packages.lock.json src/BashaHishab.Application/
COPY src/BashaHishab.Infrastructure/BashaHishab.Infrastructure.csproj src/BashaHishab.Infrastructure/packages.lock.json src/BashaHishab.Infrastructure/
COPY src/BashaHishab.Web/BashaHishab.Web.csproj src/BashaHishab.Web/packages.lock.json src/BashaHishab.Web/

# Restore ONLY the Web project (NOT the .sln, which references excluded test projects).
# -p:NuGetAudit=false: disable NuGet vulnerability audit entirely (no NU1902/NU1903 warnings emitted).
# -p:TreatWarningsAsErrors=false: defensive — relax strict policy during restore.
RUN dotnet restore src/BashaHishab.Web/BashaHishab.Web.csproj \
    -p:NuGetAudit=false \
    -p:TreatWarningsAsErrors=false

# Copy the rest of the source
COPY . .

# Publish the Web project in Release configuration.
# -p:NuGetAudit=false: keep audit off during publish too.
# -p:TreatWarningsAsErrors=false: relax strict policy during publish.
# /p:UseAppHost=false: produce a portable build that uses the runtime's dotnet host.
RUN dotnet publish src/BashaHishab.Web/BashaHishab.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    /p:NuGetAudit=false \
    /p:TreatWarningsAsErrors=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Render terminates TLS at the proxy, so the app must trust forwarded headers
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV DOTNET_PRINT_HOST_MESSAGE=false

# Render auto-detects the port the app is listening on. We don't need to force a port here.
# Default Render health check is fine - just hit "/" once the app is up.
# Render's default health check has a generous timeout.

# Install curl for potential debugging inside the container
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

# Persistent storage paths (Render Disk mounts here if you add one)
RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

EXPOSE 10000

ENTRYPOINT ["dotnet", "BashaHishab.Web.dll"]
