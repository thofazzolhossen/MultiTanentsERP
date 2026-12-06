namespace MultiTERP.Shared.Utilities;

public static class TextUtilities
{
    public static string NormalizeEmail(this string email) =>
        email.Trim().ToLowerInvariant();

    public static string ToSlug(this string value)
    {
        var chars = value.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();

        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return slug.Trim('-');
    }

    public static string DisplayOr(this string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;
}
