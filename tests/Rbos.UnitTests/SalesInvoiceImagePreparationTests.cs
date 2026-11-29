using Rbos.Api.Application;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Rbos.UnitTests;

public sealed class SalesInvoiceImagePreparationTests
{
    [Fact]
    public void Prepare_RasterImage_EmitsFullPageAndThreeOverlappingRegions()
    {
        using var image = InvoiceLikeImage();
        using var source = new MemoryStream();
        image.SaveAsPng(source);

        var result = SalesInvoiceImagePreparation.Prepare("image/png", source.ToArray());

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
        using var image = new Image<Rgba32>(120, 200, new Rgba32(255, 255, 255, 255));
        using var source = new MemoryStream();
        image.SaveAsPng(source);
        var prepared = SalesInvoiceImagePreparation.Prepare("image/png", source.ToArray());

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
        using var image = new Image<Rgba32>(120, 200, new Rgba32(255, 255, 255, 255));
        using var source = new MemoryStream();
        image.SaveAsPng(source);

        var result = SalesInvoiceImagePreparation.Prepare(
            "image/png", source.ToArray(), includeGroqOverview: false);

        Assert.False(result.UsedFallback);
        Assert.Equal(4, result.Images.Count);
        Assert.DoesNotContain(result.Images, item => item.Region == "region_overview");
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
        using var image = new Image<Rgba32>(120, 200, new Rgba32(255, 255, 255, 255));
        using var source = new MemoryStream();
        image.SaveAsPng(source);

        var result = SalesInvoiceImagePreparation.Prepare("image/png", source.ToArray());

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
        Assert.StartsWith("preparation_failed_", result.Outcome);
    }

    static Image<Rgba32> InvoiceLikeImage()
    {
        var image = new Image<Rgba32>(120, 200, new Rgba32(255, 255, 255, 255));
        // Sparse dark marks at sampled coordinates simulate handwriting/printed rows.
        for (var y = 32; y < 160; y += 16)
            for (var x = 24; x < 96; x += 16)
                image[x, y] = new Rgba32(20, 20, 20, 255);
        return image;
    }

    [Fact]
    public void Prepare_HonoursCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            SalesInvoiceImagePreparation.Prepare("image/png", [1, 2, 3], cancellationToken: cancellation.Token));
    }
}
