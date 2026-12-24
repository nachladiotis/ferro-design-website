using System.Net;
using FerroDesign.Web;
using FerroDesign.Web.Catalog;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FerroDesign.Tests;

public class CatalogTests
{
    [Fact]
    public void Featured_skips_products_that_no_longer_exist()
    {
        var sample = InMemoryCatalog.CreateSample();
        var catalog = new CatalogSnapshot(sample.Categories, sample.Products.Where(p => p.Code != "FD-C110").ToList());

        Assert.Equal(["FD-S051", "FD-C100", "FD-S050"], catalog.Featured().Select(p => p.Code));
    }

    [Fact]
    public async Task Pages_load_with_an_empty_catalog()
    {
        await using var site = new WebApplicationFactory<SharedResource>();
        using var client = site.CreateClient();
        site.Services.GetRequiredService<CatalogStore>().Replace(CatalogSnapshot.Empty);

        Assert.Equal(HttpStatusCode.OK, await Status(client, "/"));
        Assert.Equal(HttpStatusCode.OK, await Status(client, "/en/about"));
        Assert.Equal(HttpStatusCode.NotFound, await Status(client, "/category/tables"));
    }

    private static async Task<HttpStatusCode> Status(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
