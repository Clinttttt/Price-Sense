using Microsoft.EntityFrameworkCore;

namespace PriceSense.Api.Domain.Common;

public sealed record PaginatedList<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public static PaginatedList<T> Empty(int page, int pageSize) =>
        new([], page, pageSize, 0);
}

public static class PaginatedListExtensions
{
    /// <summary>
    /// Applies pagination to an already-ordered query. Ordering is the caller's responsibility:
    /// paginating an unordered query returns rows in an undefined order between pages.
    /// </summary>
    public static async Task<PaginatedList<T>> ToPaginatedListAsync<T>(
        this IQueryable<T> orderedQuery,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        int totalCount = await orderedQuery.CountAsync(cancellationToken);

        List<T> items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedList<T>(items, page, pageSize, totalCount);
    }
}
