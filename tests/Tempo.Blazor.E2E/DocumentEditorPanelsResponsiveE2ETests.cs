using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 8 (DE-2.7 + the phone parts of DE-1.1 / DE-1.2). A phone (390 and 320, touch) shows viewing plus light edits
/// (decision G2): every panel is a sheet that opens and closes, nothing scrolls sideways, the canvas selection survives a sheet, and the read ->
/// find -> comment -> accept -> format -> save flow works from the action bar and the sheets. A tablet (1180 and 1024, touch) has ONE side sheet that
/// overlays the document, and every touch target is at least 44 px. The screenshots are
/// <see cref="DocumentEditorRedesignPhase8CaptureE2ETests"/> (a gated generator); this class writes no files.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[TestCategory("DocumentEditor:ResponsiveShell")]
[DoNotParallelize]
public sealed class DocumentEditorPanelsResponsiveE2ETests : WasmTestBase
{
    private const double TouchTarget = 44;

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private static readonly (string Name, int Width, int Height)[] PhoneViewports = [("390", 390, 844), ("320", 320, 640)];

    [TestMethod]
    [Description("A phone opens and closes every panel as a sheet - comments, revisions, versions, outline, pages, properties and find - with no horizontal scroll")]
    public async Task Phone_EveryPanel_OpensAndClosesAsASheet_WithoutHorizontalScroll()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
            Assert.AreEqual("mobile", await LayoutAsync(page), $"{name}: a phone container");
            Assert.AreEqual(0, await page.GetByTestId("document-side-panel").CountAsync(), $"{name}: nothing hides the page until the reader asks");
            await AssertNoHorizontalScrollAsync(page, $"{name} idle");

            foreach (var tab in new[] { "comments", "revisions", "versions", "outline", "pages", "properties" })
            {
                await OpenInspectorTabAsync(page, tab);
                await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-active-tab", tab);
                var box = await page.GetByTestId("document-inspector-sheet").BoundingBoxAsync()
                    ?? await page.Locator(".tm-overlay-panel-sheet .tm-drawer__panel").First.BoundingBoxAsync();
                Assert.IsNotNull(box, $"{name}/{tab}: the sheet is measurable");
                Assert.IsTrue(box.X >= -0.5 && box.X + box.Width <= width + 0.5, $"{name}/{tab}: the sheet fits the viewport width ({box.X}, {box.Width})");
                await AssertNoHorizontalScrollAsync(page, $"{name}/{tab}");
                await CloseSheetAsync(page);
                Assert.AreEqual(0, await page.GetByTestId("document-side-panel").CountAsync(), $"{name}/{tab}: the sheet closed");
            }

            await page.GetByTestId("document-header-search").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await AssertNoHorizontalScrollAsync(page, $"{name}/find");
            await CloseSheetAsync(page);
            Assert.AreEqual(0, await page.GetByTestId("document-find-panel").CountAsync(), $"{name}/find: the sheet closed");

