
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


## Day 2 Progress

- Implemented EF Core 10 with PostgreSQL.
- Configured entities using Fluent API.
- Created and applied Code First migrations.
- Developed REST API endpoints for claims.
- Implemented request and response DTOs.
- Added request validation.
- Implemented filtering, searching and pagination.
- Used asynchronous database operations.
- Implemented optimistic concurrency control.
- Added unique database indexes.
- Implemented global exception handling.
- Added database connectivity health checks.

## Day 3 Progress

- Implemented user registration and login.
- Implemented secure password hashing.
- Added JWT authentication and token validation.
- Implemented role-based and policy-based authorization.
- Added claim ownership and resource-level authorization.
- Implemented request logging middleware.
- Configured structured logging.
- Added API rate limiting.
- Configured CORS for Angular integration.
- Added PostgreSQL-backed integration tests.
- Preserved optimistic concurrency protection.
- Used synthetic healthcare data only.

## Day 4 Progress

- Created modern Angular frontend application.
- Implemented standalone component architecture.
- Implemented TypeScript API contracts.
- Implemented Angular Signals for authentication state.
- Integrated ASP.NET Core JWT authentication.
- Implemented HTTP authentication interceptor.
- Implemented centralized HTTP error handling.
- Added authentication and role-based route guards.
- Developed login and registration screens.
- Implemented reactive forms and validation.
- Developed provider claims dashboard.
- Implemented claim searching and filtering.
- Implemented server-side pagination.
- Developed claim submission screen.
- Implemented reviewer approval and rejection.
- Integrated optimistic concurrency error handling.
- Implemented responsive CSS styling.
- Added Angular unit tests.
- Used synthetic healthcare data only.

## Day 5 Progress

- Introduced a separate Application layer.
- Applied Clean Architecture principles.
- Implemented a focused Repository abstraction.
- Exposed EF Core Unit of Work behavior.
- Implemented lightweight CQRS.
- Refactored claim decision business logic.
- Integrated Redis distributed caching.
- Implemented cache-aside and cache invalidation.
- Added role-protected claim statistics.
- Integrated RabbitMQ message publishing.
- Implemented hosted background notification processing.
- Added Application layer unit tests.
- Configured test-specific infrastructure replacements.
- Studied Transactional Outbox and message idempotency.
- Used synthetic healthcare data only.

### Known limitations

- Notification processing currently uses simulated logging.
- Direct message publication does not provide
  Transactional Outbox guarantees.
- Cache consistency is eventual.
- Production-grade messaging retries and dead-letter
  handling are future improvements.

## Day 6 - Docker and CI/CD

### Implemented

- Multi-stage ASP.NET Core Docker build
- Angular production container with Nginx
- Docker Compose orchestration
- PostgreSQL persistent storage
- Redis distributed caching
- Environment-based configuration
- EF Core migration bundle
- Liveness and readiness health checks
- GitHub Actions CI pipeline
- Automated Docker image builds
- GitHub Container Registry publishing

### Local deployment

1. Create .env using .env.example.
2. Start PostgreSQL and Redis.
3. Apply database migrations.
4. Start the application services.

### Commands

docker compose up -d postgres redis

docker compose run --rm --build migrate

docker compose up -d --build

### Application

Frontend: localhost:8080

Backend: localhost:5000

### Stop application

docker compose down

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