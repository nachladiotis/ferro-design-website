using System.Text.Json;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class StartingDataTests(AppHostFixture fixture)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Products_with_photos_are_shown_exactly_as_in_the_sample()
    {
        var sample = InMemoryCatalog.CreateSample();
        await using var database = await FilledDatabase(sample);
        await using var db = database.CreateContext();

        var loaded = await CatalogLoader.LoadAsync(db, Cancel);

        var shown = sample.Products.Where(p => p.Photos.Count > 0).ToList();
        Assert.Equal(7, shown.Count);
        Assert.Equal(Json(shown), Json(loaded.Products));
        Assert.Equal(["tables", "furniture-bases-and-legs"], loaded.Categories.Select(c => c.Slug));
        Assert.Equal(Json(sample.Categories.Where(c => shown.Exists(p => p.CategorySlug == c.Slug)).ToList()), Json(loaded.Categories));
        Assert.Equal(52, await db.Products.CountAsync(Cancel));
        Assert.Equal(7, await db.Categories.CountAsync(Cancel));
    }

    [Fact]
    public async Task Shared_materials_are_stored_once()
    {
        await using var database = await FilledDatabase(InMemoryCatalog.CreateSample());
        await using var db = database.CreateContext();

        Assert.Equal(["Top", "Base finish"], await db.OptionGroups.OrderBy(g => g.Position).Select(g => g.Name.En).ToListAsync(Cancel));
        Assert.Equal(7, await db.Materials.CountAsync(Cancel));
        Assert.Equal(6, await db.ProductSizes.CountAsync(Cancel));
    }

    [Fact]
    public async Task Deleted_product_does_not_come_back()
    {
        var sample = InMemoryCatalog.CreateSample();
        await using var database = await FilledDatabase(sample);
        await using var db = database.CreateContext();
        await db.Products.Where(p => p.Code == "FD-S040").ExecuteDeleteAsync(Cancel);

        await StartingData.AddCatalogAsync(db, sample, Cancel);

        Assert.Equal(51, await db.Products.CountAsync(Cancel));
    }

    [Fact]
    public async Task Emptied_catalog_stays_empty()
    {
        var sample = InMemoryCatalog.CreateSample();
        await using var database = await FilledDatabase(sample);
        await using var db = database.CreateContext();
        await db.Products.ExecuteDeleteAsync(Cancel);
        await db.Categories.ExecuteDeleteAsync(Cancel);

        await StartingData.AddCatalogAsync(db, sample, Cancel);

        Assert.Equal(0, await db.Products.CountAsync(Cancel));
        Assert.Equal(0, await db.Categories.CountAsync(Cancel));
    }

    private async Task<TestDatabase> FilledDatabase(CatalogSnapshot source)
    {
        var database = await TestDatabase.CreateAsync(fixture);
        await using var db = database.CreateContext();
        await db.Database.MigrateAsync(Cancel);
        await StartingData.AddCatalogAsync(db, source, Cancel);
        return database;
    }

    private static string Json(IReadOnlyList<Category> categories) => JsonSerializer.Serialize(categories);

    // Popularity becomes the position within the category: other numbers, same order.
    private static string Json(IReadOnlyList<Product> products) =>
        JsonSerializer.Serialize(products.Select(p => p with { Popularity = 0 }));
}
