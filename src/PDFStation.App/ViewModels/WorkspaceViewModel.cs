using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PDFStation.Core.Catalog;
using PDFStation.Core.Pdf;
using Serilog;

namespace PDFStation.ViewModels;

/// <summary>Estación de trabajo de una herramienta: entradas, parámetros, ejecución y registro.</summary>
public partial class WorkspaceViewModel : ObservableObject
{
    private CancellationTokenSource? _cts;

    public WorkspaceViewModel(ToolDefinition tool)
    {
        Tool = tool;
        _output = DefaultOutput(tool);
    }

    public ToolDefinition Tool { get; }

    public string Title => Tool.Name;

    public string IconGlyph => ToolIcons.For(Tool);

    public string Description => Tool.Description;

    public string InputsHeader => $"Archivos de entrada ({Inputs.Count})";

    public string InputsHint => $"Formatos aceptados: {string.Join(", ", Tool.AcceptedExtensions)}";

    public ObservableCollection<string> Inputs { get; } = new();

    public ObservableCollection<string> LogEntries { get; } = new();

    public bool ShowRanges => Tool.NeedsRanges;

    public bool ShowRotation => Tool.NeedsRotation;

    public bool ShowRender => Tool.NeedsRender;

    public bool ShowImageOptions => Tool.NeedsImageOptions;

    public bool ShowText => Tool.NeedsText;

    public bool ShowMetadata => Tool.NeedsMetadata;

    public string RangesHint => Tool.Id switch
    {
        "02" => "Grupos separados por ';' (ej.: 1-3;4-6). Vacío = una página por archivo.",
        "19" => "Orden completo de las páginas, sin repetir. Ej.: 3,1,2 para un documento de 3 páginas.",
        "36" => "Número de página después del cual insertar (0 = al inicio). Ej.: 3",
        "37" => "Posiciones separadas por coma; 0 = al inicio. Ej.: 0,2,5",
        _ => "Ej.: 1-3,5,8-  (\"8-\" significa hasta el final)."
    };

    [ObservableProperty] private string _watermarkText = "CONFIDENCIAL";

    [ObservableProperty] private string _watermarkImagePath = "";

    public bool ShowPageSize => Tool.NeedsPageSize;

    public IReadOnlyList<ComboItem<string>> PageSizeOptions { get; } =
    [
        new("A4 (210 × 297 mm)", "A4"), new("Carta (8,5 × 11 in)", "Carta"), new("Oficio (8,5 × 13 in)", "Oficio"),
        new("Legal (8,5 × 14 in)", "Legal"), new("A3", "A3"), new("A5", "A5")
    ];

    [ObservableProperty] private string _pageSizeName = "A4";

    public bool ShowNumberFormat => Tool.NeedsNumberFormat;

    [ObservableProperty] private string _numberFormat = "Página {n} de {total}";

    public bool ShowCropMargin => Tool.NeedsCropMargin;

    public IReadOnlyList<ComboItem<double>> CropMarginOptions { get; } =
    [
        new("5 mm", 5), new("10 mm", 10), new("15 mm", 15), new("20 mm", 20), new("25 mm", 25)
    ];

    [ObservableProperty] private double _cropMarginMm = 10;

    [ObservableProperty] private string _metaTitle = "";

    [ObservableProperty] private string _metaAuthor = "";

    [ObservableProperty] private string _metaSubject = "";

    [ObservableProperty] private string _metaKeywords = "";

    public IReadOnlyList<ComboItem<int>> RotationOptions { get; } =
    [
        new("90° a la derecha", 90), new("180°", 180), new("90° a la izquierda", 270)
    ];

    public IReadOnlyList<ComboItem<int>> DpiOptions { get; } =
    [
        new("72 ppp", 72), new("150 ppp", 150), new("200 ppp", 200), new("300 ppp", 300), new("600 ppp", 600)
    ];

    public IReadOnlyList<ComboItem<PdfRenderer.OutputImageFormat>> ImageFormatOptions { get; } =
    [
        new("PNG (sin pérdida)", PdfRenderer.OutputImageFormat.Png),
        new("JPG (calidad 92)", PdfRenderer.OutputImageFormat.Jpeg)
    ];

    public IReadOnlyList<ComboItem<PdfOperations.ImagePageMode>> ImageModeOptions { get; } =
    [
        new("A4 ajustada con márgenes", PdfOperations.ImagePageMode.FitA4),
        new("Tamaño original de la imagen", PdfOperations.ImagePageMode.OriginalSize)
    ];

    [ObservableProperty] private string _ranges = "";

    [ObservableProperty] private int _rotation = 90;

    [ObservableProperty] private int _dpi = 150;

    [ObservableProperty] private PdfRenderer.OutputImageFormat _imageFormat = PdfRenderer.OutputImageFormat.Png;

