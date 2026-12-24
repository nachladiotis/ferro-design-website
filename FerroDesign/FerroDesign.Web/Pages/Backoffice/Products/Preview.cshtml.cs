using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages.Backoffice.Products;

/// <summary>The saved product on the real product page, whatever its status. In English with "?lang=en".</summary>
public class PreviewModel(SiteDbContext db, ICatalog catalog) : PageModel
{
    public int Id { get; private set; }

    public ProductStatus Status { get; private set; }

    public ProductView View { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (await CatalogLoader.LoadProductAsync(db, id, cancellationToken) is not { } found)
        {
            return NotFound();
        }

        Id = id;
        Status = found.Status;
        View = new ProductView(found.Product, found.Category, catalog.Related(found.Product, 4));
        return Page();
    }
}
