namespace PDFStation.Core.Catalog;

/// <summary>Estado de disponibilidad de una herramienta. Solo <see cref="Implemented"/> ejecuta operaciones reales.</summary>
public enum ToolStatus
{
    Implemented,
    Partial,
    Pending,
    BlockedDependency,
    BlockedHardware,
    RequiresAuthorization
}

public enum ToolCategory
{
    Organizar,
    Crear,
    Convertir,
    Editar,
    Optimizar,
    Seguridad,
    Firmas,
    Ocr,
    InteligenciaArtificial,
    Automatizacion
}

/// <summary>Metadatos de una herramienta del catálogo central.</summary>
public sealed record ToolDefinition(
    string Id,
    string Name,
    string Description,
    ToolCategory Category,
    string Inputs,
    string Outputs,
    ToolStatus Status,
    string Note = "")
{
    public bool IsAvailable => Status == ToolStatus.Implemented;

    public bool NeedsRanges => Id is "02" or "19" or "33" or "34" or "35" or "36" or "37";

    public bool NeedsText => Id is "14" or "18" or "43" or "45" or "46" or "47" or "48" or "51" or "52";

    /// <summary>Segundo campo de texto (texto de reemplazo).</summary>
    public bool NeedsReplace => Id == "43";

    public bool NeedsMetadata => Id == "50";

    public bool NeedsPageSize => Id == "42";

    public bool NeedsNumberFormat => Id == "22";

    public bool NeedsCropMargin => Id == "27";

    public bool NeedsRotation => Id == "15";

    public bool NeedsRender => Id is "11" or "54";

    public bool NeedsImageOptions => Id == "12";

    /// <summary>Indica si la salida es una carpeta (varios archivos) en lugar de un único archivo.</summary>
    public bool OutputIsFolder => Id is "02" or "11" or "54" or "58";

    /// <summary>Extensión del archivo de salida (sin punto).</summary>
    public string OutputExtension => Id switch
    {
        "41" or "25" or "55" or "68" or "71" => "txt",
        "31" => "md",
        "56" => "html",
        "04" => "docx",
        "05" => "pptx",
        "06" => "xlsx",
        _ => "pdf"
    };

    /// <summary>Extensiones aceptadas como entrada (en minúsculas, sin punto).</summary>
    public IReadOnlyList<string> AcceptedExtensions => Id == "12"
        ? new[] { "jpg", "jpeg", "jfif", "png", "bmp", "gif", "tif", "tiff" }
        : new[] { "pdf" };
}






