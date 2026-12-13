using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// N196 (code review 2026-09-22, BLOCKER): <c>_overlay-panel.css</c> is imported by
/// <c>tempo-blazor.css</c> AFTER every consumer stylesheet, so a plain <c>.tm-overlay-panel</c>
/// rule sits on the SAME element as the consumer's own <see cref="Class"/> at the SAME (0,1,0)
/// specificity and wins by source order — every migrated dropdown, calendar, menu and popover
/// rendered transparent, borderless and unpadded. The compound
/// <c>.tm-overlay-panel.tm-overlay-panel--open{display:block}</c> (0,2,0) additionally overrode
/// the four consumers that lay their panel out with <c>display:flex</c>
/// (TmMultiSelect, TmNotificationBell, TmDateRangePicker, TmTagPicker).
/// <para>
/// The fix keeps the reset functional but takes its specificity to ZERO via <c>:where()</c>:
/// <c>:where(.tm-overlay-panel)</c> for the UA-popover-default reset,
/// <c>:where(.tm-overlay-panel.tm-overlay-panel--open)</c> for the open-state display, while the
/// closed-state <c>.tm-overlay-panel:not(.tm-overlay-panel--open){display:none}</c> stays at full
/// strength on purpose (the fallback path without the Popover API hides the panel through it).
/// Every row below pins the values the consumer's own class must win.
/// </para>
/// <para>
/// THE POPULATION IS MEASURED FROM THE SOURCE TREE, not from this table: a fresh
/// <c>&lt;TmOverlayPanel</c> grep over <c>src/Tempo.Blazor/Components</c> is the denominator, and
/// <see cref="Population_MatchesGrepList_FailClosed"/> fails when a fifteenth (or a dropped)
/// consumer drifts away from the inventory the assertions run over.
/// </para>
/// </summary>
public sealed class OverlayPanelComputedStyleRegressionTests
{
    private static string Bundle => ThemeCss.BundledCss();

    /// <summary>
    /// One <c>&lt;TmOverlayPanel&gt;</c> consumer: its razor file name (the population key), the
    /// <c>Class</c> string it passes to the panel (<see langword="null"/> when it passes none),
    /// and the computed values the consumer class must keep against the reset. A
    /// <see langword="null"/> expectation means the owner does not declare that property on the
    /// panel class — it is NOT asserted, but the consumer still has to appear in the population.
    /// </summary>
    /// <summary>Public: xUnit MemberData rows require an accessible parameter type.</summary>
    public sealed record Consumer(
        string File,
        string? PanelClass,
        string? Background,
        string? BorderColor,
        string? Padding,
        string? Display)
    {
        /// <summary>
        /// Selectors the cascade model cannot decide that this row is allowed to produce —
        /// recorded per row so a NEW unreadable selector fails instead of blending in. The only
        /// ones today are the <c>[data-theme="dark"]</c> theme variants, whose ancestor the
        /// modelled chain cannot express (they answer the dark reading; the row's expectation
        /// is the resting light-theme winner).
        /// </summary>
        public IReadOnlyList<string> AllowedUnmodelled { get; init; } = [];
    }

