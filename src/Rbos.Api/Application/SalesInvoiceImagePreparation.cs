using SkiaSharp;
using System.Diagnostics;

namespace Rbos.Api.Application;

public sealed record SalesInvoicePreparedImage(
    int PageNumber,
    string Region,
    string MimeType,
    byte[] Bytes,
    int Width,
    int Height);

public enum SalesInvoiceImageVariant
{
    OriginalOnly,
    FullPageOnly,
    FullPageAndHeader,
    FullPageAndProductTable,
    FullPageAndFooterTotals,
    FullPageAndAllRegions
}

public sealed record SalesInvoiceImagePreparationResult(
    IReadOnlyList<SalesInvoicePreparedImage> Images,
    int SourcePageCount,
    long ElapsedMilliseconds,
    long OutputBytes,
    bool UsedFallback,
    string Outcome);

/// <summary>
/// Creates transient, lossless, EXIF-oriented page images and broad overlapping invoice regions.
/// The retained source upload is never modified. Full-page images always accompany all regions.
/// Deskew and tonal enhancement are intentionally disabled until confidence can be measured
/// against labelled source material; no image is upscaled or sharpened.
/// </summary>
public static class SalesInvoiceImagePreparation
{
    public const int MaxDecodedDimension = 8000;
    public const long MaxDecodedPixels = 12_000_000;
    public const int MinRegionDimension = 32;
    public const int MaxPreparedImageBytes = 7_000_000;
    public const long MaxPreparedPayloadBytes = 12 * 1024 * 1024;
    public const int MaxPreparedPages = 24;
    public const int PdfRenderDpi = 200;
    static readonly SKSamplingOptions PixelExactSampling = new(SKFilterMode.Nearest);

    /// <summary>
    /// Selects deterministic image-input variants for same-sample benchmark runs.
    /// OriginalOnly returns no derivatives; the caller must submit the untouched source.
    /// Every other variant includes full-page context.
    /// </summary>
    public static IReadOnlyList<SalesInvoicePreparedImage> SelectVariant(
        IReadOnlyList<SalesInvoicePreparedImage> images,
        SalesInvoiceImageVariant variant)
    {
        if (variant == SalesInvoiceImageVariant.OriginalOnly)
            return Array.Empty<SalesInvoicePreparedImage>();

        var regions = variant switch
        {
            SalesInvoiceImageVariant.FullPageOnly => new[] { "full_page" },
            SalesInvoiceImageVariant.FullPageAndHeader => new[] { "full_page", "header" },
            SalesInvoiceImageVariant.FullPageAndProductTable => new[] { "full_page", "product_table" },
            SalesInvoiceImageVariant.FullPageAndFooterTotals => new[] { "full_page", "footer_totals" },
            SalesInvoiceImageVariant.FullPageAndAllRegions => new[] { "full_page", "header", "product_table", "footer_totals" },
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };

        return images.Where(image => regions.Contains(image.Region, StringComparer.Ordinal))
            .OrderBy(image => image.PageNumber)
            .ThenBy(image => Array.IndexOf(regions, image.Region))
            .ToArray();
    }

    public static SalesInvoiceImagePreparationResult Prepare(
        string mime,
        byte[] source,
        bool includeGroqOverview = true,
        CancellationToken cancellationToken = default)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            int[] pageNumbers;
            byte[]? rasterPng = null;

            if (mime == "application/pdf")
            {
                var pageInfo = PdfPageReader.Inspect(source, cancellationToken);
                if (pageInfo is null || pageInfo.Count == 0)
                    return Fallback(timer, "pdf_metadata_inspection_failed");
                if (pageInfo.Count > MaxPreparedPages)
                    return Fallback(timer, "pdf_page_count_exceeds_preparation_limit", pageInfo.Count);
                var renderScale = PdfRenderDpi / 72d;
                if (pageInfo.Any(page =>
                    !double.IsFinite(page.Width) || !double.IsFinite(page.Height) ||
                    page.Width <= 0 || page.Height <= 0 ||
                    page.Width * renderScale > MaxDecodedDimension ||
                    page.Height * renderScale > MaxDecodedDimension ||
                    page.Width * page.Height * renderScale * renderScale > MaxDecodedPixels))
                    return Fallback(timer, "pdf_page_dimensions_out_of_bounds", pageInfo.Count);
                // This path needs page metadata only. Reject unbounded documents before text extraction.
                pageNumbers = pageInfo.Select(page => page.Page).ToArray();
            }
            else if (mime is "image/jpeg" or "image/png" or "image/webp")
            {
                var dimensions = SalesInvoiceCaptureService.TryGetImageDimensions(mime, source);
                if (dimensions is null ||
                    dimensions.Value.Width < MinRegionDimension ||
                    dimensions.Value.Height < MinRegionDimension ||
                    dimensions.Value.Width > MaxDecodedDimension ||
                    dimensions.Value.Height > MaxDecodedDimension ||
                    (long)dimensions.Value.Width * dimensions.Value.Height > MaxDecodedPixels)
                    return Fallback(timer, "image_dimensions_out_of_bounds", 1);

                using var codecStream = new SKMemoryStream(source);
                using var codec = SKCodec.Create(codecStream);
                using var decoded = SKBitmap.Decode(source);
                if (decoded is null)
                    return Fallback(timer, "image_decode_failed");

                var origin = codec?.EncodedOrigin ?? SKEncodedOrigin.TopLeft;
                using var oriented = Orient(decoded, origin);
                if (oriented is null)
                    return Fallback(timer, "unsupported_exif_orientation");
                if (!HasSufficientVisualContent(oriented))
                    return Fallback(timer, "image_quality_check_failed");

                rasterPng = EncodePng(oriented);
                if (rasterPng.Length > MaxPreparedImageBytes)
                    return Fallback(timer, "prepared_page_exceeds_provider_limit", 1);
                pageNumbers = [1];
            }
            else
            {
                return Fallback(timer, "unsupported_media_type");
            }

