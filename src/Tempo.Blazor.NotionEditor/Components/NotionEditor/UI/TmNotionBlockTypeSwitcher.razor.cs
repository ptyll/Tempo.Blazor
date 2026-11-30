using System.Globalization;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.NotionEditor.Enums;

namespace Tempo.Blazor.Components.NotionEditor.UI;

public partial class TmNotionBlockTypeSwitcher : ComponentBase
{
    // ── DI ───────────────────────────────────────────────────────────────────

    [Inject] private IJSRuntime JS { get; set; } = default!;

    // ── Parameters ───────────────────────────────────────────────────────────

    [Parameter] public bool      Visible       { get; set; }
    [Parameter] public double    Top           { get; set; }
    [Parameter] public double    Left          { get; set; }
    [Parameter] public BlockType CurrentType   { get; set; }

    /// <summary>
    /// The trigger the panel anchors to (the inline toolbar's "Turn into" button). Null keeps the
    /// <see cref="Top"/> / <see cref="Left"/> viewport pin the demo card uses.
    /// </summary>
    [Parameter] public ElementReference? AnchorElement { get; set; }

    [Parameter] public EventCallback<BlockType> OnTypeChanged { get; set; }
    [Parameter] public EventCallback            OnClosed      { get; set; }

    /// <summary>
    /// Raised with every close, in addition to <see cref="OnClosed"/>. The argument says whether the focus
    /// should go back to the trigger: true after Escape or after picking the type that is already current,
    /// false after an outside pointerdown or Tab (the user already chose where the focus goes).
    /// </summary>
    [Parameter] public EventCallback<bool> OnDismissed { get; set; }
    [Parameter] public TmLayoutMode LayoutMode { get; set; } = TmLayoutMode.Auto;

    // ── Internal model ────────────────────────────────────────────────────────

    private sealed record TypeItem(BlockType Type, string NameKey, string SvgIcon);
    private sealed record TypeGroup(string HeaderKey, IReadOnlyList<TypeItem> Items);

    // ── Static groups ─────────────────────────────────────────────────────────

    private static readonly IReadOnlyList<TypeGroup> _groups = BuildGroups();

    private static IReadOnlyList<TypeGroup> BuildGroups()
    {
        static TypeItem? Item(BlockType type)
        {
            var reg = SlashMenuRegistry.FindByType(type);
            if (reg is null) return null;
            return new TypeItem(type, NameKeyFor(type), reg.SvgIcon);
        }

        return
        [
            new("TmNotionBlockTypeSwitcher_BasicBlocks",
            [
                Item(BlockType.Paragraph)!,
                Item(BlockType.Heading1)!,
                Item(BlockType.Heading2)!,
                Item(BlockType.Heading3)!,
            ]),
            new("TmNotionBlockTypeSwitcher_Lists",
            [
                Item(BlockType.BulletList)!,
                Item(BlockType.NumberedList)!,
                Item(BlockType.TodoItem)!,
                Item(BlockType.Toggle)!,
            ]),
            new("TmNotionBlockTypeSwitcher_Blocks",
            [
                Item(BlockType.Quote)!,
                Item(BlockType.Callout)!,
                Item(BlockType.Code)!,
            ]),
        ];
    }

    private static string NameKeyFor(BlockType type) => type switch
    {
        BlockType.Paragraph    => "TmNotionBlockContextMenu_TurnIntoText",
        BlockType.Heading1     => "TmNotionBlockContextMenu_TurnIntoH1",
        BlockType.Heading2     => "TmNotionBlockContextMenu_TurnIntoH2",
        BlockType.Heading3     => "TmNotionBlockContextMenu_TurnIntoH3",
        BlockType.Quote        => "TmNotionBlockContextMenu_TurnIntoQuote",
        BlockType.Callout      => "TmNotionBlockContextMenu_TurnIntoCallout",
        BlockType.BulletList   => "TmNotionBlockContextMenu_TurnIntoBullet",
        BlockType.NumberedList => "TmNotionBlockContextMenu_TurnIntoNumbered",
        BlockType.TodoItem     => "TmNotionBlockContextMenu_TurnIntoTodo",
        BlockType.Toggle       => "TmNotionBlockContextMenu_TurnIntoToggle",
        BlockType.Code         => "TmNotionBlockContextMenu_TurnIntoCode",
        _                      => type.ToString()
    };

