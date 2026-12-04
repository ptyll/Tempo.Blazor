using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Tempo.Blazor.Components.DataDisplay;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataDisplay;

/// <summary>
/// Plan b75365fb remaining tasks (plan 146c7e1b, phase 38): the opt-in APG wiring
/// (<c>AssociateIds</c>), the DOM order of the items (an item inserted conditionally after the
/// first render takes its real position in <c>Index</c> and in the key snapshot) and the
/// <c>Index</c> snapshot taken BEFORE the host callback (an item removed in the callback never
/// reports <c>-1</c>).
/// </summary>
public class TmAccordionAssociationAndOrderTests : LocalizationTestBase
{
    // ── AssociateIds ─────────────────────────────────────────────────────────

    [Fact]
    public void AssociateIds_Default_EmitsNoIdAndNoAriaRelations()
    {
        var host = Render<AssociateHost>(p => p.Add(h => h.Associate, false).Add(h => h.OpenFirst, true));

        foreach (var header in host.FindAll(".tm-accordion-item__header"))
        {
            header.HasAttribute("id").Should().BeFalse();
            header.HasAttribute("aria-controls").Should().BeFalse();
        }
        var body = host.Find(".tm-accordion-item__body");
        body.HasAttribute("id").Should().BeFalse();
        body.HasAttribute("aria-labelledby").Should().BeFalse();
    }

    [Fact]
    public void AssociateIds_On_BindsHeaderAndBody()
    {
        var host = Render<AssociateHost>(p => p.Add(h => h.Associate, true).Add(h => h.OpenFirst, true));

        var header = host.FindAll(".tm-accordion-item__header")[0];
        var body = host.Find(".tm-accordion-item__body");

        header.GetAttribute("id").Should().NotBeNullOrWhiteSpace();
        body.GetAttribute("id").Should().NotBeNullOrWhiteSpace();
        header.GetAttribute("aria-controls").Should().Be(body.GetAttribute("id"));
        body.GetAttribute("aria-labelledby").Should().Be(header.GetAttribute("id"));
        body.GetAttribute("role").Should().Be("region");
    }

    [Fact]
    public void AssociateIds_On_CollapsedItem_HasIdButNoDanglingAriaControls()
    {
        var host = Render<AssociateHost>(p => p.Add(h => h.Associate, true).Add(h => h.OpenFirst, false));

        var headers = host.FindAll(".tm-accordion-item__header");
        headers.Should().OnlyContain(h => h.HasAttribute("id"));
        headers.Should().OnlyContain(h => !h.HasAttribute("aria-controls"),
            "a collapsed item has no body in the DOM, so the reference would dangle");
        host.FindAll(".tm-accordion-item__body").Should().BeEmpty();
    }

    [Fact]
    public void AssociateIds_On_IdsAreUniqueAndStableAcrossRerenders()
    {
        var host = Render<AssociateHost>(p => p.Add(h => h.Associate, true).Add(h => h.OpenFirst, false));

        var before = host.FindAll(".tm-accordion-item__header").Select(h => h.GetAttribute("id")).ToList();
        before.Distinct().Should().HaveCount(before.Count, "every item gets its own id");

        host.FindAll(".tm-accordion-item__header")[0].Click(); // open: re-render
        var after = host.FindAll(".tm-accordion-item__header").Select(h => h.GetAttribute("id")).ToList();
        after.Should().Equal(before, "the ids are stable across re-renders");

        var body = host.Find(".tm-accordion-item__body");
        before.Should().NotContain(body.GetAttribute("id"));
        host.FindAll(".tm-accordion-item__header")[0].GetAttribute("aria-controls").Should().Be(body.GetAttribute("id"));
    }

    // ── DOM order ────────────────────────────────────────────────────────────

    [Fact]
    public async Task ConditionallyInsertedMiddleItem_SnapshotAndIndexFollowTheDom()
    {
        var host = Render<OrderHost>(p => p.Add(h => h.Keys, new List<string> { "c" }));

        await host.InvokeAsync(() => host.Instance.SetShowMiddle(true));
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("A", "X", "C");

        host.FindAll(".tm-accordion-item__header")[1].Click(); // open X (middle)

        host.Instance.Snapshots.Should().HaveCount(1);
        host.Instance.Snapshots[0].Should().Equal(["x", "c"],
            "the snapshot follows the DOM order, not the registration order (c, x)");
        host.Instance.Events.Should().Equal(["x:True:1"], "Index is the DOM index of the rendered item");
    }

