using PdfSharp.Pdf;

namespace PDFStation.Core.Pdf;

/// <summary>Protege los originales y guarda resultados de forma segura.</summary>
public static class OutputGuard
{
    /// <summary>Devuelve una ruta libre (añade " (2)", " (3)"... si el archivo ya existe). Nunca sobrescribe.</summary>
    public static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (int i = 2; i < 10_000; i++)
        {
            var candidate = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(candidate)) return candidate;
        }
        throw new IOException("No se encontró un nombre libre para el archivo de salida.");
    }

    public static void EnsureNotAnInput(string output, IEnumerable<string> inputs)
    {
        var full = Path.GetFullPath(output);
        if (inputs.Any(i => string.Equals(Path.GetFullPath(i), full, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("La salida no puede coincidir con un archivo de entrada.");
    }

    public static void SaveDocument(PdfDocument doc, string output)
    {
        var full = Path.GetFullPath(output);
        var dir = Path.GetDirectoryName(full)!;
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            doc.Save(tmp);
            File.Move(tmp, UniquePath(full));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    /// <summary>Escribe bytes en un archivo temporal y lo renombra al destino (nunca sobrescribe).</summary>
    public static void WriteBytesAtomic(byte[] data, string output)
    {
        var full = Path.GetFullPath(output);
        var dir = Path.GetDirectoryName(full)!;
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(tmp, data);
            File.Move(tmp, UniquePath(full));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
