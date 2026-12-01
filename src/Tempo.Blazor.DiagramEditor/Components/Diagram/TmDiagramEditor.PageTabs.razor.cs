using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.Diagram.Models;

namespace Tempo.Blazor.Components.Diagram;

/// <summary>
/// The page tabs (<see cref="ShowPageTabs"/>): the WAI-ARIA tabs pattern with the actions OUTSIDE the tablist (plan 146c7e1b phase 42;
/// decision WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST, the Wireframe editor's page tabs are the reference). The tablist owns only
/// <c>role="tab"</c> buttons; Add / Duplicate / Delete page are a group after it. Page operations mutate the document (they are not
/// undoable, like the tabs always were) and raise <see cref="DocumentChanged"/>.
/// </summary>
public partial class TmDiagramEditor
{
    // ── Page tabs state ──────────────────────────────────────────────────────

    /// <summary>The tab buttons by page id, captured by <c>@ref</c> so an arrow key can move the real DOM focus.</summary>
    private readonly Dictionary<string, ElementReference> _pageTabRefs = [];

    /// <summary>The page whose tab gets the DOM focus after the next render (Arrow / Home / End, Add / Duplicate / Delete, a finished rename).</summary>
    private string? _pendingPageTabFocusId;

    private string? _pageRenamingId;
    private string _pageRenameInput = "";
    private ElementReference _pageRenameInputRef;
    private bool _pendingPageRenameFocus;
    private string? _pageDragId;
    private string? _pageDragOverId;
    private string? _deletingPageId;

    /// <summary>The polite live-region text of the last Alt+Arrow move ("{page}" moved to position n of m).</summary>
    private string? _pageAnnouncement;

    /// <summary><c>aria-keyshortcuts</c> of a tab: F2 alone for a single page (nothing to delete or reorder), none while read-only.</summary>
    private string? PageTabShortcuts => IsReadOnly
        ? null
        : _document is { Pages.Count: > 1 } ? "F2 Delete Alt+ArrowLeft Alt+ArrowRight" : "F2";

    /// <summary>A NEW document identity ends everything the page tabs held for the old one: a confirmation, a rename, a pending focus, a drag, the tab references.</summary>
    private void ResetPageTabState()
    {
        _deletingPageId = null;
        _pageRenamingId = null;
        _pageRenameInput = "";
        _pendingPageRenameFocus = false;
        _pendingPageTabFocusId = null;
        _pageDragId = null;
        _pageDragOverId = null;
        _pageAnnouncement = null;
        _pageTabRefs.Clear();
    }

    /// <summary>Per-instance id part, so two editors on one page never share a tab or tabpanel id.</summary>
    private readonly string _pageUid = Guid.NewGuid().ToString("N")[..8];

    private string PageTabDomId(string pageId) => $"tm-diagram-{_pageUid}-page-tab-{pageId}";

    private string PageTabPanelDomId => $"tm-diagram-{_pageUid}-page-panel";

    private string DeletingPageName => _document?.Pages.FirstOrDefault(p => p.Id == _deletingPageId)?.Name ?? string.Empty;

    // ── Page operations ──────────────────────────────────────────────────────

    /// <summary>The active page changed (a new, copied, removed or selected page): its own undo history, no selection, no group scope.</summary>
    private void OnActivePageChanged()
    {
        EnsureCommandStackForActivePage();
        _selectedIds = [];
        _groupStack.Clear();
    }

    private void AddPage()
    {
        if (_document is null || IsReadOnly) return;

        var newPage = new DiagramPage
        {
            Name = $"{Loc["TmDiagramEditor_PageName"]} {_document.Pages.Count + 1}",
            Width = _document.ActivePage.Width,
            Height = _document.ActivePage.Height,
        };
        _document.Pages.Add(newPage);
        _document.ActivePageIndex = _document.Pages.Count - 1;
        _pendingPageTabFocusId = newPage.Id;
        OnActivePageChanged();
        _ = RerenderCanvas();
    }

    /// <summary>
    /// Deletes a page after asking when it holds anything: an empty page goes at once, a page with nodes or edges opens the confirmation
    /// first (the action is a DELETE, so it is never one stray click or key away from losing a design).
    /// </summary>
    private void RequestDeletePage(string pageId)
    {
        if (_document is null || IsReadOnly || _document.Pages.Count <= 1) return;

        var page = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page is null) return;

