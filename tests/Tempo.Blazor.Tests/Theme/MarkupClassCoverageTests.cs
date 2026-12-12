using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit.Abstractions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// Replaces <c>OrphanClassCssContractTests</c>: instead of a hand-maintained list of eleven promised
/// classes, the population is DERIVED — every literal <c>tm-*</c> class token component markup emits
/// must have a <c>.class</c> rule in a library stylesheet, or be named in the frozen exception list.
/// <para>
/// Sources of the population — one SCOPE per shipped component package:
/// <list type="bullet">
/// <item><c>src/Tempo.Blazor/**/*.razor</c> — literal tokens inside <c>class="…"</c> attributes,
///   Razor and HTML comments stripped (a commented-out class is not emitted);</item>
/// <item><c>src/Tempo.Blazor/**/*.razor.cs</c> — <c>"tm-…"</c> string literals, the way
///   <c>classes.Add("…")</c> builds the same attribute in code;</item>
/// <item>the same two sources under <c>src/Tempo.Blazor.Signing</c> and
///   <c>src/Tempo.Blazor.NotionEditor</c> — sibling packages whose markup a host renders with the
///   core stylesheet loaded.</item>
/// </list>
/// A token ending in <c>-</c>, or one immediately followed by <c>@</c> or <c>{</c>, is a dynamic
/// suffix (<c>tm-form-row--cols-{n}</c>, <c>tm-notion-heading--h{level}</c>) — statically
/// unverifiable, so it is not coverage-checked, but it is not dropped either: each is an
/// <c>unmeasurable:interpolated-class</c> stem that is collected and COUNTED per scope
/// (<see cref="TheSweep_CountsEveryUnmeasurableInterpolatedStem"/>). A token preceded by
/// <c>-</c> is not a class at all:
/// <c>"var(--tm-color-primary)"</c> and <c>"--tm-gantt-task-color: {x}"</c> literals produced five
/// phantom "classes" in the first version of this sweep, which is why the check exists.
/// </para>
/// <para>
/// Coverage means a <c>.name</c> selector in the scope's <c>wwwroot/css/**/*.css</c>, in a scoped
/// <c>*.razor.css</c> (ships via <c>{assembly}.styles.css</c>), or — for the two satellite packages,
/// which project-reference the core — in the CORE <c>wwwroot/css</c> tree: a Signing markup class
/// like <c>tm-btn</c> is styled by the stylesheet Signing's package depends on. A class whose rule
/// lives in the core shared tree must additionally appear in <c>tempo-blazor.bundled.css</c>, or a
/// host reading the bundle would never see it.
/// </para>
/// <para>
/// <see cref="UnstyledMarkupClasses"/> (and its Signing/NotionEditor counterparts) is the inventory
/// of what markup emits without a rule on 2.8.26 — 148 in core, 52 in Signing, 44 in NotionEditor:
/// semantic modifiers that style nothing by design (<c>tm-modal--center</c> is the DEFAULT position
/// — there is nothing to declare), structural hooks styled through their parent
/// (a structural hook whose layout comes from its ancestor), and dead utility references
/// (<c>tm-mb-4</c>) kept on the markup for consumers. The recording also carried
/// <c>tm-button</c>/<c>tm-button--ghost</c>/<c>tm-button--sm</c>, which turned out to be not dead
/// references at all but one live defect — the TmGantt import label, the only visible upload
/// element in its dialog, emitted classes no stylesheet declares; it now emits
/// <c>tm-btn tm-btn-ghost tm-btn-sm</c> and the three entries are struck off, which is exactly the
/// shrink direction <see cref="EveryRecordedUnstyledClass_IsStillEmitted"/> exists to force. Like
/// <c>UnconstrainedClassOwnershipTests.RecordedCollisions</c>, each is an inventory, not a budget:
/// an entry whose markup is removed must be struck off, and a class markup gains without a rule
/// must be added here BEFORE it ships.
/// </para>
/// </summary>
public sealed class MarkupClassCoverageTests
{
    private readonly ITestOutputHelper _output;

    public MarkupClassCoverageTests(ITestOutputHelper output) => _output = output;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(5);

