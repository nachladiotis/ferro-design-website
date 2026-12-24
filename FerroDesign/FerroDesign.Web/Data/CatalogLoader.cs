using FerroDesign.Web.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Data;

/// <summary>Reads the whole catalog from the database into the form the pages use.</summary>
public static class CatalogLoader
{
    public static async Task<CatalogSnapshot> LoadAsync(SiteDbContext db, CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Types)
            .Include(c => c.Products).ThenInclude(p => p.Type)
            .Include(c => c.Products).ThenInclude(p => p.Photos)
            .Include(c => c.Products).ThenInclude(p => p.Specifications)
            .Include(c => c.Products).ThenInclude(p => p.Sizes)
            .Include(c => c.Products).ThenInclude(p => p.Materials).ThenInclude(m => m.Material).ThenInclude(m => m.Group)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        return new CatalogSnapshot(
            categories.Select(ToCategory).ToList(),
            categories.SelectMany(c => c.Products.OrderBy(p => p.Position).Select(p => ToProduct(p, c.Slug))).ToList());
    }

    private static Category ToCategory(CategoryEntity category) => new(
        category.Slug,
        category.Name,
        category.Intro,
        category.PhotoNote,
        category.Types.OrderBy(t => t.Position).Select(t => t.Name).ToList());

    private static Product ToProduct(ProductEntity product, string categorySlug) => new()
    {
        Slug = product.Slug,
        Code = product.Code,
        Name = product.Name,
        CategorySlug = categorySlug,
        Subcategory = product.Type.Key,
        Summary = product.Summary,
        Price = product.Price,
        PriceMax = product.PriceMax,
        Description = product.Description is { El: "", En: "" } ? null : product.Description,
        Specifications = product.Specifications.OrderBy(s => s.Position).Select(s => new Specification(s.Label, s.Value)).ToList(),
        Options = [.. MaterialOptions(product), .. SizeOptions(product)],
        Photos = product.Photos.OrderBy(p => p.Position).Select(p => new Photo(p.Path)).ToList(),
        Popularity = product.Position,
        AddedOn = product.AddedOn,
    };

    private static IEnumerable<OptionGroup> MaterialOptions(ProductEntity product) =>
        product.Materials
            .GroupBy(m => m.Material.OptionGroupId)
            .Select(g => (Group: g.First().Material.Group, Offered: g.OrderBy(m => m.Material.Position).ToList()))
            .OrderBy(g => g.Group.Position)
            .Select(g => new OptionGroup(
                g.Group.Name,
                g.Offered.Select(m => new OptionChoice(m.Material.Name, m.Material.Colour)).ToList(),
                (g.Offered.Find(m => m.IsSelected) ?? g.Offered[0]).Material.Name.Key));

    private static IEnumerable<OptionGroup> SizeOptions(ProductEntity product)
    {
        var sizes = product.Sizes.OrderBy(s => s.Position).ToList();
        if (sizes.Count == 0)
        {
            return [];
        }

        var selected = sizes.Find(s => s.IsSelected) ?? sizes[0];
        return
        [
            new OptionGroup(
                OptionGroup.SizeName,
                sizes.Select(s => new OptionChoice(new Text(s.Label, s.Label))).ToList(),
                new Text(selected.Label, selected.Label).Key),
        ];
    }
}
