# Estado de desarrollo — PDFStation

Última actualización: 2026-12-15. Versión: 0.3.0 (45 herramientas funcionales, conversiones a Word, Excel y PowerPoint, edición de texto por clic).

Este documento es el punto de partida para continuar el trabajo en sesiones futuras.

## Resumen honesto

PDFStation **no está terminado**. La especificación pide 72 herramientas, un editor completo, OCR, firmas, PDF/A y más. En esta entrega:

- Existe una solución compilable (.NET 10, WPF) con arquitectura en capas.
- Hay **45 herramientas con operaciones reales** (ver abajo). Las 31 herramientas de la especificación que no se pueden ejecutar aún fueron retiradas de la aplicación; su estado y motivo están en [TOOL_CATALOG.md](TOOL_CATALOG.md).
- Hay **82 pruebas automatizadas que pasan**, con PDF e imágenes generados en tiempo de prueba.
- La aplicación **arranca y permanece en ejecución** (prueba de humo de 10 s). La ventana principal se rediseñó según la imagen de referencia (ver [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md#diseño-de-la-ventana-principal)). **No se ha verificado visualmente** con capturas, ni los errores de enlace de datos de la interfaz, que solo aparecen en la salida de depuración: esa verificación queda pendiente.
- Pie de ventana: "Motor: PDFsharp 1.50 · Windows.Data.Pdf · Dev. Meinmundy".

## Decisión de biblioteca PDF (importante)

- Se evaluó **PDFsharp 6.5.1**: su paquete declara licencia **AGPL-3.0-only** y depende de `empira.License`, que rechaza el documento en tiempo de ejecución sin licencia comercial ("The loaded license is not valid"). No se eludió ese control.
- Se usa **PDFsharp 1.50.5147** (decisión confirmada por el propietario del proyecto), con licencia MIT indicada en su paquete (`PDFsharp_License.ashx`). Riesgos: versión antigua, paquete compilado para .NET Framework (advertencia NU1701), sin mantenimiento reciente. Ver [DEPENDENCIES.md](DEPENDENCIES.md).
- Renderizado: **Windows.Data.Pdf** (motor integrado de Windows 10/11, sin dependencias externas). Está pendiente evaluar PDFium para visor avanzado y consistencia entre equipos.

## Herramientas

| Estado | Herramientas |
|---|---|
| Implementadas (45) | 01 Unir PDF, 02 Dividir PDF, 03 Comprimir PDF (sin pérdida), 11 PDF a JPG, 12 JPG a PDF, 14 Marca de agua (texto o imagen), 15 Rotar PDF, 33 Extraer páginas, 34 Eliminar páginas, 35 Duplicar páginas, 36 Insertar páginas, 37 Páginas en blanco, 38 Invertir orden, 19 Ordenar PDF, 27 Recortar PDF, 22 Números de página, 42 Cambiar tamaño de páginas, 39 Eliminar páginas vacías, 41 Informe de páginas duplicadas (TXT), 50 Metadatos, 54 PDF a imágenes, 64 Limpiar metadatos, 48 Hipervínculo web, 43 Buscar y reemplazar texto, 18 Proteger PDF (contraseña), 25 Comparar PDF (texto), 31 PDF a Markdown, 40 Intercalar, 45 Pie de página, 46 Timbre, 47 Numeración Bates, 49 Marcadores, 51 Código QR, 52 Cambiar fondo, 55 PDF a TXT, 56 PDF a HTML, 58 Extraer imágenes, 61 Escala de grises, 62 Blanco y negro, 67 Sanitizar, 68 Analizar estructura, 71 Detectar información sensible |
| Bloqueadas por dependencia (9) | 04–09 Office (requiere Office o LibreOffice), 24 y 70 OCR (requiere Tesseract), 66 Validar PDF/A (requiere veraPDF) |
| Bloqueada por hardware (1) | 23 Escanear a PDF |
| Retiradas de la aplicación (30) | Pendientes, bloqueadas por dependencia o hardware, y las que requieren autorización. Motivo y dependencia en [TOOL_CATALOG.md](TOOL_CATALOG.md) y [DEPENDENCIES.md](DEPENDENCIES.md). |

Detalle completo: [TOOL_CATALOG.md](TOOL_CATALOG.md).

Nota: "Implementada" significa que la **lógica del motor** tiene pruebas. Para 33, 34 y 38 las pruebas invocan las operaciones del motor directamente; la ruta completa desde la interfaz no tiene prueba automatizada todavía.

## Fases del plan (sección 49 de la especificación)

| Fase | Estado |
|---|---|
| 0 — Investigación técnica | Parcial: PDFsharp (licencia AGPL detectada), Windows.Data.Pdf probado. PdfPig y QRCoder incorporados. Pendientes de evaluar: Tesseract, WebView2, veraPDF. |
| 1 — Aplicación base | Parcial: solución, temas blanco/negro/automático con cambio inmediato, navegación, catálogo de 72 herramientas, configuración local (tema, sidebar). Pendientes: ventana de configuración completa, barra de título personalizada, notificaciones. |
| 2 — Motor PDF | Parcial: unir, dividir, rotar, extraer, eliminar, invertir, renderizar. Pendiente: visor multipestaña, miniaturas, organizador visual, guardado de recuperación. |
| 3 — Conversión universal | Parcial: imágenes a PDF y PDF a imágenes. Pendiente: Office, HTML, compresión, procesamiento masivo. |
| 4 — Editor profesional | Pendiente. |
| 5 — Digitalización | Pendiente. |
| 6 — Seguridad | Pendiente (cifrado, censura permanente, sanitización, firmas, PDF/A). |
| 7 — Gestión documental | Pendiente. |
| 8 — Automatización | Pendiente. |
| 9 — Inteligencia artificial | Pendiente. |
| 10 — Optimización y distribución | Parcial: scripts de compilación, prueba y limpieza. Pendiente: instalador Inno Setup/WiX, publicación portable. |

## Documentos de la especificación

Creados: README, DEVELOPMENT_STATUS, ARCHITECTURE, DESIGN_SYSTEM, PDF_ENGINE, SUPPORTED_FORMATS, TOOL_CATALOG, DEPENDENCIES, LICENSES, SECURITY, TEST_RESULTS, ROADMAP, CHANGELOG.

**Pendientes** (no creados todavía): PDF_EDITOR, OCR_ENGINE, PDF_A_SUPPORT, SIGNATURE_SUPPORT, AI_INTEGRATION, PRINTSTATION_INTEGRATION, WORKFLOW_ENGINE, DATABASE_SCHEMA, USER_GUIDE.

## Pendiente de verificación

- Revisión visual de los dos temas en 1366×768, Full HD, 2K y 4K, y con escalado 125/150/200 %.
- Prueba manual de la interfaz: agregar archivos, arrastrar y soltar, ejecutar cada herramienta implementada.
- Ejecución de la prueba de humo en Windows 10 22H2 (el equipo de desarrollo es Windows 11).
- Instalador y versión portable.

## Herramientas no implementadas con motivo

- **65 Aplanar PDF:** PDFsharp 1.50 no dibuja la apariencia de anotaciones ni de campos de formulario. Eliminarlas perdería lo que se ve en pantalla (por ejemplo, datos ya rellenados). Requiere un motor de renderizado con anotaciones (PDFium) o aplanar por rasterización, que pierde el texto seleccionable. Decisión pendiente.

## Próximos pasos recomendados

1. Verificación manual de la interfaz y capturas de ambos temas.
2. Cubrir con pruebas la ruta completa de `ToolRunner` para las 9 herramientas.
3. Decidir el reemplazo de PDFsharp 1.50 (evaluar PdfPig + PDFium/QPDF) y documentarlo en DEPENDENCIES.md.
4. Marca de agua con imagen y posición configurable, y limpieza de metadatos (64). La compresión (03) es sin pérdida: no reduce imágenes; falta compresión de imágenes con su propia medición.
5. Instalar Tesseract para habilitar OCR (24, 70) y probar el motor.

## Cómo continuar

```powershell
cd C:\PDFStation
.\scripts\build.ps1
.\scripts\test.ps1
```

Registros de la aplicación: `%LOCALAPPDATA%\PDFStation\logs\`. Configuración: `%LOCALAPPDATA%\PDFStation\settings.json`.











