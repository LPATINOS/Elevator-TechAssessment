# Elevator Control System

A .NET 10 elevator control system simulation with React frontend.

## Tech Stack

| Layer | Technology |
|-------|------------|
| Backend | .NET 10, C# |
| Frontend | React 18, TypeScript, Vite |
| Database | PostgreSQL 16 |
| Cache | Redis 7 |
| Containerization | Docker, Docker Compose |

## Project Structure

```
ElevatorSystem/
├── src/
│   ├── ElevatorSystem.Domain/       # Entities, Enums, Interfaces
│   ├── ElevatorSystem.Application/  # Services, Strategies, DTOs
│   ├── ElevatorSystem.Infrastructure/ # EF Core, Redis, Persistence
│   ├── ElevatorSystem.Api/          # REST API (ASP.NET Core)
│   └── ElevatorSystem/              # Console App
├── tests/
│   └── ElevatorSystem.Tests/        # xUnit Tests
├── elevator-ui/                     # React Frontend
├── db/
│   └── init.sql                     # Database initialization
├── ElevatorSystem.slnx              # .NET 10 Solution
├── Directory.Packages.props         # Central Package Management
├── docker-compose.yml
├── Dockerfile                       # Console App
├── Dockerfile.api                   # API
└── Dockerfile.ui                    # React UI
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 20+](https://nodejs.org/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

## Quick Start

### Option 1: Docker (Recommended)

```bash
# Start all services
docker-compose up -d

# View logs
docker-compose logs -f elevator-api
```

**Access Points:**
| Service | URL |
|---------|-----|
| API Swagger | http://localhost:5000/ |
| React UI | http://localhost:3000 |
| Health Check | http://localhost:5000/health |

### Option 2: Local Development

**Terminal 1 - Start Infrastructure:**
```bash
docker-compose up -d postgres redis
```

**Terminal 2 - Run API:**
```bash
dotnet run --project src/ElevatorSystem.Api
```

**Terminal 3 - Run React:**
```bash
cd elevator-ui
npm install
npm run dev
```

**Access Points:**
| Service | URL |
|---------|-----|
| API Swagger | http://localhost:5071/ |
| React UI | http://localhost:5173 |

### Option 3: Console App

```bash
dotnet run --project src/ElevatorSystem
```

## Build Commands

```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run tests
dotnet test

# Publish API
dotnet publish src/ElevatorSystem.Api -c Release -o publish
```

## Docker Commands

```bash
# Build and start all
docker-compose up -d --build

# Start specific services
docker-compose up -d postgres redis elevator-api

# Stop all
docker-compose down

# View logs
docker-compose logs -f elevator-api

# Rebuild single service
docker-compose build --no-cache elevator-api
```

## Docker Cleanup (Fresh Start)

Use these commands to completely reset Docker and start fresh:

```bash
# Stop all containers and remove volumes
docker-compose down -v --remove-orphans

# Remove project images (optional)
docker rmi elevator-api elevator-ui elevator-control-system 2>nul

# Clean unused Docker data
docker system prune -f

# Verify cleanup
docker ps -a
docker volume ls
```

**All-in-one clean + rebuild:**
```bash
docker-compose down -v --remove-orphans
docker system prune -f
docker-compose up -d --build
```

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/elevators | Get all elevators status |
| GET | /api/elevators/{id} | Get specific elevator |
| POST | /api/calls | Request elevator |
| GET | /api/calls | Get pending calls |
| POST | /api/auth/login | Authenticate user |

## Demo Credentials

| Username | Password | Role |
|----------|----------|------|
| admin | admin123 | Admin |
| user | user123 | User |

## Configuration

Environment variables (docker-compose.yml):

```yaml
ConnectionStrings__ElevatorDb: Host=postgres;Database=elevator_db;Username=elevator;Password=elevator_password
Redis__ConnectionString: redis:6379
Jwt__Secret: YourSuperSecretKeyThatIsAtLeast32CharactersLong!
```

## Architecture

```
┌─────────────────────────────────────────────┐
│              Presentation                    │
│         (API, Console, React UI)            │
├─────────────────────────────────────────────┤
│              Infrastructure                  │
│    (EF Core, Redis, External Services)      │
├─────────────────────────────────────────────┤
│              Application                     │
│      (Services, Strategies, DTOs)           │
├─────────────────────────────────────────────┤
│                Domain                        │
│     (Entities, Enums, Interfaces)           │
└─────────────────────────────────────────────┘
```

## Design Patterns

| Pattern | Location | Purpose |
|---------|----------|---------|
| Strategy | Application/Strategies/ | Scheduling algorithms |
| Repository | Infrastructure/Persistence/ | Data access |
| Facade | Infrastructure/Services/ | Simplified API |
| Factory | Application/Services/ | Object creation |

## Troubleshooting

### Docker build fails with "sln not found"
```bash
docker builder prune -f
docker-compose build --no-cache
```

### Package restore errors
Ensure `nuget.config` exists:
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

### CORS errors
Ensure API has CORS configured for React dev server (localhost:5173).
