namespace PriceSense.Api.Domain;

public enum ImportStatus
{
    Pending = 0,

    /// <summary>Every row was accepted.</summary>
    Completed = 1,

    /// <summary>Some rows were accepted and some rejected. The accepted rows are persisted.</summary>
    CompletedWithErrors = 2,

    /// <summary>Nothing was persisted — the file was unreadable or no row survived validation.</summary>
    Failed = 3
}

public enum ImportMode
{
    /// <summary>Incremental import: an existing (commodity, municipality, period) row is left alone.</summary>
    SkipDuplicates = 0,

    /// <summary>Reprocessing: an existing row is revised with the incoming price.</summary>
    Overwrite = 1
}

/// <summary>
/// Provenance for one ingestion run. Every observation points at the import that produced it, so a
/// chart, insight, or forecast can be traced back to a source file — concept section 8.
/// </summary>
public sealed class DatasetImport
{
    private DatasetImport()
    {
        FileName = string.Empty;
        SourceProvider = string.Empty;
        DatasetVersion = string.Empty;
        ChecksumSha256 = string.Empty;
        ImportedBy = string.Empty;
    }

    public Guid Id { get; private set; }

    /// <summary>
    /// The provider string that marks a generated demonstration history rather than collected records.
    /// </summary>
    /// <remarks>
    /// This lives on the entity rather than in the seeder because it is a provenance fact the rest of
    /// the system has to reason about: the dataset-status indicator asks whether any municipal figure on
    /// screen is generated, and it must answer from the data instead of from a hardcoded flag. Comparing
    /// against this constant is translatable to SQL, so the question can be asked of the database.
    /// </remarks>
    public const string SyntheticProvider = "Synthetic — Demo";

    public string FileName { get; private set; }

    /// <summary>Who the records came from, e.g. a municipal office or <c>Synthetic — Demo</c>.</summary>
    public string SourceProvider { get; private set; }

    /// <summary>
    /// Whether this import carries generated figures. Use <see cref="SyntheticProvider"/> directly in
    /// LINQ-to-Entities predicates; this property is for code that already holds the entity.
    /// </summary>
    public bool IsSynthetic => SourceProvider == SyntheticProvider;

    /// <summary>Caller-supplied release or revision label for the source dataset.</summary>
    public string DatasetVersion { get; private set; }

    public ImportMode Mode { get; private set; }

    public ImportStatus Status { get; private set; }

    public DateOnly? CoverageStart { get; private set; }

    public DateOnly? CoverageEnd { get; private set; }

    public int TotalRows { get; private set; }

    public int AcceptedRows { get; private set; }

    public int RejectedRows { get; private set; }

    /// <summary>Rows that matched an existing observation. Counted, never inserted twice.</summary>
    public int DuplicateRows { get; private set; }

    public int RevisedRows { get; private set; }

    /// <summary>Hex SHA-256 of the uploaded bytes. Identifies a re-upload of the same file.</summary>
    public string ChecksumSha256 { get; private set; }

    public string ImportedBy { get; private set; }

    public DateTime ImportedAt { get; private set; }

    public string? FailureReason { get; private set; }

    public ICollection<ImportRowError> RowErrors { get; private set; } = [];

    public ICollection<PriceObservation> Observations { get; private set; } = [];

    public static DatasetImport Create(
        string fileName,
        string sourceProvider,
        string datasetVersion,
        ImportMode mode,
        string checksumSha256,
        string importedBy,
        DateTime utcNow) => new()
        {
            Id = Guid.CreateVersion7(),
            FileName = fileName.Trim(),
            SourceProvider = sourceProvider.Trim(),
            DatasetVersion = datasetVersion.Trim(),
            Mode = mode,
            Status = ImportStatus.Pending,
            ChecksumSha256 = checksumSha256,
            ImportedBy = importedBy,
            ImportedAt = utcNow
        };

    public void Complete(
        int totalRows,
        int acceptedRows,
        int rejectedRows,
        int duplicateRows,
        int revisedRows,
        DateOnly? coverageStart,
        DateOnly? coverageEnd)
    {
        TotalRows = totalRows;
        AcceptedRows = acceptedRows;
        RejectedRows = rejectedRows;
        DuplicateRows = duplicateRows;
        RevisedRows = revisedRows;
        CoverageStart = coverageStart;
        CoverageEnd = coverageEnd;

        // A run that persisted nothing is a failure even when the file parsed, because the caller
        // needs to know their upload had no effect.
        Status = (acceptedRows + revisedRows, rejectedRows) switch
        {
            (0, > 0) => ImportStatus.Failed,
            (_, > 0) => ImportStatus.CompletedWithErrors,
            _ => ImportStatus.Completed
        };
    }

    public void Fail(string reason, int totalRows = 0, int rejectedRows = 0)
    {
        Status = ImportStatus.Failed;
        FailureReason = reason;
        TotalRows = totalRows;
        RejectedRows = rejectedRows;
    }
}
