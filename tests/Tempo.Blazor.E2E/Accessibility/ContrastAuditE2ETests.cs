using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Accessibility;

/// <summary>
/// Plan 92e96b25, phase 11 (KG-008) — the WCAG AA contrast audit measured ON THE REAL DEMO
/// (https API + WASM): every element the backlog (743dc7bb + ca474f34) flagged must hold 4.5:1 in
/// light AND dark, at 1440 px AND 390 px, with locator screenshots into
/// <c>TestResults/contrast-audit/</c> for the UX review. Edge cases: a disabled TmMultiSelect with
/// 0 / 1 / overflowing chips and a long chip label, an open list, an error state, TmChangeDiff with
/// an empty old value, an RTE driven over its MaxLength, the cs culture plural families and
/// <c>prefers-contrast: more</c>.
///
/// The measurement composes the element's whole background chain (a translucent chip wash is
/// composited over the box behind it, exactly what the eye sees) — the same arithmetic as the
/// bUnit <c>ThemeCss</c> guards and <c>TmDiagramThemeE2ETests.Contrast</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ContrastAuditE2ETests : WasmTestBase
{
    private static string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "contrast-audit");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent!;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    private async Task<IPage> OpenAsync(string route, int width = 1440, int height = 1000, string culture = "en")
    {
        var context = await CreateContextAsync();
        // The init script re-runs on EVERY reload, so a culture switch mid-test would be clobbered
        // back to 'en' — bind the script to the culture the test actually wants.
        await context.AddInitScriptAsync($"localStorage.setItem('tm-demo-culture', '{culture}');");
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, height);
        await GotoAppReadyAsync(page, $"{BaseUrl}{route}");
        return page;
    }

    private static async Task ToggleDarkAsync(IPage page)
    {
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null", null, new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(400);
    }

    private async Task ShotAsync(IPage page, ILocator locator, string name)
    {
        await locator.ScrollIntoViewIfNeededAsync();
        await page.WaitForTimeoutAsync(150);
        var path = Path.Combine(ShotDir, $"{name}.png");
        await locator.ScreenshotAsync(new LocatorScreenshotOptions { Path = path });
        Assert.IsTrue(new FileInfo(path).Length > 2 * 1024, $"screenshot {name} looks empty");
    }

    /// <summary>
    /// The ratio of an element's text over the composited background a viewer sees: every
    /// translucent background layer from the outermost ancestor down to the element itself is
    /// alpha-blended in order, then WCAG contrast is computed. Mirrors <c>ThemeCss.PaintedRatio</c>.
    /// </summary>
    private static Task<double> RatioAsync(ILocator element, string label)
        => ContrastProbe.RatioAsync(element, label);

    // ── TmMultiSelect ────────────────────────────────────────────────────────

    [TestMethod]
    public async Task MultiSelect_LockedChips_And_Placeholder_HoldAa_In_BothThemes_And_Viewports()
    {
        foreach (var (width, height, viewport) in new[] { (1440, 1000, "desktop"), (390, 844, "phone") })
        {
            var page = await OpenAsync("/forms", width, height);
            var locked = page.Locator("[data-testid='multiselect-locked-section']");
            await locked.WaitForAsync();

            // Select one option in the ENABLED chip-mode card so the enabled chip is measured too.
            var enabledCard = page.Locator(".showcase-card", new() { Has = page.Locator("text=Chip Mode") }).First;
            await enabledCard.Locator(".tm-multiselect").First.ClickAsync();
            await page.Locator(".tm-multiselect__options [role='option']").First.ClickAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                await RatioAsync(enabledCard.Locator(".tm-multiselect__chip").First,
                    $"enabled chip ({viewport}, {(dark ? "dark" : "light")})");
                await RatioAsync(page.Locator("[data-testid='multiselect-disabled-empty'] .tm-multiselect__placeholder"),
                    $"disabled placeholder, 0 chips ({viewport}, {(dark ? "dark" : "light")})");
                await RatioAsync(page.Locator("[data-testid='multiselect-disabled-single'] .tm-multiselect__chip").First,
                    $"disabled chip, 1 long chip ({viewport}, {(dark ? "dark" : "light")})");
                var manyChips = page.Locator("[data-testid='multiselect-disabled-many'] .tm-multiselect__chip");
                Assert.IsTrue(await manyChips.CountAsync() >= 5, "the overflowing card must render its chips");
                await RatioAsync(manyChips.First,
                    $"disabled chip, overflowing ({viewport}, {(dark ? "dark" : "light")})");

                // Disabled box paint: identical to .tm-input[disabled] — muted, never light in dark.
                var disabledBox = page.Locator("[data-testid='multiselect-disabled-single'] .tm-multiselect");
                var boxBg = await disabledBox.EvaluateAsync<string>(
                    "e => getComputedStyle(e).backgroundColor");
                Assert.AreEqual(
                    dark ? "rgb(30, 41, 59)" : "rgb(249, 250, 251)",
                    boxBg,
                    $"the disabled box must paint --tm-color-gray-50 ({(dark ? "dark" : "light")}), never the inverted light gray-800");
                Assert.AreEqual(
                    "not-allowed",
                    await disabledBox.EvaluateAsync<string>("e => getComputedStyle(e).cursor"),
                    "disabledness carries the cursor");

                await ShotAsync(page, locked, $"multiselect-locked-{(dark ? "dark" : "light")}-{viewport}");
            }

            await page.CloseAsync();
        }
    }

    [TestMethod]
    public async Task MultiSelect_Error_Open_And_MaxReached_States_Render()
    {
        var page = await OpenAsync("/forms");

        // Error state: danger border token, error text present.
        var errorCard = page.Locator("[data-testid='multiselect-error']");
        await errorCard.Locator(".tm-multiselect--error").WaitForAsync();
        var errorBorder = await errorCard.Locator(".tm-multiselect--error")
            .EvaluateAsync<string>("e => getComputedStyle(e).borderColor");
        StringAssert.StartsWith(errorBorder, "rgb(220, 38, 38)",
            "the error border paints --tm-color-danger");
        await RatioAsync(errorCard.Locator(".tm-input-error-message"), "multiselect error message");

        // Open list: the popup paints options with readable text in both themes.
        var enabledCard = page.Locator(".showcase-card", new() { Has = page.Locator("text=Chip Mode") }).First;
        await enabledCard.Locator(".tm-multiselect").First.ClickAsync();
        var options = page.Locator(".tm-multiselect__options [role='option']");
        await options.First.WaitForAsync();
        await RatioAsync(options.First, "open list option (light)");
        await ShotAsync(page, page.Locator(".tm-multiselect__popup").First, "multiselect-open-light");
        await ToggleDarkAsync(page);
        await RatioAsync(options.First, "open list option (dark)");
        await ShotAsync(page, page.Locator(".tm-multiselect__popup").First, "multiselect-open-dark");

        await page.CloseAsync();
    }

    // ── TmChangeDiff ─────────────────────────────────────────────────────────

    [TestMethod]
    public async Task ChangeDiff_Old_And_New_Values_HoldAa_In_BothThemes()
    {
        var page = await OpenAsync("/data-display");
        var section = page.Locator("section:has(.tm-change-diff)").First;
        await section.Locator(".tm-change-diff-new").First.WaitForAsync();

        // The demo's _nullChanges row covers the EMPTY old value edge case.
        Assert.IsTrue(await page.Locator(".tm-change-diff-old").CountAsync() >= 3,
            "the demo renders several diff rows, including the empty-old-value one");

        foreach (var dark in new[] { false, true })
        {
            if (dark)
            {
                await ToggleDarkAsync(page);
            }

            var rows = page.Locator(".tm-change-diff-row");
            for (var i = 0; i < await rows.CountAsync(); i++)
            {
                await RatioAsync(rows.Nth(i).Locator(".tm-change-diff-new"),
                    $"change-diff new value row {i} ({(dark ? "dark" : "light")})");
                await RatioAsync(rows.Nth(i).Locator(".tm-change-diff-old"),
                    $"change-diff old value row {i} ({(dark ? "dark" : "light")})");
            }

            await ShotAsync(page, section, $"change-diff-{(dark ? "dark" : "light")}");
        }

        await page.CloseAsync();
    }

    // ── Rich editor counters ─────────────────────────────────────────────────

    [TestMethod]
    public async Task RichText_Counters_And_ClearFormat_HoldAa_In_BothThemes()
    {
        var page = await OpenAsync("/richtext");
        var fullEditor = page.Locator(".tm-rich-editor-full").First;
        await fullEditor.Locator(".tm-rte-word-count").WaitForAsync();

        foreach (var dark in new[] { false, true })
        {
            if (dark)
            {
                await ToggleDarkAsync(page);
            }

            await RatioAsync(page.Locator(".tm-rte-word-count").First,
                $"RTE word count ({(dark ? "dark" : "light")})");
            await RatioAsync(page.Locator(".tm-rte-char-count").First,
                $"RTE char count ({(dark ? "dark" : "light")})");
            await RatioAsync(page.Locator(".tm-rte-clear-format").First,
                $"RTE clear-format glyph ({(dark ? "dark" : "light")})");

            await ShotAsync(page, fullEditor, $"richtext-counters-{(dark ? "dark" : "light")}");
        }

        await page.CloseAsync();
    }

    [TestMethod]
    public async Task RichText_OverTheLimit_Counter_HoldsAa_In_BothThemes()
    {
        var page = await OpenAsync("/richtext");
        // The simple editor carries MaxLength="500" — type past it to reach tm-rte-char-count-over.
        var simpleEditor = page.Locator(".tm-rich-editor-simple").First;
        var surface = simpleEditor.Locator(".tm-rte-editor-content");
        await surface.WaitForAsync();
        await surface.FillAsync(new string('x', 600));
        await surface.BlurAsync();
        var over = simpleEditor.Locator(".tm-rte-char-count-over");
        await over.WaitForAsync(new LocatorWaitForOptions { Timeout = 10_000 });

        foreach (var dark in new[] { false, true })
        {
            if (dark)
            {
                await ToggleDarkAsync(page);
            }

            await RatioAsync(over.First, $"RTE over-limit counter ({(dark ? "dark" : "light")})");
            await ShotAsync(page, simpleEditor, $"richtext-over-limit-{(dark ? "dark" : "light")}");
        }

        await page.CloseAsync();
    }

    [TestMethod]
    public async Task RichText_Counters_Use_Czech_Plural_Forms()
    {
        // The init script binds 'cs' directly — see OpenAsync: it re-runs on every reload, so
        // clicking the switcher would be clobbered back to English on the force-load.
        var page = await OpenAsync("/richtext", culture: "cs");

        var wordCount = await page.Locator(".tm-rte-word-count").First.TextContentAsync();
        StringAssert.Contains(wordCount ?? string.Empty, "slov",
            "the cs word counter renders the plural family (… slov / slovo / slova)");
        // The FULL editor's counter carries the unit word; the simple one is the bare "n / m".
        var charCount = await page.Locator(".tm-rich-editor-full .tm-rte-char-count").First.TextContentAsync();
        StringAssert.Contains(charCount ?? string.Empty, "znak",
            "the cs char counter renders the znak/znaky/znaků family");

        await ShotAsync(page, page.Locator(".tm-rich-editor-full").First, "richtext-counters-cs");
        await page.CloseAsync();
    }

    // ── TmAlert — every variant ──────────────────────────────────────────────

    [TestMethod]
    public async Task Alerts_AllVariants_Descriptions_HoldAa_In_BothThemes()
    {
        var page = await OpenAsync("/feedback");
        var section = page.Locator("[data-testid='alerts-section']");
        await section.Locator(".tm-alert").First.WaitForAsync();

        var alerts = section.Locator(".tm-alert");
        var count = await alerts.CountAsync();
        Assert.AreEqual(13, count,
            "the grid is 4 severities × 3 variants (12) plus the 'with actions' alert — the audit measures every one");

        foreach (var dark in new[] { false, true })
        {
            if (dark)
            {
                await ToggleDarkAsync(page);
            }

            for (var i = 0; i < count; i++)
            {
                var alert = alerts.Nth(i);
                var variant = await alert.EvaluateAsync<string>("e => e.className");
                await RatioAsync(alert.Locator(".tm-alert__description, .tm-alert__body").First,
                    $"alert[{i}] ({variant}) description ({(dark ? "dark" : "light")})");
            }

            await ShotAsync(page, section, $"alerts-grid-{(dark ? "dark" : "light")}");
        }

        await page.CloseAsync();
    }

    // ── TmValidationSummary (2.17 Fáze 6 theming hooks) ───────────────────────

    [TestMethod]
    public async Task ValidationSummary_Title_List_And_ItemLink_HoldAa_In_BothThemes_And_Viewports()
    {
        foreach (var (width, height, viewport) in new[] { (1440, 1000, "desktop"), (390, 844, "phone") })
        {
            var page = await OpenAsync("/forms", width, height);
            await page.Locator("main, .demo-section").First.WaitForAsync();
            await page.EvaluateAsync(
                """
                () => {
                  if (document.getElementById('tm-contrast-summary-probe')) return;
                  const host = document.querySelector('[data-theme]') || document.body;
                  const el = document.createElement('div');
                  el.id = 'tm-contrast-summary-probe';
                  el.className = 'tm-validation-summary';
                  el.innerHTML = '<div class="tm-validation-summary-header">'
                    + '<h3 class="tm-validation-summary-title">Please fix the following</h3></div>'
                    + '<div class="tm-validation-summary-body">'
                    + '<ul class="tm-validation-summary-list">'
                    + '<li>Name is required</li>'
                    + '<li><button type="button" class="tm-validation-summary-item">Email is invalid</button></li>'
                    + '</ul></div>';
                  host.appendChild(el);
                }
                """);
            var probe = page.Locator("#tm-contrast-summary-probe");
            await probe.WaitForAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                await RatioAsync(probe.Locator(".tm-validation-summary-title"),
                    $"validation summary title ({viewport}, {theme})");
                await RatioAsync(probe.Locator(".tm-validation-summary-list li").First,
                    $"validation summary list item ({viewport}, {theme})");
                await RatioAsync(probe.Locator(".tm-validation-summary-item"),
                    $"validation summary item link ({viewport}, {theme})");
                await ShotAsync(page, probe, $"validation-summary-{theme}-{viewport}");
            }

            await page.CloseAsync();
        }
    }

    // ── TmTopBar search hint ─────────────────────────────────────────────────

    [TestMethod]
    public async Task TopBar_SearchHint_HoldsAa_In_BothThemes()
    {
        var page = await OpenAsync("/layout");
        var hint = page.Locator("[data-testid='topbar-demo'] .tm-topbar-search-hint");
        await hint.WaitForAsync();

        foreach (var dark in new[] { false, true })
        {
            if (dark)
            {
                await ToggleDarkAsync(page);
            }

            await RatioAsync(hint, $"topbar search hint ({(dark ? "dark" : "light")})");
            await ShotAsync(page, page.Locator("[data-testid='topbar-demo']"),
                $"topbar-hint-{(dark ? "dark" : "light")}");
        }

        await page.CloseAsync();
    }

    // ── prefers-contrast: more ───────────────────────────────────────────────

    [TestMethod]
    public async Task PrefersContrastMore_Keeps_The_Audited_Pairs_At_Aa()
    {
        var page = await OpenAsync("/forms");
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Contrast = Contrast.More });
        await ReloadAppReadyAsync(page);

        await RatioAsync(page.Locator("[data-testid='multiselect-disabled-single'] .tm-multiselect__chip").First,
            "disabled chip (prefers-contrast: more)");
        await RatioAsync(page.Locator("[data-testid='multiselect-disabled-empty'] .tm-multiselect__placeholder"),
            "disabled placeholder (prefers-contrast: more)");

        await GotoAppReadyAsync(page, $"{BaseUrl}/data-display");
        await RatioAsync(page.Locator(".tm-change-diff-new").First,
            "change-diff new value (prefers-contrast: more)");

        await ShotAsync(page, page.Locator("section:has(.tm-change-diff)").First,
            "changediff-prefers-contrast-more");
        await page.Context.CloseAsync();
    }

    // ── Fáze 6 contrast + disabled idiom fixtures ────────────────────────────

    [TestMethod]
    public async Task Fase6_Danger_Highlight_Timeline_IconDropdown_PromptUse_HoldAa_In_BothThemes_And_Viewports()
    {
        foreach (var (width, height, viewport) in new[] { (1440, 1000, "desktop"), (390, 844, "phone") })
        {
            var page = await OpenAsync("/buttons", width, height);
            var danger = page.GetByTestId("button-variant-danger");
            await danger.WaitForAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                await RatioAsync(danger, $"danger solid ({viewport}, {theme})");
                await ShotAsync(page, page.GetByTestId("buttons-variants-card"),
                    $"fase6-danger-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();

            page = await OpenAsync("/richtext", width, height);
            var glyph = page.GetByTestId("rich-editor-full").Locator(".tm-rte-highlight-glyph");
            await glyph.WaitForAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                await RatioAsync(glyph, $"highlight glyph ({viewport}, {theme})");
                await ShotAsync(page, page.GetByTestId("rich-editor-full"),
                    $"fase6-highlight-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();

            page = await OpenAsync("/feedback", width, height);
            var timestamp = page.GetByTestId("feedback-timeline-section").Locator(".tm-timeline-timestamp").First;
            await timestamp.WaitForAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                await RatioAsync(timestamp, $"timeline timestamp ({viewport}, {theme})");
                await ShotAsync(page, page.GetByTestId("feedback-timeline-section"),
                    $"fase6-timeline-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();

            page = await OpenAsync("/pickers", width, height);
            var iconTrigger = page.GetByTestId("pickers-dropdown-icon").Locator(".tm-dropdown-trigger");
            await iconTrigger.WaitForAsync();

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                var classes = await iconTrigger.GetAttributeAsync("class") ?? string.Empty;
                Assert.IsTrue(classes.Contains("tm-btn", StringComparison.Ordinal)
                    && classes.Contains("tm-btn-ghost", StringComparison.Ordinal)
                    && classes.Contains("tm-btn-icon", StringComparison.Ordinal),
                    $"icon dropdown trigger must paint as tm-btn tm-btn-ghost tm-btn-icon ({viewport}, {theme}); was '{classes}'");
                await RatioAsync(iconTrigger, $"icon dropdown trigger ({viewport}, {theme})");
                await ShotAsync(page,
                    page.Locator(".showcase-card", new() { Has = page.GetByTestId("pickers-dropdown-icon") }),
                    $"fase6-dropdown-icon-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();

            page = await OpenAsync("/ai-agents", width, height);
            var prompts = page.GetByTestId("ai-agents-prompts-section");
            await prompts.ScrollIntoViewIfNeededAsync();
            var use = page.Locator("[data-testid='ai-agents-prompts'] [data-testid='prompt-library-use']");
            // Phone is a drill-down: the detail (and Use) render only after a template row is opened.
            if (!await use.IsVisibleAsync())
            {
                await page.Locator("[data-testid='ai-agents-prompts'] [data-testid='prompt-library-template']")
                    .First.ClickAsync();
            }

            await use.WaitForAsync();
            // Demo opens on a filled template (Use is available). Clear a required field so the
            // action is ARIA-disabled and the content dim is the thing we measure.
            var product = page.Locator("[data-testid='ai-agents-prompts'] "
                                       + "[data-testid='prompt-library-variable'][data-variable='product']");
            await product.ClickAsync();
            await page.Keyboard.PressAsync("Control+A");
            await page.Keyboard.PressAsync("Backspace");
            await Assertions.Expect(use).ToHaveAttributeAsync("aria-disabled", "true");

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                var cursor = await use.EvaluateAsync<string>("el => getComputedStyle(el).cursor");
                Assert.AreEqual("not-allowed", cursor,
                    $"unavailable Use must keep not-allowed ({viewport}, {theme})");
                var childOpacity = await use.EvaluateAsync<string>(
                    "el => { const child = el.firstElementChild; return child ? getComputedStyle(child).opacity : ''; }");
                Assert.AreEqual("0.5", childOpacity,
                    $"unavailable Use must dim CONTENT through --tm-opacity-disabled ({viewport}, {theme}); was '{childOpacity}'");
                var labelOpacity = await use.EvaluateAsync<string>(
                    """
                    el => {
                      const label = el.querySelector('.tm-btn-label');
                      if (!label) return '';
                      const style = getComputedStyle(label);
                      return `${style.display}|${style.opacity}`;
                    }
                    """);
                Assert.IsTrue(labelOpacity.EndsWith("|0.5", StringComparison.Ordinal)
                    && !labelOpacity.StartsWith("contents|", StringComparison.Ordinal),
                    $"unavailable Use label must have a box (not display:contents) and dim at 0.5 ({viewport}, {theme}); was '{labelOpacity}'");
                await ShotAsync(page, page.GetByTestId("ai-agents-prompts"),
                    $"fase6-prompt-use-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();
        }
    }

    // ── Chart series palette (Fáze 8d, CHART-SERIES-CONTRAST) ─────────────────

    [TestMethod]
    public async Task ChartSeries_HoldGraphicalContrast_In_BothThemes_And_Viewports()
    {
        foreach (var (width, height, viewport) in new[] { (1440, 1100, "desktop"), (390, 844, "phone") })
        {
            var page = await OpenAsync("/charts", width, height);
            await page.Locator("[data-testid='chart-donut-default'] svg").First
                .WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

            foreach (var dark in new[] { false, true })
            {
                if (dark)
                {
                    await ToggleDarkAsync(page);
                }

                var theme = dark ? "dark" : "light";
                // WCAG 1.4.11 is against --tm-bg-surface, not the demo page wash (.demo-shell is
                // slate-50 #f8fafc in light). Probe a rect filled with the token.
                var surface = await page.EvaluateAsync<string>(
                    """
                    () => {
                      const host = document.querySelector('[data-theme]') || document.documentElement;
                      const probe = document.createElement('div');
                      probe.style.backgroundColor = 'var(--tm-bg-surface)';
                      host.appendChild(probe);
                      const color = getComputedStyle(probe).backgroundColor;
                      probe.remove();
                      return color;
                    }
                    """);

                var donutFills = await page.Locator("[data-testid='chart-donut-default'] path.tm-chart__slice")
                    .EvaluateAllAsync<string[]>("els => els.map(e => getComputedStyle(e).fill)");
                Assert.IsTrue(donutFills.Length >= 5, $"donut must paint the default palette ({viewport}, {theme})");
                for (var i = 0; i < donutFills.Length; i++)
                {
                    AssertGraphicalContrast(donutFills[i], surface,
                        $"donut series {i + 1} ({viewport}, {theme})");
                }

                var sparkStroke = await page.Locator("[data-testid='charts-demo-sparkline-extras'] polyline.tm-sparkline__line").First
                    .EvaluateAsync<string>("e => getComputedStyle(e).stroke");
                AssertGraphicalContrast(sparkStroke, surface, $"sparkline stroke ({viewport}, {theme})");

                var gaugeStroke = await page.Locator("section.demo-section:has(h2:text-is('Gauges')) .tm-gauge__fill").First
                    .EvaluateAsync<string>("e => getComputedStyle(e).stroke");
                AssertGraphicalContrast(gaugeStroke, surface, $"gauge fill ({viewport}, {theme})");

                // The demo funnel paints host BackgroundColors, so series 1–8 are probed as
                // temporary SVG paints (same trick as TmChartThemeE2ETests) — graphical 3:1 on
                // the surface, paired ink 4.5:1 on the fill. Not ContrastProbe.RatioAsync (text 4.5:1).
                var seriesProbe = await page.EvaluateAsync<string[][]>(
                    """
                    () => {
                      const svg = document.querySelector("[data-testid='chart-donut-default'] svg")
                        ?? document.querySelector('svg');
                      const rows = [];
                      for (let i = 1; i <= 8; i++) {
                        const fillEl = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
                        fillEl.style.fill = `var(--tm-chart-series-${i})`;
                        svg.appendChild(fillEl);
                        const fill = getComputedStyle(fillEl).fill;
                        fillEl.remove();
                        const inkEl = document.createElementNS('http://www.w3.org/2000/svg', 'text');
                        inkEl.setAttribute('class', `tm-chart__funnel-label tm-chart__funnel-label--series-${i}`);
                        svg.appendChild(inkEl);
                        const ink = getComputedStyle(inkEl).fill;
                        inkEl.remove();
                        rows.push([fill, ink]);
                      }
                      return rows;
                    }
                    """);
                Assert.AreEqual(8, seriesProbe.Length, $"all eight series must resolve ({viewport}, {theme})");
                for (var i = 0; i < seriesProbe.Length; i++)
                {
                    AssertGraphicalContrast(seriesProbe[i][0], surface,
                        $"series {i + 1} fill ({viewport}, {theme})");
                    Assert.IsTrue(RgbContrast(seriesProbe[i][1], seriesProbe[i][0]) >= 4.5,
                        $"series {i + 1} ink ({seriesProbe[i][1]}) on fill ({seriesProbe[i][0]}) must hold 4.5:1 ({viewport}, {theme}); was {RgbContrast(seriesProbe[i][1], seriesProbe[i][0]):0.00}:1");
                }

                await ShotAsync(page, page.Locator("[data-testid='chart-donut-default']"),
                    $"chart-donut-{theme}-{viewport}");
                await ShotAsync(page, page.Locator("[data-testid='charts-demo-sparkline-extras']"),
                    $"chart-sparkline-{theme}-{viewport}");
                await ShotAsync(page, page.Locator("section.demo-section:has(h2:text-is('Gauges'))"),
                    $"chart-gauge-{theme}-{viewport}");
                await ShotAsync(page, page.Locator("[data-testid='charts-demo-funnel']"),
                    $"chart-funnel-{theme}-{viewport}");
            }

            await page.Context.CloseAsync();
        }
    }

    /// <summary>WCAG 1.4.11 graphical 3:1 between two <c>rgb()</c> computed colours (not text 4.5:1).</summary>
    private static void AssertGraphicalContrast(string paint, string surface, string label)
        => Assert.IsTrue(RgbContrast(paint, surface) >= 3,
            $"{label}: {paint} on {surface} = {RgbContrast(paint, surface):0.00}:1, under the 3:1 graphical floor");

    private static double RgbContrast(string a, string b)
    {
        double Luminance(string rgb)
        {
            var match = System.Text.RegularExpressions.Regex.Match(rgb, @"rgba?\((\d+),\s*(\d+),\s*(\d+)");
            Assert.IsTrue(match.Success, $"cannot parse '{rgb}'");
            var channels = match.Groups.Cast<System.Text.RegularExpressions.Group>().Skip(1)
                .Select(g => int.Parse(g.Value, System.Globalization.CultureInfo.InvariantCulture) / 255.0)
                .Select(c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4))
                .ToArray();
            return (0.2126 * channels[0]) + (0.7152 * channels[1]) + (0.0722 * channels[2]);
        }

        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}
