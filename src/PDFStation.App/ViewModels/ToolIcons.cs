using PDFStation.Core.Catalog;

namespace PDFStation.ViewModels;

/// <summary>
/// Icono de cada herramienta: glifo de Segoe MDL2 Assets (incluido en Windows 10 y 11).
/// Los códigos se verificaron dibujándolos con la fuente instalada. Son iconos genéricos:
/// algunos representan la idea general de la función y no una imagen exacta.
/// </summary>
public static class ToolIcons
{
    public const string FontFamily = "Segoe MDL2 Assets";

    public static string For(ToolDefinition tool) => tool.Id switch
    {
        "01" => "",                          // unir: signo más
        "02" => "",                          // dividir: tijeras
        "03" => "",                          // comprimir: flecha hacia abajo
        "11" or "12" or "54" => "",          // imágenes: galería
        "13" => "",                          // firmar: lápiz
        "14" => "",                          // marca de agua: página
        "15" => "",                          // rotar
        "17" => "",                          // desbloquear: llave
        "18" => "",                          // proteger: candado
        "19" => "",                          // ordenar: lista
        "22" => "",                          // números de página: texto
        "24" => "",                          // OCR
        "26" => "",                          // censurar: escudo
        "29" => "",                          // resumir con IA: estrella
        "30" => "",                          // traducir: sobre con flecha
        "33" => "",                          // extraer páginas: documento con flecha
        "34" or "39" => "",                  // eliminar: papelera
        "35" or "41" => "",                  // duplicar / detectar duplicadas: copias
        "36" or "37" => "",                  // insertar / páginas en blanco
        "38" => "",                          // invertir orden: cruce de flechas
        "42" => "",                          // cambiar tamaño: caja con flecha
        "50" => "",                          // metadatos: ficha
        "64" => "",                          // limpiar metadatos: X
        _ => CategoryIcon(tool.Category)
    };

    private static string CategoryIcon(ToolCategory category) => category switch
    {
        ToolCategory.Organizar => "",
        ToolCategory.Crear => "",
        ToolCategory.Convertir => "",
        ToolCategory.Editar => "",
        ToolCategory.Optimizar => "",
        ToolCategory.Seguridad => "",
        ToolCategory.Firmas => "",
        ToolCategory.Ocr => "",
        ToolCategory.InteligenciaArtificial => "",
        ToolCategory.Automatizacion => "",
        _ => ""
    };
}
