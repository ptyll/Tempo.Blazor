using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Scheduler;

/// <summary>
/// The delayed-provider cards on the scheduler demo page (WASM): the grid paints empty, and
/// <c>RescrollOnEventsLoaded</c> re-applies <c>ScrollToTime</c> once after the delayed
/// DataProvider completes — unless the user scrolled the scroller while the load was pending, in
/// which case the user's position wins. scrollToTime calls are counted per card through an init
/// script; positions are measured against the 08:00 time row, never in fixed pixels.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class SchedulerScrollToTimeE2ETests : WasmTestBase
{
    private const string WeekCard = "[data-testid='scheduler-delayed-provider']";
    private const string DayCard = "[data-testid='scheduler-delayed-provider-day']";
    private const string StaticCard = "[data-testid='scheduler-delayed-provider-static']";

    internal const string CounterInitScript = """
        (() => {
            window.__tmSchedulerScrollCounts = {};
            const testids = ['scheduler-delayed-provider', 'scheduler-delayed-provider-day', 'scheduler-delayed-provider-static'];
            let tempo;
            Object.defineProperty(window, 'TempoBlazor', {
                configurable: true,
                get: () => tempo,
                set(v) {
                    tempo = v;
                    let sched = v.Scheduler;
                    Object.defineProperty(v, 'Scheduler', {
                        configurable: true,
                        get: () => sched,
                        set(s) {
                            sched = s;
                            if (s && !s.__tmScrollCounterWrapped) {
                                const orig = s.scrollToTime;
                                s.scrollToTime = function (root, minutes) {
                                    const card = root && root.closest
                                        && root.closest(testids.map(t => `[data-testid="${t}"]`).join(','));
                                    const key = card && card.getAttribute('data-testid');
                                    if (key) window.__tmSchedulerScrollCounts[key] = (window.__tmSchedulerScrollCounts[key] || 0) + 1;
                                    return orig.call(this, root, minutes);
                                };
                                s.__tmScrollCounterWrapped = true;
                            }
                        },
                    });
                },
            });
        })();
        """;

    [DataTestMethod]
    [DataRow(1440, 1100)]
    [DataRow(390, 844)]
    public async Task Delayed_Week_Card_Rescrolls_Once_After_The_Load(int width, int height)
    {
        var (page, errors) = await OpenAsync(width, height);
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider", 2);

        // The re-applied scroll lands the 08:00 row right under the sticky head.
        var position = await TimeRowPositionAsync(page, WeekCard);
        Assert.IsNotNull(position, "the 08:00 time row exists in the week grid");
        Assert.IsTrue(position.SlotTop >= position.HeadBottom - 5 && position.SlotTop <= position.HeadBottom + 60,
            $"the 08:00 row sits under the sticky head (slotTop {position.SlotTop:F1}, headBottom {position.HeadBottom:F1})");

        await AssertNoBlazorErrorsAsync(errors);
    }

    [TestMethod]
    public async Task Delayed_Day_Card_Rescrolls_Once_After_The_Load()
    {
        var (page, errors) = await OpenAsync(1440, 1100);
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider-day", 2);

        var position = await TimeRowPositionAsync(page, DayCard);
        Assert.IsNotNull(position, "the 08:00 time row exists in the day grid");
        Assert.IsTrue(position.SlotTop >= position.HeadBottom - 5 && position.SlotTop <= position.HeadBottom + 60,
            $"the 08:00 row sits under the sticky head (slotTop {position.SlotTop:F1}, headBottom {position.HeadBottom:F1})");

        await AssertNoBlazorErrorsAsync(errors);
    }

    [TestMethod]
    public async Task Static_Card_Without_Rescroll_Keeps_The_First_Render_Scroll()
    {
        var (page, errors) = await OpenAsync(1440, 1100);

        // The static card still scrolls once at the first render of the empty grid…
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider-static", 1);
        // …and the completed load does NOT re-apply: the count stays 1 while events paint.
        await page.Locator(StaticCard).Locator(".tm-scheduler-timegrid-event").First
            .WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
        Assert.AreEqual(1, await ScrollCallsAsync(page, "scheduler-delayed-provider-static"),
            "the static card never re-applies");

        var position = await TimeRowPositionAsync(page, StaticCard);
        Assert.IsNotNull(position);
        Assert.IsTrue(position.SlotTop >= position.HeadBottom - 5 && position.SlotTop <= position.HeadBottom + 60,
            $"the first-render scroll still shows the 08:00 row (slotTop {position.SlotTop:F1}, headBottom {position.HeadBottom:F1})");

        await AssertNoBlazorErrorsAsync(errors);
    }

    [DataTestMethod]
    [DataRow(1440, 1100, "scheduler-delayed-provider", WeekCard)]
    [DataRow(390, 844, "scheduler-delayed-provider", WeekCard)]
    [DataRow(1440, 1100, "scheduler-delayed-provider-day", DayCard)]
    public async Task User_Wheel_During_The_Delay_Is_Not_Overridden(
        int width, int height, string testId, string card)
    {
        // The provider wait is pinned to 8 s so the wheel provably lands while the load is pending
        // (WASM boot eats the default 1.5 s window before the test can even start waiting).
        var (page, errors) = await OpenAsync(width, height, "?delayedMs=8000");

        // The first-render scroll of the empty grid lands while the load is still pending (8 s delay).
        await WaitForScrollCallsAsync(page, testId, 1);
        var before = await TimeRowPositionAsync(page, card);
        Assert.IsNotNull(before);
        Assert.IsTrue(before.ScrollTop > 0, "the first render scrolled the empty grid");

        // The user scrolls while the provider is still pending. The card sits far down the demo
        // page, so bring the scroller into the viewport first — a wheel outside the viewport
        // would scroll the page instead of the grid.
        var scroller = page.Locator(card).Locator("[data-tm-scroll]");
        await scroller.ScrollIntoViewIfNeededAsync();
        var box = (await scroller.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
        await page.Mouse.WheelAsync(0, 400);

        // The wheel's scroll is async in the browser: wait until the scroller actually moved past
        // the threshold instead of reading scrollTop once right after the gesture.
        await page.WaitForFunctionAsync(
            "([cardSelector, min]) => { const s = document.querySelector(cardSelector)?.querySelector('[data-tm-scroll]'); return !!s && s.scrollTop > min; }",
            new object[] { card, before.ScrollTop + 50 },
            new PageWaitForFunctionOptions { Timeout = 5000 });
        var wheeled = await TimeRowPositionAsync(page, card);
        Assert.IsNotNull(wheeled);
        Assert.IsTrue(wheeled.ScrollTop > before.ScrollTop + 50,
            $"the wheel moved the scroller (before {before.ScrollTop:F0}, after {wheeled.ScrollTop:F0})");

        // The load completes; the user's position must survive — no re-apply.
        await page.Locator(card).Locator(".tm-scheduler-timegrid-event").First
            .WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
        await page.WaitForTimeoutAsync(400);
        var after = await TimeRowPositionAsync(page, card);
        Assert.IsNotNull(after);
        Assert.AreEqual(wheeled.ScrollTop, after.ScrollTop, 2,
            "the completed load must not move a scroller the user scrolled");
        Assert.AreEqual(1, await ScrollCallsAsync(page, testId),
            "the re-apply was skipped: exactly one scrollToTime (the first render)");

        await AssertNoBlazorErrorsAsync(errors);
    }

    [TestMethod]
    public async Task Returning_To_A_Seen_Key_Does_Not_Rescroll()
    {
        // The provider wait is pinned low so the delayed load provably completes before the assert.
        var (page, errors) = await OpenAsync(1440, 1100, "?delayedMs=300");
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider", 2);

        // Week → Day: a new grid mounts (first-render scroll) and the Day key re-applies once.
        await page.Locator(WeekCard).Locator("[role='tab']:has-text('Day')").ClickAsync();
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider", 4);

        // Day → Week: the Week grid remounts (one first-render scroll) but the key was seen,
        // so the completed load must not re-apply. Wait for the events to paint, then settle —
        // no fixed sleep: the count is the assertion, not a clock.
        await page.Locator(WeekCard).Locator("[role='tab']:has-text('Week')").ClickAsync();
        await WaitForScrollCallsAsync(page, "scheduler-delayed-provider", 5);
        await page.Locator(WeekCard).Locator(".tm-scheduler-timegrid-event").First
            .WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
        await page.WaitForTimeoutAsync(300);
        Assert.AreEqual(5, await ScrollCallsAsync(page, "scheduler-delayed-provider"),
            "returning to a seen key remounts the grid but does not rescroll");

        await AssertNoBlazorErrorsAsync(errors);
    }

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(int width, int height, string query = "")
    {
        var context = await CreateContextAsync();
        await context.AddInitScriptAsync(CounterInitScript);
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");

        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, height);
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add(message);
        page.Console += (_, msg) =>
        {
            if (msg.Type == "error" && msg.Text.Contains("Unhandled exception", StringComparison.Ordinal))
                errors.Add(msg.Text);
        };

        await GotoAppReadyAsync(page, $"{BaseUrl}/scheduler{query}");
        await page.Locator("[data-testid='scheduler-delayed-section']")
            .WaitForAsync(new LocatorWaitForOptions { Timeout = 90000 });
        return (page, errors);
    }

    private static async Task WaitForScrollCallsAsync(IPage page, string testId, int count)
        => await page.WaitForFunctionAsync(
            "([id, n]) => (window.__tmSchedulerScrollCounts && window.__tmSchedulerScrollCounts[id] || 0) >= n",
            new object[] { testId, count },
            new PageWaitForFunctionOptions { Timeout = 15000 });

    private static async Task<int> ScrollCallsAsync(IPage page, string testId)
        => await page.EvaluateAsync<int>(
            "id => (window.__tmSchedulerScrollCounts && window.__tmSchedulerScrollCounts[id]) || 0", testId);

    /// <summary>
    /// The viewport offset of the 08:00 slot row against the sticky head bottom, plus the raw
    /// scrollTop — positions relative to the grid, never fixed pixels.
    /// </summary>
    private static async Task<TimeRowPosition?> TimeRowPositionAsync(IPage page, string card)
        => await page.EvaluateAsync<TimeRowPosition?>(
            """
            card => {
                const root = document.querySelector(card);
                if (!root) return null;
                const scroller = root.querySelector('[data-tm-scroll]');
                const head = root.querySelector('.tm-scheduler-timegrid-head');
                const slot = root.querySelector(".tm-scheduler-timegrid-slot[data-start$='T08:00']");
                if (!scroller || !slot) return null;
                const s = scroller.getBoundingClientRect();
                const h = head ? head.getBoundingClientRect() : s;
                const b = slot.getBoundingClientRect();
                return { slotTop: b.top - s.top, headBottom: h.bottom - s.top, scrollTop: scroller.scrollTop };
            }
            """, card);

    public sealed class TimeRowPosition
    {
        public double SlotTop { get; set; }
        public double HeadBottom { get; set; }
        public double ScrollTop { get; set; }
    }

    private static async Task AssertNoBlazorErrorsAsync(List<string> errors)
        => Assert.AreEqual(0, errors.Count,
            "The page raised unhandled exceptions: " + string.Join(" | ", errors));
}
