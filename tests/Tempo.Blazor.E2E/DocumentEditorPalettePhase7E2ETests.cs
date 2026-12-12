using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 48c82ec9 Fáze 7 — equation and symbol palettes: search, recently used, richer catalogues.
/// Behaviour at 1440 and 390 (forced desktop so <c>insertEquation</c> stays on a phone viewport),
/// light and dark. Screenshots land in gitignored TestResults. One context per width; close after the size.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:Ribbon")]
[DoNotParallelize]
public sealed class DocumentEditorPalettePhase7E2ETests : WasmTestBase
{
    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "document-editor-palette-phase7");

    [TestInitialize]
    public async Task ResetAsync()
    {
        Directory.CreateDirectory(ShotDir);
        await DocumentEditorE2EReset.ResetAsync();
    }

    [TestMethod]
    [Description("Equation and symbol palettes: search, recents, richer tiles; 1440 and 390 light+dark, axe clean")]
    public async Task Palettes_SearchAndRecentlyUsed_At1440And390_LightAndDark()
    {
        foreach (var (width, height, touch) in new[] { (1440, 900, false), (390, 844, true) })
        {
            var (page, errors) = await OpenAsync(width, height, touch);
            if (width <= 390)
            {
                await page.GetByTestId("document-editor-layout-mode").SelectOptionAsync("Desktop");
                await WaitForPredicateAsync(page,
                    "() => document.querySelector('.tm-document-editor')?.getAttribute('data-layout') === 'desktop'",
                    15_000);
                await WaitForRibbonToSettleAsync(page);
            }

            foreach (var dark in new[] { false, true })
            {
                await ApplyThemeAsync(page, dark, indigo: false);
                await AssertEquationPaletteAsync(page, width, dark);
                await AssertSymbolPaletteAsync(page, width, dark);
                AssertNoClientErrors(errors, $"palettes {(dark ? "dark" : "light")} {width}");
            }

            await CloseQuietlyAsync(page);
        }
    }

    [TestMethod]
    [Description("Inserting binomial then euro writes both into the canvas model and a11y mirror")]
    public async Task Palettes_InsertBinomialAndEuro_ReadsBackFromCanvas()
    {
        var (page, errors) = await OpenAsync(1440, 900, touch: false);
        try
        {
            await page.GetByTestId("document-ribbon-tab-math").ClickAsync();
            await WaitForRibbonToSettleAsync(page);
            await ClickPopupItemAsync(page, "document-toolbar-equation", "Equation");
            await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-equation-binomial").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });
            await WaitForCanvasMathAsync(page, "delimiter", "n");

            await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
            await WaitForRibbonToSettleAsync(page);
            await ClickPopupItemAsync(page, "document-toolbar-symbol", "Symbol");
            await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-symbol-euro").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });
            await WaitForCanvasTextAsync(page, "€");

            AssertNoClientErrors(errors, "binomial + euro insert");
        }
        finally
        {
            await CloseQuietlyAsync(page);
        }
    }

    private async Task AssertEquationPaletteAsync(IPage page, int width, bool dark)
    {
        await page.GetByTestId("document-ribbon-tab-math").ClickAsync();
        await WaitForRibbonToSettleAsync(page);
        await ClickPopupItemAsync(page, "document-toolbar-equation", "Equation");
        await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-equation-search")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-equation-binomial")).ToBeVisibleAsync();

        var structures = page.GetByTestId("document-equation-structures");
        await page.GetByTestId("document-equation-search").FillAsync("frac");
        await Assertions.Expect(structures.GetByTestId("document-equation-fraction")).ToBeVisibleAsync(new() { Timeout = 5_000 });
        Assert.AreEqual(0, await structures.GetByTestId("document-equation-radical").CountAsync(), "search hides non-matching tiles");

        await page.GetByTestId("document-equation-search").FillAsync("");
        await structures.GetByTestId("document-equation-fraction").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });

        await ClickPopupItemAsync(page, "document-toolbar-equation", "Equation");
        await Assertions.Expect(page.GetByTestId("document-equation-recent")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        StringAssert.Contains(await page.GetByTestId("document-equation-recent").InnerTextAsync(), "Recently used");
        Assert.AreEqual(1, await page.GetByTestId("document-equation-recent").GetByTestId("document-equation-recent-fraction").CountAsync());

        var theme = dark ? "dark" : "light";
        await ShotAsync(page, page.GetByTestId("document-equation-menu"), $"equation-menu-{theme}-{width}");
        if (width == 1440 && !dark)
        {
            await AssertAxeAsync(page, "[data-testid='document-equation-menu']", $"equation menu {theme} {width}");
        }

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("document-equation-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });
    }

    private async Task AssertSymbolPaletteAsync(IPage page, int width, bool dark)
    {
        await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
        await WaitForRibbonToSettleAsync(page);
        await ClickPopupItemAsync(page, "document-toolbar-symbol", "Symbol");
        await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-symbol-search")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("document-symbol-em-dash")).ToBeVisibleAsync();

        await page.GetByTestId("document-symbol-search").FillAsync("em dash");
        await Assertions.Expect(page.GetByTestId("document-symbol-em-dash")).ToBeVisibleAsync(new() { Timeout = 5_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-symbol-en-dash").CountAsync(), "search hides non-matching tiles");

        var theme = dark ? "dark" : "light";
        await ShotAsync(page, page.GetByTestId("document-symbol-menu"), $"symbol-menu-{theme}-{width}");
        if (width == 1440 && !dark)
        {
            await AssertAxeAsync(page, "[data-testid='document-symbol-menu']", $"symbol menu {theme} {width}");
        }

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("document-symbol-menu")).ToBeHiddenAsync(new() { Timeout = 5_000 });
    }

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, message) =>
        {
            if (message.Type != "error")
            {
                return;
            }

            var text = message.Text;
            if (text.Contains("favicon", StringComparison.OrdinalIgnoreCase)
                || text.Contains("404", StringComparison.Ordinal)
                || text.Contains("Failed to load resource", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            errors.Add(text);
        };
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-toolbar"]')
            """, 60_000);
        await WaitForPredicateAsync(page, """() => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'""", 60_000);
        await WaitForRibbonToSettleAsync(page);
        return (page, errors);
    }

    private async Task ShotAsync(IPage page, ILocator surface, string name)
    {
        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(250);
        var path = Path.Combine(ShotDir, name + ".png");
        await surface.ScreenshotAsync(new LocatorScreenshotOptions { Path = path, Type = ScreenshotType.Png, Timeout = 8_000 });
        Assert.IsTrue(new FileInfo(path).Length > 2048, $"{name} screenshot must be larger than 2 KB");
    }

    private static async Task AssertAxeAsync(IPage page, string selector, string label)
    {
        var results = await page.Locator(selector).First.RunAxe(new AxeRunOptions
        {
            ResultTypes = [ResultType.Violations],
        });
        var violations = results.Violations
            .Where(v => v.Impact is "critical" or "serious" or "moderate")
            .Where(v => v.Id is not "region" and not "landmark-one-main" and not "page-has-heading-one")
            .Select(v => $"{v.Impact}: {v.Id} - {v.Help}")
            .ToArray();
        Assert.AreEqual(0, violations.Length, $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root was not found.");
    }

    private static async Task WaitForCanvasMathAsync(IPage page, string elementType, string expectedLabelPart)
    {
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        await page.WaitForFunctionAsync(
            """
            ({ elementType, expectedLabelPart }) => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const module = window.__tmCanvasInterop;
                if (!handle || !module) return false;
                const model = JSON.parse(module.getModelJson(handle) || '{}');
                const mathRuns = (model?.body?.blocks || []).flatMap(block => block?.content?.runs || []).filter(run => run?.math);
                const types = mathRuns.flatMap(run => collectTypes(run.math?.content));
                const labels = Array.from(document.querySelectorAll('[data-testid="document-canvas-a11y-mirror"] [data-canvas-a11y-math="true"][role="math"]'))
                    .map(node => node.getAttribute('aria-label') || '');
                return types.includes(elementType) && labels.some(label => label.includes(expectedLabelPart));

                function collectTypes(content) {
                    const elements = content?.elements || [];
                    return elements.flatMap(element => [
                        String(element?.type || ''),
                        ...collectTypes(element?.content),
                        ...collectTypes(element?.numerator),
                        ...collectTypes(element?.denominator),
                    ]);
                }
            }
            """,
            new { elementType, expectedLabelPart },
            new PageWaitForFunctionOptions { Timeout = 20_000 });
    }

    private static async Task WaitForCanvasTextAsync(IPage page, string expected)
    {
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        await page.WaitForFunctionAsync(
            """
            expected => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const module = window.__tmCanvasInterop;
                if (!handle || !module) return false;
                const model = JSON.parse(module.getModelJson(handle) || '{}');
                const text = (model?.body?.blocks || [])
                    .flatMap(block => block?.content?.runs || [])
                    .map(run => run.text || '')
                    .join('');
                const mirror = document.querySelector('[data-testid="document-canvas-a11y-mirror"]')?.textContent || '';
                return text.includes(expected) || mirror.includes(expected);
            }
            """,
            expected,
            new PageWaitForFunctionOptions { Timeout = 20_000 });
    }

    private static async Task CloseQuietlyAsync(IPage page)
    {
        try
        {
            await page.Context.CloseAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception)
        {
            // A stuck WASM context must not block the next size.
        }
    }

    private static void AssertNoClientErrors(List<string> errors, string context)
        => Assert.AreEqual(0, errors.Count, $"{context}: no console or page error expected, got: {string.Join(" | ", errors.Take(5))}");
}
