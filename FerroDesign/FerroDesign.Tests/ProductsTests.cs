using System.Net;
using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class ProductsTests(AppHostFixture fixture)
{
    private const string List = "/backoffice/products";
    private const string New = "/backoffice/products/edit";
    private const string PhotoPath = "~/images/products/fd-s051/1";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Draft_needs_only_a_code_and_a_greek_name()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");

        using var empty = await site.PostAsync(New, ("CategoryId", $"{tables.Id}"));
        using var draft = await site.PostAsync(New, ("CategoryId", $"{tables.Id}"), ("Code", " fd-x1 "), ("Name.El", "Νέο"));

        Assert.Equal(["Code", "Name.El"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(empty)));
        Assert.Equal(HttpStatusCode.Redirect, draft.StatusCode);
        var saved = await ProductAsync(site, "FD-X1");
        Assert.Equal(draft.Headers.Location!.OriginalString, Edit(saved));
        Assert.Equal(ProductStatus.Hidden, saved.Status);
        Assert.Null(saved.Slug);
        Assert.Null(saved.AddedOn);
        Assert.Null(saved.Price);
        Assert.Equal(13, saved.Position);
        Assert.Contains("value=\"FD-X1\"", await site.GetAsync(Edit(saved)));
    }

    [Fact]
    public async Task Published_product_appears_on_the_site()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");
        (await site.PostAsync(New, ("CategoryId", $"{tables.Id}"), ("Code", "FD-X1"), ("Name.El", "Νέο"))).Dispose();
        var draft = await ProductAsync(site, "FD-X1");
        await site.ChangeAsync(async db => (await db.Products.SingleAsync(p => p.Id == draft.Id, Cancel)).Photos.Add(new() { Path = PhotoPath }));

        using var response = await site.PostAsync(Edit(draft), Form(draft,
            ("Name.En", "Brand New Table"), ("Summary.El", "Δρυς"), ("Summary.En", "Oak"), ("Price", "1.250"),
            ("CategoryTypeId", $"{tables.Types[0].Id}"), ("Status", "Visible")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = await ProductAsync(site, "FD-X1");
        Assert.Equal("brand-new-table", saved.Slug);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), saved.AddedOn);
        Assert.Contains("Brand New Table", await site.GetAsync("/en/category/tables"));
        Assert.Contains("1,250", await site.GetAsync("/en/product/brand-new-table"));
    }

    [Fact]
    public async Task Incomplete_product_cannot_be_shown()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");
        (await site.PostAsync(New, ("CategoryId", $"{tables.Id}"), ("Code", "FD-X1"), ("Name.El", "Νέο"))).Dispose();
        var draft = await ProductAsync(site, "FD-X1");

        using var response = await site.PostAsync(Edit(draft), Form(draft,
            ("Name.El", "Άλλο όνομα"), ("Description.El", "Μόνο ελληνικά"), ("Price", "δέκα"), ("Status", "Visible"),
            ("Specifications.Index", "n1"), ("Specifications[n1].Label.El", "Ύψος"),
            ("Specifications.Index", "n2"), ("Specifications[n2].Label.El", " ")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await BackofficeSite.ReadAsync(response);
        Assert.Equal(
            ["CategoryTypeId", "Description.En", "Name.En", "Photos", "Price",
             "Specifications[0].Label.En", "Specifications[0].Value.El", "Specifications[0].Value.En", "Summary.El", "Summary.En"],
            BackofficeSite.FieldsWithErrors(page).Order(StringComparer.Ordinal));
        Assert.Contains("value=\"Άλλο όνομα\"", page);
        Assert.Contains("value=\"δέκα\"", page);
        Assert.Contains("value=\"Ύψος\"", page);
        Assert.Equal("Νέο", (await ProductAsync(site, "FD-X1")).Name.El);
    }

    [Fact]
    public async Task Shown_product_cannot_be_saved_incomplete()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var response = await site.PostAsync(Edit(product), Form(product, ("Name.En", ""), ("PriceMax", "10")));

        Assert.Equal(["Name.En", "PriceMax"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(response)));
        Assert.Equal(product.Name, (await ProductAsync(site, "FD-S051")).Name);
    }

    [Fact]
    public async Task Saving_without_changes_changes_nothing()
    {
        await using var site = await StartAsync();
        var before = await ProductAsync(site, "FD-S051");
        var page = await site.GetAsync("/product/" + before.Slug);

        using var response = await site.PostAsync(Edit(before), Form(before));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(page, await site.GetAsync("/product/" + before.Slug));
    }

    [Fact]
    public async Task Renamed_product_keeps_its_address()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var response = await site.PostAsync(Edit(product), Form(product, ("Name.En", "Renamed Table")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Renamed Table", await site.GetAsync("/en/product/" + product.Slug));
    }

    [Fact]
    public async Task Hidden_and_shown_again_keeps_address_and_date()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");

        using var hidden = await site.PostAsync(Edit(product), Form(product, ("Status", "Hidden")));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/product/" + product.Slug));
        using var soldOut = await site.PostAsync(Edit(product), Form(product, ("Status", "SoldOut")));

        Assert.Contains("Εξαντλήθηκε", await site.GetAsync("/product/" + product.Slug));
        var saved = await ProductAsync(site, "FD-S051");
        Assert.Equal((product.Slug, product.AddedOn), (saved.Slug, saved.AddedOn));
    }

    [Fact]
    public async Task Code_must_be_unique()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");

        using var response = await site.PostAsync(New, ("CategoryId", $"{tables.Id}"), ("Code", "fd-s051"), ("Name.El", "Νέο"));

        Assert.Equal(["Code"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(response)));
    }

    [Fact]
    public async Task Code_taken_at_the_last_moment_is_refused_too()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");
        (string, string)[] form = [("CategoryId", $"{tables.Id}"), ("Code", "FD-X1"), ("Name.El", "Νέο")];

        // Pressing Save twice sends the same form twice at the same time.
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => site.PostAsync(New, form)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Redirect);
        Assert.All(responses, r => Assert.True(r.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.OK, $"{r.StatusCode}"));
        foreach (var response in responses) response.Dispose();
    }

    [Fact]
    public async Task Type_must_belong_to_the_category()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        var benches = await CategoryAsync(site, "benches");

        using var foreignType = await site.PostAsync(Edit(product), Form(product, ("CategoryTypeId", $"{benches.Types[0].Id}")));
        using var movedWithOldType = await site.PostAsync(Edit(product), Form(product, ("CategoryId", $"{benches.Id}"), ("Status", "Hidden")));
        using var noSuchCategory = await site.PostAsync(Edit(product), Form(product, ("CategoryId", "9999")));

        Assert.Equal(["CategoryTypeId"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(foreignType)));
        Assert.Equal(["CategoryTypeId"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(movedWithOldType)));
        Assert.Equal(["CategoryId"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(noSuchCategory)));
        Assert.Equal(product.CategoryId, (await ProductAsync(site, "FD-S051")).CategoryId);
    }

    [Fact]
    public async Task Moved_product_goes_last_in_its_new_category()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        var benches = await CategoryAsync(site, "benches");
        await using var db = site.CreateContext();
        var last = await db.Products.Where(p => p.CategoryId == benches.Id).MaxAsync(p => p.Position, Cancel);

        using var response = await site.PostAsync(Edit(product),
            Form(product, ("CategoryId", $"{benches.Id}"), ("CategoryTypeId", $"{benches.Types[0].Id}")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(last + 1, (await ProductAsync(site, "FD-S051")).Position);
        Assert.Contains(product.Name.En, await site.GetAsync("/en/category/benches"));
    }

    [Fact]
    public async Task Options_and_sizes_are_saved()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        await using var db = site.CreateContext();
        var top = await db.OptionGroups.Include(g => g.Materials).SingleAsync(g => g.Name.En == "Top", Cancel);
        int Material(string name) => top.Materials.Single(m => m.Name.En == name).Id;

        // Glass is preselected but not offered, so the first one that is offered takes its place.
        using var response = await site.PostAsync(Edit(product), Form(product,
            ("MaterialIds", $"{Material("Marble")}"), ("MaterialIds", $"{Material("Walnut")}"), ($"SelectedMaterialIds[{top.Id}]", $"{Material("Glass")}"),
            ("Sizes.Index", "n1"), ("Sizes[n1].Key", "n1"), ("Sizes[n1].Label", "120 × 60 cm"),
            ("Sizes.Index", "n2"), ("Sizes[n2].Key", "n2"), ("Sizes[n2].Label", "140 × 70 cm"), ("SelectedSize", "n2")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = await ProductAsync(site, "FD-S051");
        Assert.Equal([("Walnut", true), ("Marble", false)],
            saved.Materials.OrderBy(m => m.Material.Position).Select(m => (m.Material.Name.En, m.IsSelected)));
        Assert.Equal([("120 × 60 cm", false), ("140 × 70 cm", true)], saved.Sizes.Select(s => (s.Label, s.IsSelected)));
        var page = await site.GetAsync("/en/product/" + product.Slug);
        Assert.Contains("<span class=\"muted small\">Walnut</span>", page);
        Assert.Contains("<span class=\"muted small\">140 × 70 cm</span>", page);

        // Taking one away and choosing the other keeps the rest.
        using var second = await site.PostAsync(Edit(product), Form(saved, ("MaterialIds", $"{Material("Marble")}")));
        Assert.Equal([("Marble", true)], (await ProductAsync(site, "FD-S051")).Materials.Select(m => (m.Material.Name.En, m.IsSelected)));
    }

    [Fact]
    public async Task Deleted_product_is_gone_with_its_photos()
    {
        await using var site = await StartAsync();
        var product = await ProductAsync(site, "FD-S051");
        var name = Guid.NewGuid().ToString("N");
        string[] files = [Path.Combine(site.MediaFolder, name + "-600.jpg"), Path.Combine(site.MediaFolder, name + "-1200.jpg")];
        foreach (var file in files) await File.WriteAllBytesAsync(file, TestPhotos.Plain(900, 1200), Cancel);
        await site.ChangeAsync(async db => (await db.Products.SingleAsync(p => p.Id == product.Id, Cancel)).Photos.Add(new() { Path = "~/media/" + name, Position = 9 }));

        using var response = await site.PostFromAsync(Edit(product), Edit(product) + "?handler=Delete");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.All(files, file => Assert.False(File.Exists(file)));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/product/" + product.Slug));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync(Edit(product)));
        Assert.Equal(HttpStatusCode.OK, await site.StatusAsync("/images/products/fd-s051/1-600.jpg"));
    }

    [Fact]
    public async Task List_filters_by_category_and_status()
    {
        await using var site = await StartAsync();
        var benches = await CategoryAsync(site, "benches");
        await site.ChangeAsync(db => db.Categories.Where(c => c.Id == benches.Id).ExecuteUpdateAsync(set => set.SetProperty(c => c.IsVisible, false), Cancel));

        var all = await site.GetAsync(List);
        var hiddenBenches = await site.GetAsync($"{List}?category={benches.Id}&status=Hidden");
        var visibleBenches = await site.GetAsync($"{List}?category={benches.Id}&status=Visible");
        var visible = await site.GetAsync($"{List}?status=Visible");

        Assert.Equal(52, CountRows(all));
        await using var db = site.CreateContext();
        Assert.Equal(await db.Products.CountAsync(p => p.CategoryId == benches.Id, Cancel), CountRows(hiddenBenches));
        Assert.Contains("κρυφή κατηγορία", hiddenBenches);
        Assert.Equal(0, CountRows(visibleBenches));
        Assert.Equal(7, CountRows(visible));
        Assert.Contains("FD-S051", visible);
    }

    [Fact]
    public async Task Reordering_changes_the_popular_order()
    {
        await using var site = await StartAsync();
        var tables = await CategoryAsync(site, "tables");
        await using var db = site.CreateContext();
        var shown = await db.Products.Where(p => p.CategoryId == tables.Id && p.Status == ProductStatus.Visible).OrderBy(p => p.Position).ToListAsync(Cancel);

        using var response = await site.PostFromAsync($"{List}?category={tables.Id}", List + "?handler=Reorder",
            [("category", $"{tables.Id}"), .. shown.AsEnumerable().Reverse().Select(p => ("ids", $"{p.Id}"))]);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var page = await site.GetAsync("/en/category/tables");
        page = page[page.IndexOf("<main", StringComparison.Ordinal)..];
        Assert.True(page.IndexOf(shown[^1].Name.En, StringComparison.Ordinal) < page.IndexOf(shown[0].Name.En, StringComparison.Ordinal));
        // Only a full list of one category can be put in order.
        Assert.Contains("data-reorder>", await site.GetAsync($"{List}?category={tables.Id}"));
        Assert.DoesNotContain("data-reorder>", await site.GetAsync(List));
        Assert.DoesNotContain("data-reorder>", await site.GetAsync($"{List}?category={tables.Id}&status=Visible"));
    }

    [Fact]
    public async Task Without_categories_the_form_says_what_to_do()
    {
        await using var site = await StartAsync();
        await site.ChangeAsync(async db =>
        {
            await db.Products.ExecuteDeleteAsync(Cancel);
            await db.Categories.ExecuteDeleteAsync(Cancel);
        });

        Assert.Contains("πρώτα μια κατηγορία", await site.GetAsync(New));
        Assert.Contains("Δεν υπάρχουν προϊόντα", await site.GetAsync(List));
    }

    private async Task<BackofficeSite> StartAsync()
    {
        var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();
        return site;
    }

    private static int CountRows(string page) => page.Split("<li class=\"bo-item\"").Length - 1;

    private static string Edit(ProductEntity product) => $"{New}/{product.Id}";

    private static async Task<CategoryEntity> CategoryAsync(BackofficeSite site, string slug)
    {
        await using var db = site.CreateContext();
        return await db.Categories.AsNoTracking().Include(c => c.Types.OrderBy(t => t.Position)).SingleAsync(c => c.Slug == slug, Cancel);
    }

    private static async Task<ProductEntity> ProductAsync(BackofficeSite site, string code)
    {
        await using var db = site.CreateContext();
        return await db.Products.AsNoTracking().AsSplitQuery()
            .Include(p => p.Specifications.OrderBy(s => s.Position)).Include(p => p.Sizes.OrderBy(s => s.Position))
            .Include(p => p.Materials).ThenInclude(m => m.Material).Include(p => p.Photos)
            .SingleAsync(p => p.Code == code, Cancel);
    }

    /// <summary>The form as the page shows it for this product; a changed field replaces all fields of that name.</summary>
    private static (string, string)[] Form(ProductEntity product, params (string Name, string Value)[] changes)
    {
        List<(string Name, string Value)> fields =
        [
            ("Code", product.Code), ("Status", $"{product.Status}"), ("CategoryId", $"{product.CategoryId}"), ("CategoryTypeId", $"{product.CategoryTypeId}"),
            ("Price", $"{product.Price}"), ("PriceMax", $"{product.PriceMax}"),
            ("Name.El", product.Name.El), ("Name.En", product.Name.En),
            ("Summary.El", product.Summary.El), ("Summary.En", product.Summary.En),
            ("Description.El", product.Description.El), ("Description.En", product.Description.En),
            .. product.Specifications.SelectMany((s, i) => new[]
            {
                ("Specifications.Index", $"{i}"), ($"Specifications[{i}].Label.El", s.Label.El), ($"Specifications[{i}].Label.En", s.Label.En),
                ($"Specifications[{i}].Value.El", s.Value.El), ($"Specifications[{i}].Value.En", s.Value.En),
            }),
            .. product.Materials.Select(m => ("MaterialIds", $"{m.MaterialId}")),
            .. product.Materials.Where(m => m.IsSelected).Select(m => ($"SelectedMaterialIds[{m.Material.OptionGroupId}]", $"{m.MaterialId}")),
            .. product.Sizes.SelectMany((s, i) => new[] { ("Sizes.Index", $"{i}"), ($"Sizes[{i}].Key", $"{i}"), ($"Sizes[{i}].Label", s.Label) }),
            .. product.Sizes.Index().Where(s => s.Item.IsSelected).Select(s => ("SelectedSize", $"{s.Index}")),
        ];
        return [.. fields.Where(f => !changes.Any(c => c.Name == f.Name)), .. changes];
    }
}
