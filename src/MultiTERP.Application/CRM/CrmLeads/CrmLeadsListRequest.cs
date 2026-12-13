namespace MultiTERP.Application.CRM;

/// <summary>
/// Server-side paging, search, sort and column filters for the leads grid.
/// The grid sends one page at a time instead of the whole table.
/// </summary>
public sealed record CrmLeadsListRequest
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;

    /// <summary>Rows to skip. When set this wins over <see cref="Page"/> (used by the infinite grid).</summary>
    public int? Skip { get; init; }

    public string? Search { get; init; }
    public string? SortBy { get; init; }
    public string? SortDir { get; init; }
    public IReadOnlyList<CrmLeadsColumnFilter> Filters { get; init; } = [];
}

/// <summary>One column filter coming from the grid's filter model.</summary>
public sealed record CrmLeadsColumnFilter(
    string Field,
    string? Type = null,
    string? Value = null,
    string? ValueTo = null);
