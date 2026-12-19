# Overlays: popover vs sheet vs modal

Three primitives cover every floating surface. Pick by **what the user is doing**, not by
component:

| Surface | Primitive | When |
|---------|-----------|------|
| Anchored panel — menu, dropdown, popup calendar, picker | `TmOverlayPanel` (`MobilePresentation`) | The content belongs to a trigger: it opens next to it, closes on Escape/outside, and returns focus to the trigger. |
| Blocking decision or form | `TmModal` / `TmDialog` (`MobilePresentation`) | The page must not be used until the user decides; the rest goes inert. |
| Revealed set of options / actions at the bottom of the screen | `TmDrawer Position=Bottom` | A host wants a sheet directly (snap points, swipe gestures) or a panel chooses it as its mobile presentation. |

A fourth case — inline disclosure (accordion, expanding section) — is not an overlay at all;
do not reach for a floating primitive.

## Where attributes land (`TmModal` / `TmDialog`)

`role="dialog"` (or `alertdialog`) lives on the **`TmFocusScope` root**, not on the overlay.
The overlay is the top-layer `popover="manual"` scrim. Two splat bags, because one root cannot
own both:

| Parameter | Lands on | Notes |
|-----------|----------|-------|
| `Class` | overlay (`.tm-modal-overlay`) | Additional CSS classes on the overlay. A class on the dialog root goes through `DialogAttributes["class"]`. |
| `AdditionalAttributes` (unmatched) | overlay (`.tm-modal-overlay`) | Unchanged from 2.16. `data-testid`, host `id`, unmatched `aria-*` stay here. They are **not** routed onto `role=dialog`. |
| `DialogAttributes` | `TmFocusScope` root | Additive (2.17.0). Reserved keys are dropped case-insensitively and a warning is logged so the scope keeps owning dialog semantics: `role`, `aria-modal`, `tabindex`, `aria-labelledby`, `aria-describedby`, `aria-busy`, `data-restore-target`, `data-restore-focus`, `data-initial-focus`, `data-initial-focus-selector`, `data-tm-focus-trap-active`. A host `class` is **appended**; `id` and `data-testid` **override**. |
| `AriaLabelledBy` | scope `aria-labelledby` | Null/whitespace keeps the generated title id. The overflowing scroll region uses the host id when set, else the generated title id when `Title` is set, else nameless — never the scope fallback (`EffectiveAriaLabelledBy`), which would dangle `_titleId` on an untitled overlay (2.19.1, `BF-2.19.1-UPSTREAM-API` 3a). |
| `AriaDescribedBy` | scope `aria-describedby` | On `TmDialog` forwarded **verbatim** (no auto-describe of `Message`). On `TmModal` joined with the subtitle id when both exist (host id first). Null/whitespace contributes nothing. |

Unused, these parameters leave the 2.16 DOM byte-identical. `tabindex=-1` and
`data-tm-focus-trap-active` still appear only after promote (`PromotedScopeGate` →
`TmFocusScope.Active`); that is a focus gate, not an ARIA rewrite. Overlay owners
opt into hidden `ExposeSemanticsWhileGated` so `role` / `aria-modal` / labelledby /
describedby paint on the first render (including SSR) while the trap is still gated
(2.19.0, `DIALOG-ARIA-FIRST-RENDER`). A bare inactive `TmFocusScope` does not.

## TmDialog / TmModal / TmDrawer parity (`BF-2.17-UPSTREAM-API`, drawer 2.19.0)

| Parameter | `TmDialog` | `TmModal` | `TmDrawer` |
|-----------|------------|-----------|------------|
| `AriaLabelledBy` | yes (2.17.0) | yes (2.17.0) | generated title id |
| `AriaDescribedBy` | yes, verbatim (2.17.0) | yes, joined with subtitle id | yes, verbatim (2.19.0) |
| `DialogAttributes` | yes (2.17.0) | yes (2.17.0) | — (`AdditionalAttributes` on the scope) |
| `AdditionalAttributes` target | overlay | overlay | focus-scope root |
| `InitialFocusTargetId` | yes (2.17.0, §13) | yes | yes (2.19.0) |
| `InitialFocusSelector` | yes (2.17.0, §13) | yes | yes |
| `RestoreFocus` | yes (2.17.0, §13; `true`) | yes (`true`) | yes (2.19.0; default `true`) |
| `RestoreFocusTargetId` | yes (IDREFS, 2.19.0) | yes (IDREFS, 2.19.0) | yes (IDREFS, 2.19.0) |
| `OnFocusRestored` | yes (2.17.0) | yes (2.17.0) | yes (2.19.0) |
| `DialogRole` | yes (2.17.0, §13; null keeps `IsDangerous ? alertdialog : dialog`) | yes (`dialog`) | `dialog` |
| `CloseOnOverlayClick` default | `false` | `true` | `true` |

`TmDrawer.RestoreFocus` default `true` is additive (2.19.0, `BF-2.19-UPSTREAM-API` §4). `false` stamps `data-restore-focus="false"` on modal **and** inline non-modal drawers.

Overflowing overlay bodies (`syncScrollRegion`) take their accessible name from the same host name the dialog already has — no `ScrollRegionLabelledBy` / `ScrollRegionAriaLabel` (2.19.1, `BF-2.19.1-UPSTREAM-API` 3a). `TmDrawer` with `HeaderContent` (built-in title id not rendered) forwards unmatched host `aria-labelledby` (trimmed, verbatim, multiple ids stay a list) or, if that is absent, unmatched `aria-label`, then `AriaLabel`, as `syncScrollRegion` argument 3. Precedence: host `aria-labelledby` > host `aria-label` > `AriaLabel`. Without `HeaderContent`, a `Title` still names the region by `_titleId`, and `AriaLabel` is forwarded only when that labelledby is null. Same rule for `Modal=true`. `TmModal` / `TmDialog` use `RegionLabelledBy` (`AriaLabelledBy` when set, else `_titleId` when `Title` is set, else nameless) in attach, the update comparison, and `UpdateLabelAsync`. Parameter changes re-sync. Never put `aria-label` on the region from the built-in title path.

