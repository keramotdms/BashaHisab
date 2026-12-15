# Multi-stage Dockerfile for BashaHishab (.NET 10) on Render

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

# IMPORTANT: Do NOT set ASPNETCORE_URLS.
# Render sets HTTP_PORTS env var (default 8080), and .NET 10's aspnet image
# automatically binds to whatever port HTTP_PORTS specifies.
# If we also set ASPNETCORE_URLS=http://0.0.0.0:10000, there's a conflict
# and Kestrel throws TaskCanceledException on startup (BindAsync fails).
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV DOTNET_PRINT_HOST_MESSAGE=false

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /app/media /app/dataprotection-keys

COPY --from=build /app/publish ./

# Render auto-detects the listening port from HTTP_PORTS env var.
EXPOSE 8080

ENTRYPOINT ["dotnet", "BashaHishab.Web.dll"]
