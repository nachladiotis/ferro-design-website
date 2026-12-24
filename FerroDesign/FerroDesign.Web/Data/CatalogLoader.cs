using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Data;

/// <summary>
/// Reads the catalog from the database into the form the pages use, leaving out everything visitors must
/// not see: hidden products, hidden categories, and categories with nothing to show.
/// </summary>
public static class CatalogLoader
{
    public static async Task<CatalogSnapshot> LoadAsync(SiteDbContext db, CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .AsSplitQuery()
            .Where(c => c.IsVisible && c.Slug != null)
            .Include(c => c.Types)
            .Include(c => c.Products.Where(p => p.Status != ProductStatus.Hidden && p.Slug != null && p.CategoryTypeId != null && p.Price != null)).ThenInclude(p => p.Type)
            .Include(c => c.Products).ThenInclude(p => p.Photos)
            .Include(c => c.Products).ThenInclude(p => p.Specifications)
            .Include(c => c.Products).ThenInclude(p => p.Sizes)
            .Include(c => c.Products).ThenInclude(p => p.Materials).ThenInclude(m => m.Material).ThenInclude(m => m.Group)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        var shown = categories
            .Where(c => c.Products.Count > 0 && PublishingRules.Check(c).Count == 0)
            .Select(c => (Category: c, Products: c.Products.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => ToProduct(p, c.Slug!)).ToList()))
            .ToList();
        return new CatalogSnapshot(
            shown.Select(s => ToCategory(s.Category, s.Products)).ToList(),
            shown.SelectMany(s => s.Products).ToList());
    }

    /// <summary>One product as its page would show it, whatever its status. Used by the preview; what is missing stays empty.</summary>
    /// <returns>Null when there is no such product.</returns>
    public static async Task<(Product Product, Category Category, ProductStatus Status)?> LoadProductAsync(SiteDbContext db, int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories
            .AsNoTracking()
            .AsSplitQuery()
            .Where(c => c.Products.Any(p => p.Id == id))
            .Include(c => c.Types)
            .Include(c => c.Products.Where(p => p.Id == id)).ThenInclude(p => p.Type)
            .Include(c => c.Products).ThenInclude(p => p.Photos)
            .Include(c => c.Products).ThenInclude(p => p.Specifications)
            .Include(c => c.Products).ThenInclude(p => p.Sizes)
            .Include(c => c.Products).ThenInclude(p => p.Materials).ThenInclude(m => m.Material).ThenInclude(m => m.Group)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (category is null)
        {
            return null;
        }

        var product = ToProduct(category.Products[0], category.Slug ?? "");
        return (product, ToCategory(category, [product]), category.Products[0].Status);
    }

    private static Category ToCategory(CategoryEntity category, IEnumerable<Product> products) => new(
        category.Slug ?? "",
        category.Name,
        category.Intro,
        category.Types.OrderBy(t => t.Position).ThenBy(t => t.Id).Select(t => new CategoryType(t.Key, t.Name)).ToList(),
        category.PhotoPath is { } path ? new Photo(path) : products.SelectMany(p => p.Photos).FirstOrDefault());

    private static Product ToProduct(ProductEntity product, string categorySlug) => new()
    {
        Slug = product.Slug ?? "",
        Code = product.Code,
        Name = product.Name,
        CategorySlug = categorySlug,
        Subcategory = product.Type?.Key ?? "",
        IsSoldOut = product.Status == ProductStatus.SoldOut,
        Summary = product.Summary,
        Price = product.Price ?? 0,
        PriceMax = product.PriceMax,
        Description = product.Description is { El: "", En: "" } ? null : product.Description,
        Specifications = product.Specifications.OrderBy(s => s.Position).Select(s => new Specification(s.Label, s.Value)).ToList(),
        Options = [.. MaterialOptions(product), .. SizeOptions(product)],
        Photos = product.Photos.OrderBy(p => p.Position).Select(p => new Photo(p.Path)).ToList(),
        Popularity = product.Position,
        AddedOn = product.AddedOn ?? DateOnly.MinValue,
    };

    private static IEnumerable<OptionGroup> MaterialOptions(ProductEntity product) =>
        product.Materials
            .GroupBy(m => m.Material.OptionGroupId)
            .Select(g => (Group: g.First().Material.Group, Offered: g.OrderBy(m => m.Material.Position).ToList()))
            .OrderBy(g => g.Group.Position)
            .Select(g => Choice(
                g.Group.Name,
                g.Offered.Select(m => new OptionChoice(m.Material.Name, m.Material.Colour)).ToList(),
                g.Offered.FindIndex(m => m.IsSelected)));

    private static IEnumerable<OptionGroup> SizeOptions(ProductEntity product)
    {
        var sizes = product.Sizes.OrderBy(s => s.Position).ToList();
        return sizes.Count == 0
            ? []
            : [Choice(OptionGroup.SizeName, sizes.Select(s => new OptionChoice(new Text(s.Label, s.Label))).ToList(), sizes.FindIndex(s => s.IsSelected))];
    }

    /// <param name="selected">-1 when none is marked; the first is then selected.</param>
    private static OptionGroup Choice(Text name, List<OptionChoice> choices, int selected) =>
        new(name, choices, choices[Math.Max(selected, 0)]);
}
