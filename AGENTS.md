# Tempo.Blazor – AI Agent Guide

## Project Overview

**Tempo.Blazor** is a comprehensive Blazor component library with 126+ reusable Razor components designed for AI-assisted development. The library provides a complete UI toolkit for building modern Blazor applications with support for multiple render modes (WebAssembly, Server, InteractiveAuto), localization, theming (light/dark), FluentValidation integration, and a CSS design system based on custom properties.

### Key Features
- **125+ reusable Razor components** organized into 28 categories (inputs, data tables, pickers, layout, feedback, charts, dashboards, workflow designer, etc.)
- **Multi-target .NET support**: .NET 8.0, 9.0, and 10.0
- **Full localization support** via `ITmLocalizer` (English, Czech, Slovak and French built-in, extensible)
- **CSS design system** with CSS custom properties (`--tm-*` tokens)
- **Dark mode support** via `ThemeService`
- **FluentValidation integration** (optional separate package)
- **Icon extensibility** via `IconRegistry` and `IIconProvider`
- **WCAG 2.1 AA accessibility compliance**

## Technology Stack

| Category | Technology | Version |
|----------|------------|---------|
| Framework | .NET | 8.0, 9.0, 10.0 |
| UI Framework | Blazor (WASM, Server, InteractiveAuto) | Latest |
| Language | C# | 12 (latest) |
| Styling | CSS Custom Properties (Design Tokens) | - |
| Validation | FluentValidation | 12.1.1 |
| Localization | Microsoft.Extensions.Localization | Matching .NET version |
| Unit Testing | xUnit + bUnit | xUnit 2.9.3, bUnit 1.38.5 |
| E2E Testing | Playwright + MSTest | Playwright 1.51.0 |
| Assertions | FluentAssertions | 8.4.0 |
| Mocking | NSubstitute | 5.3.0 |

## Project Structure

```
TempoBlazor.slnx
├── src/
│   ├── Tempo.Blazor.Abstractions/    # Interfaces and models (NuGet package)
│   ├── Tempo.Blazor/                 # Core component library (NuGet package)
│   ├── Tempo.Blazor.AI/              # AI conversation package (TmMarkdownView, TmAiMessage, TmToolCallCard/Group, TmThinkingIndicator, TmReasoningPanel, TmAiConversation, TmAiComposer, TmPermissionRequest, TmAgentPlan, TmAgentRunTree, TmAgentMonitor, TmModelPicker, TmContextUsage, TmPromptLibrary)
│   ├── Tempo.Blazor.Signing/         # Signing workflows and PDF template designer
│   ├── Tempo.Blazor.FluentValidation/# Optional FluentValidation integration
│   ├── Tempo.Blazor.Demo/            # Blazor WASM demo application
│   ├── Tempo.Blazor.Demo.Shared/     # Shared DTOs between API and Demo
│   ├── Tempo.Blazor.Demo.SharedUI/   # Shared UI components for all demos
│   ├── Tempo.Blazor.Demo.Api/        # ASP.NET Core Minimal API for demo data
│   ├── Tempo.Blazor.Demo.Server/     # Blazor Server demo application
│   └── Tempo.Blazor.Demo.InteractiveAuto/ # InteractiveAuto render mode demo
├── tests/
│   ├── Tempo.Blazor.Tests/           # bUnit component tests
│   ├── Tempo.Blazor.E2E/             # Playwright end-to-end tests
│   ├── Tempo.Blazor.Demo.Api.Tests/  # API integration tests
│   └── Tempo.Blazor.FluentValidation.Tests/  # Validation tests
└── .github/workflows/                 # CI/CD pipelines
```

### Project Dependencies

```
Tempo.Blazor.Abstractions (zero UI dependencies)
    ↑
Tempo.Blazor ────────┐
    ↑                │
Tempo.Blazor.FluentValidation (optional)
    ↑                │
Tempo.Blazor.Demo ◄──┘
    ↑
Tempo.Blazor.Demo.Shared ← Tempo.Blazor.Demo.Api
```

## Build and Test Commands

### Prerequisites
- .NET SDK 8.0, 9.0, and 10.0 installed
- For E2E tests: Playwright browsers installed (`playwright install`)

### Build
```bash
# Build entire solution
dotnet build TempoBlazor.slnx

# Build specific project
dotnet build src/Tempo.Blazor/Tempo.Blazor.csproj

# Build in Release mode (creates NuGet packages)
dotnet build -c Release
```

### Test
```bash
# Run all tests
dotnet test

# Run with verbosity
dotnet test --verbosity normal

# Run specific test project
dotnet test tests/Tempo.Blazor.Tests/
dotnet test tests/Tempo.Blazor.E2E/

# E2E lanes (see docs/e2e-test-lanes.md)
scripts/run-e2e-smoke.ps1   # PR gate: TestCategory=Smoke, < 20 min
scripts/run-e2e-full.ps1    # full lane: entire suite (~1450 tests, ~4h sharded)

# JS engine unit tests (node --test via scripts/run-node-tests.mjs; explicit file enumeration, no globs)
npm ci                         # once: installs esbuild for the document-editor bundle tests
npm run test:document-editor
npm run test:reporting-modules
npm run test:overlay           # core: pointer-drag, pointer-gesture, overlay, workflow/scheduler/dashboard pointer, the pinned-on-top registry (tm-top-layer.test.mjs), tm-pin-on-top.js and the keyboard-inset tracker tm-visual-viewport.js (id-keyed attach/detach, element-relative inset, self-detach of a disconnected element, the additive `minInset` / `openAttribute` / `relativeTo: 'viewport'` options and the no-feedback-loop case for a sticky tracked element)
npm run test:core-modules      # core: tm-animated-number.js (easing/frame math, formatter cache, cancel idempotency) + TmSegmentedControl.razor.js (indicator place/focusOption/release, ResizeObserver bookkeeping) + TmChart.razor.js (the opt-in Responsive plot-box observer: rounded-size change reporting, degenerate-box guard, release) + tm-time-selector.js (keys/PageUp-PageDown, 24h/12h typeahead buffer, auto-repeat 400 ms + acceleration + stop, fit width/height measurement, keyboard-open heuristic 0.6 × max visualViewport, opt-in EnableSwipe via pointer-drag.js, idempotent attach/detach/update) + tm-inline-diff.js (Whole overflow tab stop: scrollHeight > clientHeight + 1, tabindex/role/aria-label only while overflowing, ResizeObserver re-sync, idempotent syncOverflow/release) + tm-active-option.js (the shared "scroll the aria-activedescendant option into view, block: nearest" helper of TokenAutocomplete and TmCommandPalette; its public wrapper `Tempo.Blazor.Helpers.ActiveOptionScrollInterop` is also used by the NotionEditor token dropdown) + tm-accordion.js (`domOrder`: the indexes of the item roots in `compareDocumentPosition` order, null/disconnected roots last and stable, a non-array answers an empty permutation) + tm-tag-picker-search.js (AllowCreate search Enter capture-phase preventDefault so a host form never submits; idempotent attach/detach) — pure-logic node tests
npm run test:signing-runner    # Signing: signing-runner.js + signing-editor.js + pdf-template-designer-pointer.js + coarse-pointer probe
npm run test:diagram-editor    # DiagramEditor: diagram-editor-touch.js + engine tests
npm run test:email-templates   # EmailTemplates: tm-email-save-shortcut.js (Ctrl/⌘+S guard)
npm run test:pdf-viewer        # PdfViewer: pdf-viewer-size/render/continuous/fit/download (RenderTask bookkeeping, continuous math incl. pageScrollTop)
npm run test:notion-db-resize  # NotionEditor: wwwroot/js node tests, whole directory walked recursively (db resize/timeline + notion-editor-caret-reserve.test.mjs: caretReserveDelta/caretReserve + notion-editor-focus-restore.test.mjs: restoreBlockFocus / cancelStatusEdit)
npm run test:wireframe         # Wireframe: wireframe-designer.js pointer/export tests + wireframe-gestures.mjs
npm run test:spreadsheet       # Spreadsheet: canvas palette (tokens), SP1 density and header-highlight helpers in a vm sandbox
npm run test:ai                # Tempo.Blazor.AI: ai-conversation.js (own-scroll suppression, gesture/scrollend release, detach cleanup) + ai-composer.js (Enter/IME guard, combobox suppression, autosize clamp, caret placement, speech wrapper, keyboard-inset tracker that delegates to the core tm-visual-viewport.js: `relativeTo: 'viewport'`, URL rewrite, one-warning fallback) + tm-autonomy-dial.js (arrow/Home/End preventDefault, idempotent attach/detach) + tm-scheduled-runs.js (Alt+arrow move chord: run-id resolution, modifier/key filtering, the shared attachKeyboardMove wrapper)
```

### Package Creation
```bash
# Create NuGet packages
dotnet pack src/Tempo.Blazor.Abstractions/ -c Release -o ./packages
dotnet pack src/Tempo.Blazor/ -c Release -o ./packages
dotnet pack src/Tempo.Blazor.FluentValidation/ -c Release -o ./packages
```

### Run Demo Applications
```bash
# Start Demo API (terminal 1)
cd src/Tempo.Blazor.Demo.Api
dotnet run
# API runs on: https://localhost:5100

# Start Demo WASM (terminal 2)
cd src/Tempo.Blazor.Demo
dotnet run
# App runs on: https://localhost:7106

# Start Demo Server (terminal 2)
cd src/Tempo.Blazor.Demo.Server
dotnet run
# App runs on: https://localhost:7107

# Start InteractiveAuto demo (terminal 3)
cd src/Tempo.Blazor.Demo.InteractiveAuto
dotnet run
# App runs on: https://localhost:7108
```

E2E tests self-host all four demo apps by default (PlaywrightTestBase starts
API/WASM/Server/InteractiveAuto on demand). To run them against externally
managed hosts instead, start the four apps above and set
`TM_E2E_SELF_HOST=false`.

## Code Organization

### Component Categories (31 folders in `src/Tempo.Blazor/Components/`)