    [ObservableProperty] private PdfOperations.ImagePageMode _imageMode = PdfOperations.ImagePageMode.FitA4;

    [ObservableProperty] private string _output;

    [ObservableProperty] private bool _isRunning;

    [ObservableProperty] private string _resultMessage = "";

    /// <summary>Solicitud de cierre de la estación de trabajo (vuelve al Centro de herramientas).</summary>
    public Action? CloseRequested { get; set; }

    /// <summary>Se invoca al terminar una operación, con su registro para el panel de sesión.</summary>
    public Action<JobRecord>? JobFinished { get; set; }

    public void RequestClose() => CloseRequested?.Invoke();

    public void AddInputs(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            if (!Tool.AcceptedExtensions.Contains(ext))
            {
                WriteLog($"Omitido (formato no compatible): {Path.GetFileName(path)}");
                continue;
            }
            if (Inputs.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase))) continue;
            Inputs.Add(path);
        }
        if (Tool.NeedsMetadata && Inputs.Count > 0) LoadMetadata(Inputs[0]);
        OnInputsChanged();
    }

    private void LoadMetadata(string path)
    {
        try
        {
            var m = PdfOperations.ReadMetadata(path);
            MetaTitle = m.Title;
            MetaAuthor = m.Author;
            MetaSubject = m.Subject;
            MetaKeywords = m.Keywords;
            WriteLog($"Metadatos leídos de {Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            WriteLog("No se pudieron leer los metadatos: " + ex.Message);
        }
    }

    public void RemoveInputs(IEnumerable<string> paths)
    {
        foreach (var p in paths.ToList()) Inputs.Remove(p);
        OnInputsChanged();
    }

    public void MoveInput(int index, int delta)
    {
        var target = index + delta;
        if (index < 0 || target < 0 || target >= Inputs.Count) return;
        Inputs.Move(index, target);
    }

    public void ClearInputs()
    {
        Inputs.Clear();
        OnInputsChanged();
    }

    private void OnInputsChanged()
    {
        OnPropertyChanged(nameof(InputsHeader));
        RunCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync()
    {
        IsRunning = true;
        ResultMessage = "";
        _cts = new CancellationTokenSource();
        var metadata = Tool.NeedsMetadata
            ? new DocumentMetadata(MetaTitle.Trim(), MetaAuthor.Trim(), MetaSubject.Trim(), MetaKeywords.Trim())
            : null;
        var request = new ToolRequest(Inputs.ToList(), Output, Ranges, Rotation, Dpi, ImageFormat, ImageMode, WatermarkText.Trim(), metadata, WatermarkImagePath.Trim(), PageSizeName, NumberFormat.Trim(), CropMarginMm);
        var progress = new Progress<int>(n => ResultMessage = $"Procesando… {n} página(s) completada(s)");
        WriteLog($"Inicio: {Tool.Name}");
        try
        {
            var result = await ToolRunner.RunAsync(Tool.Id, request, progress, _cts.Token);
            ResultMessage = result.Message;
            WriteLog(result.Message);
            foreach (var o in result.Outputs) WriteLog($"Salida: {o}");
            JobFinished?.Invoke(new JobRecord(DateTime.Now, Tool.Name, request.Inputs, result.Outputs.ToList(), result.Success, result.Message));
        }
        catch (OperationCanceledException)
        {
            ResultMessage = "Operación cancelada.";
            WriteLog(ResultMessage);
            JobFinished?.Invoke(new JobRecord(DateTime.Now, Tool.Name, request.Inputs, Array.Empty<string>(), false, ResultMessage));
        }
        catch (Exception ex)
        {
            ResultMessage = ex.Message;
            WriteLog("Error: " + ex.Message);
            Log.Error(ex, "Error en herramienta {ToolId}", Tool.Id);
            JobFinished?.Invoke(new JobRecord(DateTime.Now, Tool.Name, request.Inputs, Array.Empty<string>(), false, ex.Message));
        }
        finally
        {
            IsRunning = false;
            _cts.Dispose();
            _cts = null;
        }
    }

    private bool CanRun() => !IsRunning && Inputs.Count > 0;

    [RelayCommand]
    private void Cancel() => _cts?.Cancel();

    partial void OnIsRunningChanged(bool value) => RunCommand.NotifyCanExecuteChanged();

    private void WriteLog(string message)
    {
        LogEntries.Add($"{DateTime.Now:HH:mm:ss}  {message}");
    }

    private static string DefaultOutput(ToolDefinition tool)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PDFStation");
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        return tool.OutputIsFolder
            ? Path.Combine(root, $"{tool.Id}_{stamp}")
            : Path.Combine(root, $"{tool.Id}_{stamp}.{tool.OutputExtension}");
    }
}





