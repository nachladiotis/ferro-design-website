namespace FerroDesign.Web.Catalog;

public enum ProductSort
{
    Popular,
    Newest,
    PriceAscending,
    PriceDescending,
}

/// <summary>
/// Read access to categories and products for the public pages. Synchronous because it is always
/// answered from memory, see <see cref="CatalogStore"/>.
/// </summary>
public interface ICatalog
{
    IReadOnlyList<Category> Categories { get; }

    Category? FindCategory(string slug);

    Product? FindProduct(string slug);

    int CountProducts(string categorySlug);

    /// <summary>Products of one category only, optionally narrowed to a subcategory.</summary>
    IReadOnlyList<Product> ProductsIn(string categorySlug, string? subcategory, ProductSort sort);

    IReadOnlyList<Product> Featured();

    IReadOnlyList<Product> Related(Product product, int count);
}
