using System.Net;
using FerroDesign.Web;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FerroDesign.Tests;

public class PageTests(WebApplicationFactory<SharedResource> site) : IClassFixture<WebApplicationFactory<SharedResource>>
{
    [Theory]
    [InlineData("/", "el")]
    [InlineData("/en", "en")]
    [InlineData("/about", "el")]
    [InlineData("/en/about", "en")]
    [InlineData("/category/tables", "el")]
    [InlineData("/en/category/tables", "en")]
    [InlineData("/product/ferro-dining-table-180", "el")]
    [InlineData("/en/product/ferro-dining-table-180", "en")]
    [InlineData("/privacy", "el")]
    [InlineData("/en/privacy", "en")]
    public async Task Page_loads_in_the_language_of_its_url(string url, string lang)
    {
        var (status, body) = await Get(url);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains($"<html lang=\"{lang}\"", body);
    }

    [Theory]
    [InlineData("/missing", "el")]
    [InlineData("/en/missing", "en")]
    public async Task Missing_page_returns_404_in_the_same_language(string url, string lang)
    {
        var (status, body) = await Get(url);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains($"<html lang=\"{lang}\"", body);
    }

    [Fact]
    public async Task Links_on_english_pages_stay_english()
    {
        var (_, body) = await Get("/en");

        Assert.Contains("href=\"/en/category/tables\"", body);
        Assert.DoesNotContain("href=\"/category/tables\"", body);
    }

    private async Task<(HttpStatusCode Status, string Body)> Get(string url)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = site.CreateClient();
        using var response = await client.GetAsync(url, cancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
