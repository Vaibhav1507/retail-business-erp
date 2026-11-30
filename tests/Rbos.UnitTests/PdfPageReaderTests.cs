using System.Text;
using Rbos.Api.Application;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Rbos.UnitTests;

public sealed class PdfPageReaderTests
{
    [Fact]
    public void Inspect_ReturnsPageCountAndDimensionsWithoutReadingPageWords()
    {
        var pdf = BuildPdf((595, 842), (612, 792));

        var pages = PdfPageReader.Inspect(pdf);

        Assert.NotNull(pages);
        Assert.Equal(2, pages.Count);
        Assert.Equal((1, 595d, 842d), (pages[0].Page, pages[0].Width, pages[0].Height));
        Assert.Equal((2, 612d, 792d), (pages[1].Page, pages[1].Width, pages[1].Height));
    }

    [Fact]
    public void Prepare_RejectsTooManyPdfPagesBeforeRenderingAnyPage()
    {
        var dimensions = Enumerable.Repeat((595d, 842d), SalesInvoiceImagePreparation.MaxPreparedPages + 1).ToArray();
        var pdf = BuildPdf(dimensions);

        var result = SalesInvoiceImagePreparation.Prepare("application/pdf", pdf, includeGroqOverview: false);

        Assert.True(result.UsedFallback);
        Assert.Equal("pdf_page_count_exceeds_preparation_limit", result.Outcome);
        Assert.Equal(SalesInvoiceImagePreparation.MaxPreparedPages + 1, result.SourcePageCount);
        Assert.Empty(result.Images);
    }

    [Fact]
    public void Prepare_RejectsOversizedPageInMixedSizePdfBeforeRendering()
    {
        var pdf = BuildPdf((595, 842), (3000, 842));

        var result = SalesInvoiceImagePreparation.Prepare("application/pdf", pdf, includeGroqOverview: false);

        Assert.True(result.UsedFallback);
        Assert.Equal("pdf_page_dimensions_out_of_bounds", result.Outcome);
        Assert.Equal(2, result.SourcePageCount);
        Assert.Empty(result.Images);
    }

    [Fact]
    public void Inspect_CorruptPdfUsesSafeMetadataFallback()
    {
        var corrupt = Encoding.ASCII.GetBytes("%PDF-1.7\\nnot a valid document");

        Assert.Null(PdfPageReader.Inspect(corrupt));
        var result = SalesInvoiceImagePreparation.Prepare("application/pdf", corrupt, includeGroqOverview: false);
        Assert.True(result.UsedFallback);
        Assert.Equal("pdf_metadata_inspection_failed", result.Outcome);
    }

    [Fact]
    public void Inspect_HonoursCancellationBeforeOpeningDocument()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            PdfPageReader.Inspect(Encoding.ASCII.GetBytes("%PDF-1.7"), cancellation.Token));
    }

    static byte[] BuildPdf(params (double Width, double Height)[] dimensions)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var (width, height) in dimensions)
        {
            var page = builder.AddPage(width, height);
            page.AddText("Invoice test row 12345 total 1000", 10, new PdfPoint(40, height - 40), font);
        }
        return builder.Build();
    }
}
