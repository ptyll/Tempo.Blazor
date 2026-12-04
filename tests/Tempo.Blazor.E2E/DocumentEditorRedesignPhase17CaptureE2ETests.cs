using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 17 (find and replace): screenshots for the UX review against the reference mockup - the result cards with their
/// "Page N", the sticky Replace footer over a scrolled result list, on a desktop dock (1440), a tablet side sheet (820) and a phone sheet (390), light AND
/// dark (the demo's own theme switch). Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-17/</c>. The behaviour is asserted in <see cref="DocumentEditorRedesignPhase6E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase17CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";

    private static readonly (string Name, int Width, int Height, bool Touch)[] Layouts =
    [
        ("desktop", 1440, 1000, false),
        ("tablet", 820, 1180, true),
        ("phone", 390, 844, true),
    ];

    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-17");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The find panel with its results (page on every card) and the sticky Replace footer, on the desktop dock, the tablet sheet and the phone sheet, light and dark")]
    public async Task CaptureFindWithPagesAndStickyReplace()
    {
        foreach (var (layout, width, height, touch) in Layouts)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(width, height, touch);
                await SetDemoDarkAsync(page, dark);
                if (width >= 1024)
                {
                    await page.GetByTestId("document-canvas-engine-host").ClickAsync();
                    await page.Keyboard.PressAsync("Control+F");
                }
                else
                {
                    await page.GetByTestId("document-header-search").ClickAsync();
                }

                await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.GetByTestId("document-find-input").FillAsync("the");
                await Assertions.Expect(page.GetByTestId("document-find-result-page").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(500);
                // The default state: Replace folded into the footer's toggle, the cards name their pages.
                await Shot(page, $"find-{layout}-{theme}.png");

                // The end of the list: later results sit on later pages, so the cards name DIFFERENT pages (the contract document spans several).
                await ScrollResultsAsync(page, 1.0);
                await page.WaitForTimeoutAsync(300);
                await Shot(page, $"find-{layout}-pages-{theme}.png");
                await ScrollResultsAsync(page, 0.0);

                // Keyboard focus: the second result (an inset ring, distinct from the tinted active card) and the Replace toggle.
                await page.GetByTestId("document-find-input").FocusAsync();
                await FocusTabAsync(page, "document-find-result", 2);
                await Shot(page, $"find-{layout}-focus-result-{theme}.png");
                await ScrollResultsAsync(page, 1.0);
                await page.GetByTestId("document-find-replace-toggle").FocusAsync();
                await page.Keyboard.PressAsync("Shift+Tab");
                await page.Keyboard.PressAsync("Tab");
                await page.WaitForTimeoutAsync(200);
                await Shot(page, $"find-{layout}-focus-replace-toggle-{theme}.png");
                await ScrollResultsAsync(page, 0.0);

                // Replace open over a long list scrolled to the middle: the footer is still on screen.
                await page.GetByTestId("document-find-replace-toggle").ClickAsync();
                await page.GetByTestId("document-replace-input").FillAsync("The");
                await page.GetByTestId("document-find-input").FillAsync("e");
                await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-find-result\"]').length >= 30", 15_000);
                await ScrollResultsAsync(page, 0.5);
                await page.WaitForTimeoutAsync(400);
                await Shot(page, $"find-{layout}-replace-scrolled-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    private static async Task FocusTabAsync(IPage page, string testId, int occurrence)
    {
        var seen = 0;
        for (var step = 0; step < 40 && seen < occurrence; step++)
        {
            await page.Keyboard.PressAsync("Tab");
            if (await page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-testid') ?? null") == testId)
            {
                seen++;
            }
        }

        await page.WaitForTimeoutAsync(200);
    }

    // Scrolls whatever scrolls the find panel (the inspector body, the sheet's drawer body) to a fraction of its range.
    private static Task ScrollResultsAsync(IPage page, double fraction)
        => page.EvaluateAsync("""
            fraction => {
                const footer = document.querySelector('[data-testid="document-find-footer"]');
                let scroller = footer.parentElement;
                while (scroller && !(scroller.scrollHeight > scroller.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(scroller).overflowY))) { scroller = scroller.parentElement; }
                if (scroller) { scroller.scrollTop = fraction * (scroller.scrollHeight - scroller.clientHeight); }
            }
            """, fraction);

    private async Task<IPage> OpenAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        // The demo mounts a one-page placeholder model first and swaps in the four-page contract a moment later (a shot taken before says "Page 1 of 1" and the
        // cards then name pages 2 and 3): wait until the engine reports the real count AND the status bar shows it. (Typing a find query then flips the status bar back to
        // "Page 1 of 1 | 397 words" - a pre-existing editor bug of the annotations pull, see the phase 17 notes; the shots show that state.)
        await WaitForPredicateAsync(page, """
            () => {
                const count = Number(document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-page-count') || 0);
                return count >= 2 && (document.querySelector('[data-testid="document-status-bar"]')?.textContent ?? '').includes('of ' + count);
            }
            """, 30_000);
        await page.WaitForTimeoutAsync(600);
        return page;
    }

    private static async Task SetDemoDarkAsync(IPage page, bool dark)
    {
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
        }

        await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        await page.WaitForTimeoutAsync(450);
    }

    // The whole viewport: the sheet / dock and the document it sits beside are what the reviewer compares with the mockup.
    private static Task Shot(IPage page, string fileName)
        => page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png });
}
