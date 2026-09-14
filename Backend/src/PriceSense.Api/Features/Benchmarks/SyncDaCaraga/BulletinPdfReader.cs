using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace PriceSense.Api.Features.Benchmarks.SyncDaCaraga;

/// <summary>
/// Turns a Bantay Presyo PDF into the lines of text it prints.
/// </summary>
/// <remarks>
/// Everything here is mechanical: no figure is interpreted, so nothing in this class can change a price.
/// The interpretation lives in <see cref="BantayPresyoParser"/>, which is a pure function over the lines
/// this produces and is therefore the part that carries tests.
/// <para>
/// Words are grouped into lines by the vertical position of their bounding box rather than taken from
/// <c>Page.Text</c>, because the raw text property returns words in content-stream order, which for a
/// table interleaves columns and makes the rows unrecoverable.
/// </para>
/// </remarks>
public static class BulletinPdfReader
{
    /// <summary>
    /// Vertical tolerance, in points, for treating two words as being on the same line.
    /// </summary>
    /// <remarks>
    /// Rounding to whole points is enough for these bulletins: the rows are far further apart than one
    /// point, and a tighter tolerance would split a line whose baseline shifts slightly.
    /// </remarks>
    private const int LineTolerance = 0;

    /// <summary>Extracts the lines of every page, in reading order.</summary>
    public static IReadOnlyList<string> ReadLines(Stream pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        using PdfDocument document = PdfDocument.Open(pdf);

        List<string> lines = [];

        foreach (Page page in document.GetPages())
        {
            lines.AddRange(page.GetWords()
                .GroupBy(word => Math.Round(word.BoundingBox.Bottom, LineTolerance))
                // Descending: PDF coordinates run from the bottom of the page upwards, so the largest
                // vertical position is the topmost line.
                .OrderByDescending(group => group.Key)
                .Select(group => string.Join(
                    ' ',
                    group
                        .OrderBy(word => word.BoundingBox.Left)
                        .Select(word => word.Text)))
                .Where(line => !string.IsNullOrWhiteSpace(line)));
        }

        return lines;
    }

    /// <summary>Extracts and parses in one step.</summary>
    public static Bulletin Read(Stream pdf) => BantayPresyoParser.Parse(ReadLines(pdf));
}
