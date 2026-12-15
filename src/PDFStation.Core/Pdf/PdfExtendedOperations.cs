using System.Text;
using System.Text.RegularExpressions;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Security;
using PdfSharp.Pdf.IO;
using QRCoder;
using UglyToad.PdfPig.Content;

namespace PDFStation.Core.Pdf;

/// <summary>
/// Operaciones adicionales: seguridad, marcadores, intercalado, fondos, sellos, códigos QR,
/// extracción de texto e imágenes, y análisis. Usa PDFsharp 1.50 (escritura) y PdfPig (lectura, Apache-2.0).
/// </summary>
public static class PdfExtendedOperations
{
    // ---------- Seguridad ----------

    /// <summary>Cifra el PDF con una contraseña de apertura (RC4 128 bits de PDFsharp) y guarda una copia nueva.</summary>
    public static int Protect(string input, string userPassword, string output)
    {
        if (string.IsNullOrEmpty(userPassword)) throw new ArgumentException("Indique una contraseña.");
        using var doc = PdfOperations.OpenModify(input);
        doc.SecuritySettings.UserPassword = userPassword;
        // Contraseña de propietario aleatoria: quien abre el archivo no conoce la del propietario.
        doc.SecuritySettings.OwnerPassword = Guid.NewGuid().ToString("N");
        doc.SecuritySettings.DocumentSecurityLevel = PdfDocumentSecurityLevel.Encrypted128Bit;
        return PdfOperations.SaveNew(doc, output);
    }

    /// <summary>Elimina JavaScript, acciones de apertura, anotaciones y adjuntos embebidos; limpia los metadatos.</summary>
    public static int Sanitize(string input, string output)
    {
        using var doc = PdfOperations.OpenModify(input);
        var catalog = doc.Internals.Catalog;
        catalog.Elements.Remove("/Names");        // JavaScript y adjuntos embebidos
        catalog.Elements.Remove("/OpenAction");   // acción al abrir
        catalog.Elements.Remove("/AA");           // acciones adicionales del documento
        foreach (PdfPage page in doc.Pages)
        {
            page.Elements.Remove("/Annots");      // anotaciones (enlaces, adjuntos, scripts)
            page.Elements.Remove("/AA");
        }
        doc.Info.Title = "";
        doc.Info.Author = "";
        doc.Info.Subject = "";
        doc.Info.Keywords = "";
        doc.Info.Creator = "";
        return PdfOperations.SaveNew(doc, output);
    }

    // ---------- Páginas y marcadores ----------

    /// <summary>Crea un marcador por página ("Página N") en el panel de marcadores.</summary>
    public static int AddBookmarks(string input, string output)
    {
        using var doc = PdfOperations.OpenModify(input);
        for (int i = 0; i < doc.PageCount; i++)
            doc.Outlines.Add($"Página {i + 1}", doc.Pages[i], true);
        return PdfOperations.SaveNew(doc, output);
    }

    /// <summary>Intercala las páginas de dos documentos: A1, B1, A2, B2… (si uno es más corto, el resto sigue con el otro).</summary>
    public static int Interleave(string first, string second, string output)
    {
        using var a = PdfOperations.OpenImport(first);
        using var b = PdfOperations.OpenImport(second);
        using var outDoc = new PdfDocument();
        int max = Math.Max(a.PageCount, b.PageCount);
        for (int i = 0; i < max; i++)
        {
            if (i < a.PageCount) outDoc.AddPage(a.Pages[i]);
            if (i < b.PageCount) outDoc.AddPage(b.Pages[i]);
        }
        return PdfOperations.SaveNew(outDoc, output);
    }

    // ---------- Superposición (sellos, encabezados, fondos, QR) ----------

