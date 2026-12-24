using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages.Backoffice;

public class LoginModel(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Συμπληρώστε το email.")]
    public string Email { get; set; } = "";

    [BindProperty, Required(ErrorMessage = "Συμπληρώστε τον κωδικό.")]
    public string Password { get; set; } = "";

    [BindProperty]
    public bool RememberMe { get; set; }

    public IActionResult OnGet(string? returnUrl) =>
        User.Identity?.IsAuthenticated is true ? Continue(returnUrl) : Page();

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await users.FindByEmailAsync(Email.Trim());
        if (user is not null &&
            (await signIn.PasswordSignInAsync(user, Password, RememberMe, lockoutOnFailure: true)).Succeeded)
        {
            return Continue(returnUrl);
        }

        // The same answer for a wrong email, a wrong password and a locked account.
        ModelState.AddModelError("", "Λάθος email ή κωδικός. Μετά από πέντε λάθος προσπάθειες, περιμένετε πέντε λεπτά.");
        return Page();
    }

    private IActionResult Continue(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToPage("/Backoffice/Index");
}
