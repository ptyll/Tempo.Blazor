using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 31 (decision <c>DE-PHONE-READING-REFLOW</c>): a phone reads the document in the reading reflow by default - the engine lays the text out at the
/// width of the column - while a tablet and a desktop never see it. The engine is mocked under bUnit, so these tests pin what the EDITOR asks of it (the commands it
/// sends) and what the zoom pill shows for the state the engine reports; the layout itself is covered by the node tests and the Playwright specs.
/// </summary>
public sealed class TmDocumentEditorPhoneReadingModeTests : LocalizationTestBase
{
    // The debounced toolbar sync would read the mocked engine back and report an empty state; a fake clock keeps it from firing by itself.
    private readonly FakeTimeProvider _clock = new();

    public TmDocumentEditorPhoneReadingModeTests() => Services.AddSingleton<TimeProvider>(_clock);

    private IRenderedComponent<TmDocumentEditor> RenderEditor(TmLayoutMode mode, Action<ComponentParameterCollectionBuilder<TmDocumentEditor>>? configure = null)
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedContractDocument("doc-1");
        var cut = RenderDocumentEditor(parameters =>
        {
            parameters.Add(p => p.DocumentId, "doc-1")
                      .Add(p => p.Provider, provider)
                      .Add(p => p.LayoutMode, mode);
            configure?.Invoke(parameters);
        });
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        return cut;
    }

    private static Task MarkCanvasReadyAsync(IRenderedComponent<TmDocumentEditor> cut)
    {
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        return cut.InvokeAsync(() => host.Instance.OnCanvasEngineReady("{}"));
    }

    private static async Task PushViewAsync(IRenderedComponent<TmDocumentEditor> cut, bool reflow, int percent = 100, string preset = "custom", string autoFit = "off", bool printPreview = false)
    {
        var formatting = new TmDocumentCanvasEngineHost.CanvasEngineFormattingState
        {
            ZoomPercent = percent,
            ZoomPreset = preset,
            ZoomAutoFit = autoFit,
            ZoomReflow = reflow,
            PrintPreviewActive = printPreview,
        };
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(new { UiState = new TmDocumentCanvasEngineHost.CanvasEngineUiState { Formatting = formatting } }, DocumentEditorJson.Options);
        await cut.InvokeAsync(() => host.Instance.OnCanvasViewChanged(json));
    }

    private string[] Commands()
        => SetupDocumentCanvasModule().Invocations
            .Where(i => i.Identifier == "execCommand")
            .Select(i => i.Arguments.OfType<string>().Skip(1).FirstOrDefault() ?? string.Empty)
            .ToArray();

    private static string?[] PillChecked(IRenderedComponent<TmDocumentEditor> cut)
    {
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));
        return cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("aria-checked")).ToArray();
    }

    [Fact]
    public void PhoneReadingMode_DefaultsToReflow()
    {
        new TmDocumentEditor().PhoneReadingMode.Should().Be(DocumentPhoneReadingMode.Reflow);
    }

    [Fact]
    public async Task APhone_AsksTheEngineForTheReflow_WhenTheEngineIsReady()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);

        await MarkCanvasReadyAsync(cut);

        cut.WaitForAssertion(() => Commands().Should().Contain("enterReflow"));
        Commands().Count(command => command == "enterReflow").Should().Be(1);
    }

    [Theory]
    [InlineData(TmLayoutMode.Tablet)]
    [InlineData(TmLayoutMode.Desktop)]
    public async Task ATabletAndADesktop_NeverEnterTheReflow(TmLayoutMode mode)
    {
        var cut = RenderEditor(mode);

        await MarkCanvasReadyAsync(cut);
        await Task.Delay(50);

        Commands().Should().NotContain("enterReflow");
    }

    [Fact]
    public async Task PhoneReadingModeFitPage_KeepsTheScaledPage_AndSendsNoReflow()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile, p => p.Add(c => c.PhoneReadingMode, DocumentPhoneReadingMode.FitPage));

        await MarkCanvasReadyAsync(cut);
        await Task.Delay(50);

        Commands().Should().NotContain("enterReflow");
    }

    [Fact]
    public async Task APhoneThatReadsInTheReflow_ChecksTheReflowEntryOfThePill()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true);

        PillChecked(cut).Should().Equal("true", "false", "false", "false");
    }

    [Fact]
    public async Task ThePill_OffersFourEntries_ReflowFirst()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);

        cut.Find("[data-testid='document-zoom-pill-button']").Click();

        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Select(b => b.TextContent.Trim())
            .Should().Equal("Fit text to screen", "Fit page", "Fit text column", "100%"));
    }

    [Fact]
    public async Task ChoosingReflowInThePill_SendsEnterReflow()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile, p => p.Add(c => c.PhoneReadingMode, DocumentPhoneReadingMode.FitPage));
        await MarkCanvasReadyAsync(cut);
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));

        cut.Find("[data-testid='document-zoom-pill-reflow']").Click();

        cut.WaitForAssertion(() => Commands().Should().Contain("enterReflow"));
    }

    [Fact]
    public async Task The100Entry_WhileInTheReflow_LeavesItExplicitly_AndTheReaderIsNotPulledBack()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true);
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));

        cut.Find("[data-testid='document-zoom-pill-100']").Click();

        cut.WaitForAssertion(() => Commands().Should().Contain("exitReflow"));
        await PushViewAsync(cut, reflow: false, percent: 100);
        // the engine reports the paged 100 percent: a later "ready" or layout report must not enter the reflow again
        var enters = Commands().Count(command => command == "enterReflow");
        await MarkCanvasReadyAsync(cut);
        await Task.Delay(50);
        Commands().Count(command => command == "enterReflow").Should().Be(enters, "the reader chose the page");
    }

    [Fact]
    public async Task APagedZoomTheReaderChoseOnAPhone_IsKept()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true);

        // Fit page: the engine leaves the reflow and reports the fitted page
        await PushViewAsync(cut, reflow: false, percent: 41, preset: "fitWidth", autoFit: "narrow");
        var enters = Commands().Count(command => command == "enterReflow");
        await MarkCanvasReadyAsync(cut);
        await Task.Delay(50);

        Commands().Count(command => command == "enterReflow").Should().Be(enters);
    }

    [Fact]
    public async Task APrintPreviewThatFitsThePage_IsNotTakenForTheReadersChoice_AndTheReflowComesBack()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true);
        var enters = Commands().Count(command => command == "enterReflow");

        // the print preview opens and fits the page by itself (the engine drops the flag), then closes
        await PushViewAsync(cut, reflow: true, printPreview: true);
        await PushViewAsync(cut, reflow: false, percent: 60, preset: "fitWidth", autoFit: "always", printPreview: true);
        await PushViewAsync(cut, reflow: false, percent: 60, preset: "fitWidth", autoFit: "always", printPreview: false);
        cut.Render(); // the restore of the editing zoom runs after the render that follows the preview closing

        cut.WaitForAssertion(() => Commands().Count(command => command == "enterReflow").Should().BeGreaterThan(enters, "the reflow is back with the editing view"));
    }

    [Fact]
    public async Task ChangingPhoneReadingModeToFitPage_OnAPhoneInTheReflow_BringsTheFittedPageBack()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true);

        cut.Render(ParameterView.FromDictionary(new Dictionary<string, object?> { ["PhoneReadingMode"] = DocumentPhoneReadingMode.FitPage }));

        cut.WaitForAssertion(() => Commands().Should().Contain("resetZoom"));
    }

    [Fact]
    public async Task ChangingPhoneReadingModeBackToReflow_EntersItAgain_AfterTheReaderChoseThePage()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile, p => p.Add(c => c.PhoneReadingMode, DocumentPhoneReadingMode.FitPage));
        await MarkCanvasReadyAsync(cut);
        await Task.Delay(30);
        Commands().Should().NotContain("enterReflow");

        cut.Render(ParameterView.FromDictionary(new Dictionary<string, object?> { ["PhoneReadingMode"] = DocumentPhoneReadingMode.Reflow }));

        cut.WaitForAssertion(() => Commands().Should().Contain("enterReflow"));
    }

    private string?[] ExecArguments(string command)
        => SetupDocumentCanvasModule().Invocations
            .Where(i => i.Identifier == "execCommand" && i.Arguments.OfType<string>().Skip(1).FirstOrDefault() == command)
            .Select(i => i.Arguments.OfType<string>().Skip(2).FirstOrDefault())
            .ToArray();

    [Fact]
    public async Task InTheReflow_ThePillReadsTextSize_AndItsAccessibleNameNamesTheSizeAndTheOriginalPage()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true, percent: 110);

        var button = cut.Find("[data-testid='document-zoom-pill-button']");
        button.TextContent.Trim().Should().Be("Text 110%");
        button.GetAttribute("aria-label").Should().StartWith("Text size 110%, fitted to screen");
    }

    [Fact]
    public async Task OutsideTheReflow_ThePillKeepsTheZoomText_AndItsDefaultName()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile, p => p.Add(c => c.PhoneReadingMode, DocumentPhoneReadingMode.FitPage));
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: false, percent: 41, preset: "fitWidth", autoFit: "narrow");

        var button = cut.Find("[data-testid='document-zoom-pill-button']");
        button.TextContent.Should().NotContain("Text");
        button.GetAttribute("aria-label").Should().StartWith("Zoom:");
    }

    [Fact]
    public async Task ThePillTrigger_HasADecorativeChevron_AndTheMenuASeparatorAfterTheReadingEntry()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);

        cut.Find("[data-testid='document-zoom-pill-button'] .tm-document-zoom-pill__chevron").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("[data-testid='document-zoom-pill-button']").GetAttribute("aria-haspopup").Should().NotBeNullOrEmpty();
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));
        var menu = cut.Find(".tm-document-zoom-pill__menu");
        menu.Children.Select(child => child.GetAttribute("data-testid") ?? child.GetAttribute("role"))
            .Take(2).Should().Equal("document-zoom-pill-reflow", "separator");
        cut.FindAll("[role='menuitemradio']").Should().HaveCount(4, "the separator is not an entry");
    }

    [Fact]
    public async Task EnteringTheReflow_DoesNotGuessThePercent_ThePillShowsWhatTheEngineReports()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile, p => p.Add(c => c.PhoneReadingMode, DocumentPhoneReadingMode.FitPage));
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: false, percent: 41, preset: "fitWidth", autoFit: "narrow");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));
        // the engine answers every pull with the state it is in after the command: the reflow at the percent the page had (it chooses the real one itself)
        SetDocumentCanvasFormattingStateJson("""{"ZoomPercent":41,"ZoomPreset":"custom","ZoomAutoFit":"off","ZoomReflow":true}""");

        cut.Find("[data-testid='document-zoom-pill-reflow']").Click();

        cut.WaitForAssertion(() => Commands().Should().Contain("enterReflow"));
        cut.Find("[data-testid='document-zoom-pill-button']").TextContent.Should().NotContain("100", "no 100 -> 110 flicker: the percent is the engine's");
        await PushViewAsync(cut, reflow: true, percent: 110);
        cut.Find("[data-testid='document-zoom-pill-button']").TextContent.Trim().Should().Be("Text 110%");
    }

    [Fact]
    public async Task APrintPreviewRoundTrip_BringsTheReflowBackAtTheReadersPinchedTextSize()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true, percent: 140);

        await PushViewAsync(cut, reflow: true, percent: 140, printPreview: true);
        await PushViewAsync(cut, reflow: false, percent: 60, preset: "fitWidth", autoFit: "always", printPreview: true);
        await PushViewAsync(cut, reflow: false, percent: 60, preset: "fitWidth", autoFit: "always", printPreview: false);
        cut.Render();

        cut.WaitForAssertion(() => ExecArguments("enterReflow").Should().Contain(argument => argument != null && argument.Contains("1.4")));
    }

    [Fact]
    public async Task TheOriginalPageCount_IsNotOverwrittenByAnUnknownCountWhileTheGalleyIsOnScreen()
    {
        SetDocumentCanvasAnnotationsJson("""{"comments":[],"revisions":[],"wordCount":3,"pageCount":5}""");
        SetDocumentCanvasPageMetricsJson("""{"totalPages":5,"renderedPages":5,"activePageIndex":2,"pages":[{"pageIndex":0,"pageNumber":1},{"pageIndex":1,"pageNumber":2},{"pageIndex":2,"pageNumber":3},{"pageIndex":3,"pageNumber":4},{"pageIndex":4,"pageNumber":5}]}""");
        SetDocumentCanvasFormattingStateJson("""{"ZoomPercent":110,"ZoomPreset":"custom","ZoomAutoFit":"off","ZoomReflow":true}""");
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await MarkCanvasReadyAsync(cut);
        await PushViewAsync(cut, reflow: true, percent: 110);
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-zoom-pill-button']").GetAttribute("aria-label").Should().Contain("page 3 of 5"));

        // the engine does not know the original count (no paged layout built yet) and says 0
        SetDocumentCanvasAnnotationsJson("""{"comments":[],"revisions":[],"wordCount":3,"pageCount":0}""");
        SetDocumentCanvasPageMetricsJson("""{"totalPages":0,"renderedPages":0,"activePageIndex":0,"pages":[]}""");
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        await cut.InvokeAsync(() => host.Instance.OnCanvasEngineChanged("""{"isDirty":true,"modelVersion":2}"""));
        _clock.Advance(TimeSpan.FromSeconds(1));
        await Task.Delay(100);

        cut.Find("[data-testid='document-zoom-pill-button']").GetAttribute("aria-label").Should().Contain("of 5", "an unknown count keeps the last known one");
    }
}
