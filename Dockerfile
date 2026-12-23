# BashaHishab Dockerfile for Render
# Render injects a PORT env var at runtime (default 10000) and expects the
# app to bind 0.0.0.0:$PORT. The aspnet base image defaults to port 8080
# (ASPNETCORE_HTTP_PORTS), which is NOT Render's port, so the entrypoint
# below sets ASPNETCORE_URLS from $PORT when the container starts.
# Note: ENV ASPNETCORE_URLS=http://+:${PORT} would NOT work, because Docker
# expands ${...} at image build time, before Render injects PORT.

# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props NuGet.Config global.json BashaHishab.sln .editorconfig ./

COPY src/BashaHishab.Domain/BashaHishab.Domain.csproj src/BashaHishab.Domain/packages.lock.json src/BashaHishab.Domain/
COPY src/BashaHishab.Application/BashaHishab.Application.csproj src/BashaHishab.Application/packages.lock.json src/BashaHishab.Application/
COPY src/BashaHishab.Infrastructure/BashaHishab.Infrastructure.csproj src/BashaHishab.Infrastructure/packages.lock.json src/BashaHishab.Infrastructure/
COPY src/BashaHishab.Web/BashaHishab.Web.csproj src/BashaHishab.Web/packages.lock.json src/BashaHishab.Web/

RUN dotnet restore src/BashaHishab.Web/BashaHishab.Web.csproj \
    -p:NuGetAudit=false \
    -p:TreatWarningsAsErrors=false

COPY . .

RUN dotnet publish src/BashaHishab.Web/BashaHishab.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    /p:NuGetAudit=false \
    /p:TreatWarningsAsErrors=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV DOTNET_PRINT_HOST_MESSAGE=false

# Install curl for debugging (optional but useful)
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

# Persistent storage paths
RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

# Documentation only; Render routes to $PORT (default 10000).
EXPOSE 10000

# Bind to Render's runtime PORT on all interfaces. The 8080 fallback is
# only for local `docker run` without PORT set. `exec` keeps dotnet as
# PID 1 so Render's stop signals reach the app directly. Unsetting the
# base image's ASPNETCORE_HTTP(S)_PORTS avoids the harmless
# "Overriding HTTP_PORTS" startup warning.
ENTRYPOINT ["sh", "-c", "unset ASPNETCORE_HTTP_PORTS ASPNETCORE_HTTPS_PORTS; ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet BashaHishab.Web.dll"]