            await AssertNoHorizontalScrollAsync(page, $"{name} after the sheets");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Only one sheet at a time on a phone: opening find closes the inspector sheet and opening the inspector closes find")]
    public async Task Phone_OneSheetAtATime()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 390, 844, touch: true);

        await OpenInspectorTabAsync(page, "revisions");
        await CloseSheetAsync(page);
        await page.GetByTestId("document-header-search").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await CloseSheetAsync(page);

        await page.GetByTestId("document-mobile-comments").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-find-panel").CountAsync(), "the inspector sheet and find never stack");
        Assert.AreEqual(1, await page.Locator(".tm-overlay-panel-sheet").CountAsync(), "exactly one sheet is in the DOM");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The selection in the canvas survives opening and closing a sheet")]
    public async Task Phone_CanvasSelection_SurvivesAClosedSheet()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 390, 844, touch: true);
        var text = page.Locator("[data-canvas-text-rect]").First;
        await text.ScrollIntoViewIfNeededAsync();
        var box = await text.BoundingBoxAsync();
        Assert.IsNotNull(box);
        await page.Mouse.ClickAsync((float)(box.X + Math.Min(box.Width / 2, 40)), (float)(box.Y + box.Height / 2));
        var before = await ReadSelectionAsync(page);
        Assert.IsFalse(string.IsNullOrEmpty(before.Block), "the caret is in a block");

        await OpenInspectorTabAsync(page, "comments");
        await CloseSheetAsync(page);
        var after = await ReadSelectionAsync(page);

        Assert.AreEqual(before.Block, after.Block, "the same block keeps the caret");
        Assert.AreEqual(before.Offset, after.Offset, "the same offset keeps the caret");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The phone flow of decision G2: read, find, comment, accept a revision, format B/I/U, save - from the action bar and the sheets")]
    public async Task Phone_G2Flow_ReadFindCommentAcceptFormatSave()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            // The canvas-engine host page is the one whose demo provider accepts replies and revision decisions.
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true, route: "/canvas-engine-host");

            // find
            await page.GetByTestId("document-header-search").ClickAsync();
            await page.GetByTestId("document-find-input").FillAsync("clause");
            await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await CloseSheetAsync(page);

            // comment: the Comments tile opens the comments sheet; a reply is written and submitted
            await page.GetByTestId("document-mobile-comments").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-side-panel-tab-comments")).ToHaveAttributeAsync("aria-selected", "true", new() { Timeout = 10_000 });
            var reply = $"phone reply {name}";
            var entriesBefore = await page.GetByTestId("document-comment-entry").CountAsync();
            await page.GetByTestId("document-comment-reply-input").First.FillAsync(reply);
            await page.GetByTestId("document-comment-reply-submit").First.ClickAsync();
            await WaitForPredicateAsync(page, "count => document.querySelectorAll('[data-testid=\"document-comment-entry\"]').length > count", entriesBefore, 10_000);

            // accept a revision
            await page.GetByTestId("document-side-panel-tab-revisions").ClickAsync();
            var badge = page.GetByTestId("document-side-panel-tab-revisions").Locator(".tm-document-side-panel__badge");
            var pending = int.Parse(await badge.TextContentAsync() ?? "0");
            Assert.IsTrue(pending >= 1, $"{name}: the document has pending revisions");
            await page.GetByTestId("document-revision-accept").First.ClickAsync();
            await Assertions.Expect(badge).ToHaveTextAsync((pending - 1).ToString(), new() { Timeout = 10_000 });
            await CloseSheetAsync(page);

            // B / I / U on a selection: the phone ribbon's primary row
            var text = page.Locator("[data-canvas-text-rect]").First;
            await text.ScrollIntoViewIfNeededAsync();
            var box = await text.BoundingBoxAsync();
            Assert.IsNotNull(box);
            await page.Mouse.DblClickAsync((float)(box.X + Math.Min(box.Width / 2, 30)), (float)(box.Y + box.Height / 2));
            foreach (var command in new[] { "document-bold", "document-italic", "document-underline" })
            {
                var button = page.Locator($"button[data-testid='{command}']:visible");
                await Assertions.Expect(button.First).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await button.First.ClickAsync();
            }

            // save: the primary tile of the action bar, once
            Assert.AreEqual(1, await page.GetByTestId("document-save").CountAsync(), $"{name}: exactly one Save");
            await page.GetByTestId("document-save").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-header-status")).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15_000 });

            await AssertNoHorizontalScrollAsync(page, $"{name} G2 flow");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The action bar: Comments with the review count, Print preview, the primary Save, More with the rest; it hides on a tablet")]
    public async Task Phone_ActionBar_HasCommentsPrintSaveMore_AndTheBadge()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
            var tiles = await page.Locator("[data-testid='document-mobile-action-bar'] .tm-mobile-action-bar__action").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-action-id'))");
            CollectionAssert.AreEqual(new[] { "comments", "print-preview", "save" }, tiles, $"{name}: the three tiles");
            await Assertions.Expect(page.Locator("[data-action-id='comments'] .tm-mobile-action-bar__badge")).ToBeVisibleAsync();
            Assert.AreEqual(0, await page.GetByTestId("document-review-summary").CountAsync(), $"{name}: the summary banner is the badge now");

            // The bar sits at the bottom of the editor's container and never covers what is above it (the last tile is reachable).
            foreach (var tile in await page.Locator("[data-testid='document-mobile-action-bar'] .tm-mobile-action-bar__action, [data-testid='document-mobile-action-bar'] .tm-mobile-action-bar__more").AllAsync())
            {
                await AssertTouchTargetAsync(tile, $"{name}: action bar tile");
            }

            await page.Locator("[data-testid='document-mobile-action-bar'] .tm-mobile-action-bar__more").ClickAsync();
            foreach (var id in new[] { "document-mobile-find", "document-mobile-revisions", "document-mobile-outline", "document-mobile-pages", "document-mobile-properties" })
            {
                await Assertions.Expect(page.GetByTestId(id)).ToBeVisibleAsync(new() { Timeout = 10_000 });
            }

            await page.GetByTestId("document-mobile-outline").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-active-tab", "outline", new() { Timeout = 10_000 });
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The phone header is one row - title, state, search, undo, redo - and the ribbon is the tabs row plus ONE tools row with Home / Insert / Review / View only")]
    public async Task Phone_Header_And_Ribbon_AreCompact()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true);

            var header = await page.GetByTestId("document-header").BoundingBoxAsync();
            Assert.IsNotNull(header);
            Assert.IsTrue(header.Height <= 70, $"{name}: the header is one row ({header.Height}px)");
            await AssertTouchTargetAsync(page.GetByTestId("document-header-search"), $"{name}: document-header-search");
            if (width < 360)
            {
                // A 320 px row keeps the title: Undo and Redo are in the kebab panel (phase 9, TmDocumentEditorHeader.Dense).
                Assert.AreEqual(0, await page.GetByTestId("document-header-actions").GetByTestId("document-undo").CountAsync(), $"{name}: no undo on the row");
                await page.GetByTestId("document-header-kebab").ClickAsync();
                foreach (var id in new[] { "document-undo", "document-redo" })
                {
                    await AssertTouchTargetAsync(page.GetByTestId("document-header-kebab-panel").GetByTestId(id), $"{name}: {id} in the kebab");
                }

                await page.Keyboard.PressAsync("Escape");
            }
            else
            {
                foreach (var id in new[] { "document-undo", "document-redo" })
                {
                    await AssertTouchTargetAsync(page.GetByTestId(id), $"{name}: {id}");
                }
            }

            var tabs = await page.Locator("[data-testid^='document-ribbon-tab-']").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-testid').replace('document-ribbon-tab-', ''))");
            CollectionAssert.AreEqual(new[] { "home", "insert", "review", "view" }, tabs, $"{name}: G2 hides Math, Layout and References on a phone");
            foreach (var tab in await page.Locator("[data-testid^='document-ribbon-tab-']").AllAsync())
            {
                var box = await tab.BoundingBoxAsync();
                Assert.IsNotNull(box);
                Assert.IsTrue(box.Height >= TouchTarget - 0.5, $"{name}: a ribbon tab is a touch target ({box.Height}px)");
            }

            // One tools row: every command button of the bar shares a row (their tops are within a few pixels) and B / I / U are on it.
            var tops = await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-btn:visible").EvaluateAllAsync<double[]>("els => els.map(e => Math.round(e.getBoundingClientRect().top))");
            Assert.IsTrue(tops.Length >= 3 && tops.Max() - tops.Min() <= 6, $"{name}: one tools row (tops {string.Join(",", tops)})");
            foreach (var command in new[] { "document-bold", "document-italic", "document-underline" })
            {
                Assert.IsTrue(await page.Locator($"button[data-testid='{command}']:visible").CountAsync() > 0, $"{name}: {command} stays on the primary row");
            }

            // The More menu is a sheet on a phone.
            await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more").ClickAsync();
            await Assertions.Expect(page.Locator(".tm-overlay-panel-sheet [role='menu']").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.Keyboard.PressAsync("Escape");

            await AssertNoHorizontalScrollAsync(page, name);
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The page fills the width of a phone's column (at least 90 percent of it) and sits inside it - no bezel, no sideways scroll - for the fitted A4 page (phoneReading=fitpage) AND for the reading reflow (the default)")]
    public async Task Phone_PageIsFittedToTheColumnWidth()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
          foreach (var query in new[] { "&phoneReading=fitpage", string.Empty })
          {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true, extraQuery: query);
            await page.WaitForTimeoutAsync(1500);

            var fit = await page.EvaluateAsync<double[]>("""
                () => {
                    // the scroll viewport's CLIENT box: a desktop-grade scrollbar (the test browser's) is not part of the column the page is fitted to
                    const el = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const host = el.getBoundingClientRect();
                    const p = document.querySelector('[data-testid="document-canvas-page"]').getBoundingClientRect();
                    // clientLeft: the inner edge of the host's own left border / gutter (the column starts there)
                    return [p.left, p.right, host.left + el.clientLeft, host.left + el.clientLeft + el.clientWidth, p.width, el.clientWidth, el.scrollWidth];
                }
                """);
            var mode = query.Length == 0 ? "reflow" : "fit page";
            Assert.IsTrue(fit[1] <= fit[3] + 1 && fit[0] >= fit[2] - 1, $"{name}/{mode}: the page [{fit[0]}, {fit[1]}] sits inside the column [{fit[2]}, {fit[3]}]");
            Assert.IsTrue(fit[4] >= 0.9 * fit[5], $"{name}/{mode}: the page ({fit[4]} px) fills at least 90 percent of the column ({fit[5]} px)");
            Assert.IsTrue(fit[6] <= fit[5] + 1, $"{name}/{mode}: no sideways scroll in the column ({fit[6]} > {fit[5]})");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
          }
        }
    }

    [TestMethod]
    [Description("A tablet container narrower than the page fits the page too: the page right edge stays inside the document region")]
    public async Task Tablet_NarrowerThanThePage_FitsThePage()
    {
        foreach (var (name, width, height, route) in new[] { ("1024", 1024, 768, "/document-editor"), ("1180", 1180, 820, "/canvas-engine-host") })
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true, route: route);
            Assert.AreEqual("tablet", await LayoutAsync(page));
            await page.WaitForTimeoutAsync(1500);

            var fit = await page.EvaluateAsync<double[]>("""
                () => {
                    const el = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const host = el.getBoundingClientRect();
                    const p = document.querySelector('[data-testid="document-canvas-page"]').getBoundingClientRect();
                    return [p.left, p.right, host.left, host.left + el.clientWidth];
                }
                """);
            Assert.IsTrue(fit[1] <= fit[3] + 1, $"{name}: the page right edge ({fit[1]}) stays inside the document column ({fit[3]})");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The action-bar labels are whole words in every language: no label is clipped or breaks inside a word at 390 and 320")]
    public async Task Phone_ActionBarLabels_AreNeverClipped_InFourLanguages()
    {
        foreach (var culture in new[] { "en", "cs", "sk", "fr" })
        {
            foreach (var (name, width, height) in PhoneViewports)
            {
                var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true, culture: culture);
                var labels = await page.Locator("[data-testid='document-mobile-action-bar'] .tm-mobile-action-bar__label-text")
                    .EvaluateAllAsync<double[][]>("els => els.map(e => [e.scrollWidth, e.clientWidth, e.scrollHeight, e.clientHeight])");
                Assert.IsTrue(labels.Length >= 4, $"{culture}/{name}: the tiles and More have labels");
                foreach (var label in labels)
                {
                    Assert.IsTrue(label[0] <= label[1] + 1, $"{culture}/{name}: a label is wider than its tile ({label[0]} > {label[1]})");
                    Assert.IsTrue(label[2] <= label[3] + 1, $"{culture}/{name}: a label is cut after its lines ({label[2]} > {label[3]})");
                }

                CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{culture}/{name}");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A phone's status bar is hidden or fully on screen - never a clipped strip of it; the counts and zoom are tablet-and-up")]
    public async Task Phone_StatusBar_IsHiddenOrFullyVisible()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
            Assert.AreEqual(0, await page.GetByTestId("document-status-zoom-controls").Locator("visible=true").CountAsync(), $"{name}: no zoom controls on a phone");
            Assert.AreEqual(0, await page.GetByTestId("document-status-page-count").Locator("visible=true").CountAsync(), $"{name}: no page count on a phone");
            var bar = page.GetByTestId("document-status-bar");
            if (await bar.IsVisibleAsync())
            {
                var barBox = await bar.BoundingBoxAsync();
                var actionBar = await page.GetByTestId("document-mobile-action-bar").BoundingBoxAsync();
                Assert.IsNotNull(barBox);
                Assert.IsNotNull(actionBar);
                Assert.IsTrue(barBox.Y + barBox.Height <= actionBar.Y + 1, $"{name}: a visible status bar sits fully above the action bar");
            }

            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The phone's Home row keeps alignment, the bulleted list and the image before More; the sheet of the inspector has no title of the panel and no gap above its tabs")]
    public async Task Phone_ToolsRow_And_InspectorSheet_AreTight()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 390, 844, touch: true);
        foreach (var id in new[] { "document-align", "document-bullet-list" })
        {
            Assert.IsTrue(await page.Locator($"[data-testid='{id}']:visible").CountAsync() > 0, $"{id} stays on the phone's primary row");
        }

        await page.GetByTestId("document-mobile-comments").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel-tab-comments")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(800); // the sheet slides in: two boxes read mid-slide would disagree
        var tabs = await page.GetByTestId("document-side-panel-tab-comments").BoundingBoxAsync();
        var sheet = await page.GetByTestId("document-inspector-sheet").BoundingBoxAsync();
        Assert.IsNotNull(tabs);
        Assert.IsNotNull(sheet);
        Assert.IsTrue(tabs.Y - sheet.Y <= 6, $"no gap above the tabs: they open the sheet's content ({tabs.Y - sheet.Y} px)");
        Assert.AreEqual(0, await page.Locator(".tm-document-comment-rail__header h3:visible").CountAsync(), "the sheet title names the panel; the panel's own heading is gone");
        foreach (var id in new[] { "document-comment-filter", "document-comment-sort" })
        {
            var field = await page.GetByTestId(id).BoundingBoxAsync();
            Assert.IsNotNull(field);
            Assert.IsTrue(field.Height >= 47.5, $"{id} is 3rem tall on a phone ({field.Height}px)");
        }

        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The diff of a phone: Unified, a three-segment switch (Older / Newer / Differences), Older hides what was added")]
    public async Task Phone_Diff_HasTheOlderNewerDifferencesSwitch()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            await DocumentEditorE2EReset.ResetAsync();
            // The two versions are made with a keyboard and a mouse on a desktop-sized page (typing into the virtualized canvas of a phone is
            // not what this spec is about); the viewport then shrinks to the phone and the sheet's Versions tab drives the comparison.
            var (page, errors) = await OpenAsync("contract-demo", 1440, 900, touch: false);
            await DocumentEditorRedesignPhase7E2ETests.CreateTwoVersionsAsync(page);
            await page.SetViewportSizeAsync(width, height);
            await WaitForPredicateAsync(page, "() => document.querySelector('.tm-document-editor')?.dataset.layout === 'mobile'", 15_000);
            await page.WaitForTimeoutAsync(500);
            await DocumentEditorRedesignE2EHelpers.OpenInspectorTabAsync(page, "versions");
            await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Draft").GetByTestId("document-version-diff-base").ClickAsync();
            await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Final").GetByTestId("document-version-diff-compare").ClickAsync();
            await page.GetByTestId("document-version-show-diff").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync(new() { Timeout = 15_000 });

            await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToHaveAttributeAsync("data-view-mode", "unified");
            await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToHaveAttributeAsync("data-segment", "differences");
            Assert.AreEqual(0, await page.GetByTestId("document-diff-view-mode").CountAsync(), $"{name}: no side-by-side selector on a phone");
            var segments = page.GetByTestId("document-diff-segments").GetByRole(AriaRole.Radio);
            Assert.AreEqual(3, await segments.CountAsync(), $"{name}: three segments");
            await segments.Nth(0).ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToHaveAttributeAsync("data-segment", "older", new() { Timeout = 10_000 });
            Assert.AreEqual(0, await page.Locator("[data-testid='document-diff-viewer'] [data-diff-kind]").CountAsync(), $"{name}: Older shows plain text");
            await AssertNoHorizontalScrollAsync(page, $"{name} diff");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A tablet (1180 and 1024, touch) has ONE side sheet that overlays the document: it never narrows the page, find replaces the tabs in it, targets are 44 px")]
    public async Task Tablet_HasOneSideSheet_ThatOverlaysTheDocument_AndTouchTargetsAre44px()
    {
        foreach (var (name, width, height, route, docId) in new[]
        {
            ("1180", 1180, 820, "/canvas-engine-host", RevisionsDocumentId),
            ("1024", 1024, 768, "/document-editor", RevisionsDocumentId),
        })
        {
            var (page, errors) = await OpenAsync(docId, width, height, touch: true, route: route);
            Assert.AreEqual("tablet", await LayoutAsync(page), $"{name}: a tablet container");
            var closed = await page.Locator("[data-region='doc']").BoundingBoxAsync();
            Assert.IsNotNull(closed);
            Assert.AreEqual(0, await page.GetByTestId("document-side-panel").CountAsync(), $"{name}: the sheet starts closed");
            await AssertTouchTargetAsync(page.GetByTestId("document-side-panel-edge-toggle"), $"{name}: edge toggle");
            await AssertNoOverlapAsync(page.GetByTestId("document-side-panel-edge-toggle"), page.GetByTestId("document-review-summary"), $"{name}: the closed sheet's edge toggle and the review summary");

            await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var open = await page.Locator("[data-region='doc']").BoundingBoxAsync();
            Assert.IsNotNull(open);
            Assert.AreEqual(closed.Width, open.Width, 1.0, $"{name}: the sheet overlays the document, its width never changes");
            var panel = await page.GetByTestId("document-side-panel").BoundingBoxAsync();
            Assert.IsNotNull(panel);
            Assert.IsTrue(panel.X + panel.Width <= width + 0.5 && panel.X >= open.X - 1, $"{name}: the sheet sits over the document's end");

            // The sheet follows the reader down a tall document (it parks below the sticky ribbon) and never leaves the screen.
            // Phase 11: the engine fits a page wider than the column (this document's pages are about 1250 px wide), which makes the document SHORTER - the
            // scroll stays inside the document region: half of its height, at most 900 px.
            var scrollDistance = Math.Min(900, Math.Floor(open.Height / 2));
            await page.EvaluateAsync("distance => window.scrollBy(0, distance)", scrollDistance);
            await page.WaitForTimeoutAsync(400);
            var parked = await page.GetByTestId("document-side-panel").BoundingBoxAsync();
            Assert.IsNotNull(parked);
            Assert.IsTrue(parked.Y >= -1 && parked.Y < height / 2.0 && parked.Y + parked.Height <= height + 1, $"{name}: the sheet is parked on screen after scrolling ({parked.Y}, {parked.Height} in {height})");

            foreach (var tab in await page.Locator("[data-testid^='document-side-panel-tab-']").AllAsync())
            {
                await AssertTouchTargetAsync(tab, $"{name}: side panel tab");
            }

            await page.GetByTestId("document-side-panel-tab-comments").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-comment-filter")).ToBeVisibleAsync(new() { Timeout = 10_000 });

            // The fields and buttons of the panels are finger-sized: selects and inputs 3rem, comment buttons 44 px.
            foreach (var id in new[] { "document-comment-filter", "document-comment-sort" })
            {
                var field = await page.GetByTestId(id).BoundingBoxAsync();
                Assert.IsNotNull(field);
                Assert.IsTrue(field.Height >= 47.5, $"{name}: {id} is 3rem tall ({field.Height}px)");
            }

            foreach (var button in await page.Locator("[data-testid='document-comment-rail'] button:visible").AllAsync())
            {
                var box = await button.BoundingBoxAsync();
                Assert.IsNotNull(box);
                Assert.IsTrue(box.Height >= TouchTarget - 0.5, $"{name}: a comment button is a touch target ({box.Height}px)");
            }

            await AssertTouchTargetAsync(page.GetByTestId("document-side-panel-close"), $"{name}: side panel close");

            // One sheet: find replaces the tabs in the same sheet.
            await page.GetByTestId("document-header-search").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            Assert.AreEqual(1, await page.GetByTestId("document-side-panel").CountAsync(), $"{name}: still one sheet");
            await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-context", "find");
            Assert.AreEqual(0, await page.GetByTestId("document-find-floating").CountAsync(), $"{name}: no floating find beside the sheet");

            // The find options and the clear button are finger-sized on a coarse pointer.
            await page.GetByTestId("document-find-input").FillAsync("the");
            foreach (var option in await page.Locator("[data-testid='document-find-options'] label").AllAsync())
            {
                var optionBox = await option.BoundingBoxAsync();
                Assert.IsNotNull(optionBox);
                Assert.IsTrue(optionBox.Height >= TouchTarget - 0.5, $"{name}: a find option row is a touch target ({optionBox.Height}px)");
            }

            await AssertTouchTargetAsync(page.GetByTestId("document-find-clear"), $"{name}: find clear");

            // The ribbon and the header controls are finger-sized too.
            foreach (var id in new[] { "document-header-search", "document-save" }.Concat(width < 360 ? Array.Empty<string>() : new[] { "document-undo", "document-redo" }))
            {
                await AssertTouchTargetAsync(page.GetByTestId(id).First, $"{name}: {id}");
            }

            foreach (var button in await page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-btn:visible").AllAsync())
            {
                await AssertTouchTargetAsync(button, $"{name}: ribbon button");
            }

            await AssertNoHorizontalScrollAsync(page, name);
            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The desktop is unchanged: navigation, document and the docked inspector, no action bar, find in the inspector (a 1600 viewport: the 1440 viewport's 1046 px editor presents the inspector as a sheet, see the readable floor)")]
    public async Task Desktop_1440_IsUnchanged()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 1600, 900, touch: false);

        Assert.AreEqual("desktop", await LayoutAsync(page));
        Assert.AreEqual(0, await page.GetByTestId("document-mobile-action-bar").CountAsync(), "no action bar on a desktop");
        Assert.AreEqual(1, await page.GetByTestId("document-side-panel").CountAsync(), "the docked inspector is open");
        Assert.AreEqual(1, await page.GetByTestId("document-review-summary").CountAsync(), "the review summary is a banner");
        var doc = await page.Locator("[data-region='doc']").BoundingBoxAsync();
        var panel = await page.GetByTestId("document-side-panel").BoundingBoxAsync();
        Assert.IsTrue(doc is not null && panel is not null && doc.X + doc.Width <= panel.X + 1, "the inspector is docked BESIDE the document");
        var tabs = await page.Locator("[data-testid^='document-ribbon-tab-']").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-testid').replace('document-ribbon-tab-', ''))");
        CollectionAssert.AreEqual(new[] { "home", "insert", "math", "layout", "references", "review", "view" }, tabs);
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A pinned LayoutMode=Tablet is a tablet at ANY width (a full-width 1024 px editor resolves Desktop on its own): the side sheet, the edge toggle and finger-sized targets")]
    public async Task Tablet_PinnedLayoutMode_GivesTheTabletChrome()
    {
        var (page, errors) = await OpenAsync("contract-demo", 1440, 900, touch: true);
        await page.GetByTestId("document-editor-layout-mode").SelectOptionAsync("Tablet");
        await WaitForPredicateAsync(page, "() => document.querySelector('.tm-document-editor')?.getAttribute('data-layout') === 'tablet' && document.querySelector('.tm-document-editor')?.getAttribute('data-layout-forced') === 'true'", 15_000);
        await page.WaitForTimeoutAsync(400);

        Assert.AreEqual(0, await page.GetByTestId("document-side-panel").CountAsync(), "the sheet starts closed");
        await AssertTouchTargetAsync(page.GetByTestId("document-side-panel-edge-toggle"), "pinned tablet: edge toggle");
        await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-mobile-action-bar").CountAsync(), "no action bar on a tablet");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    // ── Phase 13: dialogs without a viewport @media, a phone sheet above the on-screen keyboard ─────────────────────────────────────────────

    // The virtual keyboard cannot be summoned in a headless browser; what the page sees of it is a visualViewport that is shorter than the window.
    private const string EmulateKeyboardScript = """
        height => {
            const viewport = window.visualViewport;
            Object.defineProperty(viewport, 'height', { configurable: true, get: () => height });
            viewport.dispatchEvent(new Event('resize'));
        }
        """;

    [TestMethod]
    [Description("A phone layout pinned on a 1440 screen: the compare dialog (opened as a desktop dialog, then the layout pinned to Mobile) has ONE column of sources - the grid answers to the resolved layout, not the viewport")]
    public async Task ForcedPhoneLayout_On1440_CompareDialogHasOneSourceColumn()
    {
        var (page, errors) = await OpenAsync("contract-demo", 1440, 900, touch: false);
        await ClickRibbonAsync(page, "document-ribbon-tab-review");
        await ClickRibbonAsync(page, "document-compare-open");
        await Assertions.Expect(page.GetByTestId("document-compare-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-compare-base-card")).ToBeVisibleAsync();
        // The focus opens on the "Change..." button of the first source that names nothing yet (the target).
        await Assertions.Expect(page.GetByTestId("document-compare-target-change")).ToBeFocusedAsync(new() { Timeout = 10_000 });

        const string columns = "() => getComputedStyle(document.querySelector('.tm-document-compare-dialog__sources')).gridTemplateColumns.split(' ').length";
        Assert.AreEqual(2, await page.EvaluateAsync<int>(columns), "a desktop dialog is wide enough for two columns of sources");

        // The demo's layout select sits behind the modal: it is driven through the DOM, like a host that re-pins the layout while the dialog is open.
        await page.EvaluateAsync("""
            () => {
                const select = document.querySelector('[data-testid="document-editor-layout-mode"]');
                select.value = 'Mobile';
                select.dispatchEvent(new Event('change', { bubbles: true }));
            }
            """);
        await WaitForPredicateAsync(page, "() => document.querySelector('.tm-document-editor')?.dataset.layout === 'mobile'", 15_000);
        await WaitForPredicateAsync(page, "() => document.querySelector('.tm-modal-overlay[data-testid=\"document-compare-dialog\"]')?.dataset.layout === 'mobile'", 15_000);

        Assert.AreEqual(1, await page.EvaluateAsync<int>(columns), "the pinned phone layout wins over the 1440 px width: one column of sources");
        var overlay = await page.GetByTestId("document-compare-dialog").BoundingBoxAsync();
        var sources = await page.Locator(".tm-document-compare-dialog__sources").BoundingBoxAsync();
        Assert.IsTrue(overlay is not null && overlay.Width >= 1400, "the pinned phone layout is a fullscreen panel on the wide screen");
        Assert.IsTrue(sources is not null && sources.Width <= 641 && sources.X > 100, $"its content is a readable centred column ({sources?.Width:0} px wide at x={sources?.X:0})");
        // Escape closes the dialog and the focus goes back to the document.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("document-compare-dialog")).ToHaveCountAsync(0, new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-canvas-hidden-input")).ToBeFocusedAsync(new() { Timeout = 10_000 });
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A 390 px version dialog keeps its Create / Cancel footer inside the visual viewport: a shorter window (390 x 420) and an emulated keyboard (the visual viewport shorter than the window) with a field focused")]
    public async Task Phone_VersionDialog_FooterStaysAboveTheKeyboard()
    {
        var (page, errors) = await OpenAsync("contract-demo", 390, 844, touch: true);
        await OpenInspectorTabAsync(page, "versions");
        await page.GetByTestId("document-version-create-open").ClickAsync();
        var dialog = page.GetByTestId("document-version-dialog");
        await Assertions.Expect(dialog).ToBeVisibleAsync(new() { Timeout = 10_000 });
        // The label is where the focus opens (no manual focus): the reader types a name first.
        await Assertions.Expect(page.GetByTestId("document-version-label")).ToBeFocusedAsync(new() { Timeout = 10_000 });

        // A shorter window: the fixed overlay follows the layout viewport, so the footer is inside the visible area.
        await page.SetViewportSizeAsync(390, 420);
        await AssertFooterInsideVisualViewportAsync(page, "a 390 x 420 window");

        // An emulated keyboard: the layout viewport keeps its height, the visual viewport shrinks by 300 px.
        await page.SetViewportSizeAsync(390, 844);
        await page.EvaluateAsync(EmulateKeyboardScript, 544);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-version-dialog\"]').getBoundingClientRect().height > 0", 10_000);
        await page.WaitForFunctionAsync("() => document.querySelector('[data-testid=\"document-version-create-submit\"]').getBoundingClientRect().bottom <= 544 + 1", null, new() { Timeout = 10_000 });
        await AssertFooterInsideVisualViewportAsync(page, "an emulated keyboard");
        await Assertions.Expect(page.GetByTestId("document-version-create-submit")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-version-cancel")).ToBeVisibleAsync();

        await page.EvaluateAsync(EmulateKeyboardScript, 844);
        // Escape closes the sheet and the focus goes back to the document.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToHaveCountAsync(0, new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-canvas-hidden-input")).ToBeFocusedAsync(new() { Timeout = 10_000 });
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    private static async Task AssertFooterInsideVisualViewportAsync(IPage page, string when)
    {
        // The sheet follows the window on the next frames (resize -> --tm-sheet-viewport): wait for the state, then assert it.
        try
        {
            await page.WaitForFunctionAsync("""
                () => {
                    const viewport = window.visualViewport;
                    const footer = document.querySelector('[data-testid="document-version-create-submit"]').getBoundingClientRect();
                    return footer.bottom <= viewport.offsetTop + viewport.height + 1;
                }
                """, null, new() { Timeout = 10_000 });
        }
        catch (PlaywrightException)
        {
            // the measured assertion below reports the numbers
        }

        var probe = await page.EvaluateAsync<double[]>("""
            () => {
                const viewport = window.visualViewport;
                const submit = document.querySelector('[data-testid="document-version-create-submit"]').getBoundingClientRect();
                const cancel = document.querySelector('[data-testid="document-version-cancel"]').getBoundingClientRect();
                return [Math.max(submit.bottom, cancel.bottom), viewport.offsetTop + viewport.height, Math.min(submit.top, cancel.top)];
            }
            """);
        Assert.IsTrue(probe[0] <= probe[1] + 1, $"{when}: the footer buttons end at {probe[0]:0}, inside the visual viewport ({probe[1]:0})");
        Assert.IsTrue(probe[2] >= 0, $"{when}: the footer buttons start on screen ({probe[2]:0})");
    }

    // ── Phase 19: the object sheets of a phone (decision G2) ─────────────────────────────────────────────────────────────────────────
    // The object is selected through the engine's programmatic seam (CanvasInteropBridge -> interop.selectObject / selectTextRange): a tap on a
    // virtualized canvas is not deterministic on a phone, and what the spec is about is what the buttons do. Only the buttons of the toolbar, the
    // action bar and the sheet are REAL taps.

    [TestMethod]
    [Description("A selected image on a phone: the mini toolbar and the sheet offer the short set only, and a wrap mode chosen in the sheet reaches the model")]
    public async Task Phone_ImageSelection_OffersTheShortSet_AndTheWrapModeReachesTheModel()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync("exhibits-demo", width, height, touch: true);
            var objectId = await page.Locator("[data-canvas-object]").First.GetAttributeAsync("data-object-id");
            Assert.IsFalse(string.IsNullOrEmpty(objectId), $"{name}: the document has an image");
            await SelectObjectAsync(page, objectId!);

            var miniToolbar = page.GetByTestId("document-mini-toolbar");
            await Assertions.Expect(miniToolbar).ToBeVisibleAsync(new() { Timeout = 15_000 });
            var panel = page.GetByTestId("document-image-wrap-panel");
            await Assertions.Expect(panel).ToHaveAttributeAsync("data-short-set", "true");
            foreach (var advanced in new[] { "document-image-distance-group", "document-image-anchor-group", "document-image-position-left", "document-image-lock-anchor" })
            {
                Assert.AreEqual(0, await page.GetByTestId(advanced).CountAsync(), $"{name}: the mini toolbar of a phone has no {advanced}");
            }

            var modes = await panel.Locator("[data-wrap-mode]").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-wrap-mode'))");
            var current = await panel.Locator("[data-wrap-mode][aria-checked='true']").GetAttributeAsync("data-wrap-mode");
            CollectionAssert.IsSubsetOf(modes.Where(mode => mode != current).ToArray(), new[] { "Inline", "Square", "TopBottom" }, $"{name}: only Inline / Square / TopBottom (and the current mode) are offered");
            Assert.IsTrue(modes.Length >= 3, $"{name}: at least the three short-set modes");
            await AssertNoHorizontalScrollAsync(page, $"{name} image mini toolbar");
            await AssertTouchTargetAsync(panel.GetByTestId("document-image-wrap-square"), $"{name} the Square wrapping button");
            await AssertEveryMiniToolbarControlIsFingerSizedAsync(page, $"{name} image");
            Assert.AreEqual("true", await page.GetByTestId("document-mini-toolbar").GetAttributeAsync("data-docked"), $"{name}: the toolbar is docked on a phone");
            Assert.IsTrue(await panel.Locator("[data-wrap-mode][aria-checked='true'] .tm-document-image-wrap-panel__btn-label").CountAsync() == 1, $"{name}: the chosen wrapping is named");

            // The sheet: the same short set (wrapping, alignment, alt text) - no size, no exact position, no anchor, no order.
            await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
            await page.GetByTestId("document-mobile-properties").ClickAsync();
            var sheet = page.GetByTestId("document-context-sheet");
            await Assertions.Expect(sheet).ToBeVisibleAsync(new() { Timeout = 10_000 });
            Assert.AreEqual(0, await page.GetByTestId("document-mini-toolbar").CountAsync(), $"{name}: the toolbar gives way to the sheet (it would sit behind the scrim)");
            Assert.AreEqual(0, await page.GetByTestId("document-zoom-pill-button").CountAsync(), $"{name}: so does the zoom pill");
            await Assertions.Expect(sheet.GetByTestId("document-image-inspector-section-wrap")).ToBeVisibleAsync();
            foreach (var advanced in new[] { "document-image-inspector-section-size", "document-image-inspector-section-order", "document-image-inspector-lock-anchor" })
            {
                Assert.AreEqual(0, await sheet.GetByTestId(advanced).CountAsync(), $"{name}: the image sheet of a phone has no {advanced}");
            }

            await sheet.GetByTestId("document-image-inspector-wrap-top-bottom").ClickAsync();
            await WaitForObjectWrapModeAsync(page, objectId!, "topbottom");
            await sheet.GetByTestId("document-image-inspector-wrap-inline").ClickAsync();
            await WaitForObjectWrapModeAsync(page, objectId!, "inline");
            Assert.AreEqual(0, await page.Locator("[data-testid='document-image-inspector-wrap-top-bottom'][aria-checked='true']").CountAsync(), $"{name}: the pressed state follows the model");
            await CloseSheetAsync(page);
            await Assertions.Expect(page.GetByTestId("document-mini-toolbar")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A caret in a table cell on a phone: the table sheet offers the alignment only (no cell properties), and adding a row from the mini toolbar reaches the model")]
    public async Task Phone_TableCellSelection_OffersTheShortSheet_AndAddingARowWorks()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync("table-demo", width, height, touch: true);
            var cellBlock = await SelectFirstTableCellTextAsync(page);
            Assert.IsFalse(string.IsNullOrEmpty(cellBlock), $"{name}: a cell text was selected");
            var tableId = await ReadSelectedTableIdAsync(page);
            var rowsBefore = await ReadTableRowCountAsync(page, tableId);
            Assert.IsTrue(rowsBefore > 0, $"{name}: the selection is in a table of the model");

            var rowButton = page.GetByTestId("document-mini-table-row-after");
            await Assertions.Expect(rowButton).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await AssertTouchTargetAsync(rowButton, $"{name} the add-row button");
            await AssertEveryMiniToolbarControlIsFingerSizedAsync(page, $"{name} table");
            var order = await page.Locator("[data-testid='document-mini-toolbar'] > [data-testid]").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-testid'))");
            Assert.AreEqual("document-mini-table-row-after", order[0], $"{name}: the table actions come first on a phone");
            CollectionAssert.DoesNotContain(order, "document-mini-font-size", $"{name}: the font size stays in the ribbon");
            CollectionAssert.DoesNotContain(order, "document-mini-text-color", $"{name}: the colours stay in the ribbon");
            Assert.IsTrue(await rowButton.EvaluateAsync<bool>("b => { const t = b.closest('[data-testid=\"document-mini-toolbar\"]'); const r = b.getBoundingClientRect(); const o = t.getBoundingClientRect(); return r.left >= o.left - 1 && r.right <= o.right + 1; }"), $"{name}: the add-row button is inside the toolbar's visible width without scrolling");

            // A real tap on the add-row button: the row reaches the model (the painted cells are what the reader sees).
            await rowButton.ClickAsync();
            var rowsAfter = rowsBefore;
            for (var attempt = 0; attempt < 40 && rowsAfter == rowsBefore; attempt++)
            {
                await page.WaitForTimeoutAsync(250);
                rowsAfter = await ReadTableRowCountAsync(page, tableId);
            }

            Assert.AreEqual(rowsBefore + 1, rowsAfter, $"{name}: the row added from the phone's mini toolbar is in the model");

            // The short sheet: Properties of the action bar's More. The caret is put back in the cell first (the command closed the toolbar).
            await SelectFirstTableCellTextAsync(page);
            await Assertions.Expect(rowButton).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
            await page.GetByTestId("document-mobile-properties").ClickAsync();
            var sheet = page.GetByTestId("document-context-sheet");
            await Assertions.Expect(sheet).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await Assertions.Expect(sheet.GetByTestId("document-table-properties-align-center")).ToBeVisibleAsync();
            Assert.AreEqual(0, await page.GetByTestId("document-mini-toolbar").CountAsync(), $"{name}: the toolbar gives way to the sheet");
            Assert.IsTrue((await sheet.Locator(".tm-document-table-properties__segment-label").AllInnerTextsAsync()).Count == 3, $"{name}: the alignment names itself");
            foreach (var button in new[] { "document-table-sheet-row-after", "document-table-sheet-row-before", "document-table-sheet-column-after", "document-table-sheet-column-before", "document-table-sheet-delete-row", "document-table-sheet-delete-column" })
            {
                await AssertTouchTargetAsync(sheet.GetByTestId(button), $"{name} {button}");
            }

            var rowsInSheet = await ReadTableRowCountAsync(page, tableId);
            await sheet.GetByTestId("document-table-sheet-row-after").ClickAsync();
            var rowsAfterSheet = rowsInSheet;
            for (var attempt = 0; attempt < 40 && rowsAfterSheet == rowsInSheet; attempt++)
            {
                await page.WaitForTimeoutAsync(250);
                rowsAfterSheet = await ReadTableRowCountAsync(page, tableId);
            }

            Assert.AreEqual(rowsInSheet + 1, rowsAfterSheet, $"{name}: the row added from the table sheet is in the model");
            foreach (var advanced in new[] { "document-table-properties-width", "document-table-properties-padding", "document-table-properties-border", "document-cell-properties-panel" })
            {
                Assert.AreEqual(0, await sheet.GetByTestId(advanced).CountAsync(), $"{name}: the table sheet of a phone has no {advanced}");
            }

            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The View tab of a phone has no ruler and no block outline, the command palette does not list them, and a ruler the host switched on is not drawn")]
    public async Task Phone_ViewTab_And_Palette_HaveNoTabletOnlyPageSurfaceAids()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 390, 844, touch: true);
        await page.GetByTestId("document-ribbon-tab-view").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-in")).ToBeAttachedAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-toggle-ruler").CountAsync(), "no ruler button on a phone");
        Assert.AreEqual(0, await page.GetByTestId("document-show-blocks").CountAsync(), "no block outline button on a phone");
        var shellDisplay = await page.EvaluateAsync<string>("() => { const s = document.querySelector('.tm-document-canvas-ruler-shell'); return s ? getComputedStyle(s).display : 'absent'; }");
        Assert.IsTrue(shellDisplay is "none" or "absent", $"the ruler is not drawn on a phone even when it is switched on ({shellDisplay})");

        await page.GetByTestId("document-canvas-hidden-input").FocusAsync();
        await page.Keyboard.PressAsync("Control+Shift+P");
        await Assertions.Expect(page.GetByTestId("document-command-palette")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-command-palette-item").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        foreach (var (query, command) in new[] { ("ruler", "showRuler"), ("blocks", "showBlocks"), ("equation", "insertEquation"), ("compare", "compareDocuments") })
        {
            await page.GetByTestId("document-command-palette-search").FillAsync(query);
            await page.WaitForTimeoutAsync(300);
            Assert.AreEqual(0, await page.Locator($"[data-testid='document-command-palette-item'][data-command='{command}']").CountAsync(), $"the palette of a phone does not list {command}");
        }

        await page.GetByTestId("document-command-palette-search").FillAsync("bold");
        await Assertions.Expect(page.Locator("[data-testid='document-command-palette-item'][data-command='bold']")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    // The phone's floating toolbars: every control (button, select) that can be tapped is a finger-sized target, whatever the toolbar holds.
    private static async Task AssertEveryMiniToolbarControlIsFingerSizedAsync(IPage page, string context)
    {
        var small = await page.EvaluateAsync<string[]>(
            """
            () => [...document.querySelectorAll('[data-testid="document-mini-toolbar"] :is(button, select, input, [role="button"], [role="checkbox"])')]
                .filter(e => { const b = e.getBoundingClientRect(); return b.width > 0 && b.height > 0 && getComputedStyle(e).visibility !== 'hidden'; })
                .map(e => { const b = e.getBoundingClientRect(); return `${e.getAttribute('data-testid') || e.tagName}:${Math.round(b.width)}x${Math.round(b.height)}`; })
                .filter(text => { const [w, h] = text.split(':')[1].split('x').map(Number); return w < 43.5 || h < 43.5; })
            """);
        Assert.AreEqual(0, small.Length, $"{context} mini toolbar: controls under 44 px: {string.Join(", ", small)}");
    }

    private static async Task<int> ReadZoomPercentAsync(IPage page)
    {
        var text = await page.GetByTestId("document-zoom-pill-button").InnerTextAsync();
        var digits = new string(text.Where(char.IsDigit).ToArray());
        return int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
    }

    // A real two-finger pinch through the browser's input pipeline (CDP touch events): the fingers spread from `from` to `to` pixels either side of the centre.
    private static async Task PinchAsync(IPage page, double centerX, double centerY, double from, double to)
    {
        var cdp = await page.Context.NewCDPSessionAsync(page);
        object Point(int id, double x, double y) => new { x, y, id, radiusX = 4, radiusY = 4, force = 1 };
        await cdp.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchStart", ["touchPoints"] = new[] { Point(1, centerX - from, centerY), Point(2, centerX + from, centerY) } });
        const int steps = 8;
        for (var step = 1; step <= steps; step++)
        {
            var spread = from + ((to - from) * step / steps);
            await cdp.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchMove", ["touchPoints"] = new[] { Point(1, centerX - spread, centerY), Point(2, centerX + spread, centerY) } });
            await page.WaitForTimeoutAsync(30);
        }

        await cdp.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchEnd", ["touchPoints"] = Array.Empty<object>() });
        await cdp.DetachAsync();
    }

    [TestMethod]
    [Description("A real two-finger pinch zooms the document (the automatic fit lets go), and the zoom pill brings the fit back, crops to the text column and returns to 100 %")]
    public async Task Phone_Pinch_And_ZoomPill_ReachAReadableSize_AndComeBack()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            // phoneReading=fitpage (phase 31): this spec is the pinch / pill path from the scaled A4 page; the reflow default has its own specs in DocumentEditorRedesignPhase31E2ETests.
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch: true, extraQuery: "&phoneReading=fitpage");
            var editor = page.Locator(".tm-document-editor").First;
            await Assertions.Expect(page.GetByTestId("document-zoom-pill-button")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await AssertTouchTargetAsync(page.GetByTestId("document-zoom-pill-button"), $"{name} the zoom pill");
            await Assertions.Expect(editor).ToHaveAttributeAsync("data-page-fit", "true");
            var fitted = await ReadZoomPercentAsync(page);
            Assert.IsTrue(fitted < 60, $"{name}: the fitted page of a phone is small ({fitted} %)");

            // The pinch: spread two fingers over the page.
            // The fingers land on the page itself: the editor is scrolled to the top of the screen and the point is checked against the hit test.
            await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor').scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: 0, behavior: 'instant' }); }");
            await page.WaitForTimeoutAsync(300);
            var point = await page.EvaluateAsync<double[]>("() => { const p = document.querySelector('[data-testid=\"document-canvas-page\"]').getBoundingClientRect(); return [p.left + p.width / 2, Math.min(Math.max(p.top + 200, 250), window.innerHeight - 250)]; }");
            var onHost = await page.EvaluateAsync<bool>("p => document.querySelector('[data-testid=\"document-canvas-engine-host\"]').contains(document.elementFromPoint(p[0], p[1]))", point);
            Assert.IsTrue(onHost, $"{name}: the pinch centre ({point[0]:0},{point[1]:0}) is on the document");
            Assert.AreEqual("true", await page.GetByTestId("document-canvas-engine-host").GetAttributeAsync("data-canvas-pinch"), $"{name}: the shared pinch is bound to the document viewport");
            var centerX = point[0];
            var centerY = point[1];
            await PinchAsync(page, centerX, centerY, 30, 90);
            await WaitForPredicateAsync(page, "start => { const t = document.querySelector('[data-testid=\"document-zoom-pill-button\"]')?.textContent || ''; return Number(t.replace(/\\D+/g, '')) > start && !document.querySelector('.tm-document-editor')?.hasAttribute('data-page-fit'); }", fitted, 10_000);
            var pinched = await ReadZoomPercentAsync(page);
            Assert.IsTrue(pinched > fitted, $"{name}: the pinch zoomed in ({fitted} -> {pinched} %)");
            Assert.IsFalse(await editor.EvaluateAsync<bool>("e => e.hasAttribute('data-page-fit')"), $"{name}: the reader's zoom switched the automatic fit off");

            // Fit page: the automatic fit again.
            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await page.GetByTestId("document-zoom-pill-fit-page").ClickAsync();
            await Assertions.Expect(editor).ToHaveAttributeAsync("data-page-fit", "true", new() { Timeout = 10_000 });
            Assert.AreEqual(fitted, await ReadZoomPercentAsync(page), 2, $"{name}: Fit page restores the fit");

            // Fit text column: larger than the fit, the left margin cropped by scrolling.
            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await page.GetByTestId("document-zoom-pill-fit-text").ClickAsync();
            await WaitForPredicateAsync(page, "start => Number((document.querySelector('[data-testid=\"document-zoom-pill-button\"]')?.textContent || '').replace(/\\D+/g, '')) > start", fitted + 5, 10_000);
            var column = await ReadZoomPercentAsync(page);
            Assert.IsTrue(column > fitted && column < 80, $"{name}: the text column is larger than the fit ({fitted} %) and fills the column at {column} %");
            var scrolledLeft = await page.EvaluateAsync<double>("() => Math.max(...[document.querySelector('[data-testid=\"document-canvas-engine-host\"]'), ...document.querySelectorAll('[data-region=\"doc\"]')].filter(Boolean).map(e => e.scrollLeft))");
            Assert.IsTrue(scrolledLeft > 0, $"{name}: the margin is cropped by scrolling ({scrolledLeft} px)");

            // 100 %.
            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await page.GetByTestId("document-zoom-pill-100").ClickAsync();
            await WaitForPredicateAsync(page, "() => (document.querySelector('[data-testid=\"document-zoom-pill-button\"]')?.textContent || '').replace(/\\D+/g, '') === '100'", 10_000);
            await AssertNoHorizontalScrollAsync(page, $"{name} at 100 %");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }
    }

    internal static Task SelectObjectForCaptureAsync(IPage page, string objectId) => SelectObjectAsync(page, objectId);

    internal static Task<string> SelectFirstTableCellTextForCaptureAsync(IPage page) => SelectFirstTableCellTextAsync(page);

    // The mini toolbar of a selection that is outside the document region is hidden by design (canvas-selection-scrolled-out): the object is brought to the
    // middle of the screen first, the way a reader who looks at it would have it.
    private static async Task CenterAsync(IPage page, string selector)
    {
        await page.EvaluateAsync("selector => document.querySelector(selector)?.scrollIntoView({ block: 'center', behavior: 'instant' })", selector);
        await page.WaitForTimeoutAsync(400);
    }

    private static async Task SelectObjectAsync(IPage page, string objectId)
    {
        await CenterAsync(page, $"[data-canvas-object][data-object-id='{objectId}']");
        await SelectObjectCoreAsync(page, objectId);
        await CenterAsync(page, $"[data-canvas-object][data-object-id='{objectId}']");
    }

    private static Task SelectObjectCoreAsync(IPage page, string objectId)
        => CanvasInteropBridge.EvaluateAsync<string>(page,
            """
            objectId => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                return window.__tmCanvasInterop.selectObject(handle, objectId) || '';
            }
            """,
            objectId);

    // Selects the first two characters of the first text of the first table cell (a collapsed caret would not raise the mini toolbar).
    private static async Task<string> SelectFirstTableCellTextAsync(IPage page)
    {
        await CenterAsync(page, "[data-canvas-table-cell]");
        var block = await page.EvaluateAsync<string?>(
            """
            () => {
                const cell = document.querySelector('[data-canvas-table-cell]');
                if (!cell) return null;
                const box = cell.getBoundingClientRect();
                const rect = [...document.querySelectorAll('[data-canvas-text-rect]')].find(r => {
                    const b = r.getBoundingClientRect();
                    const x = (b.left + b.right) / 2, y = (b.top + b.bottom) / 2;
                    return (r.getAttribute('data-canvas-text') || '').length >= 2 && x >= box.left && x <= box.right && y >= box.top && y <= box.bottom;
                });
                return rect?.getAttribute('data-block-id') || null;
            }
            """);
        if (string.IsNullOrEmpty(block))
        {
            return string.Empty;
        }

        await CenterAsync(page, "[data-canvas-table-cell]");
        await CanvasInteropBridge.EvaluateAsync<string>(page,
            """
            blockId => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                return window.__tmCanvasInterop.selectTextRange(handle, blockId, 0, 2) || '';
            }
            """,
            block);
        return block;
    }

    // The rows of the table the engine selection is in, read from the engine's model (the painted cells of the demo page are not refreshed by every command).
    private static Task<string> ReadSelectedTableIdAsync(IPage page)
        => CanvasInteropBridge.EvaluateAsync<string>(page,
            """
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                return JSON.parse(window.__tmCanvasInterop.getSelectionStateJson(handle) || '{}').tableId || '';
            }
            """);

    private static Task<int> ReadTableRowCountAsync(IPage page, string tableId)
        => CanvasInteropBridge.EvaluateAsync<int>(page,
            """
            tableId => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const m = window.__tmCanvasInterop;
                const model = JSON.parse(m.getModelJson(handle) || '{}');
                // The model holds the table in more than one place (the body and a section snapshot): the live one is the longest.
                let rows = -1;
                const walk = node => {
                    if (!node || typeof node !== 'object') return;
                    if (String(node.id ?? node.Id ?? '') === tableId) {
                        const table = node.content?.table ?? node.Content?.Table ?? node.content ?? node.Content;
                        const found = table?.rows ?? table?.Rows;
                        if (Array.isArray(found)) rows = Math.max(rows, found.length);
                    }
                    for (const value of Array.isArray(node) ? node : Object.values(node)) walk(value);
                };
                walk(model);
                return rows;
            }
            """,
            tableId);

    private static async Task WaitForObjectWrapModeAsync(IPage page, string objectId, string wrapMode)
        => await CanvasInteropBridge.WaitForFunctionAsync(page,
            """
            args => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const model = JSON.parse(window.__tmCanvasInterop.getModelJson(handle) || '{}');
                let mode = null;
                const walk = node => {
                    if (mode !== null || !node || typeof node !== 'object') return;
                    if (String(node.objectId ?? node.ObjectId ?? '') === args.objectId) {
                        const layout = node.layout ?? node.Layout;
                        const wrap = layout?.wrap ?? layout?.Wrap;
                        const value = wrap?.mode ?? wrap?.Mode;
                        if (value !== undefined) { mode = String(value); return; }
                    }
                    for (const value of Array.isArray(node) ? node : Object.values(node)) walk(value);
                };
                walk(model);
                const numeric = { inline: 0, square: 1, tight: 2, through: 3, topbottom: 4, behindtext: 5, infrontoftext: 6 };
                return mode !== null && (mode.replace(/[^a-z]/gi, '').toLowerCase() === args.wrapMode || mode === String(numeric[args.wrapMode]));
            }
            """,
            new { objectId, wrapMode },
            new PageWaitForFunctionOptions { Timeout = 15_000 });

    /// <summary>
    /// Brings a canvas element to the middle of the screen and returns its centre. The canvas draws the pages that are on screen only, so the
    /// document is walked until the element exists, and the element is searched for again after every scroll (it can be redrawn).
    /// </summary>
    private static async Task<string> LayoutAsync(IPage page)
        => await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-layout") ?? string.Empty;

    private static async Task CloseSheetAsync(IPage page)
    {
        var done = page.Locator(".tm-overlay-panel-sheet .tm-overlay-panel-sheet__done");
        await done.First.ClickAsync();
        await Assertions.Expect(page.Locator(".tm-overlay-panel-sheet")).ToHaveCountAsync(0, new() { Timeout = 10_000 });
    }

    private static async Task AssertNoHorizontalScrollAsync(IPage page, string context)
    {
        var overflow = await page.EvaluateAsync<double[]>("() => [document.documentElement.scrollWidth, window.innerWidth, document.body.scrollWidth]");
        Assert.IsTrue(overflow[0] <= overflow[1] + 1 && overflow[2] <= overflow[1] + 1, $"{context}: the page scrolls sideways ({overflow[0]} / {overflow[2]} > {overflow[1]})");
    }

    private static async Task AssertNoOverlapAsync(ILocator first, ILocator second, string what)
    {
        if (await second.CountAsync() == 0 || await first.CountAsync() == 0)
        {
            return;
        }

        var a = await first.BoundingBoxAsync();
        var b = await second.BoundingBoxAsync();
        if (a is null || b is null)
        {
            return;
        }

        var overlap = a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
        Assert.IsFalse(overlap, $"{what} overlap ({a.X:0},{a.Y:0},{a.Width:0},{a.Height:0}) vs ({b.X:0},{b.Y:0},{b.Width:0},{b.Height:0})");
    }

    private static async Task AssertTouchTargetAsync(ILocator locator, string what)
    {
        var box = await locator.BoundingBoxAsync();
        Assert.IsNotNull(box, $"{what}: measurable");
        Assert.IsTrue(box.Height >= TouchTarget - 0.5 && box.Width >= TouchTarget - 0.5, $"{what}: at least {TouchTarget}px ({box.Width} x {box.Height})");
    }

    private static async Task<(string Block, string Offset)> ReadSelectionAsync(IPage page)
    {
        var values = await page.EvaluateAsync<string[]>("""
            () => {
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]') ?? document.querySelector('[data-canvas-selection-focus-block-id]');
                return [root?.getAttribute('data-canvas-selection-focus-block-id') ?? '', root?.getAttribute('data-canvas-selection-focus-offset') ?? ''];
            }
            """);
        return (values[0], values[1]);
    }

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(string documentId, int width, int height, bool touch, string route = "/document-editor", string? culture = null, string extraQuery = "")
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        if (culture is not null)
        {
            // The demo reads its culture from localStorage (the language switcher writes it); a context that starts with it needs no click on a phone-sized page.
            await context.AddInitScriptAsync($"localStorage.setItem('tm-demo-culture', '{culture}')");
        }

        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"console: {message.Text}");
            }
        };

        var url = route == "/document-editor" ? $"{BaseUrl}{route}?bounded=false&documentId={documentId}{extraQuery}" : OpenUrl(BaseUrl, documentId, route);
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        return (page, errors);
    }
}
