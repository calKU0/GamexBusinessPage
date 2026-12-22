using GamexBusinessPage.Models.Catalog;
using SkiaSharp;

namespace GamexBusinessPage.Services;

/// <summary>
/// Turns images uploaded in the admin panel into WebP files under wwwroot/images.
/// Built on SkiaSharp (MIT). It replaced ImageSharp, whose patched versions
/// (3.2 and later) refuse to build in Release without a Six Labors license key.
/// </summary>
public class ImageService
{
    private const string LogoFolder = "producenci";
    private const int LogoMaxWidth = 600;
    private const int LogoMaxHeight = 200;

    // Photos wider than this are scaled down; the widest layout shows them at
    // about this size.
    private const int PhotoMaxWidth = 1920;
    private const int PhotoQuality = 85;

    // Larger images are refused before any pixel is decoded. A small file can
    // declare enormous dimensions and exhaust memory; real photos from phones
    // and cameras stay well below 100 megapixels.
    private const long MaxPixels = 100_000_000;

    // Pixels at or below this alpha count as background when trimming a logo.
    private const byte VisibleAlpha = 10;

    // Formats are recognised by their content, not by the file extension, and
    // anything else is refused.
    private static readonly HashSet<SKEncodedImageFormat> AcceptedFormats =
    [
        SKEncodedImageFormat.Jpeg,
        SKEncodedImageFormat.Png,
        SKEncodedImageFormat.Gif,
        SKEncodedImageFormat.Bmp,
        SKEncodedImageFormat.Webp,
    ];

    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ImageService> _logger;

    public ImageService(IWebHostEnvironment environment, ILogger<ImageService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    /// <summary>
    /// Saves uploaded photos. The result has one entry per file, in the same order, so
    /// that the photo picked as the main one is still found by its number; the entry
    /// is null for a file that could not be used.
    /// </summary>
    public async Task<List<string?>> ProcessAndSaveImagesAsync(IEnumerable<IFormFile> files, string category)
    {
        var savedPaths = new List<string?>();

        foreach (var file in files)
        {
            savedPaths.Add(await ProcessSingleImageAsync(file, category));
        }

        return savedPaths;
    }

    /// <summary>What to tell the administrator about files that were not saved, or null when all were.</summary>
    public static string? DescribeRejected(IReadOnlyList<IFormFile> files, IReadOnlyList<string?> savedPaths)
    {
        var rejected = files.Where((_, index) => savedPaths[index] is null).Select(file => file.FileName).ToList();
        return rejected.Count == 0
            ? null
            : $"Zmiany zapisano, ale bez zdjęć, których nie udało się odczytać: {string.Join(", ", rejected)}. Wgraj pliki JPG, PNG, WebP lub GIF.";
    }

    public bool DeleteImage(string imagePath)
    {
        try
        {
            if (string.IsNullOrEmpty(imagePath))
                return false;

            var fullPath = Path.Combine(_environment.WebRootPath, imagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("Deleted image: {ImagePath}", imagePath);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image {ImagePath}", imagePath);
        }

        return false;
    }

    public async Task<string?> ProcessSingleImageAsync(IFormFile file, string category)
    {
        if (file.Length == 0 || !IsValidImageFile(file))
            return null;

        var targetDirectory = GetTargetDirectory(category);
        Directory.CreateDirectory(targetDirectory);

        try
        {
            var fileName = await ProcessImageAsync(file, targetDirectory);
            return !string.IsNullOrEmpty(fileName) ? $"/images/{category}/{fileName}" : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing single image {FileName}", file.FileName);
            return null;
        }
    }

    /// <summary>
    /// Saves an uploaded manufacturer logo for the home page strip. Returns null
    /// when the file is not a readable image or has nothing visible in it.
    /// </summary>
    public async Task<SavedLogo?> ProcessLogoAsync(IFormFile file, string manufacturerName)
    {
        if (file.Length == 0 || !IsValidImageFile(file))
            return null;

        try
        {
            using var decoded = await DecodeAsync(file, maxWidth: null);
            if (decoded is null)
                return null;

            using var logo = PrepareLogo(decoded);
            if (logo is null)
                return null;

            var targetDirectory = Path.Combine(_environment.WebRootPath, "images", LogoFolder);
            Directory.CreateDirectory(targetDirectory);

            // The path ends up inside a CSS url(), so the name is reduced to a slug.
            var stem = MachineCatalog.BuildSlug(manufacturerName);
            var fileName = $"{(stem.Length > 0 ? stem : "logo")}-{Guid.NewGuid():N}.webp";

            // Lossless: logos are flat shapes with hard edges, and small either way.
            await SaveWebpAsync(logo, Path.Combine(targetDirectory, fileName),
                new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossless, 100));

            _logger.LogInformation("Processed and saved logo: {FileName} -> {SavedName}", file.FileName, fileName);
            return new SavedLogo($"/images/{LogoFolder}/{fileName}", logo.Width, logo.Height);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing logo {FileName}", file.FileName);
            return null;
        }
    }

    /// <summary>
    /// Turns a logo into what the strip needs. The strip draws only the logo's
    /// shape, in the text colour (a CSS mask), so the result is that shape alone:
    /// a logo uploaded on a white background has the white made transparent, the
    /// colour is dropped, the empty margin trimmed, and the size capped at
    /// 600 x 200 px. Returns a new bitmap, or null when nothing visible is left.
    /// The source must be RGBA 8888 with premultiplied alpha, as DecodeAsync makes it.
    /// </summary>
    public static SKBitmap? PrepareLogo(SKBitmap source)
    {
        using var shape = source.Copy();
        var pixels = shape.GetPixelSpan();

        // Only the alpha channel is ever drawn, so the colour becomes black: it
        // would otherwise be most of the file, JPEG noise and all. Black with any
        // alpha is also valid premultiplied colour, so the bitmap stays consistent.
        var whiteToTransparent = IsFullyOpaque(pixels);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (whiteToTransparent)
            {
                // Opacity follows the distance from white: near-white, JPEG noise
                // included, becomes fully transparent, anything clearly darker
                // stays solid, and the band in between keeps anti-aliased edges
                // smooth. The pixels are opaque, so their colour is not premultiplied.
                var distance = 255 - Math.Min(pixels[i], Math.Min(pixels[i + 1], pixels[i + 2]));
                pixels[i + 3] = (byte)Math.Clamp((distance - 16) * 3, 0, 255);
            }

            pixels[i] = 0;
            pixels[i + 1] = 0;
            pixels[i + 2] = 0;
        }

        var bounds = FindVisibleBounds(pixels, shape.Width, shape.Height, shape.RowBytes);
        if (bounds is null)
        {
            return null;
        }

        using var cropped = new SKBitmap();
        if (!shape.ExtractSubset(cropped, bounds.Value))
        {
            return null;
        }

        var scale = Math.Min(1.0, Math.Min((double)LogoMaxWidth / cropped.Width, (double)LogoMaxHeight / cropped.Height));
        if (scale >= 1.0)
        {
            return cropped.Copy();
        }

        var width = Math.Max(1, (int)Math.Round(cropped.Width * scale));
        var height = Math.Max(1, (int)Math.Round(cropped.Height * scale));
        return Downscale(cropped, width, height);
    }

