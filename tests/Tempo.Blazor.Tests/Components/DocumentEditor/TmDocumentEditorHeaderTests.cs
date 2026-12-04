using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.DocumentEditor.Registry;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>The document header (phase 3, DE-1.1) in isolation: the save states, the command gating it shares with the ribbon and the slots.</summary>
public class TmDocumentEditorHeaderTests : LocalizationTestBase
{
    [Fact]
    public void DensePhoneHeader_MovesUndoAndRedoIntoTheKebab_SoTheTitleKeepsItsRoom()
    {
        var undone = 0;
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Service agreement")
            .Add(c => c.Compact, true)
            .Add(c => c.Dense, true)
            .Add(c => c.OnUndo, EventCallback.Factory.Create(this, () => undone++)));

        cut.FindAll("[data-testid='document-header-actions'] [data-testid='document-undo']").Should().BeEmpty("a 320 px row has no room for them beside the title");
        cut.FindAll("[data-testid='document-header-actions'] [data-testid='document-redo']").Should().BeEmpty();
        cut.Find("[data-testid='document-header-kebab']").Click();

        var panel = cut.Find("[data-testid='document-header-kebab-panel']");
        panel.QuerySelector("[data-testid='document-undo']").Should().NotBeNull();
        panel.QuerySelector("[data-testid='document-redo']").Should().NotBeNull();
    }

    [Fact]
    public void PrintPreviewButton_IsPressed_WhileThePreviewIsUp()
    {
        var on = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "A").Add(c => c.ShowPrintPreview, true).Add(c => c.PrintPreviewActive, true));
        var off = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "A").Add(c => c.ShowPrintPreview, true).Add(c => c.PrintPreviewActive, false));

        on.Find("[data-testid='document-header-print-preview']").GetAttribute("aria-pressed").Should().Be("true");
        off.Find("[data-testid='document-header-print-preview']").GetAttribute("aria-pressed").Should().Be("false");
    }

    [Fact]
    public void CompactHeader_WithoutDense_KeepsUndoAndRedoOnTheRow()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.Compact, true));

        cut.FindAll("[data-testid='document-header-actions'] [data-testid='document-undo']").Should().HaveCount(1);
        cut.FindAll("[data-testid='document-header-actions'] [data-testid='document-redo']").Should().HaveCount(1);
    }

    [Fact]
    public void NoSaveYet_ShowsNoStatus()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora"));

        cut.Find("[data-testid='document-header-status']").GetAttribute("data-state").Should().Be("none");
        cut.Find("[data-testid='document-header-status']").TextContent.Trim().Should().BeEmpty();
    }

    [Theory]
    [InlineData(true, false, "saving", "Saving")]
    [InlineData(false, true, "dirty", "Unsaved changes")]
    public void StatusFollowsTheSaveState(bool saving, bool dirty, string state, string text)
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.IsSaving, saving)
            .Add(c => c.IsDirty, dirty)
            .Add(c => c.LastSavedAt, DateTimeOffset.UtcNow));

        var status = cut.Find("[data-testid='document-header-status']");
        status.GetAttribute("data-state").Should().Be(state, "saving beats dirty beats saved");
        status.TextContent.Should().Contain(text);
    }

    [Fact]
    public void Saved_ShowsTheLastSavedTimeUnderTheStableTestId()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.LastSavedAt, new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero)));

        cut.Find("[data-testid='document-last-saved']").TextContent.Should().Contain("Last saved");
        cut.Find("[data-testid='document-header-status']").GetAttribute("data-state").Should().Be("saved");
    }

    // Phase 18: the save time is a RELATIVE stamp ("Last saved 2 min ago") re-read from the TimeProvider once a minute while the document is saved,
    // with the absolute moment in the title. The stamp is not in a live region, so a tick is never announced.
    [Fact]
    public void Saved_ShowsARelativeStamp_ThatAdvancesWithTheClock_AndKeepsTheAbsoluteMomentInTheTitle()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero));
        Services.AddSingleton<TimeProvider>(clock);
        var savedAt = clock.GetUtcNow();
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.LastSavedAt, savedAt));

        var stamp = cut.Find("[data-testid='document-last-saved']");
        stamp.TextContent.Should().Be("Last saved just now");
        stamp.GetAttribute("title").Should().NotBeNullOrWhiteSpace("the absolute moment rides the title");
        stamp.GetAttribute("title").Should().Contain("2026");

        clock.Advance(TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-last-saved']").TextContent.Should().Be("Last saved 2 min ago"));

        cut.FindAll("[aria-live], [role='status'], [role='alert']").Should().BeEmpty("the minute tick is never announced");
    }

    [Fact]
    public void TheStampFollowsTheSavedState_AndItsTimerIsReleasedWithTheComponent()
    {
        var clock = new SpyTimeProvider(new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero));
        Services.AddSingleton<TimeProvider>(clock);
        var unsaved = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.IsDirty, true).Add(c => c.LastSavedAt, clock.GetUtcNow()));
        unsaved.FindAll("[data-testid='document-last-saved']").Should().BeEmpty("a dirty document shows the unsaved state, not the save time");

        var stamp = Render<TmDocumentSavedStamp>(p => p.Add(c => c.LastSavedAt, clock.GetUtcNow()).Add(c => c.DataTestId, "stamp"));
        clock.Timers.Count(timer => !timer.Disposed).Should().Be(1, "one running timer while the stamp is on screen");

        stamp.Instance.Dispose();

        clock.Timers.Should().OnlyContain(timer => timer.Disposed, "disposing the component disposes its timer");
    }

    [Fact]
    public void TheStampOfAMissingSaveTime_RendersNothing_AndRunsNoTimer()
    {
        var clock = new SpyTimeProvider(new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero));
        Services.AddSingleton<TimeProvider>(clock);

        var stamp = Render<TmDocumentSavedStamp>();

        stamp.Markup.Trim().Should().BeEmpty();
        clock.Timers.Should().BeEmpty();
    }

    [Fact]
    public void ANewSaveTime_RePhasesTheTimer_SoTheNextTickIsTheMinuteBoundaryAfterThatSave()
    {
        var clock = new SpyTimeProvider(new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero));
        Services.AddSingleton<TimeProvider>(clock);
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.LastSavedAt, clock.GetUtcNow()));
        clock.Advance(TimeSpan.FromSeconds(50));

        cut.Render(p => p.Add(c => c.Title, "Aurora").Add(c => c.LastSavedAt, clock.GetUtcNow()));

        clock.Timers.Count(timer => !timer.Disposed).Should().Be(1, "the first timer was replaced, not leaked");
        clock.Timers.Last().DueTime.Should().Be(TimeSpan.FromMinutes(1), "a fresh save is 'just now' for a whole minute");
        clock.Timers.First().Disposed.Should().BeTrue();
    }

    [Fact]
    public void TheStampUsesTheWholeJustNowSentence_AndNeverCaseFoldsTheFormatterOutput()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 5, 22, 10, 24, 0, TimeSpan.Zero));
        Services.AddSingleton<TimeProvider>(clock);
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.LastSavedAt, clock.GetUtcNow()));
        cut.Find("[data-testid='document-last-saved']").TextContent.Should().Be("Last saved just now");

        clock.Advance(TimeSpan.FromMinutes(3));

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-last-saved']").TextContent.Should().Be("Last saved 3 min ago"));
    }

    private sealed class SpyTimeProvider(DateTimeOffset start) : FakeTimeProvider(start)
    {
        public List<SpyTimer> Timers { get; } = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var spy = new SpyTimer(base.CreateTimer(callback, state, dueTime, period), dueTime);
            Timers.Add(spy);
            return spy;
        }
    }

    private sealed class SpyTimer(ITimer inner, TimeSpan dueTime) : ITimer
    {
        public TimeSpan DueTime { get; } = dueTime;
        public bool Disposed { get; private set; }
        public bool Change(TimeSpan dueTime, TimeSpan period) => inner.Change(dueTime, period);
        public void Dispose() { Disposed = true; inner.Dispose(); }
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }

    [Fact]
    public void ReadOnly_DisablesSaveUndoAndRedo_WithAReasonInTheTooltip()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.ReadOnly, true)
            .Add(c => c.CanUndo, true)
            .Add(c => c.CanRedo, true));

        foreach (var id in new[] { "document-save", "document-undo", "document-redo" })
        {
            var button = cut.Find($"[data-testid='{id}']");
            // Decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE (widened to the header): aria-disabled stop, the reason as its description, no native title.
            button.GetAttribute("aria-disabled").Should().Be("true", $"{id} is unavailable in a read-only editor");
            button.HasAttribute("disabled").Should().BeFalse($"{id}: a native disabled button would leave the Tab order and hide its reason");
            button.HasAttribute("title").Should().BeFalse($"{id}: the native title is not the carrier of the reason");
            button.AccessibleDescription().Should().Be("Read-only document", $"{id} states why");
            button.GetAttribute("data-tm-reason").Should().Be("Read-only document");
        }
    }

    [Fact]
    public void Commands_RaiseTheirCallbacks_WhenEnabled()
    {
        var raised = new List<string>();
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.CanUndo, true)
            .Add(c => c.CanRedo, true)
            .Add(c => c.ShowPrintPreview, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.OnSearch, () => { raised.Add("search"); })
            .Add(c => c.OnUndo, () => { raised.Add("undo"); })
            .Add(c => c.OnRedo, () => { raised.Add("redo"); })
            .Add(c => c.OnSave, () => { raised.Add("save"); })
            .Add(c => c.OnOpenPrintPreview, () => { raised.Add("preview"); })
            .Add(c => c.OnExportPdf, () => { raised.Add("pdf"); }));

        foreach (var id in new[] { "document-header-search", "document-undo", "document-redo", "document-header-print-preview", "document-header-export-pdf", "document-save" })
        {
            cut.Find($"[data-testid='{id}']").Click();
        }

        raised.Should().Equal("search", "undo", "redo", "preview", "pdf", "save");
    }

    [Fact]
    public void Save_IsDisabledWhileASaveIsInFlight()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.IsSaving, true));

        var save = cut.Find("[data-testid='document-save']");
        save.IsUnavailable().Should().BeTrue();
        save.AccessibleDescription().Should().Be("Command is already running");
    }

    [Fact]
    public void PrintPreviewAndPdf_AreOfferedOnlyWithTheirCapability()
    {
        var bare = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora"));
        bare.FindAll("[data-testid='document-header-print-preview']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-header-export-pdf']").Should().BeEmpty();

        var capable = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.ShowPrintPreview, true)
            .Add(c => c.PrintPreviewActive, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.IsExportingPdf, true));
        capable.Find("[data-testid='document-header-print-preview']").GetAttribute("aria-pressed").Should().Be("true");
        capable.Find("[data-testid='document-header-export-pdf']").IsUnavailable().Should().BeTrue("an export is in flight");
        capable.Find("[data-testid='document-header-export-pdf']").GetAttribute("aria-busy").Should().Be("true");
    }

    [Fact]
    public void IconOnlyActions_KeepTheirAccessibleName()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.ShowPrintPreview, true));

        // The visible label may be dropped by a container query on a narrow header; the name must not go with it.
        foreach (var id in new[] { "document-header-search", "document-header-print-preview", "document-save" })
        {
            cut.Find($"[data-testid='{id}']").GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace($"{id} is named for assistive technology");
        }
    }

    [Fact]
    public void Commands_AdvertiseTheirShortcuts()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.CanUndo, true).Add(c => c.CanRedo, true));

        cut.Find("[data-testid='document-undo']").GetAttribute("aria-keyshortcuts").Should().Be("Control+Z");
        cut.Find("[data-testid='document-redo']").GetAttribute("aria-keyshortcuts").Should().Be("Control+Y Control+Shift+Z");
        cut.Find("[data-testid='document-save']").GetAttribute("aria-keyshortcuts").Should().Be("Control+S");
        cut.FindAll("[aria-disabled]").Should().BeEmpty("an enabled header has no aria-disabled at all");
    }

    [Fact]
    public void ModeLabel_AndSubtitle_RenderOnlyWhenGiven()
    {
        var plain = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora"));
        plain.FindAll("[data-testid='document-header-mode']").Should().BeEmpty();
        plain.FindAll("[data-testid='document-header-subtitle']").Should().BeEmpty();

        var both = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.Subtitle, "Draft")
            .Add(c => c.ModeLabel, "Previewing version 2"));
        both.Find("[data-testid='document-header-mode']").TextContent.Should().Be("Previewing version 2");
        both.Find("[data-testid='document-header-subtitle']").TextContent.Should().Be("Draft");
    }

    [Fact]
    public void HostSlots_Render_AndTheHeaderIsAGroupLandmarkForF6()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.HeaderStart, (RenderFragment)(b => b.AddMarkupContent(0, "<i data-testid='slot-start'></i>")))
            .Add(c => c.HeaderActions, (RenderFragment)(b => b.AddMarkupContent(0, "<i data-testid='slot-end'></i>"))));

        cut.Find("[data-testid='document-header-start'] [data-testid='slot-start']").Should().NotBeNull();
        cut.Find("[data-testid='document-header-host-actions'] [data-testid='slot-end']").Should().NotBeNull();
        var header = cut.Find("[data-testid='document-header']");
        header.GetAttribute("role").Should().Be("group");
        header.GetAttribute("data-focus-region").Should().Be("header");
        header.GetAttribute("aria-label").Should().Be("Document header");
    }

    // Phase 39 (DE-RIBBON-DISABLED-REASON-ACCESSIBLE widened to Print preview / Export PDF / the kebab; TOOLBAR-DISABLED-REASON-CORE): no quick action of the header is a natively
    // disabled button with a native title - a disabled one is an aria-disabled stop described by its reason.

    private static DocumentEditorCommandRegistry RegistryWithout(params string[] disabled)
    {
        var registry = new DocumentEditorCommandRegistry();
        foreach (var name in new[] { "save", "undo", "redo", "openPrintPreview", "exportPdf" })
        {
            var enabled = !disabled.Contains(name);
            registry.Register(new FuncDocumentEditorCommandEntry(name, affectsData: false, computeEnabled: _ => enabled, execute: (_, _) => Task.CompletedTask));
        }

        registry.RefreshAllAsync(new DocumentEditorCommandContext()).GetAwaiter().GetResult();
        return registry;
    }

    [Fact]
    public void ADisabledExportPdf_IsAnAriaDisabledStop_DescribedByWhyItIsBusy()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.CanExportPdf, true).Add(c => c.IsExportingPdf, true));

        var export = cut.Find("[data-testid='document-header-export-pdf']");
        export.GetAttribute("aria-disabled").Should().Be("true");
        export.HasAttribute("disabled").Should().BeFalse("a native disabled button would leave the Tab order and hide its reason");
        export.HasAttribute("title").Should().BeFalse("the native title is not the carrier of the reason");
        export.GetAttribute("aria-label").Should().Be("Print to PDF", "disabled, the name is the plain label");
        export.AccessibleDescription().Should().Be("Command is already running");
        export.GetAttribute("aria-busy").Should().Be("true");
        export.GetAttribute("data-command").Should().Be("exportPdf");
    }

    [Fact]
    public void ADisabledPrintPreview_StatesTheRegistryReason_AndStaysPressedWhileTheLayoutIsUp()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.ShowPrintPreview, true)
            .Add(c => c.PrintPreviewActive, true)
            .Add(c => c.CommandRegistry, RegistryWithout("openPrintPreview")));

        var preview = cut.Find("[data-testid='document-header-print-preview']");
        preview.GetAttribute("aria-disabled").Should().Be("true");
        preview.HasAttribute("disabled").Should().BeFalse();
        preview.HasAttribute("title").Should().BeFalse();
        preview.AccessibleDescription().Should().Be("Command is unavailable");
        preview.GetAttribute("aria-pressed").Should().Be("true");
        preview.GetAttribute("data-command").Should().Be("openPrintPreview");
    }

    [Fact]
    public void AnEnabledPrintPreviewAndExport_AreOrdinaryButtons_WithTheirTitle()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p.Add(c => c.Title, "Aurora").Add(c => c.ShowPrintPreview, true).Add(c => c.CanExportPdf, true));

        foreach (var id in new[] { "document-header-print-preview", "document-header-export-pdf" })
        {
            var button = cut.Find($"[data-testid='{id}']");
            button.HasAttribute("aria-disabled").Should().BeFalse(id);
            button.HasAttribute("disabled").Should().BeFalse(id);
            button.GetAttribute("title").Should().NotBeNullOrWhiteSpace(id);
            button.QuerySelector(".tm-toolbar-btn-reason").Should().BeNull(id);
        }
    }

    [Fact]
    public void TheKebabQuickActions_AreAriaDisabledStops_NotNativeDisabledButtons()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Service agreement")
            .Add(c => c.Compact, true)
            .Add(c => c.Dense, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.IsExportingPdf, true));
        cut.Find("[data-testid='document-header-kebab']").Click();

        var panel = cut.Find("[data-testid='document-header-kebab-panel']");
        foreach (var (id, reason) in new[] { ("document-undo", "Nothing to undo"), ("document-redo", "Nothing to redo"), ("document-header-export-pdf", "Command is already running") })
        {
            var item = panel.QuerySelector($"[data-testid='{id}']")!;
            item.GetAttribute("aria-disabled").Should().Be("true", id);
            item.HasAttribute("disabled").Should().BeFalse($"{id}: a native disabled button leaves the Tab order");
            item.HasAttribute("title").Should().BeFalse(id);
            item.AccessibleDescription().Should().Be(reason, id);
        }
    }

    [Fact]
    public void ADisabledKebabItem_RunsNothing_AndAnEnabledOneRunsItsCommandAndClosesTheKebab()
    {
        var exported = 0;
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Service agreement")
            .Add(c => c.Compact, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.OnExportPdf, () => { exported++; }));
        cut.Find("[data-testid='document-header-kebab']").Click();
        cut.Find("[data-testid='document-header-kebab-panel'] [data-testid='document-header-export-pdf']").Click();

        exported.Should().Be(1);
        cut.FindAll("[data-testid='document-header-kebab-panel']").Should().BeEmpty("running an item closes the kebab");

        var busy = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Service agreement")
            .Add(c => c.Compact, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.IsExportingPdf, true)
            .Add(c => c.OnExportPdf, () => { exported++; }));
        busy.Find("[data-testid='document-header-kebab']").Click();
        busy.Find("[data-testid='document-header-kebab-panel'] [data-testid='document-header-export-pdf']").Click();

        exported.Should().Be(1, "a disabled item runs nothing");
        busy.FindAll("[data-testid='document-header-kebab-panel']").Should().HaveCount(1, "and keeps the kebab open so the reason can be read");
    }

    [Fact]
    public void NoQuickActionOfTheHeader_IsANativeDisabledButtonWithATitle()
    {
        var cut = Render<TmDocumentEditorHeader>(p => p
            .Add(c => c.Title, "Aurora")
            .Add(c => c.ReadOnly, true)
            .Add(c => c.ShowPrintPreview, true)
            .Add(c => c.CanExportPdf, true)
            .Add(c => c.IsExportingPdf, true)
            .Add(c => c.CommandRegistry, RegistryWithout("openPrintPreview", "exportPdf", "save", "undo", "redo")));

        cut.FindAll("[data-testid='document-header'] button[disabled]").Should().BeEmpty("a disabled quick action is an aria-disabled stop, never a native disabled button");
    }
}
