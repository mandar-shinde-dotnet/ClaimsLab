using Api.Contracts;
using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Api.Endpoints;

public static class ClaimEndpoints
{
    public static IEndpointRouteBuilder MapClaimEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/claims");
        group.MapPost("", CreateClaim);
        group.MapGet("", GetClaims);
        group.MapGet("/{id:guid}", GetClaimById).WithName("GetClaimById");
        group.MapPost("/{id:guid}/decision", DecideClaim);
        return app;
    }

    private static async Task<IResult> CreateClaim(
        CreateClaimRequest request, 
        ClaimsDbContext db, 
        CancellationToken cancellationToken
    )
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Reference))
        {
            errors["reference"] = ["Claim reference is required."];
        }
        else if (request.Reference.Trim().Length > 50)
        {
            errors["reference"] = ["Claim reference cannot exceed 50 characters."];
        }

        if (request.Amount <= 0 ||
            request.Amount > 9999999999999999.99m ||
            decimal.Round(request.Amount, 2) != request.Amount)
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

        var claim = new Claim
        {
            Reference = reference,
            Amount = request.Amount
        };

        db.Claims.Add(claim);

        await db.SaveChangesAsync(cancellationToken);

        return Results.CreatedAtRoute("GetClaimById", new { id = claim.Id }, ToResponse(claim));
    }

    private static async Task<IResult> GetClaimById(
        Guid id, 
        ClaimsDbContext db, 
        CancellationToken cancellationToken
    )
    {
        var claim = await db.Claims.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (claim is null)
        {
            return Results.NotFound(new
            {
                message = "Claim not found."
            });
        }

        return Results.Ok(ToResponse(claim));
    }

    private static async Task<IResult> GetClaims(
        ClaimsDbContext db,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 10,
        string? status = null,
        string? search = null)
    {
        if (page < 1 ||
            page > 100000 ||
            pageSize < 1 ||
            pageSize > 100)
        {
            return Results.BadRequest(new
            {
                message = "Invalid page or page size."
            });
        }

        IQueryable<Claim> query = db.Claims.AsNoTracking();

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
                x.Version))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Results.Ok(new PagedResponse<ClaimResponse>( items, page, pageSize, totalCount, totalPages));
    }

    private static async Task<IResult> DecideClaim(
        Guid id,
        DecideClaimRequest request,
        ClaimsDbContext db,
        CancellationToken cancellationToken
    )
    {
        var claim = await db.Claims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (claim is null)
        {
            return Results.NotFound(new
            {
                message = "Claim not found."
            });
        }

        if (claim.Version != request.Version)
        {
            return Results.Conflict(new
            {
                message = "The claim has changed. Refresh and try again."
            });
        }

        if (!claim.Decide(request.Approve))
        {
            return Results.Conflict(new
            {
                message = "Only pending claims can be reviewed."
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(ToResponse(claim));
    }

    private static ClaimResponse ToResponse(Claim claim)
    {
        return new ClaimResponse(claim.Id, claim.Reference, claim.Amount, claim.Status, claim.Version);
    }
}