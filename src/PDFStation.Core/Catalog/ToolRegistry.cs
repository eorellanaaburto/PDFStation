using static PDFStation.Core.Catalog.ToolCategory;
using static PDFStation.Core.Catalog.ToolStatus;

namespace PDFStation.Core.Catalog;

/// <summary>Catálogo central de las 72 herramientas (identificadores estables).</summary>
public static class ToolRegistry
{
    private const string NoDepOffice = "Requiere Microsoft Office o LibreOffice; motor aún no implementado.";
    private const string NoOcr = "Requiere Tesseract (no instalado en este equipo); motor aún no integrado.";

    private static readonly ToolDefinition[] All =
    [
        // 10.1 Herramientas obligatorias de la referencia
        Ok("01", "Unir PDF", "Combina varios PDF e imágenes en un único documento, en el orden indicado.", Organizar, "PDF", "PDF"),
        Ok("02", "Dividir PDF", "Separa un PDF en varios archivos según rangos de páginas.", Organizar, "PDF", "Carpeta con PDF"),
        Ok("03", "Comprimir PDF", "Reduce el tamaño con compresión de flujos (sin pérdida). No reduce imágenes.", Optimizar, "PDF", "PDF"),
        Pend("04", "PDF a Word", "Convierte PDF a DOCX editable.", Convertir, "PDF", "DOCX", BlockedDependency, NoDepOffice),
        Pend("05", "PDF a PowerPoint", "Convierte PDF a PPTX.", Convertir, "PDF", "PPTX", BlockedDependency, NoDepOffice),
        Pend("06", "PDF a Excel", "Extrae tablas de PDF a XLSX.", Convertir, "PDF", "XLSX", BlockedDependency, NoDepOffice),
        Pend("07", "Word a PDF", "Convierte documentos Word a PDF.", Crear, "DOC, DOCX", "PDF", BlockedDependency, NoDepOffice),
        Pend("08", "PowerPoint a PDF", "Convierte presentaciones a PDF.", Crear, "PPT, PPTX", "PDF", BlockedDependency, NoDepOffice),
        Pend("09", "Excel a PDF", "Convierte hojas de cálculo a PDF.", Crear, "XLS, XLSX", "PDF", BlockedDependency, NoDepOffice),
        Pend("10", "Editar PDF", "Edición de texto, imágenes y formas sobre el documento.", Editar, "PDF", "PDF"),
        Ok("11", "PDF a JPG", "Exporta cada página como imagen JPG o PNG.", Convertir, "PDF", "Carpeta con imágenes"),
        Ok("12", "JPG a PDF", "Crea un PDF con una imagen por página.", Crear, "JPG, PNG, BMP, GIF, TIFF", "PDF"),
        Pend("13", "Firmar PDF", "Firma visual y firma digital PAdES.", Firmas, "PDF, certificado", "PDF firmado", RequiresAuthorization, "Requiere implementación de firma digital y certificado del usuario."),
        Ok("14", "Marca de agua", "Agrega un texto diagonal o una imagen sobre todas las páginas.", Editar, "PDF", "PDF"),
        Ok("15", "Rotar PDF", "Rota todas las páginas 90°, 180° o 270°.", Organizar, "PDF", "PDF"),
        Pend("16", "HTML a PDF", "Convierte HTML a PDF mediante WebView2 con acceso local bloqueado.", Crear, "HTML, HTM", "PDF"),
        Pend("17", "Desbloquear PDF", "Elimina contraseña de un PDF con credenciales autorizadas.", Seguridad, "PDF cifrado", "PDF", RequiresAuthorization, "Requiere implementación y credenciales proporcionadas por el usuario."),
        Pend("18", "Proteger PDF", "Cifra el PDF con contraseñas y restricciones.", Seguridad, "PDF", "PDF cifrado"),
        Ok("19", "Ordenar PDF", "Reordena las páginas según una lista completa (ej.: 3,1,2). Cada página debe aparecer una vez.", Organizar, "PDF", "PDF"),
        Pend("20", "PDF a PDF/A", "Convierte a un perfil PDF/A y valida el resultado.", Optimizar, "PDF", "PDF/A"),
        Pend("21", "Reparar PDF", "Intenta recuperar la estructura de archivos dañados.", Optimizar, "PDF dañado", "PDF"),
        Ok("22", "Números de página", "Escribe el número de página en la parte inferior central. Admite {n} (número) y {total} (total de páginas).", Editar, "PDF", "PDF"),
        Pend("23", "Escanear a PDF", "Digitaliza documentos con escáner WIA/TWAIN.", Crear, "Escáner", "PDF", BlockedHardware, "Requiere escáner WIA/TWAIN conectado para probar."),
        Pend("24", "OCR PDF", "Reconocimiento de texto para generar PDF buscable.", Ocr, "PDF escaneado", "PDF con texto", BlockedDependency, NoOcr),
        Pend("25", "Comparar PDF", "Compara dos documentos por texto y visualmente.", Editar, "PDF, PDF", "Informe"),
        Pend("26", "Censurar PDF", "Elimina permanentemente contenido seleccionado y valida la eliminación.", Seguridad, "PDF", "PDF censurado"),
        Ok("27", "Recortar PDF", "Define un área visible más pequeña quitando un margen uniforme en milímetros. No borra contenido: el recorte se puede revertir.", Editar, "PDF", "PDF"),
        Pend("28", "Formularios PDF", "Crea, lee y completa campos AcroForm.", Editar, "PDF", "PDF"),
        Pend("29", "Resumir con IA", "Genera resúmenes con un proveedor IA configurado.", InteligenciaArtificial, "PDF", "Texto", RequiresAuthorization, "Requiere proveedor IA local (Ollama/LM Studio) o autorización para API externa."),
        Pend("30", "Traducir PDF", "Traduce documentos completos o fragmentos.", InteligenciaArtificial, "PDF", "PDF/TXT", RequiresAuthorization, "Requiere proveedor IA configurado."),
        Pend("31", "PDF a Markdown", "Exporta encabezados, párrafos, listas y tablas en Markdown.", Convertir, "PDF", "MD"),
        Pend("32", "Crear flujos de trabajo", "Editor visual de automatizaciones.", Automatizacion, "Varios", "Flujo .json"),

        // 10.2 Herramientas adicionales
        Ok("33", "Extraer páginas", "Crea un PDF con las páginas indicadas.", Organizar, "PDF", "PDF"),
        Ok("34", "Eliminar páginas", "Crea un PDF sin las páginas indicadas.", Organizar, "PDF", "PDF"),
        Ok("35", "Duplicar páginas", "Inserta una copia justo después de cada página indicada.", Organizar, "PDF", "PDF"),
        Ok("36", "Insertar páginas", "Inserta todas las páginas de un segundo PDF después de la página indicada.", Organizar, "PDF, PDF", "PDF"),
        Ok("37", "Insertar páginas en blanco", "Agrega páginas en blanco después de las posiciones indicadas.", Organizar, "PDF", "PDF"),
        Ok("38", "Invertir orden de páginas", "Crea un PDF con las páginas en orden inverso.", Organizar, "PDF", "PDF"),
        Ok("39", "Eliminar páginas vacías", "Crea una copia sin las páginas que no tienen contenido visible.", Organizar, "PDF", "PDF"),
        Pend("40", "Intercalar documentos PDF", "Alterna páginas de dos o más PDF.", Organizar, "PDF", "PDF"),
        Ok("41", "Detectar páginas duplicadas", "Genera un informe (TXT) con páginas idénticas y páginas vacías.", Organizar, "PDF", "Informe TXT"),
        Ok("42", "Cambiar tamaño de páginas", "Ajusta el contenido de cada página a un tamaño estándar (escala proporcional, centrado). El texto sigue siendo vectorial.", Editar, "PDF", "PDF"),
        Pend("43", "Buscar y reemplazar texto", "Reemplaza texto existente cuando el motor lo permita.", Editar, "PDF", "PDF"),
        Pend("44", "Editor de imágenes PDF", "Reemplaza, recorta y gira imágenes incrustadas.", Editar, "PDF", "PDF"),
        Pend("45", "Encabezados y pies de página", "Agrega encabezados y pies con variables.", Editar, "PDF", "PDF"),
        Pend("46", "Timbres personalizados", "Timbres con texto, fecha y plantillas.", Editar, "PDF", "PDF"),
        Pend("47", "Numeración Bates", "Numeración Bates con prefijo y sufijo.", Editar, "PDF", "PDF"),
        Pend("48", "Agregar hipervínculos", "Crea enlaces externos e internos.", Editar, "PDF", "PDF"),
        Pend("49", "Marcadores e índices", "Edita marcadores y genera índices con enlaces.", Editar, "PDF", "PDF"),
        Ok("50", "Editor de metadatos", "Lee y edita título, autor, asunto y palabras clave.", Editar, "PDF", "PDF"),
        Pend("51", "Insertar códigos QR", "Genera y coloca códigos QR.", Editar, "PDF", "PDF"),
        Pend("52", "Cambiar fondo", "Cambia el color o imagen de fondo de las páginas.", Editar, "PDF", "PDF"),
        Pend("53", "Conversor universal a PDF", "Convierte cualquier formato compatible a PDF con modos de creación.", Crear, "Varios", "PDF"),
        Ok("54", "PDF a imágenes", "Exporta páginas a PNG o JPG con resolución configurable.", Convertir, "PDF", "Carpeta con imágenes"),
        Pend("55", "PDF a TXT", "Extrae el texto de las páginas.", Convertir, "PDF", "TXT"),
        Pend("56", "PDF a HTML", "Reconstruye el contenido en HTML.", Convertir, "PDF", "HTML"),
        Pend("57", "PDF a CSV", "Extrae tablas a CSV.", Convertir, "PDF", "CSV"),
        Pend("58", "Extraer imágenes", "Guarda imágenes incrustadas en el PDF.", Convertir, "PDF", "Imágenes"),
        Pend("59", "Extraer archivos adjuntos", "Guarda los adjuntos embebidos.", Convertir, "PDF", "Archivos"),
        Pend("60", "Conversión masiva", "Ejecuta conversiones en lote desde la cola de procesamiento.", Automatizacion, "Varios", "Varios"),
        Pend("61", "PDF a escala de grises", "Convierte colores a escala de grises.", Optimizar, "PDF", "PDF"),
        Pend("62", "PDF a blanco y negro", "Binariza las páginas.", Optimizar, "PDF", "PDF"),
        Pend("63", "Validar firmas digitales", "Valida firmas PAdES, cadena de confianza e integridad.", Firmas, "PDF firmado", "Informe", RequiresAuthorization, "Requiere motor de validación de firmas."),
        Ok("64", "Limpiar metadatos", "Borra título, autor, asunto, palabras clave, creador y productor.", Seguridad, "PDF", "PDF"),
        Pend("65", "Aplanar PDF", "Aplana anotaciones y formularios.", Editar, "PDF", "PDF"),
        Pend("66", "Validar PDF/A", "Valida el cumplimiento de PDF/A con veraPDF.", Optimizar, "PDF", "Informe", BlockedDependency, "Requiere veraPDF instalado."),
        Pend("67", "Sanitizar PDF", "Elimina JavaScript, acciones y adjuntos.", Seguridad, "PDF", "PDF"),
        Pend("68", "Analizar estructura PDF", "Muestra versión, objetos, fuentes, imágenes y advertencias.", Optimizar, "PDF", "Informe"),
        Pend("69", "Optimizar PDF para web", "Linealiza el PDF para carga progresiva.", Optimizar, "PDF", "PDF"),
        Pend("70", "Optimizar documentos escaneados", "Preprocesa escaneos y aplica OCR.", Ocr, "PDF escaneado", "PDF", BlockedDependency, NoOcr),
        Pend("71", "Detectar información sensible", "Detecta RUT, correos, teléfonos y otros datos.", Seguridad, "PDF", "Informe"),
        Pend("72", "Crear expedientes digitales", "Construye expedientes con índice, foliado y portada.", Automatizacion, "Varios", "PDF")
    ];

    public static IReadOnlyList<ToolDefinition> Tools => All;

    public static ToolDefinition? Find(string id) => All.FirstOrDefault(t => t.Id == id);

    private static ToolDefinition Ok(string id, string name, string desc, ToolCategory cat, string inputs, string outputs)
        => new(id, name, desc, cat, inputs, outputs, Implemented);

    private static ToolDefinition Pend(string id, string name, string desc, ToolCategory cat, string inputs, string outputs,
        ToolStatus status = Pending, string note = "")
        => new(id, name, desc, cat, inputs, outputs, status, note);
}






