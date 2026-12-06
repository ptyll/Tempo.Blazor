using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Scheduler;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;
using Tempo.Blazor.Tests.Localization;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Components.Scheduler;

/// <summary>
/// Fáze 8 (2.17): resource-header avatars, public <c>ScrollToTimeAsync</c>,
/// <c>RescrollOnEventsLoaded</c>, and the compact toolbar title at 390 px.
/// </summary>
public class TmSchedulerPhase8Tests : LocalizationTestBase
{
    private static readonly DateTime Monday = new(2026, 6, 15);
    private static readonly DateOnly MondayDate = new(2026, 6, 15);
    private static readonly TimeSpan EightThirty = new(8, 30, 0);

    private static TmScheduleResource Room(string id, string name, string? type = null) => new()
    {
        Id = id,
        Name = name,
        ResourceType = type
    };

    private int ScrollCalls()
        => JSInterop.Invocations.Count(i => i.Identifier == "TempoBlazor.Scheduler.scrollToTime");

    private double LastScrollMinutes()
    {
        var call = JSInterop.Invocations.Last(i => i.Identifier == "TempoBlazor.Scheduler.scrollToTime");
        return (double)call.Arguments[1]!;
    }

    [Fact]
    public void ShowResourceAvatars_False_Omits_The_Avatar_In_TimeGrid_And_Timeline()
    {
        var resources = new List<TmScheduleResource> { Room("room-a", "Room Alpha", "Meeting room") };

        var grid = Render<TmSchedulerTimeGrid>(p => p
            .Add(c => c.Dates, [MondayDate])
            .Add(c => c.Resources, resources)
            .Add(c => c.ShowResourceAvatars, false));
        var timeline = Render<TmSchedulerTimelineView>(p => p
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.Resources, resources)
            .Add(c => c.ShowResourceAvatars, false));

