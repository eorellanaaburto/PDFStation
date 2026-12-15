# Arquitectura

## Capas

```
PDFStation.App (WPF, MVVM)
  Views/        MainWindow, ToolCenterView, WorkspaceView (sin lógica de negocio)
  ViewModels/   MainViewModel, WorkspaceViewModel, ToolCardViewModel
  Services/     ThemeService (temas), AppSettings (preferencias locales)
          │
          ▼
PDFStation.Core (sin dependencias de WPF)
  Catalog/      ToolDefinition, ToolRegistry (72 herramientas con identificadores estables)
  Pdf/          ToolRunner (despacho por ID), PdfOperations, PdfRenderer,
                PageRangeParser, OutputGuard (guardado seguro)
```

## Decisiones

1. **Interfaz y procesamiento separados.** La interfaz solo llama a `ToolRunner.RunAsync(toolId, request, progress, ct)`. Las operaciones no conocen la interfaz.
2. **Catálogo como fuente de verdad.** Una herramienta solo es ejecutable si su `ToolStatus` es `Implemented`. La interfaz no muestra botones que simulen resultados.
3. **Originales protegidos.** `ToolRunner` rechaza una salida que coincida con una entrada. `OutputGuard.UniquePath` añade un sufijo numérico en vez de sobrescribir. Los resultados se escriben en un archivo temporal oculto y luego se renombran.
4. **Temas por diccionario de recursos.** `ThemeService` reemplaza el diccionario de colores (`LightTheme.xaml` / `DarkTheme.xaml`). Los controles usan `DynamicResource`, así que el cambio es inmediato. El modo "Seguir Windows" lee `AppsUseLightTheme` y se actualiza ante cambios de preferencias.
5. **Sin límites artificiales.** No hay límite de archivos ni de páginas. Los límites técnicos (resolución 36–1200 ppp, tamaño de página) están en el código donde se necesitan.
6. **Registro.** Serilog escribe en `%LOCALAPPDATA%\PDFStation\logs\` con rotación diaria.

## Pendiente de la arquitectura objetivo

La especificación propone proyectos separados (PdfEngine, Viewer, Editor, OCR, Security, AI, etc.). Se crearán cuando cada módulo tenga contenido real, para no multiplicar proyectos vacíos. Las interfaces previstas (`IPdfEngine`, `IDocumentConverter`, `IOcrService`, etc.) todavía no existen; `ToolRunner` cumple hoy ese papel.
