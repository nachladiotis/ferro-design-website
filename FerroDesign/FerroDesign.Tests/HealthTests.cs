using System.Net;
using FerroDesign.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FerroDesign.Tests;

public class HealthTests
{
    [Fact]
    public async Task Pages_load_without_a_connection_string()
    {
        await using var site = new WebApplicationFactory<SharedResource>();

        Assert.Equal(HttpStatusCode.OK, await Status(site, "/"));
    }

    [Fact]
    public async Task Database_down_leaves_pages_up_and_health_unhealthy()
    {
        await using var site = new WebApplicationFactory<SharedResource>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:ferrodb",
                "Host=127.0.0.1;Port=1;Username=x;Password=x;Database=ferrodb;Timeout=1"));

        Assert.Equal(HttpStatusCode.OK, await Status(site, "/"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Status(site, "/health"));
        Assert.Equal(HttpStatusCode.OK, await Status(site, "/alive"));
    }

    private static async Task<HttpStatusCode> Status(WebApplicationFactory<SharedResource> site, string url)
    {
        using var client = site.CreateClient();
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
