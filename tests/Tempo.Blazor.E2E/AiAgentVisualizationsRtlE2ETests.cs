using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Phase 8 — RTL geometry of <c>/ai-agent-visualizations</c> under the demo/test-only
/// <c>ar-XA</c> culture. Does not reuse <see cref="AiAgentVisualizationsPageBase.OpenAsync"/>,
/// which pins English. The walks live here and are inherited by the WASM, Server and
/// InteractiveAuto subclasses so a circuit or Auto globalization regression cannot hide
/// behind a green WASM run. Close every context: <c>/tmp</c> is tight.
/// </summary>
public abstract class AiAgentVisualizationsRtlE2EBase : AiAgentVisualizationsPageBase
{
    private static (string Section, string Name)[] RtlSectionShots() =>
    [
        (SimulatorSection, "simulator"),
        (BadgeSection, "badge"),
        (LanesSection, "lanes"),
        (GraphSection, "graph"),
        (FanOutSection, "fan-out"),
        (AttemptsSection, "attempts"),
        (HandoffSection, "handoff"),
        (FallbackSection, "fallback"),
        (AutonomySection, "autonomy"),
        (MemorySection, "memory"),
        (DelegateSection, "delegate"),
        (RunsSection, "runs"),
        (ConflictSection, "conflict"),
        (PresenceSection, "presence"),
    ];

