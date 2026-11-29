namespace Tempo.Blazor.Components.Actions;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Icons;
using Tempo.Blazor.Components.Overlay;
using Tempo.Blazor.Helpers;

/// <summary>
/// Internal. The single "More" menu of every action surface (the F5 <c>TmMobileActionBar</c>, the F4
/// <c>TmToolbar</c> overflow): the trigger, the controlled <c>TmOverlayPanel</c>, the menu items and
/// the host contract of docs/overlays.md — close-before-invoke, <c>KeepMenuOpen</c>, first enabled item
/// focus, <c>aria-expanded</c> accurate on every close path, <c>aria-controls</c> only while the menu is
/// rendered, focus back to the trigger. Owners compose it from C# (<c>OpenComponent</c>) — a Razor tag
/// would compile to a literal element (RZ10012). The open state lives here, so an owner that stops
/// rendering the component (the bar above the mobile breakpoint, an emptied overflow) drops it with the
/// component and a stale <c>_open</c> can never reopen the menu when the surface comes back.
/// </summary>
internal sealed class ActionOverflowMenu : ComponentBase
{
    private readonly string _panelId = $"tm-aom-panel-{Guid.NewGuid():N}";
    private string _triggerId = $"tm-aom-trigger-{Guid.NewGuid():N}";
    private TmOverlayPanel? _panel;
    private ElementReference _trigger;

    /// <summary>The trigger button. A host that opened a panel from an overflowed item returns focus here.</summary>
    public ElementReference Trigger => _trigger;
    // Every item is captured (a stable frame set), the first ENABLED one is picked at focus time - a capture
    // frame added only to whichever item happens to be first crashed the diff when the menu was reordered
    // while open ("Unexpected frame type during RemoveOldFrame: ElementReferenceCapture").
    private readonly Dictionary<string, ElementReference> _itemRefs = new(StringComparer.Ordinal);
    private bool _open;
    private bool _focusFirstItemPending;
    private bool _focusTriggerAfterClose;
    private bool _triggerRendered;

    /// <summary>The overflow items, in render order.</summary>
    [Parameter] public IReadOnlyList<TmActionItem> Items { get; set; } = [];

    /// <summary>Content of the trigger button (icon, label spans).</summary>
    [Parameter] public RenderFragment? TriggerContent { get; set; }

    /// <summary>CSS class(es) of the trigger button.</summary>
    [Parameter] public string? TriggerClass { get; set; }

    /// <summary>Accessible name of the trigger when its content carries no text.</summary>
    [Parameter] public string? TriggerAriaLabel { get; set; }

    /// <summary>Native tooltip (title) of the trigger. Null renders none.</summary>
    [Parameter] public string? TriggerTitle { get; set; }

    /// <summary>The menu title (names the popover and titles the sheet).</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>CSS class of the panel surface.</summary>
    [Parameter] public string? PanelClass { get; set; }

    /// <summary>CSS class of the menu list.</summary>
    [Parameter] public string? MenuClass { get; set; }

    /// <summary>CSS class of a menu item; the danger modifier is this class plus <c>--danger</c>.</summary>
    [Parameter] public string? ItemClass { get; set; }

    /// <summary>CSS class of a menu item label.</summary>
    [Parameter] public string? LabelClass { get; set; }

    /// <summary>CSS class of the check-mark slot of a checkable item (<see cref="TmActionItem.Checked"/>).</summary>
    [Parameter] public string? CheckClass { get; set; }

    /// <summary>
    /// CSS class of a group section: consecutive items sharing a <see cref="TmActionItem.Group"/> key
    /// render inside one <c>role="group"</c> element.
    /// </summary>
    [Parameter] public string? GroupClass { get; set; }

    /// <summary>CSS class of a group's visible header. The header is <c>aria-hidden</c> — the section's
    /// name is its <c>aria-label</c> — so no presentational text sits in the menu's accessibility tree.</summary>
    [Parameter] public string? GroupLabelClass { get; set; }

