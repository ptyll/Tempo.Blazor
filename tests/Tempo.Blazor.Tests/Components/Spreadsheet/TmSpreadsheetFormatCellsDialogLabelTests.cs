using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Spreadsheet;
using Tempo.Blazor.Components.Spreadsheet.Models;
using Tempo.Blazor.Tests.Localization;
using Xunit;

namespace Tempo.Blazor.Tests.Components.Spreadsheet;

/// <summary>
/// Plan 146c7e1b phase 36: every form control of the Format Cells dialog has an accessible name (the axe
/// <c>label</c> rule). The visible field labels used to be bare <c>&lt;label&gt;</c> elements without
/// <c>for</c>, so the font input, the size / indent / rotation numbers and the colour pickers were
/// unnamed. A control now carries its name through a <c>label[for]</c> pointing at its id, an
/// <c>aria-label</c>, or a wrapping label; the same text is localized in every language.
/// </summary>
public class TmSpreadsheetFormatCellsDialogLabelTests : LocalizationTestBase
{
    private IRenderedComponent<TmSpreadsheetFormatCellsDialog> RenderDialog(TmLayoutMode mode = TmLayoutMode.Desktop)
        => Render<TmSpreadsheetFormatCellsDialog>(p => p
            .Add(c => c.LayoutMode, mode)
            .Add(c => c.Style, new SpreadsheetCellStyle())
            .Add(c => c.OnApply, EventCallback.Factory.Create<SpreadsheetCellStyle>(this, _ => { }))
            .Add(c => c.OnClose, EventCallback.Factory.Create(this, () => { })));

    private static string? AccessibleName(IRenderedComponent<TmSpreadsheetFormatCellsDialog> cut, IElement control)
    {
        var aria = control.GetAttribute("aria-label");
        if (!string.IsNullOrWhiteSpace(aria)) return aria.Trim();

        var id = control.GetAttribute("id");
        if (!string.IsNullOrEmpty(id))
        {
            var label = cut.FindAll("label").FirstOrDefault(l => l.GetAttribute("for") == id);
            if (label is not null && !string.IsNullOrWhiteSpace(label.TextContent)) return label.TextContent.Trim();
        }

        var wrapping = control.Closest("label");
        return wrapping is not null && !string.IsNullOrWhiteSpace(wrapping.TextContent) ? wrapping.TextContent.Trim() : null;
    }

    private static IEnumerable<IElement> Controls(IRenderedComponent<TmSpreadsheetFormatCellsDialog> cut)
        => cut.FindAll(".tm-fcd__body input:not([type='hidden']), .tm-fcd__body select, .tm-fcd__body textarea");

    private static void AssertEveryControlNamed(IRenderedComponent<TmSpreadsheetFormatCellsDialog> cut, string where)
    {
        var controls = Controls(cut).ToList();
        controls.Should().NotBeEmpty($"the {where} renders form controls");
        foreach (var control in controls)
        {
            AccessibleName(cut, control).Should().NotBeNullOrWhiteSpace(
                $"{control.TagName.ToLowerInvariant()}[type={control.GetAttribute("type")}].{control.ClassName} on the {where} needs an accessible name");
        }
    }

    private static void OpenTab(IRenderedComponent<TmSpreadsheetFormatCellsDialog> cut, string text)
        => cut.FindAll(".tm-fcd__tab").First(t => t.TextContent.Contains(text)).Click();

    [Theory]
    [InlineData("Font")]
    [InlineData("Alignment")]
    [InlineData("Borders")]
    [InlineData("Fill")]
    public void Tab_EveryFormControlHasAnAccessibleName(string tab)
    {
        var cut = RenderDialog();
        OpenTab(cut, tab);

        AssertEveryControlNamed(cut, $"{tab} tab");
    }

