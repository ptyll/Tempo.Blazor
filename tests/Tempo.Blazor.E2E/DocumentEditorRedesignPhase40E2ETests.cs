using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 40 (decisions DE-FLOATING-PANEL-INITIAL-FOCUS, DE-SHEET-SINGLE-CONFIRM and the gutter of DE-PHONE-READING-REFLOW): the UX cosmetics left from phase 32.
/// The page layout panel fades the edge of its scrolling body that still hides content; the image panel tabs never wrap at 390 and 320 in English, Czech and French; the form-field
/// popover puts the keyboard on its first editor (and leaves the focus alone when it has none); the link and image sheets have ONE set of actions (the footer, no core Done); the phone's
/// reading reflow keeps its text column a token-sized margin from the screen edge with overlay scrollbars emulated. Every surface is scanned with axe; only with
/// <c>TM_WRITE_BASELINES</c> the captures land in <c>__screenshots__/document-editor-redesign/phase-40/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase40E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";
    private const string ContentControlsDocumentId = "phase-e9-canvas-content-controls";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";

    // The text of the mobile mockup (document-editor--mobile.png, 948 px wide) starts 125 px from the left edge: 13.2 % of the screen width.
    private const double MockupTextInsetRatio = 125.0 / 948.0;

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    // ─── 1. page layout scroll cue ───────────────────────────────────────────

    [TestMethod]
    [Description("Page layout panel (desktop and tablet, a short window): the body fades the edge that still hides content, the cue follows the scroll, axe clean, light and dark")]
    public async Task PageLayout_ScrollCue_FadesTheHiddenEdge_AndFollowsTheScroll()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 560, false), ("1024-touch", 1024, 600, true) })
        {
            foreach (var dark in new[] { false, true })
            {
                var page = await OpenEditorAsync(ContractDocumentId, width, height, touch, dark);
                await ClickRibbonAsync(page, "document-ribbon-tab-layout");
                await ClickPopupItemAsync(page, "document-page-layout", "Page layout");
                var panel = page.GetByTestId("document-page-layout-inspector");
                await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await WaitForLayoutToSettleAsync(page, "[data-testid='document-page-layout-inspector']");
                var body = panel.Locator(".tm-document-floating-panel__body");

                var overflows = await body.EvaluateAsync<bool>("e => e.scrollHeight > e.clientHeight + 1");
                Assert.IsTrue(overflows, $"{name}: the short window makes the page layout body scroll");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-end", "true");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-start", "false");
                Assert.AreNotEqual("none", await MaskAsync(body), $"{name}: the lower edge is faded while content is hidden below");
                await CaptureAsync(page, panel, $"page-layout-cue-end-{name}-{(dark ? "dark" : "light")}");

                await body.EvaluateAsync("e => { e.scrollTop = Math.floor((e.scrollHeight - e.clientHeight) / 2); }");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-start", "true");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-end", "true");

                await body.EvaluateAsync("e => { e.scrollTop = e.scrollHeight; }");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-end", "false");
                await Assertions.Expect(body).ToHaveAttributeAsync("data-scroll-start", "true");
                Assert.AreNotEqual("none", await MaskAsync(body), $"{name}: the upper edge is faded once the reader scrolled down");
                await CaptureAsync(page, panel, $"page-layout-cue-start-{name}-{(dark ? "dark" : "light")}");

                if (!dark)
                {
                    await AssertAxeAsync(page, "[data-testid='document-page-layout-inspector']", $"page layout panel ({name})");
                }

                await page.Context.CloseAsync();
            }
        }
    }

    private static async Task<string> MaskAsync(ILocator body)
        => await body.EvaluateAsync<string>("e => { const s = getComputedStyle(e); return s.maskImage || s.webkitMaskImage || 'none'; }");

    // ─── 2. image panel tabs ─────────────────────────────────────────────────

    [TestMethod]
    [Description("Image panel tabs never wrap at 390 and 320 in en / cs / fr (one line box per label, one height for every tab); the phone sheet has no core Done; axe clean")]
    public async Task ImagePanelTabs_NeverWrap_AtPhoneWidths_InThreeLanguages()
    {
        foreach (var culture in new[] { "en", "cs", "fr" })
        {
            foreach (var (name, width, height) in new[] { ("390", 390, 844), ("320", 320, 640) })
            {
                foreach (var dark in name == "320" ? new[] { false, true } : new[] { false })
                {
                    var page = await OpenEditorAsync(ContractDocumentId, width, height, touch: true, dark: dark, culture: culture);
                    await ClickRibbonAsync(page, "document-ribbon-tab-insert");
                    await ClickRibbonAsync(page, "document-toolbar-image");
                    var panel = page.GetByTestId("document-canvas-image-dialog");
                    await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
                    await WaitForLayoutToSettleAsync(page, "[data-testid='document-canvas-image-dialog']");

                    var tabs = await page.Locator(".tm-document-image-panel__tab").EvaluateAllAsync<double[][]>(
                        """
                        els => els.map(tab => {
                            const label = tab.querySelector('.tm-document-image-panel__tab-label');
                            const range = document.createRange();
                            range.selectNodeContents(label);
                            // one line box per label: every client rect of a single-line text has the same top
                            const tops = new Set([...range.getClientRects()].map(r => Math.round(r.top)));
                            const icon = tab.querySelector(':scope > svg');
                            return [tops.size, tab.getBoundingClientRect().height, tab.scrollWidth - tab.clientWidth, label.scrollWidth - label.clientWidth, icon ? getComputedStyle(icon).display === 'none' ? 0 : 1 : 0];
                        })
                        """);
                    Assert.IsTrue(tabs.Length >= 1, $"{culture}/{name}: the panel has tabs");
                    foreach (var tab in tabs)
                    {
                        Assert.AreEqual(1.0, tab[0], $"{culture}/{name}: a tab label is ONE line");
                        Assert.IsTrue(Math.Abs(tab[1] - tabs[0][1]) < 1, $"{culture}/{name}: every tab has one height ({tab[1]} vs {tabs[0][1]})");
                        Assert.IsTrue(tab[3] <= 1, $"{culture}/{name}: a label is not clipped inside its tab");
                        Assert.AreEqual(0.0, tab[4], $"{culture}/{name}: a phone's tabs show no icon");
                    }

                    var row = await page.Locator(".tm-document-image-panel__tabs").EvaluateAsync<double[]>("e => [e.scrollWidth, e.clientWidth]");
                    Assert.IsTrue(row[0] <= row[1] + 1, $"{culture}/{name}: the three labels fit the row without scrolling ({row[0]} > {row[1]})");

                    Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet__done:visible").CountAsync(), $"{culture}/{name}: Cancel and Insert are the only confirmation of the sheet");
                    var order = await panel.Locator(".tm-document-floating-panel__footer button").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-testid'))");
                    CollectionAssert.AreEqual(new[] { "document-canvas-insert-image-url", "document-canvas-image-cancel" }, order, $"{culture}/{name}: the primary leads, Cancel is last");
                    if (culture == "en")
                    {
                        Assert.AreEqual("Insert image", (await page.Locator(".tm-overlay-panel-sheet__title").InnerTextAsync()).Trim(), "the sheet is titled by its action");
                    }

                    await CaptureAsync(page, page.Locator(".tm-overlay-panel-sheet").First, $"image-tabs-{name}-{culture}-{(dark ? "dark" : "light")}");

                    if (culture == "fr" && name == "390" && !dark)
                    {
                        await AssertAxeAsync(page, ".tm-overlay-panel-sheet", "image panel sheet (390, fr)");
                    }

                    await page.Context.CloseAsync();
                }
            }
        }

        // The wider surfaces: the same row on a tablet popover and on the desktop, axe clean.
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("1024-touch", 1024, 768, true) })
        {
            var page = await OpenEditorAsync(ContractDocumentId, width, height, touch, dark: false, culture: "fr");
            await ClickRibbonAsync(page, "document-ribbon-tab-insert");
            await ClickRibbonAsync(page, "document-toolbar-image");
            var panel = page.GetByTestId("document-canvas-image-dialog");
            await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await WaitForLayoutToSettleAsync(page, "[data-testid='document-canvas-image-dialog']");
            var wrapped = await page.Locator(".tm-document-image-panel__tab-label").EvaluateAllAsync<bool[]>(
                "els => els.map(l => { const r = document.createRange(); r.selectNodeContents(l); return new Set([...r.getClientRects()].map(x => Math.round(x.top))).size > 1; })");
            Assert.IsTrue(wrapped.All(w => !w), $"{name}/fr: no tab wraps");
            await AssertAxeAsync(page, "[data-testid='document-canvas-image-dialog']", $"image panel ({name}, fr)");
            await page.Context.CloseAsync();
        }
    }

    // ─── 3. field popover initial focus ──────────────────────────────────────

    [TestMethod]
    [Description("Form-field popover: the keyboard lands on the field's editor (date input, drop-down); a field with no editor leaves the focus in the canvas; Escape hands it back; axe clean")]
    public async Task FieldPopover_FocusesItsFirstControl_AndLeavesTheCanvasFocusWhenThereIsNone()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("1024-touch", 1024, 768, true), ("390", 390, 844, true) })
        {
            foreach (var dark in new[] { false, true })
            {
                var page = await OpenContentControlsAsync(width, height, touch, dark);

                await FocusFieldAsync(page, "canvas-form-renewal");
                var popover = page.GetByTestId("document-canvas-content-control-popover");
                // the layout the EDITOR resolved decides (the harness page can resolve a narrow container at a wide viewport): a phone layout takes no automatic focus
                var phone = await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-layout") == "mobile";
                await Assertions.Expect(popover).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await WaitForLayoutToSettleAsync(page, "[data-testid='document-canvas-content-control-popover']");
                var sheet = await page.Locator(".tm-overlay-panel-sheet").CountAsync() > 0;
                if (phone)
                {
                    // A phone layout takes no automatic focus (the soft keyboard must not open under a field the caret merely arrived at): the sheet keeps its default focus.
                    await page.WaitForTimeoutAsync(600);
                    Assert.AreNotEqual("document-canvas-content-control-date", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid') ?? ''"), $"{name}: no focus into the date input on a phone layout");
                    await Assertions.Expect(popover).ToBeVisibleAsync(); // the popover is still open: nothing opened a soft keyboard under it
                }
                else
                {
                    try
                    {
                        await Assertions.Expect(page.GetByTestId("document-canvas-content-control-date")).ToBeFocusedAsync(new() { Timeout = 10_000 });
                    }
                    catch (PlaywrightException)
                    {
                        var state = await page.EvaluateAsync<string>("() => JSON.stringify({ layout: document.querySelector('.tm-document-editor')?.getAttribute('data-layout'), root: !!document.querySelector('.tm-document-editor'), last: [...document.querySelectorAll('[data-last-input]')].map(e => e.className + '=' + e.getAttribute('data-last-input')), active: document.activeElement?.tagName + '/' + (document.activeElement?.getAttribute('data-testid') || '') })");
                        Assert.Fail($"{name}/{(dark ? "dark" : "light")}: the date input did not take the focus: {state}");
                    }

                    Assert.AreEqual("INPUT", await page.EvaluateAsync<string>("() => document.activeElement?.tagName"), $"{name}: document.activeElement is the date input");
                }

                await CaptureAsync(page, sheet ? page.Locator(".tm-overlay-panel-sheet").First : popover, $"field-popover-date-{name}-{(dark ? "dark" : "light")}");

                if (!dark)
                {
                    await AssertAxeAsync(page, sheet ? ".tm-overlay-panel-sheet" : "[data-testid='document-canvas-content-control-popover']", $"field popover ({name})");
                }

                // Escape closes it and gives the keyboard back to the canvas - in a popover (desktop, tablet) AND in a phone sheet (the sheet reports Escape before it closes).
                if (sheet)
                {
                    // a phone sheet: its focus scope has moved the focus into the sheet before Escape is pressed
                    await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.tm-overlay-panel-sheet')");
                }

                await page.Keyboard.PressAsync("Escape");
                try
                {
                    await Assertions.Expect(popover).ToBeHiddenAsync(new() { Timeout = 10_000 });
                }
                catch (PlaywrightException)
                {
                    var state = await page.EvaluateAsync<string>("() => JSON.stringify({ active: document.activeElement?.tagName + '/' + (document.activeElement?.getAttribute('data-testid') || ''), popovers: document.querySelectorAll('[data-testid=\"document-canvas-content-control-popover\"]').length, sheets: document.querySelectorAll('.tm-overlay-panel-sheet').length })");
                    Assert.Fail($"{name}/{(dark ? "dark" : "light")}: Escape did not close the popover: {state}");
                }

                // A dismissed popover STAYS dismissed (decision DE-FIELD-POPOVER-DISMISSED-KEY): the debounced selection sync that follows the close still reports the caret in the same
                // field and used to open the popover again. Two dozen presented frames (the sync debounce is shorter) must pass with the popover still gone.
                await CanvasInteropBridge.WaitForFramesAsync(page, 30);
                Assert.AreEqual(0, await page.GetByTestId("document-canvas-content-control-popover").CountAsync(), $"{name}/{(dark ? "dark" : "light")}: the dismissed popover did not come back");
                await Assertions.Expect(page.GetByTestId("document-canvas-hidden-input")).ToBeFocusedAsync(new() { Timeout = 10_000 });
                if (name == "390" && !dark)
                {
                    await CaptureAsync(page, page.GetByTestId("document-canvas-hidden-input"), "field-popover-after-escape-390-light", fullViewport: true);
                }

                if (!phone)
                {
                    // A drop-down: its select is the first control.
                    await FocusFieldAsync(page, "canvas-form-plan");
                    await Assertions.Expect(page.GetByTestId("document-canvas-content-control-choice")).ToBeFocusedAsync(new() { Timeout = 10_000 });
                }

                await page.Context.CloseAsync();
            }
        }

        // Walking the fields with the KEYBOARD keeps the keyboard in the canvas: Tab onto a drop-down opens its popover but does not take the focus (the next Tab goes to the next
        // field), while a click into the same field (the programmatic focus above has no input at all) puts the keyboard on its editor.
        var walking = await OpenContentControlsAsync(1440, 900, touch: false, dark: false);
        await FocusFieldAsync(walking, "canvas-form-approved");
        await walking.GetByTestId("document-canvas-hidden-input").FocusAsync();
        await walking.Keyboard.PressAsync("Tab");
        await Assertions.Expect(walking.GetByTestId("document-canvas-content-control-choice")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await walking.WaitForTimeoutAsync(500);
        Assert.AreEqual("document-canvas-hidden-input", await walking.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid') ?? ''"),
            "Tab onto a drop-down leaves the keyboard in the canvas");
        await walking.Keyboard.PressAsync("Tab");
        await Assertions.Expect(walking.GetByTestId("document-canvas-content-control-date")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await walking.WaitForTimeoutAsync(300);
        Assert.AreEqual("document-canvas-hidden-input", await walking.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid') ?? ''"),
            "and the next Tab reaches the next field the same way");
        await walking.Context.CloseAsync();

        // A picture control with NO image asset has a disabled editor: nothing to land on, so the caret keeps typing in the canvas (the select is enabled - and focused - when the
        // host offers assets, which is the first half of this method).
        var noEditor = await OpenContentControlsAsync(1440, 900, touch: false, dark: false);
        await noEditor.GetByTestId("document-canvas-hidden-input").FocusAsync();
        await FocusFieldAsync(noEditor, "canvas-form-photo");
        var picture = noEditor.GetByTestId("document-canvas-content-control-picture");
        await Assertions.Expect(picture).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await noEditor.WaitForTimeoutAsync(500);
        var disabled = await picture.IsDisabledAsync();
        var active = await noEditor.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid') ?? ''");
        if (disabled)
        {
            Assert.AreEqual("document-canvas-hidden-input", active, "a popover whose editor is disabled does not take the focus from the canvas");
        }
        else
        {
            Assert.AreEqual("document-canvas-content-control-picture", active, "an enabled picture select is the first control");
        }

        await noEditor.Context.CloseAsync();
    }

    // ─── 4. one confirmation in the link and image sheets ────────────────────

    [TestMethod]
    [Description("Link panel: the footer holds Apply / Remove / Cancel - a popover end-aligned, a phone sheet stacked at full width with NO core Done - and the URL field has the focus on open; axe clean")]
    public async Task LinkPanel_HasOneFooter_AndNoSecondDone()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("1024-touch", 1024, 768, true), ("390", 390, 844, true) })
        {
            foreach (var dark in new[] { false, true })
            {
                var page = await OpenEditorAsync(ContractDocumentId, width, height, touch, dark);
                await ClickPopupItemAsync(page, "document-link", "Link");
                var dialog = page.GetByTestId("document-link-dialog");
                await Assertions.Expect(dialog).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await Assertions.Expect(page.GetByTestId("document-link-url")).ToBeFocusedAsync(new() { Timeout = 10_000 });
                var surface = name == "390" ? page.Locator(".tm-overlay-panel-sheet").First : dialog;
                await WaitForLayoutToSettleAsync(page, name == "390" ? ".tm-overlay-panel-sheet" : "[data-testid='document-link-dialog']");

                Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet__done:visible").CountAsync(), $"{name}: no second confirmation next to Apply / Cancel");
                var footer = surface.Locator(".tm-document-floating-panel__footer");
                var apply = footer.GetByTestId("document-apply-link");
                var cancel = footer.GetByTestId("document-link-cancel");
                await Assertions.Expect(apply).ToBeVisibleAsync();
                await Assertions.Expect(cancel).ToBeVisibleAsync();
                Assert.AreEqual(0, await surface.Locator(".tm-document-link-form [data-testid='document-apply-link']").CountAsync(), $"{name}: the actions are not inside the form any more");

                var order = await footer.Locator("button").EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-testid'))");
                Assert.AreEqual("document-apply-link", order[0], $"{name}: the primary leads the footer");
                Assert.AreEqual("document-link-cancel", order[^1], $"{name}: Cancel is last");
                await Assertions.Expect(cancel).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("tm-btn-ghost"));
                var footerBox = (await footer.BoundingBoxAsync())!;
                var applyBox = (await apply.BoundingBoxAsync())!;
                var cancelBox = (await cancel.BoundingBoxAsync())!;
                if (name == "390")
                {
                    Assert.IsTrue(applyBox.Width >= footerBox.Width * 0.9 && cancelBox.Width >= footerBox.Width * 0.9, $"{name}: the sheet buttons are full width ({applyBox.Width}, {cancelBox.Width} of {footerBox.Width})");
                    Assert.IsTrue(cancelBox.Y >= applyBox.Y + applyBox.Height - 0.5, $"{name}: stacked, the primary first");
                    Assert.IsTrue(applyBox.Height >= 43.5, $"{name}: a finger-sized target ({applyBox.Height})");
                }
                else
                {
                    var last = cancelBox.X + cancelBox.Width;
                    Assert.IsTrue(footerBox.X + footerBox.Width - last <= 24, $"{name}: the actions are aligned to the end of the footer (gap {footerBox.X + footerBox.Width - last})");
                    Assert.IsTrue(Math.Abs(applyBox.Y - cancelBox.Y) < 2, $"{name}: one row");
                }

                await page.GetByTestId("document-link-url").FillAsync("https://example.com/odkaz");
                await CaptureAsync(page, surface, $"link-footer-{name}-{(dark ? "dark" : "light")}");

                if (!dark)
                {
                    await AssertAxeAsync(page, name == "390" ? ".tm-overlay-panel-sheet" : "[data-testid='document-link-dialog']", $"link panel ({name})");
                }

                await cancel.ClickAsync();
                await Assertions.Expect(dialog).ToBeHiddenAsync(new() { Timeout = 10_000 });
                await page.Context.CloseAsync();
            }
        }
    }

    // ─── 5. reading reflow gutter ────────────────────────────────────────────

    [TestMethod]
    [Description("Phone reading reflow: the text starts the token gutter (12 px on a phone container) from the screen edge - at most the mockup + 4 px - with an overlay scrollbar emulated; nothing scrolls sideways")]
    public async Task PhoneReflow_TextColumn_KeepsTheTokenGutter_WithAnOverlayScrollbar()
    {
        foreach (var (name, width, height, token) in new[] { ("390", 390, 844, 12.0), ("320", 320, 640, 12.0) })
        {
            var page = await OpenEditorAsync(ContractDocumentId, width, height, touch: true, dark: false, overlayScrollbars: true);
            await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-reflow') === 'true'""", 20_000);
            await ScrollIntoTheDocumentAsync(page);

            var measure = await page.EvaluateAsync<System.Text.Json.JsonElement>(
                """
                () => {
                    const probe = document.createElement('div');
                    probe.style.cssText = 'position:absolute;visibility:hidden;padding-left:var(--tm-document-reflow-gutter, 0px)';
                    document.querySelector('[data-testid="document-canvas-engine-host"]').appendChild(probe);
                    const tokenPx = parseFloat(getComputedStyle(probe).paddingLeft);
                    probe.remove();
                    // the text rects ON SCREEN (the overlay nodes of pages off screen may still hold the previous layout): the FLUSH-LEFT lines start at the gutter, a centred
                    // title or an indented list item starts further in
                    const rects = [...document.querySelectorAll('[data-canvas-text-rect]')]
                        .filter(n => (n.getAttribute('data-canvas-text') || '').trim().length >= 5 && n.getBoundingClientRect().height > 8 && n.getBoundingClientRect().bottom > 0 && n.getBoundingClientRect().top < window.innerHeight)
                        .map(n => n.getBoundingClientRect());
                    const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const all = document.querySelectorAll('[data-canvas-text-rect]').length;
                    const hostBox = host.getBoundingClientRect();
                    // measured from the EDGE OF THE EDITOR COLUMN (the demo page puts the editor in a padded card; on a phone that edge is the screen)
                    const columnLeft = hostBox.left + host.clientLeft;
                    return {
                        tokenPx, rectCount: rects.length, allRects: all, columnLeft,
                        textLeft: rects.length ? Math.min(...rects.map(r => r.left)) - columnLeft : -1,
                        textRight: rects.length ? columnLeft + host.clientWidth - Math.max(...rects.map(r => r.right)) : -1,
                        inner: window.innerWidth,
                        hostScrollWidth: host.scrollWidth, hostClientWidth: host.clientWidth,
                        docScroll: document.documentElement.scrollWidth,
                    };
                }
                """);
            var tokenPx = measure.GetProperty("tokenPx").GetDouble();
            var left = measure.GetProperty("textLeft").GetDouble();
            var mockup = width * MockupTextInsetRatio;
            Assert.IsTrue(measure.GetProperty("rectCount").GetInt32() > 0, $"{name}: the first screen has text rects: {measure}");
            Assert.AreEqual(token, tokenPx, 0.5, $"{name}: the token resolves to {token} px: {measure}");
            Assert.IsTrue(left <= mockup + 4, $"{name}: the text starts {left:0.#} px from the edge, the mockup {mockup:0.#} px + 4: {measure}");
            Assert.IsTrue(Math.Abs(left - token) <= 2.5, $"{name}: the text starts the token gutter ({token} px) from the edge, not {left:0.#}: {measure}");
            Assert.IsTrue(measure.GetProperty("hostScrollWidth").GetDouble() <= measure.GetProperty("hostClientWidth").GetDouble() + 1, $"{name}: no sideways scroll of the document column: {measure}");
            Assert.IsTrue(measure.GetProperty("docScroll").GetDouble() <= measure.GetProperty("inner").GetDouble() + 1, $"{name}: no sideways scroll of the page: {measure}");
            await CaptureAsync(page, page.GetByTestId("document-canvas-engine-host"), $"reflow-gutter-{name}-light");
            await page.Context.CloseAsync();
        }

        // The edge case: a host overrides the token and the engine follows once the reflow measures it again (a round trip through Fit page).
        var overridden = await OpenEditorAsync(ContractDocumentId, 390, 844, touch: true, dark: false, overlayScrollbars: true);
        await WaitForPredicateAsync(overridden, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-reflow') === 'true'""", 20_000);
        await overridden.AddStyleTagAsync(new PageAddStyleTagOptions { Content = ".tm-document-canvas-engine-host { --tm-document-reflow-gutter: 24px !important; }" });
        await overridden.GetByTestId("document-zoom-pill-button").ClickAsync();
        await overridden.GetByTestId("document-zoom-pill-fit-page").ClickAsync();
        await WaitForPredicateAsync(overridden, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-reflow') === 'false'""", 20_000);
        await overridden.GetByTestId("document-zoom-pill-button").ClickAsync();
        await overridden.GetByTestId("document-zoom-pill-reflow").ClickAsync();
        await WaitForPredicateAsync(overridden, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-reflow') === 'true'""", 20_000);
        await ScrollIntoTheDocumentAsync(overridden);
        // the galley is laid out again for the new token (progressive: wait for the state, not for a delay)
        const string overriddenLeft = """
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const lefts = [...document.querySelectorAll('[data-canvas-text-rect]')]
                    .filter(n => (n.getAttribute('data-canvas-text') || '').trim().length >= 5 && n.getBoundingClientRect().height > 8 && n.getBoundingClientRect().bottom > 0 && n.getBoundingClientRect().top < window.innerHeight)
                    .map(n => n.getBoundingClientRect().left);
                return lefts.length ? Math.min(...lefts) - (host.getBoundingClientRect().left + host.clientLeft) : -1;
            }
            """;
        try
        {
            await WaitForPredicateAsync(overridden, $"() => Math.abs(({overriddenLeft})() - 24) <= 2.5", 15_000);
        }
        catch (TimeoutException)
        {
            var now = await overridden.EvaluateAsync<double>($"({overriddenLeft})");
            var tokenNow = await overridden.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-testid=\"document-canvas-engine-host\"]')).getPropertyValue('--tm-document-reflow-gutter')");
            var reflow = await overridden.EvaluateAsync<string>("() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-reflow') + ' scale=' + document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-zoom-percent')");
            Assert.Fail($"a host token of 24 px moves the text column: left now {now:0.#}, host token '{tokenNow}', reflow {reflow}");
        }
        await overridden.Context.CloseAsync();
    }

    // ─── helpers ─────────────────────────────────────────────────────────────

    // The demo page has its own chrome above the editor: bring the first lines of the document into the viewport and let the galley paint them.
    private static async Task ScrollIntoTheDocumentAsync(IPage page)
    {
        await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-engine-host\"]').scrollIntoView({ block: 'start', behavior: 'instant' })");
        await WaitForPredicateAsync(page, """
            () => [...document.querySelectorAll('[data-canvas-text-rect]')].some(n => { const r = n.getBoundingClientRect(); return r.height > 8 && r.bottom > 0 && r.top < window.innerHeight && (n.getAttribute('data-canvas-text') || '').trim().length >= 5; })
            """, 20_000);
        await page.WaitForTimeoutAsync(300);
    }

    private async Task<IPage> OpenEditorAsync(string documentId, int width, int height, bool touch, bool dark, string? culture = null, bool overlayScrollbars = false)
    {
        var options = ContextOptions(width, height, touch);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        if (culture is not null)
        {
            // The demo reads its culture from localStorage (the language switcher writes it).
            await context.AddInitScriptAsync($"localStorage.setItem('tm-demo-culture', '{culture}')");
        }

        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={documentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        if (overlayScrollbars)
        {
            // Desktop Chromium paints a classic scrollbar that a phone does not: emulate the overlay one (no space taken) the way a phone browser has it.
            await page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "html, body, * { scrollbar-width: none !important; } *::-webkit-scrollbar { display: none !important; }" });
        }

        await page.WaitForTimeoutAsync(600);
        await SetThemeAsync(page, dark);
        return page;
    }

    private async Task<IPage> OpenContentControlsAsync(int width, int height, bool touch, bool dark)
    {
        var options = ContextOptions(width, height, touch);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={ContentControlsDocumentId}&showToolbar=true", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-host\"][data-canvas-engine-ready=\"true\"]')", 60_000);
        await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'""", 60_000);
        await WaitForRibbonToSettleAsync(page);
        await SetThemeAsync(page, dark);
        return page;
    }

    private static async Task SetThemeAsync(IPage page, bool dark)
    {
        if (dark)
        {
            await ApplyDarkThemeAsync(page);
        }
        else
        {
            await ApplyLightThemeAsync(page);
        }
    }

    private static Task FocusFieldAsync(IPage page, string controlId)
        => page.EvaluateAsync(
            """
            async (controlId) => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const module = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                module.execCommand(handle, 'focusContentControl', JSON.stringify({ controlId }));
            }
            """,
            controlId);

    private static async Task AssertAxeAsync(IPage page, string selector, string label)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async (selector) => {
                const host = document.querySelector(selector) || document.body;
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'best-practice'] },
                    resultTypes: ['violations']
                });
                return result.violations
                    .filter(v => ['critical', 'serious', 'moderate'].includes(v.impact))
                    // the page-level rules do not belong to one surface
                    .filter(v => !['region', 'landmark-one-main', 'page-has-heading-one'].includes(v.id))
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """,
            selector);
        Assert.AreEqual(0, violations.Length, $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// A VIEWPORT capture clipped to the surface (an element capture taller than the viewport makes Chromium emulate the viewport, which closes a popover that closes on resize),
    /// taken with the mouse moved away so no hover state is baked in. Only with <c>TM_WRITE_BASELINES</c>.
    /// </summary>
    private static async Task CaptureAsync(IPage page, ILocator surface, string name, bool fullViewport = false)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(350);
        if (fullViewport)
        {
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory(), name + ".png"), Type = ScreenshotType.Png });
            return;
        }

        var box = await surface.BoundingBoxAsync();
        var size = page.ViewportSize!;
        var left = Math.Max(0, box!.X - 8);
        var top = Math.Max(0, box.Y - 8);
        var right = Math.Min(size.Width, box.X + box.Width + 8);
        var bottom = Math.Min(size.Height, box.Y + box.Height + 8);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory(), name + ".png"),
            Type = ScreenshotType.Png,
            Clip = new Clip { X = (float)left, Y = (float)top, Width = (float)Math.Max(1, right - left), Height = (float)Math.Max(1, bottom - top) },
        });
    }

    private static string OutputDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        var path = Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-40");
        Directory.CreateDirectory(path);
        return path;
    }
}
