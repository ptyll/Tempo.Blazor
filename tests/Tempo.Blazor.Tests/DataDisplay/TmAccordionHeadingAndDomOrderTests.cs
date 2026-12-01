using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.DataDisplay;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataDisplay;

/// <summary>
/// Plan 146c7e1b phase 44 — two additive pieces of the accordion:
/// <list type="bullet">
/// <item><c>HeadingLevel</c> (item parameter + accordion default): the header button is wrapped in
/// an <c>&lt;hN&gt;</c> (WAI-ARIA APG accordion pattern); <c>null</c> keeps today's DOM byte-identical
/// (pinned in <see cref="TmAccordionAssociationAndOrderTests"/>).</item>
/// <item>the DOM order of the items for hosts that READ it (<c>OnItemToggled.Index</c>, the
/// <c>ExpandedKeysChanged</c> snapshot, the single-mode "first expanded key wins" rule): the render
/// pass cannot see a pure re-order of retained keyed items, or an insert next to an item Blazor does
/// not re-parameterise, so the accordion asks the browser (<c>compareDocumentPosition</c> in
/// <c>tm-accordion.js</c>) — only for such a host, only at a toggle or after a render that leaves
/// the answer observable.</item>
/// </list>
/// </summary>
public class TmAccordionHeadingAndDomOrderTests : LocalizationTestBase
{
    // ── HeadingLevel ─────────────────────────────────────────────────────────

    [Fact]
    public void HeadingLevel_Null_RendersNoHeadingElement()
    {
        var cut = Render<HeadingHost>();

        cut.FindAll("h1,h2,h3,h4,h5,h6").Should().BeEmpty();
        cut.FindAll(".tm-accordion-item__heading").Should().BeEmpty();
        cut.Find(".tm-accordion-item > .tm-accordion-item__header").Should().NotBeNull(
            "without the opt-in the header button stays a direct child of the item");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void HeadingLevel_WrapsTheHeaderButtonInTheRequestedHeading(int level)
    {
        var cut = Render<HeadingHost>(p => p.Add(h => h.ItemLevel, level));

        var heading = cut.Find($"h{level}.tm-accordion-item__heading");
        heading.Children.Should().ContainSingle().Which.ClassList.Should().Contain("tm-accordion-item__header");
        heading.ParentElement!.ClassList.Should().Contain("tm-accordion-item");
        heading.ParentElement.Children[0].TagName.Should().Be($"H{level}", "the heading takes the place of the button");
    }

    [Fact]
    public void HeadingLevel_Markup_IsTheDefaultMarkupPlusTheWrapperOnly()
    {
        var cut = Render<HeadingHost>(p => p.Add(h => h.ItemLevel, 3));

        cut.MarkupMatches("""
            <div class="tm-accordion ">
              <div class="tm-accordion-item   ">
                <h3 class="tm-accordion-item__heading">
                  <button type="button" class="tm-accordion-item__header" aria-expanded="false" blazor:onclick="1">
                    <span class="tm-accordion-item__header-text"><span><span class="tm-accordion-item__title">First</span></span></span>
                    <span class="tm-accordion-item__chevron"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><polyline points="6 9 12 15 18 9"></polyline></svg></span>
                  </button>
                </h3>
              </div>
            </div>
            """);
    }

    [Theory]
    [InlineData(-4, 2)]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(7, 6)]
    [InlineData(99, 6)]
    public void HeadingLevel_OutsideTwoToSix_IsClamped(int requested, int rendered)
    {
        var cut = Render<HeadingHost>(p => p.Add(h => h.ItemLevel, requested));

        cut.FindAll(".tm-accordion-item__heading").Should().ContainSingle()
            .Which.TagName.Should().Be($"H{rendered}");
    }

    [Fact]
    public void HeadingLevel_OnTheAccordion_IsTheDefaultOfEveryItem_AndAnItemValueWins()
    {
        var cut = Render<HeadingHost>(p => p.Add(h => h.GroupLevel, 4).Add(h => h.Second, true).Add(h => h.SecondLevel, 5));

        var tags = cut.FindAll(".tm-accordion-item__heading").Select(h => h.TagName).ToArray();
        tags.Should().Equal("H4", "H5");
    }

