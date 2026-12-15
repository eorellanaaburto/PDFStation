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
    double CropMarginMm = 10);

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






