namespace FerroDesign.Web.Email;

/// <summary>
/// The "Email" settings. Mailpit locally (set by the AppHost); in production the server's
/// environment provides them, e.g. Email__Host=smtp.gmail.com and Email__Password.
/// </summary>
public sealed class EmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;

    /// <summary>When true, sending fails rather than continuing unencrypted.</summary>
    public bool UseStartTls { get; set; } = true;

    /// <summary>Leave empty for servers without a login, such as Mailpit.</summary>
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
}
