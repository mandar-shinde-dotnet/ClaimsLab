using Application.Abstractions;
using Application.Claims.Queries;
using Application.Contracts;

namespace Application.Claims.Commands;

public sealed class DecideClaimHandler(IClaimRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
{
    public async Task<ClaimDecisionResult> HandleAsync(DecideClaimCommand command, CancellationToken cancellationToken)
    {
        var claim = await repository.GetByIdAsync(command.ClaimId, cancellationToken);
        if (claim is null)
        {
            return new ClaimDecisionResult(ClaimDecisionOutcome.NotFound, Message: "Claim not found.");
        }

        if (claim.Version != command.Version)
        {
            return new ClaimDecisionResult(ClaimDecisionOutcome.Conflict, Message: "The claim has changed. Refresh and try again.");
        }

        if (!claim.Decide(command.Approve))
        {
            return new ClaimDecisionResult(ClaimDecisionOutcome.Conflict, Message: "Only pending claims can be reviewed.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(GetClaimStatisticsHandler.CacheKey, CancellationToken.None);
        return new ClaimDecisionResult(ClaimDecisionOutcome.Success, claim);
    }
}