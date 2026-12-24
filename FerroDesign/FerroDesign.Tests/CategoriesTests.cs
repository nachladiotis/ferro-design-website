using System.Net;
using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class CategoriesTests(AppHostFixture fixture)
{
    private const string List = "/backoffice/categories";
    private const string New = "/backoffice/categories/edit";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_category_appears_once_it_has_a_visible_product()
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New, [.. Texts("Λάμπες", "Lamps"), ("IsVisible", "true"), .. TypeRow("n1", 0, "Δαπέδου", "Floor")]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/category/lamps"));
        Assert.Contains("δεν έχει προϊόντα να δείξει", await site.GetAsync(List));

        await site.ChangeAsync(async db =>
        {
            var category = await db.Categories.Include(c => c.Types).SingleAsync(c => c.Slug == "lamps", Cancel);
            category.Products.Add(new ProductEntity
            {
                Slug = "arc-lamp", Code = "FD-L1", Name = new("Λάμπα", "Arc Lamp"), Summary = new("α", "a"), Description = new("", ""),
                Price = 100, Status = ProductStatus.Visible, Type = category.Types[0], Photos = { new ProductPhotoEntity { Path = "~/images/products/fd-s051/1" } },
            });
        });

        Assert.Contains("Arc Lamp", await site.GetAsync("/en/category/lamps?type=floor"));
        Assert.Contains("/en/category/lamps", await site.GetAsync("/en"));
    }

    [Fact]
    public async Task Renamed_category_keeps_its_address()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var response = await site.PostAsync(Edit(tables), Form(tables, "Τραπεζάκια", "Small tables"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Small tables", await site.GetAsync("/en/category/tables"));
    }

    [Fact]
    public async Task Showing_a_category_needs_both_languages()
    {
        await using var site = await StartAsync();
        (string, string)[] greekOnly = [("Name.El", "Λάμπες"), ("Name.En", ""), ("Intro.El", ""), ("Intro.En", "")];

        using var visible = await site.PostAsync(New, [.. greekOnly, ("IsVisible", "true")]);
        using var hidden = await site.PostAsync(New, greekOnly);
        using var nameless = await site.PostAsync(New, ("Name.El", " "), ("Name.En", "Lamps"));

        Assert.Equal(["Name.En", "Intro.El", "Intro.En"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(visible)));
        Assert.Equal(HttpStatusCode.Redirect, hidden.StatusCode);
        Assert.Equal(["Name.El"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(nameless)));
        await using var db = site.CreateContext();
        var saved = await db.Categories.SingleAsync(c => c.Name.El == "Λάμπες", Cancel);
        Assert.Null(saved.Slug);
        Assert.Equal(7, saved.Position);
    }

    [Fact]
    public async Task Hidden_category_leaves_the_site()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var response = await site.PostAsync(Edit(tables), Form(tables, visible: false));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/category/tables"));
    }

    [Fact]
    public async Task Category_with_products_cannot_be_deleted()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var response = await site.PostFromAsync(Edit(tables), Edit(tables) + "?handler=Delete");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("13 προϊόντα", await BackofficeSite.ReadAsync(response));
        Assert.NotNull(await FindAsync(site, "tables"));
    }

    [Fact]
    public async Task Type_in_use_cannot_be_removed()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var response = await site.PostAsync(Edit(tables), Form(tables, skipType: "side"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await BackofficeSite.ReadAsync(response);
        Assert.Contains("«Βοηθητικά»", page);
        Assert.Contains("FD-S040", page);
        Assert.Contains("value=\"Side\"", page);
        Assert.Equal(4, (await FindAsync(site, "tables")).Types.Count);
    }

    [Fact]
    public async Task New_type_gets_a_key_that_never_changes()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");
        // "Side" exists already, so the key of the second one gets a number.
        using var added = await site.PostAsync(Edit(tables), [.. Form(tables), .. TypeRow("n1", 0, "Πλαϊνά", "Side")]);
        tables = await FindAsync(site, "tables");
        Assert.Equal("side-2", tables.Types[^1].Key);

        tables.Types[^1].Name = new Text("Βάθρα", "Plinths");
        using var renamed = await site.PostAsync(Edit(tables), Form(tables));

        Assert.Equal(new Text("Βάθρα", "Plinths"), (await FindAsync(site, "tables")).Types[^1].Name);
        Assert.Equal("side-2", (await FindAsync(site, "tables")).Types[^1].Key);
    }

    [Fact]
    public async Task Type_always_needs_both_languages()
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New, [.. Texts("Λάμπες", "Lamps"), .. TypeRow("n1", 0, "Δαπέδου", "")]);

        Assert.Equal(["Types[0].Name.En"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(response)));
    }

    [Fact]
    public async Task Category_photo_can_be_added_replaced_and_removed()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var added = await site.PostFileAsync(Edit(tables), "Upload", TestPhotos.Plain(900, 1200), Form(tables));
        Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
        var first = (await FindAsync(site, "tables")).PhotoPath!;
        Assert.Contains($"data-photo=\"{first[1..]}-600.jpg\"", await site.GetAsync("/"));
        Assert.Equal(HttpStatusCode.OK, await site.StatusAsync(first[1..] + "-1200.jpg"));

        using var replaced = await site.PostFileAsync(Edit(tables), "Upload", TestPhotos.Plain(900, 1200), Form(tables));
        var second = (await FindAsync(site, "tables")).PhotoPath!;
        Assert.NotEqual(first, second);
        Assert.Equal(2, Directory.GetFiles(site.MediaFolder).Length);

        using var removed = await site.PostAsync(Edit(tables), [.. Form(tables), ("RemovePhoto", "true")]);
        Assert.Null((await FindAsync(site, "tables")).PhotoPath);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
    }

    [Fact]
    public async Task Refused_category_photo_says_why()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");

        using var response = await site.PostFileAsync(Edit(tables), "Upload", TestPhotos.Plain(100, 100), Form(tables, "Άλλο", "Other"));

        var page = await BackofficeSite.ReadAsync(response);
        Assert.Equal(["Upload"], BackofficeSite.FieldsWithErrors(page));
        Assert.Contains("value=\"Other\"", page);
        Assert.Equal("Tables", (await FindAsync(site, "tables")).Name.En);
    }

    [Fact]
    public async Task Empty_category_can_be_deleted_with_its_photo()
    {
        await using var site = await StartAsync();
        (await site.PostFileAsync(New, "Upload", TestPhotos.Plain(900, 1200), [.. Texts("Λάμπες", "Lamps"), ("IsVisible", "true")])).Dispose();
        var lamps = await FindAsync(site, "lamps");
        Assert.Equal(2, Directory.GetFiles(site.MediaFolder).Length);

        using var response = await site.PostFromAsync(Edit(lamps), Edit(lamps) + "?handler=Delete");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Empty(Directory.GetFiles(site.MediaFolder));
        await using var db = site.CreateContext();
        Assert.Equal(7, await db.Categories.CountAsync(Cancel));
    }

    [Fact]
    public async Task Reordering_changes_the_menu()
    {
        await using var site = await StartAsync();
        var tables = await FindAsync(site, "tables");
        var bases = await FindAsync(site, "furniture-bases-and-legs");

        // An unknown id is ignored, and the categories that are not mentioned stay behind, in their order.
        using var response = await site.PostFromAsync(List, List + "?handler=Reorder", ("ids", $"{bases.Id}"), ("ids", "9999"), ("ids", $"{tables.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var home = await site.GetAsync("/en");
        Assert.True(home.IndexOf("/en/category/furniture-bases-and-legs", StringComparison.Ordinal) < home.IndexOf("/en/category/tables", StringComparison.Ordinal));
        await using var db = site.CreateContext();
        Assert.Equal(["furniture-bases-and-legs", "tables", "chairs-and-stools", "benches", "shelving-and-wall-systems", "mirrors-and-decor", "custom-builds"],
            await db.Categories.OrderBy(c => c.Position).Select(c => c.Slug).ToListAsync(Cancel));
    }

    [Fact]
    public async Task Option_groups_can_be_reordered_too()
    {
        await using var site = await StartAsync();
        await using var db = site.CreateContext();
        var finish = await db.OptionGroups.SingleAsync(g => g.Name.En == "Base finish", Cancel);

        using var response = await site.PostFromAsync("/backoffice/materials", "/backoffice/materials?handler=Reorder", ("ids", $"{finish.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Base finish", "Top"], await db.OptionGroups.OrderBy(g => g.Position).Select(g => g.Name.En).ToListAsync(Cancel));
    }

    private async Task<BackofficeSite> StartAsync()
    {
        var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();
        return site;
    }

    private static async Task<CategoryEntity> FindAsync(BackofficeSite site, string slug)
    {
        await using var db = site.CreateContext();
        return await db.Categories.AsNoTracking().Include(c => c.Types.OrderBy(t => t.Position)).SingleAsync(c => c.Slug == slug, Cancel);
    }

    private static string Edit(CategoryEntity category) => $"{New}/{category.Id}";

    private static (string, string)[] Texts(string el, string en) =>
        [("Name.El", el), ("Name.En", en), ("Intro.El", "Εισαγωγή"), ("Intro.En", "Intro")];

    private static (string, string)[] Form(CategoryEntity category, string? el = null, string? en = null, bool visible = true, string? skipType = null) =>
    [
        .. Texts(el ?? category.Name.El, en ?? category.Name.En),
        ("IsVisible", visible ? "true" : "false"),
        .. category.Types.Where(t => t.Key != skipType).SelectMany((t, i) => TypeRow($"{i}", t.Id, t.Name.El, t.Name.En)),
    ];

    private static (string, string)[] TypeRow(string index, int id, string el, string en) =>
        [("Types.Index", index), ($"Types[{index}].Id", $"{id}"), ($"Types[{index}].Name.El", el), ($"Types[{index}].Name.En", en)];
}
