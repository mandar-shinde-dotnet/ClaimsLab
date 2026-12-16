/*
Can a singleton directly depend on a scoped service?
Generally, no. A singleton lives for the application lifetime, whereas a scoped dependency normally lives for one HTTP request.
Capturing a scoped dependency inside a singleton can cause lifetime and state-management problems.
For background services, create an explicit scope using IServiceScopeFactory when scoped services are required. 
*/

using Api.Endpoints;
using Api.Exceptions;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Lifetime	=> Instance creation => Common use
// Singleton => Once per application container => Thread-safe shared services
// Scoped => Once per scope, normally per HTTP request => EF Core DbContext
// Transient => Each resolution => Lightweight stateless services

// builder.Services.AddScoped<INotificationService, ConsoleNotificationService>();

var connectionString = builder.Configuration.GetConnectionString("Claims")
    ?? throw new InvalidOperationException("Claims database connection string is missing.");

builder.Services.AddDbContext<ClaimsDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgresql");

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

app.MapClaimEndpoints();

app.Run();

public sealed class DatabaseHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        var canConnect = await db.Database.CanConnectAsync(cancellationToken);

        return canConnect ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Database connection unavailable.");
    }
}