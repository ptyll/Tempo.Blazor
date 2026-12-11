using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// BeautyFans handoff N2 (plan bcf58df8 Fáze 3, decision <c>BF-2.17-UPSTREAM-API</c> §4).
/// <c>OnFocusRestored</c> on <see cref="TmDialog"/>, <see cref="TmModal"/> and
/// <see cref="TmDrawer"/> fires once per close AFTER the trap has deactivated and restored
/// focus, and is not raised when the trap never activated (promote still pending, or never
/// shown as Active). Overlay a11y parity (2.19.0) for the drawer.
/// </summary>
public class TmFocusRestoredTests : LocalizationTestBase
{
    private const string TopLayerModule = "./_content/Tempo.Blazor/js/tm-top-layer.js";
    private const string FocusTrapModule = "./_content/Tempo.Blazor/js/tm-focus-trap.js";

    private BunitJSModuleInterop SetupPromotedTrap(out JSRuntimeInvocationHandler activate)
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true).SetVoidResult();
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        activate = trap.SetupVoid("activate", _ => true).SetVoidResult();
        trap.SetupVoid("deactivate", _ => true).SetVoidResult();
        return trap;
    }

    [Fact]
    public void TmModal_ClosingAfterTrapActivated_RaisesOnFocusRestored_Once_AfterDeactivate()
    {
        var trap = SetupPromotedTrap(out var activate);
        var restored = 0;
        var deactivatesSeen = -1;

        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Focus restored")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .Add(m => m.OnFocusRestored, EventCallback.Factory.Create(this, () =>
            {
                deactivatesSeen = trap.Invocations.Count(i => i.Identifier == "deactivate");
                restored++;
            }))
            .AddChildContent("<p>content</p>"));
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmModal.Show)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => restored.Should().Be(1,
            "OnFocusRestored fires once per close after the trap restored focus"));

        deactivatesSeen.Should().BeGreaterThan(0,
            "OnFocusRestored must wait until JS deactivate (focus restore) has finished");
        restored.Should().Be(1);
    }

    [Fact]
    public void TmDialog_ClosingAfterTrapActivated_RaisesOnFocusRestored_Once_AfterDeactivate()
    {
        var trap = SetupPromotedTrap(out var activate);
        var restored = 0;
        var deactivatesSeen = -1;

        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Focus restored")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnFocusRestored, EventCallback.Factory.Create(this, () =>
            {
                deactivatesSeen = trap.Invocations.Count(i => i.Identifier == "deactivate");
                restored++;
            })));
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDialog.Show)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => restored.Should().Be(1,
            "OnFocusRestored fires once per close after the trap restored focus"));

        deactivatesSeen.Should().BeGreaterThan(0,
            "OnFocusRestored must wait until JS deactivate (focus restore) has finished");
        restored.Should().Be(1);
    }

    [Fact]
    public void TmModal_NeverActivated_DoesNotRaiseOnFocusRestored()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        var promote = top.SetupVoid("promote", _ => true); // stays pending — trap never activates
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        var activate = trap.SetupVoid("activate", _ => true).SetVoidResult();

        var restored = 0;
        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Never activated")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .Add(m => m.OnFocusRestored, EventCallback.Factory.Create(this, () => restored++))
            .AddChildContent("<p>content</p>"));

        activate.Invocations["activate"].Should().BeEmpty(
            "the trap must not activate while promote is still pending");

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmModal.Show)] = false })))
            .GetAwaiter().GetResult();

        restored.Should().Be(0, "OnFocusRestored is not raised when the trap never activated");
        promote.SetVoidResult();
    }

    [Fact]
    public void TmDialog_NeverActivated_DoesNotRaiseOnFocusRestored()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        var promote = top.SetupVoid("promote", _ => true); // stays pending — trap never activates
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        var activate = trap.SetupVoid("activate", _ => true).SetVoidResult();

        var restored = 0;
        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Never activated")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnFocusRestored, EventCallback.Factory.Create(this, () => restored++)));

        activate.Invocations["activate"].Should().BeEmpty(
            "the trap must not activate while promote is still pending");

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDialog.Show)] = false })))
            .GetAwaiter().GetResult();

        restored.Should().Be(0, "OnFocusRestored is not raised when the trap never activated");
        promote.SetVoidResult();
    }

    [Fact]
    public void TmDialog_PendingPromote_HandleFocusTrapEscapeAsync_RaisesOnResultFalse()
    {
        // The mount note arms pending Escape before ScopeActive. JS would invoke this
        // JSInvokable; the C# path must already close even while promote is still pending.
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true); // stays pending
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        var activate = trap.SetupVoid("activate", _ => true).SetVoidResult();

        bool? result = null;
        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Pending Escape")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnResult, EventCallback.Factory.Create<bool?>(this, v => result = v)));

        activate.Invocations["activate"].Should().BeEmpty(
            "promote is still pending — this is the Server ≥2 RTT window");
        trap.Invocations
            .Any(i => i.Identifier == "noteReturnTarget" && i.Arguments.Count >= 2 && i.Arguments[1] != null)
            .Should().BeTrue("CloseOnEscape arms pending Escape in the same JS call as the mount note");

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        result.Should().BeFalse("pending Escape must raise OnResult(false) before the trap activates");
    }

    [Fact]
    public void TmModal_OnFocusRestored_WaitsForAPendingDeactivate_TheLateRestoreWindow()
    {
        // Fáze 10: a RestoreFocusTargetId whose target is missing at deactivate is re-resolved
        // inside a bounded settle window in JS, and deactivate() returns that promise. The C#
        // callback must therefore wait for the interop to complete — here the deactivate task
        // is held pending to stand in for the browser's settle window.
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true).SetVoidResult();
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        trap.SetupVoid("activate", _ => true).SetVoidResult();
        var deactivate = trap.SetupVoid("deactivate", _ => true); // pending until SetResult()

        var restored = 0;
        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Late restore")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .Add(m => m.RestoreFocusTargetId, "row-7")
            .Add(m => m.OnFocusRestored, EventCallback.Factory.Create(this, () => restored++))
            .AddChildContent("<p>content</p>"));
        cut.WaitForAssertion(() => trap.Invocations.Should().Contain(i => i.Identifier == "activate"));

        cut.Find(".tm-focus-scope").GetAttribute("data-restore-target").Should().Be("row-7",
            "the named restore target is recorded for the module's late resolve");

        var closeTask = cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmModal.Show)] = false })));
        cut.WaitForAssertion(() => trap.Invocations.Should().Contain(i => i.Identifier == "deactivate"));

        restored.Should().Be(0,
            "OnFocusRestored waits for the deactivate interop — the late settle window — to finish");

        deactivate.SetVoidResult();
        closeTask.GetAwaiter().GetResult();
        cut.WaitForAssertion(() => restored.Should().Be(1,
            "exactly once, after the (late) restore completed"));
    }

    [Fact]
    public void TmModal_EscapeClose_HostShowBound_RaisesOnFocusRestored_Once()
    {
        SetupPromotedTrap(out var activate);
        var cut = Render<ModalEscapeHost>();
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        cut.WaitForAssertion(() => cut.Instance.Restored.Should().Be(1,
            "HandleFocusTrapEscapeAsync → OnClose sets Show=false → OnFocusRestored once"));
        cut.Instance.Show.Should().BeFalse();
    }

    [Fact]
    public void TmModal_ParentDisposeWhileOpen_RaisesOnFocusRestored_Once()
    {
        SetupPromotedTrap(out var activate);
        var cut = Render<ModalDisposeHost>();
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.Instance.Mounted = false;
        cut.Render();

        cut.Instance.Restored.Should().Be(1,
            "unmounting an open modal raises OnFocusRestored exactly once after trap dispose");
    }

    [Fact]
    public void TmDrawer_ClosingAfterTrapActivated_RaisesOnFocusRestored_Once_AfterDeactivate()
    {
        var trap = SetupPromotedTrap(out var activate);
        var restored = 0;
        var deactivatesSeen = -1;

        var cut = Render<TmDrawer>(p => p
            .Add(d => d.IsOpen, true)
            .Add(d => d.Title, "Focus restored")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnFocusRestored, EventCallback.Factory.Create(this, () =>
            {
                deactivatesSeen = trap.Invocations.Count(i => i.Identifier == "deactivate");
                restored++;
            }))
            .AddChildContent("<p>content</p>"));
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDrawer.IsOpen)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => restored.Should().Be(1,
            "OnFocusRestored fires once per close after the trap restored focus"));

        deactivatesSeen.Should().BeGreaterThan(0,
            "OnFocusRestored must wait until JS deactivate (focus restore) has finished");
        restored.Should().Be(1);
    }

    [Fact]
    public void TmDrawer_RestoreFocusFalse_StillRaisesOnFocusRestored()
    {
        var trap = SetupPromotedTrap(out var activate);
        var restored = 0;
        var deactivatesSeen = -1;

        var cut = Render<TmDrawer>(p => p
            .Add(d => d.IsOpen, true)
            .Add(d => d.RestoreFocus, false)
            .Add(d => d.Title, "Host-owned restore")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnFocusRestored, EventCallback.Factory.Create(this, () =>
            {
                deactivatesSeen = trap.Invocations.Count(i => i.Identifier == "deactivate");
                restored++;
            }))
            .AddChildContent("<p>content</p>"));
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1));

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDrawer.IsOpen)] = false })))
            .GetAwaiter().GetResult();
        cut.WaitForAssertion(() => restored.Should().Be(1,
            "OnFocusRestored still fires when RestoreFocus=false so the host can place focus"));

        deactivatesSeen.Should().BeGreaterThan(0);
        restored.Should().Be(1);
    }

    [Fact]
    public void TmDrawer_NeverActivated_DoesNotRaiseOnFocusRestored()
    {
        var top = JSInterop.SetupModule(TopLayerModule);
        var promote = top.SetupVoid("promote", _ => true);
        var trap = JSInterop.SetupModule(FocusTrapModule);
        trap.SetupVoid("noteReturnTarget", _ => true).SetVoidResult();
        var activate = trap.SetupVoid("activate", _ => true).SetVoidResult();

        var restored = 0;
        var cut = Render<TmDrawer>(p => p
            .Add(d => d.IsOpen, true)
            .Add(d => d.Modal, true)
            .Add(d => d.Title, "Never activated")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnFocusRestored, EventCallback.Factory.Create(this, () => restored++))
            .AddChildContent("<p>content</p>"));

        activate.Invocations["activate"].Should().BeEmpty(
            "the trap must not activate while promote is still pending");

        cut.InvokeAsync(async () => await cut.Instance.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDrawer.IsOpen)] = false })))
            .GetAwaiter().GetResult();

        restored.Should().Be(0, "OnFocusRestored is not raised when the trap never activated");
        promote.SetVoidResult();
    }

    private sealed class ModalEscapeHost : ComponentBase
    {
        public bool Show { get; set; } = true;
        public int Restored { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmModal>(0);
            builder.AddAttribute(1, nameof(TmModal.Show), Show);
            builder.AddAttribute(2, nameof(TmModal.Title), "Escape host");
            builder.AddAttribute(3, nameof(TmModal.LayoutMode), TmLayoutMode.Desktop);
            builder.AddAttribute(4, nameof(TmModal.OnClose), EventCallback.Factory.Create(this, () => Show = false));
            builder.AddAttribute(5, nameof(TmModal.OnFocusRestored), EventCallback.Factory.Create(this, () => Restored++));
            builder.AddAttribute(6, nameof(TmModal.ChildContent),
                (RenderFragment)(b => b.AddMarkupContent(0, "<p>content</p>")));
            builder.CloseComponent();
        }
    }

    private sealed class ModalDisposeHost : ComponentBase
    {
        public bool Mounted { get; set; } = true;
        public int Restored { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (!Mounted) return;
            builder.OpenComponent<TmModal>(0);
            builder.AddAttribute(1, nameof(TmModal.Show), true);
            builder.AddAttribute(2, nameof(TmModal.Title), "Dispose host");
            builder.AddAttribute(3, nameof(TmModal.LayoutMode), TmLayoutMode.Desktop);
            builder.AddAttribute(4, nameof(TmModal.OnFocusRestored), EventCallback.Factory.Create(this, () => Restored++));
            builder.AddAttribute(5, nameof(TmModal.ChildContent),
                (RenderFragment)(b => b.AddMarkupContent(0, "<p>content</p>")));
            builder.CloseComponent();
        }
    }
}
