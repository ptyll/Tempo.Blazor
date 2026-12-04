using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using NSubstitute;
using Tempo.Blazor.Abstractions.Shared;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.Components.NotionEditor.UI;
using Tempo.Blazor.Components.NotionEditor.Blocks.Database;
using Tempo.Blazor.Components.Overlay;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.NotionEditor.Enums;
using Tempo.Blazor.NotionEditor.Interfaces;
using Tempo.Blazor.NotionEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.NotionEditor;

/// <summary>
/// Plan 146c7e1b phase 37 — the NotionEditor menus finish their ARIA/APG debt: ONE turn-into
/// implementation (<see cref="TmNotionBlockTypeSwitcher"/>, decision NOTION-TURN-INTO-SINGLE-SWITCHER)
/// with a roving tab stop and a focus that follows the arrows, combobox wiring on the token
/// dropdown and the comment mention input (the shape <see cref="TmNotionMentionMenu"/> already has),
/// APG mention tabs, an inline-disclosure settings menu without a false popup promise and a page
/// history row without a nested interactive control (decision NOTION-HISTORY-COMPARE-PICK-STRUCTURE).
/// </summary>
public sealed class TmNotionPhase37Tests : LocalizationTestBase
{
    private const string FocusInvocation = "Blazor._internal.domWrapper.focus";

    public TmNotionPhase37Tests()
    {
        UseCustomLocalization(new Dictionary<string, string>
        {
            ["TmNotionBlockContextMenu_TurnInto"] = "Turn into",
            ["TmNotionInlineToolbar_Label"] = "Format",
            ["TmNotionInlineToolbar_TurnInto"] = "Turn into",
            ["TmNotionMentionMenu_Title"] = "Mention",
            ["TmNotionMentionMenu_SearchPlaceholder"] = "Search people",
            ["TmNotionMentionMenu_PagesSearchPlaceholder"] = "Search pages",
            ["TmNotionMentionMenu_TabPeople"] = "People",
            ["TmNotionMentionMenu_TabPages"] = "Pages",
            ["TmNotionMentionMenu_TabDate"] = "Date",
            ["TmNotionMentionMenu_NoResults"] = "No results",
            ["TmNotionMentionMenu_Loading"] = "Loading",
            ["TmNotionMentionMenu_DateToday"] = "Today",
            ["TmNotionMentionMenu_DateTomorrow"] = "Tomorrow",
            ["TmNotionMentionMenu_DateYesterday"] = "Yesterday",
            ["TmNotionTokenDropdown_Title"] = "Insert token",
            ["TmNotionTokenDropdown_Label"] = "Insert token",
            ["TmNotionTokenDropdown_SearchPlaceholder"] = "Search tokens",
            ["TmNotionTokenDropdown_Loading"] = "Loading tokens",
            ["TmNotionTokenDropdown_NoResults"] = "No tokens",
            ["TmNotionPageSearch_DialogLabel"] = "Search pages",
            ["TmNotionPageSearch_Placeholder"] = "Type to search",
            ["TmNotionPageSearch_ResultsLabel"] = "Results",
            ["TmNotionPageSearch_SectionPages"] = "Pages",
            ["TmNotionPageSearch_SectionBlocks"] = "Blocks",
            ["TmNotionPageHistory_Title"] = "Page history",
            ["TmNotionPageHistory_VersionList"] = "Versions",
            ["TmNotionPageHistory_PickVersion"] = "Compare version from {0}",
            ["Tm_Close"] = "Close"
        });
    }

    // ── Turn-into: one implementation, the switcher ─────────────────────────────────────────

    [Fact]
    public void Switcher_Listbox_IsNamedTurnInto()
    {
        var cut = RenderSwitcher(BlockType.Paragraph);

        cut.FindAll("[role='listbox']").Should().NotBeEmpty();
        cut.Find("[role='listbox']").GetAttribute("aria-label").Should().Be("Turn into",
            "a listbox needs an accessible name — the old inline-toolbar panel had none");
    }

