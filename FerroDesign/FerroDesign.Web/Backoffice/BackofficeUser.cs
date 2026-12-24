using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Backoffice;

/// <summary>Creates the one administrator, once.</summary>
public static class BackofficeUser
{
    /// <summary>
    /// Does nothing when a user exists, so a restart never undoes a changed password. Wrong or missing
    /// settings are logged instead of thrown: the public site must start anyway.
    /// </summary>
    public static async Task EnsureCreatedAsync(UserManager<IdentityUser> users, BackofficeOptions options, ILogger logger)
    {
        if (await users.Users.AnyAsync())
        {
            return;
        }

        var email = options.Email?.Trim();
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(options.Password))
        {
            logger.LogWarning("Nobody can sign in to the backoffice yet. Set Backoffice__Email and Backoffice__Password, then restart the site.");
            return;
        }

        var result = await users.CreateAsync(new IdentityUser { UserName = email, Email = email, EmailConfirmed = true }, options.Password);
        if (result.Succeeded)
        {
            logger.LogInformation("The backoffice administrator was created.");
        }
        else
        {
            // Identity's error codes say which rule failed and never contain the password.
            logger.LogError(
                "Nobody can sign in to the backoffice: the administrator could not be created from Backoffice__Email and Backoffice__Password ({Reasons}). Correct them, then restart the site.",
                string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }
}
