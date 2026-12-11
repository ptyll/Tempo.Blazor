#if DEBUG
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Tempo.Blazor.Models;

namespace Tempo.Blazor.Components.Scheduler;

/// <summary>
/// DEBUG-only inspection of an Agenda <c>EventTemplate</c>: the row is a native
/// <c>&lt;button&gt;</c>, so the fragment must stay phrasing content. Walks
/// <see cref="RenderTreeFrame"/>s with no JS. The type is not compiled in Release.
/// </summary>
#pragma warning disable BL0006 // RenderTree frames are inspected on purpose: this is a read-only probe
internal static class AgendaEventTemplateProbe
{
    private static readonly HashSet<string> BlockElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "div", "p", "ul", "ol", "li", "table", "thead", "tbody", "tfoot", "tr", "td", "th",
        "section", "article", "header", "footer", "nav", "aside", "main", "form", "fieldset",
        "blockquote", "pre", "hr", "figure", "figcaption", "dl", "dt", "dd", "h1", "h2", "h3",
        "h4", "h5", "h6", "canvas", "iframe", "video", "audio",
    };

    private static readonly HashSet<string> InteractiveElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "button", "input", "select", "textarea",
    };

    /// <summary>
    /// Markup block tags. The character class after the name requires a separator
    /// (<c>space</c>, <c>&gt;</c>, or <c>/</c>) so <c>&lt;path</c> does not match
    /// as <c>&lt;p</c>.
    /// </summary>
    private static readonly Regex BlockMarkup = new(
        @"<(div|p|ul|ol|table|section|article|h[1-6])[\s>/]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool ContainsBlockOrInteractive(
        RenderFragment<TmScheduleEvent>? fragment,
        TmScheduleEvent item)
    {
        if (fragment is null) return false;

        using var scratch = new RenderTreeBuilder();
        fragment(item)(scratch);
        var frames = scratch.GetFrames();
        for (var i = 0; i < frames.Count; i++)
        {
            ref readonly var frame = ref frames.Array[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Element:
                    if (BlockElements.Contains(frame.ElementName)
                        || InteractiveElements.Contains(frame.ElementName)
                        || ElementIsInteractiveAnchorOrTabIndex(frames, i, frame.ElementName))
                    {
                        return true;
                    }
                    break;
                case RenderTreeFrameType.Component:
                    if (ComponentLooksInteractive(frame.ComponentType))
                    {
                        return true;
                    }
                    break;
                case RenderTreeFrameType.Markup:
                    if (MarkupLooksBlockOrInteractive(frame.MarkupContent))
                    {
                        return true;
                    }
                    break;
            }
        }

        return false;
    }

    private static bool ElementIsInteractiveAnchorOrTabIndex(
        ArrayRange<RenderTreeFrame> frames,
        int elementIndex,
        string elementName)
    {
        var hasHref = false;
        var hasTabIndex = false;
        for (var i = elementIndex + 1; i < frames.Count; i++)
        {
            ref readonly var frame = ref frames.Array[i];
            if (frame.FrameType != RenderTreeFrameType.Attribute)
            {
                break;
            }

            if (frame.AttributeName.Equals("href", StringComparison.OrdinalIgnoreCase))
            {
                hasHref = true;
            }
            else if (frame.AttributeName.Equals("tabindex", StringComparison.OrdinalIgnoreCase))
            {
                hasTabIndex = true;
            }
        }

        return hasTabIndex
            || (elementName.Equals("a", StringComparison.OrdinalIgnoreCase) && hasHref);
    }

    /// <summary>
    /// Name-based heuristic, not a closed type list: a host component whose type
    /// name contains Button, Input, Select, TextArea, Checkbox, Toggle or Picker
    /// is treated as interactive (TmButton, TmTextInput, …). A custom wrapper
    /// named e.g. EventCard that itself hosts a button will not match — DEBUG
    /// best-effort only.
    /// </summary>
    private static bool ComponentLooksInteractive(Type? type)
    {
        if (type is null) return false;
        var name = type.Name;
        return name.Contains("Button", StringComparison.Ordinal)
            || name.Contains("Input", StringComparison.Ordinal)
            || name.Contains("Select", StringComparison.Ordinal)
            || name.Contains("TextArea", StringComparison.Ordinal)
            || name.Contains("Checkbox", StringComparison.Ordinal)
            || name.Contains("Toggle", StringComparison.Ordinal)
            || name.Contains("Picker", StringComparison.Ordinal);
    }

    private static bool MarkupLooksBlockOrInteractive(string? markup)
    {
        if (string.IsNullOrWhiteSpace(markup)) return false;
        if (BlockMarkup.IsMatch(markup)) return true;
        return markup.Contains("<button", StringComparison.OrdinalIgnoreCase)
            || markup.Contains("<input", StringComparison.OrdinalIgnoreCase)
            || markup.Contains("<select", StringComparison.OrdinalIgnoreCase)
            || markup.Contains("<textarea", StringComparison.OrdinalIgnoreCase)
            || markup.Contains("href=", StringComparison.OrdinalIgnoreCase)
            || markup.Contains("tabindex=", StringComparison.OrdinalIgnoreCase);
    }
}
#pragma warning restore BL0006
#endif
