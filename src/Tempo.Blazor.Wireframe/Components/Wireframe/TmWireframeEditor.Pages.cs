using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.Wireframe.Commands;
using Tempo.Blazor.Components.Wireframe.Models;

namespace Tempo.Blazor.Components.Wireframe;

// Page management of the horizontal page tabs (PageNavigation=Tabs) and the Ctrl+PageUp / Ctrl+PageDown switch; the
// Pages panel (PageNavigation=Panel) mutates the same document through WireframePageOperations. Kept beside the editor
// to hold the main file under the source-file length ceiling.
public partial class TmWireframeEditor
{
    // ── Page management ───────────────────────────────────────────────────────

    private async Task AddPage()
    {
        if (_document is null || IsReadOnly) return;

        var page = new WireframePage
        {
            Name = $"{Loc["TmWireframe_Page"]} {_document.Pages.Count + 1}",
            Width = _activePage?.Width ?? 1280,
            Height = _activePage?.Height ?? 800,
        };

        _document.Pages.Add(page);
        _pendingPageTabFocusId = page.Id;
        await SwitchPage(page.Id);
        await OnDocumentChanged(_document);
    }

    private async Task DuplicatePage()
    {
        if (_document is null || _activePage is null || IsReadOnly) return;

        var json = System.Text.Json.JsonSerializer.Serialize(_activePage, WireframeJsonOptions.Default);
        var copy = System.Text.Json.JsonSerializer.Deserialize<WireframePage>(json, WireframeJsonOptions.Default)!;
        copy.Id = "p" + Guid.NewGuid().ToString("N")[..7];
        copy.Name = $"{_activePage.Name} ({Loc["TmWireframe_Copy"]})";

        _document.Pages.Add(copy);
        _pendingPageTabFocusId = copy.Id;
        await SwitchPage(copy.Id);
        await OnDocumentChanged(_document);
    }

    /// <summary>
    /// Deletes a page after asking when it holds anything: an empty page goes at once, a page with elements or connectors opens the
    /// confirmation dialog first (decision WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST: the action is a DELETE, so it is never one stray
    /// click or key away from losing a design).
    /// </summary>
    private async Task RequestDeletePage(string pageId)
    {
        if (_document is null || IsReadOnly || _document.Pages.Count <= 1) return;

        var page = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page is null) return;

        if (page.Elements.Count > 0 || page.Connectors.Count > 0)
        {
            _deletingPageId = pageId;
            return;
        }

