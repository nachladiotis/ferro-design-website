using System.Net;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FerroDesign.Tests;

/// <summary>What visitors see for each status, with the data changed directly in the database.</summary>
[Trait("Category", "Docker")]
public class PublicRulesTests(AppHostFixture fixture)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Existing_products_get_their_status()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using var db = database.CreateContext();
        await db.GetService<IMigrator>().MigrateAsync("CreateCatalog", Cancel);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Categories" ("Id", "Slug", "Position", "Intro_El", "Intro_En", "Name_El", "Name_En", "PhotoNote_El", "PhotoNote_En")
            VALUES (100, 'tables', 0, 'α', 'a', 'Τραπέζια', 'Tables', '', '');
            INSERT INTO "CategoryTypes" ("Id", "CategoryId", "Key", "Position", "Name_El", "Name_En") VALUES (100, 100, 'side', 0, 'α', 'a');
            INSERT INTO "Products" ("Id", "CategoryId", "CategoryTypeId", "Slug", "Code", "Price", "Position", "AddedOn",
                "Description_El", "Description_En", "Name_El", "Name_En", "Summary_El", "Summary_En")
            VALUES (100, 100, 100, 'with-photo', 'FD-1', 100, 0, '2026-01-05', '', '', 'α', 'a', 'α', 'a'),
                   (101, 100, 100, 'without-photo', 'FD-2', 100, 1, '2026-01-05', '', '', 'α', 'a', 'α', 'a');
            INSERT INTO "ProductPhotos" ("ProductId", "Path", "Position") VALUES (100, '~/images/products/fd-1/1', 0);
            """, Cancel);

        await db.Database.MigrateAsync(Cancel);

        var products = await db.Products.OrderBy(p => p.Position).ToListAsync(Cancel);
        Assert.Equal([ProductStatus.Visible, ProductStatus.Hidden], products.Select(p => p.Status));
        Assert.Equal(["with-photo", "without-photo"], products.Select(p => p.Slug));
        Assert.Equal([new DateOnly(2026, 1, 5), null], products.Select(p => p.AddedOn));
        Assert.True((await db.Categories.SingleAsync(Cancel)).IsVisible);
    }

    [Fact]
    public async Task Hidden_product_is_nowhere()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        Assert.Contains("4 products", await site.GetAsync("/en/category/tables"));

        await site.ChangeAsync(db => SetStatusAsync(db, "FD-S051", ProductStatus.Hidden));

        var category = await site.GetAsync("/en/category/tables");
        Assert.Contains("3 products", category);
        Assert.DoesNotContain("Z Side Table", category);
        Assert.DoesNotContain("Z Side Table", await site.GetAsync("/en"));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/product/z-side-table"));
    }

    [Fact]
    public async Task Sold_out_product_can_be_asked_about()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        await site.ChangeAsync(db => SetStatusAsync(db, "FD-S051", ProductStatus.SoldOut));

        var category = await site.GetAsync("/en/category/tables");
        Assert.Contains("4 products", category);
        Assert.Contains("Sold out", category);
        var page = await site.GetAsync("/en/product/z-side-table");
        Assert.Contains("Sold out", page);
        Assert.Contains("Ask about this piece", page);
        Assert.Contains("subject=Question%3A%20Z%20Side%20Table", page);
        Assert.DoesNotContain("Order by email", page);
        var greek = await site.GetAsync("/product/z-side-table");
        Assert.Contains("Εξαντλήθηκε", greek);
        Assert.Contains("Ρωτήστε για αυτό το κομμάτι", greek);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Empty_or_hidden_category_is_nowhere(bool emptied)
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        Assert.Contains("/en/category/tables", await site.GetAsync("/en"));

        await site.ChangeAsync(db => emptied
            ? db.Products.Where(p => db.Categories.Any(c => c.Id == p.CategoryId && c.Slug == "tables"))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ProductStatus.Hidden), Cancel)
            : db.Categories.Where(c => c.Slug == "tables")
                .ExecuteUpdateAsync(set => set.SetProperty(c => c.IsVisible, false), Cancel));

        Assert.DoesNotContain("/en/category/tables", await site.GetAsync("/en"));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/category/tables"));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/product/z-side-table"));
    }

    [Fact]
    public async Task Category_photo_comes_first_then_its_first_products_cover()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        Assert.Contains("data-photo=\"/images/products/fd-s051/1-600.jpg\"", await site.GetAsync("/"));

        await site.ChangeAsync(db => db.Categories.Where(c => c.Slug == "tables")
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.PhotoPath, "~/media/own"), Cancel));

        Assert.Contains("data-photo=\"/media/own-600.jpg\"", await site.GetAsync("/"));
    }

    [Fact]
    public async Task Renamed_type_keeps_its_link()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        await site.ChangeAsync(async db =>
        {
            var type = await db.CategoryTypes.SingleAsync(t => t.Key == "side", Cancel);
            type.Name = new Text("Μικρά", "Occasional");
        });

        var page = await site.GetAsync("/en/category/tables?type=side");
        Assert.Contains("Occasional", page);
        Assert.Contains("2 products", page);
    }

    [Fact]
    public async Task Home_page_without_featured_products_hides_the_section()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        Assert.Contains("New from the workshop", await site.GetAsync("/en"));

        await site.ChangeAsync(db => db.Products.ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ProductStatus.Hidden), Cancel));

        var home = await site.GetAsync("/en");
        Assert.DoesNotContain("New from the workshop", home);
        Assert.DoesNotContain("Shop by category", home);
    }

    private static Task SetStatusAsync(SiteDbContext db, string code, ProductStatus status) =>
        db.Products.Where(p => p.Code == code).ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, status), Cancel);
}
