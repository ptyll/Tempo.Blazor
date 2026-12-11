using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.Tags;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Tags;

file record TestTag(string Id, string Name, string Color) : ITag;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9, backlog 5e00e4e6). Owner lean variant (a):
/// <c>AllowCreate</c> turns the OverlayPanel into a labelled <c>role=dialog</c>
/// with the search combobox <em>outside</em> an inner <c>role=listbox</c>, and
/// the create row is <c>role=option</c> last. Without <c>AllowCreate</c> the
/// panel stays <c>Role=listbox</c> (DOM unchanged). Un-skip in Fáze 5 (5e00e4e6).
/// </summary>
public class TmTagPickerAllowCreateAriaTests : LocalizationTestBase
{
    private static List<ITag> AllTags =>
    [
        new TestTag("t1", "Bug", "#ef4444"),
        new TestTag("t2", "Feature", "#3b82f6"),
    ];

    [Fact]
    public void AllowCreate_Panel_IsDialog_SearchIsNotInsideListbox()
    {
        var cut = OpenAllowCreate();

        var panel = cut.Find(".tm-tag-picker-dropdown");
        panel.GetAttribute("role").Should().Be("dialog",
            "AllowCreate: OverlayPanel Role=dialog so the search input is not a listbox child");
        panel.GetAttribute("aria-label").Should().Be("Available tags",
            "AllowCreate dialog is named by TmTagPicker_DropdownTitle");

        var search = cut.Find(".tm-tag-picker-search");
        var listbox = cut.Find("[role='listbox']");
        listbox.Contains(search).Should().BeFalse(
            "variant (a): the combobox/search input must not be a child of role=listbox (axe aria-required-children)");
    }

    [Fact]
    public void AllowCreate_Combobox_WiresListboxAndActivedescendant()
    {
        var cut = OpenAllowCreate();

        var search = cut.Find(".tm-tag-picker-search");
        var listbox = cut.Find("[role='listbox']");
        var listboxId = listbox.GetAttribute("id");
        listboxId.Should().NotBeNullOrEmpty().And.EndWith("-listbox");
        listbox.GetAttribute("aria-multiselectable").Should().Be("true",
            "TagListAttributes move onto the inner listbox");

        search.GetAttribute("role").Should().Be("combobox");
        search.GetAttribute("aria-expanded").Should().Be("true");
        search.GetAttribute("aria-controls").Should().Be(listboxId);
        search.GetAttribute("aria-autocomplete").Should().Be("list");
        search.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        search.HasAttribute("aria-activedescendant").Should().BeFalse(
            "opening leaves no highlight until the user types a match or presses ArrowDown");

        var options = listbox.QuerySelectorAll("[role='option']");
        options.Should().HaveCount(2);
        options[0].Id.Should().Be(listboxId![..^"-listbox".Length] + "-opt-0");
        options[1].Id.Should().Be(listboxId[..^"-listbox".Length] + "-opt-1");
    }

    [Fact]
    public void AllowCreate_CreateRow_HasRoleOption_Last_WithGeneratedId()
    {
        var cut = OpenAllowCreate();
        cut.Find(".tm-tag-picker-search").Input("NewTag");

        var listbox = cut.Find("[role='listbox']");
        var options = listbox.QuerySelectorAll("[role='option']");
        options.Should().HaveCount(1, "a query that matches nothing shows only the create row");
        var create = options[^1];
        create.ClassList.Should().Contain("tm-tag-create-option");
        create.GetAttribute("role").Should().Be("option",
            "variant (a): the create row is a listbox option");
        create.Id.Should().Be(listbox.GetAttribute("id")![..^"-listbox".Length] + "-opt-create");
    }

    [Fact]
    public void AllowCreate_Keyboard_MirrorsMultiSelect()
    {
        var created = (string?)null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag, EventCallback.Factory.Create<string>(this, name => created = name)));

        cut.Find(".tm-tag-picker-trigger").Click();
        var search = cut.Find(".tm-tag-picker-search");
        search.Input("NewTag");

        var listbox = cut.Find("[role='listbox']");
        var prefix = listbox.GetAttribute("id")![..^"-listbox".Length];
        search.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        search.GetAttribute("aria-activedescendant").Should().Be(prefix + "-opt-create",
            "a no-match query has only the create row, so the first ArrowDown lands on it");
        search.KeyDown(new KeyboardEventArgs { Key = "Enter" });
        created.Should().Be("NewTag");

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.FindAll(".tm-tag-picker-dropdown").Should().HaveCount(1,
            "a bubbled Escape keydown is not the dismissal path — overlay.js owns it");
    }

    [Fact]
    public async Task AllowCreate_JsEscapeDismissal_ClosesWithoutBlazorTriggerFocus()
    {
        var cut = OpenAllowCreate();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1));

        var overlay = cut.FindComponent<Tempo.Blazor.Components.Overlay.TmOverlayPanel>();
        await cut.InvokeAsync(() => overlay.Instance.NotifyDismissedAsync("escape"));

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1,
            "overlay.js already restored the trigger; Blazor must not focus a second time");
    }

    [Fact]
    public void WithoutAllowCreate_Dropdown_StaysListbox()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>()));

        cut.Find(".tm-tag-picker-trigger").Click();

        var dropdown = cut.Find(".tm-tag-picker-dropdown");
        dropdown.GetAttribute("role").Should().Be("listbox",
            "!AllowCreate keeps OverlayPanel Role=listbox (DOM unchanged)");
        dropdown.GetAttribute("aria-multiselectable").Should().Be("true");
        cut.FindAll(".tm-tag-picker-search").Should().BeEmpty();
    }

    private const string FocusInvocation = "Blazor._internal.domWrapper.focus";

    private IRenderedComponent<TmTagPicker> OpenAllowCreate()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));
        cut.Find(".tm-tag-picker-trigger").Click();
        return cut;
    }
}
