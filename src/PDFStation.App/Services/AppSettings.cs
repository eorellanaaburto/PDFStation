using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PDFStation.Services;

/// <summary>Preferencias locales de la aplicación (no contienen datos de documentos).</summary>
public sealed class AppSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    public bool SidebarExpanded { get; set; } = true;

    /// <summary>Carpeta donde se guardan los resultados. Vacía = Documentos\PDFStation.</summary>
    public string OutputFolder { get; set; } = "";

    /// <summary>Identificadores de herramientas marcadas como favoritas.</summary>
    public List<string> Favorites { get; set; } = new();

    /// <summary>Rutas de archivos usados recientemente en operaciones completadas.</summary>
    public List<string> RecentFiles { get; set; } = new();

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PDFStation", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "No se pudo leer la configuración; se usan valores predeterminados");
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "No se pudo guardar la configuración");
        }
    }
}
