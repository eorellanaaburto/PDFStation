using PDFStation.Core.Catalog;
using Serilog;

namespace PDFStation.Core.Pdf;

public sealed record ToolRequest(
    IReadOnlyList<string> Inputs,
    string Output,
    string Ranges = "",
    int Rotation = 90,
    int Dpi = 150,
    PdfRenderer.OutputImageFormat ImageFormat = PdfRenderer.OutputImageFormat.Png,
    PdfOperations.ImagePageMode ImagePageMode = PdfOperations.ImagePageMode.FitA4,
    string Text = "",
    DocumentMetadata? Metadata = null,
    string ImagePath = "",
    string PageSize = "A4",
    string NumberFormat = "Página {n} de {total}",
    double CropMarginMm = 10,
    string ReplaceWith = "");

public sealed record OperationResult(bool Success, string Message, IReadOnlyList<string> Outputs, int Pages);

/// <summary>Despacha una herramienta del catálogo a su servicio de ejecución.</summary>
public static class ToolRunner
{
    public static async Task<OperationResult> RunAsync(string toolId, ToolRequest req,
        IProgress<int>? progress, CancellationToken ct)
    {
        var tool = ToolRegistry.Find(toolId) ?? throw new ArgumentException($"Herramienta desconocida: {toolId}");
        if (!tool.IsAvailable)
            throw new InvalidOperationException($"La herramienta '{tool.Name}' aún no está disponible: {tool.Note}".TrimEnd());

        Validate(tool, req);
        Log.Information("Ejecutando herramienta {ToolId} {ToolName} con {Count} entradas", tool.Id, tool.Name, req.Inputs.Count);

        var result = await Task.Run(async () => await Execute(tool, req, progress, ct), ct);
        Log.Information("Herramienta {ToolId} finalizada: {Message}", tool.Id, result.Message);
        return result;
    }

    private static void Validate(ToolDefinition tool, ToolRequest req)
    {
        if (req.Inputs.Count == 0) throw new InvalidOperationException("Agregue al menos un archivo de entrada.");
        if (string.IsNullOrWhiteSpace(req.Output)) throw new InvalidOperationException("Indique la carpeta o el archivo de salida.");
        foreach (var input in req.Inputs)
        {
            if (!File.Exists(input)) throw new FileNotFoundException("No se encontró el archivo de entrada.", input);
            var ext = Path.GetExtension(input).TrimStart('.').ToLowerInvariant();
            if (!tool.AcceptedExtensions.Contains(ext))
                throw new InvalidOperationException($"Formato no compatible con '{tool.Name}': {Path.GetFileName(input)}");
        }
        if (!tool.OutputIsFolder) OutputGuard.EnsureNotAnInput(req.Output, req.Inputs);
        if (tool.Id == "36" && req.Inputs.Count != 2)
            throw new InvalidOperationException("Insertar páginas requiere dos archivos: el documento base y el documento a insertar.");
        if (tool.Id == "01" && req.Inputs.Count < 2)
            throw new InvalidOperationException("Unir requiere al menos dos archivos PDF.");
        if (tool.Id is "40" or "25" && req.Inputs.Count != 2)
            throw new InvalidOperationException($"'{tool.Name}' requiere exactamente dos archivos PDF.");
    }

