namespace FerroDesign.Web.Catalog;

public enum ProductSort
{
    Popular,
    Newest,
    PriceAscending,
    PriceDescending,
}

/// <summary>
/// Read access to categories and products. The in-memory version holds sample data;
/// a database-backed version can replace it later without changing the pages.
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
