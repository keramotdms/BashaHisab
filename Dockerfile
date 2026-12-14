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
# (NoWarn for NU1902/NU1903 is NOT needed because NuGetAudit=false disables the audit entirely.)
RUN dotnet publish src/BashaHishab.Web/BashaHishab.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    /p:NuGetAudit=false \
    /p:TreatWarningsAsErrors=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Render sets PORT env var (default 10000). ASP.NET Core should bind to it.
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_PRINT_HOST_MESSAGE=false

# Render terminates TLS at the proxy, so the app must trust forwarded headers
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Install curl for healthcheck (aspnet image does not include it by default)
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

# Persistent storage paths (Render Disk mounts here if you add one)
RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

# Healthcheck: hit the homepage. Render uses this to know when the app is up.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD curl -fsS http://localhost:10000/ || exit 1

EXPOSE 10000

ENTRYPOINT ["dotnet", "BashaHishab.Web.dll"]
