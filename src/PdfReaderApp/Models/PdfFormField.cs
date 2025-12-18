namespace PdfReaderApp.Models;

public sealed class PdfFormField
{
    public required string Name { get; init; }
    public required FormFieldType FieldType { get; init; }
    public required int PageIndex { get; init; }
    public required PdfBounds Bounds { get; init; }
    public string? TextValue { get; set; }
    public bool BoolValue { get; set; }
    public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();
}
