using FerroDesign.Web.Catalog;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages;

public class IndexModel(ICatalog catalog) : PageModel
{
    public IReadOnlyList<Category> Categories => catalog.Categories;

    public IReadOnlyList<Product> Featured { get; private set; } = [];

    public int CountProducts(string slug) => catalog.CountProducts(slug);

    public void OnGet() => Featured = catalog.Featured();
}
