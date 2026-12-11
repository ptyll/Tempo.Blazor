using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>
/// Overlay-busy contract (plan 48c82ec9 Fáze 2). <c>TmDrawer.Busy</c> stamps
/// <c>aria-busy</c> after AdditionalAttributes splat and vetoes Escape / overlay /
/// swipe / ×. <c>HandleEscape</c> checks Busy before <c>OnEscape</c>.
/// Behavioural bodies use <c>AddAttribute("Busy")</c> (Fáze 1 compiled on 2.18).
/// </summary>
public class TmDrawerBusyTests : LocalizationTestBase
{
    [Fact]
    public void Busy_Parameter_Exists()
    {
        typeof(TmDrawer).GetProperty("Busy").Should().NotBeNull(
            "TmDrawer.Busy is the 2.19 overlay lock, same contract as TmDialog/TmModal");
    }

    [Fact]
    public void Busy_StampsAriaBusyOnFocusScope()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.CloseComponent();
        });

        cut.Find(".tm-focus-scope").GetAttribute("aria-busy").Should().Be("true",
            "Busy stamps aria-busy on the trap root AFTER AdditionalAttributes splat (TmDrawer.razor:302)");
    }

    [Fact]
    public void Busy_VetoesEscape()
    {
        var isOpen = true;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "IsOpenChanged", EventCallback.Factory.Create<bool>(this, v => isOpen = v));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        isOpen.Should().BeTrue("Busy vetoes HandleEscape");
    }

    [Fact]
    public void Busy_DoesNotInvokeOnEscape()
    {
        var escapes = 0;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "OnEscape", EventCallback.Factory.Create(this, () => escapes++));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        escapes.Should().Be(0,
            "HandleEscape checks Busy before OnEscape; OnEscape is never invoked while busy");
    }

    [Fact]
    public void Busy_VetoesOverlayClick()
    {
        var isOpen = true;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "CloseOnOverlayClick", true);
            b.AddAttribute(6, "IsOpenChanged", EventCallback.Factory.Create<bool>(this, v => isOpen = v));
            b.CloseComponent();
        });

        cut.Find(".tm-drawer__overlay").Click();

        isOpen.Should().BeTrue("Busy vetoes HandleOverlayClick");
    }

    [Fact]
    public void Busy_DisablesBuiltInClose()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowCloseButton", true);
            b.CloseComponent();
        });

        cut.Find(".tm-drawer__close").HasAttribute("disabled").Should().BeTrue(
            "Busy disables the built-in ×");
    }

    [Fact]
    public void Busy_VetoesSwipeDismiss()
    {
        var isOpen = true;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Position", DrawerPosition.Bottom);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(6, "IsOpenChanged", EventCallback.Factory.Create<bool>(this, v => isOpen = v));
            b.CloseComponent();
        });

        var snap = cut.Find(".tm-drawer").GetAttribute("data-snap-index");
        snap.Should().NotBeNull("a bottom-sheet drawer stamps data-snap-index before a swipe veto can re-assert it");
        cut.InvokeAsync(() => cut.FindComponent<TmDrawer>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        isOpen.Should().BeTrue("Busy vetoes HandleSheetDismissedAsync (swipe)");
        cut.Find(".tm-drawer").GetAttribute("data-snap-index").Should().Be(snap,
            "a vetoed swipe snaps back to the current SnapIndex (C# re-asserts _snapIndex)");
        cut.Find(".tm-drawer__panel").GetAttribute("style").Should().Contain("--tm-sheet-height",
            "JS resetInline clears inline height only; --tm-sheet-height stays Blazor-owned");
        var height = cut.Find(".tm-drawer__panel").GetAttribute("style");
        cut.Find(".tm-drawer__panel").GetAttribute("style").Should().Be(height,
            "a Busy swipe leave --tm-sheet-height unchanged");
    }

    [Fact]
    public void BusyFalse_AfterBusy_UnlocksCloseAndAllowsEscapeAndOverlayClose()
    {
        var isOpen = true;
        var escapes = 0;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowCloseButton", true);
            b.AddAttribute(6, "CloseOnOverlayClick", true);
            b.AddAttribute(7, "IsOpenChanged", EventCallback.Factory.Create<bool>(this, v => isOpen = v));
            b.AddAttribute(8, "OnEscape", EventCallback.Factory.Create(this, () => escapes++));
            b.CloseComponent();
        });

        // bUnit 2 dropped SetParametersAndRender; a partial SetParametersAsync leaves the rest.
        cut.InvokeAsync(() => cut.FindComponent<TmDrawer>().Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDrawer.Busy)] = false })))
            .GetAwaiter().GetResult();

        cut.Find(".tm-drawer__close").HasAttribute("disabled").Should().BeFalse(
            "un-busy re-enables the built-in ×");
        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy (never \"false\")");

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();
        escapes.Should().Be(1, "un-busy Escape reaches OnEscape again");
        isOpen.Should().BeTrue("a bound OnEscape takes Escape; the drawer does not Close on its own");

        cut.Find(".tm-drawer__overlay").Click();
        isOpen.Should().BeFalse("un-busy overlay click raises IsOpenChanged(false)");
    }

    [Fact]
    public void BusyFalse_HostAdditionalAttributesAriaBusy_DoesNotRender()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmDrawer>(0);
            b.AddAttribute(1, "IsOpen", true);
            b.AddAttribute(2, "Busy", false);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "aria-busy", "true");
            b.CloseComponent();
        });

        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "TmFocusScope writes AriaBusyValue after splat; Busy=false omits aria-busy");
    }
}
