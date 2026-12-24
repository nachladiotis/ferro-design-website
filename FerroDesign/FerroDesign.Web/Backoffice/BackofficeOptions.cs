namespace FerroDesign.Web.Backoffice;

/// <summary>The administrator created at the first start, from the "Backoffice" settings.</summary>
public sealed class BackofficeOptions
{
    /// <summary>Sign-in name, and where password resets go.</summary>
    public string? Email { get; set; }

    /// <summary>First password only. Changing it later does nothing.</summary>
    public string? Password { get; set; }
}
