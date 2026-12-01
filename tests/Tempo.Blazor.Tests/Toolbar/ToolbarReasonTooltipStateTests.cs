using System.ComponentModel;
using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Time.Testing;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.Toolbar;
using Xunit;

namespace Tempo.Blazor.Tests.Toolbar;

/// <summary>Decision TOOLBAR-REASON-STATE-SHARED (plan 146c7e1b, phase 47): ONE show / dismiss state of the reason tooltip, shared by the core toolbar and the DocumentEditor.</summary>
public sealed class ToolbarReasonTooltipStateTests
{
    [Fact]
    public void TheDocumentEditor_KeepsNoCopyOfTheState_AndTheCoreTypeIsPublicInfrastructure()
    {
        typeof(DocumentReasonButton).Assembly.GetTypes().Select(t => t.Name).Should().NotContain("DocumentReasonTooltipState");

        var type = typeof(ToolbarReasonTooltipState);
        type.IsPublic.Should().BeTrue("the DocumentEditor is another assembly: no InternalsVisibleTo, the shared state is public infrastructure");
        type.GetCustomAttribute<EditorBrowsableAttribute>()!.State.Should().Be(EditorBrowsableState.Never);
        typeof(Tempo.Blazor.Components.Toolbar.TmToolbar).Assembly.GetCustomAttributes<System.Runtime.CompilerServices.InternalsVisibleToAttribute>()
            .Select(a => a.AssemblyName).Should().NotContain("Tempo.Blazor.DocumentEditor");
    }

    [Fact]
    public void ATappedCard_ClosesAfterTheTapDuration_OnTheSuppliedTimeProvider_AndInvalidates()
    {
        var clock = new FakeTimeProvider();
        var invalidated = 0;
        using var state = new ToolbarReasonTooltipState(() => invalidated++, clock);

        state.Reveal();
        clock.Advance(TimeSpan.FromSeconds(3));
        state.Open.Should().BeTrue("the card keeps its ~4 s");
        invalidated.Should().Be(0);

        clock.Advance(TimeSpan.FromSeconds(2));
        state.Open.Should().BeFalse();
        state.Visible.Should().BeFalse();
        invalidated.Should().Be(1);
    }

    [Fact]
    public void RevealingAgain_RestartsTheTimer_AndCloseOrDisposeCancelsIt()
    {
        var clock = new FakeTimeProvider();
        var invalidated = 0;
        using var state = new ToolbarReasonTooltipState(() => invalidated++, clock);

        state.Reveal();
        clock.Advance(TimeSpan.FromSeconds(3));
        state.Reveal();
        clock.Advance(TimeSpan.FromSeconds(3));
        state.Open.Should().BeTrue("the second tap restarted the 4 s");

        state.Close();
        clock.Advance(TimeSpan.FromSeconds(10));
        invalidated.Should().Be(0, "a closed card has no timer left");

        var disposed = new ToolbarReasonTooltipState(() => invalidated++, clock);
        disposed.Reveal();
        disposed.Dispose();
        clock.Advance(TimeSpan.FromSeconds(10));
        invalidated.Should().Be(0);
    }

    [Fact]
    public void Clear_CancelsTheTimer()
    {
        var clock = new FakeTimeProvider();
        var invalidated = 0;
        using var state = new ToolbarReasonTooltipState(() => invalidated++, clock);

        state.Reveal();
        state.Clear();
        clock.Advance(TimeSpan.FromSeconds(10));

        invalidated.Should().Be(0);
    }

    [Fact]
    public void IsActivationKey_IsEnterOrSpaceWithoutAModifier()
    {
        ToolbarReasonTooltipState.IsActivationKey(new KeyboardEventArgs { Key = "Enter" }).Should().BeTrue();
        ToolbarReasonTooltipState.IsActivationKey(new KeyboardEventArgs { Key = " " }).Should().BeTrue();
        ToolbarReasonTooltipState.IsActivationKey(new KeyboardEventArgs { Key = "Enter", ShiftKey = true }).Should().BeFalse();
        ToolbarReasonTooltipState.IsActivationKey(new KeyboardEventArgs { Key = "a" }).Should().BeFalse();
    }

    [Fact]
    public void FocusHoverAndBlur_DecideVisibility_AndEscapeDismissesUntilTheNextBlurOrLeave()
    {
        using var state = new ToolbarReasonTooltipState(() => { });

        state.Visible.Should().BeFalse();
        state.OnFocus();
        state.Visible.Should().BeTrue();
        state.OnKeyDown(new KeyboardEventArgs { Key = "Escape" }).Should().BeTrue();
        state.Visible.Should().BeFalse();
        state.OnKeyDown(new KeyboardEventArgs { Key = "Escape" }).Should().BeFalse("a dismissed card has nothing left to dismiss");
        state.OnBlur();
        state.OnEnter();
        state.Visible.Should().BeTrue("a blur re-arms a dismissed card");
        state.OnLeave();
        state.Visible.Should().BeFalse();
    }

    [Fact]
    public void AModifiedEscape_DismissesNothing()
    {
        using var state = new ToolbarReasonTooltipState(() => { });
        state.OnFocus();

        state.OnKeyDown(new KeyboardEventArgs { Key = "Escape", CtrlKey = true }).Should().BeFalse();
        state.Visible.Should().BeTrue();
    }

    [Fact]
    public void ATappedCard_OpensUntilClosed_AndLeavingDoesNotCloseIt()
    {
        using var state = new ToolbarReasonTooltipState(() => { });

        state.Reveal();
        state.Open.Should().BeTrue();
        state.OnEnter();
        state.OnLeave();
        state.Visible.Should().BeTrue("a touch fires a synthetic mouseleave right after the tap");
        state.Close().Should().BeTrue();
        state.Close().Should().BeFalse();
        state.Visible.Should().BeFalse();
    }

    [Fact]
    public void Clear_ForgetsEverything()
    {
        using var state = new ToolbarReasonTooltipState(() => { });
        state.Reveal();
        state.OnFocus();
        state.OnEnter();

        state.Clear();

        state.Open.Should().BeFalse();
        state.Focused.Should().BeFalse();
        state.Hovered.Should().BeFalse();
        state.Visible.Should().BeFalse();
    }
}
