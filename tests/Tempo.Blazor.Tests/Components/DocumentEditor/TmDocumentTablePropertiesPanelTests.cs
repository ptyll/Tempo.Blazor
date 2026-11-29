using Bunit;
using Microsoft.AspNetCore.Components.Web;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign plan 146c7e1b, phase 6 (DE-2.2, Q2-5): the table section of the "Table" inspector.</summary>
public sealed class TmDocumentTablePropertiesPanelTests : LocalizationTestBase
{
    private const string DefaultBorderCss = "1px solid var(--tm-color-border)";
    private const string StrongBorderCss = "2px solid var(--tm-color-primary)";

    private IRenderedComponent<TmDocumentTablePropertiesPanel> RenderPanel(
        TableLayoutContent? layout = null,
        Action<TableLayoutContent>? changed = null)
        => Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, layout ?? new TableLayoutContent())
            .Add(p => p.LayoutChanged, value => changed?.Invoke(value)));

    [Fact]
    public void WithoutABackground_TheColorPickerHasNoValue_NotAMadeUpWhite()
    {
        var cut = RenderPanel(new TableLayoutContent { BackgroundColor = null });

        cut.FindAll("input[type='color']").Should().BeEmpty("the native colour input always carried a value, so it faked #ffffff");
        var picker = cut.Find("[data-testid='document-table-properties-background']");
        picker.ClassList.Should().Contain("tm-color-picker");
        picker.QuerySelector(".tm-color-picker-trigger-text")!.TextContent.Trim().Should().Be("No color");
        picker.QuerySelector(".tm-color-picker-trigger-color")!.GetAttribute("style")!.Should().Contain("transparent");
        cut.Markup.Should().NotContain("#ffffff");
    }

    [Fact]
    public void WithABackground_ThePickerShowsItsHex()
    {
        var cut = RenderPanel(new TableLayoutContent { BackgroundColor = "#eef2ff" });

        cut.Find("[data-testid='document-table-properties-background'] .tm-color-picker-trigger-text")
            .TextContent.Trim().Should().Be("#eef2ff");
    }

    [Fact]
    public void Picker_IsTheCompactVariant_NoGradientNoAlpha()
    {
        var cut = RenderPanel();

        var picker = cut.FindComponent<Tempo.Blazor.Components.Inputs.TmColorPicker>().Instance;
        picker.ShowGradient.Should().BeFalse();
        picker.ShowAlpha.Should().BeFalse();
        picker.ShowHexInput.Should().BeTrue();
        picker.ShowClearButton.Should().BeTrue("\"No color\" clears the background");
    }

    [Fact]
    public async Task ClearingThePicker_RaisesALayoutWithoutBackground()
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(new TableLayoutContent { BackgroundColor = "#eef2ff", Width = 600 }, layout => received = layout);

        var picker = cut.FindComponent<Tempo.Blazor.Components.Inputs.TmColorPicker>();
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync(null));

        received.Should().NotBeNull();
        received!.BackgroundColor.Should().BeNull();
        received.Width.Should().Be(600, "the rest of the layout is carried over");
    }

    [Fact]
    public void PickingAColor_RaisesItAsTheBackground()
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(changed: layout => received = layout);

        var picker = cut.FindComponent<Tempo.Blazor.Components.Inputs.TmColorPicker>();
        cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync("#ffedd5"));

        received!.BackgroundColor.Should().Be("#ffedd5");
    }

    [Theory]
    [InlineData("0.5pt solid #000000")]
    [InlineData("1px dashed red")]
    [InlineData("3px double rgb(1, 2, 3)")]
    public void ABorderThatIsNoPreset_ReadsCustom(string css)
    {
        var cut = RenderPanel(new TableLayoutContent
        {
            Borders = new TableCellBorders { Top = css, Right = css, Bottom = css, Left = css }
        });

        var select = cut.Find("[data-testid='document-table-properties-border']");
        select.GetAttribute("value").Should().Be("custom");
        select.QuerySelector("option[value='custom']")!.TextContent.Should().Be("Custom");
        select.QuerySelector("option[value='custom']")!.HasAttribute("disabled").Should().BeFalse("it is the current state");
    }

    [Theory]
    [InlineData(null, "none")]
    [InlineData("", "none")]
    [InlineData(DefaultBorderCss, "default")]
    [InlineData(StrongBorderCss, "strong")]
    public void KnownBorders_ReadAsTheirPreset(string? css, string preset)
    {
        var cut = RenderPanel(new TableLayoutContent { Borders = new TableCellBorders { Top = css } });

        cut.Find("[data-testid='document-table-properties-border']").GetAttribute("value").Should().Be(preset);
        cut.Find("option[value='custom']").HasAttribute("disabled").Should().BeTrue("Custom is only a display state of an imported value");
    }

    [Theory]
    [InlineData("default", DefaultBorderCss)]
    [InlineData("strong", StrongBorderCss)]
    [InlineData("none", "")]
    public void PickingAPreset_EmitsTheSameCssStringAsBefore(string preset, string expected)
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(changed: layout => received = layout);

        cut.Find("[data-testid='document-table-properties-border']").Change(preset);

        received.Should().NotBeNull();
        received!.Borders.Top.Should().Be(expected);
        received.Borders.Right.Should().Be(expected);
        received.Borders.Bottom.Should().Be(expected);
        received.Borders.Left.Should().Be(expected);
    }

    [Fact]
    public void PickingCustom_WritesNothing()
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(
            new TableLayoutContent { Borders = new TableCellBorders { Top = "0.5pt solid #000000" } },
            layout => received = layout);

        cut.Find("[data-testid='document-table-properties-border']").Change("custom");

        received.Should().BeNull("an imported border is left alone until a preset is chosen");
    }

    [Fact]
    public void NumberFields_TieTheirPxSuffixThroughAriaDescribedBy()
    {
        var cut = RenderPanel(new TableLayoutContent { Width = 600, CellPadding = 8 });

        foreach (var testId in new[] { "document-table-properties-width", "document-table-properties-padding" })
        {
            var input = cut.Find($"[data-testid='{testId}']");
            var describedBy = input.GetAttribute("aria-describedby");
            describedBy.Should().NotBeNullOrWhiteSpace();
            var suffix = cut.Find("#" + describedBy);
            suffix.TextContent.Should().Be("px");
            suffix.ClassList.Should().Contain("tm-document-inspector-form__suffix");
        }
    }

    [Fact]
    public void Alignment_IsAnIconRadioGroup_WithCheckedState()
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }, layout => received = layout);

        var group = cut.Find("[data-testid='document-table-properties-align-center']").ParentElement!;
        group.GetAttribute("role").Should().Be("radiogroup");
        group.GetAttribute("aria-labelledby").Should().NotBeNullOrWhiteSpace();
        cut.Find("[data-testid='document-table-properties-align-center']").GetAttribute("aria-checked").Should().Be("true");
        cut.Find("[data-testid='document-table-properties-align-left']").GetAttribute("aria-checked").Should().Be("false");
        cut.Find("[data-testid='document-table-properties-align-left']").GetAttribute("aria-label").Should().Be("Left");
        cut.Find("[data-testid='document-table-properties-align-left']").QuerySelector(".tm-icon").Should().NotBeNull();
        cut.FindAll("[data-testid^='document-table-properties-align-']").Should().OnlyContain(radio => radio.GetAttribute("role") == "radio" && radio.GetAttribute("aria-pressed") == null,
            "a single choice is announced as a radio of a group, not as three independent toggle buttons");

        cut.Find("[data-testid='document-table-properties-align-right']").Click();
        received!.Alignment.Should().Be(TableHorizontalAlignment.Right);
    }

    [Fact]
    public void Alignment_HasOneRovingTabStop_OnTheCheckedRadio()
    {
        var cut = RenderPanel(new TableLayoutContent { Alignment = TableHorizontalAlignment.Center });

        cut.FindAll("[data-testid^='document-table-properties-align-']").Select(radio => radio.GetAttribute("tabindex"))
            .Should().Equal("-1", "0", "-1");
    }

    [Theory]
    [InlineData("left", "ArrowRight", TableHorizontalAlignment.Center)]
    [InlineData("left", "ArrowDown", TableHorizontalAlignment.Center)]
    [InlineData("left", "ArrowLeft", TableHorizontalAlignment.Right)]
    [InlineData("right", "ArrowRight", TableHorizontalAlignment.Left)]
    [InlineData("center", "ArrowUp", TableHorizontalAlignment.Left)]
    [InlineData("center", "Home", TableHorizontalAlignment.Left)]
    [InlineData("center", "End", TableHorizontalAlignment.Right)]
    public void Alignment_ArrowsAndHomeEnd_CheckTheRadioTheyMoveTo(string from, string key, TableHorizontalAlignment expected)
    {
        TableLayoutContent? received = null;
        var start = Enum.Parse<TableHorizontalAlignment>(from, ignoreCase: true);
        var cut = RenderPanel(new TableLayoutContent { Alignment = start }, layout => received = layout);

        cut.Find($"[data-testid='document-table-properties-align-{from}']").KeyDown(new KeyboardEventArgs { Key = key });

        received.Should().NotBeNull();
        received!.Alignment.Should().Be(expected);
    }

    [Theory]
    [InlineData("Tab")]
    [InlineData("Enter")]
    [InlineData(" ")]
    [InlineData("a")]
    public void Alignment_OtherKeys_ChangeNothing(string key)
    {
        var raised = 0;
        var cut = RenderPanel(new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }, _ => raised++);

        cut.Find("[data-testid='document-table-properties-align-center']").KeyDown(new KeyboardEventArgs { Key = key });

        raised.Should().Be(0, "Tab leaves the group; Enter and Space reach the native click of the button");
    }

    [Fact]
    public void Alignment_IsAKeyboardEdit_OnlyWhileAnArrowChoiceIsBeingReported()
    {
        bool? duringArrow = null;
        bool? duringClick = null;
        IRenderedComponent<TmDocumentTablePropertiesPanel> cut = null!;
        cut = Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Left })
            .Add(p => p.LayoutChanged, _ =>
            {
                if (duringArrow is null && duringClick is not null) duringArrow = cut.Instance.IsKeyboardEdit;
                else duringClick ??= cut.Instance.IsKeyboardEdit;
            }));

        cut.Find("[data-testid='document-table-properties-align-right']").Click();
        duringClick.Should().BeFalse("a click is not a keyboard edit: the editor returns the focus to the document");

        cut.Find("[data-testid='document-table-properties-align-left']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        duringArrow.Should().BeTrue("the editor reads the flag while the choice is reported and leaves the focus on the radio");
        cut.Instance.IsKeyboardEdit.Should().BeFalse("the flag is cleared when the report is done");
    }

    [Fact]
    public void Alignment_TheFocusMoves_OnlyOnceTheTargetIsTheCheckedRadio()
    {
        var cut = Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Left })
            .Add(p => p.LayoutChanged, _ => { }));
        var before = JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

        cut.Find("[data-testid='document-table-properties-align-left']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().Be(before, "the host has not taken the value yet: nothing to focus");

        cut.Render(parameters => parameters.Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }));
        cut.WaitForAssertion(() => JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().Be(before + 1, "the target became the checked radio"));
    }

    [Fact]
    public void Alignment_AClickCancelsAFocusMoveTheArrowsStillHadPending()
    {
        var cut = Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Left })
            .Add(p => p.LayoutChanged, _ => { }));
        var before = JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

        cut.Find("[data-testid='document-table-properties-align-left']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.Find("[data-testid='document-table-properties-align-right']").Click();
        cut.Render(parameters => parameters.Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }));

        JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus").Should().Be(before);
    }

    [Fact]
    public void Alignment_RadioGroup_IsNamedByItsVisibleLabel_AndHasNoPublicKeyboardCallback()
    {
        var cut = RenderPanel();

        var group = cut.Find("[role='radiogroup']");
        var labelId = group.GetAttribute("aria-labelledby");
        labelId.Should().NotBeNullOrWhiteSpace();
        group.HasAttribute("aria-label").Should().BeFalse("the visible label names the group; a second aria-label would be a duplicate");
        cut.Find("#" + labelId).TextContent.Should().Be("Table alignment");
        typeof(TmDocumentTablePropertiesPanel).GetProperty("KeyboardEditing").Should().BeNull();
    }

    [Fact]
    public void Alignment_ModifiedArrow_IsLeftToTheBrowser()
    {
        var raised = 0;
        var cut = RenderPanel(new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }, _ => raised++);

        cut.Find("[data-testid='document-table-properties-align-center']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true });

        raised.Should().Be(0, "Alt+Arrow is the browser's history navigation");
    }

    [Fact]
    public async Task Alignment_AttachesTheKeyGuard_ThatCancelsTheBrowserDefaultOfTheArrows()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/menu-keys.mjs");
        module.SetupVoid("attachMenuKeys", _ => true).SetVoidResult();
        module.SetupVoid("detachMenuKeys", _ => true).SetVoidResult();
        var cut = RenderPanel();

        cut.WaitForAssertion(() => module.Invocations["attachMenuKeys"].Should().ContainSingle());
        await ((IAsyncDisposable)cut.Instance).DisposeAsync();
        module.Invocations["detachMenuKeys"].Should().ContainSingle();
    }

    [Fact]
    public void Root_IsTheEmbeddedFormPattern_WithAFoldableSection()
    {
        var cut = RenderPanel();

        var root = cut.Find("[data-testid='document-table-properties-panel']");
        root.ClassList.Should().Contain("tm-document-inspector-form--embedded");
        root.GetAttribute("role").Should().Be("region");
        root.QuerySelector(".tm-document-inspector-form__section-toggle")!.GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void WidthAndPadding_RaiseTheLayout()
    {
        TableLayoutContent? received = null;
        var cut = RenderPanel(changed: layout => received = layout);

        cut.Find("[data-testid='document-table-properties-width']").Change("640");
        received!.Width.Should().Be(640);
        cut.Find("[data-testid='document-table-properties-padding']").Change("12");
        received!.CellPadding.Should().Be(12);
    }
}
