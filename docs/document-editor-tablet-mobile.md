# Document editor - tablet and phone (redesign plan 146c7e1b, phase 8)

`TmDocumentEditor` lays itself out from its **own container** (`LayoutMode=Auto`, `data-layout` on the root, breakpoints 640 / 1024 - they
intentionally differ from `TmEditorShell`, which uses 768 / 1200). A forced `LayoutMode` pins a mode for hosts and tests. `data-layout` is the one
source of truth: the markup, the CSS and the tests all key off it, never off a viewport media query.

| | Desktop (>= 1024) | Tablet (640 - 1023) | Phone (< 640) |
| --- | --- | --- | --- |
| Regions | `nav` \| `doc` \| `inspector` | `doc` + the inspector as a side sheet in the SAME cell | `doc` only |
| Editing | full | full (decision G2) | viewing + light edits (decision G2) |
| Inspector | docked, open by default | ONE side sheet over the document, closed by default, opened by the edge toggle | sheets of the floating root (core bottom sheets), closed by default |
| Find | the inspector's context (results with "Page N", Replace as a sticky footer) | the same side sheet's context (replaces the tabs; `document-find-panel` test id kept, nothing floats) | its own full-height sheet (same panel, same footer) |
| Image / table | the inspector's context | the same sheet's context | a short bottom sheet on request ("Properties") |
| Outline / Pages | the left column | tabs of the side sheet (text tabs, like the dock) | icon tabs of the inspector sheet / "More" |
| Header | full | full, labels dropped | one row: title, state icon, Search, Undo, Redo, kebab |
| Ribbon | all tabs, priority overflow | all tabs | Home, Insert, Review, View; one tools row; "More" is a sheet |
| Chrome at the bottom | status bar | status bar | status bar + the action bar |

## Decision G2 - what a phone offers

On a phone: reading, navigation (Outline / Pages in a sheet), Find (and replace), comments, accepting / rejecting revisions, versions (viewing and
creating), B / I / U, lists, alignment, link, inserting an image and a symbol, undo / redo, save and the print preview. Filling a content control stays a
light edit.

From a tablet up only: page layout, managing styles (create, rename, delete), equations, the table and cell properties, the advanced image properties
(position, anchor, order), authoring of signing fields and comparing against sources. A phone gets the **short set** of an image (wrapping, alignment,
alternative text) and of a table (alignment) in a bottom sheet.

## Phone surface (phase 19)

The audit of what a phone can REACH - ribbon, command palette, mini toolbars, context menus and sheets - against decision G2. The table is a contract:
`DocumentEditorPhoneSurfaceTests` renders the editor on a phone and on a tablet and compares them, and it fails when this section stops naming an entry point.

