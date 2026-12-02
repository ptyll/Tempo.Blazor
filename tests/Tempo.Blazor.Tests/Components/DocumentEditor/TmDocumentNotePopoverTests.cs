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

    // ─── phase 50 (decision DE-REFLOW-NOTES-RICH-INLINE): formatting and safe hyperlinks of the note ──────────────────────────────────────────────────

    private static DocumentNoteInlineBlock Block(params DocumentNoteInlineRun[] runs)
        => new() { Paragraphs = [new DocumentNoteInlineParagraph { Runs = [.. runs] }] };

    private static DocumentNoteInlineRun Run(string text, Func<DocumentNoteInlineRun, DocumentNoteInlineRun>? configure = null)
    {
        var run = new DocumentNoteInlineRun { Text = text };
        return configure is null ? run : configure(run);
    }

    private static TmDocumentCanvasEngineHost.CanvasEngineNoteActivation RichNote(params DocumentNoteInlineBlock[] blocks)
    {
        var note = Note(text: string.Join("\n", blocks.Select(block => string.Concat(block.Paragraphs.SelectMany(paragraph => paragraph.Runs.Select(run => run.Text))))));
        note.Content = [.. blocks];
        return note;
    }

    [Fact]
    public void TheMarksOfTheNote_BecomeSemanticElements_AndTheTextStaysTheSame()
    {
        var cut = RenderNote(RichNote(Block(
            Run("See "),
            Run("bold", r => r with { Bold = true }),
            Run(" "),
            Run("em", r => r with { Italic = true }),
            Run("u", r => r with { Underline = true }),
            Run("s", r => r with { Strike = true }),
            Run("2", r => r with { Script = "superscript" }),
            Run("i", r => r with { Script = "subscript" }),
            Run("code()", r => r with { Code = true }),
            Run("both", r => r with { Bold = true, Italic = true }))));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.QuerySelector("strong")!.TextContent.Should().Be("bold");
        text.QuerySelector("em")!.TextContent.Should().Be("em");
        text.QuerySelector("u")!.TextContent.Should().Be("u");
        text.QuerySelector("s")!.TextContent.Should().Be("s");
        text.QuerySelector("sup")!.TextContent.Should().Be("2");
        text.QuerySelector("sub")!.TextContent.Should().Be("i");
        text.QuerySelector("code")!.TextContent.Should().Be("code()");
        text.QuerySelector("strong em")!.TextContent.Should().Be("both", "the marks nest");
        text.TextContent.Should().Be("See bold emus2icode()both");
    }

    [Fact]
    public void AnAllowedLink_IsAnAnchor_WithNoopenerAndANewContext()
    {
        var cut = RenderNote(RichNote(Block(Run("Read the "), Run("docs", r => r with { Href = "https://example.com/docs?a=1", Bold = true }))));

        var anchor = cut.Find("[data-testid='document-note-popover-text'] a");
        anchor.GetAttribute("href").Should().Be("https://example.com/docs?a=1");
        anchor.GetAttribute("target").Should().Be("_blank");
        anchor.GetAttribute("rel").Should().Be("noopener noreferrer");
        anchor.TextContent.Should().Be("docs");
        anchor.QuerySelector("strong").Should().NotBeNull("the anchor wraps the marks of its run");
    }

    [Theory]
    [InlineData("mailto:a@example.com")]
    [InlineData("tel:+420123456789")]
    [InlineData("http://example.com")]
    [InlineData("/relative/path")]
    [InlineData("annex.html#b")]
    [InlineData("#top")]
    public void EveryAllowListedTarget_RendersAnAnchor(string href)
        => RenderNote(RichNote(Block(Run("link", r => r with { Href = href })))).Find("[data-testid='document-note-popover-text'] a").GetAttribute("href").Should().Be(href);

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData(" JavaScript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("//evil.example/x")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("")]
    public void AnUnsafeLink_IsRenderedAsText_WithoutAnAnchor(string href)
    {
        var cut = RenderNote(RichNote(Block(Run("click "), Run("here", r => r with { Href = href, Italic = true }))));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.QuerySelector("a").Should().BeNull();
        text.TextContent.Should().Be("click here");
        text.QuerySelector("em")!.TextContent.Should().Be("here", "the formatting survives, only the anchor is refused");
        cut.Markup.Should().NotContain("href=\"javascript", "no refused target reaches the DOM");
    }

    [Fact]
    public void TheAnchorCarriesTheNormalizedHref_NotTheRawOne()
    {
        var cut = RenderNote(RichNote(Block(Run("docs", r => r with { Href = "\thttps://example.com/docs\r\n" }))));

        cut.Find("[data-testid='document-note-popover-text'] a").GetAttribute("href").Should().Be("https://example.com/docs", "the control characters at the ends are stripped, like the engine does");
    }

    [Theory]
    [InlineData("\ufeffjavascript:alert(1)")]
    [InlineData("\u00a0javascript:alert(1)")]
    [InlineData("\u0085javascript:alert(1)")]
    [InlineData("\u00a0https://example.com/")]
    public void AnHrefWithUnicodeWhitespaceBeforeTheScheme_IsText(string href)
        => RenderNote(RichNote(Block(Run("link", r => r with { Href = href })))).FindAll("[data-testid='document-note-popover-text'] a").Should().BeEmpty();

    [Fact]
    public void ARepeatedRender_WithDifferentMarks_DiffsToTheSameStructure()
    {
        // the fixed sequence per tag keeps the render tree diff consistent when the marks of a run change between two renders of the same popover
        var cut = RenderNote(RichNote(Block(Run("x", r => r with { Bold = true }), Run("y"))));
        var next = RichNote(Block(Run("x", r => r with { Italic = true, Href = "https://example.com/" }), Run("y", r => r with { Bold = true, Code = true })));

        cut.Render(p => p.Add(x => x.Note, next));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.QuerySelector("strong > code")!.TextContent.Should().Be("y");
        text.QuerySelector("a > em")!.TextContent.Should().Be("x");
        text.QuerySelectorAll("strong").Should().HaveCount(1, "the old bold of the first run is gone");
    }

    [Fact]
    public void AScriptInTheText_IsEncoded_NeverRendered()
    {
        var cut = RenderNote(RichNote(Block(Run("<script>alert(1)</script>", r => r with { Bold = true, Href = "https://example.com" }), Run("<img src=x onerror=alert(1)>"))));

        var text = cut.Find("[data-testid='document-note-popover-text']");
        text.QuerySelector("script").Should().BeNull();
        text.QuerySelector("img").Should().BeNull();
        text.TextContent.Should().Be("<script>alert(1)</script><img src=x onerror=alert(1)>");
        cut.Markup.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void EveryBlockIsItsOwnParagraph_AndTheDescribedByTargetsTheContainerOfAllOfThem()
    {
        var cut = RenderNote(RichNote(Block(Run("First")), Block(Run("Second ", r => r with { Bold = true }), Run("block"))));

        var container = cut.Find("[data-testid='document-note-popover-text']");
        container.TagName.Should().Be("DIV");
        container.QuerySelectorAll("p.tm-document-note-popover__paragraph").Select(p => p.TextContent).Should().Equal("First", "Second block");
        cut.Find("[data-testid='document-note-popover']").GetAttribute("aria-describedby").Should().Be(container.Id);
        cut.Find(".tm-document-floating-panel__frame").GetAttribute("aria-describedby").Should().Be(container.Id);
    }

    [Fact]
    public void ANoteWithoutRichContent_OrWithOnlyBlankRuns_KeepsThePlainParagraph()
    {
        var plain = RenderNote(Note(text: "Plain note."));
        plain.Find("[data-testid='document-note-popover-text']").TagName.Should().Be("P");
        plain.Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("Plain note.");

        var blank = Note(text: "Plain note.");
        blank.Content = [Block(Run("  "))];
        RenderNote(blank).Find("[data-testid='document-note-popover-text']").TagName.Should().Be("P", "nothing visible in the structure: the plain text decides");

        var empty = Note(text: "  ");
        empty.Content = [Block(Run(" "))];
        RenderNote(empty).Find("[data-testid='document-note-popover-text']").TextContent.Should().Be("This note has no text.");
    }

    [Fact]
    public async Task TheStructuredModel_TravelsThroughTheEngineEvent_AndIsRendered()
    {
        var cut = RenderEditor();
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = """
            {"noteId":"n","noteType":"Footnote","marker":"2","text":"Read the docs","source":"pointer",
             "content":[{"paragraphs":[{"runs":[
               {"text":"Read ","bold":true,"italic":false,"underline":false,"strike":false,"script":null,"code":false,"href":null},
               {"text":"the docs","bold":false,"italic":false,"underline":false,"strike":false,"script":null,"code":false,"href":"https://example.com/docs"}]}]}]}
            """;

        await cut.InvokeAsync(() => host.Instance.OnCanvasNoteActivated(json));

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='document-note-popover-text'] strong").TextContent.Should().Be("Read ");
            cut.Find("[data-testid='document-note-popover-text'] a").GetAttribute("href").Should().Be("https://example.com/docs");
        });
    }

    [Fact]
    public void TheNotePopoverSource_NeverUsesMarkupString()
    {
        var root = AppContext.BaseDirectory;
        while (root is not null && !File.Exists(Path.Combine(root, "TempoBlazor.slnx")))
        {
            root = Path.GetDirectoryName(root);
        }

        root.Should().NotBeNull("the repository root is above the test output");
        var source = File.ReadAllText(Path.Combine(root!, "src", "Tempo.Blazor.DocumentEditor", "Components", "DocumentEditor", "TmDocumentNotePopover.razor"));
        source.Should().NotContain("MarkupString", "the note is rendered with components from a structured model (decision DE-REFLOW-NOTES-RICH-INLINE)");
        source.Should().NotContain("AddMarkupContent");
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