        if (DiagramPageOperations.HasContent(page))
        {
            _deletingPageId = pageId;
            return;
        }

        RemovePage(pageId);
    }

    private void OnDeletePageConfirmed(bool? confirmed)
    {
        var id = _deletingPageId;
        _deletingPageId = null;
        if (confirmed == true && id is not null)
        {
            RemovePage(id);
        }
        else if (_document is not null)
        {
            _pendingPageTabFocusId = _document.ActivePage.Id; // cancel returns the focus to the selected tab
        }
    }

    private void RemovePage(string pageId)
    {
        if (_document is null || IsReadOnly) return;

        var wasActive = _document.ActivePage.Id == pageId;
        var after = DiagramPageOperations.Delete(_document, pageId);
        if (after is null) return;

        if (_pageCommandStacks.TryGetValue(pageId, out var stack))
        {
            stack.OnStackChanged -= OnStackChanged;
            _pageCommandStacks.Remove(pageId);
        }

        _pageTabRefs.Remove(pageId);
        if (_pageRenamingId == pageId) _pageRenamingId = null;

        // The tab (and the control that deleted the page) is gone: hand the focus to the page that is active now.
        _pendingPageTabFocusId = after;
        if (wasActive) OnActivePageChanged();
        _ = RerenderCanvas();
    }

    private void DuplicatePage(string pageId)
    {
        if (_document is null || IsReadOnly) return;

        var source = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (source is null) return;

        var json = JsonSerializer.Serialize(source);
        var copy = JsonSerializer.Deserialize<DiagramPage>(json);
        if (copy is null) return;

        copy.Id = Guid.NewGuid().ToString();
        copy.Name = $"{source.Name} ({Loc["TmDiagramEditor_CopySuffix"] ?? "copy"})";

        var index = _document.Pages.FindIndex(p => p.Id == pageId);
        _document.Pages.Insert(index + 1, copy);
        _document.ActivePageIndex = index + 1;
        _pendingPageTabFocusId = copy.Id;
        OnActivePageChanged();
        _ = RerenderCanvas();
    }

    private void SelectPage(string pageId)
    {
        if (_document is null) return;
        var index = _document.Pages.FindIndex(p => p.Id == pageId);
        if (index < 0 || index == _document.ActivePageIndex) return;

        _document.ActivePageIndex = index;
        OnActivePageChanged();
        _ = RerenderCanvas();
    }

    // ── Rename ───────────────────────────────────────────────────────────────

    private void StartRenamePage(string pageId)
    {
        if (IsReadOnly) return;
        var page = _document?.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page is null) return;

        _pageRenamingId = pageId;
        _pageRenameInput = page.Name;
        _pendingPageRenameFocus = true;
        StateHasChanged();
    }

    /// <summary>Commits the draft (a blank or unchanged name changes nothing) and ends the rename; a second call for the same rename is a no-op.</summary>
    private void CommitRenamePage(string pageId)
    {
        if (_pageRenamingId != pageId) return;
        _pageRenamingId = null;
        var draft = _pageRenameInput;
        _pageRenameInput = "";
        if (_document is not null && !IsReadOnly && DiagramPageOperations.Rename(_document, pageId, draft))
        {
            _ = RerenderCanvas();
        }
    }

    private void OnRenamePageKeyDown(KeyboardEventArgs e, string pageId)
    {
        if (e.Key == "Enter")
        {
            CommitRenamePage(pageId);
            _pendingPageTabFocusId = pageId;
        }
        else if (e.Key == "Escape")
        {
            // Escape discards the draft; the tab keeps its name.
            _pageRenamingId = null;
            _pageRenameInput = "";
            _pendingPageTabFocusId = pageId;
        }
    }

    // ── Keyboard (WAI-ARIA tabs, automatic activation) ───────────────────────

    /// <summary>
    /// Arrow Left / Right (wrapping), Home and End move to a tab and activate it; F2 renames the page; Delete deletes it (after a
    /// confirmation when it holds content); Alt+Arrow Left / Right reorders it (the focus stays on the moved tab and the active page
    /// stays active). The tab owns these keys (the canvas shortcuts ignore keys typed in the tablist), so nothing here nudges or
    /// deletes the canvas selection. Read-only keeps navigation and drops every edit.
    /// </summary>
    private void OnPageTabKeyDown(KeyboardEventArgs e, string pageId)
    {
        if (_document is null || e.CtrlKey || e.MetaKey) return;

        if (e.AltKey)
        {
            if (!IsReadOnly && !e.ShiftKey && e.Key is "ArrowLeft" or "ArrowRight")
            {
                MovePageTab(pageId, e.Key == "ArrowLeft" ? -1 : +1);
            }

            return;
        }

        if (e.ShiftKey) return;

        if (e.Key == "F2")
        {
            StartRenamePage(pageId);
            return;
        }

        if (e.Key == "Delete")
        {
            RequestDeletePage(pageId);
            return;
        }

        var pages = _document.Pages;
        var index = pages.FindIndex(p => p.Id == pageId);
        if (index < 0 || pages.Count == 0) return;

        var target = e.Key switch
        {
            "ArrowRight" => (index + 1) % pages.Count,
            "ArrowLeft" => (index - 1 + pages.Count) % pages.Count,
            "Home" => 0,
            "End" => pages.Count - 1,
            _ => -1,
        };
        if (target < 0) return;

        _pendingPageTabFocusId = pages[target].Id;
        SelectPage(pages[target].Id);
    }

    private void MovePageTab(string pageId, int delta)
    {
        if (_document is null || IsReadOnly) return;
        if (DiagramPageOperations.Move(_document, pageId, delta) < 0) return;

        _pendingPageTabFocusId = pageId;
        var moved = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (moved is not null)
        {
            _pageAnnouncement = Loc["TmDiagramEditor_PageMoved", moved.Name, _document.Pages.IndexOf(moved) + 1, _document.Pages.Count];
        }

        _ = RerenderCanvas();
    }

    /// <summary>Moves the real DOM focus the render asked for: the rename field first (text selected), else the pending tab.</summary>
    private async Task FocusPendingPageTabAsync()
    {
        if (_pendingPageRenameFocus && _pageRenamingId is not null)
        {
            _pendingPageRenameFocus = false;
            try
            {
                // Focus the field and select its text, so typing replaces the name.
                // The renaming tab scrolls into view too (a long tablist can hold it outside the visible part).
                if (_pageTabRefs.TryGetValue(_pageRenamingId, out var renamingTab) && renamingTab.Context is not null)
                    await JS.InvokeVoidAsync("tmDiagramEditor.focusSelect", _pageRenameInputRef, renamingTab);
                else
                    await JS.InvokeVoidAsync("tmDiagramEditor.focusSelect", _pageRenameInputRef);
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
            {
                // No script (a host that did not load it) or the field already left: the rename still works, just unfocused.
            }

            return;
        }

        var id = _pendingPageTabFocusId;
        if (id is null) return;
        _pendingPageTabFocusId = null;

        if (!_pageTabRefs.TryGetValue(id, out var tab) || tab.Context is null) return;
        await TryFocusAsync(tab);
    }

    // ── Pointer extras: HTML5 drag reorder ───────────────────────────────────

    private void OnPageTabDragStart(string pageId)
    {
        if (IsReadOnly) return;
        _pageDragId = pageId;
    }

    private void OnPageTabDragEnter(string pageId)
    {
        if (IsReadOnly || _pageDragId is null || _pageDragId == pageId) return;
        _pageDragOverId = pageId;
        StateHasChanged();
    }

    private void OnPageTabDragLeave()
    {
        _pageDragOverId = null;
        StateHasChanged();
    }

    private void OnPageTabDrop(string targetPageId)
    {
        var dragged = _pageDragId;
        _pageDragId = null;
        _pageDragOverId = null;
        if (IsReadOnly || dragged is null || dragged == targetPageId || _document is null) return;

        var targetIndex = _document.Pages.FindIndex(p => p.Id == targetPageId);
        if (DiagramPageOperations.MoveTo(_document, dragged, targetIndex) < 0) return;

        // The dropped page becomes the active one (as before the tabs became a tablist).
        _document.ActivePageIndex = _document.Pages.FindIndex(p => p.Id == dragged);
        OnActivePageChanged();
        _ = RerenderCanvas();
    }
}