| Surface | Tablet and up | Phone | Mechanism |
| --- | --- | --- | --- |
| Ribbon tabs | Home, Insert, Math, Layout, References, Review, View | Home, Insert, Review, View | `IsTabletOnlyTab` (`math`, `layout`, `references`) |
| Insert tab | `insertEquation` | not rendered | `PhoneRestrictedCommands` (hidden) |
| Insert tab, Signing group | `insertSigningField` (authoring of a signing field) | not rendered | `PhoneRestrictedCommands` (hidden) |
| Review tab | `compareDocuments`, `protectDocument`, `markEditableRegion` | not rendered (comparing, protecting and marking a region are authoring) | `@if (!PhoneLayout)` + `PhoneRestrictedCommands` |
| View tab | `showRuler`, `showBlocks` | not rendered; the zoom, automatic zoom, non-printing characters, print preview and Print stay | `PhoneRestrictedCommands` (hidden) + `@if (!PhoneLayout)` |
| Ruler | drawn when `ShowRuler` is on | never drawn, even when the host switched `ShowRuler` on (the parameter is kept) | `.tm-document-editor[data-layout="mobile"] .tm-document-canvas-ruler-shell { display: none }` |
| Command palette | lists every visible registry command | does not list the commands above (hidden, not merely disabled) | `DocumentEditorCommandState.IsVisible` is `false` for `PhoneRestrictedCommands` on a phone layout |
| Registry | `cellProperties`, `insertEquation`, `compareDocuments`, `insertSigningField`, `showRuler`, `showBlocks`, `protectDocument`, `markEditableRegion`, `mergeTableCells`, `splitTableCell` enabled | the same commands hidden and disabled (keyboard included) | `PhoneRestrictedCommands` (names match case-insensitively); `toggleRuler` is the alias of `showRuler` |
| Image mini toolbar (`TmDocumentImageWrapPanel`) | all seven wrap modes, position, text distances, anchor lock | short set: Inline / Square / Top and bottom (the current mode stays visible when it is another one and is NAMED next to its glyph), alt text, caption, replace, delete, "more options"; 44 px buttons; docked like the text toolbar | `ShortSet` parameter (`data-short-set="true"`) |
| Image sheet (`TmDocumentImageInspector`) | picture, size and rotation, wrapping, position, order, accessibility | wrapping, alignment, alt text | `ShortSet` |
| Table sheet (`TmDocumentTablePropertiesPanel`) | width, alignment, padding, background, border + the cell properties | alignment (with a visible word under each glyph) and a "Rows and columns" section of six labelled 44 px buttons (insert row below / above, column right / left, delete row / column) | `ShortSet`; the cell properties are rendered only off a phone; `RunTableSheetCommandAsync` |
| Table context menu | Cell properties, Table properties, merge / split cells, header row | Table properties (leads to the short table sheet) and the light edits (rows, columns, delete); `document-table-cell-properties`, merge, split and the header row are not rendered | `@if (!IsMobileLayout)` |
| Selection mini toolbar in a table cell | formatting buttons, then the four table quick actions | the table quick actions FIRST, a divider, then B / I / U, link, comment; font size, colour pickers, strikethrough and clear formatting stay in the ribbon. Docked above the action bar (`data-docked`), 44 px controls, scroll cue on the edges that hide more | `_document-editor-sheets.css`, `IsMobileLayout` in `TmDocumentEditor.razor` |
| Floating toolbars and the zoom pill while a sheet is open | shown | hidden (`IsPhoneSheetOpen`), back when the sheet closes (the selection is kept) | `TmDocumentEditor.razor` |
| Zoom | status bar, View tab, pinch / ctrl+wheel | the zoom pill (current zoom -> Fit page / Fit text column / 100 %), the View tab zoom and the two-finger pinch | `TmDocumentZoomPill`, `view/touch-pinch.mjs` |

Reachable on a phone and NOT restricted by G2, kept on purpose: delete table (table context menu), insert page break and symbol. (Protect document, mark editable
region, merge / split cells and the header row were tablet-only from the phase 19 fix round on.)

## Readable scale on a phone

A phone fits the A4 page to the column (about 0.4 at 390 px, text at 5 - 6 px) and keeps that as the default (decision `DE-PHONE-READABLE-SCALE`: no sideways
scrolling). The way to a readable size is one tap or one gesture away, and both are the reader's own zoom (the automatic fit lets go until "Fit page"):

- **The zoom pill** (`TmDocumentZoomPill`, bottom end of the document region above the action bar, hidden behind a sheet) shows the zoom and opens a menu:
  **Fit page** (the automatic fit, the engine's `resetZoom`), **Fit text column** (the engine's `fitTextColumn`: the scale at which the page WITHOUT its margins
  fills the column - about 0.57 on a 390 px phone - and the left margin is scrolled out of view) and **100 %**. The menu is a radio group and the entry that is the current zoom is the checked one (`role="radio"`, `aria-checked`, a trailing check icon): Fit page while the automatic fit is on, Fit text column until the reader zooms again, 100 % at exactly 100 % as a reader's zoom; a pinch to another scale checks none.
