using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 34 (core candidates): the token panel with the core <c>TokenAutocomplete</c> in its Inline mode (decision CORE-TOKEN-AUTOCOMPLETE-INLINE)
/// and the editor's command palette - the core <c>TmCommandPalette</c> - with a disabled command that shows its reason (decision CORE-COMMAND-PALETTE-DISABLED-ITEMS), in light and dark.
/// Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-34/</c>. The assertions run in the same pass
/// (the inline list is in flow and carries the core modifier; the disabled option is aria-disabled, has its reason and does not run).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase34CaptureE2ETests : BaselineGeneratorTestBase
{
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-34");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private static readonly (string Name, int Width, int Height, bool Touch)[] TokenViewports =
    [
        ("1440", 1440, 900, false),
        ("1024-touch", 1024, 768, true),
        ("390", 390, 844, true),
    ];

    [TestMethod]
    [Description("The token panel: the core TokenAutocomplete in Inline mode - in flow, no second card, a combobox filter over a listbox, the keyboard highlight on a middle row - at 1440 / 1024 touch / 390, light and dark")]
    public async Task CaptureTokenPanelInline()
    {
        foreach (var (name, width, height, touch) in TokenViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(width, height, dark, touch);
                await ClickPopupItemAsync(page, "document-ribbon-tab-insert", "");
                await ClickPopupItemAsync(page, "document-insert-menu", "Insert");
                var panel = page.GetByTestId("document-token-insert-panel");
                await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
                var options = page.Locator("[role=listbox] [role=option]");
                await Assertions.Expect(options.First).ToBeVisibleAsync(new() { Timeout = 10_000 });

                var list = page.Locator("[role=listbox].tm-rte-token-dropdown").First;
                await Assertions.Expect(list).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("tm-rte-token-dropdown--inline"));
                Assert.AreEqual("static", await list.EvaluateAsync<string>("e => getComputedStyle(e).position"), $"{name}/{theme}: the inline list is in flow");
                Assert.AreEqual("0px", await list.EvaluateAsync<string>("e => getComputedStyle(e).borderTopWidth"), $"{name}/{theme}: the inline list draws no second card");

                // the filter is a combobox over the listbox: the arrows move the highlight (a MIDDLE row for the capture), aria-activedescendant names it
                var filter = page.GetByTestId("document-token-insert-filter");
                Assert.AreEqual("combobox", await filter.GetAttributeAsync("role"));
                Assert.AreEqual(await list.GetAttributeAsync("id"), await filter.GetAttributeAsync("aria-controls"));
                await filter.FocusAsync();
                // three presses: a row well inside the list, so the capture is not taken at the first scroll step
                for (var i = 0; i < 3; i++)
                {
                    await page.Keyboard.PressAsync("ArrowDown");
                }

                var active = options.Nth(3);
                await Assertions.Expect(active).ToHaveAttributeAsync("aria-selected", "true");
                await Assertions.Expect(filter).ToHaveAttributeAsync("aria-activedescendant", await active.GetAttributeAsync("id") ?? "?");

                if (width < 640)
                {
                    await WaitForAnimationsToFinishAsync(page, ".tm-overlay-panel-sheet");
                }

                var surface = width < 640 ? ".tm-overlay-panel-sheet" : "[data-testid='document-token-insert-panel']";
                await WaitForAnimationsToFinishAsync(page, surface);
                await WaitForLayoutToSettleAsync(page, surface);
                await page.Locator(surface).First.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"token-panel-inline-{name}-{theme}.png"), Type = ScreenshotType.Png });
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The command palette (core TmCommandPalette) with a disabled command: the keyboard reaches it (focus ring, no hover wash), its reason replaces the description, Enter runs nothing - light and dark")]
    public async Task CaptureCommandPaletteWithADisabledItem()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync(1440, 900, dark, touch: false);
            await page.GetByTestId("document-canvas-engine-host").ClickAsync(new() { Position = new() { X = 40, Y = 60 } });
            var text = await CanvasTextAsync(page);
            await page.Keyboard.PressAsync("Control+Shift+P");
            var palette = page.GetByTestId("document-command-palette");
            await Assertions.Expect(palette).ToBeVisibleAsync(new() { Timeout = 10_000 });

            var disabled = page.Locator("[data-testid='document-command-palette-item'][aria-disabled='true']");
            Assert.IsTrue(await disabled.CountAsync() > 0, $"{theme}: with nothing selected the palette lists at least one disabled command");
            var target = page.Locator("[data-testid='document-command-palette-item'][data-command='redo']");
            await Assertions.Expect(target).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(target.Locator(".tm-command-palette-disabled-reason")).ToHaveTextAsync("Nothing to redo");

            // the pointer is parked away from the list, so the only cue on the disabled option is the keyboard focus ring
            await page.Mouse.MoveAsync(5, 5);
            var targetId = await target.GetAttributeAsync("id");
            for (var i = 0; i < 400 && await target.GetAttributeAsync("aria-selected") != "true"; i++)
            {
                await page.Keyboard.PressAsync("ArrowDown");
            }

            await Assertions.Expect(target).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(target).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("tm-command-palette-item-focused"));
            await Assertions.Expect(page.GetByTestId("document-command-palette-search")).ToHaveAttributeAsync("aria-activedescendant", targetId ?? "?");

            // Enter on the disabled option: the palette stays open and the document is unchanged
            await page.Keyboard.PressAsync("Enter");
            await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve())))");
            await Assertions.Expect(palette).ToBeVisibleAsync();
            await Assertions.Expect(target).ToHaveAttributeAsync("aria-selected", "true");
            Assert.AreEqual(text, await CanvasTextAsync(page), $"{theme}: Enter on a disabled command changes nothing");

            await WaitForAnimationsToFinishAsync(page, "[data-testid='document-command-palette']");
            await WaitForLayoutToSettleAsync(page, "[data-testid='document-command-palette']");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"command-palette-disabled-item-1440-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    private static Task<string> CanvasTextAsync(IPage page)
        => page.EvaluateAsync<string>("() => [...document.querySelectorAll('[data-canvas-text-rect]')].map(e => e.textContent).join('|')");

    private async Task<IPage> OpenAsync(int width, int height, bool dark, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-toolbar"]')
            """, 60_000);
        await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'""", 60_000);
        await WaitForRibbonToSettleAsync(page);
        if (dark)
        {
            await ApplyThemeAsync(page, dark: true, indigo: false);
        }

        return page;
    }
}
