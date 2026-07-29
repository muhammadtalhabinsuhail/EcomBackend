namespace EcomBackend.DTOs.Common;

/// <summary>
/// Generic pagination wrapper reused by Products, Search, and anything else
/// that returns a paged list — one class, many callers (reuse over duplication).
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }

    /// <summary>Alias for TotalItems — some existing admin-side code uses this
    /// name. Setting either property updates the same underlying value, so
    /// callers never need to know which name the other half of the codebase
    /// used.</summary>
    public int TotalCount
    {
        get => TotalItems;
        set => TotalItems = value;
    }

    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
}