# Multi-stage build for Elevator Control System
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first (for better layer caching)
COPY ElevatorSystem.slnx ./
COPY Directory.Packages.props ./
COPY src/ElevatorSystem.Domain/ElevatorSystem.Domain.csproj src/ElevatorSystem.Domain/
COPY src/ElevatorSystem.Application/ElevatorSystem.Application.csproj src/ElevatorSystem.Application/
COPY src/ElevatorSystem.Infrastructure/ElevatorSystem.Infrastructure.csproj src/ElevatorSystem.Infrastructure/
COPY src/ElevatorSystem/ElevatorSystem.csproj src/ElevatorSystem/
COPY tests/ElevatorSystem.Tests/ElevatorSystem.Tests.csproj tests/ElevatorSystem.Tests/
COPY nuget.config ./

# Restore dependencies
RUN dotnet restore

# Copy all source code
COPY src/ src/
COPY tests/ tests/

# Build the application
RUN dotnet build -c Release --no-restore

# Run tests
RUN dotnet test tests/ElevatorSystem.Tests/ElevatorSystem.Tests.csproj -c Release --no-build --verbosity normal

# Publish the application
RUN dotnet publish src/ElevatorSystem/ElevatorSystem.csproj -c Release -o /app/publish --no-build

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# Copy configuration files
COPY src/ElevatorSystem/appsettings.json .
COPY src/ElevatorSystem/appsettings.Production.json .

# Set environment variables
ENV DOTNET_ENVIRONMENT=Production

# Run the application
ENTRYPOINT ["dotnet", "ElevatorSystem.dll"]
