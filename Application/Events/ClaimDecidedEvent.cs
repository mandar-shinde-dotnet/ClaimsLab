namespace Application.Events;

public sealed record ClaimDecidedEvent(Guid EventId, Guid ClaimId, string Status, DateTimeOffset OccurredAtUtc);