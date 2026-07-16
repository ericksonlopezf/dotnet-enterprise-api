# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build

ARG VERSION=1.0.0

WORKDIR /src

# Copy solution and project files first (layer caching)
COPY EnterpriseApi.slnx .
COPY Directory.Build.props .
COPY src/EnterpriseApi.Domain/EnterpriseApi.Domain.csproj src/EnterpriseApi.Domain/
COPY src/EnterpriseApi.Application/EnterpriseApi.Application.csproj src/EnterpriseApi.Application/
COPY src/EnterpriseApi.Infrastructure/EnterpriseApi.Infrastructure.csproj src/EnterpriseApi.Infrastructure/
COPY src/EnterpriseApi.Api/EnterpriseApi.Api.csproj src/EnterpriseApi.Api/

RUN dotnet restore src/EnterpriseApi.Api/EnterpriseApi.Api.csproj

# Copy everything and build
COPY src/ src/

RUN dotnet publish src/EnterpriseApi.Api/EnterpriseApi.Api.csproj \
    --no-restore \
    --configuration Release \
    --output /app/publish \
    -p:VersionPrefix=${VERSION}

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime

# Security: run as non-root user
RUN addgroup -S appgroup && adduser -S appuser -G appgroup

WORKDIR /app

COPY --from=build /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

USER appuser

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "EnterpriseApi.Api.dll"]
