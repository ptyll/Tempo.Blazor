using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Interfaces;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor.CanvasEngine;

public sealed class CanvasEngineHostRenderTests : LocalizationTestBase
{
    private const string InteropModulePath = "./_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs";

    [Fact]
    public void CanvasEngineHost_RendersCanvasStackAccessibilityMirrorAndHiddenInput()
    {
        SetupCanvasModule();
        var document = DocumentEditorDocument.Empty("canvas-host-render");

        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, document)
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        cut.Find("[data-testid='document-canvas-engine-host']")
            .GetAttribute("data-canvas-engine-ready")
            .Should()
            .BeOneOf("false", "true");
        cut.Find("[data-testid='document-canvas-engine-root']").Should().NotBeNull();
        cut.Find("[data-testid='document-canvas-page']").Should().NotBeNull();
        cut.FindAll("[data-canvas-layer]").Should().HaveCount(6);
        cut.Find("[data-canvas-layer='page-background']").Should().NotBeNull();
        cut.Find("[data-canvas-layer='selection-caret']").Should().NotBeNull();
        cut.Find("[data-testid='document-canvas-a11y-mirror']")
            .GetAttribute("role")
            .Should()
            .Be("document");
        cut.Find("[data-testid='document-canvas-hidden-input']")
            .TagName
            .Should()
            .Be("TEXTAREA");
    }

    [Fact]
    public void CanvasEngineHost_RendersTheRulerSlot_AsTheSiblingBeforeTheHost_NotInsideTheHostScroller()
    {
        // Phase 14: the ruler sticks to the document region (bounded frame) or to the window (flowing editor). The host is a horizontal scroller
        // (overflow-x: auto => a scroll container), and a sticky element inside a scroll container sticks to THAT container, which never scrolls
        // vertically - so the ruler must live in a slot OUTSIDE the host. The engine finds the slot as the previous sibling of the host.
        SetupCanvasModule();
        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, DocumentEditorDocument.Empty("canvas-host-ruler-slot"))
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        var host = cut.Find("[data-testid='document-canvas-engine-host']");
        var slot = host.PreviousElementSibling;
        slot.Should().NotBeNull();
        slot!.ClassList.Should().Contain("tm-document-canvas-ruler-slot");
        slot.GetAttribute("data-canvas-ruler-slot").Should().Be("true");
        slot.GetAttribute("data-testid").Should().Be("document-canvas-ruler-slot");
        host.QuerySelector("[data-canvas-ruler-slot]").Should().BeNull("the slot is not a descendant of the host scroller");
    }

    [Fact]
    public void CanvasEngineHost_HandsTheRulerSlotAndTheLocalizedPickerLabelsToTheMount()
    {
        // Phase 14 fix round: the slot travels as an element reference (the sibling probe is only the fallback of a bare caller), and the two ruler pickers
        // are named from the localizer - they are focusable buttons, an unnamed one is an accessibility defect.
        var module = SetupCanvasModule();
        Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, DocumentEditorDocument.Empty("canvas-host-ruler-labels"))
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        var mount = module.Invocations.First(invocation => invocation.Identifier == "mount");
        mount.Arguments.Should().HaveCount(6, "host, mount, model, options, dotnet ref and the ruler slot");
        mount.Arguments[5].Should().NotBeNull("the slot is passed as an element reference");
        var options = mount.Arguments[3]?.ToString() ?? string.Empty;
        options.Should().Contain("\"rulerLabels\"").And.Contain("Tab stop type").And.Contain("Tab stop leader");
    }

    [Fact]
    public void TmDocumentEditor_CanvasEnginePreview_RendersCanvasHostOnly()
    {
        SetupCanvasModule();
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedEmptyDocument("canvas-editor-empty");

        var cut = Render<TmDocumentEditor>(parameters => parameters
            .Add(p => p.DocumentId, "canvas-editor-empty")
            .Add(p => p.Provider, provider));

        cut.WaitForAssertion(() =>
            cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        cut.Find(".tm-document-editor")
            .GetAttribute("data-render-engine")
            .Should()
            .Be("CanvasEnginePreview");
        cut.FindAll("[data-testid='document-wysiwyg-host']").Should().BeEmpty();
        cut.FindAll("[data-testid='document-core-engine-host']").Should().BeEmpty();
    }

    [Fact]
    public void TmDocumentEditor_DefaultRenderEngine_RendersCanvasHostAfterPhase25Cutover()
    {
        SetupCanvasModule();
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedEmptyDocument("canvas-editor-default");

        var cut = Render<TmDocumentEditor>(parameters => parameters
            .Add(p => p.DocumentId, "canvas-editor-default")
            .Add(p => p.Provider, provider));

        cut.WaitForAssertion(() =>
            cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        cut.Find(".tm-document-editor")
            .GetAttribute("data-render-engine")
            .Should()
            .Be("CanvasEnginePreview");
        cut.Find(".tm-document-editor")
            .GetAttribute("data-render-engine-requested")
            .Should()
            .BeNull();
        cut.FindAll("[data-testid='document-wysiwyg-host']").Should().BeEmpty();
        cut.FindAll("[data-testid='document-core-engine-host']").Should().BeEmpty();
    }

    [Fact]
    public void TmDocumentEditor_ExplicitLegacyRenderEngine_IsIgnoredAfterCanvasCutover()
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedEmptyDocument("canvas-editor-legacy-compat");

#pragma warning disable CS0618
        var cut = RenderDocumentEditor(parameters => parameters
            .Add(p => p.DocumentId, "canvas-editor-legacy-compat")
            .Add(p => p.Provider, provider)
            .Add(p => p.RenderEngine, DocumentEditorRenderEngine.Legacy));
#pragma warning restore CS0618

        cut.WaitForAssertion(() =>
            cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());

        cut.Find(".tm-document-editor")
            .GetAttribute("data-render-engine")
            .Should()
            .Be("CanvasEnginePreview");
        cut.Find(".tm-document-editor")
            .GetAttribute("data-render-engine-requested")
            .Should()
            .BeNull();
        cut.FindAll("[data-testid='document-wysiwyg-host']").Should().BeEmpty();
        cut.FindAll("[data-testid='document-core-engine-host']").Should().BeEmpty();
    }

    [Fact]
    public async Task CanvasEngineHost_DisposeAsync_DisposesJavaScriptHandle()
    {
        var module = SetupCanvasModule();
        var document = DocumentEditorDocument.Empty("canvas-host-dispose");

        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, document)
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        cut.WaitForAssertion(() => cut.Instance.IsReady.Should().BeTrue());
        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

        module.Invocations.Any(invocation =>
            invocation.Identifier == "dispose" &&
            invocation.Arguments.Count == 1 &&
            invocation.Arguments[0]?.ToString() == "canvas-host-test-handle")
            .Should()
            .BeTrue();
    }

    [Fact]
    public void CanvasEngineHost_ResolvesProviderAssetUrls_IntoMountedModel()
    {
        var module = SetupCanvasModule();
        var resolver = new CountingImageUrlResolver { UrlToReturn = "data:image/png;base64,RESOLVEDBITMAP" };
        var document = DocumentEditorDocument.Empty("canvas-host-assets");
        document.Assets.Add(new DocumentImageAsset { Id = "asset-1", Source = DocumentImageSource.Asset });

        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, document)
            .Add(p => p.ImageUrlResolver, resolver)
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        cut.WaitForAssertion(() => cut.Instance.IsReady.Should().BeTrue());

        var mountCall = module.Invocations.First(invocation => invocation.Identifier == "mount");
        var modelJson = mountCall.Arguments[2]?.ToString() ?? string.Empty;
        modelJson.Should().Contain("data:image/png;base64,RESOLVEDBITMAP",
            because: "the host must resolve provider asset URLs into the model the engine renders");
        resolver.CallCount.Should().Be(1, because: "each asset URL is resolved once and cached");
        // The seed asset carried no URL of its own — proof the value came from the resolver.
        document.Assets[0].Url.Should().BeNullOrEmpty();
    }

    [Fact]
    public void CanvasEngineHost_WithoutResolver_MountsWithoutResolvingAssets()
    {
        var module = SetupCanvasModule();
        var document = DocumentEditorDocument.Empty("canvas-host-assets-no-resolver");
        document.Assets.Add(new DocumentImageAsset { Id = "asset-1", Source = DocumentImageSource.Asset });

        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, document)
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        cut.WaitForAssertion(() => cut.Instance.IsReady.Should().BeTrue());
        module.Invocations.Any(invocation => invocation.Identifier == "mount").Should().BeTrue();
    }

    [Fact]
    public void CanvasEngineHost_ReassertsTrackChanges_AgainstMountedEngine()
    {
        // Mount-time race (20D carry-forward): a TrackChangesEnabled flip landing while the
        // awaited mount was in flight was dropped by SetTrackChangesEnabledAsync (_handle
        // still null), and the engine's updateOptions() ignores trackChanges (N192) — the
        // stale mount-time value would persist for the mount's life. The host must re-assert
        // the current parameter against the now-live engine; the call is idempotent.
        var module = SetupCanvasModule();
        var document = DocumentEditorDocument.Empty("canvas-host-track-changes");

        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, document)
            .Add(p => p.TrackChangesEnabled, true)
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));

        cut.WaitForAssertion(() => cut.Instance.IsReady.Should().BeTrue());

        module.Invocations.Any(invocation =>
                invocation.Identifier == "setTrackChangesEnabled" &&
                invocation.Arguments.Count >= 2 &&
                Equals(invocation.Arguments[1], true))
            .Should().BeTrue(
                "the host must re-assert trackChanges on the mounted engine — updateOptions() ignores the flag");
        module.Invocations.Any(invocation =>
                invocation.Identifier == "setReviewDisplayMode" &&
                invocation.Arguments.Count >= 2 &&
                Equals(invocation.Arguments[1], "AllMarkup"))
            .Should().BeTrue(
                "reviewDisplayMode sits inside the same mount-only trackChanges options — same race, same re-assert");
    }

    private sealed class CountingImageUrlResolver : IDocumentImageUrlResolver
    {
        public int CallCount;

        public string UrlToReturn { get; set; } = "data:image/png;base64,RESOLVED";

        public Task<string> ResolveUrlAsync(string documentId, string assetId, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref CallCount);
            return Task.FromResult(UrlToReturn);
        }
    }

    private static DocumentEditorDocument DocumentWithText(string text)
    {
        var document = DocumentEditorDocument.Empty("canvas-host-preserve");
        document.Blocks.Add(new DocumentBlock
        {
            Id = "p1",
            Type = DocumentBlockType.Paragraph,
            Content = new ParagraphBlockContent { Inlines = [new TextRun { Text = text }] }
        });
        return document;
    }

    private static bool? PreserveSelectionOf(Bunit.JSRuntimeInvocation invocation)
        => invocation.Arguments.Count > 2 && invocation.Arguments[2] is { } options
            ? (bool?)options.GetType().GetProperty("preserveSelection")!.GetValue(options)
            : null;

    [Fact]
    public async Task ModelPush_AsksTheEngineToKeepTheCaret_OnlyForTheMirrorRefreshAfterAPanelEdit()
    {
        var module = SetupCanvasModule();
        module.SetupVoid("replaceModel", _ => true).SetVoidResult();
        module.SetupVoid("setOptions", _ => true).SetVoidResult();
        var cut = Render<TmDocumentCanvasEngineHost>(parameters => parameters
            .Add(p => p.Document, DocumentWithText("one"))
            .Add(p => p.AriaLabel, "Document editor")
            .Add(p => p.InputAriaLabel, "Document editor"));
        cut.WaitForAssertion(() => cut.Instance.IsReady.Should().BeTrue());
        List<bool?> Pushes() => module.Invocations.Where(i => i.Identifier == "replaceModel").Select(PreserveSelectionOf).ToList();
        var before = Pushes().Count;

        // An ordinary document swap (accept / reject, a template, a version preview ...): the engine starts from its own selection.
        cut.Render(parameters => parameters.Add(p => p.Document, DocumentWithText("two")));
        cut.WaitForAssertion(() => Pushes().Count.Should().Be(before + 1));
        Pushes().Last().Should().Be(false);

        // The mirror refresh after a panel edit: one push keeps the caret ...
        cut.Instance.PreserveSelectionOnNextModelPush();
        cut.Render(parameters => parameters.Add(p => p.Document, DocumentWithText("three")));
        cut.WaitForAssertion(() => Pushes().Count.Should().Be(before + 2));
        Pushes().Last().Should().Be(true);

        // ... and the request does not outlive that push.
        cut.Render(parameters => parameters.Add(p => p.Document, DocumentWithText("four")));
        cut.WaitForAssertion(() => Pushes().Count.Should().Be(before + 3));
        Pushes().Last().Should().Be(false);

        // An explicit replacement (import, provider load) never preserves, even with a request pending.
        cut.Instance.PreserveSelectionOnNextModelPush();
        await cut.InvokeAsync(() => cut.Instance.ReplaceDocumentAsync(DocumentWithText("five")));
        Pushes().Last().Should().Be(false);
    }

    private BunitJSModuleInterop SetupCanvasModule()
    {
        var module = JSInterop.SetupModule(InteropModulePath);
        module.Setup<string>("mount", _ => true).SetResult("canvas-host-test-handle");
        module.Setup<bool>("isDirty", _ => true).SetResult(false);
        module.SetupVoid("markSaved", _ => true).SetVoidResult();
        module.SetupVoid("focus", _ => true).SetVoidResult();
        module.Setup<string?>("getFormattingStateJson", _ => true).SetResult("""{"bold":false,"italic":false,"underline":false,"alignment":"left"}""");
        module.Setup<string?>("getUndoStateJson", _ => true).SetResult("""{"canUndo":false,"canRedo":false}""");
        module.Setup<string?>("getSelectionStateJson", _ => true).SetResult("""{"isCollapsed":true,"pageIndex":0}""");
        module.Setup<string?>("getDiagnosticsJson", _ => true).SetResult("""{"architectureName":"CanvasDocumentEngine","pageSurfaceStrategy":"canvas-per-visible-page","pageCount":1}""");
        module.SetupVoid("dispose", _ => true).SetVoidResult();
        return module;
    }
}
