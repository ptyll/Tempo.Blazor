using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Abstractions.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 40: the UX cosmetics left from phase 32 - the page layout scroll cue, the opt-in initial focus of the floating panel
/// (decision DE-FLOATING-PANEL-INITIAL-FOCUS) and the single confirmation of a sheet (decision DE-SHEET-SINGLE-CONFIRM).
/// </summary>
public sealed class DocumentEditorPhase40PanelsTests : LocalizationTestBase
{
    private const string PanelModulePath = "./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/floating-panel.mjs";

    private BunitJSModuleInterop SetupPanelModule(bool firstControlFound = true, bool lastInputWasKeyboard = false)
    {
        var module = JSInterop.SetupModule(PanelModulePath);
        module.Setup<bool>("focusFirstControl", _ => true).SetResult(firstControlFound);
        module.Setup<bool>("leavesTheFocusAlone", _ => true).SetResult(lastInputWasKeyboard);
        module.SetupVoid("attachScrollCue", _ => true).SetVoidResult();
        module.SetupVoid("detachScrollCue", _ => true).SetVoidResult();
        return module;
    }

    private static int FrameFocusCount(BunitJSInterop js)
        => js.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

    private IRenderedComponent<TmDocumentFloatingPanel> RenderPanel(Action<ComponentParameterCollectionBuilder<TmDocumentFloatingPanel>>? configure = null, TmLayoutMode mode = TmLayoutMode.Desktop)
        => Render<TmDocumentFloatingPanel>(p =>
        {
            p.Add(x => x.IsOpen, true)
             .Add(x => x.Title, "Panel")
             .Add(x => x.LayoutMode, mode)
             .AddChildContent("<input data-testid=\"first-input\" /><button>Other</button>");
            configure?.Invoke(p);
        });

    // ─── initial focus ───────────────────────────────────────────────────────

    [Fact]
    public void InitialFocus_DefaultsToTheFrame_AndNeverTouchesTheModule()
    {
        var module = SetupPanelModule();

        RenderPanel();

        FrameFocusCount(JSInterop).Should().BeGreaterThanOrEqualTo(1, "the default is the frame, as before");
        module.Invocations.Should().BeEmpty("the module is imported only by a panel that asks for FirstControl or the scroll cue");
    }

    [Fact]
    public void InitialFocus_FirstControl_FocusesTheFirstControlOfTheBody_NotTheFrame()
    {
        var module = SetupPanelModule(firstControlFound: true);

        RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(1);
        module.Invocations.First(i => i.Identifier == "focusFirstControl").Arguments[0].Should().NotBeNull("the body element is what the module searches");
        FrameFocusCount(JSInterop).Should().Be(0, "the control took the focus, so the frame does not");
    }

