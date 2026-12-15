
# ClaimsLab - Healthcare Insurance Claims Management

A portfolio project demonstrating modern enterprise
.NET development using synthetic healthcare data.

## Technology Stack

- .NET 10 LTS
- C# 14
- ASP.NET Core Web API
- Entity Framework Core 10
- PostgreSQL 17
- Docker
- xUnit
- Angular 22 (planned)
- GitHub Actions (planned)
- Cloud deployment (planned)

## Architecture

- Api: HTTP endpoints and dependency injection
- Domain: Business entities and rules
- Infrastructure: Database and external services
- Tests: Automated unit tests

## Day 1 Progress

- Solution and project structure
- Domain model and claim state transitions
- Dependency injection demonstration
- PostgreSQL Docker container
- Local secrets configuration
- Health endpoint
- Domain unit tests

## Local Execution

Start the PostgreSQL container and configure the
ConnectionStrings:Claims user secret.

Run the application:

    dotnet run --project Api --no-launch-profile -- --urls http://localhost:5000

Execute tests:

    dotnet test

## Disclaimer

This is an independent learning and portfolio project.
All healthcare data is synthetic.
This application is not intended for clinical use
or real insurance processing.
