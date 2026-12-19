using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Plan 4a211c3f Fáze 1 red repro: a gated <see cref="TmFocusScope"/> that notes the opener
/// on mount and is disposed before <c>activate()</c> currently calls JS
/// <c>deactivate(id)</c> with no root, so the module cannot restore. Unlock in Fáze 2 after
/// <c>BF-2.19.2-UPSTREAM-API</c>. The never-activated <c>OnDeactivated</c> /
/// <c>OnFocusRestored</c> pin matches 5a (callbacks stay silent; restore in Fáze 2 is silent).
/// </summary>
public class TmFocusScopePreactivationRestoreTests : LocalizationTestBase
{
    private const string FocusTrapModule = "./_content/Tempo.Blazor/js/tm-focus-trap.js";
    private const string TopLayerModule = "./_content/Tempo.Blazor/js/tm-top-layer.js";
    private const string SkipUntilPhase2 =
        "plan 4a211c3f Fáze 1 red repro; unlock in Fáze 2 after BF-2.19.2-UPSTREAM-API";

    private BunitJSModuleInterop SetupTrap(out JSRuntimeInvocationHandler deactivate)
    {
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        trap.SetupVoid("activate", _ => true).SetVoidResult();
        deactivate = trap.SetupVoid("deactivate", _ => true).SetVoidResult();
        return trap;
    }

    private static void AssertDeactivateReceivedRoot(JSRuntimeInvocationHandler deactivate)
    {
        var call = deactivate.Invocations["deactivate"].Should().ContainSingle().Subject;
        call.Arguments.Should().HaveCountGreaterThanOrEqualTo(2,
            "FocusTrap.DeactivateAsync / DisposeAsync must forward the scope root so JS can restore before activate");
        call.Arguments[1].Should().BeOfType<ElementReference>(
            "the second argument is TmFocusScope._element (the trap root still in the close batch)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmFocusScope_NoteOpenerOnMount_DisposeBeforeActivate_SendsDeactivateWithElement()
    {
        var deactivate = default(JSRuntimeInvocationHandler)!;
        SetupTrap(out deactivate);

        var cut = Render<TmFocusScope>(p => p
            .Add(s => s.Active, false)
            .Add(s => s.NoteOpenerOnMount, true)
            .Add(s => s.CloseOnEscape, true)
            .AddChildContent("<input id='inside' />"));
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Should().Contain(i => i.Identifier == "noteReturnTarget"));

        cut.Instance.DisposeAsync().AsTask().GetAwaiter().GetResult();

        AssertDeactivateReceivedRoot(deactivate);
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmFocusScope_ActivatedClose_StillSendsDeactivateWithElement()
    {
        SetupTrap(out var deactivate);

        var cut = Render<TmFocusScope>(p => p
            .Add(s => s.Active, true)
            .Add(s => s.NoteOpenerOnMount, true)
            .AddChildContent("<button>Inside</button>"));
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Should().Contain(i => i.Identifier == "activate"));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmFocusScope.Active)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => deactivate.Invocations["deactivate"].Should().HaveCount(1));

        AssertDeactivateReceivedRoot(deactivate);
    }

    [Fact]
    public void TmFocusScope_NeverActivated_DoesNotRaiseOnDeactivated()
    {
        SetupTrap(out _);
        var deactivated = 0;
        var cut = Render<TmFocusScope>(p => p
            .Add(s => s.Active, false)
            .Add(s => s.NoteOpenerOnMount, true)
            .Add(s => s.OnDeactivated, EventCallback.Factory.Create(this, () => deactivated++))
            .AddChildContent("<p>gated</p>"));

        cut.Instance.DisposeAsync().AsTask().GetAwaiter().GetResult();

        deactivated.Should().Be(0,
            "BF-2.19.2-UPSTREAM-API 5a: OnDeactivated is not raised when the trap never activated");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmModal_CloseBeforePromote_SendsDeactivateWithElement()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true); // stays pending — trap never activates
        SetupTrap(out var deactivate);
        var restored = 0;

        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Pre-activation")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .Add(m => m.OnFocusRestored, EventCallback.Factory.Create(this, () => restored++))
            .AddChildContent("<input id='inside' />"));
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Should().Contain(i => i.Identifier == "noteReturnTarget"));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmModal.Show)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => deactivate.Invocations["deactivate"].Should().HaveCount(1));

        AssertDeactivateReceivedRoot(deactivate);
        restored.Should().Be(0,
            "BF-2.19.2-UPSTREAM-API 5a: OnFocusRestored is not raised when the trap never activated");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmDialog_CloseBeforePromote_SendsDeactivateWithElement()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true);
        SetupTrap(out var deactivate);

        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Pre-activation")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop));
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Should().Contain(i => i.Identifier == "noteReturnTarget"));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDialog.Show)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => deactivate.Invocations["deactivate"].Should().HaveCount(1));

        AssertDeactivateReceivedRoot(deactivate);
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmDrawer_ModalCloseBeforePromote_SendsDeactivateWithElement()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true);
        SetupTrap(out var deactivate);

        var cut = Render<TmDrawer>(p => p
            .Add(d => d.IsOpen, true)
            .Add(d => d.Modal, true)
            .Add(d => d.Title, "Pre-activation")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .AddChildContent("<p>content</p>"));
        cut.WaitForAssertion(() =>
            JSInterop.Invocations.Should().Contain(i => i.Identifier == "noteReturnTarget"));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDrawer.IsOpen)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => deactivate.Invocations["deactivate"].Should().HaveCount(1));

        AssertDeactivateReceivedRoot(deactivate);
    }
}
