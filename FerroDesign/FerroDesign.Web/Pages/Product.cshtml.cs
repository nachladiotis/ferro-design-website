using FerroDesign.Web.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages;

public class ProductModel(ICatalog catalog) : PageModel
{
    public static readonly IReadOnlyList<string> Angles = ["3/4 view", "Front", "Side", "Top, wood grain", "Weld detail", "In a room"];

    public Product Product { get; private set; } = null!;

    public Category Category { get; private set; } = null!;

    public IReadOnlyList<Product> Related { get; private set; } = [];

    public IActionResult OnGet(string slug)
    {
        var product = catalog.FindProduct(slug);
        var category = product is null ? null : catalog.FindCategory(product.CategorySlug);
        if (product is null || category is null)
        {
            return NotFound();
        }

        Product = product;
        Category = category;
        Related = catalog.Related(product, 4);
        return Page();
    }
}
