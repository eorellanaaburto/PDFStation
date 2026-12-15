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
    /// Busca y reemplaza texto existente en todas las páginas (biblioteca Aspose.PDF FOSS, MIT).
    /// No escribe nada si no hay coincidencias. Devuelve las páginas y el número de fragmentos reemplazados.
    /// Nota: al reemplazar, el texto nuevo puede quedar con espaciado distinto al original.
    /// </summary>
    public static (int Pages, int Replaced) ReplaceText(string input, string find, string replacement, string output)
    {
        if (string.IsNullOrEmpty(find)) throw new ArgumentException("Escriba el texto a buscar.");
        using var doc = new Aspose.Pdf.Document(input);
        int replaced = 0;
        for (int i = 1; i <= doc.Pages.Count; i++)
        {
            var absorber = new Aspose.Pdf.Text.TextFragmentAbsorber(find);
            doc.Pages[i].Accept(absorber);
            foreach (Aspose.Pdf.Text.TextFragment fragment in absorber.TextFragments)
            {
                fragment.Text = replacement ?? "";
                replaced++;
            }
        }
        int pages = doc.Pages.Count;
        if (replaced == 0) return (pages, 0);
        using var ms = new MemoryStream();
        doc.Save(ms);
        OutputGuard.WriteBytesAtomic(ms.ToArray(), output);
        return (pages, replaced);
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

    /// <summary>
    /// Convierte el PDF a un .docx (Word) conservando párrafos, tamaños de letra, negritas, cursivas e imágenes.
    /// Es una aproximación: el texto se reordena en párrafos según su posición en la página. Tablas, columnas
    /// complejas y la posición exacta de las imágenes no se reproducen fielmente.
    /// </summary>
    public static int ExportWord(string input, string output)
    {
        // ClipPaths: necesario para que las líneas de las tablas (rectángulos) se detecten.
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input, new UglyToad.PdfPig.ParsingOptions { ClipPaths = true });
        var pages = doc.GetPages().ToList();
        var sizes = pages.SelectMany(p => p.Letters).Where(l => l.PointSize > 0).Select(l => Math.Round(l.PointSize)).ToList();
        double bodySize = sizes.Count == 0 ? 11 : sizes.GroupBy(s => s).OrderByDescending(g => g.Count()).First().Key;

        var body = new System.Text.StringBuilder();
        var media = new List<(string Id, string Name, byte[] Bytes)>();
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            // Tablas con líneas visibles: se exportan como tablas de Word, y sus palabras no se repiten como párrafos.
            var lattice = Tabula.PdfPigExtensions.GetTablesLattice(page).Where(t => t.Rows.Count > 0).ToList();
            var tables = lattice.Concat(FindStreamTables(page, lattice)).ToList();
            var words = page.GetWords()
                .Where(w => !string.IsNullOrWhiteSpace(w.Text) && !tables.Any(t => InsideTable(w, t)))
                .ToList();
            var items = BuildParagraphs(words, bodySize)
                .Concat(tables.Select(t => (Top: t.Top, Xml: TableXml(t))))
                .OrderByDescending(x => x.Top);
            foreach (var item in items) body.Append(item.Xml);
            foreach (var image in page.GetImages())
            {
                if (!image.TryGetPng(out var png) || png == null) continue;
                int n = media.Count + 1;
                var id = $"rIdImg{n}";
                media.Add((id, $"image{n}.png", png));
                double w = image.Bounds.Width > 0 ? image.Bounds.Width : 200;
                double h = image.Bounds.Height > 0 ? image.Bounds.Height : 200;
                const double maxWidth = 432; // 6 pulgadas
                if (w > maxWidth) { h *= maxWidth / w; w = maxWidth; }
                body.Append(ImageParagraph(id, n, (long)(w * 12700), (long)(h * 12700)));
            }
            if (i < pages.Count - 1) body.Append("<w:p><w:r><w:br w:type=\"page\"/></w:r></w:p>");
        }
        if (body.Length == 0) body.Append("<w:p/>");

        const string xmlHeader = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
        var contentTypes = xmlHeader +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Default Extension=\"png\" ContentType=\"image/png\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "</Types>";
        const string rels = xmlHeader +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
            "</Relationships>";
        var docRels = xmlHeader +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            string.Concat(media.Select(m => $"<Relationship Id=\"{m.Id}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"media/{m.Name}\"/>")) +
            "</Relationships>";
        var document = xmlHeader +
            "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" " +
            "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" " +
            "xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\"><w:body>" +
            body + "<w:sectPr/></w:body></w:document>";

        byte[] bytes;
        using (var ms = new MemoryStream())
        {
            using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                WriteEntry(zip, "[Content_Types].xml", contentTypes);
                WriteEntry(zip, "_rels/.rels", rels);
                WriteEntry(zip, "word/document.xml", document);
                WriteEntry(zip, "word/_rels/document.xml.rels", docRels);
                foreach (var m in media)
                {
                    using var stream = zip.CreateEntry("word/media/" + m.Name).Open();
                    stream.Write(m.Bytes, 0, m.Bytes.Length);
                }
            }
            bytes = ms.ToArray();
        }
        OutputGuard.WriteBytesAtomic(bytes, output);
        return pages.Count;
    }

    /// <summary>Agrupa palabras en líneas y párrafos. Devuelve cada párrafo con la posición vertical de su primera línea.</summary>
    private static List<(double Top, string Xml)> BuildParagraphs(List<UglyToad.PdfPig.Content.Word> words, double bodySize)
    {
        var result = new List<(double Top, string Xml)>();
        if (words.Count == 0) return result;

        var lines = new List<List<UglyToad.PdfPig.Content.Word>>();
        foreach (var w in words.OrderByDescending(w => w.BoundingBox.Bottom).ThenBy(w => w.BoundingBox.Left))
        {
            var last = lines.Count > 0 ? lines[lines.Count - 1] : null;
            if (last != null && Math.Abs(last[0].BoundingBox.Bottom - w.BoundingBox.Bottom) < WordSize(last[0]) * 0.5)
                last.Add(w);
            else
                lines.Add(new List<UglyToad.PdfPig.Content.Word> { w });
        }

        var current = new System.Text.StringBuilder();
        double paraTop = 0;
        void Flush()
        {
            if (current.Length > 0) { result.Add((paraTop, "<w:p>" + current + "</w:p>")); current.Clear(); }
        }

        double? prevBottom = null;
        double prevSize = bodySize;
        foreach (var line in lines)
        {
            var ordered = line.OrderBy(w => w.BoundingBox.Left).ToList();
            double size = WordSize(ordered[0]);
            double bottom = ordered[0].BoundingBox.Bottom;
            double top = ordered.Max(w => w.BoundingBox.Top);
            bool heading = size >= bodySize * 1.25;
            if (heading)
            {
                Flush();
                paraTop = top;
                current.Append(LineRuns(ordered, true));
                Flush();
            }
            else
            {
                if (prevBottom.HasValue && prevBottom.Value - bottom > prevSize * 1.8) Flush();
                if (current.Length == 0) paraTop = top;
                else current.Append(Run(" ", bodySize, false, false));
                current.Append(LineRuns(ordered, false));
            }
            prevBottom = bottom;
            prevSize = size;
        }
        Flush();
        return result;
    }

    /// <summary>True si el centro de la palabra cae dentro del rectángulo de la tabla.</summary>
    private static bool InsideTable(UglyToad.PdfPig.Content.Word w, Tabula.Table t)
    {
        var cx = (w.BoundingBox.Left + w.BoundingBox.Right) / 2;
        var cy = (w.BoundingBox.Bottom + w.BoundingBox.Top) / 2;
        return cx >= t.Left && cx <= t.Right && cy >= t.Bottom && cy <= t.Top;
    }

    /// <summary>
    /// Tablas sin líneas (modo stream de Tabula). Solo se aceptan si parecen tablas de verdad: al menos 3 filas,
    /// filas alineadas, celdas cortas y sin solaparse con una tabla con líneas. Así el texto de párrafos no se convierte en tabla.
    /// </summary>
    private static List<Tabula.Table> FindStreamTables(UglyToad.PdfPig.Content.Page page, List<Tabula.Table> lattice)
    {
        var result = new List<Tabula.Table>();
        var area = Tabula.ObjectExtractor.ExtractPage(page);
        var regions = new Tabula.Detectors.SimpleNurminenDetectionAlgorithm().Detect(area);
        foreach (var region in regions)
        {
            foreach (var t in new Tabula.Extractors.BasicExtractionAlgorithm().Extract(area.GetArea(region.BoundingBox)))
            {
                if (!IsRealTable(t)) continue;
                if (lattice.Any(l => Overlaps(l, t)) || result.Any(r => Overlaps(r, t))) continue;
                result.Add(t);
            }
        }
        return result;
    }

    private static bool IsRealTable(Tabula.Table t)
    {
        var rows = t.Rows;
        if (rows.Count < 3) return false;
        int cols = rows.Max(r => r.Count);
        if (cols < 2) return false;
        int filled = rows.Count(r => r.Count(c => c != null && !string.IsNullOrWhiteSpace(c.GetText())) >= 2);
        if (filled < rows.Count * 0.8) return false;
        if (rows.Count(r => r.Count == cols) < rows.Count * 0.7) return false;
        var texts = rows.SelectMany(r => r)
            .Where(c => c != null && !c.IsSpanning)
            .Select(c => c.GetText().Trim())
            .Where(s => s.Length > 0)
            .ToList();
        return texts.Count > 0 && texts.Average(s => s.Length) <= 40;
    }

    private static bool Overlaps(Tabula.Table a, Tabula.Table b) =>
        !(a.Right < b.Left || a.Left > b.Right || a.Top < b.Bottom || a.Bottom > b.Top);

    /// <summary>Convierte una tabla detectada (líneas visibles) en una tabla de Word con bordes.</summary>
    private static string TableXml(Tabula.Table table)
    {
        var rows = table.Rows;
        if (rows.Count == 0) return "";
        int cols = Math.Max(1, rows.Max(r => r.Count));
        int colW = 9000 / cols; // ancho total aproximado de 6,25 pulgadas, en twips
        var sb = new System.Text.StringBuilder();
        sb.Append("<w:tbl><w:tblPr><w:tblW w:w=\"9000\" w:type=\"dxa\"/><w:tblLayout w:type=\"fixed\"/><w:tblBorders>");
        foreach (var edge in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
            sb.Append("<w:" + edge + " w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"808080\"/>");
        sb.Append("</w:tblBorders></w:tblPr><w:tblGrid>");
        for (int c = 0; c < cols; c++) sb.Append("<w:gridCol w:w=\"" + colW + "\"/>");
        sb.Append("</w:tblGrid>");
        foreach (var row in rows)
        {
            sb.Append("<w:tr>");
            for (int c = 0; c < cols; c++)
            {
                var cell = c < row.Count ? row[c] : null;
                var text = cell == null || cell.IsSpanning ? "" : cell.GetText().Replace('\r', ' ').Replace('\n', ' ');
                sb.Append("<w:tc><w:tcPr><w:tcW w:w=\"" + colW + "\" w:type=\"dxa\"/></w:tcPr><w:p>" + Run(text, 10, false, false) + "</w:p></w:tc>");
            }
            sb.Append("</w:tr>");
        }
        sb.Append("</w:tbl>");
        return sb.ToString();
    }
    /// <summary>Convierte las palabras de una línea en runs con el mismo formato agrupados.</summary>
    private static string LineRuns(List<UglyToad.PdfPig.Content.Word> words, bool forceBold)
    {
        var sb = new System.Text.StringBuilder();
        var buf = new System.Text.StringBuilder();
        string? key = null;
        double sz = 0; bool b = false, it = false;
        void Emit()
        {
            if (buf.Length > 0) { sb.Append(Run(buf.ToString(), sz, b, it)); buf.Clear(); }
        }
        foreach (var w in words)
        {
            double s = WordSize(w);
            bool wb = forceBold || IsBold(w);
            bool wi = IsItalic(w);
            var k = s + "|" + wb + "|" + wi;
            if (k != key)
            {
                Emit();
                key = k; sz = s; b = wb; it = wi;
            }
            else buf.Append(' ');
            buf.Append(w.Text);
        }
        Emit();
        return sb.ToString();
    }

    private static double WordSize(UglyToad.PdfPig.Content.Word w) =>
        w.Letters.Count > 0 ? Math.Round(w.Letters[0].PointSize, 1) : 11;

    private static bool IsBold(UglyToad.PdfPig.Content.Word w)
    {
        var name = w.Letters.Count > 0 ? w.Letters[0].FontName ?? "" : "";
        return name.Contains("Bold", StringComparison.OrdinalIgnoreCase) || name.Contains("Black", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Heavy", StringComparison.OrdinalIgnoreCase) || name.Contains("Semibold", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsItalic(UglyToad.PdfPig.Content.Word w)
    {
        var name = w.Letters.Count > 0 ? w.Letters[0].FontName ?? "" : "";
        return name.Contains("Italic", StringComparison.OrdinalIgnoreCase) || name.Contains("Oblique", StringComparison.OrdinalIgnoreCase);
    }

    private static string Run(string text, double size, bool bold, bool italic)
    {
        var clean = new string(text.Where(c => c >= ' ' || c == '\t').ToArray());
        var rpr = (bold ? "<w:b/>" : "") + (italic ? "<w:i/>" : "") + "<w:sz w:val=\"" + Math.Clamp((int)Math.Round(size * 2), 8, 144) + "\"/>";
        return "<w:r><w:rPr>" + rpr + "</w:rPr><w:t xml:space=\"preserve\">" + System.Security.SecurityElement.Escape(clean) + "</w:t></w:r>";
    }

    private static string ImageParagraph(string relId, int n, long cx, long cy) =>
        "<w:p><w:r><w:drawing><wp:inline distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\">" +
        "<wp:extent cx=\"" + cx + "\" cy=\"" + cy + "\"/><wp:docPr id=\"" + n + "\" name=\"Imagen " + n + "\"/><wp:cNvGraphicFramePr/>" +
        "<a:graphic xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\"><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\">" +
        "<pic:pic xmlns:pic=\"http://schemas.openxmlformats.org/drawingml/2006/picture\">" +
        "<pic:nvPicPr><pic:cNvPr id=\"" + n + "\" name=\"image" + n + ".png\"/><pic:cNvPicPr/></pic:nvPicPr>" +
        "<pic:blipFill><a:blip r:embed=\"" + relId + "\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>" +
        "<pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"" + cx + "\" cy=\"" + cy + "\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr>" +
        "</pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>";
    private static void WriteEntry(System.IO.Compression.ZipArchive zip, string name, string content)
    {
        using var stream = zip.CreateEntry(name).Open();
        using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
        writer.Write(content);
    }

    // ---------- Exportación a Excel y PowerPoint ----------

    private const string XmlDecl = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
    private const string PptNs = "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\"";
    private const string RelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string RelType = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";

    /// <summary>
    /// Exporta el PDF a Excel (.xlsx): una hoja por página. Los párrafos van en la columna A y las tablas
    /// en sus celdas. Las imágenes no se exportan.
    /// </summary>
    public static int ExportExcel(string input, string output)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input, new UglyToad.PdfPig.ParsingOptions { ClipPaths = true });
        var pages = doc.GetPages().ToList();
        double bodySize = BodySize(pages);
        var entries = new List<(string Name, byte[] Bytes)>();
        var sheets = new System.Text.StringBuilder();
        var wbRels = new System.Text.StringBuilder();
        var overrides = new System.Text.StringBuilder();
        for (int i = 0; i < pages.Count; i++)
        {
            var rows = new List<string[]>();
            foreach (var block in PageBlocks(pages[i], bodySize))
            {
                rows.AddRange(block.Rows);
                rows.Add(Array.Empty<string>());
            }
            entries.Add(("xl/worksheets/sheet" + (i + 1) + ".xml", Utf8(SheetXml(rows))));
            sheets.Append("<sheet name=\"Pagina " + (i + 1) + "\" sheetId=\"" + (i + 1) + "\" r:id=\"rId" + (i + 1) + "\"/>");
            wbRels.Append("<Relationship Id=\"rId" + (i + 1) + "\" Type=\"" + RelType + "worksheet\" Target=\"worksheets/sheet" + (i + 1) + ".xml\"/>");
            overrides.Append("<Override PartName=\"/xl/worksheets/sheet" + (i + 1) + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }
        entries.Add(("[Content_Types].xml", Utf8(XmlDecl +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            overrides + "</Types>")));
        entries.Add(("_rels/.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\"><Relationship Id=\"rId1\" Type=\"" + RelType + "officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>")));
        entries.Add(("xl/workbook.xml", Utf8(XmlDecl + "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>" + sheets + "</sheets></workbook>")));
        entries.Add(("xl/_rels/workbook.xml.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\">" + wbRels + "</Relationships>")));
        OutputGuard.WriteBytesAtomic(BuildZip(entries), output);
        return pages.Count;
    }

    /// <summary>
    /// Exporta el PDF a PowerPoint (.pptx): una diapositiva por página, con el mismo tamaño de la primera página.
    /// Los párrafos y las tablas se ponen como texto en su posición vertical; las imágenes se colocan donde estaban.
    /// </summary>
    public static int ExportPowerPoint(string input, string output)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input, new UglyToad.PdfPig.ParsingOptions { ClipPaths = true });
        var pages = doc.GetPages().ToList();
        double bodySize = BodySize(pages);
        double pageW = pages[0].Width, pageH = pages[0].Height;
        long slideCx = (long)(pageW * 12700), slideCy = (long)(pageH * 12700);
        long textW = Math.Max(914400, slideCx - 914400);
        var entries = new List<(string Name, byte[] Bytes)>();
        var slideIds = new System.Text.StringBuilder();
        var presRels = new System.Text.StringBuilder();
        var overrides = new System.Text.StringBuilder();

        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            var shapes = new System.Text.StringBuilder();
            var rels = new System.Text.StringBuilder();
            rels.Append("<Relationship Id=\"rId1\" Type=\"" + RelType + "slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>");
            int id = 2;
            foreach (var block in PageBlocks(page, bodySize))
            {
                var paras = new System.Text.StringBuilder();
                foreach (var row in block.Rows)
                    paras.Append("<a:p><a:r><a:rPr lang=\"es-ES\" sz=\"1200\"/><a:t>" + XmlText(string.Join(" | ", row)) + "</a:t></a:r></a:p>");
                long y = Math.Max(0, (long)((pageH - block.Top) * 12700));
                long cy = Math.Max(300000L, block.Rows.Count * 230000L + 100000L);
                shapes.Append("<p:sp><p:nvSpPr><p:cNvPr id=\"" + id + "\" name=\"Texto " + id + "\"/><p:cNvSpPr txBox=\"1\"/><p:nvPr/></p:nvSpPr>" +
                    "<p:spPr><a:xfrm><a:off x=\"457200\" y=\"" + y + "\"/><a:ext cx=\"" + textW + "\" cy=\"" + cy + "\"/></a:xfrm>" +
                    "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></p:spPr>" +
                    "<p:txBody><a:bodyPr wrap=\"square\"/><a:lstStyle/>" + paras + "</p:txBody></p:sp>");
                id++;
            }
            int imgN = 0;
            foreach (var image in page.GetImages())
            {
                if (!image.TryGetPng(out var png) || png == null) continue;
                imgN++;
                var mediaName = "image" + (i + 1) + "_" + imgN + ".png";
                entries.Add(("ppt/media/" + mediaName, png));
                rels.Append("<Relationship Id=\"rIdImg" + imgN + "\" Type=\"" + RelType + "image\" Target=\"../media/" + mediaName + "\"/>");
                var b = image.Bounds;
                long x = (long)(b.Left * 12700), yy = (long)((pageH - b.Top) * 12700);
                long w = Math.Max(1L, (long)(Math.Abs(b.Width) * 12700)), h = Math.Max(1L, (long)(Math.Abs(b.Height) * 12700));
                shapes.Append("<p:pic><p:nvPicPr><p:cNvPr id=\"" + id + "\" name=\"Imagen " + id + "\"/><p:cNvPicPr/><p:nvPr/></p:nvPicPr>" +
                    "<p:blipFill><a:blip r:embed=\"rIdImg" + imgN + "\"/><a:stretch><a:fillRect/></a:stretch></p:blipFill>" +
                    "<p:spPr><a:xfrm><a:off x=\"" + x + "\" y=\"" + yy + "\"/><a:ext cx=\"" + w + "\" cy=\"" + h + "\"/></a:xfrm>" +
                    "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></p:spPr></p:pic>");
                id++;
            }
            entries.Add(("ppt/slides/slide" + (i + 1) + ".xml", Utf8(XmlDecl + "<p:sld " + PptNs + "><p:cSld><p:spTree>" +
                "<p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr/>" +
                shapes + "</p:spTree></p:cSld><p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr></p:sld>")));
            entries.Add(("ppt/slides/_rels/slide" + (i + 1) + ".xml.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\">" + rels + "</Relationships>")));
            slideIds.Append("<p:sldId id=\"" + (256 + i) + "\" r:id=\"rIdS" + (i + 1) + "\"/>");
            presRels.Append("<Relationship Id=\"rIdS" + (i + 1) + "\" Type=\"" + RelType + "slide\" Target=\"slides/slide" + (i + 1) + ".xml\"/>");
            overrides.Append("<Override PartName=\"/ppt/slides/slide" + (i + 1) + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slide+xml\"/>");
        }

        entries.Add(("[Content_Types].xml", Utf8(XmlDecl +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Default Extension=\"png\" ContentType=\"image/png\"/>" +
            "<Override PartName=\"/ppt/presentation.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml\"/>" +
            "<Override PartName=\"/ppt/slideMasters/slideMaster1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml\"/>" +
            "<Override PartName=\"/ppt/slideLayouts/slideLayout1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml\"/>" +
            "<Override PartName=\"/ppt/theme/theme1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.theme+xml\"/>" +
            overrides + "</Types>")));
        entries.Add(("_rels/.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\"><Relationship Id=\"rId1\" Type=\"" + RelType + "officeDocument\" Target=\"ppt/presentation.xml\"/></Relationships>")));
        entries.Add(("ppt/presentation.xml", Utf8(XmlDecl + "<p:presentation " + PptNs + "><p:sldMasterIdLst><p:sldMasterId id=\"2147483648\" r:id=\"rId1\"/></p:sldMasterIdLst>" +
            "<p:sldIdLst>" + slideIds + "</p:sldIdLst><p:sldSz cx=\"" + slideCx + "\" cy=\"" + slideCy + "\"/><p:notesSz cx=\"6858000\" cy=\"9144000\"/></p:presentation>")));
        entries.Add(("ppt/_rels/presentation.xml.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelType + "slideMaster\" Target=\"slideMasters/slideMaster1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"" + RelType + "theme\" Target=\"theme/theme1.xml\"/>" + presRels + "</Relationships>")));
        entries.Add(("ppt/slideMasters/slideMaster1.xml", Utf8(XmlDecl + "<p:sldMaster " + PptNs + "><p:cSld><p:bg><p:bgRef idx=\"1001\"><a:schemeClr val=\"bg1\"/></p:bgRef></p:bg>" +
            "<p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr/></p:spTree></p:cSld>" +
            "<p:clrMap bg1=\"lt1\" tx1=\"dk1\" bg2=\"lt2\" tx2=\"dk2\" accent1=\"accent1\" accent2=\"accent2\" accent3=\"accent3\" accent4=\"accent4\" accent5=\"accent5\" accent6=\"accent6\" hlink=\"hlink\" folHlink=\"folHlink\"/>" +
            "<p:sldLayoutIdLst><p:sldLayoutId id=\"2147483649\" r:id=\"rId1\"/></p:sldLayoutIdLst></p:sldMaster>")));
        entries.Add(("ppt/slideMasters/_rels/slideMaster1.xml.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelType + "slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"" + RelType + "theme\" Target=\"../theme/theme1.xml\"/></Relationships>")));
        entries.Add(("ppt/slideLayouts/slideLayout1.xml", Utf8(XmlDecl + "<p:sldLayout " + PptNs + " type=\"blank\" preserve=\"1\"><p:cSld name=\"En blanco\"><p:spTree>" +
            "<p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr/></p:spTree></p:cSld>" +
            "<p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr></p:sldLayout>")));
        entries.Add(("ppt/slideLayouts/_rels/slideLayout1.xml.rels", Utf8(XmlDecl + "<Relationships xmlns=\"" + RelNs + "\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelType + "slideMaster\" Target=\"../slideMasters/slideMaster1.xml\"/></Relationships>")));
        entries.Add(("ppt/theme/theme1.xml", Utf8(ThemeXml)));
        OutputGuard.WriteBytesAtomic(BuildZip(entries), output);
        return pages.Count;
    }

    private const string ThemeXml = XmlDecl +
        "<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" name=\"PDFStation\"><a:themeElements>" +
        "<a:clrScheme name=\"PDFStation\"><a:dk1><a:sysClr val=\"windowText\" lastClr=\"000000\"/></a:dk1><a:lt1><a:sysClr val=\"window\" lastClr=\"FFFFFF\"/></a:lt1>" +
        "<a:dk2><a:srgbClr val=\"1F2937\"/></a:dk2><a:lt2><a:srgbClr val=\"F3F4F6\"/></a:lt2><a:accent1><a:srgbClr val=\"2563EB\"/></a:accent1>" +
        "<a:accent2><a:srgbClr val=\"DC2626\"/></a:accent2><a:accent3><a:srgbClr val=\"16A34A\"/></a:accent3><a:accent4><a:srgbClr val=\"D97706\"/></a:accent4>" +
        "<a:accent5><a:srgbClr val=\"7C3AED\"/></a:accent5><a:accent6><a:srgbClr val=\"0891B2\"/></a:accent6><a:hlink><a:srgbClr val=\"2563EB\"/></a:hlink>" +
        "<a:folHlink><a:srgbClr val=\"7C3AED\"/></a:folHlink></a:clrScheme>" +
        "<a:fontScheme name=\"PDFStation\"><a:majorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:majorFont>" +
        "<a:minorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:minorFont></a:fontScheme>" +
        "<a:fmtScheme name=\"PDFStation\"><a:fillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:fillStyleLst>" +
        "<a:lnStyleLst><a:ln w=\"6350\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"12700\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"19050\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln></a:lnStyleLst>" +
        "<a:effectStyleLst><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle></a:effectStyleLst>" +
        "<a:bgFillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:bgFillStyleLst>" +
        "</a:fmtScheme></a:themeElements><a:objectDefaults/><a:extraClrSchemeLst/></a:theme>";

    /// <summary>Tamaño de letra más frecuente en el documento: el de cuerpo. Los títulos se miden contra él.</summary>
    private static double BodySize(List<UglyToad.PdfPig.Content.Page> pages)
    {
        var sizes = pages.SelectMany(p => p.Letters).Where(l => l.PointSize > 0).Select(l => Math.Round(l.PointSize)).ToList();
        return sizes.Count == 0 ? 11 : sizes.GroupBy(s => s).OrderByDescending(g => g.Count()).First().Key;
    }

    /// <summary>Bloques de una página en orden vertical: cada párrafo es una fila de una celda; cada tabla, sus filas y celdas.</summary>
    private static List<(double Top, List<string[]> Rows)> PageBlocks(UglyToad.PdfPig.Content.Page page, double bodySize)
    {
        var lattice = Tabula.PdfPigExtensions.GetTablesLattice(page).Where(t => t.Rows.Count > 0).ToList();
        var tables = lattice.Concat(FindStreamTables(page, lattice)).ToList();
        var words = page.GetWords()
            .Where(w => !string.IsNullOrWhiteSpace(w.Text) && !tables.Any(t => InsideTable(w, t)))
            .ToList();
        var blocks = new List<(double Top, List<string[]> Rows)>();
        foreach (var (top, xml) in BuildParagraphs(words, bodySize))
            blocks.Add((top, new List<string[]> { new[] { PlainText(xml) } }));
        foreach (var t in tables)
        {
            var rows = t.Rows
                .Select(r => r.Select(c => c == null || c.IsSpanning ? "" : c.GetText().Replace('\r', ' ').Replace('\n', ' ')).ToArray())
                .ToList();
            blocks.Add((t.Top, rows));
        }
        return blocks.OrderByDescending(b => b.Top).ToList();
    }

    /// <summary>Texto de un párrafo generado en XML, sin etiquetas.</summary>
    private static string PlainText(string xml) =>
        System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(xml, "<[^>]+>", ""));

    private static string XmlText(string s)
    {
        var clean = new string(s.Where(c => c >= ' ' || c == '\t').ToArray());
        return System.Security.SecurityElement.Escape(clean);
    }

    private static string SheetXml(List<string[]> rows)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(XmlDecl).Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
        for (int r = 0; r < rows.Count; r++)
        {
            sb.Append("<row r=\"").Append(r + 1).Append("\">");
            for (int c = 0; c < rows[r].Length; c++)
            {
                if (string.IsNullOrEmpty(rows[r][c])) continue;
                sb.Append("<c r=\"").Append(ColName(c)).Append(r + 1).Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
                  .Append(XmlText(rows[r][c])).Append("</t></is></c>");
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData></worksheet>");
        return sb.ToString();
    }

    /// <summary>Letra(s) de columna de Excel: 0 → A, 25 → Z, 26 → AA.</summary>
    private static string ColName(int index)
    {
        var name = "";
        for (int n = index + 1; n > 0; n = (n - 1) / 26)
            name = (char)('A' + (n - 1) % 26) + name;
        return name;
    }

    private static byte[] BuildZip(IEnumerable<(string Name, byte[] Bytes)> entries)
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            foreach (var (name, bytes) in entries)
            {
                using var stream = zip.CreateEntry(name).Open();
                stream.Write(bytes, 0, bytes.Length);
            }
        }
        return ms.ToArray();
    }

    private static byte[] Utf8(string s) => new System.Text.UTF8Encoding(false).GetBytes(s);

    // ---------- Edición por clic ----------

    /// <summary>Palabra de texto que contiene el punto (en puntos PDF, origen abajo a la izquierda). Null si no hay texto ahí.</summary>
    public static WordHit? WordAt(string input, int pageNumber, double xPt, double yPt)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input);
        var page = doc.GetPage(pageNumber);
        foreach (var w in page.GetWords())
        {
            var b = w.BoundingBox;
            if (xPt >= b.Left - 1 && xPt <= b.Right + 1 && yPt >= b.Bottom - 2 && yPt <= b.Top + 2)
                return new WordHit(w.Text, b.Left, b.Bottom, b.Right, b.Top);
        }
        return null;
    }

    /// <summary>Tamaño en puntos de una página (número base 1).</summary>
    public static (double Width, double Height) PageSizePt(string input, int pageNumber)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(input);
        var page = doc.GetPage(pageNumber);
        return (page.Width, page.Height);
    }

    /// <summary>Reemplaza la palabra situada en la posición indicada (no todas las coincidencias). Escribe un archivo nuevo.</summary>
    public static (int Pages, int Replaced) ReplaceWordAt(string input, int pageNumber, WordHit hit, string replacement, string output)
    {
        using var doc = new Aspose.Pdf.Document(input);
        var absorber = new Aspose.Pdf.Text.TextFragmentAbsorber(hit.Text);
        doc.Pages[pageNumber].Accept(absorber);
        int replaced = 0;
        foreach (Aspose.Pdf.Text.TextFragment fragment in absorber.TextFragments)
        {
            var pos = fragment.Position;
            if (Math.Abs(pos.XIndent - hit.Left) <= 3 && Math.Abs(pos.YIndent - hit.Bottom) <= 4)
            {
                fragment.Text = replacement ?? "";
                replaced++;
            }
        }
        int pages = doc.Pages.Count;
        if (replaced == 0) return (pages, 0);
        using var ms = new MemoryStream();
        doc.Save(ms);
        OutputGuard.WriteBytesAtomic(ms.ToArray(), output);
        return (pages, replaced);
    }
}

/// <summary>Palabra encontrada en una posición de la página (coordenadas en puntos PDF).</summary>
public sealed record WordHit(string Text, double Left, double Bottom, double Right, double Top);