    [Fact]
    public void Switcher_Items_RoveOneTabStop_OnTheHighlightedItem()
    {
        var cut = RenderSwitcher(BlockType.Heading1);

        var items = cut.FindAll("[data-type-idx]");
        items.Count(item => item.GetAttribute("tabindex") == "0").Should().Be(1,
            "exactly one option is the tab stop");
        items.Count(item => item.GetAttribute("tabindex") == "-1").Should().Be(items.Count - 1);
        cut.Find("[data-type-idx='1']").GetAttribute("tabindex").Should().Be("0",
            "the current type (Heading1) is the entry point");

        cut.Find("[data-type-idx='1']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        cut.Find("[data-type-idx='2']").GetAttribute("tabindex").Should().Be("0", "the tab stop follows the arrows");
        cut.Find("[data-type-idx='1']").GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public void Switcher_Arrows_MoveTheRealFocus_NotOnlyTheHighlight()
    {
        var cut = RenderSwitcher(BlockType.Paragraph);
        cut.Find("[data-type-idx='0']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        FocusCalls().Should().NotBeEmpty("a visual highlight alone is invisible to a screen reader");
        FocusedId().Should().Be(ItemRefId(cut, 1));

        cut.Find("[data-type-idx='1']").KeyDown(new KeyboardEventArgs { Key = "End" });
        var lastIndex = cut.FindAll("[data-type-idx]").Count - 1;
        FocusedId().Should().Be(ItemRefId(cut, lastIndex), "End jumps to the last type");

        cut.FindAll("[data-type-idx]")[^1].KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.Find("[data-type-idx='0']").GetAttribute("tabindex").Should().Be("0", "Home jumps to the first type");
        FocusedId().Should().Be(ItemRefId(cut, 0));
    }

    [Fact]
    public async Task Switcher_WhenTheOverlayOpens_FocusesTheCurrentType()
    {
        var cut = RenderSwitcher(BlockType.Heading2);

        var panel = cut.FindComponents<TmOverlayPanel>().First();
        await cut.InvokeAsync(() => panel.Instance.OnOpened.InvokeAsync());

        FocusCalls().Should().NotBeEmpty();
        FocusedId().Should().Be(ItemRefId(cut, 2),
            "the keyboard user lands on the block's current type, not on the trigger");
    }

    [Fact]
    public void Switcher_GroupsAreNamedGroups_AndDividersAreNotListboxChildren()
    {
        var cut = RenderSwitcher(BlockType.Paragraph);

        cut.FindAll("[role='listbox'] [role='group']").Should().NotBeEmpty("options sit in labelled groups");
        cut.FindAll("[role='listbox'] [role='group']")
            .Should().OnlyContain(group => !string.IsNullOrEmpty(group.GetAttribute("aria-labelledby")));
        cut.FindAll("[role='listbox'] [role='separator']").Should().BeEmpty(
            "a separator is not an allowed child of a listbox (aria-required-children)");
    }

    [Fact]
    public void InlineToolbar_TurnInto_IsTheSwitcher_NotASecondPanel()
    {
        var cut = Render<TmNotionInlineToolbar>(p => p
            .Add(x => x.Visible, true)
            .Add(x => x.CurrentBlockType, BlockType.Heading1));

        cut.Find("button[title='Turn into']").Click();

        cut.FindAll(".tm-notion-inline-toolbar__turninto-panel").Should().BeEmpty(
            "there is ONE turn-into implementation (NOTION-TURN-INTO-SINGLE-SWITCHER)");
        cut.FindAll(".tm-notion-type-switcher__item").Should().NotBeEmpty();
        cut.Find("[data-type-idx='1']").GetAttribute("aria-selected").Should().Be("true",
            "the toolbar hands the block's CURRENT type to the switcher");
        cut.FindAll("[data-type-idx][aria-selected='true']").Should().HaveCount(1);
        cut.Find("button[title='Turn into']").GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void InlineToolbar_PickingAType_RaisesOnTurnInto_AndClosesTheSwitcher()
    {
        var picked = new List<BlockType>();
        var cut = Render<TmNotionInlineToolbar>(p => p
            .Add(x => x.Visible, true)
            .Add(x => x.CurrentBlockType, BlockType.Paragraph)
            .Add(x => x.OnTurnInto, EventCallback.Factory.Create<BlockType>(this, picked.Add)));

        cut.Find("button[title='Turn into']").Click();
        cut.Find("[data-type-idx='2']").Click();

        picked.Should().Equal(BlockType.Heading2);
        cut.FindAll(".tm-notion-type-switcher__item").Should().BeEmpty();
    }

    // ── Fix round: how the switcher closes, and where the focus goes ────────────────────────

    [Fact]
    public async Task Switcher_Escape_ReportsAClose_ThatRestoresTheFocus()
    {
        var closes = new List<bool>();
        var cut = RenderSwitcher(BlockType.Paragraph, closes);

        await cut.Find("[data-type-idx='0']").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        closes.Should().Equal(true);
    }

    [Fact]
    public async Task Switcher_Tab_ClosesWithoutRestoringTheFocus_AndDoesNotCancelTheKey()
    {
        var closes = new List<bool>();
        var cut = RenderSwitcher(BlockType.Paragraph, closes);

        await cut.Find("[data-type-idx='0']").KeyDownAsync(new KeyboardEventArgs { Key = "Tab" });

        closes.Should().Equal(false);
        cut.Find(".tm-notion-type-switcher__body").GetAttribute("blazor:onkeydown:preventdefault")
            .Should().BeNull("Tab keeps its native focus move — the popup just closes");
    }

    [Fact]
    public async Task Switcher_PickingTheCurrentType_ClosesAndRestoresTheFocus()
    {
        var closes = new List<bool>();
        var cut = RenderSwitcher(BlockType.Heading1, closes);

        await cut.Find("[data-type-idx='1']").ClickAsync(new MouseEventArgs());

        closes.Should().Equal(true);
    }

    [Theory]
    [InlineData("escape", true)]
    [InlineData("outside", false)]
    public async Task Switcher_OverlayDismissal_RestoresTheFocusOnlyForEscape(string reason, bool restore)
    {
        var closes = new List<bool>();
        var cut = RenderSwitcher(BlockType.Paragraph, closes);

        var panel = cut.FindComponents<TmOverlayPanel>().First();
        await cut.InvokeAsync(() => panel.Instance.OnDismissed.InvokeAsync(reason));

        closes.Should().Equal(restore);
    }

    [Fact]
    public async Task InlineToolbar_Escape_ReturnsTheFocusToTheTurnIntoButton()
    {
        var cut = Render<TmNotionInlineToolbar>(p => p.Add(x => x.Visible, true));
        cut.Find("button[title='Turn into']").Click();
        var before = FocusCalls().Count;

        await cut.Find("[data-type-idx='0']").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll(".tm-notion-type-switcher__item").Should().BeEmpty();
        FocusCalls().Count.Should().BeGreaterThan(before);
        FocusedId().Should().Be(ToolbarTriggerRefId(cut));
    }

    [Fact]
    public async Task InlineToolbar_OutsideDismissal_DoesNotStealTheFocusBack()
    {
        var cut = Render<TmNotionInlineToolbar>(p => p.Add(x => x.Visible, true));
        cut.Find("button[title='Turn into']").Click();
        var before = FocusCalls().Count;

        var panel = cut.FindComponents<TmOverlayPanel>().First(candidate => candidate.Instance.Role == "listbox");
        await cut.InvokeAsync(() => panel.Instance.OnDismissed.InvokeAsync("outside"));

        cut.FindAll(".tm-notion-type-switcher__item").Should().BeEmpty();
        FocusCalls().Count.Should().Be(before, "the user clicked somewhere else — pulling the focus back would undo that click");
    }

    [Fact]
    public async Task InlineToolbar_Tab_ClosesTheSwitcher_WithoutRefocusingTheTrigger()
    {
        var cut = Render<TmNotionInlineToolbar>(p => p.Add(x => x.Visible, true));
        cut.Find("button[title='Turn into']").Click();
        var before = FocusCalls().Count;

        await cut.Find("[data-type-idx='0']").KeyDownAsync(new KeyboardEventArgs { Key = "Tab" });

        cut.FindAll(".tm-notion-type-switcher__item").Should().BeEmpty();
        FocusCalls().Count.Should().Be(before);
    }

    [Fact]
    public void Switcher_ReGuardsTheKeysOnEveryRender_WhileVisible()
    {
        var cut = RenderSwitcher(BlockType.Paragraph);
        var first = JSInterop.Invocations.Count(call => call.Identifier == "tmNotionEditor.guardListboxKeys");
        first.Should().BeGreaterThan(0);

        cut.Find("[data-type-idx='0']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        JSInterop.Invocations.Count(call => call.Identifier == "tmNotionEditor.guardListboxKeys")
            .Should().BeGreaterThan(first, "the body element can be replaced between renders (sheet <-> popover); the guard is idempotent");
    }

    // ── Token dropdown footer ───────────────────────────────────────────────────────────────

    [Fact]
    public void TokenDropdown_CreateButton_IsTheLastChildOfTheBody_NotAFloatingMenuFooter()
    {
        var cut = Render<TmNotionTokenDropdown>(p => p
            .Add(x => x.Visible, true)
            .Add(x => x.OnCreateRequested, EventCallback.Factory.Create<string>(this, _ => { }))
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                TokenProvider = TwoTokens()
            }));
        cut.WaitForAssertion(() => cut.FindAll(".tm-notion-token-dropdown__item").Should().HaveCount(2));

        cut.FindAll(".tm-notion-floating-menu__footer").Should().BeEmpty("the footer is rendered by the dropdown body itself");
        var body = cut.Find(".tm-notion-token-dropdown__body");
        body.LastElementChild!.ClassList.Should().Contain("tm-notion-token-dropdown__footer");
        body.LastElementChild.QuerySelector(".tm-notion-token-dropdown__create-btn").Should().NotBeNull();
    }

    [Fact]
    public async Task TokenDropdown_ScrollsTheActiveOption_AfterTheRender()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-active-option.js");
        module.Mode = JSRuntimeMode.Loose;
        var cut = RenderTokenDropdown(out _);
        cut.WaitForAssertion(() => cut.FindAll(".tm-notion-token-dropdown__item").Should().HaveCount(2));

        await cut.Find(".tm-notion-token-dropdown__input").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        module.Invocations.Count(call => call.Identifier == "scrollOptionIntoView").Should().Be(1,
            "one scroll per arrow, issued after the render that moved aria-activedescendant");
    }

    // ── Mention tablist ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void MentionMenu_Tablist_IsNamed_AndGuardsItsNavigationKeys()
    {
        var cut = RenderMentionMenu();
        cut.WaitForAssertion(() => cut.FindAll(".tm-nmm__tab").Should().HaveCount(3));

        cut.Find("[role='tablist']").GetAttribute("aria-label").Should().Be("Mention");
        JSInterop.Invocations.Should().Contain(call => call.Identifier == "tmNotionEditor.guardListboxKeys",
            "Home / End on a tab must not also scroll the page");
    }

    [Fact]
    public void MentionMenu_TabpanelIsATabStop_OnlyWhenTabsRender()
    {
        var withTabs = RenderMentionMenu();
        withTabs.WaitForAssertion(() => withTabs.FindAll(".tm-nmm__tab").Should().HaveCount(3));
        withTabs.Find("[role='tabpanel']").GetAttribute("tabindex").Should().Be("0");

        var pagesOnly = Render<TmNotionMentionMenu>(p => p
            .Add(x => x.Visible, true)
            .Add(x => x.PagesOnly, true)
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>()
            }));
        pagesOnly.FindAll("[role='tabpanel']").Should().BeEmpty();
        pagesOnly.Find(".tm-nmm__panel").HasAttribute("tabindex").Should().BeFalse("no tablist, no panel tab stop");
    }