        await DeletePage(pageId);
    }

    private string DeletingPageName => _document?.Pages.FirstOrDefault(p => p.Id == _deletingPageId)?.Name ?? string.Empty;

    private async Task OnDeletePageConfirmed(bool? confirmed)
    {
        var id = _deletingPageId;
        _deletingPageId = null;
        if (confirmed == true && id is not null)
            await DeletePage(id);
        else
            _pendingPageTabFocusId = _activePage?.Id; // cancel returns focus to the selected tab
    }

    private async Task DeletePage(string pageId)
    {
        if (_document is null || IsReadOnly) return;

        var wasActive = _activePage?.Id == pageId;
        // The same operation as the Pages panel: when the active page goes, its previous neighbour (else the next one) becomes active.
        var after = WireframePageOperations.Delete(_document, pageId);
        if (after is null) return;

        if (_pageCommandStacks.Remove(pageId, out var stack))
            stack.OnStackChanged -= OnStackChanged;
        _pageTabRefs.Remove(pageId);
        if (_renamingPageId == pageId) _renamingPageId = null;

        // The tab (and the control that deleted the page) is gone: hand the focus to the page that is active now.
        _pendingPageTabFocusId = after;
        if (wasActive)
            await SwitchPage(after);

        await OnDocumentChanged(_document);
    }

    private async Task SwitchPage(string pageId)
    {
        if (_document is null || _activePage?.Id == pageId) return;

        // Clear selection and context menu before switching
        _selectedIds = [];
        _ctxMenuOpen = false;
        if (_canvas is not null)
            await _canvas.ClearSelection();

        _document.ActivePageId = pageId;
        _activePage = _document.ActivePage;
        _activeLayerId = _document.ActiveLayerId;

        // Get or create command stack for the new page
        if (_activePage is not null)
        {
            if (!_pageCommandStacks.TryGetValue(_activePage.Id, out var stack))
            {
                stack = new WireframeCommandStack();
                stack.OnStackChanged += OnStackChanged;
                _pageCommandStacks[_activePage.Id] = stack;
            }
            _commandStack = stack;
        }

        StateHasChanged();
        await OnDocumentChanged(_document);
    }

    private void StartRenamePage(string pageId)
    {
        if (IsReadOnly || _document is null) return;
        var page = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page is null) return;

        _renamingPageId = pageId;
        _renameDraft = page.Name;
        _pendingRenameFocus = true;
        StateHasChanged();
    }

    /// <summary>Commits the draft (a blank or unchanged name changes nothing) and ends the rename; a second call for the same rename is a no-op.</summary>
    private async Task CommitRenamePage(string pageId)
    {
        if (_renamingPageId != pageId) return;
        _renamingPageId = null;
        if (_document is not null && !IsReadOnly && WireframePageOperations.Rename(_document, pageId, _renameDraft))
            await OnDocumentChanged(_document);
    }

    private void OnPageDragStart(string pageId)
    {
        if (IsReadOnly) return;
        _draggedPageId = pageId;
    }

    private void OnPageDrop(string targetPageId)
    {
        if (_document is null || IsReadOnly || _draggedPageId is null || _draggedPageId == targetPageId) return;

        var draggedIdx = _document.Pages.FindIndex(p => p.Id == _draggedPageId);
        var targetIdx = _document.Pages.FindIndex(p => p.Id == targetPageId);
        if (draggedIdx < 0 || targetIdx < 0) return;

        var page = _document.Pages[draggedIdx];
        _document.Pages.RemoveAt(draggedIdx);
        _document.Pages.Insert(targetIdx, page);

        _draggedPageId = null;
        _ = OnDocumentChanged(_document);
    }

    private async Task OnRenameInputKeyDown(KeyboardEventArgs e, string pageId)
    {
        if (e.Key == "Enter")
        {
            await CommitRenamePage(pageId);
            _pendingPageTabFocusId = pageId;
        }
        else if (e.Key == "Escape")
        {
            // Escape discards the draft; the tab keeps its name.
            _renamingPageId = null;
            _pendingPageTabFocusId = pageId;
        }
    }

    // ── Page tabs keyboard (WAI-ARIA tabs, automatic activation) ──────────────

    /// <summary>The tab buttons by page id, captured by <c>@ref</c> so an arrow key can move the real DOM focus.</summary>
    private readonly Dictionary<string, ElementReference> _pageTabRefs = [];

    /// <summary>The page whose tab gets the DOM focus after the next render (set by Arrow / Home / End, Add / Duplicate / Delete and a finished rename).</summary>
    private string? _pendingPageTabFocusId;

    private ElementReference _renameInput;
    private string _renameDraft = string.Empty;
    private bool _pendingRenameFocus;
    private string? _deletingPageId;

    /// <summary>The polite live-region text of the last Alt+Arrow move ("{page}" moved to position n of m).</summary>
    private string? _pageAnnouncement;

    /// <summary><c>aria-keyshortcuts</c> of a tab: F2 alone for a single page (nothing to delete or reorder), none while read-only.</summary>
    private string? PageTabShortcuts => IsReadOnly
        ? null
        : _document is { Pages.Count: > 1 } ? "F2 Delete Alt+ArrowLeft Alt+ArrowRight" : "F2";

    /// <summary>Per-instance id part, so two editors on one page never share a tab or tabpanel id.</summary>
    private readonly string _pageUid = Guid.NewGuid().ToString("N")[..8];

    private string PageTabDomId(string pageId) => $"tm-wd-{_pageUid}-page-tab-{pageId}";

    private string PageTabPanelDomId => $"tm-wd-{_pageUid}-page-panel";

    /// <summary>
    /// Arrow Left / Right (wrapping), Home and End move to a tab and activate it; F2 renames the page; Delete deletes it (after a
    /// confirmation when it holds elements); Alt+Arrow Left / Right reorders it through the same operation as the Pages panel (the
    /// focus stays on the moved tab). The tablist owns these keys (the document-level canvas shortcuts ignore them), so nothing here
    /// nudges or deletes the canvas selection. Read-only keeps navigation and drops every edit.
    /// </summary>
    private async Task OnPageTabKeyDown(KeyboardEventArgs e, string pageId)
    {
        if (_document is null || e.CtrlKey || e.MetaKey) return;

        if (e.AltKey)
        {
            if (!IsReadOnly && !e.ShiftKey && e.Key is "ArrowLeft" or "ArrowRight")
                await MovePageTab(pageId, e.Key == "ArrowLeft" ? -1 : +1);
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
            await RequestDeletePage(pageId);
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

        var targetId = pages[target].Id;
        _pendingPageTabFocusId = targetId;
        if (targetId == _activePage?.Id)
        {
            StateHasChanged();
            return;
        }

        await SwitchPage(targetId);
    }

    private async Task MovePageTab(string pageId, int delta)
    {
        if (_document is null || IsReadOnly) return;
        if (WireframePageOperations.Move(_document, pageId, delta) < 0) return;

        _pendingPageTabFocusId = pageId;
        var moved = _document.Pages.FirstOrDefault(p => p.Id == pageId);
        if (moved is not null)
        {
            _pageAnnouncement = Loc["TmWireframe_PageMoved", moved.Name, _document.Pages.IndexOf(moved) + 1, _document.Pages.Count];
        }

        await OnDocumentChanged(_document);
    }

    private async Task FocusPendingPageTabAsync()
    {
        if (_pendingRenameFocus && _renamingPageId is not null)
        {
            _pendingRenameFocus = false;
            try
            {
                // Focus the field and select its text, so typing replaces the name.
                // The renaming tab scrolls into view too (a long tablist can hold it outside the visible part).
                if (_renamingPageId is { } renaming && _pageTabRefs.TryGetValue(renaming, out var renamingTab) && renamingTab.Context is not null)
                    await JS.InvokeVoidAsync("tmWireframeDesigner.focusSelect", _renameInput, renamingTab);
                else
                    await JS.InvokeVoidAsync("tmWireframeDesigner.focusSelect", _renameInput);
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
        try
        {
            await tab.FocusAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The tab left the DOM between the render and the focus call (the page was closed): nothing to focus.
        }
    }

    private async Task OnKeyDown(KeyboardEventArgs e)
    {
        if (_document is null) return;

        if (e.CtrlKey && e.Key == "PageUp")
        {
            var idx = _document.Pages.FindIndex(p => p.Id == _activePage?.Id);
            if (idx > 0)
                await SwitchPage(_document.Pages[idx - 1].Id);
        }
        else if (e.CtrlKey && e.Key == "PageDown")
        {
            var idx = _document.Pages.FindIndex(p => p.Id == _activePage?.Id);
            if (idx >= 0 && idx < _document.Pages.Count - 1)
                await SwitchPage(_document.Pages[idx + 1].Id);
        }
    }
}
