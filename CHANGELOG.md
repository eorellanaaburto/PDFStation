# Changelog

## 0.3.0 — 2026-12-15

- Buscar y reemplazar texto (43) con Aspose.PDF FOSS (MIT). Probado sobre un PDF real: el texto cambia, pero el espaciado alrededor del texto nuevo puede variar.
- Edición por clic en la vista previa de «Buscar y reemplazar texto»: se hace clic sobre una palabra, se escribe el texto nuevo y se guarda una copia en la carpeta de salida. El original no se modifica.
- Botones «PDF a TXT» y «PDF a Word» para el PDF seleccionado. El Word conserva párrafos, tamaños, negritas, cursivas e imágenes de forma aproximada, sin dependencias externas. No se ha abierto en Microsoft Word ni probado con PDF reales de diseño complejo.
- Exportar a Word detecta tablas con líneas visibles (librería Tabula, MIT) y las escribe como tablas de Word. Las tablas sin líneas también se detectan, con filtros conservadores (mínimo 3 filas, celdas cortas, filas alineadas).
- Las conversiones aparecen ahora como herramientas en Convertir desde PDF: «PDF a Word» (04), «PDF a PowerPoint» (05) y «PDF a Excel» (06).
- Botones «PDF a Excel» (una hoja por página, párrafos en la columna A y tablas en sus celdas) y «PDF a PowerPoint» (una diapositiva por página con el texto y las imágenes). Ambos se generan sin dependencias nuevas y no se han abierto en Excel ni en PowerPoint.
- Vista previa más ancha (360 px) para facilitar el clic sobre las palabras.
- Sección del menú renombrada de «Editor PDF» a «Sellos y ajustes», porque no edita el texto existente.

## 0.2.0 — 2026-12-15

- Hipervínculo web (48) en la parte inferior de cada página, con PdfPage.AddWebLink (solo http/https).
- Retiradas de la aplicación las 31 herramientas que no se pueden ejecutar todavía (pendientes, bloqueadas por dependencia o hardware, o que requieren autorización). Su estado y motivo se conservan en docs/TOOL_CATALOG.md. La aplicación muestra 41 herramientas.
- Menú lateral limitado a categorías con herramientas; se quitaron Recientes, Digitalización, OCR, Firmas, Formularios, Procesamiento masivo, Flujos de trabajo, Expedientes, Asistente IA, Historial, Configuración y Convertir a PDF (duplicada de Crear PDF).
- Pruebas: 72 en total.


- Herramientas nuevas (18 en total, de 22 a 40 implementadas): Proteger PDF con contraseña (18), Intercalar (40), Marcadores por página (49), Extraer imágenes con PdfPig (58), Escala de grises (61) y Blanco y negro (62), Cambiar fondo (52), Sanitizar (67), Pie de página (45), Timbre (46), Numeración Bates (47), Código QR con QRCoder (51), PDF a TXT (55), PDF a Markdown (31), PDF a HTML (56), Comparar PDF por texto (25), Analizar estructura (68) y Detectar información sensible con validación de RUT y Luhn (71).
- Dependencias añadidas: PdfPig 0.1.16 (Apache-2.0) y QRCoder 1.9.0 (MIT). Investigación de las bloqueadas en docs/DEPENDENCIES.md.
- Vista previa de páginas y carpeta de salida predeterminada.

- Carpeta de salida predeterminada en la pantalla principal («Cambiar carpeta»). Se guarda en los ajustes; por defecto Documentos\PDFStation.
- Vista previa del archivo seleccionado en la estación de trabajo, con páginas Anterior/Siguiente. Los PDF se renderizan en memoria con Windows.Data.Pdf; las imágenes se muestran directamente.
- Pruebas automatizadas: 70 en total, incluidas las nuevas herramientas y la vista previa.

- Instalador `PDFStation-0.2.0-setup.exe` (Inno Setup 6, en español). Instala por usuario en `%LOCALAPPDATA%\Programs\PDFStation`, sin permisos de administrador, con accesos directos y desinstalador. Probado con instalación silenciosa, arranque y desinstalación. Requiere el runtime de escritorio de .NET 10 (x64).

- Iconos en el menú lateral, en lugar de las siglas de dos letras.
- Iconos de Segoe MDL2 Assets en cada herramienta: tarjetas, barra de herramientas y título de la estación de trabajo. Son iconos genéricos; algunos representan la idea general de la función.
- Se quitaron los chips de categoría del centro de herramientas: la barra lateral es la única navegación por categoría.
- Barras de desplazamiento con el estilo de la aplicación (finas, sin flechas, colores del tema).
- Herramienta 27 Recortar PDF: define la CropBox quitando un margen uniforme (5 a 25 mm). No elimina contenido.
- Corregido: el centro de herramientas aparecía vacío porque faltaba `ToolCenterView.xaml.cs`.
- Herramienta 19 Ordenar PDF: nuevo orden completo de las páginas (ej.: 3,1,2), validado para que cada página aparezca una vez.
- Ventana principal rediseñada según la imagen de referencia: barra superior con selector Blanco / Negro / Sistema, barra de herramientas rápidas, centro de herramientas con favoritos y chips de categoría, columna derecha con arrastrar y soltar y archivos recientes, y panel de operaciones de la sesión.
- Favoritos (★) y archivos recientes guardados en la configuración local.
- Pie de ventana con "Dev. Meinmundy". Corregido el texto del motor, que indicaba PDFsharp 6.5 en lugar de 1.50.

## 0.1.0 — 2026-12-15

- Solución inicial: `PDFStation.Core`, `PDFStation.App`, `PDFStation.Tests`.
- Catálogo central de 72 herramientas con estado de disponibilidad.
- Herramientas implementadas: 01, 02, 03, 11, 12, 14, 15, 33, 34, 35, 22, 36, 37, 38, 39, 41, 42, 50, 54, 64.
- Temas blanco y negro, y modo "Seguir Windows", aplicados sin reiniciar.
- Barra superior con selector de tema, panel lateral contraíble (Ctrl+B) y barra de estado.
- Estación de trabajo de herramientas con lista de entradas, arrastrar y soltar, parámetros y registro.
- 42 pruebas xUnit.
- Scripts `build.ps1`, `test.ps1` y `clean.ps1`.
- Icono provisional (PNG e ICO).










