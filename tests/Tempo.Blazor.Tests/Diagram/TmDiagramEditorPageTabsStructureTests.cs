using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Diagram;
using Tempo.Blazor.Components.Diagram.Models;
using Xunit;

namespace Tempo.Blazor.Tests.Diagram;

/// <summary>
/// Plan 146c7e1b phase 42 (decision WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST, extended to the DiagramEditor): the page tabs follow
/// the WAI-ARIA tabs pattern. The <c>role="tablist"</c> owns ONLY <c>role="tab"</c> buttons (axe <c>aria-required-children</c>);
/// nothing interactive sits inside a tab (axe <c>nested-interactive</c>): the per-tab X is a decorative <c>aria-hidden</c> span, the
/// keyboard / screen-reader actions are the group AFTER the tablist. Roving tabindex, Arrow / Home / End, F2, Delete (with a
/// confirmation for a page with content), Alt+Arrow, the tabpanel wiring, focus hand-over and the read-only rules are part of the contract.
/// </summary>
public class TmDiagramEditorPageTabsStructureTests : DiagramTestBase
{
    private static DiagramDocument NewDocument(int pages = 2, bool withContent = false, int active = 0)
    {
        var doc = new DiagramDocument();
        doc.Pages.Clear();
        var names = new[] { "Home", "Pricing", "About" };
        for (var i = 0; i < pages; i++)
        {
            var page = new DiagramPage { Id = $"p{i + 1}", Name = names[i] };
            if (withContent)
            {
                page.Nodes.Add(new DiagramNode { Id = $"n{i + 1}", StencilId = "rect", X = 10, Y = 10, W = 100, H = 60 });
            }

            doc.Pages.Add(page);
        }

        doc.ActivePageIndex = active;
        return doc;
    }

    private int _documentChanged;

    private IRenderedComponent<TmDiagramEditor> RenderEditor(DiagramDocument? doc = null, bool readOnly = false)
        => Render<TmDiagramEditor>(p =>
        {
            p.Add(c => c.Document, doc ?? NewDocument());
            p.Add(c => c.LayoutMode, TmLayoutMode.Desktop);
            p.Add(c => c.DocumentChanged, EventCallback.Factory.Create<DiagramDocument>(this, _ => _documentChanged++));
            if (readOnly) p.Add(c => c.ReadOnly, true);
        });

    private static IElement Tab(IRenderedComponent<TmDiagramEditor> cut, string pageId)
        => cut.Find($"[data-testid='diagram-page-tab-{pageId}']");

    private static void Press(IElement element, string key, bool alt = false)
        => element.KeyDown(new KeyboardEventArgs { Key = key, AltKey = alt });

    private static string[] TabOrder(IRenderedComponent<TmDiagramEditor> cut)
        => cut.FindAll(".tm-diagram-editor__page-tabs > [role='tab']").Select(t => t.GetAttribute("data-testid")!.Replace("diagram-page-tab-", "")).ToArray();

    private static string ActiveId(DiagramDocument doc) => doc.Pages[doc.ActivePageIndex].Id;

    // ── Structure ──────────────────────────────────────────────────────────────

    [Fact]
    public void Tablist_OwnsOnlyTabButtons()
    {
        var cut = RenderEditor();

        var tablist = cut.Find(".tm-diagram-editor__page-tabs");
        tablist.GetAttribute("role").Should().Be("tablist");
        tablist.GetAttribute("aria-label").Should().Be("Pages");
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
        var xs = cut.FindAll(".tm-diagram-editor__page-tab-close");
        xs.Should().HaveCount(2, "one decorative X per tab while there is more than one page");
        xs.Should().OnlyContain(x => x.TagName == "SPAN" && x.GetAttribute("aria-hidden") == "true" && x.Closest("[role='tab']") != null);
        xs.Select(x => x.GetAttribute("title")).Should().Equal(new[] { "Delete page \"Home\"", "Delete page \"Pricing\"" },
            "the X is a pointer shortcut of Delete: the tooltip names the page it deletes");
        cut.FindAll(".tm-diagram-editor__page-tab-duplicate").Should().ContainSingle("Duplicate lives once, in the actions group");
        cut.FindAll("[role='tab'] .tm-diagram-editor__page-tab-duplicate").Should().BeEmpty();
    }

