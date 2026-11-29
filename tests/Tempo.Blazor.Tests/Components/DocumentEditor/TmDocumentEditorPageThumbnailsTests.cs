using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 16: the editor wires the real page thumbnails. <c>PageThumbnailMode</c> on the editor chooses between painting and the keys-only
/// session of the canvas host; the print preview names its page count from the SAME metrics as the navigator list beside it; the host reports an attach only
/// when it really happened.
/// </summary>
public class TmDocumentEditorPageThumbnailsTests : LocalizationTestBase
{
    private IRenderedComponent<TmDocumentEditor> RenderEditor(DocumentPageThumbnailMode mode = DocumentPageThumbnailMode.Auto)
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedContractDocument("doc-1");
        var cut = RenderDocumentEditor(parameters => parameters
            .Add(p => p.DocumentId, "doc-1")
            .Add(p => p.Provider, provider)
            .Add(p => p.LayoutMode, TmLayoutMode.Desktop)
            .Add(p => p.PageThumbnailMode, mode));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        return cut;
    }

    private IEnumerable<string?> AttachOptions() => SetupDocumentCanvasModule().Invocations
        .Where(invocation => invocation.Identifier == "attachPageThumbnails")
        .Select(invocation => invocation.Arguments.Count > 2 ? invocation.Arguments[2]?.ToString() : null);

    [Fact]
    public void Auto_AttachesThePaintingSession_OfTheNavigatorInTheLeftColumn()
    {
        RenderEditor();

        var options = SetupDocumentCanvasModule().Invocations.Where(invocation => invocation.Identifier == "attachPageThumbnails").ToList();
        options.Should().NotBeEmpty("the navigator in the left column attaches through the canvas host");
        options.Select(invocation => invocation.Arguments[2]?.ToString()).Should().OnlyContain(json => json != null && json.Contains("\"paint\":true"));
    }

    [Fact]
    public void Placeholder_AttachesOnlyTheKeysSession_NoPainting()
    {
        RenderEditor(DocumentPageThumbnailMode.Placeholder);

        AttachOptions().Should().NotBeEmpty("the arrow keys and the roving tab stop work in the placeholder mode too");
        AttachOptions().Should().OnlyContain(json => json != null && json.Contains("\"paint\":false"));
    }

    [Fact]
    public async Task PrintPreview_NamesItsPageCount_FromTheSameMetricsAsTheNavigator()
    {
        var pages = string.Join(",", Enumerable.Range(0, 79).Select(index => "{\"pageIndex\":" + index + ",\"pageNumber\":" + (index + 1) + "}"));
        SetDocumentCanvasPageMetricsJson("{\"totalPages\":79,\"renderedPages\":3,\"pages\":[" + pages + "]}");
        var cut = RenderEditor();
        var formatting = new TmDocumentCanvasEngineHost.CanvasEngineFormattingState { PrintPreviewActive = true, ZoomPercent = 100, ZoomPreset = "custom", ZoomAutoFit = "off" };
        SetDocumentCanvasFormattingStateJson(JsonSerializer.Serialize(formatting, DocumentEditorJson.Options));
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(new { IsVisible = false, UiState = new TmDocumentCanvasEngineHost.CanvasEngineUiState { Formatting = formatting } }, DocumentEditorJson.Options);
        await cut.InvokeAsync(() => host.Instance.OnCanvasMiniToolbarChanged(json));
        cut.WaitForAssertion(() => cut.FindAll("[data-region='nav'] [data-testid='document-page-navigator-item']").Count.Should().Be(79));

        // The engine's light annotations pull reports its own, LAGGING page count (the lightweight uiState one): the header must not take it over the list's.
        SetDocumentCanvasAnnotationsJson("{\"comments\":[],\"revisions\":[],\"wordCount\":0,\"pageCount\":1}");
        await cut.InvokeAsync(async () =>
        {
            await (Task)typeof(TmDocumentEditor).GetMethod("PullCanvasAnnotationsAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(cut.Instance, null)!;
            cut.Instance.GetType().GetMethod("StateHasChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(cut.Instance, null);
        });

        cut.Find("[data-testid='document-print-preview-page-total']").TextContent.Should().Be("79 pages", "the header names the pages the list beside it shows");
        cut.Find("[data-testid='document-print-preview-page-of']").TextContent.Should().Contain("79");
        cut.Find("[data-testid='document-print-preview-page-input']").GetAttribute("max").Should().Be("79");
        cut.Find("[data-testid='document-print-preview-info-pages']").TextContent.Should().Be("79");
    }

    [Fact]
    public async Task Host_AnAttachBeforeTheMount_CompletesOnlyWhenTheEngineIsMounted_AndFalseWhenDisposedFirst()
    {
        // A host without a document never mounts: the attach must stay pending (not report a success that did not happen) and end false on dispose.
        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters.Add(p => p.Document, null));
        var pending = cut.Instance.AttachPageThumbnailsAsync(new ElementReference("nav-1"));
        pending.IsCompleted.Should().BeFalse("nothing is mounted yet");

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
        (await pending).Should().BeFalse("a host that died before the mount never attached");
        (await cut.Instance.AttachPageThumbnailsAsync(new ElementReference("nav-2"))).Should().BeFalse("a disposed host attaches nothing");
    }
}