    // ── Comment mention: an annotated textbox, not a combobox ───────────────────────────────

    [Fact]
    public async Task CommentMentionInput_IsATextboxWithAutocompleteWiring_NotACombobox()
    {
        var people = Substitute.For<ITmPeopleProvider>();
        people.SearchAsync(Arg.Any<TmPeopleQuery>(), Arg.Any<CancellationToken>())
            .Returns(new[] { new TmUser { Id = "1", DisplayName = "Ada Lovelace" } });
        var cut = Render<TmCommentMentionInput>(p => p
            .Add(x => x.MentionProvider, people)
            .Add(x => x.AriaLabel, "Comment"));

        var textarea = cut.Find("textarea");
        textarea.HasAttribute("role").Should().BeFalse("a multi-line field keeps its implicit textbox role");
        textarea.HasAttribute("aria-expanded").Should().BeFalse();
        textarea.GetAttribute("aria-autocomplete").Should().Be("list");

        await textarea.InputAsync(new ChangeEventArgs { Value = "@a" });
        cut.WaitForAssertion(() => cut.FindAll(".tm-comment-mention-dropdown__item").Should().HaveCount(1));

        var listbox = cut.Find("[role='listbox']");
        cut.Find("textarea").GetAttribute("aria-controls").Should().Be(listbox.Id);
        cut.Find("textarea").GetAttribute("aria-activedescendant").Should().Be(cut.Find(".tm-comment-mention-dropdown__item").Id);
    }