`OnFocusRestored` fires **once per close**, after the trap has deactivated (and restored
focus when `RestoreFocus` is true). It still fires when `RestoreFocus` is `false`
(`TmDrawer` / `TmModal` / `TmDialog` parity), so a host that owns restore can place
focus from this callback. It is **not**
raised when the trap never activated — for example the overlay closed before promote
flipped `ScopeActive`. A scope closed before activation still restores focus silently
(2.19.2, `FOCUS-TRAP-PREACTIVATION-RESTORE`, `BF-2.19.2-UPSTREAM-API` 5a):
`deactivate(id, element, restoreTarget)` restores `RestoreFocusTarget` /
`RestoreFocusTargetId` / the noted opener even though `traps.get(id)` is missing;
only `OnDeactivated` / `OnFocusRestored` are not raised. Bare `deactivate(id)`
(racing cleanup) still restores nothing. Focus on `<html>` (`document.documentElement`)
now counts as lost on every close (2.19.2, shared `isFocusLost`). Escape is the trap's document listener, not `overlay.js`. A gated
owner (`NoteOpenerOnMount` + `CloseOnEscape`) arms a **pending** document listener in
the same JS call as the mount note (`noteReturnTarget(id, handler, element)`) so Escape is not
lost during the Server ≥2 RTT before `ScopeActive` / `activate()`; `activate(id)` and
`deactivate(id, element)` consume it. That is every gated owner (TmDialog, TmModal, TmDrawer,
TmLightbox, TmCommandPalette, TmKeyboardShortcutsHelp). A later pending outranks an
active non-modal trap. `TmDialog`
and `TmModal` raise `ShowChanged(false)` only on dismissal (× / overlay / Escape / Cancel /
swipe), before `OnClose` / `OnResult(false)` / `OnPromptResult(null)`. OK and Prompt submit
never raise it; Tempo never raises `ShowChanged(true)` and never assigns `Show`. Overlay-click defaults are
unchanged (dialog `false`, modal `true`). Overlay clicks land on `.tm-modal-overlay`
because the container is `pointer-events: none` and the panel is `pointer-events: auto`;
a fullscreen presentation has no dimmed backdrop (overlay `padding: 0`, panel fills the
viewport).

### Focus restore across layers (2.17.0, §13; pre-activation 2.19.2)

Two layered-close behaviours live in `tm-focus-trap.js` `restoreFocus`/`deactivate`.
They apply on the **activated** path and on a **pre-activation** close
(`FOCUS-TRAP-PREACTIVATION-RESTORE`, 2.19.2) — `deactivate(id, element)` builds a
never-registered pseudo-trap and reuses the same helpers:

- **Nested `RestoreFocus=false`.** A *modal* layer closed with `RestoreFocus=false` over a
  modal (or a modal drawer) no longer strands focus on `<body>` (or on a dying element):
  the close hands focus to the **remaining top modal trap** — its last-focused element,
  else its first tab stop, else its root. The hand-off fires only when the CLOSING trap
  is modal: a non-modal surface (an inline drawer/sheet) closed with `RestoreFocus=false`
  keeps the old "nothing" behaviour even over a modal. A focus the app placed on a live
  element outside the closing layer is never stolen (the same rule the plain restore
  guard applies), and a close with no modal underneath keeps the old "nothing" behaviour.
  The hand-off is one helper used by both the activated and the pre-activation path (4a).
- **Late `RestoreFocusTargetId`.** The value is HTML **IDREFS** (ASCII whitespace
  split `/[ \t\n\f\r]+/` then `filter(Boolean)` — no trim; 2.19.0 additive semantic
  of the existing `string?`). Per id the module tries `getElementById` then
  `[data-tm-id]`, skips missing / disconnected / inside the closing scope / disabled /
  not focusable (`focus()` that does not move `document.activeElement`), and the first
  live id wins. `ElementReference RestoreFocusTarget`
  is tried first. When none of the ids resolve at `deactivate` (a context-menu row
  re-rendered only after the layer closes), the module re-resolves the **list** once
  after the unmount inside a **bounded settle window** (a microtask, then at most
  ~2 animation frames, never longer than ~100 ms — no unbounded polling; **not**
  BeautyFans `refocusUntilSettled` ~2 s). A target that appears wins over the opener;
  otherwise the opener → body fallback applies. The late resolve never steals a focus
  that moved to a live element during the window. On the **activated** path
  `deactivate()` returns the settle promise, so `OnFocusRestored` / `OnDeactivated`
  fire only after the (late) restore completed. On the **pre-activation** path
  `deactivate` also returns `scheduleLateRestore` (3a), but those callbacks stay
  silent (5a). A former single-id that contained a space is now a list.

Tab wrap is a **document-capture** listener (`FOCUS-TRAP-TAB-DOCUMENT-CAPTURE`, 2.19.0)
so Tab with focus on `<body>` (or any node outside every active trap) still cycles into
the **topmost** modal trap (highest seq among modal traps including pending, same rule
as Escape). The element keydown remains as the in-scope wrap. A non-descendant popover
counts as outside the trap. Inner widget Tab handlers at first/last stop are
pre-empted by document capture only for out-of-scope focus; in-scope they still
see the event unless the element wrap claims it.

Since 2.19.1 (`FOCUS-TRAP-ROOT-TAB-WRAP`) the **element** handler also wraps when
focus sits on the trap root itself (`.tm-focus-scope[tabindex=-1]`, including after
`parkBusyFocus`): Tab → first stop, Shift+Tab → last, empty list stays on the root.
Document-capture still returns when `element.contains(active)` (contains includes
self) — teaching capture to wrap from the root would double-wrap with the element
handler. Assert trap-root wrap by dispatching keydown on the trap element (or a
real Playwright `Keyboard.PressAsync`); a synthetic keydown on `document` never
reaches this branch.

Fáze 4 measured that Tempo does **not** reparent a nested `TmOverlayPanel`:
`showPopover()` paints it in the top layer while it stays a descendant of the
modal trap, so `element.contains(active)` already treats the popup as inside.
A second nested panel (filter popover → DatePicker, or a composed submenu of
two `TmPopover`s) is still a descendant — no `ownedPopovers` / `data-tm-owner`
API. BeautyFans `ownedPopovers` (`aria-controls` / `popovertarget`) stay host
shims — adding an ownership helper without a reparented RED would be a new
public contract the 2.17 decision forbids. Guards:
`overlay-lifecycle.test.mjs` (two-layer Escape / outside pointerdown /
`suppressNextOverlayClick`), `tm-top-layer.test.mjs` (promote order with pins),
`OverlayNestedTwoLevelsInModalE2ETests`.

