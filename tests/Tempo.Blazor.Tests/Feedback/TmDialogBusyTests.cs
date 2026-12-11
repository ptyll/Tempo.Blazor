using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Overlay-busy contract (plan 48c82ec9 Fáze 2). <c>TmDialog.Busy</c> stamps
/// <c>aria-busy</c> and vetoes Escape / overlay / swipe / footer Cancel.
/// Behavioural bodies use <c>AddAttribute("Busy")</c> (Fáze 1 compiled on 2.18).
/// </summary>
public class TmDialogBusyTests : LocalizationTestBase
{
    [Fact]
    public void Busy_Parameter_Exists()
    {
        typeof(TmDialog).GetProperty("Busy").Should().NotBeNull(
            "TmDialog.Busy is the 2.19 overlay lock (BeautyFans StudioDialog.Busy)");
    }

    [Fact]
    public void Busy_StampsAriaBusyOnFocusScope()
    {
        var cut = RenderBusyDialog();

        cut.Find(".tm-focus-scope").GetAttribute("aria-busy").Should().Be("true",
            "Busy stamps aria-busy on the trap root (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact]
    public void Busy_VetoesEscape()
    {
        bool? result = null;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(6, "OnResult", EventCallback.Factory.Create<bool?>(this, v => result = v));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        result.Should().BeNull("Busy vetoes OnCancelClick from Escape (the one choke point)");
    }

    [Fact]
    public void Busy_VetoesOverlayClick()
    {
        bool? result = null;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "CloseOnOverlayClick", true);
            b.AddAttribute(6, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(7, "OnResult", EventCallback.Factory.Create<bool?>(this, v => result = v));
            b.CloseComponent();
        });

        cut.Find(".tm-modal-overlay").Click();

        result.Should().BeNull("Busy vetoes OnCancelClick from overlay click");
    }

    [Fact]
    public void Busy_OkIsLoading_AndCancelDisabled()
    {
        var cut = RenderBusyDialog();

        var ok = cut.Find(".tm-dialog-btn-ok");
        ok.HasAttribute("disabled").Should().BeTrue("Busy sets OK IsLoading (disabled + spinner)");
        ok.QuerySelector(".tm-spinner").Should().NotBeNull();

        cut.Find(".tm-dialog-btn-cancel").HasAttribute("disabled").Should().BeTrue(
            "Busy disables Cancel (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact]
    public void Busy_VetoesSwipeDismiss_SnapsBack()
    {
        bool? result = null;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(6, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(7, "CloseOnOverlayClick", true);
            b.AddAttribute(8, "OnResult", EventCallback.Factory.Create<bool?>(this, v => result = v));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmDialog>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        result.Should().BeNull("Busy vetoes OnCancelClick from swipe (HandleSheetDismissedAsync)");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle(
            "a vetoed swipe re-asserts the open resting position via the sheet module; the overlay stays");
    }

    [Fact]
    public void BusyFalse_OmitsAriaBusy_NeverFalse()
    {
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", false);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Desktop);
            b.CloseComponent();
        });

        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy (never \"false\")");
    }

    [Fact]
    public void BusyFalse_AfterBusy_UnlocksCancelAndAllowsEscapeAndOverlayClose()
    {
        bool? result = null;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(6, "CloseOnOverlayClick", true);
            b.AddAttribute(7, "OnResult", EventCallback.Factory.Create<bool?>(this, v => result = v));
            b.CloseComponent();
        });

        // bUnit 2 dropped SetParametersAndRender; a partial SetParametersAsync leaves the rest.
        cut.InvokeAsync(() => cut.FindComponent<TmDialog>().Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDialog.Busy)] = false })))
            .GetAwaiter().GetResult();

        cut.Find(".tm-dialog-btn-cancel").HasAttribute("disabled").Should().BeFalse(
            "un-busy re-enables Cancel");
        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy (never \"false\")");

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();
        result.Should().BeFalse("un-busy Escape raises OnResult(false)");

        result = null;
        cut.Find(".tm-modal-overlay").Click();
        result.Should().BeFalse("un-busy overlay click raises OnResult(false)");
    }

    [Fact]
    public void Busy_OkClick_DoesNotRaiseOnResult()
    {
        bool? result = null;
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(6, "OnResult", EventCallback.Factory.Create<bool?>(this, v => result = v));
            b.CloseComponent();
        });

        cut.Find(".tm-dialog-btn-ok").Click();

        result.Should().BeNull("OnOkClick returns while Busy");
    }

    private IRenderedComponent<TmDialog> RenderBusyDialog() => Render(b =>
    {
        b.OpenComponent<TmDialog>(0);
        b.AddAttribute(1, "Show", true);
        b.AddAttribute(2, "Busy", true);
        b.AddAttribute(3, "Title", "T");
        b.AddAttribute(4, "Type", DialogType.Confirm);
        b.AddAttribute(5, "LayoutMode", TmLayoutMode.Desktop);
        b.CloseComponent();
    }).FindComponent<TmDialog>();
}
