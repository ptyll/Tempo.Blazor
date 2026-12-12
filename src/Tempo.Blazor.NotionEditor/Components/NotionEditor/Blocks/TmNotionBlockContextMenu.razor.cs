using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.NotionEditor.Enums;
using Tempo.Blazor.NotionEditor.Interfaces;

namespace Tempo.Blazor.Components.NotionEditor.Blocks;

/// <summary>
/// Dropdown context menu for a single block — provides Delete, Duplicate, Turn into,
/// Move to, Copy link, Comment, and Color actions. Submenu activation follows the APG
/// menu-button pattern: ArrowRight and keyboard/programmatic clicks (<c>Detail == 0</c>)
/// land focus on the first submenu item, while pointer-driven open/close never steals
/// or strands focus inside a submenu (<c>mouseleave</c> keeps a focused submenu open,
/// a sibling <c>mouseenter</c> returns focus to the focused submenu's trigger first).
/// </summary>
public partial class TmNotionBlockContextMenu : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    // ── Cascaded context ─────────────────────────────────────────────────────

    [CascadingParameter]
    private NotionEditorContext Context { get; set; } = default!;

    // ── Parameters ───────────────────────────────────────────────────────────

    [Parameter, EditorRequired]
    public IPageBlock Block { get; set; } = default!;

    /// <summary>Viewport top of the handle the menu anchors to. Null keeps the DOM anchor.</summary>
    [Parameter] public double? Top { get; set; }

    /// <summary>Viewport left of the handle the menu anchors to. Null keeps the DOM anchor.</summary>
    [Parameter] public double? Left { get; set; }

    /// <summary>The trigger the popover anchors to when <see cref="Top"/>/<see cref="Left"/> are unset.</summary>
    [Parameter] public ElementReference Anchor { get; set; }

    [Parameter] public EventCallback          OnClose              { get; set; }
    /// <summary>Raised when the Add block item in this menu is activated.</summary>
    [Parameter] public EventCallback          OnAddClicked         { get; set; }
    [Parameter] public EventCallback          OnDelete             { get; set; }
    [Parameter] public EventCallback          OnDuplicate          { get; set; }
    [Parameter] public EventCallback<BlockType> OnTurnInto         { get; set; }
    [Parameter] public EventCallback          OnMoveTo             { get; set; }
    [Parameter] public EventCallback          OnCopyLink           { get; set; }
    [Parameter] public EventCallback          OnComment            { get; set; }
    [Parameter] public EventCallback          OnNewThread          { get; set; }
    [Parameter] public EventCallback<CalloutVariant> OnCalloutVariantChange { get; set; }
    [Parameter] public EventCallback<string?> OnTextColorChange    { get; set; }
    [Parameter] public EventCallback<string?> OnBackgroundChange   { get; set; }

    // ── Submenu state ────────────────────────────────────────────────────────

    private bool _showTurnInto;
    private bool _showPanelType;
    private bool _showColor;
    private Sub? _pendingSubFocus;
    private Sub? _focusedSub;
    private ElementReference _turnIntoTriggerRef;
    private ElementReference _panelTypeTriggerRef;
    private ElementReference _colorTriggerRef;
    private ElementReference _turnIntoPanelRef;
    private ElementReference _panelTypePanelRef;
    private ElementReference _colorPanelRef;

    private bool HasCommentProvider => Context.CommentProvider is not null;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Initial focus and the Tab cycle belong to the overlay (TrapFocus + the menu role's
        // initial-focus selector). The submenu panel only exists after the ArrowRight-triggered
        // re-render — the focus hand-off must run here, not in the keydown handler.
        if (_pendingSubFocus is { } pending)
        {
            _pendingSubFocus = null;

            var panel = pending switch
            {
                Sub.TurnInto  => _turnIntoPanelRef,
                Sub.PanelType => _panelTypePanelRef,
                _             => _colorPanelRef,
            };

            try
            {
                await JS.InvokeVoidAsync("tmNotionEditor.focusFirstMenuItem", panel);
            }
            catch
            {
                // Best-effort — a failed focus must never break the open itself.
            }
        }
    }

    private enum Sub { TurnInto, PanelType, Color }

    private void OpenSub(Sub sub)
    {
        _showTurnInto  = sub == Sub.TurnInto;
        _showPanelType = sub == Sub.PanelType;
        _showColor     = sub == Sub.Color;
    }

    private void CloseSub(Sub sub)
    {
        if (sub == Sub.TurnInto)  _showTurnInto = false;
        if (sub == Sub.PanelType) _showPanelType = false;
        if (sub == Sub.Color)     _showColor = false;
    }

    private void OpenSubFromClick(MouseEventArgs args, Sub sub)
    {
        OpenSub(sub);
        // CF18-1: a keyboard/programmatic activation (Enter/Space on a button, element.click())
        // arrives with Detail == 0. The APG menu-button contract lands focus on the first
        // submenu item it just opened — same as ArrowRight. Pointer clicks (Detail >= 1)
        // keep their own focus model, so they leave _pendingSubFocus alone.
        if (args.Detail == 0)
        {
            _pendingSubFocus = sub;
        }
    }

    private async Task HandleSubMouseEnterAsync(Sub sub)
    {
        // CF18-2: hovering a sibling while keyboard focus lives inside an open submenu would
        // unmount that submenu under the caret — hand focus back to its trigger first.
        if (_focusedSub is { } focused && focused != sub)
        {
            _focusedSub = null;
            await FocusSubTriggerAsync(SubTriggerRef(focused));
        }
        OpenSub(sub);
    }

    private void HandleSubMouseLeave(Sub sub)
    {
        // CF18-2: mouseleave must not unmount a submenu whose wrapper still holds
        // keyboard focus — focus would fall to <body>.
        if (_focusedSub == sub)
        {
            return;
        }
        CloseSub(sub);
    }

    private void HandleSubFocusIn(Sub sub) => _focusedSub = sub;

    private void HandleSubFocusOut() => _focusedSub = null;

    private ElementReference SubTriggerRef(Sub sub) => sub switch
    {
        Sub.TurnInto  => _turnIntoTriggerRef,
        Sub.PanelType => _panelTypeTriggerRef,
        _             => _colorTriggerRef,
    };

    // ── Action handlers ───────────────────────────────────────────────────────

    private async Task HandleAddClickedAsync()
    {
        await OnClose.InvokeAsync();
        await OnAddClicked.InvokeAsync();
    }

    private async Task HandleDeleteAsync()
    {
        await OnClose.InvokeAsync();
        await OnDelete.InvokeAsync();
    }

    private async Task HandleDuplicateAsync()
    {
        await OnClose.InvokeAsync();
        await OnDuplicate.InvokeAsync();
    }

    private async Task HandleTurnIntoAsync(BlockType type)
    {
        await OnClose.InvokeAsync();
        await OnTurnInto.InvokeAsync(type);
    }

    private async Task HandleMoveToAsync()
    {
        await OnClose.InvokeAsync();
        await OnMoveTo.InvokeAsync();
    }

    private async Task HandleCopyLinkAsync()
    {
        await OnClose.InvokeAsync();
        await OnCopyLink.InvokeAsync();
    }

    private async Task HandleCommentAsync()
    {
        await OnClose.InvokeAsync();
        await OnComment.InvokeAsync();
    }

    private async Task HandleNewThreadAsync()
    {
        await OnClose.InvokeAsync();
        await OnNewThread.InvokeAsync();
    }

    private async Task HandleCalloutVariantAsync(CalloutVariant variant)
    {
        await OnClose.InvokeAsync();
        await OnCalloutVariantChange.InvokeAsync(variant);
    }

    private async Task HandleTextColorAsync(string? color)
    {
        await OnClose.InvokeAsync();
        await OnTextColorChange.InvokeAsync(color);
    }

    private async Task HandleBackgroundAsync(string? color)
    {
        await OnClose.InvokeAsync();
        await OnBackgroundChange.InvokeAsync(color);
    }

    private Task CloseAsync() => OnClose.InvokeAsync();

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        // Escape with an open submenu collapses ONLY the submenu and returns focus to its
        // trigger — the APG menu-button contract. A top-level Escape (no submenu open) is left
        // to the core overlay (window capture): it dismisses the panel AND restores focus to
        // the handle anchor — the component must not close on its own, or focus dies on <body>.
        // CloseOnEscape follows the same predicate, so the overlay ignores Escape while a
        // submenu is open and this handler collapses it instead. ArrowLeft is the submenu's
        // "back" gesture.
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseOpenSubAsync();
        }
        else if (string.Equals(args.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            await CloseOpenSubAsync();
        }
    }

    private Task HandleSubTriggerKeyDownAsync(KeyboardEventArgs args, Sub sub)
    {
        // APG menu-button pattern: Right Arrow on a submenu trigger opens the submenu and
        // lands focus on its first item. Enter/Space already open it through the button's
        // native click — ArrowRight was the missing gesture. The handler lives on each
        // trigger (not the bubbled container handler) because only the target element
        // knows which submenu it owns.
        if (!string.Equals(args.Key, "ArrowRight", StringComparison.Ordinal))
            return Task.CompletedTask;

        OpenSub(sub);
        _pendingSubFocus = sub;
        return Task.CompletedTask;
    }

    private async Task<bool> CloseOpenSubAsync()
    {
        if (_showTurnInto)  { CloseSub(Sub.TurnInto);  await FocusSubTriggerAsync(_turnIntoTriggerRef);  return true; }
        if (_showPanelType) { CloseSub(Sub.PanelType); await FocusSubTriggerAsync(_panelTypeTriggerRef); return true; }
        if (_showColor)     { CloseSub(Sub.Color);     await FocusSubTriggerAsync(_colorTriggerRef);     return true; }
        return false;
    }

    private async Task FocusSubTriggerAsync(ElementReference reference)
    {
        try { await reference.FocusAsync(); }
        catch
        {
            // Best-effort — the trigger exists whenever its submenu was open, but a failed
            // focus call must never break the close itself.
        }
    }

    // ── Static data ───────────────────────────────────────────────────────────

    private static readonly TurnIntoItem[] _turnIntoItems =
    [
        new(BlockType.Paragraph,    "TmNotionBlockContextMenu_TurnIntoText"),
        new(BlockType.Heading1,     "TmNotionBlockContextMenu_TurnIntoH1"),
        new(BlockType.Heading2,     "TmNotionBlockContextMenu_TurnIntoH2"),
        new(BlockType.Heading3,     "TmNotionBlockContextMenu_TurnIntoH3"),
        new(BlockType.Quote,        "TmNotionBlockContextMenu_TurnIntoQuote"),
        new(BlockType.Callout,      "TmNotionBlockContextMenu_TurnIntoCallout"),
        new(BlockType.BulletList,   "TmNotionBlockContextMenu_TurnIntoBullet"),
        new(BlockType.NumberedList, "TmNotionBlockContextMenu_TurnIntoNumbered"),
        new(BlockType.TodoItem,     "TmNotionBlockContextMenu_TurnIntoTodo"),
        new(BlockType.Toggle,       "TmNotionBlockContextMenu_TurnIntoToggle"),
        new(BlockType.Code,         "TmNotionBlockContextMenu_TurnIntoCode"),
        new(BlockType.Divider,      "TmNotionBlockContextMenu_TurnIntoDivider"),
    ];

    private static readonly ColorItem[] _colorItems =
    [
        new(null,     "TmNotionBlockContextMenu_ColorDefault"),
        new("gray",   "TmNotionBlockContextMenu_ColorGray"),
        new("brown",  "TmNotionBlockContextMenu_ColorBrown"),
        new("orange", "TmNotionBlockContextMenu_ColorOrange"),
        new("yellow", "TmNotionBlockContextMenu_ColorYellow"),
        new("green",  "TmNotionBlockContextMenu_ColorGreen"),
        new("blue",   "TmNotionBlockContextMenu_ColorBlue"),
        new("purple", "TmNotionBlockContextMenu_ColorPurple"),
        new("pink",   "TmNotionBlockContextMenu_ColorPink"),
        new("red",    "TmNotionBlockContextMenu_ColorRed"),
    ];

    private static readonly PanelTypeItem[] _panelTypeItems =
    [
        new(CalloutVariant.Info, "TmNotionSlashMenu_ItemName_InfoPanel"),
        new(CalloutVariant.Note, "TmNotionSlashMenu_ItemName_NotePanel"),
        new(CalloutVariant.Warning, "TmNotionSlashMenu_ItemName_WarningPanel"),
        new(CalloutVariant.Error, "TmNotionSlashMenu_ItemName_ErrorPanel"),
        new(CalloutVariant.Success, "TmNotionSlashMenu_ItemName_SuccessPanel")
    ];

    private IEnumerable<TurnIntoItem> AllowedTurnIntoItems =>
        Context is null
            ? _turnIntoItems
            : _turnIntoItems.Where(i => Context.IsBlockTypeAllowed(i.Type));

    private sealed record TurnIntoItem(BlockType Type, string LabelKey);
    private sealed record ColorItem(string? Value, string LabelKey);
    private sealed record PanelTypeItem(CalloutVariant Variant, string LabelKey);
}
