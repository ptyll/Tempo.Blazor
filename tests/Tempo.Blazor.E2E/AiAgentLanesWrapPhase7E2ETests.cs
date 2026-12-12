using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 48c82ec9 Fáze 7 — <c>TmAgentLanes</c> opt-in label wrap. Demo pages keep the default
/// ellipsis; wrap is requested with the visible localized toggle on <c>/ai-agent-visualizations</c>
/// (never <c>?labelWrap</c>). Screenshots at 1440 / 768 / 390, light and dark.
/// Close every context after a size/theme block.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class AiAgentLanesWrapPhase7E2ETests : WasmTestBase
{
    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "agent-lanes-wrap-phase7");

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    [TestMethod]
    [Description("Visible wrap toggle at 1440, 768 and 390 in light and dark: two-line clamp, full title, axe clean")]
    public async Task LabelLines_ShowsTwoLineActivity_At1440And768And390_LightAndDark()
    {
        foreach (var (width, height, touch) in new[] { (1440, 1100, false), (768, 1024, true), (390, 844, true) })
        {
            foreach (var dark in new[] { false, true })
            {
                var page = await OpenAsync(width, height, touch);
                await EnsureDemoThemeAsync(page, dark ? "dark" : "light");
                var lanes = page.GetByTestId("ai-viz-lanes");
                await lanes.ScrollIntoViewIfNeededAsync();
                Assert.IsNull(await lanes.GetAttributeAsync("data-label-lines"), "default ellipsis omits data-label-lines");

                var wrapToggle = page.GetByTestId("ai-viz-lanes-wrap-toggle");
                await wrapToggle.ScrollIntoViewIfNeededAsync();
                await wrapToggle.Locator(".tm-toggle-label").ClickAsync();
                await Assertions.Expect(lanes).ToHaveAttributeAsync("data-label-lines", "2");
                StringAssert.Contains(await lanes.GetAttributeAsync("class") ?? string.Empty, "tm-ai-agent-lanes--label-wrap");

                var wrap = await page.EvaluateAsync<bool>(
                    """
                    () => {
                        const root = document.querySelector('[data-testid="ai-viz-lanes"]');
                        if (!root) return false;
                        const style = getComputedStyle(root);
                        const lines = style.getPropertyValue('--tm-agent-lanes-label-lines').trim();
                        return root.classList.contains('tm-ai-agent-lanes--label-wrap')
                            && lines === '2'
                            && !root.hasAttribute('data-label-wrap');
                    }
                    """);
                Assert.IsTrue(wrap, "the wrap modifier and --tm-agent-lanes-label-lines:2 are on the surface");

                var theme = dark ? "dark" : "light";
                await ShotAsync(page, lanes, $"lanes-wrap-{theme}-{width}");
                await AssertAxeAsync(page, "[data-testid='ai-viz-lanes']", $"agent lanes wrap {theme} {width}");
                await page.Context.CloseAsync();
            }
        }
    }

    private async Task<IPage> OpenAsync(int width, int height, bool touch)
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}/ai-agent-visualizations",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
                HasTouch = touch,
            },
            context => context.AddInitScriptAsync(
                "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';"));
        await page.WaitForSelectorAsync("[data-testid='ai-viz-lanes']", new PageWaitForSelectorOptions { Timeout = 30_000 });
        await page.WaitForTimeoutAsync(400);
        return page;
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
}
