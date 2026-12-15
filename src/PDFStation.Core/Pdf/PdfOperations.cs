using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PDFStation.Core.Pdf;

/// <summary>Operaciones estructurales sobre PDF con PDFsharp (MIT). Los originales nunca se modifican.</summary>
public static class PdfOperations
{
    public static int GetPageCount(string path)
    {
        using var doc = OpenImport(path);
        return doc.PageCount;
    }

    public static int Merge(IReadOnlyList<string> inputs, string output, CancellationToken ct)
    {
        var sources = new List<PdfDocument>();
        try
        {
            using var outDoc = new PdfDocument();
            foreach (var input in inputs)
            {
                ct.ThrowIfCancellationRequested();
                var src = OpenImport(input);
                sources.Add(src);
                for (int i = 0; i < src.PageCount; i++) outDoc.AddPage(src.Pages[i]);
            }
            return SaveNew(outDoc, output);
        }
        finally
        {
            foreach (var s in sources) s.Dispose();
        }
    }

    /// <summary>Crea un archivo por grupo de páginas. Devuelve las rutas generadas.</summary>
    public static IReadOnlyList<string> Split(string input, IReadOnlyList<IReadOnlyList<int>> groups,
        string outputDir, string baseName, CancellationToken ct)
    {
        Directory.CreateDirectory(outputDir);
        using var src = OpenImport(input);
        var outputs = new List<string>();
        for (int g = 0; g < groups.Count; g++)
        {
            ct.ThrowIfCancellationRequested();
            using var doc = new PdfDocument();
            foreach (var idx in groups[g]) doc.AddPage(src.Pages[idx]);
            var path = OutputGuard.UniquePath(Path.Combine(outputDir, $"{baseName}_{g + 1:000}.pdf"));
            SaveNew(doc, path);
            outputs.Add(path);
        }
        return outputs;
    }

    /// <summary>Crea un PDF con las páginas indicadas en el orden indicado.</summary>
    public static int SelectPages(string input, IReadOnlyList<int> pageIndexes, string output)
    {
        using var src = OpenImport(input);
        using var doc = new PdfDocument();
        foreach (var idx in pageIndexes) doc.AddPage(src.Pages[idx]);
        return SaveNew(doc, output);
    }

    /// <summary>Crea un PDF sin las páginas indicadas.</summary>
    public static int RemovePages(string input, IReadOnlyCollection<int> pageIndexesToRemove, string output)
    {
        using var src = OpenImport(input);
        var remove = pageIndexesToRemove.ToHashSet();
        var keep = Enumerable.Range(0, src.PageCount).Where(i => !remove.Contains(i)).ToList();
        if (keep.Count == 0)
            throw new InvalidOperationException("No se pueden eliminar todas las páginas del documento.");
        using var doc = new PdfDocument();
        foreach (var idx in keep) doc.AddPage(src.Pages[idx]);
        return SaveNew(doc, output);
    }

    /// <summary>
    /// Define el área visible (CropBox) de cada página quitando un margen uniforme en milímetros.
    /// No elimina contenido: los visores muestran solo el área recortada.
    /// </summary>
    public static int Crop(string input, double marginMm, string output)
    {
        if (marginMm < 0 || marginMm > 200)
            throw new ArgumentOutOfRangeException(nameof(marginMm), "El margen debe estar entre 0 y 200 mm.");
        var margin = marginMm * 72 / 25.4;
        using var doc = OpenModify(input);
        for (int i = 0; i < doc.PageCount; i++)
        {
            var page = doc.Pages[i];
            var box = page.MediaBox;
            var width = box.Width - 2 * margin;
            var height = box.Height - 2 * margin;
            if (width <= 0 || height <= 0)
                throw new InvalidOperationException($"El margen de {marginMm:0.#} mm deja sin área la página {i + 1}.");
            page.CropBox = new PdfRectangle(new XRect(box.X1 + margin, box.Y1 + margin, width, height));
        }
        return SaveNew(doc, output);
    }

    /// <summary>Crea un PDF con las páginas en el orden indicado (índices 0-based, cada uno una vez).</summary>
    public static int Reorder(string input, int[] order, string output)
    {
        using var src = OpenImport(input);
        using var doc = new PdfDocument();
        foreach (var idx in order) doc.AddPage(src.Pages[idx]);
        return SaveNew(doc, output);
    }

    /// <summary>Crea un PDF con las páginas en orden inverso.</summary>
    public static int Reverse(string input, string output)
    {
        using var src = OpenImport(input);
        using var doc = new PdfDocument();
        for (int i = src.PageCount - 1; i >= 0; i--) doc.AddPage(src.Pages[i]);
        return SaveNew(doc, output);
    }

