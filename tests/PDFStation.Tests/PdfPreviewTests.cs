using PDFStation.Core.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Xunit;

namespace PDFStation.Tests;

/// <summary>Pruebas reales de la vista previa: renderiza páginas de un PDF generado a PNG en memoria.</summary>
public class PdfPreviewTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pdfstation-tests", Guid.NewGuid().ToString("N"));

    public PdfPreviewTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* limpieza best-effort */ }
    }

    [Fact]
    public async Task RenderPagePngReturnsPngOfRequestedWidth()
    {
        var path = Path.Combine(_dir, "preview.pdf");
        using (var doc = new PdfDocument())
        {
            var page = doc.AddPage();
            page.Width = XUnit.FromPoint(300);
            page.Height = XUnit.FromPoint(400);
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(XBrushes.Firebrick, 20, 20, 120, 80);
            doc.Save(path);
        }

        var bytes = await PdfRenderer.RenderPagePngAsync(path, 0, 300, CancellationToken.None);

        // Firma PNG: 89 50 4E 47
        Assert.True(bytes.Length > 100);
        Assert.Equal(0x89, bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'N', bytes[2]);
        Assert.Equal((byte)'G', bytes[3]);

        // Ancho en el encabezado IHDR (bytes 16-19, big-endian)
        int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        Assert.Equal(300, width);
    }
}
