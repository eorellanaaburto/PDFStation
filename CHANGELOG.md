# Changelog

## Sin publicar

- Instalador `PDFStation-0.1.0-setup.exe` (Inno Setup 6, en español). Instala por usuario en `%LOCALAPPDATA%\Programs\PDFStation`, sin permisos de administrador, con accesos directos y desinstalador. Probado con instalación silenciosa, arranque y desinstalación. Requiere el runtime de escritorio de .NET 10 (x64).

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