- **The two-finger pinch** on the document region: the shared core `pointer-gesture.js` `attachPinch` (touch pointers only; `view/touch-pinch.mjs` wires it to the
  engine's `pinchZoom`, one command per animation frame), with `touch-action: pan-x pan-y` on the viewport so one finger still scrolls and the browser's own page zoom
  does not run. Ctrl+wheel stays the engine's own handler.

A reading reflow (laying the document out at the column width, as the mobile mockups show) is the real fix and a layout-engine change; it stays a remaining task.

## One side sheet (tablet)

The inspector region shares the document's grid cell and overlays it (`pointer-events: none` on the region, the sheet itself takes the hits), so opening
or closing a panel never changes the width the page is laid out in. At most one thing is open in it: the tabs, an object (image / table) or find - the
editor swaps the content (`data-context` on the panel), it never stacks a second surface.

## Sheets (phone)

A phone has no inspector region. The inspector, find and the object sheet are `TmDocumentFloatingPanel`s of the floating root rendered with
`LayoutMode=Mobile` - the core `TmOverlayPanel` bottom sheet (top layer, focus, swipe, safe area). Only one is open at a time. Find and the inspector are
full height (`data-floating-kind="find"` / `"inspector"`), the object sheet keeps the content height. A finger on an object never opens a sheet by itself.

## Action bar (phone)

The core `TmMobileActionBar` (`Placement=StickyContainer`, so it sticks inside the editor, never against the viewport): Comments (with the review count as
a badge - the pending revisions plus the open comments; the summary banner is not rendered on a phone), Print preview, the primary Save and "More" (Find,
Revisions, Versions, Outline, Pages, Properties; Print to PDF is behind the header kebab only). The host's `HeaderActions` live behind the header kebab.

## The phone Home row

The row has room for B I U and a few 44 px controls. The core toolbar drops by count (lowest rank first, among equals the LATER control first) and never
backfills a gap, so the phone ranks are: B I U, the alignment menu and the bulleted list `Primary`; EVERY other command that goes through `CorePriority` /
`PhonePrimary` (link, comment, table, image, strikethrough, colours, the wide style / font selects) is `Secondary` on a phone and leaves first. The row's gutter
is 2 px (8 px left a 320 px row a few pixels short of the alignment menu and an empty strip). Result: a 320 px row is B I U + alignment, a 390 px row B I U +
alignment + the list. The published `data-priority` stays the registry's rank. The action bar's tiles take the gutters back below a 22.5 rem container so
"Comments" is never broken mid-word.

## Registry scope

`DocumentEditorCommandRegistry.PhoneRestrictedCommands` is `insertEquation`, `cellProperties`, `compareDocuments`, `insertSigningField`, `showRuler`,
`toggleRuler` (the alias) and `showBlocks` - the REGISTERED commands of the tablet-and-up set. On a phone layout they are hidden (`IsVisible` is `false`,
so the command palette does not list them) and disabled whatever the context says. Page layout and the style management are not registry commands: the
phone ribbon does not render them. See "Phone surface" below for the whole table.

## Not on a phone, on purpose

The compare dialog (comparing against sources: current / version / id / DOCX) is **not** offered on a phone (decision G2); a phone reads the result of a
version comparison (the diff, Unified, with the Older / Newer / Differences switch). Its screenshots therefore exist for the tablet and the desktop only. The
status bar of a phone keeps the save state only; the page / word counts, the zoom and the fullscreen switch are tablet-and-up. A full-width 1024 px
editor resolves Desktop on its own (>= 1024 of the editor's OWN width); pin `LayoutMode=Tablet` to see the tablet chrome at that width.

## Page width

The page is fitted to the width of the column by the canvas ENGINE (`PageFitMode`, default `Auto`), in every layout and not only on a tablet or a
phone: a container narrower than its page (plus gutters) shows the page as wide as the column - one text column, no sideways scrolling - and a column
that holds the page shows it at 100 percent (the fit never enlarges). The engine's resize observer re-applies the fit on every width change (a
rotation, the keyboard dismissing, a host resize), so Blazor keeps no pending flag; a layout switch asks the engine to resolve it once more because the
padding of the column belongs to the layout. The reader's own zoom wins over the fit until "Page width" / Reset zoom; a sheet never refits (it overlays
the column). `PageFitMode="Off"` restores the old fixed zoom, `FitWidth` makes the page always follow the column. The reader can always get back: the status-bar zoom menu entry "Automatic", the View tab's "Automatic zoom" and Ctrl+0 run the engine's `resetZoom`. A desktop container whose docked inspector would squeeze the page below 75 percent (about 1024 - 1136 px) keeps the desktop ribbon and navigation and shows only the inspector as the tablet sheet (decision `DE-AUTO-FIT-READABLE-FLOOR`, see the developer guide). A phone's reflow to a text column ("fit text column") instead of a scaled page is still open - see "Readable scale on a phone" (decision `DE-PHONE-READABLE-SCALE`).

