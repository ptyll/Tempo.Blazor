# Focus scope migration

`TmFocusScope` (`Tempo.Blazor.Components.Feedback`) is the public focus-trap primitive. It replaces
the internal `Tempo.Blazor.Helpers.FocusTrap`, which stays internal because a helper tied to one
`ElementReference` is not something a package can reuse.

## What the scope does

Wrap content in it and it traps Tab and Shift+Tab inside (document-capture since 2.19.0,
so Tab still wraps when focus has fallen to `<body>`; trap-root wrap since 2.19.1,
so Tab/Shift+Tab from `.tm-focus-scope[tabindex=-1]` itself — including after Busy
parked it — move to the first/last stop instead of leaving to `<body>`), moves initial focus in on activation,
restores focus on deactivation (including a gated close **before** `activate()`, 2.19.2),
and marks the background `inert` while it is modal. Only the
innermost active scope handles Tab, and only the topmost one handles Escape. A gated
owner that notes the opener on mount (`NoteOpenerOnMount`) and closes on Escape also
arms a pending document listener in that same JS call (`noteReturnTarget(id, handler, element)`),
so Escape is not lost during the Server RTT before `Active` / `activate()`, and a close
in that window still restores (`FOCUS-TRAP-PREACTIVATION-RESTORE`). A later
pending outranks an active non-modal trap (an inline drawer under a promoting modal).

```razor
<TmFocusScope Active="@open"
              CloseOnEscape="true"
              OnEscape="Close"
              AriaLabelledBy="sheet-title"
              RestoreFocusTarget="canvas">
    <h2 id="sheet-title">Filters</h2>
    @ChildContent
</TmFocusScope>
```

`RestoreFocusTarget` is the element focus returns to. A canvas editor passes its canvas, so closing
the scope does not land focus back on the trigger that opened it. Leave it unset and the scope
restores whatever was focused when it opened, which is what an overlay wants.

**The opener capture and the close, precisely:** the opener is resolved from four
candidates, first survivor outside the surface wins: the owner's note (`noteReturnTarget`, sent
from the scope's FIRST parameter-set phase — the mount render, before any content child can
autofocus — when the owner wires the scope's `NoteOpenerOnMount`, which every gated owner
(TmModal, TmDialog, TmDrawer, TmLightbox, TmCommandPalette, TmKeyboardShortcutsHelp,
TmGanttImportDialog) does; the optional 3rd argument registers the scope root so a
close before `activate()` can still restore), the activation-time `document.activeElement`, the most recent focus
history entry outside the surface (which rescues a KEYBOARD-opened surface — nothing was ever
pressed), and the last document-level pointerdown — the element the user actually engaged, still
counted only within ~2 s and cleared by any non-modifier keydown, which rescues the
pointer-opened case where an app autofocus inside the overlay poisoned both earlier candidates.
A capture that lies inside the surface is never used, and at close the restore skips any
candidate that is disconnected, `<body>`, or inside the closing surface. Owners pre-import the
module with the scope's `ensureLoaded` path on their first render while still closed, so the
FIRST open of a browser session opens with the same opener evidence every later one has. The
remaining `<body>` fallback is the honest one: no candidate outside the surface existed (for
example the opener was removed from the DOM while the surface was open). Deactivation restores
only while the surface still holds the focus (or the focus fell to `<body>` / `<html>`): a focus the app
placed on a live element outside is never stolen — and because the open modal holds the page
`inert`, an app focus issued BEFORE the close render is dropped by the browser itself; settle the
post-close focus AFTER the overlay is gone (the page's `OnAfterRenderAsync`, not a
`requestAnimationFrame`). A gated owner closed before `Active` still restores (2.19.2);
`OnDeactivated` / `OnFocusRestored` stay silent on that path.

A backdrop belongs inside the scope root, and it carries `data-tm-backdrop`. The module inerts every
sibling it walks, so a backdrop left outside the root is inert and swallows the click that should
close the overlay. The attribute is the only contract; a class name is not recognised.

The walk skips a sibling that carries `data-tm-inert-exempt` exactly like the backdrop. Only the
toast containers (`TmToastContainer`, `TmNotificationToastContainer`) carry it — pinned-on-top
status UI that must stay reachable under any modal, so a dismiss click does not pass through to
the backdrop and `role=alert` toasts inside an inert subtree still get announced. The exemption
protects the walked sibling itself, so a toast container must be a **layout-level sibling,
outside `@Body` wrappers**: nested inside a wrapper, it is inerted with the wrapper and the
attribute never gets to act.

