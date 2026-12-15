# Dependencias

Todas las dependencias fueron revisadas antes de incorporarse. Las versiones están fijadas en los `.csproj`.

| Paquete | Versión | Uso | Licencia declarada | Notas |
|---|---|---|---|---|
| PDFsharp | 1.50.5147 | Crear, unir, dividir, rotar y guardar PDF | MIT (`http://www.pdfsharp.net/PDFsharp_License.ashx`) | Paquete .NET Framework (NU1701). Versión antigua; sustituir si aparecen problemas. |
| PdfPig | 0.1.16 | Leer texto, imágenes y estructura de PDF; extracción a TXT, Markdown y HTML; análisis e informes | Apache-2.0 (licenses.nuget.org/Apache-2.0) | Solo lectura. Escritura y edición se hacen con PDFsharp. |
| Aspose.PDF.FOSS | 26.12.0 | Buscar y reemplazar texto existente (herramienta 43) | MIT (`licenses.nuget.org/MIT`) | Edición FOSS de Aspose.PDF. Requiere .NET 8 o superior; sin dependencias nativas. Cualquier función fuera de su alcance debe comprobarse antes de usarla. |
| Tabula | 1.0.1 | Detectar tablas con líneas visibles al exportar a Word | MIT | Port de tabula-java sobre PdfPig (https://github.com/BobLd/tabula-sharp). Se usan el modo con líneas (lattice) y el modo sin líneas (stream), este último con filtros para no convertir párrafos en tablas. |
| QRCoder | 1.9.0 | Generar códigos QR (herramienta 51) | MIT (licenses.nuget.org/MIT) | Sin dependencias nativas. |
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

## Investigación de dependencias para herramientas bloqueadas

Las herramientas que dependen de estas bibliotecas están retiradas de la versión actual hasta que se apruebe su integración.

Búsqueda realizada en NuGet el 15/12/2026. Ninguna de estas bibliotecas está integrada todavía; cada una requiere aprobación antes de usarse.

| Candidato | Versión estable | Licencia | Herramientas que desbloquearía | Estado |
|---|---|---|---|---|
| Microsoft.Web.WebView2 | 1.0.4402.50 | Licencia de Microsoft (LICENSE.txt, uso gratuito) | 16 HTML a PDF (imprime con el motor de Edge). Requiere el runtime WebView2, normalmente instalado en Windows 11. | Pendiente de aprobación |
| Tesseract (charlesw) + datos tessdata | 5.2.0 | Apache-2.0 (datos tessdata: Apache-2.0) | 24 OCR PDF, 70 Optimizar escaneados. Requiere descargar los idiomas (por ejemplo spa.traineddata). | Pendiente de aprobación |
| BouncyCastle.Cryptography | 2.7.0 | MIT | 63 Validar firmas digitales (lectura de PKCS#7). Las firmas y su validación son trabajo grande. | Candidato; sin implementar |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Documentos Word/Excel/PowerPoint de salida. No convierte PDF a Office por sí solo. | Candidato; sin implementar |
| iText / iText7 | 9.8.x | AGPL-3.0 | Firmas y PDF/A | **Rechazado**: misma restricción de licencia que PDFsharp 6.x (AGPL con control comercial). |
| veraPDF | No disponible en NuGet | GPL/MPL (revisar) | 66 Validar PDF/A | Requiere Java y revisión de licencia. Sin integrar. |
| Microsoft Office / LibreOffice | Externo | Propietario / MPL | 04-09 conversiones Office | Requiere instalar el programa en el equipo. Sin integrar. |

Herramientas que no dependen de una biblioteca, sino de hardware o autorización:
- 23 Escanear a PDF: requiere un escáner WIA/TWAIN conectado para probar.
- 13 Firmar, 17 Desbloquear, 29 Resumir con IA, 30 Traducir: requieren certificado, contraseña o un proveedor de IA que el usuario debe autorizar.