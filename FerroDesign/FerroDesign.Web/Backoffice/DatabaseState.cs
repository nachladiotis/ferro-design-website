namespace FerroDesign.Web.Backoffice;

/// <summary>
/// Whether the site started with its database. When it did not, the public pages show the sample catalog
/// and the backoffice has nothing to edit.
/// </summary>
public sealed class DatabaseState
{
    public bool IsReady { get; set; }
}
