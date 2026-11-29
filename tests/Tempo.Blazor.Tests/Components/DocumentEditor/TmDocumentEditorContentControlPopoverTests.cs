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
/// Redesign plan 146c7e1b, phase 22 (decision <c>DE-POPOVER-SYNC-GENERATION</c>): the form-field popover is kept current by an asynchronous read-back of
/// the engine's selection. Two read-backs can overlap (a debounced sync, a command's fast sync, a document swap), and only the NEWEST one may write the
/// popover state - an older answer about a previous caret must never replace it. The popover is anchored to a viewport rectangle, so a scroll or resize
/// of the window closes it by design (the PhaseE9 E2E flake was exactly that: an element screenshot emulates a resize).
/// </summary>
public sealed class TmDocumentEditorContentControlPopoverTests : LocalizationTestBase
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

    private IRenderedComponent<TmDocumentEditor> RenderEditor()
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedContractDocument("doc-1");
        var cut = RenderDocumentEditor(parameters => parameters
            .Add(p => p.DocumentId, "doc-1")
            .Add(p => p.Provider, provider));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        cut.InvokeAsync(() => host.Instance.OnCanvasEngineReady("{}")).GetAwaiter().GetResult();
        return cut;
    }

    private static string SelectionOnControl(string controlId) => JsonSerializer.Serialize(new
    {
        isCollapsed = true,
        focusBlockId = "block-1",
        anchorBlockId = "block-1",
        contentControlSelected = true,
        contentControl = new { controlId, kind = "date", title = controlId, dateIso = "2026-06-05" },
        fieldAnchor = new { left = 100, top = 100, width = 80, height = 20 },
    });

    private static string? ActiveControlId(IRenderedComponent<TmDocumentEditor> cut)
        => ((DocumentFieldPopoverControl?)typeof(TmDocumentEditor).GetField("_activeCanvasContentControl", Instance)!.GetValue(cut.Instance))?.ControlId;

    [Fact]
    public async Task Sync_AnOlderSelectionAnswer_ThatLandsLast_NeverOverwritesTheNewerOne()
    {
        var cut = RenderEditor();
        var module = SetupDocumentCanvasModule();
        var phase = 0;
        // The first read-back (phase 1) stays pending until the test answers it; the second (phase 2) answers at once.
        var older = module.Setup<string?>("getSelectionStateJson", _ => Volatile.Read(ref phase) == 1);
        var newer = module.Setup<string?>("getSelectionStateJson", _ => Volatile.Read(ref phase) == 2);
        newer.SetResult(SelectionOnControl("control-newer"));
        var sync = typeof(TmDocumentEditor).GetMethod("SyncCanvasContentControlPopoverAsync", Instance)!;

        Volatile.Write(ref phase, 1);
        var first = cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        // The first read-back really is in flight: the OLDER handler took exactly that call and nothing has answered it. Without this the test could pass
        // because the first call never overlapped the second.
        older.Invocations.Should().ContainSingle("the first read-back was routed to the pending handler");
        first.IsCompleted.Should().BeFalse("the first read-back is still waiting for the engine");
        Volatile.Write(ref phase, 2);
        await cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        newer.Invocations.Should().ContainSingle("the second read-back was answered at once by the newer handler");
        first.IsCompleted.Should().BeFalse("the older answer has not landed yet");
        ActiveControlId(cut).Should().Be("control-newer", "the newer read-back already answered");

        // The older read-back answers now, about a caret that is long gone.
        older.SetResult(SelectionOnControl("control-older"));
        await first;

        ActiveControlId(cut).Should().Be("control-newer", "an answer older than the newest read-back is dropped");
    }

    [Fact]
    public async Task Sync_ThatAnswersInOrder_FollowsTheCaretFromOneControlToTheNext()
    {
        var cut = RenderEditor();
        var sync = typeof(TmDocumentEditor).GetMethod("SyncCanvasContentControlPopoverAsync", Instance)!;

        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-a"));
        await cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        ActiveControlId(cut).Should().Be("control-a");

        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-b"));
        await cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        ActiveControlId(cut).Should().Be("control-b");

        SetDocumentCanvasSelectionStateJson("""{"isCollapsed":true,"focusBlockId":"block-1","contentControlSelected":false}""");
        await cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        ActiveControlId(cut).Should().BeNull("a caret that left the control closes its popover");
    }

    [Fact]
    public async Task HandleViewportMoved_ClosesWithOutsideReason()
    {
        DocumentFloatingCloseReason? closed = null;
        var cut = Render<TmDocumentFieldPopover>(parameters => parameters
            .Add(p => p.ContentControl, new DocumentFieldPopoverControl { ControlId = "control-a", Kind = DocumentContentControlKind.Date, Title = "Renewal" })
            .Add(p => p.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, reason => closed = reason)));

        await cut.InvokeAsync(() => cut.Instance.HandleViewportMovedAsync());

        // (the guard module only calls this method for a scroll / resize outside the grace period: see field-popover-guard.test.mjs)
        closed.Should().Be(DocumentFloatingCloseReason.Outside, "a scroll or resize leaves the popover hanging over the wrong text, so it closes (field-popover-guard.mjs)");
    }
}
