# DiagramEditor package — `TmDiagramEditor` and friends

`Tempo.Blazor.DiagramEditor` ships the diagram editing surface: the `TmDiagramEditor` shell
(header, command toolbar, toolbox, canvas, inspector, status bar), the `TmDiagramCanvas` SVG
engine, the dialogs (connect, SQL/CSV import, template gallery), the floating panels (search,
minimap, layers) and the JS modules (`diagram-editor.js`, `diagram-editor-touch.js`,
`dagre.min.js` + the d3 force/hierarchy bundles).

```
<link rel="stylesheet" href="_content/Tempo.Blazor/css/tempo-blazor.css" />
<link rel="stylesheet" href="_content/Tempo.Blazor.DiagramEditor/css/tempo-blazor-diagram-editor.css" />
<script src="_content/Tempo.Blazor.DiagramEditor/js/dagre.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/d3-dispatch.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/d3-timer.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/d3-quadtree.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/d3-hierarchy.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/d3-force.min.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/diagram-arrow-select.js"></script>
<script src="_content/Tempo.Blazor.DiagramEditor/js/diagram-editor.js"></script>
```

`diagram-editor.js` is a classic script (it defines `window.tmDiagramEditor`). It loads
`diagram-editor-touch.js` with a dynamic `import()` resolved from its own URL (falling back to
`document.baseURI`), and that module imports the core `pointer-drag.js` / `pointer-gesture.js`.
`dagre` and the d3 bundles are globals: load them before it — auto layout warns and does nothing
without them.

## Responsive scope (G2)

The editor resolves its presentation from its own container (see
[responsive-conventions.md](responsive-conventions.md)); the shell's default breakpoints are
768 / 1200 px and the resolved layout is mirrored on the editor root as `data-editor-layout`:

| Layout | Container width | What the user gets |
|---|---|---|
| **Desktop** | ≥ 1200 | Full redesign chrome: header (page tabs, title, panel toggles, "⋯" view menu), one command toolbar row, docked toolbox / inspector, status bar, minimap card. Full editing: resize/rotate handles, edge drawing, align/distribute, auto layout, imports. |
| **Tablet** | 768–1199 | Same docked panels through `TmEditorShell` (at most one side panel expanded, the other rails), touch gestures from the shared pointer helpers, 44px finger handles (`--tm-diagram-handle-hit`), **floating minimap overlay** over the canvas corner, long-press context menu. Full editing stays available. |
| **Mobile** | < 768 | **Viewing + light edits only (G2).** Canvas plus a non-modal bottom sheet (peek / half / full) holding the flat *Shapes | Properties | Layers* tabs (sheet closed at load — the action bar, a selection or `MobileSheetInitiallyOpen` opens it), the F5 action bar (Select / Shapes / Properties tiles, Pan and exports in "More"), the floating horizontal zoom pill and the opt-in minimap (the header "⋯" menu toggle), long-press context menu as a bottom sheet. Light edits: selection, node text/style in the properties, layer visibility/lock/active/"move to layer", delete, undo/redo and tap-insert from the palette. **Resize/rotate, edge drawing, align/distribute, layout and import stay tablet+.** A host-made viewer — pinned `ReadOnly="true"` or a toolbar group set without editing groups (e.g. the `Viewer` preset) — renders no action bar or panels sheet; the user's own Read-only toggle keeps them (read-only panels). |

**Mobile sheet.** The sheet starts **closed** at load; the action bar's *Shapes* tile opens it on
the shapes tab (the *Properties* tile on the properties tab). Selecting a node on mobile scrolls
the canvas so the selection peeks above the sheet (the reveal is gesture-guarded so a drag never
triggers it). The node/edge actions list keeps **Delete as a sticky bottom row** in the danger
style, and on a coarse pointer the action labels drop the keyboard-shortcut hints (a finger has no
shortcut keys). The sheet and the action bar disappear only for a **host-made viewer** (A4) — the
user's own Read-only toggle keeps both, in their read-only form.

`LayoutMode` (`Auto` default) overrides the measured band: `Desktop` / `Tablet` / `Mobile` pin the
presentation (e.g. for tests and kiosk hosts), and `LayoutBreakpoints` replaces the default
768 / 1200 thresholds. The wireframe stencil exposes the same choice as its `layoutMode` prop,
where `auto` always renders the desktop variant.

`TmDiagramCanvas.ShowTransformHandles` / `ShowConnectArrows` (both default `true`) are the knobs a
mobile host uses to drop the reshaping / edge-drawing affordances; the editor sets them from the
resolved layout itself.

## Toolbar contract (stable public API — frozen since phase 1)

Nested hosts (the Modeling preview, custom toolbars around the editor) must key off the toolbar
**contract**, never off positional or structural CSS selectors on the toolbar's internal DOM. The
contract is three pieces:

1. **`ToolbarPreset="DiagramToolbarPreset.*"`** — the group *set*:
   - `Full` (default) — every group. Since the phase-4 restructure the command groups share one
     `TmToolbar` row, search + panel toggles live in the header, grid/snap/page/ruler toggles live
     in the header "⋯" menu, and zoom + read-only live in the status bar. The preset names the set
     of commands, **not** a screen region.
   - `Viewer` — preview-friendly subset: `zoom`, `view`, `search`, `export`. The read-only toggle
     never renders. The Modeling preview uses exactly
     `ReadOnly="true" ToolbarPreset="DiagramToolbarPreset.Viewer" ShowTitle="false"`.
2. **`ToolbarGroups="DiagramToolbarGroups.*"`** — optional flags override (`null` = by preset).
   Hide a group (or show a Viewer group you need) without reordering anything.
