using Microsoft.AspNetCore.Identity;

namespace FerroDesign.Web.Backoffice;

/// <summary>The Identity messages the administrator can meet when choosing a password, in Greek.</summary>
public sealed class GreekIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Ο τωρινός κωδικός δεν είναι σωστός.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Ο κωδικός χρειάζεται τουλάχιστον {length} χαρακτήρες.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Ο κωδικός χρειάζεται τουλάχιστον έναν αριθμό.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Ο κωδικός χρειάζεται τουλάχιστον ένα πεζό λατινικό γράμμα (a–z).");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Ο κωδικός χρειάζεται τουλάχιστον ένα κεφαλαίο λατινικό γράμμα (A–Z).");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Ο κωδικός χρειάζεται τουλάχιστον ένα σύμβολο, όπως ! ή -.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
