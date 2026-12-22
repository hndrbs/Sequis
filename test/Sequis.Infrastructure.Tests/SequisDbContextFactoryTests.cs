using Microsoft.EntityFrameworkCore;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Tests;

public sealed class SequisDbContextFactoryTests
{
    [Fact]
    public void CreateDbContext_reads_connection_string_from_environment()
    {
        const string key = "ConnectionStrings__DefaultConnection";
        var previous = Environment.GetEnvironmentVariable(key);
        try
        {
            Environment.SetEnvironmentVariable(
                key,
                "Host=localhost;Port=5432;Database=sequis;Username=test;Password=test");

            using var context = new SequisDbContextFactory().CreateDbContext([]);

            Assert.Equal("sequis", context.Database.GetDbConnection().Database);
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, previous);
        }
    }
}
