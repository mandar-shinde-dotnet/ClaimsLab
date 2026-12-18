using Domain;

namespace Application.Contracts;

public enum ClaimDecisionOutcome
{
    Success,
    NotFound,
    Conflict
}

public sealed record ClaimDecisionResult(ClaimDecisionOutcome Outcome, Claim? Claim = null, string? Message = null);