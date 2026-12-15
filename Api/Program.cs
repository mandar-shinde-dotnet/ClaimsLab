using Domain;
using Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Lifetime	=> Instance creation => Common use
// Singleton => Once per application container => Thread-safe shared services
// Scoped => Once per scope, normally per HTTP request => EF Core DbContext
// Transient => Each resolution => Lightweight stateless services

builder.Services.AddScoped<INotificationService, ConsoleNotificationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy",
        application = "ClaimsLab"
    });
});

app.MapGet("/api/demo/notification", (INotificationService notification) =>
{
    notification.Send("Claim submitted successfully");

    return Results.Ok(new
    {
        message = "Notification sent"
    });
});

app.Run();

/*
Can a singleton directly depend on a scoped service?
Generally, no. A singleton lives for the application lifetime, whereas a scoped dependency normally lives for one HTTP request.
Capturing a scoped dependency inside a singleton can cause lifetime and state-management problems.
For background services, create an explicit scope using IServiceScopeFactory when scoped services are required. 
*/