    // ── TmNotionTokenDropdown — combobox wiring ─────────────────────────────────────────────

    [Fact]
    public async Task TokenDropdown_Input_IsACombobox_NamingTheActiveOption()
    {
        var cut = RenderTokenDropdown(out _);
        cut.WaitForAssertion(() => cut.FindAll(".tm-notion-token-dropdown__item").Should().HaveCount(2));

        var input = cut.Find(".tm-notion-token-dropdown__input");
        var list = cut.Find(".tm-notion-token-dropdown__list");
        input.GetAttribute("role").Should().Be("combobox");
        input.GetAttribute("aria-autocomplete").Should().Be("list");
        input.GetAttribute("aria-expanded").Should().Be("true");
        list.Id.Should().NotBeNullOrEmpty();
        input.GetAttribute("aria-controls").Should().Be(list.Id);

        var options = cut.FindAll(".tm-notion-token-dropdown__item");
        options.Should().OnlyContain(option => !string.IsNullOrEmpty(option.Id));
        options[0].Id.Should().Be($"{list.Id}-opt-0");
        input.GetAttribute("aria-activedescendant").Should().Be(options[0].Id);

        await input.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        var moved = cut.FindAll(".tm-notion-token-dropdown__item");
        cut.Find(".tm-notion-token-dropdown__input").GetAttribute("aria-activedescendant")
            .Should().Be(moved[1].Id, "a reader announces the option the arrows moved to");
    }