    [Fact]
    public void InitialFocus_FirstControl_FallsBackToTheFrame_WhenTheBodyHasNoControl()
    {
        SetupPanelModule(firstControlFound: false);

        RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl));

        FrameFocusCount(JSInterop).Should().Be(1, "the keyboard still lands inside the panel");
    }

    [Fact]
    public void InitialFocus_FirstControl_NamesTheControlAsTheInitialFocusOfASheetToo()
    {
        SetupPanelModule();

        var sheet = RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl), TmLayoutMode.Mobile);
        var selector = sheet.FindComponent<Tempo.Blazor.Components.Overlay.TmOverlayPanel>().Instance.SheetInitialFocusSelector;
        selector.Should().Contain(".tm-document-floating-panel__body").And.Contain("input").And.Contain("select");

        var frame = RenderPanel(mode: TmLayoutMode.Mobile);
        frame.FindComponent<Tempo.Blazor.Components.Overlay.TmOverlayPanel>().Instance.SheetInitialFocusSelector.Should().BeNull("the default keeps the core's own sheet focus");
    }

    [Fact]
    public void InitialFocus_FirstControlUnlessKeyboard_OnAPhoneSheet_TakesNoFocusAtAll_TheSheetKeepsItsDefault()
    {
        // The soft keyboard must not open under a field the caret merely arrived at: it resized the viewport and the popover's own resize guard closed it again.
        var module = SetupPanelModule(lastInputWasKeyboard: false);

        var sheet = RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControlUnlessKeyboard), TmLayoutMode.Mobile);

        sheet.FindComponent<Tempo.Blazor.Components.Overlay.TmOverlayPanel>().Instance.SheetInitialFocusSelector.Should().BeNull("no selector: the sheet's default focus stays");
        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(0);
        FrameFocusCount(JSInterop).Should().Be(0);
    }

    [Fact]
    public void InitialFocus_FirstControlUnlessKeyboard_AskedAsAPopover_StillLeavesTheFocusWhenTheEditorSaysPhone()
    {
        // The Auto layout opens the panel as a popover BEFORE the layout probe flips it to a sheet; the module answers from the editor's resolved layout.
        var module = SetupPanelModule(lastInputWasKeyboard: true);

        RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControlUnlessKeyboard), TmLayoutMode.Desktop);

        module.Invocations.Count(i => i.Identifier == "leavesTheFocusAlone").Should().Be(1);
        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(0);
        FrameFocusCount(JSInterop).Should().Be(0);
    }

    [Fact]
    public void TheCSharpFirstControlSelector_IsTheJavaScriptOne_PlusTheBodyScope()
    {
        var js = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "js", "document-editor", "interop", "floating-panel.mjs"));
        var jsSelector = System.Text.RegularExpressions.Regex.Match(js, "FIRST_CONTROL_SELECTOR = '([^']+)'").Groups[1].Value;
        jsSelector.Should().NotBeNullOrEmpty();

        var field = typeof(TmDocumentFloatingPanel).GetField("FirstControlSelector", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        ((string)field.GetRawConstantValue()!).Should().Be($".tm-document-floating-panel__body :is({jsSelector})", "the sheet and the module must agree on the first control");
        jsSelector.Should().Contain(":not([type=\"file\"])");
    }

    [Fact]
    public void ScrollCueAndFirstControl_ShareOneImportOfTheModule()
    {
        SetupPanelModule();

        RenderPanel(p => p.Add(x => x.ScrollCue, true).Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl));

        JSInterop.Invocations.Count(i => i.Identifier == "import" && i.Arguments.Count > 0 && Convert.ToString(i.Arguments[0])!.EndsWith("floating-panel.mjs", StringComparison.Ordinal))
            .Should().Be(1, "single-flight: the cue and the focus move await the same import");
    }

    [Fact]
    public void InitialFocus_IsIgnored_WhenFocusOnOpenIsOff()
    {
        var module = SetupPanelModule();

        RenderPanel(p => p.Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl).Add(x => x.FocusOnOpen, false));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(0);
        FrameFocusCount(JSInterop).Should().Be(0);
    }

    [Fact]
    public void InitialFocus_FirstControl_RunsBeforeOnOpened_SoAHostNoLongerNeedsItsOwnFocusMove()
    {
        SetupPanelModule();
        var order = new List<string>();
        var module = JSInterop.SetupModule(PanelModulePath);
        module.Setup<bool>("focusFirstControl", _ => { order.Add("first-control"); return true; }).SetResult(true);
        module.Setup<bool>("leavesTheFocusAlone", _ => true).SetResult(false);
        module.SetupVoid("attachScrollCue", _ => true).SetVoidResult();
        module.SetupVoid("detachScrollCue", _ => true).SetVoidResult();

        RenderPanel(p => p
            .Add(x => x.InitialFocus, DocumentFloatingInitialFocus.FirstControl)
            .Add(x => x.OnOpened, EventCallback.Factory.Create(this, () => order.Add("opened"))));

        order.Should().Equal("first-control", "opened");
    }

    [Fact]
    public void FieldPopover_FocusesItsFirstControl_WhenOpened()
    {
        var module = SetupPanelModule();
        JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/field-popover-guard.mjs").SetupVoid("watchViewport", _ => true).SetVoidResult();

        Render<TmDocumentFieldPopover>(p => p.Add(x => x.ContentControl, new DocumentFieldPopoverControl
        {
            ControlId = "cc", Kind = DocumentContentControlKind.Date, Title = "Date", DateIso = "2025-04-24",
        }));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(1, "the date input is the first control");
    }

    [Theory]
    [InlineData(DocumentContentControlKind.Date, true)]
    [InlineData(DocumentContentControlKind.DropDown, true)]
    [InlineData(DocumentContentControlKind.ComboBox, true)]
    public void FieldPopover_ALockedControl_LeavesTheFocusWhereItIs(DocumentContentControlKind kind, bool locked)
    {
        var module = SetupPanelModule();
        JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/field-popover-guard.mjs").SetupVoid("watchViewport", _ => true).SetVoidResult();

        Render<TmDocumentFieldPopover>(p => p.Add(x => x.ContentControl, new DocumentFieldPopoverControl
        {
            ControlId = "cc", Kind = kind, Title = "Locked", LockContent = locked,
            Items = [new DocumentContentControlItem { Value = "a", DisplayText = "A" }],
        }));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(0, "every editor is disabled: nothing to focus, and the caret must keep typing");
        FrameFocusCount(JSInterop).Should().Be(0, "a popover opened by the caret never steals the focus without a control to land on");
    }

    [Theory]
    [InlineData(DocumentContentControlKind.DropDown, false, 0)]
    [InlineData(DocumentContentControlKind.ComboBox, false, 1)]
    public void FieldPopover_AControlWithNoItems_HasAnEditorOnlyWhenItKeepsAFreeTextField(DocumentContentControlKind kind, bool locked, int expectedFocusRequests)
    {
        // a drop-down with no item has a disabled select; a combo box still has its (enabled) free-text input
        var module = SetupPanelModule();
        JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/field-popover-guard.mjs").SetupVoid("watchViewport", _ => true).SetVoidResult();

        Render<TmDocumentFieldPopover>(p => p.Add(x => x.ContentControl, new DocumentFieldPopoverControl
        {
            ControlId = "cc", Kind = kind, Title = "Choice", LockContent = locked, Items = [],
        }));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(expectedFocusRequests);
    }

    [Fact]
    public async Task FieldPopover_OnAPhoneSheet_EscapeIsReportedAsEscape_AndTheHostGetsTheFocusRestore()
    {
        SetupPanelModule();
        JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/field-popover-guard.mjs").SetupVoid("watchViewport", _ => true).SetVoidResult();
        var reasons = new List<DocumentFloatingCloseReason>();
        var restored = 0;

        var cut = Render<TmDocumentFieldPopover>(p => p
            .AddCascadingValue(TmLayoutScopes.Viewport, new TmLayoutContext(TmLayoutMode.Auto, TmLayoutMode.Mobile))
            .Add(x => x.ContentControl, new DocumentFieldPopoverControl { ControlId = "cc", Kind = DocumentContentControlKind.Date, Title = "Date" })
            .Add(x => x.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, r => reasons.Add(r)))
            .Add(x => x.OnRestoreFocus, EventCallback.Factory.Create(this, () => restored++)));
        cut.Find(".tm-overlay-panel-sheet").Should().NotBeNull();

        await cut.InvokeAsync(() => cut.FindComponent<Tempo.Blazor.Components.Feedback.TmFocusScope>().Instance.HandleFocusTrapEscapeAsync());

        reasons.Should().Equal(DocumentFloatingCloseReason.Escape);
        restored.Should().Be(1, "the editor puts the keyboard back on the canvas BEFORE the sheet restores its own focus");
    }

    [Fact]
    public void FieldPopover_ATextControlWithNoEditor_LeavesTheFocusWhereItIs()
    {
        var module = SetupPanelModule();
        JSInterop.SetupModule("./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/field-popover-guard.mjs").SetupVoid("watchViewport", _ => true).SetVoidResult();

        Render<TmDocumentFieldPopover>(p => p.Add(x => x.ContentControl, new DocumentFieldPopoverControl
        {
            ControlId = "cc", Kind = DocumentContentControlKind.PlainText, Title = "Text",
        }));

        module.Invocations.Count(i => i.Identifier == "focusFirstControl").Should().Be(0);
        FrameFocusCount(JSInterop).Should().Be(0);
    }

    [Fact]
    public void FieldPopover_NoLongerFocusesInOnOpened_OnlyThePanelDoes()
    {
        var source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "Components", "DocumentEditor", "TmDocumentFieldPopover.razor"));
        source.Should().NotContain("OnOpened=", "the duplicate focus move of the host is gone: the panel owns the initial focus");
        source.Should().Contain("InitialFocus=");
    }

    [Fact]
    public void ThePanelTitle_IsALevel2Heading_SoTheHeadingOrderOfThePageHolds()
    {
        var cut = RenderPanel();

        cut.Find(".tm-document-floating-panel__header h2").TextContent.Should().Be("Panel");
        cut.FindAll(".tm-document-floating-panel__header h3").Should().BeEmpty("a level-3 title under a page whose last heading is an h1 fails axe heading-order");
    }

    [Fact]
    public void ThePaletteGridAndThePageLayoutSections_AreLevel3Headings_UnderThePanelTitle()
    {
        var cut = Render<TmDocumentEditorToolbar>();
        cut.Find("[data-testid='document-ribbon-tab-layout']").Click();
        cut.Find("[data-testid='document-page-layout']").Click();

        cut.FindAll(".tm-document-palette-grid__heading").Should().NotBeEmpty().And.OnlyContain(h => h.TagName == "H3", "a section of a panel is one level below its h2 title");
        cut.Find(".tm-document-floating-panel__header h2").Should().NotBeNull();
    }

    // ─── scroll cue ──────────────────────────────────────────────────────────

    [Fact]
    public void ScrollCue_AttachesToTheBody_OfAPopoverThatAsksForIt()
    {
        var module = SetupPanelModule();

        RenderPanel(p => p.Add(x => x.ScrollCue, true));

        module.Invocations.Count(i => i.Identifier == "attachScrollCue").Should().Be(1);
        module.Invocations.First(i => i.Identifier == "attachScrollCue").Arguments[0].Should().NotBeNull();
    }

    [Fact]
    public void ScrollCue_IsOffByDefault_AndAbsentOnASheet()
    {
        var module = SetupPanelModule();

        RenderPanel();
        RenderPanel(p => p.Add(x => x.ScrollCue, true), TmLayoutMode.Mobile);

        module.Invocations.Count(i => i.Identifier == "attachScrollCue").Should().Be(0, "a sheet scrolls in the core drawer body, which has its own cue");
    }

    [Fact]
    public async Task ScrollCue_Detaches_WhenThePanelIsDisposed()
    {
        var module = SetupPanelModule();
        var cut = RenderPanel(p => p.Add(x => x.ScrollCue, true));

        await cut.InvokeAsync(() => ((IAsyncDisposable)cut.Instance).DisposeAsync().AsTask());

        module.Invocations.Count(i => i.Identifier == "detachScrollCue").Should().Be(1);
    }

    [Fact]
    public void PageLayoutPanel_AsksForTheScrollCue()
    {
        var module = SetupPanelModule();
        var cut = Render<TmDocumentEditorToolbar>();
        cut.Find("[data-testid='document-ribbon-tab-layout']").Click();
        cut.Find("[data-testid='document-page-layout']").Click();

        cut.WaitForAssertion(() => module.Invocations.Count(i => i.Identifier == "attachScrollCue").Should().Be(1));
    }

    // ─── sheet: one confirmation ─────────────────────────────────────────────

    private static RenderFragment Footer => b => b.AddMarkupContent(0, "<button data-testid=\"apply\">Apply</button><button data-testid=\"cancel\">Cancel</button>");

    [Fact]
    public void FooterConfirmsInSheet_DropsTheCoreDone_AndKeepsTheFooter()
    {
        var cut = RenderPanel(p => p.Add(x => x.Footer, Footer).Add(x => x.FooterConfirmsInSheet, true), TmLayoutMode.Mobile);

        cut.FindAll(".tm-overlay-panel-sheet__done").Should().BeEmpty("the footer is the one set of actions");
        cut.Find(".tm-document-floating-panel__footer [data-testid='apply']").Should().NotBeNull();
        cut.Find(".tm-overlay-panel-sheet__title").TextContent.Should().Be("Panel");
    }

    [Fact]
    public void WithoutFooterConfirmsInSheet_TheSheetKeepsItsDone()
    {
        var cut = RenderPanel(p => p.Add(x => x.Footer, Footer), TmLayoutMode.Mobile);

        cut.FindAll(".tm-overlay-panel-sheet__done").Should().ContainSingle();
    }

    [Fact]
    public void FooterConfirmsInSheet_WithHideFooterInSheet_KeepsTheCoreDone_BecauseThereIsNoFooterToConfirmWith()
    {
        var cut = RenderPanel(p => p
            .Add(x => x.Footer, Footer).Add(x => x.FooterConfirmsInSheet, true).Add(x => x.HideFooterInSheet, true), TmLayoutMode.Mobile);

        cut.FindAll(".tm-document-floating-panel__footer").Should().BeEmpty();
        cut.FindAll(".tm-overlay-panel-sheet__done").Should().ContainSingle("a sheet whose footer is dropped must keep a way to confirm");
        cut.Find(".tm-document-floating-panel__frame").HasAttribute("data-footer-confirms").Should().BeFalse();
    }

    [Fact]
    public void FooterConfirmsInSheet_ADesktopPopoverIsUnchanged()
    {
        var cut = RenderPanel(p => p.Add(x => x.Footer, Footer).Add(x => x.FooterConfirmsInSheet, true));

        cut.Find(".tm-document-floating-panel__footer [data-testid='apply']").Should().NotBeNull();
        cut.FindAll(".tm-overlay-panel-sheet__done").Should().BeEmpty();
    }

    // ─── the link panel: one footer, no second Done ──────────────────────────

    private IRenderedComponent<TmDocumentEditorToolbar> RenderToolbar(Action<ComponentParameterCollectionBuilder<TmDocumentEditorToolbar>>? configure = null, TmLayoutMode? scope = null)
        => Render<TmDocumentEditorToolbar>(p =>
        {
            if (scope is { } mode)
            {
                p.AddCascadingValue(TmLayoutScopes.Viewport, new TmLayoutContext(TmLayoutMode.Auto, mode));
            }

            configure?.Invoke(p);
        });

    [Fact]
    public void Link_TheActionsLiveInTheFooter_NotInTheForm()
    {
        var cut = RenderToolbar(p => p
            .Add(x => x.OnLinkRemoved, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.LinkInfoProvider, () => Task.FromResult<WysiwygLinkInfo?>(new WysiwygLinkInfo { Href = "https://example.test/a" })));
        cut.Find("[data-testid='document-link']").Click();

        var footer = cut.Find(".tm-document-floating-panel__footer");
        footer.QuerySelector("[data-testid='document-apply-link']").Should().NotBeNull();
        footer.QuerySelector("[data-testid='document-remove-link']").Should().NotBeNull();
        footer.QuerySelector("[data-testid='document-link-cancel']").Should().NotBeNull();
        cut.FindAll(".tm-document-link-form__actions").Should().BeEmpty("the form holds the fields only");
        footer.QuerySelector("[data-testid='document-apply-link']")!.ClassList.Should().Contain("tm-btn-primary");
    }

    [Fact]
    public void Link_InASheet_HasOneSetOfActions_TheFooter_AndNoCoreDone()
    {
        var cut = RenderToolbar(scope: TmLayoutMode.Mobile);
        cut.Find("[data-testid='document-link']").Click();

        cut.FindAll(".tm-overlay-panel-sheet__done").Should().BeEmpty("Apply and Cancel are the only confirmation of the sheet");
        cut.Find(".tm-document-floating-panel__footer [data-testid='document-apply-link']").Should().NotBeNull();
        cut.Find(".tm-document-floating-panel__footer [data-testid='document-link-cancel']").Should().NotBeNull();
        cut.Find(".tm-overlay-panel-sheet__title").TextContent.Should().Be("Link");
    }

    [Fact]
    public void Link_InASheet_ApplyAppliesAndCancelDiscards()
    {
        var applied = new List<string>();
        var cut = RenderToolbar(
            p => p.Add(x => x.OnLinkApplied, EventCallback.Factory.Create<WysiwygLinkPayload>(this, payload => applied.Add(payload.Href))),
            TmLayoutMode.Mobile);

        cut.Find("[data-testid='document-link']").Click();
        cut.Find("[data-testid='document-link-url']").Input("https://example.test/ok");
        cut.Find("[data-testid='document-apply-link']").Click();
        applied.Should().Equal("https://example.test/ok");
        cut.FindAll("[data-testid='document-link-dialog']").Should().BeEmpty();

        cut.Find("[data-testid='document-link']").Click();
        cut.Find("[data-testid='document-link-url']").Input("https://example.test/never");
        cut.Find("[data-testid='document-link-cancel']").Click();
        applied.Should().HaveCount(1, "Cancel discards the draft");
        cut.FindAll("[data-testid='document-link-dialog']").Should().BeEmpty();
    }

    [Fact]
    public void Link_FooterIsPrimaryFirst_CancelLastAndGhost()
    {
        var cut = RenderToolbar(p => p
            .Add(x => x.OnLinkRemoved, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.LinkInfoProvider, () => Task.FromResult<WysiwygLinkInfo?>(new WysiwygLinkInfo { Href = "https://example.test/a" })));
        cut.Find("[data-testid='document-link']").Click();

        cut.FindAll(".tm-document-floating-panel__footer button").Select(b => b.GetAttribute("data-testid"))
            .Should().Equal("document-apply-link", "document-remove-link", "document-link-cancel");
        cut.Find("[data-testid='document-link-cancel']").ClassList.Should().Contain("tm-btn-ghost");
    }

    [Fact]
    public void Link_InASheet_ApplyOnAnEmptyDraft_ShowsTheErrorAndDoesNotApplyOrClose()
    {
        var applied = new List<string>();
        var cut = RenderToolbar(
            p => p.Add(x => x.OnLinkApplied, EventCallback.Factory.Create<WysiwygLinkPayload>(this, payload => applied.Add(payload.Href))),
            TmLayoutMode.Mobile);
        cut.Find("[data-testid='document-link']").Click();

        cut.Find("[data-testid='document-apply-link']").Click();

        applied.Should().BeEmpty();
        cut.Find("[data-testid='document-link-error']").TextContent.Should().NotBeNullOrWhiteSpace();
        cut.FindAll("[data-testid='document-link-dialog']").Should().ContainSingle("the sheet stays open so the reader can fix the address");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root.");
    }
}
