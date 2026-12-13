using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 48c82ec9 Fáze 9 — axe sweep of the surfaces this plan touched.
/// Deque.AxeCore.Playwright (never the axe CDN). One context per cell; close it
/// after every size/theme so WASM contexts do not starve. Screenshots land in
/// gitignored <c>TestResults/phase9-axe</c>, never committed <c>__screenshots__</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class Phase9AxeSweepE2ETests : WasmTestBase
{
    private static readonly (int Width, int Height, bool Touch)[] Viewports =
    [
        (1440, 1100, false),
        (390, 844, true),
    ];

    private static readonly (string Route, string Selector, string Id, Func<IPage, Task>? Prepare)[] Surfaces =
    [
        ("/modal-dialog", ".tm-modal-overlay", "modal-dialog", OpenBasicModalAsync),
        ("/overlay", ".tm-overlay-panel, .tm-overlay-panel-sheet", "overlay", OpenOverlayAsync),
        ("/forms", ".tm-form-field", "forms", null),
        ("/pickers", ".tm-tag-picker", "tags", null),
        ("/pickers", "[data-testid='tagpicker-empty']", "tags-empty", null),
        ("/scheduler", ".tm-scheduler", "scheduler", null),
        ("/feedback", ".tm-timeline", "timeline", null),
        ("/richtext", "[data-testid='rich-editor-full']", "rich-editor", null),
        ("/notion-editor", ".tm-notion-page", "notion", null),
        ("/document-editor", "[data-testid='document-editor-demo']", "document-editor", null),
        ("/ai-agent-visualizations", "[data-testid='ai-viz-lanes']", "ai-viz", null),
    ];

    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "phase9-axe");

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    [TestMethod]
    [Description("Fáze 9: ModalDialog, /overlay, Forms, Tags, Scheduler, Timeline, RichEditor, Notion, DocumentEditor, AI viz — LTR+RTL, light+dark, 1440 and 390")]
    public async Task AffectedPages_Axe_HasNoCriticalOrSeriousViolations_At1440And390_LightAndDark_LtrAndRtl()
    {
        foreach (var (route, selector, id, prepare) in Surfaces)
        {
            foreach (var (width, height, touch) in Viewports)
            {
                foreach (var rtl in new[] { false, true })
                {
                    foreach (var dark in new[] { false, true })
                    {
                        var page = await OpenAsync(route, width, height, touch, rtl);
                        try
                        {
                            await EnsureDemoThemeAsync(page, dark ? "dark" : "light");
                            if (prepare is not null)
                                await prepare(page);

                            var host = page.Locator(selector).First;
                            await host.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
                            await host.ScrollIntoViewIfNeededAsync();

                            var dir = rtl ? "rtl" : "ltr";
                            var theme = dark ? "dark" : "light";
                            var label = $"{id} {dir} {theme} {width}";
                            var notionSurface = id == "notion";
                            // Empty TagPicker is a 28 px trigger (< 2 KB); still axe it.
                            if (id != "tags-empty")
                                await ShotAsync(page, host, $"{id}-{dir}-{theme}-{width}");
                            await AssertAxeAsync(page, selector, label, notionSurface);
                        }
                        finally
                        {
                            await page.Context.CloseAsync();
                        }
                    }
                }
            }
        }
    }

    private async Task<IPage> OpenAsync(string route, int width, int height, bool touch, bool rtl)
    {
        var culture = rtl ? "ar-XA" : "en";
        var locale = rtl ? "ar" : "en-US";
        var page = await OpenAppPageAsync(
            $"{BaseUrl}{route}",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                Locale = locale,
                IgnoreHTTPSErrors = true,
                HasTouch = touch,
            },
            context => context.AddInitScriptAsync(
                $$"""
                (() => {
                    try {
                        localStorage.setItem('tm-demo-culture', '{{culture}}');
                        document.cookie = 'tm-demo-culture={{culture}};path=/;max-age=31536000;samesite=lax';
                    } catch (e) { }
                    const apply = () => document.documentElement.setAttribute('dir', '{{(rtl ? "rtl" : "ltr")}}');
                    if (document.documentElement) {
                        apply();
                        return;
                    }
                    document.addEventListener('DOMContentLoaded', apply, { once: true });
                })();
                """));
        await page.WaitForTimeoutAsync(400);
        return page;
    }

    private static async Task OpenBasicModalAsync(IPage page)
    {
        await page.GetByTestId("open-basic-modal").ClickAsync();
        await page.Locator(".tm-modal-overlay")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    private static async Task OpenOverlayAsync(IPage page)
    {
        var trigger = page.GetByTestId("overlay-open-bottom");
        await trigger.WaitForAsync(new LocatorWaitForOptions { Timeout = 15_000 });
        await trigger.ClickAsync();
        await page.Locator(".tm-overlay-panel, .tm-overlay-panel-sheet")
            .First
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    private async Task ShotAsync(IPage page, ILocator surface, string name)
    {
        await page.Mouse.MoveAsync(0, 0);
        await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
        await page.WaitForTimeoutAsync(250);
        var path = Path.Combine(ShotDir, name + ".png");
        await surface.ScreenshotAsync(new LocatorScreenshotOptions { Path = path, Type = ScreenshotType.Png });
        Assert.IsTrue(new FileInfo(path).Length > 2048, $"{name} screenshot must be larger than 2 KB");
    }

    private static async Task AssertAxeAsync(IPage page, string selector, string label, bool notionSurface)
    {
        var host = page.Locator(selector).First;
        var options = new AxeRunOptions { ResultTypes = [ResultType.Violations] };
        if (notionSurface)
            options.Iframes = false;

        var results = await host.RunAxe(options);
        var violations = results.Violations
            .Where(v => v.Impact is "critical" or "serious")
            .Where(v => v.Id is not "region" and not "landmark-one-main" and not "page-has-heading-one")
            .Where(v => !IsPreExistingIdleNotionChrome(v, notionSurface))
            .Select(v => $"{v.Impact}: {v.Id} - {v.Help}")
            .ToArray();
        Assert.AreEqual(0, violations.Length,
            $"axe violations on {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Idle Notion Getting Started ships a database view tablist whose overflow
    /// dropdown and per-tab options buttons cannot be APG tab children. That
    /// markup is the fáze 4k tab/tabpanel pair, not an overlay Class leftover.
    /// Drop only nodes that match <c>.tm-db__view-tabs</c>; any remaining node
    /// of the same rule still fails the sweep. Notion surface only.
    /// </summary>
    private static bool IsPreExistingIdleNotionChrome(AxeResultItem violation, bool notionSurface)
    {
        if (!notionSurface || violation.Id is not "aria-required-children")
            return false;

        var remaining = violation.Nodes.Where(n => !IsViewTabsNode(n)).ToArray();
        return remaining.Length == 0;
    }

    private static bool IsViewTabsNode(AxeResultNode node)
    {
        var html = node.Html ?? string.Empty;
        var target = string.Join(" ", node.Target);
        return html.Contains("tm-db__view-tabs", StringComparison.Ordinal)
            || target.Contains("tm-db__view-tabs", StringComparison.Ordinal);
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
}
