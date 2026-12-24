using System.Net;
using System.Text.Json;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class ProductPhotosTests(AppHostFixture fixture)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Uploaded_photo_shows_on_the_product_page()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var response = await UploadAsync(site, product, TestPhotos.Plain(900, 1200));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var added = (await ProductAsync(site, "FD-S051")).Photos[^1];
        Assert.StartsWith("~/media/", added.Path);
        Assert.Equal(product.Photos.Count, added.Position);
        var answer = await JsonAsync(response);
        Assert.Equal(added.Id, answer.GetProperty("id").GetInt32());
        Assert.Equal(added.Path[1..] + "-600.jpg", answer.GetProperty("src").GetString());
        Assert.Contains(added.Path[1..] + "-1200.jpg", await site.GetAsync("/product/" + product.Slug));

        using var file = await site.Client.GetAsync(added.Path[1..] + "-1200.jpg", Cancel);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/jpeg", file.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", file.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Refused_photo_says_why()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var small = await UploadAsync(site, product, TestPhotos.Plain(100, 100));
        using var nothing = await site.PostFromAsync(Edit(product), Edit(product) + "?handler=AddPhoto");

        Assert.Equal(HttpStatusCode.BadRequest, small.StatusCode);
        Assert.Contains("900 × 1200", (await JsonAsync(small)).GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, nothing.StatusCode);
        Assert.Equal(product.Photos.Count, (await ProductAsync(site, "FD-S051")).Photos.Count);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task Too_large_file_is_refused()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var response = await UploadAsync(site, product, new byte[(20 * 1024 * 1024) + 1]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("20 MB", (await JsonAsync(response)).GetProperty("error").GetString());
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task Photo_for_a_missing_product_leaves_no_file()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var response = await site.PostFileAsync("/backoffice/products/edit/9999?handler=AddPhoto", "photo", TestPhotos.Plain(900, 1200), [], page: Edit(product));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task First_photo_is_the_cover()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        Assert.True(product.Photos.Count > 1);
        var last = product.Photos[^1];

        using var response = await site.PostFromAsync(Edit(product), Edit(product) + "?handler=ReorderPhotos", ("ids", $"{last.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(last.Id, (await ProductAsync(site, "FD-S051")).Photos[0].Id);
        Assert.Contains(last.Path[1..] + "-600.jpg", await site.GetAsync("/category/tables"));
    }

    [Fact]
    public async Task Last_photo_of_a_shown_product_stays()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        (await UploadAsync(site, product, TestPhotos.Plain(900, 1200))).Dispose();
        var uploaded = (await ProductAsync(site, "FD-S051")).Photos[^1];

        foreach (var photo in product.Photos)
        {
            using var removed = await RemoveAsync(site, product, photo.Id);
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        }

        using var refused = await RemoveAsync(site, product, uploaded.Id);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("κρυφό", (await JsonAsync(refused)).GetProperty("error").GetString());
        Assert.Equal(2, Directory.GetFiles(site.MediaFolder).Length);

        await site.ChangeAsync(db => db.Products.Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ProductStatus.Hidden), Cancel));
        using var allowed = await RemoveAsync(site, product, uploaded.Id);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Empty((await ProductAsync(site, "FD-S051")).Photos);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task Photo_of_another_product_is_left_alone()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        var other = await ProductAsync(site, "FD-S050");

        using var response = await RemoveAsync(site, product, other.Photos[0].Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(other.Photos.Count, (await ProductAsync(site, "FD-S050")).Photos.Count);
    }

    [Fact]
    public async Task Photos_need_sign_in()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        using var stranger = site.NewClient();
        using var form = new MultipartFormDataContent { { new ByteArrayContent(TestPhotos.Plain(900, 1200)), "photo", "photo.jpg" } };

        using var response = await stranger.PostAsync(Edit(product) + "?handler=AddPhoto", form, Cancel);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/backoffice/login", response.Headers.Location!.OriginalString);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task Hidden_product_can_be_previewed()
    {
        await using var site = await StartAsync();
        var hidden = await ProductAsync(site, "FD-T180");
        using var stranger = site.NewClient();

        var greek = await site.GetAsync(Preview(hidden));
        var english = await site.GetAsync(Preview(hidden) + "?lang=en");
        using var signedOut = await stranger.GetAsync(Preview(hidden), Cancel);

        Assert.Contains("<html lang=\"el\">", greek);
        Assert.Contains(hidden.Name.El, greek);
        Assert.Contains("Κρυφό", greek);
        Assert.Contains("<html lang=\"en\">", english);
        Assert.Contains(hidden.Summary.En, english);
        Assert.DoesNotContain("class=\"lang-switch", english);
        Assert.DoesNotContain("hreflang=\"x-default\"", english);
        Assert.Equal(HttpStatusCode.Redirect, signedOut.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/backoffice/products/9999/preview"));
        // Everywhere else only the address decides the language.
        Assert.Contains("<html lang=\"el\">", await site.GetAsync("/?lang=en"));
        Assert.Contains("<html lang=\"el\">", await site.GetAsync("/backoffice/products?lang=en"));
    }

    [Fact]
    public async Task Preview_shows_gaps()
    {
        await using var site = await StartAsync();
        await site.ChangeAsync(async db => db.Products.Add(new ProductEntity
        {
            CategoryId = await db.Categories.Where(c => c.Slug == "tables").Select(c => c.Id).SingleAsync(Cancel),
            Code = "FD-X1", Name = new("Πρόχειρο", ""), Summary = new("", ""), Description = new("", ""),
        }));
        var draft = await ProductAsync(site, "FD-X1");

        var greek = await site.GetAsync(Preview(draft));
        var english = await site.GetAsync(Preview(draft) + "?lang=en");

        Assert.Contains("<h1>Πρόχειρο</h1>", greek);
        Assert.Contains("<h1></h1>", english);
        Assert.Contains("<p class=\"product__price\"></p>", greek);
    }

    private async Task<BackofficeSite> StartAsync()
    {
        var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();
        return site;
    }

    private static string Edit(ProductEntity product) => $"/backoffice/products/edit/{product.Id}";

    private static string Preview(ProductEntity product) => $"/backoffice/products/{product.Id}/preview";

    private static Task<HttpResponseMessage> UploadAsync(BackofficeSite site, ProductEntity product, byte[] file) =>
        site.PostFileAsync(Edit(product) + "?handler=AddPhoto", "photo", file, [], page: Edit(product));

    private static Task<HttpResponseMessage> RemoveAsync(BackofficeSite site, ProductEntity product, int photo) =>
        site.PostFromAsync(Edit(product), Edit(product) + "?handler=RemovePhoto", ("photoId", $"{photo}"));

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(Cancel)).RootElement;

    private static async Task<ProductEntity> ProductAsync(BackofficeSite site, string code)
    {
        await using var db = site.CreateContext();
        return await db.Products.AsNoTracking().Include(p => p.Photos.OrderBy(photo => photo.Position)).SingleAsync(p => p.Code == code, Cancel);
    }
}
