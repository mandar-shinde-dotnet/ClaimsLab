using Application.Claims.Queries;

namespace Api.Endpoints;

public static class StatisticsEndpoints
{
    public static IEndpointRouteBuilder MapStatisticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/claims/statistics",
            async (GetClaimStatisticsHandler handler, CancellationToken cancellationToken) =>
            {
                var statistics = await handler.HandleAsync(cancellationToken);
                return Results.Ok(statistics);
            })
            .RequireAuthorization(policy => policy.RequireRole("Reviewer","Admin"));

        return app;
    }
}