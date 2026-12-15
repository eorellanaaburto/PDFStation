using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PDFStation.Core.Catalog;

namespace PDFStation.ViewModels;

/// <summary>Tarjeta de herramienta en el Centro de herramientas.</summary>
public sealed class ToolCardViewModel : ObservableObject
{
    public ToolCardViewModel(ToolDefinition tool)
    {
        Tool = tool;
    }

    public ToolDefinition Tool { get; }

    private bool _isFavorite;

    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    public string Id => Tool.Id;

    public string Name => Tool.Name;

    public string Description => Tool.Description;

    public string Note => Tool.Note;

    public string IconGlyph => ToolIcons.For(Tool);

    public ToolCategory Category => Tool.Category;

    public string CategoryText => Tool.Category switch
    {
        ToolCategory.Organizar => "Organizar",
        ToolCategory.Crear => "Crear",
        ToolCategory.Convertir => "Convertir",
        ToolCategory.Editar => "Editar",
        ToolCategory.Optimizar => "Optimizar",
        ToolCategory.Seguridad => "Seguridad",
        ToolCategory.Firmas => "Firmas",
        ToolCategory.Ocr => "OCR",
        ToolCategory.InteligenciaArtificial => "IA",
        ToolCategory.Automatizacion => "Automatización",
        _ => Tool.Category.ToString()
    };

    public string StatusText => Tool.Status switch
    {
        ToolStatus.Implemented => "Disponible",
        ToolStatus.Partial => "Parcial",
        ToolStatus.Pending => "Pendiente",
        ToolStatus.BlockedDependency => "Bloqueada por dependencia",
        ToolStatus.BlockedHardware => "Bloqueada por hardware",
        ToolStatus.RequiresAuthorization => "Requiere autorización",
        _ => Tool.Status.ToString()
    };

    public Brush StatusBrush
    {
        get
        {
            var key = Tool.IsAvailable ? "SuccessBrush" : Tool.Status == ToolStatus.Partial ? "WarningBrush" : "TextSecondaryBrush";
            return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
        }
    }

    /// <summary>Notifica el cambio de tema para recalcular el color de estado.</summary>
    public void RefreshTheme() => OnPropertyChanged(nameof(StatusBrush));
}
