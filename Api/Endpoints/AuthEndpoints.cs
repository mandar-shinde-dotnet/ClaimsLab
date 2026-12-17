using System.ComponentModel.DataAnnotations;
using Api.Contracts;
using Api.Security;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        group.MapPost("/register", Register).AllowAnonymous().RequireRateLimiting("auth");
        group.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting("auth");
        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        ClaimsDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        CancellationToken cancellationToken
    )
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 100)
        {
            errors["fullName"] = ["Full name is required and must not exceed 100 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Trim().Length > 254
            || !new EmailAddressAttribute().IsValid(request.Email.Trim()))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 15 || request.Password.Length > 128)
        {
            errors["password"] = ["Password must contain between 15 and 128 characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var exists = await db.Users.AnyAsync(x => x.Email == email,cancellationToken);

        if (exists)
        {
            return Results.Conflict(new
            {
                message = "Registration could not be completed."
            });
        }

        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Role = UserRoles.Provider
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Json(
            new UserResponse(user.Id,user.FullName,user.Email,user.Role),
            statusCode: StatusCodes.Status201Created
        );
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        ClaimsDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        ITokenService tokenService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 254
            || string.IsNullOrEmpty(request.Password) || request.Password.Length > 128)
        {
            return Results.Unauthorized();
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Results.Unauthorized();
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Results.Unauthorized();
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(tokenService.CreateToken(user));
    }
}