    private static async Task<OperationResult> Execute(ToolDefinition tool, ToolRequest req, IProgress<int>? progress, CancellationToken ct)
    {
        switch (tool.Id)
        {
            case "01":
            {
                var pages = PdfOperations.Merge(req.Inputs, req.Output, ct);
                return Done($"Unidos {req.Inputs.Count} archivos en {pages} páginas.", req.Output, pages);
            }
            case "02":
            {
                var input = req.Inputs[0];
                int total = PdfOperations.GetPageCount(input);
                var groups = PageRangeParser.ParseGroups(req.Ranges, total);
                var files = PdfOperations.Split(input, groups, req.Output, Path.GetFileNameWithoutExtension(input), ct);
                return new OperationResult(true, $"Dividido en {files.Count} archivos.", files, total);
            }
            case "11":
            case "54":
            {
                var pages = ParseOptionalRanges(req.Ranges, req.Inputs[0]);
                var files = await PdfRenderer.RenderAsync(req.Inputs[0], pages, req.Output, req.Dpi, req.ImageFormat, ct, progress);
                return new OperationResult(true, $"Exportadas {files.Count} páginas a imagen ({req.Dpi} ppp).", files, files.Count);
            }
            case "12":
            {
                var pages = PdfOperations.ImagesToPdf(req.Inputs, req.Output, req.ImagePageMode, ct);
                return Done($"Creado PDF con {pages} páginas.", req.Output, pages);
            }
            case "15":
            {
                var pages = PdfOperations.Rotate(req.Inputs[0], req.Output, req.Rotation);
                return Done($"Rotadas {pages} páginas {req.Rotation}°.", req.Output, pages);
            }
            case "33":
            {
                var input = req.Inputs[0];
                var idx = PageRangeParser.Parse(req.Ranges, PdfOperations.GetPageCount(input));
                var pages = PdfOperations.SelectPages(input, idx, req.Output);
                return Done($"Extraídas {pages} páginas.", req.Output, pages);
            }
            case "34":
            {
                var input = req.Inputs[0];
                var idx = PageRangeParser.Parse(req.Ranges, PdfOperations.GetPageCount(input));
                var pages = PdfOperations.RemovePages(input, idx, req.Output);
                return Done($"Eliminadas {idx.Distinct().Count()} páginas; quedan {pages}.", req.Output, pages);
            }
            case "03":
            {
                var input = req.Inputs[0];
                var res = PdfOperations.Compress(input, req.Output);
                var pct = res.BytesBefore == 0 ? 0 : 100.0 * (res.BytesBefore - res.BytesAfter) / res.BytesBefore;
                var sizes = $"{res.BytesBefore:N0} → {res.BytesAfter:N0} bytes ({pct:0.#} % de reducción)";
                if (!res.Saved)
                    return new OperationResult(false, $"No se guardó: la versión comprimida no es menor ({sizes}). El original no se modificó.", Array.Empty<string>(), res.Pages);
                return Done($"Comprimido: {sizes}.", req.Output, res.Pages);
            }
            case "35":
            {
                var input = req.Inputs[0];
                var idx = PageRangeParser.Parse(req.Ranges, PdfOperations.GetPageCount(input));
                var pages = PdfOperations.DuplicatePages(input, idx, req.Output);
                return Done($"Duplicadas {idx.Distinct().Count()} páginas; el documento tiene ahora {pages}.", req.Output, pages);
            }
            case "27":
            {
                var pages = PdfOperations.Crop(req.Inputs[0], req.CropMarginMm, req.Output);
                return Done($"Recortadas {pages} páginas con margen de {req.CropMarginMm:0.#} mm.", req.Output, pages);
            }
            case "19":
            {
                var order = PageOrderParser.Parse(req.Ranges, PdfOperations.GetPageCount(req.Inputs[0]));
                var pages = PdfOperations.Reorder(req.Inputs[0], order, req.Output);
                return Done($"Páginas reordenadas: {pages}.", req.Output, pages);
            }
            case "38":
            {
                var pages = PdfOperations.Reverse(req.Inputs[0], req.Output);
                return Done($"Orden invertido en {pages} páginas.", req.Output, pages);
            }
            case "14":
            {
                int pages;
                if (!string.IsNullOrWhiteSpace(req.ImagePath))
                {
                    if (!File.Exists(req.ImagePath)) throw new FileNotFoundException("No se encontró la imagen de la marca.", req.ImagePath);
                    pages = PdfOperations.AddImageWatermark(req.Inputs[0], req.ImagePath, req.Output);
                    return Done($"Marca de imagen aplicada a {pages} páginas.", req.Output, pages);
                }
                if (string.IsNullOrWhiteSpace(req.Text)) throw new InvalidOperationException("Escriba un texto o elija una imagen para la marca de agua.");
                pages = PdfOperations.AddTextWatermark(req.Inputs[0], req.Text.Trim(), req.Output);
                return Done($"Marca de agua aplicada a {pages} páginas.", req.Output, pages);
            }
            case "36":
            {
                var basePdf = req.Inputs[0];
                var positions = PageRangeParser.ParsePositions(req.Ranges, PdfOperations.GetPageCount(basePdf));
                if (positions.Count != 1) throw new InvalidOperationException("Indique una sola posición (después de la página N; 0 = al inicio).");
                var pages = PdfOperations.InsertPages(basePdf, req.Inputs[1], positions[0], req.Output);
                return Done($"Insertadas páginas; el documento tiene ahora {pages}.", req.Output, pages);
            }
            case "37":
            {
                var input = req.Inputs[0];
                var positions = PageRangeParser.ParsePositions(req.Ranges, PdfOperations.GetPageCount(input));
                var pages = PdfOperations.InsertBlankPages(input, positions, req.Output);
                return Done($"Insertadas {positions.Distinct().Count()} páginas en blanco; el documento tiene ahora {pages}.", req.Output, pages);
            }
            case "50":
            {
                if (req.Metadata == null) throw new InvalidOperationException("Indique los metadatos a guardar.");
                var pages = PdfOperations.WriteMetadata(req.Inputs[0], req.Metadata, req.Output);
                return Done("Metadatos guardados en una copia nueva.", req.Output, pages);
            }
            case "64":
            {
                var pages = PdfOperations.ClearMetadata(req.Inputs[0], req.Output);
                return Done("Metadatos eliminados en una copia nueva.", req.Output, pages);
            }
            case "39":
            {
                var removed = PdfOperations.RemoveBlankPages(req.Inputs[0], req.Output, out var remaining);
                if (removed == 0)
                    return new OperationResult(false, "No se encontraron páginas vacías; no se creó ningún archivo.", Array.Empty<string>(), remaining);
                return Done($"Eliminadas {removed} páginas vacías; quedan {remaining}.", req.Output, remaining);
            }
            case "41":
            {
                var input = req.Inputs[0];
                var analysis = PdfOperations.AnalyzePages(input);
                var groups = analysis.Where(a => !a.IsEmpty)
                                     .GroupBy(a => a.Fingerprint)
                                     .Where(g => g.Count() > 1)
                                     .ToList();
                var empties = analysis.Where(a => a.IsEmpty).Select(a => a.Index + 1).ToList();
                var lines = new List<string>
                {
                    "Informe de páginas duplicadas",
                    $"Documento: {Path.GetFileName(input)}",
                    $"Páginas: {analysis.Count}",
                    $"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}",
                    "",
                    "Comparación: contenido de página idéntico (huella SHA-256). Las imágenes se comparan por su referencia en el contenido, no por píxeles.",
                    ""
                };
                if (groups.Count == 0) lines.Add("No se encontraron páginas duplicadas.");
                for (int g = 0; g < groups.Count; g++)
                    lines.Add($"Grupo {g + 1}: páginas idénticas {string.Join(", ", groups[g].Select(a => a.Index + 1))}");
                lines.Add("");
                lines.Add(empties.Count == 0 ? "No se encontraron páginas vacías." : $"Páginas vacías: {string.Join(", ", empties)}");
                OutputGuard.WriteBytesAtomic(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine), req.Output);
                return Done($"Informe generado: {groups.Count} grupo(s) de páginas duplicadas, {empties.Count} página(s) vacías.", req.Output, analysis.Count);
            }
            case "42":
            {
                var pages = PdfOperations.ResizePages(req.Inputs[0], req.PageSize, req.Output);
                return Done($"{pages} páginas ajustadas a {req.PageSize}.", req.Output, pages);
            }
            case "22":
            {
                if (string.IsNullOrWhiteSpace(req.NumberFormat)) throw new InvalidOperationException("Escriba el formato de numeración (por ejemplo: Página {n} de {total}).");
                var pages = PdfOperations.AddPageNumbers(req.Inputs[0], req.NumberFormat, req.Output);
                return Done($"Numeradas {pages} páginas.", req.Output, pages);
            }
            case "18":
            {
                if (string.IsNullOrEmpty(req.Text)) throw new InvalidOperationException("Escriba la contraseña para abrir el PDF.");
                var pages = PdfExtendedOperations.Protect(req.Inputs[0], req.Text, req.Output);
                return Done("PDF cifrado con contraseña de apertura (RC4 de 128 bits). Guarde la contraseña: no se puede recuperar.", req.Output, pages);
            }
            case "40":
            {
                var pages = PdfExtendedOperations.Interleave(req.Inputs[0], req.Inputs[1], req.Output);
                return Done($"Intercaladas las páginas de dos documentos: {pages} páginas.", req.Output, pages);
            }
            case "49":
            {
                var pages = PdfExtendedOperations.AddBookmarks(req.Inputs[0], req.Output);
                return Done($"Marcadores creados: {pages} (uno por página).", req.Output, pages);
            }
            case "67":
            {
                var pages = PdfExtendedOperations.Sanitize(req.Inputs[0], req.Output);
                return Done($"Documento sanitizado ({pages} páginas): sin JavaScript, acciones, anotaciones ni adjuntos.", req.Output, pages);
            }
            case "52":
            {
                if (string.IsNullOrWhiteSpace(req.Text)) throw new InvalidOperationException("Indique el color de fondo (#RRGGBB).");
                var pages = PdfExtendedOperations.SetBackground(req.Inputs[0], req.Text, req.Output);
                return Done($"Fondo {req.Text.Trim()} aplicado a {pages} páginas (visible donde el contenido es transparente).", req.Output, pages);
            }
            case "43":
            {
                var (pages, replaced) = PdfExtendedOperations.ReplaceText(req.Inputs[0], req.Text, req.ReplaceWith, req.Output);
                if (replaced == 0)
                    return new OperationResult(false, $"No se encontró «{req.Text}» en el documento. No se creó ningún archivo.", Array.Empty<string>(), pages);
                return Done($"Reemplazadas {replaced} apariciones de «{req.Text}». Revise el resultado: el espaciado del texto nuevo puede variar.", req.Output, pages);
            }
            case "48":
            {
                var pages = PdfExtendedOperations.AddWebLinks(req.Inputs[0], req.Text, req.Output);
                return Done($"Hipervínculo agregado en {pages} páginas.", req.Output, pages);
            }
            case "51":
            {
                if (string.IsNullOrWhiteSpace(req.Text)) throw new InvalidOperationException("Escriba el contenido del código QR.");
                var pages = PdfExtendedOperations.InsertQr(req.Inputs[0], req.Text, req.Output);
                return Done($"Código QR colocado en {pages} páginas (abajo a la izquierda).", req.Output, pages);
            }
            case "45":
            case "46":
            case "47":
            {
                if (string.IsNullOrWhiteSpace(req.Text)) throw new InvalidOperationException("Escriba el texto a colocar.");
                var position = tool.Id switch { "45" => "footer", "46" => "stamp", _ => "bates" };
                var pages = PdfExtendedOperations.StampText(req.Inputs[0], req.Text, position, req.Output);
                return Done($"Texto colocado en {pages} páginas.", req.Output, pages);
            }
            case "04":
            {
                var pages = PdfExtendedOperations.ExportWord(req.Inputs[0], req.Output);
                return Done($"Word creado: {pages} páginas. El diseño es aproximado.", req.Output, pages);
            }
            case "05":
            {
                var pages = PdfExtendedOperations.ExportPowerPoint(req.Inputs[0], req.Output);
                return Done($"PowerPoint creado: {pages} diapositivas.", req.Output, pages);
            }
            case "06":
            {
                var pages = PdfExtendedOperations.ExportExcel(req.Inputs[0], req.Output);
                return Done($"Excel creado: {pages} hojas.", req.Output, pages);
            }
            case "55":
            case "31":
            case "56":
            {
                var format = tool.Id switch { "31" => "md", "56" => "html", _ => "txt" };
                var withText = PdfExtendedOperations.ExportText(req.Inputs[0], format, req.Output);
                return Done($"Texto exportado: {withText} páginas con texto.", req.Output, withText);
            }
            case "58":
            {
                var (saved, skipped, files) = PdfExtendedOperations.ExtractImages(req.Inputs[0], req.Output, ct);
                if (saved == 0)
                    return new OperationResult(false, $"No se guardó ninguna imagen (imágenes no decodificables: {skipped}).", Array.Empty<string>(), 0);
                var note = skipped > 0 ? $" Omitidas {skipped} que no se pudieron decodificar." : "";
                return new OperationResult(true, $"Extraídas {saved} imágenes.{note}", files, saved);
            }
            case "61":
            case "62":
            {
                var tmp = Path.Combine(Path.GetTempPath(), "pdfstation-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var files = await PdfRenderer.RenderAsync(req.Inputs[0], null, tmp, 150, PdfRenderer.OutputImageFormat.Png, ct, progress);
                    PdfExtendedOperations.ConvertRasters(files, blackAndWhite: tool.Id == "62");
                    var pages = PdfOperations.ImagesToPdf(files, req.Output, PdfOperations.ImagePageMode.OriginalSize, ct);
                    var kind = tool.Id == "62" ? "blanco y negro (umbral 50 %)" : "escala de grises";
                    return Done($"Creado PDF en {kind} con {pages} páginas. Es una imagen por página: el texto no se puede seleccionar.", req.Output, pages);
                }
                finally
                {
                    try { Directory.Delete(tmp, recursive: true); } catch { /* limpieza best-effort */ }
                }
            }
            case "25":
            {
                var lines = PdfExtendedOperations.Compare(req.Inputs[0], req.Inputs[1]);
                OutputGuard.WriteBytesAtomic(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine), req.Output);
                return Done(lines[3], req.Output, 0);
            }
            case "68":
            {
                var lines = PdfExtendedOperations.AnalyzeStructure(req.Inputs[0]);
                OutputGuard.WriteBytesAtomic(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine), req.Output);
                return Done("Análisis de estructura generado.", req.Output, 0);
            }
            case "71":
            {
                var lines = PdfExtendedOperations.FindSensitive(req.Inputs[0]);
                OutputGuard.WriteBytesAtomic(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine), req.Output);
                return Done(lines[0], req.Output, 0);
            }
            default:
                throw new InvalidOperationException($"Sin implementación para la herramienta {tool.Id}.");
        }
    }

    private static IReadOnlyList<int>? ParseOptionalRanges(string ranges, string input)
    {
        if (string.IsNullOrWhiteSpace(ranges)) return null;
        return PageRangeParser.Parse(ranges, PdfOperations.GetPageCount(input));
    }

    private static OperationResult Done(string message, string output, int pages)
        => new(true, message, new[] { output }, pages);
}






