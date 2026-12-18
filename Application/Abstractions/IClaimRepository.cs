using Application.Contracts;
using Domain;

namespace Application.Abstractions;

public interface IClaimRepository
{
    Task<Claim?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ClaimStatistics> GetStatisticsAsync(CancellationToken cancellationToken);
}