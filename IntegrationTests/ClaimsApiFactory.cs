using System.Security.Cryptography;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Application.Abstractions;
using IntegrationTests.Fakes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests;

public sealed class ClaimsApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var connectionString = Environment.GetEnvironmentVariable("CLAIMSLAB_TEST_CONNECTION")
            ?? throw new InvalidOperationException( "Test database connection string is missing.");

        var connectionBuilder = new NpgsqlConnectionStringBuilder(connectionString);

        if (connectionBuilder.Database != "claims_integration_tests")
        {
            throw new InvalidOperationException("Integration tests require the dedicated test database.");
        }

        var testKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Claims"] = connectionString,
                        ["Jwt:Issuer"] = "ClaimsLab.Tests",
                        ["Jwt:Audience"] = "ClaimsLab.Tests.Client",
                        ["Jwt:Key"] = testKey,
                        ["Jwt:ExpiryMinutes"] = "30"
                    });
            });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEventPublisher>();
            services.AddSingleton<IEventPublisher, NoOpEventPublisher>();
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        await db.Database.MigrateAsync();
    }
}