    /// <summary>CSS class of the divider (<c>role="separator"</c>) between two adjacent group runs.</summary>
    [Parameter] public string? SeparatorClass { get; set; }

    /// <summary>The layout the panel presentation resolves from before its own measurement.</summary>
    [Parameter] public TmLayoutMode InitialMode { get; set; } = TmLayoutMode.Desktop;

    /// <summary>How the menu presents on a mobile viewport.</summary>
    [Parameter] public PanelPresentation MobilePresentation { get; set; } = PanelPresentation.Auto;

    /// <summary>Preferred side of the trigger the popover opens on.</summary>
    [Parameter] public OverlayPlacement Placement { get; set; } = OverlayPlacement.Bottom;

    /// <summary>Cross-axis alignment of the popover against the trigger.</summary>
    [Parameter] public OverlayAlign Align { get; set; } = OverlayAlign.Start;

    /// <summary>
    /// Closes the menu when it is open (a no-op otherwise). Use after a confirmed
    /// <see cref="TmActionItem.KeepMenuOpen"/> action; focus returns to the trigger (the flag is
    /// consumed in <c>OnAfterRenderAsync</c>, so the restore survives a sibling surface that also
    /// disposes in the same render batch and would otherwise land focus on &lt;body&gt;).
    /// </summary>
    public Task CloseAsync()
    {
        // A closed menu is a strict no-op — arming the focus restore unconditionally stole focus
        // from wherever the user was (F5 review round 2, Y2).
        if (!_open || _panel is null)
        {
            return Task.CompletedTask;
        }

        _focusTriggerAfterClose = true;
        return _panel.SetOpenAsync(false);
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Items.Count == 0)
        {
            // Nothing to offer: no trigger, no panel. The controlled panel is disposed on this
            // render without an IsOpenChanged, so the state is reset here (plain field writes).
            ResetState();
            return;
        }

        _triggerRendered = true;
        // An entry that states its reason is focusable (aria-disabled), so opening the menu to read it is worth doing: only natively disabled entries have nothing to offer.
        var allDisabled = Items.All(static item => item.Disabled && !IsReasonMode(item));