## Touch

On a coarse pointer every control of the chrome is at least `--tm-touch-target` (44 px): header buttons, ribbon tabs and tools, side panel tabs and
close, the action bar tiles. The ribbon "More" and the print preview are the core mechanisms (no editor-owned overflow model).

## A bounded frame (`Height`)

With `TmDocumentEditor.Height` set (or in fullscreen, which is the same frame at `100dvh`) the editor is a frame of fixed height instead of flowing
in the page: `data-frame="bounded"` on the root. The tablet and the phone follow the same structure as in the flow, with these differences:

- **The document region is the scroller** (`[data-region="doc"][data-scroll-viewport="true"]`), in both axes. The page itself does not scroll, so the
  status bar is always on screen and the horizontal scrollbar of a page wider than its column (`PageFitMode.Off`, a pinned zoom) is at the bottom of the
  visible workspace, not at the end of the document.
- **The tablet's side sheet** keeps its sticky parking, now inside the frame: it sits at the top edge of the scroll area (the ribbon is outside the
  scroller, so the published ribbon size is 0 there) and caps itself by the frame (`--tm-document-frame-block-size`), never by the viewport.
- **The phone's action bar** is the last in-flow row of the frame, under the workspace (and the status bar, when it has something to say): it does
  not float over the document. The safe-area inset is the core bar's own bottom padding - the editor adds none on top (that would double it). The phone sheets stay in the floating root, outside the size
  container.
- **The on-screen keyboard** covers the bottom of the layout viewport without shrinking it. A bounded phone frame attaches the core
  `tm-visual-viewport.js` to its root (only while it is bounded AND a phone, detached otherwise) and gives the covered gap up as bottom padding
  (`--tm-visual-viewport-inset-block-end`), so the status bar and the action bar stay above the keyboard; the version and compare dialogs opt in to
  `TmModal.TrackVirtualKeyboard`. The floating mini / object toolbar is clipped against the doc-region scroller (hidden as
  `canvas-selection-scrolled-out` once the selection leaves it, clamped inside it while partly visible).
- Everything keys on `data-frame` and `data-layout`, so a frame bounded inside a narrow host is the same on a wide screen; a pinned `LayoutMode` is
  unaffected. See "The bounded frame" in [document-editor-developer-guide.md](document-editor-developer-guide.md).

## Page thumbnails in the sheets (phase 16)

The tablet / phone Pages tab holds the same `TmDocumentPageNavigator` as the desktop column, so its pages are real, lazily painted pictures too (`PageThumbnailMode.Auto`).
The sheet mounts the navigator only while the Pages tab is open: opening it attaches the thumbnail module (the pages near the sheet's viewport paint first), closing it or
switching the tab detaches it and gives every canvas back. The grid is `repeat(auto-fill, minmax(var(--tm-space-20), 1fr))`, so a wider sheet shows more columns; the cards stay
tappable (the page button is the whole card). See [the developer guide](document-editor-developer-guide.md#page-thumbnails-phase-16).
