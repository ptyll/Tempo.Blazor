using System.Reflection;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.Overlay;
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

    private const string FocusInvocation = "Blazor._internal.domWrapper.focus";
    private const string EnterGuardModule = "./_content/Tempo.Blazor/js/tm-tag-picker-search.js";

    private BunitJSModuleInterop SetupEnterGuard()
    {
        var module = JSInterop.SetupModule(EnterGuardModule);
        module.SetupVoid("attachEnterGuard", _ => true).SetVoidResult();
        module.SetupVoid("detachEnterGuard", _ => true).SetVoidResult();
        return module;
    }

    // bUnit 2 removed IRenderedFragment; a rendered component is the fragment a test can search.
    private void AssertLastFocusIsTrigger(IRenderedComponent<TmTagPicker> cut)
    {
        var expected = (ElementReference)typeof(TmTagPicker)
            .GetField("_triggerRef", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(cut.Instance)!;
        cut.WaitForAssertion(() =>
        {
            var focus = JSInterop.Invocations
                .Where(i => i.Identifier == FocusInvocation)
                .Last();
            var focused = focus.Arguments.OfType<ElementReference>().First();
            focused.Id.Should().Be(expected.Id, "select/create returns focus to the trigger, not the (unmounted) search field");
        });
    }

    [Fact]
    public void TmTagPicker_AllowCreate_Open_Focuses_Search()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();

        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1));
    }

    [Fact]
    public void TmTagPicker_AllowCreate_Select_Restores_Focus_To_Trigger()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnTagsChanged, EventCallback.Factory.Create<IEnumerable<ITag>>(this, _ => { })));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1));

        cut.FindAll(".tm-tag-option").First().Click();

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(2));
    }

    [Fact]
    public void TmTagPicker_AllowCreate_Create_Restores_Focus_To_Trigger()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag, EventCallback.Factory.Create<string>(this, _ => { })));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1));

        cut.Find(".tm-tag-picker-search").Input("NewTag");
        cut.Find(".tm-tag-create-option").Click();

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(2));
    }

    [Fact]
    public async Task TmTagPicker_JsEscapeDismissal_Does_Not_Restore_Focus_From_Blazor()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1));

        var overlay = cut.FindComponent<TmOverlayPanel>();
        await cut.InvokeAsync(() => overlay.Instance.NotifyDismissedAsync("escape"));

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        JSInterop.Invocations.Count(i => i.Identifier == FocusInvocation).Should().Be(1);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_NoMatch_Shows_Only_Create_Row()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("zzz-no-match");

        cut.FindAll(".tm-tag-option").Should().BeEmpty(
            "a query that matches nothing shows only the create row");
        cut.FindAll(".tm-tag-create-option").Should().HaveCount(1);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_Open_AttachesEnterGuard()
    {
        var module = SetupEnterGuard();
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();

        cut.WaitForAssertion(() =>
            module.Invocations["attachEnterGuard"].Should().NotBeEmpty(
                "the JS capture-phase guard owns Enter so a host form never submits"));
        cut.Find(".tm-tag-picker-search").HasAttribute("blazor:onkeydown:preventDefault").Should().BeFalse(
            "the delayed render-time preventDefault hack is gone; Tab and other keys keep their default");
    }

    [Fact]
    public void TmTagPicker_AllowCreate_EnterInForm_DoesNotSubmitForm()
    {
        SetupEnterGuard();
        var submitted = false;
        string? created = null;
        var cut = Render<EditForm>(p => p
            .Add(c => c.Model, new object())
            .Add(c => c.OnValidSubmit, EventCallback.Factory.Create<EditContext>(this, _ => submitted = true))
            .Add<RenderFragment<EditContext>>(c => c.ChildContent, _ => builder =>
            {
                builder.OpenComponent<TmTagPicker>(0);
                builder.AddAttribute(1, nameof(TmTagPicker.AllTags), AllTags);
                builder.AddAttribute(2, nameof(TmTagPicker.SelectedTags), new List<ITag>());
                builder.AddAttribute(3, nameof(TmTagPicker.AllowCreate), true);
                builder.AddAttribute(4, nameof(TmTagPicker.OnCreateTag),
                    EventCallback.Factory.Create<string>(this, name => created = name));
                builder.CloseComponent();
            }));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("NewTag");
        cut.Find(".tm-tag-picker-search").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        submitted.Should().BeFalse("Enter on the search field must not submit the enclosing form");
        created.Should().Be("NewTag", "no highlighted option and the create row is shown, so Enter creates");
    }

    [Fact]
    public void TmTagPicker_AllowCreate_TypingAMatch_AutoHighlightsFirstOption_EnterPicksIt()
    {
        IEnumerable<ITag>? updated = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnTagsChanged, EventCallback.Factory.Create<IEnumerable<ITag>>(this, t => updated = t)));

        cut.Find(".tm-tag-picker-trigger").Click();
        var search = cut.Find(".tm-tag-picker-search");
        search.Input("Bug");

        var listboxId = cut.Find("[role='listbox']").GetAttribute("id")!;
        var prefix = listboxId[..^"-listbox".Length];
        search.GetAttribute("aria-activedescendant").Should().Be(prefix + "-opt-0",
            "typing a match auto-highlights the first option so Enter picks it");

        search.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        updated.Should().NotBeNull();
        updated!.Select(t => t.Name).Should().Equal("Bug");
        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        AssertLastFocusIsTrigger(cut);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_EnterWithNoHighlight_CreatesWhenCreateRowShown()
    {
        string? created = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag, EventCallback.Factory.Create<string>(this, name => created = name)));

        cut.Find(".tm-tag-picker-trigger").Click();
        var search = cut.Find(".tm-tag-picker-search");
        search.Input("NewTag");
        search.HasAttribute("aria-activedescendant").Should().BeFalse(
            "a no-match query leaves no highlight so Enter creates");

        search.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        created.Should().Be("NewTag");
        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        AssertLastFocusIsTrigger(cut);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_ArrowDownArrowDownEnter_SelectsTag_FocusesTrigger()
    {
        IEnumerable<ITag>? updated = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnTagsChanged, EventCallback.Factory.Create<IEnumerable<ITag>>(this, t => updated = t)));

        cut.Find(".tm-tag-picker-trigger").Click();
        var search = cut.Find(".tm-tag-picker-search");
        search.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        search.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        search.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        updated.Should().NotBeNull();
        updated!.Select(t => t.Name).Should().Equal("Feature");
        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        AssertLastFocusIsTrigger(cut);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_ArrowDownToCreateRow_Enter_Creates_FocusesTrigger()
    {
        string? created = null;
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true)
            .Add(c => c.OnCreateTag, EventCallback.Factory.Create<string>(this, name => created = name)));

        cut.Find(".tm-tag-picker-trigger").Click();
        var search = cut.Find(".tm-tag-picker-search");
        search.Input("NewTag");
        search.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        search.GetAttribute("aria-activedescendant").Should().EndWith("-opt-create");
        search.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        created.Should().Be("NewTag");
        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty();
        AssertLastFocusIsTrigger(cut);
    }

    [Fact]
    public void TmTagPicker_AllowCreate_InnerListbox_HasDistinctName()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, AllTags)
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();

        cut.Find(".tm-tag-picker-dropdown").GetAttribute("aria-label").Should().Be("Available tags");
        cut.Find("[role='listbox']").GetAttribute("aria-label").Should().Be("Matching tags");
    }
}