    [Fact]
    public async Task TokenDropdown_ArrowDown_ScrollsTheActiveOptionThroughTheSharedModule()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-active-option.js");
        module.Mode = JSRuntimeMode.Loose;
        var cut = RenderTokenDropdown(out _);
        cut.WaitForAssertion(() => cut.FindAll(".tm-notion-token-dropdown__item").Should().HaveCount(2));

        await cut.Find(".tm-notion-token-dropdown__input").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        var id = cut.FindAll(".tm-notion-token-dropdown__item")[1].Id;
        module.Invocations.Should().Contain(call =>
            call.Identifier == "scrollOptionIntoView" && (string?)call.Arguments[0] == id,
            "the shared tm-active-option module (phase 34) replaces the data-slash-idx lookup that never matched these rows");
    }

    [Fact]
    public async Task TokenDropdown_Loading_IsAStatus_WithVisibleText_NotAnAriaLabelOnAGenericDiv()
    {
        var gate = new TaskCompletionSource<IEnumerable<IToken>>();
        var provider = Substitute.For<ITokenDataProvider>();
        provider.SearchTokensAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_ => gate.Task);
        var cut = Render<TmNotionTokenDropdown>(p => p
            .Add(x => x.Visible, true)
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                TokenProvider = provider
            }));

        var loading = cut.Find(".tm-notion-token-dropdown__loading");
        loading.GetAttribute("role").Should().Be("status");
        loading.HasAttribute("aria-label").Should().BeFalse("aria-label is prohibited on a generic element");
        loading.TextContent.Should().Contain("Loading tokens", "the screen-reader text rides a sr-only span");
        cut.Find(".tm-notion-token-dropdown__input").HasAttribute("aria-activedescendant").Should().BeFalse(
            "no option exists while loading");

        await cut.InvokeAsync(() => gate.SetResult(Array.Empty<IToken>()));
    }

    // ── TmNotionMentionMenu — APG tabs ──────────────────────────────────────────────────────

    [Fact]
    public void MentionMenu_Tabs_AreAnApgTablist_WithRovingTabindexAndATabpanel()
    {
        var cut = RenderMentionMenu();
        cut.WaitForAssertion(() => cut.FindAll(".tm-nmm__tab").Should().HaveCount(3));

        var tabs = cut.FindAll(".tm-nmm__tab");
        tabs.Should().OnlyContain(tab => !string.IsNullOrEmpty(tab.Id), "aria-labelledby of the panel needs a tab id");
        tabs.Select(tab => tab.GetAttribute("aria-controls")).Distinct().Should().ContainSingle(
            "all three tabs control the one panel that swaps its content");
        var panel = cut.Find("[role='tabpanel']");
        panel.Id.Should().Be(tabs[0].GetAttribute("aria-controls"));
        panel.GetAttribute("aria-labelledby").Should().Be(tabs[0].Id);
        panel.QuerySelectorAll("[role='listbox']").Should().NotBeEmpty("the panel wraps the result listbox");

        tabs[0].GetAttribute("tabindex").Should().Be("0");
        tabs[1].GetAttribute("tabindex").Should().Be("-1");
        tabs[2].GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public void MentionMenu_TabArrows_SelectAndFocusTheNeighbour_AndWrap()
    {
        var cut = RenderMentionMenu();
        cut.WaitForAssertion(() => cut.FindAll(".tm-nmm__tab").Should().HaveCount(3));

        cut.FindAll(".tm-nmm__tab")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.FindAll(".tm-nmm__tab")[1].GetAttribute("aria-selected").Should().Be("true");
        cut.FindAll(".tm-nmm__tab")[1].GetAttribute("tabindex").Should().Be("0");
        cut.FindAll(".tm-nmm__tab")[0].GetAttribute("tabindex").Should().Be("-1");
        FocusedId().Should().Be(TabRefId(cut, 1), "the focus follows the selection");
        cut.Find("[role='tabpanel']").GetAttribute("aria-labelledby").Should().Be(cut.FindAll(".tm-nmm__tab")[1].Id);

        cut.FindAll(".tm-nmm__tab")[1].KeyDown(new KeyboardEventArgs { Key = "End" });
        cut.FindAll(".tm-nmm__tab")[2].GetAttribute("aria-selected").Should().Be("true");
        cut.FindAll(".tm-nmm__tab")[2].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.FindAll(".tm-nmm__tab")[0].GetAttribute("aria-selected").Should().Be("true", "the arrows wrap");
        cut.FindAll(".tm-nmm__tab")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        cut.FindAll(".tm-nmm__tab")[2].GetAttribute("aria-selected").Should().Be("true");
        cut.FindAll(".tm-nmm__tab")[2].KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.FindAll(".tm-nmm__tab")[0].GetAttribute("aria-selected").Should().Be("true");
    }

    // ── TmNotionPageSettingsMenu — inline disclosure, not a popup ───────────────────────────

    [Fact]
    public void SettingsMenu_InlineSubmenus_AreDisclosures_WithoutAHaspopupPromise()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<Tempo.Blazor.Components.NotionEditor.Page.TmNotionPageSettingsMenu>(p => p
            .Add(x => x.Page, new NotionPage { Id = Guid.NewGuid(), Title = "Page" })
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                ImportExportProvider = Substitute.For<INotionImportExportProvider>()
            }));

        cut.Find(".tm-npsm-trigger").Click();

        var disclosures = cut.FindAll("button[role='menuitem'][aria-expanded]");
        disclosures.Should().NotBeEmpty("Export / Import expand inline (Move to opens its own dialog since phase 43)");
        disclosures.Should().OnlyContain(button => !button.HasAttribute("aria-haspopup"),
            "the submenu opens INLINE — no role=menu popup exists, aria-haspopup would promise one");
        disclosures.Should().OnlyContain(button => button.GetAttribute("aria-expanded") == "false");
        cut.Find(".tm-npsm-trigger").GetAttribute("aria-haspopup").Should().Be("menu",
            "the trigger really opens a menu popup — it keeps the promise");
    }

    [Fact]
    public void SettingsMenu_ExpandedSubmenu_OnlyHoldsMenuRoles_InANamedGroup()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<Tempo.Blazor.Components.NotionEditor.Page.TmNotionPageSettingsMenu>(p => p
            .Add(x => x.Page, new NotionPage { Id = Guid.NewGuid(), Title = "Page" })
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                ImportExportProvider = Substitute.For<INotionImportExportProvider>()
            }));
        cut.Find(".tm-npsm-trigger").Click();

        cut.FindAll("button[role='menuitem'][aria-expanded]")[0].Click(); // Export

        var group = cut.Find("[data-testid='notion-export-menu']");
        group.GetAttribute("role").Should().Be("group");
        group.GetAttribute("aria-label").Should().Be(cut.FindAll("button[role='menuitem'][aria-expanded]")[0].TextContent.Trim(),
            "the group is named by its parent item's text");
        group.QuerySelectorAll("button.tm-npsm__sub-item").Should().NotBeEmpty()
            .And.OnlyContain(button => button.GetAttribute("role") == "menuitem",
                "a plain button inside role=menu is an unallowed child (axe aria-required-children)");
        var include = group.QuerySelector("input[type='checkbox']")!;
        include.GetAttribute("role").Should().Be("menuitemcheckbox");
        include.GetAttribute("aria-checked").Should().Be("false");
    }

    // ── TmNotionPageSearch — decorative emoji ───────────────────────────────────────────────

    [Fact]
    public async Task PageSearch_BlockResultTitle_KeepsTheEmojiOutOfTheAccessibleName()
    {
        var context = new NotionEditorContext { SearchProvider = new BlockOnlySearchProvider() };
        var host = Render<CascadingValue<NotionEditorContext>>(parameters => parameters
            .Add(component => component.Value, context)
            .AddChildContent<TmNotionPageSearch>());
        var search = host.FindComponent<TmNotionPageSearch>();

        await search.InvokeAsync(() => search.Instance.OpenPageSearch());
        await host.Find(".tm-nps__search-input").InputAsync(new ChangeEventArgs { Value = "x" });
        host.WaitForAssertion(() => host.FindAll(".tm-nps__item").Should().HaveCount(1));

        var title = host.Find(".tm-nps__item .tm-nps__item-title");
        title.QuerySelector("span[aria-hidden='true']")!.TextContent.Should().Contain("E",
            "the page icon is a decoration in its own aria-hidden span");
        title.TextContent.Trim().Should().EndWith("Escalation Notes");
        title.ChildNodes.OfType<AngleSharp.Dom.IText>().Select(node => node.Data).Should()
            .NotContain(text => text.Contains('E') && text.Contains("Escalation") && text.IndexOf('E') < text.IndexOf("Escalation"),
                "the emoji is no longer concatenated into the title text node");
    }

    // ── TmNotionDbFieldEditor — a legacy hex still shows a checked palette dot ───────────────

    [Fact]
    public void FieldEditor_LegacyHexOptionColor_ChecksTheNearestPaletteDot()
    {
        var field = new DatabaseField
        {
            Id = Guid.NewGuid(),
            Name = "Priority",
            Type = DatabaseFieldType.Select,
            Config = new SelectFieldConfig
            {
                Options =
                [
                    new SelectFieldOption("low", "Low", "#10b981"),
                    new SelectFieldOption("high", "High", "#ef4444")
                ]
            }
        };

        var cut = Render<TmNotionDbFieldEditor>(p => p
            .Add(x => x.Field, field)
            .Add(x => x.Fields, new[] { field }));

        var groups = cut.FindAll(".tm-dbfe__color-dots");
        groups.Should().HaveCount(2);
        groups[0].QuerySelector(".tm-dbfe__color-dot--green")!.GetAttribute("aria-checked").Should().Be("true",
            "#10b981 maps to green — the dot is checked on the first render (no aria-pressed/checked gap)");
        groups[1].QuerySelector(".tm-dbfe__color-dot--red")!.GetAttribute("aria-checked").Should().Be("true");
        groups.Should().OnlyContain(group => group.QuerySelectorAll("[aria-checked='true']").Length == 1);
    }

    [Fact]
    public void FieldEditor_PaletteName_StaysUntouched()
    {
        var field = new DatabaseField
        {
            Id = Guid.NewGuid(),
            Name = "Tags",
            Type = DatabaseFieldType.MultiSelect,
            Config = new SelectFieldConfig { Options = [new SelectFieldOption("a", "Alpha", "brown")] }
        };

        var cut = Render<TmNotionDbFieldEditor>(p => p
            .Add(x => x.Field, field)
            .Add(x => x.Fields, new[] { field }));

        cut.Find(".tm-dbfe__color-dot--brown").GetAttribute("aria-checked").Should().Be("true");
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────

    /// <summary>The id of the element the LAST focus call targeted.</summary>
    private string FocusedId()
        => FocusCalls()[^1].Arguments[0].Should().BeOfType<ElementReference>().Subject.Id;

    // bUnit clears the serialized blazor:elementreference attribute on a re-render, so the reference
    // the component itself holds is the stable identity of a focus target.
    private static string ItemRefId(IRenderedComponent<TmNotionBlockTypeSwitcher> cut, int index)
    {
        var field = typeof(TmNotionBlockTypeSwitcher).GetField("_itemRefs",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return ((Dictionary<int, ElementReference>)field.GetValue(cut.Instance)!)[index].Id;
    }

    private static string TabRefId(IRenderedComponent<TmNotionMentionMenu> cut, int index)
    {
        var field = typeof(TmNotionMentionMenu).GetField("_tabRefs",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var refs = (System.Collections.IDictionary)field.GetValue(cut.Instance)!;
        var key = Enum.ToObject(field.FieldType.GetGenericArguments()[0], index);
        return ((ElementReference)refs[key]!).Id;
    }

    private List<JSRuntimeInvocation> FocusCalls()
        => JSInterop.Invocations.Where(invocation => invocation.Identifier == FocusInvocation).ToList();

    private IRenderedComponent<TmNotionBlockTypeSwitcher> RenderSwitcher(BlockType current, List<bool>? closes = null)
        => Render<TmNotionBlockTypeSwitcher>(p =>
        {
            p.Add(x => x.Visible, true).Add(x => x.CurrentType, current);
            if (closes is not null)
                p.Add(x => x.OnDismissed, EventCallback.Factory.Create<bool>(this, closes.Add));
        });

    private static ITokenDataProvider TwoTokens()
    {
        var tokens = Substitute.For<ITokenDataProvider>();
        tokens.SearchTokensAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IEnumerable<IToken>>(new IToken[]
            {
                new TestToken { Key = "user.email", DisplayName = "User Email" },
                new TestToken { Key = "company.name", DisplayName = "Company Name" }
            }));
        return tokens;
    }

    private static string ToolbarTriggerRefId(IRenderedComponent<TmNotionInlineToolbar> cut)
    {
        var field = typeof(TmNotionInlineToolbar).GetField("_turnIntoTriggerRef",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return ((ElementReference)field.GetValue(cut.Instance)!).Id;
    }

    private IRenderedComponent<TmNotionTokenDropdown> RenderTokenDropdown(out ITokenDataProvider provider)
    {
        var tokens = Substitute.For<ITokenDataProvider>();
        tokens.SearchTokensAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IEnumerable<IToken>>(new IToken[]
            {
                new TestToken { Key = "user.email", DisplayName = "User Email" },
                new TestToken { Key = "company.name", DisplayName = "Company Name" }
            }));
        provider = tokens;
        return Render<TmNotionTokenDropdown>(p => p
            .Add(x => x.Visible, true)
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                TokenProvider = tokens
            }));
    }

    private IRenderedComponent<TmNotionMentionMenu> RenderMentionMenu()
    {
        var people = Substitute.For<ITmPeopleProvider>();
        people.SearchAsync(Arg.Any<TmPeopleQuery>(), Arg.Any<CancellationToken>())
            .Returns(new[] { new TmUser { Id = "1", DisplayName = "Ada Lovelace" } });
        return Render<TmNotionMentionMenu>(p => p
            .Add(x => x.Visible, true)
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = Substitute.For<INotionDataProvider>(),
                BlockService = Substitute.For<INotionEditorBlockService>(),
                MentionProvider = people
            }));
    }

    private sealed class TestToken : IToken
    {
        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Description => null;
        public string? Category => null;
        public string? Icon => null;
        public string? TypeLabel => null;
        public string? ColorClass { get; set; }
    }

    private sealed class BlockOnlySearchProvider : INotionSearchProvider
    {
        public Task<IEnumerable<INotionPage>> SearchPagesAsync(string query, NotionSearchFilter? filter)
            => Task.FromResult<IEnumerable<INotionPage>>([]);

        public Task<IEnumerable<NotionSearchResult>> SearchBlocksAsync(string query, NotionSearchFilter? filter)
            => Task.FromResult<IEnumerable<NotionSearchResult>>([Block()]);

        public Task<(IEnumerable<INotionPage> Pages, IEnumerable<NotionSearchResult> Blocks)> SearchAllAsync(
            string query, NotionSearchFilter? filter, int maxResults)
            => Task.FromResult<(IEnumerable<INotionPage>, IEnumerable<NotionSearchResult>)>(([], [Block()]));

        private static NotionSearchResult Block() => new()
        {
            PageId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            PageTitle = "Escalation Notes",
            PageIconEmoji = "E",
            BlockId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            BlockType = BlockType.Paragraph,
            MatchSnippet = "x marks the spot"
        };
    }
}
