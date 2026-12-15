using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

namespace PDFStation.Core.Pdf;

/// <summary>
/// PDFsharp 1.50 (MIT) usa la codificación WinAnsi (1252), que en .NET 10 requiere
/// registrar el proveedor de codificaciones. Se inicializa al cargar el ensamblado.
/// </summary>
internal static class PdfEngineInitializer
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "Necesario para registrar la codificación 1252 antes de que PDFsharp escriba documentos.")]
    internal static void Initialize()
    {
        Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    }
}
