using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Wireframe;
using Tempo.Blazor.Components.Wireframe.Models;
using Tempo.Blazor.Tests.Localization;
using Xunit;

namespace Tempo.Blazor.Tests.Wireframe;

/// <summary>
/// Plan 146c7e1b phase 36 (decision WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST): the horizontal page tabs follow the WAI-ARIA tabs
/// pattern. The <c>role="tablist"</c> owns ONLY <c>role="tab"</c> buttons (axe <c>aria-required-children</c>); nothing interactive sits
/// inside a tab (axe <c>nested-interactive</c>): the per-tab X is a decorative <c>aria-hidden</c> span, the keyboard / screen-reader
/// action is the group AFTER the tablist. Roving tabindex, Arrow / Home / End, F2, Delete, Alt+Arrow, the tabpanel wiring, focus
/// hand-over and the frozen <c>data-testid</c>s are part of the contract.
/// </summary>
public class TmWireframeEditorPageTabsStructureTests : LocalizationTestBase
{
    private static WireframeDocument NewDocument(int pages = 2, bool withElements = false)
    {
        var doc = new WireframeDocument { Title = "Test", Width = 1200, Height = 800 };
        doc.Pages.Clear();
        var names = new[] { "Home", "Pricing", "About" };
        for (var i = 0; i < pages; i++)
        {
            var page = new WireframePage { Id = $"p{i + 1}", Name = names[i], Width = 1200, Height = 800 };
            if (withElements)
            {
                page.Elements.Add(new WireframeElement { Id = $"e{i + 1}", Type = "TmButton" });
            }

            doc.Pages.Add(page);
        }

        doc.ActivePageId = "p1";
        return doc;
    }

    private int _documentChanged;

    private IRenderedComponent<TmWireframeEditor> RenderEditor(WireframeDocument? doc = null, bool readOnly = false)
    {
        Services.AddSingleton(new WireframeComponentRegistry());
        return Render<TmWireframeEditor>(p =>
        {
            p.Add(c => c.Document, doc ?? NewDocument());
            p.Add(c => c.LayoutMode, TmLayoutMode.Desktop);
            p.Add(c => c.DocumentChanged, EventCallback.Factory.Create<WireframeDocument>(this, _ => _documentChanged++));
            if (readOnly) p.Add(c => c.ReadOnly, true);
        });
    }

    private static IElement Tab(IRenderedComponent<TmWireframeEditor> cut, string pageId)
        => cut.Find($"[data-testid='wd-page-tab-{pageId}']");

    private static void Press(IElement element, string key, bool alt = false)
        => element.KeyDown(new KeyboardEventArgs { Key = key, AltKey = alt });

    private static string[] TabOrder(IRenderedComponent<TmWireframeEditor> cut)
        => cut.FindAll(".tm-wd-editor__page-tabs > [role='tab']").Select(t => t.GetAttribute("data-testid")!.Replace("wd-page-tab-", "")).ToArray();

    // ── Structure ──────────────────────────────────────────────────────────────

    [Fact]
    public void Tablist_OwnsOnlyTabButtons()
    {
        var cut = RenderEditor();

        var tablist = cut.Find(".tm-wd-editor__page-tabs");
        tablist.GetAttribute("role").Should().Be("tablist");
        tablist.Children.Should().HaveCount(2);
        tablist.Children.Should().OnlyContain(c => c.GetAttribute("role") == "tab" && c.TagName == "BUTTON",
            "every direct child of the tablist is a role=tab button (aria-required-children)");
        tablist.QuerySelectorAll("button:not([role='tab']), input, select, a[href]").Should().BeEmpty("no control lives inside the tablist");
    }

