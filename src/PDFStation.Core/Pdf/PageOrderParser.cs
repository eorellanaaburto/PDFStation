namespace PDFStation.Core.Pdf;

/// <summary>
/// Interpreta un nuevo orden de páginas (1-based), por ejemplo "3,1,2" o "1-2,4,3".
/// Debe incluir cada página exactamente una vez.
/// </summary>
public static class PageOrderParser
{
    /// <summary>Devuelve el índice original (0-based) de cada página en el nuevo orden.</summary>
    public static int[] Parse(string text, int pageCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Indique el nuevo orden de las páginas (ej.: 3,1,2).");

        var order = new List<int>();
        foreach (var raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var dash = raw.IndexOf('-');
            if (dash < 0)
            {
                order.Add(ParsePage(raw, pageCount));
            }
            else
            {
                var from = ParsePage(raw[..dash], pageCount);
                var to = ParsePage(raw[(dash + 1)..], pageCount);
                if (to < from) throw new ArgumentException($"Rango invertido: '{raw}'.");
                for (int p = from; p <= to; p++) order.Add(p);
            }
        }

        if (order.Count != pageCount || order.Distinct().Count() != pageCount)
            throw new ArgumentException($"El nuevo orden debe incluir cada una de las {pageCount} páginas exactamente una vez.");

        return order.Select(p => p - 1).ToArray();
    }

    private static int ParsePage(string text, int pageCount)
    {
        var s = text.Trim();
        if (!int.TryParse(s, out var n) || n < 1 || n > pageCount)
            throw new ArgumentException($"Página no válida: '{s}' (el documento tiene {pageCount}).");
        return n;
    }
}
