namespace PriceSense.Api.Domain;

/// <summary>
/// Commodity groupings, aligned to the Philippine Statistics Authority Retail Price Survey and DA
/// Bantay Presyo groupings.
/// </summary>
/// <remarks>
/// Append-only. New members go after the highest existing value so persisted values keep their
/// meaning — the column stores the name, but an ordinal reorder would still break any consumer that
/// cached one.
/// </remarks>
public enum CommodityCategory
{
    Rice = 0,
    Corn = 1,
    Vegetables = 2,
    Fruits = 3,
    Fish = 4,
    Meat = 5,
    Poultry = 6,
    Eggs = 7,
    Condiments = 8,
    Other = 9,
    Rootcrops = 10,
    Legumes = 11,
    CommercialCrops = 12
}

/// <summary>
/// How much official backing a commodity's figures have.
/// </summary>
/// <remarks>
/// This is the honesty mechanism for the whole catalogue. Municipal observations are locally
/// collected and have no upstream lineage, so the only external check available is the PSA Retail
/// Price Survey — and PSA's geographic floor is the province, with many commodity cells empty for
/// Surigao del Sur. The tier records whether that provincial benchmark actually exists, so the UI
/// can say "comparable against PSA Surigao del Sur" only where it is true.
/// </remarks>
public enum MonitoringTier
{
    /// <summary>PSA Retail Price Survey carries a Surigao del Sur series for this commodity.</summary>
    ProvincialBenchmark = 0,

    /// <summary>In the national monitoring list, but the Surigao del Sur cell is empty.</summary>
    NationalListOnly = 1,

    /// <summary>DA "Other Basic Commodities" or DTI SRP scope; no PSA fresh-commodity series.</summary>
    RegulatoryReference = 2
}

/// <summary>
/// A monitored commodity. Names and units follow official Philippine price monitoring instruments so
/// that a figure collected here is comparable with a published one.
/// </summary>
public sealed class Commodity
{
    private Commodity()
    {
        Code = string.Empty;
        Name = string.Empty;
        DefaultUnit = string.Empty;
    }

    public int Id { get; private set; }

    /// <summary>Stable uppercase code used to match rows during CSV import, e.g. <c>RICE_REGULAR</c>.</summary>
    public string Code { get; private set; }

    /// <summary>
    /// The official monitoring description, e.g. <c>Fresh Pork, Picnic Shoulder</c>. Kept in the
    /// published wording rather than shortened, because that is what makes it matchable.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Filipino or local market name, e.g. <c>Kasim</c>. Populated only where an official monitoring
    /// description states the pair; null rather than guessed, since a wrong local name is worse than
    /// none in a market where staff read it.
    /// </summary>
    public string? LocalName { get; private set; }

    public CommodityCategory Category { get; private set; }

    /// <summary>
    /// Unit prices are expressed in. Officially only <c>kg</c>, <c>piece</c> and <c>litre</c> occur —
    /// DA keeps the unit at kg even for bundled greens and puts the bundle count in the specification,
    /// so there is deliberately no bundle unit.
    /// </summary>
    public string DefaultUnit { get; private set; }

    public MonitoringTier Tier { get; private set; }

    /// <summary>Notes shown on the commodity's page, e.g. local supply context. Optional.</summary>
    public string? Note { get; private set; }

    /// <summary>
    /// The PSA OpenSTAT table this commodity's provincial series lives in, e.g. <c>0042M4ARN11</c>.
    /// Null where PSA publishes no series for it.
    /// </summary>
    public string? PsaTableId { get; private set; }

    /// <summary>
    /// The exact PSA commodity label, e.g. <c>FRESH FISH, ROUND SCAD, GALUNGGONG, MEDIUM, 1 KG</c>.
    /// </summary>
    /// <remarks>
    /// Matched by label rather than by the numeric index PSA also exposes. An index is positional and
    /// would silently point at a different commodity if PSA inserted one; a label that stops matching
    /// makes the sync report the commodity as unmapped, which is a visible failure instead of a
    /// quietly wrong series.
    /// </remarks>
    public string? PsaLabel { get; private set; }

    /// <summary>True when this commodity can be synced from PSA OpenSTAT.</summary>
    public bool HasPsaSeries => PsaTableId is not null && PsaLabel is not null;

    /// <summary>Ordering within a category, so a list reads in a sensible order rather than by id.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>
    /// Inactive commodities keep their history — observations are never deleted to hide a
    /// commodity, because that would silently change every historical statistic.
    /// </summary>
    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public ICollection<PriceObservation> Observations { get; private set; } = [];

    public static Commodity Create(
        string code,
        string name,
        CommodityCategory category,
        string defaultUnit,
        DateTime utcNow,
        string? localName = null,
        MonitoringTier tier = MonitoringTier.NationalListOnly,
        string? note = null,
        int displayOrder = 0,
        string? psaTableId = null,
        string? psaLabel = null) => new()
        {
            Code = Normalize(code),
            Name = name.Trim(),
            LocalName = string.IsNullOrWhiteSpace(localName) ? null : localName.Trim(),
            Category = category,
            DefaultUnit = defaultUnit.Trim(),
            Tier = tier,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            DisplayOrder = displayOrder,
            PsaTableId = string.IsNullOrWhiteSpace(psaTableId) ? null : psaTableId.Trim(),
            PsaLabel = string.IsNullOrWhiteSpace(psaLabel) ? null : psaLabel.Trim(),
            IsActive = true,
            CreatedAt = utcNow
        };

    public void Update(string name, CommodityCategory category, string defaultUnit, bool isActive)
    {
        Name = name.Trim();
        Category = category;
        DefaultUnit = defaultUnit.Trim();
        IsActive = isActive;
    }

    public void Describe(
        string? localName,
        MonitoringTier tier,
        string? note,
        int displayOrder,
        string? psaTableId = null,
        string? psaLabel = null)
    {
        LocalName = string.IsNullOrWhiteSpace(localName) ? null : localName.Trim();
        Tier = tier;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        DisplayOrder = displayOrder;
        PsaTableId = string.IsNullOrWhiteSpace(psaTableId) ? null : psaTableId.Trim();
        PsaLabel = string.IsNullOrWhiteSpace(psaLabel) ? null : psaLabel.Trim();
    }

    public static string Normalize(string code) =>
        code.Trim().ToUpperInvariant().Replace(' ', '_');
}