    /// <summary>Rota todas las páginas. El grado debe ser múltiplo de 90.</summary>
    public static int Rotate(string input, string output, int degrees)
    {
        if (degrees % 90 != 0) throw new ArgumentException("La rotación debe ser múltiplo de 90.", nameof(degrees));
        using var doc = OpenModify(input);
        foreach (PdfPage page in doc.Pages)
        {
            var value = (page.Rotate + degrees) % 360;
            page.Rotate = value < 0 ? value + 360 : value;
        }
        return SaveNew(doc, output);
    }

    public enum ImagePageMode { FitA4, OriginalSize }

    /// <summary>Crea un PDF con una imagen por página.</summary>
    public static int ImagesToPdf(IReadOnlyList<string> images, string output, ImagePageMode mode, CancellationToken ct)
    {
        using var doc = new PdfDocument();
        const double margin = 24;
        foreach (var path in images)
        {
            ct.ThrowIfCancellationRequested();
            using var img = XImage.FromFile(path);
            var page = doc.AddPage();
            if (mode == ImagePageMode.OriginalSize)
            {
                page.Width = img.PointWidth;
                page.Height = img.PointHeight;
                using var gfx = XGraphics.FromPdfPage(page);
                gfx.DrawImage(img, 0, 0, img.PointWidth, img.PointHeight);
            }
            else
            {
                bool landscape = img.PointWidth > img.PointHeight;
                page.Size = PdfSharp.PageSize.A4;
                if (landscape) page.Orientation = PdfSharp.PageOrientation.Landscape;
                double pw = page.Width.Point, ph = page.Height.Point;
                double availW = pw - 2 * margin, availH = ph - 2 * margin;
                double scale = Math.Min(availW / img.PointWidth, availH / img.PointHeight);
                double w = img.PointWidth * scale, h = img.PointHeight * scale;
                double x = (pw - w) / 2, y = (ph - h) / 2;
                using var gfx = XGraphics.FromPdfPage(page);
                gfx.DrawImage(img, x, y, w, h);
            }
        }
        return SaveNew(doc, output);
    }

    public sealed record CompressionResult(long BytesBefore, long BytesAfter, int Pages, bool Saved);

    /// <summary>
    /// Compresión de flujos sin pérdida (PDFsharp: CompressContentStreams, Flate mejor compresión).
    /// Solo guarda el resultado si pesa menos que el original.
    /// </summary>
    public static CompressionResult Compress(string input, string output)
    {
        var before = new FileInfo(input).Length;
        // Se reconstruye el documento para que todos los flujos se recodifiquen con las opciones de compresión.
        using var src = OpenImport(input);
        using var doc = new PdfDocument();
        doc.Options.CompressContentStreams = true;
        doc.Options.FlateEncodeMode = PdfSharp.Pdf.PdfFlateEncodeMode.BestCompression;
        doc.Options.UseFlateDecoderForJpegImages = PdfSharp.Pdf.PdfUseFlateDecoderForJpegImages.Always;
        for (int i = 0; i < src.PageCount; i++) doc.AddPage(src.Pages[i]);
        int pages = doc.PageCount;
        using var ms = new MemoryStream();
        doc.Save(ms);
        var after = ms.Length;
        if (after >= before)
            return new CompressionResult(before, after, pages, Saved: false);
        OutputGuard.WriteBytesAtomic(ms.ToArray(), output);
        return new CompressionResult(before, after, pages, Saved: true);
    }

    /// <summary>Crea un PDF en el que cada página indicada aparece duplicada a continuación.</summary>
    public static int DuplicatePages(string input, IReadOnlyCollection<int> pageIndexes, string output)
    {
        using var src = OpenImport(input);
        var set = pageIndexes.ToHashSet();
        using var doc = new PdfDocument();
        for (int i = 0; i < src.PageCount; i++)
        {
            doc.AddPage(src.Pages[i]);
            if (set.Contains(i)) doc.AddPage(src.Pages[i]);
        }
        return SaveNew(doc, output);
    }
    /// <summary>Inserta todas las páginas de <paramref name="sourcePdf"/> después de <paramref name="afterPage"/> (0 = al inicio).</summary>
    public static int InsertPages(string basePdf, string sourcePdf, int afterPage, string output)
    {
        using var b = OpenImport(basePdf);
        using var s = OpenImport(sourcePdf);
        if (afterPage < 0 || afterPage > b.PageCount)
            throw new ArgumentOutOfRangeException(nameof(afterPage), $"La posición debe estar entre 0 y {b.PageCount}.");
        using var doc = new PdfDocument();
        for (int i = 0; i < b.PageCount; i++)
        {
            if (i == afterPage) AddAll(doc, s);
            doc.AddPage(b.Pages[i]);
        }
        if (afterPage == b.PageCount) AddAll(doc, s);
        return SaveNew(doc, output);
    }

