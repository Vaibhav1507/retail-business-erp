using Rbos.Api.Application;
using SkiaSharp;

namespace Rbos.UnitTests;

public sealed class SalesInvoiceImagePreparationTests
{
    [Fact]
    public void Prepare_RasterImage_EmitsFullPageAndThreeOverlappingRegions()
    {
        var source = InvoiceLikePng();
        var result = SalesInvoiceImagePreparation.Prepare("image/png", source);

        Assert.False(result.UsedFallback);
        Assert.Equal("prepared", result.Outcome);
        Assert.Equal(1, result.SourcePageCount);
        Assert.Equal(5, result.Images.Count);
        Assert.Equal(new[] { "full_page", "header", "product_table", "footer_totals", "region_overview" },
            result.Images.Select(item => item.Region));
        Assert.All(result.Images, item => Assert.Equal("image/png", item.MimeType));
        Assert.Equal((120, 200), (result.Images[0].Width, result.Images[0].Height));
        Assert.Equal((120, 80), (result.Images[1].Width, result.Images[1].Height));
        Assert.Equal((120, 144), (result.Images[2].Width, result.Images[2].Height));
        Assert.Equal((120, 76), (result.Images[3].Width, result.Images[3].Height));
        Assert.Equal((120, 300), (result.Images[4].Width, result.Images[4].Height));
        Assert.Equal(result.Images.Sum(item => (long)item.Bytes.Length), result.OutputBytes);
    }

    [Fact]
    public void SelectVariant_AlwaysKeepsFullPageForSupplementalCropExperiments()
    {
        var prepared = SalesInvoiceImagePreparation.Prepare("image/png", InvoiceLikePng());

        Assert.Empty(SalesInvoiceImagePreparation.SelectVariant(
            prepared.Images, SalesInvoiceImageVariant.OriginalOnly));
        Assert.Equal(new[] { "full_page" }, SalesInvoiceImagePreparation.SelectVariant(
            prepared.Images, SalesInvoiceImageVariant.FullPageOnly).Select(item => item.Region));
        Assert.Equal(new[] { "full_page", "header" }, SalesInvoiceImagePreparation.SelectVariant(
            prepared.Images, SalesInvoiceImageVariant.FullPageAndHeader).Select(item => item.Region));
        Assert.Equal(new[] { "full_page", "product_table" }, SalesInvoiceImagePreparation.SelectVariant(
            prepared.Images, SalesInvoiceImageVariant.FullPageAndProductTable).Select(item => item.Region));
        Assert.Equal(new[] { "full_page", "footer_totals" }, SalesInvoiceImagePreparation.SelectVariant(
            prepared.Images, SalesInvoiceImageVariant.FullPageAndFooterTotals).Select(item => item.Region));
        Assert.Equal(new[] { "full_page", "header", "product_table", "footer_totals" },
            SalesInvoiceImagePreparation.SelectVariant(
                prepared.Images, SalesInvoiceImageVariant.FullPageAndAllRegions).Select(item => item.Region));
    }

    [Fact]
    public void Prepare_WithoutGroqShadow_DoesNotBuildRegionOverview()
    {
        var result = SalesInvoiceImagePreparation.Prepare(
            "image/png", InvoiceLikePng(), includeGroqOverview: false);

        Assert.False(result.UsedFallback);
        Assert.Equal(4, result.Images.Count);
        Assert.DoesNotContain(result.Images, item => item.Region == "region_overview");
    }

    [Fact]
    public void Prepare_GroqOverview_UsesFallbackWhenCombinedRegionsExceedPixelBudget()
    {
        var result = SalesInvoiceImagePreparation.Prepare("image/png", LargeInvoiceLikePng());

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Images);
        Assert.Equal("region_overview_pixels_out_of_bounds", result.Outcome);
    }

    [Fact]
    public void Prepare_UnsupportedInput_UsesSafeFallback()
    {
        var result = SalesInvoiceImagePreparation.Prepare("text/plain", [1, 2, 3]);

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Images);
        Assert.Equal("unsupported_media_type", result.Outcome);
    }

    [Fact]
    public void Prepare_UniformBlankPage_UsesSafeFallback()
    {
        var result = SalesInvoiceImagePreparation.Prepare("image/png", BlankPng());

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Images);
        Assert.Equal("image_quality_check_failed", result.Outcome);
    }

    [Fact]
    public void Prepare_InvalidRaster_UsesSafeFallbackInsteadOfThrowing()
    {
        var result = SalesInvoiceImagePreparation.Prepare("image/jpeg", [1, 2, 3]);

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Images);
        Assert.StartsWith("image_dimensions_out_of_bounds", result.Outcome);
    }

    [Fact]
    public void Prepare_HonoursCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            SalesInvoiceImagePreparation.Prepare("image/png", [1, 2, 3], cancellationToken: cancellation.Token));
    }

    static byte[] InvoiceLikePng()
    {
        using var bitmap = CreateWhiteBitmap();
        for (var y = 32; y < 160; y += 16)
            for (var x = 24; x < 96; x += 16)
                bitmap.SetPixel(x, y, new SKColor(20, 20, 20, 255));
        return Encode(bitmap);
    }

    static byte[] LargeInvoiceLikePng()
    {
        const int width = 3500;
        const int height = 2400;
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bitmap))
            canvas.Clear(SKColors.White);
        for (var y = 32; y < height; y += 16)
            for (var x = 24; x < width; x += 16)
                bitmap.SetPixel(x, y, new SKColor(20, 20, 20, 255));
        return Encode(bitmap);
    }

    static byte[] BlankPng()
    {
        using var bitmap = CreateWhiteBitmap();
        return Encode(bitmap);
    }

    static SKBitmap CreateWhiteBitmap()
    {
        var bitmap = new SKBitmap(120, 200, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        return bitmap;
    }

    static byte[] Encode(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
