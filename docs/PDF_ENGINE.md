# Motor PDF

| Función | Motor | Estado |
|---|---|---|
| Abrir y contar páginas | PDFsharp 1.50 (modo Import) | Implementado |
| Unir, dividir, extraer, eliminar, invertir | PDFsharp 1.50 | Implementado |
| Rotar páginas | PDFsharp 1.50 (modo Modify, `PdfPage.Rotate`) | Implementado (todas las páginas) |
| Imágenes a PDF | PDFsharp 1.50 + `XGraphics` | Implementado (JPG, PNG, BMP, GIF, TIFF; solo el primer fotograma de TIFF/GIF multipágina) |
| Renderizar páginas a PNG/JPG | Windows.Data.Pdf + System.Drawing | Implementado. Fondo blanco al exportar. |
| Visor, miniaturas, edición de contenido | — | Pendiente |

## Notas técnicas

- `PdfReader.Open(..., Import)` para lectura; `Modify` solo para rotar.
- Al copiar páginas entre documentos se mantienen los documentos de origen abiertos hasta guardar.
- Windows.Data.Pdf no soporta documentos con contraseña: se informa el error sin intentar adivinarla.
- La codificación WinAnsi de PDFsharp 1.50 se registra al cargar el ensamblado (`PdfEngineInitializer`).
- Resolución de renderizado: `píxeles = DIP × ppp / 96`. Rango permitido 36–1200 ppp.

## Limitaciones conocidas

- PDFsharp 1.50 no modifica contenido existente: no permite editar texto ni imágenes.
- No preserva firmas digitales al modificar el documento. La interfaz todavía no advierte de ello.
- Tamaño de salida no optimizado: no hay compresión (herramienta 03 pendiente).