    private static void AddAll(PdfDocument target, PdfDocument source)
    {
        for (int i = 0; i < source.PageCount; i++) target.AddPage(source.Pages[i]);
    }

    /// <summary>Inserta páginas en blanco (tamaño de la primera página) después de cada posición indicada (0 = inicio).</summary>
    public static int InsertBlankPages(string input, IReadOnlyCollection<int> afterPositions, string output)
    {
        using var src = OpenImport(input);
        var positions = afterPositions.ToHashSet();
        if (positions.Any(p => p < 0 || p > src.PageCount))
            throw new ArgumentOutOfRangeException(nameof(afterPositions), "Hay posiciones fuera del documento.");
        var width = src.Pages[0].Width.Point;
        var height = src.Pages[0].Height.Point;
        using var doc = new PdfDocument();
        if (positions.Contains(0)) AddBlank(doc, width, height);
        for (int i = 0; i < src.PageCount; i++)
        {
            doc.AddPage(src.Pages[i]);
            if (positions.Contains(i + 1)) AddBlank(doc, width, height);
        }
        return SaveNew(doc, output);
    }

    private static void AddBlank(PdfDocument doc, double width, double height)
    {
        var page = doc.AddPage();
        page.Width = width;
        page.Height = height;
    }

    public static DocumentMetadata ReadMetadata(string input)
    {
        using var doc = OpenImport(input);
        var info = doc.Info;
        return new DocumentMetadata(info.Title ?? "", info.Author ?? "", info.Subject ?? "", info.Keywords ?? "");
    }

    public static int WriteMetadata(string input, DocumentMetadata metadata, string output)
    {
        using var doc = OpenModify(input);
        doc.Info.Title = metadata.Title;
        doc.Info.Author = metadata.Author;
        doc.Info.Subject = metadata.Subject;
        doc.Info.Keywords = metadata.Keywords;
        return SaveNew(doc, output);
    }

    /// <summary>Dibuja un texto diagonal semitransparente en todas las páginas.</summary>
    public static int AddTextWatermark(string input, string text, string output)
    {
        using var doc = OpenModify(input);
        var font = new XFont("Arial", 48, XFontStyle.Bold);
        var brush = new XSolidBrush(XColor.FromArgb(70, 120, 120, 120));
        foreach (PdfPage page in doc.Pages)
        {
            double w = page.Width.Point, h = page.Height.Point;
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.TranslateTransform(w / 2, h / 2);
            gfx.RotateTransform(-45);
            gfx.DrawString(text, font, brush, new XRect(-w / 2, -30, w, 60), XStringFormats.Center);
        }
        return SaveNew(doc, output);
    }
    /// <summary>Borra los campos de información del documento y guarda una copia nueva.</summary>
    public static int ClearMetadata(string input, string output)
    {
        using var doc = OpenModify(input);
        doc.Info.Title = "";
        doc.Info.Author = "";
        doc.Info.Subject = "";
        doc.Info.Keywords = "";
        doc.Info.Creator = "";
        return SaveNew(doc, output);
    }

    /// <summary>Dibuja una imagen centrada, ajustada al 50 % del ancho de cada página.</summary>
    public static int AddImageWatermark(string input, string imagePath, string output)
    {
        using var doc = OpenModify(input);
        foreach (PdfPage page in doc.Pages)
        {
            double pw = page.Width.Point, ph = page.Height.Point;
            using var img = XImage.FromFile(imagePath);
            double w = pw * 0.5;
            double h = w * img.PointHeight / img.PointWidth;
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawImage(img, (pw - w) / 2, (ph - h) / 2, w, h);
        }
        return SaveNew(doc, output);
    }
    public sealed record PageAnalysis(int Index, bool IsEmpty, string Fingerprint);

    /// <summary>
    /// Analiza cada página: vacía si su contenido solo tiene espacios o operadores de estado
    /// (q, Q, BT, ET) y no tiene anotaciones; huella SHA-256 del contenido para comparar duplicados.
    /// </summary>
    public static IReadOnlyList<PageAnalysis> AnalyzePages(string input)
    {
        using var doc = OpenImport(input);
        var result = new List<PageAnalysis>();
        for (int i = 0; i < doc.PageCount; i++)
        {
            var page = doc.Pages[i];
            var bytes = ReadContentBytes(page);
            bool empty = IsBlankContent(bytes) && !page.Elements.ContainsKey("/Annots");
            result.Add(new PageAnalysis(i, empty, Fingerprint(bytes, page.Width.Point, page.Height.Point)));
        }
        return result;
    }

