using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using Tempo.Blazor.Components.Scheduler;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Scheduler;

/// <summary>
/// Fáze 12 (2.17): the <c>RescrollOnEventsLoaded</c> re-apply must not override a scroll the user
/// made while the load was pending. The scheduler JS marks its scroller
/// (<c>data-tm-user-scrolled</c>) on wheel / touchmove / scrollbar pointerdown / scrolling keys —
/// never on a programmatic <c>scrollTo</c> — and the pending re-apply consumes that marker through
/// the <c>TempoBlazor.Scheduler.userScrolled</c> interop. These tests drive the interop answer from
/// bUnit (the marker mechanics themselves are node-tested against scheduler.js).
/// </summary>
public class TmSchedulerScrollToTimeTests : LocalizationTestBase
{
    private static readonly DateTime Monday = new(2026, 6, 15);
    private static readonly TimeSpan EightThirty = new(8, 30, 0);

    private int ScrollCalls()
        => JSInterop.Invocations.Count(i => i.Identifier == "TempoBlazor.Scheduler.scrollToTime");

    private int UserScrolledCalls()
        => JSInterop.Invocations.Count(i => i.Identifier == "TempoBlazor.Scheduler.userScrolled");

    private static IScheduleDataProvider GatedProvider(TaskCompletionSource<IReadOnlyList<TmScheduleEvent>> gate)
    {
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => gate.Task);
        return provider;
    }

    [Fact]
    public async Task Rescroll_Skipped_And_Key_Marked_When_The_User_Scrolled_During_A_Pending_Load()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = GatedProvider(gate);
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        cut.WaitForAssertion(() => ScrollCalls().Should().Be(1, "first-render scroll of the empty grid"));

        // The scroller carries the user-scroll marker when the load completes.
        JSInterop.Setup<bool>("TempoBlazor.Scheduler.userScrolled", _ => true).SetResult(true);

        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() => UserScrolledCalls().Should().BeGreaterThan(0));
        ScrollCalls().Should().Be(1, "a user scroll made while the load was pending must win — no re-apply");

        // The key is handled: a host re-render with the same provider instance does not retry —
        // TrackRescrollInputs sees the unchanged inputs and keeps the seen set, and the completed
        // load's QueueRescroll finds the key already handled. No further userScrolled read runs.
        var reads = UserScrolledCalls();
        JSInterop.Setup<bool>("TempoBlazor.Scheduler.userScrolled", _ => true).SetResult(false);
        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider)
            .Add(c => c.Class, "host-rerender"));
        ScrollCalls().Should().Be(1, "the skipped re-apply marks the key as done, exactly like an applied one");
        UserScrolledCalls().Should().Be(reads, "a handled key never reaches the pending pass again");
    }

    [Fact]
    public async Task Rescroll_Still_Applies_Once_Without_A_User_Scroll()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Week)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, GatedProvider(gate)));

        cut.WaitForAssertion(() => ScrollCalls().Should().Be(1, "first-render scroll of the empty grid"));

        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() =>
            ScrollCalls().Should().Be(2, "without a user scroll the re-apply runs once, as before"));
    }

    [Fact]
    public async Task Explicit_ScrollToTimeAsync_Applies_Even_After_A_Skipped_Rescroll()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, GatedProvider(gate)));

        cut.WaitForAssertion(() => ScrollCalls().Should().Be(1));
        JSInterop.Setup<bool>("TempoBlazor.Scheduler.userScrolled", _ => true).SetResult(true);
        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() => UserScrolledCalls().Should().BeGreaterThan(0));
        ScrollCalls().Should().Be(1, "the automatic re-apply is skipped");

        await cut.InvokeAsync(() => cut.Instance.ScrollToTimeAsync());
        ScrollCalls().Should().Be(2, "an explicit host call always applies — the guard only covers the automatic re-apply");
    }

    [Fact]
    public async Task A_New_Key_Resets_The_Marker_On_The_Navigation_Render()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = GatedProvider(gate);

        DateTime date = Monday;
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        cut.WaitForAssertion(() => ScrollCalls().Should().Be(1));

        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() => ScrollCalls().Should().Be(2, "no marker, no user scroll: the re-apply runs"));

        var calls = JSInterop.Invocations.Select(i => i.Identifier).ToList();
        var firstReset = calls.IndexOf("TempoBlazor.Scheduler.resetUserScroll");
        var firstRead = calls.IndexOf("TempoBlazor.Scheduler.userScrolled");
        firstReset.Should().BeGreaterThanOrEqualTo(0, "a fresh key resets the stale marker before reading it");
        firstRead.Should().BeGreaterThan(firstReset, "the reset runs before the first read of the key");

        // Navigating to an unseen range queues a new key, which resets the marker again — a scroll
        // made under the previous key must not leak into the new one's pending pass.
        cut.Find("[data-testid='scheduler-next']").Click();
        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        calls = JSInterop.Invocations.Select(i => i.Identifier).ToList();
        calls.Count(i => i == "TempoBlazor.Scheduler.resetUserScroll").Should().BeGreaterThanOrEqualTo(2,
            "each new (view, range) key resets the marker again");
    }

    [Fact]
    public async Task Changing_ScrollToTime_Resets_The_Marker_Before_The_Next_Read()
    {
        // Ordering matters here, and bUnit's JSInterop.Invocations is grouped by identifier, not
        // chronological — a bare recording IJSRuntime keeps the real call order.
        var js = new RecordingJSRuntime();
        Services.AddSingleton<IJSRuntime>(js);
        int Scrolls() => js.Calls.Count(c => c == "TempoBlazor.Scheduler.scrollToTime");

        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = GatedProvider(gate);

        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        cut.WaitForAssertion(() => Scrolls().Should().Be(1, "first-render scroll of the empty grid"));

        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() => Scrolls().Should().Be(2, "the completed load re-applies once"));
        var firstRead = js.Calls.IndexOf("TempoBlazor.Scheduler.userScrolled");
        firstRead.Should().BeGreaterThanOrEqualTo(0);

        // A new ScrollToTime with the same (view, range) clears the seen set AND the seen-key
        // marker: the re-apply below must run only after a fresh resetUserScroll. The provider
        // now answers immediately, so the whole input-change pass is one render.
        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, new TimeSpan(9, 30, 0))
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider)
            .Add(c => c.Class, "host-rerender"));

        cut.WaitForAssertion(() => Scrolls().Should().Be(3, "a new ScrollToTime re-applies after the reset"));
        var secondReset = js.Calls.LastIndexOf("TempoBlazor.Scheduler.resetUserScroll");
        var secondRead = js.Calls.LastIndexOf("TempoBlazor.Scheduler.userScrolled");
        secondReset.Should().BeGreaterThan(firstRead,
            "the input change drops the seen-key marker, so the next render resets the stale scroll marker");
        secondRead.Should().BeGreaterThan(secondReset,
            "the pending pass reads the marker only after the fresh reset");
    }

    /// <summary>
    /// A bare <see cref="IJSRuntime"/> that records every interop call in chronological order and
    /// answers defaults (false for the userScrolled probe). JS-module imports get an inert module
    /// so child views that import their own script still run.
    /// </summary>
    private sealed class RecordingJSRuntime : IJSRuntime
    {
        public List<string> Calls { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            if (identifier.Equals("import", StringComparison.Ordinal))
                return new ValueTask<TValue>((TValue)(object)new InertModule());
            return new ValueTask<TValue>(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);

        private sealed class InertModule : IJSObjectReference
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
                => new(default(TValue)!);

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
                => new(default(TValue)!);

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