    [Fact]
    public async Task HeadingLevel_ChangedOnTheAccordion_ReachesItemsBlazorDoesNotReparameterise()
    {
        // Header-only items (immutable parameters, no body, no callbacks) are skipped by the diff, so
        // the accordion pushes the new default into every registered item itself.
        var cut = Render<HeadingHost>(p => p.Add(h => h.GroupLevel, 3).Add(h => h.Second, true));
        cut.FindAll(".tm-accordion-item__heading").Select(h => h.TagName).Should().Equal("H3", "H3");

        await cut.InvokeAsync(() => cut.Instance.SetGroupLevel(5));
        cut.FindAll(".tm-accordion-item__heading").Select(h => h.TagName).Should().Equal("H5", "H5");

        await cut.InvokeAsync(() => cut.Instance.SetGroupLevel(null));
        cut.FindAll(".tm-accordion-item__heading").Should().BeEmpty("clearing the default restores the heading-free DOM");
    }

    [Fact]
    public void HeadingLevel_ToggleStillWorks_AndAriaExpandedStaysOnTheButton()
    {
        var cut = Render<HeadingHost>(p => p.Add(h => h.ItemLevel, 3));

        cut.Find(".tm-accordion-item__heading > button").Click();

        var button = cut.Find(".tm-accordion-item__heading > button");
        button.GetAttribute("aria-expanded").Should().Be("true");
        cut.Find(".tm-accordion-item__heading").HasAttribute("aria-expanded").Should().BeFalse();
        cut.FindAll(".tm-accordion-item__body").Should().ContainSingle();
    }