            // Render and process one PDF page at a time. Never retain all rendered source
            // pages in memory: multi-page scans can otherwise multiply native bitmap usage.
            var output = new List<SalesInvoicePreparedImage>();
            long standardProviderBytes = 0;
            long groqProviderBytes = 0;
            foreach (var pageNumber in pageNumbers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var png = mime == "application/pdf"
                    ? PdfPageReader.RenderPng(source, pageNumber)
                    : rasterPng;
                if (png is null)
                    return Fallback(timer, "pdf_page_render_failed");
                if (png.Length > MaxPreparedImageBytes)
                    return Fallback(timer, "rendered_page_exceeds_provider_limit");

                using var page = SKBitmap.Decode(png);
                if (page is null)
                    return Fallback(timer, "rendered_page_decode_failed");
                if (page.Width < MinRegionDimension || page.Height < MinRegionDimension ||
                    page.Width > MaxDecodedDimension || page.Height > MaxDecodedDimension ||
                    (long)page.Width * page.Height > MaxDecodedPixels)
                    return Fallback(timer, "rendered_page_dimensions_out_of_bounds");
                if (!HasSufficientVisualContent(page))
                    return Fallback(timer, "rendered_page_quality_check_failed");

                var headerBounds = VerticalRegion(page.Width, page.Height, 0.00, 0.40);
                var tableBounds = VerticalRegion(page.Width, page.Height, 0.18, 0.90);
                var footerBounds = VerticalRegion(page.Width, page.Height, 0.62, 1.00);
                var pageImages = new List<SalesInvoicePreparedImage>(includeGroqOverview ? 5 : 4)
                {
                    Encode(page, pageNumber, "full_page",
                        new SKRect(0, 0, page.Width, page.Height)),
                    Encode(page, pageNumber, "header", ToRect(headerBounds)),
                    Encode(page, pageNumber, "product_table", ToRect(tableBounds)),
                    Encode(page, pageNumber, "footer_totals", ToRect(footerBounds))
                };

                if (includeGroqOverview)
                {
                    // Groq's configured vision model accepts at most three images per request.
                    // This two-image-per-page view keeps the full page plus all three
                    // original-resolution regions in one request without duplicate merges.
                    var overviewHeight = headerBounds.Height + tableBounds.Height + footerBounds.Height;
                    if (overviewHeight > MaxDecodedDimension)
                        return Fallback(timer, "region_overview_dimensions_out_of_bounds");
                    if ((long)page.Width * overviewHeight > MaxDecodedPixels)
                        return Fallback(timer, "region_overview_pixels_out_of_bounds");
                    using var overview = new SKBitmap(page.Width, overviewHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
                    using (var canvas = new SKCanvas(overview))
                    {
                        DrawRegion(canvas, page, headerBounds, 0);
                        DrawRegion(canvas, page, tableBounds, headerBounds.Height);
                        DrawRegion(canvas, page, footerBounds, headerBounds.Height + tableBounds.Height);
                        canvas.Flush();
                    }
                    pageImages.Add(new SalesInvoicePreparedImage(
                        pageNumber, "region_overview", "image/png", EncodePng(overview),
                        overview.Width, overview.Height));
                }

                if (pageImages.Any(item => item.Bytes.Length > MaxPreparedImageBytes))
                    return Fallback(timer, "prepared_image_exceeds_provider_limit");

                var pageStandardBytes = pageImages
                    .Where(item => item.Region != "region_overview")
                    .Sum(item => (long)item.Bytes.Length);
                var pageGroqBytes = pageImages
                    .Where(item => item.Region is "full_page" or "region_overview")
                    .Sum(item => (long)item.Bytes.Length);
                if (standardProviderBytes + pageStandardBytes > MaxPreparedPayloadBytes ||
                    groqProviderBytes + pageGroqBytes > MaxPreparedPayloadBytes)
                    return Fallback(timer, "provider_payload_exceeds_safe_limit");

                standardProviderBytes += pageStandardBytes;
                groqProviderBytes += pageGroqBytes;
                output.AddRange(pageImages);
            }

            var totalBytes = output.Sum(item => (long)item.Bytes.Length);
            timer.Stop();
            return new SalesInvoiceImagePreparationResult(
                output, pageNumbers.Length, timer.ElapsedMilliseconds, totalBytes, false, "prepared");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Preparation is an enhancement, never a reason to lose the existing extraction path.
            return Fallback(timer, "preparation_failed_" + error.GetType().Name);
        }
    }

    static SKBitmap? Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        var originValue = (int)origin;
        if (originValue < 1 || originValue > 8)
            return null;
        var swapsDimensions = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width = swapsDimensions ? source.Height : source.Width;
        var height = swapsDimensions ? source.Width : source.Height;
        var result = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);

        // Exact integer pixel remapping avoids interpolation for mirrored/transposed EXIF variants.
        // Coordinates follow the EXIF orientation table (1 through 8).
        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var (targetX, targetY) = origin switch
                {
                    SKEncodedOrigin.TopLeft => (x, y),
                    SKEncodedOrigin.TopRight => (source.Width - 1 - x, y),
                    SKEncodedOrigin.BottomRight => (source.Width - 1 - x, source.Height - 1 - y),
                    SKEncodedOrigin.BottomLeft => (x, source.Height - 1 - y),
                    SKEncodedOrigin.LeftTop => (y, x),
                    SKEncodedOrigin.RightTop => (source.Height - 1 - y, x),
                    SKEncodedOrigin.RightBottom => (source.Height - 1 - y, source.Width - 1 - x),
                    SKEncodedOrigin.LeftBottom => (y, source.Width - 1 - x),
                    _ => (-1, -1)
                };
                if (targetX < 0 || targetY < 0 || targetX >= width || targetY >= height)
                {
                    result.Dispose();
                    return null;
                }
                result.SetPixel(targetX, targetY, source.GetPixel(x, y));
            }
        }
        return result;
    }

    static bool HasSufficientVisualContent(SKBitmap image)
    {
        var background = image.GetPixel(0, 0);
        var samples = 0;
        var varied = 0;
        for (var y = 0; y < image.Height; y += 8)
        {
            for (var x = 0; x < image.Width; x += 8)
            {
                samples++;
                var pixel = image.GetPixel(x, y);
                var difference = Math.Abs(pixel.Red - background.Red) +
                    Math.Abs(pixel.Green - background.Green) + Math.Abs(pixel.Blue - background.Blue);
                if (difference >= 36) varied++;
            }
        }

        // Only reject effectively uniform pages. This is a safety fallback, not a
        // handwriting-confidence score and it does not alter pixel values.
        return varied >= Math.Max(3, samples / 1000);
    }

    static SKRectI VerticalRegion(int width, int height, double top, double bottom)
    {
        var y = Math.Clamp((int)Math.Floor(height * top), 0, height - 1);
        var end = Math.Clamp((int)Math.Ceiling(height * bottom), y + 1, height);
        return new SKRectI(0, y, width, end);
    }

    static SKRect ToRect(SKRectI rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);

    static void DrawRegion(SKCanvas canvas, SKBitmap page, SKRectI bounds, int targetTop)
    {
        var source = ToRect(bounds);
        var destination = new SKRect(0, targetTop, page.Width, targetTop + bounds.Height);
        canvas.DrawBitmap(page, source, destination, PixelExactSampling);
    }

    static SalesInvoicePreparedImage Encode(SKBitmap page, int pageNumber, string region, SKRect bounds)
    {
        var width = (int)bounds.Width;
        var height = (int)bounds.Height;
        using var crop = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(crop))
        {
            canvas.DrawBitmap(page, bounds, new SKRect(0, 0, width, height), PixelExactSampling);
            canvas.Flush();
        }

        return new SalesInvoicePreparedImage(
            pageNumber, region, "image/png", EncodePng(crop), crop.Width, crop.Height);
    }

    static byte[] EncodePng(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    static SalesInvoiceImagePreparationResult Fallback(Stopwatch timer, string outcome, int sourcePageCount = 0)
    {
        timer.Stop();
        return new SalesInvoiceImagePreparationResult(
            Array.Empty<SalesInvoicePreparedImage>(), sourcePageCount, timer.ElapsedMilliseconds, 0, true, outcome);
    }
}
