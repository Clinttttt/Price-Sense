namespace PriceSense.Api.Domain;

/// <summary>
/// One rejected row from an import, kept so the uploader can fix the source file instead of
/// guessing why a count did not match.
/// </summary>
public sealed class ImportRowError
{
    private ImportRowError()
    {
        ColumnName = string.Empty;
        RawValue = string.Empty;
        Message = string.Empty;
    }

    public long Id { get; private set; }

    public Guid DatasetImportId { get; private set; }

    /// <summary>1-based row number in the source file, excluding the header.</summary>
    public int RowNumber { get; private set; }

    public string ColumnName { get; private set; }

    public string RawValue { get; private set; }

    public string Message { get; private set; }

    public static ImportRowError Create(int rowNumber, string columnName, string? rawValue, string message) =>
        new()
        {
            RowNumber = rowNumber,
            ColumnName = columnName,
            // Truncated: an error log should not become a copy of the source file.
            RawValue = Truncate(rawValue ?? string.Empty, 200),
            Message = message
        };

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
