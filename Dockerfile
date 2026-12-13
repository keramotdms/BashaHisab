# Multi-stage Dockerfile for BashaHishab (.NET 10) on Render
# Render auto-detects Dockerfile and builds the image for you.

# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy central package management + restore files first (better layer caching)
COPY Directory.Build.props Directory.Packages.props NuGet.Config global.json ./
COPY src/BashaHishab.Domain/BashaHishab.Domain.csproj src/BashaHishab.Domain/
COPY src/BashaHishab.Application/BashaHishab.Application.csproj src/BashaHishab.Application/
COPY src/BashaHishab.Infrastructure/BashaHishab.Infrastructure.csproj src/BashaHishab.Infrastructure/
COPY src/BashaHishab.Web/BashaHishab.Web.csproj src/BashaHishab.Web/

# Restore (use --locked-mode because RestorePackagesWithLockFile=true in Directory.Build.props)
RUN dotnet restore BashaHishab.sln --locked-mode

# Copy the rest of the source
COPY . .

# Publish the Web project in Release configuration
RUN dotnet publish src/BashaHishab.Web/BashaHishab.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Render sets PORT env var (default 10000). ASP.NET Core should bind to it.
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_PRINT_HOST_MESSAGE=false

# Render terminates TLS at the proxy, so the app must trust forwarded headers
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Persistent storage paths (Render Disk mounts here if you add one)
# Without a Disk, these are ephemeral and uploads get lost on redeploy.
RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

# Healthcheck: hit the homepage. Render uses this to know when the app is up.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD curl -fsS http://localhost:10000/ || exit 1

EXPOSE 10000

ENTRYPOINT ["dotnet", "BashaHishab.Web.dll"]
