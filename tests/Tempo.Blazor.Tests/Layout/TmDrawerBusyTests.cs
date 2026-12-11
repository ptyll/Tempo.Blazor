using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9). <c>TmDrawer</c> has no <c>Busy</c> on 2.18.0;
/// overlay click, Escape, swipe dismiss (<c>HandleSheetDismissedAsync</c>) and ×
/// all close unconditionally. Un-skip in Fáze 2 (51eac52c). Behavioural bodies
/// use <c>AddAttribute("Busy")</c> so they compile on 2.18.
/// </summary>
public class TmDrawerBusyTests : LocalizationTestBase
{
    private const string SkipUntilPhase2 =
        "Fáze 2 (51eac52c): TmDrawer.Busy stamps aria-busy and vetoes Escape/overlay/swipe/×; un-skip in overlay-a11y-i-busy phase";

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_Parameter_Exists()
    {
        typeof(TmDrawer).GetProperty("Busy").Should().NotBeNull(
            "TmDrawer.Busy is the 2.19 overlay lock, same contract as TmDialog/TmModal");
    }

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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
    }
}
