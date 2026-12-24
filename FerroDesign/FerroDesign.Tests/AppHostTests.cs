using System.Net;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class AppHostTests(AppHostFixture fixture)
{
    [Fact]
    public async Task Site_is_healthy_with_a_real_database()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var app = await fixture.App;
        using var client = app.CreateHttpClient("web", "http");

        using var health = await client.GetAsync("/health", cancellationToken);
        using var home = await client.GetAsync("/", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        var connection = await app.GetConnectionStringAsync("ferrodb", cancellationToken);
        await using var db = new SiteDbContext(new DbContextOptionsBuilder<SiteDbContext>().UseNpgsql(connection).Options);
        Assert.Equal(52, await db.Products.CountAsync(cancellationToken));
        Assert.Equal("admin@ferrodesign.test", (await db.Users.SingleAsync(cancellationToken)).Email);
    }

    [Fact]
    public async Task Site_is_given_mailpits_address()
    {
        var app = await fixture.App;
        var web = app.Services.GetRequiredService<DistributedApplicationModel>().Resources
            .OfType<IResourceWithEnvironment>().Single(r => r.Name == "web");
        var smtp = app.GetEndpoint("mailpit", "smtp");

        var configuration = await ExecutionConfigurationBuilder.Create(web)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(app.Services.GetRequiredService<DistributedApplicationExecutionContext>(),
                NullLogger.Instance, TestContext.Current.CancellationToken);
        var settings = configuration.EnvironmentVariables.ToDictionary();

        Assert.Equal(smtp.Host, settings["Email__Host"]);
        Assert.Equal(smtp.Port.ToString(), settings["Email__Port"]);
        Assert.Equal("false", settings["Email__UseStartTls"]);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Database_volume_follows_the_setting(bool useVolumes, int expected)
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.FerroDesign_AppHost>(
            [$"UseVolumes={useVolumes}", AppHostFixture.BackofficePassword], TestContext.Current.CancellationToken);
        await using var _ = builder;

        var postgres = Assert.Single(builder.Resources, r => r.Name == "postgres");

        Assert.Equal(expected, postgres.Annotations.OfType<ContainerMountAnnotation>()
            .Count(mount => mount.Source == "ferro-postgres-data"));
    }
}