    [Fact]
    public void ActionsGroup_IsASiblingAfterTheTablist_NamedAndDescribedByTheActivePage()
    {
        var cut = RenderEditor();

        var bar = cut.Find(".tm-diagram-editor__page-bar");
        var actions = bar.QuerySelector(".tm-diagram-editor__page-actions")!;
        actions.Closest("[role='tablist']").Should().BeNull();
        actions.GetAttribute("role").Should().Be("group");
        actions.GetAttribute("aria-label").Should().Be("Actions for Home");
        actions.HasAttribute("aria-describedby").Should().BeFalse("the group name already carries the page; a description would read it twice");
        var classes = bar.Children.Select(c => c.ClassName!).ToList();
        classes.FindIndex(n => n.Contains("page-actions")).Should().BeGreaterThan(classes.FindIndex(n => n.Contains("page-tabs")));

        actions.QuerySelector(".tm-diagram-editor__page-tab-add")!.GetAttribute("aria-label").Should().Be("Add page");
        var dup = actions.QuerySelector(".tm-diagram-editor__page-tab-duplicate")!;
        dup.GetAttribute("aria-label").Should().Be("Duplicate page");
        dup.TextContent.Trim().Should().BeEmpty("Duplicate is an icon button");

        Tab(cut, "p2").Click();
        cut.Find(".tm-diagram-editor__page-actions").GetAttribute("aria-label").Should().Be("Actions for Pricing");
        cut.Find(".tm-diagram-editor__page-actions").HasAttribute("aria-describedby").Should().BeFalse();
        var del = cut.Find(".tm-diagram-editor__page-close");
        del.GetAttribute("aria-label").Should().Be("Delete page \"Pricing\"");
        del.GetAttribute("title").Should().Be("Delete page \"Pricing\"");
    }

    [Fact]
    public void TabButtons_KeepTheirClassesAndCarryTestIds()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").TagName.Should().Be("BUTTON");
        Tab(cut, "p1").ClassList.Should().Contain("tm-diagram-editor__page-tab").And.Contain("tm-diagram-editor__page-tab--active");
        Tab(cut, "p2").ClassList.Should().NotContain("tm-diagram-editor__page-tab--active");
        Tab(cut, "p1").QuerySelector(".tm-diagram-editor__page-tab-name")!.TextContent.Should().Be("Home");
        cut.FindAll(".tm-diagram-editor__page-actions .tm-diagram-editor__page-tab-close").Should().BeEmpty(
            "the group button is .tm-diagram-editor__page-close; .tm-diagram-editor__page-tab-close stays the per-tab X");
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

