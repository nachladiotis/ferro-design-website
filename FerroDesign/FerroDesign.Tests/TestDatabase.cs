using Aspire.Hosting.Testing;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FerroDesign.Tests;

/// <summary>
/// An empty database of its own for one test, on the AppHost's PostgreSQL server. Not created until the
/// test applies the migrations; dropped at the end.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private TestDatabase(string connectionString) => ConnectionString = connectionString;

    public string ConnectionString { get; }

    public static async Task<TestDatabase> CreateAsync(AppHostFixture fixture)
    {
        var app = await fixture.App;
        var server = await app.GetConnectionStringAsync("ferrodb", TestContext.Current.CancellationToken);
        return new TestDatabase(new NpgsqlConnectionStringBuilder(server) { Database = $"test_{Guid.NewGuid():N}" }.ConnectionString);
    }

    public SiteDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<SiteDbContext>().UseNpgsql(ConnectionString).Options);

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync(CancellationToken.None);
    }
}
