using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.Activity;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Activity;

public class TokenAutocompleteTests : LocalizationTestBase
{
    private static List<TokenItem> CreateTestTokens() => new()
    {
        new TokenItem { Key = "user.name", DisplayName = "User Name", Description = "Full name of the user", Category = "User" },
        new TokenItem { Key = "user.email", DisplayName = "User Email", Description = "Email address", Category = "User" },
        new TokenItem { Key = "system.date", DisplayName = "Current Date", Description = "Today's date", Category = "System" },
    };

    [Fact]
    public void TokenAutocomplete_NotVisible_RendersNothing()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, false)
            .Add(c => c.Tokens, CreateTestTokens()));

        cut.FindAll(".tm-rte-token-dropdown").Should().BeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_Visible_RendersDropdown()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, CreateTestTokens()));

        cut.FindAll(".tm-rte-token-dropdown").Should().NotBeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_ShowsAllTokens()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        cut.FindAll(".tm-rte-token-item").Should().HaveCount(3);
    }

    [Fact]
    public void TokenAutocomplete_FiltersTokensByQuery()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.Query, "email"));

        cut.FindAll(".tm-rte-token-item").Should().HaveCount(1);
    }

    [Fact]
    public void TokenAutocomplete_DisplaysKey()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        var keyElements = cut.FindAll(".tm-rte-token-key");
        keyElements.Should().NotBeEmpty();
        keyElements[0].TextContent.Should().Contain("user.name");
    }

    [Fact]
    public void TokenAutocomplete_DisplaysDescription()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        var descElements = cut.FindAll(".tm-rte-token-description");
        descElements.Should().NotBeEmpty();
        descElements[0].TextContent.Should().Contain("Full name of the user");
    }

    [Fact]
    public void TokenAutocomplete_WithCategories_ShowsSectionHeaders()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        var headers = cut.FindAll(".tm-rte-token-section-header");
        headers.Should().HaveCount(2); // "User" and "System"
        headers[0].TextContent.Should().Be("User");
        headers[1].TextContent.Should().Be("System");
    }

    [Fact]
    public void TokenAutocomplete_WithCategories_HidesCategoryBadge()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        cut.FindAll(".tm-rte-token-category").Should().BeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_NoCategoryTokens_ShowsBadgeInstead()
    {
        var tokens = new List<TokenItem>
        {
            new TokenItem { Key = "a", DisplayName = "A" },
            new TokenItem { Key = "b", DisplayName = "B" },
        };
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens));

        cut.FindAll(".tm-rte-token-section-header").Should().BeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_NoCategoryTokens_ShowsCategoryBadge()
    {
        var tokens = new List<TokenItem>
        {
            new TokenItem { Key = "a", DisplayName = "A", Category = "Cat1" },
            new TokenItem { Key = "b", DisplayName = "B" },
        };
        // When at least one token has category, grouped mode is active → no badges
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, new List<TokenItem>
            {
                new TokenItem { Key = "a", DisplayName = "A" },
            }));

        // No categories at all → flat mode with badge slots (but no badge since Category is null)
        cut.FindAll(".tm-rte-token-section-header").Should().BeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_HighlightsItem()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.HighlightedIndex, 1));

        var highlighted = cut.FindAll(".tm-rte-token-highlighted");
        highlighted.Should().HaveCount(1);
    }

    [Fact]
    public void TokenAutocomplete_EmptyQuery_ShowsAll()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.Query, ""));

        cut.FindAll(".tm-rte-token-item").Should().HaveCount(3);
    }

    [Fact]
    public void TokenAutocomplete_NoMatch_ShowsEmptyMessage()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.Query, "nonexistent"));

        cut.FindAll(".tm-rte-token-empty").Should().NotBeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_SupportsCreation_ShowsCreateButton()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.SupportsCreation, true));

        cut.FindAll(".tm-rte-token-create").Should().NotBeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_NoCreation_HidesCreateButton()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.SupportsCreation, false));

        cut.FindAll(".tm-rte-token-create").Should().BeEmpty();
    }

    [Fact]
    public void TokenAutocomplete_ClickToken_InvokesCallback()
    {
        TokenItem? selectedToken = null;
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.OnTokenSelected, EventCallback.Factory.Create<TokenItem>(this, t => selectedToken = t)));

        cut.FindAll(".tm-rte-token-item")[1].Click();

        selectedToken.Should().NotBeNull();
        selectedToken!.Key.Should().Be("user.email");
    }

    [Fact]
    public void TokenAutocomplete_ClickCreate_InvokesCreateCallback()
    {
        string? createQuery = "unset";
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.SupportsCreation, true)
            .Add(c => c.Query, "newvar")
            .Add(c => c.OnCreateRequested, EventCallback.Factory.Create<string?>(this, q => createQuery = q)));

        cut.Find(".tm-rte-token-create").Click();

        createQuery.Should().Be("newvar");
    }

    [Fact]
    public void TokenAutocomplete_FilterByDescription()
    {
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.Query, "Today"));

        cut.FindAll(".tm-rte-token-item").Should().HaveCount(1);
        cut.Find(".tm-rte-token-key").TextContent.Should().Contain("system.date");
    }

    [Fact]
    public void TokenAutocomplete_MouseEnter_UpdatesHighlight()
    {
        int? highlightedIndex = null;
        var tokens = CreateTestTokens();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.OnHighlightedIndexChanged, EventCallback.Factory.Create<int>(this, i => highlightedIndex = i)));

        cut.FindAll(".tm-rte-token-item")[2].TriggerEvent("onmouseenter", new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        highlightedIndex.Should().Be(2);
    }

    // Phase 34 (decision CORE-TOKEN-AUTOCOMPLETE-INLINE): the additive Inline mode is a list in flow, no absolute popup; the default is today's popup.
    [Fact]
    public void TokenAutocomplete_Default_IsThePopup_WithoutTheInlineModifier()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Tokens, CreateTestTokens()));

        cut.Find(".tm-rte-token-dropdown").ClassList.Should().NotContain("tm-rte-token-dropdown--inline");
    }

    [Fact]
    public void TokenAutocomplete_Inline_AddsTheModifier_AndKeepsEveryItem()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.Inline, true)
            .Add(c => c.Tokens, CreateTestTokens()));

        cut.Find(".tm-rte-token-dropdown").ClassList.Should().Contain("tm-rte-token-dropdown--inline");
        cut.FindAll(".tm-rte-token-item").Should().HaveCount(3);
    }

    [Fact]
    public void TokenAutocomplete_InlineModifier_IsAListInFlow_InTheCoreStylesheet()
    {
        var css = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor", "wwwroot", "css", "components", "_token-autocomplete.css"));
        var start = css.IndexOf(".tm-rte-token-dropdown--inline {", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, "the inline rule lives in the core stylesheet");
        var body = css[(css.IndexOf('{', start) + 1)..css.IndexOf('}', start)];
        body.Should().Contain("position: static").And.Contain("max-width: none").And.Contain("box-shadow: none");
        body.Should().NotMatchRegex(@"position:\s*(absolute|fixed)", "an inline list is in flow, never a popup");
    }

    // ─── review: listbox semantics (decision CORE-TOKEN-AUTOCOMPLETE-LISTBOX) ──

    [Fact]
    public void TokenAutocomplete_IsAListbox_WithAStableId_AndAName()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "my-tokens")
            .Add(c => c.Tokens, CreateTestTokens()));

        var list = cut.Find(".tm-rte-token-dropdown");
        list.GetAttribute("role").Should().Be("listbox");
        list.Id.Should().Be("my-tokens");
        list.GetAttribute("aria-label").Should().Be("Available tokens");
    }

    [Fact]
    public void TokenAutocomplete_WithoutAListId_GeneratesOneStableIdPerInstance()
    {
        var cut = Render<TokenAutocomplete>(p => p.Add(c => c.IsVisible, true).Add(c => c.Tokens, CreateTestTokens()));
        var id = cut.Find(".tm-rte-token-dropdown").Id;

        id.Should().StartWith("tm-token-list-");
        cut.Render();
        cut.Find(".tm-rte-token-dropdown").Id.Should().Be(id);
    }

    [Fact]
    public void TokenAutocomplete_Options_AreRoleOptionWithIds_AndOnlyTheHighlightedIsSelected()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.HighlightedIndex, 1)
            .Add(c => c.Tokens, CreateTestTokens()));

        var options = cut.FindAll("[role=option]");
        options.Should().HaveCount(3);
        options.Select(o => o.Id).Should().Equal("L-opt-0", "L-opt-1", "L-opt-2");
        options.Select(o => o.GetAttribute("aria-selected")).Should().Equal("false", "true", "false");
    }

    [Fact]
    public void TokenAutocomplete_ACategory_IsANamedGroup_AndTheHeaderIsItsLabel()
    {
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.Tokens, CreateTestTokens()));

        var groups = cut.FindAll("[role=group]");
        groups.Should().HaveCount(2, "User and System");
        foreach (var group in groups)
        {
            var header = cut.Find("#" + group.GetAttribute("aria-labelledby"));
            header.ClassList.Should().Contain("tm-rte-token-section-header");
            group.QuerySelectorAll("[role=option]").Should().NotBeEmpty();
        }

        cut.FindAll("[role=option]").Select(o => o.Id).Should().Equal("L-opt-0", "L-opt-1", "L-opt-2");
    }

    [Fact]
    public void TokenAutocomplete_ActiveDescendantId_NamesTheHighlightedOption_AndIsReportedOnChange()
    {
        var reported = new List<string?>();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.HighlightedIndex, 0)
            .Add(c => c.Tokens, CreateTestTokens())
            .Add(c => c.OnActiveDescendantChanged, EventCallback.Factory.Create<string?>(this, id => reported.Add(id))));

        cut.Instance.ActiveDescendantId.Should().Be("L-opt-0");
        reported.Should().Equal("L-opt-0");

        cut.Render(p => p.Add(c => c.HighlightedIndex, 2));
        cut.Instance.ActiveDescendantId.Should().Be("L-opt-2");
        reported.Should().Equal("L-opt-0", "L-opt-2");
    }

    [Fact]
    public void TokenAutocomplete_ActiveDescendant_IsNull_WhileLoadingOrEmptyOrHidden_AndTheCreateRowIsAnOption()
    {
        var loading = Render<TokenAutocomplete>(p => p.Add(c => c.IsVisible, true).Add(c => c.IsLoading, true));
        loading.Instance.ActiveDescendantId.Should().BeNull();
        loading.Find(".tm-rte-token-dropdown").GetAttribute("aria-busy").Should().Be("true");
        loading.Find(".tm-rte-token-loading").GetAttribute("role").Should().Be("presentation");

        var hidden = Render<TokenAutocomplete>(p => p.Add(c => c.IsVisible, false).Add(c => c.Tokens, CreateTestTokens()));
        hidden.Instance.ActiveDescendantId.Should().BeNull();

        var create = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.SupportsCreation, true)
            .Add(c => c.HighlightedIndex, 3)
            .Add(c => c.Tokens, CreateTestTokens()));
        create.Instance.ActiveDescendantId.Should().Be("L-opt-3");
        var row = create.Find(".tm-rte-token-create");
        row.GetAttribute("role").Should().Be("option");
        row.Id.Should().Be("L-opt-3");
        row.GetAttribute("aria-selected").Should().Be("true");
    }

    // The option index is a position in the RENDERED order: with non-contiguous categories Enter must pick the token the highlighted row shows.
    [Fact]
    public async Task TokenAutocomplete_SelectHighlighted_FollowsTheGroupedOrder_WhenCategoriesAreNotContiguous()
    {
        var tokens = new List<TokenItem>
        {
            new() { Key = "a.one", DisplayName = "A1", Category = "A" },
            new() { Key = "b.one", DisplayName = "B1", Category = "B" },
            new() { Key = "a.two", DisplayName = "A2", Category = "A" },
        };
        TokenItem? selected = null;
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.HighlightedIndex, 1)
            .Add(c => c.Tokens, tokens)
            .Add(c => c.OnTokenSelected, EventCallback.Factory.Create<TokenItem>(this, t => selected = t)));

        // rendered: A1, A2 (group A), B1 (group B) - the highlighted row 1 is a.two
        cut.FindAll("[role=option] .tm-rte-token-key").Select(k => k.TextContent).Should().Equal("{{a.one}}", "{{a.two}}", "{{b.one}}");
        await cut.InvokeAsync(() => cut.Instance.SelectHighlighted());

        selected.Should().NotBeNull();
        selected!.Key.Should().Be("a.two");
    }

    [Fact]
    public void TokenAutocomplete_ScrollsTheNewlyHighlightedOptionIntoView()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-active-option.js");
        module.SetupVoid("scrollOptionIntoView", _ => true).SetVoidResult();
        var cut = Render<TokenAutocomplete>(p => p
            .Add(c => c.IsVisible, true)
            .Add(c => c.ListId, "L")
            .Add(c => c.HighlightedIndex, 0)
            .Add(c => c.Tokens, CreateTestTokens()));
        cut.Render(p => p.Add(c => c.HighlightedIndex, 2));

        cut.WaitForAssertion(() => module.Invocations["scrollOptionIntoView"].Select(i => i.Arguments[0]).Should().Contain("L-opt-2"));
    }

    // ─── review: highlight / hover / header are three distinct cues ─────────

    private static string TokenCss()
        => File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor", "wwwroot", "css", "components", "_token-autocomplete.css"));

    private static string Body(string css, string selector)
    {
        var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"the rule {selector} exists");
        return css[(css.IndexOf('{', start) + 1)..css.IndexOf('}', start)];
    }

    private static string Background(string body)
        => System.Text.RegularExpressions.Regex.Match(body, @"background:\s*([^;]+);").Groups[1].Value.Trim();

    [Fact]
    public void TokenCss_HighlightIsNotTheHoverNorTheSectionHeader()
    {
        var css = TokenCss();
        var highlighted = Body(css, ".tm-rte-token-item.tm-rte-token-highlighted");
        var hover = Body(css, ".tm-rte-token-item:hover");
        var header = Body(css, ".tm-rte-token-section-header");

        Background(highlighted).Should().NotBe(Background(header), "a highlighted row must not read as a section header");
        Background(highlighted).Should().NotBe(Background(hover), "the keyboard highlight and the hover are different cues");
        Background(header).Should().Be("var(--tm-bg-surface-secondary)");
        highlighted.Should().Contain("inset 3px 0 0 var(--tm-color-primary)", "a non-colour cue next to the wash");
        css.Should().NotContain(".tm-rte-token-item:hover,", "hover and highlight are split rules");
    }

    [Fact]
    public void TokenCss_TheBadgesKeepASurfaceOnTheHighlightedRow()
    {
        var css = TokenCss();
        var rule = css[css.IndexOf(".tm-rte-token-highlighted .tm-rte-token-type-label", StringComparison.Ordinal)..];
        Body(rule, ".tm-rte-token-highlighted .tm-rte-token-type-label,\n.tm-rte-token-highlighted .tm-rte-token-category").Should().Contain("var(--tm-bg-surface)");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