    [Fact]
    public void Tab_ContainsNoInteractiveChild_TheTabXIsADecorativeSpan()
    {
        var cut = RenderEditor();

        cut.FindAll("[role='tab'] button, [role='tab'] input, [role='tab'] a, [role='tab'] select, [role='tab'] [tabindex], [role='tab'] [role='button']")
            .Should().BeEmpty("a tab never contains another interactive control (nested-interactive)");
        var xs = cut.FindAll(".tm-wd-editor__page-tab-close");
        xs.Should().HaveCount(2, "one decorative X per tab while there is more than one page");
        xs.Should().OnlyContain(x => x.TagName == "SPAN" && x.GetAttribute("aria-hidden") == "true" && x.Closest("[role='tab']") != null);
        xs.Select(x => x.GetAttribute("title")).Should().Equal(new[] { "Delete page \"Home\"", "Delete page \"Pricing\"" },
            "the X is a pointer shortcut of Delete: the tooltip names the page it deletes");
    }

    [Fact]
    public void ActionsGroup_IsASiblingAfterTheTablist_NamedAndDescribedByTheActivePage()
    {
        var cut = RenderEditor();

        var bar = cut.Find(".tm-wd-editor__page-bar");
        var actions = bar.QuerySelector(".tm-wd-editor__page-actions")!;
        actions.Closest("[role='tablist']").Should().BeNull();
        actions.GetAttribute("role").Should().Be("group");
        actions.GetAttribute("aria-label").Should().Be("Actions for Home");
        actions.HasAttribute("aria-describedby").Should().BeFalse("the group name already carries the page; a description would read it twice");
        bar.Children.Select(c => c.ClassName!).ToList().FindIndex(n => n.Contains("page-actions"))
            .Should().BeGreaterThan(bar.Children.Select(c => c.ClassName!).ToList().FindIndex(n => n.Contains("page-tabs")));

        actions.QuerySelector(".tm-wd-editor__page-tab-add")!.GetAttribute("aria-label").Should().Be("Add page");
        var dup = actions.QuerySelector(".tm-wd-editor__page-tab-dup")!;
        dup.GetAttribute("aria-label").Should().Be("Duplicate page");
        dup.TextContent.Trim().Should().BeEmpty("Duplicate is an icon button, not the abbreviation \"Dup\"");

        Tab(cut, "p2").Click();
        cut.Find(".tm-wd-editor__page-actions").GetAttribute("aria-label").Should().Be("Actions for Pricing");
        cut.Find(".tm-wd-editor__page-actions").HasAttribute("aria-describedby").Should().BeFalse();
        var del = cut.Find(".tm-wd-editor__page-close");
        del.GetAttribute("aria-label").Should().Be("Delete page \"Pricing\"");
        del.GetAttribute("title").Should().Be("Delete page \"Pricing\"");
    }