3. **`data-tm-group` attributes** — every group's DOM carries one stable value from the frozen set:

   `history | clipboard | tools | format | insert | arrange | search | panels | zoom | view |
   canvas-size | layout | export | templates | import | readonly`

   Style or locate groups with `[data-tm-group='zoom']` scoped from the editor root
   (`[data-testid='diagram-editor']`), never with `:nth-child`, sibling order or internal class
   chains. Where a group renders (header / toolbar row / status bar / overflow menu) is a
   **phase-4 layout detail** that may change again; the attribute values and the group set are
   the contract. Commands can collapse into the `TmToolbar` "More" menu (`Overflow=Menu`) at
   narrow widths — a host that needs a specific command always visible gives it `Priority`
   through the editor's toolbar configuration, and E2E helpers click the More menu as fallback.

**The `import` group is deliberately NOT a `TmToolbarFileButton`** (decision
`DIAGRAM-IMPORT-DROPDOWN-STAYS`, plan 643bba06). It is one Pinned `TmDropdown`
(`[data-tm-group='import'] .tm-dropdown-trigger`) holding Import JSON (a `<label>` around a hidden
`InputFile`, which opens the chooser natively), Import SQL and Import CSV. `TmToolbarFileButton`
exists for a file chooser that must open from a collapsible bar button *and* its "More" entry; the
group never collapses, and moving JSON out of the menu would split the frozen group contract.

Host action buttons (save/share per G9) go through the `HeaderStart` / `HeaderActions`
`RenderFragment` slots, which render at the start / end of the header bar.

### Read-only (DI1)

`ReadOnly` is a plain `[Parameter]` and is **never assigned inside the component**. The built-in
Read-only/Edit toggle drives only the internal `_userReadOnly` state, exposed as
`IsReadOnly` (`ReadOnly || _userReadOnly`) and propagated to the JS canvas. When the host sets
`ReadOnly="true"` the toggle hides itself and the editor stays read-only no matter what the user
does. Effective read-only blocks every editing path: toolbar, keyboard shortcuts (the Select/Pan
`KeyV`/`KeyH` shortcuts stay live), context menu, imports, templates, paste and JS. Read-only
keeps navigation (pan, pinch, zoom) and inspection: a click or tap selects a node or an edge for
the read-only properties panel, which shows a plain summary (shape name, text/data fields,
position/size, fill/stroke; label, routing, source/target for edges) instead of the editing
widgets; nothing is moved, resized, rotated or connected. Note for keyboard users: with the focus
in the toolbox palette column, `Space` may scroll the palette column as well as activating the
focused tile (the column is scrollable; a tile keeps its own `Space` activation on keyup).

## Inspector (`InspectorLayout`, DI2)

`InspectorLayout="DiagramInspectorLayout.Tabs"` (default) renders the properties and layers
panels as **Properties | Layers** tabs in one column; `Stacked` opts back into the legacy
column with both panels stacked. `ShowPropertiesPanel` / `ShowLayersPanel` keep controlling
whether a panel exists at all; a lone panel renders without the tab strip: with only one panel
available it renders alone in `__right-wrap`, and the header carries a single
**Inspector** toggle whose icon/label follow the lone panel's content.

**Header (X3).** Since 2.9.1 the header carries ONE **Inspector** toggle instead of separate
Properties and Layers toggles (X3 breaking change): it shows/hides the whole inspector and the
tabs choose the content. Below 1024px of *editor* width (a container query on the editor root,
not the whole tablet band) the header toggles render **icon-only** — the visible name stays as
`aria-label` and the tooltip in `title`.

## Layers panel (row contract)

