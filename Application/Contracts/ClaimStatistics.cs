namespace Application.Contracts;

public sealed record ClaimStatistics(int TotalClaims, int PendingClaims, int ApprovedClaims, int RejectedClaims, decimal TotalAmount);