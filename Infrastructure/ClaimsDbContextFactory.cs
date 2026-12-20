using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure;

public sealed class ClaimsDbContextFactory : IDesignTimeDbContextFactory<ClaimsDbContext>
{
    public ClaimsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Claims")
            ?? "Host=localhost;Database=claims;Username=postgres";
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseNpgsql(connectionString).Options;
        return new ClaimsDbContext(options);
    }
}