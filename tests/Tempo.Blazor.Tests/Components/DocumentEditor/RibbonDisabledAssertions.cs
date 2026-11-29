using AngleSharp.Dom;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 29 (DE-RIBBON-DISABLED-REASON-ACCESSIBLE): a disabled ribbon command that states its reason is <c>aria-disabled="true"</c> (it stays in the Tab order),
/// not the native <c>disabled</c>. A ribbon assertion asks "is this command unavailable", whichever of the two idioms renders it, and reads the reason from the accessible description
/// (<c>aria-describedby</c>), never from a native <c>title</c>.
/// </summary>
internal static class RibbonDisabledAssertions
{
    /// <summary>Whether the element is the native <c>disabled</c> control or the focusable <c>aria-disabled="true"</c> one.</summary>
    public static bool IsUnavailable(this IElement element)
        => element.HasAttribute("disabled") || element.GetAttribute("aria-disabled") == "true";

    /// <summary>
    /// The accessible description of the element: the text of every <c>aria-describedby</c> target, WITHOUT its <c>aria-hidden</c> parts (the decorative label in front of a
    /// reason tooltip is not read). Empty when the element describes nothing.
    /// </summary>
    public static string AccessibleDescription(this IElement element)
    {
        var ids = (element.GetAttribute("aria-describedby") ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var root = element.GetRoot() as IParentNode ?? element.Owner!.DocumentElement;
        var parts = new List<string>();
        foreach (var id in ids)
        {
            var target = root.QuerySelector("[id='" + id + "']");
            if (target is not null)
            {
                parts.Add(TextWithoutHidden(target));
            }
        }

        return string.Join(' ', parts).Trim();
    }

    private static string TextWithoutHidden(INode node)
    {
        if (node is IElement { } element && element.GetAttribute("aria-hidden") == "true")
        {
            return string.Empty;
        }

        if (node.NodeType == NodeType.Text)
        {
            return node.TextContent;
        }

        return string.Concat(node.ChildNodes.Select(TextWithoutHidden));
    }
}
