using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages.Backoffice;

/// <summary>The backoffice opens on the products.</summary>
public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Backoffice/Products/Index");
}
