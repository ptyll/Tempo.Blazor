# TmDocumentEditor Developer Guide

Tento dokument shrnuje integrační body, které vznikly během CKEditor-inspired redesignu `TmDocumentEditor`. Praktické demo je na route `/document-editor`; ukazuje toolbar režimy, feature toggles, image provider, table properties, comments/review, paste report a autosave error scénář.

> **Redesign map (plan 146c7e1b, closed in phase 9).** The chrome of the editor was rebuilt in nine phases; this guide is the contract, the
> topic documents are [document-editor-tablet-mobile.md](document-editor-tablet-mobile.md) (G2, sheets, action bar), [toolbar.md](toolbar.md)
> (the ribbon on the core `TmToolbar`) and the core docs for the primitives the editor only wraps (`TmOverlayPanel`, `TmModal`, `TmCommandPalette`,
> `TmMobileActionBar`, `TmLayoutObserver`). Jump to: [Layout Modes](#layout-modes), [Header and host slots](#header-and-host-slots-g9),
> [Contextual inspector and find](#contextual-inspector-and-find-de2), [Document-region modes](#document-region-modes-and-the-comparison),
> [Phone scope](#phone-scope-decision-g2), [The `data-priority` contract](#the-data-priority-contract), [What is not here](#what-the-redesign-did-not-do).

## Feature Registry

Editor startuje s `DocumentEditorBuiltInFeatures.CreateDefaultRegistry()`. Feature implementuje `IDocumentEditorFeature` a má stabilní `Name`, volitelné `Requires` a registrační metody pro commandy, toolbar, shortcuty, floating UI a schema hooky.

Host aplikace může pro konkrétní instanci vypnout features přes `DisabledFeatures`. Vestavěné názvy jsou v `DocumentEditorFeatureNames`, například `image`, `table`, `comments` a `trackChanges`. Vypnutí feature má skrýt její toolbar položky a zablokovat související editor flow, ne pouze změnit vzhled tlačítka.

## Command Registry

Commandy žijí v `DocumentEditorCommandRegistry` a mají metadata pro label, tooltip, kategorii, shortcut, ikonu, viditelnost a disabled reason. Všechny cesty spuštění, tedy toolbar, command palette, keyboard shortcuty, overflow menu a contextual UI, mají používat stejný registry-backed stav.

Nový command má mít stabilní název, lokalizované texty v resources, guard přes `computeEnabled` nebo force-disable reason a test, který ověří, že disabled command nejde spustit ani mimo viditelné UI.

## Toolbar Modes

`ToolbarMode` podporuje `Ribbon`, `Compact` a `DistractionFree`. Ribbon je výchozí Word-like režim. Compact zachovává command coverage, ale preferuje icon-only controls s aria labely. Distraction-free toolbar skryje a ponechá plochu editoru jako primární UI.

Demo route obsahuje `document-editor-toolbar-mode`, aby host aplikace viděl runtime přepnutí bez reloadu dokumentu.

### The ribbon row (DE-1.2)

The ribbon is ONE icon row on the core `TmToolbar` (`Overflow=Menu`, `OverflowPresentation=Popover`); see [toolbar.md](toolbar.md#migrating-from-the-documenteditor-toolbar-de-12).

- **Contract for hosts and tests:** every ribbon command keeps `data-command` and `data-testid` and publishes `data-priority`
  (`primary` / `secondary` / `overflowonly`) - the rank declared in `DocumentEditorBuiltInToolbar` (`DefaultItems` for the
  registered commands, `RibbonLocalCommands` for the popup/toolbar-local ones). Hosts never key off the group DOM.
- **Labels:** groups have no printed caption (their name is the `aria-label` and the section header in More). Icon buttons carry a
  tooltip and an accessible name; only Link, Comment, Image and Table show a label (`ToolbarMode.Ribbon`, container wide enough:
  below a desktop container they are icon-only too). `Compact` is icon-only throughout.
- **Overflow:** which commands fit is measured by `tm-toolbar.js`; `Secondary` leaves before `Primary`, `OverflowOnly` never renders on
  the bar. The More menu is the core `role="menu"` (groups, arrows, typeahead; toggles are `menuitemcheckbox`). Every item that owns a
  popup has a More form too (phase 5), so nothing is pinned. A test or host that needs a command that may be collapsed clicks the bar button
  when it is visible and the More entry otherwise (`DocumentEditorRedesignE2EHelpers.ClickRibbonAsync` is the reference helper).
- **Phone:** `TmDocumentEditorToolbar.PhoneLayout` renders Home, Insert, Review and View as ONE tools row (the core overflow, "More" is a sheet);
  On a phone B I U, alignment and the bulleted list stay `Primary` and every other command is `Secondary` (a 320 px row is B I U + alignment, a 390 px row adds the list; the row's gutter is 2 px); the published `data-priority` stays the registry rank.

### Disabled commands state why (decision `DE-RIBBON-DISABLED-REASON-ACCESSIBLE`)

Every disabled ribbon command - and the header's Save / Undo / Redo (`DocumentReasonButton`, the same idiom over the same `DocumentQuickActionState` reasons) - is an **`aria-disabled="true"` stop**, never a native `disabled` button, and its reason is reachable by keyboard, touch and screen reader: the reason is the accessible
**description** (`aria-describedby`), a tooltip opens on focus / hover / tap (Escape dismisses it), the control stays in the toolbar's roving order, and the "More" entry carries the same reason.
No ribbon control carries its reason in a native `title` any more (an enabled control keeps its `title` hint). Mechanism: the core `TmToolbarButton.DisabledReason` / `TmToolbarItem.DisabledReason`
([toolbar.md](toolbar.md#a-disabled-command-that-states-why-disabledreason)); `DocumentRibbonButton` is a thin wrapper over it.

- **One source of reasons.** The ribbon cascades `DocumentRibbonDisabledReasons` (read live, so a fixed cascading value never goes stale): the registry's `DisabledReasonKey` - the SAME text the
  command palette shows (`TmDocumentCommandPalette.GetDisabledReason`) - else the read-only text, else the generic "unavailable". Specific cases state their own: Save busy / read-only,
  Undo / Redo "Nothing to undo / redo", an export or import in flight "Command is already running", a protected document "Not available in protected text".
- **Selects, pickers and dropdowns** (block style, font family / size, text / highlight colour, alignment, line spacing, the review display mode) cannot be `aria-disabled` (the control would still
  change). While one is disabled it stays natively disabled and `aria-hidden`, and `DocumentRibbonReasonProxy` covers it with ONE focusable stop (`tabindex="0"`, `role="group"`, the control's name,
  `aria-disabled`, the reason as description and tooltip) that joins the roving order (`data-tm-toolbar-control`). The proxy renders only while the control is disabled.
- **Tests key off** `aria-disabled` / `aria-describedby`, never `disabled` (the bUnit helper `IsUnavailable()` accepts both idioms; Playwright's `ToBeDisabled` reads `aria-disabled` on a button).
  `DocumentEditorRibbonDisabledReasonTests` is the guard over every ribbon tab: every `aria-disabled` stop is Tab-reachable, named and described; no native `title` carries a reason; every natively
  disabled control is `aria-hidden` behind its proxy.
- **The proxy mirrors the hidden control's role** (`DocumentRibbonProxyKind`): a `combobox` with `aria-expanded="false"` for a select, a `button` with the real trigger's `aria-haspopup` (`dialog` for the
  colour pickers, `true` for the alignment dropdown) for a picker / dropdown. It is ribbon infrastructure (`[EditorBrowsable(Never)]`); promoting it to a core toolbar component is a follow-up.
- **A read-only ribbon is walkable.** A toolbar group whose controls are all disabled for the same reason is ONE roving stop (see toolbar.md); the comparison mode, where enabled and disabled commands share a
  group, is unchanged.

### Image tiles are radio groups (decision `DE-IMAGE-TILES-RADIOGROUP`)

The single choices of the image UI - the wrap modes and the alignment of `TmDocumentImageInspector`, the wrap modes and the position of `TmDocumentImageWrapPanel` - are WAI-ARIA radio groups
(the pattern of `DE-ALIGNMENT-RADIOGROUP`): `role="radiogroup"` named by the visible label, `role="radio"` + `aria-checked` (no `aria-pressed`), ONE roving tab stop on the checked radio (the first one
while none is checked), arrows / Home / End move the focus AND the choice and wrap at the radios that are rendered (the phone's short set hides some). The editor leaves the focus on the radio after an
arrow choice (a click returns it to the document) through the internal `IsKeyboardEdit` flag read on the panels' `@ref`. All four groups share the internal `DocumentRadioGroupController`, which
attaches its `menu-keys.mjs` guard at the first render in which the group element EXISTS (a conditionally rendered group has a default `ElementReference`) and again for a re-created element.

### Floating UI (DE-1.4 .. DE-1.7)

Every floating editing surface is a `TmDocumentFloatingPanel` - a thin wrapper over the core `TmOverlayPanel` (no sheet and no focus trap of
its own): the ribbon panels (style gallery, table grid, equation, symbol, page layout, header/footer fields and presets, link), the image
panel, the token panel and the form-field popover (`TmDocumentFieldPopover`: content controls and signing fields).

- **Anchoring and dismissal.** The panel is a top-layer popover anchored to the trigger. An outside press closes it and is NOT swallowed
  (a click on the header Undo still undoes; a canvas click still places the caret); Escape closes it and `OnRestoreFocus` gives the focus
  back to the canvas. There is no scrim for a menu on a desktop layout; a mobile layout presents the same content as the core bottom sheet.
- **Where it renders.** The ribbon panels render AFTER the toolbar's tabpanel (never inside a `TmToolbarItem`, whose collapsed state is
  invisible and inert), anchored to the trigger button or - when the request came from the More menu - to the ribbon row. The image,
  token and field panels render in `document-floating-root`. The modals (version, compare, debug) are core `TmModal`s and
  render as siblings of the floating root and of the `.tm-document-editor__main` size container; the command palette is the core `TmCommandPalette`
  (see "Command palette" below). A forced `LayoutMode` is cascaded as the viewport scope to all of them, so a forced Mobile editor presents sheets
  and fullscreen dialogs.
- **Selection guard.** Pointer and click inside a panel are fenced (`stopPropagation`) and the triggers `preventDefault` the pointer press, so
  the canvas selection survives; every choice applies immediately (G8) - the only footers are a "Done" on the page layout, a "Close" on the
  field popover and Cancel / Insert on the image panel.
- **Contract for hosts and tests:** panels carry `data-testid` (unchanged from the inline popups) and `data-floating-kind`; choices are
  `DocumentPaletteGrid` buttons with a roving tab stop (arrow keys follow the columns - `SheetColumns` in a bottom sheet). Select a panel by its
  test id, never by its position inside the ribbon. `DocumentPaletteGrid<TItem>` is public and generic on purpose: it is a candidate to move
  into the core package once a second host needs a titled grid of choices.
- **Equation and symbol palettes (2.19).** The galleries are searchable (`document-equation-search` / `document-symbol-search`, core `TmSearchInput`) and keep a per-user recently-used row (`document-equation-recent` / `document-symbol-recent`, heading "Recently used", `localStorage` keys `tm-document-equation-recent` / `tm-document-symbol-recent`). Recents persist after insert; recent tiles use unique ids `document-equation-recent-{id}` / `document-symbol-recent-{id}` / `document-emoji-recent-{id}`. Filter matches the localized label, the English/invariant name, the preset and the glyph. Each palette has one persistent polite `role="status"` (`document-equation-status` / `document-symbol-status`) with `Loc.Plural("TmDocumentEditor_PaletteResultCount", n)` or `"No matching items"`, plus a visible empty paragraph when the catalogue is empty. ArrowDown from search focuses the first tile. The equation catalogue includes binomial / cases / definite integral / n-ary / overline / vector structures; the symbol catalogue adds extra specials and emoji. Escape still restores canvas focus through `OnRestoreFocus`.
- **Initial focus, scroll cue and the single sheet confirmation (phase 40).** `InitialFocus` (`Frame` default | `FirstControl` | `FirstControlUnlessKeyboard`, decision `DE-FLOATING-PANEL-INITIAL-FOCUS`) is
  the ONE place the initial focus is decided: `FirstControl` asks `floating-panel.mjs` for the first enabled form control of the body (a button, a link and the header X are
  never "the first control"), falls back to the frame, and runs BEFORE `OnOpened` - a host does not focus a field from `OnOpened` any more. `FocusOnOpen=false` still means
  "do not move the focus", which the form-field popover uses for a field with no editor to land on (it opens whenever the caret is in a field, so it must not steal typing).
  The form-field popover also uses `FirstControlUnlessKeyboard`: while the reader walks the fields with Tab or the arrows (`data-last-input="keyboard"` on the canvas host, from
  `focus-modality.mjs`) the popover opens WITHOUT taking the focus, so the next Tab still reaches the next field; a click into the field puts the keyboard on its editor.
  `ScrollCue` publishes `data-scroll-start` / `data-scroll-end` on the body of a popover (the page layout) and the stylesheet fades that edge with a token `mask-image`; a sheet
  scrolls in the core drawer body and has its own cue. `FooterConfirmsInSheet` (decision `DE-SHEET-SINGLE-CONFIRM`; the footer order is the PRIMARY first and Cancel last - a quiet ghost button - in the popover and in the sheet, where the buttons stack full width) drops the core Done of a sheet (`TmOverlayPanel.ShowSheetDone`)
  and keeps the footer as the one set of actions - the link and the image insert panels use it, so their `Done` close reason no longer exists on a phone.
- **Close reasons.** `OnClose(DocumentFloatingCloseReason)`: `Button` (X / footer Close), `Escape`, `Outside` (a press elsewhere - the host must NOT take
  the focus back) and `Done` (the bottom sheet's confirm: a form panel applies what is valid, a panel that applies at once treats it like Button).
  A host numbers every open of a panel and ignores a report from an earlier open (the core overlay reports an outside press asynchronously).
- **Field popover** anchors to a VIEWPORT rectangle (`CanvasEngineSelectionState.FieldAnchor`, scaled by the page zoom): it closes when the canvas
  scrolls, the window resizes or the zoom changes, and the next selection sync reopens it at the new rectangle.
- **Command palette.** `TmDocumentCommandPalette` is an adapter: `DocumentEditorCommandState` becomes `ICommandPaletteAction` (title = label,
  `IsDisabled` / `DisabledReason`, `SearchTerms` = name + category, localized category) and the core `TmCommandPalette` renders it
  (`GroupByCategory`, `SplitShortcuts`, `ItemAttributes` for the `document-command-palette-item` / `data-command` hooks). Do not restyle
  `.tm-command-palette-*` in the editor - add to the `.tm-document-command-palette` modifier only.

## Clipboard Pipeline Extension Point

Paste flow prochází přes `DocumentClipboardPipeline` a normalizéry pro Word, Google Docs, Google Sheets, raw HTML a URL. Normalizér vrací bloky, warnings a debug snapshot. Warnings se uživateli zobrazují přes `TmDocumentPasteReport`.

Při přidávání normalizéru preferuj schema-aware výstup, zachovej undo jako jednu transakci a přidej paste fixture do `tests/Tempo.Blazor.Tests/Fixtures/DocumentEditor/Clipboard`.

## Image Provider UX

`ImageProvider` řeší upload a clipboard image flow. `ImageUrlResolver` řeší render provider-managed assetů. Když `ImageProvider` není nastavený, upload volba musí být disabled a paste report má vysvětlit, že obrázek nebylo možné uložit.

Demo route má toggle `document-editor-image-provider-enabled`, který ukazuje rozdíl mezi URL insertion a provider-backed uploadem.

## Table Properties Model

Tabulky používají `TableBlockContent`, `TableLayoutContent`, `TableRowContent` a `TableCellContent`. Table-level nastavení zahrnuje šířku, zarovnání, default padding, background a borders. Cell-level nastavení zahrnuje header flag, spans, merge metadata, vertical alignment, padding, background a borders.

Floating table toolbar otevírá `TmDocumentTablePropertiesPanel` a `TmDocumentCellPropertiesPanel`. Demo dokument `table-demo` obsahuje předpřipravenou tabulku pro manuální kontrolu těchto panelů.

## Autosave And Pending Actions

Autosave řídí `DocumentAutosaveStateMachine` a pending stav se promítá do status baru. UI musí rozlišit waiting, saving, saved, recoverable error a retry. `DocumentPendingActionService` drží další blokující operace, například image upload.

Demo toggle `document-editor-autosave-error` přepne provider do recoverable failure režimu a zkrátí autosave interval, aby šlo chování rychle ověřit.

## Watchdog Recovery

JS-owned WYSIWYG runtime má recovery/watchdog flow pro výpadky runtime bridge. Komponenta má při runtime problému zobrazit fallback místo prázdné plochy a debug modal má obsahovat recovery detail pro diagnostiku.

Při úpravách JS runtime vždy spusť `node --check src/Tempo.Blazor/wwwroot/js/document-editor-wysiwyg.js` a cílené runtime testy.

## Theming, Highlight Tokens And Panel Building Blocks

The editor chrome paints through the core semantic tokens only (`--tm-color-surface`, `--tm-bg-workspace`,
`--tm-radius-card` / `--tm-radius-control`, `--tm-shadow-card` / `--tm-shadow-popover`); dark mode and the opt-in indigo
theme (`data-tm-theme="indigo"`) ride the token layer, so the stylesheets carry no `[data-theme="dark"]` block, no
colour literal and no decorative gradient. To re-brand the editor override `--tm-color-primary` on the element that carries `data-theme` (or any
element between it and the editor), never a selector; the canvas chrome has its own one-knob `--tm-document-canvas-accent` (see "Canvas palette and the single painter").

`.tm-document-editor` maps five highlight tokens onto the core tokens: `--tm-document-highlight-match`,
`-match-active` (search), `-insert`, `-delete` and `-change` (the compare / diff chrome - they flip with the theme). The canvas search overlay sets only the
geometry inline; the colours live in `_document-editor-find.css`. The comment / revision **markers** are washes painted on the white page, so they do NOT use those tokens:
they paint with the editor's own marker knobs (phase 33, decision `DE-MARKER-WASH-PARITY`) - `--tm-document-marker-comment`, `-comment-stroke`, `-resolved`, `-insert`, `-insert-stroke`, `-delete`,
`-delete-stroke` and `-change` - which default to the theme-invariant paper tokens `--tm-paper-marker-*` (identical pixels in light and dark; the `-stroke` lines clear 3:1 on the paper). A host that used to re-point
`--tm-color-info` / `-success` / `-danger` to brand the markers overrides these knobs instead. The markers live in the global `_document-editor-canvas-overlays.css` (the engine owns that DOM; a scoped `::deep(.x)` rule would compile to an invalid selector - write `.host ::deep .x` or use a global stylesheet). The canvas drawing (text, tables, shapes) is
never styled by these tokens.

Shared panel building blocks (stylesheet `_document-editor-panels.css`, imported by
`tempo-blazor-document-editor.css`):

- `TmDocumentInspectorHeader` - icon, title heading (its id is what the panel region labels itself by through
  `aria-labelledby`), subtitle, host actions slot and a close button that appears only when `OnClose` is bound.
- `.tm-document-inspector-form` - the form pattern: `__section` + `__section-toggle` (`aria-expanded`) with a
  `chevron-down` `__chevron` icon, `__section-body`, `__field` (label beside the control while the panel body is wide
  enough, wrapping above it when it is not - an intrinsic flex-wrap on the body's own width, no container query, not the
  viewport; `--stacked` keeps the label above at any width), `__suffix` for units and `__segmented` for icon or
  icon + text choices. `--embedded` drops the frame and the shadow for a panel hosted inside the inspector. Keep the
  label wrapping its control (implicit association) or use `for` / `aria-labelledby`.
- `TmDocumentInspectorHeader.OnBack` renders a back arrow before the title (the way from a contextual inspector to the tab
  bar); `TmDocumentInspectorSection` is the foldable section of the form pattern (`aria-expanded` toggle, the body stays in
  the DOM while folded); `TmDocumentReviewCard` is the one card of a tracked change (revision panel and suggestion panel);
  `TmDocumentVersionPreviewStrip` is the "You are viewing version X" strip of the doc region.
- **Contextual inspector (phase 6, decision DE2).** On a desktop layout a selected image or table, and an open find,
  replace the inspector's tab bar with a header (title, back arrow, X): `TmDocumentSidePanel.ContextContent` /
  `ContextTitle` / `ContextKind` (`data-context="image|table|find"`) / `OnContextBack` / `OnContextClose` - no new
  `DocumentSidePanelTab`. The back arrow and the X dismiss an object's context while that object stays selected; for find
  they close find. A tablet puts the same context in its ONE side sheet (phase 8); only a phone keeps the tabs (object inspector in the
  Properties tab) and shows find as its own sheet.
  A host panel that supplies its own header passes `ShowHeader="false"` to `TmDocumentImageInspector` /
  `TmDocumentFindPanel`.
- **Revision previews.** `TmDocumentRevisionPanel.PreviewResolver` (`Func<DocumentRevision, DocumentRevisionPreview?>`,
  `DocumentRevisionPreview` is a DocumentEditor-package record): the editor reads the text from the document by the
  revision's range; the panel fills what the resolver leaves from the payload (plain text of an insertion / deletion,
  "Bold: on" for a formatting change) - the raw payload is never printed. A long list renders in windows of `PageSize` (default 40, "Show N more"; windowing rather than `Virtualize`, decision `DE-REVISION-PANEL-WINDOWING`: a card has no fixed height). The window always grows to cover `SelectedRevisionId`; the find panel uses the same pattern (100 hits a window, the active hit always rendered, the heading keeps the full count).
- **Document-region modes (phase 7).** Besides editing the doc region has two modes. The print preview is the engine's own state
  (`openPrintPreview` / `closePrintPreview`): while it is up the ribbon is not rendered, the left region holds the page thumbnails
  (`TmDocumentPageNavigator ShowHeader="false"`), the doc region a page / zoom bar and the inspector region (desktop) the action cards and
  the read-only information; a tablet / phone render the actions as a bar inside the doc region. The comparison mode shows
  `TmDocumentDiffViewer` (text aligned by block, `ViewMode` = `DiffViewMode.SideBySide | Unified`, `OldMeta` / `NewMeta`, next / previous
  change, `OnBack`) in `[data-testid="document-diff-mode"]`; the canvas engine stays mounted and the page surface is `hidden`. It is opened by
  `TmDocumentVersionPanel.OnShowDiff(DocumentVersionDiffRequest)` ("Show differences") and `TmDocumentCompareDialog.OnOpenComparison(DocumentCompareOpenRequest)`
  ("Open comparison"); a host that embeds the panel or the dialog without the editor renders the viewer itself. The compare sources are
  `TmDocumentCompareSourceCard`s (`Versions` feeds "Version from history"; `DocumentCompareSource` is not extended). `TmDocumentEditorStatusBar`
  shows "Page X of Y" and, when `OnZoomChanged` / `OnToggleFullscreen` are bound, the zoom and fullscreen controls.
- `TmDocumentDebugModal` + `TmDocumentDebugSection` - the shared frame of the developer debug modals; an empty section
  shows the localized "No data" notice. Panel actions use `tm-btn` (`tm-btn-primary` for the panel's primary action) and
  `tm-input`; the BEM classes stay on the elements as aliases.

## Layout Modes

`TmDocumentEditor` lays itself out from its **own container**, never the viewport: a 390 px host on a 1440 px screen is a phone
layout. `LayoutMode` (`TmLayoutMode`, default `Auto`) measures the editor through the shared `TmLayoutObserver` (first frame
Desktop); `Desktop` / `Tablet` / `Mobile` pin the layout and never import the observer (tests, fixed hosts). The resolved mode
is `data-layout="desktop|tablet|mobile"` on `.tm-document-editor`; the steps are the `TmBreakpoints` constants (640 and 1024 px).

| Container | Regions (`[data-region]`) | Outline and Pages |
|-----------|---------------------------|-------------------|
| Desktop, 1024 px and more | `nav` \| `doc` \| `inspector` under the header and the ribbon | the left column (`TmDocumentNavigationPanel`, foldable - it starts folded into its rail while the container is narrower than navigation + A4 page + inspector + gutters, 1546 px for A4, the reader's choice wins); the inspector has the text tabs Properties, Comments, Revisions, Versions |
| Tablet, 640 - 1023 px | `doc`, with the inspector as ONE side sheet over it (same grid cell) | tabs of the side sheet (`DocumentSidePanelTab.Outline` / `Pages`), read as text tabs |
| Mobile, below 640 px | `doc` only - no inspector region; panels are bottom sheets of the floating root | tabs of the inspector sheet / the action bar "More" |

- **Header.** `ShowHeader` (default `true`) renders `TmDocumentEditorHeader`: the title (`Title`, else the document metadata
  title), `Subtitle`, the save state, Search (opens the find panel), Undo, Redo, Print preview, Print to PDF (only when a
  `PdfExportProvider` exists and the user may export) and the primary Save. `HeaderStart` and `HeaderActions` are the host
  slots (Back, Share - the editor has neither). Undo / Redo / Save render exactly once: in the header, or - with
  `ShowHeader="false"` - in the ribbon quick-access group. The test ids `document-save`, `document-undo`, `document-redo` and
  `document-editor-workspace` are unchanged.
- **`data-layout` is the one source of the structure.** The grid templates / areas of the workspace are
  `.tm-document-editor[data-layout="desktop|tablet|mobile"] .tm-document-editor__workspace` rules, so a forced `LayoutMode`
  (`data-layout-forced="true"`), the markup and the CSS can never disagree. The only container query that touches structure is the
  first-frame guard of an unmeasured Auto editor (`:not([data-layout-forced])`). The header is not a container either: its labels
  and wrapping follow `data-layout` like the ribbon's.
- **Size container.** `@container tm-doc-editor (width ...)` rules answer to
  `.tm-document-editor__main` (the workspace and the status bar) and only tune density (gaps, paddings, the phone panel height) and
  the `cqw` track widths. The root, the ribbon and the floating root are NOT size
  containers on purpose: a container is the containing block of every `position: fixed` descendant, and the ribbon pickers and
  backdrops, the dialogs and the floating root position against the viewport. Anything that needs the layout but must stay
  outside the container (the ribbon, the loading / error states, the root's flat corners) reads `data-layout` instead - keep
  new fixed overlays OUT of `.tm-document-editor__main`.
- **Breakpoints and sheets.** The editor's 640 / 1024 px steps are the `TmBreakpoints` constants and intentionally differ from the 768 /
  1200 px of `TmEditorShell` (an editor-shell decision, not a convention) - do not "align" them. The phase-8 sheets render OUTSIDE
  `.tm-document-editor__main` (siblings of the workspace), for the fixed-descendant reason above.
- **Width reporting is deliberate.** The editor binds `TmLayoutObserver.ContainerWidthChanged`, so the observer reports every
  rounded width change. The handler only acts on crossing the fold width (a report that changes nothing suppresses the implicit
  render); `DocumentEditorCanvasPerfBudgetE2ETests` and the host-resize specs cover it.
- **A page wider than the doc region - the engine fits it (decision `DE-ENGINE-AUTO-FIT`).** The page is fitted to the width of the
  document column by the canvas ENGINE, in every layout: `zoom.autoFit` (`off` | `narrow` | `always`) lives in the engine's view state, a
  `ResizeObserver` on the real scroll viewport (`resolveScrollViewportElement`, never the content-sized mount; re-bound when a host replaces the
  viewport) re-applies it once per animation frame when the width changes (`view/auto-fit-observer.mjs`). **The reader keeps their place:** before the
  scale changes the engine records the page at the top of the view and the fraction of that page above the top edge, afterwards it scrolls the REAL
  vertical scroller (the clipping scroll ancestor, or the window when the host scrolls the page) so the same fraction of the same page is at the top
  again - exact for a mounted page, estimated and re-settled over the next frames for a page the virtualizer dropped; with nothing measurable it falls
  back to a proportional offset. `resolveAutoFitScale` (`view/zoom-controller.mjs`) is the pure rule: in `narrow` a page whose width plus gutters exceeds the column is
  fitted (`fitWidth`), a column that holds it shows 100 percent, the fit never enlarges, the floor is 0.25, a 2 px hysteresis (a fitted page
  lets go only with 2 px plus a scrollbar allowance to spare) and a guard that ignores a width that grew by no more than a scrollbar stop the page
  flipping when a scrollbar appears with the fit. The reader's own zoom (`setZoom`, zoom in / out, ctrl+wheel, pinch, fit page) switches
  `autoFit` off until the `fitWidth` command ("Page width", mode `always`) or `resetZoom` is run - `resetZoom` returns to the mode the host
  configured, which the engine puts into the command context (`metrics.autoFitMode`), and is offered as the status-bar menu entry "Automatic", the
  View tab button "Automatic zoom" and **Ctrl+0**. The snapshot reports `formatting.zoomPreset` and `zoomAutoFit` and `data-canvas-zoom-auto-fit`
  is on the engine root. The engine reports its own re-fits to .NET through `OnCanvasViewChanged`, debounced (trailing 150 ms, only when the
  percent / preset / mode changed - `view/view-change-notifier.mjs`). Blazor owns only `PageFitMode` (`Auto` = `narrow`, default; `Off`;
  `FitWidth` = `always`), forwards it with the mount options / `setOptions` (changing it after mount REPLACES the reader's zoom with the new mode),
  and reflects the engine report: `data-page-fit` on the root while the page is fitted smaller than itself (the ruler STAYS and scales with the page since
  phase 14 - see "Canvas chrome CSS and the ruler") and the status bar label "Fit 62 %" (automatic) / "Page width · 62 %" (the reader's own
  fit), percent formatted for the UI culture. A layout switch asks the engine for one `applyAutoFit` because the padding of the page column belongs
  to the layout. The ruler follows the zoom scale (track width and markers). Sticky ribbon height is published as `--tm-document-ribbon-block-size`
  (observed by `region-cycle.mjs`) so the sticky navigation column parks below it.
- **The readable floor (decision `DE-AUTO-FIT-READABLE-FLOOR`).** Next to a DOCKED inspector the fit of a 1024 - 1136 px container (the demo's
  1046 px editor at a 1440 viewport) would drop the page to about 0.64 (text at two thirds of its size). `TmDocumentEditor` therefore estimates the fit a
  docked layout would give (`EstimatedFitBelowReadableFloor`: container minus the folded navigation rail, the inspector clamp(352, 26 %, 384) and the
  workspace / stage chrome, over the page width) and, when it is below `ReadableAutoFitScale` (0.75; a 1 percent hysteresis on the way back), keeps
  the desktop ribbon and navigation rail and presents ONLY the inspector as the tablet's overlay sheet: `data-inspector-sheet="true"` on the root,
  `data-presentation="sheet"` on the region, CSS in `_document-editor-sheets.css`; the sheet starts closed (an open one would hide half of the page)
  unless the reader chose the panel's state, and the print preview keeps its docked actions column. The estimate is a pure function of the container
  width (and the page), never of the current presentation or of whether the inspector is open, so the sheet cannot flip the answer back; a forced
  `LayoutMode` and `PageFitMode.Off` are never second-guessed. The page then keeps the width the sheet gives back (a 1048 px container holds it at
  100 percent).
- **Why the navigation column still folds below 1546 px.** The phase-3 fold (navigation + A4 page + inspector + gutters) stays: with the fit a
  1200 px container WITHOUT the fold would give the page 576 px (a 0.6 scale, text too small to read), WITH the fold (the 3 rem rail) 800 px
  (about 0.93). The fold buys readable text, the fit guarantees no clipping for the rest; the reader's own choice of the column still wins.
- **The bounded frame (`Height`, phase 12; decision `DE-BOUNDED-FRAME-DOC-SCROLLER`).** `TmDocumentEditor.Height` (`string?`, a CSS length: `600px`,
  `100%`, `calc(100dvh - 5rem)`, `clamp(20rem, 80dvh, 60rem)`, `var(--host-height)`; `null` = today's flow) bounds the editor. Only a number with a unit or a
  `calc` / `min` / `max` / `clamp` / `var` expression with balanced parentheses is accepted - `auto`, `none`, `inherit`, a unit-less number or anything with a
  semicolon / brace / quote is ignored (the editor flows), never written into a style. With a value the root gets `data-frame="bounded"`; the height is the custom
  property `--tm-document-editor-height` on the `TmLayoutObserver` wrapper `.tm-document-editor-host` (also `data-frame="bounded"`), which the root inherits - the
  root renders **no `style` attribute** of its own, so a host's `style` in `AdditionalAttributes` can neither clobber nor be clobbered by the frame. The editor
  becomes a flex column of that height: the header and the ribbon on top (the ribbon is no longer sticky - nothing scrolls under it), then
  `.tm-document-editor__main`, which fills what is left (`flex: 1 1 auto; min-block-size: 0`), and under it the status bar, pinned because nothing scrolls past it
  (a phone's `TmMobileActionBar` is the last in-flow row of the same column). The frame takes its height from the flex chain only (no size containment): a
  percentage `Height` in a parent without a definite height resolves to `auto` and the editor flows at its natural height instead of collapsing.
  The workspace is a one-row grid (`grid-template-rows: minmax(0, 1fr)`, `overflow: hidden`) and **only its regions scroll**, each inside its own cell: the
  **document region** (`[data-region="doc"]`, marked `data-scroll-viewport="true"`) in both axes (`scrollbar-gutter: stable`, `overflow-anchor: none` - the
  virtualizer mounts and unmounts pages under the reader and the browser's scroll anchoring moved the scroll by three pages within 100 ms), the docked navigation
  column and the docked inspector panel (full column height, `overscroll-behavior: contain`, the panel body scrolls). The canvas host inside the document region
  is `overflow: visible` (its own scroller would put the horizontal scrollbar at the end of the document, which is the problem this solves), and the comment rail
  stops being a second scroller. The sticky panels cap with `--tm-document-frame-block-size` (`100dvh` in the flow, `100%` of their cell in a frame; the published
  ribbon size is reset to 0 inside main). Every rule keys on `data-frame` and `data-layout`, never on a viewport media query (`TmDocumentEditorCssTests` walks the
  enclosing at-rules). Sheets, dialogs and the floating root stay OUTSIDE `.tm-document-editor__main` (a container is the containing block of fixed descendants).
  - **`data-scroll-viewport="true"` is a frozen attribute** (editor markup, CSS and the canvas engine share it): the engine treats the nearest ancestor that
    carries it as THE scroll viewport whatever its overflow state says. A host that mounts the engine in its own frame sets it on the element that scrolls the
    document.
  - **Engine.** `entry.mjs`: `resolveScrollViewportElement` (the fit's viewport and its `ResizeObserver` target), `resolveVerticalScroller` (the reading anchor of a
    fit, `scrollerViewTop`), `readViewport()` (the scroll position is how far the engine root is above the TOP of that scroller, the height is its `clientHeight`),
    `scrollToPage` (an unmounted page: root offset + padding + the SCALED page stride, then a settle loop that snaps the real page into place and gives up as soon
    as the reader scrolled) and the scroll listener - a scroll event does not bubble, so ONE capture-phase window listener reacts to the marked scroller that holds
    the mount. Everything that used `scrollIntoView` (find "go to result", the page navigator, a mounted page, a match probe) goes through
    `scrollElementIntoViewWithin`, which scrolls ONLY the marked scroller - the native call scrolls every ancestor, the window and a host's panels included.
    The marked scroller of an element is cached per element and re-validated. The engine has no caret-into-view or drag auto-scroll of its own (the hidden input
    focuses with `preventScroll`), so there was nothing to migrate there. The fit of phase 11 measures the same element, so `fit-page` fits the frame's height.
  - **Virtualization in CSS pixels.** `createPageVirtualizer().plan(pages, viewport, { scale })` brings the pages into CSS pixels (heights times the zoom; the gap
    between pages and the padding are CSS already) before it compares them with the viewport and sizes the spacers: at a zoom below 1 (a fitted tablet / phone)
    the unscaled model mounted pages two or three strides below the reader. The plan also returns `activePageIndex` - the first page that reaches below the top
    quarter of the view (at most 120 px) - and `getPageMetricsJson` uses it, so "Page X of Y" names the page the reader is on, not the overscan page above it.
  - **The reader's place survives a change of the frame.** `captureReadingPosition()` / `restoreReadingPosition()` (engine, `interop.mjs`,
    `TmDocumentCanvasEngineHost.CaptureReadingPositionAsync` / `RestoreReadingPositionAsync`) keep page + fraction across entering / leaving fullscreen and a
    runtime change of `Height`: the editor captures before the state changes and restores after the render.
  - **Fullscreen is the same frame.** `_isFullscreen` renders `data-frame="bounded"` + `data-fullscreen="true"` on the root; CSS
    (`.tm-document-editor[data-fullscreen="true"]`) sets `--tm-document-editor-height: 100dvh` and `position: fixed; inset: 0` (no
    `body.tm-document-editor--fullscreen` selector any more - the body class and the body scroll lock stay, set by `tmDocumentEditor.setFullscreen`). The
    observer wrapper keeps only the HOST's `Height`, so the page does not grow a viewport-tall hole while the root is lifted out of the flow.
  - **Print preview.** The status bar names the mode ("Print preview", the existing key) instead of "Editing body" and hides its zoom (the preview has its own).
  - **Phone.** The bar sits under the workspace (and under the status bar when it has something to say). The core `TmMobileActionBar` pads its bottom by
    `env(safe-area-inset-bottom)` itself, so the editor adds nothing on top of it; without a bar the status bar takes that padding (`:last-child`).
  - **Demo.** `/canvas-engine-host?height=viewport` gives the editor exactly the viewport under the demo chrome (`.demo-document-frame`); any other `height` value is
    passed through as a CSS length. `/document-editor` is bounded by default: a flex column `.demo-document-page` of the same height
    (`--demo-shell-chrome-block-size`, one variable for both pages) with the capped controls on top and the editor (`Height="100%"`) taking the rest, so the page does
    not scroll; the checkbox `document-editor-bounded` (or `?bounded=false`) returns to the flowing editor with the building-block cards below it. The E2E specs
    of the flowing editor open the page with an explicit `bounded=false` (`FlowingDocumentEditorUrl`), the specs of the frame with `bounded=true`.
- **Doc region banner slot.** `.tm-document-editor__doc-banners` (`data-testid="document-doc-banners"`) sits above the page
  inside `[data-region="doc"]`; the review summary and the version preview strip (`TmDocumentVersionPreviewStrip`) live there, the diff banner joins later.
- **F6.** F6 / Shift+F6 cycle the landmarks marked `data-focus-region`: header, ribbon, navigation, document, inspector (a
  region that is absent or hidden is skipped; a modal surface owns the key while it is up). The handler is the small module
  `js/document-editor/interop/region-cycle.mjs` because the browser default of F6 must be cancelled synchronously. The ribbon
  keyboard mode (Alt / F10, `data-ribbon-keyboard-mode`) is separate Blazor state and is not touched.

## Header and host slots (G9)

`ShowHeader` (default `true`) renders `TmDocumentEditorHeader`: title (`Title`, else the document metadata title), `Subtitle`, the save
state, Search, Undo, Redo, Print preview, Print to PDF (only with a `PdfExportProvider` and the export right) and the primary Save. The editor
owns neither "Back" nor "Share" (decision G9 - the application shell is the host's): `HeaderStart` (before the title) and `HeaderActions` (after
the editor's own actions; behind the kebab on a phone) are the slots. Undo / Redo / Save render exactly once - in the header, or, with
`ShowHeader="false"`, in the ribbon quick-access group. `TmDocumentEditorHeader.Compact` is the phone row (title, state icon, Search, Undo,
Redo, kebab); the kebab is a `role="dialog"` core overlay panel (a bottom sheet on a phone) whose rows are full-width, one touch height.
Test ids `document-save`, `document-undo`, `document-redo`, `document-header-*` are stable.

## Contextual inspector and find (DE2)

The inspector is ONE fragment (`TmDocumentSidePanel`) hosted by the docked region (desktop), the side sheet (tablet) or a bottom sheet (phone).
On a desktop a selected image or table, and an open find, replace the tab bar with a contextual header (`ContextContent` / `ContextTitle` /
`ContextKind` / `OnContextBack` / `OnContextClose`; no new `DocumentSidePanelTab` value); a tablet puts the same context in the side sheet, a phone
opens find as its own full-height sheet and an object as a short sheet on request ("Properties"). Text tabs are used on a desktop AND a tablet
sheet (24 rem is wide enough; the row scrolls with an edge fade when a long label needs it) and icon tabs - the label as the accessible name - on
a phone. Revision cards take their text from `TmDocumentRevisionPanel.PreviewResolver` (`Func<DocumentRevision, DocumentRevisionPreview?>`, the
editor reads the range from the document; a resolver that returns `null` falls back to the payload's human line, never the raw payload).

**When the inspector opens (decision `DE-INSPECTOR-OPENS-ON-NEW-OR-DELIBERATE-SELECTION`).** The inspector opens for a NEW object
(a different object id than the one the editor last saw selected) or for a DELIBERATE selection of the one already selected - never because the
engine re-reported it. The canvas engine stamps every object selection notification with `objectSelectionSource` (carried to the host as
`WysiwygMiniToolbarRequest.ObjectSelectionSource`): `pointer` = the release of a click on the object that did not drag, `keyboard` = Tab-cycling
between objects, `layout` = everything else (a re-layout, a drag / resize / rotate preview, the host's state re-render). The stamp is one-shot - the
next notification is `layout` again. Only `pointer` and `keyboard` forget a dismissal, reopen a closed panel (non-phone layouts) and move an open
panel standing on another tab (comments, revisions ...) to Properties; a `layout` report, a caret move and an empty report change nothing, so a
reader who closed the inspector while the image stays selected does not see it pop back after the next edit. Loading, importing or restoring a
document forgets the selected image (`ResetInspectorSelectionMemory`), so an object id that repeats in the next document opens the inspector again.

### Find and replace: the page of a result, the sticky Replace footer (phase 17)

- **"Page N" on a result card.** `DocumentSearchResult.PageNumber` (`int?`, `null` = not known) is filled by `TmDocumentFindPanel.ResultPageResolver`
  (`Func<IReadOnlyList<DocumentSearchResult>, CancellationToken, Task<IReadOnlyList<int?>>>`), which the editor wires to
  `TmDocumentCanvasEngineHost.GetBlockPageMapAsync` - ONE interop call (`getBlockPageMapJson(handle, requestsJson)`, requests `{ blockId, offset, length }`,
  answer `{ pages, layoutComplete }`) for the visible window of cards. The engine side is the pure `resolvePageForOffset(render, blockId, offset, length)`
  (`search/page-for-offset.mjs`): it reads the same text rectangles `scrollActiveSearchIntoView` takes its target from and applies the SAME overlap predicate
  (`rectOverlapsRange` in `render/text-rects.mjs`, used by `firstRectForMatch` too), so the card and "go to result" cannot disagree: the page is the FIRST run
  that overlaps the match; a match in a gap between runs takes the line before it; a block repeated on every page (a header or a footer) is on the first page it
  appears on, which is also where go-to-result lands; when only the layout's own offset-less rectangles exist, a block on one page answers and a block over
  several pages is `null`. A block the layout has not reached - the progressive first layout of a long document, an unknown id, a comment - is `null` and the
  card prints nothing: never a guess, never page 0.
  **The panel does not poll and the search path does not wait.** The results (and the count) are published first; their pages are filled in behind them. ONE
  question is in flight at a time (a generation counter and a `CancellationToken` drop an answer nobody wants any more: a newer search, the end of the panel);
  questions asked meanwhile are coalesced into one follow-up, so a burst of layout changes is never a pile of interop calls, and answers are merged onto the
  CURRENT results by `Index`. When the LAYOUT moves - the progressive layout reaches more pages or finishes, an edit re-paginates - the engine tells the
  editor: `subscribeLayoutProgress(handle, dotNetRef)` feeds the engine's render listener (O(1) per render) into `search/layout-progress.mjs`, which compares a
  signature (page count, laid pages, completion, model version) with the last one it reported and notifies once, 300 ms after the last change
  (`OnCanvasLayoutProgress` -> `TmDocumentCanvasEngineHost.OnLayoutProgress` -> the editor -> `TmDocumentFindPanel.RefreshPageNumbersAsync`). The
  subscription exists only while find is open. The interop read uses the live render, not `getSnapshot()` (that runs the O(document) command-state walk). Do not
  hard-code page numbers in a spec: read `data-canvas-page-count` and compare a card with the page that holds the active highlight
  (`[data-canvas-search-highlight="active"]` inside `[data-testid="document-canvas-page"][data-page-index]`).
- **Replace is a footer.** `.tm-document-find-panel__footer` is the LAST child of `.tm-document-find-panel__body` and `position: sticky; inset-block-end: 0` inside the
  nearest scroller (the docked inspector body, the tablet side sheet, the phone sheet), with the surface token and a top rule. Folded it is one toggle row
  (about 40 px); expanded it is ONE row - the field (its label is read, not shown, the placeholder says it), Replace and Replace all - about 90 px, stacked
  only in a panel narrower than 20rem (`@container tm-find`, the panel body is the size container). The frame padding it reaches over is the local
  `--tm-document-find-frame-padding` (the dock's `space-4`, a sheet's `--tm-drawer-body-padding`): the body pads by it and the footer's margins cancel it. In a
  sheet the floating-panel body that only wraps the panel loses its `overflow` (a sticky element binds to the NEAREST overflow ancestor, scrolling or not) and
  the sticky offset gives the drawer padding back (a sticky offset is measured from the scroller's CONTENT edge). In a very short frame - a scroller under 16rem (the demo's bounded frame at a 1000 px screen leaves about 300 px and keeps the footer sticky),
  measured by `find-panel-keys.mjs` as `data-short-frame` on the panel root - the footer scrolls with the content instead of covering the panel. It is last in
  the DOM on purpose: the Tab order is find field, previous / next arrows, options, scope, results, Replace. The folded panel keeps room for results: the
  options are compact wrapping rows and the scope is one row (`@container tm-find (width >= 20rem)`); a card shows its page as a trailing column from the same
  width and under the sentence below it.
- **Keyboard.** Enter / Shift+Enter in a field and F3 / Shift+F3 anywhere in the panel step through the results and keep the focus where it was (the find field;
  a held F3 is cancelled for the browser but steps once); F3 is cancelled by `find-panel-keys.mjs` (Blazor cannot cancel the default of one key, and the browser
  answers F3 with its own find bar) - the module also stops the key's propagation, so a host handler above the panel never sees an F3 pressed inside it. The count
  (`aria-live="polite"`) changes only after the 200 ms debounce of the search, the editor's live region announces the position, and a result button's accessible name
  is its index, its sentence and "Page N". Activating a result (click, Enter) moves the canvas highlight and scroll, NOT the focus: it stays on the card, so the
  reader can arrow on through the list; the header Search button is a toggle (`aria-pressed` follows the panel, a second press closes it).
- **Deferred, on purpose.** Find and the review summary banner are not offered in the print preview: it is the final, read-only mode (the ribbon is gone
  too), and a find there would highlight a page that is no longer editable.
- **F3 in the document (phase 18).** F3 / Shift+F3 with the focus in the DOCUMENT are bound in the canvas shortcut manager (`stepFindResult`). The FIND PANEL is the
  one owner of "armed": the editor calls `TmDocumentCanvasEngineHost.SetFindStepEnabledAsync(true)` (engine `setFindStepEnabled`) when the panel opens and
  `false` in `ClearSearchMarkersAsync`, which EVERY close path of the panel goes through (the close button, Escape / the floating-layer stack, the phone sheet swap).
  Armed and with matches, the engine reports the step (`onFindStepRequested` -> `OnCanvasFindStepRequested` -> `TmDocumentCanvasEngineHost.OnFindStepRequested` ->
  the editor -> `TmDocumentFindPanel.StepAsync`) and has ALREADY cancelled the browser's find bar - so the host must step (a handler that does nothing swallows the
  key); a panel that is open but not mounted falls back to the engine's own `findNext` / `findPrev`. A search started any other way (a command) never takes the key.
  The PANEL owns the active result index and its navigation drives the engine, so the two never disagree - the engine does not step by itself.

## Behaviour of the editor (phase 18)

- **Status bar counts.** The page count and the word count of the status bar come from ONE source each: the page count is the PAGINATED one (the render's
  `pageCount`, what `getPageMetricsJson` and `data-canvas-page-count` report) - the pre-pagination `lastLayout.pages.length` is never a status number - and the
  word count is `countModelWords` (`annotations-state.mjs`), the twin of `TmDocumentEditor.CountWords` (a word is a run of letters / digits inside one run text;
  the body and the headers / footers count). Change one, change the other.
- **Aligned lines.** The alignment shift of a line is applied to its segments ONCE, by `materializeLineDraft` (its ranges hold the live segment refs); the line
  breaker shifts only the caret stops. A test that measures an aligned line compares `segment.rect.x` with the caret stop's x.
- **A panel edit keeps the caret.** The table / cell panel commands return the reader's selection when both ends lie in the edited table, else a caret at the start
  of the edited cell. The host never needs a timer to "protect" the table inspector from a blur: the sticky cell survives only the engine's empty blur report.
- **The comparison and the View tab.** While the comparison replaces the page, `showRuler`, `showBlocks` and `toggleNonPrintingCharacters` are disabled with
  `TmDocumentEditor_UnavailableWhileComparing` (`DocumentEditorCommandRegistry.ComparisonDisabledCommands`, `DocumentEditorCommandContext.IsComparing`); zoom,
  fullscreen and print stay (they act on the view of the comparison too). The contract is the same for every ENTRY, not only the ribbon button: the toggles
  (`ToggleShowBlocksAsync`, `ToggleNonPrintingCharactersAsync`, `SetRulerVisibleAsync`) and `RouteToCanvasEngineAsync` refuse while a comparison is shown (the
  comparison stays, the state is unchanged). `ViewOnlyCommands` lists the commands that run WITHOUT closing the comparison; every other command closes it first.
  The reason key is `DocumentEditorCommandRegistry.ComparingReasonKey`, `DocumentEditorCommandState.DisabledReason` is `"comparing"` (the others: `"read-only"`,
  `"protected"`, `"unavailable"`).
- **One place per control.** Status bar = zoom + Fullscreen; ribbon View tab = ruler, blocks, non-printing characters, zoom, print preview, print; header =
  Print preview (a pressed toggle while the preview is up) + Print to PDF (hidden in the preview, which has its own actions). The ribbon's own Fullscreen toggle is
  `ShowFullscreenButton` (default `true`, the editor passes `false`): a standalone toolbar keeps it, the editor never shows two.
- **Phone Fullscreen (G2).** The phone has no status-bar Fullscreen control and the ribbon is gone, so Fullscreen is reachable there only through the command
  palette (the `fullscreen` command). That is the accepted G2 scope (viewing + light edits); a host that needs a button adds its own.
- **Palette labels.** `TmDocumentEditor_SpacingBefore` / `_After` ("Before" / "After") label the select inside the Paragraph group; the command palette and the
  "More" menu use `_SpacingBeforeCommand` / `_SpacingAfterCommand` ("Spacing before" / "Spacing after").
- **The save time is relative** (`TmDocumentSavedStamp`): "Last saved 2 min ago" from the core relative-time formatter, the absolute moment in the `title`, a
  one-minute `TimeProvider` timer that runs only while a save time is set and is never inside a live region (the editor's live region announces the save itself,
  once). A spec asserts the text with a `FakeTimeProvider`, never the wall clock.
- **The focus ring of the page is the keyboard's.** The hidden textarea always matches `:focus-visible`, so the ring is keyed on `data-focus-visible="true"` on
  the engine mount (`input/focus-modality.mjs`: the modality of the last `keydown` / `pointerdown` at the DOCUMENT level, read once when the textarea receives the
  focus; a later keystroke after a click never makes it appear). Tab into the canvas draws the ring, a click does not; an outline survives forced colors.
- **The floating toolbar's clip.** `miniToolbarClipRect(host)` is the document region: the marked scroller of a bounded frame, otherwise the window below the sticky
  ribbon, and in both cases below the sticky ruler. The tall object panel grows up only when it fits above the object inside the clip.
- **Pagination changed (phase 18, behaviour change).** A paragraph split at a page foot used to push its successor a page further, and a paragraph that ended in a later
  column reported its end in the earlier one; page counts of every long document dropped (the 180-paragraph demo: 79 -> about 23 pages). Anything that persisted
  a page count, a page index, a thumbnail, a golden PDF or a layout snapshot of a document laid out by the old engine must be regenerated: the editor, the browser
  PDF export, the server headless PDF export (`ITempoDocumentLayoutService`), page fields (`PAGE` / `NUMPAGES`), the "Page N" of a find result and the page thumbnails
  all follow the engine's layout.
- **The word count has a shared fixture.** `tests/TestData/document-editor/word-count-cases.json` is asserted by the xUnit `TmDocumentEditorWordCountParityTests`
  (C#) and by `annotations-state.test.mjs` (JS); each side builds its own model from the neutral spec. A change to either counter must change the fixture.
- **Long demo documents.** `phase-22-canvas-performance` is 640 paragraphs (about 75 pages, `DemoDocumentEditorProvider.CanvasPerformanceParagraphCount`); do
  not hard-code a page count in a spec - assert `>= 60` or read `data-canvas-page-count`. `large-perf-1000` is 150 paragraphs (about 18 pages) since the flow fix
  (it was 90 pages only because every split paragraph pushed its successor a page further).

## Library polish and the remaining nits (phase 20)

All additive; no existing public API changed shape.

- **"Page X of Y" follows the VISIBLE page, not the caret** (decision `DE-STATUS-PAGE-FOLLOWS-VIEW`). The number is the engine's active page - the first page that
  reaches below the top quarter of the view (`getPageMetricsJson.activePageIndex`) - so a reader who scrolls away from the caret still reads the number of what
  is on the screen, and the status bar, the page navigator and the print preview agree. The caret is never consulted; "go to page" and a caret move that scrolls
  the document change it only through the scroll. Pinned by `TmDocumentEditorTests.StatusBar_PageNumber_FollowsTheVisiblePage_NotTheCaret` and the bounded-frame
  E2E (`Bounded_StatusBar_NamesThePageTheReaderIsOn`).
- **Counts always go through `Loc.Plural`.** `TmDocumentEditor_AllRevisionsAccepted` / `_AllRevisionsRejected`, `_PendingActions`, `_PasteReportSummary`
  and `TmDocumentComments_MentionCount` became plural families (`_One` / `_Other`, plus `_Few` / `_Many` in Czech and Slovak and `_Many` in French).
  A host that overrode one of the PLAIN keys overrides the family keys now; `TmDocumentEditorPluralCountsTests` guards that no count of the editor is a plain key.
- **Page width has its own icon.** The ribbon button wears `move-horizontal` (the double-headed horizontal arrow, `IconNames.MoveHorizontal`); Fullscreen keeps
  `maximize`. The two used to draw the same four-arrow glyph.
- **The zoom menu shows the current zoom.** The phone's zoom pill menu is a `role="menu"` of three `role="menuitemradio"` entries with `aria-checked`: Fit page
  while the automatic fit is on, Fit text column until the reader zooms again, 100 % at exactly 100 % as a reader's zoom; a pinch to any other scale checks
  none. The checked entry has a trailing check icon (a shape, not only a colour) and a forced-colors `Highlight` outline. The glyphs are distinct (Fit page
  `scan`, Fit text column `align-justify`, 100 % `percent`; the title is `zoom-in`). The editor remembers "Fit text column" only from the report that really moved
  the zoom to a custom percent (a report that still carries the old percent is no result), and every other zoom command - percent, the buttons, automatic, whole
  page, page width - forgets it. The View tab's "Automatic" button wears `wand-sparkles` (it used to be a second `scan`).
- **The zoom pill is an APG menu of `menuitemradio` entries** (decision `DE-ZOOM-PILL-RADIOGROUP-APG`, phase 25; it was a radiogroup before the review). The focus lands on the checked entry when it opens. One tab stop: the checked entry, else the first enabled one (Fit page is disabled while the host pinned `PageFitMode.Off`, and is never the tab stop then). The arrows (Down / Right forward, Up / Left back) move the tab stop AND the focus, wrap, and skip a disabled radio; Home / End jump to the first / last enabled one; Space / Enter pick the focused radio through the native click. Deliberate deviation from the APG select-on-focus: picking a radio runs a zoom command and closes the menu, so the arrows only move the focus. The tab stop starts from the checked radio again on every open. The memory of "Fit text column" is `DocumentTextColumnMemory`: armed with the percent the page had, settled by the first view-state report that moved the percent or by the command's own answer (an unchanged percent in the answer is the result too), so it never stays armed for a later pinch or button to be taken for its result.
- **The image card never lands on the image, and never repeats an open inspector.** The engine's object card (360 px wide, its wrap group on one row) prefers below
  the object, then above it, then BESIDE it (`placement: "side"`, the right edge, else the left, at the object's top, kept whole inside the clip - the clip of a
  flowing editor is the document region, never the docked inspector), and only with room on no side `"overlap"`. While the Image inspector is open on the
  Properties tab (desktop dock or tablet sheet) the card is its first row only - `TmDocumentImageWrapPanel.ActionsOnly`: alt text, caption, replace, delete - because
  the wrapping, the position, the distances, the lock and "More" are the inspector's sections; the root carries `data-image-card="actions"` and the engine
  sizes the card by it. Any of the card's buttons moves the focus into the inspector (`TmDocumentSidePanel.FocusActiveTabAsync` lands on the contextual body
  too). With the inspector closed the full card shows. `data-placement` is on the card.
- **The mini-toolbar scroll cue is written in the writing direction.** The four values of its fade (`--tm-document-cue-toward-end` / `-toward-start` /
  `-at-start` / `-at-end`) swap under `:dir(rtl)`; no gradient names a physical side. (The text-tab cue of the inspector still reads `scrollLeft` and is
  left-to-right only - see the backlog.)
- **The comparison is a service.** `DocumentComparisonService` is registered by `AddTempoBlazorDocumentEditor()`, `AddTempoDocumentEditorMcpTools()` and the demo
  API (`TryAddSingleton`, unsealed with a virtual `Compare`); the editor, `TmDocumentDiffViewer`, `TmDocumentCompareDialog`, the MCP diff / redline tools and the demo
  comparison provider resolve it and fall back to their own instance when a host (or a bUnit test) has no registration. A host registers its own subclass BEFORE the call to change how documents are compared.
- **A changed word is not separated from the punctuation after it.** `DocumentTextDiffSegment.AttachedToPrevious` (new, default `false`) says the original text had
  no whitespace between this segment and the previous one ("Hello world." -> "Hello there." gives `...|Added:there|Unchanged:.` with the full stop attached).
  The block diff viewer lays a row out with one space between two segments except before an attached one, so "there ." is gone; a consumer that joined segments
  itself with a space should do the same (the MCP projection carries `attachedToPrevious`; `DocumentRedlineBuilder` puts the space back inside the run it leads, so a
  redline's old view and new view each read their own text). The join INSIDE a segment is unchanged (frozen by the pre-extraction goldens in `DiffFacadeRegressionTests`).
- **The review card's author color is the core avatar's.** `TmDocumentReviewCard` passes the author key to `TmAvatar.ColorKey` (the same ordinal hash and palette it
  used to compute itself, so no author changes color); `ClassPrefix` stays for compatibility and is planned for removal in the next major version (not
  `[Obsolete]` yet: hosts that build with warnings as errors would break on a minor release). The avatar palette (Blue / Pink / Green / Purple / Orange / Red) shares the
  semantic colors of the library (the same blue as "info", the green of "success"), so an author color can read like a status; a category-token palette of its own is a
  future-major decision (the parity test pins today's colors until then).
- **The wireframe stencil states the band.** `TmDocumentEditor` takes `layoutMode` (`auto` | `desktop` | `tablet` | `mobile`, the values of the other editors):
  `mobile` paints the phone variant at any size, `desktop` / `tablet` the ribbon variant even in a narrow frame, `auto` (and an unknown value) keeps the width rule.

## Document-region modes and the comparison

Besides editing the doc region has two modes (phase 7). The **print preview** is the engine's own state (`openPrintPreview`): no ribbon, page
thumbnails on the left, the page / zoom bar above the page, the action cards and the read-only information on the right (desktop) or in a bar
inside the doc region (tablet / phone). The **comparison** shows `TmDocumentDiffViewer` (`ViewMode` = `DiffViewMode.SideBySide | Unified`,
`OldMeta` / `NewMeta`, `Compact` for the phone's Older / Newer / Differences switch) inside `[data-testid="document-diff-mode"]`; the canvas engine
stays mounted (one canvas, never a copy) and the page surface is `hidden`. It owns the whole workspace on a desktop and a tablet - the docked
inspector steps aside - so a panel asked for from the palette, the ribbon or Ctrl+Alt+V (comments / revisions / versions) first leaves the
comparison ("Back to document") and then shows the panel; a phone's panels are sheets and stay over the comparison. A command that changes the
document leaves the comparison before it runs; a view command (zoom, fullscreen, print preview) does not. The diff is text by block (decision
DE3), never formatted; Replace-all / accept-all and friends follow the usual registry rules.

## Phone scope (decision G2)

A tablet edits in full; a phone views and makes light edits (see [document-editor-tablet-mobile.md](document-editor-tablet-mobile.md) for the full
table). `DocumentEditorCommandRegistry.PhoneRestrictedCommands` is the registry half of that scope - the REGISTERED commands `insertEquation`,
`cellProperties`, `compareDocuments`, `insertSigningField`, `showRuler` (and its alias `toggleRuler`) and `showBlocks` are HIDDEN (`DocumentEditorCommandState.IsVisible`
is `false`, so the command palette does not list them) and disabled whatever the context says while `DocumentEditorCommandContext.IsPhoneLayout` is set, so the
palette and the keyboard cannot reach what the phone chrome hides. The set only bites on registered commands: page layout and the style
management are toolbar buttons and dialogs the phone ribbon simply does not render. The set is a static read-only set owned by the editor; a registered command can read `DocumentEditorCommandContext.IsPhoneLayout` in its own `computeEnabled`.

**The phone surface is a contract (phase 19).** `DocumentEditorPhoneSurfaceTests` renders the editor on a phone and on a tablet and compares what each reaches
- the ribbon tabs and commands, the command palette, the object mini toolbar, the table context menu - with the tables of the "Phone surface" section of
the tablet / phone document. A new tablet-only entry point is added in ONE of three ways, and the test table and that section are updated with it: a
registered command goes into `PhoneRestrictedCommands`; a ribbon button is wrapped in `@if (!PhoneLayout)`; an object property group takes the panel's
`ShortSet` parameter (`TmDocumentImageWrapPanel`, `TmDocumentImageInspector`, `TmDocumentTablePropertiesPanel`). The ruler needs no code on a phone: the
canvas chrome CSS hides `.tm-document-canvas-ruler-shell` under `data-layout="mobile"`, so a host that switched `ShowRuler` on sees none (the parameter
and the engine state are left alone, a tablet resolved from the same document draws it).

**Deterministic object selection in the phone specs.** A tap on the virtualized canvas of a phone is not deterministic, so the phone object specs
(`DocumentEditorPanelsResponsiveE2ETests.Phone_ImageSelection_*` / `Phone_TableCellSelection_*`) select the object through the engine's programmatic
seam - `CanvasInteropBridge` loads the same `interop.mjs` module the host uses, then `selectObject(handle, objectId)` / `selectTextRange(handle, blockId, 0, 2)`
- and only the buttons of the toolbar, the action bar and the sheet are real taps. No harness API was added to the demo or the library: the seam is the
module's own public export.

## Readable scale on a phone (decision `DE-PHONE-READABLE-SCALE`; its open reflow part is replaced by `DE-PHONE-READING-REFLOW`, see below)

At 390 px the fitted A4 page is about 0.4 (text at 5 - 6 px), at 320 px about 0.33. The automatic fit of `DE-AUTO-FIT-READABLE-FLOOR` cannot help a phone: its
floor (0.75) is met by moving the inspector out of the way, and a phone has no inspector to move - the column itself is narrower than the page. Options
weighed: (a) a phone floor (about 0.6) with the document region scrolling sideways, (b) a "fit text column" that crops the page margins (about 0.57, still 8 px
text) and (c) a reading REFLOW that lays the document out at the column width. Only (c) gives readable text without sideways scrolling (the mockups show it),
and it is a layout engine change (page settings, pagination, ruler, thumbnails, find rectangles), not a view option. **Phase 31 did it** (decision
`DE-PHONE-READING-REFLOW`, below); the fitted page is now the "Fit page" entry of the zoom pill (and `PhoneReadingMode.FitPage`). Until then the readable path was
the reader's own zoom, one tap away (still available, and the paged zoom the reflow leaves to):

- **The pinch.** `view/touch-pinch.mjs` binds the shared core `pointer-gesture.js` `attachPinch` (the library has ONE pinch; it is imported across the static-asset
  boundary from `import.meta.url`, `_content/Tempo.Blazor/js/` must be served, as for the other canvases) to the document scroll viewport for touch pointers.
  The helper reports the cumulative scale; the module sends the INCREMENT to the engine's `pinchZoom` command, coalesced to one command per animation frame. The CSS
  owns `touch-action: pan-x pan-y` (`@media (pointer: coarse)`), a non-passive touchmove guard stops the iOS page zoom while two fingers are down. Any pinch
  switches the automatic fit off until Automatic zoom / Fit page / Ctrl+0.
- **The zoom pill and "Fit text column".** `TmDocumentZoomPill` (phone only, above the action bar, hidden while a sheet is open) opens Fit page (`resetZoom`), Fit
  text column and 100 %. `fitTextColumn` (`view/zoom-controller.mjs`: `computeTextColumnScale`, `computeTextColumnScrollLeft`, metrics `textColumnWidth` /
  `marginLeft` from the first page's body box) scales the page without its margins to the column and `cropToTextColumn` (entry.mjs) scrolls the left margin out of view.
  It is a reader zoom: the automatic fit lets go.

### The reading reflow (phase 31, decision `DE-PHONE-READING-REFLOW`)

A phone's default is the engine laying the SAME model out at the column width - a presentation of the layout, never a change of the model. The contract, read from the
sources: `layout/reflow.mjs` (`normalizeReflowOptions`, `reflowPageSettings`, `reflowSection`, `projectReflowModel`, `trimReflowTail`, `buildBlockPageMap`), the `reflow`
option of `layoutCanvasDocument` / `buildDisplayList`, `view/view-modes.mjs` (`view.reflow`, `enterReflow` / `exitReflow` / `setReflow`, the paged zoom commands leave it),
`view/reflow-anchor.mjs` (the reading place as a block) and in `entry.mjs` the `Reflow` section (`isReflowActive`, `syncReflowLayout`, `getPagedRender`,
`execReflowTransition`). Rules a change must keep:

- **Never feed the galley to a paged consumer.** Page metrics, the page of a find result, the page thumbnails, the page images, the print snapshot and the signing areas
  read `engine.getPagedRender()` (interop.mjs does); a new reader of "the pages" does too. The live render is only for what is painted, hit-tested and selected.
- **The reflow signature joins every cache key** (the block cache environment, the display-list page cache context and frame token); a layout of another geometry never
  continues a progressive layout (`progressiveLayout.reflowSignature`).
- **The reader's place is a block anchor**, captured BEFORE and restored AFTER every layout change (`execReflowTransition`, `syncReflowLayout`); never page + fraction.
- A zoom command that is not a text size leaves the reflow in the DISPATCHER (`PAGED_ZOOM_COMMANDS`), so every caller (pill, View tab, Ctrl+0, a host) gets the same rule.
- The galley is chunk pages because a canvas cannot be arbitrarily tall; the page virtualizer takes `pageGap` / `paddingBlock` per plan (a zero gap is a real value).
- Header / footer text is not drawn on the galley and a footnote / endnote is not drawn at a chunk bottom: since phase 41 the notes are a closing Footnotes / Endnotes block plus `TmDocumentNotePopover` on the reference marker (see "Notes in the reflow" in `docs/document-editor-tablet-mobile.md`); do not "fix" a missing footnote by drawing it at a chunk bottom.
- Host knob: `TmDocumentEditor.PhoneReadingMode`; the engine takes an optional column width (`enterReflow { width }`) for hosts and tests that know it, and measures its scroll
  viewport otherwise.

## The `data-priority` contract

Every ribbon command keeps `data-command`, `data-testid` and publishes `data-priority` (`primary` / `secondary` / `overflowonly`) - the rank
declared in `DocumentEditorBuiltInToolbar` (`DefaultItems`, `RibbonLocalCommands`). It is a stable contract for hosts, tests and the Modeling
package: key off those attributes (and `data-tm-group`), never off the toolbar's internal DOM or a positional selector. Which commands fit is
measured by the core `tm-toolbar.js` (lowest rank leaves first, the later of equal ranks first); a phone re-ranks the row for its width (`PhoneKeptCommands`) without changing the published value. Ribbon icons are unique per tab (`ViewTab_NeverGivesTwoCommandsTheSameIcon`).

## Responsive limits that stay (known and documented)

- The command palette is keyed on `data-layout` and is fullscreen for a pinned phone layout.
- With `LayoutMode.Auto` the editor's own container decides the layout, but the modal dialogs and the sheets of the floating root resolve the viewport
  (see "Auto layout caveat" below); pin `LayoutMode` to make them follow the editor.
- **Phone reading reflow stops at the text** (decision `DE-PHONE-READING-REFLOW`, phase 31; notes added in phase 41): the galley draws the body text, lists and tables at the
  column width. The footnote / endnote text is shown through a closing Footnotes / Endnotes block and a note popover / sheet on the reference marker (formatting and links inside a note are plain text there - a richer note view is an open design decision); the header / footer are not drawn on the galley ("Fit page" shows them; the reflow shows a hint). The text column on a 320 px desktop-Chromium frame starts about 12 px
  further in than the mockup (stage padding plus a classic scrollbar); a real device with overlay scrollbars has not been measured. Phase 40 made the side margin of the
  text column the token `--tm-document-reflow-gutter` (12 px in a phone container, 16 px above 640) that the engine reads through a probe when the reflow starts and when the column width changes (a token of 0 is honoured, the probe reads the physical left padding so a right-to-left editor gets the same margin), and the E2E measures it with
  overlay scrollbars emulated; the real-device steps are the checklist in [document-editor-device-checklist.md](document-editor-device-checklist.md).
- **Disabled-command reasons are DocumentEditor infrastructure** (phase 29): `DocumentRibbonReasonProxy` (the focusable reason stop over a disabled select,
  colour picker or dropdown) is `[EditorBrowsable(Never)]` and lives in this package; promoting it to a core `TmToolbarItem.DisabledReason` is a backlog item.
- **Floating-panel cosmetics (phase 32, closed in phase 40)**: the page-layout panel fades the edge of its scrolling body (`ScrollCue`), the image panel tabs are short words that never
  wrap, the form-field popover, the link panel and the image insert panel focus their first control through `InitialFocus`, and the link / image sheets have one footer and no core Done
  (`FooterConfirmsInSheet`). A phone sheet of the form-field popover takes no automatic focus (`FirstControlUnlessKeyboard`: the soft keyboard must not open under a field the caret merely arrived at), its resize guard ignores the viewport resize of the soft keyboard while the focus is inside the popover, and Escape reaches the host as `Escape` (a core sheet raises `OnDismissed("escape")` before it closes) so the editor puts the keyboard back on the canvas through `TmDocumentFieldPopover.OnRestoreFocus`.
- **Tablet-only commands stay hidden on a phone** (G2, phase 19): protect, merge / split and the long image / table sets are offered on tablet and desktop only.

## Dialogs, sheets and the keyboard (phase 13)

- **One source for "sheet or popover".** `TmDocumentFloatingPanel` renders from `TmOverlayPanel.IsSheetChanged` only: a forced
  `LayoutMode.Mobile`, a viewport scope and the probe all resolve in the core, which reports the FIRST resolution too. The wrapper has no
  cascading viewport and no `ResolvedLayoutChanged` handler; it keeps the explicit `Anchor`.
- **Dialogs answer to their own width and to the layout.** The compare dialog's source grid is an intrinsic
  `repeat(auto-fit, minmax(min(100%, 18rem), 1fr))`; the style gallery form, the image library and the page-layout form are narrow by default and
  widen in one `@container tm-doc-floating (width >= 640px)` block (a `TmBreakpoints` constant, the container is the panel body, never the element
  the query styles), gated `:not([data-layout="mobile"])`. The resolved layout wins over the width: `.tm-modal-overlay[data-layout="mobile"]` (the
  modal's overlay reads the viewport scope that a forced `LayoutMode` fills) gives the compare dialog its single column, a readable 40rem column
  and finger-sized footer buttons even on a 1440 px viewport. There is no `@media` on a width in the package (guarded by `TmDocumentEditorPhase13CssTests`).
- **Auto layout caveat.** With `LayoutMode.Auto` the editor measures its OWN container, but the core `TmModal` dialogs resolve the VIEWPORT (no
  scope is cascaded): an editor in a narrow column on a wide screen gets desktop-presented dialogs. A host that wants the dialogs to follow the
  editor pins `LayoutMode` (a forced mode cascades the viewport scope to the dialogs and the floating panels).
- **Phone dialogs above the keyboard.** The version dialog is a sheet (lifted by the core sheet tracker; the focus opens on its label field); the
  compare dialog is fullscreen on a phone and passes `TrackVirtualKeyboard="true"` (the focus opens on the "Change..." button of the first missing
  source). A bounded phone frame attaches the core `tm-visual-viewport.js` to its root through `VisualViewportInterop` and gives
  `--tm-visual-viewport-inset-block-end` up as padding, so the pinned status bar and the action bar are above the keyboard (the inset is measured
  relative to the frame).
- **The floating toolbar follows the frame.** The engine clips the mini / object toolbar payload against the doc-region scroller (`miniToolbarClipRect`):
  outside it the payload is `isVisible: false` with the reason `canvas-selection-scrolled-out` (an object keeps its selection source, so the
  inspector still opens for an object the reader chose), partly visible it is clamped into the clip rect - below the selection when there is no
  room above it - and a scroll that flips the visibility re-reports it as a `layout` report.

## Canvas chrome CSS and the ruler (phase 14)

- **Engine DOM is styled by GLOBAL sheets.** The engine creates the ruler, the block visualisation, the presence, the caret / selection / object chrome and
  the comment / revision markers itself. A scoped `TmDocumentCanvasEngineHost.razor.css` rule written `.host ::deep(.x)` compiles to the invalid selector
  `.host[b-x] (.x)` and never applies (44 such rules were dead). The scoped sheets of the package contain ZERO functional `::deep(` (a hard CSS test);
  a rule for engine DOM lives in `_document-editor-canvas-chrome.css` (ruler, block visualisation, presence, forced colors, reduced motion) or
  `_document-editor-canvas-overlays.css` (comment / revision markers), and a class has exactly ONE rule in ONE file (`CanvasChrome_..._StyledOnlyThere`).
- **The caret, the selection rectangles and the object handles have no shape rule on purpose.** The engine sizes and positions them inline (their geometry is
  data); a revived rule would have added a halo, a second frame and 40 px handles. Their COLOURS are the palette tokens of the next section, and only the
  reduced-motion caret lives in the chrome sheet next to them.
- **The ruler lives in a slot OUTSIDE the host, so it can stick.** `TmDocumentCanvasEngineHost` renders `div.tm-document-canvas-ruler-slot[data-canvas-ruler-slot]`
  in front of the host and `interop.mount` hands it to the engine (`rulerHost`; the previous sibling of the host, else the old in-host mount). The host is
  `overflow-x: auto` = a scroll container, and a sticky element sticks to its NEAREST scroll container. The slot is `position: sticky` with
  `inset-block-start: var(--tm-document-ribbon-block-size, 0px)`: in the bounded frame it sticks to `[data-region="doc"][data-scroll-viewport]` (the
  ribbon is outside the scroller, the variable is 0), in the flowing editor to whatever scrolls the page (window or the host's content area) under the
  sticky ribbon. Never position the ruler from window coordinates and never put an `overflow` on the slot or on an ancestor between it and the scroller.
- **The ruler scales with the fitted page and is aligned by measurement.** The engine writes the scaled track width, the marker positions and the scale
  itself (`--tm-ruler-unit`, `--tm-ruler-margin-start/-end` on the track: a centimetre - or an inch with the view state's `rulerUnit: 'in'` - at the page
  scale; the stylesheet draws major / minor ticks anchored at the left margin and shades the margins). Because the slot is outside the host, the engine
  also aligns the card to the page: `alignRulerToPage` derives the left edge of page one from the centre of any mounted page and the track width and writes
  `margin-inline-start` (after every render, on a `ResizeObserver` of the column and on the sideways scroll of the host's scroll viewport, so a flowing
  editor with a page wider than the column keeps the ruler on the page edge; `overflow-x: clip` on the slot of a flowing editor stops it widening the editor).
  It also publishes how far page one starts below the engine root (`--tm-document-canvas-page-inset-block`), which the shell uses to keep the ruler one
  `--tm-space-4` step above the page, and its own height as `--tm-document-ruler-block-size` on the editor root (the bounded doc region keeps it as
  `scroll-padding-block-start`; `scrollElementIntoViewWithin` honours `scroll-padding-top`, so revealed pages / matches land below it).
- **Ruler states and a11y.** A fitted page keeps its ruler; the print preview, the reading mode and a phone (G2) hide it, `ShowRuler=false` hides the shell
  (`.tm-document-canvas-ruler-shell[hidden]` must beat the author `display: grid`). Only the TRACK is `aria-hidden` (the two pickers are focusable and are
  named from `TmDocumentEditor_RulerTabType` / `_RulerTabLeader`, passed as `rulerLabels` in the mount options). Forced colors redeclare the tick / shade
  custom properties and the markers with system colors. The slot is handed to `interop.mount` as an element reference (a bare mount falls back to the sibling
  in front of the host, then to the host itself - see the CHANGELOG for the two-root note).
- **Presence.** The label's shape is the stylesheet's; the engine writes the user colour and, from the resolved contrast against the two ink tokens, the ink
  (`--tm-document-canvas-presence-ink`). The caret blink (keyframes + `animation`, switched off under `prefers-reduced-motion: reduce`) is the
  stylesheet's too - the engine writes no inline animation.
- **The bounded frame keeps ONE scroller.** `.tm-document-editor[data-frame="bounded"] .tm-document-canvas-engine-host { overflow: visible }` is guarded
  (CSS + live), and no chrome rule may set `overflow` / `height` / `min-block-size` on the host or on the engine root.

## Canvas palette and the single painter (phase 15)

- **Every colour of the canvas chrome is a token.** The text selection, the table cell range and its resize preview, the object frame and its handles, the caret,
  the IME composition underline, the spelling squiggle and the header / footer edit frame use `--tm-document-canvas-selection-fill`, `-table-range-fill`,
  `-table-range-stroke`, `-table-resize-stroke`, `-object-handle-stroke`, `-object-handle-fill`, `-object-selection-stroke`, `-caret`, `-composition-underline`,
  `-squiggle-spelling` and `-header-footer-dim / -frame / -label-ink / -label-fill` (all listed in the `cssVariables` of the `TmDocumentEditor` JSON overlay).
  Section G of `_document-editor-canvas-chrome.css` declares them on `.tm-document-editor` - and on a STANDALONE `.tm-document-canvas-engine-host` only
  (`:not(.tm-document-editor .tm-document-canvas-engine-host)`) - all derived from ONE knob, `--tm-document-canvas-accent`. `render/canvas-palette.mjs` is the only
  JavaScript that names them (a CSS test pins the two lists together) and the only place with a colour literal: the fallback column, the colour the engine always
  had, so the chrome is visible even when the stylesheet is not loaded.
- **The paper is white in a dark theme.** The chrome is drawn ON the paper, so it must read on white in both themes. The dark theme's primary is a light blue and its
  danger a light red, so the accent and the squiggle clamp the lightness of the brand colour (`oklch(from var(--tm-color-primary) min(l, 0.5) c h)`): the brand hue at
  a lightness that reads on white, one formula, no `[data-theme]` block (the strict audit forbids a dark block in a component stylesheet). Handles and the
  header / footer badge use the static `--tm-color-white`; never the theme surface, never `--tm-color-gray-900` (it is WHITE in the dark theme).
- **Overriding.** On the editor element: `--tm-document-canvas-accent` recolours the whole chrome, any single token overrides just itself. Never on the engine host
  inside the editor - it does not declare the palette, so a value there would be ignored too. `--tm-color-primary` rebrands the chrome as well when it is set on the
  element that carries `data-theme` or on any element between it and `.tm-document-editor` (inclusive): a theme root re-declares the colour tokens, so a value on `:root`
  does not pass through it. The canvas painters (the squiggle) watch the theme attributes and `class` of the root and of every ancestor and the inline `style` of
  `<html>`, `<body>` and the theme root; a host that moves the editor under another parent calls `engine.refreshTheme()` (interop `refreshTheme(handle)`).
- **Forced colors redeclare the tokens, nothing out-shouts anything.** Strokes and washes are `Highlight` (the selection a translucent wash, an opaque one would hide
  the text). What is drawn on the white paper stays dark under a dark forced-colors theme too (`CanvasText` is white there): `--tm-color-primary-900` for the caret and
  the IME underline, white handles, a dark tint for the header / footer dim; the squiggle (a canvas drawing) is not recoloured by forced colors. The engine writes
  `var(--token, fallback)` inline, so the chrome sheet contains no `!important` and no colour literal (CSS test) and the engine injects no stylesheet.
- **The DOM overlay is the single painter.** The selection, the table range, the object frame and handles, the caret and the IME underline are painted by their DOM
  elements only (all `data-testid` / `data-canvas-*` hooks kept); the `selection-caret` canvas layer is not drawn into and is not allocated (0 x 0, never
  configured or cleared; `CANVAS_UNALLOCATED_LAYER_KINDS`). While a cell range is active the text rectangles inside it are skipped. Painting both made a selection
  read darker than its 0.28 fill and left a steady canvas caret under the blinking DOM one. The export (`page-image-export`) and the print preview never contained
  that layer; **page thumbnails (phase 16) never use the palette or that layer either - the active-thumbnail frame is CSS.** A new painter of editing chrome goes into
  the DOM overlay, with a token; a canvas painter is only for what has no DOM twin (the squiggle).
- **What is still painted on a canvas follows the theme.** `createCanvasPalette` (owned by the engine) resolves the tokens through the browser (a hidden probe with
  `forced-color-adjust: none`, so `color-mix()`, `oklch()` and system colours become real colours), coalesces any burst of theme signals into one refresh per animation
  frame and calls back only when a palette colour really changed (`onChange`: the squiggle repaints from its last analysis, no layout) and on every signal
  (`onThemeSignal`: the collaborator presence re-measures its ink, which follows the text colours, not the palette). The probe leaves the document with its owner.
- **The legacy WYSIWYG surface is gone from the stylesheets (phase 26, decision `DE-LEGACY-WYSIWYG-CSS-REMOVED`).** The `.tm-wysiwyg-*` / `.tm-document-wysiwyg-host*` rules
  (page, block, image, marker, search match, remote cursor, inline drawing, guides, handles) and the knobs that were declared for them on `:where(:root)`
  (`--tm-document-page-width`, `-page-margin-left/right`, `-page-fit-zoom`, `-zoom`, `-header-distance-from-top`, `-footer-distance-from-bottom`,
  `-paragraph-spacing-after`, `-body-font-*`, `--tm-wysiwyg-inline-drawing-*`, `--tm-wysiwyg-remote-cursor-*`, and the seven z-order knobs nothing reads any more:
  `--tm-document-z-behind-text`, `-z-text`, `-z-search`, `-z-object`, `-z-in-front`, `-z-selection`, `-z-object-overlay`) are deleted: the canvas editor mounts no DOM page, so nothing
  emitted those classes and nothing set those knobs. A host that styled one has nothing left to style - page geometry is the document's `PageSettings`, the zoom is the
  editor's own, remote presence is the overlay of `presence-overlay.mjs`. (The `DocumentMarkerPresentation.CssClass` / `ActiveCssClass` / `For()` members of Abstractions were removed in phase 28; the record keeps `TestId` and `IsInteractive`.) The legacy DOM WYSIWYG JavaScript (`document-editor/render/`, `runtime/`, the render host and every module only they used) was deleted in phase 28 (decision `DE-LEGACY-WYSIWYG-JS-REMOVED`): the canvas is the only renderer, and `no-legacy-surface-imports.test.mjs` keeps it that way. The strict audit baseline of the package is zero; the baseline of the repository only shrinks.
- **Alignment radio groups (phase 26, decision `DE-ALIGNMENT-RADIOGROUP`).** The table alignment and the cell vertical alignment are single-choice sets, so they are WAI-ARIA radio
  groups, not rows of toggle buttons: `role="radiogroup"` named by its visible label (`aria-labelledby`), `role="radio"` buttons with `aria-checked` (never `aria-pressed`), ONE
  roving tab stop on the checked radio, arrows (and Home / End) move the focus AND check the radio they land on, wrapping; Tab, Enter and Space are native. `data-testid`s did not
  change. The key logic is `DocumentRadioGroupController` / `DocumentRadioGroupKeys`; the browser default of the arrows is cancelled by `menu-keys.mjs` through the one
  `DocumentMenuKeysBinding` (the zoom pill's menu uses the same binding). After an arrow choice the editor leaves the focus on the radio (an internal flag read on the panel's
  `@ref`, not a parameter); a click still returns it to the document. The checked segment is a tint + primary ink + a 2px primary bar (not a hue alone), its focus ring a
  text-color outline inside the segment, and in forced colors a `Highlight` fill with a `HighlightText` ring.
- **Ruler tracking.** `render/ruler-tracking.mjs` batches the sideways scroll into one animation frame, reads every rect before it writes and writes only what
  changed; `--tm-document-ruler-block-size` is published only from the ResizeObserver (and only when the number changed).

## Page thumbnails (phase 16)

`TmDocumentPageNavigator` (the "Pages" list of the desktop column, the tablet / phone Pages sheet and the print preview's page strip) pictures every page with a
scaled-down copy of the REAL page. `PageThumbnailMode` on `TmDocumentEditor` (additive; `Auto` default, `Placeholder` = the static paper, nothing painted, for hosts that
open giant documents) is passed to the canvas host, which is the navigator's `ThumbnailSource`; the navigator and the navigation panel have no mode of their own (no
source = the plain list of page buttons). The demo `/document-editor` has a "Page thumbnails" select and `/canvas-engine-host?pageThumbnails=placeholder` pins the mode. `/canvas-engine-host?phoneReading=fitpage` pins the phone's scaled A4 page (the default is the reading reflow) for the specs that measure a fitted page on a phone.

- **Who owns what.** Blazor renders an EMPTY `<span class="tm-document-page-navigator__thumbnail" data-page-index data-virtual>` per page (`<li @key>`) - it never renders a
  child into it, so the child indexes Blazor keeps cannot drift. `view/page-thumbnails.mjs` owns what is inside: one JS-owned `<canvas>` per painted page. The navigator
  asks its `IDocumentPageThumbnailSource` (public; `TmDocumentCanvasEngineHost` implements it) to `AttachPageThumbnailsAsync(navigatorRoot)` once after its first render and
  `DetachPageThumbnailsAsync` on dispose / when the source goes away. The host does not report a success before the module really attached: an attach that arrives before
  the engine is mounted waits on a completion source that the post-mount attach completes (false when the host is disposed or the mount fails first). A navigator guards
  against a late attach (`_syncGeneration`): an attach that lands after a dispose or a source change detaches itself. Interop: `attachPageThumbnails(handle, root, optionsJson)`
  (idempotent per root; options `{ "paint": false }` = the KEYS-ONLY session of `Placeholder`), `detachPageThumbnails(handle, root?)`, `getPageThumbnailStatsJson` (test-only);
  `dispose` detaches every session. No data URL crosses the interop.
- **What is painted.** `renderDisplayListPageToCanvas` (the export renderer, additive options `exactScale`, `canvas`, `pageCommands`, the last one filtered by the printable layers):
  page background, content and objects only - never `selection-caret`, annotations or diagnostics, never the canvas palette - on the document's own page colour, so the paper
  is the same in light and dark. A page is painted only when its layout is COMPLETE: with an unfinished progressive layout the last laid page and the later ones stay
  `pending`. The frame and the active-page marker are CSS tokens; the keyboard ring is an outline of the button outside the card.
- **The scheduler** (all in `page-thumbnails.mjs`, pure and node-tested): an `IntersectionObserver` rooted at the navigator's own scroller - the nearest ancestor that really
  overflows, searched only up to the navigator's region (`.tm-document-navigation`, `.tm-document-print-pages`, `.tm-document-side-panel`, `[data-region]`, `.tm-modal`,
  `.tm-document-editor`), else the viewport - re-resolved when the slots change and by one `ResizeObserver` on the navigator (which also re-queues the visible pages, so a slot
  that had no width is painted when it gets one); one screen of margin; a queue painted at most 2 pages per idle callback / animation frame, nearest the middle of the view first;
  the backing store capped at DPR 2 and 320 px; a content FINGERPRINT per page (a hash of its printable commands and size: text in full up to 4 KB, nested marks to depth 6, image
  sources by their ends, `sequence` excluded because an edit renumbers every later page) as the cache key, computed in `paint()`; the engine reports every full render
  (`addRenderListener`), a trailing 300 ms debounce (max wait 1.5 s) only QUEUES the visible pages and `paint()` decides (cache hit or repaint); a slot that leaves the window
  gives its canvas back (size zeroed, 4 pooled), at most 30 canvases are alive and a page that the cap would give back at once is not painted.
- **Observable state** on the span: `data-thumbnail-state` = `pending` | `painted` | `missing` (the layout is complete and has no such page) | `failed` (a paint threw);
  `data-thumbnail-revision` counts the paints of THIS page. A page that is not `painted` shows the CSS paper placeholder (a few text lines; the hatch for `data-virtual`).
  `IsVirtual` of the page metrics only marks the engine's own mounted window; thumbnails come from the display list, which holds every laid page. The demo document
  `phase-22-canvas-performance` really is sparse past page 1 (a few lines at the foot of each page): the thumbnails say the same as the main canvas does.
- **Keyboard and names.** Each page button is named "Page N of M" (a host label goes in front, the visible text stays inside the name; the overflow warning is the description).
  With a source attached - in `Placeholder` mode too, as a keys-only session - the list is ONE tab stop (the active page, or the first page when the active one is not listed;
  roving `tabindex`) and the module moves the focus: Left / Right by one (mirrored in a right-to-left list), Up / Down by the number of columns the grid really has, Home / End, with
  `preventDefault` (Blazor cannot preventDefault conditionally). Without a source every page keeps its own tab stop. The active page follows the document scroll inside the
  navigator's region by arithmetic on two rectangles - it never calls `focus()` and never scrolls an ancestor, and only a change of `aria-current` moves the list (the canvases
  the module itself adds are mutations too and must not).
- **Tests.** `view/__tests__/page-thumbnails.test.mjs` and `interop-page-thumbnails.test.mjs` (node), `TmDocumentPageNavigatorTests` / `TmDocumentNavigationPanelTests` /
  `TmDocumentEditorPageThumbnailsTests` (bUnit), `DocumentEditorPageThumbnailsE2ETests` (E2E: real pixels, fidelity to the main canvas, one page repaints, 50 keys cost at most 3
  repaints, a 90-page document keeps at most 30 canvases and never freezes the UI, keyboard in both modes, the same paper in both themes, tablet, phone, print preview).

## What the redesign did not do

Share / "back" / the application shell, transactional footers (G8: every change applies at once and is undoable), a Blocks tab
and the Word features of the background of the references (DE-1.9 / DE-2.8 stay in the backlog).

What the later phases (10-38 of plan 146c7e1b) DID add, so it is not listed as missing any more: an automatic fit-width (`PageFitMode`, default narrow-column
fit with a readable floor of 0.75) and a viewport-bounded frame (`Height`, one doc-region scroller, a pinned status bar); real page thumbnails; find / replace
with result page numbers; the phone reading reflow, zoom pill and short image / table sets; accessible disabled-command reasons; a formatted (format-revision)
diff with whitespace-faithful joins and DOCX `w:delText`; the per-page display-list cache; the headless export parity and the browser-captured layout fixture.
Still open: the real-device tuning of the phone reflow and sheets (checklist: `document-editor-device-checklist.md`), the formatting of a note in the reflow popover,
the header / footer text in the reflow (a hint only), and the ribbon state while a picture is selected after a rotation. Plan 146c7e1b phase 21 ran the full E2E lane
(report in the plan's final report); the version bump is the release owner's step.

## Accessibility Expectations

Toolbar, command palette, grid picker, table/image panels, paste report a live region musí být ovladatelné klávesnicí. Dialogové plochy mají mít role/aria modal tam, kde drží focus. Statusy save/autosave/find/paste mají být oznamované přes live region bez rušivého focus skoku.

Compact toolbar nesmí přijít o aria labely jen proto, že skrývá text. Overflow menu musí mít menu role, aktivní položku a šipkovou navigaci.

## Demo Route Checklist

Route `/document-editor` má pro knihovní uživatele pokrývat:

- toolbar mode switch,
- feature toggles pro images, tables a review,
- image provider enabled/disabled stav,
- table properties sample document,
- comments and review sample data,
- paste report sample HTML,
- autosave error provider toggle.

## Headless export parity: host fonts (decision `DE-EXPORT-PARITY-HOST-FONTS`)

The headless export (a snapshot-less PDF / DOCX of a stored document) lays the document out from the advance tables of the faces the HOST registers,
while the live canvas measures with whatever the browser resolves the theme's font stack (`Aptos, Arial, sans-serif`) to. The two paginate the same only
when the host's font catalog resolves the SAME faces the browser does for that stack: on Linux `Arial` resolves to Liberation Sans (the metric-compatible
substitute), not DejaVu Sans, which is ~8 % wider with taller lines (the contract demo was 3 server pages against 4 browser pages). A host catalog
therefore registers ONE family as a whole - never a bold of one family next to the regular of another - and prefers the metric-compatible family; the demo's
`DemoDocumentExportFontCatalog` probes Windows Arial, then Liberation Sans in the Debian (`/usr/share/fonts/truetype/liberation/`), Fedora
(`/usr/share/fonts/liberation-sans/`, `/usr/share/fonts/liberation/`) and Arch (`/usr/share/fonts/TTF/`) locations, then DejaVu Sans, and exposes the
chosen `FamilyName`. A host without any known face keeps failing closed (`TempoDocumentLayoutException`) rather than degrading to non-WYSIWYG output.

Verified (redesign plan 146c7e1b, phase 23): `DocumentEditorHeadlessExportParityE2ETests.BrowserAndServerExports_AgreeOnPaginationAndTextLayer_AndOpenInTmPdfViewer`
is green - the browser export and the server export of the contract demo both paginate to 3 pages with Liberation Sans (`fc-match Arial` and the theme stack's `Arial` step
resolve to it; `Aptos` is not installed, so the stack falls through to Arial). The parity is a property of the HOST's font catalog, not of the engine: the same catalog
on a machine whose `Arial` resolves to another face would paginate differently, which is why the E2E asserts the page count of both paths against each other.

## Layout parity fixture comes from the browser engine (decision `DE-LAYOUT-FIXTURE-FROM-BROWSER`)

`tests/Tempo.Blazor.DocumentFormats.Tests/TestData/layout-snapshot-parity-fixture.json` is a capture of the REAL canvas engine in Chromium, never a product of the headless
(Jint) layout - a fixture generated by the code under test would make the parity test compare the headless layout with itself. The capture is the Playwright spec
`DocumentEditorLayoutFixtureCaptureE2ETests` (gated by `TM_WRITE_BASELINES`, **Linux only**, Inconclusive elsewhere): it lays out the SAME document the headless test uses
(`headless-parity-document.json`) with the SAME face (Dancing Script, ONE weight-400 face registered through `FontFace`), exports the PDF from the live editor and keeps the
`layoutSnapshotJson` of the export request (pretty-printed). Its sidecar `layout-snapshot-parity-fixture.capture.json` records the capture platform (user agent, OS, browser
version, the dominant line pitch, the face descriptors) and the parity test prints it. Traps it guards: the app's own variable `"Dancing Script"` signature face (weight 400 700,
lazy) would compete for the family and be measured as the serif fallback, so the spec aborts its font request (`**/fonts/dancing-script/**`) and asserts exactly one loaded
Dancing Script face, at weight 400; and the captured runs are re-measured in the page, failing on a fallback.

Chromium on Linux measures advances and ascent/descent on whole pixels, the headless layout uses exact advance tables. The line pitch is `ceil((ascent + descent) * 1.15)`, so
the rounded values give a smaller pitch (19 px against 21 px on the committed document: Chromium reports `fontBoundingBoxAscent` 13 and `fontBoundingBoxDescent` 3 for the face at 14.67 px - the exact 13.50 and 4.11 - so `ceil(16 * 1.15)` = 19, while the exact sum 17.60 gives `ceil(20.24)` = 21; the descent comes out as 3, not 4, and 13 + 4 would have given 20), the browser fits more lines on a page (19 pages against 21 headless), and most lines
wrap at another word - the line count is nevertheless the same. The parity test therefore pins, against the capture: the page box at 0.01 px; on page 1 the words of the text,
the x of the first run of each of the first 26 lines (1 pt) and their baselines (1 pt plus one measured pitch difference per line); the dominant line pitch (at most 2 px apart);
the total number of text lines (2 %); and the page count the pitch difference predicts (browser pages x headless pitch / browser pitch, +/- 1 page). Regenerate with
`TM_WRITE_BASELINES=1 dotnet test tests/Tempo.Blazor.E2E --filter "ClassName~DocumentEditorLayoutFixtureCaptureE2ETests"`; the evidence lands in
`tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-23/`.
