namespace Economist.Documents;

public sealed class PageInfo
{
    public int Page { get; set; }

    public int PageSize { get; set; }

    public long TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];

    public PageInfo Pagination { get; set; } = new();
}

public readonly record struct PageRequest(int Page, int? PageSize)
{
    public const int DefaultPageSize = 50;
    public const int MaximumPageSize = 200;

    public bool IsPaged => PageSize.HasValue;

    public static PageRequest From(int? page, int? pageSize)
    {
        if (!page.HasValue && !pageSize.HasValue)
        {
            return new PageRequest(1, null);
        }

        var resolvedPage = page ?? 1;
        var resolvedPageSize = pageSize ?? DefaultPageSize;
        if (resolvedPage < 1)
        {
            throw new ArgumentException(
                "Номер страницы должен быть больше нуля.",
                nameof(page));
        }

        if (resolvedPageSize is < 1 or > MaximumPageSize)
        {
            throw new ArgumentException(
                $"Размер страницы должен быть в диапазоне от 1 до {MaximumPageSize}.",
                nameof(pageSize));
        }

        return new PageRequest(resolvedPage, resolvedPageSize);
    }

    public IQueryable<T> Apply<T>(IQueryable<T> query) =>
        PageSize.HasValue
            ? query.Skip((Page - 1) * PageSize.Value).Take(PageSize.Value)
            : query;

    public PageInfo ToPageInfo(long totalCount)
    {
        var pageSize = PageSize ?? checked((int)Math.Min(totalCount, int.MaxValue));
        var totalPages = pageSize > 0
            ? (int)Math.Ceiling(totalCount / (double)pageSize)
            : 0;
        return new PageInfo
        {
            Page = Page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = Page > 1 && totalPages > 0,
            HasNextPage = Page < totalPages
        };
    }
}