The cycling, the initial-focus move, the inert background and the restore are things Blazor cannot do
itself, so they live in `wwwroot/js/tm-focus-trap.js`. Everything else — the dialog role, `aria-modal`,
the labelled-by wiring — is markup the scope renders.

`OnDeactivated` fires **after** that restore. On unmount (`DisposeAsync`) the scope disposes the
trap (JS `deactivate`) first and only then raises the callback — a host that used to wait on
`OnDeactivated` and still found focus on the dying surface was racing the old order.
`TmDialog` / `TmModal` expose the same moment as additive `OnFocusRestored` (2.17.0);
`TmDrawer` gained the same callback in 2.19.0 (default `RestoreFocus=true`). The
callback is skipped when the trap never activated (close before `Active`) — restore
on that path is silent (`FOCUS-TRAP-PREACTIVATION-RESTORE` 5a).

**Layered closes (2.17.0, §13; pre-activation 2.19.2).** Two more restore behaviours live in the module's
`restoreFocus`/`deactivate` and apply before `activate()` as well:

- A *modal* close with `RestoreFocus=false` (the scope renders `data-restore-focus="false"`) over
  another modal hands focus to the **remaining top modal trap** — its last-focused element, else
  its first tab stop, else its root — whenever the focus would otherwise fall to `<body>` or a
  dying element. The hand-off fires only when the closing trap is modal: a non-modal surface
  closed with `RestoreFocus=false` focuses nothing even over a modal. A focus the app placed on
  a live element outside is never stolen, and with no modal underneath nothing is focused (the
  old behaviour).
- A `RestoreFocusTargetId` is HTML **IDREFS** (ASCII whitespace split; 2.19.0). Per id:
  `getElementById` then `[data-tm-id]`; skip missing / disconnected / inside the closing
  scope / disabled; first live wins. `RestoreFocusTarget` (ElementReference) is tried first.
  When none of the ids are in the DOM at `deactivate` (a row the host re-renders only after
  the layer closes) the list is re-resolved once after the unmount inside a bounded settle
  window (a microtask, then at most ~2 frames / ~100 ms — not BeautyFans' ~2 s
  `refocusUntilSettled`). A target that appears wins over the opener; otherwise the opener
  → body fallback applies. `deactivate()` returns the settle promise, so `OnDeactivated` /
  `OnFocusRestored` fire only after the late restore finished. A former single-id that
  contained a space is now a list.

## Initial focus in TmDialog

Every built-in `TmDialog` type except `Custom` names an explicit initial-focus target on its scope
(`InitialFocusTargetId`). A `Custom` dialog falls back to the first focusable of its content — never
to the overflowing scroll region (it is skipped). The target is per dialog type, chosen as the least
destructive action the dialog offers:

| Type | Initial focus |
|------|---------------|
| `Prompt` | the prompt input, so typing starts immediately and Enter submits |
| `Confirm` (and `IsDangerous`) | the Cancel button — the destructive action is one Tab away, never focused by default |
| `Alert` | the OK button, the only action there is |
| `Custom` | unset — the content decides (first focusable) |

Since 2.17.0 (§13) the host can override the choice with the TmModal names:
`InitialFocusTargetId` (a non-null value wins over the per-type row above) and
`InitialFocusSelector` (a selector resolved inside the scope; on a miss the module falls back to
the id and then to the first focusable). `DialogRole` overrides the
`IsDangerous ? alertdialog : dialog` default with any non-empty value.

The scroller `div.tm-dialog-content` is deliberately NOT a hardcoded tab stop. Before it was
`tabindex="0"` in the markup, which made it the first tabbable element of every dialog: the trap
focused the whole title+message block, a prompt never reached its input, and a keyboard-opened
dialog outlined the content region. The module (`syncScrollRegion` in `tm-focus-trap.js`) adds
`tabindex="0"` plus `role="region"`/`aria-labelledby` and a `data-tm-scroll-region` marker only
while the content actually overflows (`scrollHeight > clientHeight`, kept current by a
`ResizeObserver`), and removes them when it does not — a short dialog grows no extra tab stop.
The region takes the name the host already put on the dialog (2.19.1, `DRAWER-SCROLL-REGION-NAME`):
`TmDrawer` with `HeaderContent` forwards unmatched host `aria-labelledby` (then host `aria-label`,
then `AriaLabel`); `TmModal` / `TmDialog` use `AriaLabelledBy` when set, else the generated title
id when `Title` is set. Do not use `AriaLabel` on a HeaderContent drawer — it stamps the
focus-scope root and would override a live labelledby. See [overlays.md](overlays.md).