    private static readonly IReadOnlyList<Consumer> Consumers =
    [
        new("TmSplitButton.razor", "tm-split-button__dropdown",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "0.25rem", null),
        new("TmDropdown.razor", "tm-dropdown-menu",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-1)", null),
        new("TmFilterableDropdown.razor", "tm-filterable-dropdown-menu",
            "var(--tm-bg-surface)", "var(--tm-border-color)", null, null),
        // Bundle spellings: the minifier strips the space after commas inside var().
        new("TmPopover.razor", "tm-popover__body",
            "var(--tm-color-surface,#fff)", "var(--tm-border-color)", "0.75rem 1rem", null),
        new("TmColorPicker.razor", "tm-color-picker-dropdown",
            "var(--tm-surface)", null, null, null),
        new("TmEntityPicker.razor", "tm-entity-picker__dropdown",
            "var(--tm-bg-surface)", "var(--tm-border-color)", null, null),
        new("TmMultiColumnComboBox.razor", "tm-multi-column-combo-box__dropdown",
            "var(--tm-surface,#ffffff)", "var(--tm-border-color,#d1d5db)", null, null),
        new("TmMultiSelect.razor", "tm-multiselect__popup",
            "var(--tm-bg-surface)", "var(--tm-border-color)", null, "flex"),
        // TmQueryInput passes no Class: the box lives on the nested <ul.tm-query-input__dropdown>,
        // asserted separately in QueryInput_NestedDropdown_KeepsItsSurfaceBorderAndPadding.
        new("TmQueryInput.razor", null, null, null, null, null),
        // F5: TmMobileActionBar's "More" menu passes its own surface class — the popover-mode
        // panel (container-mobile on a desktop viewport) must paint background/border/padding
        // like every other menu consumer. Since F4 the panel is opened by the shared
        // ActionOverflowMenu (C#, so the population scan below also reads *.cs): the bar's class is
        // the row, the toolbar's class is its sibling.
        new("ActionOverflowMenu.cs", "tm-mobile-action-bar__menu-panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-1)", null),
        new("TmContextMenu.razor", "tm-context-menu",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "0.25rem", null),
        new("TmNotificationBell.razor", "tm-notification-bell__dropdown",
            "var(--tm-bg-surface)", "var(--tm-border-color)", null, "flex")
        {
            // [data-theme="dark"] .tm-notification-bell__dropdown re-declares background +
            // border-color for the dark theme — an ancestor the chain model cannot express, so
            // the selector is reported as UNMODELLED rather than silently skipped. Recorded here
            // so any further unreadable selector on this row still fails.
            AllowedUnmodelled = ["[data-theme=\"dark\"] .tm-overlay-panel.tm-notification-bell__dropdown"],
        },
        new("TmDatePicker.razor", "tm-date-picker-popup",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null),
        new("TmDateRangePicker.razor", "tm-date-range-popup",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-3)", "flex"),
        // TmDateTimePicker intentionally shares TmDatePicker's panel class.
        new("TmDateTimePicker.razor", "tm-date-picker-popup",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null),
        // Fáze 6: TmTimePicker Popup/Auto compose TmTimeSelector into TmOverlayPanel. The popup
        // class owns surface/border/padding so the zero-specificity overlay reset cannot win it.
        new("TmTimePicker.razor", "tm-time-picker__popup",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null),
        new("TmTagPicker.razor", "tm-tag-picker-dropdown",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", "flex"),
        // F3: TmColumnPicker migrated from an absolute-positioned div onto the shared panel — its
        // surface must keep winning over the zero-specificity reset exactly like the others.
        new("TmColumnPicker.razor", "tm-column-picker-panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null),
        // Fáze 1 review: the TmDashboard switcher migrated from an absolutely-positioned menu div
        // onto the shared panel (the TmDropdown pattern) — its surface keeps the same chrome.
        new("TmDashboard.razor", "tm-dashboard-menu",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-1)", null),
        // The view-manager dropdown rides the shared panel too — _data-table.css owns the class and
        // declares the full chrome (surface, border, radius, shadow, padding).
        new("TmViewManager.razor", "tm-view-manager-panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-3)", null),
        // The multi-view-list group-by picker: the surface/border ride the tokens directly —
        // no hardcoded fallbacks (CSS-tokens-only audit).
        new("TmMultiViewList.razor", "tm-mvl-group-dropdown",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null),
        // ColumnMenuMode.Menu anchors one panel per data column header. The surface rides the
        // tokens directly, so the zero-specificity overlay reset cannot win it.
        new("TmDataTable.razor", "tm-data-table-col-menu-panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-1)", null),
        // FilterBuilderPresentation.Popover/Auto anchors the field picker and editor. The panel
        // owns only the surface; overlay.js owns position and stacking.
        new("TmFilterBuilder.razor", "tm-filter-builder-panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-3)", null),
        // TmFacetFilter (plan ff043b2e, Fáze 4): the filter surface is the shared dialog panel. Its
        // surface/border/padding ride the tokens; the phone presentation is the core drawer sheet.
        new("TmFacetFilter.razor", "tm-facet-filter__panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-3)", null),
        // TmUserMenu (plan 5d396592, Fáze 2): the account popup rides the shared panel and owns its
        // surface/border/padding; the body layout lives on the inner .tm-user-menu__body because the
        // mobile sheet drops this class (the panel is the drawer's content wrapper there).
        new("TmUserMenu.razor", "tm-user-menu__panel",
            "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-2)", null)
        {
            // The panel keeps a system-colour boundary under forced colors; the cascade model
            // cannot read a media query, so that one selector is recorded here.
            AllowedUnmodelled = [".tm-overlay-panel.tm-user-menu__panel  [@media (forced-colors:active)]"],
        },
    ];

    private static IReadOnlyList<CssCascade.Element> PanelChain(string panelClass) =>
        [new CssCascade.Element("div", "tm-overlay-panel", "tm-overlay-panel--open", panelClass)];

    /// <summary>
    /// The open panel element carrying the consumer class — the element N196's reset and
    /// <c>display:block</c> beat. The same chain every row resolves against.
    /// </summary>
    private static void AssertOwned(Consumer row, string property, string expected)
    {
        var winner = CssCascade.Resolve(Bundle, PanelChain(row.PanelClass!), property);
        winner.Unmodelled.Should().BeSubsetOf(row.AllowedUnmodelled,
            "selektor, který sonda neumí přečíst, je NEMĚŘITELNÝ — povolené jsou jen jmenovitě " +
            "vypsané tmavé varianty řádku; nalezeno navíc: {0}",
            string.Join(" | ", winner.Unmodelled.Except(row.AllowedUnmodelled)));
        winner.Value.Should().Be(expected,
            "{0}: otevřený panel musí malovat {1} = {2} z vlastnické třídy .{3} — :where() reset " +
            "v _overlay-panel.css (specificita 0) ho nesmí přebít (N196)",
            row.File, property, expected, row.PanelClass);
    }

    /// <summary>
    /// The population of overlay consumers, measured independently of the table above — a grep
    /// over the razor sources. Zero found means the probe is reading the wrong tree
    /// (empty-population), and any divergence from the table is a missing row, not a smaller
    /// world.
    /// </summary>
    [Fact]
    public void Population_MatchesGrepList_FailClosed()
    {
        var componentsDir = Path.Combine(
            ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor", "Components");
        var found = Directory.GetFiles(componentsDir, "*.razor", SearchOption.AllDirectories)
            .Where(file => !string.Equals(
                Path.GetFileName(file), "TmOverlayPanel.razor", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file).Contains("<TmOverlayPanel", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            // F4: the shared overflow menu opens the panel from C# (OpenComponent<TmOverlayPanel>) —
            // a Razor tag would compile to a literal element for an internal owner.
            .Concat(Directory.GetFiles(componentsDir, "*.cs", SearchOption.AllDirectories)
                .Where(file => File.ReadAllText(file).Contains("OpenComponent<TmOverlayPanel>", StringComparison.Ordinal))
                .Select(Path.GetFileName))
            .ToList();

        found.Should().NotBeEmpty(
            "empty-population: žádný soubor s <TmOverlayPanel — sonda čte špatnou složku");
        found.Should().BeEquivalentTo(Consumers.Select(c => c.File),
            "jmenovatel je nezávislý grep zdrojů — nový konzument do tabulky přidá řádek, " +
            "jinak sonda měří menší svět, než jaký existuje");
    }

    /// <summary>Every declared consumer property wins over the zero-specificity reset.</summary>
    [Theory]
    [MemberData(nameof(ConsumerData))]
    public void ConsumerPanel_OwnedDeclarations_WinOverTheReset(Consumer row)
    {
        if (row.Background is not null)
        {
            AssertOwned(row, "background-color", row.Background);
        }

        if (row.BorderColor is not null)
        {
            AssertOwned(row, "border-color", row.BorderColor);
        }

        if (row.Padding is not null)
        {
            AssertOwned(row, "padding", row.Padding);
        }

        if (row.Display is not null)
        {
            AssertOwned(row, "display", row.Display);
        }
    }

    /// <summary>
    /// The positioning contract (N196 follow-up): overlay.js writes <c>top/left</c> in VIEWPORT
    /// coordinates, which map 1:1 only because the zero-specificity <c>:where()</c> reset keeps
    /// <c>position: fixed</c>. A consumer class that re-declares <c>position</c> (e.g. the legacy
    /// <c>.tm-view-manager-panel { position: absolute }</c>) wins over <c>:where()</c> by
    /// specificity and resolves those coordinates against the PAGE origin — the panel then parks
    /// offscreen whenever the page is scrolled (E2E: ViewManager on the data-table page). Every
    /// panel-carrying row must therefore still resolve <c>position</c> to the reset's <c>fixed</c>.
    /// </summary>
    [Theory]
    [MemberData(nameof(ConsumerData))]
    public void ConsumerPanel_PositioningContract_KeepsViewportFixed(Consumer row)
    {
        var winner = CssCascade.Resolve(Bundle, PanelChain(row.PanelClass!), "position");
        winner.Value.Should().Be("fixed",
            "{0}: the panel class must not declare position/inset/z-index — overlay.js writes " +
            "viewport coordinates that only position:fixed (the :where() reset) interprets " +
            "correctly; a consumer position:absolute resolves them against the page origin and " +
            "the panel flies offscreen on a scrolled page", row.File);
    }

    /// <summary>Rows that carry a panel class — TmQueryInput's null-Class row is asserted by its
    /// own nested-chain fact instead, so a vacuous pass cannot masquerade as coverage.</summary>
    public static IEnumerable<object[]> ConsumerData =>
        Consumers.Where(consumer => consumer.PanelClass is not null)
            .Select(consumer => new object[] { consumer });

    // ── N196's two halves, named for the review finding ─────────────────────

    /// <summary>\n    /// H11 (F4 review): the F4 toolbar's More panel passes its own surface class through the shared\n    /// ActionOverflowMenu - the row above covers the bar's class, this one the toolbar's. In popover mode the\n    /// panel must paint background/border/padding over the zero-specificity reset.\n    /// </summary>\n    [Fact]\n    public void ToolbarMorePanel_KeepsItsSurfaceBorderAndPadding()\n    {\n        AssertOwned(new Consumer("TmToolbar.razor", "tm-toolbar-more__panel", "var(--tm-bg-surface)", "var(--tm-border-color)", "var(--tm-space-1)", null), "background-color", "var(--tm-bg-surface)");\n        AssertOwned(new Consumer("TmToolbar.razor", "tm-toolbar-more__panel", null, null, null, null), "border-color", "var(--tm-border-color)");\n        AssertOwned(new Consumer("TmToolbar.razor", "tm-toolbar-more__panel", null, null, null, null), "padding", "var(--tm-space-1)");\n    }\n\n    /// <summary>The reset half: a consumer's surface colour must beat the transparent reset.</summary>
    [Fact]
    public void TmDropdown_Background_IsSurface_NotTransparent()
    {
        var winner = CssCascade.Resolve(
            Bundle, PanelChain("tm-dropdown-menu"), "background-color");
        winner.Unmodelled.Should().BeEmpty();
        winner.Value.Should().Be("var(--tm-bg-surface)",
            "N196: .tm-overlay-panel{background:transparent} (0,1,0) za _dropdown.css v bundlu " +
            "přebíjelo .tm-dropdown-menu — dropdowny se malovaly průhledné");
    }

    /// <summary>The display half: a consumer's flex layout must beat the open-state block.</summary>
    [Fact]
    public void TmMultiSelect_Popup_Display_IsFlex_NotBlock()
    {
        var winner = CssCascade.Resolve(
            Bundle, PanelChain("tm-multiselect__popup"), "display");
        winner.Unmodelled.Should().BeEmpty();
        winner.Value.Should().Be("flex",
            "N196: .tm-overlay-panel.tm-overlay-panel--open{display:block} (0,2,0) přebíjelo " +
            ".tm-multiselect__popup{display:flex} — filtr a položky spadly pod sebe");
    }

    [Fact]
    public void TmNotificationBell_Dropdown_Display_IsFlex_NotBlock()
    {
        var winner = CssCascade.Resolve(
            Bundle, PanelChain("tm-notification-bell__dropdown"), "display");
        winner.Unmodelled.Should().BeEmpty(
            "display tmavá varianta nedeklaruje — žádný nečitelný selektor tu nesmí být");
        winner.Value.Should().Be("flex");
    }

    [Fact]
    public void TmDateRangePicker_Popup_Display_IsFlex_NotBlock()
    {
        var winner = CssCascade.Resolve(
            Bundle, PanelChain("tm-date-range-popup"), "display");
        winner.Unmodelled.Should().BeEmpty();
        winner.Value.Should().Be("flex");
    }

    [Fact]
    public void TmTagPicker_Dropdown_Display_IsFlex_NotBlock()
    {
        var winner = CssCascade.Resolve(
            Bundle, PanelChain("tm-tag-picker-dropdown"), "display");
        winner.Unmodelled.Should().BeEmpty();
        winner.Value.Should().Be("flex");
    }

    /// <summary>
    /// TmQueryInput is the one consumer that passes no <c>Class</c>: its visible box is the
    /// nested <c>&lt;ul class="tm-query-input__dropdown"&gt;</c>. The reset must not reach that
    /// descendant either — the chain models panel → list, exactly as rendered.
    /// </summary>
    [Fact]
    public void QueryInput_NestedDropdown_KeepsItsSurfaceBorderAndPadding()
    {
        IReadOnlyList<CssCascade.Element> chain =
        [
            new CssCascade.Element("div", "tm-overlay-panel", "tm-overlay-panel--open"),
            new CssCascade.Element("ul", "tm-query-input__dropdown"),
        ];

        var background = CssCascade.Resolve(Bundle, chain, "background-color");
        background.Unmodelled.Should().BeEmpty();
        background.Value.Should().Be("var(--tm-bg-surface)",
            "vnořený <ul> nesmí zdědit průhlednost panelu — vlastní pozadí deklaruje sám");
        var border = CssCascade.Resolve(Bundle, chain, "border-color");
        border.Unmodelled.Should().BeEmpty();
        border.Value.Should().Be("var(--tm-border-color)");
        var padding = CssCascade.Resolve(Bundle, chain, "padding");
        padding.Unmodelled.Should().BeEmpty();
        padding.Value.Should().Be("var(--tm-space-1,0.25rem)");
    }

    /// <summary>
    /// Mutation proof, display half: reintroducing the pre-:where() open rule must flip the
    /// multiselect winner back to <c>block</c> — the same <see cref="CssCascade.Resolve"/> the
    /// live assertions call, run over a mutated bundle string.
    /// </summary>
    [Fact]
    public void MutationProof_ReintroducingPlainClassReset_FlipsDisplayBackToBlock()
    {
        var mutated = Bundle.Replace(
            ":where(.tm-overlay-panel.tm-overlay-panel--open)",
            ".tm-overlay-panel.tm-overlay-panel--open",
            StringComparison.Ordinal);
        mutated.Should().NotBe(Bundle,
            "mutace nezasáhla žádný text — test by byl vacuous");

        var winner = CssCascade.Resolve(mutated, PanelChain("tm-multiselect__popup"), "display");
        winner.Unmodelled.Should().BeEmpty(
            "mutace je platné CSS — model ho musí umět přečíst, jinak dokazuje díru v parseru");
        winner.Value.Should().Be("block",
            "mutovaný bundle reprodukuje PŮVODNÍ bug N196: (0,2,0) selektor přebije flex");
    }

    /// <summary>
    /// Mutation proof, reset half: unwrapping the :where() on the base rule must flip the
    /// dropdown's surface back to <c>transparent</c> — same mechanism, the visual half.
    /// </summary>
    [Fact]
    public void MutationProof_ReintroducingUnwrappedReset_FlipsBackgroundToTransparent()
    {
        var mutated = Bundle
            .Replace(
                ":where(.tm-overlay-panel){",
                ".tm-overlay-panel{",
                StringComparison.Ordinal)
            .Replace(
                ".tm-overlay-panel.tm-dropdown-menu",
                ".tm-dropdown-menu",
                StringComparison.Ordinal);
        mutated.Should().NotBe(Bundle,
            "mutace nezasáhla žádný text — test by byl vacuous");

        var winner = CssCascade.Resolve(
            mutated, PanelChain("tm-dropdown-menu"), "background-color");
        winner.Unmodelled.Should().BeEmpty();
        winner.Value.Should().Be("transparent",
            "mutovaný bundle reprodukuje PŮVODNÍ bug N196: pozdější reset stejné specificity " +
            "přebije vlastnické pozadí. Fáze 8b scopes chrome to `.tm-overlay-panel.<class>` " +
            "(0,2,0), so the mutation also unscope the dropdown surface back to (0,1,0).");
    }

    // ── CF03c: the .tm-overlay-panel RULE inventory of the bundle ──────────

    private static readonly Regex CssComment =
        new(@"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline, TimeSpan.FromSeconds(5));

    private static readonly Regex RuleHead =
        new(@"([^{}]+)\{", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    /// <summary>Every individual selector in <paramref name="css"/> that mentions
    /// <c>tm-overlay-panel</c>. Rule heads are split on commas first: a shared rule (the
    /// reduced-motion enumeration in <c>animations.css</c>) lists hundreds of unrelated subjects
    /// in one head, and only the selectors belonging to this element are inventory — a whole
    /// comma-joined head would smuggle every animated class in the library into the CF03c list.
    /// </summary>
    internal static IReadOnlyList<string> OverlayPanelSelectors(string css) =>
        RuleHead.Matches(CssComment.Replace(css, " "))
            .SelectMany(match => match.Groups[1].Value.Split(','))
            .Select(selector => selector.Trim())
            .Where(selector => selector.Contains("tm-overlay-panel", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The three rules the bundle is allowed to carry on the shared <c>tm-overlay-panel</c>
    /// element: the zero-specificity reset, the fallback's closed-state hide (kept at full
    /// strength on purpose — it is the only hidden path when the Popover API is missing), and
    /// the open-state display, also inside :where() (N196). Anything else — a plain
    /// <c>.tm-overlay-panel{…}</c> or a descendant selector — would re-create the exact weight
    /// problem the reset was unwrapped for, so it must land in this list with a written reason.
    /// </summary>
    /// <remarks>
    /// F3 (2.9.1) adds <c>.tm-overlay-panel-sheet__title</c> and <c>.tm-overlay-panel-sheet__done</c>:
    /// they match this grep only because the BEM name carries the <c>tm-overlay-panel</c> substring —
    /// they style SEPARATE elements (the sheet header's title and Done action, children of the
    /// TmDrawer the panel composes in its sheet presentation) and never touch the shared panel
    /// element, so N196's weight argument does not apply to them.
    /// F3 review round 1 extends the same class: <c>.tm-overlay-panel-sheet__done:disabled(:hover)</c>
    /// (the disabled Done state), <c>.tm-overlay-panel-sheet .tm-popover__arrow</c> (T14 — the stray
    /// arrow hidden inside a sheet), <c>.tm-overlay-panel-sheet .tm-dropdown-item/-sep</c> (T15 — the
    /// sheet-mode item inset) and <c>.tm-overlay-panel-sheet .tm-date-range-calendars/-footer</c>
    /// (T8 — the months stack and the doubled footer hide). Every one of them keys on the SHEET
    /// element (a TmDrawer root) or its descendants — never on the shared <c>.tm-overlay-panel</c>
    /// floating element — so the N196 weight argument does not apply to them either.
    /// F11 (2.9.1) adds the ContextMenu and NotificationBell sheet-context rules for the same
    /// reason: <c>.tm-overlay-panel-sheet .tm-context-menu__item/-divider</c> (the sheet-mode item
    /// inset, the T15 pattern) and <c>.tm-overlay-panel-sheet .tm-notification-bell__title/-list</c>
    /// (the in-panel title drops so it does not duplicate the sheet header; the popover's 400px
    /// list cap is a popover-height contract the content-height sheet does not inherit). They key
    /// on the sheet's descendants only.
    /// F11 review adds the bell's sheet inset rules: <c>.tm-overlay-panel-sheet
    /// .tm-notification-bell__header/-item</c> (the popover's inline padding goes — the sheet body
    /// pads instead, the T15 sibling contract) and <c>.tm-overlay-panel-sheet
    /// .tm-notification-bell__actions</c> (the actions' optical inset shifts back by their own
    /// padding). They key on the sheet's descendants only.
    /// </remarks>
    private static readonly IReadOnlyList<string> KnownOverlayPanelRules =
    [
        ":where(.tm-overlay-panel)",
        ".tm-overlay-panel:not(.tm-overlay-panel--open)",
        ":where(.tm-overlay-panel.tm-overlay-panel--open)",
        ".tm-overlay-panel-sheet__title",
        // Fáze 9: popover/menu entrance animation is scoped to `.tm-overlay-panel.<class>`, so
        // `.tm-overlay-panel` is an animated subject and belongs in the reduced-motion enum.
        ".tm-overlay-panel",
        ".tm-overlay-panel-sheet__done",
        ".tm-overlay-panel-sheet__done:hover",
        ".tm-overlay-panel-sheet__done:focus-visible",
        ".tm-overlay-panel-sheet__done:disabled",
        ".tm-overlay-panel-sheet__done:disabled:hover",
        ".tm-overlay-panel-sheet .tm-popover__arrow",
        ".tm-overlay-panel-sheet .tm-dropdown-item",
        ".tm-overlay-panel-sheet .tm-dropdown-sep",
        ".tm-overlay-panel-sheet .tm-date-range-calendars",
        ".tm-overlay-panel-sheet .tm-date-range-footer",
        ".tm-overlay-panel-sheet .tm-context-menu__item",
        ".tm-overlay-panel-sheet .tm-context-menu__divider",
        // The bell title rule was removed: the sheet header already names the surface, and the
        // in-panel title is gone, so there is nothing left to hide.
        ".tm-overlay-panel-sheet .tm-notification-bell__list",
        ".tm-overlay-panel-sheet .tm-notification-bell__header",
        ".tm-overlay-panel-sheet .tm-notification-bell__item",
        ".tm-overlay-panel-sheet .tm-notification-bell__actions",
        // Phase 13 fix round 1: finger-sized sheet controls of the data table (descendants of the sheet only).
        ".tm-overlay-panel-sheet .tm-col-filter-input",
        ".tm-overlay-panel-sheet .tm-col-filter-select",
        ".tm-overlay-panel-sheet .tm-col-filter-clear",
        ".tm-overlay-panel-sheet .tm-view-item",
        ".tm-overlay-panel-sheet .tm-view-edit-btn",
        ".tm-overlay-panel-sheet .tm-view-delete-btn",
        ".tm-overlay-panel-sheet .tm-view-set-default-btn",
        ".tm-overlay-panel-sheet .tm-view-manager-footer .tm-btn",
        ".tm-overlay-panel-sheet .tm-data-table-cards-sheet__footer .tm-btn",
        ".tm-overlay-panel-sheet .tm-view-item-row",
        ".tm-overlay-panel-sheet .tm-view-manager-footer .tm-btn + .tm-btn",
        ".tm-overlay-panel-sheet .tm-btn.tm-data-table-cards-sheet__done",
        // Fáze 8b: consumer popover chrome is scoped to `.tm-overlay-panel.<class>` so the same
        // host Class on `.tm-overlay-panel-sheet__content` does not paint popover border/radius/
        // shadow/min-width onto a bottom sheet (OVERLAY-AUTO-NO-POPOVER-FLASH / sheet Class).
        ".tm-overlay-panel.tm-dropdown-menu",
        ".tm-overlay-panel.tm-dashboard-menu",
        ".tm-overlay-panel.tm-user-menu__panel",
        ".tm-overlay-panel.tm-tag-picker-dropdown",
        ".tm-overlay-panel.tm-multiselect__popup",
        ".tm-overlay-panel.tm-data-table-col-menu-panel",
        ".tm-overlay-panel.tm-column-picker-panel",
        ".tm-overlay-panel.tm-view-manager-panel",
        ".tm-overlay-panel.tm-split-button__dropdown",
        "[data-theme=\"dark\"] .tm-overlay-panel.tm-split-button__dropdown",
        ".tm-dark .tm-overlay-panel.tm-split-button__dropdown",
        ".tm-overlay-panel.tm-filterable-dropdown-menu",
        ".tm-overlay-panel.tm-color-picker-dropdown",
        ".tm-overlay-panel.tm-entity-picker__dropdown",
        ".tm-overlay-panel.tm-multi-column-combo-box__dropdown",
        ".tm-overlay-panel.tm-mobile-action-bar__menu-panel",
        ".tm-overlay-panel.tm-context-menu",
        "[data-theme=\"dark\"] .tm-overlay-panel.tm-context-menu",
        ".tm-dark .tm-overlay-panel.tm-context-menu",
        ".tm-overlay-panel.tm-notification-bell__dropdown",
        "[data-theme=\"dark\"] .tm-overlay-panel.tm-notification-bell__dropdown",
        ".tm-dark .tm-overlay-panel.tm-notification-bell__dropdown",
        ".tm-overlay-panel.tm-date-picker-popup",
        ".tm-overlay-panel.tm-date-range-popup",
        ".tm-overlay-panel.tm-time-picker__popup",
        ".tm-overlay-panel.tm-mvl-group-dropdown",
        ".tm-overlay-panel.tm-filter-builder-panel",
        ".tm-overlay-panel.tm-facet-filter__panel",
        ".tm-overlay-panel.tm-popover__body",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"bottom\"]",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"top\"]",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"left\"]",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"right\"]",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"bottom\"] .tm-popover__arrow",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"top\"] .tm-popover__arrow",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"left\"] .tm-popover__arrow",
        ".tm-overlay-panel.tm-popover__body[data-tm-placement=\"right\"] .tm-popover__arrow",
        "[data-theme=\"dark\"] .tm-overlay-panel.tm-popover__body",
        ".tm-dark .tm-overlay-panel.tm-popover__body",
    ];

    /// <summary>The live inventory: the bundle carries exactly the three known rules.</summary>
    [Fact]
    public void OverlayPanelRules_Inventory_IsExactlyTheKnownSelectors()
    {
        var selectors = OverlayPanelSelectors(Bundle);

        selectors.Should().NotBeEmpty(
            "unmeasurable:bundle-empty — sonda nevytáhla žádné tm-overlay-panel selektory " +
            "z bundlovaného CSS, takže čte špatný text, ne že by byl bundle čistý");
        selectors.Should().BeEquivalentTo(KnownOverlayPanelRules,
            "každé další pravidlo na sdíleném elementu mění váhu, nad kterou stojí N196 — " +
            "nový selektor patří do KnownOverlayPanelRules jen se zdůvodněním; nalezeno: {0}",
            string.Join(" | ", selectors.Except(KnownOverlayPanelRules)));
    }

    /// <summary>Mutation proof: an unlisted rule is extracted as a finding, not missed.</summary>
    [Fact]
    public void OverlayPanelRules_Inventory_UnknownRule_IsFinding()
    {
        const string css = """
            :where(.tm-overlay-panel){position:fixed;}
            .tm-overlay-panel:not(.tm-overlay-panel--open){display:none;}
            :where(.tm-overlay-panel.tm-overlay-panel--open){display:block;}
            .tm-overlay-panel .x{top:0}
            """;

        OverlayPanelSelectors(css).Except(KnownOverlayPanelRules).Should()
            .ContainSingle(selector => selector == ".tm-overlay-panel .x",
                "potomek sdíleného elementu musí být nálezem — jinak by inventář prošel " +
                "i nad pravidlem, které znovu zavede váhový problém");
    }

    // ── F3 review round 2 (U2 / UX R2-B1): promoted roots reset the UA popover paint ──

    /// <summary>
    /// Extracts the declarations of one rule from the bundle. Fails when the rule does not exist.
    /// </summary>
    private static IReadOnlyDictionary<string, string> BundleRuleDeclarations(string selector)
    {
        var css = CssComment.Replace(Bundle, " ");
        var pattern = new Regex(
            Regex.Escape(selector) + @"\s*\{([^{}]*)\}",
            RegexOptions.Compiled, TimeSpan.FromSeconds(5));
        var match = pattern.Match(css);
        match.Success.Should().BeTrue($"pravidlo {selector} musí v bundle existovat");
        return match.Groups[1].Value
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(declaration => declaration.Split(':', 2))
            .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim());
    }

    /// <summary>
    /// Every root the library promotes to the browser top layer (popover="manual") keeps the UA
    /// [popover] paint off: Canvas background, CanvasText color and overflow:auto turned the page
    /// behind every sheet into a flat grey wall and dark body text black-on-slate (~1.6:1, UX
    /// review R2-B1). The reset mirrors <c>:where(.tm-overlay-panel)</c> at zero specificity, so
    /// the surface's own declarations (the drawer's panel, the modal's scrim, the toast chrome)
    /// still win where they exist.
    /// </summary>
    [Theory]
    // The modal drawer root at EVERY position (bottom sheets and side drawers) — tm-sheet--anchored
    // bottom sheets carry the class, the [popover] attribute keys on the promoted set itself.
    [InlineData(":where(.tm-drawer[popover])")]
    // The TmModal/TmDialog overlay root.
    [InlineData(":where(.tm-modal-overlay)")]
    // The toast container — re-raised to the top layer on each push.
    [InlineData(":where(.tm-toast-container)")]
    public void PromotedRoot_Reset_ResetsEveryUaPopoverDefault(string selector)
    {
        var declarations = BundleRuleDeclarations(selector);

        declarations.Should().Contain(new KeyValuePair<string, string>("background", "transparent"),
            "UA [popover] paints background: Canvas — the page behind the sheet turned into a grey wall");
        declarations.Should().Contain(new KeyValuePair<string, string>("color", "inherit"),
            "UA [popover] paints color: CanvasText — dark body text measured rgb(0,0,0) on the slate panel");
        declarations.Should().Contain(new KeyValuePair<string, string>("overflow", "visible"),
            "UA [popover] sets overflow: auto on the root");
        declarations.Should().Contain(new KeyValuePair<string, string>("width", "auto"));
        declarations.Should().Contain(new KeyValuePair<string, string>("height", "auto"));
        declarations.Should().Contain(new KeyValuePair<string, string>("max-width", "none"));
        declarations.Should().Contain(new KeyValuePair<string, string>("max-height", "none"));
        declarations.Should().Contain(new KeyValuePair<string, string>("margin", "0"),
            "UA [popover] sets margin: auto — the fixed root would shrink to its content");
        declarations.Should().Contain(new KeyValuePair<string, string>("padding", "0"));
        declarations.Should().Contain(new KeyValuePair<string, string>("border", "none"));
    }
}
