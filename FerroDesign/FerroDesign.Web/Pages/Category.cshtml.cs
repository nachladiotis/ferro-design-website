using FerroDesign.Web.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages;

public class CategoryModel(ICatalog catalog) : PageModel
{
    public static readonly IReadOnlyList<(string Value, string Label, ProductSort Sort)> SortOptions =
    [
        ("popular", "Popular", ProductSort.Popular),
        ("newest", "Newest", ProductSort.Newest),
        ("price-asc", "Price, low to high", ProductSort.PriceAscending),
        ("price-desc", "Price, high to low", ProductSort.PriceDescending),
    ];

    public Category Category { get; private set; } = null!;

    public IReadOnlyList<Product> Products { get; private set; } = [];

    /// <summary>Key of the selected subcategory, or null for all.</summary>
    [BindProperty(SupportsGet = true, Name = "type")]
    public string? Type { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Sort { get; set; } = "popular";

    [BindProperty(SupportsGet = true)]
    public int Cols { get; set; } = 3;

    public IActionResult OnGet(string slug)
    {
        var category = catalog.FindCategory(slug);
        if (category is null)
        {
            return NotFound();
        }

        Category = category;
        Type = category.Subcategories.FirstOrDefault(s => s.Key.Equals(Type, StringComparison.OrdinalIgnoreCase))?.Key;

        var sort = SortOptions.FirstOrDefault(o => o.Value == Sort);
        if (sort.Value is null)
        {
            sort = SortOptions[0];
            Sort = sort.Value;
        }

        Cols = Cols == 2 ? 2 : 3;
        Products = catalog.ProductsIn(category.Slug, Type, sort.Sort);
        return Page();
    }

    /// <summary>Route values for a link that keeps the current filters and changes one of them.</summary>
    public Dictionary<string, string> With(string? type = null, int? cols = null, bool clearType = false)
    {
        var values = new Dictionary<string, string> { ["slug"] = Category.Slug };
        if ((clearType ? null : type ?? Type) is { } t) values["type"] = t;
        if (Sort != "popular") values["sort"] = Sort;
        if ((cols ?? Cols) == 2) values["cols"] = "2";
        return values;
    }
}
