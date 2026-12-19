using System.Globalization;
using System.Text;

namespace SharedLayer.Helpers;

/// <summary>
/// Builds URL slugs from post titles. Latin letters are kept (accents folded),
/// everything else becomes a hyphen. Titles with no Latin letters or digits
/// (for example Arabic-only titles; transliteration is out of scope) produce
/// an empty slug and callers fall back to a "post-{id}" style slug.
/// </summary>
public static class SlugHelper
{
    public const int MaxSlugLength = 200;

    public static string Slugify(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return string.Empty;

        var normalized = title.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var lastWasHyphen = true; // also trims leading hyphens

        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;

            var lower = char.ToLowerInvariant(ch);
            if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
            {
                builder.Append(lower);
                lastWasHyphen = false;
            }
            else if (!lastWasHyphen)
            {
                builder.Append('-');
                lastWasHyphen = true;
            }
        }

        var slug = builder.ToString().Trim('-');

        if (slug.Length > MaxSlugLength)
            slug = slug[..MaxSlugLength].TrimEnd('-');

        // A purely numeric slug would collide with the /posts/{id} route.
        if (slug.Length > 0 && slug.All(char.IsDigit))
            slug = $"post-{slug}";

        return slug;
    }
}
