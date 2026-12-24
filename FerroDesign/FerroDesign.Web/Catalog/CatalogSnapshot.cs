namespace FerroDesign.Web.Catalog;

/// <summary>The whole catalog at one moment. Never changes, so many requests can read it at once.</summary>
/// <param name="categories">In menu order.</param>
/// <param name="products">In any order; <see cref="Product.Popularity"/> decides the default order.</param>
public sealed class CatalogSnapshot(IReadOnlyList<Category> categories, IReadOnlyList<Product> products) : ICatalog
{
    private static readonly string[] FeaturedCodes = ["FD-S051", "FD-C110", "FD-C100", "FD-S050"];

    public static CatalogSnapshot Empty { get; } = new([], []);

    public IReadOnlyList<Category> Categories => categories;

    public IReadOnlyList<Product> Products => products;

    public Category? FindCategory(string slug) =>
        categories.FirstOrDefault(c => c.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public Product? FindProduct(string slug) =>
        products.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public int CountProducts(string categorySlug) => products.Count(p => p.CategorySlug == categorySlug);

    public IReadOnlyList<Product> ProductsIn(string categorySlug, string? subcategory, ProductSort sort)
    {
        var query = products.Where(p => p.CategorySlug == categorySlug);
        if (!string.IsNullOrEmpty(subcategory))
        {
            query = query.Where(p => p.Subcategory.Equals(subcategory, StringComparison.OrdinalIgnoreCase));
        }

        query = sort switch
        {
            ProductSort.Newest => query.OrderByDescending(p => p.AddedOn),
            ProductSort.PriceAscending => query.OrderBy(p => p.Price),
            ProductSort.PriceDescending => query.OrderByDescending(p => p.Price),
            _ => query.OrderBy(p => p.Popularity),
        };
        return query.ToList();
    }

    public IReadOnlyList<Product> Featured() =>
        FeaturedCodes
            .Select(code => products.FirstOrDefault(p => p.Code == code))
            .OfType<Product>()
            .ToList();

    public IReadOnlyList<Product> Related(Product product, int count) =>
        products.Where(p => p.CategorySlug == product.CategorySlug && p.Slug != product.Slug)
            .OrderBy(p => p.Popularity)
            .Take(count)
            .ToList();
}
