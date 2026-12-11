using System.Collections.Frozen;
using System.Collections.Generic;

namespace Tempo.Blazor.Helpers;

/// <summary>
/// Filters host <c>DialogAttributes</c> before they are splatted onto a
/// <see cref="Components.Feedback.TmFocusScope"/> root (decision <c>BF-2.17-UPSTREAM-API</c>).
/// Reserved names are dropped so the scope keeps owning dialog semantics; <c>class</c> is
/// peeled off for the caller to append; <c>id</c> and <c>data-testid</c> pass through and
/// override because they land after the scope's own attributes. Dropped reserved keys are
/// returned so the owner can log a warning once per dictionary instance.
/// </summary>
internal static class DialogRootAttributes
{
    /// <summary>
    /// Names the dialog root already renders. Compared case-insensitively. <c>id</c> is not
    /// reserved — a host may override it.
    /// </summary>
    internal static readonly FrozenSet<string> ReservedNames = new[]
    {
        "role",
        "aria-modal",
        "tabindex",
        "aria-labelledby",
        "aria-describedby",
        "aria-busy",
        "data-restore-target",
        "data-restore-focus",
        "data-initial-focus",
        "data-initial-focus-selector",
        "data-tm-focus-trap-active",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the attributes to splat onto the focus-scope root, or <c>null</c> when nothing
    /// remains. <paramref name="extraClass"/> receives a host <c>class</c> value so the owner
    /// can append it; it is never splatted (a splat would replace the scope's class).
    /// </summary>
    internal static Dictionary<string, object>? Filter(
        IReadOnlyDictionary<string, object>? source,
        out string? extraClass)
        => Filter(source, out extraClass, out _);

    /// <summary>
    /// Same as <see cref="Filter(IReadOnlyDictionary{string, object}?, out string?)"/>, and
    /// <paramref name="dropped"/> receives the reserved keys that were ignored (original casing,
    /// source order). Null when nothing was reserved.
    /// </summary>
    internal static Dictionary<string, object>? Filter(
        IReadOnlyDictionary<string, object>? source,
        out string? extraClass,
        out List<string>? dropped)
    {
        extraClass = null;
        dropped = null;
        if (source is null || source.Count == 0)
        {
            return null;
        }

        Dictionary<string, object>? result = null;
        foreach (var pair in source)
        {
            if (ReservedNames.Contains(pair.Key))
            {
                dropped ??= [];
                dropped.Add(pair.Key);
                continue;
            }

            if (string.Equals(pair.Key, "class", StringComparison.OrdinalIgnoreCase))
            {
                extraClass = pair.Value?.ToString();
                continue;
            }

            result ??= new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            result[pair.Key] = pair.Value;
        }

        return result;
    }

    /// <summary>Appends a host class onto the scope's own class list. Null/whitespace is a no-op.</summary>
    internal static string AppendClass(string scopeClass, string? extraClass)
        => string.IsNullOrWhiteSpace(extraClass) ? scopeClass : $"{scopeClass} {extraClass}";
}
