using Application.Abstractions;
using Application.Claims.Queries;
using Application.Contracts;
using NSubstitute;
using Xunit;

namespace Tests;

public class GetClaimStatisticsHandlerTests
{
    [Fact]
    public async Task CacheHit_DoesNotQueryDatabase()
    {
        var repository = Substitute.For<IClaimRepository>();
        var cache = Substitute.For<ICacheService>();
        var statistics = new ClaimStatistics(10, 5, 3, 2, 15000m);
        cache.GetAsync<ClaimStatistics>(GetClaimStatisticsHandler.CacheKey, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ClaimStatistics?>(statistics));
        var handler = new GetClaimStatisticsHandler(repository, cache);
        var result = await handler.HandleAsync(CancellationToken.None);
        Assert.Equal(statistics, result);
        await repository.DidNotReceive().GetStatisticsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CacheMiss_QueriesDatabaseAndCachesResult()
    {
        var repository = Substitute.For<IClaimRepository>();
        var cache = Substitute.For<ICacheService>();
        var statistics = new ClaimStatistics(20, 10, 5, 5, 25000m);
        cache.GetAsync<ClaimStatistics>(GetClaimStatisticsHandler.CacheKey,Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ClaimStatistics?>(null));
        repository.GetStatisticsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(statistics));
        var handler = new GetClaimStatisticsHandler(repository, cache);
        var result = await handler.HandleAsync(CancellationToken.None);
        Assert.Equal(statistics, result);
        await repository.Received(1).GetStatisticsAsync(Arg.Any<CancellationToken>());
        await cache.Received(1).SetAsync(GetClaimStatisticsHandler.CacheKey, statistics, TimeSpan.FromSeconds(60), Arg.Any<CancellationToken>());
    }
}