using System.ComponentModel.DataAnnotations;
using System.Text;
using FerroDesign.Web.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace FerroDesign.Web.Pages.Backoffice;

/// <summary>Emails a link for a new password. The answer never tells whether the email is known.</summary>
public class ForgotPasswordModel(UserManager<IdentityUser> users, IEmailSender emails, ILogger<ForgotPasswordModel> logger) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Συμπληρώστε το email.")]
    public string Email { get; set; } = "";

    public bool Sent { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (await users.FindByEmailAsync(Email.Trim()) is { } user)
        {
            await SendLinkAsync(user, cancellationToken);
        }

        Sent = true;
        return Page();
    }

    private async Task SendLinkAsync(IdentityUser user, CancellationToken cancellationToken)
    {
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var link = Url.Page("/Backoffice/ResetPassword", pageHandler: null,
            values: new { user = user.Id, code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)) },
            protocol: Request.Scheme);
        var body = $"""
            Ζητήθηκε νέος κωδικός για τη διαχείριση του site της Ferro Design.

            Ορίστε νέο κωδικό εδώ, μέσα σε μία ημέρα:
            {link}

            Αν δεν το ζητήσατε εσείς, αγνοήστε αυτό το email. Ο κωδικός σας δεν άλλαξε.
            """;
        try
        {
            await emails.SendAsync(user.Email!, "Νέος κωδικός για τη διαχείριση", body, cancellationToken: cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError(error, "The password reset email could not be sent. Check the Email__ settings.");
        }
    }
}
