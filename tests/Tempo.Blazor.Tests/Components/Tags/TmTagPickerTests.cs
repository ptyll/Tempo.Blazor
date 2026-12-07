using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.Tags;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Tags;

file record TestTag(string Id, string Name, string Color) : ITag;

/// <summary>TDD tests for TmTagPicker.</summary>
public class TmTagPickerTests : LocalizationTestBase
{
    private static List<ITag> AllTags =>
    [
        new TestTag("t1", "Bug",     "#ef4444"),
        new TestTag("t2", "Feature", "#3b82f6"),
        new TestTag("t3", "Docs",    "#10b981"),
    ];

    [Fact]
    public void TmTagPicker_Renders_TagPicker()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>()));

        cut.Find(".tm-tag-picker").Should().NotBeNull();
    }

    [Fact]
    public void TmTagPicker_Shows_Selected_Tags()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>
            {
                new TestTag("t1", "Bug", "#ef4444")
            }));

        cut.FindAll(".tm-tag-chip").Count.Should().Be(1);
        cut.Find(".tm-tag-chip").TextContent.Should().Contain("Bug");
    }

    [Fact]
    public void TmTagPicker_Click_Opens_Options()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>()));

        cut.Find(".tm-tag-picker-trigger").Click();

        cut.FindAll(".tm-tag-option").Should().NotBeEmpty();
    }

    // ── Fáze 11 (plan bcf58df8): the in-modal axe lane flagged the dropdown listbox as unnamed
    // (aria-input-field-name) and its options as role-less children (aria-required-children). ──

    [Fact]
    public void TmTagPicker_Dropdown_Is_Named_And_Multiselectable()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>()));

        cut.Find(".tm-tag-picker-trigger").Click();

        var dropdown = cut.Find(".tm-tag-picker-dropdown");
        dropdown.GetAttribute("aria-label").Should().Be("Available tags");
        dropdown.GetAttribute("aria-multiselectable").Should().Be("true");
    }

    [Fact]
    public void TmTagPicker_Options_Carry_Option_Role_And_Selected_State()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>
            {
                new TestTag("t2", "Feature", "#3b82f6")
            }));

        cut.Find(".tm-tag-picker-trigger").Click();

        // Feature is already selected, so only Bug and Docs are offered — each a real
        // role=option child of the listbox (axe aria-required-children) with a sane
        // aria-selected. (Picking one closes the dropdown, so the flip is not asserted here.)
        var options = cut.FindAll(".tm-tag-option");
        options.Should().HaveCount(2);
        options.Should().OnlyContain(o => o.GetAttribute("role") == "option");
        options.Should().OnlyContain(o => o.GetAttribute("aria-selected") == "false");
    }

    [Fact]
    public void TmTagPicker_Click_Option_Fires_OnTagsChanged()
    {
        IEnumerable<ITag>? updated = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.OnTagsChanged,
                EventCallback.Factory.Create<IEnumerable<ITag>>(this, t => updated = t)));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.FindAll(".tm-tag-option").First().Click();

        updated.Should().NotBeNull();
        updated.Should().NotBeEmpty();
    }

    [Fact]
    public void TmTagPicker_Remove_Chip_Fires_OnTagsChanged()
    {
        IEnumerable<ITag>? updated = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>
            {
                new TestTag("t1", "Bug", "#ef4444")
            })
            .Add(c => c.OnTagsChanged,
                EventCallback.Factory.Create<IEnumerable<ITag>>(this, t => updated = t)));

        cut.Find(".tm-tag-chip-remove").Click();

        updated.Should().NotBeNull();
        updated.Should().BeEmpty();
    }

    [Fact]
    public void TmTagPicker_AllowCreate_Shows_Create_Option()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("NewTag");

        cut.FindAll(".tm-tag-create-option").Should().NotBeEmpty();
    }

    [Fact]
    public void TmTagPicker_AllowCreate_DoesNotShow_CreateOption_WhenTagExists()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("Bug");

        cut.FindAll(".tm-tag-create-option").Should().BeEmpty();
    }

    [Fact]
    public void TmTagPicker_AllowCreate_ClickCreate_Fires_OnCreateTag()
    {
        string? createdName = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag,
                EventCallback.Factory.Create<string>(this, name => createdName = name)));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("NewTag");
        cut.Find(".tm-tag-create-option").Click();

        createdName.Should().Be("NewTag");
    }

    [Fact]
    public void TmTagPicker_AllowCreate_ClickCreate_ClosesDropdown()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag, EventCallback.Factory.Create<string>(this, _ => { })));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("NewTag");
        cut.Find(".tm-tag-create-option").Click();

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
    }

    [Fact]
    public void TmTagPicker_SearchText_FiltersAvailableTags()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("Bug");

        cut.FindAll(".tm-tag-option").Should().HaveCount(1);
        cut.Find(".tm-tag-option").TextContent.Should().Contain("Bug");
    }
}
