using System.ComponentModel.DataAnnotations;
using FerroDesign.Web.Backoffice;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FerroDesign.Web.Pages.Backoffice;

public class ChangePasswordModel(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Συμπληρώστε τον τωρινό κωδικό.")]
    public string CurrentPassword { get; set; } = "";

    [BindProperty, Required(ErrorMessage = NewPasswordMessages.Required)]
    public string NewPassword { get; set; } = "";

    [BindProperty, Compare(nameof(NewPassword), ErrorMessage = NewPasswordMessages.Different)]
    public string? ConfirmPassword { get; set; }

    [TempData]
    public string? Message { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (await users.GetUserAsync(User) is not { } user)
        {
            return Challenge();
        }

        var result = await users.ChangePasswordAsync(user, CurrentPassword, NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var field = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch) ? nameof(CurrentPassword) : nameof(NewPassword);
                ModelState.AddModelError(field, error.Description);
            }

            return Page();
        }

        // Keeps this browser signed in; the others are signed out within half an hour.
        await signIn.RefreshSignInAsync(user);
        Message = "Ο κωδικός άλλαξε.";
        return RedirectToPage("/Backoffice/Products/Index");
    }
}
