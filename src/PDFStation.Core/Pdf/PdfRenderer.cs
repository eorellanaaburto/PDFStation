using System.Drawing;
using System.Drawing.Imaging;
using Windows.Storage.Streams;
using WinPdf = Windows.Data.Pdf;

namespace PDFStation.Core.Pdf;

/// <summary>Renderiza páginas PDF a imágenes usando el motor de Windows (Windows.Data.Pdf).</summary>
public static class PdfRenderer
{
    public enum OutputImageFormat { Png, Jpeg }

    /// <summary>Renderiza las páginas indicadas (índices base 0; null = todas). Devuelve las rutas creadas.</summary>
    public static async Task<IReadOnlyList<string>> RenderAsync(string input, IReadOnlyList<int>? pages, string outputDir,
        int dpi, OutputImageFormat format, CancellationToken ct, IProgress<int>? progress = null)
    {
        if (dpi < 36 || dpi > 1200) throw new ArgumentOutOfRangeException(nameof(dpi), "La resolución debe estar entre 36 y 1200 ppp.");
        Directory.CreateDirectory(outputDir);
        using var fs = File.OpenRead(input);
        WinPdf.PdfDocument doc;
        try
        {
            doc = await WinPdf.PdfDocument.LoadFromStreamAsync(fs.AsRandomAccessStream());
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Windows no pudo abrir '{Path.GetFileName(input)}' (¿dañado o protegido?). {ex.Message}", ex);
        }

        var indexes = pages ?? Enumerable.Range(0, (int)doc.PageCount).ToList();
        var baseName = Path.GetFileNameWithoutExtension(input);
        var ext = format == OutputImageFormat.Png ? ".png" : ".jpg";
        var outputs = new List<string>();
        int done = 0;

        foreach (var idx in indexes)
        {
            ct.ThrowIfCancellationRequested();
            using var page = doc.GetPage((uint)idx);
            // PdfPage.Size de Windows.Data.Pdf se expresa en DIP (1/96 in) -> píxeles al ppp solicitado
            double wPx = page.Size.Width * dpi / 96.0;
            double hPx = page.Size.Height * dpi / 96.0;
            var options = new WinPdf.PdfPageRenderOptions
            {
                DestinationWidth = (uint)Math.Max(1, Math.Round(wPx)),
                DestinationHeight = (uint)Math.Max(1, Math.Round(hPx))
            };

            using var ms = new InMemoryRandomAccessStream();
            await page.RenderToStreamAsync(ms, options);
            ms.Seek(0);
            using var pngStream = ms.AsStreamForRead();
            using var rendered = Image.FromStream(pngStream);

            // Fondo blanco: el documento conserva sus colores; la composición solo evita transparencias
            using var canvas = new Bitmap(rendered.Width, rendered.Height, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.White);
                g.DrawImage(rendered, 0, 0, rendered.Width, rendered.Height);
            }

            var path = OutputGuard.UniquePath(Path.Combine(outputDir, $"{baseName}_p{idx + 1:000}{ext}"));
            if (format == OutputImageFormat.Png)
            {
                canvas.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            else
            {
                canvas.Save(path, GetJpegEncoder(), CreateQuality(92));
            }
            outputs.Add(path);
            progress?.Report(++done);
        }
        return outputs;
    }

    /// <summary>Renderiza una página (índice base 0) a PNG en memoria, de ancho fijo, solo para la vista previa.</summary>
    public static async Task<byte[]> RenderPagePngAsync(string input, int pageIndex, int widthPx, CancellationToken ct)
    {
        if (widthPx < 16 || widthPx > 4000) throw new ArgumentOutOfRangeException(nameof(widthPx));
        using var fs = File.OpenRead(input);
        WinPdf.PdfDocument doc;
        try
        {
            doc = await WinPdf.PdfDocument.LoadFromStreamAsync(fs.AsRandomAccessStream());
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Windows no pudo abrir '{Path.GetFileName(input)}' (¿dañado o protegido?). {ex.Message}", ex);
        }

        using var page = doc.GetPage((uint)pageIndex);
        double ratio = page.Size.Height / page.Size.Width;
        var options = new WinPdf.PdfPageRenderOptions
        {
            DestinationWidth = (uint)widthPx,
            DestinationHeight = (uint)Math.Max(1, Math.Round(widthPx * ratio))
        };

        using var ms = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(ms, options);
        ct.ThrowIfCancellationRequested();
        ms.Seek(0);
        using var read = ms.AsStreamForRead();
        using var mem = new MemoryStream();
        await read.CopyToAsync(mem, ct);
        return mem.ToArray();
    }

    private static System.Drawing.Imaging.ImageCodecInfo GetJpegEncoder() =>
        ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);

    private static EncoderParameters CreateQuality(long quality)
    {
        var p = new EncoderParameters(1);
        p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
        return p;
    }
}