    [Fact]
    public async Task ConditionallyInsertedFirstItem_TakesIndexZero()
    {
        var host = Render<OrderHost>(p => p
            .Add(h => h.Keys, new List<string>())
            .Add(h => h.InsertAtStart, true));

        await host.InvokeAsync(() => host.Instance.SetShowMiddle(true));
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("X", "A", "C");

        host.FindAll(".tm-accordion-item__header")[2].Click(); // C
        host.Instance.Events.Should().Equal(["c:True:2"]);
        host.Instance.Snapshots[0].Should().Equal(["c"]);
    }

    [Fact]
    public async Task ConditionallyRemovedAndReinsertedItem_KeepsDomOrder()
    {
        var host = Render<OrderHost>(p => p
            .Add(h => h.Keys, new List<string> { "a", "c" })
            .Add(h => h.ShowMiddleInitially, true));

        await host.InvokeAsync(() => host.Instance.SetShowMiddle(false));
        await host.InvokeAsync(() => host.Instance.SetShowMiddle(true));

        host.FindAll(".tm-accordion-item__header")[1].Click();
        host.Instance.Snapshots[0].Should().Equal(["a", "x", "c"]);
        host.Instance.Events.Should().Equal(["x:True:1"]);
    }

    [Fact]
    public async Task ReorderedKeyedItems_FollowTheNewDomOrder()
    {
        var host = Render<ReorderHost>();

        await host.InvokeAsync(() => host.Instance.Reverse());
        // Blazor parameterises retained KEYED children in their previous order during the pass that
        // moves them, so a pure re-order (no insert / remove) is learned on the next render of the
        // accordion — any later host render, here one more.
        await host.InvokeAsync(() => host.Instance.Rerender());
        host.FindAll(".tm-accordion-item__title").Select(t => t.TextContent).Should().Equal("C", "B", "A");

        host.FindAll(".tm-accordion-item__header")[0].Click(); // C, now first
        host.Instance.Events.Should().Equal(["c:True:0"]);
    }

    // ── Index snapshot before the callback ───────────────────────────────────

    [Fact]
    public async Task ItemRemovedInTheCallback_ReportsItsIndexNotMinusOne()
    {
        var host = Render<RemovingHost>();

        host.FindAll(".tm-accordion-item__header")[1].Click(); // B; the callback removes B

        await EventuallyAsync(() => host.Instance.Events.Should().Equal(["b:True:1"],
            "the index is taken before the host callback runs, so removing the toggled item in it never yields -1"));
    }

    [Fact]
    public async Task SiblingRemovedInTheCallbackOfAnImplicitClose_StillReportsEveryIndex()
    {
        var host = Render<RemovingHost>(p => p.Add(h => h.RemoveOnClose, true));

        host.FindAll(".tm-accordion-item__header")[0].Click(); // open A
        host.Instance.Events.Clear();
        host.FindAll(".tm-accordion-item__header")[1].Click(); // open B: A closes implicitly, callback removes A

        await EventuallyAsync(() => host.Instance.Events.Should().Equal(["a:False:0", "b:True:1"],
            "no -1 even though the first callback removed an item that is still to be reported"));
        host.Instance.Events.Should().NotContain(e => e.EndsWith(":-1"));
    }


    // ── review fixes ─────────────────────────────────────────────────────────

    [Fact]
    public async Task IndependentWrapperRerenders_OutsideAPass_DoNotReorderTheItems()
    {
        var host = Render<WrapperHost>();

        // Each wrapper re-renders on its own, B first, then A: the items are re-parameterised
        // outside any render of the accordion, which says nothing about the DOM order.
        await host.InvokeAsync(() => host.Instance.B!.Rerender());
        await host.InvokeAsync(() => host.Instance.A!.Rerender());

        host.FindAll(".tm-accordion-item__header")[0].Click(); // A
        host.FindAll(".tm-accordion-item__header")[1].Click(); // B

        host.Instance.Events.Should().Equal(["a:True:0", "b:True:1"]);
        host.Instance.Snapshots.Last().Should().Equal(["a", "b"], "the snapshot still follows the DOM");
    }

