using Tempo.Blazor.Components.Diagram.Models;

namespace Tempo.Blazor.Components.Diagram;

/// <summary>
/// Pure model operations on a <see cref="DiagramDocument"/>'s page list for the editor's page tabs. They mutate the document and
/// never raise events or touch a command stack; every operation keeps <see cref="DiagramDocument.ActivePageIndex"/> pointing at
/// the page that is meant to be active afterwards (the active page keeps its identity when another page is moved or removed).
/// </summary>
internal static class DiagramPageOperations
{
    /// <summary>The page is worth a confirmation before it is deleted: it holds nodes or edges.</summary>
    public static bool HasContent(DiagramPage page) => page.Nodes.Count > 0 || page.Edges.Count > 0;

    /// <summary>
    /// Removes a page. Returns the id of the page that is active afterwards, or <c>null</c> when nothing was removed (unknown page,
    /// or the only page: a document always keeps at least one). Removing the ACTIVE page activates its previous neighbour (else the
    /// next one); removing any other page leaves the active page active.
    /// </summary>
    public static string? Delete(DiagramDocument doc, string pageId)
    {
        if (doc.Pages.Count <= 1) return null;
        var index = doc.Pages.FindIndex(p => p.Id == pageId);
        if (index < 0) return null;

        var activeId = doc.ActivePage.Id;
        doc.Pages.RemoveAt(index);
        if (activeId == pageId)
        {
            doc.ActivePageIndex = Math.Max(0, index - 1);
        }
        else
        {
            doc.ActivePageIndex = doc.Pages.FindIndex(p => p.Id == activeId);
        }

        return doc.Pages[doc.ActivePageIndex].Id;
    }

    /// <summary>
    /// Moves a page to <paramref name="targetIndex"/>. The page that was active stays active (its index follows it). Returns the new
    /// index, or -1 when nothing moved (unknown page, an out-of-range target or the same position).
    /// </summary>
    public static int MoveTo(DiagramDocument doc, string pageId, int targetIndex)
    {
        var index = doc.Pages.FindIndex(p => p.Id == pageId);
        if (index < 0 || targetIndex < 0 || targetIndex >= doc.Pages.Count || targetIndex == index) return -1;

        var activeId = doc.ActivePage.Id;
        var page = doc.Pages[index];
        doc.Pages.RemoveAt(index);
        doc.Pages.Insert(targetIndex, page);
        doc.ActivePageIndex = doc.Pages.FindIndex(p => p.Id == activeId);
        return targetIndex;
    }

    /// <summary>Moves a page by <paramref name="delta"/> positions (clamped to the list). Returns the new index, or -1 when nothing moved.</summary>
    public static int Move(DiagramDocument doc, string pageId, int delta)
    {
        var index = doc.Pages.FindIndex(p => p.Id == pageId);
        if (index < 0) return -1;
        return MoveTo(doc, pageId, Math.Clamp(index + delta, 0, doc.Pages.Count - 1));
    }

    /// <summary>Renames a page (trimmed). Returns <c>false</c> for an unknown page, a blank name or an unchanged one.</summary>
    public static bool Rename(DiagramDocument doc, string pageId, string? newName)
    {
        var page = doc.Pages.FirstOrDefault(p => p.Id == pageId);
        var name = newName?.Trim();
        if (page is null || string.IsNullOrEmpty(name) || string.Equals(page.Name, name, StringComparison.Ordinal)) return false;
        page.Name = name;
        return true;
    }
}
