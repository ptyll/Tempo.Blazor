using Bunit;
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
    public void Menu_IsARadioGroup_OfThreeRadios_WithAnAccessibleName()
    {
        var cut = Open(_ => { });

        var group = cut.Find(".tm-document-zoom-pill__menu");
        group.GetAttribute("role").Should().Be("radiogroup");
        group.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("role")).Should().OnlyContain(role => role == "radio");
        cut.FindAll(".tm-document-zoom-pill__item[aria-pressed]").Should().BeEmpty("a radio is checked, not pressed");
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
}