    private static readonly Regex ClassAttribute =
        new(@"class\s*=\s*[""']([^""']*)[""']", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex TmToken =
        new(@"tm-[a-zA-Z][\w-]*", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex QuotedLiteral =
        new(@"""([^""]*tm-[^""]*)""", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex CssClassSelector =
        new(@"\.(tm-[a-zA-Z][\w-]*)", RegexOptions.Compiled, RegexTimeout);

    /// <summary>
    /// The classes core markup emits with no rule anywhere in the library's stylesheets — the
    /// 2.8.26 inventory held 148 and entries have since left it as they gained real rules (e.g.
    /// <c>tm-dropdown-wrapper</c> in 18.2, when the overlay migration gave it a
    /// <c>position: relative</c> rule in _dropdown.css).
    /// Each remaining entry is named. None of these is a promise that they SHOULD stay unstyled —
    /// they are RECORDED so the guard fails on any new unstyled class.
    /// </summary>
    private static readonly string[] UnstyledMarkupClasses =
    [
        // KG-008 (plan 92e96b25, phase 11): the rule carrying only `opacity: 0.9` was the defect
        // itself — the description inherits the variant ink at full strength now, so the class is
        // a stable hook with no rule of its own (the same shape as tm-comment-internal-toggle-hint).
        "tm-alert__description",
        "tm-attach-delete-btn",
        "tm-attach-download-link",
        "tm-audit-log__count",
        "tm-audit-log__date-label",
        "tm-audit-log__detail-changes",
        "tm-audit-log__item",
        "tm-autosave",
        "tm-autosave__dot",
        "tm-autosave__text",
        "tm-avatar-overflow",
        "tm-cal-next",
        "tm-cal-prev",
        "tm-card-header-title",
        "tm-cascading-select",
        "tm-chat__avatar--incoming",
        "tm-chat__reaction-emoji",
        "tm-chat__system-text",
        "tm-chat__thread-input",
        "tm-chip__label",
        "tm-color-gradient-hue-fill",
        "tm-comment-cancel-btn",
        "tm-comment-delete-btn",
        "tm-comment-edit-btn",
        // The internal-switch hint is a visually-hidden aria-describedby target (tm-sr-only
        // carries the hiding). The class is the stable hook, so it stays rule-free.
        "tm-comment-internal-toggle-hint",
        // Gained its own rule in _activity-comments.css: the aria-disabled in-flight look
        // (.tm-comment-submit-btn[aria-disabled="true"]) means it is no longer rule-free.
        "tm-currency-input",
        "tm-currency-input__amount",
        "tm-currency-input__converted",
        "tm-currency-input__currency",
        "tm-currency-input__manual-rate",
        "tm-currency-input__row",
        "tm-currency-input__spinner",
        // Fáze 1 review: the switcher's create-new entry became a native styled button —
        // .tm-dashboard-menu-item--action gained its rule in _dashboard.css and left the
        // population.
        // Emitted by TmDataTable's live filter-summary announcer (aria-live region): the filter
        // summary's live region is visually carried by the shared .tm-sr-only (same precedent as
        // tm-dashboard-live-region), so the class exists to be a stable aria-live hook and stays
        // rule-free — recorded to keep the inventory honest. ONE entry: both branches recorded it
        // when they merged, the merge kept both.
        "tm-data-table-filter-summary-live",
        "tm-data-table__edit-action--cancel",
        "tm-data-table__edit-action--start",
        "tm-data-table__export",
        // Fáze 7 (plan 98c80bc3): the load-error box is styled as a whole (.tm-data-table-load-error
        // rule in _data-table.css); the text span and the Retry button carry classes as hooks and
        // intentionally stay rule-free.
        "tm-data-table-load-error__text",
        "tm-data-table-load-error__retry",
        // ("tm-data-table__export-scope" left the inventory: the disabled-state rules
        // (.tm-data-table__export-scope[aria-disabled=…] in _data-table.css) now style it.)
        "tm-date-today-btn",
        "tm-datetime-range-end",
        "tm-datetime-range-start",
        "tm-deadline__protocol-entry",
        "tm-decimal-input",
        // Wireframe redesign plan ce19aa8c, phase 9: the dialog's drill-down live region is visually carried by the shared .tm-sr-only.
        "tm-dod-announce",
        "tm-dod-col-author",
        "tm-dod-mode-copy",
        "tm-dod-mode-link",
        // DiagramEditor redesign phase 1 (755cd593): the disabled-dropdown rule
        // (.tm-dropdown-wrapper.tm-dropdown-disabled .tm-dropdown-trigger in _dropdown.css) now
        // covers the trigger — the entry left the unstyled population, struck off.
        // F4 dashboard reorder: the live region is visually carried by the shared .tm-sr-only,
        // and the compact move buttons reuse .tm-widget-btn (the compound compact-edit rules in
        // _dashboard.css size them); the classes themselves stay intentionally rule-free.
        "tm-dashboard-live-region",
        "tm-widget-move-btn",
        "tm-widget-move-btn--down",
        "tm-widget-move-btn--up",
        "tm-entity-picker__recent-item",
        "tm-export-options-section",
        "tm-fab__item-label",
        "tm-file-manager__upload",
        "tm-file-versions__action--compare",
        "tm-file-versions__header",
        "tm-filter-chip-label",
        "tm-filter-chip-value",
        "tm-form-group",
        "tm-gantt__notification-settings",
        "tm-gantt__sidebar-drawer-title",
        "tm-import-wizard__upload-input",
        "tm-input--readonly",
        "tm-keyboard-shortcuts-category",
        "tm-kyc__review",
        "tm-ledger__td--desc",
        "tm-ledger__td--select",
        "tm-mb-4",
        "tm-modal--center",
        "tm-mt-2",
        "tm-multiselect__group",
        "tm-mvl-card-body",
        "tm-mvl-list-avatar",
        "tm-mvl-list-content",
        "tm-mvl-list-subtitle",
        "tm-mvl-list-title",
        "tm-mvl-loading",
        // ("tm-overlay" left the markup with the overlay migration — TmModal's overlay is
        // .tm-modal-overlay, TmOverlayPanel's is .tm-overlay-panel — so its entry is struck off.)
        // F3 review round 1: the sheet content wrapper (T2) is a semantics/ARIA hook — it carries
        // role/id/aria-labelledby and the consumer's AdditionalAttributes — and needs no paint.
        "tm-overlay-panel-sheet__content",
        "tm-pagination-controls",
        "tm-query-input__overlay-text",
        "tm-rating__star--empty",
        // F10 moved the RTE dialogs onto TmModal: the footer buttons became TmButtons whose
        // Class="tm-rte-btn-cancel" / Class="tm-rte-btn-insert" (capital-C component parameters)
        // the sweep's class="…" derivation no longer collects, so the entries left the
        // population (2.9.1).
        "tm-rte-emoji-btn",
        // F10's table dialog emits this label hook with no rule (2.9.1).
        "tm-rte-table-preview-label",
        "tm-rte-token-loading",
        // TmSchedulerEventItem now styles .tm-scheduler-event (the :focus-visible ring), so the
        // entry left the unstyled population.
        "tm-scheduler-event-dot",
        "tm-scheduler-event-time",
        "tm-scheduler-event-title",
        // The resource filter's toolbar group: layout comes from TmToolbar, so the class is a hook.
        "tm-scheduler-toolbar-filter",
        "tm-screening__resolution-note",
        "tm-screening__source",
        "tm-screening__time",
        // F1 (sidebar/topbar additive phase): the nav rail and the header gained real rules, so six
        // sidebar and eight topbar classes left the inventory (see _sidebar-nav.css/_topbar.css).
        "tm-signature-capture__preview-svg",
        "tm-signature-capture__previous-preview",
        "tm-signature-capture__remember",
        "tm-spinner--sm",
        // TmGantt redesign phase 9 (126601f): the toolbar's no-wrap review gave the split button's
        // label its first rule (.tm-gantt__toolbar ::deep .tm-split-button__text in
        // TmGanttToolbar.razor.css, white-space: nowrap) — the entry left the unstyled population,
        // struck off.
        "tm-splitter__pane--collapsible",
        "tm-stock-chart__ohlc",
        "tm-text-secondary",
        "tm-time-range-from",
        "tm-time-range-to",
        "tm-time-seg--hours",
        "tm-time-seg--minutes",
        "tm-time-seg--seconds",
        "tm-toggle-section",
        "tm-toggle-section__content",
        "tm-toggle-section__header",
        "tm-toggle-section__input",
        "tm-toggle-section__label",
        "tm-toggle-section__radio",
        "tm-toggle-section__radios",
        "tm-topbar-user-menu-logout",
        "tm-tree-list-row--root",
        "tm-upload-progress__action--cancel",
        "tm-upload-progress__action--resume",
        "tm-user-picker__status",
        "tm-validated-field",
        "tm-view-error",
    ];

    /// <summary>
    /// The classes Signing markup emits with no rule in Signing's stylesheets OR the core's on
    /// 2.8.26 — Signing project-references the core package, so a core-owned class
    /// (<c>tm-btn</c>) is covered, and only what remains unstyled after BOTH trees are read lands
    /// here.
    /// </summary>
    private static readonly string[] UnstyledSigningMarkupClasses =
    [
        "tm-audit-trail-viewer__table--documents",
        "tm-audit-trail-viewer__table--events",
        "tm-audit-trail-viewer__table--signers",
        "tm-audit-trail-viewer__localization",
        "tm-comment-composer__button--secondary",
        "tm-comment-composer__mention-name",
        "tm-condition-builder__field-group--action",
        "tm-condition-builder__field-group--field",
        "tm-condition-builder--invalid",
        "tm-document-comments-panel__close",
        "tm-document-comments-panel__new",
        "tm-document-comments-panel__thread-mention",
        "tm-document-page-viewer--with-toolbar",
        "tm-document-page-viewer__comment-toggle",
        "tm-document-page-viewer__next-page",
        "tm-document-page-viewer__previous-page",
        "tm-document-page-viewer__zoom-in",
        "tm-document-page-viewer__zoom-out",
        "tm-formula-builder__group--functions",
        "tm-formula-builder__group--operators",
        "tm-formula-builder__group--tokens",
        "tm-formula-builder--invalid",
        "tm-formula-builder__save",
        "tm-pdf-signature-verification__signature--card",
        "tm-pdf-template-designer__status-zoom",
        "tm-pdf-template-designer__zoom-in",
        "tm-pdf-template-designer__zoom-out",
        "tm-pdf-template-designer--mobile",
        "tm-pdf-template-designer__palette-help",
        "tm-pdf-template-designer__palette-title",
        "tm-recipient-role-editor--submission",
        "tm-recipient-role-editor--template",
        "tm-recipient-role-editor__field--color",
        "tm-recipient-role-editor__field--email",
        "tm-recipient-role-editor__field--full-name",
        "tm-recipient-role-editor__field--invite-by-role",
        "tm-recipient-role-editor__field--invite-via-field",
        "tm-recipient-role-editor__field--name",
        "tm-recipient-role-editor__field--optional-invite-by-role",
        "tm-recipient-role-editor__field--phone",
        "tm-recipient-role-editor--invalid",
        "tm-signing-attachment-step",
        // Signing redesign phase 4 (SI1): "tm-signing-choice-step" and "tm-signing-signature-step"
        // left this inventory because _signing-steps.css now styles through them (the strictly
        // narrower ancestor chains on the radio-checked row and the capture's mode tabs) — the
        // sweep reads an ancestor compound as coverage. The raw choice inputs became core Tm
        // components, so "tm-signing-choice-step__checkbox" and "tm-signing-choice-step__radio"
        // left the markup AND this inventory; "tm-signing-choice-step__option--single" gained its
        // own rule in the same sheet and left the same way.
        "tm-signing-date-step",
        // Signing redesign phase 4 review: "tm-signing-external-step" left this inventory the same
        // way "tm-signing-choice-step" above did — the wide-container hero rule styles through the
        // ancestor compound ".tm-signing-external-step .tm-signing-step-shell__header", and the
        // sweep reads an ancestor compound as coverage.
        "tm-signing-field-editor-panel--empty",
        "tm-signing-field-editor-panel__font-size",
        "tm-signing-field-editor-panel__geometry",
        "tm-signing-field-editor-panel__geometry-height",
        "tm-signing-field-editor-panel__geometry-width",
        "tm-signing-field-editor-panel__geometry-x",
        "tm-signing-field-editor-panel__geometry-y",
        "tm-signing-field-editor-panel__localization",
        "tm-signing-field-editor-panel__options",
        "tm-signing-field-editor-panel__prefillable",
        "tm-signing-field-editor-panel__readonly",
        "tm-signing-field-editor-panel__required",
        "tm-signing-field-editor-panel__role",
        "tm-signing-field-editor-panel__role-dot",
        "tm-signing-field-editor-panel__rule-actions",
        "tm-signing-field-editor-panel__section-toggle",
        "tm-signing-field-editor-panel__selection",
        "tm-signing-field-editor-panel__signature-id",
        "tm-signing-field-editor-panel__stamp-logo",
        // Signing redesign phase 3: the "Accessibility mode" toggle is gone, so
        // "tm-signing-form-runner--accessibility" left the markup AND this inventory. The new
        // rule-free hooks are the list item wrapper (styled through the .tm-signing-form-runner__field-items
        // grid) and the progress count span (visually carried by .tm-signing-form-runner__progress).
        "tm-signing-form-runner__progress-text",
        "tm-signing-form-runner__field-item",
        // Signing redesign phase 5: the resolved-layout hooks (the F1 observer's classification,
        // C#-computed on the root). The sheet presentation stays container-query driven — these
        // modifiers deliberately carry no rule of their own.
        "tm-signing-form-runner--mobile",
        "tm-signing-form-runner--tablet",
        "tm-signing-number-step",
        "tm-signing-phone-step",
        "tm-signing-step-shell--invalid",
        "tm-signing-step-shell--required",
        "tm-signing-text-step",
    ];

    /// <summary>
    /// The 44 classes NotionEditor markup emits with no rule in NotionEditor's stylesheets (shared
    /// or scoped) OR the core's on 2.8.26. The <c>tm-dbc*</c> database-cell family and
    /// <c>tm-notification-bell*</c> are deliberately absent — they are core-owned and core-styled.
    /// </summary>
    private static readonly string[] UnstyledNotionMarkupClasses =
    [
        "tm-cbl__field--compact",
        "tm-cbl__state--prompt",
        "tm-child-page__icon",
        "tm-db__panel--fields",
        "tm-db__mobile-more-list",
        // Phase 4 review batch A: the comment popover anchors are zero-size inline-styled spans
        // (position/size ride the style attribute; the TmOverlayPanel positions against them) —
        // they carry a class only as a stable selector hook.
        "tm-nbcp-anchor",
        "tm-ntcp-anchor",
        "tm-ndv__block--after",
        "tm-ndv__empty",
        "tm-ndv__pane--after",
        "tm-notion-analytics-panel",
        // Phase 5: the chart's hidden value table and the audit row hooks are selector/a11y
        // surfaces (visually-hidden table, data-testid row). They carry no own paint.
        "tm-notion-analytics__data",
        "tm-notion-audit__row",
        "tm-notion-audit__row-details-row",
        // Phase 5: the tasks filter sheet body and the tasks shell-panel body are selector hooks
        // (the sheet and the body paint through their base classes).
        "tm-my-tasks__filters--sheet",
        "tm-notion-blog-panel",
        "tm-notion-editable--readonly",
        "tm-notion-editor--single-page",
        "tm-notion-floating-menu",
        "tm-notion-floating-menu__footer",
        "tm-notion-inline-toolbar__btn--color",
        "tm-notion-inspector",
        "tm-notion-inline-toolbar__turn-icon",
        // Plan 48c82ec9 Fáze 7: the remaining narrow-page grip. Paint lives on the shared
        // .tm-notion-handle__btn rule; this class is a selector / layout hook.
        "tm-notion-handle__menu",
        "tm-notion-media-upload-zone--audio",
        "tm-notion-media-upload-zone--diagram",
        "tm-notion-media-upload-zone--file",
        "tm-notion-media-upload-zone--image",
        "tm-notion-media-upload-zone--pdf",
        "tm-notion-media-upload-zone--spreadsheet",
        "tm-notion-media-upload-zone--video",
        "tm-notion-media-upload-zone--wireframe",
        "tm-notion-notifications",
        "tm-notion-panel-header__actions",
        "tm-notion-shell-panel--main",
        // Notion redesign phase 1: the shell's duplicate audit-panel close button is gone (its
        // class was the shell-panel close modifier), so the entry was struck off. The panel
        // closes through its own button.
        "tm-notion-shell-panel__body--tasks",
        "tm-notion-skeleton--rect",
        // Phase 3 re-review (N5): the consumer card surface moved from the orphaned
        // ::deep overlay-root rules onto the component's own __body divs (reachable in both
        // the popover and the sheet), so those entries were struck off.
        "tm-notion-spreadsheet-block__missing",
        // Pre-existing selector hooks with no paint rule. Recorded so the inventory matches the tree.
        "tm-nmm__body",
        "tm-notion-emoji-picker__category",
        "tm-notion-emoji-picker__category--recent",
        "tm-notion-emoji-picker__panel",
        "tm-notion-status-picker__label",
        "tm-nps__footer-count",
        // F-09: tm-nps__item-meta / tm-nps__item-path gained rules (the search result hierarchy).
        // F-23: tm-ntg__footer-close gained the footer padding rule.
        "tm-nsf",
        "tm-nsr",
        "tm-page-info__created",
        "tm-page-info__last-edited",
        "tm-page-info__reading-time",
        "tm-page-info__views",
        "tm-page-info__words",
        "tm-page-reactions__pill-count",
        "tm-work-item-picker__label",
        "tm-work-item__meta-item",
    ];

    /// <summary>
    /// One shipped component package as the sweep sees it: where its markup lives, which frozen
    /// inventory records its unstyled classes, and the population counts that prove the sweep read
    /// the whole tree. <paramref name="InheritsCoreCss"/> marks packages that project-reference
    /// <c>Tempo.Blazor</c>: their markup is rendered by a host that has the core stylesheet loaded,
    /// so a core-owned class is coverage, not a gap. <paramref name="ExpectedUnmeasurableStems"/>
    /// is the fail-closed count of dynamic-suffix stems the scan must find — the
    /// <c>unmeasurable:interpolated-class</c> population is checked by exact cardinality.
    /// </summary>
    private sealed record Scope(
        string Name,
        string ProjectDirectory,
        string[] UnstyledClasses,
        int MinRazorFiles,
        int MinMarkupClasses,
        bool InheritsCoreCss,
        int ExpectedUnmeasurableStems);

    private static readonly Scope[] Scopes =
    [
        new Scope("Tempo.Blazor", "Tempo.Blazor", UnstyledMarkupClasses,
            MinRazorFiles: 190, MinMarkupClasses: 2000, InheritsCoreCss: false,
            // F11 (2.9.1): TmRichEditorFull's @code moved to a .razor.cs, so its quoted
            // id-prefix literal ("tm-rte-editor-{Guid…}") joined the scanned population
            // (the same literal in TmRichEditorSimple stays inside the .razor @code, which
            // the sweep does not read) — 38 → 39.
            // F2 dashboard redesign: TmDashboard's @code moved to a .razor.cs for the 1200-line
            // ceiling, so its id-prefix literals joined the scanned population — the three
            // pre-existing ids ("tm-dashboard-views-", "tm-dashboard-name-", "tm-widget-content-")
            // and the three new chrome ids ("tm-dashboard-title-", "tm-widget-title-",
            // "tm-widget-desc-") — 39 → 45.
            // F4 dashboard reorder: the drag-handle keyboard instructions id
            // ("tm-dashboard-drag-instructions-{Guid…}") joined the scanned population — 45 → 46.
            // DiagramEditor redesign phase 6 (X2): TmEditorShell's extra sheet tabpanel id prefix
            // ("tm-editor-shell-extra-panel-{Guid…}") lives in the new TmEditorShell.Extra.razor.cs
            // partial — 47 → 48.
            // AllowExportSelected: the empty-selection explanation id is per table
            // ("tm-data-table-export-scope-empty-" + Guid), so two tables on one page do not share
            // an id. The sweep counts the prefix — 48 → 49. (The 50th stem,
            // "tm-dashboard-mobile-rename-", comes from the dashboard work, not this phase.)
            // TmGantt redesign phase 4: the sidebar tab/panel DOM ids ($"tm-gantt-{InstanceId}-tab-…") in
            // the toolbar/sidebar parts add the "tm-gantt-" stem — 50 → 51.
            // TmGantt redesign phase 6: the import dialog became a TmModal, which owns its title id, so its
            // "tm-gantt-import-title-{Guid…}" stem is gone — 51 → 50.
            // TmGantt redesign phase 8: the mobile task sheet's field ids ($"tm-gantt-task-status-{Guid…}",
            // $"tm-gantt-task-percent-{Guid…}") add their two stems — 50 → 52.
            // TmGantt redesign phase 11: the portfolio's shared-axis scroll group id
            // ($"tm-gantt-portfolio-{Guid…}") adds its stem — 52 → 53.
            // FZE-2 (TmChat slots): the composer textarea id is per component instance
            // ("tm-chat-composer-{counter}" in TmChat.razor.cs), so its prefix joined the scanned
            // population — 53 → 54.
            // FZE-5 (composer review): the thread panel's reply input gained its own per-instance
            // id ("tm-chat-thread-{counter}" in TmChat.razor.cs) — 54 → 55.
            // FZE-7 (a11y review): the thread panel's aria-labelledby target (the title span) is
            // a third per-instance id ("tm-chat-thread-title-{counter}" in TmChat.razor.cs) — 55 → 56.
            // Plan 10b3966f phase 2 (TmApprovalCard): the per-instance id prefix
            // ("tm-approval-card-{Guid…}" in TmApprovalCard.razor.cs) plus the interpolated risk and
            // state modifiers ($"tm-approval-card--risk-{…}", $"tm-approval-card--{…}") — 56 → 59.
            // Plan 5d396592 phase 3 (TmAppShell): the variant modifier ($"tm-app-shell--{Variant}") and
            // the ONE per-instance id prefix every id of the shell shares
            // ("tm-app-shell-{instanceId}-main|-work-area|…") add their two stems — 62 → 64.
            // Plan 5d396592 phase 5 (TmOnboardingChecklist): the ONE per-instance id prefix every id
            // of the checklist shares ("tm-onboarding-checklist-{instanceId}-title|-check-…|
            // -desc-…|-group-…") adds its single stem — 64 → 65.
            // Comment surface 2.10.0 (merged from main): the internal modifiers are interpolated
            // ($"tm-comment-item{...}", $"tm-comment-editor{...}"), so the sweep counts the two
            // stems and cannot see the --internal suffix — 65 → 67.
            // Data-display phase 1 (plan ff043b2e): TmStatCard's trend tone is interpolated
            // ("tm-stat-card__trend--@trend.OutcomeClass"), so the sweep counts one more stem —
            // 67 → 68.
            // Charts phase 3 (plan ff043b2e): TmSparkline's keyboard-hint id is per instance
            // ("tm-sparkline-hint-{counter}" in TmSparkline.razor.cs), so its prefix joined the
            // scanned population — 68 → 69.
            // Facet filter phase 4 (plan ff043b2e): TmFacetFilter's whole DOM id prefix is one
            // per-instance literal ("tm-facet-filter-{Guid…}" in TmFacetFilter.razor.cs); every
            // group/body/option id is built from it by position — 69 → 70.
            // Segmented control phase 8 (plan ff043b2e): TmSegmentedControl's per-instance id prefix is
            // one literal ("tm-segmented-{Guid…}" in TmSegmentedControl.razor.cs) that every option id is
            // built from by position — 70 → 71.
            // Kanban collapse phase 3 (plan a98e4a71): the board root stopped interpolating its class
            // in markup ("tm-kanban@(SwimlanesEnabled ? …)") and composes a precomputed `rootCss`
            // instead, so the bare `tm-kanban` stem left the population — 71 → 70. The class is still
            // a literal token in the same file ("tm-kanban" + …, and the root's @Class splat), so this
            // is a LOST INTERPOLATION, not a lost class.
            // Plan 4ebadc60 phase 1 (TmOtpInput): the root class is interpolated
            // ($"tm-otp-input{...}"), so the sweep counts the stem and cannot see the --disabled
            // suffix — 70 → 71.
            // Plan 4ebadc60 phase 2 (TmOtpInput): RootCssClass builds its modifiers by StringBuilder
            // concatenation instead of one interpolated string, so the bare "tm-otp-input" stem
            // left the scanned population (the modifiers are literal) — 71 → 70.
            // Plan 92e96b25 phase 12 (TmCommandPalette): its @code moved to a .razor.cs, so the two
            // per-instance id prefixes ("tm-palette-group-{Guid…}", "tm-palette-list-{Guid…}") joined
            // the scanned population (already emitted, only invisible in the .razor) — 70 → 72.
            // Plan 1c95309c (time-of-day overlay + range captions): TmTimePicker's per-instance
            // overlay ids ("tm-time-picker-input|overlay|trigger|value-{Guid…}") and
            // TmTimeRangePicker's from/to caption ids ("tm-time-range-from-label-{…}",
            // "tm-time-range-to-label-{…}") joined the scanned population — 72 → 78.
            // Plan bcf58df8 phase 11 (OVERLAY-INPUTS-ARIA-NAMING): TmMultiColumnComboBox's dropdown
            // class stems ("tm-mccb-dropdown-{…}") joined the scanned population — 78 → 79.
            // Plan 48c82ec9: TmSuggestionCard's per-instance id / interpolated confidence
            // ("tm-suggestion-card-", "tm-suggestion-card--confidence-") and TmTimeSelector's
            // generated id ("tm-time-sel-") — two of those three were already in the 79; the
            // remaining two join here — 79 → 81.
            ExpectedUnmeasurableStems: 81),
        new Scope("Signing", "Tempo.Blazor.Signing", UnstyledSigningMarkupClasses,
            MinRazorFiles: 28, MinMarkupClasses: 400, InheritsCoreCss: true,
            // Signing redesign phase 2 (B25): the runner's single step panel id
            // ("tm-signing-runner-panel-{Guid…}"), the choice step's per-instance radio name
            // ("tm-signing-choice-{Guid…}") and hint id ("tm-signing-choice-hint-{Guid…}") and the
            // per-instance accessible ids the step components own ("tm-signing-step-title-{Guid…}",
            // "tm-signing-step-description-{…}", "tm-signing-step-validation-{Guid…}") joined the
            // scanned population; the text step's old "tm-signing-text-validation-{Guid…}" stem
            // merged into the shared step-validation stem — 6 → 11. Phase 6 review: the external
            // step's per-instance redirect-note id ("tm-signing-external-redirect-{Guid…}",
            // the aria-describedby target of the outbound provider link) — 11 → 12.
            // Signing redesign phase 7: the formula builder's labelled groups add the three
            // per-instance heading ids (tm-formula-operators-/…-functions-/…-tokens-{Guid}) —
            // 12 → 15 — and the remove-action focus scope adds the condition builder's per-instance
            // data attribute (data-condition-builder-{Guid}) — 15 → 16. Phase 7 review: the count
            // also carries the formula textarea's own per-instance id ("tm-formula-{Guid…}", the
            // label's `for` target the first phase-7 pass missed) — 16 → 17.
            ExpectedUnmeasurableStems: 17),
        new Scope("NotionEditor", "Tempo.Blazor.NotionEditor", UnstyledNotionMarkupClasses,
            // Phase 4 (dialog unification) net-removed literal classes — the cover dialog, the
            // page-info panel, the three DB overlays and both comment-panel backdrops shed their
            // inline card chrome in favour of the core TmModal/TmOverlayPanel surfaces
            // (~1 995 → ~1 866).
            MinRazorFiles: 125, MinMarkupClasses: 1800, InheritsCoreCss: true,
            // Notion redesign phase 1: the field editor and the import/export dialog suffix their
            // ids so two instances on one page no longer collide ("tm-dbfe-{name}-{guid}",
            // "tm-dbie-file-{guid}", "tm-dbie-view-{guid}"). The sweep sees the three stems and
            // cannot see the suffix — 17 → 20. The shared comment list adds one more interpolated
            // status class — 17 → 18.
            // The scan already contained these stems; the declared count now matches it.
            // Plan b75365fb fáze 4k review (APG tab wiring): the import/export dialog's tab and
            // tabpanel ids ("tm-dbie-tab-import-{guid}", "tm-dbie-tab-export-{guid}",
            // "tm-dbie-panel-{guid}") and the database block's per-instance view-tab id prefix
            // ("tm-db-viewtab-{guid}") joined the scanned population — 34 → 38.
            // Plan b75365fb fáze 4k re-review (the database view tabs were not actually wired):
            // the view tabpanel's own per-instance id ("tm-db-viewpanel-{guid}") joined the
            // scanned population — 38 → 39.
            // Plan 146c7e1b phase 37: per-instance ids that name an option / tab target joined the scanned
            // population — the block type switcher's group label ("tm-type-switcher-{guid}"), the token
            // dropdown's listbox ("tm-token-dropdown-list-{guid}") and the mention menu's tabpanel
            // ("tm-mention-panel-{guid}") — 39 → 42 (the comment mention input's listbox id lives in its
            // .razor @code, which the sweep does not read). The inline emoji picker modifier gained its
            // rule and left the unstyled inventory.
            ExpectedUnmeasurableStems: 42),
    ];

    [Fact]
    public void EveryCoreMarkupClass_HasARule_OrIsRecordedUnstyled() =>
        AssertScopeCovered(Scopes[0]);

    [Fact]
    public void EverySigningMarkupClass_HasARule_OrIsRecordedUnstyled() =>
        AssertScopeCovered(Scopes[1]);

    [Fact]
    public void EveryNotionEditorMarkupClass_HasARule_OrIsRecordedUnstyled() =>
        AssertScopeCovered(Scopes[2]);

    private static void AssertScopeCovered(Scope scope)
    {
        var selectors = AllSourceSelectors(scope);
        var uncovered = MarkupClasses(scope)
            .Where(c => !selectors.Contains(c))
            .Order(StringComparer.Ordinal)
            .ToList();

        uncovered.Should().BeEquivalentTo(
            scope.UnstyledClasses,
            "každá třída, kterou markup balíčku {0} emituje, má pravidlo ve stylesheetu, nebo je " +
            "jmenovitě zapsaná v jeho inventáři — nová třída bez pravidla tam patří dřív, než se " +
            "dostane ke konzumentovi. Změna oproti záznamu: {1}",
            scope.Name,
            string.Join(" | ", uncovered.Except(scope.UnstyledClasses, StringComparer.Ordinal)));
    }

    /// <summary>
    /// The reverse direction, per scope: a recorded exception whose class is no longer emitted must
    /// be struck off — a list that only ever grows stops describing the code.
    /// </summary>
    [Fact]
    public void EveryRecordedUnstyledClass_IsStillEmitted()
    {
        foreach (var scope in Scopes)
        {
            var emitted = MarkupClasses(scope);

            scope.UnstyledClasses
                .Where(recorded => !emitted.Contains(recorded))
                .Should().BeEmpty(
                    "třídu, kterou markup balíčku {0} přestal emitovat, ze seznamu škrtni — jinak " +
                    "seznam přestane popisovat kód a začne popisovat historii",
                    scope.Name);
        }
    }

    /// <summary>
    /// A class styled by the shared tree must be styled for a bundle host too: the bundle is a
    /// build artifact of the same sources, and a class missing from it is missing from the page.
    /// Scoped razor.css classes are exempt by design — they ship via {assembly}.styles.css.
    /// Only the CORE package ships a committed bundle; the satellites load their manifests.
    /// </summary>
    [Fact]
    public void SharedCssClasses_AreInTheShippedBundle()
    {
        var bundleSelectors = SelectorsIn(File.ReadAllText(Path.Combine(CssRoot(), "tempo-blazor.bundled.css")));
        var sharedSelectors = SharedSourceSelectors();

        var markup = MarkupClasses(Scopes[0]);
        var missing = markup
            .Where(c => sharedSelectors.Contains(c) && !bundleSelectors.Contains(c))
            .Order(StringComparer.Ordinal)
            .ToList();

        missing.Should().BeEmpty(
            "třída má pravidlo ve zdrojovém CSS, ale bundl ho nenese — host, který čte bundled.css, " +
            "ji nikdy nevidí: {0}",
            string.Join(" | ", missing));
    }

    /// <summary>
    /// The population denominators, asserted per scope: 195 razor + 51 razor.cs files yielding
    /// ~2 134 literal classes in core, 30 razor files / ~430 classes in Signing, 130 razor /
    /// ~1 995 classes in NotionEditor on 2.8.26. A sweep that silently reads half a tree reports
    /// "nothing missing" with perfect confidence — the count is how you know it looked.
    /// </summary>
    [Fact]
    public void TheSweepReadsTheWholeMarkupPopulation()
    {
        foreach (var scope in Scopes)
        {
            RazorFiles(scope).Should().HaveCountGreaterThanOrEqualTo(
                scope.MinRazorFiles,
                "{0} má ~{1} .razor souborů; menší číslo znamená, že sonda čte jinou složku",
                scope.Name, scope.MinRazorFiles);
            MarkupClasses(scope).Should().HaveCountGreaterThanOrEqualTo(
                scope.MinMarkupClasses,
                "markup balíčku {0} emituje ~{1} literálových tm-* tříd; desetina toho znamená, " +
                "že se extraktor rozbil",
                scope.Name, scope.MinMarkupClasses);
        }
    }

    /// <summary>
    /// What the sweep cannot measure it still COUNTS. A stem an expression extends
    /// (<c>tm-form-row--cols-{n}</c>, <c>tm-toc__item--level{…}</c>, <c>tm-notion-heading--h@(…)</c>)
    /// is an <c>unmeasurable:interpolated-class</c>: its emitted name is not statically known, so it
    /// is exempt from the coverage assertion — but per spec the stems are collected into their own
    /// set and counted, not dropped silently. The declared per-scope count must equal the scanned
    /// one exactly (fail-closed in BOTH directions): a markup change that adds or loses a stem
    /// shifts the denominator the coverage tests reason about, and a count that can only be
    /// "at least" would let a real addition pass unremarked.
    /// </summary>
    [Fact]
    public void TheSweep_CountsEveryUnmeasurableInterpolatedStem()
    {
        foreach (var scope in Scopes)
        {
            var stems = UnmeasurableStems(scope);

            _output.WriteLine(
                $"[markup-sweep] {scope.Name}: {stems.Count} unmeasurable:interpolated-class "
                + $"stem(s) — {string.Join(", ", stems.Order(StringComparer.Ordinal))}");

            stems.Should().HaveCount(
                scope.ExpectedUnmeasurableStems,
                "každý interpolovaný stem se počítá — deklarovaný počet pro {0} musí odpovídat "
                + "naskenovanému přesně, jinak se populace, nad kterou coverage testy usuzují, "
                + "změnila bez povšimnutí. Naskenované stemmy: {1}",
                scope.Name,
                string.Join(" | ", stems.Order(StringComparer.Ordinal)));
        }
    }

    /// <summary>
    /// Mutation, both directions: an invented class in markup must be reported uncovered, and a
    /// covered class must not be.
    /// </summary>
    [Fact]
    public void TheExtractor_ReportsAnInventedClassAndNotACoveredOne()
    {
        var emitted = ExtractMarkupClasses(
            ["<div class=\"tm-pagination-size tm-invented-never-styled\"></div>"],
            Enumerable.Empty<string>()).Classes;

        emitted.Should().Contain("tm-pagination-size").And.Contain("tm-invented-never-styled");
        AllSourceSelectors(Scopes[0]).Contains("tm-pagination-size").Should().BeTrue();
        AllSourceSelectors(Scopes[0]).Contains("tm-invented-never-styled").Should().BeFalse();
    }

    /// <summary>
    /// Comments are not markup and a dynamic suffix is not a class: a token inside a Razor or HTML
    /// comment must not be extracted, and <c>tm-form-row--cols-</c> + expression must not become a
    /// phantom class named <c>tm-form-row--cols</c>. The same for the other two dynamic shapes:
    /// <c>tm-notion-heading--h@(Level)</c> ends in a letter, and <c>tm-toc__item--level{n}</c> in
    /// interpolated code sits directly before a <c>{</c>. All three stems are nonetheless COUNTED —
    /// they land in <see cref="Extraction.UnmeasurableStems"/>, not nowhere.
    /// </summary>
    [Fact]
    public void TheExtractor_IgnoresCommentsAndDynamicSuffixes()
    {
        var extraction = ExtractMarkupClasses(
            [
                """
                @* class="tm-commented-out-razor" *@
                <!-- class="tm-commented-out-html" -->
                <div class="tm-form-row tm-form-row--cols-@Cols"></div>
                <h2 class="tm-notion-heading tm-notion-heading--h@(Level)"></h2>
                """
            ],
            ["return $\"tm-toc__item tm-toc__item--level{entry.Level}\";"]);

        var emitted = extraction.Classes;
        emitted.Should().NotContain("tm-commented-out-razor").And.NotContain("tm-commented-out-html");
        emitted.Should().NotContain("tm-form-row--cols",
            "dynamická přípona není třída — tm-form-row--cols-{n} nelze staticky ověřit");
        emitted.Should().NotContain("tm-notion-heading--h",
            "tm-notion-heading--h@(Level) emituje h1..h6 — stem bez čísla není třída");
        emitted.Should().NotContain("tm-toc__item--level");
        emitted.Should().Contain("tm-form-row").And.Contain("tm-notion-heading").And.Contain("tm-toc__item");

        extraction.UnmeasurableStems.Should().BeEquivalentTo(
            ["tm-form-row--cols-", "tm-notion-heading--h", "tm-toc__item--level"],
            "interpolované stemmy nejsou třídy, ale počítají se — nesmí zmizet z evidence");
    }

    /// <summary>
    /// A CSS variable reference is not a class: <c>"var(--tm-color-primary)"</c> and
    /// <c>"--tm-gantt-task-color: {x}"</c> in code-behind produced five phantom "classes" in the
    /// first version of this sweep — tokens whose name starts after a <c>-</c> are variables, not
    /// markup output.
    /// </summary>
    [Fact]
    public void TheExtractor_IgnoresVariableReferences()
    {
        var extraction = ExtractMarkupClasses(
            Enumerable.Empty<string>(),
            [
                """
                list.Add(new LegendItem(label, "var(--tm-color-primary)"));
                return $"--tm-gantt-task-color: {color};";
                classes.Add("tm-real-class");
                """
            ]);

        extraction.Classes.Should().NotContain("tm-color-primary").And.NotContain("tm-gantt-task-color");
        extraction.Classes.Should().Contain("tm-real-class");
        extraction.UnmeasurableStems.Should().BeEmpty(
            "reference na proměnnou není ani stem — '--tm-…' se nepočítá vůbec");
    }

    // ── Detail guards carried over from OrphanClassCssContractTests ──
    // The sweep proves a rule EXISTS; these prove what the 2.8.17 orphan fixes put INSIDE it.

    [Fact]
    public void PaginationSize_LaysOutTheLabelAndTheSelect()
    {
        SelectorBlock(SourceFile("components/_data-table.css"), ".tm-pagination-size")
            .Should().Contain("display: flex")
            .And.Contain("align-items:")
            .And.Contain("gap:");
    }

    [Fact]
    public void PaginationDisabled_PaintsAndBlocksThePager()
    {
        var block = SelectorBlock(SourceFile("components/_data-table.css"), ".tm-pagination-disabled");

        block.Should().Contain("opacity:");
        block.Should().Contain("pointer-events: none");
    }

    [Fact]
    public void AvatarFallback_FillsTheAvatar()
    {
        var block = SelectorBlock(SourceFile("components/_avatar.css"), ".tm-avatar-fallback");

        block.Should().Contain("width:");
        block.Should().Contain("height:");
        block.Should().Contain("display:");
    }

    [Fact]
    public void AvatarColorModifiers_SetBackgroundAndInkThroughTokens()
    {
        var css = SourceFile("components/_avatar.css");

        foreach (var color in new[] { "gray", "red", "orange", "green", "blue", "purple", "pink" })
        {
            var block = SelectorBlock(css, $".tm-avatar-{color}");
            block.Should().Contain("background-color:");
            block.Should().Contain("color:");
            block.Should().Contain("var(--tm-", "barva avatara musí jít z tokenu, ne z literálu, který se s motivem nepřeklopí");
        }
    }

    [Fact]
    public void Avatar2xl_MatchesTheXxlBoxTheStylesheetAlreadyHad()
    {
        var css = SourceFile("components/_avatar.css");
        var xxl = SelectorBlock(css, ".tm-avatar-xxl");
        var twoXl = SelectorBlock(css, ".tm-avatar-2xl");

        WidthHeight(twoXl).Should().Be(
            WidthHeight(xxl),
            "komponenta emituje tm-avatar-2xl; xxl už rozměr má — alias, ne druhé číslo");
    }

    [Fact]
    public void InputSearch_OwnsItsChrome()
    {
        var block = SelectorBlock(SourceFile("components/_input.css"), ".tm-input-search");

        block.Should().MatchRegex(@"appearance:\s*none");
    }

    [Fact]
    public void OutlineSecondary_UsesTheControlBorderToken()
    {
        var block = SelectorBlock(SourceFile("components/_button.css"), ".tm-btn-outline-secondary");

        block.Should().Contain("border-color: var(--tm-border-color-control");
        block.Should().NotContain("border-color: var(--tm-border-color);");
    }

    // ── Extraction ────────────────────────────────────────────────

    /// <summary>
    /// What one extraction pass yields: <paramref name="Classes"/> are the literal
    /// <c>tm-*</c> tokens markup provably emits (the coverage population), and
    /// <paramref name="UnmeasurableStems"/> are the dynamic-suffix stems an expression extends —
    /// <c>unmeasurable:interpolated-class</c>, counted but not coverage-checked.
    /// </summary>
    private sealed record Extraction(HashSet<string> Classes, HashSet<string> UnmeasurableStems);

    private static HashSet<string> MarkupClasses(Scope scope) =>
        ExtractMarkupClasses(RazorMarkup(scope), CodeBehindFiles(scope)).Classes;

    private static HashSet<string> UnmeasurableStems(Scope scope) =>
        ExtractMarkupClasses(RazorMarkup(scope), CodeBehindFiles(scope)).UnmeasurableStems;

    private static IEnumerable<string> RazorMarkup(Scope scope) =>
        RazorFiles(scope).Select(File.ReadAllText);

    private static IEnumerable<string> CodeBehindFiles(Scope scope) =>
        Directory.EnumerateFiles(ProjectRoot(scope), "*.razor.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText);

    private static List<string> RazorFiles(Scope scope) =>
        Directory.EnumerateFiles(ProjectRoot(scope), "*.razor", SearchOption.AllDirectories).ToList();

    private static Extraction ExtractMarkupClasses(
        IEnumerable<string> razorDocuments,
        IEnumerable<string> codeBehindDocuments)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var unmeasurableStems = new HashSet<string>(StringComparer.Ordinal);

        foreach (var document in razorDocuments)
        {
            var cleaned = StripComments(document);
            foreach (Match attribute in ClassAttribute.Matches(cleaned))
            {
                AddTokens(attribute.Groups[1].Value, names, unmeasurableStems);
            }
        }

        foreach (var document in codeBehindDocuments)
        {
            foreach (Match literal in QuotedLiteral.Matches(document))
            {
                AddTokens(literal.Groups[1].Value, names, unmeasurableStems);
            }
        }

        return new Extraction(names, unmeasurableStems);
    }

    /// <summary>
    /// Records complete tm-* tokens into <paramref name="names"/>, and dynamic-suffix stems into
    /// <paramref name="unmeasurableStems"/>. Three shapes are NOT classes: a token ending in
    /// <c>-</c> or immediately followed by <c>@</c>/<c>{</c> is a dynamic-suffix stem
    /// (<c>tm-form-row--cols-</c>, <c>tm-notion-heading--h@(Level)</c>,
    /// <c>tm-toc__item--level{n}</c>) — unmeasurable as a class but still COUNTED; a token preceded
    /// by <c>-</c> is a CSS variable name inside a literal (<c>"var(--tm-color-primary)"</c>),
    /// never a class attribute, and lands in neither set.
    /// </summary>
    private static void AddTokens(string text, HashSet<string> names, HashSet<string> unmeasurableStems)
    {
        foreach (Match token in TmToken.Matches(text))
        {
            var value = token.Value;
            if (token.Index > 0 && text[token.Index - 1] == '-')
            {
                continue; // "--tm-…" is a custom property, not a class
            }

            var after = token.Index + value.Length;
            if (value.EndsWith('-')
                || (after < text.Length && (text[after] == '@' || text[after] == '{')))
            {
                // an expression extends the stem — the emitted name is not statically known,
                // so the stem is counted as unmeasurable:interpolated-class instead of dropped
                unmeasurableStems.Add(value);
                continue;
            }

            names.Add(value);
        }
    }

    private static string StripComments(string markup) =>
        Regex.Replace(
            Regex.Replace(markup, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline, RegexTimeout),
            @"<!--.*?-->",
            string.Empty,
            RegexOptions.Singleline,
            RegexTimeout);

    // ── CSS selector inventories ──────────────────────────────────

    /// <summary>
    /// Selectors that can reach the scope's markup: its shared tree + its scoped razor.css — and,
    /// for the satellite packages that project-reference the core, the CORE tree and core scoped
    /// styles too (a Signing host loads Tempo.Blazor.styles.css through the app's scoped bundle).
    /// </summary>
    private static HashSet<string> AllSourceSelectors(Scope scope)
    {
        var selectors = SharedSourceSelectors(scope);
        CollectScopedStyles(ProjectRoot(scope), selectors);

        if (scope.InheritsCoreCss)
        {
            foreach (var file in Directory.EnumerateFiles(CssRoot(), "*.css", SearchOption.AllDirectories))
            {
                selectors.UnionWith(SelectorsIn(File.ReadAllText(file)));
            }

            CollectScopedStyles(
                Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor"), selectors);
        }

        return selectors;
    }

    private static void CollectScopedStyles(string projectRoot, HashSet<string> selectors)
    {
        foreach (var file in Directory.EnumerateFiles(projectRoot, "*.razor.css", SearchOption.AllDirectories))
        {
            selectors.UnionWith(SelectorsIn(File.ReadAllText(file)));
        }
    }

    /// <summary>Selectors in the scope's shipped shared tree — what a bundle or manifest is built from.</summary>
    private static HashSet<string> SharedSourceSelectors(Scope? scope = null)
    {
        var selectors = new HashSet<string>(StringComparer.Ordinal);
        var root = scope is null
            ? CssRoot()
            : Path.Combine(FindRepositoryRoot(), "src", scope.ProjectDirectory, "wwwroot", "css");
        foreach (var file in Directory.EnumerateFiles(root, "*.css", SearchOption.AllDirectories))
        {
            selectors.UnionWith(SelectorsIn(File.ReadAllText(file)));
        }

        return selectors;
    }

    private static HashSet<string> SelectorsIn(string css)
    {
        var withoutComments = Regex.Replace(
            css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline, RegexTimeout);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in CssClassSelector.Matches(withoutComments))
        {
            names.Add(match.Groups[1].Value);
        }

        return names;
    }

    // ── Rule-block helpers (detail tests) ─────────────────────────

    private static (string Width, string Height) WidthHeight(string block)
    {
        var width = Regex.Match(block, @"width:\s*([^;]+);", RegexOptions.None, RegexTimeout);
        var height = Regex.Match(block, @"height:\s*([^;]+);", RegexOptions.None, RegexTimeout);
        width.Success.Should().BeTrue("blok musí nastavovat width");
        height.Success.Should().BeTrue("blok musí nastavovat height");
        return (width.Groups[1].Value.Trim(), height.Groups[1].Value.Trim());
    }

    private static string SelectorBlock(string css, string selector)
    {
        var pattern = Regex.Escape(selector) + @"\s*\{";
        var start = Regex.Match(css, pattern, RegexOptions.None, RegexTimeout);
        start.Success.Should().BeTrue("CSS musí deklarovat {0}", selector);

        var from = start.Index;
        var end = css.IndexOf('}', from);
        end.Should().BeGreaterThan(from);
        return css[from..end];
    }

    // ── Roots ─────────────────────────────────────────────────────

    private static string SourceFile(string relative) =>
        File.ReadAllText(Path.Combine(CssRoot(), relative));

    private static string CssRoot() =>
        Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor", "wwwroot", "css");

    private static string ProjectRoot(Scope scope) =>
        Path.Combine(FindRepositoryRoot(), "src", scope.ProjectDirectory);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find TempoBlazor.slnx.");
    }
}