    [Fact]
    public async Task SingleMode_InsertedItemThatOwnsTheFirstKey_IsNeverRenderedInAWrongFrame()
    {
        var host = Render<OrderHost>(p => p
            .Add(h => h.Multiple, false)
            .Add(h => h.Keys, new List<string> { "c" }));
        var frames = new List<string>();
        host.OnMarkupUpdated += (_, __) =>
        {
            var headers = host.FindAll(".tm-accordion-item__header");
            if (headers.Count == 3)
            {
                frames.Add(string.Join(",", headers.Select(h => h.GetAttribute("aria-expanded"))));
            }
        };

        await host.InvokeAsync(() => host.Instance.ShowMiddleWithKeys(["x", "c"]));

        frames.Should().NotBeEmpty();
        frames.Should().OnlyContain(f => f == "false,true,false",
            "x is first in DOM order, so single mode opens x and closes c in the very frame x appears");
    }

    [Fact]
    public async Task NestedAccordion_InnerToggles_LeaveTheOuterIndexAndSnapshotAlone()
    {
        var host = Render<NestedHost>();

        host.FindAll(".tm-accordion-item__header")[0].Click(); // outer o1 opens, mounting the inner accordion
        host.Instance.OuterEvents.Should().Equal(["o1:True:0"]);

        var inner = host.FindAll(".tm-accordion .tm-accordion .tm-accordion-item__header");
        inner.Should().HaveCount(2);
        inner[1].Click(); // inner i2

        host.Instance.InnerEvents.Should().Equal(["i2:True:1"]);
        host.Instance.OuterEvents.Should().Equal(["o1:True:0"], "an inner toggle never reaches the outer accordion");
        host.Instance.OuterSnapshots.Should().HaveCount(1);

        host.FindAll(".tm-accordion-item__header").Last().Click(); // outer o2
        host.Instance.OuterEvents.Should().Equal(["o1:True:0", "o2:True:1"]);
        host.Instance.OuterSnapshots.Last().Should().Equal(["o1", "o2"]);
    }

    [Fact]
    public void StandaloneItem_WithAssociateIds_BindsHeaderAndBody()
    {
        var cut = Render<TmAccordionItem>(p => p
            .Add(c => c.Title, "Alone")
            .Add(c => c.AssociateIds, true)
            .Add(c => c.ChildContent, (RenderFragment)(b => b.AddContent(0, "Body"))));

        var header = cut.Find(".tm-accordion-item__header");
        header.GetAttribute("id").Should().NotBeNullOrWhiteSpace();
        header.HasAttribute("aria-controls").Should().BeFalse();

        header.Click();

        var body = cut.Find(".tm-accordion-item__body");
        header.GetAttribute("aria-controls").Should().Be(body.GetAttribute("id"));
        body.GetAttribute("aria-labelledby").Should().Be(header.GetAttribute("id"));
    }

    [Fact]
    public void Accordion_DefaultMarkup_MatchesThePinnedHtml_ForAnExpandedAndACollapsedItem()
    {
        // Hand-derived from the pre-AssociateIds template: no id / aria-controls / aria-labelledby
        // anywhere when AssociateIds is left at its default.
        var cut = Render<DefaultMarkupHost>();

        cut.MarkupMatches("""
            <div class="tm-accordion ">
              <div class="tm-accordion-item tm-accordion-item--expanded  ">
                <button type="button" class="tm-accordion-item__header" aria-expanded="true" blazor:onclick="1">
                  <span class="tm-accordion-item__header-text"><span><span class="tm-accordion-item__title">Open</span></span></span>
                  <span class="tm-accordion-item__chevron"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><polyline points="6 9 12 15 18 9"></polyline></svg></span>
                </button>
                <div class="tm-accordion-item__body" role="region">Open body</div>
              </div>
              <div class="tm-accordion-item   ">
                <button type="button" class="tm-accordion-item__header" aria-expanded="false" blazor:onclick="2">
                  <span class="tm-accordion-item__header-text"><span><span class="tm-accordion-item__title">Closed</span></span></span>
                  <span class="tm-accordion-item__chevron"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><polyline points="6 9 12 15 18 9"></polyline></svg></span>
                </button>
              </div>
            </div>
            """);
    }

    // ── review hosts ─────────────────────────────────────────────────────────

    /// <summary>A wrapper that owns one item and can re-render on its own.</summary>
    public sealed class ItemWrapper : ComponentBase
    {
        [Parameter] public string Key { get; set; } = "";
        public void Rerender() => StateHasChanged();

