using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using PDFStation.Core.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace PDFStation.Tests;

/// <summary>Pruebas reales de las operaciones adicionales: generan PDF e imágenes en disco y comprueban el resultado.</summary>
public class PdfExtendedTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pdfstation-tests", Guid.NewGuid().ToString("N"));

    public PdfExtendedTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* limpieza best-effort */ }
    }

    private string MakeTextPdf(string name, params string[] lines)
    {
        var path = Path.Combine(_dir, name);
        using var doc = new PdfDocument();
        var page = doc.AddPage();
        using var gfx = XGraphics.FromPdfPage(page);
        var font = new XFont("Arial", 12);
        for (int i = 0; i < lines.Length; i++)
            gfx.DrawString(lines[i], font, XBrushes.Black, 40, 60 + i * 20);
        doc.Save(path);
        return path;
    }

    private string MakePdf(string name, int pages)
    {
        var path = Path.Combine(_dir, name);
        using var doc = new PdfDocument();
        for (int i = 0; i < pages; i++)
        {
            var page = doc.AddPage();
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(XBrushes.Firebrick, 40, 40, 100, 50 + i * 10);
        }
        doc.Save(path);
        return path;
    }

    private static int Count(string path)
    {
        using var doc = PdfReader.Open(path, PdfDocumentOpenMode.Import);
        return doc.PageCount;
    }

    private static string Raw(string path) => Encoding.Latin1.GetString(File.ReadAllBytes(path));

    [Fact]
    public void ProtectAddsEncryptionDictionary()
    {
        var input = MakeTextPdf("plain.pdf", "Documento de prueba");
        var output = Path.Combine(_dir, "protected.pdf");

        PdfExtendedOperations.Protect(input, "clave-123", output);

        Assert.True(File.Exists(output));
        Assert.Contains("/Encrypt", Raw(output));
        Assert.Equal(1, Count(input));
    }

    [Fact]
    public void InterleaveAlternatesPagesOfTwoDocuments()
    {
        var a = MakePdf("a.pdf", 2);
        var b = MakePdf("b.pdf", 3);
        var output = Path.Combine(_dir, "interleaved.pdf");

        var pages = PdfExtendedOperations.Interleave(a, b, output);

        Assert.Equal(5, pages);
        Assert.Equal(5, Count(output));
    }

    [Fact]
    public void AddBookmarksCreatesOutlines()
    {
        var input = MakePdf("book.pdf", 3);
        var output = Path.Combine(_dir, "bookmarks.pdf");

        PdfExtendedOperations.AddBookmarks(input, output);

        Assert.Contains("/Outlines", Raw(output));
        Assert.Contains("/Count 3", Raw(output)); // tres marcadores, uno por página
    }

    [Fact]
    public void SanitizeRemovesOpenActionAndKeepsPages()
    {
        var input = MakePdf("sanitize.pdf", 2);
        var output = Path.Combine(_dir, "clean.pdf");

        var pages = PdfExtendedOperations.Sanitize(input, output);

        Assert.Equal(2, pages);
        Assert.DoesNotContain("/JavaScript", Raw(output));
    }

    [Fact]
    public void ExportTextWritesTheTextOfTheDocument()
    {
        var input = MakeTextPdf("texto.pdf", "Hola PDFStation", "Segunda línea");
        var output = Path.Combine(_dir, "texto.txt");

        var withText = PdfExtendedOperations.ExportText(input, "txt", output);
        var text = File.ReadAllText(output);

        Assert.Equal(1, withText);
        Assert.Contains("Hola PDFStation", text);
        Assert.Contains("Página 1", text);
    }

    [Fact]
    public void ExportTextRejectsPdfWithoutTextLayer()
    {
        var input = MakePdf("sin-texto.pdf", 1); // solo gráficos, sin texto
        var output = Path.Combine(_dir, "no.txt");

        var ex = Assert.Throws<InvalidOperationException>(() => PdfExtendedOperations.ExportText(input, "txt", output));

        Assert.Contains("capa de texto", ex.Message);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void FindSensitiveDetectsValidRutEmailAndCardButNotInvalidRut()
    {
        // RUT 12.345.678-5 es válido (dígito verificador 5). 12.345.678-9 no lo es.
        var input = MakeTextPdf("datos.pdf",
            "RUT 12.345.678-5 y contacto ana@ejemplo.cl",
            "Tarjeta 4111 1111 1111 1111",
            "Otro RUT 12.345.678-9");

        var lines = PdfExtendedOperations.FindSensitive(input);
        var joined = string.Join("\n", lines);

        Assert.Contains("RUT", joined);
        Assert.Contains("correo", joined);
        Assert.Contains("tarjeta", joined);
        Assert.Equal(1, lines.Count(l => l.Contains("RUT")));
        Assert.DoesNotContain("ana@ejemplo.cl", joined); // enmascarado
    }

    [Fact]
    public void CompareReportsDifferentPages()
    {
        var a = MakeTextPdf("a-texto.pdf", "Contrato versión uno", "Cláusula común");
        var b = MakeTextPdf("b-texto.pdf", "Contrato versión dos", "Cláusula común");

        var lines = PdfExtendedOperations.Compare(a, b);
        var joined = string.Join("\n", lines);

        Assert.Contains("distinta", joined);
        Assert.Contains("Solo en A: Contrato versión uno", joined);
        Assert.Contains("Solo en B: Contrato versión dos", joined);
    }

    [Fact]
    public void AnalyzeStructureReportsPagesAndTextLayer()
    {
        var input = MakeTextPdf("estructura.pdf", "Texto");

        var lines = PdfExtendedOperations.AnalyzeStructure(input);
        var joined = string.Join("\n", lines);

        Assert.Contains("Páginas: 1", joined);
        Assert.Contains("Capa de texto: sí", joined);
    }

    [Fact]
    public void SetBackgroundAndStampKeepPageCount()
    {
        var input = MakeTextPdf("base.pdf", "Contenido");
        var bg = Path.Combine(_dir, "bg.pdf");
        var stamped = Path.Combine(_dir, "stamped.pdf");

        PdfExtendedOperations.SetBackground(input, "#F5F5F0", bg);
        PdfExtendedOperations.StampText(bg, "Página {n} de {total}", "footer", stamped);

        Assert.Equal(1, Count(stamped));
        Assert.Contains("Página 1 de 1", ExtractText(stamped));
    }

    [Fact]
    public void InsertQrAddsImageToEveryPage()
    {
        var input = MakePdf("qr.pdf", 2);
        var output = Path.Combine(_dir, "qr-out.pdf");

        var pages = PdfExtendedOperations.InsertQr(input, "https://ejemplo.cl/doc/123", output);

        Assert.Equal(2, pages);
        Assert.Contains("/XObject", Raw(output));
    }

    [Fact]
    public void ConvertRastersMakesGrayscaleAndBlackAndWhite()
    {
        var path = Path.Combine(_dir, "color.png");
        using (var bmp = new Bitmap(20, 20, PixelFormat.Format24bppRgb))
        {
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.FromArgb(200, 40, 40)); // rojo apagado
            bmp.Save(path, ImageFormat.Png);
        }

        PdfExtendedOperations.ConvertRasters(new[] { path }, blackAndWhite: false);
        using (var gray = new Bitmap(path))
        {
            var c = gray.GetPixel(5, 5);
            Assert.True(c.R == c.G && c.G == c.B, "El píxel debe quedar en gris.");
        }

        PdfExtendedOperations.ConvertRasters(new[] { path }, blackAndWhite: true);
        using (var bw = new Bitmap(path))
        {
            var c = bw.GetPixel(5, 5);
            Assert.True(c.R is 0 or 255, "El píxel debe ser negro o blanco.");
            Assert.Equal(c.R, c.G);
        }
    }

    [Fact]
    public void ExtractImagesSavesEmbeddedPicture()
    {
        var imgPath = Path.Combine(_dir, "foto.png");
        using (var bmp = new Bitmap(64, 64, PixelFormat.Format24bppRgb))
        {
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.SteelBlue);
            bmp.Save(imgPath, ImageFormat.Png);
        }
        var pdfPath = Path.Combine(_dir, "con-imagen.pdf");
        using (var doc = new PdfDocument())
        {
            var page = doc.AddPage();
            using var gfx = XGraphics.FromPdfPage(page);
            using var img = XImage.FromFile(imgPath);
            gfx.DrawImage(img, 40, 40, 128, 128);
            doc.Save(pdfPath);
        }
        var outDir = Path.Combine(_dir, "imagenes");

        var (saved, skipped, files) = PdfExtendedOperations.ExtractImages(pdfPath, outDir, CancellationToken.None);

        Assert.True(saved >= 1, $"Se esperaba al menos una imagen; omitidas: {skipped}.");
        Assert.All(files, f => Assert.True(File.Exists(f)));
    }

    [Fact]
    public async Task GrayscaleToolRunsEndToEndThroughToolRunner()
    {
        var input = MakeTextPdf("gris.pdf", "Texto en color");
        var output = Path.Combine(_dir, "gris-out.pdf");

        var result = await ToolRunner.RunAsync("61", new ToolRequest(new[] { input }, output), null, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(1, Count(output));
        Assert.Equal(1, result.Pages);
    }

    [Fact]
    public async Task ProtectRequiresAPassword()
    {
        var input = MakePdf("sin-clave.pdf", 1);
        var output = Path.Combine(_dir, "sin-clave-out.pdf");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ToolRunner.RunAsync("18", new ToolRequest(new[] { input }, output, Text: ""), null, CancellationToken.None));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void AddWebLinksCreatesUriAnnotationOnEveryPage()
    {
        var input = MakePdf("enlaces.pdf", 2);
        var output = Path.Combine(_dir, "enlaces-out.pdf");

        var pages = PdfExtendedOperations.AddWebLinks(input, "https://ejemplo.cl/doc", output);

        Assert.Equal(2, pages);
        var raw = Raw(output);
        Assert.Contains("/URI", raw);
        Assert.Contains("https://ejemplo.cl/doc", raw);
    }

    [Fact]
    public void AddWebLinksRejectsNonWebAddress()
    {
        var input = MakePdf("enlaces2.pdf", 1);
        Assert.Throws<ArgumentException>(() => PdfExtendedOperations.AddWebLinks(input, "javascript:alert(1)", Path.Combine(_dir, "x.pdf")));
    }

    private static string ExtractText(string path)

        => string.Join("\n", PdfExtendedOperations.ExtractPageTexts(path));
}
