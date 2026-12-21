# Multi-stage production container image for CityBuilder.Api (M1-13).
# Builds the API with locked NuGet restore and ships only the compiled runtime output + game content JSON as a non-root user.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy build configuration and project files first for Docker layer caching during restore.
COPY global.json .editorconfig ./
COPY shared/Simulation/ shared/Simulation/
COPY shared/Simulation.Build/ shared/Simulation.Build/
COPY server/Directory.Build.props server/Directory.Packages.props server/BannedSymbols.txt server/
COPY server/src/CityBuilder.Domain/CityBuilder.Domain.csproj server/src/CityBuilder.Domain/packages.lock.json server/src/CityBuilder.Domain/
COPY server/src/CityBuilder.Application/CityBuilder.Application.csproj server/src/CityBuilder.Application/packages.lock.json server/src/CityBuilder.Application/
COPY server/src/CityBuilder.Infrastructure/CityBuilder.Infrastructure.csproj server/src/CityBuilder.Infrastructure/packages.lock.json server/src/CityBuilder.Infrastructure/
COPY server/src/CityBuilder.Api/CityBuilder.Api.csproj server/src/CityBuilder.Api/packages.lock.json server/src/CityBuilder.Api/

RUN dotnet restore server/src/CityBuilder.Api/CityBuilder.Api.csproj --locked-mode

# Copy source and content files, then publish without build-time OpenAPI generation.
COPY server/content/ server/content/
COPY server/src/ server/src/

RUN dotnet publish server/src/CityBuilder.Api/CityBuilder.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:OpenApiGenerateDocumentsOnBuild=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as the built-in non-root user and listen on port 8080 inside the container.
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "CityBuilder.Api.dll"]
