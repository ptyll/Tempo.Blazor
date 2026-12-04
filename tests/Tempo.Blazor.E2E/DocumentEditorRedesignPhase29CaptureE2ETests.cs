using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 29: screenshots for the UX review - the tooltip of the reason of a disabled ribbon command on KEYBOARD focus (the View tab while comparing
/// versions) and the wrap tiles / alignment of the image inspector as radio groups, each in light, dark and forced colors. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-29/</c>. The behaviour is asserted in <see cref="DocumentEditorRibbonE2ETests"/> and
/// <see cref="DocumentEditorRedesignPhase29E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase29CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-29");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The reason tooltip of a disabled ribbon command on keyboard focus, light")]
    public Task CaptureReasonTooltip_Light() => CaptureReasonTooltipAsync("light", dark: false, forced: false);

    [TestMethod]
    [Description("The reason tooltip of a disabled ribbon command on keyboard focus, dark")]
    public Task CaptureReasonTooltip_Dark() => CaptureReasonTooltipAsync("dark", dark: true, forced: false);

    [TestMethod]
    [Description("The reason tooltip of a disabled ribbon command on keyboard focus, forced colors")]
    public Task CaptureReasonTooltip_ForcedColors() => CaptureReasonTooltipAsync("forced-colors", dark: false, forced: true);

    [TestMethod]
    [Description("The image inspector wrap tiles and alignment as radio groups: the checked radio, and the keyboard focus after an arrow, light / dark / forced colors")]
    public async Task CaptureImageTilesRadioGroups()
    {
        foreach (var (mode, dark, forced) in new[] { ("light", false, false), ("dark", true, false), ("forced-colors", false, true) })
        {
            var page = await OpenAsync(1440, 900, dark, forced);
            var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id='contract-inline-image']");
            await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
            await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var section = page.GetByTestId("document-image-inspector-section-wrap");
            var position = page.GetByTestId("document-image-inspector-section-position");
            await section.ScrollIntoViewIfNeededAsync();
            await page.WaitForTimeoutAsync(400);
            await section.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-tiles-radiogroup-{mode}.png"), Type = ScreenshotType.Png });

            // a keyboard user: the focus ring on the checked tile, then an arrow moves both the focus and the checked state
            await page.Keyboard.PressAsync("Shift");
            await page.Locator("[data-testid^='document-image-inspector-wrap-'][aria-checked='true']").FocusAsync();
            await page.WaitForTimeoutAsync(300);
            await section.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-tiles-radiogroup-{mode}-focus.png"), Type = ScreenshotType.Png });
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(500);
            await section.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-tiles-radiogroup-{mode}-keyboard.png"), Type = ScreenshotType.Png });

            await position.ScrollIntoViewIfNeededAsync();
            await page.Keyboard.PressAsync("Shift");
            await page.Locator("[data-testid^='document-image-inspector-align-'][aria-checked='true']").FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(500);
            await position.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-alignment-radiogroup-{mode}-keyboard.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The reason tooltip of the FIRST and the LAST ribbon stop of a read-only editor (inside the window), the header Save, and a 390 px phone tap")]
    public async Task CaptureReasonTooltipEdges()
    {
        foreach (var (name, width, height, touch) in new[] { ("desktop", 1440, 900, false), ("phone-390", 390, 844, true) })
        {
            var page = await OpenAsync(width, height, dark: false, forcedColors: false, touch);
            await page.GetByTestId("document-editor-readonly").ClickAsync();
            var stops = page.Locator("[data-testid='document-ribbon-toolbar'] .tm-toolbar-btn[data-tm-reason]:visible");
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-ribbon-toolbar\"] .tm-toolbar-btn[data-tm-reason]').length >= 4", 15_000);
            var count = await stops.CountAsync();
            foreach (var (label, index) in new[] { ("first", 0), ("last", count - 1) })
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
                    await page.Keyboard.PressAsync("Shift");
                    await stop.FocusAsync();
                }

                var card = stop.Locator(".tm-toolbar-btn-reason");
                await Assertions.Expect(card).ToContainTextAsync("Read-only");
                await page.WaitForTimeoutAsync(300);
                await page.EvaluateAsync("() => document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' })");
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"reason-tooltip-{name}-{label}.png"), Type = ScreenshotType.Png, FullPage = false });
            }

            var save = page.GetByTestId("document-save").First;
            if (!touch && await save.IsVisibleAsync())
            {
                await save.FocusAsync();
                await page.WaitForTimeoutAsync(300);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, "reason-tooltip-header-save.png"), Type = ScreenshotType.Png, FullPage = false });
            }

            await page.Context.CloseAsync();
        }
    }

    private async Task CaptureReasonTooltipAsync(string mode, bool dark, bool forced)
    {
        var page = await OpenAsync(1600, 900, dark, forced);
        await DocumentEditorRedesignPhase7E2ETests.CreateTwoVersionsAsync(page);
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Draft").GetByTestId("document-version-diff-base").ClickAsync();
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Final").GetByTestId("document-version-diff-compare").ClickAsync();
        await page.GetByTestId("document-version-show-diff").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await ClickRibbonAsync(page, "document-ribbon-tab-view");

        // The keyboard path: the tab, Tab into the command row, the roving arrows to the disabled Ruler command.
        await page.GetByTestId("document-ribbon-tab-view").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        for (var step = 0; step < 80; step++)
        {
            if (await page.EvaluateAsync<bool>("() => document.activeElement?.getAttribute('data-testid') === 'document-toggle-ruler'"))
            {
                break;
            }

            await page.Keyboard.PressAsync("ArrowRight");
        }

        var ruler = page.GetByTestId("document-toggle-ruler");
        await Assertions.Expect(ruler).ToBeFocusedAsync();
        await Assertions.Expect(ruler.Locator(".tm-toolbar-btn-reason")).ToContainTextAsync("Not available while comparing versions");
        await page.WaitForTimeoutAsync(400);

        // The ribbon and the card below it (the tooltip opens over the page), clipped so the reviewer judges the tooltip, not the whole editor.
        var bar = await page.GetByTestId("document-ribbon-toolbar").BoundingBoxAsync();
        var card = await ruler.Locator(".tm-toolbar-btn-reason").BoundingBoxAsync();
        var left = Math.Max(0, Math.Min(bar!.X, card!.X) - 8);
        var top = Math.Max(0, bar.Y - 8);
        var right = Math.Max(bar.X + bar.Width, card.X + card.Width) + 8;
        var bottom = card.Y + card.Height + 12;
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, $"reason-tooltip-focus-{mode}.png"),
            Type = ScreenshotType.Png,
            Clip = new Clip { X = (float)left, Y = (float)top, Width = (float)Math.Min(right - left, 1400), Height = (float)(bottom - top) },
        });
        await page.Context.CloseAsync();
    }

    private async Task<IPage> OpenAsync(int width, int height, bool dark, bool forcedColors, bool touch = false)
    {
        var options = ContextOptions(width, height, touch);
        // a steady page and no running transition: the same pixels on every run
        options.ReducedMotion = ReducedMotion.Reduce;
        if (forcedColors)
        {
            options.ForcedColors = ForcedColors.Active;
        }

        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }
}
