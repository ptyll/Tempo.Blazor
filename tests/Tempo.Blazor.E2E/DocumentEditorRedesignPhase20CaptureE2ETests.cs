using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 20: screenshots for the UX review - the View tab with the Page width glyph next to the status bar Fullscreen, the image card
/// beside the image (no room above or below), and the phone zoom pill menu with its pressed entry. Light AND dark. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs
/// land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-20/</c>. The behaviour is asserted in <see cref="DocumentEditorRedesignPhase20E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase20CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-20");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The View tab of the desktop ribbon: the Page width button wears the horizontal arrow, the status bar keeps the Fullscreen glyph")]
    public async Task CaptureViewTabPageWidthIcon()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", 1440, 900, false, dark);
            await page.GetByTestId("document-ribbon-tab-view").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-zoom-page-width")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await page.WaitForTimeoutAsync(500);
            await ShotElementAsync(page, page.Locator(".tm-document-editor"), $"view-tab-page-width-icon-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("An image just under the ribbon: the card goes beside it instead of lying on it")]
    public async Task CaptureImageCardBesideTheImage()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 1920, 760, false, dark);
            await page.EvaluateAsync("""
                () => {
                    const image = document.querySelector('[data-canvas-object][data-object-id]');
                    const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                    window.scrollBy(0, image.getBoundingClientRect().top - (ribbon.bottom + 60));
                }
                """);
            await page.WaitForTimeoutAsync(500);
            var rect = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => { const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; }
                """);
            await page.Mouse.ClickAsync((float)rect.GetProperty("x").GetDouble(), (float)rect.GetProperty("y").GetDouble());
            await Assertions.Expect(page.Locator("[data-testid='document-mini-toolbar'][data-mini-toolbar-mode='object']")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await page.WaitForTimeoutAsync(500);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-card-beside-image-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The phone zoom pill menu: the current zoom is the pressed entry")]
    public async Task CaptureZoomPillPressedEntry()
    {
        foreach (var (name, width, height) in new[] { ("390", 390, 844), ("320", 320, 640) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", width, height, true, dark);
                await page.GetByTestId("document-zoom-pill-button").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await ShotAsync(page, $"zoom-pill-fit-page-pressed-{name}-{theme}.png");
                await page.GetByTestId("document-zoom-pill-fit-text").ClickAsync();
                await page.WaitForTimeoutAsync(1000);
                await page.GetByTestId("document-zoom-pill-button").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await ShotAsync(page, $"zoom-pill-fit-text-pressed-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The revision cards of three authors: the avatar colors come from TmAvatar.ColorKey and differ per author")]
    public async Task CaptureReviewCardAuthors()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await OpenInspectorTabAsync(page, "revisions");
            await Assertions.Expect(page.GetByTestId("document-revision-panel")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await page.WaitForTimeoutAsync(500);
            var authors = await page.EvaluateAsync<int>("() => new Set([...document.querySelectorAll('.tm-document-review-card .tm-avatar')].map(a => a.className.match(/tm-avatar-(?!xs|sm|md|lg|xl|2xl|circle|square)\\w+/)?.[0])).size");
            await ShotElementAsync(page, page.GetByTestId("document-revision-panel"), $"review-cards-{theme}.png");
            Console.WriteLine($"review cards {theme}: {authors} distinct avatar colors");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The standalone diff viewer of the demo page: a replaced word followed by a full stop reads 'resilience.' with no space before the full stop")]
    public async Task CaptureDiffPunctuation()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", 1440, 900, false, dark);
            var card = page.GetByTestId("document-comparison-modes-card");
            await card.ScrollIntoViewIfNeededAsync();
            await Assertions.Expect(card.GetByTestId("demo-document-diff-viewer").Or(card.Locator(".tm-document-diff"))).ToBeVisibleAsync(new() { Timeout = 15_000 });
            var text = await card.Locator(".tm-document-diff__row[data-change-kind='changed'] [data-side='new']").Last.TextContentAsync() ?? string.Empty;
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(text, @"\w \."), $"no space before a full stop: {text}");
            await ShotElementAsync(page, card, $"diff-punctuation-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Czech: the status bar and the review summary count with the Czech plural forms")]
    public async Task CaptureCzechCounts()
    {
        foreach (var (dark, theme) in Themes)
        {
            var context = await CreateContextAsync(ContextOptions(1600, 900, false));
            var page = await context.NewPageAsync();
            await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", WaitUntilState.DOMContentLoaded);
            await SwitchLanguageAsync(page, "cs");
            await WaitForPredicateAsync(page, """
                () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                    && document.querySelector('[data-testid="document-status-word-count"]')
                """, 60_000);
            await page.WaitForTimeoutAsync(1000);
            var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
            if (isDark != dark)
            {
                await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
                await page.WaitForTimeoutAsync(600);
            }

            var status = await page.GetByTestId("document-status-bar").TextContentAsync() ?? string.Empty;
            StringAssert.Matches(status, new System.Text.RegularExpressions.Regex(@"\d+ slov"), $"Czech word count: {status}");
            await ShotAsync(page, $"czech-counts-{theme}.png");
            await context.CloseAsync();
        }
    }

    private async Task<IPage> OpenAsync(string url, int width, int height, bool touch, bool dark)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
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

    private static async Task ShotElementAsync(IPage page, ILocator element, string fileName)
    {
        await element.ScrollIntoViewIfNeededAsync();
        await page.WaitForTimeoutAsync(300);
        await element.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png });
    }

    private static async Task ShotAsync(IPage page, string fileName)
    {
        await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
        await page.WaitForTimeoutAsync(500);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png, FullPage = false });
    }
}
