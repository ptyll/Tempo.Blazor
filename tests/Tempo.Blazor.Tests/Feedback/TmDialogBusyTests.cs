using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9). <c>TmDialog</c> has no <c>Busy</c> on 2.18.0;
/// BeautyFans <c>StudioDialog</c> shims CloseOnEscape, host × Disabled and
/// <c>aria-busy</c> via DialogAttributes. Un-skip in Fáze 2 (51eac52c).
/// Behavioural bodies use <c>AddAttribute("Busy")</c> so they compile on 2.18
/// (a lambda <c>d =&gt; d.Busy</c> would not).
/// </summary>
public class TmDialogBusyTests : LocalizationTestBase
{
    private const string SkipUntilPhase2 =
        "Fáze 2 (51eac52c): TmDialog.Busy stamps aria-busy and vetoes Escape/overlay/footer; un-skip in overlay-a11y-i-busy phase";

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_Parameter_Exists()
    {
        typeof(TmDialog).GetProperty("Busy").Should().NotBeNull(
            "TmDialog.Busy is the 2.19 overlay lock (BeautyFans StudioDialog.Busy)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_StampsAriaBusyOnFocusScope()
    {
        var cut = RenderBusyDialog();

        cut.Find(".tm-focus-scope").GetAttribute("aria-busy").Should().Be("true",
            "Busy stamps aria-busy on the trap root (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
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

    [Fact(Skip = SkipUntilPhase2)]
    public void Busy_OkIsLoading_AndCancelDisabled()
    {
        var cut = RenderBusyDialog();

        var ok = cut.Find(".tm-dialog-btn-ok");
        ok.HasAttribute("disabled").Should().BeTrue("Busy sets OK IsLoading (disabled + spinner)");
        ok.QuerySelector(".tm-spinner").Should().NotBeNull();

        cut.Find(".tm-dialog-btn-cancel").HasAttribute("disabled").Should().BeTrue(
            "Busy disables Cancel (OVERLAY-BUSY-CONTRACT)");
    }

    [Fact(Skip = SkipUntilPhase2)]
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
