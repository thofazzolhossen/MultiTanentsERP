namespace MultiTERP.Web.Models;

public sealed class GlobalFilterModel
{
    public string FilterId { get; init; } = "globalFilterForm";
    public string Prefix { get; init; } = "globalFilter";
    public string LookupsUrl { get; init; } = string.Empty;
    public string DefaultDateUrl { get; init; } = string.Empty;
    public string DefaultRange { get; init; } = "single";
    public bool ShowDates { get; init; } = true;
    public string ApplyLabel { get; init; } = "Apply filters";
    public string ResetLabel { get; init; } = "Reset";
    public string ApplyIcon { get; init; } = "fa-solid fa-filter";
    public string ResetIcon { get; init; } = "fa-solid fa-rotate-left";
    public bool ShowReset { get; init; } = true;
    public IReadOnlyList<GlobalFilterExtraField> ExtraFields { get; init; } = [];
}

public sealed record GlobalFilterExtraField(
    string Kind,
    string Id,
    string Label,
    string FieldName,
    string Placeholder,
    IReadOnlyList<GlobalFilterExtraOption>? Options = null,
    bool Multi = false,
    string? OptionSource = null);

public sealed record GlobalFilterExtraOption(string Value, string Text);