    [TestMethod]
    public async Task AllSurfacesMirrorInRtl_AtDesktopLightAndDark()
    {
        var page = await OpenRtlAsync(1440, 1100);
        try
        {
            await AssertDocumentIsRtlAsync(page);
            await AssertGraphMirrorsAsync(page);
            await AssertLanesLaterTimeIsOnTheLeftAsync(page);
            await AssertTickLabelsStayInsideTheTrackAsync(page);
            await AssertPresenceSitsOnTheInlineStartAsync(page, rtl: true);
            await AssertAutonomyStopCentresOnItsLabelAsync(page);
            await AssertConflictRowGeometryMatchesANormalRowAsync(page);

            foreach (var (section, name) in RtlSectionShots())
            {
                await ScrollToTopAsync(page, section);
                await ShootAsync(page, $"ai-viz-{name}-rtl-light-1440");
            }

            await ScrollToTopAsync(page, ConflictSection);
            await ShootAsync(page, "ai-viz-conflict-rail-rtl-light-1440");
            await ScrollToTopAsync(page, AutonomySection);
            await ShootAsync(page, "ai-viz-autonomy-centres-rtl-light-1440");

            await AssertNoSeriousAxeViolationsAsync(page, AllSections);

            await ToggleThemeAsync(page);
            foreach (var (section, name) in RtlSectionShots())
            {
                await ScrollToTopAsync(page, section);
                await ShootAsync(page, $"ai-viz-{name}-rtl-dark-1440");
            }
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task AllSurfacesMirrorInRtl_AtPhoneLightAndDark()
    {
        var page = await OpenRtlAsync(390, 844, coarsePointer: true);
        try
        {
            await AssertDocumentIsRtlAsync(page);
            await AssertGraphMirrorsAsync(page);
            await AssertLanesLaterTimeIsOnTheLeftAsync(page);
            await AssertTickLabelsStayInsideTheTrackAsync(page);

            foreach (var (section, name) in RtlSectionShots())
            {
                await ScrollToTopAsync(page, section);
                await ShootAsync(page, $"ai-viz-{name}-rtl-light-390");
            }

            await ToggleThemeAsync(page);
            foreach (var (section, name) in RtlSectionShots())
            {
                await ScrollToTopAsync(page, section);
                await ShootAsync(page, $"ai-viz-{name}-rtl-dark-390");
            }
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task FanOutAutonomyAndRunsSwapLeftRight_InRtl()
    {
        var page = await OpenRtlAsync(1440, 1100);
        try
        {
            await AssertDocumentIsRtlAsync(page);
            await WaitForRtlProbeAsync(page);

            await ScrollToAsync(page, FanOutSection);
            var second = page.Locator("[data-testid='ai-viz-fan-out'] [data-testid='fan-out-tile'][data-task-id='unit-02']");
            await second.WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
            await second.FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(300);
            var focused = await page.EvaluateAsync<string>(
                "() => document.activeElement?.getAttribute('data-task-id') ?? ''");
            Assert.AreEqual("unit-01", focused,
                "in RTL ArrowRight walks backward through the host's list (visual inline-start)");

            await ScrollToAsync(page, AutonomySection);
            var slider = page.Locator("[data-testid='ai-viz-autonomy'] [data-testid='autonomy-dial-track']");
            await slider.FocusAsync();
            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Locator("[data-testid='ai-viz-autonomy'] [data-testid='autonomy-confirm']")
                .WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
            await page.Keyboard.PressAsync("Escape");
            await page.WaitForTimeoutAsync(250);
            Assert.AreEqual("1", await slider.GetAttributeAsync("aria-valuenow"),
                "in RTL ArrowLeft is more autonomy; cancelling leaves the slider on its original grade");

            await ScrollToAsync(page, RunsSection);
            var runs = page.Locator("[data-testid='ai-viz-runs']");
            await FocusRunTriggerAsync(page, runs, "win-mon-am", "run-export");
            await page.Keyboard.PressAsync("Alt+ArrowLeft");
            await WaitForPredicateAsync(page,
                "() => document.querySelector(\"[data-testid='ai-viz-runs'] [data-window-id='win-mon-pm'] [data-testid='runs-run'][data-run-id='run-export']\") !== null",
                10000);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task LtrGeometryStaysUnchanged()
    {
        var page = await OpenAsync();
        try
        {
            await ScrollToAsync(page, GraphSection);
            var planner = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='planner']");
            var human = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='human']");
            var search = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='search']");
            Assert.IsTrue(human.X < planner.X,
                $"in LTR the human column stays the visual left (human {human.X} vs planner {planner.X})");
            Assert.IsTrue(search.X > planner.X,
                $"in LTR a tool stays to the visual right of its agent (search {search.X} vs planner {planner.X})");

            await ScrollToAsync(page, LanesSection);
            var ticks = page.Locator("[data-testid='ai-viz-lanes'] [data-testid='agent-lanes-tick']");
            var count = await ticks.CountAsync();
            Assert.IsTrue(count >= 2, $"the lanes axis has ticks (found {count})");
            var first = await ticks.First.BoundingBoxAsync();
            var last = await ticks.Nth(count - 1).BoundingBoxAsync();
            Assert.IsNotNull(first);
            Assert.IsNotNull(last);
            Assert.IsTrue(last!.X > first!.X,
                $"later time stays on the right in LTR (last tick {last.X} vs first {first.X})");

            await AssertTickLabelsStayInsideTheTrackAsync(page);
            await AssertAutonomyStopCentresOnItsLabelAsync(page);
            await AssertPresenceSitsOnTheInlineStartAsync(page, rtl: false);
            await AssertConflictRowGeometryMatchesANormalRowAsync(page);

            await ScrollToTopAsync(page, ConflictSection);
            await ShootAsync(page, "ai-viz-conflict-rail-ltr-light-1440");
            await ScrollToTopAsync(page, AutonomySection);
            await ShootAsync(page, "ai-viz-autonomy-centres-ltr-light-1440");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    /// <summary>
    /// Opens the page with <c>ar-XA</c> persisted and <c>dir=rtl</c> on <c>&lt;html&gt;</c> before
    /// first paint. The init script is a PLAIN IIFE body (Playwright evaluates the string; an
    /// arrow expression would be a silent no-op).
    /// </summary>
    private async Task<IPage> OpenRtlAsync(int width, int height, bool coarsePointer = false)
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}/ai-agent-visualizations",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                Locale = "ar",
                IgnoreHTTPSErrors = true,
                HasTouch = coarsePointer,
            },
            async context =>
            {
                await context.AddInitScriptAsync(
                    """
                    (() => {
                        try {
                            localStorage.setItem('tm-demo-culture', 'ar-XA');
                            document.cookie = 'tm-demo-culture=ar-XA;path=/;max-age=31536000;samesite=lax';
                        } catch (e) { }
                        const apply = () => document.documentElement.setAttribute('dir', 'rtl');
                        if (document.documentElement) {
                            apply();
                            return;
                        }
                        document.addEventListener('DOMContentLoaded', apply, { once: true });
                    })();
                    """);
            });
        await page.WaitForSelectorAsync(
            $"{SimulatorSection} [data-testid='ai-viz-play']",
            new PageWaitForSelectorOptions { Timeout = 30000 });
        await WaitForRtlProbeAsync(page);
        return page;
    }

    private static async Task WaitForRtlProbeAsync(IPage page)
    {
        await page.WaitForFunctionAsync("() => document.documentElement.getAttribute('dir') === 'rtl'");
        await page.WaitForTimeoutAsync(800);
    }

    private static async Task AssertDocumentIsRtlAsync(IPage page)
    {
        var dir = await page.EvaluateAsync<string>("() => document.documentElement.getAttribute('dir') ?? ''");
        Assert.AreEqual("rtl", dir, "the demo host must put dir=rtl on html for ar-XA");
    }

    /// <summary>
    /// After the C# X-mirror the human column sits to the visual right of the planner, and
    /// search sits to the visual left. Physical bounding boxes already encode that.
    /// </summary>
    private static async Task AssertGraphMirrorsAsync(IPage page)
    {
        await ScrollToAsync(page, GraphSection);
        var planner = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='planner']");
        var human = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='human']");
        var search = await BoxAsync(page, "[data-testid='ai-viz-graph'] [data-node-id='search']");

