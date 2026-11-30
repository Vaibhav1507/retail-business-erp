using System.Text;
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

    [Theory]
    [InlineData(1, 160, 240)]
    [InlineData(2, 160, 240)]
    [InlineData(3, 160, 240)]
    [InlineData(4, 160, 240)]
    [InlineData(5, 240, 160)]
    [InlineData(6, 240, 160)]
    [InlineData(7, 240, 160)]
    [InlineData(8, 240, 160)]
    public void Prepare_JpegExifOrientation_TransformsAllEightOrientations(int orientation, int expectedWidth, int expectedHeight)
    {
        var source = JpegWithExifOrientation(orientation);
        var before = source.ToArray();

        var result = SalesInvoiceImagePreparation.Prepare("image/jpeg", source, includeGroqOverview: false);

        Assert.False(result.UsedFallback);
        Assert.Equal("prepared", result.Outcome);
        Assert.Equal(before, source);
        var fullPage = Assert.Single(result.Images.Where(image => image.Region == "full_page"));
        Assert.Equal((expectedWidth, expectedHeight), (fullPage.Width, fullPage.Height));
        using var oriented = SKBitmap.Decode(fullPage.Bytes);
        Assert.NotNull(oriented);
        foreach (var marker in ExifMarkers())
        {
            var (x, y) = MapExifPoint(marker.X, marker.Y, 160, 240, orientation);
            var actual = oriented.GetPixel(x, y);
            Assert.True(ColorDistance(actual, marker.Color) < 130,
                $"EXIF orientation {orientation} lost/moved marker from ({marker.X},{marker.Y}) to ({x},{y}).");
        }
    }

    [Fact]
    public void Prepare_HonoursCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            SalesInvoiceImagePreparation.Prepare("image/png", [1, 2, 3], cancellationToken: cancellation.Token));
    }

    static byte[] JpegWithExifOrientation(int orientation)
    {
        using var bitmap = new SKBitmap(160, 240, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bitmap)) canvas.Clear(SKColors.White);
        foreach (var marker in ExifMarkers())
        {
            for (var y = marker.Y - 10; y <= marker.Y + 10; y++)
                for (var x = marker.X - 10; x <= marker.X + 10; x++)
                    bitmap.SetPixel(x, y, marker.Color);
        }
        // Add many small marks so the source is never classified as a blank/low-content page.
        for (var y = 70; y < 170; y += 12)
            for (var x = 50; x < 110; x += 12)
                bitmap.SetPixel(x, y, new SKColor(20, 20, 20, 255));
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
        var jpeg = data.ToArray();

        // Little-endian TIFF IFD with a single Orientation (0x0112, SHORT, count=1) tag.
        byte[] tiff = [0x49,0x49,0x2A,0x00,0x08,0x00,0x00,0x00,0x01,0x00,
            0x12,0x01,0x03,0x00,0x01,0x00,0x00,0x00,(byte)orientation,0x00,0x00,0x00,
            0x00,0x00,0x00,0x00];
        var payload = Encoding.ASCII.GetBytes("Exif\\0\\0").Concat(tiff).ToArray();
        var segmentLength = payload.Length + 2;
        byte[] segment = [0xFF,0xE1,(byte)(segmentLength >> 8),(byte)(segmentLength & 0xFF), .. payload];
        return jpeg.Take(2).Concat(segment).Concat(jpeg.Skip(2)).ToArray();
    }

    static (int X, int Y, SKColor Color)[] ExifMarkers() =>
    [
        (30, 40, SKColors.Red),
        (130, 40, SKColors.Green),
        (30, 200, SKColors.Blue),
        (130, 200, SKColors.Yellow)
    ];

    static (int X, int Y) MapExifPoint(int x, int y, int width, int height, int orientation) => orientation switch
    {
        1 => (x, y),
        2 => (width - 1 - x, y),
        3 => (width - 1 - x, height - 1 - y),
        4 => (x, height - 1 - y),
        5 => (y, x),
        6 => (height - 1 - y, x),
        7 => (height - 1 - y, width - 1 - x),
        8 => (y, width - 1 - x),
        _ => throw new ArgumentOutOfRangeException(nameof(orientation))
    };

    static int ColorDistance(SKColor actual, SKColor expected) =>
        Math.Abs(actual.Red - expected.Red) + Math.Abs(actual.Green - expected.Green) + Math.Abs(actual.Blue - expected.Blue);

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