| Category | Components |
|----------|------------|
| Activity | `TmActivityLog`, `TmActivityComments`, `TmActivityAttachments`, `TmActivityTimeline`, `TmRichEditorFull`, `TmRichEditorSimple` |
| AITools | `TmAIPrompt` |
| AI | package `Tempo.Blazor.AI`: `TmMarkdownView`, `TmAiMessage`, `TmToolCallCard` / `TmToolCallGroup`, `TmThinkingIndicator`, `TmReasoningPanel`, `TmAiConversation`, `TmAiComposer`, `TmPermissionRequest`, `TmAgentBadge`, `TmAgentLanes`, `TmAgentGraph`, `TmFanOutGrid`, `TmParallelAttempts`, `TmAgentHandoff`, `TmFallbackChain`, `TmAutonomyDial`, `TmMemoryPanel`, `TmDelegateBoard`, `TmScheduledRuns`, `TmConflictRadar`, `TmAgentPresenceOverlay`, `TmAgentPlan`, `TmAgentRunTree`, `TmAgentMonitor`, `TmModelPicker`, `TmContextUsage`, `TmPromptLibrary` — the agent surfaces render the host's SNAPSHOT and never poll or mutate it (the agent plan reports `OnPlanChanged`, the model picker binds the whole `AiModelSelection`, the context panel raises `OnRemoveItem` / `OnCompact`, the prompt library raises `OnUse`); models and parsers live in Abstractions (`Tempo.Blazor.AI.Models`) and no component references an LLM SDK. Contracts: [docs/ai-agents.md](docs/ai-agents.md) (the shared identity, palette and live-data contract), [docs/agent-lanes.md](docs/agent-lanes.md), [docs/agent-graph.md](docs/agent-graph.md), [docs/fan-out-grid.md](docs/fan-out-grid.md), [docs/parallel-attempts.md](docs/parallel-attempts.md), [docs/agent-handoff.md](docs/agent-handoff.md), [docs/fallback-chain.md](docs/fallback-chain.md), [docs/agent-plan.md](docs/agent-plan.md), [docs/agent-run-tree.md](docs/agent-run-tree.md), [docs/agent-monitor.md](docs/agent-monitor.md), [docs/model-picker.md](docs/model-picker.md), [docs/context-usage.md](docs/context-usage.md), [docs/prompt-library.md](docs/prompt-library.md), [docs/delegate-board.md](docs/delegate-board.md), [docs/scheduled-runs.md](docs/scheduled-runs.md), [docs/conflict-radar.md](docs/conflict-radar.md), [docs/agent-presence-overlay.md](docs/agent-presence-overlay.md), and [docs/ai-agent-visualizations.md](docs/ai-agent-visualizations.md) (the simulated-run page that renders every agent surface at once); demos: `/agent-plan`, `/agent-run`, `/model-picker`, `/context-usage`, the end-to-end `/ai-agents` scenario (plan → simulated run with a failing step and Retry → tree → lanes and the agent graph of the same run → the fan-out grid and three parallel attempts → the handoff chain and the fallback chain with its editor → approval in the monitor → fictional model catalogue → three context presentations → prompt library → the delegate board and the week of scheduled runs → the conflict radar over three branches → the presence overlay over the page's own document), and `/ai-agent-visualizations`, ONE simulated multi-agent run (a `TimeProvider`-driven event generator with a monotonic sequence, Play/Pause, a 0.5×/1×/2× speed and a throttled paint) rendered by all twelve visualization surfaces at once, each with its own text/table alternative |
| Approvals | `TmApprovalCard`, `TmReviewQueue` (generic, List/Focus), `TmInlineDiff` (`InlineDiffLayout` Inline/Stacked/Whole), `TmSuggestionCard` (`Disabled` / `DisabledReason` / `ErrorText`) — the human-in-the-loop decision surfaces ([docs/approval-card.md](docs/approval-card.md), [docs/review-queue.md](docs/review-queue.md), [docs/inline-diff.md](docs/inline-diff.md), [docs/suggestion-card.md](docs/suggestion-card.md)); `TmPermissionRequest` lives in the AI package ([docs/permission-request.md](docs/permission-request.md)); demo: `/human-in-the-loop` |
| Chat | `TmChat`, `TmChatBubble`, `TmTypedChat` (generic wrapper composed over `TmChat`) |
| Avatars | `TmAvatar` (additive `ColorKey`: a stable key — id, e-mail, name — picks the background from the Blue / Pink / Green / Purple / Orange / Red palette through an ordinal hash, never `string.GetHashCode`; an explicitly passed `Color` always wins, an empty key keeps Gray), `TmAvatarGroup` |
| Buttons | `TmButton`, `TmSplitButton`, `TmCopyButton` (`TmButton` disabled contract: the shared disabled idiom — `--tm-opacity-disabled` + `cursor: not-allowed`, pointer events reach the button while an anchor keeps `pointer-events: none` — [docs/buttons.md](docs/buttons.md)) |
| Charts | `TmChart` (Bar, Line, Pie, Donut, HorizontalBar — pure SVG; the value axis steps on nice 1/2/5 ticks, every printed number follows `Culture`/`CultureInfo.CurrentCulture` (opt-in `ValueFormat`; `data-*` and SVG coordinates stay invariant), category labels thin from the width they own, and the opt-in `Responsive` makes the viewBox follow the measured plot box — [docs/chart-axis.md](docs/chart-axis.md); additive `AriaLabel` names the `role="img"` plot (null/blank keeps the localized "{0} chart" text alternative, so a host with several charts names each one instead of wrapping it in a `<figure aria-labelledby>`); opt-in `TooltipMode=ChartTooltipMode.Index` adds one hover zone per category, a crosshair, an all-series card, arrow-key navigation and one polite live region — [docs/chart-tooltip.md](docs/chart-tooltip.md); the funnel adds opt-in stage-label placement (`FunnelLabelPlacement` Auto/Inside/Outside), a token ink that clears 4.5:1 on the resolved fill, a visible band for a zero-value stage (`FunnelMinSegmentWidth`) and a visually hidden stage/conversion table for readers — [docs/chart-funnel.md](docs/chart-funnel.md)), `TmStockChart` (Candlestick, OHLC, Line), `TmSparkline` (Line, Bar, Area, Pie; `AriaLabel` summary, `Color`, `ShowMinMax`, `ShowLastPoint`, opt-in `ShowTooltip`, `Element=TmRootElement.Span` for a phrasing `<span>` root), `TmGauge` (Arc, Circular, Linear) |
| Dashboard | `TmDashboard`, `TmWidgetSelector` (drag & resize grid, JS interop) |
| DataDisplay | `TmBadge`, `TmCard`, `TmEmptyState`, `TmMultiViewList`, `TmStatCard` (KPI card: opt-in delta trend with `TrendDirection` + `PositiveIsGood` tone, comparison label, decorative icon, sparkline, loading skeleton, animated numeric value, whole-card link/button target — [docs/stat-card.md](docs/stat-card.md)), `TmAnimatedNumber` (odometer-style number: one node carries the final formatted value, `Announce` is the only live-region opt-in, reduced motion honoured, `tm-animated-number.js` requestAnimationFrame ticker — [docs/animated-number.md](docs/animated-number.md)), `TmTrendList` (compact metric rows: `TrendItem` model, semantic list or a real table, culture-formatted delta with arrow + tone + hidden direction word, per-row sparkline and safe link, empty/loading states — [docs/trend-list.md](docs/trend-list.md)), `TmBreakdownCard` (a whole in parts: largest-remainder shares that add up to 100 %, decorative `aria-hidden` strip over a real table, declared-total remainder row, opt-in period switcher, CSS-only FLIP reorder that reduced motion suppresses — [docs/breakdown-card.md](docs/breakdown-card.md)), `TmUsageMeter` (how much of a quota is gone: `role="meter"` track with invariant `aria-valuenow`/`aria-valuemax` and a culture-formatted `aria-valuetext`, warning/critical states carried by an icon + a word + a colour, an explicit over-limit reading, `UsageCategory` segments over a real table with largest-remainder shares and an "Other" row, `ResetsAt`, `DailyUsage` sparkline, `Title` with `HeadingLevel` and `Compact` that keeps the visible title, `NearLimitContent` call to action, one polite live region for threshold transitions — [docs/usage-meter.md](docs/usage-meter.md)), `TmFacetFilter` (faceted filter: grouped checkbox options with result counts, a per-group search above a threshold, "Show {n} more", active filters as removable chips and a clear-all, `@bind-Selected` over group key → value set with immutable snapshots, anchored dialog popover or phone bottom sheet versus inline, one polite live region for the result count — [docs/facet-filter.md](docs/facet-filter.md)), `TmHighlightedText` (renders a text FRAGMENT with every literal, case- and accent-insensitive occurrence of a search term wrapped in `<mark>`; the query is never a regex and the marked run is the original text — [docs/combobox-match-highlight.md](docs/combobox-match-highlight.md)), `TmSortableList<TItem>` (a generic list the reader can reorder: pointer drag over the shared `pointer-drag.js`/`pointer-gesture.js` helpers with ONE commit on release, a row-per-tab-stop keyboard model — Enter/Space grab, arrows move, Enter/Space drop, Escape rolls back, Alt+arrow steps without grabbing — a per-row move menu as the tap alternative, `OnReorder(SortableReorderArgs)` with from/to indexes and the input source, one polite live region, `Disabled`, `HandleMode` and `KeySelector`, plus the cross-list transfer contract (`Group` / `ListId` / `OnTransfer`, `AllowLocalReorder`) that lets a group of lists accept each other's rows — the host owns the announcement, so a transfer-only list renders no live region of its own — and the opt-in LIVE drag-over report (`TrackDragOver` / `OnDragOver(SortableDragOverArgs)`) that names the list a running drag would land in, throttled by the module and cleared by a resting report — [docs/sortable-list.md](docs/sortable-list.md)), `TmAccordion`, `TmAccordionItem` (two-way expansion: `@bind-IsExpanded` on an item, `@bind-ExpandedKeys` + `OnItemToggled` on the group over item `Key`s — controlled = the callback is present, uncontrolled = seed + last-seen sync, the parameter is never assigned inside); opt-in `HeadingLevel` (item parameter, accordion-wide default, `null` = the DOM stays byte-identical) wraps the header button in `<hN class="tm-accordion-item__heading">`, a value outside 2-6 is clamped; the item order is the DOM order — the render pass learns it, and a host that binds `OnItemToggled` / `ExpandedKeysChanged` additionally asks the browser (`tm-accordion.js`, lazily imported; the order is marked stale when the host re-renders the accordion or an item (un)registers and asked right after that render — one round trip, also behind the single-mode "first expanded key wins" rule, so on Server the correction lags by one round trip — a toggle on a fresh order stays synchronous, toggles are serialized, an answer older than the DOM is discarded, the first failure ends the questions) so a pure re-order or an insert next to a skipped item is exact; with `HeadingLevel` + `Subtitle` the button is named by the title and described by the subtitle (decisions `ACCORDION-HEADING-LEVEL-OPT-IN`, `ACCORDION-CONTROLLED-EXPANSION`), `TmChip`, `TmChipGroup`, `TmKanbanBoard` (drag-and-drop board whose **collapsed zones still catch cards**: `ColumnsCollapsible` narrows a column into a strip that stays a drop target, the host can bind `CollapsedColumns` / `CollapsedLanes` (the "no value" lane addressed by `NoSwimlaneId`), a collapsed swimlane renders one `.tm-kanban__lane-slot` per column instead of dropping its body, and every card carries a WCAG 2.5.7 non-drag "Move…" menu with one roving tab stop per cell — [docs/kanban-board.md](docs/kanban-board.md)), `TmChangeDiff`, `TmOnboardingChecklist` (setup guide / progress tracker over `OnboardingTask`: counted progress with a grammatical plural family, APG disclosure groups, opt-in auto-collapse with focus hand-back, `Dismissible`, `List`/`Card`/`Grid` layouts, one polite live region, celebration state — [docs/onboarding-checklist.md](docs/onboarding-checklist.md)); demo: `/data-display` is the component-level reference and `/analytics-kit` the assembled reporting scenario — the two cross-link (`/data-display` sections link to the scenario, the scenario names its references; same for `/forms` and `/trace-waterfall`, one localized label + nav titles as anchor text, relative hrefs, `DemoCrossLinks` in `Tempo.Blazor.Demo.SharedUI/Components`) — and `/sortable-list` walks the reorder paths |
| Observability | `TmTraceWaterfall` (a generic span waterfall: a flat `TraceSpan` list becomes a tree (orphans under the root, cycles rejected and reported), one shared time axis with ms/s/min ticks, zoom by buttons and by keyboard, metric columns with per-subtree sums, virtualization above 200 rows and a `TimeProvider`-driven live mode — [docs/trace-waterfall.md](docs/trace-waterfall.md)); demo: `/trace-waterfall` (a generated ~150-span agent run, the assembled scenario whose component-level reference is `/data-display` — the two pages cross-link) |
| DataTable | `TmDataTable`, `TmDataTableColumn`, `TmColumnFilter`, `TmColumnPicker`, `TmPagination`, `TmViewManager`, `TmBulkActionBar` |
| Spreadsheet | `TmSpreadsheet`, `TmSpreadsheetGrid`, `TmSpreadsheetToolbar`, `TmSpreadsheetFormulaBar`, `TmSpreadsheetSheetTabs` (Excel-like with formulas, styling, XLSX import/export, freeze panes, merge cells) |
| Dropdowns | `TmDropdown`, `TmDropdownItem`, `TmFilterableDropdown` (opt-in `HighlightMatches` marks the typed term — [docs/combobox-match-highlight.md](docs/combobox-match-highlight.md)) |
| Feedback | `TmNotificationBell`, `TmSkeleton`, `TmSpinner`, `TmAlert`, `TmDialog`, `TmModal` (additive `TrackVirtualKeyboard`, default off: while open as a fullscreen panel or a centred dialog the overlay pads itself by the on-screen keyboard's gap through `VisualViewportInterop`, so the footer stays visible; a bottom sheet keeps `tm-sheet.js`), `TmOverlayPanel` (anchored popover that becomes a sheet on a phone; additive `IsSheetChanged` reports the sheet-versus-popover answer from the first parameter set, so a host never re-derives it — [docs/overlays.md](docs/overlays.md)), `TmProgressBar`, `TmToastContainer`, `TmTooltip`, `TmPopover`, `TmPinnedOnTop` (pin on top for host status UI, 2.12.0, decision `TOP-LAYER-PIN`. ONE pinned-on-top registry in `tm-top-layer.js` that the toasts share, ordered by `(priority, registration)` with toasts at 0. It has three front doors: the `data-tm-pin-on-top` (+ `data-tm-pin-priority`) attribute read by the opt-in public module `js/tm-pin-on-top.js` for markup no component owns, such as `#blazor-error-ui`; the scoped `TopLayerPinService.PinAsync(ElementReference, TopLayerPinOptions?)` → `TopLayerPin`; and the declarative `<TmPinnedOnTop Visible Priority>`. Visibility is the signal, and the module owns `popover`. While a native modal `<dialog>` is open, nothing is raised above it and the pins land again on `close`. The `:where([data-tm-pin-on-top], .tm-pin-on-top)` reset keeps a bottom bar a bar. Contract: [docs/top-layer-pin.md](docs/top-layer-pin.md); demo `/pin-on-top`) |
| Files | `TmAttachmentManager`, `TmFileDropZone`, `TmPdfViewer` (PDF.js v5 powered viewer with thumbnails, search, text layer, rotation, continuous scroll) |
| Filters | `TmFilterBuilder`, `TmFilterChip` |
| Forms | `TmFormField`, `TmFormRow`, `TmFormSection`, `TmValidationSummary`, `TmValidatedField`, `TmDynamicFormRenderer`, `TmFormValidationMessage`, `TmInlineEdit` |
| Gallery | `TmImageGallery`, `TmLightbox` |
| Icons | `TmIcon`, `IconRegistry`, `IIconProvider`, `IconNames` |
| ImportExport | `TmImportWizard`, `TmImportPreview`, `TmExportOptions` |
| Inputs | `TmTextInput`, `TmTextArea` (opt-in `AllowExpand` adds a corner button + Ctrl+Shift+F that open the same live value in a fullscreen `TmModal`, `Expanded`/`ExpandedChanged` controlled-or-uncontrolled, caret and focus carried by `tm-textarea-expand.js` — [docs/input-options.md](docs/input-options.md), demo `/forms`), `TmSelect`, `TmCheckbox`, `TmToggle`, `TmRadio`, `TmRadioGroup`, `TmSegmentedControl<TValue>` (a value out of a small set as one segmented tray: `SegmentedOption<TValue>` model, `Role=RadioGroup` (roving-tabindex radios) or `Role=Tabs` (`tablist` + `aria-controls`), arrows wrap and skip disabled, Home/End, native Enter/Space, measured sliding indicator with a no-JS surface fallback, `Sm`/`Md`/`Lg`, `FullWidth`, horizontal overflow scroller — [docs/segmented-control.md](docs/segmented-control.md)), `TmSearchInput`, `TmPasswordStrengthIndicator`, `TmNumberInput`, `TmDecimalInput` (fokus drží zobrazený text (DECIMAL-FOCUS-KEEPS-TEXT)), `TmEntityPicker`, `TmExpressionEditor`, `TmMultiSelect` (opt-in `HighlightMatches` marks the typed term and `AllowCreate` + `OnCreate` offer a create row as the last option — [docs/combobox-match-highlight.md](docs/combobox-match-highlight.md)), `TmUserPicker`, `TmOtpInput` (segmentovaný OTP/PIN vstup, paste/autofill distribuce, `Masked`, `Invalid`/`Verified` — [docs/otp-input.md](docs/otp-input.md), demo `/otp-input`) |
| Layout | `TmAppShell` (the application frame: one composite over `TmSidebar` / `TmTopBar` / `TmDrawer` / `TmBottomNavigation` / `TmSidePanel` that resolves its own container width — desktop docked column, tablet rail + overlay drawer, phone drawer or bottom bar, resizable work area with a keyboard path and `PersistKey` — [docs/app-shell.md](docs/app-shell.md)), `TmSidebar`, `TmBreadcrumbs`, `TmTopBar`, `TmUserMenu` (account menu: APG menu button over `TmOverlayPanel`, user card, host items, profile completion, theme switch, mobile bottom sheet — [docs/user-menu.md](docs/user-menu.md)), `TmCommandPalette` (searchable command overlay: local filter + async `SearchProvider` with debounce/cancellation, loading/empty/transient states, item icons, badge/code trailing slot, keyboard-hint footer — [docs/command-palette.md](docs/command-palette.md)), `TmDrawer`, `TmSection`, `TmKeyboardShortcutsHelp`, `TmDockManager`, `TmDockPane` |
| DocumentEditor | package `Tempo.Blazor.DocumentEditor`: `TmDocumentEditor` (canvas engine, `LayoutMode` desktop / tablet / phone resolved from its own container, bounded `Height` frame, `PageFitMode`, `PageThumbnailMode`), `TmDocumentEditorToolbar` (compact ribbon on core `TmToolbar`), `TmDocumentEditorStatusBar` (counts through `Loc.Plural`; "Page X of Y" follows the VISIBLE page, not the caret — decision `DE-STATUS-PAGE-FOLLOWS-VIEW`), `TmDocumentSavedStamp` (the relative "Saved 2 minutes ago" stamp over `ITmRelativeTimeFormatter`, ticking on `TimeProvider`), `TmDocumentZoomPill` (the phone's zoom pill: a radio group, Fit page / Fit text column / 100 % with `aria-checked`), `TmDocumentNotePopover` (the text of a footnote / endnote opened from a reference marker of the phone's reading reflow, whose galley ends with a Footnotes / Endnotes block - decision `DE-REFLOW-NOTES-BLOCK`), `TmDocumentImageWrapPanel` (with `ShortSet` for a phone: Inline / Square / Top and bottom, caption, alt text; `ActionsOnly` beside an open Image inspector: the first row only), `TmDocumentReviewCard` (the author color comes from core `TmAvatar.ColorKey`), `TmDocumentDiffViewer` / `TmDocumentCompareDialog` (comparison through the DI-registered `DocumentComparisonService`, `TryAddSingleton` in `AddTempoBlazorDocumentEditor()` / `AddTempoDocumentEditorMcpTools()`; the MCP diff tools and the demo API resolve it too, a host without it falls back to its own instance), find / revision / version panels, floating panels on core `TmOverlayPanel` and dialogs on `TmModal`. Core pieces it consumes (additive): `TmAvatar.ColorKey`, `TmOverlayPanel.IsSheetChanged`, `TmModal.TrackVirtualKeyboard`, `VisualViewportInterop` + `tm-visual-viewport.js`, `TmMobileActionBar` Badge / Primary. Wireframe: stencil `TmDocumentEditor` (role `rich-text-editor`) takes `layoutMode` (auto / desktop / tablet / mobile, as the other editors). Contract: [docs/document-editor-developer-guide.md](docs/document-editor-developer-guide.md), [docs/document-editor-tablet-mobile.md](docs/document-editor-tablet-mobile.md) |
| Navigation | `TmTabs`, `TmTabPanel`, `TmContextMenu`, `TmContextMenuItem` |
| Notifications | `TmNotificationBell` (extended, per-item read, severity) |
| Pickers | `TmDatePicker`, `TmDateRangePicker` (a range plus an optional **comparison window**: `DateRangeComparison` `None`/`PreviousPeriod`/`PreviousYear`/`Custom`, the derived `ComparisonRange` two-way bound, presets from an injected `TimeProvider` with localized labels — [docs/date-range-picker.md](docs/date-range-picker.md)), `TmDateTimePicker`, `TmDateTimeRangePicker`, `TmTimePicker`, `TmTimeSelector` (inline APG spinbutton readout with +/−, AM/PM, fit square/regular, keyboard=open single-line readout, opt-in `EnableSwipe` via shared `pointer-drag.js` — [docs/time-selector.md](docs/time-selector.md), [ADR-0007](docs/adr/0007-time-selector.md); demo `/time-input`), `TmTimeRangePicker` (two ends; default `Presentation=Segments` keeps today's `TmTimeInput` DOM; Popup/Auto adopt `TmTimePicker`/`TmTimeSelector`; additive `AllowOvernightRange` for night shifts), `TmCalendarView` |
| Scheduler | `TmGantt` (tree + timeline Gantt; `LayoutMode` classifies its own container, `TaskPanelMode` presents the task panel inline or as a `TmSidePanel` sheet, `GanttViewDensity.Touch`; mobile container is read-mostly (G2); pointer gestures via `gantt.js`; a mobile container offers no export/import/mapping/reorder — hosts pin `LayoutMode` for the full chrome), `TmScheduler` (Month, Week, Day, Timeline, Agenda). `LayoutMode` classifies its own container; `MobileActionBar` is opt-in (`None` default). `TimelineScale="Days"` turns the Timeline into the resource × day board ("channels × days"): it loads/titles/steps the week, one sticky row per resource, one column per day, lanes + `MaxVisibleEvents` cap + the `TmScheduler_More` overflow opening the Day view, `--tm-scheduler-timeline-day-width` for its columns, and the shared move contract (HTML5 drop, touch hold-and-drag, Alt+Arrow) with the commit keeping the event's time of day. Side panel and event detail are host slots through `TmSidePanel`. Contracts: [docs/gantt.md](docs/gantt.md) and [docs/scheduler.md](docs/scheduler.md) |
| Tags | `TmTagPicker` |
| Timeline | `TmTimeline` |
| Toolbar | `TmToolbar`, `TmToolbarButton`, `TmToolbarFileButton`, `TmToolbarDivider` |
| TreeView | `TmTreeView` |
| Workflow | `TmStepper`, `TmWorkflowDesignerCanvas`, `TmWorkflowToolbox`, `TmWorkflowPropertiesPanel`, `TmWorkflowMinimap` |

Components of the split packages live in their own projects rather than in this folder —
`Tempo.Blazor.EmailTemplates` (`TmEmailTemplateEditor`, `TmEmailTemplatePreview`, `TmEmailPropertyPanel`,
`TmEmailToolbox`, `TmEmailTemplateCanvas`, `TmEmailCanvasBlock`, `TmEmailImportDialog`,
`TmEmailExportDialog`, `TmEmailValidationPanel`, `TmEmailItemDialog`, `TmEmailObjectFields` and the
sub-editors), `Tempo.Blazor.DiagramEditor`, `Tempo.Blazor.Spreadsheet`, `Tempo.Blazor.Signing`, and so on.

### CSS Architecture

```
wwwroot/css/
├── tempo-blazor.css          # Main entry point with @imports
├── tempo-blazor.bundled.css  # Tracked source: the committed bundle of the above
├── tokens.css                # Design tokens (colors, spacing, typography)
├── tokens-dark.css           # Dark mode token overrides
├── base.css                  # Reset and base styles
├── animations.css            # Keyframes and animation utilities
├── breakpoints.css           # Responsive breakpoints
└── components/               # Individual component styles (90+ files)
    ├── _button.css
    ├── _input.css
    ├── _data-table.css
    └── ...
```

### Abstractions (Shared Library)

`Tempo.Blazor.Abstractions` contains zero-UI dependencies:
- **Interfaces**: `IDataTableDataProvider`, `IDropdownDataProvider`, `IFileAttachmentProvider`, `ITmLocalizer`, etc.
- **Models**: `SelectOption`, `DropdownItem`, `DataTableView`, `PagedResult`, `FilterDefinition`, etc.

This allows API/backend projects to reference these contracts without pulling Blazor dependencies.

## Development Conventions

### TDD Workflow
1. **RED**: Write bUnit test first
2. **GREEN**: Implement component to make test pass
3. **REFACTOR**: Clean up while keeping tests green

### Component Guidelines

#### Parameter Attributes
Every `[Parameter]` must have an XML documentation comment:
```csharp
/// <summary>Visual style variant. Defaults to Primary.</summary>
[Parameter] public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
```

#### No Hardcoded Text
All user-visible strings must use localization via `ITmLocalizer`:
```razor
<!-- GOOD -->
<button aria-label="@Loc["TmButton_AriaLabel"]">@Loc["TmButton_Text"]</button>

<!-- BAD -->
<button aria-label="Click me">Click me</button>
```

#### CSS Custom Properties
No hardcoded colors/sizes in CSS. Always use tokens:
```css
/* GOOD */
.tm-btn {
    background: var(--tm-color-primary);
    padding: var(--tm-space-2) var(--tm-space-4);
}

/* BAD */
.tm-btn {
    background: #3b82f6;
    padding: 8px 16px;
}
```

#### Keyboard Activation
Exactly one activation per key press: never emulate Enter/Space on native activatable elements, always emulate on non-native focusables, and fence native children inside emulating containers with `@onkeydown:stopPropagation`. See [docs/keyboard-activation-convention.md](docs/keyboard-activation-convention.md).

### Global Usings
All components have access to `ITmLocalizer` via `_Imports.razor`:
```razor
@inject ITmLocalizer Loc
```

### Component Naming
- **Prefix**: `Tm` (Tempo)
- **Format**: `Tm{ComponentName}.razor`
- **Namespace**: `Tempo.Blazor.Components.{Category}`

## Testing Strategy

### Unit Tests (bUnit)
**Location**: `tests/Tempo.Blazor.Tests/`

Test organization mirrors component structure:
```
Tests/
├── Components/
│   ├── Buttons/TmButtonTests.cs
│   ├── Inputs/TmTextInputTests.cs
│   └── ...
├── Localization/
│   ├── LocalizationTestBase.cs
│   └── TmButtonLocalizationTests.cs
└── Theme/ThemeServiceTests.cs
```

**Test base class** provides mocked localization:
```csharp
public class LocalizationTestBase : TestContext
{
    protected LocalizationTestBase()
    {
        Services.AddSingleton<ITmLocalizer>(new MockTmLocalizer());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }
}
```

### E2E Tests (Playwright)
**Location**: `tests/Tempo.Blazor.E2E/`

Uses MSTest runner (`EnableMSTestRunner=true`). Tests run against running Demo applications:
- WASM: `https://localhost:7106`
- Server: `https://localhost:7107`
- InteractiveAuto: `https://localhost:7108`

Base classes provided:
- `WasmTestBase` – for WASM demo tests
- `ServerTestBase` – for Server demo tests
- `InteractiveAutoTestBase` – for InteractiveAuto demo tests

### API Tests
**Location**: `tests/Tempo.Blazor.Demo.Api.Tests/`

Uses `Microsoft.AspNetCore.Mvc.Testing` for integration testing.

## Localization

### Resource Files
**Location**: `src/Tempo.Blazor/Resources/` — four embedded JSON files (flat `"Key": "Value"` maps):
- `TmResources.json` – English (default)
- `TmResources.cs.json` – Czech
- `TmResources.sk.json` – Slovak
- `TmResources.fr.json` – French

> Note: these replaced the old `.resx` files; there are no `.resx` resources anymore.

### Adding New Keys
1. Add the key to `TmResources.json` (English)
2. Add the key to `TmResources.cs.json` (Czech)
3. Add the key to `TmResources.sk.json` (Slovak)
4. Add the key to `TmResources.fr.json` (French)
5. Use in a component: `@Loc["KeyName"]` (`ITmLocalizer Loc` is injected globally via `_Imports.razor`)
6. Add the key to `MockTmLocalizer` in `tests/Tempo.Blazor.Tests/Localization/LocalizationTestBase.cs` (English map in `BuildEnglishLocalizer`, Czech map in `BuildCzechLocalizer`) so component tests resolve it

`TmResourceCompletenessTests` (same test folder) guards key completeness: every key in the English
table must exist in the Czech, Slovak and French tables, with identical `{0}`-style placeholders,
and every plural family must provide the forms each language's grammar needs (see
[docs/localization-plurals.md](docs/localization-plurals.md)).

### Consuming Application Setup
```csharp
// Program.cs
builder.Services.AddTempoBlazor();

// Optional: Override with custom localizer
builder.Services.AddSingleton<ITmLocalizer, MyCustomLocalizer>();

// Set culture
var culture = new CultureInfo("cs");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
```

## Theming

### Using the Design System
Add CSS to `index.html`:
```html
<link href="_content/Tempo.Blazor/css/tempo-blazor.css" rel="stylesheet" />
```

### Theme Service
```csharp
// ThemeService is automatically registered by AddTempoBlazor()

// Component
@inject ThemeService ThemeService

<div data-theme="@ThemeService.ThemeName">
    <button @onclick="ThemeService.Toggle">Toggle Theme</button>
</div>
```

### Customizing Tokens
Override in app's CSS:
```css
:root {
    --tm-color-primary: #your-brand-color;
    --tm-font-sans: 'Your Font', sans-serif;
}
```

## FluentValidation Integration

### Setup
```bash
dotnet add package Tempo.Blazor.FluentValidation
```

```csharp
// Program.cs
builder.Services.AddTempoFluentValidation(typeof(MyValidator).Assembly);
```

### Usage
```razor
<EditForm Model="model" OnValidSubmit="Submit">
    <FluentValidationValidator />
    
    <TmFormField Label="Name">
        <TmTextInput @bind-Value="model.Name" />
        <ValidationMessage For="() => model.Name" />
    </TmFormField>
</EditForm>
```

## Custom Icons

Register custom icons in `Program.cs`:
```csharp
// Inline SVG
IconRegistry.Register("my-logo", "<path d='...'/><circle .../>");

// Or custom provider
IconRegistry.RegisterProvider(new MyFontIconProvider());
```

Use in components:
```razor
<TmIcon Name="my-logo" />
```

## TmPdfViewer Features

`Tempo.Blazor.PdfViewer` is a split package (static-asset base `_content/Tempo.Blazor.PdfViewer/`)
shipping a PDF.js v5 powered viewer, an annotator and the shared comment-thread cards. Full
contract — fit modes, header/slots, toolbar DOM, responsive behavior, touch and the migration
notes — lives in [docs/pdf-viewer.md](docs/pdf-viewer.md); the demo pages are `/pdf-viewer`,
`/pdf-annotator` and `/redaction`.

### Components

| Component | Purpose |
|-----------|---------|
| `TmPdfViewer` | The viewer: PDF.js rendering, toolbar, thumbnails, search, text layer, rotation, continuous scroll, optional annotations panel |
| `TmPdfAnnotator` | The annotator: `TmPdfViewer` + annotation tools on one merged toolbar (`TmEditorShell` layout) |
| `TmPdfAnnotationThreadPanel` | The viewer's comments panel (docked panel / side sheet / bottom sheet) |
| `TmPdfAnnotatorPanel` | The annotator's thread panel (same cards, annotator chrome) |
| `TmPdfThreadList` / `TmPdfThreadCard` / `TmPdfCommentItem` / `TmPdfComposer` | Shared thread cards used by both panels (PD4) |
| `TmPdfAnnotationLayer` / `TmPdfAnnotatorLayer` | Page-overlay marker layers |
| `TmRedactionLayer` | Redaction stage; keeps its viewer pinned to `SinglePage` |

### TmPdfViewer Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `Url` | `string?` | `null` | PDF document URL (required) |
| `Page` / `PageChanged` | `int` / `EventCallback<int>` | `1` | Two-way bound current page (1-based; scroll-tracked in Continuous) |
| `Scale` / `ScaleChanged` | `double` / `EventCallback<double>` | `1.0` | Two-way bound zoom scale |
| `ViewMode` / `ViewModeChanged` | `PdfViewMode` / `EventCallback<PdfViewMode>` | `SinglePage` | `SinglePage` or `Continuous` |
| `ZoomMode` / `ZoomModeChanged` | `PdfZoomMode` / `EventCallback<PdfZoomMode>` | `Auto` | `Auto` (fit-width on mobile, bound scale elsewhere), `Custom`, `FitWidth`, `FitPage`; any zoom button/preset/pinch demotes to `Custom` |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Responsive layout; a forced value (or a forced cascading `TmLayoutContext` ancestor) pins Desktop/Tablet/Mobile |
| `ToolbarLabels` | `ToolbarLabels` | `Icons` | `Icons` (icon-only), `IconsWithText`, or `Auto` (labels except on a narrow toolbar; labels render below icons on tablet) |
| `ShowToolbar` | `bool` | `true` | Show the toolbar row |
| `ShowThumbnails` | `bool` | `false` | Show the thumbnails sidebar |
| `ShowSearch` | `bool` | `false` | Show the search group / search bar |
| `ShowTextLayer` | `bool` | `false` | Render a selectable text layer over the canvas |
| `ShowViewModeToggle` | `bool` | `false` | Show the single/continuous segmented control |
| `ShowMobileActionBar` | `bool` | `true` | Render the mobile `TmMobileActionBar` (Pages \| Search \| Comments); hosts folding these entries into their own bar pass `false` and use `OpenThumbnailsSheetAsync()` / `OpenSearchAsync()` |
| `AllowRotation` | `bool` | `false` | Show the rotation button (both directions, icon-only on desktop/tablet with the localized text in tooltip + aria-label) |
| `AllowDownload` | `bool` | `true` | Show the Download action (primary; moves into the header with `ShowHeader`) |
| `ShowOpenLink` | `bool` | `true` | Show the "Open in new tab" link |
| `SearchPresentation` | `PdfSearchPresentation` | `Floating` | Desktop/tablet search presentation: `Floating` (card anchored over the body; Escape restores the toolbar focus) or `Inline` (the pre-2.9.1 in-flow bar); mobile always keeps the in-flow bar |
| `ShowFileSize` | `bool` | `true` | Append the formatted file size to the default header subtitle (with `ShowHeader`) |
| `FileSize` | `long?` | `null` | Host-supplied byte size; wins over the PDF.js-reported length (`getDownloadInfo`) |
| `ShowHeader` | `bool` | `false` | Show the document header above the toolbar |
| `Title` / `Subtitle` | `string?` | `null` | Header text; the subtitle defaults to a neutral page count ("Pages: N") |
| `ThumbnailsCollapsed` / `ThumbnailsCollapsedChanged` | `bool` / `EventCallback<bool>` | `false` | Two-way collapsed thumbnails (toolbar "Pages" toggle + sidebar button drive it) |
| `Height` | `string?` | `"600px"` | Viewer height (CSS value; `100%`/`100dvh` resolve through the flex chain) |
| `Class` | `string?` | `null` | Additional CSS classes |
| `EnableAnnotations` | `bool` | `false` | Enable the annotation layer and comments panel (markers render per page in both view modes; FZE-13) |
| `AnnotationProvider` | `IPdfAnnotationProvider?` | `null` | Persistence; in-memory provider when omitted |
| `DocumentId` | `string?` | `null` | Provider document id (falls back to `Url`) |
| `CurrentUser` | `DocumentCommentUser?` | `null` | Author of annotations created in this viewer |
| `ShowResolvedAnnotations` | `bool` | `false` | Show resolved threads by default |
| `Annotations` / `AnnotationsChanged` | `IReadOnlyList<DocumentCommentThread>?` / `EventCallback<...>` | `null` | Seed threads when no provider is supplied |
| `OnTextSelected` | `EventCallback<PdfTextSelection>` | — | Text selection in the text layer (`EnableTextSelectionEvents` without annotations) |
| `EnableTextSelectionEvents` | `bool` | `false` | Raise `OnTextSelected` without enabling the annotation layer |
| `OverlayContent` | `RenderFragment?` | `null` | Overlay aligned with the current page canvas (single-page only) |
| `PageOverlayContent` | `RenderFragment<PdfPageOverlayContext>?` | `null` | Templated per-page overlay (context: `PageNumber`, `IsCurrentPage`, `Width`, `Height`, `Rotation`); every mounted page in Continuous, the current page in SinglePage (FZE-13) |
| `OnDocumentLoaded` | `EventCallback<int>` | — | Total page count once loaded |
| `ToolbarStart` / `ToolbarEnd` | `RenderFragment?` | `null` | Host groups composed into the toolbar (the annotator injects its tools) |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Header slots (used only with `ShowHeader`) |
| `SelectionCtaContent` | `RenderFragment?` | `null` | Content of the sticky in-flow selection CTA row (outside the scroll area) |

Public methods: `GoToPageAsync(int)`, `SetScaleAsync(double)`, `SetZoomModeAsync(PdfZoomMode)`,
`RotateAsync()`, `RotateCounterClockwiseAsync()`, `NextMatchAsync()` / `PreviousMatchAsync()`,
`OpenThumbnailsSheetAsync()`, `OpenSearchAsync()`, `ScrollToAnchorAsync(int, double)`.

### Toolbar, layout and zoom

- **Toolbar** — the core `TmToolbar` (`Overflow=Menu` with priority-based "More"), root class
  `.tm-pdf-viewer__toolbar`, test id `pdf-viewer-toolbar`. Groups carry the stable
  `data-tm-group` values `navigation`, `zoom`, `rotate`, `view`, `panels`, `search`,
  `comments`, `export` (see [docs/toolbar.md](docs/toolbar.md)); hosts key off these, never
  positional selectors. The annotator injects an additional `history` group (its undo/redo
  pair) through `ToolbarStart`, rendered before the tool pills. The page is an editable
  `<input type="number">` (Enter/blur navigates,
  out-of-range reverts), the zoom label is a `TmDropdown` with presets 50/75/100/125/150/200 %
  plus Fit width / Fit page, and the comments toggle shows the open-thread count.
- **Layout modes** — resolved from the viewer's own container (`container-type: inline-size`):
  **desktop** keeps the docked chrome; **tablet** (640–1023 px) starts with the thumbnails
  collapsed, shows labels below icons and the comments panel as a `TmSidePanel` side sheet
  (closed by default); **mobile** (<640 px) gets a compact single-row toolbar with a "More"
  menu, an in-flow `TmMobileActionBar` (Pages | Search | Comments), bottom sheets for the
  thumbnails/comments/zoom/search and `ZoomMode=Auto` → fit-width. `LayoutMode` (or a forced
  cascading `TmLayoutContext` ancestor) pins a mode for tests and hosts; panel defaults apply
  per layout until the user touches the panels themselves.
- **Zoom modes** — `PdfZoomMode`: `Auto` (default; fit-width on a mobile layout, the bound
  `Scale` everywhere else), `Custom` (user/binding-driven — the pre-Auto behavior), `FitWidth`
  and `FitPage` (JavaScript computes the scale from the container and keeps recomputing it on
  resize via a ResizeObserver). A fit scale may fall outside the 50–200 % presets — the exact
  container ratio wins — and is clamped to 0.1–5 in `pdf-viewer.js`. Pinch-zoom commits into
  `Custom` too.
- **View modes** — `SinglePage` renders one canvas; `Continuous` renders a lazy scroll column:
  per-page placeholders with the real aspect ratio, IntersectionObserver + serial render queue
  (a 100+ page document never blocks the UI), canvases released outside the ±50 % viewport band
  (limit 12 painted), `OnVisiblePageChanged` updating `Page`/`PageChanged` + the active
  thumbnail, per-page text layer and search, and the scroll position preserved across zoom /
  rotation / view-mode switches. **Annotations in Continuous (FZE-13; decision
  `PDF-VIEWER-CONTINUOUS-ANNOTATIONS`)**: pages inside the ±50 % viewport band get a Blazor-owned
  overlay slot next to the JS-owned pages DOM (geometry reported via `OnContinuousPageGeometry`,
  so the lazy render and the 12-painted-page limit keep holding), markers render per mounted
  page, text selection resolves the anchor page and clamps cross-page selections, and selecting
  a thread scrolls to its anchor instead of switching the mode. `OverlayContent` stays
  single-page only; the templated `PageOverlayContent` works in both modes.

### TmPdfAnnotator

Built on `TmPdfViewer` + `TmEditorShell`. **One toolbar**: the tool pills (Browse / Highlight /
Comment / Stamp / Draw — `PdfAnnotatorMode`, two-way `Mode`), the color label
(`AnnotationColor`, per-author/role colors via `AuthorColors`/`RoleColors`) and the panel toggle
merge into the embedded viewer's toolbar through `ToolbarStart`/`ToolbarEnd`; the export group
("Export PDF | Export flattened | Print" — `AllowExport`, `ExportFileName`, `ExportAsync(flatten)`,
`PrintAsync()`) lives in the header row when `ShowHeader` is true. Pass-through parameters:
`ShowThumbnails`, `ShowSearch`, `SearchPresentation`, `AllowRotation`,
`ThumbnailsCollapsed` (two-way), `ZoomMode` (two-way), `ShowOpenLink`, `ToolbarLabels`,
`ViewMode`/`ViewModeChanged` (two-way, default `SinglePage` — additive, FZE-14) and
`ShowViewModeToggle` (default `false`, FZE-14). With
`ViewMode.Continuous` the annotator's layer and interaction surface render per page of the
scroll column through the viewer's `PageOverlayContent` slots — every tool anchors on the
slot's page, an ink stroke stays confined to its start page (clipped at the boundary), drafts
and composers stay bound to the draft page, and panel thread selection scrolls to the anchor
(the shared `TmPdfViewer.ScrollToAnchorAsync` path) without leaving Continuous; export/print
are view-mode independent. `TmRedactionLayer` keeps its viewer explicitly pinned to
`SinglePage` with no toggle. `ShowViewerToolbar` (default `true`)
is kept for compatibility: when `false`, the viewer chrome is hidden and the annotator renders a
compact tools row of its own. **Runtime color picker (FZE-12)**: `AllowColorPicker` (default
`true`) turns the color label into a trigger for a `TmColorPalette` popover (a bottom sheet on a
mobile layout); `ColorPalette` overrides the offered colors and `ColorNames` names the swatches.
The chip/palette display color is the picked color or the per-author/role fallback — selecting
the already-checked fallback swatch raises nothing, and the reset action is disabled while the
author color is shown. `AnnotationColorChanged` is two-way: a pick raises the color, the reset
raises `null`, and a new document resets the pick back to the parameter baseline.
Responsive (`LayoutMode`, default `Auto`): **desktop** keeps the
merged toolbar and the docked thread panel; **tablet** renders the tools as a full-width labelled
row and the panel as a docked aside; **mobile is G2 — viewing + light edits only**: the tool
palette offers exactly Browse and Add comment (highlight/stamp/draw are hidden, an active edit
mode falls back to Browse with a localized hint), the F5 `TmMobileActionBar` carries the export
entries and the thread panel is a non-modal bottom sheet (peek/half/full) that starts CLOSED
at load. `ShowPanel`/`ShowPanelChanged` two-way; the panel renders with `ShowChrome=false`
inside the sheet. Touch: one finger or pen draws, two fingers pinch/pan (the in-progress stroke
is cancelled on the second finger; `pen` has priority), and a tablet-only sticky "Highlight"
CTA surfaces a touch-selection draft. **Undo/redo (FZE-15)**: `AllowUndo` (default `true`)
records every annotation mutation on a command stack (`PdfAnnotationHistory`) and renders an
undo/redo pair as its own `data-tm-group="history"` group before the tool pills at every call
site (merged toolbar, tablet/compact row, mobile "More" entries); the buttons disable while a
step is in flight and carry `Ctrl+Z` / `Ctrl+Shift+Z`|`Ctrl+Y` via `aria-keyshortcuts`.
`UndoAsync()`/`RedoAsync()` with `CanUndo`/`CanRedo` are public, `OnHistoryChanged` fires on
every stack transition, and a visually-hidden live region announces the localized result
("Undo: {action}") plus the conflict hint. Undoing a delete re-creates the thread from its
snapshot with a fresh id remapped through the stack, so later steps keep targeting it.

### Architecture

- **JS wrapper** (`pdf-viewer.js`): `window.tmPdfViewer` ES module that dynamically imports
  PDF.js v5, keys document state PER ROOT ELEMENT (never per canvas), renders HiDPI with a DPR
  cap of 2, and splits fit/download/continuous/render logic into node-tested modules
  (`pdf-viewer-fit.mjs`, `pdf-viewer-download.mjs`, `pdf-viewer-continuous.mjs`,
  `pdf-viewer-size.mjs`, `pdf-viewer-render.mjs` — `npm run test:pdf-viewer`). Pinch-zoom comes
  from the core sibling `pointer-gesture.js` imported across the static-asset boundary — never a
  package-local copy (see [docs/touch-interaction.md](docs/touch-interaction.md)).
- **Composition pattern**: `TmNotionPdfBlock` delegates all PDF rendering to `TmPdfViewer` via
  child component parameters; the Notion block only owns caption editing, upload dialog, resize
  handle, and focus handling.
- **Dispatcher safety**: All `[JSInvokable]` methods wrap `StateHasChanged()` in
  `InvokeAsync(() => StateHasChanged())` to avoid Blazor dispatcher errors during JS interop.
- **Token contract**: the package reads canonical core tokens (`--tm-color-primary`,
  `--tm-border-color`, `--tm-radius-card`, `--tm-bg-workspace`, …) — never the removed undefined
  aliases. Component-local knobs live on each root: `--tm-pdf-page-shadow` and
  `--tm-pdf-panel-width` (viewer thumbnails 140px, annotator panel 300px, thread panel 280px).

### Usage

```razor
<!-- Basic viewer -->
<TmPdfViewer Url="https://example.com/doc.pdf" />

<!-- Full-featured, responsive (demo defaults) -->
<TmPdfViewer Url="@pdfUrl"
             ToolbarLabels="ToolbarLabels.Auto"
             ShowThumbnails="true"
             ShowSearch="true"
             ShowTextLayer="true"
             ShowViewModeToggle="true"
             AllowRotation="true"
             AllowDownload="true"
             ShowHeader="true"
             Title="Contract draft"
             Height="600px" />

<!-- Fit-width at every width (opt out of the Auto default) -->
<TmPdfViewer Url="@pdfUrl" ZoomMode="PdfZoomMode.FitWidth" />

<!-- Annotator with a header and export -->
<TmPdfAnnotator Url="@pdfUrl" ShowHeader="true" Title="@title" AllowExport="true" />
```

---

## TmWireframeEditor Chrome & TmDocumentOpenDialog

### Wireframe editor chrome (redesign plan ce19aa8c)

`TmWireframeEditor` renders through the core `TmEditorShell` and, like the DiagramEditor, resolves its presentation from its **own container** (`data-editor-layout` on the root, `LayoutMode="Auto"`, default breakpoints 768 / 1200; a CSS size container `tm-wd-editor`, never the viewport). Full contract: [docs/wireframe-editor.md](docs/wireframe-editor.md).

- **Desktop (≥1200):** header (document title, `HeaderStart` / `HeaderActions` host slots - there is no built-in Open or Save), ONE labelled `TmToolbar` command row (`Overflow=Menu`, "More" for the rest), a docked left panel with **Components | Pages | Layers** tabs (the Pages tab only with `PageNavigation=Panel`; the default `Tabs` keeps the horizontal page tabs), a docked inspector (empty selection = Canvas with device presets / Page / Grid; selection = Element with **Name**), and the minimap card.
- **Tablet (768–1199):** two toolbar rows, the left panel is an overlay drawer and the inspector a non-modal side sheet (at most one open; the core `TmEditorShell` `TabletPanelPresentation.Overlay`, test ids `wd-left-drawer` / `wd-inspector-sheet` kept), the minimap is hidden, 44 px targets on `(pointer: coarse)`; full editing with Pointer Events (drag, handles with `--tm-wd-handle-hit`, two-finger pinch / pan, 500 ms long-press context menu).
- **Mobile (<768) - viewing + light edits (decision G2):** compact header, a tool row, a `TmMobileActionBar` (Add | Pages & layers | Export | More) and ONE non-modal bottom sheet (peek / half / full, starts closed). Selecting an element peeks the Properties sheet with Duplicate / Lock / Delete; the context menu is the shared action sheet; export is a bottom sheet. Resize / rotate handles, rubber band, connectors, align / distribute, grouping, rulers, the minimap and JSON import stay tablet+ (`TmWireframeDesignerCanvas.LightEditing`).

**Stable toolbar contract (frozen):** groups carry `data-tm-group` from the frozen set `tools | history | arrange | group | align | snap | format | view | zoom | file` (additive growth only). Where a group renders (bar / "More" menu / second row) is a layout detail - hosts and tests key off `data-tm-group` and `data-testid`s (`wd-export`, `wd-toggle-left`, `wd-toggle-inspector`, `wd-left-drawer`, `wd-inspector-sheet`, …), never positional selectors on the toolbar DOM.

**`ReadOnly` contract:** `ReadOnly`, `ShowRulers`, `ShowGrid` and `GridSize` are plain `[Parameter]`s and are **never assigned inside the component**. The built-in Read-only / rulers / grid controls drive internal state and raise `ReadOnlyChanged` / `ShowRulersChanged` / `ShowGridChanged` / `GridSizeChanged` (`@bind-…`); the effective state is `IsReadOnly`. A host-pinned `ReadOnly="true"` without `ReadOnlyChanged` hides the toggle and blocks every editing path (canvas, inspector, layers, pages, context menu, toolbox, quick actions).

**Non-drag alternatives (WCAG 2.5.7):** every drag control has a tap / keyboard path - toolbox click / Enter / Space, arrow-key nudge and the inspector X / Y / W / H, layers and pages row menu + F2 + Alt+↑/↓, zoom buttons. A new drag control needs the same.

**Pointer events:** the canvas uses the shared `pointer-drag.js` / `pointer-gesture.js` (served from `_content/Tempo.Blazor/js/`) - never write a second drag or pinch implementation; the middle-button pan is the one documented exception. A gesture cancelled by Escape, `pointercancel` or a second finger rolls back and is announced. Node tests: `npm run test:wireframe`.

**Canvas render gate:** with `LightEditing` the canvas skips a parent render whose snapshot (document identity, page, page size, grid, snapping, read-only, scope, class) and `ContentVersion` are unchanged; the editor bumps `ContentVersion` on every command / undo / page switch. A standalone host must bump it after in-place edits. A new render-affecting `[Parameter]` belongs in `Snapshot()`.

**UI role vocabulary / MCP catalog:** every built-in role slug and synonym is unique (decision `UI-ROLE-SYNONYM-UNIQUE`). `wireframe_list_components` is paged (`hasMore` / `nextSkip`; default take 200) and, with `scopeAppId`/`targetPackIds`, lists app-scoped types first.

### TmDocumentOpenDialog (core, shared)

`TmDocumentOpenDialog` (`src/Tempo.Blazor/Components/Files/`) is the shared "open a document" dialog of the Wireframe, Diagram and Spreadsheet Notion blocks (`ShowModeToggle=true` keeps the Link / Copy choice) and the demo `/document-open-dialog` page. The public API (`Provider`, `Kind`, `Open`, `OnSelected`, `ShowModeToggle`, `DefaultMode`, …), `DocumentOpenResult` and `ITempoDocumentLibraryProvider` are stable; new parameters are opt-in (`ShowRecent` adds a "Recent" node through `BrowseAsync`, `LayoutMode` pins desktop / tablet / mobile for tests). Library-wide queries (the Recent node, a search) state `DocumentLibraryQuery.Scope = DocumentLibraryScope.Library` (`Folder` default, `Subtree`, `Library`; a provider without support may degrade to `Folder`) instead of relying on `FolderPath = null`.

- **Desktop / tablet (dialog body ≥ 640 px):** XLarge modal, collapsible WAI-ARIA tree (`.tm-dod-tree-node`, roving tabindex), breadcrumb, sortable list / grid, always-visible disabled Rename / Delete, radio-card Link / Copy footer.
- **Mobile (< 640 px of dialog body):** a FULLSCREEN drill-down panel: no tree - `button.tm-dod-folder-row[data-path]` rows plus `.tm-dod-back`, two-line document rows with the `PreviewSvg` thumbnail and a per-row "⋯" menu, a `TmMobileActionBar` (`[data-action-id=new-folder|rename|delete]`) + Open in a sticky footer, compact Link / Copy cards, no `.tm-dod-cancel` (the header close cancels); double tap only selects. The layout is measured from the dialog's own container with a 112 px hysteresis while the panel is up (so it cannot flap); E2E that must work in both layouts uses `'.tm-dod-tree-node, .tm-dod-folder-row'`.
- Rules: scoped CSS reaches the `TmModal` body only through `.tm-dod-host ::deep …`; no new animated subject in core stylesheets (`ReducedMotionSelectorTests`); `.tm-dod-*` classes and all `--tm-*` tokens in `TmDocumentOpenDialog.razor.css` must exist (`TmDocumentOpenDialogCssTests`).

---

## TmDiagramEditor Advanced Features

The diagram editor (`TmDiagramEditor`, `TmDiagramCanvas`) supports several advanced productivity features beyond basic drawing:

### Editor Chrome (redesign plan 94d441f2)

Since the DiagramEditor redesign the editor renders through the core `TmEditorShell` and resolves
its presentation from its own container (`data-editor-layout` on the root, default breakpoints
768/1200): desktop (≥1200) shows the full chrome — header (page tabs, document title, ONE
Inspector toggle, "⋯" view-settings menu), one `TmToolbar` command row (`Overflow=Menu` with a
"More" overflow), docked toolbox / inspector, status bar (zoom + Read-only toggle) and a minimap
card;
tablet (768–1199) keeps the docked panels (at most one expanded, the other rails), touch gestures
and the **floating minimap overlay**; mobile (<768) is **viewing + light edits** (G2): a non-modal
bottom sheet (peek/half/full) holds the Shapes palette and the Properties | Layers inspector, a
Select/Shapes/Properties action bar (Pan in More) drives the surfaces, the sheet starts closed at
load, the minimap is opt-in via "⋯" (hidden at load only while that toggle exists), the Shapes
sheet keeps the General category first with the rest collapsed, and resize/rotate, edge drawing,
layout and import stay tablet+ (`TmDiagramCanvas.ShowTransformHandles` / `ShowConnectArrows` drop
the affordances). The mobile inspector presents flat Shapes | Properties | Layers sheet tabs (the
shell's one `Extra` sheet tab).

**Stable toolbar contract (frozen since phase 1):** groups carry `data-tm-group` from the frozen
set `history | clipboard | tools | format | insert | arrange | search | panels | zoom | view |
canvas-size | layout | export | templates | import | readonly`; `ToolbarPreset` (`Full`/`Viewer`)
and `ToolbarGroups` (flags, `null` = by preset) decide the group set; `HeaderStart`/`HeaderActions`
are host-action slots. Where a group renders (header / toolbar row / status bar / More menu) is a
layout detail that may change — hosts (Modeling) key off `data-tm-group`/presets, never positional
CSS selectors on the toolbar's internal DOM. `ReadOnly` is never assigned inside the component;
the built-in toggle drives only the internal user state surfaced as `IsReadOnly`, and a host-pinned
`ReadOnly="true"` hides the toggle and blocks every editing path. The inspector presents
"Properties | Layers" tabs (`InspectorLayout`, `Stacked` opt-in); the minimap chooses card vs
overlay through `MinimapPlacement`; pages stay as top tabs in every layout. **Embedded viewers
(Fáze 9)** — a nested host drives the editor through additive knobs whose defaults are today's
behavior: `ShowPageTabs` (default `true`), `FitToViewAsync(DiagramFitMode)` (+ `FitOnDocumentLoad`,
`DiagramFitMode.Page | Width` — Width scales by the container width only), `ShowMobileZoomOverlay`
(`bool?`, default keeps `IsMobileLayout && ShowToolbar && Zoom`; `true` = the pill on a mobile
layout even chrome-less) and `MinimapInitiallyCollapsed` (seeded once; mobile X1 unchanged).
**Fáze 15 adds the notation-palette knobs**: `PreferredStencilIds` (`IReadOnlyList<string>?` —
stencil ids pinned as the FIRST toolbox library, `data-library-id="notation-palette"` /
`data-pinned="true"`, every other library starts collapsed, unknown ids ignored) and
`PreferredStencilsLabel` (its label; the Modeling dialog passes the profile display name), plus
the public `TmDiagramStencilIcon` (`StencilId`, `Size`, `Class`; always `aria-hidden`, unknown
ids render the generic fallback) for hosts presenting stencils outside the toolbox. Full
contract: [docs/diagram-editor.md](docs/diagram-editor.md).

**Touch:** all pointer work runs on the shared `pointer-drag.js` / `pointer-gesture.js` helpers
(imported by the package's `diagram-editor-touch.js`) — resize/rotate handles carry an invisible
hit area sized by `--tm-diagram-handle-hit` (`var(--tm-space-6)` = 24px,
`var(--tm-touch-target)` = 44px on coarse pointers), two fingers pinch/pan
the `viewBox`, long-press opens the context menu (mobile: the F3 bottom sheet; tablet/desktop: an
anchored finger-sized menu offset from the finger via `data-anchor="touch"`), and toolbox tiles
insert on tap while drag-and-drop keeps working.

### Unified SVG Canvas Architecture (4-pane model)

Inspired by **draw.io / mxGraph**, the canvas uses a single SVG scene with four dedicated `<g>` panes instead of the legacy dual-layer SVG+HTML overlay. This eliminates the CTM/CSS-transform drift bug, enables true global Z-order interleaving between nodes and edges, and allows simple stencils to render as native SVG primitives.

| Pane | CSS Class | Purpose | Pointer Events |
|------|-----------|---------|----------------|
| **Background** | `.tm-diagram-bg-pane` | Grid, page background, page shadow, model-level group bounds | `none` |
| **Scene / Draw** | `.tm-diagram-scene-pane` | Nodes (native SVG shape + `<foreignObject>` label) and edges interleaved by `ZIndex` | `auto` |
| **Overlay** | `.tm-diagram-overlay-pane` | Selection outlines, drop-target highlights | `none` |
| **Decorator** | `.tm-diagram-decorator-pane` | Resize/rotate handles, connect arrows, edge waypoint handles | `auto` |

Key consequences:
- **Nodes** are rendered as `<g class="tm-diagram-node" transform="translate(...) rotate(...)">` containing a native SVG shape (`<rect>`, `<ellipse>`, `<polygon>`) for simple stencils and a `<foreignObject>` with rich HTML content for complex stencils.
- **Edges** live in the same scene pane and can be placed above or below nodes via `ZIndex`.
- **Selection outlines** are SVG `<rect>` elements injected into the overlay pane by `diagram-editor.js`.
- **Resize/rotate handles** are SVG `<rect>`/`<circle>` elements rendered by Blazor into the decorator pane and kept in sync during JS drags.
- **Decorator pane paint order** follows the rule **buttons > gesture hit areas > visual handles**: each selected node renders, in order, (1) `g.tm-diagram-node-handles` (the visible resize/rotate handles plus their enlarged hit areas), (2) `g.tm-diagram-port-hits` (the finger-sized gesture hit circles over the ports) and (3) `g.tm-diagram-connect-arrows` (the quick-connect arrow buttons). Whatever a finger must reach paints last — a press lands on the topmost painted element, so the arrows stay reachable over the port hit discs on a coarse pointer. The JS transform sync (`_updateSelectionTransforms`, `_applyNodeRotation`) keeps every `[data-node-id]` group in the pane in sync generically, and a live resize hides `.tm-diagram-port-hits` and `.tm-diagram-connect-arrows` (their last-rendered positions would be stale while the geometry changes).
- Pan and zoom are driven exclusively by the SVG `viewBox`; there is no `_syncHtmlTransform` or HTML overlay CSS transform.

### Auto Layout (dagre)
- Integrated with `dagre.min.js` for automatic hierarchical layouts.
- `ApplyLayoutCommand` stores previous node positions for full undo/redo support.
- `RunLayoutAsync("TB" | "LR")` computes new positions via JS interop and applies them to the current selection.
- Toolbar dropdown **Layout** and property panel **Arrange → Auto Layout** expose the feature to users.

### Layers Panel
- `DiagramDocument` contains a list of `DiagramLayer` objects (`Id`, `Name`, `Order`, `IsVisible`, `IsLocked`).
- `TmDiagramLayersPanel` renders layer visibility toggles, lock toggles, active-layer radio buttons, inline rename, add/delete, and drag-and-drop reorder.
- `ReorderLayersCommand`, `ToggleLayerVisibilityCommand`, `ToggleLayerLockCommand`, `MoveNodesToLayerCommand` provide undoable operations.
- Canvas filters nodes via `IsLayerVisible` so hidden layers do not render.

### Format Painter
- `CopyStyleCommand` copies a node's `DiagramStyle` (fill, stroke, font, etc.) to a static `DiagramClipboard.Style`.
- `PasteStyleCommand` applies the copied style to any selection and supports undo.
- `CopyStyleCommand` with `includeSize: true` also records `W`/`H` into `DiagramClipboard`.
- `PasteSizeCommand` applies the recorded width/height to selected nodes and supports undo.
- Toolbar buttons and keyboard shortcuts `Ctrl+Shift+C` / `Ctrl+Shift+V` trigger the commands.

### Collapsible Nodes
- `DiagramNode` exposes `IsCollapsible`, `Collapsed`, and `ExpandedHeight`.
- `ToggleCollapseCommand` collapses a node to a header height (preserving original height for undo) and hides child nodes / non-top-bottom ports.
- Built-in stencils such as UML package, UML frame, org-chart manager, BPMN pool, and BPMN subprocess are marked `IsCollapsible = true`.

### Diagram Search
- `DiagramSearchService` performs free-text search across node `Id`, `StencilId`, `Data` values, and edge `Label`.
- `TmDiagramSearchPanel` provides a floating search bar with prev/next navigation.
- `Ctrl+F` is handled in `diagram-editor.js` to open the panel.
- Active results are highlighted with a pulsing `tm-diagram-search-match` CSS class and the canvas auto-centers on the match.

### SQL → ER Diagram Import
- `SqlParser` extracts tables, columns, primary keys, and foreign keys from SQL DDL (`CREATE TABLE`) using regex-based parsing.
- `SqlToErDiagramGenerator` converts parsed tables into `erd.entity` nodes and `DiagramEdge` relationships.
- `TmDiagramSqlImportDialog` provides a modal UI for pasting SQL, selecting layout direction (TB/LR), and previewing table/relation counts.
- Imported diagrams are created as new pages with A4 landscape size and automatically run through the dagre layout.

### CSV → Diagram Import
- `CsvParser` auto-detects delimiter (`,`, `;`, `\t`) and parses headers/rows using `CsvHelper`.
- `CsvToOrgChartGenerator`, `CsvToFlowchartGenerator`, and `CsvToTimelineGenerator` create diagrams from mapped columns.
- `TmDiagramCsvImportDialog` provides a modal UI for pasting CSV, selecting diagram type (Org Chart / Flowchart / Timeline), mapping columns, and previewing data rows.
- Org Chart uses `tree` layout, Flowchart uses `dagre`, and Timeline pre-positions nodes horizontally without auto-layout.

### Edge Rendering & Interaction
- **Cubic Bézier** — `DiagramEdge.CubicBezier` toggles between quadratic (`Q`) and cubic (`C`) SVG path commands for `Routing = "curved"`.
- **Isometric Routing** — `Routing = "isometric"` generates 30°/60°/90°/120°/150° angled segments via the JS orthogonal router.
- **Entity Relation Routing** — `Routing = "entityrelation"` produces horizontal tree-style arms (30px branches from source/target).
- **Block Arrow Shapes** — `Shape = "blockArrow"`, `"doubleArrow"`, `"flexArrow"` render edges as filled SVG polygons with constant or tapered shaft width.
- **Cardinality Labels** — `SourceCardinality` and `TargetCardinality` render as `<text>` elements positioned perpendicular to the edge terminal (~15px offset).
- **Rubber-band Edge Selection** — The JS rubber-band rectangle samples points along each edge path; intersecting edges are added to the selection.
- **Edge Selection Outline** — Selected edges render a dashed `tm-diagram-edge-path--selected-outline` path behind the visible stroke.
- **Virtual Bend Transaction** — Clicking an edge segment to insert a virtual bend + dragging it is captured as a single `DiagramCommandTransaction` (one undo/redo step). Escape during the drag rolls back the transaction.

## TmModelingEditor (Modeling redesign plan)

`Tempo.Blazor.Modeling` turns a semantic model into a diagram and previews it. Since the redesign the editor resolves its presentation from its **own container** (`TmLayoutObserver`, `data-layout` on the root, `container: tm-modeling-editor / inline-size`, breakpoints 768/1200) — desktop (≥1200) renders the core `TmEditorShell` (Header, Left = model tree, Canvas = preview + **collapsible issues dock** — an issues-empty body drops the dock row to `auto`, Right = inspector with **Properties | Relations | Source** tabs (Fáze 13), StatusBar); tablet (768–1199) is the shell's `TabletPanelPresentation.Overlay` (tree drawer `modeling-tree-drawer` + inspector side sheet `modeling-inspector-sheet` + the fourth `modeling-issues-sheet` panel, at most ONE open, all start CLOSED; `modeling-panel-tabs` is the visibility switch — no dock row under the canvas on this band); mobile (<768, G2 viewing + light edits) is a `TmTabs` **Preview | Tree | Inspector | Issues** strip (one panel body mounted), a status card with short visible count labels, a Change-view `TmModal` bottom sheet and the F5 `TmMobileActionBar` — **no drag and no tree→preview insert** (reuse is a desktop/tablet editing intent; on mobile the tree renders neither the "+" button nor the drag grip, and edits go through "Open in editor") and preview zoom is the DE's floating zoom pill + pinch (Fáze 9: `ShowZoomOverlay`, fit-to-width first load). Full contract: [docs/modeling-editor.md](docs/modeling-editor.md).

- **Host contract**: `ShowProviderSelector`/`@bind-ProviderKey` + `ProviderDisplayName` (opt-in header select, MO3), `Height` (CSS length; null keeps `min(768px, 100vh - 32px)`), `PersistKey` (shell width persistence), `LayoutMode`/`InitialMode`/`LayoutBreakpoints`. The editor root carries the frozen `data-*` state contract (`data-open-editor`, `data-provider`, `data-active-panel`, counters) — hosts and tests key off `data-testid="modeling-*"`, never positional selectors into `TmEditorShell`/`TmDiagramEditor` internals (Modeling CSS never touches `.tm-diagram-editor__*`).
- **"Open in editor"** is a viewport-level core `TmModal` + `TmFocusScope` (G6): one header (document title; embedded DE renders `ShowTitle="false"`), NO footer (G8 — `DocumentChanged` edits propagate live, so `CloseOnOverlayClick="false"`), fullscreen `MobilePresentation` on the editor's mobile band, Escape ordering via the DiagramEditor's capture-phase consumers (`tmEscapeHandled` — see [docs/diagram-editor.md](docs/diagram-editor.md)), focus return to the actual trigger (`OpenInEditorTriggerId`, `data-modeling-focus="open-in-editor"` / the mobile `tm-modeling-editor__more-host`).
- **Non-drag alternative (WCAG 2.5.7)**: every tree row carries a sibling "+" button (`modeling-tree-insert-{elementId}`) and the treeitem advertises `Insert` / `Ctrl+Enter` via `aria-keyshortcuts`; the host routes both to `TmModelingDiagramPreview.InsertAtViewportCenterAsync` (viewport center → page center), which raises the SAME `OnNodeDropped` contract as a drop. `AllowNodeDrop="false"` removes drop zone AND alternative.
- **CSP-safe JS**: the package's only JS is the ES module `_content/Tempo.Blazor.Modeling/js/modeling-editor.js` imported via `IJSObjectReference` — NO `<script>` tag in the host, NO `eval` anywhere (guarded by `ModelingNoEvalInteropTests`; the demo Server serves `/modeling-editor?csp=1` under a strict CSP). Exports: `registerTreeDragBridge()`, `scrollTreeElementIntoView`, `focusTreeElement`, `focusTreeGroupHeader`, `focusWithin(root, selector)`, `registerUndoShortcutBridge(editorRoot)` — all scoped to the caller's `ElementReference`; hook selectors are the stable `data-modeling-focus="…"` attributes. The undo bridge (phase 14 review) preventDefaults editor-stack Ctrl+Z/Y on non-text targets inside one editor root so the browser's document-level undo cannot double-fire.
- **Panels**: `TmModelingModelTree` (APG tree, two-way `FilterText`/`CollapsedGroups`, `ShowTitle`; Fáze 12 `Grouping` — `Auto` renders the `ParentId` hierarchy with `CollapsedElementIds` as a separate key space), `TmModelingIssuePanel` (two-way `Collapsed`, `ShowToggle`; sourceless issues are non-interactive divs; Fáze 11 `ShowFilterBar` — severity chips, text search over message/category/source and `Severity`/`Source` sort, editor-owned two-way filter state), `TmModelingDiagramPreview` (`ShowEditActions`, `ShowEmbeddedEditorChrome`, `ShowZoomOverlay` — the mobile band's DE zoom pill + fit-to-width first load, `ShowHeader`, `OpenInEditorTriggerId`; Fáze 15 `ShowLegend`/`LegendEntries`/`LegendDefaultExpanded` — the notation legend card + `ModelingNotationCatalog`), `TmModelingInspector` (read-only by default, MO2; with the Fáze 14 opt-in — `AllowModelEditing` + a writer or `OnModelChanged` — the name, description and scalar properties edit with an editor-owned undo/redo and the `IModelingModelWriter` save contract), `TmModelingRelatedElementsPanel` (Fáze 13 — the inspector's Relations tab), `TmModelingSourcePanel`, `TmModelingViewSelector`. The demo `/modeling-editor` page showcases the opt-in parameters (an editing switch, a Manual/Immediate save-mode selector, `?editing=1`, `?scenario=save-conflict`, `?scenario=hierarchy`).

**Full BPMN authoring (plan `eadbf967`, 2.11.0) — the editor authors a whole process, not only field edits:**

- **Change set v2** (`ModelingModelChangeSet`, Abstractions): `AddedElements` / `AddedRelationships` / `RemovedElementIds` / `RemovedRelationshipIds` / `ViewChanges` plus `ModelingElementChange.ParentId` and relationship re-targeting. `null` always means "unchanged", `""` is a real value (clear the parent / waypoints); one atomic batch whose fixed order is owned by `ModelingChangeSetTranslator.ToOperationBatch`. The EDITOR expands a cascade delete (descendants first + incident relationships + per-view removals) — writers and the engine never cascade ([docs/modeling-authoring.md](docs/modeling-authoring.md) §3).
- **Writer capabilities** (`IModelingModelWriter.Capabilities`, default member `Content`): `Structure` gates palette insert/delete/edge drawing/parent moves, `Layout` gates geometry and Arrange. A missing capability HIDES the action (never renders it disabled); `WriterCapabilities` on the editor can only narrow what the writer advertises. §4.
- **One operation engine** (`ModelingOperationEngine` + `ModelingOperationPolicy.Authoring`, Abstractions) applies every editor commit AND the MCP batch; `ModelingChangeSetTranslator` owns the order; `properties`/`removedProperties` ride on the add/update ops. §6.
- **Property schema + host lookups** (`IModelingPropertySchemaProvider`, `IModelingLookupProvider`, `ModelingPropertySchemaValidator`, `ModelingPropertySchemaResolver`): opt-in per provider key — without a provider the inspector stays the 2.10.0 scalar surface. The inspector's gate is the editor-side verdict; the SAVE re-validates the whole touched set through the same shared validator the MCP batch uses; entity references are stored as `{type,id,display,snapshotAt}` values. §5.
- **Layout persistence** (phase 4): move/resize/waypoint/lane-drop/Arrange is ONE undoable `SetModelingViewLayoutCommand` batch (`set_view_node` + `set_view_connection` + `update_element parentId`); the layout parent is resolved by GEOMETRY with the node's subtree excluded; both embedded editors pass `SnapDocumentOnLoad="false"` so a load never re-snaps a host's layout; the deterministic `ModelingLayoutArranger` backs Arrange (browser dagre stays the DE's own menu); position-less elements are auto-placed (`ModelingDiagramGenerationOptionsDto.AutoPlaceElementsWithoutViewNode`).
- **`TmModelingViewer`** (phase 6): chrome-less read-only viewer — roving text-alternative element list (BFS), diff/heatmap overlays applied to a presentation copy (`Data["viewerState"]` / `["viewerBadge"]` / `["viewerTitle"]`, `DiagramEdge.Title`), `ExportSvgAsync` (resolves overlay tokens), print block. Its overlay comes from the headless **`ModelingModelDiff.Compute(baseline, current)`** in Abstractions (`ModelingDiffOverlayDto`, including `ChangedRelationshipIds`).
- **MCP parity** (phase 7): `modeling_apply_operations` runs the SAME `Authoring` policy (view operations allowed + post-batch re-validation of relationships incident to a parent change), accepts `viewpointRules`, and returns the applied diff; `modeling_get_property_schema` reads the schema the batch judges. Parity and response-shape snapshots live in `tests/Tempo.Blazor.Mcp.Tests` (`ModelingMcpParityTests`, `ModelingMcpContractSnapshotTests`); no existing message string changed.
- **Hosting docs**: [docs/modeling-hosting-guide.md](docs/modeling-hosting-guide.md) is the writer implementation pattern with optimistic concurrency (capabilities, atomic apply, schema/lookups, issue mapping, MCP wiring); the MCP catalog is [docs/modeling-mcp-tools.md](docs/modeling-mcp-tools.md).
- **BPMN 2.0 XML converter** (`Tempo.Blazor.Modeling.BpmnXml`, headless — depends only on `Tempo.Blazor.Abstractions`): deterministic, loss-reporting import/export BPMN 2.0 XML ⇄ `ModelingModelDto` (`IBpmnXmlImporter`/`IBpmnXmlExporter`, `AddTempoBpmnXml()`); safe parser (DTD prohibited, no resolver, size/depth/count limits), headless `BpmnAutoLayout` for models without BPMNDI, Camunda/Signavio/Bizagi tool plugins, host extension namespace `https://tempo.blazor/schemas/bpmn-extensions`; MCP tools `modeling_import_bpmn`/`modeling_export_bpmn`. User guide: [docs/modeling-bpmn-xml.md](docs/modeling-bpmn-xml.md).

## Email Template Editor

The email editor is the 2.10.0 split into three packages, and the split is a **contract**, not an
implementation detail (decisions D11/D17 of `planning/tm-email-template-editor-2.10.md`):

```
Tempo.Blazor.EmailTemplates.Abstractions   model, DTOs, IEmailPreviewRenderer, IEmailTemplateStore,
                                           IEmailSender, save contract, TemplateSecurityOptions,
                                           URL/colour/CSS policy, JSON localization tables
        ↑                                  (no Blazor, no Scriban/Mjml.Net/AngleSharp)
Tempo.Blazor.EmailTemplates                editor UI + model half; no engine, so it runs in WASM
        ↑
Tempo.Blazor.EmailTemplates.Engine         Scriban sandbox, Mjml.Net compiler, AngleSharp sanitizer,
                                           render pipeline, LocalEmailPreviewRenderer
```

Rules that keep it that way:

- **The editor package must never reference the Engine.** `PackageBoundaryTests`
  (`tests/Tempo.Blazor.EmailTemplates.Engine.Tests`) walks the transitive `ProjectReference` closure of
  the editor, of the WASM demos, of `Tempo.ReportServer.Web.Client` and of `Tempo.Blazor.All`; there is
  **no exception any more** (D11 holds for the Report Server too). The scheduled-report e-mail is
  rendered by the server host (`Tempo.ReportServer.Web`: `AddReportServerEmailDelivery()` registers
  the Engine, `ReportEmailDeliveryService` and `ReportScheduleWorker`); `AddCommonServices` (it also runs
  in the WebAssembly leg) only registers the model/stores and a null-object `IReportScheduleRunner`
  (`CanRun = false`) that `AddReportServerEmailDelivery` replaces, so the demo "Run now" button is not offered in the browser
  (decision `REPORTSERVER-ENGINE-SERVER-ONLY`).
  `Tempo.ReportServer.Web` references the `Tempo.ReportServer.Api` exe for its code only: two MSBuild targets in its csproj drop every copy-to-output / copy-to-publish item whose source lies in the Api folder (its `appsettings*.json`, deps/runtimeconfig), because otherwise `dotnet publish` fails with NETSDK1152; never set `ErrorOnDuplicatePublishOutputFiles=false` instead (decision `REPORTSERVER-WEB-NO-API-CONTENT`, guard `WebPublishOutputTests`).
- **The Engine pins `Abstractions` to an exact version** (`[2.10.0]`) through the
  `PinAbstractionsToTheExactVersion` MSBuild target, because the two share `internal` types through
  `InternalsVisibleTo`. `PackageBoundaryTests.PackedEngineNuspec_PinsAbstractionsToTheExactVersion` packs
  the project and reads the `.nuspec`, so the pin cannot regress to a `>=` range.
- **Two registrations, never one:** `AddTempoEmailTemplateEditor()` (UI + model) and
  `AddTempoEmailTemplateEngine()` (rendering). `AddTempoEmailTemplates()` is `[Obsolete]` and registers
  no engine.
- **The preview and the HTML export go through `IEmailPreviewRenderer`** — the only seam a WASM host has
  to implement. A missing registration renders `EmailPreviewStatus.Unavailable`, never an empty iframe.
- **Saving is host-reported:** `OnSave` is `Func<EmailSaveRequest, Task<EmailSaveResult>>?`, there is no
  `OnAutoSave` (auto-save is `EmailSaveTrigger.AutoSave`), and `SaveAsync()` is public so a
  `TmNavigationGuard` can drive it.
- **Escaping is on by default** for the HTML/MJML body (subject/preheader/text stay raw); the only opt-out
  is `{{ value | html.trusted }}` and the result still passes the sanitizer. The URL allow-list replaces a
  refused scheme with `#` and audits `TemplateSecurityEventKind.BlockedUrlScheme`. Never weaken either —
  see the security rules in the plan.
- **Strings are embedded JSON** (`Resources/TmEmailResources[.cs|.sk|.fr].json`) resolved through a closed
  `IStringLocalizer<TmEmailResources>`; the package does not call `AddLocalization()`. A host replaces the
  wording through `ITmEmailLocalizer` / `IStringLocalizer<TmEmailResources>`.

Docs: [docs/email-templates/HOSTING.md](docs/email-templates/HOSTING.md) (registration, preview seam, save
contract, dirty guard, `ReadOnly`, `ItemEditingMode`, layout parameters, audit sink, limits),
[docs/email-templates/TEMPLATE_SYNTAX.md](docs/email-templates/TEMPLATE_SYNTAX.md) (Scriban, escaping, URL
policy, culture), [docs/email-templates/MIGRATION-2.9-to-2.10.md](docs/email-templates/MIGRATION-2.9-to-2.10.md)
(every breaking change with a before/after) and
[docs/email-templates/MJML_ATTRIBUTE_PARITY.md](docs/email-templates/MJML_ATTRIBUTE_PARITY.md).

## JavaScript Interop

**Teardown interop (decision `DISPOSE-JS-CANCELLATION`).** A `DisposeAsync` / `Detach*` / `Unsubscribe*` path that calls JS catches BOTH `JSDisconnectedException` and `OperationCanceledException` (`TaskCanceledException`): a closing Blazor Server circuit cancels the in-flight interop calls, and an escaped one is logged on every closed circuit as "Unhandled exception in circuit" (`CircuitHost[111]`). A file-local helper predicate used in such a filter (`IsInteropFailure(e)`) must list both. Guarded by `DisposeCancellationCensusTests` (a source census over `src/`, with positive controls).

Core JS files in `src/Tempo.Blazor/wwwroot/js/` require `<script>` tags in host pages when using the related core components:
- `dashboard.js` — required by `TmDashboard` (drag & resize grid; imports the shared `pointer-drag.js` from the same folder — no extra script tag)
- `workflow-designer.js` — required by `TmWorkflowDesignerCanvas` (SVG drag, pan, zoom, transition creation)
- `richEditor.js` — required by `TmRichEditorFull` / `TmRichEditorSimple` (contenteditable interop)
- `scheduler.js` — required by `TmScheduler` (classic script, `window.TempoBlazor.Scheduler`). It owns the scheduler maths only: slot snapping, the live size of the event, the resize commit and the roving scroll guard. The gesture itself comes from the shared helpers, loaded by a dynamic `import()` resolved from `document.currentScript.src` (captured while the classic script evaluates — a bare `'_content/…'` specifier is not a module specifier and throws without an import map). `pointer-drag.js` drives the resize (`.tm-scheduler-event-resize-handle`: the time grid renders a top and a bottom handle, the timeline a left and a right handle, and the keyboard resize changes the end only; a compact selected event hides the start grip; `longPressMs: 400`) and the touch move (`.tm-scheduler-timegrid-event` / `.tm-scheduler-timeline-event` / `.tm-scheduler-month-event` with `[draggable="true"]`, `pointerTypes: ['touch']`, 400 ms long-press; mouse and pen stay on HTML5 drag-and-drop). `pointer-gesture.js` supplies `createAutoScroller` for the edge scroll during a drag. A host page needs only the `scheduler.js` script tag; both helpers must be served from the same `_content/Tempo.Blazor/js/` folder, and a per-file CSP hash must list them. Contract: [docs/scheduler.md](docs/scheduler.md) and [docs/touch-interaction.md](docs/touch-interaction.md)
- `gantt.js` — required by `TmGantt` (classic script, `window.tmGantt`): scroll helpers (plus the group form `linkScrollGroup` / `unlinkScrollGroup` that keeps the shared portfolio axis and its cards scrolling together, phase 11) plus the touch phase. The pan (mouse only; a finger or a pen scrolls natively), the dependency drag (mouse, pen and finger), the touch long-press (context menu) and Alt+Up/Down row reorder are sessions of the shared `pointer-drag.js` (`attachTimeline` / `attachTree`, keyed by an id), loaded by a dynamic `import()` resolved from `document.currentScript.src`; `attachVirtualScroll` (phase 12) owns the vertical tree↔timeline sync in the browser and computes the window-virtualization rows through the pure `gantt-virtual.mjs` (`OnViewportRowsChanged` with an overscan/2 hysteresis; `scrollToRow` for the keyboard); `_content/Tempo.Blazor/js/` must be served as a whole and a per-file CSP hash must list `pointer-drag.js` and `pointer-gesture.js`. `TmGantt` resolves its layout from its own container (`LayoutMode`, `data-layout`; a tablet container gets a two-row toolbar and, with `TaskPanelMode="Auto"`, a tabbed `TmSidePanel` task sheet). The context menu, the task/Reports sheets and the export / import / filter / confirm dialogs render as SIBLINGS of `.tm-gantt`, inside the `TmLayoutObserver` `LayoutContent` — the chart root is a CSS size container, and a container is the containing block of every fixed-position descendant, so an overlay inside it gets confined and clipped. A mobile container is read-mostly (G2): viewing, status/percent and adding a task only. Component contract: [docs/gantt.md](docs/gantt.md); helpers: [docs/touch-interaction.md](docs/touch-interaction.md)
- `tm-visual-viewport.js` — the shared ES-module on-screen-keyboard tracker (`attach(element, { id })` / `detach(id)`; writes `--tm-visual-viewport-inset-block-end`, 0px default in `tokens.css`, relative to the tracked element); imported through the public `VisualViewportInterop` by `TmModal.TrackVirtualKeyboard` (fullscreen / centred dialog presentations; a bottom sheet keeps `tm-sheet.js`) and by the DocumentEditor's bounded phone frame — no `<script>` tag, but `_content/Tempo.Blazor/js/` must be served and a per-file CSP hash must list it; see [docs/overlays.md](docs/overlays.md)
- `tm-accordion.js` — the ES module `TmAccordion` imports lazily through `IJSObjectReference` (no `<script>` tag) to read the DOM order of its items with `compareDocumentPosition`; asked only when the host binds `OnItemToggled` / `ExpandedKeysChanged`. `_content/Tempo.Blazor/js/` must be served and a per-file CSP hash must list it, otherwise the order learned from the render pass is used (the same behavior after one failed import)
- `pointer-drag.js` — the shared ES-module pointer-drag helper (capture by pointerId, threshold, long-press, cancel paths); never write a second drag implementation, see [docs/touch-interaction.md](docs/touch-interaction.md)
- `pointer-gesture.js` — the shared ES-module multi-pointer helper (`attachPinch` two-finger pinch/pan with ctrl+wheel zoom, `createAutoScroller` edge auto-scroll); never write a second pinch, a host cancels its drag from the pinch's `onStart`, see [docs/touch-interaction.md](docs/touch-interaction.md)
- `signature-capture.js` — required by `TmSignatureCapture`

Split package assets live under their own static-web-asset base paths:
- `Tempo.Blazor.PdfViewer`: `_content/Tempo.Blazor.PdfViewer/js/pdf-viewer.js`
- `Tempo.Blazor.DiagramEditor`: `_content/Tempo.Blazor.DiagramEditor/js/diagram-editor.js` (classic script; it dynamically imports `diagram-editor-touch.js`; `dagre.min.js`, the d3 bundles and `diagram-arrow-select.js` are separate `<script>` tags), plus `_content/Tempo.Blazor.DiagramEditor/css/tempo-blazor-diagram-editor.css`
- `Tempo.Blazor.Wireframe`: `_content/Tempo.Blazor.Wireframe/js/wireframe-designer.js` (classic script; it dynamic-imports its own `wireframe-gestures.mjs` and, from the core package, the shared `pointer-drag.js` / `pointer-gesture.js` - so **`_content/Tempo.Blazor/js/` must be served** too: without it the canvas has no pointer gestures and logs "the pointer helpers ... could not be loaded"; its middle-button pan is the one documented hand-written gesture outside `pointer-drag.js`, see [docs/touch-interaction.md](docs/touch-interaction.md)), plus `_content/Tempo.Blazor.Wireframe/css/tempo-blazor-wireframe.css`
- `Tempo.Blazor.Spreadsheet`: `_content/Tempo.Blazor.Spreadsheet/js/spreadsheet-interop.js` — the CSP-safe ES module of `TmSpreadsheet` (`clickElementById(id)` opens the hidden XLSX input's file chooser, `downloadBase64(fileName, base64, contentType)` saves the exported workbook through a Blob URL revoked after 40 s), imported lazily through `IJSObjectReference` (prefetched after the first render, disposed by `TmSpreadsheet.DisposeAsync`), no `<script>` tag and NEVER `eval` (guarded by `SpreadsheetNoEvalInteropTests`; a per-file CSP hash must list it; the demo serves `/spreadsheet?csp=1` under a CSP without `unsafe-eval`); and `_content/Tempo.Blazor.Spreadsheet/js/spreadsheet.js` and `_content/Tempo.Blazor.Spreadsheet/js/spreadsheet-canvas.js` — the canvas dynamically imports the shared core `_content/Tempo.Blazor/js/pointer-drag.js` + `pointer-gesture.js` (resolved from `document.currentScript.src`), so a host must serve `_content/Tempo.Blazor/js/` too and a per-file CSP hash must list both helpers (without them the grid keeps its mouse path, logs one warning and touch gestures — tap/double tap/long-press menu/pinch/corner drops — are off). The grid root owns `touch-action: pan-x pan-y` and claims Ctrl+D / Ctrl+R, so page pinch-zoom over the grid is blocked and the two chords fill instead of bookmarking/reloading; contract: [docs/spreadsheet.md](docs/spreadsheet.md#touch-and-pen)
- `Tempo.Blazor.AI`: `_content/Tempo.Blazor.AI/css/tempo-blazor-ai.css` (an `@import` manifest over `css/components/*.css`) — a host registers `AddTempoBlazorAI()` and links the entry stylesheet. The package ships two ES modules, both imported through `IJSObjectReference` (no `<script>` tag, no `unsafe-inline`): `js/ai-markdown.js` (`TmMarkdownView`) delegates the citation chips and the code-block copy button of a rendered document, because a Blazor component cannot sit inside Markdig-generated HTML, and `js/ai-message.js` (`TmAiMessage`) owns the two browser-only behaviours of a turn — the clipboard write behind Copy and the feature-detected `speechSynthesis` behind Read aloud. The message action bar is a `role="toolbar"` with a **Blazor-owned** roving tabindex (computed tab stop + Arrow/Home/End + `ElementReference.FocusAsync`), the pattern `TmEmailVariablePicker` uses — it declares no JS gesture module of its own (`ToolbarRoleGuardTests` allow-lists it with that mechanism). The model/streaming/version/feedback contracts live in `Tempo.Blazor.Abstractions` (`Tempo.Blazor.AI.Models` / `Tempo.Blazor.AI.Services`) so a backend uses them without Blazor; further ES modules arrive with `TmAiConversation`/`TmAiComposer`. `js/ai-composer.js` keeps no `visualViewport` listener: its keyboard tracker (`TrackVirtualKeyboard`; knob `--tm-ai-composer-keyboard-inset`, marker `data-tm-keyboard-open`) delegates to the core `tm-visual-viewport.js`, imported by rewriting the `/_content/Tempo.Blazor.AI/` folder of its own URL to `/_content/Tempo.Blazor/` — so **`_content/Tempo.Blazor/js/` must be served** and a per-file CSP hash must list `tm-visual-viewport.js` for the composer (without it: one console warning, no inset, the CSS fallback `0px`; decision `VISUAL-VIEWPORT-ONE-TRACKER`, [docs/overlays.md](docs/overlays.md)). Markdig (no LLM SDK) is its only third-party dependency; contracts: [docs/ai-markdown.md](docs/ai-markdown.md), [docs/ai-message.md](docs/ai-message.md)
- `Tempo.Blazor.DocumentEditor`: `_content/Tempo.Blazor.DocumentEditor/css/tempo-blazor-document-editor.css` (an `@import` manifest over `css/components/_document-editor*.css` — the root, toolbar, floating, comments, find, panels, canvas-overlays, canvas-chrome and sheets sheets; token-only, no colour literal; the engine-created DOM — ruler, block visualisation, presence, markers — is styled ONLY by these global sheets, never by a scoped `::deep(` rule, and the ruler is mounted in the `.tm-document-canvas-ruler-slot` in front of the canvas host so it can stick) plus ES modules imported through `IJSObjectReference` (no `<script>` tag): the canvas bundle `js/document-editor-canvas/` (rebuilt by `npm run build:document-editor`, freshness-checked by `npm run check:document-editor-bundle`) and the small chrome modules `js/document-editor/interop/region-cycle.mjs` (F6 landmark cycle), `side-panel-tabs.mjs` (text-tab scroll cue), `field-popover-guard.mjs` and `find-panel-keys.mjs` (F3 / Shift+F3 / Enter / Escape of the find panel, one listener per panel); inside the canvas bundle `view/touch-pinch.mjs` (the two-finger pinch zoom of a coarse pointer, over the shared core `pointer-gesture.js` `attachPinch` — never a second pinch) and `input/focus-modality.mjs` (the keyboard-only focus ring: `data-focus-modality` on the editor root, so a mouse click never paints the canvas region outline). The bounded phone frame also imports the core `tm-visual-viewport.js` through the public `VisualViewportInterop` (see its entry above) so the action bar and the sheets clear the on-screen keyboard. The editor resolves its presentation from its OWN container (`LayoutMode`, `data-layout`, breakpoints 640 / 1024 — not the 768 / 1200 of `TmEditorShell`); sheets, dialogs and the floating root render OUTSIDE the `.tm-document-editor__main` size container. Contract: [docs/document-editor-developer-guide.md](docs/document-editor-developer-guide.md), [docs/document-editor-tablet-mobile.md](docs/document-editor-tablet-mobile.md)
- `Tempo.Blazor.NotionEditor`: `_content/Tempo.Blazor.NotionEditor/js/notion-editor.js` (classic script) plus two ES modules the views import themselves, `js/notion-db-column-resize.js` and `js/notion-db-timeline.js`. Both modules import the shared core `pointer-drag.js` by rewriting their own URL (`/Tempo.Blazor.NotionEditor/` → `/Tempo.Blazor/`) — there is no package-local copy — so a host must serve `_content/Tempo.Blazor/js/` as well, and a per-file CSP hash must list `pointer-drag.js` next to the three Notion scripts. Without the helper the table keeps its mouse path, logs one error and column resize is off; the timeline drag does not start. Menus and the inline toolbar are positioned by the core `overlay.js`; `notion-editor.js` still exports `clampFixedElementToViewport` and `adjustInlineToolbarPosition` (the inline toolbar keeps its selection clamp — decision `NOTION-INLINE-TOOLBAR-SELECTION-CLAMP`). Notion localization keys live in the core `TmResources*.json`, not in the package. Contract: [docs/notion-editor.md](docs/notion-editor.md)
- `Tempo.Blazor.Modeling`: `_content/Tempo.Blazor.Modeling/js/modeling-editor.js` — the CSP-safe ES module of the Modeling package (imports itself via `IJSObjectReference`, NO `<script>` tag in the host). Exports `registerTreeDragBridge()` (document-level dragstart/dragend dataTransfer bridge for `TmModelingModelTree`), `scrollTreeElementIntoView(treeRoot, elementId)`, `focusTreeElement(treeRoot, elementId)` and `focusTreeGroupHeader(treeRoot, groupKey)` (tree keyboard navigation over the flat visible list — all three query INSIDE the caller's `treeRoot` `ElementReference`; the group helper targets the APG `role="treeitem"` wrapper via its `data-group-key`) and `focusWithin(root, selector)` (overlay focus move + focus return in `TmModelingEditor`, scoped to the editor root; the hook selectors are the stable `data-modeling-focus="open-in-editor"` / `"open-editor-close"` attributes, never `data-testid`) and `registerUndoShortcutBridge(editorRoot)` (phase 14 review: CAPTURE-phase guard that preventDefaults editor-stack Ctrl+Z/Y on non-text targets inside one editor root, so the browser's document-level undo cannot double-fire). The package never uses `eval` interop — hosts may ship a CSP without `unsafe-eval` (guarded by `ModelingNoEvalInteropTests`; the demo Server host serves `/modeling-editor?csp=1` with such a header for E2E)
### TmPdfTemplateDesigner chrome

The designer toolbar groups are the frozen set `data-tm-group="pages|view|language|zoom|detect"` (additive only). `LayoutBreakpoints` default to 768 / 1200. On a tablet the palette is the rail in the toolbar slot and the inspector is the `TmEditorShell` overlay sheet, opened by a selection; the Left slot stays empty so the Field palette drawer does not open on load.

- `Tempo.Blazor.Signing`: contract [docs/signing.md](docs/signing.md) — SI1 Tm steps with a native date exception, SI2 host-confirmed active steps (a bare click is not proof), SI3 `DefaultSignatureMode` (Draw on a coarse pointer), designer breakpoints 768/1200, runner `TmDrawer` sheet below 640, opt-in `EnablePinchZoom`, role tokens `--tm-signing-role-1..6`. Assets: `_content/Tempo.Blazor.Signing/js/pdf-template-designer.js` (loaded by `TmPdfTemplateDesigner` as an ES module; it imports `pdf-template-designer-pointer.js`, which loads the core `pointer-drag.js`, so **`_content/Tempo.Blazor/js/` must be served** and a CSP hash must list it), `_content/Tempo.Blazor.Signing/js/signing-editor.js` (the editors' neutral ES module — `focusElement` (document injectable, reports whether the focus landed) + `insertAtCursor` (cursor-aware textarea insertion, `null` when no textarea) — imported via `SigningEditorInterop` by `TmRecipientRoleEditor`, `TmConditionBuilder` and `TmFormulaBuilder`, no `<script>` tag) and `_content/Tempo.Blazor.Signing/js/signing-runner.js` (imported by `TmSigningFormRunner` and, when `EnablePinchZoom` is set, by `TmDocumentPageViewer` — no `<script>` tag; `isCoarsePointer` resolves the `DefaultSignatureMode.Auto` Draw-on-touch default, `scrollToField` keeps the active field visible above the drawer panel, and `enableViewerPinch` loads the core `pointer-gesture.js`, so **`_content/Tempo.Blazor/js/` must be served** and a CSP hash must list it; it re-exports `focusElement` from `signing-editor.js` so its own public surface stays; node lane `npm run test:signing-runner`)
- `Tempo.Blazor.EmailTemplates`: `_content/Tempo.Blazor.EmailTemplates/tm-email-save-shortcut.js` (loaded by `TmEmailTemplateEditor` as an ES module; cancels the browser's Save-page default for Ctrl/⌘+S only, one listener per editor element), `tm-email-variable-insert.js` (caret insertion for the variable picker) and `tm-email-panel-focus.js` (focus recovery onto the expanded panel's toggle after a host-owned rail button, e.g. the inspector rail, unmounts). Its `__tests__/*.test.mjs` files live inside `wwwroot` (the packages' node lanes import the modules directly) and are excluded from the published static web assets by the csproj. The same pair (`Content Remove` + `None Pack="false"`) is required of every packable RCL that keeps node tests under `wwwroot` — including Modeling, NotionEditor and Reporting — and is guarded by `PackageJsTestExclusionTests`.

## Security Considerations

1. **XSS Prevention**: Components use `@` (encoded) output by default. Use `@((MarkupString)…)` only for trusted content.
2. **Icon SVGs**: Custom icons are rendered as `MarkupString`. Ensure SVG content is trusted/sanitized.
3. **No Secrets**: Demo API uses mock data stores with generated fake data.

## CI/CD Pipeline

**GitHub Actions**: `.github/workflows/publish-nuget.yml` (GitHub Packages) and `.github/workflows/publish-nuget-org.yml` (nuget.org)

- **Two publish workflows on the same `v*` tag**: `publish-nuget.yml` publishes to GitHub Packages only (`GITHUB_TOKEN`); `.github/workflows/publish-nuget-org.yml` publishes to nuget.org (environment `nuget-org`, NuGet Trusted Publishing over OIDC with the `NUGET_USERNAME` secret, `eng/push-nuget-packages.sh`; no API key secret). Both publish jobs run in environment `nuget-org` and refuse a tag without fresh `eng/release-evidence/e2e-full-run.json` (`eng/verify-release-evidence.sh`) or a `waiver-vX.Y.Z.md` named in both workflows' `if:`.
- **Triggers**: Push to main/master, tags (v*), pull requests, manual dispatch
- **Build Matrix**: .NET 8.0, 9.0, 10.0
- **Tests**: All tests must pass before publish
- **Packages**: Published to GitHub Packages
- **Versions**:
  - Tags: `v1.2.3` → version `1.2.3`
  - Manual (no suffix): `1.0.0`
  - Manual (with suffix): `1.0.0-beta1`
  - CI builds: `1.0.0-ci-{timestamp}`

`.github/workflows/js-node-tests.yml` runs the nine Node lanes on every push/PR (overlay,
signing-runner, diagram-editor, pdf-viewer, wireframe, spreadsheet, reporting-modules, email-templates,
document-editor) plus the `check:document-editor-bundle` freshness check.

## Useful Commands Reference

```bash
# Restore packages
dotnet restore

# Watch mode for development
dotnet watch --project src/Tempo.Blazor.Demo

# Clean build artifacts
dotnet clean

# Format code
dotnet format

# List NuGet package references
dotnet list package

# Check for outdated packages
dotnet list package --outdated

# Run specific test
dotnet test --filter "FullyQualifiedName~TmButtonTests"

# Generate coverage report
dotnet test --collect:"XPlat Code Coverage"
```

## Component JSON Documentation

Machine-readable component docs ship as two layers:

- **Overlays** under `JsonDocumentation/` (`Components/*.json` and `Packages/<PackageId>/items/**/*.json`) are the editable source — human descriptions, examples, cssClasses. Parameter entries there are a curated subset; the merge fills the rest from source.
- **Bundles** at the repo root (`tempo-blazor*.json`, plus the `tempo-blazor-all.json` aggregate) are the generated output that consumers and the MCP server actually read. They are committed — regenerate them after touching `[Parameter]` surface:

```bash
dotnet run --project JsonDocumentation/JsonDocumentationGenerator/JsonDocumentationGenerator.csproj -- \
    JsonDocumentation generate
```

`ComponentDocumentationFreshnessTests` (`tests/Tempo.Blazor.Tests/Documentation/`) keeps both layers honest: every non-abstract `Tm*` component carrying `[Parameter]` must have an overlay entry (the undocumented set is frozen and may only shrink), overlays may not document parameters that no longer exist, and the committed bundles must cover the full settable parameter surface — so a parameter change without a regeneration fails the test.

Conventions the pipeline already encodes: `[Parameter(CaptureUnmatchedValues)]` splats (`AdditionalAttributes`) are never documented; parameters inherited from a documented base (`TmComponentBase.DataTestId`, `TestIdPrefix`) are attributed to the base's entry, not repeated per component.

## Language Note

- **Code, XML documentation, and comments**: English
- **Planning documents** (in `planning/`): Czech
- **Library localization**: English (`en`), Czech (`cs`), Slovak (`sk`) and French (`fr`) built-in, extensible. `TmResourceCompletenessTests` guards key parity: every English key must exist in the Czech, Slovak and French tables.

## NuGet Packages

| Package | Description |
|---------|-------------|
| `Tempo.Blazor` | Core component library, services, tokens, base CSS, and lightweight core JS |
| `Tempo.Blazor.All` | Compatibility metapackage that references core plus split feature packages, including Signing |
| `Tempo.Blazor.Abstractions` | Interfaces and models, zero UI dependencies |
| `Tempo.Blazor.PdfViewer` | PDF.js powered `TmPdfViewer` |
| `Tempo.Blazor.Codes` | QR code and barcode components |
| `Tempo.Blazor.AI` | AI conversation components: `TmMarkdownView` (safe Markdig pipeline — raw HTML off, URL allowlist, hardened links, citation chips, code-block copy), `TmAiMessage` (one turn: ordered parts, citation preview, source cards, follow-up chips, copy/regenerate with a version switcher/feedback/read aloud actions), `TmToolCallCard` + `TmToolCallGroup` (one call / a run of consecutive calls: localized status, live elapsed timer on `TimeProvider`, pretty-printed JSON behind a disclosure, redacted notice, Copy, Retry on failure), `TmThinkingIndicator` and `TmReasoningPanel` (phase pill with a check; reasoning disclosure with a live counter, steps and hardened source links), `TmAiConversation` (the transcript: a focusable `role="log"` live region, the empty state with suggestion prompts (`SuggestionsLayout` Wrap/ScrollRow/Auto, `AnnounceAsync` / `CompletionAnnouncement`), an optional render window with "Load older messages" (`ScrollToMessageAsync` / `ExpandRenderWindowToAsync` grow the window so a named turn above the tail is in the DOM), the "New messages"/"Stop generating" pills, auto-scroll that follows only while the reader is at the bottom, and the throttled `StreamAsync` delta pump over the package's ES module `js/ai-conversation.js` — [docs/ai-conversation.md](docs/ai-conversation.md)) and `TmAiComposer` (the prompt: autosizing textarea with Enter/Shift+Enter and the JS-side IME guard, send/stop slot, attachments with `MaxAttachments`/`MaxFileSize`, the `/` command and debounced `@` mention combobox, model select or template, opt-in feature-detected voice input, sticky mobile layout with the `TrackVirtualKeyboard` knob and `--tm-ai-composer-bottom-clearance`, one polite live region — `js/ai-composer.js`, [docs/ai-composer.md](docs/ai-composer.md)) `TmPermissionRequest` (the agent's ask for one concrete permission: tool, target and reason, a localized risk badge, a scope `radiogroup` fed only by `ScopeOptions` plus a duration `radiogroup` for the timed scope, Allow / Deny, and a granted row with a `TimeProvider` countdown and Revoke — [docs/permission-request.md](docs/permission-request.md)), `TmAgentPlan` (the agent's plan of steps: review-mode rename / add / remove-with-Undo / reorder over the core `TmSortableList` and the Approve / Run actions, then a read-only running surface with a live `TimeProvider` clock, the plan total, a failed step's error and "Retry from this step"; the component never mutates `Steps`, it reports every edit through `OnPlanChanged(steps, AgentPlanEdit)` — [docs/agent-plan.md](docs/agent-plan.md)), `TmAgentRunTree` (the run of an agent as a `role="treegrid"` over the columns name / status / model / time / cost / tokens: a flat `AgentRunNode` list becomes a tree from `ParentId`, an orphan hangs under the root and is marked, a parent cycle is rejected instead of hanging the grid, a parent row shows its whole subtree's totals (the public `AgentRunRollup`) marked as a summary, `@bind-SelectedNodeId` + `DetailTemplate`, the `ShowOnly` filter that keeps the ancestors of every row it keeps, and the APG tree keys with one roving tab stop and one polite live region — [docs/agent-run-tree.md](docs/agent-run-tree.md)), `TmAgentMonitor` (one run live: the current step, a `TimeProvider` clock that ticks only while the run is running, the cost in micro-units through `AiCostFormatter`, the steps' timeline with a kind glyph and a hidden kind word, the host's `PendingApproval` slot, and `@bind-Collapsed` folding the strip into a bar that keeps the essentials and a pending-approval marker — [docs/agent-monitor.md](docs/agent-monitor.md)), `TmModelPicker` (the model a conversation runs on: the trigger names the chosen model plus its state tags, and the popup is a `role="listbox"` of the host's `AiModelInfo` catalogue grouped by provider / family / nothing and searched live with the hits marked by `TmHighlightedText`; every row compares the models on speed, quality and price-per-million bars WITH the values in words, its context window and its capability chips, a model that reports nothing renders nothing, and a deprecated model keeps its word; the SELECTED model's extended-thinking switch and effort `TmSegmentedControl` sit above the list (an option is a leaf of the listbox), `EstimatedPromptTokens` prices the next prompt through the culture's currency or a host `PriceFormatter`, and `@bind-Selection` is the whole `AiModelSelection` (model id + thinking + effort) — [docs/model-picker.md](docs/model-picker.md)), `TmContextUsage` (what a context window is made of: the snapshot of sections — system prompt, tools, memory, files, chat, tool results — becomes a stacked bar, a hundred-cell budget grid or a `TmChart` treemap, every picture decorative over a legend table that carries the label, the tokens, the largest-remainder share and the localized Required / Summarized / Omitted words; one `role="meter"` carries the localized value text, `CacheHit` renders a badge, an over-budget context names the exact excess, a section expands into its entries and the removable ones raise `OnRemoveItem(ContextUsageRemoval)` (the host applies it — the component never edits the snapshot), `OnCompact` disables itself when nothing is compactable, the focus is handed back after a removal and one polite live region announces only a budget crossing — [docs/context-usage.md](docs/context-usage.md)), `TmPromptLibrary` (a library of reusable prompt templates whose body is text with `{{variable}}` placeholders: searchable list with a category filter, a detail whose form is generated from the variables — `TmTextInput` / `TmTextArea` / `TmSelect` per kind, required and default values — and a live preview of the assembled prompt where a filled variable is a `mark` and an unfilled one is marked as "Unfilled" and keeps its placeholder; `OnUse(PromptTemplateUse)` is offered only while the prompt is complete, the optional `OnCreate` / `OnEdit` / `OnDelete` render only when bound, `@bind-Values` carries the draft, and a phone gets a list → detail drill-down whose Back returns the focus to the row — [docs/prompt-library.md](docs/prompt-library.md)) plus the generic `AiMessage`/`AiStreamDelta`/`AiMessageVersion`/`AiFeedback`/`AiComposerSubmit`/`AiComposerAttachment`/`AiSlashCommand`/`AiMentionItem`/`IAiMentionProvider` contracts, the agent-run models `AgentRunNode`/`AgentRunRollup`/`AgentRunRollupResult`/`AiCostFormatter`/`AgentMonitorStep`, the model-catalogue records `AiModelInfo`/`AiModelSelection`/`AiModelEffortLevel` with the `AiModelGroupBy` enum, the context-usage records `ContextUsageSnapshot`/`ContextUsageSection`/`ContextUsageItem`/`ContextUsageRemoval` with the `ContextUsageKind`/`ContextUsageVariant` enums and the `ContextUsageMath` helper, and the `AgentRunNodeKind`/`AgentRunFilter`/`AgentStepKind` enums, `AiMessageStreamApplier` and the permission contracts `PermissionScope`/`PermissionGrant`/`PermissionDecision`/`PermissionRequestState` in Abstractions (`Tempo.Blazor.AI.Models` / `.Services`). No LLM SDK |
| `Tempo.Blazor.DiagramEditor` | Diagram editor components, services, CSS, and JS |
| `Tempo.Blazor.Wireframe` | Wireframe editor components, CSS, and JS |
| `Tempo.Blazor.Modeling` | Modeling editor + `TmModelingViewer` built on DiagramEditor; full BPMN authoring (change set v2, writer capabilities, property schema/lookups, MCP parity — [docs/modeling-hosting-guide.md](docs/modeling-hosting-guide.md)) |
| `Tempo.Blazor.Modeling.BpmnXml` | Headless BPMN 2.0 XML ⇄ `ModelingModelDto` converter (import/export with BPMNDI, loss report, tool plugins, MCP tools — [docs/modeling-bpmn-xml.md](docs/modeling-bpmn-xml.md)) |
| `Tempo.Blazor.Spreadsheet` | Spreadsheet editor components, XLSX support, CSS, and JS |
| `Tempo.Blazor.GanttXlsx` | Optional Gantt XLSX import/export helpers |
| `Tempo.Blazor.DocumentEditor` | Document editor UI and canvas runtime |
| `Tempo.Blazor.NotionEditor` | Notion-style editor and block/database UI. Shell contract, frozen test ids and JS/CSP: [docs/notion-editor.md](docs/notion-editor.md) |
| `Tempo.Blazor.Signing` | Signing workflows, document page overlays, PDF template designer, CSS, and JS |
| `Tempo.Blazor.FluentValidation` | FluentValidation integration for EditForm |
| `Tempo.Blazor.EmailTemplates` | Email template editor UI, preview, import/export dialogs, CSS and three ES modules. **No** Scriban/Mjml.Net/AngleSharp, so it runs in WebAssembly |
| `Tempo.Blazor.EmailTemplates.Abstractions` | Email model, DTOs, render/save/localization contracts, security policy. No Blazor, no engine |
| `Tempo.Blazor.EmailTemplates.Engine` | Local render engine: Scriban sandbox, Mjml.Net, AngleSharp sanitizer, local preview renderer. Reference it only in the process that renders |

---

*This file is intended for AI coding agents. For human-readable documentation, see `README.md`.*
