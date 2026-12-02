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
| Zoom | status bar, View tab, pinch / ctrl+wheel | the zoom pill (current zoom -> Fit text to screen / Fit page / Fit text column / 100 %), the View tab zoom and the two-finger pinch (the text size in the reflow) | `TmDocumentZoomPill`, `view/touch-pinch.mjs` |

Reachable on a phone and NOT restricted by G2, kept on purpose: delete table (table context menu), insert page break and symbol. (Protect document, mark editable
region, merge / split cells and the header row were tablet-only from the phase 19 fix round on.)

## Reading reflow on a phone

A phone used to fit the A4 page to the column (about 0.4 at 390 px, text at 5 - 6 px). Since phase 31 (decision `DE-PHONE-READING-REFLOW`, which replaces the open part of
`DE-PHONE-READABLE-SCALE`) the phone's DEFAULT is the **reading reflow**: the engine lays the same model out at the width of the column, so the body text is at least 16 CSS px (the reading scale
starts at `max(1, 16 px / body)`, at most 1.25: a document with an 11 pt = 14.67 px body reads at 110 %, a 12 pt one at exactly 1), there is no sideways scrolling, and the document
looks like the mobile mockups (one text column, the paper edge to edge). The reader can always switch (the zoom pill), and `TmDocumentEditor.PhoneReadingMode`
(`DocumentPhoneReadingMode.Reflow` default | `FitPage`) is the host's default.

**Migration - the phone default changed.** A host or a test that relied on the scaled A4 page as the phone view (for example one that pinned `PageFitMode="Off"` to read a
fixed zoom, or asserted the fitted percent) sets `PhoneReadingMode="FitPage"`: that is exactly the pre-reflow behaviour. Tablet and desktop are unchanged.

### What the reflow is - and is not

- **It is a presentation of the LAYOUT, not of the document.** The model, its page settings and every consumer that must paginate for real keep the paged A4 layout:
  the export (DOCX / PDF / the headless layout snapshot), the print and the print preview (the preview suspends the reflow, the reader's choice is back after it), the page
  images, the page thumbnails of the Pages sheet, the page count and the "Page N" of a find result. Those readers ask the engine for the PAGED render
  (`CanvasDocumentEngine.getPagedRender()`: the live render outside the reflow, a complete layout built on demand and cached per model reference inside it, painted never).
  "Go to page N" scrolls the reflow to the first block of the ORIGINAL page N. The node test `layout/__tests__/reflow-layout.test.mjs` pins that the model is byte-identical.
- **View state, not a zoom.** `view.reflow = { active }` sits next to the zoom (view/view-modes.mjs). `enterReflow` (alias `setReflow { active: true }`) switches it on with the
  text scale 1 and no automatic fit; `exitReflow` leaves it for the paged page at a reader's 100 %; the paged zoom commands (Fit page = `resetZoom`, `fitWidth`, `fitTextColumn`,
  `fitPage`, `multiplePages`, `setAutoFit`) leave it too, and the automatic fit observer's `applyAutoFit` stays a no-op in it. The state is reported to the host as
  `CanvasEngineFormattingState.ZoomReflow` and in the view-change key, so the zoom pill's checked entry follows.
- **The layout input is `reflow`** (`layoutCanvasDocument` / `buildDisplayList` option, `layout/reflow.mjs`): `width` = the column in layout units, `gutter` (20) = the side
  margin of the text column, `chunkHeight` (3000), `topInset` (16), `bottomInset` (24). Every section takes the column as its page, one column, no line numbers; the layout cache
  key gains the reflow signature, so a reflow never poisons a paged layout (node-tested against a fresh layout, both ways).

### Decisions