    [Fact]
    public void HeadingLevel_StandaloneItem_Wraps_AndDisabledStaysOnTheButton()
    {
        var cut = Render<TmAccordionItem>(p => p
            .Add(i => i.Title, "Alone")
            .Add(i => i.HeadingLevel, 4)
            .Add(i => i.Disabled, true));

        var heading = cut.Find("h4.tm-accordion-item__heading");
        heading.Children[0].HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void HeadingLevel_WithAssociateIds_KeepsTheIdsOnTheButtonAndTheBody()
    {
        var cut = Render<TmAccordionItem>(p => p
            .Add(i => i.Title, "Ids")
            .Add(i => i.HeadingLevel, 3)
            .Add(i => i.AssociateIds, true)
            .Add(i => i.IsExpanded, true)
            .Add(i => i.ChildContent, (RenderFragment)(b => b.AddContent(0, "Body"))));

        var button = cut.Find(".tm-accordion-item__heading > button");
        var body = cut.Find(".tm-accordion-item__body");
        button.GetAttribute("aria-controls").Should().Be(body.GetAttribute("id"));
        body.GetAttribute("aria-labelledby").Should().Be(button.GetAttribute("id"));
        cut.Find(".tm-accordion-item__heading").HasAttribute("id").Should().BeFalse("the heading carries no id of its own");
    }

    // ── DOM order: a host that reads Index / the snapshot ───────────────────

    [Fact]
    public async Task PureReorderOfRetainedHeaderOnlyItems_IsKnownAtTheFirstToggle()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("C", "B", "A");

        host.FindAll(".tm-accordion-item__header")[0].Click();   // C: first in the DOM
        host.FindAll(".tm-accordion-item__header")[2].Click();   // A: last in the DOM

        host.Instance.Events.Should().Equal(["c:True:0", "a:True:2"]);
        host.Instance.Snapshots[^1].Should().Equal(["c", "a"], "the snapshot follows the DOM order, not the creation order");
        js.OrderCalls.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task TwoTogglesWithNoRenderInBetween_NeedOnlyTheQuestionTheMovingRenderAsked()
    {
        var (js, host) = RenderOrderHost<BodyItemsHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        host.WaitForAssertion(() => js.OrderCalls.Should().Be(1, "the render that moved the items asked once"));
        host.FindAll(".tm-accordion-item__header")[0].Click();   // C
        host.FindAll(".tm-accordion-item__header")[2].Click();   // A

        host.Instance.Events.Should().Equal(["c:True:0", "c:False:0", "a:True:2"], "single mode closes C implicitly");
        js.OrderCalls.Should().Be(1, "a toggle finds the order fresh — the accordion's own render does not stale it");
    }

    [Fact]
    public async Task PureReorderOfRetainedItemsWithBodies_IsKnownAtTheFirstToggle_WithoutAnExtraRender()
    {
        var (_, host) = RenderOrderHost<BodyItemsHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        host.FindAll(".tm-accordion-item__header")[0].Click();

        host.Instance.Events.Should().Equal(["c:True:0"]);
    }

    [Fact]
    public async Task ItemInsertedNextToHeaderOnlyItems_TakesItsDomPosition()
    {
        // x is parameterised (it is new); a and c are skipped by the diff — the render pass alone
        // would leave the registry at a, c, x.
        var (_, host) = RenderOrderHost<HeaderOnlyHost>(p => p.Add(h => h.Keys, new[] { "a", "c" }));

        await host.InvokeAsync(() => host.Instance.SetKeys(["x", "a", "c"]));
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("X", "A", "C");

        host.FindAll(".tm-accordion-item__header")[2].Click();   // C
        host.FindAll(".tm-accordion-item__header")[0].Click();   // X

        host.Instance.Events.Should().Equal(["c:True:2", "x:True:0"]);
        host.Instance.Snapshots[^1].Should().Equal(["x", "c"]);
    }

    [Fact]
    public async Task ItemInsertedInTheMiddleOfHeaderOnlyItems_TakesItsDomPosition()
    {
        var (_, host) = RenderOrderHost<HeaderOnlyHost>(p => p.Add(h => h.Keys, new[] { "a", "c" }));

        await host.InvokeAsync(() => host.Instance.SetKeys(["a", "x", "c"]));
        host.FindAll(".tm-accordion-item__header")[1].Click();

        host.Instance.Events.Should().Equal(["x:True:1"]);
    }

    [Fact]
    public async Task WithoutBrowserAnswer_TheRenderPassOrderIsTheFallback_AndNothingThrows()
    {
        // bUnit's loose runtime answers every invoke with null: the order the render pass learned stays.
        var host = Render<BodyItemsHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        await host.InvokeAsync(() => host.Instance.Rerender()); // the documented next-render pickup
        host.FindAll(".tm-accordion-item__header")[0].Click();

        host.Instance.Events.Should().Equal(["c:True:0"]);
    }

    [Fact]
    public async Task ABrowserFailure_FallsBackToTheRenderPassOrder_AndTheToggleStillWorks()
    {
        var (js, host) = RenderOrderHost<BodyItemsHost>();
        js.FailOrder = true;

        await host.InvokeAsync(() => host.Instance.Reverse());
        await host.InvokeAsync(() => host.Instance.Rerender());
        host.FindAll(".tm-accordion-item__header")[0].Click();

        host.Instance.Events.Should().Equal(["c:True:0"]);
        js.OrderCalls.Should().Be(1, "after the first failure the browser is not asked again");
    }

    [Fact]
    public async Task AHostThatReadsNothing_NeverTouchesTheBrowser()
    {
        var (js, host) = RenderOrderHost<SilentHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        foreach (var header in host.FindAll(".tm-accordion-item__header")) header.Click();

        js.OrderCalls.Should().Be(0);
        js.Imports.Should().Be(0, "the module is not even imported for a host that never reads the order");
    }

    [Fact]
    public async Task EveryHostRender_AsksTheBrowserOnce_AndAToggleAsksNothingMore()
    {
        var (js, host) = RenderOrderHost<BodyItemsHost>();
        js.OrderCalls.Should().Be(0, "the first render IS the DOM order");

        for (var i = 1; i <= 3; i++)
        {
            await host.InvokeAsync(() => host.Instance.Rerender());
            host.WaitForAssertion(() => js.OrderCalls.Should().Be(i, "one question per render the host caused"));
        }

        host.FindAll(".tm-accordion-item__header")[1].Click();
        host.FindAll(".tm-accordion-item__header")[1].Click();
        js.OrderCalls.Should().Be(3, "the accordion's own render after a toggle leaves the order fresh");
    }

    [Fact]
    public async Task SingleMode_FirstExpandedKeyWins_FollowsABrowserOrderAfterAPureReorder()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>(p => p
            .Add(h => h.Multiple, false)
            .Add(h => h.InitialKeys, new[] { "a", "b" }));

        // DOM a, b, c: the first expanded key in DOM order is "a".
        ExpandedTitles(host).Should().Equal("A");

        await host.InvokeAsync(() => host.Instance.Reverse());   // DOM c, b, a: now "b" comes first
        host.WaitForAssertion(() => ExpandedTitles(host).Should().Equal("B"));
        js.OrderCalls.Should().BeGreaterThan(0);
    }