    /// <summary>Pinta un color de fondo detrás del contenido de cada página (solo se ve donde el contenido es transparente).</summary>
    public static int SetBackground(string input, string hexColor, string output)
    {
        var color = ParseHexColor(hexColor);
        using var doc = PdfOperations.OpenModify(input);
        var brush = new XSolidBrush(color);
        foreach (PdfPage page in doc.Pages)
        {
            using var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Prepend);
            gfx.DrawRectangle(brush, 0, 0, page.Width.Point, page.Height.Point);
        }
        return PdfOperations.SaveNew(doc, output);
    }

    /// <summary>
    /// Escribe un texto en cada página. Plantilla: {n} = número de página, {total} = total, {fecha} = fecha de hoy.
    /// position: "footer" (pie centrado), "header" (encabezado centrado), "stamp" (timbre arriba a la derecha),
    /// "bates" (pie a la derecha, con número de página).
    /// </summary>
    public static int StampText(string input, string template, string position, string output)
    {
        if (string.IsNullOrWhiteSpace(template)) throw new ArgumentException("Escriba el texto a colocar.");
        using var doc = PdfOperations.OpenModify(input);
        var font = new XFont("Arial", 9, XFontStyle.Regular);
        var brush = new XSolidBrush(XColor.FromArgb(255, 60, 60, 60));
        int total = doc.PageCount;
        var fecha = DateTime.Now.ToString("dd/MM/yyyy");
        for (int i = 0; i < total; i++)
        {
            var page = doc.Pages[i];
            double w = page.Width.Point, h = page.Height.Point;
            var text = template.Replace("{n}", (i + 1).ToString())
                               .Replace("{total}", total.ToString())
                               .Replace("{fecha}", fecha);
            using var gfx = XGraphics.FromPdfPage(page);
            switch (position)
            {
                case "header":
                    gfx.DrawString(text, font, brush, new XRect(0, 14, w, 16), XStringFormats.TopCenter);
                    break;
                case "stamp":
                    gfx.DrawString(text, font, brush, new XRect(0, 14, w - 24, 16), XStringFormats.TopRight);
                    break;
                case "bates":
                    gfx.DrawString(text, font, brush, new XRect(0, h - 26, w - 24, 16), XStringFormats.BottomRight);
                    break;
                default:
                    gfx.DrawString(text, font, brush, new XRect(0, h - 26, w, 16), XStringFormats.BottomCenter);
                    break;
            }
        }
        return PdfOperations.SaveNew(doc, output);
    }

    /// <summary>
    /// Agrega un hipervínculo web en la parte inferior izquierda de cada página, con el texto visible del enlace.
    /// Solo se admiten direcciones http o https.
    /// </summary>
    public static int AddWebLinks(string input, string url, string output)
    {
        url = (url ?? "").Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            throw new ArgumentException("El enlace debe empezar por http:// o https://.");
        using var doc = PdfOperations.OpenModify(input);
        var font = new XFont("Arial", 8, XFontStyle.Underline);
        var brush = new XSolidBrush(XColor.FromArgb(255, 0, 90, 180));
        foreach (PdfPage page in doc.Pages)
        {
            double h = page.Height.Point;
            var rect = new XRect(36, h - 40, 260, 16);
            using (var gfx = XGraphics.FromPdfPage(page))
                gfx.DrawString("Enlace: " + url, font, brush, rect, XStringFormats.CenterLeft);
            page.AddWebLink(new PdfRectangle(rect), url);
        }
        return PdfOperations.SaveNew(doc, output);
    }

    /// <summary>Coloca un código QR (abajo a la izquierda) en cada página con el contenido indicado.</summary>
    public static int InsertQr(string input, string content, string output)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Escriba el contenido del código QR.");
        var data = new QRCodeGenerator().CreateQrCode(content.Trim(), QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(20);
        using var doc = PdfOperations.OpenModify(input);
        const double size = 72; // 1 pulgada
        for (int i = 0; i < doc.PageCount; i++)
        {
            var page = doc.Pages[i];
            using var gfx = XGraphics.FromPdfPage(page);
            using var ms = new MemoryStream(png);
            using var img = XImage.FromStream(ms);
            gfx.DrawImage(img, 18, page.Height.Point - size - 18, size, size);
        }
        return PdfOperations.SaveNew(doc, output);
    }

    // ---------- Texto e imágenes (PdfPig) ----------

    /// <summary>Texto de cada página (índice base 0). Las páginas sin capa de texto devuelven cadena vacía.</summary>
    public static IReadOnlyList<string> ExtractPageTexts(string input)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input);
        var texts = new List<string>(doc.NumberOfPages);
        foreach (var page in doc.GetPages())
            texts.Add(page.Text ?? "");
        return texts;
    }

    /// <summary>Exporta el texto a TXT, Markdown o HTML. Devuelve el número de páginas con texto.</summary>
    public static int ExportText(string input, string format, string output)
    {
        var texts = ExtractPageTexts(input);
        int withText = texts.Count(t => !string.IsNullOrWhiteSpace(t));
        if (withText == 0)
            throw new InvalidOperationException("El PDF no tiene capa de texto (probablemente es un escaneo). Extraer el texto requiere OCR, que aún no está disponible.");
        var sb = new StringBuilder();
        switch (format)
        {
            case "md":
                for (int i = 0; i < texts.Count; i++)
                    sb.AppendLine($"## Página {i + 1}").AppendLine().AppendLine(texts[i].Trim()).AppendLine();
                break;
            case "html":
                sb.AppendLine("<!DOCTYPE html>").AppendLine("<html lang=\"es\"><head><meta charset=\"utf-8\">")
                  .AppendLine($"<title>{System.Net.WebUtility.HtmlEncode(Path.GetFileNameWithoutExtension(input))}</title></head><body>");
                for (int i = 0; i < texts.Count; i++)
                    sb.AppendLine($"<section><h2>Página {i + 1}</h2><pre>{System.Net.WebUtility.HtmlEncode(texts[i].Trim())}</pre></section>");
                sb.AppendLine("</body></html>");
                break;
            default:
                for (int i = 0; i < texts.Count; i++)
                    sb.AppendLine($"----- Página {i + 1} -----").AppendLine(texts[i].Trim()).AppendLine();
                break;
        }
        OutputGuard.WriteBytesAtomic(Encoding.UTF8.GetBytes(sb.ToString()), output);
        return withText;
    }

    /// <summary>Guarda las imágenes que PdfPig puede decodificar como PNG. Devuelve (guardadas, omitidas).</summary>
    public static (int Saved, int Skipped, IReadOnlyList<string> Files) ExtractImages(string input, string outputDir, CancellationToken ct)
    {
        Directory.CreateDirectory(outputDir);
        var baseName = Path.GetFileNameWithoutExtension(input);
        var files = new List<string>();
        int skipped = 0;
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input);
        foreach (var page in doc.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            int k = 0;
            foreach (var image in page.GetImages())
            {
                k++;
                if (image.TryGetPng(out var png) && png != null)
                {
                    var path = OutputGuard.UniquePath(Path.Combine(outputDir, $"{baseName}_p{page.Number:000}_{k:00}.png"));
                    File.WriteAllBytes(path, png);
                    files.Add(path);
                }
                else
                {
                    skipped++;
                }
            }
        }
        return (files.Count, skipped, files);
    }

    /// <summary>Convierte imágenes de página a escala de grises o a blanco y negro (umbral 50 %). Escribe PNG en el mismo sitio.</summary>
    public static void ConvertRasters(IEnumerable<string> pngPaths, bool blackAndWhite)
    {
        foreach (var path in pngPaths)
        {
            using var src = new System.Drawing.Bitmap(path);
            using var dst = new System.Drawing.Bitmap(src.Width, src.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            var rect = new System.Drawing.Rectangle(0, 0, src.Width, src.Height);
            var sData = src.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            var dData = dst.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                int bytes = Math.Abs(sData.Stride) * src.Height;
                var buf = new byte[bytes];
                System.Runtime.InteropServices.Marshal.Copy(sData.Scan0, buf, 0, bytes);
                for (int y = 0; y < src.Height; y++)
                {
                    int row = y * sData.Stride;
                    for (int x = 0; x < src.Width; x++)
                    {
                        int p = row + x * 3; // BGR
                        int gray = (int)(0.299 * buf[p + 2] + 0.587 * buf[p + 1] + 0.114 * buf[p]);
                        byte v = blackAndWhite ? (byte)(gray >= 128 ? 255 : 0) : (byte)gray;
                        buf[p] = buf[p + 1] = buf[p + 2] = v;
                    }
                }
                System.Runtime.InteropServices.Marshal.Copy(buf, 0, dData.Scan0, bytes);
            }
            finally
            {
                src.UnlockBits(sData);
                dst.UnlockBits(dData);
            }
            src.Dispose();
            dst.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    // ---------- Análisis ----------

    private static readonly Regex EmailRx = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
    private static readonly Regex RutRx = new(@"\b\d{1,2}\.?\d{3}\.?\d{3}-[\dkK]\b", RegexOptions.Compiled);
    private static readonly Regex PhoneRx = new(@"(?<!\d)(\+?56\s?)?9\s?\d{4}\s?\d{4}(?!\d)", RegexOptions.Compiled);
    private static readonly Regex CardRx = new(@"(?<!\d)(?:\d[ -]?){13,19}(?!\d)", RegexOptions.Compiled);

    /// <summary>Busca RUT (con dígito verificador válido), correos, teléfonos móviles chilenos y números de tarjeta (Luhn).
    /// Los valores se muestran enmascarados para no copiar datos completos en el informe.</summary>
    public static IReadOnlyList<string> FindSensitive(string input)
    {
        var texts = ExtractPageTexts(input);
        var lines = new List<string>();
        int hits = 0;
        for (int i = 0; i < texts.Count; i++)
        {
            foreach (Match m in EmailRx.Matches(texts[i])) { lines.Add($"Página {i + 1}: correo {Mask(m.Value)}"); hits++; }
            foreach (Match m in RutRx.Matches(texts[i]))
                if (ValidRut(m.Value)) { lines.Add($"Página {i + 1}: RUT {Mask(m.Value)}"); hits++; }
            foreach (Match m in PhoneRx.Matches(texts[i])) { lines.Add($"Página {i + 1}: teléfono móvil {Mask(m.Value)}"); hits++; }
            foreach (Match m in CardRx.Matches(texts[i]))
            {
                var digits = new string(m.Value.Where(char.IsDigit).ToArray());
                if (digits.Length >= 13 && digits.Length <= 19 && PassesLuhn(digits)) { lines.Add($"Página {i + 1}: posible tarjeta {Mask(m.Value)}"); hits++; }
            }
        }
        lines.Insert(0, hits == 0 ? "No se encontró información sensible en el texto." : $"Coincidencias: {hits}");
        return lines;
    }

    /// <summary>Informe de estructura: páginas, tamaños, fuentes, imágenes, capa de texto y metadatos.</summary>
    public static IReadOnlyList<string> AnalyzeStructure(string input)
    {
        var lines = new List<string> { $"Archivo: {Path.GetFileName(input)}" };
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input);
        lines.Add($"Páginas: {doc.NumberOfPages}");
        var info = doc.Information;
        lines.Add($"Título: {info.Title}");
        lines.Add($"Autor: {info.Author}");
        lines.Add($"Productor: {info.Producer}");
        lines.Add("");
        int pageNo = 0;
        var fonts = new SortedSet<string>();
        int totalImages = 0;
        bool anyText = false;
        foreach (var page in doc.GetPages())
        {
            pageNo++;
            var imgs = page.GetImages().Count();
            totalImages += imgs;
            var pageFonts = page.Letters.Select(l => l.FontName).Where(f => !string.IsNullOrEmpty(f)).Distinct().ToList();
            foreach (var f in pageFonts) fonts.Add(f!);
            if (page.Letters.Count > 0) anyText = true;
            lines.Add($"Página {pageNo}: {page.Width:0} × {page.Height:0} pt, {page.Letters.Count} caracteres, {imgs} imagen(es)");
        }
        lines.Add("");
        lines.Add($"Fuentes ({fonts.Count}): {string.Join(", ", fonts)}");
        lines.Add($"Imágenes totales: {totalImages}");
        lines.Add(anyText ? "Capa de texto: sí" : "Capa de texto: no (probablemente escaneado; el texto no se puede extraer sin OCR)");
        return lines;
    }

    /// <summary>Compara el texto de dos documentos página a página y lista las líneas que solo aparecen en uno.</summary>
    public static IReadOnlyList<string> Compare(string first, string second)
    {
        var a = ExtractPageTexts(first);
        var b = ExtractPageTexts(second);
        var lines = new List<string>
        {
            $"Documento A: {Path.GetFileName(first)} ({a.Count} páginas)",
            $"Documento B: {Path.GetFileName(second)} ({b.Count} páginas)",
            ""
        };
        int max = Math.Max(a.Count, b.Count);
        int differing = 0;
        for (int i = 0; i < max; i++)
        {
            var ta = i < a.Count ? a[i] : "";
            var tb = i < b.Count ? b[i] : "";
            if (NormalizeText(ta) == NormalizeText(tb)) continue;
            differing++;
            lines.Add($"Página {i + 1}: distinta");
            var la = NormalizeLines(ta);
            var lb = NormalizeLines(tb);
            foreach (var l in la.Except(lb)) lines.Add($"  Solo en A: {l}");
            foreach (var l in lb.Except(la)) lines.Add($"  Solo en B: {l}");
        }
        lines.Insert(3, differing == 0 ? "Resultado: el texto es idéntico en todas las páginas." : $"Resultado: {differing} página(s) con diferencias de texto.");
        return lines;
    }

    // ---------- Utilidades ----------

    private static string NormalizeText(string s) => string.Join(" ", s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static IReadOnlyList<string> NormalizeLines(string s) =>
        s.Split('\n').Select(l => NormalizeText(l)).Where(l => l.Length > 0).Distinct().ToList();

    private static string Mask(string value)
    {
        var v = value.Trim();
        if (v.Length <= 4) return new string('*', v.Length);
        return v[..2] + new string('*', v.Length - 4) + v[^2..];
    }

    private static bool ValidRut(string rut)
    {
        var clean = rut.Replace(".", "").Replace("-", "").ToUpperInvariant();
        if (clean.Length < 2) return false;
        var body = clean[..^1];
        var dv = clean[^1];
        if (!body.All(char.IsDigit)) return false;
        int sum = 0, factor = 2;
        for (int i = body.Length - 1; i >= 0; i--)
        {
            sum += (body[i] - '0') * factor;
            factor = factor == 7 ? 2 : factor + 1;
        }
        int r = 11 - sum % 11;
        char expected = r == 11 ? '0' : r == 10 ? 'K' : (char)('0' + r);
        return dv == expected;
    }

    private static bool PassesLuhn(string digits)
    {
        int sum = 0; bool alt = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (alt) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
            alt = !alt;
        }
        return sum % 10 == 0;
    }

    private static XColor ParseHexColor(string hex)
    {
        var h = (hex ?? "").Trim().TrimStart('#');
        if (h.Length != 6 || !int.TryParse(h, System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            throw new ArgumentException("El color debe tener el formato #RRGGBB (por ejemplo #F5F5F0).");
        return XColor.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
    }
}
