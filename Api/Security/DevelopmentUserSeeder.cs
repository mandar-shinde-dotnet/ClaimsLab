using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Security;

public static class DevelopmentUserSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();

        await CreateUserAsync(db, hasher, 
            "Claims Reviewer", 
            "reviewer@example.com", 
            UserRoles.Reviewer,
            configuration["SeedUsers:ReviewerPassword"]
        );

        await CreateUserAsync(db, hasher,
            "Claims Administrator",
            "admin@example.com",
            UserRoles.Admin,
            configuration["SeedUsers:AdminPassword"]
        );
    }

    private static async Task CreateUserAsync(
        ClaimsDbContext db,
        IPasswordHasher<AppUser> hasher,
        string name,
        string email,
        string role,
        string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var exists = await db.Users.AnyAsync(x => x.Email == email);

        if (exists)
        {
            return;
        }

        var user = new AppUser
        {
            FullName = name,
            Email = email,
            Role = role
        };

        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}