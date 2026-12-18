namespace Application.Claims.Commands;

public sealed record DecideClaimCommand(Guid ClaimId, bool Approve, Guid Version);