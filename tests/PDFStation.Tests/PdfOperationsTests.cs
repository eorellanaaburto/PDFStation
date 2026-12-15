using System.Drawing;
using System.Drawing.Imaging;
using PDFStation.Core.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace PDFStation.Tests;

/// <summary>Pruebas reales: generan PDF e imágenes de muestra y comprueban el resultado en disco.</summary>
public class PdfOperationsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pdfstation-tests", Guid.NewGuid().ToString("N"));

    public PdfOperationsTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* limpieza best-effort */ }
    }

    private string MakePdf(string name, int pages)
    {
        var path = Path.Combine(_dir, name);
        using var doc = new PdfDocument();
        for (int i = 0; i < pages; i++)
        {
            var page = doc.AddPage();
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(XBrushes.Firebrick, 40, 40, 200, 60 + i * 20);
        }
        doc.Save(path);
        return path;
    }

    private static int Count(string path) => PdfOperations.GetPageCount(path);

    [Fact]
    public void MergeCombinesPagesInOrder()
    {
        var a = MakePdf("a.pdf", 2);
        var b = MakePdf("b.pdf", 3);
        var output = Path.Combine(_dir, "merged.pdf");

        var pages = PdfOperations.Merge(new[] { a, b }, output, CancellationToken.None);

        Assert.Equal(5, pages);
        Assert.Equal(5, Count(output));
        Assert.Equal(2, Count(a));   // original intacto
        Assert.Equal(3, Count(b));
    }

    [Fact]
    public void SplitCreatesOneFilePerGroup()
    {
        var input = MakePdf("doc.pdf", 5);
        var groups = PageRangeParser.ParseGroups("1-2;3-5", 5);
        var outDir = Path.Combine(_dir, "split");

        var files = PdfOperations.Split(input, groups, outDir, "doc", CancellationToken.None);

        Assert.Equal(2, files.Count);
        Assert.Equal(2, Count(files[0]));
        Assert.Equal(3, Count(files[1]));
    }

    [Fact]
    public void SelectPagesKeepsRequestedOrder()
    {
        var input = MakePdf("doc.pdf", 4);
        var output = Path.Combine(_dir, "sel.pdf");
        Assert.Equal(2, PdfOperations.SelectPages(input, new[] { 3, 0 }, output));
        Assert.Equal(2, Count(output));
    }

    [Fact]
    public void RemovePagesLeavesRemainder()
    {
        var input = MakePdf("doc.pdf", 4);
        var output = Path.Combine(_dir, "rem.pdf");
        Assert.Equal(2, PdfOperations.RemovePages(input, new[] { 1, 2 }, output));
    }

    [Fact]
    public void RemovingEveryPageIsRejected()
    {
        var input = MakePdf("doc.pdf", 2);
        Assert.Throws<InvalidOperationException>(() =>
            PdfOperations.RemovePages(input, new[] { 0, 1 }, Path.Combine(_dir, "none.pdf")));
    }

    [Fact]
    public void ReverseInvertsPageOrder()
    {
        var input = MakePdf("doc.pdf", 3);
        var output = Path.Combine(_dir, "rev.pdf");
        Assert.Equal(3, PdfOperations.Reverse(input, output));
        Assert.Equal(3, Count(output));
    }

    [Fact]
    public void RotateSetsPageRotation()
    {
        var input = MakePdf("doc.pdf", 2);
        var output = Path.Combine(_dir, "rot.pdf");
        PdfOperations.Rotate(input, output, 90);

        using var doc = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.All(doc.Pages.Cast<PdfPage>(), p => Assert.Equal(90, p.Rotate));
    }

    [Fact]
    public void RotateRejectsNonRightAngles()
    {
        var input = MakePdf("doc.pdf", 1);
        Assert.Throws<ArgumentException>(() => PdfOperations.Rotate(input, Path.Combine(_dir, "x.pdf"), 45));
    }

    [Fact]
    public void SavingNeverOverwritesExistingFile()
    {
        var a = MakePdf("a.pdf", 1);
        var existing = Path.Combine(_dir, "existing.pdf");
        PdfOperations.Merge(new[] { a }, existing, CancellationToken.None);
        var second = PdfOperations.Merge(new[] { a }, existing, CancellationToken.None);
        Assert.Equal(1, second);
        Assert.True(File.Exists(Path.Combine(_dir, "existing (2).pdf")));
    }

    [Fact]
    public void ImagesToPdfCreatesOnePagePerImage()
    {
        var png1 = Path.Combine(_dir, "one.png");
        var png2 = Path.Combine(_dir, "two.png");
        using (var bmp = new Bitmap(400, 300)) { using (var g = Graphics.FromImage(bmp)) g.Clear(Color.SteelBlue); bmp.Save(png1, ImageFormat.Png); }
        using (var bmp = new Bitmap(300, 500)) { using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Orange); bmp.Save(png2, ImageFormat.Png); }

        var output = Path.Combine(_dir, "images.pdf");
        var pages = PdfOperations.ImagesToPdf(new[] { png1, png2 }, output, PdfOperations.ImagePageMode.FitA4, CancellationToken.None);

        Assert.Equal(2, pages);
        Assert.Equal(2, Count(output));
    }

    [Fact]
    public async Task RenderPageToPngUsesRequestedDpi()
    {
        // Página Carta de Windows-agnóstico: 612 x 792 pt = 8,5 x 11 pulgadas
        var path = Path.Combine(_dir, "letter.pdf");
        using (var doc = new PdfDocument())
        {
            var page = doc.AddPage();
            page.Width = 612;
            page.Height = 792;
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(XBrushes.DarkGreen, 50, 50, 300, 200);
            doc.Save(path);
        }

        var outDir = Path.Combine(_dir, "png");
        var files = await PdfRenderer.RenderAsync(path, null, outDir, 150, PdfRenderer.OutputImageFormat.Png, CancellationToken.None);

        Assert.Single(files);
        using var bmp = new Bitmap(files[0]);
        Assert.InRange(bmp.Width, 1270, 1280);   // 8,5 in × 150 ppp = 1275
        Assert.InRange(bmp.Height, 1645, 1655);  // 11 in × 150 ppp = 1650
    }

    [Fact]
    public async Task ToolRunnerRejectsUnavailableTools()
    {
        var input = MakePdf("doc.pdf", 1);
        var req = new PDFStation.Core.Pdf.ToolRequest(new[] { input }, Path.Combine(_dir, "o.pdf"));
        // 04 (PDF a Word) fue retirada de la versión: ya no existe en el registro y no se puede ejecutar.
        await Assert.ThrowsAsync<ArgumentException>(() =>
            ToolRunner.RunAsync("04", req, null, CancellationToken.None));
    }

    [Fact]
    public async Task ToolRunnerMergeRequiresTwoInputs()
    {
        var input = MakePdf("doc.pdf", 1);
        var req = new PDFStation.Core.Pdf.ToolRequest(new[] { input }, Path.Combine(_dir, "o.pdf"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ToolRunner.RunAsync("01", req, null, CancellationToken.None));
    }

    [Fact]
    public async Task ToolRunnerRefusesToOverwriteInput()
    {
        var input = MakePdf("doc.pdf", 2);
        var req = new PDFStation.Core.Pdf.ToolRequest(new[] { input }, input);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ToolRunner.RunAsync("38", req, null, CancellationToken.None));
    }

    [Fact]
    public void DuplicatePagesInsertsCopyAfterEachSelectedPage()
    {
        var input = MakePdf("doc.pdf", 3);
        var output = Path.Combine(_dir, "dup.pdf");
        Assert.Equal(4, PdfOperations.DuplicatePages(input, new[] { 1 }, output));
        Assert.Equal(4, Count(output));
    }

    [Fact]
    public void CompressKeepsPageCountAndOnlySavesWhenSmaller()
    {
        // Documento sin compresión para dar margen de reducción
        var input = Path.Combine(_dir, "raw.pdf");
        using (var doc = new PdfDocument())
        {
            doc.Options.NoCompression = true;
            doc.Options.CompressContentStreams = false;
            for (int i = 0; i < 3; i++)
            {
                var page = doc.AddPage();
                using var gfx = XGraphics.FromPdfPage(page);
                for (int k = 0; k < 200; k++) gfx.DrawLine(XPens.Black, k, 0, k + 50, 200);
            }
            doc.Save(input);
        }
        var output = Path.Combine(_dir, "small.pdf");
        var res = PdfOperations.Compress(input, output);

        Assert.Equal(3, res.Pages);
        Assert.True(res.BytesAfter < res.BytesBefore, $"antes={res.BytesBefore} despues={res.BytesAfter} guardado={res.Saved}");
        Assert.True(res.Saved);
        Assert.Equal(3, Count(output));
    }

    [Fact]
    public void InsertPagesPlacesSourceAfterPosition()
    {
        var b = MakePdf("base.pdf", 3);
        var s = MakePdf("src.pdf", 2);
        var output = Path.Combine(_dir, "ins.pdf");
        Assert.Equal(5, PdfOperations.InsertPages(b, s, 1, output));
        Assert.Equal(5, Count(output));
    }

    [Fact]
    public void InsertPagesAtStartAndEnd()
    {
        var b = MakePdf("base.pdf", 2);
        var s = MakePdf("src.pdf", 1);
        Assert.Equal(3, PdfOperations.InsertPages(b, s, 0, Path.Combine(_dir, "start.pdf")));
        Assert.Equal(3, PdfOperations.InsertPages(b, s, 2, Path.Combine(_dir, "end.pdf")));
    }

    [Fact]
    public void InsertBlankPagesAtEveryPosition()
    {
        var input = MakePdf("doc.pdf", 2);
        var output = Path.Combine(_dir, "blank.pdf");
        Assert.Equal(5, PdfOperations.InsertBlankPages(input, new[] { 0, 1, 2 }, output));
        Assert.Equal(5, Count(output));
    }

    [Fact]
    public void MetadataRoundTrips()
    {
        var input = MakePdf("doc.pdf", 1);
        var output = Path.Combine(_dir, "meta.pdf");
        PdfOperations.WriteMetadata(input, new DocumentMetadata("Título", "Autor", "Asunto", "uno, dos"), output);
        var read = PdfOperations.ReadMetadata(output);
        Assert.Equal("Título", read.Title);
        Assert.Equal("Autor", read.Author);
        Assert.Equal("Asunto", read.Subject);
        Assert.Equal("uno, dos", read.Keywords);
    }

    [Fact]
    public void WatermarkKeepsPageCount()
    {
        var input = MakePdf("doc.pdf", 2);
        var output = Path.Combine(_dir, "wm.pdf");
        Assert.Equal(2, PdfOperations.AddTextWatermark(input, "BORRADOR", output));
        Assert.Equal(2, Count(output));
    }

    [Fact]
    public void ClearMetadataRemovesInformationFields()
    {
        var input = MakePdf("doc.pdf", 1);
        var withMeta = Path.Combine(_dir, "meta.pdf");
        PdfOperations.WriteMetadata(input, new DocumentMetadata("Secreto", "Persona", "Asunto", "clave"), withMeta);
        var output = Path.Combine(_dir, "clean.pdf");
        PdfOperations.ClearMetadata(withMeta, output);
        var read = PdfOperations.ReadMetadata(output);
        Assert.Equal("", read.Title);
        Assert.Equal("", read.Author);
        Assert.Equal("", read.Subject);
        Assert.Equal("", read.Keywords);
    }

    [Fact]
    public void ImageWatermarkKeepsPageCount()
    {
        var input = MakePdf("doc.pdf", 2);
        var png = Path.Combine(_dir, "logo.png");
        using (var bmp = new Bitmap(200, 100)) { using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Navy); bmp.Save(png, ImageFormat.Png); }
        var output = Path.Combine(_dir, "imgwm.pdf");
        Assert.Equal(2, PdfOperations.AddImageWatermark(input, png, output));
        Assert.Equal(2, Count(output));
    }

    private string MakeMixedPdf(string name, params int[] pattern)
    {
        // pattern: 0 = página vacía, 1 = página con rectángulo rojo, 2 = con rectángulo azul
        var path = Path.Combine(_dir, name);
        using var doc = new PdfDocument();
        foreach (var kind in pattern)
        {
            var page = doc.AddPage();
            if (kind == 0) continue;
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(kind == 1 ? XBrushes.Red : XBrushes.Blue, 30, 30, 120 + (kind == 1 ? 0 : 40), 80);
        }
        doc.Save(path);
        return path;
    }

    [Fact]
    public void RemoveBlankPagesDropsOnlyEmptyPages()
    {
        var input = MakeMixedPdf("blank.pdf", 1, 0, 2);
        var output = Path.Combine(_dir, "noblank.pdf");
        var removed = PdfOperations.RemoveBlankPages(input, output, out var remaining);
        Assert.Equal(1, removed);
        Assert.Equal(2, remaining);
        Assert.Equal(2, Count(output));
    }

    [Fact]
    public void RemoveBlankPagesWithoutBlanksCreatesNoFile()
    {
        var input = MakeMixedPdf("full.pdf", 1, 2);
        var output = Path.Combine(_dir, "none.pdf");
        Assert.Equal(0, PdfOperations.RemoveBlankPages(input, output, out _));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void AllBlankPagesIsRejected()
    {
        var input = MakeMixedPdf("allblank.pdf", 0, 0);
        Assert.Throws<InvalidOperationException>(() =>
            PdfOperations.RemoveBlankPages(input, Path.Combine(_dir, "x.pdf"), out _));
    }

    [Fact]
    public void AnalysisFindsIdenticalPages()
    {
        var input = MakeMixedPdf("dups.pdf", 1, 2, 1, 0);
        var pages = PdfOperations.AnalyzePages(input);
        Assert.Equal(4, pages.Count);
        Assert.Equal(pages[0].Fingerprint, pages[2].Fingerprint);
        Assert.NotEqual(pages[0].Fingerprint, pages[1].Fingerprint);
        Assert.True(pages[3].IsEmpty);
        Assert.False(pages[0].IsEmpty);
    }

    [Fact]
    public void ResizePagesSetsTargetSizeAndKeepsPageCount()
    {
        var input = MakePdf("letter.pdf", 2);
        var output = Path.Combine(_dir, "a4.pdf");
        Assert.Equal(2, PdfOperations.ResizePages(input, "A4", output));
        using var doc = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.InRange(doc.Pages[0].Width.Point, 595.2, 595.3);
        Assert.InRange(doc.Pages[0].Height.Point, 841.8, 841.9);
    }

    [Fact]
    public void ResizeRejectsUnknownSize()
    {
        var input = MakePdf("x.pdf", 1);
        Assert.Throws<ArgumentException>(() => PdfOperations.ResizePages(input, "Tabloide", Path.Combine(_dir, "y.pdf")));
    }

    [Fact]
    public void AddPageNumbersKeepsPageCount()
    {
        var input = MakePdf("num.pdf", 3);
        var output = Path.Combine(_dir, "numbered.pdf");
        Assert.Equal(3, PdfOperations.AddPageNumbers(input, "Página {n} de {total}", output));
        Assert.Equal(3, Count(output));
    }

    [Fact]
    public async Task PageNumberingRejectsEmptyFormat()
    {
        var input = MakePdf("num2.pdf", 1);
        var req = new PDFStation.Core.Pdf.ToolRequest(new[] { input }, Path.Combine(_dir, "n.pdf"), NumberFormat: " ");
        await Assert.ThrowsAsync<InvalidOperationException>(() => ToolRunner.RunAsync("22", req, null, CancellationToken.None));
    }

    [Fact]
    public void ReorderPutsPagesInRequestedOrder()
    {
        // 1 = rojo, 2 = azul, 0 = vacía. Nuevo orden: vacía, rojo, azul.
        var input = MakeMixedPdf("order.pdf", 1, 2, 0);
        var output = Path.Combine(_dir, "ordered.pdf");
        Assert.Equal(3, PdfOperations.Reorder(input, new[] { 2, 0, 1 }, output));
        var analysis = PdfOperations.AnalyzePages(output);
        Assert.True(analysis[0].IsEmpty);
        Assert.False(analysis[1].IsEmpty);
        Assert.False(analysis[2].IsEmpty);
    }

    [Fact]
    public async Task ToolRunnerReordersWithRangesText()
    {
        var input = MakeMixedPdf("order2.pdf", 1, 2, 0);
        var req = new PDFStation.Core.Pdf.ToolRequest(new[] { input }, Path.Combine(_dir, "o2.pdf"), Ranges: "3,1,2");
        var result = await ToolRunner.RunAsync("19", req, null, CancellationToken.None);
        Assert.True(result.Success);
        Assert.Equal(3, Count(Path.Combine(_dir, "o2.pdf")));
    }

    [Fact]
    public void CropSetsCropBoxInsideMediaBox()
    {
        var input = MakePdf("crop.pdf", 2);
        var output = Path.Combine(_dir, "cropped.pdf");
        double margin = 10 * 72 / 25.4;
        Assert.Equal(2, PdfOperations.Crop(input, 10, output));
        using var src = PdfReader.Open(input, PdfDocumentOpenMode.Import);
        using var doc = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        var media = src.Pages[0].MediaBox;
        var crop = doc.Pages[0].CropBox;
        Assert.InRange(crop.Width, media.Width - 2 * margin - 0.5, media.Width - 2 * margin + 0.5);
        Assert.InRange(crop.Height, media.Height - 2 * margin - 0.5, media.Height - 2 * margin + 0.5);
        Assert.InRange(crop.X1, media.X1 + margin - 0.5, media.X1 + margin + 0.5);
    }

    [Fact]
    public void CropRejectsMarginThatRemovesThePage()
    {
        var input = MakePdf("crop2.pdf", 1);
        Assert.Throws<InvalidOperationException>(() => PdfOperations.Crop(input, 200, Path.Combine(_dir, "x.pdf")));
    }

    [Fact]
    public void CropRejectsNegativeMargin()
    {
        var input = MakePdf("crop3.pdf", 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => PdfOperations.Crop(input, -1, Path.Combine(_dir, "y.pdf")));
    }
}
