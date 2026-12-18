using System.Security.Claims;
using Api.Contracts;
using Api.Security;
using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

using HealthcareClaim = Domain.Claim;
using Application.Abstractions;
using Application.Claims.Commands;
using Application.Contracts;
using Application.Events;

namespace Api.Endpoints;

public static class ClaimEndpoints
{
    public static IEndpointRouteBuilder MapClaimEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/claims");
        group.RequireAuthorization();
        group.MapPost("", CreateClaim).RequireAuthorization(AuthorizationPolicies.SubmitClaims);
        group.MapGet("", GetClaims).RequireAuthorization(AuthorizationPolicies.ReadClaims);
        group.MapGet("/{id:guid}", GetClaimById).WithName("GetClaimById")
            .RequireAuthorization(AuthorizationPolicies.ReadClaims);
        group.MapPost("/{id:guid}/decision", DecideClaim)
            .RequireAuthorization(AuthorizationPolicies.ReviewClaims);
        return app;
    }

    private static async Task<IResult> CreateClaim(
        CreateClaimRequest request,
        ClaimsPrincipal user,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Reference))
        {
            errors["reference"] = ["Claim reference is required."];
        }
        else if (request.Reference.Trim().Length > 50)
        {
            errors["reference"] = ["Claim reference cannot exceed 50 characters."];
        }

        if (request.Amount <= 0 || request.Amount > 9999999999999999.99m
            || decimal.Round(request.Amount, 2) != request.Amount)
        {
            errors["amount"] = ["Amount must be positive, within range and have at most two decimal places."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var reference = request.Reference.Trim().ToUpperInvariant();

        var exists = await db.Claims.AnyAsync(x => x.Reference == reference, cancellationToken);

        if (exists)
        {
            return Results.Conflict(new
            {
                message = "Claim reference already exists."
            });
        }

        var claim = new HealthcareClaim
        {
            Reference = reference,
            Amount = request.Amount,
            SubmittedByUserId = userId
        };

        db.Claims.Add(claim);
        await db.SaveChangesAsync(cancellationToken);

        return Results.CreatedAtRoute("GetClaimById", new { id = claim.Id }, ToResponse(claim));
    }

    private static async Task<IResult> GetClaims(
        ClaimsPrincipal user,
        ClaimsDbContext db,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 10,
        string? status = null,
        string? search = null)
    {
        if (!TryGetUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (page < 1 || page > 100000 || pageSize < 1 || pageSize > 100)
        {
            return Results.BadRequest(new
            {
                message = "Invalid page or page size."
            });
        }

        IQueryable<HealthcareClaim> query = db.Claims.AsNoTracking();

        if (!CanViewAllClaims(user))
        {
            query = query.Where(x => x.SubmittedByUserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus =
                status.Trim().ToLowerInvariant() switch
                {
                    "pending" => "Pending",
                    "approved" => "Approved",
                    "rejected" => "Rejected",
                    _ => null
                };

            if (normalizedStatus is null)
            {
                return Results.BadRequest(new
                {
                    message = "Invalid claim status."
                });
            }

            query = query.Where(x => x.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(x => x.Reference.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.Reference)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ClaimResponse(
                x.Id,
                x.Reference,
                x.Amount,
                x.Status,
                x.Version,
                x.SubmittedByUserId,
                x.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Results.Ok(new PagedResponse<ClaimResponse>(items, page, pageSize, totalCount, totalPages));
    }

    private static async Task<IResult> GetClaimById(
        Guid id,
        ClaimsPrincipal user,
        ClaimsDbContext db,
        CancellationToken cancellationToken
    )
    {
        if (!TryGetUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var query = db.Claims.AsNoTracking();
        if (!CanViewAllClaims(user))
        {
            query = query.Where(x => x.SubmittedByUserId == userId);
        }

        var claim = await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (claim is null)
        {
            return Results.NotFound(new
            {
                message = "Claim not found."
            });
        }

        return Results.Ok(ToResponse(claim));
    }

    private static async Task<IResult> DecideClaim(
        Guid id, DecideClaimRequest request,
        DecideClaimHandler handler,
        IEventPublisher publisher,
        ILogger<DecideClaimHandler> logger,
        CancellationToken cancellationToken
    )
    {
        var command = new DecideClaimCommand(id, request.Approve, request.Version);
        var result = await handler.HandleAsync(command, cancellationToken);
        if (result.Outcome == ClaimDecisionOutcome.NotFound)
        {
            return Results.NotFound(new
            {
                message = result.Message
            });
        }

        if (result.Outcome == ClaimDecisionOutcome.Conflict)
        {
            return Results.Conflict(new
            {
                message = result.Message
            });
        }

        var claim = result.Claim!;
        var message = new ClaimDecidedEvent(Guid.NewGuid(), claim.Id, claim.Status, DateTimeOffset.UtcNow);

        try
        {
            using var publishTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await publisher.PublishAsync(message, publishTimeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Claim {ClaimId} was saved, but notification publication failed.", claim.Id);
        }

        return Results.Ok(ToResponse(claim));
    }

    private static bool TryGetUserId(ClaimsPrincipal user, out Guid userId)
    {
        return Guid.TryParse(user.FindFirstValue("sub"), out userId);
    }

    private static bool CanViewAllClaims(ClaimsPrincipal user)
    {
        return user.IsInRole(UserRoles.Reviewer) || user.IsInRole(UserRoles.Admin);
    }

    private static ClaimResponse ToResponse(HealthcareClaim claim)
    {
        return new ClaimResponse(
            claim.Id, claim.Reference, claim.Amount, claim.Status, 
            claim.Version, claim.SubmittedByUserId, claim.CreatedAtUtc
        );
    }
}