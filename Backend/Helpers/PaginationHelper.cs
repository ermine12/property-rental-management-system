using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Helpers;

/// <summary>
/// Extension helpers for applying server-side pagination to IQueryable sources.
/// </summary>
public static class PaginationHelper
{
    public const int DefaultPage     = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize     = 100;

    /// <summary>
    /// Applies pagination to a query and returns a PagedResult.
    /// Invalid or out-of-range page/pageSize values are clamped to sensible defaults.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page     = page < 1 ? DefaultPage : page;
        pageSize = pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items      = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items      = items,
            Page       = page,
            PageSize   = pageSize,
            TotalCount = totalCount
        };
    }
}
