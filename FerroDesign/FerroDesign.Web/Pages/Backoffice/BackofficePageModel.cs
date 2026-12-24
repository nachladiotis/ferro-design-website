using FerroDesign.Web.Backoffice;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages.Backoffice;

/// <summary>What the backoffice screens share: messages after saving, and errors next to their fields.</summary>
public abstract class BackofficePageModel : PageModel
{
    /// <summary>Shown once at the top of the next page.</summary>
    [TempData]
    public string? Message { get; set; }

    /// <returns>True when there is nothing to correct, so the form may be saved.</returns>
    protected bool Accept(IEnumerable<Problem> problems)
    {
        foreach (var problem in problems)
        {
            ModelState.AddModelError(problem.Field, problem.Message);
        }

        return ModelState.IsValid;
    }

    /// <summary>Redirects after a change, so that reloading the page does not send the form again.</summary>
    protected IActionResult Done(string page, string message, object? values = null)
    {
        Message = message;
        return RedirectToPage(page, values);
    }
}
