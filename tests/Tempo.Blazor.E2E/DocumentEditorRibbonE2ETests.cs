using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 4 (DE-1.2): the compact ribbon on the core <c>TmToolbar</c>. ONE icon row without group
/// captions, no horizontal scroll at 1440 and 1280, one row plus "More" at 1024 touch, the commands that do not fit run from the
/// core More menu (a <c>role="menu"</c> with grouped sections and typeahead), toggles keep their state there, the roving keys skip
/// hidden items and reach More, and the View tab's debug tools take REAL clicks. Writes no files; the screenshots are
/// <see cref="DocumentEditorRedesignPhase4CaptureE2ETests"/> (a gated generator).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[TestCategory("DocumentEditor:Ribbon")]
[DoNotParallelize]
public sealed class DocumentEditorRibbonE2ETests : WasmTestBase
{
    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("At 1440 and 1280 the Home tab is ONE row without a horizontal scroll or any group caption")]
    public async Task Home_IsOneRow_WithoutHorizontalScroll_AndWithoutGroupCaptions_At1440And1280()
    {
        foreach (var width in new[] { 1440, 1280 })
        {
            var (page, errors) = await OpenAsync(width, 900, touch: false);
            var probe = await ReadRibbonAsync(page);

            Assert.IsFalse(probe.GroupsScroll, $"{width}: the ribbon panel never scrolls horizontally ({probe.PanelScrollWidth} > {probe.PanelClientWidth})");
            Assert.IsFalse(probe.BarScrolls, $"{width}: the toolbar row never overflows its own box ({probe.BarScrollWidth} > {probe.BarClientWidth})");
            Assert.IsFalse(probe.PanelOverflowX is "auto" or "scroll", $"{width}: the ribbon panel is no horizontal scroller (overflow-x {probe.PanelOverflowX})");
            Assert.IsTrue(probe.RowSpread <= 8, $"{width}: every visible control sits in one row (vertical spread {probe.RowSpread}px)");
            Assert.AreEqual(0, probe.CaptionedGroups, $"{width}: a ribbon group prints no caption");
            Assert.IsTrue(probe.VisibleDividers >= 1, $"{width}: the groups are separated by vertical rules ({probe.VisibleDividers})");
            Assert.IsTrue(probe.ButtonHeight is >= 31 and <= 37, $"{width}: buttons are 32-36 px high on a fine pointer ({probe.ButtonHeight})");
            // The demo editor is ~1080 px at these viewports: the labels give way before the font / size / alignment / list controls do
            // (all four or none - a half-labelled row would be a bug).
            Assert.IsTrue(probe.LargeActionsWithText is 0 or 4, $"{width}: Link, Comment, Image and Table show their label together or not at all ({probe.LargeActionsWithText})");
            Assert.AreEqual(0, probe.LabelledIconButtons, $"{width}: every other button is icon-only");
            Assert.IsTrue(probe.IconButtonsWithName, $"{width}: every icon button has an accessible name and a tooltip");
            var style = await page.EvaluateAsync<string>("() => { const s = document.querySelector('[data-testid=\"document-block-style\"]'); return s ? (s.selectedOptions[0]?.textContent ?? '') + '|' + s.value : 'absent'; }");
            Assert.IsFalse(string.IsNullOrWhiteSpace(style.Split('|')[0]), $"{width}: the style select shows the current style ('{style}')");
            AssertNoClientErrors(errors, $"ribbon {width}");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("At the UNMODIFIED 1024x768 touch viewport the row is one line plus More, Link and Comment stay visible, and a command that did not fit runs from More; a 720 px host is the extra case")]
    public async Task At1024Touch_OneRowPlusMore_HiddenCommandsRunFromMore()
    {
        var (page, errors) = await OpenAsync(1024, 768, touch: true);
        await page.WaitForTimeoutAsync(500);

        var probe = await ReadRibbonAsync(page);
        Assert.IsTrue(probe.RowSpread <= 8, $"1024 touch: one row (spread {probe.RowSpread}px)");
        Assert.IsFalse(probe.GroupsScroll, "1024 touch: the ribbon panel does not scroll");
        Assert.IsTrue(probe.HasMore, "1024 touch: More exists (the row cannot hold everything)");
        Assert.IsTrue(probe.CollapsedCount > 0, "1024 touch: something moved into More");
        Assert.IsTrue(probe.ButtonHeight >= 43.5, $"a coarse pointer gets the 44px touch target ({probe.ButtonHeight})");
        Assert.IsTrue(await page.Locator("button[data-testid='document-link']:visible").CountAsync() == 1, "1024 touch: Link stays on the bar");
        Assert.IsTrue(await page.Locator("button[data-testid='document-add-comment']:visible").CountAsync() == 1, "1024 touch: Comment stays on the bar");

        // The command that is collapsed runs from the More menu, by its real test id.
        var collapsedTestId = await page.EvaluateAsync<string>(
            "() => document.querySelector('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-btn.tm-toolbar-item--collapsed[data-testid]')?.getAttribute('data-testid') ?? ''");
        Assert.IsFalse(string.IsNullOrEmpty(collapsedTestId), "a collapsed bar command exists");
        await OpenMoreAsync(page);
        var entry = page.Locator($"[role='menu'] [data-menu-testid='{collapsedTestId}'], [role='menu'] [data-testid='{collapsedTestId}']");
        Assert.AreEqual(1, await entry.CountAsync(), $"{collapsedTestId} has exactly one More entry");
        await page.Keyboard.PressAsync("Escape");

        // Extra case: a narrower host.
        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '720px'; host.style.maxWidth = '720px'; }");
        await page.WaitForTimeoutAsync(600);
        var narrow = await ReadRibbonAsync(page);
        Assert.IsTrue(narrow.RowSpread <= 8 && !narrow.GroupsScroll && narrow.HasMore, "720 host: still one row plus More without a scroll");
        AssertNoClientErrors(errors, "ribbon 1024");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("On a wide editor (1920 viewport) Link, Comment, Image and Table carry their label and nothing is collapsed on the Home row")]
    public async Task WideEditor_ShowsTheFourLabels_AndNothingLeavesTheBar()
    {
        var (page, errors) = await OpenAsync(2400, 1000, touch: false);
        await WidenEditorAsync(page, 1800);
        await page.WaitForTimeoutAsync(800);
        var probe = await ReadRibbonAsync(page);
        Assert.AreEqual(4, probe.LargeActionsWithText, "wide: the four calls to action carry their label");
        Assert.AreEqual(0, probe.LabelledIconButtons, "wide: every other button is icon-only");
        Assert.IsFalse(probe.GroupsScroll, "wide: no scroll");
        AssertNoClientErrors(errors, "wide ribbon");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("At 1440 the demo editor is about 1080 px wide: the font, size, alignment and list controls are on the bar")]
    public async Task At1440_FrequentControls_AreOnTheBar_AndColourTriggersAreGlyphs()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);

        var frequent = new[]
        {
            "select[data-testid='document-font-family']:visible", "select[data-testid='document-font-size']:visible",
            "[data-testid='document-align'] button:visible", "button[data-testid='document-bullet-list']:visible",
            "button[data-testid='document-numbered-list']:visible", "button[data-testid='document-bold']:visible",
        };
        // Which commands fit is a MEASURED state: OpenAsync waited for the toolbar's measured marker and the settled boxes, so each frequent control is simply
        // expected on the bar, once, with the control named when it is not.
        foreach (var selector in frequent)
        {
            try
            {
                await Assertions.Expect(page.Locator(selector)).ToHaveCountAsync(1, new() { Timeout = 10_000 });
            }
            catch (PlaywrightException ex)
            {
                Assert.Fail($"1440: {selector} is on the bar - {ex.Message}");
            }
        }

        Assert.AreEqual(0, await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-color-picker-trigger-bg").CountAsync(), "no checkerboard swatch in the ribbon");
        Assert.AreEqual(2, await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-color-picker-trigger-glyph svg").CountAsync(), "two glyph triggers");
        var label = await page.Locator("[data-testid='document-font-color-trigger'] .tm-color-picker-trigger").GetAttributeAsync("aria-label");
        Assert.IsTrue(label is not null && label.Contains(':'), $"the colour trigger names its colour ({label})");
        AssertNoClientErrors(errors, "1440 frequent");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The labels of Link / Comment / Image / Table give way before any command leaves the bar, at every host width")]
    public async Task Labels_GiveWayBeforeAnyCommandLeavesTheBar()
    {
        var (page, errors) = await OpenAsync(2400, 1000, touch: false);
        var sawLabelsHidden = false;
        var sawLabelsShown = false;
        foreach (var width in new[] { 1800, 1600, 1500, 1400, 1300, 1200, 1100, 1000, 900, 800, 740, 700 })
        {
            await WidenEditorAsync(page, width);
            await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
            var state = await page.EvaluateAsync<string>(
                """
                () => {
                    const bar = document.querySelector('[data-testid="document-ribbon-toolbar"]');
                    const collapsed = bar.querySelectorAll('.tm-toolbar-item--collapsed').length;
                    const labelled = Array.from(bar.querySelectorAll('.tm-toolbar-btn[data-large="true"]'))
                        .filter(b => !b.closest('.tm-toolbar-item--collapsed'))
                        .some(b => { const t = b.querySelector('.tm-toolbar-btn-text'); return t && getComputedStyle(t).display !== 'none'; });
                    return JSON.stringify({ collapsed, labelled, marker: bar.hasAttribute('data-tm-labels-collapsed') });
                }
                """);
            using var doc = JsonDocument.Parse(state);
            var collapsed = doc.RootElement.GetProperty("collapsed").GetInt32();
            var labelled = doc.RootElement.GetProperty("labelled").GetBoolean();
            if (collapsed > 0)
            {
                Assert.IsFalse(labelled, $"host {width}: a command left the bar while a label still showed");
            }

            sawLabelsHidden |= !labelled;
            sawLabelsShown |= labelled;
        }

        Assert.IsTrue(sawLabelsHidden, "narrow hosts drop the labels");
        Assert.IsTrue(sawLabelsShown, "wide hosts keep them");
        // Widening takes the labels back.
        await WidenEditorAsync(page, 1800);
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
        Assert.AreEqual(4, await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-btn[data-large='true']:visible .tm-toolbar-btn-text:visible").CountAsync(), "the labels come back when the host widens");
        AssertNoClientErrors(errors, "labels first");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The More menu opens below the ribbon row (never over the header or the tabs) and scrolls inside its own cap")]
    public async Task MoreMenu_OpensBelowTheRibbonRow_WithinItsCap()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '640px'; host.style.maxWidth = '640px'; }");
        // The editor sits below the demo page's own header: bring it to the top of the viewport like a reader would. Narrowing the host re-fits the page (the
        // document gets shorter), which moves the scroll limit under a one-shot scrollTo - scroll until the host really sits at the top, then look at the menu.
        await WaitForPredicateAsync(page, """
            () => {
                const host = document.querySelector('[data-testid="document-editor-host"]');
                window.scrollTo(0, window.scrollY + host.getBoundingClientRect().top - 8);
                return Math.abs(host.getBoundingClientRect().top - 8) < 2 && document.querySelector('.tm-document-editor-host').getBoundingClientRect().width <= 660;
            }
            """, 15_000);
        await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more").ClickAsync();
        var menu = page.Locator("[role='menu']").First;
        await Assertions.Expect(menu).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await WaitForLayoutToSettleAsync(page, "[role='menu'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
        var geometry = await page.EvaluateAsync<string>(
            """
            () => {
                const row = document.querySelector('[data-testid="document-ribbon-toolbar"]').getBoundingClientRect();
                const panel = document.querySelector('[role="menu"]').closest('.tm-toolbar-more__panel, .tm-overlay-panel');
                const r = panel.getBoundingClientRect();
                return JSON.stringify({ rowBottom: row.bottom, top: r.top, height: r.height, view: innerHeight, scrolls: panel.scrollHeight > panel.clientHeight + 1 || document.querySelector('[role="menu"]').scrollHeight > document.querySelector('[role="menu"]').clientHeight + 1 });
            }
            """);
        using var doc = JsonDocument.Parse(geometry);
        var top = doc.RootElement.GetProperty("top").GetDouble();
        var rowBottom = doc.RootElement.GetProperty("rowBottom").GetDouble();
        Assert.IsTrue(top >= rowBottom - 4, $"the menu starts below the ribbon row, not over the header or the tabs ({top} >= {rowBottom} - 4)");
        Assert.IsTrue(doc.RootElement.GetProperty("height").GetDouble() <= 28 * 16 + 40, "the menu keeps its 28rem cap");
        AssertNoClientErrors(errors, "more menu geometry");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 5: with the table grid open, a click on the header Undo closes the panel AND undoes - the outside press is not swallowed")]
    public async Task HeaderUndo_WithTheTableGridOpen_ClosesThePanel_AndUndoes()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await TypeInTheCanvasAsync(page, "Q");
        await Assertions.Expect(page.GetByTestId("document-undo")).ToBeEnabledAsync(new() { Timeout = 10_000 });

        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await page.GetByTestId("document-toolbar-table").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-table-grid-picker")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.Locator(".tm-document-editor__toolbar-floating-backdrop, [data-testid='document-toolbar-floating-backdrop']").CountAsync(), "no click-away backdrop exists");

        // A REAL click: Playwright's actionability check would time out on anything that intercepts the pointer.
        await page.GetByTestId("document-undo").ClickAsync();

        await Assertions.Expect(page.GetByTestId("document-table-grid-picker")).ToBeHiddenAsync(new() { Timeout = 5_000 });
        await Assertions.Expect(page.GetByTestId("document-redo")).ToBeEnabledAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-undo")).ToBeDisabledAsync(new() { Timeout = 10_000 });
        AssertNoClientErrors(errors, "header undo while the table grid is open");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 5: with the page layout panel open, a click on the canvas closes the panel and still places the caret")]
    public async Task CanvasClick_WithThePageLayoutOpen_ClosesThePanel_AndTheClickReachesTheCanvas()
    {
        var (page, errors) = await OpenAsync(1440, 1500, touch: false);
        await page.GetByTestId("document-ribbon-tab-layout").ClickAsync();
        await page.GetByTestId("document-page-layout").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-page-layout-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        await TypeInTheCanvasAsync(page, "Z", avoidTestId: "document-page-layout-inspector");

        await Assertions.Expect(page.GetByTestId("document-page-layout-inspector")).ToBeHiddenAsync(new() { Timeout = 5_000 });
        await Assertions.Expect(page.GetByTestId("document-undo")).ToBeEnabledAsync(new() { Timeout = 10_000 });
        AssertNoClientErrors(errors, "canvas click while the page layout is open");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 5: every ribbon popup closes on Escape and gives the focus back to the canvas")]
    public async Task EscapeClosesARibbonPopup_AndFocusReturnsToTheCanvas()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await page.GetByTestId("document-toolbar-symbol").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });
        await Assertions.Expect(page.GetByTestId("document-canvas-hidden-input")).ToBeFocusedAsync(new() { Timeout = 10_000 });
        AssertNoClientErrors(errors, "escape from a ribbon popup");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 5: a popup whose trigger left the bar still opens from the More menu, anchored to the ribbon row")]
    public async Task MorePopups_OpenFromMore_WhenTheTriggerCollapsed()
    {
        var (page, errors) = await OpenAsync(1024, 768, touch: true);
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");

        // At 1024 the Insert row keeps its popups on the bar or in More; either way the equation palette must open.
        await ClickPopupItemAsync(page, "document-toolbar-equation", "Equation");
        await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var box = (await page.GetByTestId("document-equation-menu").BoundingBoxAsync())!;
        Assert.IsTrue(box.X >= 0 && box.X + box.Width <= 1024 && box.Y >= 0 && box.Y + box.Height <= 768, $"the panel stays inside the viewport ({box.X},{box.Y},{box.Width},{box.Height})");
        AssertNoClientErrors(errors, "popup from More");
        await page.Context.CloseAsync();
    }

    private static async Task TypeInTheCanvasAsync(IPage page, string text, string? avoidTestId = null)
    {
        // The canvas layers sit over the text rects, so the caret is placed with a real mouse click at the first rect's end. A panel that
        // is open (avoidTestId) sits over part of the page: the click goes to the first rect that is NOT under it, like a user's would.
        var point = await page.EvaluateAsync<double[]>(
            """
            avoid => {
                // A point is usable when the TOP element there belongs to the canvas host (not to an open panel or a docked side panel).
                const onCanvas = (x, y) => !!document.elementFromPoint(x, y)?.closest('[data-testid="document-canvas-engine-host"]');
                for (const item of document.querySelectorAll('[data-canvas-text-rect]')) {
                    const rect = item.getBoundingClientRect();
                    if (rect.width <= 8 || rect.top <= 0 || rect.bottom >= innerHeight) continue;
                    const y = rect.top + rect.height / 2;
                    for (const x of [rect.left + rect.width - 2, rect.left + 2]) {
                        if (onCanvas(x, y)) return [x, y];
                    }
                }
                throw new Error('no canvas text rect');
            }
            """, avoidTestId);
        await page.Mouse.ClickAsync((float)point[0], (float)point[1]);
        await page.Keyboard.PressAsync("End");
        await page.Keyboard.TypeAsync(text);
        await page.WaitForTimeoutAsync(700);
    }

    [TestMethod]
    [Description("Phone fallback: the More trigger stays outside the scrolling start container and never overlaps a control")]
    public async Task Phone_MoreTrigger_NeverOverlapsAControl()
    {
        var (page, errors) = await OpenAsync(390, 844, touch: true);
        var overlap = await page.EvaluateAsync<string>(
            """
            () => {
                const more = document.querySelector('[data-testid="document-ribbon-toolbar"] .tm-toolbar-more');
                const start = document.querySelector('[data-testid="document-ribbon-toolbar"] .tm-toolbar-start');
                if (!more) return JSON.stringify({ more: false });
                const m = more.getBoundingClientRect(); const s = start.getBoundingClientRect();
                const bar = document.querySelector('[data-testid="document-ribbon-toolbar"]').getBoundingClientRect();
                return JSON.stringify({ more: true, gap: m.left - s.right, insideBar: m.right <= bar.right + 1 && m.left >= bar.left, scroller: getComputedStyle(start).overflowX });
            }
            """);
        using var doc = JsonDocument.Parse(overlap);
        if (doc.RootElement.GetProperty("more").GetBoolean())
        {
            Assert.IsTrue(doc.RootElement.GetProperty("gap").GetDouble() >= -1, $"the More trigger starts where the controls end ({doc.RootElement.GetProperty("gap").GetDouble()})");
            Assert.IsTrue(doc.RootElement.GetProperty("insideBar").GetBoolean(), "the More trigger is inside the bar (always visible)");
        }

        AssertNoClientErrors(errors, "phone more");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A Secondary command leaves before any Primary one when the host narrows, and returns when it widens")]
    public async Task Priority_SecondaryLeavesBeforePrimary_AndTheRowRecoversWhenWidened()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        string Priorities() => "() => JSON.stringify(Array.from(document.querySelectorAll('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-btn.tm-toolbar-item--collapsed')).map(b => b.getAttribute('data-priority')))";

        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '640px'; host.style.maxWidth = '640px'; }");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-more') !== null", 15_000);
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
        var collapsed = JsonSerializer.Deserialize<string[]>(await page.EvaluateAsync<string>(Priorities()))!;
        Assert.IsTrue(collapsed.Contains("secondary"), "narrow: the Secondary commands left the bar");
        // Only the buttons the toolbar itself ranks count: a button inside a popup-owning item is part of a pinned item.
        const string Ranked = "[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-btn:not(.tm-toolbar-item--collapsed)";
        var visiblePrimary = await page.EvaluateAsync<int>($"() => Array.from(document.querySelectorAll('{Ranked}')).filter(b => !b.closest('.tm-toolbar-item') && b.getAttribute('data-priority') === 'primary').length");
        Assert.IsTrue(visiblePrimary > 0, "narrow: a Primary command still stands on the bar");
        if (collapsed.Contains("primary"))
        {
            var visibleSecondary = await page.EvaluateAsync<int>($"() => Array.from(document.querySelectorAll('{Ranked}')).filter(b => !b.closest('.tm-toolbar-item') && b.getAttribute('data-priority') === 'secondary').length");
            Assert.AreEqual(0, visibleSecondary, "a Primary command only leaves once no Secondary command is left on the bar");
        }

        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = ''; host.style.maxWidth = ''; }");
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
        var widened = JsonSerializer.Deserialize<string[]>(await page.EvaluateAsync<string>(Priorities()))!;
        Assert.IsTrue(widened.Length < collapsed.Length, $"widening brings commands back ({collapsed.Length} -> {widened.Length})");
        AssertNoClientErrors(errors, "priority");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The More menu is the core role=menu: grouped sections, check-marked toggles, typeahead, Escape returns focus to the trigger")]
    public async Task MoreMenu_IsTheCoreMenu_WithGroupsToggleStateTypeaheadAndFocusReturn()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '640px'; host.style.maxWidth = '640px'; }");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-more') !== null", 15_000);
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");

        var trigger = page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
        await trigger.ClickAsync();
        var menu = page.Locator("[role='menu']").First;
        await Assertions.Expect(menu).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.IsTrue(await menu.Locator("[role='group']").CountAsync() >= 2, "the collapsed members keep their groups as labelled sections");
        Assert.IsTrue(await menu.Locator("[role='menuitemcheckbox']").CountAsync() > 0, "a toggle is a menuitemcheckbox");
        Assert.AreEqual(0, await menu.Locator("input[type='search'], [data-testid='document-toolbar-more-search']").CountAsync(), "the old search box is gone (groups and typeahead replace it)");

        // Typeahead: typing the first letters of an entry focuses it (the arrow keys and typeahead belong to the core menu).
        var firstLabel = (await menu.Locator("[role^='menuitem']").First.InnerTextAsync()).Trim();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.TypeAsync(firstLabel[..1]);
        var focused = await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('role') ?? ''");
        Assert.IsTrue(focused.StartsWith("menuitem", StringComparison.Ordinal), $"focus stays on a menu item after the typeahead ({focused})");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("[role='menu']")).ToHaveCountAsync(0, new() { Timeout = 5_000 });
        var returned = await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('tm-toolbar-more') === true");
        Assert.IsTrue(returned, "Escape returns the focus to the More trigger");
        AssertNoClientErrors(errors, "more menu");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The roving keys of the ribbon skip every hidden item and continue into More")]
    public async Task RovingKeys_SkipCollapsedItems_AndReachMore()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '640px'; host.style.maxWidth = '640px'; }");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-more') !== null", 15_000);
        await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");

        // Tab from the active ribbon tab lands on the toolbar's single roving tab stop.
        await page.GetByTestId("document-ribbon-tab-home").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var inToolbar = await page.EvaluateAsync<bool>("() => document.activeElement?.closest('[data-testid=\"document-ribbon-toolbar\"]') !== null");
        Assert.IsTrue(inToolbar, "Tab from the tab strip enters the ribbon toolbar");

        // A native select keeps its own arrow keys (it is its own tab stop); the roving walk starts from a button.
        await page.GetByTestId("document-bold").FocusAsync();
        await page.Keyboard.PressAsync("End");
        var onMore = await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('tm-toolbar-more') === true");
        Assert.IsTrue(onMore, "End goes to the last roving control: the More trigger");

        var visited = new List<string>();
        for (var step = 0; step < 40; step++)
        {
            await page.Keyboard.PressAsync("ArrowLeft");
            var state = await page.EvaluateAsync<string>(
                "() => { const a = document.activeElement; return JSON.stringify({ hidden: !!a?.closest('.tm-toolbar-item--collapsed, [inert], [hidden]'), id: a?.getAttribute('data-testid') || a?.className || '' }); }");
            using var doc = JsonDocument.Parse(state);
            Assert.IsFalse(doc.RootElement.GetProperty("hidden").GetBoolean(), $"ArrowLeft never lands on a hidden item (step {step}: {doc.RootElement.GetProperty("id").GetString()})");
            visited.Add(doc.RootElement.GetProperty("id").GetString() ?? string.Empty);
        }

        Assert.IsTrue(visited.Distinct().Count() > 3, "the roving walk passes several distinct visible controls");
        AssertNoClientErrors(errors, "roving");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The View tab's debug tools take REAL clicks: no sibling intercepts the pointer (they live in More)")]
    public async Task ViewTab_DebugTools_TakeRealClicks()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.GetByTestId("document-ribbon-tab-view").ClickAsync();

        // OverflowOnly: never a bar button, so nothing can overlap or intercept it.
        Assert.AreEqual(0, await page.Locator("button[data-testid='document-view-json']:visible").CountAsync(), "the JSON tool is not on the bar");
        await OpenMoreAsync(page);
        // The JSON tool serialises the whole document on the page's only thread. Playwright's own post-click gate ("waiting for scheduled navigations to
        // finish") is a wait for that thread to answer and ran into its 30 s limit on a loaded machine although the click had landed ("click action done"):
        // the click does not wait for it, the modal's visibility (the real state) is what the spec waits for.
        await page.Locator("[role='menu'] [data-testid='document-view-json']").ClickAsync(new() { NoWaitAfter = true });
        await Assertions.Expect(page.GetByTestId("document-json-debug-modal")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await page.GetByTestId("document-json-debug-close").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-json-debug-modal")).ToBeHiddenAsync(new() { Timeout = 5_000 });

        // The ordinary View commands are real bar clicks and nothing covers them (Playwright's actionability check is the proof).
        await page.GetByTestId("document-open-versions").ClickAsync(new() { Timeout = 10_000 });
        AssertNoClientErrors(errors, "view tab");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A toggle keeps its state in More: bold from More toggles the selection and the entry reads aria-checked")]
    public async Task ToggleInMore_KeepsItsState()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await SelectTextAsync(page);
        await ClickRibbonAsync(page, "document-superscript");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-command-superscript-state') === 'active'", 10_000);
        await OpenMoreAsync(page);
        await Assertions.Expect(page.Locator("[role='menu'] [data-testid='document-superscript']")).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 5_000 });
        await page.Keyboard.PressAsync("Escape");
        AssertNoClientErrors(errors, "toggle in more");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The popup items stay on the bar and their popups open un-clipped (table grid, equation menu) in the new row")]
    public async Task PopupItems_StayOnTheBar_AndOpenUnclipped()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await page.GetByTestId("document-toolbar-table").ClickAsync();
        var grid = page.Locator("[data-testid='document-table-grid-picker']");
        await Assertions.Expect(grid).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var box = (await grid.BoundingBoxAsync())!;
        Assert.IsTrue(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= 1440 && box.Y + box.Height <= 900,
            $"the table grid sits wholly inside the viewport (overlay flip/shift, no scroll workaround) ({box.X},{box.Y},{box.Width},{box.Height})");
        // The popup is placed by the core overlay (flip when the natural height does not fit below): the panel is not capped into a scroller and the last cell is reachable.
        var probe = await page.EvaluateAsync<string>("""
            () => {
                const panel = document.querySelector('[data-testid="document-table-grid-panel"]');
                const last = document.querySelector('[data-testid="document-table-grid-cell-9-9"]').getBoundingClientRect();
                const body = panel.querySelector('.tm-document-floating-panel__body');
                const r = panel.getBoundingClientRect();
                return JSON.stringify({ top: r.top, bottom: r.bottom, scrolls: panel.scrollHeight > panel.clientHeight + 1 || body.scrollHeight > body.clientHeight + 1, lastBottom: last.bottom, lastRight: last.right, view: innerHeight });
            }
            """);
        using (var doc = System.Text.Json.JsonDocument.Parse(probe))
        {
            var root = doc.RootElement;
            Assert.IsFalse(root.GetProperty("scrolls").GetBoolean(), $"the table grid panel is not capped into a scroller ({probe})");
            Assert.IsTrue(root.GetProperty("top").GetDouble() >= 0 && root.GetProperty("bottom").GetDouble() <= 900, $"the whole panel is inside the 900 px viewport ({probe})");
            Assert.IsTrue(root.GetProperty("lastBottom").GetDouble() <= 900 && root.GetProperty("lastRight").GetDouble() <= 1440, $"the last grid cell is inside the viewport ({probe})");
        }
        await page.Keyboard.PressAsync("Escape");

        await page.GetByTestId("document-toolbar-image").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-canvas-image-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.Keyboard.PressAsync("Escape");
        AssertNoClientErrors(errors, "popups");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A short window (1280 x 600): the table grid panel is capped to the room of the side it flips to - inside the window, never over its trigger, the grid reachable by scrolling inside the panel")]
    public async Task TableGrid_InAShortWindow_StaysInsideTheViewport_AndOffItsTrigger()
    {
        var (page, errors) = await OpenAsync(1280, 600, touch: false);
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await page.GetByTestId("document-toolbar-table").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-table-grid-picker")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var probe = await page.EvaluateAsync<string>("""
            () => {
                const panel = document.querySelector('[data-testid="document-table-grid-panel"]').getBoundingClientRect();
                const trigger = document.querySelector('[data-testid="document-toolbar-table"]').getBoundingClientRect();
                const overlap = Math.min(panel.right, trigger.right) > Math.max(panel.left, trigger.left) && Math.min(panel.bottom, trigger.bottom) > Math.max(panel.top, trigger.top);
                return JSON.stringify({ top: panel.top, bottom: panel.bottom, left: panel.left, right: panel.right, overlap, view: [innerWidth, innerHeight] });
            }
            """);
        using var doc = System.Text.Json.JsonDocument.Parse(probe);
        var root = doc.RootElement;
        Assert.IsTrue(root.GetProperty("top").GetDouble() >= -0.5 && root.GetProperty("bottom").GetDouble() <= 600.5 && root.GetProperty("left").GetDouble() >= -0.5 && root.GetProperty("right").GetDouble() <= 1280.5, $"the panel is inside the 1280 x 600 viewport ({probe})");
        Assert.IsFalse(root.GetProperty("overlap").GetBoolean(), $"the panel never covers its trigger ({probe})");
        await page.Keyboard.PressAsync("Escape");
        AssertNoClientErrors(errors, "table grid short window");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Edge: the narrowest hosts (420 / 320) keep the editor inside its box; the row falls back to a scroll only on the phone layout")]
    public async Task NarrowHosts_KeepTheEditorInsideItsBox()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        foreach (var hostWidth in new[] { 800, 420, 320 })
        {
            await page.EvaluateAsync("w => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = w + 'px'; host.style.maxWidth = w + 'px'; }", hostWidth);
            await WaitForLayoutToSettleAsync(page, "[data-testid='document-ribbon-toolbar'], [data-testid='document-ribbon-toolbar'] .tm-toolbar-more");
            var probe = await page.EvaluateAsync<string>(
                """
                () => {
                    const editor = document.querySelector('.tm-document-editor');
                    const panel = document.querySelector('.tm-document-editor__ribbon-groups');
                    return JSON.stringify({
                        layout: editor.getAttribute('data-layout'),
                        editorOverflows: editor.scrollWidth > editor.clientWidth + 1,
                        panelOverflowX: getComputedStyle(panel).overflowX,
                    });
                }
                """);
            using var doc = JsonDocument.Parse(probe);
            Assert.IsFalse(doc.RootElement.GetProperty("editorOverflows").GetBoolean(), $"host {hostWidth}: the editor does not overflow its box");
            if (doc.RootElement.GetProperty("layout").GetString() != "mobile")
            {
                Assert.AreNotEqual("auto", doc.RootElement.GetProperty("panelOverflowX").GetString(), $"host {hostWidth}: only the phone layout may scroll the row");
            }
        }

        AssertNoClientErrors(errors, "narrow hosts");
        await page.Context.CloseAsync();
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>Sizes the editor host to exactly <paramref name="width"/> and lifts the max-width the demo page puts on its ancestors.</summary>
    private static Task WidenEditorAsync(IPage page, int width)
        => page.EvaluateAsync(
            "w => { let el = document.querySelector('.tm-document-editor-host'); const host = el; while (el && el !== document.body) { el.style.maxWidth = 'none'; el = el.parentElement; } host.style.width = w + 'px'; }",
            width);

    private static void AssertNoClientErrors(List<string> errors, string context)
        => Assert.AreEqual(0, errors.Count, $"{context}: no console or page error expected, got: {string.Join(" | ", errors.Take(5))}");

    [TestMethod]
    [Description("Phase 29 (DE-RIBBON-DISABLED-REASON-ACCESSIBLE): the View tab while comparing versions - a disabled command is a Tab/arrow-reachable aria-disabled stop, its reason is the accessible description, the tooltip opens on focus and Escape dismisses it, Enter / Space run nothing")]
    public async Task ViewTab_WhileComparing_ADisabledCommandIsKeyboardReachable_WithItsReasonAsDescription_AndATooltipOnFocus()
    {
        var (page, errors) = await OpenAsync(1600, 900, touch: false);
        await DocumentEditorRedesignPhase7E2ETests.CreateTwoVersionsAsync(page);
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Draft").GetByTestId("document-version-diff-base").ClickAsync();
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Final").GetByTestId("document-version-diff-compare").ClickAsync();
        await page.GetByTestId("document-version-show-diff").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await ClickRibbonAsync(page, "document-ribbon-tab-view");

        var ruler = page.GetByTestId("document-toggle-ruler");
        await Assertions.Expect(ruler).ToBeVisibleAsync(new() { Timeout = 10_000 });
        // The idiom: aria-disabled (not the native disabled), no native title, the reason as the description.
        await Assertions.Expect(ruler).ToHaveAttributeAsync("aria-disabled", "true");
        Assert.IsNull(await ruler.GetAttributeAsync("disabled"), "a native disabled button is not in the Tab order, so its reason could not be reached");
        Assert.IsNull(await ruler.GetAttributeAsync("title"), "the native title is not the carrier of the reason");
        await Assertions.Expect(ruler).ToHaveAccessibleDescriptionAsync(new System.Text.RegularExpressions.Regex("Not available while comparing versions"));
        await Assertions.Expect(ruler).ToHaveAccessibleNameAsync("Ruler");

        // Reachable with the KEYBOARD: Tab into the command row, then the roving arrows walk the stops - the disabled command is one of them.
        await page.GetByTestId("document-ribbon-tab-view").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var reached = false;
        for (var step = 0; step < 80 && !reached; step++)
        {
            reached = await page.EvaluateAsync<bool>("() => document.activeElement?.getAttribute('data-testid') === 'document-toggle-ruler'");
            if (!reached)
            {
                await page.Keyboard.PressAsync("ArrowRight");
            }
        }

        Assert.IsTrue(reached, "the disabled Ruler command is reachable with Tab and the arrow keys");
        await Assertions.Expect(ruler).ToBeFocusedAsync();

        // The tooltip of the reason opens on keyboard focus: a visible card below the button with the label and the reason.
        var tooltip = ruler.Locator(".tm-toolbar-btn-reason");
        await Assertions.Expect(tooltip).ToContainTextAsync("Not available while comparing versions");
        var box = await tooltip.BoundingBoxAsync();
        Assert.IsTrue(box is { Width: > 60, Height: > 14 }, $"the reason tooltip is a visible card on focus ({box?.Width}x{box?.Height})");
        var buttonBox = await ruler.BoundingBoxAsync();
        Assert.IsTrue(box!.Y >= buttonBox!.Y + buttonBox.Height - 1 || box.Y + box.Height <= buttonBox.Y + 1, "the tooltip sits below the button (above it only when there is no room below) and never covers the button itself");

        // Enter and Space run nothing: the comparison stays, the ruler state does not change.
        await page.Keyboard.PressAsync("Enter");
        await page.Keyboard.PressAsync("Space");
        await page.WaitForTimeoutAsync(300);
        await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync();
        await Assertions.Expect(ruler).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(ruler).ToBeFocusedAsync();

        // Escape dismisses the tooltip without moving the focus (WCAG 1.4.13); the comparison is NOT closed by that Escape.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(ruler).ToHaveAttributeAsync("data-tm-reason-dismissed", "true");
        var dismissed = await tooltip.BoundingBoxAsync();
        Assert.IsTrue(dismissed is { Width: <= 2 }, $"the dismissed tooltip is visually hidden again ({dismissed?.Width})");
        await Assertions.Expect(ruler).ToBeFocusedAsync();

        // The other disabled commands of the tab are stops with their own description.
        foreach (var id in new[] { "document-show-blocks", "document-toggle-nonprinting" })
        {
            await Assertions.Expect(page.GetByTestId(id)).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(page.GetByTestId(id)).ToHaveAccessibleDescriptionAsync(new System.Text.RegularExpressions.Regex("Not available while comparing versions"));
        }

        AssertNoClientErrors(errors, "ribbon disabled reason");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 29: a disabled select (font family) of a read-only editor is covered by ONE focusable proxy that names the control and carries the reason; a tap on a disabled command reveals its reason")]
    public async Task ReadOnlyEditor_DisabledSelectAndTap_RevealTheReason()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 900, touch: false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]') && document.querySelector('[data-testid="document-ribbon-toolbar"]')""", 60_000);

        await page.GetByTestId("document-editor-readonly").ClickAsync();
        var proxy = page.GetByTestId("document-font-family-reason");
        await Assertions.Expect(proxy).ToBeVisibleAsync(new() { Timeout = 10_000 });
        // a stop of the toolbar's roving order: the tab stop moves with the arrows (tabindex 0 / -1), the proxy is focusable either way
        Assert.IsTrue(await proxy.GetAttributeAsync("tabindex") is "0" or "-1", "the proxy is a roving stop of the toolbar");
        await Assertions.Expect(proxy).ToHaveAccessibleDescriptionAsync(new System.Text.RegularExpressions.Regex("Read-only"));
        await proxy.FocusAsync();
        await Assertions.Expect(proxy).ToBeFocusedAsync();
        await Assertions.Expect(proxy.Locator(".tm-toolbar-btn-reason")).ToContainTextAsync("Read-only");

        var bold = page.GetByTestId("document-bold");
        await bold.ClickAsync(new() { Force = true });
        await Assertions.Expect(bold).ToHaveAttributeAsync("data-tm-reason-open", "true");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 29 review: in a read-only editor the first and the last reason stop show their tooltip INSIDE the window, a read-only group is walkable with fewer stops than controls, the header Save states its reason, and on a 390 px phone a tap reveals a reason that is not clipped by the scrolling row")]
    public async Task ReadOnlyEditor_ReasonTooltips_StayInsideTheWindow_GroupsAreOneStop_AndAPhoneTapReveals()
    {
        foreach (var (width, height, touch) in new[] { (1440, 900, false), (390, 844, true) })
        {
            var (page, errors) = await OpenAsync(width, height, touch);
            await page.GetByTestId("document-editor-readonly").ClickAsync();
            var stops = page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-btn[data-tm-reason]:visible");
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-btn[data-tm-reason]').length >= 4", 15_000);
            var count = await stops.CountAsync();
            Assert.IsTrue(count >= 2, $"{width}: a read-only ribbon has reason stops ({count})");

            foreach (var index in new[] { 0, count - 1 })
            {
                var stop = stops.Nth(index);
                if (touch)
                {
                    await stop.ScrollIntoViewIfNeededAsync();
                    await stop.TapAsync(new() { Force = true });
                    await Assertions.Expect(stop).ToHaveAttributeAsync("data-tm-reason-open", "true", new() { Timeout = 10_000 });
                }
                else
                {
                    // a keyboard focus: a key press first, so :focus-visible applies to the scripted focus after the mouse click on the read-only switch
                    await page.Keyboard.PressAsync("Shift");
                    await stop.FocusAsync();
                }

                var card = stop.Locator(".tm-toolbar-btn-reason");
                await Assertions.Expect(card).ToContainTextAsync("Read-only");
                var box = await card.BoundingBoxAsync();
                Assert.IsTrue(box is { Width: > 60 }, $"{width}/{index}: the card is a visible card ({box?.Width})");
                Assert.IsTrue(box!.X >= -0.5 && box.X + box.Width <= width + 0.5, $"{width}/{index}: the card stays inside the window ({box.X}..{box.X + box.Width} of {width})");
                var top = await page.EvaluateAsync<bool>("""
                    el => { const r = el.getBoundingClientRect(); const hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2); return !!hit && (el === hit || el.contains(hit)); }
                    """, await card.ElementHandleAsync());
                Assert.IsTrue(top, $"{width}/{index}: the card is on top (not clipped by the row's overflow)");
            }

            if (!touch)
            {
                // Hoverable (WCAG 1.4.13): the pointer can move from the control onto its card without the card closing.
                var firstId = await stops.First.GetAttributeAsync("data-testid");
                var first = page.GetByTestId(firstId!);
                await first.ScrollIntoViewIfNeededAsync();
                await page.WaitForTimeoutAsync(300);
                await first.HoverAsync();
                await page.WaitForTimeoutAsync(300);
                var cardBox = await first.Locator(".tm-toolbar-btn-reason").BoundingBoxAsync();
                Assert.IsTrue(cardBox is { Width: > 60 }, $"hover shows the card ({cardBox?.Width})");
                // straight down from the control through the gap into the card (the card's hover bridge covers the gap), then across the card
                var buttonBox = await first.BoundingBoxAsync();
                await page.Mouse.MoveAsync((float)(buttonBox!.X + buttonBox.Width / 2), (float)(cardBox!.Y + 6), new() { Steps = 8 });
                await page.Mouse.MoveAsync((float)(cardBox.X + cardBox.Width / 2), (float)(cardBox.Y + cardBox.Height / 2), new() { Steps = 4 });
                await page.WaitForTimeoutAsync(200);
                var after = await first.Locator(".tm-toolbar-btn-reason").BoundingBoxAsync();
                Assert.IsTrue(after?.Width > 60, "the card stays open while the pointer is on it");
                await page.Mouse.MoveAsync(5, 5);

                // A read-only group is ONE stop: walking the row with the arrows visits fewer stops than there are reason controls.
                await page.Keyboard.PressAsync("Shift");
                await stops.First.FocusAsync();
                var visited = new HashSet<string>();
                for (var step = 0; step < count + 5; step++)
                {
                    visited.Add(await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid') ?? document.activeElement?.className ?? ''"));
                    await page.Keyboard.PressAsync("ArrowRight");
                }

                Assert.IsTrue(visited.Count < count, $"a read-only group is one stop: {visited.Count} stops for {count} reason controls");
                var tabStops = await page.EvaluateAsync<string>("() => [...document.querySelectorAll('[data-testid=\"document-ribbon-toolbar\"] [data-tm-reason], [data-testid=\"document-ribbon-toolbar\"] [tabindex=\"0\"]')].map(e => (e.getAttribute('data-testid') || e.className) + ':' + e.getAttribute('tabindex') + (e.closest('[data-tm-toolbar-group]') ? '/' + [...document.querySelectorAll('[data-tm-toolbar-group]')].indexOf(e.closest('[data-tm-toolbar-group]')) : '')).join(', ') + ' | active=' + (document.activeElement?.getAttribute('data-testid') ?? '')");
                Assert.AreEqual(1, await page.Locator("[data-testid='document-ribbon-toolbar'] [tabindex='0']").CountAsync(), $"exactly one Tab stop for the whole row ({tabStops})");

                // The header Save (the editor's quick action) states its reason the same way.
                var save = page.GetByTestId("document-save").First;
                await Assertions.Expect(save).ToHaveAttributeAsync("aria-disabled", "true");
                Assert.IsNull(await save.GetAttributeAsync("title"), "no native title carries the reason");
                await Assertions.Expect(save).ToHaveAccessibleDescriptionAsync(new System.Text.RegularExpressions.Regex("Read-only"));
            }

            AssertNoClientErrors(errors, $"read-only reason tooltips {width}");
            await page.Context.CloseAsync();
        }
    }

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(message.Text);
            }
        };
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-toolbar"]')
            """, 60_000);
        // The layout is final (progressive layout done, the fit zoom applied, the toolbar measured) before a spec reads a box or opens a popup: a fixed 600 ms
        // let the page shift under the next step on a loaded machine (the More menu / table grid flipped above the trigger, a menu closed mid-click).
        await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'""", 60_000);
        await WaitForRibbonToSettleAsync(page);
        return (page, errors);
    }

    private static async Task SelectTextAsync(IPage page)
    {
        var point = await page.EvaluateAsync<double[]>(
            """
            () => {
                const rects = Array.from(document.querySelectorAll('[data-canvas-text-rect]'))
                    .map(node => node.getBoundingClientRect()).filter(r => r.width > 20 && r.height > 5);
                const r = rects[0];
                return [r.left + 2, r.top + r.height / 2, r.left + Math.min(r.width - 2, 80), r.top + r.height / 2];
            }
            """);
        await page.Mouse.MoveAsync((float)point[0], (float)point[1]);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync((float)point[2], (float)point[3], new MouseMoveOptions { Steps = 8 });
        await page.Mouse.UpAsync();
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-selection-collapsed') === 'false'", 10_000);
    }

    private static async Task<RibbonProbe> ReadRibbonAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>(
            """
            () => {
                const panel = document.querySelector('[data-testid="document-ribbon-panel"]');
                const bar = document.querySelector('[data-testid="document-ribbon-toolbar"]');
                const visible = el => { const r = el.getBoundingClientRect(); const s = getComputedStyle(el); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && !el.closest('.tm-toolbar-item--collapsed'); };
                const controls = Array.from(bar.querySelectorAll('.tm-toolbar-btn, .tm-document-editor__ribbon-select, .tm-toolbar-more')).filter(visible);
                const tops = controls.map(el => { const r = el.getBoundingClientRect(); return r.top + r.height / 2; });
                const buttons = Array.from(bar.querySelectorAll('.tm-toolbar-btn')).filter(visible);
                const large = buttons.filter(b => b.getAttribute('data-large') === 'true' && b.querySelector('.tm-toolbar-btn-text'));
                const labelled = buttons.filter(b => b.getAttribute('data-large') !== 'true' && b.querySelector('.tm-toolbar-btn-text'));
                const iconButtons = buttons.filter(b => !b.querySelector('.tm-toolbar-btn-text'));
                const captioned = Array.from(bar.querySelectorAll('.tm-document-editor__ribbon-group'))
                    .filter(g => { const c = getComputedStyle(g, '::after').content; return c && c !== 'none' && c !== 'normal'; });
                const dividers = Array.from(bar.querySelectorAll('.tm-toolbar-divider')).filter(d => getComputedStyle(d).visibility !== 'hidden' && d.getBoundingClientRect().width > 0);
                return JSON.stringify({
                    panelScrollWidth: panel.scrollWidth, panelClientWidth: panel.clientWidth, panelOverflowX: getComputedStyle(panel).overflowX,
                    barScrollWidth: bar.scrollWidth, barClientWidth: bar.clientWidth,
                    rowSpread: tops.length ? Math.max(...tops) - Math.min(...tops) : 0,
                    captionedGroups: captioned.length,
                    visibleDividers: dividers.length,
                    buttonHeight: buttons.length ? buttons[0].getBoundingClientRect().height : 0,
                    largeActionsWithText: large.length,
                    labelledIconButtons: labelled.length,
                    iconButtonsWithName: iconButtons.every(b => (b.getAttribute('aria-label') || '').length > 0
                        && ((b.getAttribute('title') || '').length > 0
                            // a disabled command that states its reason (phase 29) has no native title: its tooltip is the described reason
                            || (b.getAttribute('aria-disabled') === 'true' && !!b.querySelector('.tm-toolbar-btn-reason')))),
                    hasMore: !!bar.querySelector('.tm-toolbar-more'),
                    collapsedCount: bar.querySelectorAll('.tm-toolbar-item--collapsed').length,
                });
            }
            """);
        return JsonSerializer.Deserialize<RibbonProbe>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private sealed class RibbonProbe
    {
        public double PanelScrollWidth { get; set; }
        public double PanelClientWidth { get; set; }
        public string PanelOverflowX { get; set; } = string.Empty;
        public double BarScrollWidth { get; set; }
        public double BarClientWidth { get; set; }
        public double RowSpread { get; set; }
        public int CaptionedGroups { get; set; }
        public int VisibleDividers { get; set; }
        public double ButtonHeight { get; set; }
        public int LargeActionsWithText { get; set; }
        public int LabelledIconButtons { get; set; }
        public bool IconButtonsWithName { get; set; }
        public bool HasMore { get; set; }
        public int CollapsedCount { get; set; }

        public bool GroupsScroll => PanelScrollWidth > PanelClientWidth + 1;

        public bool BarScrolls => BarScrollWidth > BarClientWidth + 1;
    }
}

