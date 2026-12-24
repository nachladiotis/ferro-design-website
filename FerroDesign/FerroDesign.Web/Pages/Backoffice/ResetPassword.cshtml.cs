using System.ComponentModel.DataAnnotations;
using System.Text;
using FerroDesign.Web.Backoffice;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace FerroDesign.Web.Pages.Backoffice;

/// <summary>Opened from the link in the password reset email.</summary>
public class ResetPasswordModel(UserManager<IdentityUser> users) : PageModel
{
    [BindProperty, Required(ErrorMessage = NewPasswordMessages.Required)]
    public string NewPassword { get; set; } = "";

    [BindProperty, Compare(nameof(NewPassword), ErrorMessage = NewPasswordMessages.Different)]
    public string? ConfirmPassword { get; set; }

    [TempData]
    public string? Message { get; set; }

    public bool LinkExpired { get; private set; }

    public async Task OnGetAsync([FromQuery(Name = "user")] string? userId, string? code) =>
        LinkExpired = await CheckLinkAsync(userId, code) is null;

    public async Task<IActionResult> OnPostAsync([FromQuery(Name = "user")] string? userId, [FromQuery] string? code)
    {
        if (await CheckLinkAsync(userId, code) is not var (user, token))
        {
            LinkExpired = true;
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await users.ResetPasswordAsync(user, token, NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(nameof(NewPassword), error.Description);
            }

            return Page();
        }

        // Whoever forgot the password has probably locked the account by guessing.
        await users.ResetAccessFailedCountAsync(user);
        await users.SetLockoutEndDateAsync(user, null);
        Message = "Ο κωδικός άλλαξε. Συνδεθείτε με τον νέο.";
        return RedirectToPage("/Backoffice/Login");
    }

    /// <summary>The user and token the link stands for, or null when it is broken, old or already used.</summary>
    private async Task<(IdentityUser User, string Token)?> CheckLinkAsync(string? userId, string? code)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
        {
            return null;
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }

        return await users.FindByIdAsync(userId) is { } user &&
               await users.VerifyUserTokenAsync(user, users.Options.Tokens.PasswordResetTokenProvider, UserManager<IdentityUser>.ResetPasswordTokenPurpose, token)
            ? (user, token)
            : null;
    }
}
