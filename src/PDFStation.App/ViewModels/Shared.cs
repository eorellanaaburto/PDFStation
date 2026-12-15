using PDFStation.Core.Catalog;

namespace PDFStation.ViewModels;

/// <summary>Elemento de lista desplegable con etiqueta visible y valor.</summary>
public sealed record ComboItem<T>(string Label, T Value);

/// <summary>Entrada de navegación del panel lateral.</summary>
public sealed record NavItem(string Title, string Icon, ToolCategory? Category, bool IsEnabled, string Tooltip);

/// <summary>Archivo reciente (ruta real que existe en disco).</summary>
public sealed record RecentFileItem(string Name, string Path);

/// <summary>Resultado de una operación ejecutada en esta sesión.</summary>
public sealed record JobRecord(DateTime When, string ToolName, IReadOnlyList<string> Inputs, IReadOnlyList<string> Outputs, bool Success, string Message)
{
    public string Display => $"{When:HH:mm}   {(Success ? "✔ Completado" : "✖ Error")}   {ToolName}   ·   {Message}";
}

