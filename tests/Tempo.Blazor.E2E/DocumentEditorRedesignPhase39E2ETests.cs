using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 39 (decisions DE-RIBBON-DISABLED-REASON-ACCESSIBLE widened to the header, TOOLBAR-DISABLED-REASON-CORE, DE-IMAGE-ALIGNMENT-FOLLOWS-THE-PAGE):
/// the quick actions of the document header are aria-disabled stops that state their reason (never a native <c>disabled</c> + <c>title</c>), the phone kebab states the reason as
/// a visible line, and the alignment segments of the image inspector really move the picture - in the model, on the canvas and in the inspector that reads it back. Every
/// surface is scanned with axe; only with <c>TM_WRITE_BASELINES</c> the captures land in <c>__screenshots__/document-editor-redesign/phase-39/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase39E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string ImageSelector = "[data-canvas-object][data-object-id='contract-inline-image']";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Header: Undo / Redo / Save of a fresh document are aria-disabled stops described by their reason (no native disabled, no native title), reachable by Tab, dismissed by Escape; axe clean")]
    public async Task Header_DisabledQuickActions_AreAriaDisabledStops_WithAReason()
    {
        foreach (var dark in new[] { false, true })
        {
            var page = await OpenAsync(1440, 900, dark, touch: false);
            var header = page.GetByTestId("document-header");
            Assert.AreEqual(0, await header.Locator("button[disabled]").CountAsync(), "no quick action of the header is a native disabled button");

            var undo = page.GetByTestId("document-undo");
            await Assertions.Expect(undo).ToHaveAttributeAsync("aria-disabled", "true");
            Assert.IsNull(await undo.GetAttributeAsync("disabled"));
            Assert.IsNull(await undo.GetAttributeAsync("title"), "the reason is the description, never a native title");
            var describedBy = await undo.GetAttributeAsync("aria-describedby");
            Assert.IsFalse(string.IsNullOrWhiteSpace(describedBy));
            StringAssert.Contains(await page.Locator("#" + describedBy).TextContentAsync() ?? string.Empty, "Nothing to undo");

            // The keyboard path: the stop is in the Tab order and its reason opens on focus.
            await page.Keyboard.PressAsync("Shift");
            await undo.FocusAsync();
            await Assertions.Expect(undo).ToBeFocusedAsync();
            await ExpectCardWidthAsync(undo, open: true);
            await Assertions.Expect(undo.Locator(".tm-toolbar-btn-reason")).ToContainTextAsync("Nothing to undo");
            await CaptureAsync(page, header, $"header-undo-reason-{(dark ? "dark" : "light")}");

            // Escape dismisses the card without moving the focus; Enter / Space run nothing.
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(undo).ToHaveAttributeAsync("data-tm-reason-dismissed", "true");
            await Assertions.Expect(undo).ToBeFocusedAsync();
            await ExpectCardWidthAsync(undo, open: false);
            await page.Keyboard.PressAsync("Enter");
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(undo).ToHaveAttributeAsync("aria-disabled", "true");

            // A read-only document disables Save too, with its own reason (the card grows inward from the trailing edge).
            await page.GetByTestId("document-editor-readonly").ClickAsync();
            await ExpectCardWidthAsync(undo, open: false); // the card the Enter / Space above revealed has closed (a tap card lasts ~4 s)
            var save = page.GetByTestId("document-save");
            await Assertions.Expect(save).ToHaveAttributeAsync("aria-disabled", "true");
            Assert.AreEqual(0, await header.Locator("button[disabled]").CountAsync(), "read-only: still no native disabled button in the header");
            await page.Keyboard.PressAsync("Shift");
            await save.FocusAsync();
            await ExpectCardWidthAsync(save, open: true);
            await Assertions.Expect(save.Locator(".tm-toolbar-btn-reason")).ToContainTextAsync("Read-only");
            await CaptureAsync(page, header, $"header-save-readonly-reason-{(dark ? "dark" : "light")}");

            await AssertAxeAsync(page, "[data-testid='document-header']", $"header ({(dark ? "dark" : "light")})");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The densest phone header (320 px): Undo / Redo live in the kebab as aria-disabled stops whose reason is a static line under the label (visible without a tap); axe clean")]
    public async Task Kebab_DisabledQuickActions_AreAriaDisabledStops_WithAStaticReasonLine()
    {
        foreach (var dark in new[] { false, true })
        {
            var page = await OpenAsync(320, 640, dark, touch: true);
            await page.GetByTestId("document-header-kebab").ClickAsync();
            var panel = page.GetByTestId("document-header-kebab-panel");
            await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await WaitForLayoutToSettleAsync(page, "[data-testid='document-header-kebab-panel']");

            var boxes = new Dictionary<string, (Microsoft.Playwright.LocatorBoundingBoxResult Row, Microsoft.Playwright.LocatorBoundingBoxResult Line)>();
            foreach (var (id, reason) in new[] { ("document-undo", "Nothing to undo"), ("document-redo", "Nothing to redo") })
            {
                var item = panel.GetByTestId(id);
                await Assertions.Expect(item).ToHaveAttributeAsync("aria-disabled", "true");
                Assert.IsNull(await item.GetAttributeAsync("disabled"), $"{id}: not a native disabled button");
                Assert.IsNull(await item.GetAttributeAsync("title"), $"{id}: no native title");
                var describedBy = await item.GetAttributeAsync("aria-describedby");
                var line = page.Locator("#" + describedBy);
                StringAssert.Contains(await line.TextContentAsync() ?? string.Empty, reason, $"{id}: the reason is the description");

                // visible WITHOUT a tap: a real line under the label, the tooltip's "Label: " prefix not shown
                await Assertions.Expect(item).Not.ToHaveAttributeAsync("data-tm-reason-open", "true");
                var lineBox = await line.BoundingBoxAsync();
                var rowBox = await item.BoundingBoxAsync();
                Assert.IsTrue(lineBox is { Width: > 40, Height: > 6 }, $"{id}: the reason is a visible line ({lineBox?.Width}x{lineBox?.Height})");
                Assert.IsTrue(lineBox!.Y >= rowBox!.Y && lineBox.Y + lineBox.Height <= rowBox.Y + rowBox.Height + 0.5, $"{id}: the line sits inside its own row");
                Assert.AreEqual("none", await line.Locator("[aria-hidden='true']").EvaluateAsync<string>("e => getComputedStyle(e).display"), $"{id}: the \"Label: \" prefix is not shown");
                var visibleText = await line.EvaluateAsync<string>("e => e.innerText");
                Assert.IsFalse(visibleText.Contains(':'), $"{id}: only the reason is shown ({visibleText})");
                boxes[id] = (rowBox, lineBox);
            }

            // The Redo row does not intersect anything Undo owns (its row and its reason line), and the rows do not overlap each other.
            var undo = boxes["document-undo"];
            var redo = boxes["document-redo"];
            Assert.IsTrue(redo.Row.Y >= undo.Row.Y + undo.Row.Height - 0.5, "the Redo row starts below the Undo row");
            Assert.IsTrue(redo.Row.Y >= undo.Line.Y + undo.Line.Height - 0.5, "the Redo row does not intersect the Undo reason line");
            Assert.IsTrue(redo.Line.Y >= undo.Line.Y + undo.Line.Height - 0.5, "nor does the Redo reason line");

            var rows = await panel.Locator(".tm-btn").EvaluateAllAsync<double[][]>("els => els.map(e => { const r = e.getBoundingClientRect(); return [r.height, e.getAttribute('aria-disabled') === 'true' ? 1 : 0, r.width]; })");
            foreach (var state in new[] { 0.0, 1.0 })
            {
                var group = rows.Where(r => r[1] == state).ToArray();
                Assert.IsTrue(group.Length == 0 || group.All(r => Math.Abs(r[0] - group[0][0]) < 1), "one height per state: " + string.Join(", ", group.Select(r => r[0])));
            }

            Assert.IsTrue(rows.All(r => r[0] >= 43.5 && Math.Abs(r[2] - rows[0][2]) < 1), "every row is a full-width touch target");

            // A tap on a disabled item runs nothing and keeps the kebab open.
            await panel.GetByTestId("document-undo").TapAsync(new() { Force = true });
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await CaptureAsync(page, panel, $"kebab-disabled-reasons-320-{(dark ? "dark" : "light")}");
            await AssertAxeAsync(page, "[data-testid='document-header-kebab-panel']", $"kebab ({(dark ? "dark" : "light")})");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Image inspector: Start / Center / End move the picture in the model AND on the canvas, the inspector reads it back (aria-checked), by click and by arrows, and Undo restores it")]
    public async Task ImageInspector_Alignment_MovesThePicture_InTheModelOnTheCanvasAndInTheInspector()
    {
        foreach (var dark in new[] { false, true })
        {
            // 1600: a docked inspector beside the page (the 1440 viewport's editor keeps it over the page's right edge, where an end-aligned picture would hide)
            var page = await OpenAsync(1600, 900, dark, touch: false);
            var image = await ScrollToImageAsync(page);
            await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
            await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var mode = dark ? "dark" : "light";

            // The demo paragraph is centred: the inspector shows what the page shows.
            await ExpectCheckedAsync(page, "center");

            // An inline picture sits in its paragraph: no offset, no anchor paragraph, no anchor lock (hidden, not disabled), and the alignment says what it moves.
            foreach (var hidden in new[] { "position-x", "position-y", "anchor-paragraph", "lock-anchor" })
            {
                Assert.AreEqual(0, await page.GetByTestId($"document-image-inspector-{hidden}").CountAsync(), $"{hidden} is not offered for an inline picture");
            }

            var hint = page.GetByTestId("document-image-inspector-align-hint");
            await Assertions.Expect(hint).ToHaveTextAsync("Aligns the paragraph the picture sits in");
            var describedBy = await page.GetByTestId("document-image-inspector-align-start").Locator("xpath=..").GetAttributeAsync("aria-describedby");
            Assert.AreEqual(await hint.GetAttributeAsync("id"), describedBy, "the alignment radiogroup is described by the hint");
            var centre = await ReadImageAsync(page);
            Assert.AreEqual(1, centre.ParagraphAlignment, "the demo picture's paragraph is centred");
            Assert.IsTrue(centre.X > 96 + 20, $"centred on the page, not pinned to the left edge (x {centre.X})");
            await CaptureImageAsync(page, $"image-alignment-center-{mode}");

            // End by CLICK: the model, the canvas and the inspector agree.
            await page.GetByTestId("document-image-inspector-align-end").ClickAsync();
            await ExpectCheckedAsync(page, "end");
            var end = await ReadImageAsync(page);
            await AssertActionBarInsideThePageAsync(page);
            Assert.AreEqual(2, end.ParagraphAlignment, "the model: the paragraph is right aligned");
            Assert.IsTrue(end.X > centre.X + 40, $"the canvas: the picture moved right ({centre.X} -> {end.X})");
            await CaptureImageAsync(page, $"image-alignment-end-{mode}");

            // Start by CLICK.
            await page.GetByTestId("document-image-inspector-align-start").ClickAsync();
            await ExpectCheckedAsync(page, "start");
            var start = await ReadImageAsync(page);
            Assert.AreEqual(0, start.ParagraphAlignment);
            Assert.IsTrue(start.X < centre.X - 40, $"the canvas: the picture moved left ({centre.X} -> {start.X})");
            await CaptureImageAsync(page, $"image-alignment-start-{mode}");

            // The keyboard path: the arrows move the focus AND the choice (the focus stays on the radio).
            await page.Keyboard.PressAsync("Shift");
            await page.GetByTestId("document-image-inspector-align-start").FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await ExpectCheckedAsync(page, "center");
            await Assertions.Expect(page.GetByTestId("document-image-inspector-align-center")).ToBeFocusedAsync();
            Assert.AreEqual(1, (await ReadImageAsync(page)).ParagraphAlignment);
            await page.Keyboard.PressAsync("End");
            await ExpectCheckedAsync(page, "end");
            await Assertions.Expect(page.GetByTestId("document-image-inspector-align-end")).ToBeFocusedAsync();
            Assert.AreEqual(2, (await ReadImageAsync(page)).ParagraphAlignment);

            // Undo is one step: the picture and the inspector go back to the previous alignment.
            await page.GetByTestId("document-undo").ClickAsync();
            await ExpectCheckedAsync(page, "center");
            Assert.AreEqual(1, (await ReadImageAsync(page)).ParagraphAlignment);

            await AssertAxeAsync(page, "[data-testid='document-image-inspector']", $"image inspector ({mode})");
            await page.Context.CloseAsync();
        }
    }

    // The reason card is a visually hidden 1 px span until it opens, and Playwright counts that as "visible": the OPEN state is a real box.
    private static async Task ExpectCardWidthAsync(ILocator owner, bool open)
    {
        var card = owner.Locator(".tm-toolbar-btn-reason");
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var box = await card.BoundingBoxAsync();
            if (open ? box is { Width: > 40 } : box is { Width: <= 2 })
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"the reason card is expected to be {(open ? "open" : "hidden")} (box {(await card.BoundingBoxAsync())?.Width})");
    }

    // ── helpers ────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<IPage> OpenAsync(int width, int height, bool dark, bool touch)
    {
        var options = ContextOptions(width, height, touch);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }

    private static Task<(double X, double Y)> ScrollToImageAsync(IPage page)
        => DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, ImageSelector);

    private static async Task ExpectCheckedAsync(IPage page, string which)
    {
        foreach (var option in new[] { "start", "center", "end" })
        {
            await Assertions.Expect(page.GetByTestId($"document-image-inspector-align-{option}"))
                .ToHaveAttributeAsync("aria-checked", option == which ? "true" : "false", new() { Timeout = 10_000 });
        }
    }

    /// <summary>The image action bar (the object card) stays inside the page the picture is on: an end-aligned picture used to push it out past the page's right edge.</summary>
    private static async Task AssertActionBarInsideThePageAsync(IPage page)
    {
        // a click in the inspector may have scrolled the page: the picture (and with it its card) must be in view to be judged
        await ScrollToImageAsync(page);
        var card = page.GetByTestId("document-mini-toolbar");
        await Assertions.Expect(card).ToBeVisibleAsync(new() { Timeout = 10_000 });
        // the card is re-placed when the selection report arrives: wait for it to stop moving
        LocatorBoundingBoxResult? box = null;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            var next = await card.BoundingBoxAsync();
            if (box is not null && next is not null && Math.Abs(next.X - box.X) < 0.5 && Math.Abs(next.Y - box.Y) < 0.5)
            {
                box = next;
                break;
            }

            box = next;
            await page.WaitForTimeoutAsync(150);
        }

        var pageBox = await page.EvaluateAsync<LocatorBoundingBoxResult>("""
            () => {
                const image = document.querySelector("[data-canvas-object][data-object-id='contract-inline-image']").getBoundingClientRect();
                const cx = image.left + image.width / 2, cy = image.top + image.height / 2;
                const pages = [...document.querySelectorAll('[data-testid="document-canvas-page"]')].map(p => p.getBoundingClientRect());
                const r = pages.find(p => cx >= p.left && cx <= p.right && cy >= p.top && cy <= p.bottom);
                return { x: r.left, y: r.top, width: r.width, height: r.height };
            }
            """);
        Assert.IsTrue(box!.X >= pageBox.X - 0.5 && box.X + box.Width <= pageBox.X + pageBox.Width + 0.5,
            $"the action bar ({box.X:N0}..{box.X + box.Width:N0}) stays inside the page ({pageBox.X:N0}..{pageBox.X + pageBox.Width:N0})");
    }

    private sealed record ImageState(double X, double Width, int ParagraphAlignment);

    /// <summary>The picture as the ENGINE has it: its resolved rect on the canvas and the alignment of its paragraph in the model.</summary>
    private static async Task<ImageState> ReadImageAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>(
            """
            async () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const module = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                const debug = JSON.parse(module.getRuntimeDebugSnapshotJson(handle) || '{}');
                const layout = debug?.render?.selectionLayout || debug?.layout || {};
                const block = (layout.blocks || []).find(c => String(c?.objectId || c?.object?.objectId || '') === 'contract-inline-image');
                const model = JSON.parse(module.getModelJson(handle) || '{}');
                const paragraph = (model?.body?.blocks || []).find(b => b.id === 'contract-inline-image');
                const raw = paragraph?.paragraphProperties?.alignment ?? paragraph?.paragraphProperties?.Alignment;
                const named = typeof raw === 'number' ? raw : ({ left: 0, center: 1, right: 2, justify: 3 })[String(raw).toLowerCase()];
                return JSON.stringify({ x: Number(block?.rect?.x), width: Number(block?.rect?.width), alignment: named });
            }
            """);
        var state = System.Text.Json.JsonDocument.Parse(json).RootElement;
        return new ImageState(state.GetProperty("x").GetDouble(), state.GetProperty("width").GetDouble(), state.GetProperty("alignment").GetInt32());
    }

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

    /// <summary>Writes a capture of a surface into <c>phase-39/</c> - only when <c>TM_WRITE_BASELINES</c> allows it (the mouse is moved away first).</summary>
    private static async Task CaptureAsync(IPage page, ILocator surface, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(300);
        // a viewport capture clipped to the surface and the card below it: the reason tooltip opens OVER the page, outside the surface's own box
        var box = await surface.BoundingBoxAsync();
        var card = surface.Locator(".tm-toolbar-btn-reason:visible").First;
        var cardBox = await card.CountAsync() > 0 ? await card.BoundingBoxAsync() : null;
        var left = Math.Max(0, box!.X - 8);
        var top = Math.Max(0, box.Y - 8);
        var right = Math.Min(page.ViewportSize!.Width, Math.Max(box.X + box.Width, cardBox is null ? 0 : cardBox.X + cardBox.Width) + 8);
        var bottom = Math.Min(page.ViewportSize!.Height, Math.Max(box.Y + box.Height, cardBox is null ? 0 : cardBox.Y + cardBox.Height) + 12);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory(), name + ".png"),
            Type = ScreenshotType.Png,
            Clip = new Clip { X = (float)left, Y = (float)top, Width = (float)(right - left), Height = (float)(bottom - top) },
        });
    }

    /// <summary>The image inspector next to the picture on its page: one viewport capture of the picture's page strip and the inspector.</summary>
    private static async Task CaptureImageAsync(IPage page, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(400);
        await page.EvaluateAsync("() => document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' })");
        await page.WaitForTimeoutAsync(200);
        var image = await ScrollToImageAsync(page);
        var inspector = await page.GetByTestId("document-image-inspector").BoundingBoxAsync();
        var left = 0f;
        var width = (float)page.ViewportSize!.Width;
        var top = (float)Math.Max(0, image.Y - 170);
        var height = (float)Math.Min(page.ViewportSize.Height - top, 340);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory(), name + ".png"),
            Type = ScreenshotType.Png,
            Clip = new Clip { X = left, Y = top, Width = width, Height = height },
        });
        if (inspector is not null)
        {
            var position = page.GetByTestId("document-image-inspector-section-position");
            await position.ScrollIntoViewIfNeededAsync();
            await page.WaitForTimeoutAsync(200);
            await position.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory(), name + "-inspector.png"), Type = ScreenshotType.Png });
        }
    }

    private static string OutputDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        var path = Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-39");
        Directory.CreateDirectory(path);
        return path;
    }
}