/// <summary>
/// Phase-4 "after" screenshots for the UX review: the ribbon at 1440, 1280 and 1024 (touch) in light and dark, the open More
/// menu, the View tab and the popup items. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-4/</c> (override the folder name with
/// <c>TM_DOCUMENT_EDITOR_BASELINE_DIR</c>).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase4CaptureE2ETests : BaselineGeneratorTestBase
{
    private static string OutputDirectory
    {
        get
        {
            var target = Environment.GetEnvironmentVariable("TM_DOCUMENT_EDITOR_BASELINE_DIR");
            var name = string.IsNullOrWhiteSpace(target) ? "phase-4" : target.Trim();
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", name);
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The ribbon (header + tabs + row) at 1440 / 1280 / 1024 touch in light and dark, every tab at 1440")]
    public async Task CaptureRibbon()
    {
        foreach (var (name, width, height, touch) in new[] { ("1920", 1920, 1000, false), ("1440", 1440, 900, false), ("1280", 1280, 800, false), ("1024", 1024, 768, true) })
        {
            var page = await OpenAsync(width, height, touch);
            foreach (var dark in new[] { false, true })
            {
                await ApplyThemeAsync(page, dark, indigo: false);
                var theme = dark ? "dark" : "light";
                await RibbonShot(page, $"ribbon-home-{theme}-{name}.png");
            }

            await page.Context.CloseAsync();
        }

        var tabs = await OpenAsync(1440, 900, false);
        foreach (var tab in new[] { "insert", "layout", "references", "review", "view" })
        {
            await tabs.GetByTestId($"document-ribbon-tab-{tab}").ClickAsync();
            await tabs.WaitForTimeoutAsync(400);
            await RibbonShot(tabs, $"ribbon-{tab}-light-1440.png");
        }

        await ApplyThemeAsync(tabs, dark: true, indigo: false);
        await tabs.GetByTestId("document-ribbon-tab-home").ClickAsync();
        await tabs.WaitForTimeoutAsync(400);
        await RibbonShot(tabs, "ribbon-home-dark-1440-after-tabs.png");
        await tabs.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The More menu open: a tablet-width host in light and dark, plus the narrow phone row")]
    public async Task CaptureMoreMenu()
    {
        foreach (var dark in new[] { false, true })
        {
            var page = await OpenAsync(1440, 900, false);
            await ApplyThemeAsync(page, dark, indigo: false);
            await page.EvaluateAsync("() => { const host = document.querySelector('.tm-document-editor-host'); host.style.width = '760px'; host.style.maxWidth = '760px'; }");
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-more') !== null", 15_000);
            await page.WaitForTimeoutAsync(500);
            await RibbonShot(page, $"ribbon-narrow-760-{(dark ? "dark" : "light")}.png");
            await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more").ClickAsync();
            await Assertions.Expect(page.Locator("[role='menu']").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(300);
            await RibbonShot(page, $"more-menu-760-{(dark ? "dark" : "light")}.png", tall: true);
            await page.Context.CloseAsync();
        }

        var wide = await OpenAsync(1440, 900, false);
        await wide.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more").ClickAsync();
        await wide.WaitForTimeoutAsync(300);
        await RibbonShot(wide, "more-menu-1440-light.png", tall: true);
        await wide.Context.CloseAsync();

        var phone = await OpenAsync(390, 844, true);
        await RibbonShot(phone, "ribbon-home-light-390.png");
        await phone.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The popup items in the new row: table grid, image menu, equation menu, style gallery")]
    public async Task CapturePopups()
    {
        var page = await OpenAsync(1440, 900, false);
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await page.GetByTestId("document-toolbar-image").ClickAsync();
        await page.WaitForTimeoutAsync(300);
        await RibbonShot(page, "popup-image-menu-1440.png", tall: true);
        await page.Keyboard.PressAsync("Escape");
        await page.GetByTestId("document-toolbar-table").ClickAsync();
        await page.WaitForTimeoutAsync(300);
        await RibbonShot(page, "popup-table-grid-1440.png", tall: true);
        await page.Context.CloseAsync();
    }

    private async Task<IPage> OpenAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-toolbar"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        return page;
    }

    /// <summary>The header, the tabs and the command row: the top of the editor, clipped to the part a reviewer judges.</summary>
    private static async Task RibbonShot(IPage page, string fileName, bool tall = false)
    {
        var host = page.GetByTestId("document-editor-host");
        await host.ScrollIntoViewIfNeededAsync();
        await page.EvaluateAsync(
            """
            () => {
                const host = document.querySelector('[data-testid="document-editor-host"]');
                window.scrollTo(0, window.scrollY + host.getBoundingClientRect().top - 8);
                for (const el of document.querySelectorAll('body *')) {
                    if (host.contains(el) || el.contains(host)) continue;
                    const position = getComputedStyle(el).position;
                    if (position === 'fixed' || position === 'sticky') el.style.visibility = 'hidden';
                }
            }
            """);
        await page.WaitForTimeoutAsync(400);
        var box = (await host.BoundingBoxAsync())!;
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, fileName),
            Type = ScreenshotType.Png,
            Clip = new Clip { X = (float)box.X, Y = (float)box.Y, Width = (float)box.Width, Height = (float)Math.Min(box.Height, tall ? 640 : 220) }
        });
    }
}
