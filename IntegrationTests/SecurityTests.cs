using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Contracts;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

public class SecurityTests(ClaimsApiFactory factory) : IClassFixture<ClaimsApiFactory>
{
    private const string Password = "IntegrationTestPassword2026!";

    [Fact]
    public async Task Health_ReturnsOk()
    {
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Claims_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/claims");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Claims_InvalidToken_Returns401()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        var response = await client.GetAsync("/api/claims");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_ValidUser_Returns201()
    {
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Integration Provider", email, Password));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content .ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Equal(UserRoles.Provider, user.Role);
    }

    [Fact]
    public async Task Login_InvalidPassword_Returns401()
    {
        var user = await CreateUserAsync(UserRoles.Provider);

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, "IncorrectPassword"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Provider_CanSubmitClaim()
    {
        using var client = await CreateAuthenticatedClientAsync(UserRoles.Provider);

        var response = await client.PostAsJsonAsync(
            "/api/claims", 
            new CreateClaimRequest($"TEST-{Guid.NewGuid():N}", 1500m)
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var claim = await response.Content.ReadFromJsonAsync<ClaimResponse>();

        Assert.NotNull(claim);
        Assert.Equal("Pending", claim.Status);
        Assert.NotNull(claim.SubmittedByUserId);
    }

    [Fact]
    public async Task Provider_CannotApproveClaim()
    {
        using var client = await CreateAuthenticatedClientAsync(UserRoles.Provider);

        var response = await client.PostAsJsonAsync(
            $"/api/claims/{Guid.NewGuid()}/decision", 
            new DecideClaimRequest(true, Guid.NewGuid())
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Provider_CannotReadAnotherProvidersClaim()
    {
        using var providerA = await CreateAuthenticatedClientAsync(UserRoles.Provider);

        using var providerB = await CreateAuthenticatedClientAsync(UserRoles.Provider);

        var createResponse = await providerA.PostAsJsonAsync(
            "/api/claims",
            new CreateClaimRequest($"TEST-{Guid.NewGuid():N}", 2000m)
        );

        createResponse.EnsureSuccessStatusCode();
        var claim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(claim);
        var response = await providerB.GetAsync($"/api/claims/{claim.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reviewer_CanApproveClaim()
    {
        using var provider = await CreateAuthenticatedClientAsync(UserRoles.Provider);
        using var reviewer = await CreateAuthenticatedClientAsync(UserRoles.Reviewer);
        var createResponse = await provider.PostAsJsonAsync(
            "/api/claims",
            new CreateClaimRequest($"TEST-{Guid.NewGuid():N}", 3000m)
        );

        createResponse.EnsureSuccessStatusCode();
        var claim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(claim);

        var response = await reviewer.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/decision",
            new DecideClaimRequest(true, claim.Version)
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updatedClaim = await response.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(updatedClaim);
        Assert.Equal("Approved", updatedClaim.Status);
        Assert.NotEqual(claim.Version, updatedClaim.Version);
    }

    private async Task<AppUser> CreateUserAsync(string role)
    {
        await factory.InitializeDatabaseAsync();
        await using var scope = factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();

        var user = new AppUser
        {
            FullName = "Integration Test User",
            Email = $"{Guid.NewGuid():N}@example.com",
            Role = role
        };

        user.PasswordHash = hasher.HashPassword(user, Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string role)
    {
        var user = await CreateUserAsync(role);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, Password));

        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }
}