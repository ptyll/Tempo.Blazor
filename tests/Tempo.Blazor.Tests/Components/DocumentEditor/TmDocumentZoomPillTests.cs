using Bunit;
using Microsoft.AspNetCore.Components.Web;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign 146c7e1b, phase 20: the zoom pill's menu shows which entry is the current zoom (every entry carries <c>aria-checked</c>).</summary>
public sealed class TmDocumentZoomPillTests : LocalizationTestBase
{
    private IRenderedComponent<TmDocumentZoomPill> Open(Action<ComponentParameterCollectionBuilder<TmDocumentZoomPill>> configure)
    {
        var cut = Render<TmDocumentZoomPill>(p =>
        {
            p.Add(c => c.ZoomText, "57 %");
            configure(p);
        });
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(3));
        return cut;
    }

    private static string Pressed(IRenderedComponent<TmDocumentZoomPill> cut, string testId)
        => cut.Find($"[data-testid='{testId}']").GetAttribute("aria-checked")!;

    [Fact]
    public void Menu_IsAnApgMenu_OfThreeMenuItemRadios_WithAnAccessibleName()
    {
        var cut = Open(_ => { });

        var menu = cut.Find(".tm-document-zoom-pill__menu");
        menu.GetAttribute("role").Should().Be("menu");
        menu.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("role")).Should().OnlyContain(role => role == "menuitemradio");
        cut.FindAll(".tm-document-zoom-pill__item[aria-pressed]").Should().BeEmpty("a menuitemradio is checked, not pressed");
    }

    [Fact]
    public void TheSelectedEntry_HasATrailingCheck_AndTheOthersNone()
    {
        var cut = Open(p => p.Add(c => c.IsFitTextColumn, true));

        cut.Find("[data-testid='document-zoom-pill-fit-text'] .tm-document-zoom-pill__check").Should().NotBeNull();
        cut.FindAll(".tm-document-zoom-pill__check").Should().HaveCount(1, "only the current zoom is marked by more than a colour");
    }

    [Fact]
    public void TheEntries_AndTheMenuTitle_WearDistinctGlyphs()
    {
        var cut = Open(_ => { });

        var glyphs = cut.FindAll(".tm-document-zoom-pill__item svg").Select(svg => svg.InnerHtml).ToList();
        glyphs.Should().HaveCount(3).And.OnlyHaveUniqueItems("Fit page and 100 % used to be two near-identical scan glyphs");
        var title = cut.Find(".tm-document-inspector-header__icon svg");
        title.InnerHtml.Should().Contain("<circle", "the title icon is the magnifier (zoom-in), not the generic search glyph");
        title.InnerHtml.Should().Contain("<line x1=\"11\" y1=\"8\" x2=\"11\" y2=\"14\"", "the plus inside the lens is what makes it a ZOOM glyph");
    }

    [Fact]
    public void FitPage_IsTheCheckedEntry_WhileTheAutomaticFitIsOn()
    {
        var cut = Open(p => p.Add(c => c.IsFitPage, true));

        Pressed(cut, "document-zoom-pill-fit-page").Should().Be("true");
        Pressed(cut, "document-zoom-pill-fit-text").Should().Be("false");
        Pressed(cut, "document-zoom-pill-100").Should().Be("false");
    }

    [Fact]
    public void FitTextColumn_IsTheCheckedEntry_WhenTheReaderChoseIt()
    {
        var cut = Open(p => p.Add(c => c.IsFitTextColumn, true));

        Pressed(cut, "document-zoom-pill-fit-text").Should().Be("true");
        Pressed(cut, "document-zoom-pill-fit-page").Should().Be("false");
        Pressed(cut, "document-zoom-pill-100").Should().Be("false");
    }

    [Fact]
    public void Zoom100_IsTheCheckedEntry_AtExactlyOneHundredPercent()
    {
        var cut = Open(p => p.Add(c => c.IsZoom100, true));

        Pressed(cut, "document-zoom-pill-100").Should().Be("true");
        Pressed(cut, "document-zoom-pill-fit-page").Should().Be("false");
        Pressed(cut, "document-zoom-pill-fit-text").Should().Be("false");
    }

    [Fact]
    public void NoEntryIsChecked_AfterAPinchToAnArbitraryScale()
    {
        var cut = Open(_ => { });

        cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("aria-checked")).Should().OnlyContain(value => value == "false");
    }

    // Redesign 146c7e1b, phase 25 (DE-ZOOM-PILL-RADIOGROUP-APG, an APG menu of menuitemradio after the review): the menu - ONE tab stop (the checked radio, the first enabled one when none is
    // checked), the arrows move the tab stop and the focus, wrapping and skipping a disabled radio, Home / End jump to the ends.
    private static string TabIndex(IRenderedComponent<TmDocumentZoomPill> cut, string testId)
        => cut.Find($"[data-testid='{testId}']").GetAttribute("tabindex")!;

    private static IReadOnlyList<string> TabStops(IRenderedComponent<TmDocumentZoomPill> cut)
        => cut.FindAll(".tm-document-zoom-pill__item").Where(item => item.GetAttribute("tabindex") == "0").Select(item => item.GetAttribute("data-testid")!).ToList();

    [Fact]
    public void TheCheckedRadio_IsTheOnlyTabStop()
    {
        var cut = Open(p => p.Add(c => c.IsFitTextColumn, true));

        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");
        TabIndex(cut, "document-zoom-pill-fit-page").Should().Be("-1");
        TabIndex(cut, "document-zoom-pill-100").Should().Be("-1");
    }

    [Fact]
    public void WithNoCheckedRadio_TheFirstEnabledOne_IsTheTabStop()
    {
        var cut = Open(_ => { });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-page");

        var withoutFit = Open(p => p.Add(c => c.CanFitPage, false));
        TabStops(withoutFit).Should().Equal(new[] { "document-zoom-pill-fit-text" }, "a disabled radio is never the tab stop");
    }

    [Fact]
    public void ArrowDown_AndArrowRight_MoveTheTabStopToTheNextRadio_AndWrapAtTheEnd()
    {
        var cut = Open(_ => { });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-page");

        cut.Find("[data-testid='document-zoom-pill-fit-page']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");
        cut.Find("[data-testid='document-zoom-pill-fit-text']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal(new[] { "document-zoom-pill-fit-page" }, "the arrows cycle");
        JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().BeGreaterThanOrEqualTo(3, "every arrow moves the focus with the tab stop");
    }

    [Fact]
    public void ArrowUp_AndArrowLeft_MoveBackwards_AndWrapAtTheStart()
    {
        var cut = Open(_ => { });

        cut.Find("[data-testid='document-zoom-pill-fit-page']").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");
    }

    [Fact]
    public void TheArrows_SkipADisabledRadio()
    {
        var cut = Open(p => p.Add(c => c.CanFitPage, false));
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");

        cut.Find("[data-testid='document-zoom-pill-fit-text']").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        TabStops(cut).Should().Equal(new[] { "document-zoom-pill-100" }, "Fit page is disabled, so the cycle goes from Fit text column back to 100 %");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");
    }

    [Fact]
    public void HomeAndEnd_JumpToTheFirstAndTheLastEnabledRadio()
    {
        var cut = Open(p => p.Add(c => c.IsFitTextColumn, true));

        cut.Find("[data-testid='document-zoom-pill-fit-text']").KeyDown(new KeyboardEventArgs { Key = "End" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "Home" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-page");
    }

    [Fact]
    public void AKeyThatIsNoNavigation_LeavesTheTabStopAlone()
    {
        var cut = Open(p => p.Add(c => c.IsZoom100, true));

        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "a" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
    }

    [Fact]
    public void TheRovingTabStop_StartsAgainFromTheCheckedRadio_WhenTheMenuReopens()
    {
        var cut = Open(p => p.Add(c => c.IsFitPage, true));
        cut.Find("[data-testid='document-zoom-pill-fit-page']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");

        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().BeEmpty());
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => TabStops(cut).Should().Equal("document-zoom-pill-fit-page"));
    }

    [Fact]
    public void OnOpen_TheFocusGoesToTheCheckedEntry()
    {
        var cut = Open(p => p.Add(c => c.IsFitTextColumn, true));

        // FocusOnOpen is off on the panel (it would focus the frame); the component focuses its tab stop when the panel reports it is open.
        cut.WaitForAssertion(() => JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().BeGreaterThanOrEqualTo(1));
        TabStops(cut).Should().Equal("document-zoom-pill-fit-text");
    }

    [Fact]
    public void WhenTheFocusedEntryBecomesDisabled_TheTabStopAndTheFocusMoveOn()
    {
        var cut = Open(_ => { });
        // the arrows walked to Fit page and back: the focus is on it (the tab stop is the radio the arrows moved to)
        cut.Find("[data-testid='document-zoom-pill-fit-page']").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-page");
        var before = JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

        cut.Render(p => p.Add(c => c.ZoomText, "57 %").Add(c => c.CanFitPage, false));

        cut.WaitForAssertion(() => TabStops(cut).Should().Equal("document-zoom-pill-fit-text"));
        JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().BeGreaterThan(before, "the focus follows the tab stop");
    }

    [Fact]
    public void TheMenuKeysModule_IsAttachedWhileOpen_AndDetachedOnClose()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/menu-keys.mjs");
        module.SetupVoid("attachMenuKeys", _ => true).SetVoidResult();
        module.SetupVoid("detachMenuKeys", _ => true).SetVoidResult();
        var cut = Open(_ => { });

        cut.WaitForAssertion(() => module.Invocations["attachMenuKeys"].Should().ContainSingle());
        cut.Find("[data-testid='document-zoom-pill-button']").Click();

        cut.WaitForAssertion(() => module.Invocations["detachMenuKeys"].Should().ContainSingle());
    }

    [Fact]
    public void TheMenu_KeepsItsAriaContract()
    {
        // The structural half of the axe rules that apply to a menu of radio items: a named menu, every item has a role, an accessible name and a checked state,
        // exactly one is in the tab order and a disabled one is announced as such.
        var cut = Open(p => p.Add(c => c.CanFitPage, false));

        var group = cut.Find("[role='menu']");
        group.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        var radios = cut.FindAll("[role='menuitemradio']");
        radios.Should().HaveCount(3);
        radios.Should().OnlyContain(r => !string.IsNullOrWhiteSpace(r.TextContent) && (r.GetAttribute("aria-checked") == "true" || r.GetAttribute("aria-checked") == "false"));
        TabStops(cut).Should().HaveCount(1);
        cut.Find("[data-testid='document-zoom-pill-fit-page']").HasAttribute("disabled").Should().BeTrue();
    }

    // Redesign 146c7e1b, phase 31 (DE-PHONE-READING-REFLOW): the menu has a FOURTH entry - Reflow, the first one - while the host offers it. The roving model counts four.
    private IRenderedComponent<TmDocumentZoomPill> OpenWithReflow(Action<ComponentParameterCollectionBuilder<TmDocumentZoomPill>> configure)
    {
        var cut = Render<TmDocumentZoomPill>(p =>
        {
            p.Add(c => c.ZoomText, "100 %");
            p.Add(c => c.ShowReflow, true);
            configure(p);
        });
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));
        return cut;
    }

    [Fact]
    public void Reflow_IsTheFirstOfFourEntries_AndAStandalonePillKeepsItsThree()
    {
        var cut = OpenWithReflow(_ => { });

        cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("data-testid"))
            .Should().Equal("document-zoom-pill-reflow", "document-zoom-pill-fit-page", "document-zoom-pill-fit-text", "document-zoom-pill-100");
        cut.FindAll("[role='menuitemradio']").Should().HaveCount(4);
        cut.FindAll(".tm-document-zoom-pill__item svg").Select(svg => svg.InnerHtml).Should().OnlyHaveUniqueItems("every entry wears its own glyph");

        var standalone = Open(_ => { });
        standalone.FindAll("[data-testid='document-zoom-pill-reflow']").Should().BeEmpty("ShowReflow is off by default");
    }

    [Fact]
    public void Reflow_IsTheCheckedEntry_WhileTheReadingReflowIsOn_AndTheOthersAreNot()
    {
        var cut = OpenWithReflow(p => p.Add(c => c.IsReflow, true));

        Pressed(cut, "document-zoom-pill-reflow").Should().Be("true");
        Pressed(cut, "document-zoom-pill-fit-page").Should().Be("false");
        Pressed(cut, "document-zoom-pill-fit-text").Should().Be("false");
        Pressed(cut, "document-zoom-pill-100").Should().Be("false");
        cut.Find("[data-testid='document-zoom-pill-reflow'] .tm-document-zoom-pill__check").Should().NotBeNull();
        cut.FindAll(".tm-document-zoom-pill__check").Should().HaveCount(1);
        TabStops(cut).Should().Equal("document-zoom-pill-reflow");
    }

    [Fact]
    public void ChoosingReflow_RaisesOnReflow_AndClosesTheMenu()
    {
        var raised = 0;
        var cut = OpenWithReflow(p => p.Add(c => c.OnReflow, Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => raised++)));

        cut.Find("[data-testid='document-zoom-pill-reflow']").Click();

        raised.Should().Be(1);
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().BeEmpty());
    }

    [Fact]
    public void TheArrows_CycleOverAllFourEntries_AndWrapFromTheLastToReflow()
    {
        var cut = OpenWithReflow(p => p.Add(c => c.IsReflow, true));

        cut.Find("[data-testid='document-zoom-pill-reflow']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-fit-page");
        cut.Find("[data-testid='document-zoom-pill-fit-page']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.Find("[data-testid='document-zoom-pill-fit-text']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal(new[] { "document-zoom-pill-reflow" }, "the cycle wraps to the first entry");
        cut.Find("[data-testid='document-zoom-pill-reflow']").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        TabStops(cut).Should().Equal("document-zoom-pill-100");
        cut.Find("[data-testid='document-zoom-pill-100']").KeyDown(new KeyboardEventArgs { Key = "Home" });
        TabStops(cut).Should().Equal("document-zoom-pill-reflow");
    }

    [Fact]
    public void WithoutAnyCheckedEntry_ReflowIsTheTabStop_AndADisabledFitPageIsSkipped()
    {
        var cut = OpenWithReflow(p => p.Add(c => c.CanFitPage, false));
        TabStops(cut).Should().Equal("document-zoom-pill-reflow");

        cut.Find("[data-testid='document-zoom-pill-reflow']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        TabStops(cut).Should().Equal(new[] { "document-zoom-pill-fit-text" }, "Fit page is disabled");
    }
}
