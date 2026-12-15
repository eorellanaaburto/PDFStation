# Seguridad (estado actual)

Implementado hoy:

- Procesamiento 100 % local. La aplicación no envía documentos ni telemetría a Internet.
- Validación de extensiones de entrada según la herramienta (`ToolDefinition.AcceptedExtensions`).
- Comprobación de existencia de cada archivo antes de ejecutar.
- Los originales nunca se sobrescriben. Una salida igual a una entrada se rechaza.
- Las salidas existentes no se reemplazan: se añade " (2)", " (3)"…
- Escritura en archivo temporal oculto y renombrado al final.
- Los errores de apertura (documento dañado o protegido) se informan sin detener la aplicación.
- Las rutas se validan con `Path.GetFullPath` antes de comparar.

No implementado (pendiente, según la especificación):

- Cifrado, contraseñas y censura permanente.
- Sanitización de JavaScript, acciones y adjuntos.
- Limitación de descompresión y dimensiones de imagen (los PDF se procesan con PDFsharp sin límites adicionales).
- Aislamiento de conversores externos y de HTML (WebView2).
- Almacenamiento seguro de claves (Credential Manager / DPAPI) para proveedores de IA.
- Auditoría de firmas digitales.

No debe usarse PDFStation todavía para censurar información sensible: la censura no existe en esta versión.
