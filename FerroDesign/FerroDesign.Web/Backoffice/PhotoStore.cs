using System.Text.RegularExpressions;
using FerroDesign.Web.Catalog;
using ImageMagick;

namespace FerroDesign.Web.Backoffice;

/// <param name="Error">In Greek, for the administrator. Null when the photo was saved.</param>
public sealed record PhotoResult(Photo? Photo, string? Error);

/// <summary>
/// Turns uploaded files into the two 3:4 JPEGs that <see cref="Photo"/> describes and keeps them in the
/// media folder, served under "/media".
/// </summary>
public sealed partial class PhotoStore
{
    public const int MaxBytes = 20 * 1024 * 1024;

    private const string AddressPrefix = "~/media/";
    private const long MaxPixels = 50_000_000;
    private const uint Width = 900;
    private const uint Height = 1200;

    private readonly ILogger<PhotoStore> _logger;

    // A decoded 50 megapixel photo takes about 200 MB.
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <param name="folder">Null when none is configured; uploads are then refused.</param>
    public PhotoStore(string? folder, ILogger<PhotoStore> logger)
    {
        _logger = logger;
        if (string.IsNullOrWhiteSpace(folder))
        {
            logger.LogError("Photos cannot be uploaded: set Media__Path to a folder that survives updates.");
            return;
        }

        try
        {
            var full = Path.GetFullPath(folder);
            Directory.CreateDirectory(full);
            var probe = Path.Combine(full, $"{Guid.NewGuid():N}.tmp");
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
            Folder = full;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "Photos cannot be uploaded: the site cannot write to the folder in Media__Path.");
        }
    }

    /// <summary>Null when uploads are not possible.</summary>
    public string? Folder { get; }

    public async Task<PhotoResult> SaveAsync(Stream content, CancellationToken cancellationToken)
    {
        if (Folder is null)
        {
            return Refuse("Ο φάκελος των φωτογραφιών δεν έχει ρυθμιστεί στον server, οπότε δεν μπορούν να ανέβουν φωτογραφίες.");
        }

        if (await ReadAsync(content, cancellationToken) is not { } bytes)
        {
            return Refuse("Το αρχείο ξεπερνά τα 20 MB.");
        }

        if (DetectFormat(bytes) is not { } format)
        {
            return Refuse("Δεκτές είναι μόνο φωτογραφίες JPEG, PNG ή WebP.");
        }

        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            return Process(bytes, format, Folder);
        }
        catch (MagickException error)
        {
            _logger.LogWarning(error, "An uploaded photo could not be read.");
            return Refuse("Το αρχείο είναι κατεστραμμένο ή δεν ανέβηκε ολόκληρο. Δοκιμάστε ξανά.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "An uploaded photo could not be saved in the media folder.");
            return Refuse("Η φωτογραφία δεν αποθηκεύτηκε στον server. Ίσως γέμισε ο δίσκος.");
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    /// <summary>
    /// Deletes both sizes of an uploaded photo. Does nothing for the photos that came with the site, or for
    /// any other path. Call it after the database change has been saved.
    /// </summary>
    public void Delete(string path)
    {
        if (Folder is null || !UploadedPath().IsMatch(path))
        {
            return;
        }

        var photo = new Photo(path);
        foreach (var address in new[] { photo.Small, photo.Large })
        {
            try
            {
                File.Delete(FileOf(address, Folder));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Nothing points to the file any more, so a leftover only takes up space.
                _logger.LogWarning(error, "The photo file {Address} could not be deleted.", address);
            }
        }
    }

    /// <summary>The whole file, or null when it is over the limit.</summary>
    private static async Task<byte[]?> ReadAsync(Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    /// <summary>Looks at the content, not the name. The decoder is then told the format and never guesses.</summary>
    private static MagickFormat? DetectFormat(ReadOnlySpan<byte> bytes) => bytes switch
    {
        [0xFF, 0xD8, 0xFF, ..] => MagickFormat.Jpeg,
        [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, ..] => MagickFormat.Png,
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P', ..] => MagickFormat.WebP,
        _ => null,
    };

    private static PhotoResult Process(byte[] bytes, MagickFormat format, string folder)
    {
        var settings = new MagickReadSettings { Format = format };
        var header = new MagickImageInfo(bytes, settings);
        if ((long)header.Width * header.Height > MaxPixels)
        {
            return Refuse("Η φωτογραφία είναι πολύ μεγάλη. Το όριο είναι 50 megapixel.");
        }

        using var image = new MagickImage();
        // Half a JPEG decodes with only a warning and grey rows. Other warnings are common in good photos.
        MagickException? cutShort = null;
        image.Warning += (_, warning) =>
        {
            if (warning.Message.Contains("Premature end", StringComparison.OrdinalIgnoreCase)) cutShort = warning.Exception;
        };
        image.Read(bytes, settings);
        if (cutShort is not null)
        {
            throw cutShort;
        }

        image.AutoOrient();
        if (image.Width < Width || image.Height < Height)
        {
            return Refuse($"Η φωτογραφία είναι μικρή ({image.Width} × {image.Height}). Χρειάζεται τουλάχιστον 900 × 1200 pixel, όρθια.");
        }

        if (image.GetColorProfile() is not null)
        {
            image.TransformColorSpace(ColorProfiles.SRGB);
        }

        if (image.ColorSpace != ColorSpace.sRGB)
        {
            image.ColorSpace = ColorSpace.sRGB;
        }

        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);
        // Removes everything but the picture, including where it was taken.
        image.Strip();
        image.Quality = 82;

        var photo = new Photo($"{AddressPrefix}{Guid.NewGuid():N}");
        try
        {
            Save(image, Width, Height, FileOf(photo.Large, folder));
            Save(image, Width / 2, Height / 2, FileOf(photo.Small, folder));
        }
        catch
        {
            File.Delete(FileOf(photo.Large, folder));
            throw;
        }

        return new PhotoResult(photo, null);
    }

    /// <summary>Fills the box and cuts off what sticks out, equally on both sides.</summary>
    private static void Save(MagickImage image, uint width, uint height, string file)
    {
        image.Resize(new MagickGeometry(width, height) { FillArea = true });
        image.Crop(width, height, Gravity.Center);
        image.ResetPage();

        // Under a temporary name first, so nobody is ever served half a photo.
        var temporary = file + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, image.ToByteArray(MagickFormat.Jpeg));
            File.Move(temporary, file);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private static string FileOf(string address, string folder) => Path.Combine(folder, address[AddressPrefix.Length..]);

    private static PhotoResult Refuse(string error) => new(null, error);

    [GeneratedRegex("^~/media/[0-9a-f]{32}$")]
    private static partial Regex UploadedPath();
}
