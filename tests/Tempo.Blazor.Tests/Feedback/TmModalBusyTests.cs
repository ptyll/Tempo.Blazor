using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Overlay-busy contract (plan 48c82ec9 Fáze 2). <c>TmModal.Busy</c> stamps
/// <c>aria-busy</c>, disables ×, and vetoes Escape / overlay / swipe / footer.
/// Behavioural bodies use <c>AddAttribute("Busy")</c> (Fáze 1 compiled on 2.18).
/// </summary>
public class TmModalBusyTests : LocalizationTestBase
{
    [Fact]
    public void Busy_Parameter_Exists()
    {
        typeof(TmModal).GetProperty("Busy").Should().NotBeNull(
            "TmModal.Busy is the 2.19 overlay lock (BeautyFans StudioDialog.Busy)");
    }

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
    public void Swipe_HonoursCloseOnOverlayClick_WhenNotBusy()
    {
        var closed = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", false);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(5, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(6, "CloseOnOverlayClick", false);
            b.AddAttribute(7, "OnClose", EventCallback.Factory.Create(this, () => closed = true));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        closed.Should().BeFalse(
            "swipe goes through RequestCloseAsync(\"swipe\") and honours CloseOnOverlayClick");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();
    }

    [Fact]
    public void BusyFalse_AfterBusy_UnlocksCloseAndAllowsEscapeAndOverlayClose()
    {
        var closed = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowCloseButton", true);
            b.AddAttribute(6, "ShowDefaultFooterButtons", true);
            b.AddAttribute(7, "CloseOnOverlayClick", true);
            b.AddAttribute(8, "OnClose", EventCallback.Factory.Create(this, () => closed = true));
            b.CloseComponent();
        });

        // bUnit 2 dropped SetParametersAndRender; a partial SetParametersAsync leaves the rest.
        cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmModal.Busy)] = false })))
            .GetAwaiter().GetResult();

        cut.Find(".tm-modal-close").HasAttribute("disabled").Should().BeFalse(
            "un-busy re-enables the built-in ×");
        cut.Find(".tm-modal-btn-cancel").HasAttribute("disabled").Should().BeFalse(
            "un-busy re-enables default-footer Cancel");
        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy (never \"false\")");

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();
        closed.Should().BeTrue("un-busy Escape raises OnClose");

        closed = false;
        cut.Find(".tm-modal-overlay").Click();
        closed.Should().BeTrue("un-busy overlay click raises OnClose");
    }

    [Fact]
    public void Busy_OkClick_DoesNotRaiseOnOk()
    {
        var ok = false;
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "ShowDefaultFooterButtons", true);
            b.AddAttribute(6, "OnOk", EventCallback.Factory.Create(this, () => ok = true));
            b.CloseComponent();
        });

        cut.Find(".tm-modal-btn-ok").Click();

        ok.Should().BeFalse("OnOkClick returns while Busy");
    }
}
