namespace FerroDesign.Web.Backoffice;

/// <summary>Where uploaded photos are kept, from the "Media" settings.</summary>
public sealed class MediaOptions
{
    /// <summary>A folder that survives updates: a mounted volume in production. Development has a default.</summary>
    public string? Path { get; set; }
}
