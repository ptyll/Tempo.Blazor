using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using NSubstitute;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.NotionEditor.Page;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.NotionEditor.Interfaces;
using Tempo.Blazor.NotionEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.NotionEditor;

/// <summary>
/// Plan 146c7e1b phase 43 (decision NOTION-SETTINGS-MENU-NO-INPUT-IN-MENU) — the page settings menu keeps
/// only menu roles inside <c>role=menu</c>: "Move to" is no longer a text field + listbox expanded inside the
/// menu but a menu item that opens its OWN <c>role=dialog</c> (named combobox + listbox of options + a status
/// line outside the listbox), Escape returns the focus to the trigger, and the Export / Import format rows keep
/// every glyph in one icon column (ODT included).
/// </summary>
public sealed class TmNotionPhase43Tests : LocalizationTestBase
{
    private static readonly Guid CurrentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid AlphaId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid BetaId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private readonly INotionDataProvider _data = Substitute.For<INotionDataProvider>();

    public TmNotionPhase43Tests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _data.GetChildPagesAsync(Arg.Any<string?>()).Returns(Task.FromResult<IEnumerable<INotionPage>>(new INotionPage[]
        {
            new NotionPage { Id = CurrentId, Title = "Current page" },
            new NotionPage { Id = AlphaId, Title = "Alpha", IconEmoji = "A" },
            new NotionPage { Id = BetaId, Title = "Beta" },
        }));
    }

    // ── Move to is a dialog, not an input inside the menu ───────────────────────────────────

    [Fact]
    public void MoveTo_IsAMenuItemThatPromisesADialog_NotADisclosure()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();

        var item = cut.FindAll("[role='menu'] [role='menuitem']").Single(button => button.TextContent.Contains("Move to"));
        item.GetAttribute("aria-haspopup").Should().Be("dialog");
        item.HasAttribute("aria-expanded").Should().BeFalse(
            "the menu closes when the dialog opens - there is no inline panel whose state the item could carry");
        cut.FindAll("[role='menu'] input, [role='menu'] [role='listbox'], [role='menu'] [role='combobox']")
            .Should().BeEmpty("a form control inside role=menu is an unallowed child");
    }

    [Fact]
    public async Task MoveTo_Click_ClosesTheMenu_AndOpensANamedDialogWithACombobox()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        cut.FindAll("[role='menu']").Should().BeEmpty("the menu is gone while its dialog is up");
        cut.Find(".tm-npsm-trigger").GetAttribute("aria-expanded").Should().Be("false");

        cut.Find(".tm-npsm-moveto").Should().NotBeNull(
            "the Move to class rides the floating-menu body, not the overlay root");
        var dialog = cut.Find(".tm-overlay-panel[role='dialog']");
        dialog.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace("the dialog is named");

        var combobox = dialog.QuerySelector("input[role='combobox']")!;
        combobox.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace("a placeholder is not a name");
        combobox.GetAttribute("aria-autocomplete").Should().Be("list");
        combobox.GetAttribute("aria-expanded").Should().Be("true");

        var listbox = dialog.QuerySelector("[role='listbox']")!;
        listbox.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        listbox.Id.Should().NotBeNullOrEmpty();
        combobox.GetAttribute("aria-controls").Should().Be(listbox.Id);

        var options = listbox.QuerySelectorAll("[role='option']");
        options.Should().HaveCount(2, "the current page is not a move target");
        options.Should().OnlyContain(option => option.TagName == "DIV" && !string.IsNullOrEmpty(option.Id),
            "an option is a named div, never a button (nested-interactive) - ids feed aria-activedescendant");
        options.Select(option => option.GetAttribute("aria-selected")).Should().Equal("true", "false");
        combobox.GetAttribute("aria-activedescendant").Should().Be(options[0].Id);
        listbox.QuerySelectorAll("button").Should().BeEmpty();
    }

    [Fact]
    public async Task MoveTo_Arrows_MoveTheActiveOption_AndEnterMovesThePage()
    {
        INotionPage? updated = null;
        var cut = RenderMenu(page => updated = page);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var combobox = cut.Find(".tm-npsm-moveto input[role='combobox']");
        await combobox.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        var options = cut.FindAll(".tm-npsm-moveto [role='option']");
        cut.Find(".tm-npsm-moveto input[role='combobox']").GetAttribute("aria-activedescendant").Should().Be(options[1].Id);
        options[1].GetAttribute("aria-selected").Should().Be("true");

        await combobox.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.Find(".tm-npsm-moveto input[role='combobox']").GetAttribute("aria-activedescendant").Should().Be(options[0].Id,
            "the active option wraps");

        await cut.Find(".tm-npsm-moveto input[role='combobox']").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowUp" });
        cut.Find(".tm-npsm-moveto input[role='combobox']").GetAttribute("aria-activedescendant").Should().Be(options[1].Id,
            "ArrowUp from the first option wraps to the last (Home/End stay the text caret's)");

        await cut.Find(".tm-npsm-moveto input[role='combobox']").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        await _data.Received(1).MovePageAsync(CurrentId.ToString("D"), BetaId.ToString("D"));
        updated.Should().NotBeNull();
        updated!.ParentId.Should().Be(BetaId);
        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty("a finished move closes the dialog");
    }

    [Fact]
    public async Task MoveTo_ClickingAnOption_MovesThePage()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        await cut.FindAll(".tm-npsm-moveto [role='option']")[0].ClickAsync(new MouseEventArgs());

        await _data.Received(1).MovePageAsync(CurrentId.ToString("D"), AlphaId.ToString("D"));
    }

    [Fact]
    public async Task MoveTo_WithoutResults_ShowsAStatusOutsideTheListbox_AndNoEmptyListbox()
    {
        _data.GetChildPagesAsync(Arg.Any<string?>()).Returns(Task.FromResult<IEnumerable<INotionPage>>(
            new INotionPage[] { new NotionPage { Id = CurrentId, Title = "Current page" } }));
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var dialog = cut.Find(".tm-npsm-moveto");
        dialog.QuerySelectorAll("[role='listbox']").Should().BeEmpty("an empty listbox fails aria-required-children");
        var status = dialog.QuerySelector("[role='status']")!;
        status.TextContent.Should().Contain("No pages found");
        var combobox = dialog.QuerySelector("input[role='combobox']")!;
        combobox.GetAttribute("aria-expanded").Should().Be("false");
        combobox.HasAttribute("aria-controls").Should().BeFalse();
        combobox.HasAttribute("aria-activedescendant").Should().BeFalse();
    }

    [Fact]
    public async Task MoveTo_Escape_ClosesTheDialog_AndReturnsTheFocusToTheTrigger()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        var triggerRef = ((Microsoft.AspNetCore.Components.ElementReference)typeof(TmNotionPageSettingsMenu)
            .GetField("_triggerRef", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(cut.Instance)!).Id;

        await cut.Find(".tm-npsm-moveto input[role='combobox']").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty();
        cut.Find(".tm-npsm-trigger").GetAttribute("aria-expanded").Should().Be("false");
        var focusCalls = JSInterop.Invocations["Blazor._internal.domWrapper.focus"];
        ((Microsoft.AspNetCore.Components.ElementReference)focusCalls[^1].Arguments[0]!).Id.Should().Be(triggerRef,
            "Escape hands the focus back to the trigger that opened the menu - the LAST focus call lands on it");
    }

    [Fact]
    public async Task MoveTo_PhoneSheet_PresentsTheDialogAsTheCoreSheet()
    {
        var cut = RenderMenu(layoutMode: TmLayoutMode.Mobile);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        cut.Find(".tm-overlay-panel-sheet, .tm-modal--sheet").Should().NotBeNull();
        cut.Find(".tm-npsm-moveto [role='combobox']").Should().NotBeNull();
    }

    [Fact]
    public void PhoneSheet_OfTheMenu_HoldsOnlyMenuRoles_TheCloseActionIsAMenuitem()
    {
        var cut = RenderMenu(layoutMode: TmLayoutMode.Mobile);
        cut.Find(".tm-npsm-trigger").Click();

        var menu = cut.Find(".tm-overlay-panel-sheet__content[role='menu']");
        var close = menu.QuerySelector("button.tm-notion-floating-menu__close")!;
        close.GetAttribute("role").Should().Be("menuitem", "a bare button inside role=menu is an unallowed child (axe aria-required-children)");
    }

    [Fact]
    public async Task PhoneSheet_OfTheDialog_KeepsTheCloseButtonPlain()
    {
        var cut = RenderMenu(layoutMode: TmLayoutMode.Mobile);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        cut.Find(".tm-notion-floating-menu__close").HasAttribute("role").Should().BeFalse("inside a dialog a button is just a button");
    }

    [Fact]
    public void MenuRequestedFromChrome_OpensTheMenuWithoutAMoveToDialog()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty("Move to opens only on demand");
    }

    // ── Import / Export ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void ImportExpanded_HoldsOnlyMenuitems_AndTheFileInputLivesOutsideTheMenu()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        cut.FindAll("button[role='menuitem'][aria-expanded]")[1].Click(); // Import

        var group = cut.Find("[data-testid='notion-import-menu']");
        group.GetAttribute("role").Should().Be("group");
        group.QuerySelectorAll("button").Should().HaveCount(3).And.OnlyContain(button => button.GetAttribute("role") == "menuitem");
        cut.FindAll("[role='menu'] input").Should().BeEmpty("the hidden file input is not a menu child");
        cut.FindAll("input[type='file']").Should().HaveCount(1, "the file input still exists for the import trigger");
    }

    [Fact]
    public void ExportAndImport_FormatGlyphs_AreDecorativeCellsOfOneClass()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        cut.FindAll("button[role='menuitem'][aria-expanded]")[0].Click(); // Export

        var rows = cut.FindAll("[data-testid='notion-export-menu'] button.tm-npsm__sub-item");
        rows.Should().HaveCount(5);
        rows.Should().OnlyContain(row => row.QuerySelectorAll(".tm-npsm__sub-icon").Length == 1,
            "every format row has exactly ONE icon cell (the ODT letters used to be a bare span the 14px box could not hold)");
        rows.Select(row => row.QuerySelector(".tm-npsm__sub-icon")!.GetAttribute("aria-hidden")).Should().OnlyContain(value => value == "true");
        rows.Last().QuerySelector(".tm-npsm__sub-icon")!.TextContent.Trim().Should().Be("ODT");
    }

    // ── Fix round: focus return, live regions, stale search, busy state, no eval ─────────────

    private static string TriggerRefId(IRenderedComponent<TmNotionPageSettingsMenu> cut)
        => ((Microsoft.AspNetCore.Components.ElementReference)typeof(TmNotionPageSettingsMenu)
            .GetField("_triggerRef", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(cut.Instance)!).Id;

    private List<string> FocusIds()
        => JSInterop.Invocations.Where(invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus")
            .Select(invocation => ((Microsoft.AspNetCore.Components.ElementReference)invocation.Arguments[0]!).Id)
            .ToList();

    private string? LastFocusedSince(int mark) => FocusIds().Skip(mark).LastOrDefault();

    private static Task DismissMoveToAsync(IRenderedComponent<TmNotionPageSettingsMenu> cut, string reason)
    {
        var panel = cut.FindComponents<Tempo.Blazor.Components.Overlay.TmOverlayPanel>()
            .Single(candidate => candidate.Instance.Role == "dialog");
        return panel.InvokeAsync(() => panel.Instance.NotifyDismissedAsync(reason));
    }

    [Fact]
    public async Task MoveTo_OutsideDismissal_DoesNotMoveTheFocusToTheTrigger()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        var triggerId = TriggerRefId(cut);
        var mark = FocusIds().Count;

        await DismissMoveToAsync(cut, "outside");

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty();
        LastFocusedSince(mark).Should().NotBe(triggerId, "an outside press aimed at something else - pulling the focus back would undo that click");
    }

    [Fact]
    public async Task MoveTo_OverlayEscape_ReturnsTheFocusToTheTrigger()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        var triggerId = TriggerRefId(cut);
        var mark = FocusIds().Count;

        await DismissMoveToAsync(cut, "escape");

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty();
        LastFocusedSince(mark).Should().Be(triggerId);
    }

    [Fact]
    public async Task MoveTo_FinishedMove_ReturnsTheFocusToTheTrigger()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        var triggerId = TriggerRefId(cut);
        var mark = FocusIds().Count;

        await cut.FindAll(".tm-npsm-moveto [role='option']")[0].ClickAsync(new MouseEventArgs());

        LastFocusedSince(mark).Should().Be(triggerId);
    }

    [Fact]
    public async Task MoveTo_PhoneSheet_CloseButton_ReturnsTheFocusToTheTrigger()
    {
        var cut = RenderMenu(layoutMode: TmLayoutMode.Mobile);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        var triggerId = TriggerRefId(cut);
        var mark = FocusIds().Count;

        await cut.Find(".tm-overlay-panel-sheet__content .tm-notion-floating-menu__close").ClickAsync(new MouseEventArgs());

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty();
        LastFocusedSince(mark).Should().Be(triggerId, "a phone sheet has no outside press - closing it hands the focus back");
    }

    [Fact]
    public async Task MoveTo_PhoneSheet_IsANamedDialog_WithASingleCloseAndNoDone()
    {
        var cut = RenderMenu(layoutMode: TmLayoutMode.Mobile);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var sheet = cut.Find(".tm-overlay-panel-sheet");
        sheet.GetAttribute("role").Should().Be("dialog");
        (sheet.GetAttribute("aria-label") ?? cut.Find("#" + sheet.GetAttribute("aria-labelledby")).TextContent).Trim()
            .Should().Be("Move page to", "the sheet dialog carries the name the desktop popover does");
        cut.FindAll(".tm-overlay-panel-sheet__done").Should().BeEmpty("one confirmation only - the Close button");
        cut.FindAll(".tm-notion-floating-menu__close").Should().ContainSingle();
    }

    [Fact]
    public async Task MoveTo_Options_HighlightOnPointerEnter_AndKeepTheInputFocusedOnMouseDown()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var options = cut.FindAll(".tm-npsm-moveto [role='option']");
        await options[1].TriggerEventAsync("onpointerenter", new PointerEventArgs());
        cut.Find(".tm-npsm-moveto input[role='combobox']").GetAttribute("aria-activedescendant")
            .Should().Be(cut.FindAll(".tm-npsm-moveto [role='option']")[1].Id);

        cut.Markup.Should().Contain("onpointerenter");
        cut.Find(".tm-npsm__moveto-list").OuterHtml.Should().NotContain("onpointermove",
            "pointermove fires on every pixel and re-renders the list");
        cut.Find(".tm-npsm__moveto-list").Attributes.Select(attribute => attribute.Name).Should()
            .Contain(name => name.Contains("onmousedown") && name.Contains("preventdefault"),
                "mousedown on the list is cancelled so the combobox keeps the focus");
    }

    [Fact]
    public async Task MoveTo_LiveRegions_ArePersistent_AndTheStatusCountsTheResults()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var status = cut.Find(".tm-npsm-moveto [role='status']");
        status.ClassList.Should().Contain("tm-sr-only", "with options on screen the status is a spoken count only");
        status.TextContent.Should().Contain("2");
        cut.Find(".tm-npsm-moveto [role='alert']").TextContent.Trim().Should().BeEmpty(
            "the alert container exists BEFORE an error so the first message is announced");
    }

    [Fact]
    public async Task MoveTo_FailedMove_ReportsInThePersistentAlert_AndReopeningClearsIt()
    {
        _data.MovePageAsync(Arg.Any<string>(), Arg.Any<string?>()).Returns(Task.FromException(new InvalidOperationException("boom")));
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        await cut.FindAll(".tm-npsm-moveto [role='option']")[0].ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => cut.Find(".tm-npsm-moveto [role='alert']").TextContent.Should().NotBeNullOrWhiteSpace());
        await DismissMoveToAsync(cut, "escape");

        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);
        cut.Find(".tm-npsm-moveto [role='alert']").TextContent.Trim().Should().BeEmpty("the previous error does not leak into the next dialog");
    }

    [Fact]
    public async Task MoveTo_WhileMoving_TheListIsBusy_AndTheOptionsAreDisabled()
    {
        var gate = new TaskCompletionSource();
        _data.MovePageAsync(Arg.Any<string>(), Arg.Any<string?>()).Returns(_ => gate.Task);
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        var click = cut.FindAll(".tm-npsm-moveto [role='option']")[0].ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            var list = cut.Find(".tm-npsm__moveto-list");
            list.GetAttribute("aria-busy").Should().Be("true");
            cut.FindAll(".tm-npsm-moveto [role='option']").Should().OnlyContain(option =>
                option.GetAttribute("aria-disabled") == "true" && option.ClassList.Contains("tm-npsm__moveto-page--disabled"));
        });

        gate.SetResult();
        await click;
    }

    [Fact]
    public async Task MoveTo_AnOutOfOrderSearchReply_NeverOverwritesTheNewerOne()
    {
        var search = Substitute.For<INotionSearchProvider>();
        var first = new TaskCompletionSource<IEnumerable<INotionPage>>();
        var second = new TaskCompletionSource<IEnumerable<INotionPage>>();
        search.SearchPagesAsync(string.Empty, Arg.Any<NotionSearchFilter?>())
            .Returns(Task.FromResult<IEnumerable<INotionPage>>([new NotionPage { Id = AlphaId, Title = "Alpha" }]));
        search.SearchPagesAsync("a", Arg.Any<NotionSearchFilter?>()).Returns(_ => first.Task);
        search.SearchPagesAsync("ab", Arg.Any<NotionSearchFilter?>()).Returns(_ => second.Task);
        var cut = RenderMenu(search: search);
        cut.Find(".tm-npsm-trigger").Click();
        await ClickMoveToAsync(cut);

        // The input handler awaits its own debounce AND the search, so the events are started, not awaited.
        var typingA = cut.Find(".tm-npsm-moveto input[role='combobox']").InputAsync(new ChangeEventArgs { Value = "a" });
        await WaitForSearchAsync(search, "a");
        var typingAb = cut.Find(".tm-npsm-moveto input[role='combobox']").InputAsync(new ChangeEventArgs { Value = "ab" });
        await WaitForSearchAsync(search, "ab");

        second.SetResult([new NotionPage { Id = BetaId, Title = "Beta (ab)" }]);
        cut.WaitForAssertion(() => cut.Find(".tm-npsm-moveto [role='listbox']").TextContent.Should().Contain("Beta (ab)"));
        first.SetResult([new NotionPage { Id = AlphaId, Title = "Alpha (a, late)" }]);
        await Task.WhenAll(typingA, typingAb);

        cut.Find(".tm-npsm-moveto [role='listbox']").TextContent.Should().Contain("Beta (ab)").And.NotContain("late",
            "the reply of the OLDER query arrived last and must be dropped");
    }

    [Fact]
    public async Task MoveTo_ClosingTheDialog_DropsAPendingSearchReply()
    {
        var search = Substitute.For<INotionSearchProvider>();
        var gate = new TaskCompletionSource<IEnumerable<INotionPage>>();
        search.SearchPagesAsync(string.Empty, Arg.Any<NotionSearchFilter?>()).Returns(_ => gate.Task);
        var cut = RenderMenu(search: search);
        cut.Find(".tm-npsm-trigger").Click();
        var item = cut.FindAll("[role='menu'] [role='menuitem']").Single(button => button.TextContent.Contains("Move to"));
        var opening = item.ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => cut.Find(".tm-npsm-moveto"));

        await DismissMoveToAsync(cut, "escape");
        gate.SetResult([new NotionPage { Id = AlphaId, Title = "Late" }]);
        await opening;

        cut.FindAll(".tm-npsm-moveto").Should().BeEmpty();
        cut.Find(".tm-npsm-trigger").Click();
        cut.FindAll("[role='menu'] [role='menuitem']").Single(button => button.TextContent.Contains("Move to"));
        cut.Markup.Should().NotContain("Late");
    }

    // ── Import: the named helper, never eval ────────────────────────────────────────────────

    [Fact]
    public void Import_FormatItem_OpensTheFileChooserThroughTheNamedHelper_AndNeverEval()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        cut.FindAll("button[role='menuitem'][aria-expanded]")[1].Click(); // Import

        cut.Find("[data-testid='notion-import-word']").Click();

        JSInterop.Invocations.Where(invocation => invocation.Identifier == "tmNotionEditor.clickElement").Should().ContainSingle();
        JSInterop.Invocations.Select(invocation => invocation.Identifier).Should().NotContain("eval");
    }

    [Fact]
    public void NotionEditorPackage_NeverCallsEval_OrBuildsAFunctionFromAString()
    {
        var root = Path.Combine(Tempo.Blazor.Tests.Theme.ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.NotionEditor");
        var offenders = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}__tests__{Path.DirectorySeparatorChar}")
                && (path.EndsWith(".razor") || path.EndsWith(".cs") || path.EndsWith(".js") || path.EndsWith(".mjs")))
            .Where(path => System.Text.RegularExpressions.Regex.IsMatch(
                System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(path), @"//[^\n]*|/\*.*?\*/", string.Empty, System.Text.RegularExpressions.RegexOptions.Singleline),
                "\"eval\"|\\beval\\s*\\(|new\\s+Function\\s*\\("))
            .Select(path => Path.GetRelativePath(root, path))
            .ToList();

        offenders.Should().BeEmpty("a CSP without unsafe-eval must keep the Notion package working (the file chooser uses tmNotionEditor.clickElement)");
    }

    // ── Include subpages sits in the icon cell ──────────────────────────────────────────────

    [Fact]
    public void ExportIncludeSubpages_Checkbox_SitsInTheSameIconCellAsTheFormatGlyphs()
    {
        var cut = RenderMenu();
        cut.Find(".tm-npsm-trigger").Click();
        cut.FindAll("button[role='menuitem'][aria-expanded]")[0].Click(); // Export

        var toggle = cut.Find("label.tm-npsm__sub-toggle");
        var cell = toggle.QuerySelector(".tm-npsm__sub-icon")!;
        cell.QuerySelector("input[type='checkbox'][role='menuitemcheckbox']").Should().NotBeNull();
        cell.HasAttribute("aria-hidden").Should().BeFalse("the cell holds the control, it is not a decoration");
    }

    private static async Task WaitForSearchAsync(INotionSearchProvider search, string query)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (search.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(INotionSearchProvider.SearchPagesAsync)
                && Equals(call.GetArguments()[0], query)))
            {
                return;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException($"SearchPagesAsync(\"{query}\") was never called");
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────────────────

    private static async Task ClickMoveToAsync(IRenderedComponent<TmNotionPageSettingsMenu> cut)
    {
        var item = cut.FindAll("[role='menu'] [role='menuitem']").Single(button => button.TextContent.Contains("Move to"));
        await item.ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => cut.Find(".tm-npsm-moveto [role='combobox']"));
    }

    private IRenderedComponent<TmNotionPageSettingsMenu> RenderMenu(
        Action<INotionPage>? onPageUpdated = null, TmLayoutMode layoutMode = TmLayoutMode.Auto, INotionSearchProvider? search = null)
        => Render<TmNotionPageSettingsMenu>(parameters => parameters
            .Add(p => p.Page, new NotionPage { Id = CurrentId, Title = "Current page" })
            .Add(p => p.LayoutMode, layoutMode)
            .Add(p => p.OnPageUpdated, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<INotionPage>(
                this, page => onPageUpdated?.Invoke(page)))
            .AddCascadingValue(new NotionEditorContext
            {
                DataProvider = _data,
                BlockService = Substitute.For<INotionEditorBlockService>(),
                ImportExportProvider = Substitute.For<INotionImportExportProvider>(),
                SearchProvider = search
            }));
}
