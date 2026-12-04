using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

public sealed class TmDocumentPageNavigatorTests : LocalizationTestBase
{
    [Fact]
    public void PageNavigator_RendersPageCountAndItems()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics()));

        cut.Find("[data-testid='document-page-navigator']").Should().NotBeNull();
        cut.Find("[data-testid='document-page-navigator-count']").TextContent.Should().Contain("3 pages");
        cut.FindAll("[data-testid='document-page-navigator-item']").Should().HaveCount(3);
    }

    [Fact]
    public void PageNavigator_ClickPage_InvokesNavigationCallback()
    {
        var navigated = -1;
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.OnNavigateToPage, EventCallback.Factory.Create<int>(this, page => navigated = page)));

        cut.FindAll("[data-testid='document-page-navigator-item']")[1].Click();

        navigated.Should().Be(1);
    }

    [Fact]
    public void PageNavigator_MarksActivePageAndOverflow()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ActivePageIndex, 2));

        var items = cut.FindAll("[data-testid='document-page-navigator-item']");
        items[2].GetAttribute("aria-current").Should().Be("page");
        cut.Find("[data-testid='document-page-navigator-overflow']").TextContent.Should().Contain("Overflow");
    }

    // ── Fáze 16: real page thumbnails ───────────────────────────────────────

    [Fact]
    public void Thumbnails_AttachOnceAfterTheFirstRender_AndNotAgainOnRerender()
    {
        var source = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, source));

        source.AttachCalls.Should().Be(1, "the navigator root is attached once, after the first render");
        cut.Render(parameters => parameters.Add(p => p.ActivePageIndex, 1));
        cut.Render(parameters => parameters.Add(p => p.ActivePageIndex, 2));
        source.AttachCalls.Should().Be(1, "a re-render with the same source never attaches again");
        source.DetachCalls.Should().Be(0);
    }

    [Fact]
    public async Task Thumbnails_DetachWhenTheNavigatorIsDisposed()
    {
        var source = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, source));

        await cut.InvokeAsync(() => ((IAsyncDisposable)cut.Instance).DisposeAsync().AsTask());

        source.DetachCalls.Should().Be(1);
    }

    [Fact]
    public void Thumbnails_WithoutASource_EveryPageKeepsItsOwnTabStop()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));

        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().OnlyContain(value => value == null, "without the module nothing moves the focus with the arrows, so no page may be skipped by Tab");
    }

    [Fact]
    public void Thumbnails_ASourceThatGoesAway_Detaches_AndALaterOneAttaches()
    {
        var first = new FakeThumbnailSource();
        var second = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, first));

        cut.Render(parameters => parameters.Add(p => p.ThumbnailSource, null));
        first.DetachCalls.Should().Be(1);
        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().OnlyContain(value => value == null, "the roving tab stop goes with the module");
        cut.Render(parameters => parameters.Add(p => p.ThumbnailSource, second));
        second.AttachCalls.Should().Be(1);
    }

    [Fact]
    public void Thumbnails_ASourceThatArrivesLater_IsAttachedWhenItAppears()
    {
        var source = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));
        source.AttachCalls.Should().Be(0);

        cut.Render(parameters => parameters.Add(p => p.ThumbnailSource, source));
        source.AttachCalls.Should().Be(1, "the editor's canvas host reference exists only after its own first render");
    }

    [Fact]
    public void Thumbnails_FailedAttach_KeepsThePlaceholderAndEveryTabStop()
    {
        var source = new FakeThumbnailSource { AttachResult = false };
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, source));
        cut.Render(parameters => parameters.Add(p => p.ActivePageIndex, 1));

        source.AttachCalls.Should().Be(1, "a failed attach is not retried on every render");
        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().OnlyContain(value => value == null);
    }

    [Fact]
    public void Thumbnails_ASpanWithDataPageIndex_IsRenderedEmpty_ForTheModuleToFill()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));

        var thumbnails = cut.FindAll(".tm-document-page-navigator__thumbnail[data-page-index]");
        thumbnails.Select(thumbnail => thumbnail.GetAttribute("data-page-index")).Should().Equal("0", "1", "2");
        thumbnails.Should().OnlyContain(thumbnail => thumbnail.GetAttribute("aria-hidden") == "true");
        thumbnails.Should().OnlyContain(thumbnail => thumbnail.ChildElementCount == 0,
            "the JS module owns the children of a thumbnail: Blazor must never render into it or its child indexes drift");
    }

    [Fact]
    public void Thumbnails_VirtualPageIsMarkedOnTheSpan_NotWithAChildElement()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));

        var thumbnails = cut.FindAll(".tm-document-page-navigator__thumbnail");
        thumbnails[1].GetAttribute("data-virtual").Should().Be("true");
        thumbnails[0].HasAttribute("data-virtual").Should().BeFalse();
    }

    [Fact]
    public void Items_AreNamedPageNOfM_AndKeepTheVisibleLabel()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));

        var items = cut.FindAll("[data-testid='document-page-navigator-item']");
        items[0].GetAttribute("aria-label").Should().Be("Page 1 of 3");
        items[2].GetAttribute("aria-label").Should().Be("Page 3 of 3");
        items[0].QuerySelector(".tm-document-page-navigator__label")!.TextContent.Should().Be("Page 1");
    }

    [Fact]
    public void Items_WithACustomLabel_KeepItInTheAccessibleName()
    {
        var metrics = new WysiwygPageMetrics
        {
            TotalPages = 2,
            Pages = [new WysiwygPageMetric { PageIndex = 0, PageNumber = 1, Label = "Cover" }, new WysiwygPageMetric { PageIndex = 1, PageNumber = 2 }]
        };
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, metrics));

        cut.FindAll("[data-testid='document-page-navigator-item']")[0].GetAttribute("aria-label")
            .Should().Be("Cover, Page 1 of 2", "the visible text 'Cover' stays inside the accessible name");
    }

    [Fact]
    public void Items_UseARovingTabStopOnTheActivePage_WhenThumbnailsAreAttached()
    {
        var source = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ActivePageIndex, 1)
            .Add(p => p.ThumbnailSource, source));

        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().Equal("-1", "0", "-1");
        cut.Render(parameters => parameters.Add(p => p.ActivePageIndex, 2));
        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().Equal("-1", "-1", "0");
    }

    [Fact]
    public async Task Thumbnails_DisposedDuringAPendingAttach_DetachesWhenTheLateAttachLands()
    {
        var source = new FakeThumbnailSource { Gate = new TaskCompletionSource<bool>() };
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, source));
        source.AttachCalls.Should().Be(1, "the attach is in flight");

        await cut.InvokeAsync(() => ((IAsyncDisposable)cut.Instance).DisposeAsync().AsTask());
        source.DetachCalls.Should().BeGreaterThan(0, "disposing detaches the attempted source too, so a pending attach is cancelled");
        var before = source.DetachCalls;
        source.Gate.SetResult(true);
        // The late attach detaches itself from a continuation: wait for THAT call (a fixed delay is a wall-clock bet a loaded machine loses).
        await source.WaitForDetachCallsAsync(before + 1);

        source.DetachCalls.Should().BeGreaterThan(before, "an attach that lands after the dispose detaches itself again");
    }

    [Fact]
    public async Task Thumbnails_SourceRemovedDuringAPendingAttach_DetachesTheAttempt_AndNeverMarksTheListActive()
    {
        var source = new FakeThumbnailSource { Gate = new TaskCompletionSource<bool>() };
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ThumbnailSource, source));

        cut.Render(parameters => parameters.Add(p => p.ThumbnailSource, null));
        source.DetachCalls.Should().Be(1, "the attempted source is detached, not only an attached one");
        source.Gate.SetResult(true);
        // The detach of the late attach is the proof that the attach continuation has run to its end: only then is the tab stop worth asserting.
        await source.WaitForDetachCallsAsync(2);

        cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex"))
            .Should().OnlyContain(value => value == null, "a late success of a replaced attach must not switch the roving tab stop on");
        source.DetachCalls.Should().BeGreaterThan(1, "the late attach detached itself");
    }

    [Fact]
    public void Items_ExactlyOneTabStop_AndItFallsBackToTheFirstPageWhenTheActiveOneIsNotListed()
    {
        var source = new FakeThumbnailSource();
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters
            .Add(p => p.Metrics, Metrics())
            .Add(p => p.ActivePageIndex, 99)
            .Add(p => p.ThumbnailSource, source));

        var tabindexes = cut.FindAll("[data-testid='document-page-navigator-item']").Select(item => item.GetAttribute("tabindex")).ToList();
        tabindexes.Count(value => value == "0").Should().Be(1, "one tab stop");
        tabindexes.Should().Equal("0", "-1", "-1");
    }

    [Fact]
    public void Items_OverflowWarning_IsDescribedByTheButton()
    {
        var cut = Render<TmDocumentPageNavigator>(parameters => parameters.Add(p => p.Metrics, Metrics()));

        var overflow = cut.Find("[data-testid='document-page-navigator-overflow']");
        var items = cut.FindAll("[data-testid='document-page-navigator-item']");
        items[2].GetAttribute("aria-describedby").Should().Be(overflow.Id, "a screen reader hears the overflow warning with the page it belongs to");
        overflow.Id.Should().NotBeNullOrWhiteSpace();
        items[0].HasAttribute("aria-describedby").Should().BeFalse();
    }

    private sealed class FakeThumbnailSource : IDocumentPageThumbnailSource
    {
        private readonly object _sync = new();
        private readonly List<(int AtLeast, TaskCompletionSource Signal)> _detachWaiters = [];
        private int _detachCalls;

        public int AttachCalls { get; private set; }
        public int DetachCalls { get { lock (_sync) { return _detachCalls; } } }
        public bool AttachResult { get; init; } = true;
        public TaskCompletionSource<bool>? Gate { get; init; }

        public async Task<bool> AttachPageThumbnailsAsync(ElementReference navigatorRoot)
        {
            AttachCalls++;
            if (Gate is not null)
            {
                return await Gate.Task;
            }

            return AttachResult;
        }

        /// <summary>Completes when <see cref="DetachCalls"/> has reached <paramref name="atLeast"/> (bounded, so a missing call fails instead of hanging).</summary>
        public Task WaitForDetachCallsAsync(int atLeast)
        {
            lock (_sync)
            {
                if (_detachCalls >= atLeast)
                {
                    return Task.CompletedTask;
                }

                var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _detachWaiters.Add((atLeast, signal));
                return signal.Task.WaitAsync(TimeSpan.FromSeconds(30));
            }
        }

        public Task DetachPageThumbnailsAsync(ElementReference navigatorRoot)
        {
            lock (_sync)
            {
                _detachCalls++;
                foreach (var waiter in _detachWaiters.Where(waiter => _detachCalls >= waiter.AtLeast).ToList())
                {
                    _detachWaiters.Remove(waiter);
                    waiter.Signal.TrySetResult();
                }
            }

            return Task.CompletedTask;
        }
    }

    private static WysiwygPageMetrics Metrics() => new()
    {
        TotalPages = 3,
        RenderedPages = 2,
        VirtualizedPages = 1,
        ActivePageIndex = 0,
        Pages =
        [
            new WysiwygPageMetric { PageIndex = 0, PageNumber = 1, Label = "Page 1", BlockIds = ["h1"] },
            new WysiwygPageMetric { PageIndex = 1, PageNumber = 2, Label = "Page 2", IsVirtual = true },
            new WysiwygPageMetric { PageIndex = 2, PageNumber = 3, Label = "Page 3", HasOverflow = true }
        ]
    };
}