Each layer row is one `<li>` carrying, in order: the drag handle (reorder by drag, disabled while
a rename is in progress), the visibility eye toggle, the active-layer radio, the name — a
`<span tabindex="0" role="button">` that renames on double-click or Enter, takes the width
priority and truncates with an ellipsis — the non-interactive lock **indicator** (Lock/Unlock
lives in the row menu; a locked row keeps the indicator so the state stays visible) and the ⋯ row
menu. The row menu is the **core `TmContextMenu`** (D4/X5), not a hand-rolled popup: it owns
Escape/outside dismissal, arrow roving, the mobile bottom sheet and focus return. Its trigger is
the `.tm-diagram-layers__row-menu-trigger` span; `MobilePresentation` follows the resolved layout
(`RowMenuPresentation`: bottom sheet on mobile, anchored menu elsewhere) and after rename, move or
delete the panel returns focus to the trigger through `TmContextMenu.FocusTriggerAsync` (the rows
carry `@key`, so the DOM survives the operation). The menu offers Rename, Lock/Unlock, Move
up/down, **Move selected nodes here** (only with a selection, disabled when every selected node
already lives on the row's layer) and Delete (danger, hidden for the last/default layer).

The same "move the selection to a layer" action **also** appears as the panel's bottom
*Move to layer* `TmSelect` — the two are intentional duplicates with different ergonomics: the
select is the discoverable bulk path (pick any target once), the row-menu item is the contextual
shortcut (the target is the row under your finger). Both run the same undoable
`MoveNodesToLayerCommand`.

## Minimap (`MinimapPlacement`, DI3)

`MinimapPlacement="DiagramMinimapPlacement.*"`:

- `Auto` (default) — panel card in the right inspector column on desktop, floating overlay over
  the canvas corner on tablet and mobile (the tablet/mobile DOM is
  `.tm-diagram-editor__minimap-overlay`; host CSS that pinned the card must cover both roots or
  pin the placement). The overlay width follows the resolved layout — 200px card, 160px tablet
  overlay, 112px mobile — and the same value drives the tap/drag navigation mapping, so host CSS
  must never resize the minimap svg. The map frames the diagram content (the union of all VISIBLE
  node boxes, the edge geometry — waypoints, free ends, label anchors — and the current viewport,
  padded) instead of the whole page; nodes and edges on hidden layers are not mapped. The
  viewport rectangle is a transparent outline drawn under the node boxes. The tablet overlay
  collapses in place (`.tm-diagram-editor__minimap-overlay-collapse`, in a header strip that
  never covers the map) and reopens from the floating `.tm-diagram-editor__minimap-overlay-reopen`
  button; on mobile the minimap starts hidden and the header "⋯" menu carries its toggle. The
  default-hide applies ONLY while that toggle exists — `ShowToolbar && ShowMinimap && (Panels ||
  View group)` — so a `ToolbarGroups` selection without Panels/View keeps the overlay visible
  (hiding it would leave no reopen path); a Viewer preset with `ShowMinimap` keeps the toggle
  reachable through the View group. A viewport drag freezes the pointerdown-time bounds/scale
  (the render and the client→svg mapping keep them, so pan feedback cannot rescale the map under
  the finger), captures the pointer and clamps to the frozen bounds.
- `Panel` — always the card. `Overlay` — always the floating overlay.

Pages stay as tabs at the top in every layout (DI3); there is no page drawer.

### Page tabs

Decision `WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST` (extended to this editor in plan 146c7e1b, phase 42; the Wireframe editor's page tabs are the reference, see
[docs/wireframe-editor.md](wireframe-editor.md)). The page bar (`.tm-diagram-editor__page-bar`, the editor's header row; absent with `ShowPageTabs="false"`) is the WAI-ARIA tabs pattern:

- **The tablist owns only tabs.** `.tm-diagram-editor__page-tabs` (`role="tablist"`, named "Pages", the scrolling part) holds ONLY `<button role="tab">` elements (`data-testid="diagram-page-tab-{pageId}"`, class `.tm-diagram-editor__page-tab`,
  `aria-selected` "true" / "false", a roving `tabindex`, `aria-controls` -> the canvas wrap, which is the `role="tabpanel"` named by the active tab; ids carry a per-editor part). Nothing interactive lives inside a tab: the per-tab X
  (`.tm-diagram-editor__page-tab-close`) is a decorative `aria-hidden` span, a pointer shortcut of Delete: visible on every tab, `title` names the page, and on a touch screen only the active tab's X answers a finger. The unsaved-changes dot is per page (that page's own undo stack) with a hidden "Has undoable changes" text.
- **The actions are a group after the tablist.** `.tm-diagram-editor__page-actions` (`role="group"`, "Actions for {page}", no description: the name carries the page) holds Add page (`.tm-diagram-editor__page-tab-add`), Duplicate page
  (`.tm-diagram-editor__page-tab-duplicate`, icon) and Delete page (`.tm-diagram-editor__page-close`, trash icon, names the active page; absent with a single page). Read-only renders no group and no per-tab X; navigation stays.
- **Keys on a tab** (`aria-keyshortcuts` is "F2" alone for a single page). Arrow Left / Right (wrapping), Home and End move the focus and the selection (automatic activation); **F2** (or a double-click) renames - a named input BESIDE the tablist, text selected, Enter commits and refocuses the tab, Escape discards,
  a blur commits; **Delete** deletes; **Alt+Arrow Left / Right** reorders (the focus stays on the moved tab and the active page stays active). Alt+Arrow announces the new position ("{page}" moved to position n of m) in a visually hidden `role="status"` of the bar. The keys never reach the canvas shortcuts or a host surface (a Modeling root Delete shortcut), and a capture
  listener in `diagram-editor.js` cancels the browser default of Arrow / Home / End / Alt+Arrow on a tab (the tablist scroll, the browser Back / Forward). An Escape typed in the rename field is consumed by the editor, so the open-in-editor dialog stays open.
- **Delete asks for content.** A page that holds nodes or edges opens a confirmation dialog first (`TmDialog`); an empty page is deleted at once; the last page can never be deleted. Deleting the active page activates its previous neighbour (else the next);
  deleting another page leaves the active page active. The focus goes to the tab of the page that is active afterwards; Add and Duplicate focus the new tab. Page operations are not undoable (as before) and raise `DocumentChanged`.
- **Pointer extras.** Tabs are `draggable` (HTML5 drag reorder) except read-only; the Firefox E2E leg (`DiagramEditor_Firefox_PageTabDrag_Reorders`) verifies the drag on a machine with Playwright Firefox and is green on Firefox (verified phase 48, 2026-12-01), Alt+Arrow is the keyboard alternative. A new document identity resets an open confirmation, a rename and the pending focus.
- **Parallel to Wireframe, not shared.** The two strips are separate implementations (each editor owns its page model, command stacks and confirmation); a change to the contract belongs in both. Guarded by `TmDiagramEditorPageTabsStructureTests` and the
  axe scans in `DiagramEditorPageTabsE2ETests` (`/diagram-editor` and `/modeling-editor`, desktop / tablet / phone).

## Panels and chrome

| Region | Desktop | Tablet / mobile |
|---|---|---|
| Pages | Header tab strip | Same tab strip, horizontally scrollable on narrow widths |
| Document title | Header input (`ShowTitle`, disabled while read-only) | Same input in the compact header (flexes to the free width; `ShowTitle`) |
| Command toolbar | One `TmToolbar` row, overflow "More" menu | F5 action bar tiles on mobile |
| Toolbox | Left docked panel | Shapes tab of the mobile sheet |
| Inspector | Right docked column, tabs per `InspectorLayout` | Flat sheet tabs Shapes \| Properties \| Layers (TmEditorShell third panel) |
| Minimap | Card or overlay per `MinimapPlacement` | Tablet: ~160px collapsible overlay, visible by default. Mobile: hidden, toggled from "⋯" |
| Zoom | Status bar group + `__zoom-label` | Floating zoom pill |
| Search | `Ctrl+F` / toolbar group, floating panel | Same floating panel |
| Context menu | Fixed menu at the pointer, clamped into the editor box or the viewport (whichever is its containing block); long-press on nodes, edges and empty canvas on touch | Same menu: tablet anchors it finger-sized and offset from the finger (`data-anchor="touch"`, items ≥ `--tm-touch-target`); mobile renders it as the long-press bottom sheet (shared F3 sheet) |
| Status bar | `ShowStatusBar` (read-only toggle lives here) | Tablet: same status bar. Mobile: not rendered (zoom → floating pill, Read-only → "⋯" menu) |
| All of the above (`ShowToolbar`) | `ShowToolbar="false"` keeps its pre-redesign meaning: it hides every built-in control that used to live in the toolbar — the header bar's built-in controls (title, mobile history, search and panel toggles, "⋯" menu), the command row and the status bar (and on mobile the zoom pill and the action bar). Page tabs, panels, canvas, minimap and the `HeaderStart`/`HeaderActions` host slots stay. | Same rule |

Docked panels resize/collapse through `TmEditorShell` (strip toggles, rails); on tablet the shell
rails the non-expanded side while `LeftOpen`/`RightOpen` keep meaning *shown*. A node selection
always re-raises the inspector with the **Properties** tab active — even when the user had railed
it after switching to Layers (the selection pins the tab; the palette returns to its rail).

## Embedded viewers (Fáze 9)

A host that embeds the editor as a **viewer** (the Modeling preview and its "Open in editor"
dialog) drives it through these additive knobs — never through CSS on the editor's internal DOM
(the `Preview_css_has_no_selectors_on_diagram_editor_internals` guard). Every default is today's
behavior, so a host that sets nothing sees no change:

| Knob | Type / default | Effect |
|---|---|---|
| `ShowPageTabs` | `bool`, `true` | `false` drops the `.tm-diagram-editor__page-tabs` row in EVERY layout (a single-page preview has nothing to switch). Page switching stays available by setting the document's own `ActivePageIndex` (the host owns the `Document` reference) — the row is removed, not hidden with CSS. |
| `FitToViewAsync(mode)` | `DiagramFitMode mode = Page` | Public zoom-to-fit (final UX review M5): asks the JS engine for a zoom-to-fit and re-renders the zoom label. `DiagramFitMode.Page` (default) is today's both-axes fit; `DiagramFitMode.Width` scales by the CONTAINER WIDTH only — a taller-than-box diagram overflows (scrolls) instead of shrinking. `TmDiagramCanvas.FitToView(mode)` mirrors it: ONE canvas fit path applies the page-view margin and reports the FINAL scale (after the margin) to the zoom label. |
| `FitOnDocumentLoad` | `DiagramFitMode?`, `null` | Fits ONCE after the first render of a NEW document identity. The same document never re-fits; a replaced document does; user zoom afterwards wins. `Width` is the embedded mobile preview's first-load fit. The fit stays OWED across a canvas remount (a mobile↔docked flip remounts `TmDiagramCanvas`): the editor re-arms it on the finally mounted canvas, which fits exactly once. |
| `ShowMobileZoomOverlay` | `bool?`, `null` | The floating − \| % \| + \| fit pill rule: `null` keeps today's rule (`IsMobileLayout && ShowToolbar &&` the Zoom group); `true` shows the pill on a mobile layout even chrome-less (`ShowToolbar=false`); `false` never shows it. The docked bands keep the status-bar zoom. |
| `MinimapInitiallyCollapsed` | `bool`, `false` | Seeds the minimap card (desktop) / floating overlay (tablet) collapsed ONCE at initialization. The user's own toggle wins afterwards; the mobile X1 rule (minimap hidden, "⋯" toggle) is unchanged. The Modeling tablet dialog seeds it from the editor's resolved mode. |
| `PreferredStencilIds` | `IReadOnlyList<string>?`, `null` | Fáze 15 (the Modeling "Open in editor" notation palette): stencil ids pinned as the FIRST toolbox library — order preserved, unknown ids ignored — while every other library starts collapsed (a live search still expands matches across the WHOLE library). `null` keeps today's toolbox (a set→null transition restores exactly the palettes the pinned pass collapsed; the user's own collapses survive). The pinned section carries `data-library-id="notation-palette"` and `data-pinned="true"`; its label renders ONCE — on the single palette's own collapsible category header, never as a repeated library header. On a mobile layout the pinned library is the "first category" for `CollapseCategoriesExceptFirst`. A pinned stencil that also belongs to a native library is listed in BOTH places (the pinned row for the notation context, the native row for its category) — that duplication is intentional; inserting from either creates the same stencil. |
| `PreferredStencilsLabel` | `string?`, `null` | Label of the pinned library (the Modeling dialog passes the notation profile's display name), rendered on the pinned palette's category header. Null falls back to the localized `TmDiagramToolbox_PreferredDefault`. Ignored while `PreferredStencilIds` is unset. |
| `SnapDocumentOnLoad` | `bool`, `true` | Whether a LOADED document is re-snapped to `GridSize`. A layout-persisting host (the Modeling preview and its dialog) passes `false` — a load must never turn into a layout edit; the interactive snap (drag, drop, resize, keyboard nudge) keeps working with the configured grid, and `GridSize="0"` is a valid "snapping off" setting (every division site is guarded). |

### `TmDiagramStencilIcon` (Fáze 15)

The public small stencil preview (`StencilId`, `Size`, `Class`) — the same text-trimming pipeline
the toolbox tiles use, for hosts that present stencils outside the toolbox (the Modeling palette
and legend embed it instead of duplicating the SVG). Always `aria-hidden="true"`: the surrounding
row owns the visible label. A stencil id the registry does not know renders the generic fallback
shape (`data-fallback="true"`; the edge kind falls back to the edge glyph). `Size` is a CSS box
size applied to width and height (default `32px`).

```razor
<TmDiagramStencilIcon StencilId="bpmn2.task.user" Size="1rem" />
```

`diagram-editor.js` `fitToView(container, padding, mode)` keeps its two-argument contract: the
third `mode` argument is additive (`'width'`), so a host calling the old signature gets today's
page fit. The width mode scales by `containerWidth / contentWidth` (padding included) capped by
`FIT_MAX_SCALE`, TOP-aligns shorter-than-box content (`minY - padding` is the visible top edge —
the content pins to the band's top instead of floating centered) and keeps `minX - padding` as
the visible left edge. `addPageViewMargin` reports the zoom AFTER the margin (the final, smaller
scale) through `OnZoomChanged`.

```razor
@* A chrome-less mobile viewer with zoom buttons and a fit-to-width first load *@
<TmDiagramEditor Document="@doc"
                 ReadOnly="true"
                 ToolbarPreset="DiagramToolbarPreset.Viewer"
                 ToolbarGroups="DiagramToolbarGroups.Zoom"
                 ShowPageTabs="@(doc.Pages.Count > 1)"
                 ShowToolbar="false"
                 ShowMobileZoomOverlay="true"
                 FitOnDocumentLoad="DiagramFitMode.Width" />

@* A tablet-dialog editor whose floating minimap starts collapsed *@
<TmDiagramEditor Document="@doc" MinimapInitiallyCollapsed="@isTablet" />
```

## Escape ordering (capture consumers)

The editor is frequently layered inside a host overlay (a `TmModal` dialog). The core
`tm-focus-trap.js` honors Escape on a document **bubble** keydown listener, so every editor Escape
consumer registers in the **capture** phase on `document` and runs before any bubble listener —
the ordering against the trap is deterministic, not registration-order dependent. A consumer that
actually handles the Escape marks it (`preventDefault()` + `e.tmEscapeHandled = true`, both
honored by the trap and by later consumers).

**One press closes exactly ONE layer — the topmost one** (confirmed ordering, Fáze 10):

1. **The custom context menu** — while open (`_menuOpen`) it owns the Escape through its own
   capture-phase key handler, and the other consumers SKIP (`_onSearchEscape` returns early), so
   a search panel or view menu never closes under it. The menu's handler marks the event the
   same way.
2. **The open "⋯" view menu** (stamped `data-open`): Escape closes the menu — through the
   additive `TmDiagramCanvas` parameter `OnCloseViewMenu` — and outranks the search panel.
3. **The open search panel**: Escape closes it through `OnCloseSearch` (the editor closes the
   panel and refocuses the canvas container so the focus does not drop to `body`). A host overlay
   behind the editor stays open. Both consumers only fire while the focus is inside the editor
   root, so an Escape typed elsewhere is never stolen.
4. **An inline edit** (the `.tm-diagram-edge-label-input` foreignObject input, a
   `.tm-diagram-node__inline-input`/`-textarea` section editor, a swimlane header or a table
   cell): the Escape is CONSUMED — the edit CANCELS (the value reverts, nothing is pushed to the
   undo stack) and a host dialog stays open; the NEXT Escape continues with the order above. The
   canvas' capture consumer resolves the owner — a node editor through its registered
   `TmDiagramStencilShape` (`CancelActiveEditFromJs`), everything else through the canvas'
   `[JSInvokable] OnInlineEditEscape` (`CancelEdgeLabelEdit`). The Blazor `@onkeydown` Escape
   branches on the inputs themselves stay as idempotent fallbacks. After the cancel the focus
   returns to the canvas container (the JS node branch focuses `container` with
   `preventScroll`; the edge-label path goes through `FocusCanvasAsync`) — the edit input
   unmounts and the focus must not drop to `body`. Because both capture listeners see the SAME
   event, `_onKeyDown` skips a handled Escape entirely (a `defaultPrevented || tmEscapeHandled`
   guard is the first line of its Escape branch) — the inline-edit cancel never ALSO clears a
   non-empty selection on the same keypress.
5. **A running gesture or a non-empty selection** (rotate, pending/drawing edge, waypoint or
   whole-edge drag): the canvas key handler consumes the Escape and cancels the session.
6. **Nothing to consume** (empty canvas, no session): the canvas handler does NOT call
   `preventDefault()` — the Escape keeps bubbling, which is what lets the host dialog close.
   (Before the fix the canvas consumed every Escape unconditionally, and whether the editor or a
   host dialog won depended on listener registration order.)
   The page-tab rename field is consumed the same way (phase 42): its Escape discards the draft through the Blazor handler and is marked handled, so the dialog behind the editor stays open.

The custom context menu is flagged open SYNCHRONOUSLY (`inst._menuOpen = true` before the
deferred placement `setTimeout`), so an Escape typed between the open call and the placement
already sees `_menuOpen` and cannot close a surface under the still-opening menu.

## Motion

Under `prefers-reduced-motion: reduce` the search-match pulse, template-card hover lift,
connect-arrow/swatch scale, layers-panel width and colour transitions are disabled (a static
highlight replaces the pulse). `ReducedMotionSelectorTests` scans this package's stylesheets for
both the media query and the motion-suppressing rules.

## Canvas tokens (paper and ink)

Since TG-004 (plan 92e96b25, phase 4) the drawing canvas is THEME-RELATIVE: a diagram page is a
canvas surface, not a printed page, so in a dark theme the page and everything painted on it
flips to the dark steps the headless `DiagramSvgPalette.Dark` export already ships — a dark
diagram shows **no white sheet**. The catalogued `--tm-canvas-*` tokens (declared in
`tokens.css`, re-declared on the dark roots and re-pinned in the light island in
`tokens-dark.css`) carry the paints:

| Token | Light | Dark |
|---|---|---|
| `--tm-canvas-paper` | `var(--tm-paper)` (white) | `#27272a` (Dark `DefaultNodeFill`) |
| `--tm-canvas-paper-ink` | `var(--tm-paper-ink)` | `#e5e7eb` (Dark `DefaultNodeStroke`) |
| `--tm-canvas-paper-ink-muted` | `var(--tm-paper-ink-muted)` | `#a1a1aa` |
| `--tm-canvas-paper-border` | `var(--tm-paper-border)` | `#3f3f46` |
| `--tm-canvas-grid` / `--tm-canvas-grid-strong` | `#e5e7eb` / `#d1d5db` | `#3f3f46` / `#52525b` |

The PRINTED paper surfaces (report designer, document pages) are the untouched exception: the
`--tm-paper*` tokens stay theme-invariant light literals, declared only in `tokens.css` and never
re-declared in `tokens-dark.css` (`DiagramCanvasBackdropTokenTests.Paper_stays_theme_invariant`
guards that rule).

The area OUTSIDE the page follows the theme since carry-forward F8 m5: the
`.tm-diagram-page-backdrop` rect paints `--tm-diagram-backdrop` — a package alias of the generic
core `--tm-canvas-backdrop` token. Light keeps the historical paper-backdrop gray; the dark theme
roots sink it to zinc-950 (`#09090b`) so the zinc-800 page floats on it at ≥1.2:1 (the workspace
tone measured only ~1.19:1 against the page and the page edge disappeared). Hosts restyle the
backdrop by overriding `--tm-canvas-backdrop` (on
`[data-theme="dark"]`/`.tm-dark` and `:root` together, or `:root` for both themes) or
`--tm-diagram-backdrop` per canvas; **overriding `--tm-paper-backdrop` only applies in LIGHT
themes now** — the dark theme roots re-map the canvas token and win over `:root` by source
order.

Everything painted ON the page (node bodies, edge-label pills, cardinalities, swimlane bands,
the collapse toggle) resolves the canvas-scoped aliases declared on `.tm-diagram-canvas`:

- `--tm-diagram-backdrop` — the page-backdrop fill (alias of the generic `--tm-canvas-backdrop`).
- `--tm-diagram-paper` — the page fill AND the fill of the shipped BPMN node stencils (alias of
  `--tm-canvas-paper`: white in light, `#27272a` in dark). Edge-label pills reuse it so the edge
  stroke never runs through the text.
- `--tm-diagram-node-stroke` — the OUTLINE of the shipped BPMN node stencils (alias of
  `--tm-canvas-paper-ink`). A host or a high-contrast theme recolours every BPMN shape by
  overriding the two `--tm-diagram-*` paint tokens.
- `--tm-diagram-node-ink` — the node/label ink (alias of `--tm-canvas-paper-ink-muted`).
- `--tm-diagram-node-ink-on-fill` — label ink on a **coloured** stencil fill (Fáze 8c). Light `#4b5563` (gray-600, today's visible ArchiMate/BuiltIn/Extended ink); dark `#e5e7eb`. `--tm-diagram-node-ink` itself is unchanged (muted labels on paper).
- `--tm-diagram-stencil-stroke-on-fill` — outline of a coloured stencil. Light `#1f2937` (today's ArchiMate/Extended stroke); dark `#e5e7eb`. Dedicated so the Light SVG export can keep `#1f2937` while `--tm-diagram-node-stroke` stays `#111827` (DIAGRAM-STENCIL-THEMED-FILLS R2).
- `--tm-archimate-{business|application|technology|motivation|strategy|physical|implementation|cross}-fill` — ArchiMate 3 layer fills. Light values ARE the 2.12.0 hexes (`#cfe8ff` application, …); dark is a 900-step of the same family (`#1e3a8a` application, …) so on-fill ink holds ≥4.5:1.
- `--tm-diagram-stencil-{yellow|red|blue|orange|green|amber}-{fill|stroke|ink}` — BuiltIn family paints (sticky-note, project.risk, …). Yellow `#fef08a` is its own token, not amber `#fefce8`. Light yellow/amber strokes `#ca8a04` stay under 3:1 on their fills (frozen 2.12.0 pixels; R7).
- `--tm-diagram-stencil-{slate|slate-muted|cyan|amber-100|amber-200|lime|lime-strong|sky|blue-100|green-100|yellow-100|teal|indigo|indigo-50|pink}-fill` — extra Extended fills (flowchart, ERD, C4, cloud, kubernetes).

The five `--stencil-*` tokens (`--stencil-fill`, `--stencil-stroke`, `--stencil-stroke-width`,
`--stencil-text`, `--stencil-accent`) are catalogued in `tokens.css` / `tokens-dark.css`: the
stencil ShapeSvg templates (BPMN 2.0, UML 2.5, Archimate 3, the extended and built-in sets) paint
with `var(--stencil-fill)` / `var(--stencil-stroke)` / `var(--stencil-stroke-width)`.
`TmDiagramStencilShape` emits those custom properties inline ONLY when the node's own style or
the stencil layout sets an explicit paint — otherwise the shape inherits the catalogued value,
which is the one override point for hosts and high-contrast themes. The BPMN stencils carry the
paints as `var(--tm-diagram-paper)` / `var(--tm-diagram-node-stroke)` with NO literal hex
fallback. Two consequences worth knowing:

- the **server-side export** (`DiagramSvgBuilder`) cannot resolve a `var()`: it looks the token
  name up in `DiagramSvgPalette.Tokens` (Fáze 8c) and otherwise maps the known `--stencil-*` /
  `--tm-diagram-paper` aliases to the palette slots. The node's own `Style.Fill`/`Style.Stroke` /
  `Style.Color` still wins over the stencil layout — an exported SVG is therefore always
  self-contained. Light maps `--tm-diagram-node-ink-on-fill` to `#111827` (today's `DefaultText`),
  not the canvas CSS `#4b5563`, so a Light export of an ArchiMate node stays pixel-identical to
  2.12.0 (R3);
- **print** (`@media print` on `.tm-diagram-editor` in `tokens.css`, R8) re-pins the coloured
  stencil fills, on-fill ink and stroke-on-fill to the light hexes so a dark-themed host does not
  print the 900-step fills on white paper. Hex lives in `tokens.css` (the colour-literal
  allowlist); `_diagram-editor.css` print only re-points the `--tm-canvas-*` / `--stencil-*`
  aliases to `--tm-paper*`.
- the **client export** (`exportViewportAsSvg`) copies the computed `--tm-diagram-paper`,
  `--tm-diagram-node-stroke`, `--tm-diagram-node-ink` AND the `--stencil-*` values onto the clone
  root, and the computed grid-line strokes onto the matching clone paths, so the serialized tree
  keeps the concrete paints the user actually saw (a serialized SVG has no stylesheet to resolve
  a `var()` against).

Swimlane bands paint with the SAME canvas tokens: the header background (a 6 % ink tint on the
paper — the light gray band in light mode, a subtly lighter dark band in dark mode), its ink, the
separators and the node collapse toggle stay legible on the page in both themes.

**Label contrast on a caller-chosen fill (KG-008).** The shipped stencils and the default
`DiagramStyle` hold WCAG AA: the label ink (`--stencil-text` / `--tm-canvas-paper-ink`) on the
default fill (`--stencil-fill` / `--tm-canvas-paper`) measures 12:1 in dark, and
`TmDiagramThemeE2ETests.BpmnCanvas_NodeText_HoldsAa_OnTheNodeFill_In_Dark` pins every label on the
BPMN scenario to ≥4.5:1 on the real canvas. The one deliberate exception is a **caller-supplied
`DiagramStyle.Fill`** (and an explicit per-section text colour): once a host picks a node fill, the
contrast of the label on THAT fill is the host's responsibility — the editor paints the style it
was given. Choose a light ink on dark fills and a dark ink on light fills (or set the section
`TextStyle` colour explicitly).

### Swimlane bands and the drag clamp

`data-swimlane="true"` marks a node whose stencil is a swimlane (a BPMN pool or lane) — a BAND the
user drags a child ACROSS. `_clampChildPosition` therefore leaves a child of a swimlane band
unclamped (the drop re-resolves the target lane in the Modeling host's layout diff), while a child
of a logical GROUP container is still clamped inside its parent. `TmDiagramCanvas` emits the
attribute only for a node with swimlane data.

A host that rebrands the diagram surface (e.g. sepia paper) overrides BOTH tokens by targeting
`.tm-diagram-canvas` or any deeper wrapper around one canvas — the declaration lives on the
canvas element itself, so an override needs no `!important` and must not be scoped to a
shallower ancestor than `.tm-diagram-canvas`:

```css
.my-diagram-host .tm-diagram-canvas {
    --tm-diagram-paper: #f5eeda;   /* sepia paper */
    --tm-diagram-node-ink: #4a3f2a;
}
```

`exportViewportAsSvg` copies the computed fills/colours of `.tm-diagram-page`,
`.tm-diagram-page-backdrop`, `.tm-diagram-edge-label__text` and the grid lines onto the
serialized clone, and the computed `--tm-diagram-*` / `--stencil-*` custom properties onto the
clone root, so an export taken under a host override (or in dark mode) carries the concrete
paints the user actually saw.

## Touch

Touch interactions run on the shared core helpers — `pointer-drag.js` (single-pointer drags with
long-press) and `pointer-gesture.js` (two-finger pinch/pan) — imported by the package's
`diagram-editor-touch.js`; see [touch-interaction.md](touch-interaction.md). Diagram specifics:

- Resize/rotate handles render an invisible hit area sized by `--tm-diagram-handle-hit`
  (`var(--tm-space-6)` = 24px, `var(--tm-touch-target)` = 44px on coarse pointers) so fingers can
  grab them. On a coarse pointer the n/e/s/w
  mid-edge resize hits do not render (they would sit exactly on the port hit circles); the four
  corners keep the full resize affordance.
- A **selected** node's ports get finger-sized invisible hit circles (`.tm-diagram-port-hit`,
  same `data-port-id`, rendered after the transform-handles group so they win the paint order;
  pointer-active only on a coarse pointer — on desktop they stay inert so the mid-edge resize
  handles and the small visible ports keep the mouse): a finger drag from a port draws an edge.
  **Occlusion rule:** the port only claims a press whose raw target is the port/hit circle itself
  or an edge corridor painting over it — a port buried under another control (a resize handle, a
  node body) is covered, not pressed. Connection points get NO hit circle: a stencil's connection
  points sit exactly on the resize handles (the default rectangle set is 4 corners + 4 midpoints +
  centre), so they stay reachable through the mouse-sized visible circle and the edge-corridor hit
  stack. Without `ShowConnectArrows` (mobile) no ports, connection points or hit circles render at
  all — no invisible dead zone on the touch surface.
- **Decorator pane paint order (review fix): buttons > gesture hit areas > visual handles.** Each
  selected node renders, in order, (1) `g.tm-diagram-node-handles` (the visible resize/rotate
  handles + their enlarged hit areas), (2) `g.tm-diagram-port-hits` (the finger-sized port hit
  discs) and (3) `g.tm-diagram-connect-arrows` (the quick-connect arrow buttons). A press lands on
  the topmost painted element — parking the arrows inside the handles group made the port hit discs
  cover them on a coarse pointer, so the arrows were unreachable by finger. Now they paint last and
  stay reachable; on a coarse pointer the CSS gives each arrow a 44px hit area (`--tm-diagram-connect-hit`,
  a `::before` inset) and offsets the wrap outward by `handle-hit/2 + gap` so the expanded hit
  clears the port hit discs (the N arrow also shifts sideways, clear of the rotate hit above the top
  edge). The JS transform sync keeps every `[data-node-id]` group glued to the node during drags,
  and a live resize hides the port hits and the connect arrows (stale positions). One more
  foreignObject fact: Chromium never synthesizes a compatibility click for a touch that starts in
  `foreignObject` content, so the touch module carries a dedicated arrow-tap session — a stationary
  press/release clicks the button (opening the connect dialog) and swallows the native click that
  follows, while a moved press stays a drag and never clicks.
- Pinch zooms and pans the canvas (`viewBox`-driven); a host that needs custom pinch behaviour
  cancels the drag from the pinch's `onStart`. Zoom is clamped to a single shared range
  (0.15–5.0, `DiagramZoomLimits`) on every path — wheel, pinch, `zoomTo`, fit-to-view and the
  zoom buttons — and a gesture past a limit clamps exactly to it instead of freezing.
- On tablet an edge draws from a finger/pen drag starting on a port (or the edge corridor of a
  connection point); on mobile only the connect dialog creates edges (G2).
- Long-press opens the context menu — **mobile only** as the F3 bottom sheet; on tablet and
  desktop it stays an anchored `position:fixed` menu that a finger can hit: opened by touch it
  carries `data-anchor="touch"` and is parked above the finger (flipping below at the top edge,
  `x + 16`, then clamped), its items are at least `--tm-touch-target` tall, a press ring grows
  under the finger during the hold, and the menu opens exactly once. **Release-click guard:** the
  compatibility click of the lifting finger is swallowed (armed per hold, plus a 350 ms window
  after the lift, scoped to this editor's menu), so the release never activates a menu item the
  user never pressed. A tap elsewhere while the menu is open dismisses it (`pointerdown` capture —
  touch taps included), as does starting a pan, a pinch or an edge draw.
- A tap is press/release only — tap-time behaviour hooks `onPress`, never `onEnd`.
- Toolbox tiles insert on tap; dragging a tile still performs drag-and-drop insertion.

## Node and edge DOM hooks

Three additive DOM hooks let a read-only host present an overlay WITHOUT touching the editor or
duplicating its renderer (used by `TmModelingViewer`, decision `MODELING-READONLY-VIEWER`). An
editor that writes none of them renders exactly what it always did:

| Hook | Source | Rendered as |
|---|---|---|
| `data-viewer-state` | `DiagramNode.Data["viewerState"]` (`highlight` / `diff-added` / `diff-changed` / `diff-layout` / `heatmap`) | attribute on `.tm-diagram-node` — the CSS hook a host styles (pattern + colour). A node without a state emits no attribute. |
| node badge | `DiagramNode.Data["viewerBadge"]` (a short glyph such as `+`, `~`, `↔`) | `<text class="tm-diagram-node__viewer-badge" aria-hidden="true">` in the node's top-right corner, painted over the body with the paper ink and a paper halo. |
| node / edge title | `DiagramNode.Data["viewerTitle"]` / `DiagramEdge.Title` | the group's FIRST `<title>` child — the accessible name and the pointer tooltip of a node or an edge. |

`data-model-element-id` and `data-source-id` are the generator's own hooks (the Modeling mapper
writes the semantic element id into node `Data`); a host maps a canvas selection back to its model
through them. Edges have no `Data` bag — their overlay state travels in `DiagramEdge.Style` and in
`DiagramEdge.Title`, and the element list carries their text equivalent.

## E2E anchors (stable selectors)

`data-testid="diagram-editor"` on the root; `.tm-diagram-editor__zoom-label`, `__toolbar`,
`__props-wrap`, `__page-bar` / `__page-tabs` / `__page-tab` / `__page-actions` (`data-testid="diagram-page-tab-{pageId}"` on each tab); the header toggles carry
`data-testid="diagram-editor-toggle-toolbox|inspector|minimap"`; mobile sheet content is
reachable through `aria-label` on the shared overlay-panel sheet. `data-tm-group`
values above are the stable toolbar anchors. Selectors removed in 2.9.1 (`__body`,
`__minimap-wrap`, `__toolbar-row`, `__toolbar-spacer`, `tm-toolbar-btn--active`, …): see
CHANGELOG 2.9.1 Breaking / Migration.