        // The trigger is a raw button: the panel gets its element as an explicit Anchor, so the
        // popover positions against it and the sheet's focus restore resolves the trigger by
        // element reference. It needs an id — TmOverlayPanel's sheet restores through Anchor.Id.
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "type", "button");
        builder.AddAttribute(2, "id", _triggerId);
        builder.AddAttribute(3, "class", TriggerClass);
        builder.AddAttribute(4, "onclick", EventCallback.Factory.Create(this, OpenAsync));
        builder.AddAttribute(5, "aria-haspopup", "menu");
        builder.AddAttribute(6, "aria-expanded", _open ? "true" : "false");
        // aria-controls only while the controlled panel exists (it renders only while open).
        if (_open) builder.AddAttribute(7, "aria-controls", _panelId);
        if (!string.IsNullOrEmpty(TriggerAriaLabel)) builder.AddAttribute(8, "aria-label", TriggerAriaLabel);
        // An overflow of nothing but disabled items has nothing to invoke.
        builder.AddAttribute(9, "disabled", allDisabled);
        if (!string.IsNullOrEmpty(TriggerTitle)) builder.AddAttribute(27, "title", TriggerTitle);
        builder.AddContent(10, TriggerContent);
        // After the attributes and content: an element-reference capture may not sit between an
        // element frame and its attributes (RenderTreeBuilder assertion).
        builder.AddElementReferenceCapture(11, reference => _trigger = reference);
        builder.CloseElement();

        builder.OpenComponent<TmOverlayPanel>(12);
        builder.AddComponentParameter(13, "Id", _panelId);
        builder.AddComponentParameter(14, "Anchor", _trigger);
        // The panel carries the surface class: without it the zero-specificity reset leaves the
        // popover transparent.
        builder.AddComponentParameter(15, "Class", PanelClass);
        builder.AddComponentParameter(16, "Role", "menu");
        builder.AddComponentParameter(17, "Title", Title);
        builder.AddComponentParameter(29, "AriaLabel", Title);
        builder.AddComponentParameter(18, "MobilePresentation", MobilePresentation);
        builder.AddComponentParameter(19, "InitialMode", InitialMode);
        builder.AddComponentParameter(20, "Placement", Placement);
        builder.AddComponentParameter(21, "Align", Align);
        // A menu can be TALLER than the viewport (the spreadsheet's tablet rows put ~18 commands and
        // three expanded lists into one "More": 1209px of panel in a 768px viewport). Flipping alone
        // cannot save that — the panel has to cap itself to the room on the resolved side and scroll,
        // otherwise every entry below the fold is painted outside the viewport with nothing to scroll
        // it into view (a real tablet dead end, phase 8 regression f25a9d47). ConstrainHeight is the
        // shared placement knob of TmOverlayPanel, so flip/shift/clamp stay overlay.js's business.
        // Sequence 28 (not 22): the controlled-open frame keeps the numbers it has always had.
        builder.AddComponentParameter(28, "ConstrainHeight", true);
        // The menu is the single owner of the open state. The panel runs CONTROLLED: every close
        // path — item select, CloseAsync, sheet Done, backdrop, swipe, Escape, outside pointer —
        // funnels through IsOpenChanged, so aria-expanded can never go stale (F5 R2-M1).
        builder.AddComponentParameter(22, "IsOpen", _open);
        builder.AddComponentParameter(23, "IsOpenChanged", EventCallback.Factory.Create<bool>(this, HandleOpenChanged));
        // OnOpened stays only for the post-open focus move (the F3 m3 contract).
        builder.AddComponentParameter(24, "OnOpened", EventCallback.Factory.Create(this, HandleOpened));
        builder.AddAttribute(25, "ChildContent", (RenderFragment)BuildMenu);
        builder.AddComponentReferenceCapture(26, value => _panel = (TmOverlayPanel)value);
        builder.CloseComponent();
    }

    private void BuildMenu(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", MenuClass);
        PruneItemRefs();

        // C3: items sharing a group key render as labelled role=group sections, adjacent runs divided
        // by role=separator. Groups and ungrouped items are SIBLINGS of the menu element (keys compare
        // — the Y9 rule), and the order is the Items order (grouping never reorders — the F5 rule).
        // The reason ids follow the item's position in Items (computed once per render; Items is never searched per entry).
        _reasonIndexes = new Dictionary<TmActionItem, int>(ReferenceEqualityComparer.Instance as IEqualityComparer<TmActionItem>);
        for (var position = 0; position < Items.Count; position++)
        {
            _reasonIndexes[Items[position]] = position;
        }

        var runs = ActionMenuRuns.Split(Items);
        for (var runIndex = 0; runIndex < runs.Count; runIndex++)
        {
            var run = runs[runIndex];
            if (runIndex > 0)
            {
                // The divider between two runs — never leading, never trailing. The key types are
                // distinct from an item's string id, and the boundary is keyed by the run's first item,
                // so a reorder while open matches the retained elements instead of moving a capture.
                const int separator = 2;
                builder.OpenElement(separator, "div");
                builder.SetKey(new SeparatorKey(ItemKey(run.Items[0])));
                builder.AddAttribute(separator + 1, "role", "separator");
                builder.AddAttribute(separator + 2, "class", SeparatorClass);
                builder.CloseElement();
            }

            if (run.Key is null || run.Label is null)
            {
                // Ungrouped or unnamed run: the items are keyed buttons, siblings of the menu element.
                foreach (var item in run.Items)
                {
                    RenderItem(builder, item);
                }

                continue;
            }

            const int group = 5;
            builder.OpenElement(group, "div");
            builder.SetKey(new GroupKey(run.Key, ItemKey(run.Items[0])));
            builder.AddAttribute(group + 1, "role", "group");
            builder.AddAttribute(group + 2, "aria-label", run.Label);
            builder.AddAttribute(group + 3, "class", GroupClass);
            // A group whose entries are ALL disabled for the SAME reason (a non-button item that is disabled as a whole) states it ONCE, under the group header: the
            // group and its entries are described by that single line instead of repeating it under every entry.
            var sharedReason = SharedReason(run.Items);
            var sharedReasonId = sharedReason is null ? null : $"{_panelId}-greason-{runIndex}";
            if (sharedReasonId is not null)
            {
                builder.AddAttribute(70, "aria-describedby", sharedReasonId);
            }

            // The visible header is decoration: the group's name is its aria-label (a heading inside
            // role=menu would be an invalid child and a stray target of the arrow navigation).
            builder.OpenElement(group + 4, "div");
            builder.AddAttribute(group + 5, "class", GroupLabelClass);
            builder.AddAttribute(group + 6, "aria-hidden", "true");
            builder.AddContent(group + 7, run.Label);
            builder.CloseElement();
            if (sharedReasonId is not null)
            {
                builder.OpenElement(71, "span");
                builder.AddAttribute(72, "id", sharedReasonId);
                builder.AddAttribute(73, "class", "tm-toolbar-more__reason tm-toolbar-more__reason--group");
                builder.AddContent(74, sharedReason);
                builder.CloseElement();
            }

            foreach (var item in run.Items)
            {
                RenderItem(builder, item, sharedReasonId);
            }

            builder.CloseElement();
        }

        builder.CloseElement();
    }

    /// <summary>One menu entry — the frame layout (loop-invariant offsets, capture last) of the flat menu.</summary>
    private void RenderItem(RenderTreeBuilder builder, TmActionItem item, string? sharedReasonId = null)
    {
        // Sequence numbers are loop-invariant: a keyed item that moves to another index (or into and
        // out of a group section) keeps its frame sequences, so the diff matches its children one to
        // one (an index-derived seq made a moved item's children look removed and re-added, which
        // throws on a capture frame). The offsets are fixed constants too — a Checked flip
        // appears/disappears only the frames of ONE item, and the element-reference capture
        // (seq + 20, ALWAYS present, last) keeps pointing at the same retained button, so a reorder
        // or a state flip while open never moves a capture (the F4 H1 crash).
        const int seq = 16;
        builder.OpenElement(seq, "button");
        builder.AddAttribute(seq + 1, "type", "button");
        builder.AddAttribute(seq + 2, "role", item.Checked is null ? "menuitem" : "menuitemcheckbox");
        if (item.Checked is not null)
        {
            builder.AddAttribute(seq + 3, "aria-checked", item.Checked == true ? "true" : item.CheckedMixed ? "mixed" : "false");
        }

        builder.AddAttribute(seq + 4, "class", item.Danger ? $"{ItemClass} {ItemClass}--danger" : ItemClass);
        // A disabled entry that states WHY stays focusable: aria-disabled instead of the native disabled (the roving order keeps it, so a
        // keyboard and a screen reader reach the reason). Activating it does nothing (InvokeAsync) and does not close the menu.
        var reasonMode = IsReasonMode(item);
        builder.AddAttribute(seq + 5, "disabled", item.Disabled && !reasonMode);
        if (reasonMode)
        {
            builder.AddAttribute(seq + 23, "aria-disabled", "true");
            builder.AddAttribute(seq + 24, "aria-describedby", sharedReasonId ?? ReasonId(item));
        }

        builder.AddAttribute(seq + 6, "data-action-id", ActionId(item));
        // seq + 21 stays before the capture and is absent when the host wrote no test id, so a
        // reorder or a state flip never moves the capture frame at seq + 20.
        if (!string.IsNullOrEmpty(item.TestId))
        {
            builder.AddAttribute(seq + 21, "data-testid", item.TestId);
        }
        // seq + 22 is the bar-owned id. It is absent when the entry itself owns data-testid, so the
        // two attributes never land on the same node.
        if (!string.IsNullOrEmpty(item.MenuTestId))
        {
            builder.AddAttribute(seq + 22, "data-menu-testid", item.MenuTestId);
        }
        builder.SetKey(ItemKey(item));
        builder.AddAttribute(seq + 7, "onclick", EventCallback.Factory.Create(this, () => InvokeAsync(item)));
        if (item.Checked is not null)
        {
            // The check-mark slot: a fixed-size box that paints the state (Check when on, Minus when
            // mixed, empty when off) and stays aria-hidden — aria-checked carries the state for AT.
            builder.OpenElement(seq + 8, "span");
            builder.AddAttribute(seq + 9, "class", CheckClass);
            builder.AddAttribute(seq + 10, "aria-hidden", "true");
            if (item.Checked == true || item.CheckedMixed)
            {
                builder.OpenComponent<TmIcon>(seq + 11);
                builder.AddAttribute(seq + 12, "Name", item.Checked == true ? IconNames.Check : IconNames.Minus);
                builder.AddAttribute(seq + 13, "Size", IconSize.Sm);
                builder.CloseComponent();
            }

            builder.CloseElement();
        }

        if (!string.IsNullOrEmpty(item.Icon))
        {
            builder.OpenComponent<TmIcon>(seq + 14);
            builder.AddAttribute(seq + 15, "Name", item.Icon);
            builder.AddAttribute(seq + 16, "Size", IconSize.Sm);
            builder.CloseComponent();
        }

        builder.OpenElement(seq + 17, "span");
        builder.AddAttribute(seq + 18, "class", LabelClass);
        builder.AddContent(seq + 19, item.Label);
        builder.CloseElement();
        if (reasonMode && sharedReasonId is null)
        {
            // The reason is both the description of the entry and a visible second line (a touch reader has no hover or focus ring to find it by).
            builder.OpenElement(seq + 25, "span");
            builder.AddAttribute(seq + 26, "id", ReasonId(item));
            builder.AddAttribute(seq + 27, "class", "tm-toolbar-more__reason");
            builder.AddContent(seq + 28, item.DisabledReason);
            builder.CloseElement();
        }

        var captureId = ActionId(item);
        builder.AddElementReferenceCapture(seq + 20, reference => _itemRefs[captureId] = reference);
        builder.CloseElement();
    }

    /// <summary>Key namespace of a group section — never equal to an item's string key (the Y9 sibling-keys rule).</summary>
    /// <remarks>Keyed by the run's first item as well, so one group split into two non-contiguous
    /// runs (e.g. [A(g1), B, C(g1)]) yields two distinct sibling keys.</remarks>
    private readonly record struct GroupKey(string Group, object First);

    /// <summary>Key namespace of a run divider — never equal to an item's string key or a group key.</summary>
    /// <remarks>Keyed by the first item's identity, not its label, so two runs whose first items share a label never collide.</remarks>
    private readonly record struct SeparatorKey(object First);

    /// <summary>Stable diff identity of an item: its Id, or the item instance when it has none.</summary>
    private static object ItemKey(TmActionItem item) => string.IsNullOrEmpty(item.Id) ? item : item.Id;

    private void PruneItemRefs()
    {
        if (_itemRefs.Count == 0) return;
        var live = new HashSet<string>(Items.Select(ActionId), StringComparer.Ordinal);
        foreach (var stale in _itemRefs.Keys.Where(key => !live.Contains(key)).ToList()) _itemRefs.Remove(stale);
    }

    private ElementReference? FirstEnabledItem()
    {
        // The initial focus skips disabled items - focus() on a disabled button is a no-op and would leave
        // focus on <body> (F5 X11).
        foreach (var item in Items)
        {
            if (!item.Disabled && _itemRefs.TryGetValue(ActionId(item), out var reference)) return reference;
        }

        return null;
    }

    private static bool IsReasonMode(TmActionItem item) => item.Disabled && !string.IsNullOrWhiteSpace(item.DisabledReason);

    // Unique per panel and item position; never the action id (it may hold spaces, and aria-describedby is a space-separated id list).
    private string ReasonId(TmActionItem item) => $"{_panelId}-reason-{(_reasonIndexes.TryGetValue(item, out var position) ? position : 0)}";

    private Dictionary<TmActionItem, int> _reasonIndexes = new();

    /// <summary>The one reason every entry of a run states, or null when an entry states none or they differ.</summary>
    private static string? SharedReason(IReadOnlyList<TmActionItem> items)
        => items.Count > 1 && items.All(IsReasonMode) && items.Select(static item => item.DisabledReason).Distinct(StringComparer.Ordinal).Count() == 1
            ? items[0].DisabledReason
            : null;

    internal static string ActionId(TmActionItem item) => string.IsNullOrEmpty(item.Id) ? item.Label : item.Id;

    private void OpenAsync() => _open = true;

    private async Task InvokeAsync(TmActionItem item)
    {
        // Default (KeepMenuOpen=false): close first — the sheet pops down and focus returns to the
        // trigger before the action runs, so the action runs with no menu bookkeeping behind it.
        // KeepMenuOpen=true is for actions that open another surface: the menu stays, the surface
        // promotes AFTER it and always paints above it (top-layer order = open order,
        // docs/overlays.md rule 8), and closing the surface returns focus to this item.
        // An aria-disabled entry (a disabled action with a reason) is focusable and activatable by the keyboard: it does nothing and the
        // menu stays open, so the reader can read why. A natively disabled entry never gets here.
        if (item.Disabled)
        {
            return;
        }

        if (!item.KeepMenuOpen && _panel is not null)
        {
            // The light popover close does not restore focus (overlay.js close() leaves it wherever
            // the destroyed menu had it — often <body>), so the menu restores it itself: the flag is
            // consumed in OnAfterRenderAsync, the TmDropdown.SelectItemAsync pattern (F5 X5).
            _focusTriggerAfterClose = true;
            await _panel.CloseAsync();
            // Force the close re-render NOW and let it complete before the action runs — the focus
            // restore to the trigger lands inside OnAfterRenderAsync, so an action that moves focus
            // elsewhere wins deterministically instead of racing a late restore (F5 Y8).
            StateHasChanged();
            await Task.Yield();
        }

        if (!item.Disabled)
        {
            await item.OnClick.InvokeAsync();
        }
    }

    private void ResetState()
    {
        _open = false;
        _focusFirstItemPending = false;
        _focusTriggerAfterClose = false;
        _triggerRendered = false;
    }

    /// <summary>Fires once per open, after the panel is actually displayed.</summary>
    private void HandleOpened() => _focusFirstItemPending = true;

    private void HandleOpenChanged(bool open)
    {
        _open = open;
        if (!open)
        {
            _focusFirstItemPending = false;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The HTML id follows the captured element reference, so a caller that reads the button's
        // id and a caller that focuses the reference name the same element.
        if (_trigger.Id is { Length: > 0 } triggerId && triggerId != _triggerId)
        {
            _triggerId = triggerId;
            StateHasChanged();
        }

        if (_focusFirstItemPending)
        {
            _focusFirstItemPending = false;
            try
            {
                if (FirstEnabledItem() is { } first) await first.FocusAsync();
            }
            catch (Exception ex) when (ex is InvalidOperationException or JSException)
            {
                // The menu closed before the focus move (fast Escape) or the element left the DOM —
                // focus() then throws JSException "Unable to focus an invalid element" (a real
                // browser; bUnit throws InvalidOperationException with no JSRuntime). Best-effort.
            }
        }

        if (_focusTriggerAfterClose)
        {
            _focusTriggerAfterClose = false;
            if (!_triggerRendered)
            {
                // The trigger left the DOM before the restore could run — drop the flag instead of
                // stealing focus later, whenever the trigger happens to come back.
                return;
            }

            try
            {
                await _trigger.FocusAsync(preventScroll: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JSException)
            {
                // The trigger left the DOM before the focus move: nothing to focus.
            }
        }
    }
}
