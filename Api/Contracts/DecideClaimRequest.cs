namespace Api.Contracts;

public record DecideClaimRequest( bool Approve, Guid Version);