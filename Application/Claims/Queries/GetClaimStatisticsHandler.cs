using Application.Abstractions;
using Application.Contracts;

namespace Application.Claims.Queries;

public sealed class GetClaimStatisticsHandler(IClaimRepository repository, ICacheService cache)
{
    public const string CacheKey = "claims:statistics:v1";

    public async Task<ClaimStatistics> HandleAsync(CancellationToken cancellationToken)
    {
        var cachedStatistics = await cache.GetAsync<ClaimStatistics>(CacheKey, cancellationToken);
        if (cachedStatistics is not null)
        {
            return cachedStatistics;
        }

        var statistics = await repository.GetStatisticsAsync(cancellationToken);
        await cache.SetAsync(CacheKey, statistics, TimeSpan.FromSeconds(60), cancellationToken);
        
        return statistics;
    }
}