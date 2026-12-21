using System.ComponentModel.DataAnnotations;
using FerroDesign.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages;

public class AboutModel : PageModel
{
    [BindProperty]
    public ContactForm Form { get; set; } = new();

    [TempData]
    public string? SentTo { get; set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Sending the message by email is not wired up yet.
        SentTo = Form.Email;
        object? routeValues = Lang.IsEnglish ? new { culture = Lang.English } : null;
        return RedirectToPage(pageName: null, pageHandler: null, routeValues, fragment: "contact");
    }

    /// <remarks>Error messages are keys into SharedResource, so they show in Greek on Greek pages.</remarks>
    public sealed class ContactForm
    {
        [Required(ErrorMessage = "Enter your name.")]
        [StringLength(100, ErrorMessage = "Use up to {1} characters.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Enter your email so we can reply.")]
        [EmailAddress(ErrorMessage = "Enter an email address like name@example.com.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Tell us what you would like us to make.")]
        [StringLength(4000, ErrorMessage = "Use up to {1} characters.")]
        public string Message { get; set; } = "";
    }
}