    // ── Flat item list for keyboard navigation ────────────────────────────────

    private static readonly IReadOnlyList<TypeItem> _flatItems =
        _groups.SelectMany(g => g.Items).ToList();

    // ── State ─────────────────────────────────────────────────────────────────

    private bool   _wasVisible;
    private int    _highlightedIndex = -1;
    private bool   _focusPending;
    private bool?  _pendingRestore;
    private bool   _closeReported;
    private ElementReference _bodyRef;
    private readonly string _idPrefix = $"tm-type-switcher-{Guid.NewGuid():N}";
    private readonly Dictionary<int, ElementReference> _itemRefs = [];

    // aria-selected must carry the strings "true"/"false" — a Blazor bool renders the invalid
    // empty value (true) or drops the attribute (false).
    private static string BoolText(bool value) => value ? "true" : "false";

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override void OnParametersSet()
    {
        if (Visible && !_wasVisible)
        {
            _closeReported = false;
            _highlightedIndex = CurrentTypeIndex();
        }
        _wasVisible = Visible;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Visible)
        {
            // The arrow keys move the focus; the browser's default (scroll the page) must not also run.
            // Idempotent per element, and cheap: the body can be a NEW element after a popover <-> sheet flip.
            try { await JS.InvokeVoidAsync("tmNotionEditor.guardListboxKeys", _bodyRef); }
            catch { /* SSR / test */ }
        }

        if (_focusPending && Visible)
        {
            _focusPending = false;
            await FocusHighlightedAsync();
        }
    }

    // ── Handlers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// The overlay is on screen: the keyboard user lands on the block's CURRENT type (the roving
    /// tab stop). A popover is display:none until the overlay shows it, so this is the first moment
    /// a focus call can succeed.
    /// </summary>
    private async Task HandleOpenedAsync() => await FocusHighlightedAsync();

    private async Task FocusHighlightedAsync()
    {
        if (!_itemRefs.TryGetValue(_highlightedIndex, out var item))
            return;
        try { await item.FocusAsync(); }
        catch { /* prerender / a detached item */ }
    }

    private async Task SelectTypeAsync(BlockType type)
    {
        if (type == CurrentType)
        {
            await CloseAsync(restoreFocus: true);
            return;
        }
        await OnTypeChanged.InvokeAsync(type);
    }

    /// <summary>The core overlay's dismissal reason arrives first; only an Escape returns the focus.</summary>
    private void HandleDismissReason(string reason) => _pendingRestore = reason == "escape";

    private async Task HandleBackdropClickAsync()
    {
        // One close per open: Escape reaches the key handler, the floating menu's own key handler and the
        // overlay's dismissal - the first one decides (and reports), the rest are the same close.
        if (_closeReported) return;
        var restore = _pendingRestore ?? false;
        _pendingRestore = null;
        await CloseAsync(restore);
    }

    private async Task CloseAsync(bool restoreFocus)
    {
        if (_closeReported) return;
        _closeReported = true;
        _pendingRestore = null;
        await OnClosed.InvokeAsync();
        await OnDismissed.InvokeAsync(restoreFocus);
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                _highlightedIndex = (_highlightedIndex + 1) % _flatItems.Count;
                _focusPending = true;
                break;
            case "ArrowUp":
                _highlightedIndex = (_highlightedIndex - 1 + _flatItems.Count) % _flatItems.Count;
                _focusPending = true;
                break;
            case "Home":
                _highlightedIndex = 0;
                _focusPending = true;
                break;
            case "End":
                _highlightedIndex = _flatItems.Count - 1;
                _focusPending = true;
                break;
            // No Enter/Space activation: this panel is never focused itself (no
            // tabindex), so those keys only ever arrive by bubbling from a
            // focused item <button> — which the browser also turns into a click
            // that reaches SelectTypeAsync via @onclick. Selecting the
            // highlighted item here too fired OnTypeChanged twice per key press
            // (and could pick a different item than the one activated).
            case "Escape":
                await CloseAsync(restoreFocus: true);
                break;
            case "Tab":
                // The native focus move stays (no preventDefault): the popup just closes behind it.
                await CloseAsync(restoreFocus: false);
                break;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private int CurrentTypeIndex()
        => _flatItems.Select((item, i) => (item, i))
                     .FirstOrDefault(t => t.item.Type == CurrentType).i;
}
