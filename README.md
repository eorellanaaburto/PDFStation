# PDFStation

<p align="center">
  <img src="docs/images/icono-256.png" alt="Icono de PDFStation" width="128">
</p>

**Crea, edita, convierte y organiza tus documentos.**

![Centro de herramientas de PDFStation](docs/images/captura-inicio.png)

PDFStation es una aplicación de escritorio para Windows (WPF, .NET 10) de la familia Station Suite, junto a PrintStation. Funciona de forma local, sin cuentas ni servidores.

> Estado: versión 0.3.0. Esta versión incluye 45 herramientas funcionales. Las herramientas de la especificación que aún no se pueden ejecutar se retiraron de la aplicación; su hoja de ruta está en docs/TOOL_CATALOG.md. Ver [docs/DEVELOPMENT_STATUS.md](docs/DEVELOPMENT_STATUS.md).

## Requisitos

- Windows 10 22H2 o Windows 11, x64.
- .NET 10 SDK para compilar (`winget install Microsoft.DotNet.SDK.10`).

## Compilar y probar

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
```

Ejecutar la aplicación:

```powershell
dotnet run --project src\PDFStation.App
```

## Herramientas implementadas

Unir PDF (01), Dividir PDF (02), Comprimir PDF sin pérdida (03), PDF a JPG/PNG (11 y 54), JPG/PNG a PDF (12), Rotar PDF (15), Extraer páginas (33), Eliminar páginas (34), Duplicar páginas (35), Insertar páginas (36), Páginas en blanco (37), Marca de agua de texto o imagen (14), Limpiar metadatos (64), Editor de metadatos (50), Números de página (22), Cambiar tamaño de páginas (42), Eliminar páginas vacías (39), Informe de páginas duplicadas en TXT (41), Invertir orden (38).

## Estructura

```
src/PDFStation.Core     Catálogo de herramientas, motor PDF, ejecución de herramientas
src/PDFStation.App      Interfaz WPF (MVVM con CommunityToolkit.Mvvm), temas, configuración
tests/PDFStation.Tests  Pruebas xUnit con PDF e imágenes generados en tiempo de prueba
docs/                   Documentación técnica y de estado
scripts/                Compilación, pruebas y limpieza
```

## Documentación

- [Estado de desarrollo](docs/DEVELOPMENT_STATUS.md)
- [Arquitectura](docs/ARCHITECTURE.md)
- [Catálogo de herramientas](docs/TOOL_CATALOG.md)
- [Dependencias](docs/DEPENDENCIES.md) y [licencias](docs/LICENSES.md)
- [Resultados de pruebas](docs/TEST_RESULTS.md)
- [Seguridad](docs/SECURITY.md)
- [Diseño visual](docs/DESIGN_SYSTEM.md)
- [Motor PDF](docs/PDF_ENGINE.md)
- [Formatos](docs/SUPPORTED_FORMATS.md)
- [Hoja de ruta](docs/ROADMAP.md) y [cambios](CHANGELOG.md)









