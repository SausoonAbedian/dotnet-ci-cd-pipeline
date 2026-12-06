# Build stage: full SDK, used only to compile and publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Vehicle.Calculations/Vehicle.Calculations.csproj src/Vehicle.Calculations/
COPY src/Vehicle/Vehicle.csproj src/Vehicle/
RUN dotnet restore src/Vehicle/Vehicle.csproj
COPY src/ src/
RUN dotnet publish src/Vehicle/Vehicle.csproj -c Release -o /app --no-restore

# Runtime stage: chiseled Ubuntu image. No shell, no package manager, runs as a non-root user by default.
# There is no HEALTHCHECK because the image has no shell or curl to run one; the pipeline's smoke job checks /health instead.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
ARG APP_VERSION=local
ENV APP_VERSION=$APP_VERSION
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Vehicle.dll"]
