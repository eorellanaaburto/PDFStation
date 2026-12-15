namespace PDFStation.Core.Pdf;

/// <summary>Tamaños de página estándar en puntos PDF (1 pt = 1/72 in).</summary>
public static class PageSizes
{
    public static IReadOnlyDictionary<string, (double Width, double Height)> All { get; } =
        new Dictionary<string, (double, double)>
        {
            ["A3"] = (841.89, 1190.55),
            ["A4"] = (595.28, 841.89),
            ["A5"] = (419.53, 595.28),
            ["Carta"] = (612, 792),
            ["Oficio"] = (612, 936),
            ["Legal"] = (612, 1008)
        };

    public static (double Width, double Height) Get(string name) =>
        All.TryGetValue(name, out var size) ? size : throw new ArgumentException($"Tamaño de página desconocido: {name}", nameof(name));
}
