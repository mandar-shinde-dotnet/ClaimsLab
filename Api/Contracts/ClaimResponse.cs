namespace Api.Contracts;

public record ClaimResponse(Guid Id, string Reference, decimal Amount, string Status, Guid Version, Guid? SubmittedByUserId, DateTime CreatedAtUtc);