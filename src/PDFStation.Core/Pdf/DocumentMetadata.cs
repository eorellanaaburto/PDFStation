namespace PDFStation.Core.Pdf;

/// <summary>Metadatos básicos del documento (diccionario de información PDF).</summary>
public sealed record DocumentMetadata(string Title, string Author, string Subject, string Keywords);
