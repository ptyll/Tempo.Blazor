using System.Reflection;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 41 (decision <c>DE-REFLOW-NOTES-BLOCK</c>): the note behind a footnote / endnote reference of the phone's reading reflow opens in a popover
/// (a sheet on a phone) on the shared floating frame. The engine reports the note (text, marker, kind, the marker's viewport rectangle); the popover is read-only text with a
/// localized title, an empty-note line and a Close that hands the keyboard back to the canvas.
/// </summary>
public sealed class TmDocumentNotePopoverTests : LocalizationTestBase
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static TmDocumentCanvasEngineHost.CanvasEngineNoteActivation Note(DocumentNoteType type = DocumentNoteType.Footnote, string marker = "1", string text = "See annex B for the definitions.", TmDocumentCanvasEngineHost.CanvasEngineNoteActivationSource source = TmDocumentCanvasEngineHost.CanvasEngineNoteActivationSource.Pointer)
        => new()
        {
            NoteId = "note-1",
            NoteType = type,
            Marker = marker,
            Text = text,
            Source = source,
            Anchor = new TmDocumentCanvasEngineHost.CanvasEngineViewportRect { Left = 120, Top = 240.5, Width = 10, Height = 14 },
        };

    private IRenderedComponent<TmDocumentNotePopover> RenderNote(TmDocumentCanvasEngineHost.CanvasEngineNoteActivation? note, Action<ComponentParameterCollectionBuilder<TmDocumentNotePopover>>? configure = null)
        => Render<TmDocumentNotePopover>(p =>
        {
            p.Add(x => x.Note, note);
            configure?.Invoke(p);
        });

    [Fact]
    public void NoNote_RendersNothing()
        => RenderNote(null).Markup.Trim().Should().BeEmpty();

    [Fact]
    public void FootnoteAndEndnote_GetTheirLocalizedTitle_AndTheTextOfTheNote()
    {
        var footnote = RenderNote(Note());
        footnote.Find("[data-testid='document-note-popover']").GetAttribute("data-floating-kind").Should().Be("note");
        footnote.Find("[data-testid='document-note-popover']").GetAttribute("data-note-type").Should().Be("Footnote");
        footnote.Find(".tm-document-floating-panel__header").TextContent.Should().Contain("Footnote 1");
        footnote.Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("See annex B for the definitions.");

        var endnote = RenderNote(Note(DocumentNoteType.Endnote, "iv", "Endnote body."));
        endnote.Find(".tm-document-floating-panel__header").TextContent.Should().Contain("Endnote iv");
        endnote.Find("[data-testid='document-note-popover']").GetAttribute("data-note-id").Should().Be("note-1");
    }

    [Fact]
    public void TheTitle_FollowsTheCulture()
    {
        UseCzechLocalization();

        RenderNote(Note(DocumentNoteType.Endnote, "ii")).Find(".tm-document-floating-panel__header").TextContent.Should().Contain("Vysvětlivka ii");
        RenderNote(Note()).Find(".tm-document-floating-panel__header").TextContent.Should().Contain("Poznámka pod čarou 1");
    }

    [Fact]
    public void TheNoteIsPlainText_AMarkupLookingNoteIsNeverRendered_AndLineBreaksSurviveInTheText()
    {
        var cut = RenderNote(Note(text: "<b>bold</b> & more\nSecond block"));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.TextContent.Should().Be("<b>bold</b> & more\nSecond block");
        text.QuerySelector("b").Should().BeNull("the note text is encoded, never markup");
    }

    [Fact]
    public void ANoteWithoutText_SaysSo_InsteadOfAnEmptyPanel()
    {
        var cut = RenderNote(Note(text: "  "));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.TextContent.Should().Be("This note has no text.");
        text.ClassList.Should().Contain("tm-document-note-popover__text--empty");
    }

    [Fact]
    public void TheAnchorSpan_SitsAtTheMarker_AndIsPassedAsTheExplicitAnchor()
    {
        var cut = RenderNote(Note());

        var anchor = cut.Find("[data-testid='document-note-popover-anchor']");
        anchor.GetAttribute("style").Should().Contain("left: 120px").And.Contain("top: 240.5px").And.Contain("position: fixed");
        anchor.GetAttribute("aria-hidden").Should().Be("true");
        cut.FindComponent<TmDocumentFloatingPanel>().Instance.Anchor.Id.Should().NotBeNullOrEmpty("the span's reference is passed explicitly");
    }

    [Fact]
    public void ANoteWithoutARectangle_AnchorsToTheViewportCorner()
    {
        var note = Note();
        note.Anchor = null;

        RenderNote(note).Find("[data-testid='document-note-popover-anchor']").GetAttribute("style").Should().Contain("inset-inline-start: 0");
    }

    [Fact]
    public void BothCloseButtons_RaiseOnClose_AsButton_AndOnlyAVisibleCloseIsInTheFooter()
    {
        var reasons = new List<DocumentFloatingCloseReason>();
        var cut = RenderNote(Note(), p => p.Add(x => x.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, r => reasons.Add(r))));

        cut.Find("[data-testid='document-note-popover-close']").GetAttribute("aria-label").Should().Be("Close");
        cut.Find("[data-testid='document-note-popover-close']").Click();
        cut.Find("[data-testid='document-note-popover-footer-close']").Click();

        reasons.Should().Equal(DocumentFloatingCloseReason.Button, DocumentFloatingCloseReason.Button);
        cut.FindAll(".tm-document-floating-panel__footer button").Should().ContainSingle("a note is read-only: no OK / Apply, only Close (G8)");
    }

    [Fact]
    public async Task AScrollOrResizeOfTheCanvas_ClosesItAsOutside()
    {
        DocumentFloatingCloseReason? closed = null;
        var cut = RenderNote(Note(), p => p.Add(x => x.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, r => closed = r)));

        await cut.InvokeAsync(() => cut.Instance.HandleViewportMovedAsync());

        closed.Should().Be(DocumentFloatingCloseReason.Viewport, "the marker the popover was anchored to has moved");
    }

    [Fact]
    public async Task APopoverClosedByACanvasScroll_GivesTheFocusBack_WhenItWasInsideThePanel_AndNotOtherwise()
    {
        foreach (var focusInside in new[] { true, false })
        {
            var closed = new List<DocumentFloatingCloseReason>();
            var restored = 0;
            var cut = RenderNote(Note(), p => p
                .Add(x => x.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, r => closed.Add(r)))
                .Add(x => x.OnRestoreFocus, EventCallback.Factory.Create(this, () => restored++)));

            await cut.InvokeAsync(() => cut.Instance.HandleViewportMovedAsync(focusInside));

            closed.Should().Equal(DocumentFloatingCloseReason.Viewport);
            restored.Should().Be(focusInside ? 1 : 0, "the keyboard was inside the panel that vanished - or it was not");
        }
    }

    [Fact]
    public async Task ABottomSheet_IsNotAnchoredToTheMarker_SoACanvasScrollDoesNotCloseIt()
    {
        var closed = new List<DocumentFloatingCloseReason>();
        var cut = RenderNote(Note(), p => p.Add(x => x.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, r => closed.Add(r))));
        await cut.InvokeAsync(() => typeof(TmDocumentNotePopover).GetMethod("HandleSheetChanged", Instance)!.Invoke(cut.Instance, [true]));

        await cut.InvokeAsync(() => cut.Instance.HandleViewportMovedAsync(true));

        closed.Should().BeEmpty("the sheet stays while the reader scrolls the page behind it");
    }

    [Fact]
    public void TheDialogAndItsFrame_AreDescribedByTheNoteText_ForAScreenReader()
    {
        var cut = RenderNote(Note());

        var textId = cut.Find("[data-testid='document-note-popover-text']").Id;
        textId.Should().StartWith("tm-document-note-text-");
        cut.Find("[data-testid='document-note-popover']").GetAttribute("aria-describedby").Should().Be(textId, "the dialog");
        cut.Find(".tm-document-floating-panel__frame").GetAttribute("aria-describedby").Should().Be(textId, "and the focusable frame");
    }

    [Fact]
    public void AFloatingPanelWithoutADescription_EmitsNoAriaDescribedBy()
    {
        var cut = Render<TmDocumentFloatingPanel>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Panel").Add(x => x.ChildContent, b => b.AddContent(0, "x")));

        cut.Find(".tm-document-floating-panel__frame").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void TheFloatingPanel_ReportsTheSheetAnswerOfTheCorePanel_ToItsHost()
    {
        var answers = new List<bool>();
        Render<TmDocumentFloatingPanel>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Title, "Panel")
            .Add(x => x.LayoutMode, Tempo.Blazor.Abstractions.Layout.TmLayoutMode.Mobile)
            .Add(x => x.IsSheetChanged, EventCallback.Factory.Create<bool>(this, answers.Add))
            .Add(x => x.ChildContent, b => b.AddContent(0, "x")));

        answers.Should().Contain(true, "a forced mobile layout resolves to a sheet");
    }

    // ─── the editor wires the engine event to the popover ────────────────────────────────────────────────────────────────────────────────────────────────

    private IRenderedComponent<TmDocumentEditor> RenderEditor(Action<ComponentParameterCollectionBuilder<TmDocumentEditor>>? configure = null)
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedContractDocument("doc-1");
        var cut = RenderDocumentEditor(parameters =>
        {
            parameters.Add(p => p.DocumentId, "doc-1").Add(p => p.Provider, provider);
            configure?.Invoke(parameters);
        });
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        cut.InvokeAsync(() => host.Instance.OnCanvasEngineReady("{}")).GetAwaiter().GetResult();
        return cut;
    }

    private static string Activation(string text = "Footnote text from the engine.", string source = "pointer") => JsonSerializer.Serialize(new
    {
        noteId = "note-7",
        noteType = "Footnote",
        marker = "7",
        text,
        source,
        anchor = new { left = 40, top = 120, width = 9, height = 12 },
    });

    [Fact]
    public async Task TheEngineEvent_OpensThePopover_WithTheNoteTheEngineReported()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation()));

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='document-note-popover']").GetAttribute("data-note-id").Should().Be("note-7");
            cut.Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("Footnote text from the engine.");
            cut.Find(".tm-document-floating-panel__header").TextContent.Should().Contain("Footnote 7");
        });
    }

    [Theory]
    [InlineData("endnote", "keyboard", "Endnote 7")]
    [InlineData("Endnote", "keyboard", "Endnote 7")]
    [InlineData("footnote", "pointer", "Footnote 7")]
    public async Task TheWireFormat_IsTheEnumName_CaseInsensitive(string noteType, string source, string title)
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(
            $$"""{"noteId":"n","noteType":"{{noteType}}","marker":"7","text":"t","source":"{{source}}"}"""));

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='document-note-popover']").GetAttribute("data-note-source").Should().Be(source);
            cut.Find(".tm-document-floating-panel__header").TextContent.Should().Contain(title);
        });
    }

    [Fact]
    public async Task Closing_GivesTheCanvasTheFocusExactlyOnce_ThroughTheRestoreCallbackOnly()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation()));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-note-popover']").Should().NotBeNull());
        var focusCalls = JSInterop.Invocations.Count(i => i.Identifier == "focus" || i.Identifier == "focusInput" || i.Identifier.EndsWith(".focus"));

        cut.Find("[data-testid='document-note-popover-close']").Click();
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-note-popover']").Should().BeEmpty());

        var after = JSInterop.Invocations.Count(i => i.Identifier == "focus" || i.Identifier == "focusInput" || i.Identifier.EndsWith(".focus"));
        (after - focusCalls).Should().BeLessThanOrEqualTo(1, "one close = one canvas focus (the panel's restore callback), not a second one from the close handler");
    }

    [Fact]
    public async Task ARepeatedActivation_IsAFreshPopover_AndCloseRemovesIt()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation("first")));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("first"));

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation("second", "keyboard")));
        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("second");
            cut.Find("[data-testid='document-note-popover']").GetAttribute("data-note-source").Should().Be("keyboard");
        });

        cut.Find("[data-testid='document-note-popover-close']").Click();
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-note-popover']").Should().BeEmpty());
    }

    [Fact]
    public async Task AZoom_ClosesTheNotePopover_BecauseItsAnchorMoved()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation()));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-note-popover']").Should().NotBeNull());

        await cut.InvokeAsync(() => (Task)typeof(TmDocumentEditor).GetMethod("SetZoomPercentAsync", Instance)!.Invoke(cut.Instance, [120])!);

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-note-popover']").Should().BeEmpty());
    }

    [Fact]
    public async Task AReadOnlyEditor_StillShowsTheNote_BecauseReadingIsWhatItIsFor()
    {
        var cut = RenderEditor(p => p.Add(x => x.ReadOnly, true));
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(Activation()));

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-note-popover-text']").TextContent.Should().Contain("Footnote text"));
    }

    [Fact]
    public async Task AnEmptyEvent_IsIgnored()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(null));
        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated("null"));

        cut.FindAll("[data-testid='document-note-popover']").Should().BeEmpty();
    }
}
