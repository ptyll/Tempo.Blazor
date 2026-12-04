using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign plan 146c7e1b, phase 29 review: the header's Save / Undo / Redo are aria-disabled stops that state their reason (decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE, widened to the header).</summary>
public sealed class DocumentReasonButtonTests : LocalizationTestBase
{
    private IRenderedComponent<TmDocumentEditorHeader> RenderHeader(Action<ComponentParameterCollectionBuilder<TmDocumentEditorHeader>>? configure = null)
        => Render<TmDocumentEditorHeader>(p =>
        {
            p.Add(c => c.Title, "Aurora");
            configure?.Invoke(p);
        });

    [Fact]
    public void AnEnabledQuickAction_IsAnOrdinaryButton_WithItsTitleHint_AndNoReasonMachinery()
    {
        var cut = RenderHeader(p => p.Add(c => c.CanUndo, true).Add(c => c.NextUndoDescription, "Typing"));

        var undo = cut.Find("[data-testid='document-undo']");
        undo.HasAttribute("aria-disabled").Should().BeFalse();
        undo.HasAttribute("disabled").Should().BeFalse();
        undo.GetAttribute("title").Should().Contain("Typing");
        undo.GetAttribute("aria-label").Should().Contain("Typing", "enabled, the name is the label with the step it would run (as before)");
        undo.QuerySelector(".tm-toolbar-btn-reason").Should().BeNull();
        undo.Attributes.Select(a => a.Name).Should().NotContain(["blazor:onkeydown", "blazor:onfocus", "blazor:onblur"], "an enabled button re-renders on none of them");
    }

    [Fact]
    public void ADisabledQuickAction_IsAnAriaDisabledStop_DescribedByItsReason_WithAPlainName()
    {
        var cut = RenderHeader();

        var undo = cut.Find("[data-testid='document-undo']");
        undo.GetAttribute("aria-disabled").Should().Be("true");
        undo.HasAttribute("disabled").Should().BeFalse();
        undo.HasAttribute("title").Should().BeFalse();
        undo.GetAttribute("aria-label").Should().Be("Undo", "disabled, the name is the plain label: the reason is the description");
        undo.AccessibleDescription().Should().Be("Nothing to undo");
        RenderHeader(p => p.Add(c => c.IsSaving, true)).Find("[data-testid='document-save']").GetAttribute("data-tm-reason-align")
            .Should().Be("end", "Save sits at the trailing edge: its card grows inward");
        cut.Find("[data-testid='document-undo']").HasAttribute("data-tm-reason-align").Should().BeFalse();
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void EnterAndSpace_OnADisabledQuickAction_RunNothing(string key)
    {
        var raised = 0;
        var cut = RenderHeader(p => p.Add(c => c.OnUndo, () => { raised++; }));

        cut.Find("[data-testid='document-undo']").KeyDown(new KeyboardEventArgs { Key = key });
        cut.Find("[data-testid='document-undo']").Click();

        raised.Should().Be(0);
        cut.Find("[data-testid='document-undo']").GetAttribute("data-tm-reason-open").Should().Be("true", "a tap shows the reason");
    }

    [Fact]
    public void Escape_DismissesTheShownReason_AndNoKeyIsEverSwallowed()
    {
        var cut = RenderHeader();
        cut.Find("[data-testid='document-undo']").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.Find("[data-testid='document-undo']").HasAttribute("data-tm-reason-dismissed").Should().BeFalse("nothing showing: nothing to dismiss");

        cut.Find("[data-testid='document-undo']").Click();
        cut.Find("[data-testid='document-undo']").Attributes.Select(a => a.Name).Should().NotContain("blazor:onkeydown:stoppropagation");
        cut.Find("[data-testid='document-undo']").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.Find("[data-testid='document-undo']").GetAttribute("data-tm-reason-dismissed").Should().Be("true");
    }

    [Fact]
    public void AModifiedEscape_DismissesNothing_AndIsNotReportedToTheEditor()
    {
        var cut = RenderHeader();
        cut.Find("[data-testid='document-undo']").Click();

        cut.Find("[data-testid='document-undo']").KeyDown(new KeyboardEventArgs { Key = "Escape", CtrlKey = true });

        var undo = cut.Find("[data-testid='document-undo']");
        undo.HasAttribute("data-tm-reason-dismissed").Should().BeFalse("Ctrl+Escape is not the dismissing key");
        undo.GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Fact]
    public void EnablingTheCommandAgain_ForgetsATappedCard_SoTheNextDisabledPeriodStartsClosed()
    {
        var cut = RenderHeader();
        cut.Find("[data-testid='document-undo']").Click();
        cut.Find("[data-testid='document-undo']").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Render(p => p.Add(c => c.CanUndo, true));
        cut.Render(p => p.Add(c => c.CanUndo, false));

        cut.Find("[data-testid='document-undo']").HasAttribute("data-tm-reason-open").Should().BeFalse();
    }

    [Fact]
    public void ASaveInFlight_AndAReadOnlyDocument_StateTheirOwnReasons()
    {
        RenderHeader(p => p.Add(c => c.IsSaving, true)).Find("[data-testid='document-save']").AccessibleDescription().Should().Be("Command is already running");
        RenderHeader(p => p.Add(c => c.ReadOnly, true)).Find("[data-testid='document-save']").AccessibleDescription().Should().Be("Read-only document");
    }
}
