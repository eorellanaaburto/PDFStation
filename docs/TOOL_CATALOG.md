# Matriz de herramientas (72)

Generado a partir de `src/PDFStation.Core/Catalog/ToolRegistry.cs`. Solo las herramientas marcadas como "Implementada" ejecutan operaciones reales; el resto aparece en la interfaz como pendiente o bloqueada.

| ID | Herramienta | Categoría | Entrada | Salida | Estado | Nota |
|---|---|---|---|---|---|---|
| 01 | Unir PDF | Organizar | PDF | PDF | Implementada y probada |  |
| 02 | Dividir PDF | Organizar | PDF | Carpeta con PDF | Implementada y probada |  |
| 03 | Comprimir PDF | Optimizar | PDF | PDF | Implementada y probada |  |
| 04 | PDF a Word | Convertir | PDF | DOCX | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 05 | PDF a PowerPoint | Convertir | PDF | PPTX | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 06 | PDF a Excel | Convertir | PDF | XLSX | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 07 | Word a PDF | Crear | DOC, DOCX | PDF | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 08 | PowerPoint a PDF | Crear | PPT, PPTX | PDF | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 09 | Excel a PDF | Crear | XLS, XLSX | PDF | Bloqueada por dependencia | Requiere Microsoft Office o LibreOffice; motor no implementado. |
| 10 | Editar PDF | Editar | PDF | PDF | Pendiente |  |
| 11 | PDF a JPG | Convertir | PDF | Carpeta con imágenes | Implementada y probada |  |
| 12 | JPG a PDF | Crear | JPG, PNG, BMP, GIF, TIFF | PDF | Implementada y probada |  |
| 13 | Firmar PDF | Firmas | PDF, certificado | PDF firmado | Requiere licencia o autorización | Requiere implementación de firma digital y certificado del usuario. |
| 14 | Marca de agua | Editar | PDF | PDF | Implementada y probada |  |
| 15 | Rotar PDF | Organizar | PDF | PDF | Implementada y probada |  |
| 16 | HTML a PDF | Crear | HTML, HTM | PDF | Pendiente |  |
| 17 | Desbloquear PDF | Seguridad | PDF cifrado | PDF | Requiere licencia o autorización | Requiere implementación y credenciales proporcionadas por el usuario. |
| 18 | Proteger PDF | Seguridad | PDF | PDF cifrado | Pendiente |  |
| 19 | Ordenar PDF | Organizar | PDF | PDF | Implementada y probada |  |
| 20 | PDF a PDF/A | Optimizar | PDF | PDF/A | Pendiente |  |
| 21 | Reparar PDF | Optimizar | PDF dañado | PDF | Pendiente |  |
| 22 | Números de página | Editar | PDF | PDF | Implementada y probada |  |
| 23 | Escanear a PDF | Crear | Escáner | PDF | Bloqueada por hardware | Requiere escáner WIA/TWAIN conectado para probar. |
| 24 | OCR PDF | Ocr | PDF escaneado | PDF con texto | Bloqueada por dependencia | Requiere Tesseract (no instalado); motor no integrado. |
| 25 | Comparar PDF | Editar | PDF, PDF | Informe | Pendiente |  |
| 26 | Censurar PDF | Seguridad | PDF | PDF censurado | Pendiente |  |
| 27 | Recortar PDF | Editar | PDF | PDF | Implementada y probada |  |
| 28 | Formularios PDF | Editar | PDF | PDF | Pendiente |  |
| 29 | Resumir con IA | InteligenciaArtificial | PDF | Texto | Requiere licencia o autorización | Requiere proveedor IA local (Ollama/LM Studio) o autorización para API externa. |
| 30 | Traducir PDF | InteligenciaArtificial | PDF | PDF/TXT | Requiere licencia o autorización | Requiere proveedor IA configurado. |
| 31 | PDF a Markdown | Convertir | PDF | MD | Pendiente |  |
| 32 | Crear flujos de trabajo | Automatizacion | Varios | Flujo .json | Pendiente |  |
| 33 | Extraer páginas | Organizar | PDF | PDF | Implementada y probada |  |
| 34 | Eliminar páginas | Organizar | PDF | PDF | Implementada y probada |  |
| 35 | Duplicar páginas | Organizar | PDF | PDF | Implementada y probada |  |
| 36 | Insertar páginas | Organizar | PDF, PDF | PDF | Implementada y probada |  |
| 37 | Insertar páginas en blanco | Organizar | PDF | PDF | Implementada y probada |  |
| 38 | Invertir orden de páginas | Organizar | PDF | PDF | Implementada y probada |  |
| 39 | Eliminar páginas vacías | Organizar | PDF | PDF | Implementada y probada |  |
| 40 | Intercalar documentos PDF | Organizar | PDF | PDF | Pendiente |  |
| 41 | Detectar páginas duplicadas | Organizar | PDF | Informe TXT | Implementada y probada |  |
| 42 | Cambiar tamaño de páginas | Editar | PDF | PDF | Implementada y probada |  |
| 43 | Buscar y reemplazar texto | Editar | PDF | PDF | Pendiente |  |
| 44 | Editor de imágenes PDF | Editar | PDF | PDF | Pendiente |  |
| 45 | Encabezados y pies de página | Editar | PDF | PDF | Pendiente |  |
| 46 | Timbres personalizados | Editar | PDF | PDF | Pendiente |  |
| 47 | Numeración Bates | Editar | PDF | PDF | Pendiente |  |
| 48 | Agregar hipervínculos | Editar | PDF | PDF | Pendiente |  |
| 49 | Marcadores e índices | Editar | PDF | PDF | Pendiente |  |
| 50 | Editor de metadatos | Editar | PDF | PDF | Implementada y probada |  |
| 51 | Insertar códigos QR | Editar | PDF | PDF | Pendiente |  |
| 52 | Cambiar fondo | Editar | PDF | PDF | Pendiente |  |
| 53 | Conversor universal a PDF | Crear | Varios | PDF | Pendiente |  |
| 54 | PDF a imágenes | Convertir | PDF | Carpeta con imágenes | Implementada y probada |  |
| 55 | PDF a TXT | Convertir | PDF | TXT | Pendiente |  |
| 56 | PDF a HTML | Convertir | PDF | HTML | Pendiente |  |
| 57 | PDF a CSV | Convertir | PDF | CSV | Pendiente |  |
| 58 | Extraer imágenes | Convertir | PDF | Imágenes | Pendiente |  |
| 59 | Extraer archivos adjuntos | Convertir | PDF | Archivos | Pendiente |  |
| 60 | Conversión masiva | Automatizacion | Varios | Varios | Pendiente |  |
| 61 | PDF a escala de grises | Optimizar | PDF | PDF | Pendiente |  |
| 62 | PDF a blanco y negro | Optimizar | PDF | PDF | Pendiente |  |
| 63 | Validar firmas digitales | Firmas | PDF firmado | Informe | Requiere licencia o autorización | Requiere motor de validación de firmas. |
| 64 | Limpiar metadatos | Seguridad | PDF | PDF | Implementada y probada |  |
| 65 | Aplanar PDF | Editar | PDF | PDF | Pendiente |  |
| 66 | Validar PDF/A | Optimizar | PDF | Informe | Bloqueada por dependencia | Requiere veraPDF instalado. |
| 67 | Sanitizar PDF | Seguridad | PDF | PDF | Pendiente |  |
| 68 | Analizar estructura PDF | Optimizar | PDF | Informe | Pendiente |  |
| 69 | Optimizar PDF para web | Optimizar | PDF | PDF | Pendiente |  |
| 70 | Optimizar documentos escaneados | Ocr | PDF escaneado | PDF | Bloqueada por dependencia | Requiere Tesseract (no instalado); motor no integrado. |
| 71 | Detectar información sensible | Seguridad | PDF | Informe | Pendiente |  |
| 72 | Crear expedientes digitales | Automatizacion | Varios | PDF | Pendiente |  |