    // ── overlap, staleness and failure of the browser question (async fake) ──

    [Fact]
    public async Task DoubleClickWhileTheBrowserAnswersIsPending_RunsTwoToggles_OneAfterTheOther()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();
        js.HoldAnswers = true;
        await host.InvokeAsync(() => host.Instance.Reverse());              // DOM c, b, a; the render asks

        host.FindAll(".tm-accordion-item__header")[0].Click();              // C opens (asks, pending)
        host.FindAll(".tm-accordion-item__header")[0].Click();              // C again: waits for the first

        host.Instance.Events.Should().BeEmpty("nothing is decided before the browser answered");
        await SettleAsync(js, () => host.Instance.Events.Count == 2);
        host.Instance.Events.Should().Equal(["c:True:0", "c:False:0"]);
        host.Instance.Snapshots[^1].Should().BeEmpty("the second toggle read the state the first one left");
    }

    [Fact]
    public async Task ItemRemovedWhileTheBrowserAnswersIsPending_RaisesNothing_AndNeverReportsMinusOne()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();
        js.HoldAnswers = true;
        await host.InvokeAsync(() => host.Instance.Reverse());
        host.FindAll(".tm-accordion-item__header")[0].Click();              // C, pending

        await host.InvokeAsync(() => host.Instance.SetKeys(["b", "a"]));    // C is removed meanwhile
        await SettleAsync(js, () => false, rounds: 20);   // let every question and the dropped toggle finish
        js.PendingCount.Should().Be(0);

        host.Instance.Events.Should().BeEmpty("a toggle of an item that is gone is dropped, not reported");
        host.Instance.Events.Should().NotContain(e => e.EndsWith(":-1"));
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("B", "A");
    }

    [Fact]
    public async Task HostReorderWhileTheBrowserAnswersIsPending_TheNewerOrderWins()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();
        js.HoldAnswers = true;
        await host.InvokeAsync(() => host.Instance.Reverse());              // DOM c, b, a
        host.FindAll(".tm-accordion-item__header")[0].Click();              // C, asked under the first order
        await host.InvokeAsync(() => host.Instance.Reverse());              // DOM a, b, c again: that answer is stale

        await SettleAsync(js, () => host.Instance.Events.Count == 1);
        host.Instance.Events.Should().Equal(["c:True:2"], "C sits last in the DOM the host ended with");
        host.Instance.Snapshots[^1].Should().Equal(["c"]);
    }

    [Fact]
    public async Task ReadsOrderFlippingAfterMount_KeepsTheItemInstanceAndItsState()
    {
        var js = new FakeAccordionJs();
        Services.AddSingleton<IJSRuntime>(js);
        var host = Render<FlipHost>();
        var before = host.FindComponent<TmAccordionItem>().Instance;
        host.Find(".tm-accordion-item__header").Click();                    // open, uncontrolled
        host.FindAll(".tm-accordion-item__body").Should().ContainSingle();

        await host.InvokeAsync(() => host.Instance.SetReads(true));

        host.FindComponent<TmAccordionItem>().Instance.Should().BeSameAs(before, "no branch swap recreates the item");
        host.FindAll(".tm-accordion-item__body").Should().ContainSingle("the expansion state survived");
        host.Markup.Should().NotContain("blazor:elementReference",
            "an item mounted before the host started reading never captures its root (render-pass order applies)");

        host.Find(".tm-accordion-item__header").Click();                    // still toggles
        host.FindAll(".tm-accordion-item__body").Should().BeEmpty();
        js.OrderCalls.Should().Be(0, "no captured root, nothing to ask");
        host.Instance.Events.Should().Equal(["a:False:0"]);
    }

    [Fact]
    public async Task AFailedImport_IsNotRetriedOnEveryRenderAndToggle()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();
        js.FailImport = true;

        await host.InvokeAsync(() => host.Instance.Reverse());
        host.WaitForAssertion(() => js.Imports.Should().Be(1));
        await host.InvokeAsync(() => host.Instance.Reverse());
        host.FindAll(".tm-accordion-item__header")[0].Click();
        host.FindAll(".tm-accordion-item__header")[1].Click();
        await host.InvokeAsync(() => host.Instance.Rerender());

        js.Imports.Should().Be(1, "after the first failure the render-pass order is used and the browser is left alone");
        js.OrderCalls.Should().Be(0);
        host.Instance.Events.Should().HaveCount(2, "the toggles still work");
    }

    [Fact]
    public async Task DisposedWhileTheBrowserAnswersIsPending_NothingThrows_AndNothingIsReported()
    {
        var (js, host) = RenderOrderHost<HeaderOnlyHost>();
        js.HoldAnswers = true;
        await host.InvokeAsync(() => host.Instance.Reverse());
        host.FindAll(".tm-accordion-item__header")[0].Click();
        var instance = host.Instance;

        Dispose();
        var act = async () =>
        {
            js.ReleaseAll();
            await Task.Delay(50);
        };

        await act.Should().NotThrowAsync();
        instance.Events.Should().BeEmpty();
    }

    // ── accessible name and DOM validity of the header ──────────────────────

    [Fact]
    public void HeadingWithSubtitle_NamesTheButtonByTheTitle_AndDescribesItBySubtitle()
    {
        var cut = Render<TmAccordionItem>(p => p
            .Add(i => i.Title, "Shipping")
            .Add(i => i.Subtitle, "3-5 days")
            .Add(i => i.HeadingLevel, 3));

        var button = cut.Find(".tm-accordion-item__heading > button");
        var title = cut.Find(".tm-accordion-item__title");
        var subtitle = cut.Find(".tm-accordion-item__subtitle");
        button.GetAttribute("aria-labelledby").Should().Be(title.Id).And.NotBeNullOrWhiteSpace();
        button.GetAttribute("aria-describedby").Should().Be(subtitle.Id).And.NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void WithoutAHeading_TheSubtitleCarriesNoIdAndTheButtonNoNameWiring()
    {
        var cut = Render<TmAccordionItem>(p => p.Add(i => i.Title, "Shipping").Add(i => i.Subtitle, "3-5 days"));

        var button = cut.Find(".tm-accordion-item__header");
        button.HasAttribute("aria-labelledby").Should().BeFalse();
        button.HasAttribute("aria-describedby").Should().BeFalse();
        cut.Find(".tm-accordion-item__subtitle").HasAttribute("id").Should().BeFalse();
    }

    [Fact]
    public void HeadingWithoutSubtitle_NeedsNoNameWiring()
    {
        var cut = Render<TmAccordionItem>(p => p.Add(i => i.Title, "Shipping").Add(i => i.HeadingLevel, 3));

        cut.Find(".tm-accordion-item__header").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    [Fact]
    public void TheHeaderButtonHoldsPhrasingContentOnly_AndTheChevronIsHiddenFromAssistiveTechnology()
    {
        var cut = Render<TmAccordionItem>(p => p
            .Add(i => i.Title, "Shipping").Add(i => i.Subtitle, "3-5 days").Add(i => i.Icon, "settings"));

        cut.FindAll(".tm-accordion-item__header div").Should().BeEmpty("a button may only contain phrasing content");
        cut.Find(".tm-accordion-item__header-text").TagName.Should().Be("SPAN");
        var svg = cut.Find(".tm-accordion-item__chevron svg");
        svg.GetAttribute("aria-hidden").Should().Be("true");
        svg.GetAttribute("focusable").Should().Be("false");
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    /// <summary>Delivers held answers until <paramref name="done"/> holds (or the rounds ran out): an answer
    /// can trigger the next question, so one release is not enough.</summary>
    private static async Task SettleAsync(FakeAccordionJs js, Func<bool> done, int rounds = 300)
    {
        for (var i = 0; i < rounds; i++)
        {
            js.ReleaseAll();
            if (done()) return;
            await Task.Delay(10);
        }
    }

    private static string[] ExpandedTitles(IRenderedComponent<HeaderOnlyHost> host) =>
        host.FindAll(".tm-accordion-item--expanded .tm-accordion-item__title").Select(t => t.TextContent).ToArray();

    private (FakeAccordionJs Js, IRenderedComponent<THost> Host) RenderOrderHost<THost>(
        Action<ComponentParameterCollectionBuilder<THost>>? parameters = null)
        where THost : ComponentBase
    {
        var js = new FakeAccordionJs();
        Services.AddSingleton<IJSRuntime>(js);
        var host = parameters is null ? Render<THost>() : Render<THost>(parameters);
        // The element id of every item comes from the component (bUnit's markup carries it only until the
        // element is re-rendered); the DOM order comes from the markup, by the item's unique title.
        js.DomOrder = () =>
        {
            var idByTitle = host.FindComponents<TmAccordionItem>()
                .ToDictionary(c => c.Instance.Title, c => c.Instance.RootId!);
            return host.FindAll(".tm-accordion-item__title").Select(t => idByTitle[t.TextContent]).ToArray();
        };
        return (js, host);
    }

    /// <summary>
    /// A runtime that answers <c>tm-accordion.js</c> exactly like the browser would: the indexes of the
    /// asked elements sorted by their position in the rendered markup (the element ids come from the
    /// item components, the order from the rendered markup, so the markup IS the DOM order).
    /// </summary>
    public sealed class FakeAccordionJs : IJSRuntime
    {
        public Func<string[]> DomOrder { get; set; } = () => [];
        public bool FailOrder { get; set; }
        public bool FailImport { get; set; }
        /// <summary>When set, every answer waits until <see cref="ReleaseAll"/> (the order is computed when asked).</summary>
        public bool HoldAnswers { get; set; }
        public int OrderCalls { get; private set; }
        public int Imports { get; private set; }
        public int PendingCount => _pending.Count;

        private readonly List<(TaskCompletionSource<int[]> Tcs, int[] Answer)> _pending = [];

        /// <summary>Delivers every held answer (the ones asked while a release runs are held again).</summary>
        public int ReleaseAll()
        {
            var held = _pending.ToArray();
            _pending.Clear();
            foreach (var (tcs, answer) in held) tcs.SetResult(answer);
            return held.Length;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "import")
            {
                Imports++;
                if (FailImport) throw new JSException("the module could not be imported");
                return ValueTask.FromResult((TValue)(object)new Module(this));
            }
            return ValueTask.FromResult<TValue>(default!);
        }

        private sealed class Module(FakeAccordionJs owner) : IJSObjectReference
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
                => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            {
                if (identifier != "domOrder") return ValueTask.FromResult<TValue>(default!);
                owner.OrderCalls++;
                if (owner.FailOrder) throw new JSException("the browser refused");

                var asked = ((IEnumerable<ElementReference>)args![0]!).Select(r => r.Id).ToArray();
                var dom = owner.DomOrder();
                var order = Enumerable.Range(0, asked.Length)
                    .OrderBy(i => Array.IndexOf(dom, asked[i]))
                    .ToArray();
                if (owner.HoldAnswers)
                {
                    var tcs = new TaskCompletionSource<int[]>(TaskCreationOptions.RunContinuationsAsynchronously);
                    owner._pending.Add((tcs, order));
                    return new ValueTask<TValue>(Await<TValue>(tcs.Task));
                }
                return ValueTask.FromResult((TValue)(object)order);
            }

            private static async Task<TValue> Await<TValue>(Task<int[]> answer) => (TValue)(object)await answer;

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    // ── hosts ────────────────────────────────────────────────────────────────

    /// <summary>One or two header-only items; item and accordion heading levels are parameters.</summary>
    public sealed class HeadingHost : ComponentBase
    {
        [Parameter] public int? ItemLevel { get; set; }
        [Parameter] public int? GroupLevel { get; set; }
        [Parameter] public bool Second { get; set; }
        [Parameter] public int? SecondLevel { get; set; }

        public void SetGroupLevel(int? level) { GroupLevel = level; StateHasChanged(); }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.HeadingLevel), GroupLevel);
            builder.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<TmAccordionItem>(0);
                b.AddAttribute(1, nameof(TmAccordionItem.Title), "First");
                b.AddAttribute(2, nameof(TmAccordionItem.HeadingLevel), ItemLevel);
                b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(x => x.AddContent(0, "Body")));
                b.CloseComponent();
                if (Second)
                {
                    b.OpenComponent<TmAccordionItem>(4);
                    b.AddAttribute(5, nameof(TmAccordionItem.Title), "Second");
                    b.AddAttribute(6, nameof(TmAccordionItem.HeadingLevel), SecondLevel);
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>
    /// Header-only keyed items — immutable parameters, no body, no callbacks — which the render diff
    /// skips when nothing about them changed. The host reads Index and the key snapshot.
    /// </summary>
    public sealed class HeaderOnlyHost : ComponentBase
    {
        [Parameter] public IReadOnlyList<string> Keys { get; set; } = ["a", "b", "c"];
        [Parameter] public bool Multiple { get; set; } = true;
        [Parameter] public IReadOnlyCollection<string> InitialKeys { get; set; } = [];

        public List<IReadOnlyCollection<string>> Snapshots { get; } = [];
        public List<string> Events { get; } = [];
        private IReadOnlyCollection<string>? _expanded;

        public void Reverse() { Keys = [.. Keys.Reverse()]; StateHasChanged(); }
        public void SetKeys(IReadOnlyList<string> keys) { Keys = keys; StateHasChanged(); }
        public void Rerender() => StateHasChanged();

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            _expanded ??= InitialKeys;
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.Multiple), Multiple);
            builder.AddAttribute(2, nameof(TmAccordion.ExpandedKeys), _expanded);
            builder.AddAttribute(3, nameof(TmAccordion.ExpandedKeysChanged),
                EventCallback.Factory.Create<IReadOnlyCollection<string>>(this, s => { Snapshots.Add(s); _expanded = s; }));
            builder.AddAttribute(4, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                    e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
            builder.AddAttribute(5, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                foreach (var key in Keys)
                {
                    b.OpenComponent<TmAccordionItem>(0);
                    b.SetKey(key);
                    b.AddAttribute(1, nameof(TmAccordionItem.Key), key);
                    b.AddAttribute(2, nameof(TmAccordionItem.Title), key.ToUpperInvariant());
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>Keyed items with a body (always re-parameterised); uncontrolled, the host reads Index.</summary>
    public sealed class BodyItemsHost : ComponentBase
    {
        public List<string> Events { get; } = [];
        private List<string> _order = ["a", "b", "c"];

        public void Reverse() { _order = [.. _order.AsEnumerable().Reverse()]; StateHasChanged(); }
        public void Rerender() => StateHasChanged();

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            // A receiver-less callback: invoking it does not re-render this host (a host that re-renders
            // after its callbacks marks the order stale again, which the other hosts exercise).
            builder.AddAttribute(1, nameof(TmAccordion.OnItemToggled),
                new EventCallback<AccordionItemToggleEventArgs>(null, new Action<AccordionItemToggleEventArgs>(
                    e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}"))));
            builder.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                foreach (var key in _order)
                {
                    b.OpenComponent<TmAccordionItem>(0);
                    b.SetKey(key);
                    b.AddAttribute(1, nameof(TmAccordionItem.Key), key);
                    b.AddAttribute(2, nameof(TmAccordionItem.Title), key.ToUpperInvariant());
                    b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(bb => bb.AddContent(0, "Body")));
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>One item with a body; the host starts binding OnItemToggled only after the item is mounted.</summary>
    public sealed class FlipHost : ComponentBase
    {
        public List<string> Events { get; } = [];
        private bool _reads;
        public void SetReads(bool value) { _reads = value; StateHasChanged(); }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            if (_reads)
            {
                builder.AddAttribute(1, nameof(TmAccordion.OnItemToggled),
                    EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                        e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
            }
            builder.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<TmAccordionItem>(0);
                b.AddAttribute(1, nameof(TmAccordionItem.Key), "a");
                b.AddAttribute(2, nameof(TmAccordionItem.Title), "A");
                b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(bb => bb.AddContent(0, "Body")));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>A plain accordion: no OnItemToggled, no ExpandedKeys — nothing reads the order.</summary>
    public sealed class SilentHost : ComponentBase
    {
        private List<string> _order = ["a", "b", "c"];
        public void Reverse() { _order = [.. _order.AsEnumerable().Reverse()]; StateHasChanged(); }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                foreach (var key in _order)
                {
                    b.OpenComponent<TmAccordionItem>(0);
                    b.SetKey(key);
                    b.AddAttribute(1, nameof(TmAccordionItem.Key), key);
                    b.AddAttribute(2, nameof(TmAccordionItem.Title), key.ToUpperInvariant());
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }
    }
}