## Overlay Busy (2.19.0, `OVERLAY-BUSY-CONTRACT`)

Additive `[Parameter] bool Busy` (default `false`) on `TmDialog`, `TmModal` and
`TmDrawer`. The host still drops `Show` / `IsOpen`; Tempo does not announce —
put a `role=status` / `aria-live` region inside. `Busy=true` stamps
`aria-busy="true"` on the **trap root** (including while gated). `Busy=false`
**omits** the attribute (never `"false"`). An inner `aria-busy` does not swallow
Escape — the trap reads the trap root only. `TmFocusScope.AriaBusy` is
overlay-owned plumbing (`[EditorBrowsable(Never)]`); hosts set `Busy`.

One C# choke point per overlay: the first line is `if (Busy) { snap-back; return; }`.
Escape, overlay click, swipe, the built-in close button and default-footer
Cancel no-op. Default-footer OK is `IsLoading` and `OnOkClick` also returns
while Busy (so Prompt Enter cannot submit). Swipe still goes through
`RequestCloseAsync("swipe")` / `Close` and honours `CloseOnOverlayClick`.
`TmFocusScope` owns `aria-busy` even when `Busy=false` (written after the
attribute splat). `TmDialog` / `TmModal` drop a host `DialogAttributes["aria-busy"]`
and warn. JS live Escape claims a trap-root `aria-busy="true"` after ownership
and never `invokeMethodAsync`. Pending Escape (armed at
`noteReturnTarget(id, handler)` before the trap root exists) resolves a
**gated** busy root at **keydown**
(`[role=dialog|alertdialog][aria-busy=true]:not([data-tm-focus-trap-active])`)
and must not replay after un-busy; an already-active busy trap does not steal
that pending listener.

### Host guidance

Bind `Busy="_saving"` and start the save from the OK handler (or a host
"Finish saving" in `FooterContent`). Custom footer buttons, `FooterContent`,
and `CloseButtonAdditionalAttributes` stay host-owned — Tempo only disables
the built-in close and default-footer Cancel/OK. Focus parks on the trap
root after the Busy render when the focused control is (or becomes)
disabled, or when focus has already fallen to `<body>` and this trap is
the innermost connected one; `true→false` does **not** restore
(`OVERLAY-BUSY-CONTRACT` option 2c, 2.19.1 — no `releaseBusyFocus`) — after
un-busy, focus stays on the trap root and Tab/Shift+Tab from there
moves to the first / last tab stop and stays inside the trap
(`FOCUS-TRAP-ROOT-TAB-WRAP`).
Unlock on error (`_saving = false`) so
Escape/close work again. A live region inside
the busy root may be deferred by the busy tree — announce after un-busy,
or name the overlay with `AriaDescribedBy`.

```razor
<TmModal Show="_open" Busy="_saving" OnOk="SaveAsync">
    <div role="status" aria-live="polite">@_status</div>
</TmModal>
```

```csharp
private async Task SaveAsync()
{
    _saving = true;
    try
    {
        await SaveToServerAsync();
        _status = "Saved";
    }
    finally
    {
        _saving = false;
    }
}
```

## The anchored panel

`TmOverlayPanel` is the single positioning engine for anchored surfaces:
`popover="manual"` puts the panel in the browser top layer (no ancestor `overflow`/`transform`
can clip it), and `overlay.js` measures, flips, clamps and re-places it on scroll, resize and
`visualViewport` changes (an on-screen keyboard opening flips a panel into view instead of
letting it open under the keyboard). Escape and outside pointerdown dismiss it and restore
focus to the anchor.

### Mobile presentation

Anchored panels carry `MobilePresentation` (`PanelPresentation`):

- `Popover` — **the `TmOverlayPanel` default**: the anchored popover at every width.
- `Auto` — a content-height **bottom sheet** on a mobile viewport, the anchored
  popover otherwise. The choice resolves from the **viewport** (the `TmLayoutScopes.Viewport`
  cascade or the internal probe), because the sheet is positioned against the viewport; the
  popover's *size* still follows the **trigger's container**. With no viewport scope the
  popover/sheet stays **unmounted** until the first probe measurement or a 200 ms fallback
  to `InitialMode`, so Auto never flashes the guessed presentation
  (`OVERLAY-AUTO-NO-POPOVER-FLASH`). `IsSheetChanged` still reports `InitialMode` from the
  first parameter set, then the probe as a change. `TmDropdown` and `TmPopover` keep
  `Auto` as their wrapper default; the column picker, the date/time pickers (including
  `TmTimePicker` Popup/Auto since 2.13.0) and — since F11 —
  the deliberate `TmContextMenu` / `TmSplitButton` / `TmNotificationBell` opt-ins
  (`MobilePresentation="Auto"`, sheet title from `SheetTitle` or a per-component localized
  default) opt into `Auto` explicitly.
- `Sheet` — forced, renders without measurement (testable in bUnit without a DOM).

**A surface whose anchor keeps focus never presents as a sheet.** A typeahead
(`TmEntityPicker`, `TmQueryInput`), a caret menu (the Notion mention/AI menus) or an inline
toolbar owns the user's keystrokes; a modal sheet moves focus to its header and the typing is
lost. Those consumers stay on the `Popover` default — enforced by a source sweep in
`TmOverlayPanelDefaultPresentationTests`. If a combobox ever wants a sheet, it needs a
search-in-sheet design: the input moves into the sheet header and is autofocused there.

> **F4 decision — toolbar overflow menus.** The core `TmToolbar` is an *action* toolbar: its "More"
> menu holds commands (Export, Delete, …) and the toolbar owns no text selection, so its menu
> follows the F3 default and is `Auto` — a bottom sheet on a phone-sized viewport
> (`TmToolbar.OverflowPresentation="Auto"`). An **editor or formatting toolbar** is different:
> the user's text selection lives in the surface the toolbar belongs to, and a modal sheet moves
> focus to its header, collapsing the selection and any half-typed formatting command. Such a host
> sets `OverflowPresentation="Popover"` — or, if it genuinely needs the sheet, restores the
> selection when the sheet closes. `TmToolbar` cannot tell the two apart, so the choice is
> explicit and documented here rather than guessed.