        protected override void BuildRenderTree(RenderTreeBuilder b)
        {
            b.OpenComponent<TmAccordionItem>(0);
            b.AddAttribute(1, nameof(TmAccordionItem.Key), Key);
            b.AddAttribute(2, nameof(TmAccordionItem.Title), Key.ToUpperInvariant());
            b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(bb => bb.AddContent(0, "Body")));
            b.CloseComponent();
        }
    }

    public sealed class WrapperHost : ComponentBase
    {
        public ItemWrapper? A { get; private set; }
        public ItemWrapper? B { get; private set; }
        public List<string> Events { get; } = [];
        public List<IReadOnlyCollection<string>> Snapshots { get; } = [];
        private IReadOnlyCollection<string> _keys = [];

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.Multiple), true);
            builder.AddAttribute(2, nameof(TmAccordion.ExpandedKeys), _keys);
            builder.AddAttribute(3, nameof(TmAccordion.ExpandedKeysChanged),
                EventCallback.Factory.Create<IReadOnlyCollection<string>>(this, s => { Snapshots.Add(s); _keys = s; }));
            builder.AddAttribute(4, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                    e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
            builder.AddAttribute(5, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<ItemWrapper>(0);
                b.AddAttribute(1, nameof(ItemWrapper.Key), "a");
                b.AddComponentReferenceCapture(2, o => A = (ItemWrapper)o);
                b.CloseComponent();
                b.OpenComponent<ItemWrapper>(3);
                b.AddAttribute(4, nameof(ItemWrapper.Key), "b");
                b.AddComponentReferenceCapture(5, o => B = (ItemWrapper)o);
                b.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>An outer accordion whose first item holds an inner accordion.</summary>
    public sealed class NestedHost : ComponentBase
    {
        public List<string> OuterEvents { get; } = [];
        public List<string> InnerEvents { get; } = [];
        public List<IReadOnlyCollection<string>> OuterSnapshots { get; } = [];
        private IReadOnlyCollection<string> _outerKeys = [];

        private static void Item(RenderTreeBuilder b, string key, RenderFragment body)
        {
            b.OpenComponent<TmAccordionItem>(0);
            b.AddAttribute(1, nameof(TmAccordionItem.Key), key);
            b.AddAttribute(2, nameof(TmAccordionItem.Title), key.ToUpperInvariant());
            b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), body);
            b.CloseComponent();
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.Multiple), true);
            builder.AddAttribute(2, nameof(TmAccordion.ExpandedKeys), _outerKeys);
            builder.AddAttribute(3, nameof(TmAccordion.ExpandedKeysChanged),
                EventCallback.Factory.Create<IReadOnlyCollection<string>>(this, s => { OuterSnapshots.Add(s); _outerKeys = s; }));
            builder.AddAttribute(4, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                    e => OuterEvents.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
            builder.AddAttribute(5, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                Item(b, "o1", inner =>
                {
                    inner.OpenComponent<TmAccordion>(0);
                    inner.AddAttribute(1, nameof(TmAccordion.OnItemToggled),
                        EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                            e => InnerEvents.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
                    inner.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(ib =>
                    {
                        Item(ib, "i1", x => x.AddContent(0, "I1"));
                        Item(ib, "i2", x => x.AddContent(0, "I2"));
                    }));
                    inner.CloseComponent();
                });
                Item(b, "o2", x => x.AddContent(0, "O2"));
            }));
            builder.CloseComponent();
        }
    }

    public sealed class DefaultMarkupHost : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<TmAccordionItem>(0);
                b.AddAttribute(1, nameof(TmAccordionItem.Title), "Open");
                b.AddAttribute(2, nameof(TmAccordionItem.IsExpanded), true);
                b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(x => x.AddContent(0, "Open body")));
                b.CloseComponent();
                b.OpenComponent<TmAccordionItem>(4);
                b.AddAttribute(5, nameof(TmAccordionItem.Title), "Closed");
                b.AddAttribute(6, nameof(TmAccordionItem.ChildContent), (RenderFragment)(x => x.AddContent(0, "Closed body")));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    // ── hosts ────────────────────────────────────────────────────────────────

    public sealed class AssociateHost : ComponentBase
    {
        [Parameter] public bool Associate { get; set; }
        [Parameter] public bool OpenFirst { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.Multiple), true);
            builder.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                for (var i = 0; i < 2; i++)
                {
                    b.OpenComponent<TmAccordionItem>(0);
                    b.SetKey(i);
                    b.AddAttribute(1, nameof(TmAccordionItem.Title), "Item " + i);
                    b.AddAttribute(2, nameof(TmAccordionItem.AssociateIds), Associate);
                    b.AddAttribute(3, nameof(TmAccordionItem.IsExpanded), OpenFirst && i == 0);
                    b.AddAttribute(4, nameof(TmAccordionItem.ChildContent), (RenderFragment)(bb => bb.AddContent(0, "Body " + i)));
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>a, [x], c — controlled keys, multiple mode; x is shown after the first render.</summary>
    public sealed class OrderHost : ComponentBase
    {
        [Parameter] public IReadOnlyCollection<string> Keys { get; set; } = [];
        [Parameter] public bool InsertAtStart { get; set; }
        [Parameter] public bool ShowMiddleInitially { get; set; }
        [Parameter] public bool Multiple { get; set; } = true;

        public List<IReadOnlyCollection<string>> Snapshots { get; } = [];
        public List<string> Events { get; } = [];
        private bool _showMiddle;
        private bool _init;

        protected override void OnParametersSet()
        {
            if (!_init) { _init = true; _showMiddle = ShowMiddleInitially; }
        }

        public void SetShowMiddle(bool value) { _showMiddle = value; StateHasChanged(); }
        public void ShowMiddleWithKeys(IReadOnlyCollection<string> keys) { Keys = keys; _showMiddle = true; StateHasChanged(); }

        private static RenderFragment Item(string key, string title) => b =>
        {
            b.OpenComponent<TmAccordionItem>(0);
            b.AddAttribute(1, nameof(TmAccordionItem.Key), key);
            b.AddAttribute(2, nameof(TmAccordionItem.Title), title);
            b.AddAttribute(3, nameof(TmAccordionItem.ChildContent), (RenderFragment)(bb => bb.AddContent(0, "Body " + title)));
            b.CloseComponent();
        };

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.Multiple), Multiple);
            builder.AddAttribute(2, nameof(TmAccordion.ExpandedKeys), Keys);
            builder.AddAttribute(3, nameof(TmAccordion.ExpandedKeysChanged),
                EventCallback.Factory.Create<IReadOnlyCollection<string>>(this, s => { Snapshots.Add(s); Keys = s; }));
            builder.AddAttribute(4, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                    e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
            builder.AddAttribute(5, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                if (_showMiddle && InsertAtStart) { b.AddContent(0, Item("x", "X")); } else { b.AddContent(0, (RenderFragment?)null); }
                b.AddContent(1, Item("a", "A"));
                if (_showMiddle && !InsertAtStart) { b.AddContent(2, Item("x", "X")); } else { b.AddContent(2, (RenderFragment?)null); }
                b.AddContent(3, Item("c", "C"));
            }));
            builder.CloseComponent();
        }
    }

    public sealed class ReorderHost : ComponentBase
    {
        public List<string> Events { get; } = [];
        private List<string> _order = ["a", "b", "c"];

        public void Rerender() => StateHasChanged();
        public void Reverse() { _order = [.. _order.AsEnumerable().Reverse()]; StateHasChanged(); }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this,
                    e => Events.Add($"{e.Key}:{e.Expanded}:{e.Index}")));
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

    /// <summary>The host removes the toggled item (or the implicitly closed sibling) inside the callback.</summary>
    public sealed class RemovingHost : ComponentBase
    {
        [Parameter] public bool RemoveOnClose { get; set; }
        public List<string> Events { get; } = [];
        private readonly HashSet<string> _removed = [];
        
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmAccordion>(0);
            builder.AddAttribute(1, nameof(TmAccordion.OnItemToggled),
                EventCallback.Factory.Create<AccordionItemToggleEventArgs>(this, async e =>
                {
                    Events.Add($"{e.Key}:{e.Expanded}:{e.Index}");
                    if (RemoveOnClose ? (e.Key == "a" && !e.Expanded) : (e.Key == "b"))
                    {
                        _removed.Add(e.Key!);
                        StateHasChanged();
                        // Yield so the queued render (which disposes the removed item) runs BEFORE
                        // the accordion continues — the re-entrancy the index snapshot guards.
                        await Task.Yield();
                    }
                }));
            builder.AddAttribute(2, nameof(TmAccordion.ChildContent), (RenderFragment)(b =>
            {
                foreach (var key in new[] { "a", "b", "c" })
                {
                    if (_removed.Contains(key)) continue;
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
}
