namespace Api.Contracts;

public record UserResponse(Guid Id, string FullName, string Email, string Role);