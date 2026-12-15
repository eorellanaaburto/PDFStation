# Resultados de pruebas

Fecha: 2026-12-15. Entorno: Windows 11 Pro 10.0.26300, .NET SDK 10.0.x.

## Pruebas automatizadas (xUnit)

Comando: `dotnet test tests\PDFStation.Tests\PDFStation.Tests.csproj`

Resultado: **72 de 72 superadas**.

| Clase | Casos | Qué comprueba |
|---|---|---|
| PageRangeParserTests | 10 | Rangos mixtos, rangos abiertos, entradas inválidas, grupos separados por `;`. |
| PdfOperationsTests | 33 | Unir (orden y páginas), dividir por grupos, extraer, eliminar (y rechazo de eliminar todo), invertir, rotar (valor real en el archivo), rechazo de ángulos no múltiplos de 90, no sobrescribir archivos existentes, imágenes a PDF, renderizado a PNG con resolución 150 ppp (dimensiones de página Carta verificadas), rechazo de herramientas no disponibles, requisito de dos entradas para unir, protección contra sobrescribir la entrada, duplicado de páginas, insertar páginas (medio, inicio y final), páginas en blanco, lectura y escritura de metadatos (ida y vuelta), marca de agua (mismo número de páginas), numeración de páginas (total conservado; rechazo de formato vacío), cambio de tamaño a A4 (dimensiones leídas del archivo resultante; rechazo de tamaño desconocido), eliminar páginas vacías (solo quita páginas sin contenido; no crea archivo si no hay vacías; rechaza documento completamente vacío), análisis de páginas idénticas por huella SHA-256, limpieza de metadatos (los campos quedan vacíos tras releer), marca de agua con imagen (mismo número de páginas), compresión (solo guarda si el resultado es menor; verificado con un documento sin compresión de muestra: 14329 → menor tras reconstruir el documento). |

Los originales de prueba se generan en `%TEMP%\pdfstation-tests\` y se eliminan al terminar.

Hallazgo durante las pruebas: `PdfPage.Size` de Windows.Data.Pdf se expresa en DIP (1/96 de pulgada), no en puntos. Corregido en `PdfRenderer`.

## Prueba de humo de la interfaz

- `PDFStation.exe` (Debug) inicia, registra "PDFStation 0.1.0 iniciado" y sigue en ejecución a los 8 segundos sin excepciones registradas.

## Pendiente de verificación

- Revisión visual de los temas blanco y negro y de la ventana rediseñada (no se han tomado capturas).
- Tras el rediseño de la ventana: compilación correcta, 42 de 42 pruebas superadas y arranque de 10 s sin excepciones registradas. Las pruebas no cubren la interfaz.
- Recorrido manual de la interfaz: agregar y ordenar archivos, arrastrar y soltar, ejecutar cada herramienta y revisar la salida.
- Pruebas de resolución (1366×768, Full HD, 2K, 4K) y escalado (125/150/200 %).
- Pruebas con PDF dañados, cifrados, firmados, con formularios o de 500 páginas (no incluidos en el conjunto actual).
- Pruebas de imprimir, escáner, Office, OCR, IA e integración con PrintStation (dependen de componentes no instalados o no implementados).









