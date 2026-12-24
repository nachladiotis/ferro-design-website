using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using ImageMagick;
using Microsoft.Extensions.Logging.Abstractions;

namespace FerroDesign.Tests;

public sealed class PhotoStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ferro-photos-{Guid.NewGuid():N}");
    private readonly PhotoStore _store;

    public PhotoStoreTests() => _store = new PhotoStore(_folder, NullLogger<PhotoStore>.Instance);

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(MagickFormat.Jpeg)]
    [InlineData(MagickFormat.Png)]
    [InlineData(MagickFormat.WebP)]
    public async Task Photo_is_saved_in_both_sizes(MagickFormat format)
    {
        var photo = await SaveAsync(TestPhotos.Plain(1600, 1300, format));

        Assert.Matches("^~/media/[0-9a-f]{32}$", photo.Path);
        Assert.Equal((450u, 600u, MagickFormat.Jpeg), Describe(photo.Small));
        Assert.Equal((900u, 1200u, MagickFormat.Jpeg), Describe(photo.Large));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
    }

    [Fact]
    public async Task Sideways_phone_photo_is_saved_upright()
    {
        // The sensor's left edge is the top of the picture.
        var photo = await SaveAsync(TestPhotos.Sideways());

        using var saved = Open(photo.Large);
        AssertColour(saved, 450, 100, 255, 0, 0);
        AssertColour(saved, 450, 1100, 0, 0, 255);
    }

    [Fact]
    public async Task Location_is_removed()
    {
        using var source = new MagickImage(MagickColors.SteelBlue, 900, 1200);
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.GPSLatitude, [new Rational(37), new Rational(58), new Rational(0)]);
        source.SetProfile(exif);
        var bytes = source.ToByteArray(MagickFormat.Jpeg);
        using (var check = new MagickImage(bytes)) Assert.NotNull(check.GetExifProfile()?.GetValue(ExifTag.GPSLatitude));

        var photo = await SaveAsync(bytes);

        using var saved = Open(photo.Large);
        Assert.Empty(saved.ProfileNames);
    }

    [Fact]
    public async Task Wide_colour_photo_is_converted_to_srgb()
    {
        using var source = new MagickImage(new MagickColor("#C83232"), 900, 1200);
        source.TransformColorSpace(ColorProfiles.SRGB, ColorProfiles.AdobeRGB1998);
        using (var pixels = source.GetPixels()) Assert.NotInRange(pixels.GetPixel(5, 5).ToColor()!.R, 195, 205);

        var photo = await SaveAsync(source.ToByteArray(MagickFormat.Png));

        using var saved = Open(photo.Large);
        AssertColour(saved, 450, 600, 0xC8, 0x32, 0x32);
    }

    [Fact]
    public async Task Transparent_background_becomes_white()
    {
        using var source = new MagickImage(MagickColors.Transparent, 900, 1200);

        var photo = await SaveAsync(source.ToByteArray(MagickFormat.Png));

        using var saved = Open(photo.Large);
        AssertColour(saved, 450, 600, 255, 255, 255);
    }

    [Theory]
    [InlineData(800, 1200)]
    [InlineData(900, 1199)]
    public async Task Small_photo_is_refused(int width, int height) =>
        Assert.Contains("900 × 1200", await RefuseAsync(TestPhotos.Plain((uint)width, (uint)height)));

    [Fact]
    public async Task Huge_photo_is_refused_before_decoding()
    {
        // Only the size written in the file's header is changed; decoding it would fail differently.
        var bytes = TestPhotos.Plain(16, 16);
        var frame = bytes.AsSpan().IndexOf((ReadOnlySpan<byte>)[0xFF, 0xC0]);
        new byte[] { 0x4E, 0x20, 0x4E, 0x20 }.CopyTo(bytes, frame + 5);

        Assert.Contains("50 megapixel", await RefuseAsync(bytes));
    }

    [Fact]
    public async Task File_over_20_MB_is_refused() =>
        Assert.Contains("20 MB", await RefuseAsync([.. TestPhotos.Plain(900, 1200), .. new byte[20 * 1024 * 1024]]));

    [Theory]
    [InlineData("hello")]
    [InlineData("")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg' width='900' height='1200'/>")]
    [InlineData("%PDF-1.7\n%âãÏÓ")]
    public async Task Other_files_are_refused(string content) =>
        Assert.Contains("JPEG, PNG ή WebP", await RefuseAsync(System.Text.Encoding.UTF8.GetBytes(content)));

    [Theory]
    [InlineData(MagickFormat.Jpeg)]
    [InlineData(MagickFormat.Png)]
    [InlineData(MagickFormat.WebP)]
    public async Task Half_a_file_is_refused(MagickFormat format)
    {
        using var source = new MagickImage("plasma:fractal", new MagickReadSettings { Width = 900, Height = 1200 });
        var bytes = source.ToByteArray(format);

        Assert.Contains("κατεστραμμένο", await RefuseAsync(bytes[..(bytes.Length / 2)]));
    }

    [Fact]
    public async Task Extra_bytes_after_the_photo_do_no_harm() =>
        // Phones append things such as a short video.
        await SaveAsync([.. TestPhotos.Plain(900, 1200), .. new byte[5000]]);

    [Fact]
    public async Task Deleting_removes_both_sizes()
    {
        var photo = await SaveAsync(TestPhotos.Plain(900, 1200));

        _store.Delete(photo.Path);

        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Theory]
    [InlineData("~/images/products/fd-s051/1")]
    [InlineData("~/media/../outside")]
    [InlineData("~/media/")]
    public async Task Deleting_never_leaves_the_media_folder(string path)
    {
        await SaveAsync(TestPhotos.Plain(900, 1200));
        var outside = Path.Combine(Path.GetDirectoryName(_folder)!, "outside-600.jpg");
        await File.WriteAllTextAsync(outside, "keep", Cancel);

        _store.Delete(path);

        Assert.True(File.Exists(outside));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
        File.Delete(outside);
    }

    [Fact]
    public async Task Without_a_folder_uploads_are_refused()
    {
        var store = new PhotoStore(null, NullLogger<PhotoStore>.Instance);

        var result = await store.SaveAsync(new MemoryStream(TestPhotos.Plain(900, 1200)), Cancel);

        Assert.Null(result.Photo);
        Assert.Contains("δεν έχει ρυθμιστεί", result.Error);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private async Task<Photo> SaveAsync(byte[] bytes)
    {
        var result = await _store.SaveAsync(new MemoryStream(bytes), Cancel);
        Assert.Null(result.Error);
        return result.Photo!;
    }

    private async Task<string> RefuseAsync(byte[] bytes)
    {
        var result = await _store.SaveAsync(new MemoryStream(bytes), Cancel);
        Assert.Null(result.Photo);
        Assert.Empty(Directory.GetFiles(_folder));
        return result.Error!;
    }

    private MagickImage Open(string address) => new(Path.Combine(_folder, Path.GetFileName(address)));

    private (uint, uint, MagickFormat) Describe(string address)
    {
        using var image = Open(address);
        return (image.Width, image.Height, image.Format);
    }

    private static void AssertColour(MagickImage image, int x, int y, byte r, byte g, byte b)
    {
        using var pixels = image.GetPixels();
        var colour = pixels.GetPixel(x, y).ToColor()!;
        Assert.InRange(colour.R, r - 3, r + 3);
        Assert.InRange(colour.G, g - 3, g + 3);
        Assert.InRange(colour.B, b - 3, b + 3);
    }
}

/// <summary>Photos made in code, so the repository holds no test images.</summary>
internal static class TestPhotos
{
    public static byte[] Plain(uint width, uint height, MagickFormat format = MagickFormat.Jpeg)
    {
        using var image = new MagickImage(MagickColors.SteelBlue, width, height);
        return image.ToByteArray(format);
    }

    /// <summary>1600 × 1200 as the sensor saw it, red on the left, marked "turn 90° clockwise" as phones do.</summary>
    public static byte[] Sideways()
    {
        using var image = new MagickImage(MagickColors.Blue, 1600, 1200);
        using var left = new MagickImage(MagickColors.Red, 800, 1200);
        image.Composite(left, 0, 0, CompositeOperator.Over);
        var jpeg = image.ToByteArray(MagickFormat.Jpeg);

        // A minimal Exif block holding only Orientation (0x0112) = 6, placed after the file's first marker.
        byte[] exif = [.. "Exif\0\0"u8, 0x4D, 0x4D, 0, 0x2A, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0];
        var length = exif.Length + 2;
        return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. exif, .. jpeg[2..]];
    }
}