The marker is the contract both focus recoveries consult: the initial-focus fallback and the toast
focus recovery skip a marked region while a real control can take the focus. When the first
focusable sits INSIDE the region but below the fold — its rect lies outside the region's rect — the
initial-focus fallback focuses the region itself instead: focusing the control would scroll the
dialog start out of view, while the named region keeps the title visible (WAI-ARIA APG). A control
already visible inside the region, or one outside any region, keeps the focus, and a region that is
the only focusable in the overlay still takes it. A keyboard user reaches a visible control with
Tab and scrolls the region with the arrow keys.

## Who already uses it

`TmModal`, `TmDialog`, `TmDrawer`, `TmCommandPalette`, `TmGanttImportDialog`, `TmLightbox` and
`TmKeyboardShortcutsHelp` render a `TmFocusScope`.
A host of those components changes nothing: Escape, the focus restore and the inert background behave
as before. The scope root is a `div.tm-focus-scope` with `tabindex="-1"` while active, so a test that
looked for `role="dialog"` on the old element finds it on this root.

## Still claiming a modal without a trap

`TmLightbox` and `TmKeyboardShortcutsHelp` wrap their content in a `TmFocusScope`, so Tab stays inside
and Escape closes them. `TmDatePicker`, `TmDateRangePicker` and `TmDateTimePicker` used to render
`role="dialog"` popups without enforcing the modality — the `aria-modal` that was removed in F2
(marking a modality nothing enforced) came back in F3 through `TmOverlayPanel.TrapFocus`: the focus
scope **is** the top-layer panel root, so the calendar popup traps Tab, marks the background inert
and announces a real `aria-modal="true"` dialog. Escape stays with overlay.js, which closes the
popup and restores focus to the trigger. Other popups (menus, suggestion lists) keep `TrapFocus`
off and stay light.

## Packages that keep their own trap

`Tempo.Blazor.DocumentEditor` had four copies (`DocumentEditorFocusTrapController`: the version dialog, the compare dialog, the JSON debug
modal and the clipboard debug modal) and a fifth in the command palette. The four dialogs moved onto `TmModal` and the palette onto the core `TmCommandPalette` (both on `TmFocusScope`) in the DocumentEditor
redesign, phase 5; the controller and `focus-management.mjs` are deleted. `Tempo.Blazor.NotionEditor` traps focus through
`tmNotionEditor.initFocusTrap` (the block context menu and the media upload dialog). It keeps working. To move one onto the shared scope:

1. Replace the controller or the `initFocusTrap` call with a `TmFocusScope` around the dialog content.
2. Pass the canvas or the block as `RestoreFocusTarget` where the old code restored focus explicitly.
3. Delete the package's own trap module once nothing calls it.

The move is per dialog, so a package can migrate one surface at a time.

## Rendering a modal inside another component

`TmModal` renders its overlay with `position: fixed` against the viewport, and its styles live in
the shared `tempo-blazor.css` bundle, not in a scoped stylesheet. That is what makes it embeddable:
a scoped stylesheet would not reach the overlay once Blazor teleports nothing and the overlay stays
in the tree.

Two consequences for a host that renders a modal inside its own component — a Notion block, an
editor canvas, a dashboard:

- The host's own scoped CSS (`.razor.css`) does not style the modal. Style the modal through the
  shared classes (`tm-modal`, `tm-modal-overlay`) or through a `Class` the host passes, declared in
  the shared bundle. This is why `TmViewManager` can hand its dialog to `TmModal` and keep its form
  markup: the form's classes are the host's, the overlay's classes are the library's.
- The host must not establish a fixed-position containing block around the modal. Per CSS,
  `position: fixed` resolves against the viewport unless an ancestor creates a containing block
  for it, which these properties do: `transform` (any value but `none`), `filter`, `backdrop-filter`,
  `perspective` (any value but `none`), `will-change` naming `transform`, `perspective` or `filter`,
  and `contain: layout | paint | strict | content`. `container-type: inline-size` does **not** pin
  a fixed descendant — a container query ancestor is fine. Render the modal outside such an
  ancestor, or accept that it anchors to it. The app-level viewport scope is `IsContainer="false"`
  for the same reason.

`TmDashboard` and `TmViewManager` are the reference: both render `TmModal` with
`MobilePresentation="Auto"`, so the dialog is a centered dialog on desktop and a bottom sheet on a
mobile viewport, with no component-specific sheet code.
