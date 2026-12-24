using System.Diagnostics;
using System.Net;
using FerroDesign.Web;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FerroDesign.Tests;

public class DatabaseStartupTests(AppHostFixture fixture)
{
    private const string NoDatabase = "Host=127.0.0.1;Port=1;Username=x;Password=x;Database=ferrodb;Timeout=1";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Retry_waits_for_a_database_that_starts_late()
    {
        var calls = 0;

        await StartupRetry.RunAsync(_ => ++calls < 3 ? throw Unavailable() : Task.CompletedTask,
            limit: TimeSpan.FromSeconds(5), delay: TimeSpan.FromMilliseconds(1), Cancel);

        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task Retry_gives_up_at_once_on_other_errors()
    {
        var calls = 0;
        var error = new InvalidOperationException("Something else");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => StartupRetry.RunAsync(
            _ => { calls++; throw error; }, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(1), Cancel));

        Assert.Same(error, thrown);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Retry_with_no_limit_time_tries_once()
    {
        var calls = 0;

        await Assert.ThrowsAsync<NpgsqlException>(() => StartupRetry.RunAsync(
            _ => { calls++; throw Unavailable(); }, TimeSpan.Zero, TimeSpan.FromMilliseconds(1), Cancel));

        Assert.Equal(1, calls);
    }

    // The server answers, so waiting or falling back to sample data would hide the real problem.
    [Theory]
    [InlineData(PostgresErrorCodes.TooManyConnections, false)]
    [InlineData(PostgresErrorCodes.InvalidPassword, false)]
    [InlineData(PostgresErrorCodes.CannotConnectNow, true)]
    [InlineData(PostgresErrorCodes.AdminShutdown, true)]
    public void Only_a_server_that_is_starting_or_stopping_counts_as_unavailable(string sqlState, bool expected)
    {
        var error = new PostgresException("Refused", "FATAL", "FATAL", sqlState);

        Assert.Equal(expected, StartupRetry.IsDatabaseUnavailable(error));
        Assert.Equal(expected, StartupRetry.IsDatabaseUnavailable(new InvalidOperationException("Wrapped by EF Core", error)));
    }

    [Fact]
    public async Task Production_waits_for_the_database_before_giving_up()
    {
        await using var site = Site("Production", NoDatabase, ("Database:StartupTimeoutSeconds", "3"));
        var started = Stopwatch.GetTimestamp();

        Assert.ThrowsAny<Exception>(site.CreateClient);

        Assert.True(Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Production_without_a_connection_string_does_not_start()
    {
        await using var site = Site("Production", connectionString: null);

        var error = Assert.ThrowsAny<Exception>(site.CreateClient);

        Assert.Contains("ConnectionStrings__ferrodb", error.ToString());
    }

    [Fact]
    public async Task Production_with_the_database_down_does_not_start()
    {
        await using var site = Site("Production", NoDatabase, ("Database:StartupTimeoutSeconds", "1"));

        var error = Assert.ThrowsAny<Exception>(site.CreateClient);

        Assert.Contains("ConnectionStrings__ferrodb", error.ToString());
    }

    [Fact]
    [Trait("Category", "Docker")]
    public async Task New_database_is_filled_and_shown()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using var site = Site("Production", database.ConnectionString);

        var (status, body) = await Get(site, "/en/category/tables");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Z Side Table", body);
        await using var db = database.CreateContext();
        Assert.Equal(52, await db.Products.CountAsync(Cancel));
    }

    [Fact]
    [Trait("Category", "Docker")]
    public async Task Pages_come_from_the_database_not_the_sample()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using (var first = Site("Production", database.ConnectionString))
        {
            Assert.Equal(HttpStatusCode.OK, (await Get(first, "/en")).Status);
        }

        await using (var db = database.CreateContext())
        {
            var product = await db.Products.SingleAsync(p => p.Code == "FD-S051", Cancel);
            product.Name = new Text("Δοκιμή", "Renamed");
            await db.SaveChangesAsync(Cancel);
        }

        await using var second = Site("Production", database.ConnectionString);
        var (status, body) = await Get(second, "/en/product/z-side-table");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Renamed", body);
    }

    [Fact]
    [Trait("Category", "Docker")]
    public async Task Wrong_password_is_reported_in_development()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        var wrong = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Password = "wrong" }.ConnectionString;
        await using var site = Site("Development", wrong);

        var error = Assert.ThrowsAny<Exception>(site.CreateClient);

        Assert.Contains(PostgresErrorCodes.InvalidPassword, error.ToString());
    }

    private static NpgsqlException Unavailable() => new("Database is starting", new TimeoutException());

    private static WebApplicationFactory<SharedResource> Site(string environment, string? connectionString, params (string Name, string Value)[] settings) =>
        new WebApplicationFactory<SharedResource>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            if (connectionString is not null) builder.UseSetting("ConnectionStrings:ferrodb", connectionString);
            foreach (var (name, value) in settings) builder.UseSetting(name, value);
        });

    private static async Task<(HttpStatusCode Status, string Body)> Get(WebApplicationFactory<SharedResource> site, string url)
    {
        using var client = site.CreateClient();
        using var response = await client.GetAsync(url, Cancel);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Cancel));
    }
}
