using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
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
    public const int MaxPreparedImageBytes = 7_500_000;
    public const long MaxPreparedPayloadBytes = 12 * 1024 * 1024;
    public const int MaxPreparedPages = 24;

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
            var pages = new List<(int Number, byte[] Png)>();

            if (mime == "application/pdf")
            {
                var pageTexts = PdfPageReader.Read(source);
                if (pageTexts is null || pageTexts.Count == 0)
                    return Fallback(timer, "pdf_page_discovery_failed");

                if (pageTexts.Count > MaxPreparedPages)
                    return Fallback(timer, "pdf_page_count_exceeds_preparation_limit");

                foreach (var page in pageTexts)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var png = PdfPageReader.RenderPng(source, page.Page);
                    if (png is null)
                        return Fallback(timer, "pdf_page_render_failed");
                    pages.Add((page.Page, png));
                }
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
                    return Fallback(timer, "image_dimensions_out_of_bounds");

                using var image = Image.Load<Rgba32>(source);
                image.Mutate(operation => operation.AutoOrient());
                if (image.Width < MinRegionDimension || image.Height < MinRegionDimension ||
                    image.Width > MaxDecodedDimension || image.Height > MaxDecodedDimension)
                    return Fallback(timer, "image_dimensions_out_of_bounds");
                if (!HasSufficientVisualContent(image))
                    return Fallback(timer, "image_quality_check_failed");

                using var stream = new MemoryStream();
                image.Save(stream, new PngEncoder());
                pages.Add((1, stream.ToArray()));
            }
            else
            {
                return Fallback(timer, "unsupported_media_type");
            }

            var output = new List<SalesInvoicePreparedImage>(pages.Count * 4);
            foreach (var (pageNumber, png) in pages)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var page = Image.Load<Rgba32>(png);
                if (page.Width < MinRegionDimension || page.Height < MinRegionDimension ||
                    page.Width > MaxDecodedDimension || page.Height > MaxDecodedDimension)
                    return Fallback(timer, "rendered_page_dimensions_out_of_bounds");
                if (!HasSufficientVisualContent(page))
                    return Fallback(timer, "rendered_page_quality_check_failed");

                output.Add(Encode(page, pageNumber, "full_page",
                    new Rectangle(0, 0, page.Width, page.Height)));

                // Deliberately broad zones with generous overlap. They are not template
                // boundaries: full-page context remains present to recover wrapped rows
                // or fields crossing a crop edge.
                output.Add(Encode(page, pageNumber, "header",
                    VerticalRegion(page.Width, page.Height, 0.00, 0.40)));
                output.Add(Encode(page, pageNumber, "product_table",
                    VerticalRegion(page.Width, page.Height, 0.18, 0.90)));
                var headerBounds = VerticalRegion(page.Width, page.Height, 0.00, 0.40);
                var tableBounds = VerticalRegion(page.Width, page.Height, 0.18, 0.90);
                var footerBounds = VerticalRegion(page.Width, page.Height, 0.62, 1.00);
                output.Add(Encode(page, pageNumber, "header", headerBounds));
                output.Add(Encode(page, pageNumber, "product_table", tableBounds));
                output.Add(Encode(page, pageNumber, "footer_totals", footerBounds));

                if (includeGroqOverview)
                {
                    // Groq's configured vision model accepts at most three images per request.
                    // This two-image-per-page view keeps the full page plus all three
                    // original-resolution regions in one request without duplicate merges.
                    var overviewHeight = headerBounds.Height + tableBounds.Height + footerBounds.Height;
                    if (overviewHeight > MaxDecodedDimension)
                        return Fallback(timer, "region_overview_dimensions_out_of_bounds");
                    using var overview = new Image<Rgba32>(page.Width, overviewHeight);
                    CopyRegion(page, overview, headerBounds, 0);
                    CopyRegion(page, overview, tableBounds, headerBounds.Height);
                    CopyRegion(page, overview, footerBounds, headerBounds.Height + tableBounds.Height);
                    output.Add(Encode(overview, pageNumber, "region_overview",
                        new Rectangle(0, 0, overview.Width, overview.Height)));
                }
            }

            var totalBytes = output.Sum(item => (long)item.Bytes.Length);
            if (output.Any(item => item.Bytes.Length > MaxPreparedImageBytes))
                return Fallback(timer, "prepared_image_exceeds_provider_limit");

            var standardProviderBytes = output
                .Where(item => item.Region != "region_overview")
                .Sum(item => (long)item.Bytes.Length);
            var groqProviderBytes = output
                .Where(item => item.Region is "full_page" or "region_overview")
                .Sum(item => (long)item.Bytes.Length);
            if (standardProviderBytes > MaxPreparedPayloadBytes || groqProviderBytes > MaxPreparedPayloadBytes)
                return Fallback(timer, "provider_payload_exceeds_safe_limit");

            timer.Stop();
            return new SalesInvoiceImagePreparationResult(
                output, pages.Count, timer.ElapsedMilliseconds, totalBytes, false, "prepared");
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

    static bool HasSufficientVisualContent(Image<Rgba32> image)
    {
        var background = image[0, 0];
        var samples = 0;
        var varied = 0;
        for (var y = 0; y < image.Height; y += 8)
        {
            for (var x = 0; x < image.Width; x += 8)
            {
                samples++;
                var pixel = image[x, y];
                var difference = Math.Abs(pixel.R - background.R) +
                    Math.Abs(pixel.G - background.G) + Math.Abs(pixel.B - background.B);
                if (difference >= 36) varied++;
            }
        }

        // Only reject effectively uniform pages. This is a safety fallback, not a
        // handwriting-confidence score and it does not alter pixel values.
        return varied >= Math.Max(3, samples / 1000);
    }

    static Rectangle VerticalRegion(int width, int height, double top, double bottom)
    {
        var y = Math.Clamp((int)Math.Floor(height * top), 0, height - 1);
        var end = Math.Clamp((int)Math.Ceiling(height * bottom), y + 1, height);
        return new Rectangle(0, y, width, end - y);
    }

    static void CopyRegion(Image<Rgba32> source, Image<Rgba32> target, Rectangle bounds, int targetTop)
    {
        for (var y = 0; y < bounds.Height; y++)
            for (var x = 0; x < bounds.Width; x++)
                target[x, targetTop + y] = source[x, bounds.Y + y];
    }

    static SalesInvoicePreparedImage Encode(
        Image<Rgba32> page, int pageNumber, string region, Rectangle bounds)
    {
        using var crop = page.Clone(operation => operation.Crop(bounds));
        using var stream = new MemoryStream();
        crop.Save(stream, new PngEncoder());
        return new SalesInvoicePreparedImage(
            pageNumber, region, "image/png", stream.ToArray(), crop.Width, crop.Height);
    }

    static SalesInvoiceImagePreparationResult Fallback(Stopwatch timer, string outcome)
    {
        timer.Stop();
        return new SalesInvoiceImagePreparationResult(
            Array.Empty<SalesInvoicePreparedImage>(), 0, timer.ElapsedMilliseconds, 0, true, outcome);
    }
}
