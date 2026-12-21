/*
Can a singleton directly depend on a scoped service?
Generally, no. A singleton lives for the application lifetime, whereas a scoped dependency normally lives for one HTTP request.
Capturing a scoped dependency inside a singleton can cause lifetime and state-management problems.
For background services, create an explicit scope using IServiceScopeFactory when scoped services are required. 
*/

// Lifetime	=> Instance creation => Common use
// Singleton => Once per application container => Thread-safe shared services
// Scoped => Once per scope, normally per HTTP request => EF Core DbContext
// Transient => Each resolution => Lightweight stateless services

// builder.Services.AddScoped<INotificationService, ConsoleNotificationService>();

using System.Threading.RateLimiting;
using Api.Endpoints;
using Api.Exceptions;
using Api.Middleware;
using Api.Security;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Application.Abstractions;
using Infrastructure.Caching;
using Infrastructure.Repositories;
using Application.Claims.Queries;
using Application.Claims.Commands;
using Infrastructure.Messaging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Database configuration
var connectionString = builder.Configuration.GetConnectionString("Claims")
    ?? throw new InvalidOperationException("Claims database connection string is missing.");

builder.Services.AddDbContext<ClaimsDbContext>(options => options.UseNpgsql(connectionString));

// Password hashing
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

// JWT configuration
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key)
    || string.IsNullOrWhiteSpace(jwtSettings.Issuer)
    || string.IsNullOrWhiteSpace(jwtSettings.Audience)
    || jwtSettings.ExpiryMinutes <= 0
    || jwtSettings.ExpiryMinutes > 60)
{
    throw new InvalidOperationException("JWT configuration is invalid.");
}

var signingKeyBytes = Convert.FromBase64String(jwtSettings.Key);
if (signingKeyBytes.Length < 32)
{
    throw new InvalidOperationException("JWT signing key must contain at least 32 bytes.");
}

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<ITokenService, TokenService>();

// Authentication

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "name",
                RoleClaimType = "role"
            };
    });

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.SubmitClaims,
        policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(UserRoles.Provider, UserRoles.Admin));

    options.AddPolicy(
        AuthorizationPolicies.ReviewClaims,
        policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(UserRoles.Reviewer, UserRoles.Admin));

    options.AddPolicy(
        AuthorizationPolicies.ReadClaims,
        policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(UserRoles.Provider, UserRoles.Reviewer, UserRoles.Admin));
});

// CORS

// builder.Services.AddCors(options =>
// {
//     options.AddPolicy("AngularClient", policy =>
//     {
//         policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod();
//     });
// });

var allowedOrigins =
    builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("ClaimsLabFrontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Rate limiting

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context =>
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition
            .GetFixedWindowLimiter(
                ipAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
    });

    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var userId = context.User.FindFirst("sub")?.Value;

            var partitionKey = 
            context.User.Identity?.IsAuthenticated == true
                && !string.IsNullOrWhiteSpace(userId) ? $"user:{userId}" : $"ip:{context.Connection.RemoteIpAddress}";

            return RateLimitPartition
                .GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 120,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
        });
});

var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? 
    throw new InvalidOperationException("Redis connection string is missing.");
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
    options.InstanceName = "ClaimsLab:";
});

builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddScoped<GetClaimStatisticsHandler>();

builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<ClaimsDbContext>());

// Health checks
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgresql");

builder.Services.AddDistributedMemoryCache();

builder.Services.AddScoped<DecideClaimHandler>();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<ClaimNotificationWorker>();
}

var port = Environment.GetEnvironmentVariable("PORT");

if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var app = builder.Build();

var distributedCache = app.Services.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
app.Logger.LogInformation("Active distributed cache implementation: {CacheType}", distributedCache.GetType().FullName);

// Request pipeline

app.UseExceptionHandler();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseRouting();
// app.UseCors("AngularClient");
app.UseCors("ClaimsLabFrontend");
app.UseAuthentication();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseRateLimiter();
}

app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    await DevelopmentUserSeeder.SeedAsync(app.Services);
}

app.MapHealthChecks("/health").AllowAnonymous().DisableRateLimiting();
app.MapAuthEndpoints();
app.MapClaimEndpoints();
app.MapStatisticsEndpoints();

app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false
    });

app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("ready")
    });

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

public partial class Program
{
}