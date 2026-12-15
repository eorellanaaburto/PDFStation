using System.Globalization;

namespace PDFStation.Core.Pdf;

/// <summary>Interpreta rangos de páginas escritos por el usuario, p. ej. "1-3,5,8-".</summary>
public static class PageRangeParser
{
    /// <summary>Devuelve índices base 0 en el orden indicado. Lanza <see cref="FormatException"/> si el texto no es válido.</summary>
    public static IReadOnlyList<int> Parse(string text, int pageCount)
    {
        if (pageCount <= 0) throw new ArgumentOutOfRangeException(nameof(pageCount));
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Indique al menos una página o rango.");

        var result = new List<int>();
        foreach (var raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = raw.Split('-');
            if (parts.Length == 1)
            {
                result.Add(ParsePage(parts[0], pageCount) - 1);
            }
            else if (parts.Length == 2)
            {
                int start = string.IsNullOrWhiteSpace(parts[0]) ? 1 : ParsePage(parts[0], pageCount);
                int end = string.IsNullOrWhiteSpace(parts[1]) ? pageCount : ParsePage(parts[1], pageCount);
                if (start > end)
                    throw new FormatException($"El rango '{raw}' tiene el inicio mayor que el fin.");
                for (int p = start; p <= end; p++) result.Add(p - 1);
            }
            else
            {
                throw new FormatException($"Rango no válido: '{raw}'.");
            }
        }
        return result;
    }

    /// <summary>Grupos separados por ';' (cada grupo produce un archivo al dividir). Vacío = una página por grupo.</summary>
    public static IReadOnlyList<IReadOnlyList<int>> ParseGroups(string text, int pageCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Enumerable.Range(0, pageCount).Select(i => (IReadOnlyList<int>)new[] { i }).ToList();

        return text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Select(g => Parse(g, pageCount))
                   .ToList();
    }

    /// <summary>Lista de posiciones separadas por coma. Permite 0 (inicio del documento) hasta pageCount.</summary>
    public static IReadOnlyList<int> ParsePositions(string text, int pageCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Indique al menos una posición.");
        var result = new List<int>();
        foreach (var raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 0 || n > pageCount)
                throw new FormatException($"Posición no válida: '{raw}' (use valores de 0 a {pageCount}).");
            result.Add(n);
        }
        return result;
    }

    private static int ParsePage(string s, int pageCount)
    {
        var t = s.Trim();
        if (!int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1 || n > pageCount)
            throw new FormatException($"Página fuera de rango: '{t}' (el documento tiene {pageCount} páginas).");
        return n;
    }
}

