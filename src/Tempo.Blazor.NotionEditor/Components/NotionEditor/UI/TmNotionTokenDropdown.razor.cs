using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using System.Globalization;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.Helpers;
using Tempo.Blazor.Interfaces;

namespace Tempo.Blazor.Components.NotionEditor.UI;

public partial class TmNotionTokenDropdown : ComponentBase, IAsyncDisposable
{
    // ── DI ───────────────────────────────────────────────────────────────────

    [Inject] private IJSRuntime JS { get; set; } = default!;

    // ── Cascaded context ─────────────────────────────────────────────────────

    [CascadingParameter]
    private NotionEditorContext Context { get; set; } = default!;

    // ── Parameters ───────────────────────────────────────────────────────────

    [Parameter] public bool   Visible { get; set; }
    [Parameter] public double Top     { get; set; }
    [Parameter] public double Left    { get; set; }

    /// <summary>Raised when the user selects a token. Args = (Key, DisplayName, ColorClass).</summary>
    [Parameter] public EventCallback<(string Key, string DisplayName, string? ColorClass)> OnItemSelected { get; set; }

    /// <summary>Raised when the user dismisses the dropdown (Escape / backdrop click).</summary>
    [Parameter] public EventCallback OnClosed { get; set; }

    /// <summary>Forced layout. Mobile presents the menu as the core sheet.</summary>
    [Parameter] public TmLayoutMode LayoutMode { get; set; } = TmLayoutMode.Auto;

    /// <summary>Raised when the user clicks "Create token" (optional). Arg = current search query.</summary>
    [Parameter] public EventCallback<string> OnCreateRequested { get; set; }

    /// <summary>Pre-selects the item matching this key when the dropdown opens.</summary>
    [Parameter] public string? CurrentKey { get; set; }

    // ── State ────────────────────────────────────────────────────────────────

    private string           _query         = string.Empty;
    private int              _selectedIndex;
    private bool             _wasVisible;
    private bool             _needsFocus;
    private bool             _isLoading;
    private List<IToken>     _items         = [];
    private CancellationTokenSource? _cts;

    private ElementReference _inputRef;
    private ElementReference _listRef;
    private ActiveOptionScrollInterop? _scroller;
    private bool _scrollPending;
    private readonly string _listId = $"tm-token-dropdown-list-{Guid.NewGuid():N}";

    /// <summary>Option id <c>{listId}-opt-{index}</c> — what the input names through aria-activedescendant.</summary>
    private string OptionId(int index) => $"{_listId}-opt-{index}";

    private string? ActiveOptionId
        => !_isLoading && _selectedIndex >= 0 && _selectedIndex < _items.Count ? OptionId(_selectedIndex) : null;

    // aria-selected must carry the strings "true"/"false" — a Blazor bool renders the invalid
    // empty value (true) or drops the attribute (false).
    private static string BoolText(bool value) => value ? "true" : "false";

    // ── Lifecycle ────────────────────────────────────────────────────────────

    protected override async Task OnParametersSetAsync()
    {
        if (Visible && !_wasVisible)
        {
            _query         = string.Empty;
            _selectedIndex = 0;
            _needsFocus    = true;
            _items         = [];
            await SearchAsync(string.Empty);
        }
        else if (!Visible && _wasVisible)
        {
            _cts?.Cancel();
        }
        _wasVisible = Visible;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_scrollPending)
        {
            _scrollPending = false;
            if (ActiveOptionId is { } active)
                await (_scroller ??= new ActiveOptionScrollInterop(JS)).ScrollAsync(active);
        }

        if (_needsFocus && Visible)
        {
            _needsFocus = false;
            // Same focus race as the mention/slash menus — re-assert across frames.
            try { await JS.InvokeVoidAsync("tmNotionEditor.focusMenuInput", _inputRef); } catch { }
        }

    }

    // ── Search ────────────────────────────────────────────────────────────────

    private async Task SearchAsync(string query)
    {
        if (Context.TokenProvider is null) return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _isLoading = true;
        StateHasChanged();

        try
        {
            var results = await Context.TokenProvider.SearchTokensAsync(query, token);
            if (!token.IsCancellationRequested)
            {
                _items = results.ToList();
                if (!string.IsNullOrEmpty(CurrentKey))
                {
                    var ki = _items.FindIndex(t => t.Key == CurrentKey);
                    _selectedIndex = ki >= 0 ? ki : 0;
                }
                else
                {
                    _selectedIndex = 0;
                }
                _isLoading = false;
                StateHasChanged();
            }
        }
        catch (OperationCanceledException) { }
        catch
        {
            if (!token.IsCancellationRequested)
            {
                _isLoading = false;
                StateHasChanged();
            }
        }
    }

    // ── Input ─────────────────────────────────────────────────────────────────

    private async Task HandleQueryInputAsync(ChangeEventArgs e)
    {
        _query = e.Value?.ToString() ?? string.Empty;
        await SearchAsync(_query);
    }

    // ── Keyboard navigation ───────────────────────────────────────────────────

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                _selectedIndex = Math.Min(_selectedIndex + 1, _items.Count - 1);
                _scrollPending = true;
                break;
            case "ArrowUp":
                _selectedIndex = Math.Max(_selectedIndex - 1, 0);
                _scrollPending = true;
                break;
            case "Enter":
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                    await SelectItemAsync(_items[_selectedIndex]);
                break;
            case "Escape":
                await OnClosed.InvokeAsync();
                break;
        }
    }

    // ── Selection ─────────────────────────────────────────────────────────────

    private async Task SelectItemAsync(IToken token)
    {
        await OnItemSelected.InvokeAsync((token.Key, token.DisplayName, token.ColorClass));
    }

    // ── Create ────────────────────────────────────────────────────────────────

    private async Task HandleCreateAsync() => await OnCreateRequested.InvokeAsync(_query);

    // ── Backdrop ──────────────────────────────────────────────────────────────

    private async Task HandleBackdropClickAsync() => await OnClosed.InvokeAsync();

    // ── Dispose ───────────────────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        if (_scroller is not null)
            await _scroller.DisposeAsync();
    }
}
