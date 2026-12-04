using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 6 (DE-2.2 .. DE-2.5): behavioural assertions of the inspector panels - the contextual inspector (image,
/// table, find), the revision cards with their previews, the version preview strip and flow. Writes NO files; the screenshots are
/// <see cref="DocumentEditorRedesignPhase6CaptureE2ETests"/> (a gated generator).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase6E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Selecting the inline image opens the image context: no tab bar, visible wrap labels, a paragraph text as the anchor, unit suffixes; back returns the tabs")]
    public async Task ImageSelection_IsTheContextualInspector_AndBackReturnsTheTabs()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        await SelectInlineImageAsync(page);

        var panel = page.GetByTestId("document-side-panel");
        await Assertions.Expect(panel).ToHaveAttributeAsync("data-context", "image", new() { Timeout = 10_000 });
        Assert.AreEqual(0, await panel.Locator("[role='tablist']").CountAsync(), "the context replaces the tab bar");
        await Assertions.Expect(page.GetByTestId("document-side-panel-context-header").Locator("h2")).ToHaveTextAsync("Image tools");

        // The wrap tiles carry visible text.
        var tile = page.GetByTestId("document-image-inspector-wrap-square").Locator(".tm-document-image-inspector__tile-label");
        await Assertions.Expect(tile).ToBeVisibleAsync();
        var box = await tile.BoundingBoxAsync();
        Assert.IsTrue(box is { Width: > 8, Height: > 6 }, "the wrap label is rendered, not clipped screen-reader text");

        // An inline picture sits in its paragraph: it has no anchor paragraph row (phase 39; the floating picture's is asserted below, after the wrap changes).
        Assert.AreEqual(0, await page.GetByTestId("document-image-inspector-anchor-paragraph").CountAsync(), "an inline picture has no anchor paragraph row");

        // Every number has its unit.
        Assert.AreEqual("px", (await page.GetByTestId("document-image-inspector-width").Locator("xpath=following-sibling::span[contains(@class,'suffix')]").InnerTextAsync()).Trim());
        Assert.AreEqual("°", (await page.GetByTestId("document-image-inspector-rotation").Locator("xpath=following-sibling::span[contains(@class,'suffix')]").InnerTextAsync()).Trim());

        // Editing through the inspector keeps the context.
        await page.GetByTestId("document-image-inspector-wrap-tight").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-image-inspector-wrap-tight")).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
        await Assertions.Expect(panel).ToHaveAttributeAsync("data-context", "image");

        // The anchor of a FLOATING picture reads as text of the paragraph, never as a block id.
        var anchor = await page.GetByTestId("document-image-inspector-anchor-paragraph").InnerTextAsync();
        Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(anchor, "[0-9a-f]{8}-[0-9a-f]{4}|block-[0-9a-f]{6,}"), $"the anchor is no id: '{anchor}'");

        await page.GetByTestId("document-side-panel-context-back").ClickAsync();
        await Assertions.Expect(panel.Locator("[role='tablist']")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-side-panel-context-header").CountAsync(), "the context header is gone");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The image context folds a section with its chevron and keeps the control state")]
    public async Task ImageInspector_SectionsFoldWithTheChevron()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        await SelectInlineImageAsync(page);

        var toggle = page.GetByTestId("document-image-inspector-section-size-toggle");
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true", new() { Timeout = 10_000 });
        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(page.GetByTestId("document-image-inspector-width")).ToBeHiddenAsync();
        await toggle.ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-image-inspector-width")).ToBeVisibleAsync();
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A caret in a table cell opens ONE 'Table' inspector with two foldable sections, a colour picker for the background and a preset border; X closes the context")]
    public async Task TableSelection_IsOneInspector_WithColourPickerAndBorderPreset()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        var cell = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-table-cell][data-cell-id='contract-pricing-table-r1-item']");
        await page.Mouse.ClickAsync((float)cell.X, (float)cell.Y);

        // The inspector is a closed sheet at 1440 since phase 11 (a caret in a table does not open it): the reader opens it, and the table is its context.
        await OpenInspectorIfClosedAsync(page);
        var panel = page.GetByTestId("document-side-panel");
        await Assertions.Expect(panel).ToHaveAttributeAsync("data-context", "table", new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-side-panel-context-header").Locator("h2")).ToHaveTextAsync("Table");
        await Assertions.Expect(page.GetByTestId("document-table-properties-panel")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-cell-properties-panel")).ToBeVisibleAsync();
        Assert.AreEqual(0, await panel.Locator("input[type='color']").CountAsync(), "no native colour input with a made-up value");
        Assert.AreEqual(2, await page.GetByTestId("document-table-selection-properties-panel").Locator(".tm-document-inspector-form__section-toggle").CountAsync());

        await page.GetByTestId("document-table-properties-align-left").ClickAsync();
        // An edit hands the focus back to the canvas, which reports an empty selection: the context must survive it - for longer than any grace window.
        await page.WaitForTimeoutAsync(3500);
        await Assertions.Expect(panel).ToHaveAttributeAsync("data-context", "table");
        // The colour picker opens INSIDE the panel's reach (top layer): a swatch click applies and the trigger shows the hex.
        var picker = page.GetByTestId("document-table-properties-background");
        await picker.Locator(".tm-color-picker-trigger").ClickAsync();
        var dropdown = page.Locator(".tm-color-picker-dropdown:visible").First;
        await Assertions.Expect(dropdown).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var dropdownBox = await dropdown.BoundingBoxAsync();
        var viewport = page.ViewportSize!;
        Assert.IsTrue(dropdownBox is not null && dropdownBox.X >= 0 && dropdownBox.X + dropdownBox.Width <= viewport.Width + 1, "the picker popover stays in the viewport");
        await dropdown.Locator("[role='option'], .tm-color-palette-swatch, button[data-color]").First.ClickAsync();
        await Assertions.Expect(picker.Locator(".tm-color-picker-trigger-text")).Not.ToHaveTextAsync("No color", new() { Timeout = 10_000 });
        await Assertions.Expect(panel).ToHaveAttributeAsync("data-context", "table");

        await page.GetByTestId("document-table-properties-border").SelectOptionAsync("strong");
        await Assertions.Expect(page.GetByTestId("document-table-properties-border")).ToHaveValueAsync("strong");

        await page.GetByTestId("document-side-panel-context-close").ClickAsync();
        await Assertions.Expect(panel.Locator("[role='tablist']")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Find is a panel of the inspector: it opens without shifting the ribbon, shows 'Results (N)' with marked context, the replace toggle needs no Ctrl+H, a click on a result moves the canvas")]
    public async Task Find_IsAnInspectorPanel_WithoutLayoutShift_AndAResultClickScrollsTheCanvas()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        var ribbonBefore = await page.GetByTestId("document-ribbon-toolbar").BoundingBoxAsync();
        var headerBefore = await page.GetByTestId("document-header").BoundingBoxAsync();

        await page.Keyboard.PressAsync("Control+F");
        var find = page.GetByTestId("document-find-panel");
        await Assertions.Expect(find).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.Locator("[data-region='inspector'] [data-testid='document-find-panel']")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-context", "find");

        var ribbonAfter = await page.GetByTestId("document-ribbon-toolbar").BoundingBoxAsync();
        var headerAfter = await page.GetByTestId("document-header").BoundingBoxAsync();
        Assert.AreEqual(ribbonBefore!.Y, ribbonAfter!.Y, 1, "opening find must not move the ribbon");
        Assert.AreEqual(ribbonBefore.Height, ribbonAfter.Height, 1, "opening find must not resize the ribbon");
        Assert.AreEqual(headerBefore!.Height, headerAfter!.Height, 1, "opening find must not resize the header");

        await page.GetByTestId("document-find-input").FillAsync("the");
        var heading = page.GetByTestId("document-find-results-heading");
        await Assertions.Expect(heading).ToContainTextAsync("Results (", new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-find-result").First.Locator("mark")).ToBeVisibleAsync();
        var results = await page.GetByTestId("document-find-result").CountAsync();
        Assert.IsTrue(results >= 2, $"the contract has several matches for 'the' ({results})");

        // The replace field is one toggle away - no Ctrl+H.
        Assert.AreEqual(0, await page.GetByTestId("document-replace-input").CountAsync());
        await page.GetByTestId("document-find-replace-toggle").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-replace-input")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-find-replace-one")).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("tm-btn-primary"));

        // Clicking the LAST result moves the canvas to its match (the scroll position changes) and makes it the active one.
        var scrollBefore = await page.EvaluateAsync<double>("() => window.scrollY");
        await page.GetByTestId("document-find-result").Last.ClickAsync();
        await WaitForPredicateAsync(page, $$"""
            before => Math.abs(window.scrollY - Number(before)) > 40
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-search-active-index') === '{{results - 1}}'
            """, scrollBefore, 10_000);
        await Assertions.Expect(page.GetByTestId("document-find-result").Last).ToHaveAttributeAsync("aria-current", "true");

        // Closing find closes the sheet find opened (phase 11: the inspector is closed at 1440 until the reader opens it) ...
        await page.GetByTestId("document-find-close").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeHiddenAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });

        // ... and find opened over tabs the reader had open returns them.
        await OpenInspectorTabAsync(page, "comments");
        await page.Keyboard.PressAsync("Control+F");
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-context", "find", new() { Timeout = 10_000 });
        await page.GetByTestId("document-find-close").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel").Locator("[role='tablist']")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Edge cases of find: an invalid regex shows no results and no error, an empty query clears, Escape closes, a query without a hit says so")]
    public async Task Find_EdgeCases_InvalidRegexEmptyQueryAndNoHits()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+F");
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        await page.GetByTestId("document-find-regex").CheckAsync();
        await page.GetByTestId("document-find-input").FillAsync("([unclosed");
        await page.WaitForTimeoutAsync(500);
        Assert.AreEqual(0, await page.GetByTestId("document-find-result").CountAsync(), "an invalid regex matches nothing");
        Assert.AreEqual(0, await page.GetByTestId("document-find-results-heading").CountAsync());

        await page.GetByTestId("document-find-regex").UncheckAsync();
        await page.GetByTestId("document-find-input").FillAsync("zzzz-no-such-text");
        await Assertions.Expect(page.GetByTestId("document-find-count")).ToHaveTextAsync("0 results", new() { Timeout = 10_000 });

        await page.GetByTestId("document-find-clear").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-input")).ToHaveValueAsync(string.Empty);

        await page.GetByTestId("document-find-input").PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("On a phone find is a floating panel (a sheet) over the document, not an inspector context")]
    public async Task Find_OnAPhone_IsAFloatingSheet()
    {
        var page = await OpenContractAsync(390, 844, touch: true);
        await page.GetByTestId("document-header-search").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.Locator("[data-region='inspector'] [data-testid='document-find-panel']").CountAsync(), "not in the inspector");
        var box = await page.GetByTestId("document-find-panel").BoundingBoxAsync();
        Assert.IsTrue(box is not null && box.X >= -1 && box.X + box.Width <= 391, "the panel fits the 390 px viewport");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The revision cards show the inserted text in an ins, the author as an avatar with initials and a relative time")]
    public async Task Revisions_CardsShowTheInsertedText_Avatar_AndRelativeTime()
    {
        var page = await OpenAsync(RevisionsDocumentId, 1440, 900, touch: false, "/canvas-engine-host");
        await OpenInspectorTabAsync(page, "revisions");
        await Assertions.Expect(page.GetByTestId("document-revision-item").First).ToBeVisibleAsync(new() { Timeout = 15_000 });

        var insertion = page.GetByTestId("document-revision-item").Filter(new() { Has = page.Locator("ins") }).First;
        await Assertions.Expect(insertion).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var inserted = (await insertion.Locator("ins").InnerTextAsync()).Trim();
        Assert.IsTrue(inserted.Length > 0, "the card shows the text that was inserted");
        Assert.IsFalse(inserted.StartsWith('{') || inserted.StartsWith('['), "never the raw payload");

        var first = page.GetByTestId("document-revision-item").First;
        await Assertions.Expect(first.Locator(".tm-avatar-fallback, img.tm-avatar-image").First).ToBeVisibleAsync();
        var time = first.Locator("time");
        await Assertions.Expect(time).ToBeVisibleAsync();
        Assert.IsFalse(string.IsNullOrWhiteSpace(await time.GetAttributeAsync("title")), "the absolute time rides the tooltip");
        Assert.IsTrue(await page.GetByTestId("document-revision-accept-all").EvaluateAsync<bool>("el => el.classList.contains('tm-btn-primary')"), "Accept all is the primary action");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Version flow: create -> preview (strip in the doc region, visible with the panel closed) -> restore with an inline confirmation")]
    public async Task Versions_CreatePreviewRestore_ThroughTheDocRegionStrip()
    {
        var page = await OpenAsync(HistoryDocumentId, 1440, 900, touch: false, "/document-editor");
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-open-versions");
        await Assertions.Expect(page.GetByTestId("document-version-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        var create = page.GetByTestId("document-version-create-open");
        Assert.IsTrue(await create.EvaluateAsync<bool>("el => el.classList.contains('tm-btn-primary')"), "Create version is primary");
        await create.ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-version-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        // Enter in the label field submits the form.
        await page.GetByTestId("document-version-label").FillAsync("Phase six");
        await page.GetByTestId("document-version-label").PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("document-version-dialog")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        var item = page.GetByTestId("document-version-item").First;
        await Assertions.Expect(item).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-version-preview-state").CountAsync(), "no preview before one is chosen");
        Assert.AreEqual(0, await page.Locator(".tm-document-version-panel__badge").CountAsync());

        await item.ClickAsync();
        var strip = page.Locator("[data-region='doc'] [data-testid='document-doc-banners'] [data-testid='document-version-preview-state']");
        await Assertions.Expect(strip).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(strip).ToContainTextAsync("Phase six");
        await Assertions.Expect(page.Locator(".tm-document-version-panel__badge")).ToHaveTextAsync("Current preview");

        // The strip belongs to the document: it stays with the inspector closed.
        await page.GetByTestId("document-side-panel-close").ClickAsync();
        await Assertions.Expect(strip).ToBeVisibleAsync();

        await page.GetByTestId("document-version-restore").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-version-restore-confirm")).ToBeVisibleAsync();
        // The pressed button left the DOM: the focus is handed to the confirm button, and back to Restore on Cancel.
        await Assertions.Expect(page.GetByTestId("document-version-restore-confirm-button")).ToBeFocusedAsync(new() { Timeout = 5_000 });
        await page.GetByTestId("document-version-restore-cancel").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-version-restore")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-version-restore")).ToBeFocusedAsync(new() { Timeout = 5_000 });

        await page.GetByTestId("document-version-restore").ClickAsync();
        await page.GetByTestId("document-version-restore-confirm-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-version-preview-state")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The review summary is ONE row above the canvas in the doc region and its buttons open the panels")]
    public async Task ReviewSummary_IsOneRowInTheDocRegion()
    {
        var page = await OpenAsync(RevisionsDocumentId, 1440, 900, touch: false, "/canvas-engine-host");
        var summary = page.Locator("[data-region='doc'] [data-testid='document-review-summary']");
        await Assertions.Expect(summary).ToBeVisibleAsync(new() { Timeout = 15_000 });
        var box = await summary.BoundingBoxAsync();
        Assert.IsTrue(box is { Height: < 90 }, $"a single-row strip ({box?.Height}px)");
        await page.GetByTestId("document-review-summary-revisions").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-revision-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The text tabs scroll sideways instead of wrapping; a tab activated from CODE (the review summary buttons) is scrolled inside the row and the overflow cue is published")]
    public async Task TextTabs_ActivatedFromCode_AreScrolledIntoTheRow_AndTheOverflowIsCued()
    {
        var page = await OpenAsync(RevisionsDocumentId, 1440, 900, touch: false, "/canvas-engine-host");
        await Assertions.Expect(page.GetByTestId("document-review-summary")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        // The sheet is closed at 1440 (phase 11): the review summary buttons below open it - that IS "activated from code".
        var tablist = page.GetByTestId("document-side-panel").Locator("[role='tablist']");

        async Task AssertActiveTabInsideTheRowAsync(string what)
        {
            await page.WaitForTimeoutAsync(400);
            var geometry = await tablist.EvaluateAsync<double[]>(
                """
                list => {
                    const tab = list.querySelector('[role="tab"][aria-selected="true"]').getBoundingClientRect();
                    const row = list.getBoundingClientRect();
                    return [tab.left - row.left, row.right - tab.right, list.scrollWidth - list.clientWidth];
                }
                """);
            Assert.IsTrue(geometry[0] >= -1 && geometry[1] >= -1, $"{what}: the active tab is inside the scroller (left gap {geometry[0]:0.#}, right gap {geometry[1]:0.#})");
            if (geometry[2] > 1)
            {
                var start = await tablist.GetAttributeAsync("data-overflow-start");
                var end = await tablist.GetAttributeAsync("data-overflow-end");
                Assert.IsTrue(start == "true" || end == "true", $"{what}: the row overflows by {geometry[2]:0.#}px and says so (start={start}, end={end})");
            }
        }

        await page.GetByTestId("document-review-summary-revisions").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-revision-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await AssertActiveTabInsideTheRowAsync("Revisions");

        // The open sheet overlays the review summary (phase 11): close it, then the summary opens the next tab from code.
        await page.GetByTestId("document-side-panel-close").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-review-summary-comments").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel-tab-comments")).ToHaveAttributeAsync("aria-selected", "true", new() { Timeout = 10_000 });
        await AssertActiveTabInsideTheRowAsync("Comments");
        await page.Context.CloseAsync();

        // The farthest tab: Versions, opened from the ribbon (a document that has a history provider).
        page = await OpenAsync(HistoryDocumentId, 1440, 900, touch: false, "/document-editor");
        tablist = page.GetByTestId("document-side-panel").Locator("[role='tablist']");
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-open-versions");
        await Assertions.Expect(page.GetByTestId("document-version-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await AssertActiveTabInsideTheRowAsync("Versions");
        await page.Context.CloseAsync();
    }

    // ─── Phase 17 (DE-2.3): the page of a result, the sticky Replace footer, the tablet find sheet ────────────────────────────

    [TestMethod]
    [Description("Phase 17: every result card names the page of its match, and 'go to result' lands the match on exactly that page - first and last result, flowing and bounded frame")]
    public async Task Find_ResultCards_NameThePageOfTheirMatch_AndGoToResultLandsOnThatPage()
    {
        foreach (var bounded in new[] { false, true })
        {
            var context = await CreateContextAsync(ContextOptions(1440, 900, touch: false));
            var page = await context.NewPageAsync();
            var url = bounded
                ? BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}")
                : FlowingDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}");
            await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
            await WaitForPredicateAsync(page, """
                () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                    && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                    && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                """, 60_000);
            await page.WaitForTimeoutAsync(400);
            var mode = bounded ? "bounded" : "flowing";

            await page.GetByTestId("document-canvas-engine-host").ClickAsync();
            await page.Keyboard.PressAsync("Control+F");
            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-find-input").FillAsync("the");
            await Assertions.Expect(page.GetByTestId("document-find-result-page").First).ToBeVisibleAsync(new() { Timeout = 10_000 });

            // The page count comes from the engine, never from a constant.
            var totalPages = int.Parse((await page.GetByTestId("document-canvas-engine-root").GetAttributeAsync("data-canvas-page-count"))!);
            var cards = page.GetByTestId("document-find-result");
            var count = await cards.CountAsync();
            var pages = new List<int>();
            for (var index = 0; index < count; index++)
            {
                var pageText = await cards.Nth(index).GetByTestId("document-find-result-page").InnerTextAsync();
                pages.Add(int.Parse(pageText.Replace("Page", string.Empty).Trim()));
            }

            Assert.IsTrue(pages.All(number => number >= 1 && number <= totalPages), $"{mode}: every card names a real page (pages {string.Join(",", pages)} of {totalPages})");
            CollectionAssert.AreEqual(pages.OrderBy(number => number).ToList(), pages, $"{mode}: the results run in document order, so the pages never go back");
            Assert.AreEqual(1, pages.First(), $"{mode}: the first match of 'the' is on page 1");
            Assert.IsTrue(pages.Distinct().Count() >= 2, $"{mode}: the contract spans pages ({string.Join(",", pages)})");

            // The first and the last card: go to result, then the active highlight sits on the page the card named.
            foreach (var index in new[] { 0, count - 1 })
            {
                await cards.Nth(index).ClickAsync();
                await WaitForPredicateAsync(page, $$"""
                    () => {
                        const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                        const active = root?.querySelector('[data-canvas-search-highlight="active"]');
                        const pageIndex = active?.closest('[data-testid="document-canvas-page"]')?.getAttribute('data-page-index');
                        return root?.getAttribute('data-canvas-search-active-index') === '{{index}}' && pageIndex === '{{pages[index] - 1}}';
                    }
                    """, 15_000);
            }

            await context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Phase 17: the find sheet of a tablet (820 px) is the inspector's ONE side sheet - the find panel keeps its test id, nothing floats, and it carries pages and the sticky Replace")]
    public async Task Find_At820_IsTheOneSideSheet()
    {
        var page = await OpenContractAsync(820, 1180, touch: true);
        Assert.AreEqual("tablet", await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-layout"), "820 px is a tablet layout");

        await page.GetByTestId("document-header-search").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-context", "find");
        Assert.AreEqual(1, await page.Locator("[data-region='inspector'] [data-testid='document-find-panel']").CountAsync(), "the find panel is the inspector's context");
        Assert.AreEqual(0, await page.GetByTestId("document-find-floating").CountAsync(), "no floating find panel on a tablet");
        Assert.AreEqual(1, await page.Locator(".tm-overlay-panel-sheet, [data-testid='document-side-panel']").CountAsync(), "one sheet, not two");

        var box = await page.GetByTestId("document-find-panel").BoundingBoxAsync();
        Assert.IsTrue(box is not null && box.X >= -1 && box.X + box.Width <= 821, "the sheet fits the 820 px viewport");

        await page.GetByTestId("document-find-input").FillAsync("the");
        await Assertions.Expect(page.GetByTestId("document-find-result-page").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-find-replace-toggle").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-replace-input")).ToBeVisibleAsync();

        // Closing it returns the sheet to the document.
        await page.GetByTestId("document-find-close").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 17: Replace is a sticky footer - with a long result list scrolled to the top, to the middle and to the end, the Replace field and both buttons stay inside the scroller (desktop dock, tablet sheet, phone sheet)")]
    public async Task Find_ReplaceFooter_StaysVisibleWhileAThirtyResultListScrolls()
    {
        foreach (var (name, width, height, touch, opener, bounded) in new[]
        {
            ("1440", 1440, 900, false, "ctrl-f", false),
            ("1440 bounded", 1440, 1000, false, "ctrl-f", true),
            ("820 bounded", 820, 1180, true, "header-search", true),
            ("820", 820, 1180, true, "header-search", false),
            ("390", 390, 844, true, "header-search", false),
        })
        {
            var page = bounded ? await OpenContractBoundedAsync(width, height, touch) : await OpenContractAsync(width, height, touch);
            if (opener == "ctrl-f")
            {
                await page.GetByTestId("document-canvas-engine-host").ClickAsync();
                await page.Keyboard.PressAsync("Control+F");
            }
            else
            {
                await page.GetByTestId("document-header-search").ClickAsync();
            }

            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-find-replace-toggle").ClickAsync();
            // A single letter matches everywhere: far more than thirty cards.
            await page.GetByTestId("document-find-input").FillAsync("e");
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-find-result\"]').length >= 30", 15_000);
            var cardCount = await page.GetByTestId("document-find-result").CountAsync();
            Assert.IsTrue(cardCount >= 30, $"{name}: {cardCount} cards");

            // ONE script measures the footer against the scroller it sticks in, at three scroll positions.
            var measure = """
                position => {
                    const footer = document.querySelector('[data-testid="document-find-footer"]');
                    let scroller = footer.parentElement;
                    while (scroller && !(scroller.scrollHeight > scroller.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(scroller).overflowY))) {
                        scroller = scroller.parentElement;
                    }
                    if (!scroller) { return { error: 'no scroller' }; }
                    const max = scroller.scrollHeight - scroller.clientHeight;
                    scroller.scrollTop = position === 'top' ? 0 : position === 'middle' ? max / 2 : max;
                    const view = scroller.getBoundingClientRect();
                    const rect = footer.getBoundingClientRect();
                    const input = document.querySelector('[data-testid="document-replace-input"]').getBoundingClientRect();
                    const buttons = ['document-find-replace-one', 'document-find-replace-all'].map(id => document.querySelector(`[data-testid="${id}"]`).getBoundingClientRect());
                    const inside = r => r.top >= view.top - 1 && r.bottom <= view.bottom + 1 && r.height > 0;
                    return {
                        scrollable: max > 0,
                        // the flush bottom edge: how far the footer's bottom is above the scroller's bottom (0 = it sits ON the edge)
                        gap: view.bottom - rect.bottom,
                        // how much of the scroller the footer takes (the expanded footer must leave the results most of the frame)
                        ratio: rect.height / scroller.clientHeight,
                        footerInside: inside(rect),
                        inputInside: inside(input),
                        buttonsInside: buttons.every(inside),
                        position: getComputedStyle(footer).position,
                    };
                }
                """;
            foreach (var position in new[] { "top", "middle", "end" })
            {
                var result = await page.EvaluateAsync<System.Text.Json.JsonElement>(measure, position);
                Assert.IsFalse(result.TryGetProperty("error", out _), $"{name}/{position}: the results list scrolls");
                Assert.IsTrue(result.GetProperty("scrollable").GetBoolean(), $"{name}/{position}: there is something to scroll");
                Assert.AreEqual("sticky", result.GetProperty("position").GetString(), $"{name}/{position}: the footer is sticky");
                Assert.IsTrue(result.GetProperty("footerInside").GetBoolean(), $"{name}/{position}: the footer is inside the scroller");
                if (position == "end")
                {
                    Assert.IsTrue(result.GetProperty("gap").GetDouble() <= 1.0, $"{name}/end: the footer sits on the bottom edge of the scroller (gap {result.GetProperty("gap").GetDouble():0.#}px)");
                }

                if (name == "1440 bounded")
                {
                    Assert.IsTrue(result.GetProperty("ratio").GetDouble() <= 0.4, $"{name}/{position}: the expanded footer takes at most 40 % of the scroller (took {result.GetProperty("ratio").GetDouble():P0})");
                }

                Assert.IsTrue(result.GetProperty("inputInside").GetBoolean(), $"{name}/{position}: the Replace field is visible");
                Assert.IsTrue(result.GetProperty("buttonsInside").GetBoolean(), $"{name}/{position}: Replace and Replace all are visible");
            }

            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Phase 17 (UX): the FOLDED find panel shows at least one whole result card above the footer on open - the desktop dock (1440 bounded) and the tablet sheet (820 bounded)")]
    public async Task Find_OnOpen_ShowsAResultCard_AboveTheFooter()
    {
        foreach (var (name, width, height, touch, opener) in new[] { ("1440", 1440, 1000, false, "ctrl-f"), ("820", 820, 1180, true, "header-search") })
        {
            var page = await OpenContractBoundedAsync(width, height, touch);
            if (opener == "ctrl-f")
            {
                await page.GetByTestId("document-canvas-engine-host").ClickAsync();
                await page.Keyboard.PressAsync("Control+F");
            }
            else
            {
                await page.GetByTestId("document-header-search").ClickAsync();
            }

            await page.GetByTestId("document-find-input").FillAsync("the");
            await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(300);
            var whole = await page.EvaluateAsync<int>("""
                () => {
                    const footer = document.querySelector('[data-testid="document-find-footer"]').getBoundingClientRect();
                    let scroller = document.querySelector('[data-testid="document-find-footer"]').parentElement;
                    while (scroller && !(scroller.scrollHeight > scroller.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(scroller).overflowY))) { scroller = scroller.parentElement; }
                    const view = scroller.getBoundingClientRect();
                    return [...document.querySelectorAll('[data-testid="document-find-result"]')].filter(card => {
                        const r = card.getBoundingClientRect();
                        return r.top >= view.top - 1 && r.bottom <= Math.min(view.bottom, footer.top) + 1 && r.height > 0;
                    }).length;
                }
                """);
            Assert.IsTrue(whole >= 1, $"{name}: at least one whole result card is visible on open without scrolling (saw {whole})");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Phase 17: a result the keyboard focus scrolls into view stops ABOVE the sticky Replace footer, never under it")]
    public async Task Find_TabbedResult_IsNotCoveredByTheStickyFooter()
    {
        var page = await OpenContractBoundedAsync(1440, 1000, touch: false);
        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+F");
        await page.GetByTestId("document-find-replace-toggle").ClickAsync();
        await page.GetByTestId("document-find-input").FillAsync("e");
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-find-result\"]').length >= 30", 15_000);
        await page.GetByTestId("document-find-input").FocusAsync();

        var covered = new List<string>();
        for (var step = 0; step < 40; step++)
        {
            await page.Keyboard.PressAsync("Tab");
            var state = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const el = document.activeElement;
                    if (el?.getAttribute('data-testid') !== 'document-find-result') { return { result: false }; }
                    const footer = document.querySelector('[data-testid="document-find-footer"]').getBoundingClientRect();
                    const r = el.getBoundingClientRect();
                    return { result: true, overlap: Math.max(0, Math.min(r.bottom, footer.bottom) - Math.max(r.top, footer.top)), index: el.querySelector('.tm-document-find-panel__result-index')?.textContent };
                }
                """);
            if (state.GetProperty("result").GetBoolean() && state.GetProperty("overlap").GetDouble() > 1)
            {
                covered.Add($"#{state.GetProperty("index").GetString()} ({state.GetProperty("overlap").GetDouble():0}px)");
            }
        }

        Assert.AreEqual(0, covered.Count, $"focused results hidden under the footer: {string.Join(", ", covered)}");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 17 (UX): data-short-frame follows the scroller's height (under 16rem) and a short frame's Replace footer scrolls with the content instead of covering the panel")]
    public async Task Find_ReplaceFooter_IsNotSticky_InAVeryShortFrame()
    {
        var sawShort = false;
        var sizes = new List<string>();
        foreach (var height in new[] { 820, 740, 680, 620 })
        {
            var page = await OpenContractBoundedAsync(1440, height, touch: false);
            await page.GetByTestId("document-header-search").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-find-input").FillAsync("the");
            await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(500);

            var measured = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const panel = document.querySelector('[data-testid="document-find-panel"]');
                    let scroller = panel.parentElement;
                    while (scroller && !/(auto|scroll)/.test(getComputedStyle(scroller).overflowY)) { scroller = scroller.parentElement; }
                    return { height: scroller.clientHeight, attribute: panel.getAttribute('data-short-frame'), position: getComputedStyle(document.querySelector('[data-testid="document-find-footer"]')).position };
                }
                """);
            var scrollerHeight = measured.GetProperty("height").GetDouble();
            sizes.Add($"{height}px viewport -> scroller {scrollerHeight:0}px");
            if (scrollerHeight < 1)
            {
                // The frame has collapsed altogether (a screen this low leaves the editor no room): nothing is measurable, nothing is asserted.
                await page.Context.CloseAsync();
                continue;
            }

            var expectShort = scrollerHeight < 256;
            Assert.AreEqual(expectShort ? "true" : "false", measured.GetProperty("attribute").GetString(), $"{height}: data-short-frame follows the scroller ({scrollerHeight:0}px)");
            Assert.AreEqual(expectShort ? "static" : "sticky", measured.GetProperty("position").GetString(), $"{height}: a short frame's footer scrolls, a tall one sticks ({scrollerHeight:0}px)");
            sawShort |= expectShort;
            await page.Context.CloseAsync();
        }

        Assert.IsTrue(sawShort, $"one of the frames was short ({string.Join("; ", sizes)})");
    }

    [TestMethod]
    [Description("Phase 17 (UX): the page of a card is a trailing column on a wide panel (right of the sentence), the match mark does not split the word, the header Search button is a toggle (aria-pressed), the result focus ring is an inset outline distinct from the active card")]
    public async Task Find_ResultCards_TrailingPage_NoSplitMark_PressedSearch_AndAnInsetFocusRing()
    {
        var page = await OpenContractBoundedAsync(1440, 1000, touch: false);
        var search = page.GetByTestId("document-header-search");
        await Assertions.Expect(search).ToHaveAttributeAsync("aria-pressed", "false");
        await search.ClickAsync();
        await Assertions.Expect(search).ToHaveAttributeAsync("aria-pressed", "true", new() { Timeout = 10_000 });
        await page.GetByTestId("document-find-input").FillAsync("the");
        await Assertions.Expect(page.GetByTestId("document-find-result-page").First).ToBeVisibleAsync(new() { Timeout = 10_000 });

        var first = page.GetByTestId("document-find-result").First;
        var text = await first.Locator(".tm-document-find-panel__result-text").BoundingBoxAsync();
        var pageBox = await first.GetByTestId("document-find-result-page").BoundingBoxAsync();
        Assert.IsTrue(pageBox!.X >= text!.X + text.Width - 1, $"the page is right of the sentence (page x {pageBox.X:0}, sentence right edge {text.X + text.Width:0})");
        Assert.IsTrue(pageBox.Y < text.Y + text.Height, "on the sentence's row, not under it");

        Assert.AreEqual("0px", await first.Locator("mark").First.EvaluateAsync<string>("el => getComputedStyle(el).paddingInlineStart"), "the mark adds no gap inside a word");

        // Tab from the field into the results: the focused card has a solid INSIDE outline; the active card is only tinted.
        await page.GetByTestId("document-find-input").FocusAsync();
        for (var step = 0; step < 12; step++)
        {
            await page.Keyboard.PressAsync("Tab");
            var testId = await page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-testid') ?? null");
            if (testId == "document-find-result")
            {
                break;
            }
        }

        var ring = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            () => {
                const el = document.activeElement; const cs = getComputedStyle(el);
                return { testId: el.getAttribute('data-testid'), style: cs.outlineStyle, width: parseFloat(cs.outlineWidth), offset: parseFloat(cs.outlineOffset), active: el.getAttribute('aria-current') === 'true' };
            }
            """);
        Assert.AreEqual("document-find-result", ring.GetProperty("testId").GetString(), "Tab reaches the first result");
        Assert.AreEqual("solid", ring.GetProperty("style").GetString());
        Assert.IsTrue(ring.GetProperty("offset").GetDouble() < 0, "the ring is drawn inside the card, so the scroller never clips it");
        Assert.IsTrue(ring.GetProperty("width").GetDouble() >= 2);

        await search.ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(search).ToHaveAttributeAsync("aria-pressed", "false");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 17: the tablet find sheet is the same inspector sheet as every other tab (phase 8 / 13 design: a card parked inside the document region), it names the context in its header and never reaches beyond the document region")]
    public async Task Find_At820_Sheet_StaysInsideTheDocumentRegion_AndNamesItsContext()
    {
        var page = await OpenContractBoundedAsync(820, 1180, touch: true);
        await page.GetByTestId("document-header-search").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-side-panel-context-header").Locator("h2")).ToHaveTextAsync("Find and replace");

        var sheet = await page.GetByTestId("document-side-panel").BoundingBoxAsync();
        var region = await page.Locator("[data-region='doc']").First.BoundingBoxAsync();
        var status = await page.GetByTestId("document-status-bar").BoundingBoxAsync();
        Assert.IsTrue(sheet!.X >= region!.X - 1 && sheet.X + sheet.Width <= region.X + region.Width + 1, "the sheet is inside the document region horizontally");
        Assert.IsTrue(sheet.Y + sheet.Height <= status!.Y + 1, "the sheet ends above the status bar");
        Assert.IsTrue(sheet.Height >= 250, $"the sheet has room for results ({sheet.Height:0} px)");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 17: the keyboard of find - Enter / Shift+Enter and F3 / Shift+F3 step through the results while the focus stays in the find field, and the Tab order is field, results, Replace")]
    public async Task Find_Keyboard_StepsWithEnterAndF3_KeepsTheFocus_AndTabsFindResultsReplace()
    {
        var page = await OpenContractAsync(1440, 900, touch: false);
        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+F");
        await page.GetByTestId("document-find-replace-toggle").ClickAsync();
        await page.GetByTestId("document-find-input").FillAsync("the");
        await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var count = page.GetByTestId("document-find-count");
        var total = await page.GetByTestId("document-find-result").CountAsync();
        await Assertions.Expect(count).ToHaveTextAsync($"1 of {total}");

        async Task<string?> FocusedTestIdAsync()
            => await page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-testid') ?? null");

        await page.GetByTestId("document-find-input").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(count).ToHaveTextAsync($"2 of {total}");
        Assert.AreEqual("document-find-input", await FocusedTestIdAsync(), "Enter keeps the focus in the find field");
        await page.Keyboard.PressAsync("Shift+Enter");
        await Assertions.Expect(count).ToHaveTextAsync($"1 of {total}");
        Assert.AreEqual("document-find-input", await FocusedTestIdAsync());

        await page.Keyboard.PressAsync("F3");
        await Assertions.Expect(count).ToHaveTextAsync($"2 of {total}");
        Assert.AreEqual("document-find-input", await FocusedTestIdAsync(), "F3 keeps the focus in the find field");
        await page.Keyboard.PressAsync("Shift+F3");
        await Assertions.Expect(count).ToHaveTextAsync($"1 of {total}");

        // Tab order: the field, then the results, then the Replace footer.
        await page.GetByTestId("document-find-input").FocusAsync();
        var seen = new List<string>();
        for (var step = 0; step < 200 && !seen.Contains("document-replace-input"); step++)
        {
            await page.Keyboard.PressAsync("Tab");
            seen.Add(await FocusedTestIdAsync() ?? string.Empty);
        }

        var firstResult = seen.IndexOf("document-find-result");
        var lastResult = seen.LastIndexOf("document-find-result");
        var toggle = seen.IndexOf("document-find-replace-toggle");
        var replace = seen.IndexOf("document-replace-input");
        Assert.IsTrue(firstResult >= 0 && lastResult > firstResult && toggle > lastResult && replace > toggle,
            $"the Tab order is field, results, then the Replace footer ({string.Join(" > ", seen.Distinct())})");
        await page.Context.CloseAsync();
    }

    private static async Task OpenInspectorIfClosedAsync(IPage page)
    {
        if (await page.GetByTestId("document-side-panel").CountAsync() == 0)
        {
            await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
        }

        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
    }

    private async Task<IPage> OpenContractBoundedAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(400);
        return page;
    }

    private async Task<IPage> OpenContractAsync(int width, int height, bool touch)
        => await OpenAsync(ContractDocumentId, width, height, touch, "/document-editor");

    private async Task<IPage> OpenAsync(string documentId, int width, int height, bool touch, string route)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        var url = route == "/document-editor" && documentId == ContractDocumentId
            ? $"{BaseUrl}{route}?bounded=false&documentId={documentId}"
            : OpenUrl(BaseUrl, documentId, route);
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(400);
        return page;
    }

    private static async Task SelectInlineImageAsync(IPage page)
    {
        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id='contract-inline-image']");
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await WaitForPredicateAsync(page, """
            () => {
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                return root?.getAttribute('data-canvas-object-selected') === 'true'
                    && root?.getAttribute('data-canvas-object-id') === 'contract-inline-image';
            }
            """, 10_000);
        await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
    }
}
