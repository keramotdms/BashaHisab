# BashaHishab Dockerfile - FINAL WORKING VERSION for Render
# Key principle: DO NOT set ASPNETCORE_URLS. Render sets HTTP_PORTS=8080
# and .NET 10 auto-binds to it. Setting ASPNETCORE_URLS overrides this,
# causing the app to bind to a wrong port that Render's health check can't reach.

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

# CRITICAL: Do NOT set ASPNETCORE_URLS.
# Render sets HTTP_PORTS env var (default 8080), and .NET 10's aspnet image
# automatically binds to whatever HTTP_PORTS specifies.
# If we set ASPNETCORE_URLS, it overrides HTTP_PORTS, the app binds to the
# wrong port, and Render's health check times out.

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV DOTNET_PRINT_HOST_MESSAGE=false

# Install curl for debugging (optional but useful)
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

# Persistent storage paths
RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

# Render auto-detects the port from HTTP_PORTS env var.
# Default Render web service port is 8080.
EXPOSE 8080

ENTRYPOINT ["dotnet", "BashaHishab.Web.dll"]
