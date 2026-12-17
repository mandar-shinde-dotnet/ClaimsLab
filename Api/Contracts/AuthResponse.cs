namespace Api.Contracts;

public record AuthResponse(Guid UserId, string FullName, string Email, string Role, string AccessToken, DateTime ExpiresAtUtc);