    private static bool IsFullyOpaque(ReadOnlySpan<byte> pixels)
    {
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] < 250)
            {
                return false;
            }
        }

        return true;
    }

    private static SKRectI? FindVisibleBounds(ReadOnlySpan<byte> pixels, int width, int height, int rowBytes)
    {
        int left = int.MaxValue, top = int.MaxValue, right = -1, bottom = -1;
        for (var y = 0; y < height; y++)
        {
            var row = pixels.Slice(y * rowBytes, width * 4);
            for (var x = 0; x < width; x++)
            {
                if (row[x * 4 + 3] <= VisibleAlpha)
                {
                    continue;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = y;
            }
        }

        return right < 0 ? null : new SKRectI(left, top, right + 1, bottom + 1);
    }

    private async Task<string?> ProcessImageAsync(IFormFile file, string targetDirectory)
    {
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(file.FileName);
        var sanitizedFileName = SanitizeFileName(fileNameWithoutExtension);
        var uniqueFileName = $"{sanitizedFileName}_{Guid.NewGuid():N}.webp";
        var filePath = Path.Combine(targetDirectory, uniqueFileName);

        using var image = await DecodeAsync(file, PhotoMaxWidth);
        if (image is null)
            return null;

        await SaveWebpAsync(image, filePath, new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossy, PhotoQuality));

        _logger.LogInformation("Processed and saved image: {FileName} -> {FilePath} ({Width}x{Height})",
            file.FileName, uniqueFileName, image.Width, image.Height);

        return uniqueFileName;
    }

    /// <summary>
    /// Decodes an upload into an upright RGBA bitmap in sRGB, scaled down to
    /// maxWidth when it is wider. Returns null for anything that is not an
    /// accepted image.
    /// </summary>
    private async Task<SKBitmap?> DecodeAsync(IFormFile file, int? maxWidth)
    {
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        buffer.Position = 0;

        using var codec = SKCodec.Create(buffer);
        if (codec is null || !AcceptedFormats.Contains(codec.EncodedFormat))
        {
            _logger.LogWarning("Rejected {FileName}: not a JPEG, PNG, GIF, BMP or WebP image", file.FileName);
            return null;
        }

        var size = codec.Info.Size;
        if ((long)size.Width * size.Height > MaxPixels)
        {
            _logger.LogWarning("Rejected {FileName}: {Width}x{Height} px is too large", file.FileName, size.Width, size.Height);
            return null;
        }

        // Phones store a photo as the sensor saw it and record the rotation in
        // EXIF. The WebP written here carries no EXIF, so the rotation is applied
        // to the pixels; otherwise portrait photos would show on their side.
        var origin = codec.EncodedOrigin;
        var swapsAxes = SwapsAxes(origin);
        var uprightWidth = swapsAxes ? size.Height : size.Width;

        // JPEG decodes directly at 1/2, 1/4 or 1/8 size, far cheaper than
        // decoding everything and throwing most of it away. Pick the smallest
        // such size that is still at least as wide as needed.
        var decodeSize = size;
        if (maxWidth is int limit && uprightWidth > limit)
        {
            foreach (var factor in new[] { 0.125f, 0.25f, 0.5f })
            {
                var scaled = codec.GetScaledDimensions(factor);
                var scaledUprightWidth = swapsAxes ? scaled.Height : scaled.Width;
                if (scaledUprightWidth >= limit)
                {
                    decodeSize = scaled;
                    break;
                }
            }
        }

        var info = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb());
        var decoded = new SKBitmap(info);
        var result = codec.GetPixels(info, decoded.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            decoded.Dispose();
            _logger.LogWarning("Could not decode {FileName}: {Result}", file.FileName, result);
            return null;
        }

        var upright = Orient(decoded, origin);
        if (!ReferenceEquals(upright, decoded))
        {
            decoded.Dispose();
        }

        if (maxWidth is int max && upright.Width > max)
        {
            var height = Math.Max(1, (int)Math.Round((double)max / upright.Width * upright.Height));
            var resized = Downscale(upright, max, height);
            upright.Dispose();
            return resized;
        }

        return upright;
    }

    private static bool SwapsAxes(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

    /// <summary>Applies the EXIF orientation, returning the same bitmap when it is already upright.</summary>
    private static SKBitmap Orient(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft)
        {
            return bitmap;
        }

        float w = bitmap.Width, h = bitmap.Height;

        // Each matrix maps a point of the stored image onto the upright one:
        // x' = ScaleX*x + SkewX*y + TransX, y' = SkewY*x + ScaleY*y + TransY.
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),      // mirrored
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),  // 180°
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),    // flipped
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),        // transposed
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),      // 90° clockwise
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),  // transversed
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),    // 90° anticlockwise
            _ => SKMatrix.Identity,
        };

        var swaps = SwapsAxes(origin);
        var upright = new SKBitmap(bitmap.Info.WithSize(swaps ? bitmap.Height : bitmap.Width, swaps ? bitmap.Width : bitmap.Height));
        using var canvas = new SKCanvas(upright);
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(matrix);
        // Whole-pixel moves and quarter turns only, so no filtering is needed.
        canvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), null);
        canvas.Flush();
        return upright;
    }

    /// <summary>
    /// Scales down with good quality: halves with bilinear filtering while the
    /// image is at least twice the target, then makes the last step with a
    /// Mitchell cubic filter. A single bicubic step from far larger sizes
    /// skips pixels and leaves fine detail jagged.
    /// </summary>
    private static SKBitmap Downscale(SKBitmap source, int width, int height)
    {
        var current = source;
        while (current.Width / 2 >= width && current.Height / 2 >= height)
        {
            var half = current.Resize(
                current.Info.WithSize(Math.Max(1, current.Width / 2), Math.Max(1, current.Height / 2)),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
                ?? throw new InvalidOperationException("Image resize failed");
            if (!ReferenceEquals(current, source))
            {
                current.Dispose();
            }

            current = half;
        }

        var result = current.Resize(current.Info.WithSize(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell))
            ?? throw new InvalidOperationException("Image resize failed");
        if (!ReferenceEquals(current, source))
        {
            current.Dispose();
        }

        return result;
    }

    private static async Task SaveWebpAsync(SKBitmap bitmap, string path, SKWebpEncoderOptions options)
    {
        using var pixmap = bitmap.PeekPixels();
        using var data = pixmap.Encode(options)
            ?? throw new InvalidOperationException("WebP encoding failed");

        await using var output = File.Create(path);
        await data.AsStream().CopyToAsync(output);
    }

    private string GetTargetDirectory(string category)
    {
        return category.ToLowerInvariant() switch
        {
            "machines" => Path.Combine(_environment.WebRootPath, "images", "machines"),
            "transport" => Path.Combine(_environment.WebRootPath, "images", "transport"),
            "services" => Path.Combine(_environment.WebRootPath, "images", "services"),
            _ => throw new ArgumentException($"Unknown category: {category}")
        };
    }

    private static bool IsValidImageFile(IFormFile file)
    {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        return allowedExtensions.Contains(extension);
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName.Where(c => !invalidChars.Contains(c) && c != ' ').ToArray());
        return string.IsNullOrEmpty(sanitized) ? "image" : sanitized.ToLowerInvariant();
    }
}

public sealed record SavedLogo(string Path, int Width, int Height);
