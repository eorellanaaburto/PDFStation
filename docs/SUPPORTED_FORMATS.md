# Formatos soportados

Solo se declaran formatos que una operación implementada procesa.

## Entrada

| Herramienta | Formatos |
|---|---|
| 01, 02, 11, 15, 33, 34, 38, 54 | PDF |
| 12 JPG a PDF | JPG, JPEG, JFIF, PNG, BMP, GIF, TIF, TIFF |

Comprobación: la extensión se valida contra la lista de cada herramienta. Un archivo con extensión PDF que no sea un PDF válido produce un error de apertura, no un resultado vacío.

## Salida

| Herramienta | Formato |
|---|---|
| 01, 02, 12, 15, 33, 34, 38 | PDF (PDFsharp 1.50, versión de PDF según la biblioteca) |
| 11, 54 | PNG o JPG (JPG con calidad 92) |

## Pendiente

Office (DOC, DOCX, XLS, XLSX, PPT, PPTX), LibreOffice (ODT, ODS, ODP), HTML, TXT, RTF, MD, CSV, JSON, XML, EPUB, SVG, EPS, HEIC, HEIF, AVIF, WEBP, RAW, PSD, DXF/DWG, XPS/OXPS. Ninguno está declarado como compatible.