    /// <summary>Elimina las páginas vacías. Devuelve cuántas se quitaron; si no hay ninguna, no crea archivo.</summary>
    public static int RemoveBlankPages(string input, string output, out int remaining)
    {
        var analysis = AnalyzePages(input);
        var keep = analysis.Where(a => !a.IsEmpty).Select(a => a.Index).ToList();
        if (keep.Count == 0)
            throw new InvalidOperationException("Todas las páginas están vacías; no se creó ningún archivo.");
        remaining = keep.Count;
        int removed = analysis.Count - keep.Count;
        if (removed == 0) return 0;
        SelectPages(input, keep, output);
        return removed;
    }

    private static byte[] ReadContentBytes(PdfPage page)
    {
        using var ms = new MemoryStream();
        foreach (var content in page.Contents)
        {
            var bytes = content.Stream.UnfilteredValue;
            ms.Write(bytes, 0, bytes.Length);
            ms.WriteByte((byte)'\n');
        }
        return ms.ToArray();
    }

    private static bool IsBlankContent(byte[] bytes)
    {
        var text = System.Text.Encoding.Latin1.GetString(bytes);
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\b(q|Q|BT|ET)\b", " ");
        return string.IsNullOrWhiteSpace(text);
    }

    private static string Fingerprint(byte[] bytes, double width, double height)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var sizeBytes = System.Text.Encoding.ASCII.GetBytes($"{width:F2}x{height:F2}|");
        var all = new byte[sizeBytes.Length + bytes.Length];
        Buffer.BlockCopy(sizeBytes, 0, all, 0, sizeBytes.Length);
        Buffer.BlockCopy(bytes, 0, all, sizeBytes.Length, bytes.Length);
        return Convert.ToHexString(sha.ComputeHash(all));
    }
    /// <summary>
    /// Crea un PDF en el que cada página se dibuja a un tamaño estándar, escalada proporcionalmente y centrada.
    /// El contenido se importa como forma vectorial (el texto sigue siendo seleccionable).
    /// </summary>
    public static int ResizePages(string input, string sizeName, string output)
    {
        var (tw, th) = PageSizes.Get(sizeName);
        using var src = OpenImport(input);
        using var form = XPdfForm.FromFile(input);
        using var doc = new PdfDocument();
        for (int i = 0; i < src.PageCount; i++)
        {
            var sp = src.Pages[i];
            double sw = sp.Width.Point, sh = sp.Height.Point;
            double scale = Math.Min(tw / sw, th / sh);
            double dw = sw * scale, dh = sh * scale;
            var page = doc.AddPage();
            page.Width = tw;
            page.Height = th;
            form.PageNumber = i + 1;
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawImage(form, (tw - dw) / 2, (th - dh) / 2, dw, dh);
        }
        return SaveNew(doc, output);
    }
    /// <summary>Escribe un texto de numeración en la parte inferior central de cada página. {n} = número, {total} = total.</summary>
    public static int AddPageNumbers(string input, string format, string output)
    {
        using var doc = OpenModify(input);
        var font = new XFont("Arial", 10, XFontStyle.Regular);
        var brush = new XSolidBrush(XColor.FromArgb(255, 90, 90, 90));
        int total = doc.PageCount;
        for (int i = 0; i < total; i++)
        {
            var page = doc.Pages[i];
            double w = page.Width.Point, h = page.Height.Point;
            var text = format.Replace("{n}", (i + 1).ToString()).Replace("{total}", total.ToString());
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawString(text, font, brush, new XRect(0, h - 34, w, 16), XStringFormats.Center);
        }
        return SaveNew(doc, output);
    }
    internal static PdfDocument OpenImport(string path)
    {
        try
        {
            return PdfReader.Open(path, PdfDocumentOpenMode.Import);
        }
        catch (PdfReaderException ex)
        {
            throw new InvalidOperationException(
                $"No se puede abrir '{Path.GetFileName(path)}'. Puede estar dañado o protegido con contraseña. ({ex.Message})", ex);
        }
    }

    internal static PdfDocument OpenModify(string path)
    {
        try
        {
            return PdfReader.Open(path, PdfDocumentOpenMode.Modify);
        }
        catch (PdfReaderException ex)
        {
            throw new InvalidOperationException(
                $"No se puede abrir '{Path.GetFileName(path)}' para modificar. ({ex.Message})", ex);
        }
    }

    /// <summary>Guarda en un archivo temporal y lo renombra al destino final (reemplazo seguro).</summary>
    internal static int SaveNew(PdfDocument doc, string output)
    {
        var pages = doc.PageCount;
        OutputGuard.SaveDocument(doc, output);
        return pages;
    }
}











