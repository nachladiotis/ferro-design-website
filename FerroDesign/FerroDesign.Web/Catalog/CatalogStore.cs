namespace FerroDesign.Web.Catalog;

/// <summary>
/// The catalog the pages read. Holds a <see cref="CatalogSnapshot"/> in memory, so pages stay fast and
/// keep working if the database goes down. <see cref="Replace"/> swaps in a newer one in a single step.
/// </summary>
public sealed class CatalogStore : ICatalog
{
    private volatile CatalogSnapshot _current = CatalogSnapshot.Empty;

    public CatalogSnapshot Current => _current;

    public void Replace(CatalogSnapshot snapshot) => _current = snapshot;

    public IReadOnlyList<Category> Categories => _current.Categories;

    public Category? FindCategory(string slug) => _current.FindCategory(slug);

    public Product? FindProduct(string slug) => _current.FindProduct(slug);

    public int CountProducts(string categorySlug) => _current.CountProducts(categorySlug);

    public IReadOnlyList<Product> ProductsIn(string categorySlug, string? subcategory, ProductSort sort) =>
        _current.ProductsIn(categorySlug, subcategory, sort);

    public IReadOnlyList<Product> Featured() => _current.Featured();

    public IReadOnlyList<Product> Related(Product product, int count) => _current.Related(product, count);
}