    [Fact]
    public void FrozenTestIds_AreOnTheTabButtons_AndTheDeleteButtonKeepsItsOwnClass()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").TagName.Should().Be("BUTTON");
        Tab(cut, "p2").GetAttribute("role").Should().Be("tab");
        cut.FindAll(".tm-wd-editor__page-actions .tm-wd-editor__page-tab-close").Should().BeEmpty(
            "the group button is .tm-wd-editor__page-close; .tm-wd-editor__page-tab-close stays the per-tab X");
    }

    [Fact]
    public void RovingTabindex_OnlyTheActiveTabIsATabStop()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").GetAttribute("tabindex").Should().Be("0");
        Tab(cut, "p2").GetAttribute("tabindex").Should().Be("-1");

        Tab(cut, "p2").Click();

        Tab(cut, "p1").GetAttribute("tabindex").Should().Be("-1");
        Tab(cut, "p2").GetAttribute("tabindex").Should().Be("0");
    }

    // ── Tabpanel wiring (per-instance ids) ─────────────────────────────────────

    [Fact]
    public void Tabs_ControlTheCanvasAreaTabpanel_WhichTheActiveTabNames()
    {
        var cut = RenderEditor();

        var panelId = Tab(cut, "p1").GetAttribute("aria-controls");
        panelId.Should().NotBeNullOrWhiteSpace();
        Tab(cut, "p2").GetAttribute("aria-controls").Should().Be(panelId);
        var panel = cut.Find($"#{panelId}");
        panel.GetAttribute("role").Should().Be("tabpanel");
        panel.ClassList.Should().Contain("tm-wd-editor__canvas-area");
        panel.GetAttribute("aria-labelledby").Should().Be(Tab(cut, "p1").Id);

        Tab(cut, "p2").Click();
        cut.Find($"#{panelId}").GetAttribute("aria-labelledby").Should().Be(Tab(cut, "p2").Id);
    }

    [Fact]
    public void TwoEditors_NeverShareATabOrTabpanelId()
    {
        Services.AddSingleton(new WireframeComponentRegistry());
        var a = Render<TmWireframeEditor>(p => p.Add(c => c.Document, NewDocument()).Add(c => c.LayoutMode, TmLayoutMode.Desktop));
        var b = Render<TmWireframeEditor>(p => p.Add(c => c.Document, NewDocument()).Add(c => c.LayoutMode, TmLayoutMode.Desktop));

        var idsA = a.FindAll("[role='tab'][id], [role='tabpanel'][id]").Select(e => e.Id!).ToList();
        var idsB = b.FindAll("[role='tab'][id], [role='tabpanel'][id]").Select(e => e.Id!).ToList();
        idsA.Should().NotBeEmpty();
        idsA.Intersect(idsB).Should().BeEmpty();
    }

    [Fact]
    public void WithoutPageTabs_NoTabpanelRoleIsRendered()
    {
        Services.AddSingleton(new WireframeComponentRegistry());
        var cut = Render<TmWireframeEditor>(p => p.Add(c => c.Document, NewDocument()).Add(c => c.LayoutMode, TmLayoutMode.Desktop));
        cut.Find(".tm-wd-editor__canvas-area").GetAttribute("role").Should().Be("tabpanel");

        var panelMode = Render<TmWireframeEditor>(p => p
            .Add(c => c.Document, NewDocument())
            .Add(c => c.LayoutMode, TmLayoutMode.Desktop)
            .Add(c => c.PageNavigation, WireframePageNavigation.Panel));
        panelMode.Find(".tm-wd-editor__canvas-area").HasAttribute("role").Should().BeFalse("no tabs -> nothing to be a tabpanel of");
        panelMode.Find(".tm-wd-editor__canvas-area").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    // ── Arrow keys ─────────────────────────────────────────────────────────────

    [Fact]
    public void ArrowKeys_MoveAndActivate_WithWrapAround()
    {
        var cut = RenderEditor(NewDocument(3));

        Press(Tab(cut, "p1"), "ArrowRight");
        Tab(cut, "p2").GetAttribute("aria-selected").Should().Be("true");
        Press(Tab(cut, "p2"), "ArrowRight");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true");
        Press(Tab(cut, "p3"), "ArrowRight");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "ArrowRight on the last tab wraps to the first");
        Press(Tab(cut, "p1"), "ArrowLeft");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true", "ArrowLeft on the first tab wraps to the last");
    }

    [Fact]
    public void HomeAndEnd_JumpToTheFirstAndLastTab()
    {
        var cut = RenderEditor(NewDocument(3));
        Tab(cut, "p2").Click();

        Press(Tab(cut, "p2"), "End");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true");
        Press(Tab(cut, "p3"), "Home");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true");
    }

    // ── Delete ─────────────────────────────────────────────────────────────────

    [Fact]
    public void DeleteKey_OnAnEmptyPageTab_DeletesItAtOnce_AndFocusesTheNewActivePage()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);
        Tab(cut, "p2").Click();

        Press(Tab(cut, "p2"), "Delete");

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p3");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "the previous neighbour becomes active (as in the Pages panel)");
        FocusedTabId(cut).Should().Be("p1", "the focus is handed to the tab of the page that is active now");
        cut.FindAll("[data-testid='wd-page-tab-p2']").Should().BeEmpty();
    }

    [Fact]
    public void DeleteKey_OnAPageWithElements_AsksFirst_AndCancelKeepsIt()
    {
        var doc = NewDocument(2, withElements: true);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p2"), "Delete");

        cut.Find(".tm-dialog-message").TextContent.Should().Contain("Pricing");
        doc.Pages.Should().HaveCount(2, "nothing is deleted before the confirmation");
        cut.Find(".tm-dialog-btn-cancel").Click();
        doc.Pages.Should().HaveCount(2);
        cut.FindAll(".tm-dialog-message").Should().BeEmpty();

        Press(Tab(cut, "p2"), "Delete");
        cut.Find(".tm-dialog-btn-ok").Click();
        doc.Pages.Select(p => p.Id).Should().Equal("p1");
    }

    [Fact]
    public void DeleteGroupButton_AndTheTabX_GoThroughTheSameDelete()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);
        Tab(cut, "p3").Click();

        cut.Find(".tm-wd-editor__page-close").Click();
        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2");

        Tab(cut, "p2").QuerySelector(".tm-wd-editor__page-tab-close")!.Click();
        doc.Pages.Select(p => p.Id).Should().Equal("p1");
        cut.FindAll(".tm-wd-editor__page-close, .tm-wd-editor__page-tab-close").Should().BeEmpty("the last page cannot be deleted");
    }

    [Fact]
    public void TabX_Click_DoesNotAlsoSwitchToThatTab()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);

        Tab(cut, "p3").QuerySelector(".tm-wd-editor__page-tab-close")!.Click();

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "deleting another page never moves the active page");
    }

    [Fact]
    public void DeleteKey_OnTheLastPage_DoesNothing()
    {
        var doc = NewDocument(1);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p1"), "Delete");

        doc.Pages.Should().HaveCount(1);
    }

    // ── Alt+Arrow reorder ──────────────────────────────────────────────────────

    [Fact]
    public void AltArrow_ReordersThroughThePagesOperation_RaisesDocumentChanged_AndKeepsTheFocus()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);
        _documentChanged = 0;

        Press(Tab(cut, "p1"), "ArrowRight", alt: true);

        doc.Pages.Select(p => p.Id).Should().Equal("p2", "p1", "p3");
        TabOrder(cut).Should().Equal("p2", "p1", "p3");
        _documentChanged.Should().BeGreaterThan(0, "a reorder is a document change");
        FocusedTabId(cut).Should().Be("p1", "the focus stays on the moved tab");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "Alt+Arrow moves, it does not switch pages");

        Press(Tab(cut, "p1"), "ArrowLeft", alt: true);
        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2", "p3");
    }

    [Fact]
    public void AltArrow_AtTheEdges_IsANoOp()
    {
        var doc = NewDocument(2);
        var cut = RenderEditor(doc);
        _documentChanged = 0;

        Press(Tab(cut, "p1"), "ArrowLeft", alt: true);

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2");
        _documentChanged.Should().Be(0);
    }

    [Fact]
    public void Tabs_AdvertiseTheirKeyShortcuts()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").GetAttribute("aria-keyshortcuts").Should().Contain("F2").And.Contain("Delete").And.Contain("Alt+ArrowLeft").And.Contain("Alt+ArrowRight");
    }

    // ── Add / Duplicate hand the focus to the new tab ──────────────────────────

    [Fact]
    public void AddAndDuplicate_Work_AndFocusTheNewTab()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);

        cut.Find(".tm-wd-editor__page-tab-add").Click();
        doc.Pages.Should().HaveCount(3);
        FocusedTabId(cut).Should().Be(doc.Pages[^1].Id);

        cut.Find(".tm-wd-editor__page-tab-dup").Click();
        doc.Pages.Should().HaveCount(4);
        FocusedTabId(cut).Should().Be(doc.Pages[^1].Id);
        cut.FindAll(".tm-wd-editor__page-tabs > [role='tab']").Should().HaveCount(4);
    }

    // ── Rename (F2) ────────────────────────────────────────────────────────────

    [Fact]
    public void F2_ShowsANamedInput_OutsideTheTablist_WithTheCurrentNameAsDraft()
    {
        var cut = RenderEditor();

        Press(Tab(cut, "p1"), "F2");

        var input = cut.Find(".tm-wd-editor__page-tab-input");
        input.GetAttribute("aria-label").Should().Be("Rename page");
        input.GetAttribute("value").Should().Be("Home");
        input.Closest("[role='tablist']").Should().BeNull("the rename field never nests inside the tablist");
        input.HasAttribute("autofocus").Should().BeFalse("the focus is moved by script after the render");
        cut.Find(".tm-wd-editor__page-tabs").QuerySelectorAll("input").Should().BeEmpty();
    }

    [Fact]
    public void Rename_EnterCommitsTheDraft_AndFocusesTheTab()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");
        _documentChanged = 0;

        cut.Find(".tm-wd-editor__page-tab-input").Input("Landing");
        cut.Find(".tm-wd-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        doc.Pages[0].Name.Should().Be("Landing");
        _documentChanged.Should().BeGreaterThan(0);
        cut.FindAll(".tm-wd-editor__page-tab-input").Should().BeEmpty();
        Tab(cut, "p1").TextContent.Trim().Should().Be("Landing");
        FocusedTabId(cut).Should().Be("p1");
    }

    [Fact]
    public void Rename_EscapeDiscardsTheDraft_AndFocusesTheTab()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");

        cut.Find(".tm-wd-editor__page-tab-input").Input("Nope");
        cut.Find(".tm-wd-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        doc.Pages[0].Name.Should().Be("Home");
        cut.FindAll(".tm-wd-editor__page-tab-input").Should().BeEmpty();
        FocusedTabId(cut).Should().Be("p1");
    }

    [Fact]
    public void Rename_BlurCommitsTheDraft_WithoutStealingTheFocusBack()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p2"), "F2");

        cut.Find(".tm-wd-editor__page-tab-input").Input("Prices");
        cut.Find(".tm-wd-editor__page-tab-input").Blur();

        doc.Pages[1].Name.Should().Be("Prices");
        cut.FindAll(".tm-wd-editor__page-tab-input").Should().BeEmpty();
    }

    [Fact]
    public void Rename_ABlankDraftChangesNothing()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");

        cut.Find(".tm-wd-editor__page-tab-input").Input("   ");
        cut.Find(".tm-wd-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        doc.Pages[0].Name.Should().Be("Home");
    }

    [Fact]
    public void DoubleClick_OnATab_StartsTheRename()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").DoubleClick();

        cut.FindAll(".tm-wd-editor__page-tab-input").Should().HaveCount(1);
    }

    // ── Read-only ──────────────────────────────────────────────────────────────

    [Fact]
    public void ReadOnly_RendersNoActionsGroupAndNoTabX_AndKeepsNavigation()
    {
        var cut = RenderEditor(readOnly: true);

        cut.FindAll(".tm-wd-editor__page-actions, .tm-wd-editor__page-tab-close, .tm-wd-editor__page-close").Should().BeEmpty();
        Tab(cut, "p1").HasAttribute("aria-keyshortcuts").Should().BeFalse("a read-only tab advertises no edit shortcut");
        Press(Tab(cut, "p1"), "ArrowRight");
        Tab(cut, "p2").GetAttribute("aria-selected").Should().Be("true");
    }

    [Theory]
    [InlineData("Delete", false)]
    [InlineData("F2", false)]
    [InlineData("ArrowRight", true)]
    [InlineData("ArrowLeft", true)]
    public void ReadOnly_DeleteF2AndAltArrow_DoNothing(string key, bool alt)
    {
        var doc = NewDocument(3, withElements: false);
        var cut = RenderEditor(doc, readOnly: true);
        Tab(cut, "p2").Click();
        _documentChanged = 0;

        Press(Tab(cut, "p2"), key, alt);

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2", "p3");
        cut.FindAll(".tm-wd-editor__page-tab-input").Should().BeEmpty();
        _documentChanged.Should().Be(0);
    }

    // ── Review fixes (phase 42 findings: parity with the DiagramEditor) ───────────────────────────────

    [Fact]
    public void ShortcutsAdvertised_F2Alone_ForASinglePage()
        => Tab(RenderEditor(NewDocument(1)), "p1").GetAttribute("aria-keyshortcuts").Should().Be("F2", "there is nothing to delete or reorder with one page");

    [Fact]
    public void ShortcutsAdvertised_DeleteAndAltArrows_WithMoreThanOnePage()
        => Tab(RenderEditor(NewDocument(2)), "p1").GetAttribute("aria-keyshortcuts").Should().Contain("Delete").And.Contain("Alt+ArrowLeft");

    [Fact]
    public void ReadOnly_TabsAreNotDraggable()
        => Tab(RenderEditor(readOnly: true), "p1").GetAttribute("draggable").Should().Be("false");

    [Fact]
    public void Editable_TabsAreDraggable()
        => Tab(RenderEditor(), "p1").GetAttribute("draggable").Should().Be("true");

    [Fact]
    public void AltArrow_AnnouncesTheNewPosition_InAVisuallyHiddenStatus()
    {
        var cut = RenderEditor(NewDocument(3));
        var status = cut.Find(".tm-wd-editor__page-bar [role='status']");
        status.ClassList.Should().Contain("tm-sr-only");
        status.GetAttribute("aria-live").Should().Be("polite");
        status.TextContent.Trim().Should().BeEmpty();

        Press(Tab(cut, "p1"), "ArrowRight", alt: true);

        cut.Find(".tm-wd-editor__page-bar [role='status']").TextContent.Trim().Should().Be("\"Home\" moved to position 2 of 3");
        status.Closest("[role='tablist']").Should().BeNull();
    }

    [Fact]
    public void Css_TheTabXIsVisibleOnATouchScreenOnlyOnTheActiveTab()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx"))) dir = dir.Parent;
        var css = File.ReadAllText(Path.Combine(dir!.FullName, "src", "Tempo.Blazor.Wireframe", "wwwroot", "css", "components", "_wireframe-editor.css"));

        css.Should().Contain(".tm-wd-editor__page-tab:not(.tm-wd-editor__page-tab--active) .tm-wd-editor__page-tab-close");
        var rule = System.Text.RegularExpressions.Regex.Match(css, @"\.tm-wd-editor__page-tab:not\(\.tm-wd-editor__page-tab--active\) \.tm-wd-editor__page-tab-close\s*\{([^}]*)\}");
        rule.Groups[1].Value.Should().Contain("pointer-events: none");
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>The page id whose tab received the last programmatic focus (the <c>FocusAsync</c> JS call carries its element reference).</summary>
    private string? FocusedTabId(IRenderedComponent<TmWireframeEditor> cut)
    {
        var invocations = JSInterop.Invocations.Where(i => i.Identifier == "Blazor._internal.domWrapper.focus").ToList();
        if (invocations.Count == 0) return null;

        var reference = (ElementReference)invocations[^1].Arguments[0]!;
        // The editor captures every tab button with @ref (page id -> reference): the page whose reference carries the focused id.
        var refs = (Dictionary<string, ElementReference>)typeof(TmWireframeEditor)
            .GetField("_pageTabRefs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(cut.Instance)!;
        return refs.FirstOrDefault(kv => kv.Value.Id == reference.Id).Key;
    }
}
