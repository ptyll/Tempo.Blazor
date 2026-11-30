using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using System.Globalization;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Abstractions.Shared;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.NotionEditor.Interfaces;
using Tempo.Blazor.NotionEditor.Models;

namespace Tempo.Blazor.Components.NotionEditor.UI;

public partial class TmNotionMentionMenu : ComponentBase
{
    // ── DI ───────────────────────────────────────────────────────────────────

    [Inject] private IJSRuntime JS { get; set; } = default!;

    // ── Cascaded context ─────────────────────────────────────────────────────

    [CascadingParameter] private NotionEditorContext Context { get; set; } = default!;

    // ── Parameters ───────────────────────────────────────────────────────────

    [Parameter] public bool   Visible   { get; set; }
    [Parameter] public double Top       { get; set; }
    [Parameter] public double Left      { get; set; }

    /// <summary>When true only the Pages tab is shown (triggered by '[[').</summary>
    [Parameter] public bool   PagesOnly { get; set; }

    /// <summary>Raised when the user picks a mention. Args: (type, id, displayText).</summary>
    [Parameter] public EventCallback<(string Type, string Id, string Display)> OnItemSelected { get; set; }

    /// <summary>Raised when the user dismisses the menu.</summary>
    [Parameter] public EventCallback OnClosed { get; set; }

    /// <summary>Forced layout. Mobile presents the menu as the core sheet.</summary>
    [Parameter] public TmLayoutMode LayoutMode { get; set; } = TmLayoutMode.Auto;

    // ── State ────────────────────────────────────────────────────────────────

    private enum MentionTab { People, Pages, Date }

    private MentionTab _tab;
    private string     _query         = string.Empty;
    private bool       _wasVisible;
    private double     _top;
    private double     _left;
    private bool       _loading;
    private bool       _needsFocus;
    private int        _selectedIndex;

    private IReadOnlyList<TmUser> _people = [];
    private IReadOnlyList<INotionPage>  _pages  = [];

    private ElementReference _inputRef;
    private readonly Dictionary<MentionTab, ElementReference> _tabRefs = [];
    private MentionTab? _tabFocusPending;
    private ElementReference _tablistRef;
    private static readonly MentionTab[] _tabOrder = [MentionTab.People, MentionTab.Pages, MentionTab.Date];
    private readonly string _panelId = $"tm-mention-panel-{Guid.NewGuid():N}";
    private readonly string _inputId = $"tm-mention-input-{Guid.NewGuid():N}";
    private readonly string _listId = $"tm-mention-list-{Guid.NewGuid():N}";

    private string TabId(MentionTab tab) => $"{_panelId}-tab-{tab.ToString().ToLowerInvariant()}";

    private static string TabLabelKey(MentionTab tab) => tab switch
    {
        MentionTab.People => "TmNotionMentionMenu_TabPeople",
        MentionTab.Pages  => "TmNotionMentionMenu_TabPages",
        _                 => "TmNotionMentionMenu_TabDate"
    };

    private string? ActiveOptionId => $"{_listId}-opt-{_selectedIndex}";

    // aria-selected must carry the strings "true"/"false" — a Blazor bool renders the invalid
    // empty value (true) or drops the attribute (false).
    private static string BoolText(bool value) => value ? "true" : "false";



    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override async Task OnParametersSetAsync()
    {
        if (Visible && !_wasVisible)
        {
            _top           = Top;
            _left          = Left;
            _query         = string.Empty;
            _selectedIndex = 0;
            _people        = [];
            _pages         = [];
            _tab           = PagesOnly ? MentionTab.Pages : MentionTab.People;
            _needsFocus    = true;
            await SearchAsync();
        }
        else if (!Visible && _wasVisible)
        {
            _query  = string.Empty;
            _people = [];
            _pages  = [];
        }

        _wasVisible = Visible;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Visible && !PagesOnly)
        {
            // Home / End on a tab must not also scroll the page; idempotent per element.
            try { await JS.InvokeVoidAsync("tmNotionEditor.guardListboxKeys", _tablistRef); }
            catch { /* SSR / test */ }
        }

        if (_tabFocusPending is { } pending && Visible)
        {
            _tabFocusPending = null;
            if (_tabRefs.TryGetValue(pending, out var tabRef))
            {
                try { await tabRef.FocusAsync(); }
                catch { /* SSR / test */ }
            }
        }

