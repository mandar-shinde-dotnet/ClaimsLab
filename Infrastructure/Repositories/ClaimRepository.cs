using Application.Abstractions;
using Application.Contracts;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class ClaimRepository(ClaimsDbContext db) : IClaimRepository
{
    public Task<Claim?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Claims.FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);
    }

    public async Task<ClaimStatistics> GetStatisticsAsync(CancellationToken cancellationToken)
    {
        var result = await db.Claims
            .AsNoTracking()
            .GroupBy(claim => 1)
            .Select(group => new ClaimStatistics(
                group.Count(),
                group.Count(claim => claim.Status == "Pending"),
                group.Count(claim => claim.Status == "Approved"),
                group.Count(claim => claim.Status == "Rejected"),
                group.Sum(claim => claim.Amount)))
            .SingleOrDefaultAsync(cancellationToken);

        return result ?? new ClaimStatistics(0, 0, 0, 0, 0m);
    }
}