        Assert.IsTrue(human.X > planner.X,
            $"in RTL the human column is the visual right (human {human.X} vs planner {planner.X})");
        Assert.IsTrue(search.X < planner.X,
            $"in RTL a tool sits to the visual left of its agent (search {search.X} vs planner {planner.X})");
    }

    /// <summary>
    /// Later time sits toward inline-end (physical left) after the C# mirror + physical left paint.
    /// The last tick in time order is therefore left of the first.
    /// </summary>
    private static async Task AssertLanesLaterTimeIsOnTheLeftAsync(IPage page)
    {
        await ScrollToAsync(page, LanesSection);
        var ticks = page.Locator("[data-testid='ai-viz-lanes'] [data-testid='agent-lanes-tick']");
        var count = await ticks.CountAsync();
        Assert.IsTrue(count >= 2, $"the lanes axis has ticks (found {count})");

        var first = await ticks.First.BoundingBoxAsync();
        var last = await ticks.Nth(count - 1).BoundingBoxAsync();
        Assert.IsNotNull(first, "the first tick is laid out");
        Assert.IsNotNull(last, "the last tick is laid out");
        Assert.IsTrue(last!.X < first!.X,
            $"later time sits on the left in RTL (last tick {last.X} vs first {first.X})");
    }

    private static async Task AssertTickLabelsStayInsideTheTrackAsync(IPage page)
    {
        await ScrollToAsync(page, LanesSection);
        var overflow = await page.EvaluateAsync<int>(
            """
            () => {
                const track = document.querySelector("[data-testid='ai-viz-lanes'] .tm-ai-agent-lanes__axis-track");
                if (!track) return -1;
                const box = track.getBoundingClientRect();
                let outside = 0;
                for (const label of track.querySelectorAll('.tm-ai-agent-lanes__tick-label')) {
                    const r = label.getBoundingClientRect();
                    if (r.left < box.left - 1 || r.right > box.right + 1) {
                        outside += 1;
                    }
                }
                return outside;
            }
            """);
        Assert.AreEqual(0, overflow, "every tick label box stays inside the axis track");
    }

    private static async Task AssertAutonomyStopCentresOnItsLabelAsync(IPage page)
    {
        await ScrollToAsync(page, AutonomySection);
        var delta = await page.EvaluateAsync<double>(
            """
            () => {
                const stop = document.querySelector("[data-testid='ai-viz-autonomy'] [data-testid='autonomy-dial-stop']:not([data-first]):not([data-last])");
                if (!stop) return 999;
                const dot = stop.querySelector('.tm-ai-autonomy__stop-dot');
                const label = stop.querySelector('.tm-ai-autonomy__stop-label');
                if (!dot || !label) return 998;
                const d = dot.getBoundingClientRect();
                const l = label.getBoundingClientRect();
                return Math.abs((d.left + d.width / 2) - (l.left + l.width / 2));
            }
            """);
        Assert.IsTrue(delta < 6,
            $"the mid-track autonomy label is centred on its dot (delta {delta:0.0}px)");
    }

    private static async Task AssertPresenceSitsOnTheInlineStartAsync(IPage page, bool rtl)
    {
        await ScrollToAsync(page, PresenceSection);
        await page.WaitForSelectorAsync(
            "[data-testid='ai-viz-presence'] [data-presence-placed='true']",
            new PageWaitForSelectorOptions { Timeout = 15000 });
        var gap = await page.EvaluateAsync<double>(
            """
            (rtl) => {
                const marker = document.querySelector("[data-testid='ai-viz-presence'] [data-presence-placed='true']");
                if (!marker) return 999;
                const id = marker.getAttribute('data-presence-anchor');
                if (!id) return 998;
                const anchor = document.querySelector("[data-testid='ai-viz-presence'] [data-presence-anchor='" + id + "']");
                if (!anchor) return 997;
                const m = marker.getBoundingClientRect();
                const a = anchor.getBoundingClientRect();
                return rtl ? Math.abs(m.right - a.right) : Math.abs(m.left - a.left);
            }
            """,
            rtl);
        Assert.IsTrue(gap < 12,
            $"the presence cursor tip sits on the anchor's inline-start edge (gap {gap:0.0}px, rtl={rtl})");
    }

    /// <summary>
    /// A conflict rail on the sticky file cell must not invent a table cell or shift
    /// the file column. The conflict row's cell count matches a normal row, and the
    /// file cell's physical left/right match a non-conflict row within 1 px — in both
    /// writing directions.
    /// </summary>
    private static async Task AssertConflictRowGeometryMatchesANormalRowAsync(IPage page)
    {
        await ScrollToAsync(page, ConflictSection);
        await page.WaitForSelectorAsync(
            "[data-testid='ai-viz-conflict'] [data-testid='conflict-radar-grid'] tr.tm-ai-radar__row--conflict",
            new PageWaitForSelectorOptions { Timeout = 15000 });
        var metrics = await page.EvaluateAsync<double[]>(
            """
            () => {
                const table = document.querySelector("[data-testid='ai-viz-conflict'] [data-testid='conflict-radar-grid']");
                if (!table) return [-1, -1, 999, 999];
                const conflict = table.querySelector("tr.tm-ai-radar__row--conflict");
                const normal = [...table.querySelectorAll("tr.tm-ai-radar__row")]
                    .find(row => !row.classList.contains("tm-ai-radar__row--conflict")
                        && !row.classList.contains("tm-ai-radar__row--resolution"));
                if (!conflict || !normal) return [-2, -2, 999, 999];
                const conflictFile = conflict.cells[0];
                const normalFile = normal.cells[0];
                if (!conflictFile || !normalFile) return [-3, -3, 999, 999];
                const c = conflictFile.getBoundingClientRect();
                const n = normalFile.getBoundingClientRect();
                return [
                    conflict.cells.length,
                    normal.cells.length,
                    Math.abs(c.left - n.left),
                    Math.abs(c.right - n.right)
                ];
            }
            """);
        Assert.IsNotNull(metrics, "the radar table reports geometry");
        Assert.IsTrue(metrics![0] > 0,
            $"the conflict row is a real table row (cell count {metrics[0]})");
        Assert.AreEqual(metrics[1], metrics[0],
            $"a conflict row must have the same cell count as a normal row ({metrics[0]} vs {metrics[1]})");
        Assert.IsTrue(metrics[2] <= 1,
            $"the conflict file cell left matches a normal row within 1px (delta {metrics[2]:0.00}px)");
        Assert.IsTrue(metrics[3] <= 1,
            $"the conflict file cell right matches a normal row within 1px (delta {metrics[3]:0.00}px)");
    }

    private static async Task FocusRunTriggerAsync(IPage page, ILocator runs, string windowId, string runId)
    {
        var trigger = runs.Locator(
            $"[data-window-id='{windowId}'] [data-testid='runs-run'][data-run-id='{runId}'] .tm-context-menu__trigger").First;
        await trigger.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        await trigger.FocusAsync();
        await WaitForPredicateAsync(page, "() => document.activeElement?.classList?.contains('tm-context-menu__trigger') === true"
            + " && document.activeElement?.closest('[data-tm-run-move-keys]') !== null", 5000);
    }

    private static async Task<LocatorBoundingBoxResult> BoxAsync(IPage page, string selector)
    {
        var box = await page.Locator(selector).First.BoundingBoxAsync();
        Assert.IsNotNull(box, $"{selector} is laid out");
        return box!;
    }
}

