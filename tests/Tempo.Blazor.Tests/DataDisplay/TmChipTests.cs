using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.DataDisplay;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataDisplay;

/// <summary>TDD tests for TmChip + TmChipGroup.</summary>
public class TmChipTests : LocalizationTestBase
{
    [Fact]
    public void Chip_RendersLabel()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Active"));

        cut.Find(".tm-chip").TextContent.Should().Contain("Active");
    }

    [Theory]
    [InlineData(ChipVariant.Soft, "tm-chip--soft")]
    [InlineData(ChipVariant.Filled, "tm-chip--filled")]
    [InlineData(ChipVariant.Outlined, "tm-chip--outlined")]
    public void Chip_Variant_AppliesCss(ChipVariant variant, string expected)
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Variant, variant));

        cut.Find(".tm-chip").ClassList.Should().Contain(expected);
    }

    [Fact]
    public void Chip_CustomColor_AppliesStyle()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Custom")
            .Add(x => x.Color, "#ff5722"));

        var chip = cut.Find(".tm-chip");
        chip.GetAttribute("style").Should().Contain("#ff5722");
    }

    [Fact]
    public void Chip_Removable_ShowsRemoveButton()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Removable, true));

        cut.Find(".tm-chip__remove").Should().NotBeNull();
    }

    [Fact]
    public void Chip_RemoveClick_FiresOnRemove()
    {
        bool removed = false;
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Removable, true)
            .Add(x => x.OnRemove, EventCallback.Factory.Create(this, () => removed = true)));

        cut.Find(".tm-chip__remove").Click();
        removed.Should().BeTrue();
    }

    [Fact]
    public void Chip_Clickable_FiresOnClick()
    {
        bool clicked = false;
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Clickable, true)
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

        cut.Find(".tm-chip").Click();
        clicked.Should().BeTrue();
    }

    [Fact]
    public void Chip_Selected_HasSelectedClass()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Selected, true));

        cut.Find(".tm-chip").ClassList.Should().Contain("tm-chip--selected");
    }

    [Fact]
    public void Chip_Default_DoesNotAddRemoveHitModifier()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Removable, true));

        cut.Find(".tm-chip").ClassList.Should().NotContain("tm-chip--remove-hit",
            "RemoveHitArea defaults to false so the 2.16 glyph-sized remove button stays byte-identical");
    }

    [Fact]
    public void Chip_RemoveHitArea_AddsRootModifier()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Removable, true)
            .Add(x => x.RemoveHitArea, true));

        cut.Find(".tm-chip").ClassList.Should().Contain("tm-chip--remove-hit");
        cut.Find(".tm-chip__remove").GetAttribute("aria-label").Should().Be("Remove",
            "the hit overlay must not change the existing TmChip_Remove accessible name");
    }

    [Fact]
    public void Chip_RemoveHitArea_WithoutRemovable_DoesNotRenderRemoveButton()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.RemoveHitArea, true));

        cut.FindAll(".tm-chip__remove").Should().BeEmpty();
        cut.Find(".tm-chip").ClassList.Should().Contain("tm-chip--remove-hit",
            "the modifier still lands on the root so a later Removable=true inherits the hit overlay");
    }

    [Fact]
    public void Chip_RemoveHitArea_OnPressedRemovable_LivesOnTheShell()
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Removable, true)
            .Add(x => x.RemoveHitArea, true)
            .Add(x => x.Pressed, false));

        cut.Find(".tm-chip__shell").ClassList.Should().Contain("tm-chip--remove-hit",
            "the remove button is a sibling of the pressed toggle, so the overlay ancestor is the shell");
        cut.Find("button.tm-chip").ClassList.Should().Contain("tm-chip--remove-hit");
        cut.Find(".tm-chip__remove").Should().NotBeNull();
    }

    [Theory]
    [InlineData(ChipSize.Sm, "tm-chip--sm")]
    [InlineData(ChipSize.Md, "tm-chip--md")]
    public void Chip_Size_AppliesCss(ChipSize size, string expected)
    {
        var cut = Render<TmChip>(p => p
            .Add(x => x.Label, "Tag")
            .Add(x => x.Size, size));

        cut.Find(".tm-chip").ClassList.Should().Contain(expected);
    }

    [Fact]
    public void ChipGroup_RendersChildren()
    {
        var cut = Render<TmChipGroup>(p => p
            .AddChildContent("<span class='test-child'>Child</span>"));

        cut.Find(".tm-chip-group").InnerHtml.Should().Contain("test-child");
    }

    [Fact]
    public void ChipGroup_CustomClass_IsApplied()
    {
        var cut = Render<TmChipGroup>(p => p
            .Add(x => x.Class, "my-group")
            .AddChildContent("<span>Child</span>"));

        cut.Find(".tm-chip-group").ClassList.Should().Contain("my-group");
    }
}