| Question | Decision | Why |
|---|---|---|
| Galley: one endless page or pages? | A galley of **seamless chunk pages** (3000 px, zero vertical margin, no gap, no frame or guides - only the paper fill); the first has a top inset, the last is trimmed to its last line plus an inset | A canvas has a hard backing-store size (an iOS canvas is limited to about 16 M pixels), so one endless page cannot be painted; a line never straddles a seam, a block that does not fit at a seam (a tall picture, a table row) starts the next chunk. The engine's page virtualizer paints only the visible chunks |
| Tables wider than the column | The table is clamped to the text column; the columns keep their proportions but **never shrink below their longest word** (+ padding), so a word is never broken in the middle of a cell. When the words only fit with less padding the cell padding is halved (never below 2 px). A table whose longest words cannot fit even then keeps the proportional fit (and breaks the word). **No inner horizontal scroll** | A canvas has no scrollable element; sideways scrolling inside a table would also break the hit test and the caret. "propertie / s" is unreadable; a halved padding costs nothing |
| Pictures and drawings | Always inline, never wider than the text column, the aspect ratio kept, never enlarged, centred. A floating picture BLOCK and a floating drawing RUN inside a paragraph (a memoized projection of the model, never a change of it) both become inline | Square / Tight wrapping needs a page; beside-text floats would squeeze a 330 px column |
| Header, footer, page guides, ruler | Not drawn in the reflow (they are page furniture, **neither repeated nor drawn once** - phase 41, `DE-REFLOW-NOTES-BLOCK`); the ruler is hidden. Fit page shows them | A header is a per-page device and a galley has no pages; one copy at the top and one at the bottom would only be noise the reader has to scroll past |
| Footnotes and endnotes | Shown twice, see "Notes in the reflow" below: a closing **Footnotes / Endnotes block** at the end of the galley and the text of a note in a popover (a sheet on a phone) on its reference marker | A footnote area belongs to the bottom of a page; a galley has none, but the reader must still be able to read the note |
| Page breaks and section breaks | A hard break is a zero-height marker (the caret still lands on it) plus a 16 px gap; a section break only switches the section the following blocks belong to; a column break is a marker | There is no page to end |
| Pinch | **The pinch is the reader's text size**, not off: the text scale (0.75 - 3) is applied by relaying the column out at `column / scale`, so the page is always as wide as the column and nothing scrolls sideways. During the gesture the canvas is only repainted; one relayout runs when it settles (120 ms debounce) | Turning the pinch off would take the only way to enlarge text away from a reader who needs it |
| Where is the reader after a relayout? | A BLOCK anchor (the block at the top of the view and the fraction of that block's whole height, `view/reflow-anchor.mjs`), captured before and restored after every layout change: entering / leaving the reflow, a resize or rotation, the text size. A block the progressive layout has not reached yet completes the layout once | Page + fraction (what the paged fit uses) means nothing across a change that moves a paragraph to another page |
| Page numbers while the reflow is on | The phone's status bar shows no page counts (G2); "Page X of Y" anywhere else (the Pages sheet, the find results) is the ORIGINAL page (block -> page map of the paged layout, `DE-STATUS-PAGE-FOLLOWS-VIEW` kept: the active page is the page of the block at the top of the view) | The pages are the document's, the galley is a way of reading it |

### Entering and leaving

The editor (not the engine) decides when a phone reads in the reflow: it sends `enterReflow` when the engine is ready on a phone layout, when the layout resolves to a phone and
when `PhoneReadingMode` changes to `Reflow`; it sends `resetZoom` (the automatic fit) when the layout leaves the phone or the mode changes to `FitPage` while the reflow is on.
What the reader chose on a phone is theirs: a paged zoom (Fit page, Fit text column, 100 %, a View-tab fit) is remembered until they pick Reflow again or the layout leaves the
phone, so a render or a layout report never pulls them back. A print preview that fits the page by itself is not taken for that choice; the reflow returns after it.
A resize, a rotation or a layout switch re-measures the column (the engine's own observer, plus an `applyAutoFit` after a layout switch) and relays the galley out at most once per 120 ms.

### The zoom pill

`TmDocumentZoomPill` (bottom end of the document region above the action bar, hidden behind a sheet) shows the zoom - in the reflow "Text 110 %", the reader's TEXT size (its accessible name adds the ORIGINAL page, "Text size 110 %, fitted to screen, page 3 of 12"), with a chevron that marks it as a menu -
and opens an APG menu of four `menuitemradio` entries, in this order:

- **Fit text to screen** (`document-zoom-pill-reflow`, the engine's `enterReflow`, a book icon, set apart from the page zooms by a separator) - checked while the reflow is on, whatever the text size;
- **Fit page** (the automatic fit, `resetZoom`);
- **Fit text column** (the engine's `fitTextColumn`: the scale at which the page WITHOUT its margins fills the column - about 0.57 on a 390 px phone - the left margin is scrolled out of view);
- **100 %** - the PAGE at 100 % (it scrolls sideways; `exitReflow` while the reflow is on, a plain `setZoom 100` otherwise).

The checked entry is the current view: Reflow while the reflow is on, Fit page while the automatic fit is on, Fit text column until the reader zooms again, 100 % at exactly 100 % as
a reader's page zoom; a pinch to another page scale checks none. One tab stop (the checked entry, else the first enabled one), arrows / Home / End move the focus over all four
(wrapping, skipping a disabled Fit page), Space / Enter pick. `ShowReflow` (default `false`, so a standalone pill keeps three entries) is turned on by the editor.

- **The two-finger pinch** on the document region: the shared core `pointer-gesture.js` `attachPinch` (touch pointers only; `view/touch-pinch.mjs` wires it to the
  engine's `pinchZoom`, one command per animation frame), with `touch-action: pan-x pan-y` on the viewport so one finger still scrolls and the browser's own page zoom
  does not run. In the reflow it is the text size (above); on the paged page it is the page zoom. Ctrl+wheel stays the engine's own handler.

Captions and other styled text follow their own style times the reading scale (a 9 pt caption is about 13 px) - they are not enlarged separately. On a phone the FITTED page (Fit page) hides
the body outline, the margin guide and the empty header / footer outlines (they are noise at 0.4) and draws its edge with the strong border token; the header / footer text stays.

Not covered by the reflow (stated, not hidden): headers / footers are not drawn on the galley (Fit page shows them); a reader who wants the page furniture on a phone uses Fit page.

### Notes in the reflow (phase 41, decision `DE-REFLOW-NOTES-BLOCK`, an extension of `DE-PHONE-READING-REFLOW`)

The paged page prints a footnote under the text of its page, the endnotes on the last page. The galley has no page to put them under, so before phase 41 the reflow drew the reference
marker and nothing else - a reader of a phone never saw a note. The notes now come back in two ways, both read-only (a note is edited in the paged page, G2):

1. **A closing block at the end of the galley.** A "Footnotes" heading (footnotes in document order), then an "Endnotes" heading (only the kinds the document has get a heading), then one
   numbered paragraph per note block: the marker, the text, a back link arrow (the return arrow, in the ink). It is laid out by the SAME paragraph pipeline as the body (it wraps, breaks across the seams of the galley,
   and the galley ends under its last line), as a **projection of the layout input** exactly like the floating drawings (`layout/reflow-notes.mjs`, `projectReflowModel`): the model is never
   touched and a paged layout (Fit page, export, print, the thumbnails) never contains it. The blocks carry the reserved id prefix `reflow-notes:`, are memoized by the notes collection (a
   keystroke in the body keeps the very same objects, so the layout cache and the typing budget of phase 24 stay warm) and are **dropped from the selection layout**: they are painted, but
   no click, arrow key, find or caret can land in them. The reference marker of the body is drawn as a bold superscript in the galley (the model keeps its plain marker). Headings come from
   the engine option `reflowNotes` (localized by the host, part of the reflow signature - a heading is canvas text) and default to English.
2. **A tap on a reference marker opens the note.** The engine keeps tap targets - the box of every reference marker of the body (also inside a table cell) and of every back link - next to
   the selection layout (`reflowNoteTargets`). A click that lands within 12 layout units of a marker (a finger on a 10 px superscript) raises `OnNoteActivated` /
   `CanvasEngineNoteActivation { NoteId, NoteType, Marker, Text, Source, Anchor }` - the note text and the marker's viewport rectangle travel with the event, so the host reads no model. The
   editor shows `TmDocumentNotePopover` on the shared floating frame (a popover anchored to the marker; a bottom sheet on a phone - the core `TmOverlayPanel` decides): title "Footnote 1" /
   "Endnote i", the text as plain encoded text (line breaks kept), a line for a note without text, a visible Close. A tap on the back link of the closing block scrolls to the block of the
   reference (`scrollToBlockInReflow`). A drag or a double click that ends on a marker selects text, it does not open a note.

**Formatting and safe hyperlinks (phase 50, decision `DE-REFLOW-NOTES-RICH-INLINE`).** A note keeps its inline formatting in both places. The sheet / popover receives, next to the plain `Text`, the structured
`CanvasEngineNoteActivation.Content` (`DocumentNoteInlineBlock` > `DocumentNoteInlineParagraph` > `DocumentNoteInlineRun { Text, Bold, Italic, Underline, Strike, Script, Code, Href }`, built by `noteInlineModel(note)` in
`layout/reflow-notes.mjs`; a field or a token reads as its display text) and `TmDocumentNotePopover` renders it with components - `<strong>`, `<em>`, `<u>`, `<s>`, `<sup>`, `<sub>`, `<code>`, `<a>` - never with a `MarkupString`;
the text is always an encoded text node, so a `<script>` in a note is shown as text. A hyperlink becomes an `<a target="_blank" rel="noopener noreferrer">` only for http, https, mailto, tel and relative references
(`DocumentNoteInlineLinks.IsSafeHref` / `Normalize` in C#, `isSafeNoteHref` / `normalizeNoteHref` in JS, tested against the shared `tests/TestData/document-editor/note-href-vectors.json`); `javascript:`, `data:`, `file:`, `//host` and the like render as the text of the run. The dialog is described by the container of all paragraphs. A host or an engine
that sends no `Content` gets the plain paragraph as before. The closing block carries the same marks into the paragraph pipeline (bold, italic, underline, strike, scripts, size, colour, a link underlined like in the body; a refused link
loses its link mark; the back link stays last), and a **tap on a hyperlink of the closing block opens it** (`reflowNoteTargets` role `link`, the 24 css px touch area without the marker's 12 px slop, `window.open(..., 'noopener,noreferrer')`): the block is no text with a caret,
so there is no Ctrl+click on a phone. Real devices (iOS Safari, Android Chrome, VoiceOver, TalkBack) are still a manual check; the emulated-iPhone E2E is `DocumentEditorReflowNotesMobileE2ETests`.

**Keyboard path.** With the caret just AFTER a reference marker (never before it: a caret before the marker belongs to the word that follows) in the reflow, **Ctrl+Enter** (Cmd+Enter), the **context-menu key** or **Shift+F10**
opens the same popover (`openNoteAtCaret`, `source: Keyboard`); the popover takes the focus, Escape / Close / Done hand it back to the canvas (once, through the panel's `OnRestoreFocus`). The engine answers "handled"
only for a collapsed caret that has just passed a reference while the galley is on screen - everywhere else Ctrl+Enter is the plain Enter, Shift+F10 is the ribbon key and the context-menu key is the browser's. Ctrl+Enter is
only the reflow alias: it is reserved for a future page break outside the reflow, which is why the context-menu key / Shift+F10 are the lasting path. A popover closes when the canvas scrolls or resizes or the zoom changes (its anchor
moved) and gives the focus back when it was inside the panel; a bottom sheet is anchored to the screen, so it stays (`TmDocumentFloatingPanel.IsSheetChanged`). **Screen readers**: the dialog and its frame are described by the
note text (`TmDocumentFloatingPanel.DescribedById` -> `aria-describedby`), and the accessibility mirror (all layouts, not only the reflow) reads a reference as "Footnote 1" with `aria-details` pointing at its note, plus -
while the reflow is on - `aria-keyshortcuts="Control+Enter"` and an `aria-description` hint; the notes follow the body as two `<section aria-labelledby>` regions, each with an `<h2>` and an `<ol>` whose items have ids.

**Touch area, ink, typography.** A reference marker is a 10 px superscript, so the hit area is sized in CSS px whatever the text scale: at least 24 px per axis around the marker plus 12 px of slop (`findNoteTarget`, scale-aware),
and the slop never steals a tap from the text of another run (the marker itself always wins). A press on a marker, a back link or anywhere in the closing block is cancelled on `mousedown` (no caret placement, the hidden input takes no
focus, so no soft keyboard opens under the note); the click opens the note. The markers and back links are painted in the canvas accent token (`--tm-document-canvas-note-ink`, the palette entry `noteInk`), darkened until it reads at
4.5:1 against the paper (`noteInkOnPaper`). A heading is bold at about 1.15 x the body with 24 pt above it; the paragraph pipeline has no borders, so there is no rule over the block (stated, not hidden). The back link is the return
arrow and puts the caret right after the marker. A line never breaks at a marker: the line breaker keeps the word before it, the marker and the characters after it together (a `noBreakGlue` mark on the galley's reference run).

**Headers and footers** are not part of the galley; the zoom pill's "Fit text to screen" entry carries the localized hint `TmDocumentEditor_ReflowHeadersHint` ("Headers and footers are shown in Fit page") as its title and
`aria-description`. **Find** does not match the text of a note while the galley is on screen: the notes block is a presentation of the layout, not text of the model the search walks (Fit page keeps finding it in the page areas of the
paged layout). Note FORMATTING (bold, links inside a note) is shown as plain text in the popover and the block keeps only the note's own marks - a richer note view is not part of this phase.

**Device checklist (manual).** On a real phone: a tap on a marker opens the sheet without the soft keyboard; the 24 px touch area finds a 10 px marker without catching the word beside it; the back link lands the reader right after the
marker; the sheet's text is readable at the largest system text size.

Localization keys: `TmDocumentEditor_ReflowNotesFootnotes`, `_ReflowNotesEndnotes`, `_NoteReferenceFootnote`, `_NoteReferenceEndnote` (`{0}` = the marker), `_NoteEmpty`, `_NoteReferenceHint`, `_ReflowHeadersHint`. Node tests:
`layout/__tests__/reflow-notes.test.mjs`, `interop-reflow.test.mjs`, `a11y/__tests__/mirror.test.mjs`; bUnit `TmDocumentNotePopoverTests`; E2E `DocumentEditorRedesignPhase41E2ETests`.
Fit page is unchanged (the notes stay on their pages); headers and footers stay out of the galley by the same decision.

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
the column). `PageFitMode="Off"` restores the old fixed zoom, `FitWidth` makes the page always follow the column. The reader can always get back: the status-bar zoom menu entry "Automatic", the View tab's "Automatic zoom" and Ctrl+0 run the engine's `resetZoom`. A desktop container whose docked inspector would squeeze the page below 75 percent (about 1024 - 1136 px) keeps the desktop ribbon and navigation and shows only the inspector as the tablet sheet (decision `DE-AUTO-FIT-READABLE-FLOOR`, see the developer guide). On a phone the default is the reading reflow instead of a scaled page - see "Reading reflow on a phone" (decision `DE-PHONE-READING-REFLOW`); "Fit page" is the page fitted to the column described here.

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
