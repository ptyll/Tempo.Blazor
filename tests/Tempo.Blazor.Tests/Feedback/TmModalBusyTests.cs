using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9). <c>TmModal</c> has no <c>Busy</c> on 2.18.0;
/// the built-in × cannot be disabled, so StudioDialog hides it
/// (<c>ShowCloseButton=false</c>) and puts a host close in HeaderActions.
/// Un-skip in Fáze 2 (51eac52c). Behavioural bodies use
/// <c>AddAttribute("Busy")</c> so they compile on 2.18.
/// </summary>
public class TmModalBusyTests : LocalizationTestBase
{
    private const string SkipUntilPhase2 =
        "Fáze 2 (51eac52c): TmModal.Busy stamps aria-busy, disables ×, vetoes Escape/overlay; un-skip in overlay-a11y-i-busy phase";

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_Parameter_Exists()
    {
        typeof(TmModal).GetProperty("Busy").Should().NotBeNull(
            "TmModal.Busy is the 2.19 overlay lock (BeautyFans StudioDialog.Busy)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_StampsAriaBusyOnFocusScope()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.CloseComponent();
        });

        cut.Find(".tm-focus-scope").GetAttribute("aria-busy").Should().Be("true",
            "Busy stamps aria-busy on the trap root (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_StampsAriaBusyWhileGated_IndependentOfActive()
    {
        JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js").SetupVoid("promote", _ => true);

        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.CloseComponent();
        });

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("aria-busy").Should().Be("true",
            "Busy stamps aria-busy on first paint while gated, independent of ScopeActive");
        scope.HasAttribute("data-tm-focus-trap-active").Should().BeFalse();
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_VetoesEscape()
    {
        var closed = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "OnClose", EventCallback.Factory.Create(this, () => closed = true));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        closed.Should().BeFalse("Busy vetoes HandleEscape");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_VetoesOverlayClick()
    {
        var closed = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "CloseOnOverlayClick", true);
            b.AddAttribute(6, "OnClose", EventCallback.Factory.Create(this, () => closed = true));
            b.CloseComponent();
        });

        cut.Find(".tm-modal-overlay").Click();

        closed.Should().BeFalse("Busy vetoes HandleOverlayClick");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_DisablesBuiltInClose()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowCloseButton", true);
            b.CloseComponent();
        });

        cut.Find(".tm-modal-close").HasAttribute("disabled").Should().BeTrue(
            "Busy disables the built-in × (StudioDialog currently hides it)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_DefaultFooter_OkIsLoading_AndCancelDisabled()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowDefaultFooterButtons", true);
            b.CloseComponent();
        });

        var ok = cut.Find(".tm-modal-btn-ok");
        ok.HasAttribute("disabled").Should().BeTrue("Busy sets default-footer OK IsLoading");
        ok.QuerySelector(".tm-spinner").Should().NotBeNull();

        cut.Find(".tm-modal-btn-cancel").HasAttribute("disabled").Should().BeTrue(
            "Busy disables default-footer Cancel (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_VetoesSwipeDismiss_SnapsBack()
    {
        var closed = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(5, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(6, "CloseOnOverlayClick", true);
            b.AddAttribute(7, "OnClose", EventCallback.Factory.Create(this, () => closed = true));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        closed.Should().BeFalse("Busy vetoes RequestCloseAsync from swipe (HandleSheetDismissedAsync)");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle(
            "a vetoed swipe re-asserts the open resting position via the sheet module; the overlay stays");
    }
}