    [Fact]
    public void FontTab_NamesTheFontInputTheSizeAndTheColourPicker_FromTheVisibleLabels()
    {
        var cut = RenderDialog();
        OpenTab(cut, "Font");

        AccessibleName(cut, cut.Find(".tm-fcd__input[list]")).Should().Be("Font");
        AccessibleName(cut, cut.Find(".tm-fcd__input--sm")).Should().Be("Size");
        AccessibleName(cut, cut.Find(".tm-fcd__color-input")).Should().Be("Text color");
    }

    [Fact]
    public void FontTab_ControlIdsAreUnique_AndEachLabelPointsAtExactlyOneControl()
    {
        var cut = RenderDialog();
        OpenTab(cut, "Font");

        var ids = Controls(cut).Select(c => c.GetAttribute("id")).Where(i => !string.IsNullOrEmpty(i)).ToList();
        ids.Should().OnlyHaveUniqueItems();
        foreach (var label in cut.FindAll(".tm-fcd__body label[for]"))
        {
            ids.Should().Contain(label.GetAttribute("for"), "a label[for] must resolve inside the dialog");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void NumberTab_EveryCategoryNamesItsControls(int categoryIndex)
    {
        var cut = RenderDialog();
        var items = cut.FindAll("[role='listbox'] [role='option']");
        categoryIndex.Should().BeLessThan(items.Count);
        items[categoryIndex].Click();

        var controls = Controls(cut).ToList();
        foreach (var control in controls)
        {
            AccessibleName(cut, control).Should().NotBeNullOrWhiteSpace(
                $"{control.TagName.ToLowerInvariant()}.{control.ClassName} of category {categoryIndex} needs an accessible name");
        }
    }

    [Fact]
    public void MobileLayout_NumberAndFontTabs_NameEveryControl()
    {
        var cut = RenderDialog(TmLayoutMode.Mobile);
        AssertEveryControlNamed(cut, "phone Number tab");

        OpenTab(cut, "Font");
        AssertEveryControlNamed(cut, "phone Font tab");
    }

    [Fact]
    public void FontTab_StyleRow_IsANamedGroupOfPressableToggleButtons()
    {
        var cut = RenderDialog();
        OpenTab(cut, "Font");

        var group = cut.Find(".tm-fcd__btn-group[role='group']");
        var labelId = group.GetAttribute("aria-labelledby");
        labelId.Should().NotBeNullOrWhiteSpace();
        cut.Find($"#{labelId}").TextContent.Trim().Should().Be("Style");

        var buttons = group.QuerySelectorAll("button").ToList();
        buttons.Should().HaveCount(5);
        buttons.Select(b => b.GetAttribute("aria-label")).Should().Equal("Bold", "Italic", "Underline", "Double underline", "Strikethrough");
        buttons.Should().OnlyContain(b => b.GetAttribute("type") == "button" && b.GetAttribute("title") == b.GetAttribute("aria-label"));
        buttons.Should().OnlyContain(b => b.GetAttribute("aria-pressed") == "false", "nothing is on by default - the string \"false\", never a missing attribute");
        buttons.Should().OnlyContain(b => b.QuerySelector("[aria-hidden='true']") != null, "the glyph is decorative: the name comes from the key");

        buttons[0].Click();
        cut.FindAll(".tm-fcd__btn-group[role='group'] button")[0].GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public void FontTab_DatalistIds_ArePerInstance()
    {
        var first = RenderDialog();
        OpenTab(first, "Font");
        var second = RenderDialog();
        OpenTab(second, "Font");

        var lists = new[] { first, second }
            .SelectMany(c => c.FindAll("datalist").Select(d => d.Id!)).ToList();
        lists.Should().HaveCount(4).And.OnlyHaveUniqueItems();
        first.Find(".tm-fcd__input[list]").GetAttribute("list").Should().Be(first.FindAll("datalist")[0].Id);
        first.Find(".tm-fcd__input--sm[list]").GetAttribute("list").Should().Be(first.FindAll("datalist")[1].Id);
    }
}
