using System.Net;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class MaterialsTests(AppHostFixture fixture)
{
    private const string New = "/backoffice/materials/edit";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_shows_groups_and_their_materials()
    {
        await using var site = await StartAsync();

        var page = await site.GetAsync("/backoffice/materials");

        Assert.Contains("Επιφάνεια", page);
        Assert.Contains("Ματ μαύρο", page);
        Assert.Contains("background:#5C3D29", page);
    }

    [Fact]
    public async Task Renamed_material_changes_on_every_product()
    {
        await using var site = await StartAsync();
        await site.ChangeAsync(db => db.Products.Where(p => p.Code.StartsWith("FD-T"))
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ProductStatus.Visible), Cancel));
        var top = await TopAsync(site);

        using var response = await site.PostAsync(Edit(top), Form(top, oak: "Light oak"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Αποθηκεύτηκε", await site.GetAsync("/backoffice/materials"));
        Assert.Contains("Light oak", await site.GetAsync("/en/product/ferro-dining-table-180"));
        Assert.Contains("Light oak", await site.GetAsync("/en/product/ferro-dining-table-220"));
    }

    [Fact]
    public async Task New_material_is_added_where_it_was_placed()
    {
        await using var site = await StartAsync();
        var top = await TopAsync(site);

        // Added rows have an index of their own, not a number in sequence.
        using var response = await site.PostAsync(Edit(top),
            [.. Form(top), .. Row("n17", 0, "Φλαμουριά", "Linden", "#ccbb99")]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(["Oak", "Walnut", "Marble", "Glass", "Linden"], (await TopAsync(site)).Materials.Select(m => m.Name.En));
    }

    [Fact]
    public async Task Materials_keep_the_order_of_the_form()
    {
        await using var site = await StartAsync();
        var top = await TopAsync(site);
        var rows = top.Materials.AsEnumerable().Reverse().SelectMany((m, i) => Row($"{i}", m.Id, m.Name.El, m.Name.En, m.Colour));

        using var response = await site.PostAsync(Edit(top), [("Name.El", "Επιφάνεια"), ("Name.En", "Top"), .. rows]);

        Assert.Equal(["Glass", "Marble", "Walnut", "Oak"], (await TopAsync(site)).Materials.Select(m => m.Name.En));
    }

    [Fact]
    public async Task New_group_can_be_created()
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New,
            [("Name.El", " Ύφασμα "), ("Name.En", "Fabric"), .. Row("n1", 0, "Λινό", "Linen", "#ddd8cc")]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var db = site.CreateContext();
        var last = await db.OptionGroups.Include(g => g.Materials).OrderBy(g => g.Position).LastAsync(Cancel);
        Assert.Equal(new Text("Ύφασμα", "Fabric"), last.Name);
        Assert.Equal("#ddd8cc", Assert.Single(last.Materials).Colour);
    }

    [Fact]
    public async Task Material_needs_both_languages_and_a_colour()
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New,
            [("Name.El", "Ύφασμα"), ("Name.En", ""), .. Row("n1", 0, "Λινό", "", ""), .. Row("n2", 0, "Μαλλί", "Wool", "#ddd8cc")]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await BackofficeSite.ReadAsync(response);
        Assert.Equal(["Name.En", "Materials[0].Name.En", "Materials[0].Colour"], BackofficeSite.FieldsWithErrors(page));
        Assert.Contains("value=\"Λινό\"", page);
        Assert.Contains("value=\"Μαλλί\"", page);
        await using var db = site.CreateContext();
        Assert.Equal(2, await db.OptionGroups.CountAsync(Cancel));
    }

    [Theory]
    [InlineData("red;background:url(x)")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    public async Task Colour_must_be_a_hex_value(string colour)
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New,
            [("Name.El", "Ύφασμα"), ("Name.En", "Fabric"), .. Row("n1", 0, "Λινό", "Linen", colour)]);

        Assert.Equal(["Materials[0].Colour"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(response)));
    }

    [Fact]
    public async Task Too_long_a_name_is_refused()
    {
        await using var site = await StartAsync();

        using var response = await site.PostAsync(New, ("Name.El", new string('α', 101)), ("Name.En", "Fabric"));

        Assert.Equal(["Name.El"], BackofficeSite.FieldsWithErrors(await BackofficeSite.ReadAsync(response)));
    }

    [Fact]
    public async Task Material_in_use_cannot_be_deleted()
    {
        await using var site = await StartAsync();
        var top = await TopAsync(site);
        var oak = top.Materials[0];

        using var response = await site.PostAsync(Edit(top), Form(top, skip: oak));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await BackofficeSite.ReadAsync(response);
        Assert.Contains("«Δρυς»", page);
        Assert.Contains("FD-C120", page);
        Assert.Contains("value=\"Oak\"", page);
        Assert.Equal(4, (await TopAsync(site)).Materials.Count);
    }

    [Fact]
    public async Task Unused_material_and_group_can_be_deleted()
    {
        await using var site = await StartAsync();
        await site.ChangeAsync(db => db.ProductMaterials.ExecuteDeleteAsync(Cancel));
        var top = await TopAsync(site);

        using var material = await site.PostAsync(Edit(top), Form(top, skip: top.Materials[0]));
        Assert.Equal(["Walnut", "Marble", "Glass"], (await TopAsync(site)).Materials.Select(m => m.Name.En));
        using var group = await site.PostFromAsync(Edit(top), Edit(top) + "?handler=Delete");

        Assert.Equal(HttpStatusCode.Redirect, group.StatusCode);
        await using var db = site.CreateContext();
        Assert.Equal("Base finish", (await db.OptionGroups.SingleAsync(Cancel)).Name.En);
    }

    [Fact]
    public async Task Option_group_in_use_cannot_be_deleted()
    {
        await using var site = await StartAsync();
        var top = await TopAsync(site);

        using var response = await site.PostFromAsync(Edit(top), Edit(top) + "?handler=Delete");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("FD-C120", await BackofficeSite.ReadAsync(response));
        Assert.Equal(4, (await TopAsync(site)).Materials.Count);
    }

    [Fact]
    public async Task Preselected_material_is_right_when_names_have_no_latin_letters()
    {
        await using var site = await StartAsync();

        await site.ChangeAsync(async db =>
        {
            foreach (var material in await db.Materials.ToListAsync(Cancel)) material.Name = new Text(material.Name.El, material.Name.El);
            await db.Products.Where(p => p.Code == "FD-T220").ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ProductStatus.Visible), Cancel);
        });

        Assert.Contains("<span class=\"muted small\">Καρυδιά</span>", await site.GetAsync("/product/ferro-dining-table-220"));
    }

    [Fact]
    public async Task Missing_group_gives_404()
    {
        await using var site = await StartAsync();

        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync(New + "/9999"));
    }

    private async Task<BackofficeSite> StartAsync()
    {
        var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();
        return site;
    }

    private static async Task<OptionGroupEntity> TopAsync(BackofficeSite site)
    {
        await using var db = site.CreateContext();
        return await db.OptionGroups.AsNoTracking().Include(g => g.Materials.OrderBy(m => m.Position)).SingleAsync(g => g.Name.En == "Top", Cancel);
    }

    private static string Edit(OptionGroupEntity group) => $"{New}/{group.Id}";

    private static (string, string)[] Form(OptionGroupEntity group, string oak = "Oak", MaterialEntity? skip = null) =>
    [
        ("Name.El", group.Name.El), ("Name.En", group.Name.En),
        .. group.Materials.Where(m => m != skip)
            .SelectMany((m, i) => Row($"{i}", m.Id, m.Name.El, m.Name.En == "Oak" ? oak : m.Name.En, m.Colour)),
    ];

    private static (string, string)[] Row(string index, int id, string el, string en, string colour) =>
    [
        ("Materials.Index", index), ($"Materials[{index}].Id", $"{id}"),
        ($"Materials[{index}].Name.El", el), ($"Materials[{index}].Name.En", en), ($"Materials[{index}].Colour", colour),
    ];
}
