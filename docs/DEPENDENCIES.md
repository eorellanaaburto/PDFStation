# Dependencias

Todas las dependencias fueron revisadas antes de incorporarse. Las versiones están fijadas en los `.csproj`.

| Paquete | Versión | Uso | Licencia declarada | Notas |
|---|---|---|---|---|
| PDFsharp | 1.50.5147 | Crear, unir, dividir, rotar y guardar PDF | MIT (`http://www.pdfsharp.net/PDFsharp_License.ashx`) | Paquete .NET Framework (NU1701). Versión antigua; sustituir si aparecen problemas. |
| Serilog | 4.4.2 | Registro de eventos | Apache-2.0 | |
| Serilog.Sinks.File | 8.0.0 | Registro en archivo diario | Apache-2.0 | |
| CommunityToolkit.Mvvm | 8.4.2 | MVVM (ObservableObject, RelayCommand) | MIT | |
| System.Drawing.Common | 10.0.0 | Composición de imágenes al exportar a JPG/PNG | MIT | Solo Windows. |

Componentes del sistema usados sin paquete:

| Componente | Uso | Requisito |
|---|---|---|
| Windows.Data.Pdf (WinRT) | Renderizado de páginas a imagen | Windows 10 1809 o superior (TFM `net10.0-windows10.0.19041.0`). |
| WPF | Interfaz | Incluido en .NET Desktop Runtime. |

## Decisión: PDFsharp 6.5.1 descartado

- El paquete `PDFsharp 6.5.1` declara `AGPL-3.0-only` y depende de `empira.License 7.0.0`.
- En ejecución lanza `PdfSharpLicenseException: The loaded license is not valid` al crear cualquier documento.
- Usarlo en un producto distribuido exigiría publicar el código bajo AGPL o adquirir una licencia comercial. Ninguna de las dos opciones está autorizada.
- Tampoco se eludió el control de licencia. Se optó por la versión MIT.

## Bibliotecas candidatas pendientes de evaluación

| Biblioteca | Licencia (a verificar) | Motivo |
|---|---|---|
| PDFium (PDFiumCore o binarios) | BSD-3 | Renderizado de referencia, visor. |
| PdfPig | Apache-2.0 | Extracción de texto y contenido. |
| QPDF | Apache-2.0 | Reparación y reescritura estructural. |
| Tesseract | Apache-2.0 | OCR (requiere instalación de idiomas). |
| veraPDF | MPL/GPL dual (verificar) | Validación PDF/A. Requiere revisión de licencia antes de integrar. |
| Bouncy Castle (C#) | MIT | Firmas digitales. |

Cada una deberá probarse antes de incorporarse y quedar documentada aquí.
