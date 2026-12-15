using static PDFStation.Core.Catalog.ToolCategory;
using static PDFStation.Core.Catalog.ToolStatus;

namespace PDFStation.Core.Catalog;

/// <summary>Catálogo de herramientas disponibles en la versión actual. Las no implementadas se retiraron; ver docs/TOOL_CATALOG.md.</summary>
public static class ToolRegistry
{

    private static readonly ToolDefinition[] All =
    [
        // 10.1 Herramientas obligatorias de la referencia
        Ok("01", "Unir PDF", "Combina varios PDF e imágenes en un único documento, en el orden indicado.", Organizar, "PDF", "PDF"),
        Ok("02", "Dividir PDF", "Separa un PDF en varios archivos según rangos de páginas.", Organizar, "PDF", "Carpeta con PDF"),
        Ok("03", "Comprimir PDF", "Reduce el tamaño con compresión de flujos (sin pérdida). No reduce imágenes.", Optimizar, "PDF", "PDF"),
        Ok("11", "PDF a JPG", "Exporta cada página como imagen JPG o PNG.", Convertir, "PDF", "Carpeta con imágenes"),
        Ok("12", "JPG a PDF", "Crea un PDF con una imagen por página.", Crear, "JPG, PNG, BMP, GIF, TIFF", "PDF"),
        Ok("14", "Marca de agua", "Agrega un texto diagonal o una imagen sobre todas las páginas.", Editar, "PDF", "PDF"),
        Ok("15", "Rotar PDF", "Rota todas las páginas 90°, 180° o 270°.", Organizar, "PDF", "PDF"),
        Ok("18", "Proteger PDF", "Cifra el PDF con contraseñas y restricciones.", Seguridad, "PDF", "PDF cifrado"),
        Ok("19", "Ordenar PDF", "Reordena las páginas según una lista completa (ej.: 3,1,2). Cada página debe aparecer una vez.", Organizar, "PDF", "PDF"),
        Ok("22", "Números de página", "Escribe el número de página en la parte inferior central. Admite {n} (número) y {total} (total de páginas).", Editar, "PDF", "PDF"),
        Ok("25", "Comparar PDF", "Compara dos documentos por texto y visualmente.", Editar, "PDF, PDF", "Informe"),
        Ok("27", "Recortar PDF", "Define un área visible más pequeña quitando un margen uniforme en milímetros. No borra contenido: el recorte se puede revertir.", Editar, "PDF", "PDF"),
        Ok("31", "PDF a Markdown", "Exporta encabezados, párrafos, listas y tablas en Markdown.", Convertir, "PDF", "MD"),

        // 10.2 Herramientas adicionales
        Ok("33", "Extraer páginas", "Crea un PDF con las páginas indicadas.", Organizar, "PDF", "PDF"),
        Ok("34", "Eliminar páginas", "Crea un PDF sin las páginas indicadas.", Organizar, "PDF", "PDF"),
        Ok("35", "Duplicar páginas", "Inserta una copia justo después de cada página indicada.", Organizar, "PDF", "PDF"),
        Ok("36", "Insertar páginas", "Inserta todas las páginas de un segundo PDF después de la página indicada.", Organizar, "PDF, PDF", "PDF"),
        Ok("37", "Insertar páginas en blanco", "Agrega páginas en blanco después de las posiciones indicadas.", Organizar, "PDF", "PDF"),
        Ok("38", "Invertir orden de páginas", "Crea un PDF con las páginas en orden inverso.", Organizar, "PDF", "PDF"),
        Ok("39", "Eliminar páginas vacías", "Crea una copia sin las páginas que no tienen contenido visible.", Organizar, "PDF", "PDF"),
        Ok("40", "Intercalar documentos PDF", "Alterna páginas de dos o más PDF.", Organizar, "PDF", "PDF"),
        Ok("41", "Detectar páginas duplicadas", "Genera un informe (TXT) con páginas idénticas y páginas vacías.", Organizar, "PDF", "Informe TXT"),
        Ok("42", "Cambiar tamaño de páginas", "Ajusta el contenido de cada página a un tamaño estándar (escala proporcional, centrado). El texto sigue siendo vectorial.", Editar, "PDF", "PDF"),
        Ok("45", "Encabezados y pies de página", "Agrega encabezados y pies con variables.", Editar, "PDF", "PDF"),
        Ok("46", "Timbres personalizados", "Timbres con texto, fecha y plantillas.", Editar, "PDF", "PDF"),
        Ok("47", "Numeración Bates", "Numeración Bates con prefijo y sufijo.", Editar, "PDF", "PDF"),
        Ok("43", "Buscar y reemplazar texto", "Reemplaza texto existente en todas las páginas. El texto nuevo puede tener espaciado distinto al original.", Editar, "PDF", "PDF"),
        Ok("48", "Agregar hipervínculos", "Crea enlaces externos e internos.", Editar, "PDF", "PDF"),
        Ok("49", "Marcadores e índices", "Edita marcadores y genera índices con enlaces.", Editar, "PDF", "PDF"),
        Ok("50", "Editor de metadatos", "Lee y edita título, autor, asunto y palabras clave.", Editar, "PDF", "PDF"),
        Ok("51", "Insertar códigos QR", "Genera y coloca códigos QR.", Editar, "PDF", "PDF"),
        Ok("52", "Cambiar fondo", "Cambia el color o imagen de fondo de las páginas.", Editar, "PDF", "PDF"),
        Ok("54", "PDF a imágenes", "Exporta páginas a PNG o JPG con resolución configurable.", Convertir, "PDF", "Carpeta con imágenes"),
        Ok("04", "PDF a Word", "Convierte el PDF a Word (.docx) con párrafos, tamaños, negritas, imágenes y tablas con líneas. Aproximado: el diseño exacto no se conserva.", Convertir, "PDF", "DOCX"),
        Ok("05", "PDF a PowerPoint", "Crea una diapositiva por página con el texto, las tablas y las imágenes (.pptx).", Convertir, "PDF", "PPTX"),
        Ok("06", "PDF a Excel", "Crea una hoja por página: párrafos en la columna A y tablas en sus celdas (.xlsx).", Convertir, "PDF", "XLSX"),
        Ok("55", "PDF a TXT", "Extrae el texto de las páginas.", Convertir, "PDF", "TXT"),
        Ok("56", "PDF a HTML", "Reconstruye el contenido en HTML.", Convertir, "PDF", "HTML"),
        Ok("58", "Extraer imágenes", "Guarda imágenes incrustadas en el PDF.", Convertir, "PDF", "Imágenes"),
        Ok("61", "PDF a escala de grises", "Convierte colores a escala de grises.", Optimizar, "PDF", "PDF"),
        Ok("62", "PDF a blanco y negro", "Binariza las páginas.", Optimizar, "PDF", "PDF"),
        Ok("64", "Limpiar metadatos", "Borra título, autor, asunto, palabras clave, creador y productor.", Seguridad, "PDF", "PDF"),
        Ok("67", "Sanitizar PDF", "Elimina JavaScript, acciones y adjuntos.", Seguridad, "PDF", "PDF"),
        Ok("68", "Analizar estructura PDF", "Muestra versión, objetos, fuentes, imágenes y advertencias.", Optimizar, "PDF", "Informe"),
        Ok("71", "Detectar información sensible", "Detecta RUT, correos, teléfonos y otros datos.", Seguridad, "PDF", "Informe")
    ];

    public static IReadOnlyList<ToolDefinition> Tools => All;

    public static ToolDefinition? Find(string id) => All.FirstOrDefault(t => t.Id == id);

    private static ToolDefinition Ok(string id, string name, string desc, ToolCategory cat, string inputs, string outputs)
        => new(id, name, desc, cat, inputs, outputs, Implemented);
}







