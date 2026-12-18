# syntax=docker/dockerfile:1

# Build stage: restore first so the package layer is cached until a lock file changes.
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Inventory.Api/Inventory.Api.csproj src/Inventory.Api/packages.lock.json src/Inventory.Api/
RUN dotnet restore src/Inventory.Api/Inventory.Api.csproj --locked-mode
COPY src/ src/
RUN dotnet publish src/Inventory.Api/Inventory.Api.csproj -c Release -o /app --no-restore

# Runtime stage: chiseled Ubuntu has no shell or package manager and runs as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Inventory.Api.dll"]
