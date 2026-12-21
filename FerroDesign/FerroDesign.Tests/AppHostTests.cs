using System.Net;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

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
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Database_volume_follows_the_setting(bool useVolumes, int expected)
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.FerroDesign_AppHost>(
            [$"UseVolumes={useVolumes}"], TestContext.Current.CancellationToken);
        await using var _ = builder;

        var postgres = Assert.Single(builder.Resources, r => r.Name == "postgres");

        Assert.Equal(expected, postgres.Annotations.OfType<ContainerMountAnnotation>()
            .Count(mount => mount.Source == "ferro-postgres-data"));
    }
}