    [Fact]
    public void AriaSelected_IsAStringInBothStates()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true");
        Tab(cut, "p2").GetAttribute("aria-selected").Should().Be("false");
    }

    [Fact]
    public void ShowPageTabsFalse_RendersNoTablistNoActionsAndNoTabpanelRole()
    {
        var cut = Render<TmDiagramEditor>(p => p
            .Add(c => c.Document, NewDocument())
            .Add(c => c.LayoutMode, TmLayoutMode.Desktop)
            .Add(c => c.ShowPageTabs, false));

        cut.FindAll(".tm-diagram-editor__page-tabs, .tm-diagram-editor__page-bar, .tm-diagram-editor__page-actions").Should().BeEmpty();
        cut.Find(".tm-diagram-editor__canvas-wrap").HasAttribute("role").Should().BeFalse("no page tabs -> the canvas is not a tabpanel");
        cut.Find(".tm-diagram-editor__canvas-wrap").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    // ── Tabpanel wiring (per-instance ids) ─────────────────────────────────────

    [Fact]
    public void Tabs_ControlTheCanvasWrapTabpanel_WhichTheActiveTabNames()
    {
        var cut = RenderEditor();

        var panelId = Tab(cut, "p1").GetAttribute("aria-controls");
        panelId.Should().NotBeNullOrWhiteSpace();
        Tab(cut, "p2").GetAttribute("aria-controls").Should().Be(panelId);
        var panel = cut.Find($"#{panelId}");
        panel.GetAttribute("role").Should().Be("tabpanel");
        panel.ClassList.Should().Contain("tm-diagram-editor__canvas-wrap");
        panel.GetAttribute("aria-labelledby").Should().Be(Tab(cut, "p1").Id);

        Tab(cut, "p2").Click();
        cut.Find($"#{panelId}").GetAttribute("aria-labelledby").Should().Be(Tab(cut, "p2").Id);
    }

    [Fact]
    public void TwoEditors_NeverShareATabOrTabpanelId()
    {
        var a = Render<TmDiagramEditor>(p => p.Add(c => c.Document, NewDocument()).Add(c => c.LayoutMode, TmLayoutMode.Desktop));
        var b = Render<TmDiagramEditor>(p => p.Add(c => c.Document, NewDocument()).Add(c => c.LayoutMode, TmLayoutMode.Desktop));

        // Only the page tabs' own ids (the inspector's TmTabs carries ids of its own).
        var idsA = a.FindAll("[role='tab'][id^='tm-diagram-'], .tm-diagram-editor__canvas-wrap[id]").Select(e => e.Id!).ToList();
        var idsB = b.FindAll("[role='tab'][id^='tm-diagram-'], .tm-diagram-editor__canvas-wrap[id]").Select(e => e.Id!).ToList();
        idsA.Should().NotBeEmpty();
        idsA.Intersect(idsB).Should().BeEmpty();
    }

    // ── Arrow keys ─────────────────────────────────────────────────────────────

    [Fact]
    public void ArrowKeys_MoveAndActivate_WithWrapAround()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p1"), "ArrowRight");
        Tab(cut, "p2").GetAttribute("aria-selected").Should().Be("true");
        FocusedTabId(cut).Should().Be("p2");
        Press(Tab(cut, "p2"), "ArrowRight");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true");
        Press(Tab(cut, "p3"), "ArrowRight");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "ArrowRight on the last tab wraps to the first");
        Press(Tab(cut, "p1"), "ArrowLeft");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true", "ArrowLeft on the first tab wraps to the last");
        ActiveId(doc).Should().Be("p3");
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
        var doc = NewDocument(3, active: 1);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p2"), "Delete");

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p3");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true", "the previous neighbour becomes active (as in the wireframe pages)");
        FocusedTabId(cut).Should().Be("p1", "the focus is handed to the tab of the page that is active now");
        cut.FindAll("[data-testid='diagram-page-tab-p2']").Should().BeEmpty();
    }

    [Fact]
    public void DeletingAPageBeforeTheActiveOne_KeepsTheActivePage()
    {
        var doc = NewDocument(3, active: 2);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p1"), "Delete");

        doc.Pages.Select(p => p.Id).Should().Equal("p2", "p3");
        ActiveId(doc).Should().Be("p3", "deleting another page never moves the active page");
        Tab(cut, "p3").GetAttribute("aria-selected").Should().Be("true");
    }

    [Fact]
    public void DeleteKey_OnAPageWithContent_AsksFirst_AndCancelKeepsIt()
    {
        var doc = NewDocument(2, withContent: true);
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
        var doc = NewDocument(3, active: 2);
        var cut = RenderEditor(doc);

        cut.Find(".tm-diagram-editor__page-close").Click();
        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2");

        Tab(cut, "p2").QuerySelector(".tm-diagram-editor__page-tab-close")!.Click();
        doc.Pages.Select(p => p.Id).Should().Equal("p1");
        cut.FindAll(".tm-diagram-editor__page-close, .tm-diagram-editor__page-tab-close").Should().BeEmpty("the last page cannot be deleted");
    }

    [Fact]
    public void TabX_Click_DoesNotAlsoSwitchToThatTab()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);

        Tab(cut, "p3").QuerySelector(".tm-diagram-editor__page-tab-close")!.Click();

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2");
        ActiveId(doc).Should().Be("p1", "deleting another page never moves the active page");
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
    public void AltArrow_Reorders_RaisesDocumentChanged_KeepsTheFocus_AndTheActivePage()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);
        _documentChanged = 0;

        Press(Tab(cut, "p1"), "ArrowRight", alt: true);

        doc.Pages.Select(p => p.Id).Should().Equal("p2", "p1", "p3");
        TabOrder(cut).Should().Equal("p2", "p1", "p3");
        _documentChanged.Should().BeGreaterThan(0, "a reorder is a document change");
        FocusedTabId(cut).Should().Be("p1", "the focus stays on the moved tab");
        ActiveId(doc).Should().Be("p1", "Alt+Arrow moves, it does not switch pages (the active page follows its own tab)");

        Press(Tab(cut, "p1"), "ArrowLeft", alt: true);
        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2", "p3");
    }

    [Fact]
    public void AltArrow_OnAnInactiveTab_KeepsTheActivePageActive()
    {
        var doc = NewDocument(3);
        var cut = RenderEditor(doc);

        Press(Tab(cut, "p3"), "ArrowLeft", alt: true);

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p3", "p2");
        ActiveId(doc).Should().Be("p1");
        Tab(cut, "p1").GetAttribute("aria-selected").Should().Be("true");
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

        cut.Find(".tm-diagram-editor__page-tab-add").Click();
        doc.Pages.Should().HaveCount(3);
        FocusedTabId(cut).Should().Be(doc.Pages[^1].Id);
        ActiveId(doc).Should().Be(doc.Pages[^1].Id);

        cut.Find(".tm-diagram-editor__page-tab-duplicate").Click();
        doc.Pages.Should().HaveCount(4);
        FocusedTabId(cut).Should().Be(doc.Pages[^1].Id, "the copy is inserted after its source (the last page here) and takes the focus");
        cut.FindAll(".tm-diagram-editor__page-tabs > [role='tab']").Should().HaveCount(4);
    }

    [Fact]
    public void Duplicate_DuplicatesTheActivePage_NotTheTabUnderThePointer()
    {
        var doc = NewDocument(2, active: 1);
        var cut = RenderEditor(doc);

        cut.Find(".tm-diagram-editor__page-tab-duplicate").Click();

        doc.Pages.Select(p => p.Name).Should().Equal("Home", "Pricing", "Pricing (copy)");
        ActiveId(doc).Should().Be(doc.Pages[2].Id);
    }

    // ── Rename (F2) ────────────────────────────────────────────────────────────

    [Fact]
    public void F2_ShowsANamedInput_OutsideTheTablist_WithTheCurrentNameAsDraft()
    {
        var cut = RenderEditor();

        Press(Tab(cut, "p1"), "F2");

        var input = cut.Find(".tm-diagram-editor__page-tab-input");
        input.GetAttribute("aria-label").Should().Be("Rename page");
        input.GetAttribute("value").Should().Be("Home");
        input.Closest("[role='tablist']").Should().BeNull("the rename field never nests inside the tablist");
        input.Closest(".tm-diagram-editor__page-bar").Should().NotBeNull();
        cut.Find(".tm-diagram-editor__page-tabs").QuerySelectorAll("input").Should().BeEmpty();
        Tab(cut, "p1").ClassList.Should().Contain("tm-diagram-editor__page-tab--renaming");
    }

    [Fact]
    public void Rename_EnterCommitsTheDraft_AndFocusesTheTab()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");

        cut.Find(".tm-diagram-editor__page-tab-input").Input("Landing");
        cut.Find(".tm-diagram-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        doc.Pages[0].Name.Should().Be("Landing");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().BeEmpty();
        Tab(cut, "p1").TextContent.Trim().Should().Be("Landing");
        FocusedTabId(cut).Should().Be("p1");
    }

    [Fact]
    public void Rename_EscapeDiscardsTheDraft_AndFocusesTheTab()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");

        cut.Find(".tm-diagram-editor__page-tab-input").Input("Nope");
        cut.Find(".tm-diagram-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        doc.Pages[0].Name.Should().Be("Home");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().BeEmpty();
        FocusedTabId(cut).Should().Be("p1");
    }

    [Fact]
    public void Rename_BlurCommitsTheDraft()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p2"), "F2");

        cut.Find(".tm-diagram-editor__page-tab-input").Input("Prices");
        cut.Find(".tm-diagram-editor__page-tab-input").Blur();

        doc.Pages[1].Name.Should().Be("Prices");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().BeEmpty();
    }

    [Fact]
    public void Rename_ABlankDraftChangesNothing()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p1"), "F2");

        cut.Find(".tm-diagram-editor__page-tab-input").Input("   ");
        cut.Find(".tm-diagram-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        doc.Pages[0].Name.Should().Be("Home");
    }

    [Fact]
    public void DoubleClick_OnATab_StartsTheRename()
    {
        var cut = RenderEditor();

        Tab(cut, "p1").DoubleClick();

        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().HaveCount(1);
    }

    // ── Read-only ──────────────────────────────────────────────────────────────

    [Fact]
    public void ReadOnly_KeepsTheTablistAndNavigation_ButRendersNoActionsGroupAndNoTabX()
    {
        var cut = RenderEditor(readOnly: true);

        cut.Find(".tm-diagram-editor__page-tabs").GetAttribute("role").Should().Be("tablist", "read-only still navigates pages");
        cut.FindAll(".tm-diagram-editor__page-actions, .tm-diagram-editor__page-tab-close, .tm-diagram-editor__page-close, .tm-diagram-editor__page-tab-add, .tm-diagram-editor__page-tab-duplicate")
            .Should().BeEmpty();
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
        var doc = NewDocument(3, active: 1);
        var cut = RenderEditor(doc, readOnly: true);
        _documentChanged = 0;

        Press(Tab(cut, "p2"), key, alt);

        doc.Pages.Select(p => p.Id).Should().Equal("p1", "p2", "p3");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().BeEmpty();
        _documentChanged.Should().Be(0);
    }

    // ── A host never sees the tab keys (the Modeling editor root owns a Delete shortcut) ──────────────

    [Fact]
    public void KeyDown_OnATabAndOnTheRenameField_NeverBubblesToAHostAncestor()
    {
        var hostKeys = new List<string>();
        var doc = NewDocument();
        var cut = Render(builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, e => hostKeys.Add(e.Key)));
            builder.OpenComponent<TmDiagramEditor>(2);
            builder.AddAttribute(3, nameof(TmDiagramEditor.Document), doc);
            builder.AddAttribute(4, nameof(TmDiagramEditor.LayoutMode), TmLayoutMode.Desktop);
            builder.CloseComponent();
            builder.CloseElement();
        });

        cut.Find("[data-testid='diagram-page-tab-p2']").KeyDown(new KeyboardEventArgs { Key = "Delete" });
        cut.Find("[data-testid='diagram-page-tab-p1']").KeyDown(new KeyboardEventArgs { Key = "F2" });
        cut.Find(".tm-diagram-editor__page-tab-input").KeyDown(new KeyboardEventArgs { Key = "Delete" });

        hostKeys.Should().BeEmpty("the page tabs own their keys: a host Delete shortcut must not also act on them");
    }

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
    public void DirtyDot_IsPerPage_FromThatPagesOwnUndoStack_WithAHiddenText()
    {
        var doc = NewDocument();
        var cut = RenderEditor(doc);
        cut.FindAll(".tm-diagram-editor__page-tab-dot").Should().BeEmpty("nothing to undo yet");

        // The public path: the canvas receives the active page's stack as a cascading parameter.
        cut.FindComponent<TmDiagramCanvas>().Instance.CommandStack!
            .Push(new Tempo.Blazor.Components.Diagram.Commands.AddNodeCommand(doc, new DiagramNode { Id = "n9", StencilId = "rect", W = 10, H = 10 }));
        cut.Render();
        Tab(cut, "p1").QuerySelectorAll(".tm-diagram-editor__page-tab-dot").Should().HaveCount(1);

        Tab(cut, "p2").Click();

        Tab(cut, "p1").QuerySelectorAll(".tm-diagram-editor__page-tab-dot").Should().HaveCount(1,
            "page 1 keeps its dot while another page is active: the mark comes from that page's own stack");
        Tab(cut, "p2").QuerySelectorAll(".tm-diagram-editor__page-tab-dot").Should().BeEmpty();
        var dot = Tab(cut, "p1").QuerySelector(".tm-diagram-editor__page-tab-dot")!;
        dot.GetAttribute("aria-hidden").Should().Be("true");
        Tab(cut, "p1").QuerySelector(".tm-sr-only")!.TextContent.Should().Be("Has undoable changes");
    }

    [Fact]
    public void ADocumentSwap_ResetsTheOpenPageTabState()
    {
        var doc = NewDocument(2, withContent: true);
        var cut = RenderEditor(doc);
        Press(Tab(cut, "p2"), "Delete");
        cut.FindAll(".tm-dialog-message").Should().HaveCount(1, "the confirmation is open");
        Press(Tab(cut, "p1"), "F2");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().HaveCount(1);

        cut.Render(p => p.Add(c => c.Document, NewDocument(3)));

        cut.FindAll(".tm-dialog-message").Should().BeEmpty("a confirmation for a page of the old document must not survive the swap");
        cut.FindAll(".tm-diagram-editor__page-tab-input").Should().BeEmpty("a rename of the old document ends with it");
        cut.FindAll(".tm-diagram-editor__page-tabs > [role='tab']").Should().HaveCount(3);
    }

    [Fact]
    public void AltArrow_AnnouncesTheNewPosition_InAVisuallyHiddenStatus()
    {
        var cut = RenderEditor(NewDocument(3));
        var status = cut.Find(".tm-diagram-editor__page-bar [role='status']");
        status.ClassList.Should().Contain("tm-sr-only");
        status.GetAttribute("aria-live").Should().Be("polite");
        status.TextContent.Trim().Should().BeEmpty();

        Press(Tab(cut, "p1"), "ArrowRight", alt: true);

        cut.Find(".tm-diagram-editor__page-bar [role='status']").TextContent.Trim().Should().Be("\"Home\" moved to position 2 of 3");
        status.Closest("[role='tablist']").Should().BeNull();
    }

    // ── CSS semantics (declaration bodies of the selectors the contract protects) ─────────────────────

    private static string Css()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "src", "Tempo.Blazor.DiagramEditor", "wwwroot", "css", "components", "_diagram-editor.css"));
    }

    /// <summary>The declaration body of the FIRST rule whose selector list ends with exactly this selector.</summary>
    private static string Body(string css, string selector)
    {
        var match = System.Text.RegularExpressions.Regex.Match(css, @"(?:^|[\s,}])" + System.Text.RegularExpressions.Regex.Escape(selector) + @"\s*\{([^}]*)\}", System.Text.RegularExpressions.RegexOptions.Multiline);
        match.Success.Should().BeTrue($"a rule for {selector} exists");
        return match.Groups[1].Value;
    }

    [Fact]
    public void Css_TheBarCarriesTheChrome_TheTablistOnlyScrolls()
    {
        var css = Css();

        var bar = Body(css, ".tm-diagram-editor__page-bar");
        bar.Should().Contain("border-bottom").And.Contain("background");
        var tablist = Body(css, ".tm-diagram-editor__page-tabs");
        tablist.Should().Contain("overflow-x: auto");
        tablist.Should().NotContain("border-bottom", "the chrome moved to the bar");
        tablist.Should().NotContain("background");
    }

    [Fact]
    public void Css_TheTabFocusRingIsDrawnInsideTheTab_SoTheScrollingTablistNeverClipsIt()
    {
        var body = Body(Css(), ".tm-diagram-editor__page-tab:focus-visible");

        body.Should().Contain("box-shadow: inset 0 0 0 2px var(--tm-color-primary)", "an inset ring never leaves the tab box");
    }

    [Fact]
    public void Css_TheTabXIsVisibleOnEveryTab_NoHoverReveal()
    {
        var css = Css();
        Body(css, ".tm-diagram-editor__page-tab-close").Should().NotContain("opacity: 0", "the X is on every tab, as in the wireframe editor");
        css.Should().NotContain(".tm-diagram-editor__page-tab:hover .tm-diagram-editor__page-tab-close");
    }

    [Fact]
    public void Css_TheGroupButtonsUseTokens_NoHardcodedPixels()
    {
        var css = Css();
        var body = Body(css, ".tm-diagram-editor__page-tab-add,\n.tm-diagram-editor__page-tab-duplicate,\n.tm-diagram-editor__page-close");
        body.Should().Contain("var(--tm-space-7)").And.NotContain("28px").And.NotContain("font-size").And.NotContain("margin-bottom: 2px");
        Body(css, ".tm-diagram-editor__page-tab").Should().NotContain("gap: 6px").And.Contain("var(--tm-space-1-5)");
    }

    [Fact]
    public void Css_ThePhoneLayoutGrowsTheTargets_WithAMouseToo()
    {
        var css = Css();
        css.Should().Contain("[data-editor-layout='mobile'] .tm-diagram-editor__page-tab-add");
        css.Should().Contain("[data-editor-layout='mobile'] .tm-diagram-editor__page-tab-duplicate");
        css.Should().Contain("[data-editor-layout='mobile'] .tm-diagram-editor__page-close");
        css.Should().Contain("[data-editor-layout='mobile'] .tm-diagram-editor__page-tab {");
    }

    [Fact]
    public void Css_ManyPages_ThinScrollbarAndScrollPadding_AndTheRenameInputDoesNotShrink()
    {
        var css = Css();
        var tablist = Body(css, ".tm-diagram-editor__page-tabs");
        tablist.Should().Contain("scrollbar-width: thin").And.Contain("scroll-padding-inline");
        Body(css, ".tm-diagram-editor__page-tab-input").Should().Contain("flex: none");
    }

    [Fact]
    public void Css_TheFocusRingsKeepTheActiveUnderlineVisible_AndTheInputHasOneRing()
    {
        var css = Css();
        var tab = Body(css, ".tm-diagram-editor__page-tab:focus-visible");
        tab.Should().Contain("box-shadow: inset 0 0 0 2px var(--tm-color-primary)").And.Contain("outline: 2px solid transparent");
        var input = Body(css, ".tm-diagram-editor__page-tab-input:focus-visible");
        input.Should().Contain("box-shadow: var(--tm-focus-ring)").And.Contain("outline: 2px solid transparent");
    }

    [Fact]
    public void Css_OnATouchScreenOnlyTheActiveTabsXAnswersAFinger_WithAHeightOnlyHitArea()
    {
        var css = Css();

        Body(css, ".tm-diagram-editor__page-tab:not(.tm-diagram-editor__page-tab--active) .tm-diagram-editor__page-tab-close")
            .Should().Contain("pointer-events: none");
        var hit = Body(css, ".tm-diagram-editor__page-tab-close::before");
        hit.Should().Contain("inset-block").And.NotContain("inset: ", "a full square would reach over the middle of a short tab");
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>The page id whose tab received the last programmatic focus (the <c>FocusAsync</c> JS call carries its element reference).</summary>
    private string? FocusedTabId(IRenderedComponent<TmDiagramEditor> cut)
    {
        var invocations = JSInterop.Invocations.Where(i => i.Identifier == "Blazor._internal.domWrapper.focus").ToList();
        if (invocations.Count == 0) return null;

        var reference = (ElementReference)invocations[^1].Arguments[0]!;
        var refs = (Dictionary<string, ElementReference>)typeof(TmDiagramEditor)
            .GetField("_pageTabRefs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(cut.Instance)!;
        return refs.FirstOrDefault(kv => kv.Value.Id == reference.Id).Key;
    }
}