        if (_needsFocus && Visible)
        {
            _needsFocus = false;
            try
            {
                // Not a plain FocusAsync: the keystroke that opened this menu also queues a
                // content update whose render can refocus the block's editable a frame later
                // and silently steal the typing target back. focusMenuInput re-asserts focus
                // across the next frames so the search box wins that race.
                await JS.InvokeVoidAsync("tmNotionEditor.focusMenuInput", _inputRef);
            }
            catch { /* SSR / test */ }
        }
    }

    // ── Tab switching ──────────────────────────────────────────────────────────

    private async Task SwitchTabAsync(MentionTab tab)
    {
        if (_tab == tab) return;
        _tab           = tab;
        _selectedIndex = 0;
        _query         = string.Empty;
        await SearchAsync();
    }

    /// <summary>
    /// APG tabs: ←/→ select AND focus the neighbour (wrapping), Home/End the first / last. Enter and
    /// Space stay with the native button (one activation per key press).
    /// </summary>
    private async Task HandleTabKeyDownAsync(KeyboardEventArgs e, MentionTab from)
    {
        var index = Array.IndexOf(_tabOrder, from);
        var next = e.Key switch
        {
            "ArrowRight" => (index + 1) % _tabOrder.Length,
            "ArrowLeft"  => (index - 1 + _tabOrder.Length) % _tabOrder.Length,
            "Home"       => 0,
            "End"        => _tabOrder.Length - 1,
            _            => -1
        };
        if (next < 0) return;

        _tabFocusPending = _tabOrder[next];
        await SwitchTabAsync(_tabOrder[next]);
    }

    // ── Search ────────────────────────────────────────────────────────────────

    private async Task HandleQueryInputAsync(ChangeEventArgs e)
    {
        _query         = e.Value?.ToString() ?? string.Empty;
        _selectedIndex = 0;
        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        _loading = true;
        StateHasChanged();
        try
        {
            if (_tab == MentionTab.People && !PagesOnly)
            {
                _people = Context.MentionProvider is null
                    ? []
                    : await Context.MentionProvider.SearchAsync(new TmPeopleQuery { SearchText = _query, Take = 8 });
            }
            else if (_tab == MentionTab.Pages)
            {
                _pages = Context.SearchProvider is null
                    ? []
                    : (await Context.SearchProvider.SearchPagesAsync(_query, null)).ToList();
            }
        }
        catch { }
        finally
        {
            _loading = false;
            StateHasChanged();
        }
    }

    // ── Keyboard navigation ────────────────────────────────────────────────────

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        var total = TotalItems;
        switch (e.Key)
        {
            case "ArrowDown":
                if (total > 0) _selectedIndex = (_selectedIndex + 1) % total;
                break;
            case "ArrowUp":
                if (total > 0) _selectedIndex = (_selectedIndex - 1 + total) % total;
                break;
            case "Enter":
                await SelectCurrentAsync();
                return;
            case "Escape":
                await HandleBackdropAsync();
                return;
        }
    }

    // ── Selection ─────────────────────────────────────────────────────────────

    private int TotalItems => _tab switch
    {
        MentionTab.People => _people.Count,
        MentionTab.Pages  => _pages.Count,
        MentionTab.Date   => 3,
        _                 => 0
    };

    private async Task SelectCurrentAsync()
    {
        if (_tab == MentionTab.People && _selectedIndex < _people.Count)
            await SelectUserAsync(_people[_selectedIndex]);
        else if (_tab == MentionTab.Pages && _selectedIndex < _pages.Count)
            await SelectPageAsync(_pages[_selectedIndex]);
        else if (_tab == MentionTab.Date)
            await SelectDateByIndexAsync(_selectedIndex);
    }

    internal async Task SelectUserAsync(TmUser user) =>
        await OnItemSelected.InvokeAsync(("user", user.Id, "@" + UserDisplayName(user)));

    internal async Task SelectPageAsync(INotionPage page)
    {
        var icon  = string.IsNullOrEmpty(page.IconEmoji) ? "📄" : page.IconEmoji;
        var title = string.IsNullOrWhiteSpace(page.Title) ? Loc["TmNotionMentionMenu_Untitled"] : page.Title;
        await OnItemSelected.InvokeAsync(("page", page.Id.ToString(), icon + " " + title));
    }

    internal async Task SelectDateByIndexAsync(int idx)
    {
        var date = idx switch
        {
            1 => DateTime.Today.AddDays(1),
            2 => DateTime.Today.AddDays(-1),
            _ => DateTime.Today
        };
        await OnItemSelected.InvokeAsync(("date", date.ToString("yyyy-MM-dd"), "📅 " + date.ToString("MMMM d, yyyy")));
    }

    // ── Close ─────────────────────────────────────────────────────────────────

    private async Task HandleBackdropAsync()
    {
        try { await JS.InvokeVoidAsync("tmNotionEditor.cancelMentionTrigger"); }
        catch { /* SSR / test */ }
        await OnClosed.InvokeAsync();
    }

    /// <summary>
    /// JS-driven dismissal (Escape or outside pointerdown from overlay.js) — same state effects
    /// as the old transparent-backdrop click: cancel the mention trigger and notify OnClosed.
    /// </summary>
    private Task HandleCloseAsync() => HandleBackdropAsync();

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static MarkupString DateIcon => new(
        "<svg class=\"tm-nmm__date-icon\" width=\"14\" height=\"14\" viewBox=\"0 0 14 14\" fill=\"none\" aria-hidden=\"true\">" +
        "<rect x=\"1\" y=\"2.5\" width=\"12\" height=\"11\" rx=\"1.5\" stroke=\"currentColor\" stroke-width=\"1.25\"/>" +
        "<path d=\"M1 5.5h12\" stroke=\"currentColor\" stroke-width=\"1.25\"/>" +
        "<path d=\"M4.5 1v3M9.5 1v3\" stroke=\"currentColor\" stroke-width=\"1.25\" stroke-linecap=\"round\"/>" +
        "</svg>");

    private static string UserDisplayName(TmUser user)
        => string.IsNullOrWhiteSpace(user.DisplayName) ? user.Id : user.DisplayName;

    private static string GetPageIcon(INotionPage page) =>
        string.IsNullOrEmpty(page.IconEmoji) ? "📄" : page.IconEmoji;

    private string GetPageTitle(INotionPage page) =>
        string.IsNullOrWhiteSpace(page.Title) ? Loc["TmNotionMentionMenu_Untitled"] : page.Title;
}
