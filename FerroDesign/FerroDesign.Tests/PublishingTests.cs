using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;

namespace FerroDesign.Tests;

public class PublishingTests
{
    [Theory]
    [InlineData("Z Side Table", "z-side-table")]
    [InlineData("Oak & Steel Bench 180", "oak-steel-bench-180")]
    [InlineData("Café Table", "cafe-table")]
    public void Address_comes_from_the_english_name(string name, string expected) =>
        Assert.Equal(expected, Addresses.Create(name, "FD-1", new HashSet<string>()));

    [Fact]
    public void Taken_address_gets_a_number()
    {
        Assert.Equal("z-side-table-2", Addresses.Create("Z Side Table", "FD-1", new HashSet<string> { "z-side-table" }));
        Assert.Equal("z-side-table-3", Addresses.Create("Z Side Table", "FD-1", new HashSet<string> { "z-side-table", "z-side-table-2" }));
    }

    [Theory]
    [InlineData("FD-S051", "fd-s051")]
    [InlineData("ΤΡ", "item")]
    public void Name_without_latin_letters_uses_the_code(string code, string expected) =>
        Assert.Equal(expected, Addresses.Create("Τραπέζι", code, new HashSet<string>()));

    [Fact]
    public void Complete_product_can_be_shown()
    {
        Assert.Empty(PublishingRules.Check(Complete()));

        var product = Complete();
        product.Description = new Text("", "");
        product.Specifications.Clear();
        Assert.Empty(PublishingRules.Check(product));
    }

    [Theory]
    [InlineData("Name.El")]
    [InlineData("Name.En")]
    [InlineData("Summary.El")]
    [InlineData("Summary.En")]
    [InlineData("CategoryTypeId")]
    [InlineData("Price")]
    [InlineData("Photos")]
    [InlineData("Description.El")]
    [InlineData("Description.En")]
    [InlineData("Specifications[1].Label.En")]
    [InlineData("Specifications[1].Value.El")]
    [InlineData("Sizes[0].Label")]
    public void Missing_part_stops_publishing(string field)
    {
        var product = Complete();
        switch (field)
        {
            case "Name.El": product.Name = new Text("", "Table"); break;
            case "Name.En": product.Name = new Text("Τραπέζι", " "); break;
            case "Summary.El": product.Summary = new Text("", "Oak"); break;
            case "Summary.En": product.Summary = new Text("Δρυς", ""); break;
            case "CategoryTypeId": product.CategoryTypeId = null; break;
            case "Price": product.Price = null; break;
            case "Photos": product.Photos.Clear(); break;
            case "Description.El": product.Description = new Text("", "Text"); break;
            case "Description.En": product.Description = new Text("Κείμενο", ""); break;
            case "Specifications[1].Label.En": product.Specifications[1].Label = new Text("Βάρος", ""); break;
            case "Specifications[1].Value.El": product.Specifications[1].Value = new Text("", "5 kg"); break;
            case "Sizes[0].Label": product.Sizes[0].Label = ""; break;
        }

        Assert.Equal([field], PublishingRules.Check(product).Select(p => p.Field));
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(99, false)]
    [InlineData(101, true)]
    public void Highest_price_must_be_above_the_price(int highest, bool allowed)
    {
        var product = Complete();
        product.PriceMax = highest;

        Assert.Equal(allowed ? [] : ["PriceMax"], PublishingRules.Check(product).Select(p => p.Field));
    }

    [Fact]
    public void Category_needs_both_languages()
    {
        var category = new CategoryEntity { Name = new Text("Τραπέζια", ""), Intro = new Text("", "Intro") };

        Assert.Equal(["Name.En", "Intro.El"], PublishingRules.Check(category).Select(p => p.Field));
    }

    [Fact]
    public void Sample_catalog_still_shows_everything()
    {
        var sample = InMemoryCatalog.CreateSample();

        Assert.Equal(52, sample.Products.Count);
        Assert.Equal(7, sample.Categories.Count);
        Assert.Equal("~/images/products/fd-s051/1", sample.FindCategory("tables")?.Cover?.Path);
        Assert.Null(sample.FindCategory("benches")?.Cover);
    }

    private static ProductEntity Complete()
    {
        var product = new ProductEntity
        {
            Code = "FD-1",
            Name = new Text("Τραπέζι", "Table"),
            Summary = new Text("Δρυς", "Oak"),
            Description = new Text("Κείμενο", "Text"),
            CategoryTypeId = 1,
            Price = 100,
        };
        product.Photos.Add(new ProductPhotoEntity { Path = "~/media/1" });
        product.Specifications.Add(new SpecificationEntity { Label = new Text("Μήκος", "Length"), Value = new Text("1 m", "1 m") });
        product.Specifications.Add(new SpecificationEntity { Label = new Text("Βάρος", "Weight"), Value = new Text("5 kg", "5 kg") });
        product.Sizes.Add(new ProductSizeEntity { Label = "90 cm" });
        return product;
    }
}
