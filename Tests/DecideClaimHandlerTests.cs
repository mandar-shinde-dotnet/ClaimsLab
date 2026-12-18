using Application.Abstractions;
using Application.Claims.Commands;
using Application.Claims.Queries;
using Application.Contracts;
using Domain;
using NSubstitute;
using Xunit;

namespace Tests;

public class DecideClaimHandlerTests
{
    private readonly IClaimRepository _repository = Substitute.For<IClaimRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    [Fact]
    public async Task PendingClaim_CanBeApproved()
    {
        var claim = new Claim
        {
            Reference = "CLM-TEST-1001",
            Amount = 1500m
        };

        _repository.GetByIdAsync(claim.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<Claim?>(claim));
        var handler = new DecideClaimHandler(_repository, _unitOfWork, _cache);
        var result = await handler.HandleAsync(new DecideClaimCommand(claim.Id, true, claim.Version), CancellationToken.None);
        Assert.Equal(ClaimDecisionOutcome.Success, result.Outcome);
        Assert.Equal("Approved", claim.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync(GetClaimStatisticsHandler.CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingClaim_ReturnsNotFound()
    {
        var claimId = Guid.NewGuid();
        _repository.GetByIdAsync(claimId, Arg.Any<CancellationToken>()).Returns(Task.FromResult<Claim?>(null));
        var handler = new DecideClaimHandler(_repository, _unitOfWork, _cache);
        var result = await handler.HandleAsync(new DecideClaimCommand(claimId, true, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(ClaimDecisionOutcome.NotFound, result.Outcome);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StaleVersion_ReturnsConflict()
    {
        var claim = new Claim
        {
            Reference = "CLM-TEST-1002",
            Amount = 2500m
        };
        _repository.GetByIdAsync(claim.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<Claim?>(claim));
        var handler = new DecideClaimHandler(_repository, _unitOfWork, _cache);
        var result = await handler.HandleAsync(new DecideClaimCommand(claim.Id, true, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(ClaimDecisionOutcome.Conflict, result.Outcome);
        Assert.Equal("Pending", claim.Status);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ApprovedClaim_CannotBeRejected()
    {
        var claim = new Claim
        {
            Reference = "CLM-TEST-1003",
            Amount = 3500m
        };
        claim.Decide(true);
        _repository.GetByIdAsync(claim.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<Claim?>(claim));
        var handler = new DecideClaimHandler(_repository, _unitOfWork, _cache);
        var result = await handler.HandleAsync(new DecideClaimCommand(claim.Id, false, claim.Version), CancellationToken.None);
        Assert.Equal(ClaimDecisionOutcome.Conflict, result.Outcome);
        Assert.Equal("Approved", claim.Status);
    }
}