/// <summary>WASM lane: the design-reference shots plus the RTL keyboard and geometry walks.</summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class AiAgentVisualizationsRtlE2ETests : AiAgentVisualizationsRtlE2EBase
{
    protected override string BaseUrl =>
        Environment.GetEnvironmentVariable("TM_E2E_WASM_URL") ?? "https://localhost:7106";
}

/// <summary>Server lane: the same RTL sweep over a real Blazor Server circuit, including <c>html dir</c>.</summary>
[TestClass]
[TestCategory("Server")]
[DoNotParallelize]
public sealed class AiAgentVisualizationsRtlServerE2ETests : AiAgentVisualizationsRtlE2EBase
{
    protected override string BaseUrl =>
        Environment.GetEnvironmentVariable("TM_E2E_SERVER_URL") ?? "https://localhost:7107";
}

/// <summary>
/// InteractiveAuto lane: the same sweep on the host that must resolve <c>ar-XA</c> with
/// <c>BlazorWebAssemblyLoadAllGlobalizationData</c>.
/// </summary>
[TestClass]
[TestCategory("InteractiveAuto")]
[DoNotParallelize]
public sealed class AiAgentVisualizationsRtlInteractiveAutoE2ETests : AiAgentVisualizationsRtlE2EBase
{
    protected override string BaseUrl =>
        Environment.GetEnvironmentVariable("TM_E2E_AUTO_URL") ?? "https://localhost:7108";
}