In sheet mode the panel **composes `TmDrawer Position=Bottom`** (content height, `Modal`) — it
never copies sheet, gesture or focus logic. The sheet header shows `Title` (fall back:
`AriaLabel`, then a localized generic "Menu") and a **Done** action (`Tm_Done`) that closes
without selecting; a consumer mid-task can keep Done disabled through
`TmOverlayPanel.SheetDoneEnabled` — the date-range picker disables it until BOTH dates are
picked, while Escape, the backdrop click and the swipe keep closing with the partial selection
(cancel semantics). A panel whose body carries its own Apply / Cancel footer passes `ShowSheetDone="false"` (additive, default `true`) so the sheet has ONE set of
actions - the title stays and Escape, the backdrop and the swipe still close (DocumentEditor link and image insert sheets, decision `DE-SHEET-SINGLE-CONFIRM`). With Done off: give the
sheet a title (it is the header's only content), pass `SheetInitialFocusSelector` (the initial focus falls to the first focusable element, which was Done), and know that
`SheetDoneEnabled` and `OnSheetDone` are inert. A sheet's Escape now raises `OnDismissed("escape")` BEFORE the close (the same reason the popover reports), so a consumer can restore
focus while the sheet still holds it; `TmDrawer.OnEscape` (additive) is the hook: bound, the consumer closes the drawer itself. Additive `OnSheetDone` (2.13.0) fires only from the header Done, so a picker
in OnConfirm mode can commit a draft from Done and discard it from backdrop/swipe/Escape;
unbound Done still closes and does not raise `OnDismissed`. The sheet renders **in place** — a sheet opened inside a `TmModal` stays in
the modal's DOM, stacks above the modal content, and nests inside the modal's focus trap — and
its root is **promoted to the browser top layer** (`popover="manual"` + `showPopover`), so an
ancestor stacking context (a sticky `TmTopBar` under `TmBottomNavigation`, a transformed host)
can neither confine nor cover it. The DOM order is untouched, so the nested trap and the Escape
order are unchanged. `ChildContent` wraps in `.tm-overlay-panel-sheet__content`, which carries
`Role` (never `dialog` — that role stays on the drawer's focus-scope root), `Id`, host `Class`
and `AdditionalAttributes`, so menu/listbox ownership (axe `aria-required-parent`) and
`aria-controls` targets survive the popover→sheet switch; menus and listboxes get their initial
focus on the first `menuitem`/`option`, not on Done. Consumer popover chrome (border / radius /
  shadow / min-width) is scoped to `.tm-overlay-panel.<class>` so the same host `Class` on the
  sheet content does not paint a floating-panel surface onto the drawer.

`TmDropdown` and `TmPopover` forward `MobilePresentation`, `LayoutMode`, `InitialMode` and
`ResolvedLayoutChanged`; the dropdown titles its sheet with the trigger text. Anchoring options
(`Placement`, `Align`, `Offset`, `MatchAnchorWidth`, …) apply to the popover only.

### `IsSheetChanged`: one answer to "sheet or popover?"

`TmOverlayPanel.IsSheet` is the core's answer (`MobilePresentation` + the forced `LayoutMode` or the viewport scope or the probe).
`ResolvedLayoutChanged` reports the resolved LAYOUT and never the first resolution, so a wrapper that renders different chrome for a
sheet (the document editor's floating frame drops its own header, because the sheet brings one) used to read the cascading viewport scope
and the forced layout itself. `IsSheetChanged` (`EventCallback<bool>`, 2.14.0) closes that gap. The FIRST answer is reported from the panel's first
parameter set: a forced `LayoutMode`, a viewport scope or `InitialMode` resolves at once; an `Auto` panel with no scope reports the `InitialMode`
answer first and the viewport probe's measurement afterwards, as a change. It is reported again whenever the resolved presentation flips (a layout
change, a `MobilePresentation` change), never twice for the same value. It is a notification, not a binding - never pair it with `MobilePresentation`
or `LayoutMode` in a two-way bind. A wrapper renders from the reported value and derives nothing; it still passes an explicit `Anchor`, because
without one the panel anchors to its previous element sibling, which is the viewport probe whenever the page has no viewport scope.

### Virtual keyboard: `tm-visual-viewport.js` and `TmModal.TrackVirtualKeyboard`

An on-screen keyboard shrinks `window.visualViewport` while the layout viewport stays put, so anything pinned to the layout viewport (a
fullscreen dialog's footer, a bounded editor's status bar) ends up under the keyboard. The core module `js/tm-visual-viewport.js`
(`attach(element, { id, property?, minInset?, openAttribute?, relativeTo? })` / `detach(id)` / `computeInset(...)`) measures how far the keyboard reaches into the TRACKED ELEMENT
(its bottom edge below the visual viewport's bottom; an element that ends above the keyboard gets 0) and writes it, rAF-coalesced, as the custom
property `--tm-visual-viewport-inset-block-end` (a length written inline on the element; `tokens.css` declares the `0px` default on `:root`) plus a
`data-tm-keyboard-open` marker while a keyboard is assumed (a raw shrink under 80 px is browser chrome; a pinch zoom keeps the last reading). Trackers
are keyed by the owner's string id, so `detach(id)` works after Blazor removed the node, a disconnected element self-detaches on its next tick, and
attach is idempotent per id. `options.property` lets another consumer reuse it with its own knob, `options.minInset` overrides the 80 px chrome threshold and `options.openAttribute` renames the marker (`false` or `''` writes none), and `options.relativeTo` is `'element'` (default, the element-relative gap above) or `'viewport'` (the raw keyboard height, independent of where the element sits) - use `'viewport'` when the tracked element is itself the sticky element the property moves, because an element-relative gap would then feed back into its own measurement (the composer's knob lifts the composer, which would change the next reading); the defaults are the behaviour above. The AI composer (`TmAiComposer.TrackVirtualKeyboard`) is the third consumer: its `ai-composer.js` imports this module by rewriting the `/_content/Tempo.Blazor.AI/` folder of its own URL to `/_content/Tempo.Blazor/` with `--tm-ai-composer-keyboard-inset`, `minInset: 120`, `relativeTo: 'viewport'` and the same marker, so there is ONE tracker implementation (decision `VISUAL-VIEWPORT-ONE-TRACKER`); a host must serve `_content/Tempo.Blazor/js/` and a CSP hash must list `tm-visual-viewport.js` for it. From C# use the public (advanced)
`VisualViewportInterop`: one instance per owner, `AttachAsync` returns `false` when the tracker could not be attached (latch instead of
retrying every render), an attach that finishes after a detach or a dispose detaches itself.

`TmModal.TrackVirtualKeyboard` (default `false`) attaches it to the open overlay of a fullscreen or centred-dialog presentation: the overlay pads
itself by the gap (a tall centred dialog is capped by the padded box), so the footer stays visible. A bottom-sheet presentation IGNORES the
parameter: it already lifts through `tm-sheet.js` (`--tm-sheet-keyboard`), and a second tracker would lift it twice; the tracker follows a layout
flip (dialog <-> sheet). The document editor opts its version and compare dialogs in and attaches the same module to a bounded phone frame.

### The action-surface overflow menu (F5)

`TmMobileActionBar` and the F4 `TmToolbar` overflow share ONE menu host (the internal
`ActionOverflowMenu`, opened from C# because a Razor tag cannot bind an internal component) and
open their "More" menu through `TmOverlayPanel` — the anchored popover on a desktop viewport, the shared
bottom sheet on a mobile one. The host contract every action surface must honour:

- The trigger is a real element passed as the panel's explicit `Anchor` (never a virtual
  anchor), carries `aria-haspopup="menu"`, `aria-expanded` and `aria-controls` pointing at the
  panel's stable `Id`, and the menu renders `role="menu"` / `role="menuitem"`.
- **The panel stays inside the viewport, always.** The menu runs with `Flip` + `Shift` + the
  `ConstrainHeight` knob of `TmOverlayPanel`: it flips to the other side of its trigger when the
  preferred side has no room, is clamped along both axes, and — when it is taller than the room on
  the resolved side (a toolbar can put twenty commands and three expanded lists into one "More":
  1209 px of panel in a 768 px tablet viewport) — caps its own height to that room and scrolls
  internally. Never let a menu paint entries outside the viewport: a top-layer panel has no page
  scroll to rescue them, so every entry below the fold is simply unreachable by touch
  (`tests/Tempo.Blazor.E2E/SpreadsheetPhase8OverflowE2ETests.cs` pins the tablet case, and
  `TmToolbarOverflowTests.MoreMenu_AsksThePanelToStayInsideTheViewport` the options).
- The initial focus moves to the first **enabled** menuitem (never a disabled one — `focus()`
  on a disabled button is a no-op and would leave focus on `<body>`); "enabled" here means
  neither native `disabled` nor `aria-disabled="true"` — an item that is only `aria-disabled`
  keeps its roving place but is skipped as the OPENING focus, and a menu whose every item is
  `aria-disabled` falls back to its first item. When every overflow item
  is disabled, the trigger renders disabled instead of opening an inert menu. A menu that OPENED
  while its anchor was scrolled out of the viewport is parked `visibility:hidden` and the first
  `focus()` no-ops — overlay.js reports the panel's first real visibility once per open (only
  when focus is free — nowhere, or still on the anchor trigger — and stamped with the open's
  sequence, so a report of an earlier open that lands after a close-and-reopen is dropped) and
  `TmOverlayPanel` re-raises `OnOpened`, so the pending initial focus lands when the anchor
  scrolls back into view.
- The default invocation closes the menu **before** running the action, and focus returns to
  the trigger on every close path — Escape, outside pointer, Done and selection — in the
  popover presentation too (a light popover close does not restore focus by itself; the
  surface restores it, the `TmDropdown.SelectItemAsync` pattern).
- The menu **keyboard** belongs to the panel, not to each host: `TmOverlayPanel` attaches
  `tm-menu-nav.js` to every `Role="menu"` panel (the popover element or the sheet's content
  wrapper) once per open — ArrowDown/ArrowUp rove through the enabled items and wrap, Home/End
  jump to the ends, typeahead focuses the next label that starts with the typed characters
  (diacritics and case ignored), and the focused item is the only tab stop. Native `disabled`
  and hidden items are skipped everywhere; an `aria-disabled="true"` item stays in the roving
  order (a screen reader can land on it and hear its `aria-describedby` explanation) but the
  initial focus still prefers a fully enabled item. Enter/Space stay with the native
  `<button>` (one activation per press) and
  Escape stays with the overlay. `TmDropdown`, `TmSplitButton`, `TmContextMenu` and both
  overflow menus get it from the one owner of the role.
- `KeepMenuOpen="true"` is for actions that open another surface (a confirm dialog): the menu
  stays, the surface promotes *after* it (rule 8), and the host closes the menu afterwards
  through `CloseMoreAsync()` — focus then returns to the trigger.

### An in-flow panel that shares Escape with its content

A docked `TmSidePanel` leaves Escape alone unless the host opts in with `CloseOnEscape`. The
scheduler does. Its listener is the focus trap's document bubble listener, which runs after the
target's own handler and returns when `event.tmEscapeHandled` is set. The scheduler marks that
flag in the capture phase (`TempoBlazor.Scheduler.claimEscape`) only while a detail is open and
the key target is inside its panel, then closes the detail itself. With no detail open the flag
stays unset and the same key closes the panel. The listener is removed on dispose
(`releaseEscape`). A host that shares one Escape key the same way marks the in-flight event; it
does not add a second document listener.

### Modality of dialog popups

A `Role="dialog"` popup that must trap focus (calendar popups) passes
`TrapFocus="true"`: the `TmFocusScope` **is** the panel root, so Tab cycles inside, the
background goes inert, and `aria-modal="true"` is enforced by a real trap rather than promised
without one. Escape stays with `overlay.js`, which restores focus to the anchor. The trap
activates only after the popover has been shown, so the initial-focus move can never land on
`<body>`. Popups that must stay light (menus, suggestion lists) leave it off.

**`data-tm-focus-trap-active` is a diagnostic lifecycle marker.** `tm-focus-trap.js`
stamps it on the trap root when `activate()` ran for that element and removes it on
`deactivate()`. It means **"this trap is active"** — nothing more. It does NOT mean
"Escape is armed" or "Escape will close this surface": the document-level Escape
listener exists only when the trap was created with `closeOnEscape` AND an escape
handler, and whether a particular Escape is consumed further depends on modal
ownership and focus ownership at the moment the key lands. E2E specs may wait on the
marker to know the lazily-imported module has activated a specific element (scope it
to the surface under test, e.g.
`.tm-notion-ctx-panel[data-tm-focus-trap-active], [data-tm-focus-trap-active] .tm-notion-ctx-panel`),
but a test must not read the marker as a promise about what a subsequent Escape does.

### Overlay inside a modal

A `TmOverlayPanel` opened from inside `TmModal` / `TmDialog` (date picker, MultiSelect,
filterable dropdown, entity picker, menus) is still a **child of the modal tree**.
`overlay.js` → `tm-top-layer.promote()` calls `showPopover()` so the panel paints
above the modal chrome and escapes the modal's `overflow`/`transform`; it does
**not** move the node. Consequences:

- Nested `:popover-open` works (the InvalidStateError BeautyFans hit on a fieldset
  host is not Tempo's DOM). Guard: `/overlay` `overlay-modal-multiselect` and
  `overlay-panel-modal`.
- Tab / `focusWithin` / inert walk use `element.contains`. A descendant popup is
  inside; a sibling toast is not (it is `data-tm-inert-exempt`).
- One Escape peels one layer: `overlay.js` swallows the panel's key so the modal
  stays (`Overlay_Escape_InModal_ClosesPanelButNotModal`).
- An outside primary-button pointerdown that dismisses the popup also arms a
  one-shot click suppressor (`suppressNextOverlayClick` in `overlay.js`), tied
  to that gesture's `pointerId`. The same gesture's bubbling `click` would
  otherwise hit `.tm-modal-overlay` (`TmModal` default `CloseOnOverlayClick=true`)
  and close the host too. The suppressor eats only a click on the dimmed overlay,
  not a click inside `.tm-modal-container`. It disarms on that click, on
  `pointercancel` for the same pointer, on the next capture `pointerdown` (a new
  gesture), and one task after `pointerup` (the click dispatches first); a 1 s
  timeout is only a backstop for a long-press whose click still arrives through
  the pointerup path. Re-arming resets that window. `TmDialog` defaults
  `CloseOnOverlayClick` to false, so the dual-close gesture is a TmModal
  contract. Guard: `OverlayInModalMatrixE2ETests` dimmed `(8,8)` and the
  overlay-lifecycle node test.
- `TmSelect` is a native `<select>`, not an OverlayPanel — a host that replaces it
  with a custom listbox owns that popup.
- Do not invent `data-tm-owner` / `ownedPopovers` unless a future promote path
  actually reparents. Record that API if it ever ships. Decision
  `OVERLAY-NESTED-IN-MODAL-OWNERSHIP`: the modal trap owns a nested popup because
  promote never moves the node; `element.contains` is enough.

Matrix fixture on `/overlay`: TimePicker (`overlay-modal-timepicker`, Popup),
FilterableDropdown (`overlay-modal-filterable`), EntityPicker (`overlay-modal-entity`,
`MinSearchLength=1` / `Debounce=0`), DatePicker (`overlay-datepicker`), MultiSelect
(`overlay-modal-multiselect`), plus a Custom `TmDialog` with MultiSelect
(`overlay-open-dialog` / `overlay-dialog-multiselect`). WASM covers every in-modal
input; Server covers MultiSelect + DatePicker.

Fáze 4 two-level fixtures on the same page:

- **TmModal → filter popover → DatePicker** (`overlay-nested-filter` /
  `overlay-nested-filter-datepicker`). Escape peels the calendar, then the
  filter, then the modal. A pointerdown on the filter body
  (`overlay-nested-filter-body`) closes only the calendar; a pointerdown on
  the dimmed overlay dismisses every **popover** the pointer landed outside
  and `suppressNextOverlayClick` still eats that gesture's click so the modal
  stays. `TmContextMenuItem` has no submenu parameter — do not add one.
- **TmDialog → composed submenu** (`overlay-dialog-menu` /
  `overlay-dialog-submenu`): two `TmPopover` layers with `Role="dialog"`
  (named by `Title`), not a ContextMenu API and not `Role="menu"`. Each
  panel opens on top of the previous one. Inbox (`overlay-dialog-submenu-inbox`)
  is a dead end: it closes both panels and writes a localized result
  (`overlay-dialog-submenu-result`).
- On a **390** viewport Auto presents the filter and the DatePicker as nested
  `TmDrawer` sheets over the modal sheet (`OverlayNestedTwoLevelsInModalE2ETests`
  keyboard + dimmed mouse). Sheet dismissal is the drawer's overlay click, not
  `overlay.js` — one gesture peels the innermost sheet. One-level
  calendar-in-modal-sheet remains `DatePicker_At390_InModalSheet_OpensNestedSheet`.

On a 390 viewport a DatePicker inside the overlay modal presents as a nested
bottom sheet (`DatePicker_At390_InModalSheet_OpensNestedSheet`). That spec waits
for the modal-sheet entrance (`WaitForAnimationsToFinishAsync` on `.tm-modal-overlay`,
then `WaitForLayoutToSettleAsync` on the trigger) instead of a fixed timeout, so a
tap does not land mid-animation. Flake history: previously a 150 ms / 400 ms
`WaitForTimeoutAsync` pair; no remaining flake attributed to that wait after the
settle helpers.

**Cost, stated plainly:** `TrapFocus` marks the rest of the page `inert` and locks document
scroll while the popup is open — on desktop too. The picker therefore loses the
"outside-click-into-a-field-keeps-typing" convenience: a pointerdown outside the popup closes
it and returns focus to the trigger. Do not reach for `TrapFocus` to fix stacking or scrolling;
it is a modality contract. (The column picker deliberately does **not** use it — its panel is a
light dialog; keep doc and code in agreement.)

## What packages copy today

`Tempo.Blazor.NotionEditor` **already consumes `TmOverlayPanel`** for its AI menu, mention
menu, comment-mention input and notification center — those surfaces get the engine, the top
layer, the keyboard-aware viewport read and the popover/sheet choice for free. The remaining
local clamp copies in `notion-editor.js` belong to surfaces that have not migrated yet:
`clampFixedElementToViewport` (~line 2597), `adjustSlashMenuPosition` (~2624),
`adjustTypeSwitcherPosition` (~2680), `adjustEmojiPickerPosition` (~2716),
`adjustColorPickerPosition` (~2737) and `adjustInlineToolbarPosition` (~3128). They should
become `TmOverlayPanel` consumers one surface at a time and delete their local math. Same for
`Tempo.Blazor.DocumentEditor`'s four local focus traps: migrate one dialog at a time onto
`TmFocusScope` (see [focus-scope-migration.md](focus-scope-migration.md)).

### The caret/virtual-anchor recipe

A caret menu has no element to anchor to — the position comes from the selection. Render a
**zero-size span as a virtual anchor** and move it to the caret rect (the AI menu does exactly
this: `.tm-notion-ai__anchor`, an empty span positioned at the page top-right), then pass it as
`Anchor`. The panel positions, flips, clamps and re-places against it exactly like against a
real element; such menus keep the `Popover` presentation because their anchor surface (the
editor) keeps focus.

## Rules

1. One engine per surface kind — never re-implement flip/clamp/scroll-tracking in a package.
   Packages consume `TmOverlayPanel`; they never import `overlay.js` directly (it is an
   implementation detail of the panel — today only `TmOverlayPanel` imports it).
2. New CSS for a panel positions nothing itself; the panel root gets surface styling only
   (background, border, radius, shadow), never `position`/`top`/`left`/`z-index`.
3. Every sheet is named (title or fallback) — an unnamed dialog fails axe.
4. Focus returns to the trigger on every close path (Escape, outside, Done, selection).
5. Anchored surfaces resolve the popover-vs-sheet choice from the viewport; in-container
   surfaces resolve from their container ([responsive-conventions.md](responsive-conventions.md)).
6. A surface whose anchor keeps focus stays `Popover` at every width (see
   [Mobile presentation](#mobile-presentation)).
7. Viewport-anchored overlays live in the browser **top layer** (the popover panel and the
   promoted sheet root); nothing may recreate that guarantee with a z-index arms race in
   package CSS.
8. **Top-layer order equals open order.** Every modal viewport-anchored overlay root is itself
   top-layer: a modal `TmDrawer` at any position, the `TmModal`/`TmDialog` overlay root, the
   `TmCommandPalette` backdrop, the `TmKeyboardShortcutsHelp` overlay, the `TmLightbox`
   focus-scope root, the `TmGanttImportDialog` overlay and the two toast containers
   (`TmToastContainer`, `TmNotificationToastContainer`) carry `popover="manual"` and promote
   themselves at open through the shared promote helper (`TopLayerInterop` → `tm-top-layer.js`; `tm-sheet.js` re-exports the same functions, so there is one pinned-root registry). Modal overlay roots promoted through `TopLayerInterop` activate their focus scope through `PromotedScopeGate`: promote first, then flip `TmFocusScope.Active` — the trap's initial-focus move can never run against a still-unpromoted (UA `display:none`) popover root, and a promote that completes after its owner closed is dropped (`TmOverlayPanel`'s `TrapFocus` gates on overlay.js `open()` instead). A
   surface opened from inside one (a dialog from a sheet, a toast from a dialog) promotes *after*
   it, so it always paints above — DOM stays in place and the trap/inert/Escape order are
   untouched. A host cannot cover an open modal surface with a z-index band anymore; only another
   promoted surface can. Toast containers are **pinned on top**: they register in the helper's
   pinned-on-top registry while they hold toasts and re-raise on every push *and* after every
   promotion of another surface, so a toast that is already on screen is never covered by a
   drawer, sheet or dialog opened after it, and a toast pushed at the `MaxVisible` cap (count
   unchanged) still lands above. **Hosts pin their own status UI through the same registry**
   (2.12.0, decision `TOP-LAYER-PIN`, [top-layer-pin.md](top-layer-pin.md)):
   - the `data-tm-pin-on-top` attribute together with `tm-pin-on-top.js` for markup no component
     owns (`#blazor-error-ui`);
   - `TopLayerPinService` or `<TmPinnedOnTop>` for components.

   Pins are ordered by priority. Toasts sit at `0`, and a higher priority paints higher. While a
   native modal `<dialog>` is open, no pin is raised above it. Render **one `TmToastContainer` per app** (in the layout); two
   containers sharing a `ToastService` both promote and every toast paints twice. Tooltips stay
   z-index painted *inside* their own surface (`TmTooltip`'s content is a DOM child of its
   trigger): a tooltip inside a promoted surface paints with it — no extra promotion — and a
   tooltip on an element behind a modal is inert with its trigger, which is the desired
   behaviour. Every promoted root resets the UA `[popover]` defaults at zero specificity
   (`:where(...)` — background transparent, color inherit, overflow visible, margin/border/padding
   zeroed), so the page behind stays dimmed through the surface's own scrim and themed colours
   inherit into the body. Two contracts ride on this rule:
   - **`data-tm-inert-exempt`** is the attribute a modal trap's inert walk skips exactly like
     `data-tm-backdrop`. The toast containers (`TmToastContainer`,
     `TmNotificationToastContainer`) carry it, and so does every element pinned on top (the pin
     module adds it) — status UI a user must reach under any modal (a
     dismiss click, an `role=alert` announcement). **Placement rule: render toast containers as
     layout-level siblings, outside `@Body` wrappers.** The walk inerts every sibling of the
     trap's ancestors; a container nested inside a `@Body` wrapper is inerted with the wrapper
     and the exemption on the container never gets to act.
    - **A panel overlay.js opens promotes itself, and that promotion re-raises pinned toasts.**
      showPopover() puts the panel in the top layer but does not know about the pinned-root
      registry, so overlay.js promotes through the shared helper instead of calling it directly.
      That covers the modal popups which never reach TopLayerInterop: a date, date-time or
      date-range picker sets TrapFocus, so its calendar is a dialog promoted from here. A toast
      already on screen therefore stays above a popup opened after it, modal or not.
    - **A promoted subtree can come out WITHOUT layout boxes (decision `CORE-OVERLAY-OPEN-FIRST-RENDER`, builds on `TOP-LAYER-PIN`).**
      The content of a `popover="manual"` root is rendered in the same pass as the root, before
      `showPopover()`. Under CPU load Chromium (observed on 134.0.6998.35, the Playwright build of the E2E
      lane) keeps the stale "not rendered" state of parts of that subtree - computed `display: flex`,
      `getClientRects()` empty, `offsetParent` null - until the style is invalidated again: the command
      palette opened with a 0x0 search header and the editor's token panel (popover and bottom sheet)
      with hidden items, for as long as the surface stayed open. `tm-top-layer.js` therefore exports
      `flushStaleBoxes(root)`.
      - **Trigger.** A breadth-first sample of the first 120 elements of the subtree plus at most 200
        controls (`input, button, select, textarea, a[href], summary, [role=option], [role=menuitem],
        [tabindex]`), deduplicated. An element is stale when `offsetParent` is null although nothing
        explains it. At most 64 `getComputedStyle` reads are spent per flush, ancestor verdicts are
        memoised for the flush, and a subtree the stylesheet hides is never entered - an exhausted
        budget means "cannot judge" and nothing is flushed.
      - **What explains a missing box** (so is NOT stale): `display:none`, `[hidden]`,
        `content-visibility:hidden` on the element or an ancestor up to the root; a closed `<details>`
        (everything but its `summary`); the fallback content of `canvas`, `video`, `audio`, `object`,
        `iframe`, `embed`; the unslotted children of a shadow host; `position:fixed` and `display:contents`
        elements (no `offsetParent` by definition); `option`, `optgroup`, `area`, `datalist`, `template`,
        `slot`. The walk up follows the flat tree (`assignedSlot`, shadow host). Which ancestor is
        "stale" is NOT judged by its own missing box - in the real failure the whole wrapper is stale, so
        a parent without a box is an excuse only when the style hides it.
      - **What is toggled.** The HIGHEST stale element of each stale branch (an inline `display:none`,
        a synchronous layout read, the previous inline value restored - no frame is painted in
        between), never the whole root: the root keeps its scroll offsets and its siblings their
        animations. Focus that was inside the toggled element and was dropped is given back with
        `focus({ preventScroll: true })`. `globalThis.__tmTopLayerFlushCount` counts the flushes (a
        diagnostic for stress runs, never read by the product).
      - **Scope - when it looks.** Once, at the moment a surface is promoted (`promote()`) and, for an
        anchored `TmOverlayPanel`, once more when `overlay.js` `showPanel` has put the open class on
        the panel (until then the stylesheet keeps the panel `display:none`, so every child has no box
        for a legitimate reason and the look in `promote()` finds nothing). Content rendered LATER than
        that is not covered, and the contract that follows: **a surface starts its open transitions and
        animations after the promote / the open class, never before.**
      - **Removal criterion.** Run `DocumentEditorOverlayBoxesE2ETests` with
        `TM_OVERLAY_BOX_ROUNDS=50` under CPU load (20 busy loops on the cores the test is pinned
        to) with `flushStaleBoxes` disabled; when it stays green on the Chromium of the day, the flush
        and this paragraph go. The default 12 rounds is a smoke of the opens, not proof of the fix: the
        original defect needed an open right after a selection sync and did not reproduce on the old
        code with the bare loop.
9. **Known non-promoted surfaces (recorded exceptions).** Dialogs living in the extension
   packages still paint in their z-index band and were NOT promoted in this pass: the
   Notion editor package surfaces, the document-editor
   package dialogs and the dashboard widget-selector layer (`_dashboard.css`). (The
   spreadsheet package dialogs migrated onto `TmModal` in the Spreadsheet redesign phase 3 and
   promote themselves — every one of the 14 dialogs; Find/Replace stays deliberately non-modal. The
   rich-text editor link/image/table/video/find dialogs migrated onto `TmModal` in 2.9.1
   and promote themselves; the signing package has no dialogs.) Opened while a core promoted
   surface is up they can paint under it — migrate them onto `TmModal`/`TmDialog` (which promote
   themselves) one surface at a time, and never cover them from package CSS with a z-index arms
   race. Any NEW modal surface must promote through `TopLayerInterop`.

10. **A menu that migrates onto `TmOverlayPanel Role="menu"` deletes its own arrow handlers.** The panel attaches
    `tm-menu-nav.js` (ArrowUp/ArrowDown/Home/End, typeahead, roving tabindex, Tab-out dismissal of a popover
    menu); a second `@onkeydown` arrow handler on the host moves focus twice per press. A host also owns the initial
    focus (first enabled item through `OnOpened` -> `focusFirst`, as `TmDropdown`, `TmSplitButton` and
    `TmContextMenu` do through `MenuNavInterop`) and the focus return to its trigger on an item activation
    (rule 4).
11. **Stacked modals: the page is dimmed once, by the FIRST overlay.** Every `.tm-modal-overlay` paints the
    page scrim (`rgba(0,0,0,.5)` light / `.7` dark) and a backdrop blur, so two open dialogs used to reach
    `.75` / `.91` over the page and read almost black. A modal opened over another one (a later
    sibling `.tm-modal-overlay` under the same parent — the rule is the `~` sibling combinator, so a modal
    nested inside another modal's content still paints the full scrim) paints the light `--tm-modal-stacked-scrim` instead: 40 % of the same scrim colour through
    `color-mix`, no blur. That keeps the page at one scrim and still gives the lower dialog a depth cue.
    A host restores the old look with `--tm-modal-stacked-scrim: var(--tm-bg-overlay)`, or removes the cue
    with `transparent`. Do not reach for `:has(~ .tm-modal-overlay)` to dim the dialog underneath: the
    bUnit CSS-cascade reader (`CssCascade` + `ThemeCss.BundledCss`) mis-parses `:has()` and unrelated
    contrast tests go red.