        grid.FindAll(".tm-scheduler-resource-header-avatar").Should().BeEmpty();
        timeline.FindAll(".tm-scheduler-resource-header-avatar").Should().BeEmpty();
        grid.Find(".tm-scheduler-resource-header-name").TextContent.Should().Be("Room Alpha");
        timeline.Find(".tm-scheduler-resource-header-name").TextContent.Should().Be("Room Alpha");
    }

    [Fact]
    public void ShowResourceAvatars_Default_Keeps_The_Avatar()
    {
        var resources = new List<TmScheduleResource> { Room("room-a", "Room Alpha") };

        var grid = Render<TmSchedulerTimeGrid>(p => p
            .Add(c => c.Dates, [MondayDate])
            .Add(c => c.Resources, resources));
        var timeline = Render<TmSchedulerTimelineView>(p => p
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.Resources, resources));

        grid.FindAll(".tm-scheduler-resource-header-avatar").Should().ContainSingle();
        timeline.FindAll(".tm-scheduler-resource-header-avatar").Should().ContainSingle();
    }

    [Fact]
    public void ResourceHeaderTemplate_Wins_Over_ShowResourceAvatars()
    {
        var resources = new List<TmScheduleResource> { Room("room-a", "Room Alpha") };
        RenderFragment<TmScheduleResource> header = r => builder => builder.AddContent(0, $"HDR-{r.Id}");

        var grid = Render<TmSchedulerTimeGrid>(p => p
            .Add(c => c.Dates, [MondayDate])
            .Add(c => c.Resources, resources)
            .Add(c => c.ShowResourceAvatars, false)
            .Add(c => c.ResourceHeaderTemplate, header));

        grid.Find(".tm-scheduler-timegrid-resource-label").TextContent.Should().Contain("HDR-room-a");
        grid.FindAll(".tm-scheduler-resource-header-avatar").Should().BeEmpty();
    }

    [Fact]
    public void TmScheduler_Forwards_ShowResourceAvatars_False()
    {
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ShowResourceAvatars, false)
            .Add(c => c.Resources, new List<TmScheduleResource> { Room("room-a", "Room Alpha") }));

        cut.FindAll(".tm-scheduler-resource-header-avatar").Should().BeEmpty();
        cut.Find(".tm-scheduler-resource-header-name").TextContent.Should().Be("Room Alpha");
    }

    [Fact]
    public async Task ScrollToTimeAsync_Reapplies_The_Parameter_And_An_Explicit_Time_Does_Not_Change_It()
    {
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty));

        ScrollCalls().Should().Be(1);
        LastScrollMinutes().Should().Be(510d);

        await cut.InvokeAsync(() => cut.Instance.ScrollToTimeAsync());
        ScrollCalls().Should().Be(2, "null re-applies ScrollToTime after the first render");
        LastScrollMinutes().Should().Be(510d);

        await cut.InvokeAsync(() => cut.Instance.ScrollToTimeAsync(new TimeSpan(9, 0, 0)));
        ScrollCalls().Should().Be(3, "an explicit time scrolls once without changing the parameter");
        LastScrollMinutes().Should().Be(540d);
        cut.Instance.ScrollToTime.Should().Be(EightThirty);
    }

    [Fact]
    public async Task ScrollToTimeAsync_Is_A_NoOp_In_Month_And_Agenda()
    {
        var month = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Month)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty));
        ScrollCalls().Should().Be(0);

        await month.InvokeAsync(() => month.Instance.ScrollToTimeAsync());
        await month.InvokeAsync(() => month.Instance.ScrollToTimeAsync(new TimeSpan(9, 0, 0)));
        ScrollCalls().Should().Be(0, "Month has no time grid");

        var agenda = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Agenda)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty));
        await agenda.InvokeAsync(() => agenda.Instance.ScrollToTimeAsync());
        ScrollCalls().Should().Be(0, "Agenda has no time grid");
    }

    [Fact]
    public async Task ScrollToTimeAsync_Scrolls_Week_And_Timeline()
    {
        var week = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Week)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty));
        var weekBefore = ScrollCalls();
        await week.InvokeAsync(() => week.Instance.ScrollToTimeAsync(new TimeSpan(10, 0, 0)));
        ScrollCalls().Should().Be(weekBefore + 1);
        LastScrollMinutes().Should().Be(600d);

        var timeline = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Timeline)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.Resources, new List<TmScheduleResource> { Room("room-a", "Room A") }));
        var timelineBefore = ScrollCalls();
        await timeline.InvokeAsync(() => timeline.Instance.ScrollToTimeAsync());
        ScrollCalls().Should().Be(timelineBefore + 1);
        LastScrollMinutes().Should().Be(510d);
    }

    [Fact]
    public async Task RescrollOnEventsLoaded_Rescrolls_Once_After_A_Delayed_Provider_Completes()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => gate.Task);

        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        cut.WaitForAssertion(() => ScrollCalls().Should().Be(1, "first-render scroll of the empty grid"));

        await cut.InvokeAsync(() => gate.TrySetResult([]));
        cut.WaitForAssertion(() =>
            ScrollCalls().Should().Be(2, "exactly one more scrollToTime after the delayed load"));
    }

    [Fact]
    public void RescrollOnEventsLoaded_Reapplies_After_The_First_Load_Of_A_Range_Only()
    {
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmScheduleEvent>>([]));

        DateTime date = Monday;
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        var afterFirstLoad = ScrollCalls();
        afterFirstLoad.Should().Be(2, "first-render scroll plus one rescroll after the completed load");

        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider)
            .Add(c => c.Class, "host-rerender"));
        ScrollCalls().Should().Be(afterFirstLoad,
            "a parent re-render with the same (view, range) must not rescroll");

        cut.Find("[data-testid='scheduler-next']").Click();
        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));
        ScrollCalls().Should().Be(afterFirstLoad + 1,
            "the first completed load of a new visible range re-applies the scroll once");
    }

    [Fact]
    public void RescrollOnEventsLoaded_Does_Not_Rescroll_When_Returning_To_A_Seen_Key()
    {
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmScheduleEvent>>([]));

        var view = TmScheduleViewType.Week;
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, view)
            .Add(c => c.ViewChanged, EventCallback.Factory.Create<TmScheduleViewType>(this, v => view = v))
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));

        var afterWeek = ScrollCalls();
        afterWeek.Should().Be(2, "Week first-render scroll plus one rescroll");

        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.ViewChanged, EventCallback.Factory.Create<TmScheduleViewType>(this, v => view = v))
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));
        var afterDay = ScrollCalls();
        afterDay.Should().Be(afterWeek + 2, "Day mounts a new grid (first-render) plus one rescroll for the new key");

        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Week)
            .Add(c => c.ViewChanged, EventCallback.Factory.Create<TmScheduleViewType>(this, v => view = v))
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider));
        ScrollCalls().Should().Be(afterDay + 1,
            "Week → Day → Week remounts the Week grid (one first-render scroll) and must not rescroll the seen key");
    }

    [Fact]
    public void RescrollOnEventsLoaded_Default_Does_Not_Rescroll_On_A_New_Range()
    {
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmScheduleEvent>>([]));

        DateTime date = Monday;
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.DataProvider, provider));

        var first = ScrollCalls();
        first.Should().Be(1, "2.16 scrolls once after the first grid render");

        cut.Find("[data-testid='scheduler-next']").Click();
        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.DataProvider, provider));
        ScrollCalls().Should().Be(1, "the default keeps the 2.16 once-per-grid contract");
    }

    [Fact]
    public async Task Delayed_Provider_Load_Closes_A_Detail_Whose_Event_Vanished()
    {
        var first = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => ++calls == 1 ? first.Task : second.Task);

        var standup = new TmScheduleEvent
        {
            Id = "standup",
            Title = "Standup",
            Start = Monday.AddHours(9),
            End = Monday.AddHours(10),
        };

        DateTime date = Monday;
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.LayoutMode, TmLayoutMode.Desktop)
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.DataProvider, provider)
            .Add(c => c.EventDetailTemplate, (RenderFragment<TmScheduleEvent>)(evt =>
                b => b.AddMarkupContent(0, $"<p class=\"detail\">{evt.Title}</p>"))));

        await cut.InvokeAsync(() => first.TrySetResult([standup]));
        cut.WaitForAssertion(() => cut.Find("[data-event-id='standup']").Should().NotBeNull());
        cut.Find("[data-event-id='standup']").Click();
        cut.Find("aside.tm-side-panel--docked .detail").TextContent.Should().Contain("Standup");

        cut.Find("[data-testid='scheduler-next']").Click();
        cut.Render(p => p
            .Add(c => c.LayoutMode, TmLayoutMode.Desktop)
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, date)
            .Add(c => c.CurrentDateChanged, EventCallback.Factory.Create<DateTime>(this, d => date = d))
            .Add(c => c.DataProvider, provider)
            .Add(c => c.EventDetailTemplate, (RenderFragment<TmScheduleEvent>)(evt =>
                b => b.AddMarkupContent(0, $"<p class=\"detail\">{evt.Title}</p>"))));

        cut.FindAll(".detail").Should().NotBeEmpty(
            "the pending load keeps the previous events, so the open detail stays until it completes");

        await cut.InvokeAsync(() => second.TrySetResult([]));
        cut.WaitForAssertion(() =>
            cut.FindAll(".detail").Should().BeEmpty(
                "an async load must close a detail whose event vanished, as in 2.16"));
    }

    [Fact]
    public async Task Delayed_Provider_Fault_Is_Logged_And_Dispatched()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<TmScheduleEvent>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = Substitute.For<IScheduleDataProvider>();
        provider.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => gate.Task);

        var log = new CapturingLogger<TmScheduler>();
        Services.AddSingleton<ILogger<TmScheduler>>(log);

        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.DataProvider, provider));

        cut.Find(".tm-scheduler").Should().NotBeNull("a provider task that hasn't finished must not block first paint");

        var boom = new InvalidOperationException("provider boom");
        await cut.InvokeAsync(() => gate.TrySetException(boom));

        await EventuallyAsync(() =>
            log.Warnings.Should().ContainSingle(w =>
                w.Contains("DataProvider.GetEventsAsync failed after first paint", StringComparison.Ordinal)));
    }

    [Fact]
    public void RescrollOnEventsLoaded_Clears_Seen_Keys_When_DataProvider_Changes()
    {
        var provider1 = Substitute.For<IScheduleDataProvider>();
        provider1.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmScheduleEvent>>([]));
        var provider2 = Substitute.For<IScheduleDataProvider>();
        provider2.GetEventsAsync(Arg.Any<TmScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmScheduleEvent>>([]));

        var cut = Render<TmScheduler>(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider1));

        var afterFirst = ScrollCalls();
        afterFirst.Should().Be(2, "first-render scroll plus one rescroll after the completed load");

        cut.Render(p => p
            .Add(c => c.View, TmScheduleViewType.Day)
            .Add(c => c.CurrentDate, Monday)
            .Add(c => c.ScrollToTime, EightThirty)
            .Add(c => c.RescrollOnEventsLoaded, true)
            .Add(c => c.DataProvider, provider2));
        ScrollCalls().Should().Be(afterFirst + 1,
            "a new DataProvider instance clears seen keys so the completed load re-applies");
    }

    [Fact]
    public void Compact_Toolbar_Keeps_The_Title_Outside_The_Navigation_Group()
    {
        var cut = Render<TmScheduler>(p => p
            .Add(c => c.LayoutMode, TmLayoutMode.Mobile)
            .Add(c => c.View, TmScheduleViewType.Week)
            .Add(c => c.CurrentDate, Monday));

        var header = cut.Find(".tm-scheduler-toolbar-compact-header");
        header.QuerySelector(".tm-scheduler-toolbar-title").Should().NotBeNull();
        header.QuerySelector(".tm-scheduler-toolbar-nav .tm-scheduler-toolbar-title").Should().BeNull(
            "the compact title is no longer inside .tm-scheduler-toolbar-nav[data-tm-group=navigation]");
        header.QuerySelector(".tm-scheduler-toolbar-compact-controls").Should().NotBeNull();
        header.QuerySelector(".tm-scheduler-toolbar-compact-controls [data-tm-group='navigation']").Should().NotBeNull();
        header.QuerySelector(".tm-scheduler-toolbar-compact-controls [data-tm-group='view']").Should().NotBeNull();
        cut.Find("[data-testid='scheduler-prev']").Should().NotBeNull();
        cut.Find("[data-testid='scheduler-next']").Should().NotBeNull();
        cut.Find("[data-testid='scheduler-today']").Should().NotBeNull();
        cut.Find("[data-testid='scheduler-view']").Should().NotBeNull();

        var css = ThemeCss.ComponentCss("_scheduler.css");
        var at = css.IndexOf(".tm-scheduler-toolbar-compact-header", StringComparison.Ordinal);
        at.Should().BeGreaterThanOrEqualTo(0);
        var open = css.IndexOf('{', at);
        var close = css.IndexOf('}', open);
        var body = css[open..(close + 1)];
        body.Should().Contain("flex-wrap: wrap");
        body.Should().NotContain("flex-direction: column");
    }

    [Fact]
    public void Compact_Title_Does_Not_Ellipsize()
    {
        var css = ThemeCss.ComponentCss("_scheduler.css");
        var at = css.IndexOf(".tm-scheduler-toolbar--compact .tm-scheduler-toolbar-title-text", StringComparison.Ordinal);
        at.Should().BeGreaterThanOrEqualTo(0, "compact title wrapping is a rule of its own");
        var open = css.IndexOf('{', at);
        var close = css.IndexOf('}', open);
        var body = css[open..(close + 1)];
        body.Should().NotContain("text-overflow: ellipsis");
        body.Should().NotContain("white-space: nowrap");
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
                Warnings.Add(formatter(state, exception));
        }
    }
}
