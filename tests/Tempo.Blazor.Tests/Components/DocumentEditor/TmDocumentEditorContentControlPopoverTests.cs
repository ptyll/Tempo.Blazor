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

    // Phase 40 regression (decision DE-FIELD-POPOVER-DISMISSED-KEY): Escape on the field popover closed it and the NEXT selection sync - still reporting the caret in the same field - opened it
    // again, so a reader could never dismiss it. A dismissed field stays dismissed until the selection reports another field (or none).
    private static Task CloseContentControl(IRenderedComponent<TmDocumentEditor> cut, DocumentFloatingCloseReason reason)
        => cut.InvokeAsync(() => (Task)typeof(TmDocumentEditor).GetMethod("CloseCanvasContentControlPopoverAsync", Instance)!.Invoke(cut.Instance, [reason])!);

    private static Task Sync(IRenderedComponent<TmDocumentEditor> cut)
        => cut.InvokeAsync(() => (Task)typeof(TmDocumentEditor).GetMethod("SyncCanvasContentControlPopoverAsync", Instance)!.Invoke(cut.Instance, null)!);

    [Theory]
    [InlineData(DocumentFloatingCloseReason.Escape)]
    [InlineData(DocumentFloatingCloseReason.Button)]
    [InlineData(DocumentFloatingCloseReason.Outside)]
    public async Task ADismissedField_IsNotReopenedBy_TheNextSyncOfTheSameField(DocumentFloatingCloseReason reason)
    {
        var cut = RenderEditor();
        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-a"));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a");

        await CloseContentControl(cut, reason);
        await Sync(cut);
        await Sync(cut);

        ActiveControlId(cut).Should().BeNull("the reader dismissed the popover of the field the caret is still in");
    }

    [Fact]
    public async Task ADismissedField_ComesBack_OnlyAfterTheCaretWasInAnotherFieldOrNone()
    {
        var cut = RenderEditor();
        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-a"));
        await Sync(cut);
        await CloseContentControl(cut, DocumentFloatingCloseReason.Escape);

        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-b"));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-b", "another field is not the dismissed one");

        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-a"));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a", "the memory was cleared by the visit to the other field");

        await CloseContentControl(cut, DocumentFloatingCloseReason.Escape);
        SetDocumentCanvasSelectionStateJson("""{"isCollapsed":true,"focusBlockId":"block-1","contentControlSelected":false}""");
        await Sync(cut);
        SetDocumentCanvasSelectionStateJson(SelectionOnControl("control-a"));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a", "a caret that left every field cleared the memory too");
    }

    private static string SelectionOnControlAt(string controlId, int offset) => JsonSerializer.Serialize(new
    {
        isCollapsed = true,
        focusBlockId = "block-1",
        focusOffset = offset,
        anchorBlockId = "block-1",
        anchorOffset = offset,
        contentControlSelected = true,
        contentControl = new { controlId, kind = "date", title = controlId, dateIso = "2026-06-05" },
        fieldAnchor = new { left = 100, top = 100, width = 80, height = 20 },
    });

    [Fact]
    public async Task ADismissedField_ReopensWhenTheCaretMovesInsideTheSameField()
    {
        var cut = RenderEditor();
        SetDocumentCanvasSelectionStateJson(SelectionOnControlAt("control-a", 3));
        await Sync(cut);
        await CloseContentControl(cut, DocumentFloatingCloseReason.Escape);

        SetDocumentCanvasSelectionStateJson(SelectionOnControlAt("control-a", 3));
        await Sync(cut);
        ActiveControlId(cut).Should().BeNull("same field, same caret: still dismissed");

        SetDocumentCanvasSelectionStateJson(SelectionOnControlAt("control-a", 5));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a", "a click or a caret move inside the same field reopens it");
    }

    [Fact]
    public async Task AViewportClose_RecordsNoDismissal_SoTheNextSyncOfTheSameFieldReopens()
    {
        var cut = RenderEditor();
        SetDocumentCanvasSelectionStateJson(SelectionOnControlAt("control-a", 3));
        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a");

        await CloseContentControl(cut, DocumentFloatingCloseReason.Viewport);
        ActiveControlId(cut).Should().BeNull("the scroll closed it");

        await Sync(cut);
        ActiveControlId(cut).Should().Be("control-a", "a scroll is not the reader dismissing the field");
    }

    [Fact]
    public async Task ASyncThatWasInFlightWhenThePopoverWasDismissed_CannotReopenIt()
    {
        var cut = RenderEditor();
        var module = SetupDocumentCanvasModule();
        var phase = 0;
        var pending = module.Setup<string?>("getSelectionStateJson", _ => Volatile.Read(ref phase) == 1);
        var sync = typeof(TmDocumentEditor).GetMethod("SyncCanvasContentControlPopoverAsync", Instance)!;

        Volatile.Write(ref phase, 1);
        var inFlight = cut.InvokeAsync(() => (Task)sync.Invoke(cut.Instance, null)!);
        pending.Invocations.Should().ContainSingle("the read-back is in flight");

        await CloseContentControl(cut, DocumentFloatingCloseReason.Escape);
        pending.SetResult(SelectionOnControl("control-a"));
        await inFlight;

        ActiveControlId(cut).Should().BeNull("an answer to a question asked before the dismissal is dropped");
    }

    [Fact]
    public async Task HandleViewportMoved_ClosesWithViewportReason()
    {
        DocumentFloatingCloseReason? closed = null;
        var cut = Render<TmDocumentFieldPopover>(parameters => parameters
            .Add(p => p.ContentControl, new DocumentFieldPopoverControl { ControlId = "control-a", Kind = DocumentContentControlKind.Date, Title = "Renewal" })
            .Add(p => p.OnClose, EventCallback.Factory.Create<DocumentFloatingCloseReason>(this, reason => closed = reason)));

        await cut.InvokeAsync(() => cut.Instance.HandleViewportMovedAsync());

        // (the guard module only calls this method for a scroll / resize outside the grace period: see field-popover-guard.test.mjs)
        closed.Should().Be(DocumentFloatingCloseReason.Viewport, "a scroll or resize leaves the popover hanging over the wrong text, so it closes (field-popover-guard.mjs)");
    }
}
