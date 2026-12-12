using Bunit;
using Bunit.Rendering;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8b
/// (<c>02002345-15ee-488c-904d-180cdb27b471</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. Bodies use <c>AddAttribute("ShowChanged")</c>
/// so they compile on today's surface (no <c>ShowChanged</c> property).
/// Dismissal-only: × / overlay / Escape / default-footer Cancel raise
/// <c>ShowChanged(false)</c> before <c>OnClose</c>. OK never does.
/// </summary>
public class TmModalShowChangedTests : LocalizationTestBase
{
    private const string SkipReason =
        "Fáze 8b (02002345): TmModal.ShowChanged — docs/testmaster-upstream-2.19-inventory.md";

    [Fact(Skip = SkipReason)]
    public void ShowChanged_Parameter_Exists()
    {
        typeof(TmModal).GetProperty("ShowChanged").Should().NotBeNull(
            "TmModal.ShowChanged is the 2.19 two-way Show bind (TestMaster TempoParameterGateTests)");
    }

    [Fact(Skip = SkipReason)]
    public void CloseButton_InvokesShowChangedFalse_BeforeOnClose()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: true, showDefaultFooter: false);

        cut.Find(".tm-modal-close").Click();

        calls.Should().Equal(["show-false", "close"],
            "× must raise ShowChanged(false) BEFORE OnClose; the host still owns Show (MODAL-SHOWCHANGED)");
    }

    [Fact(Skip = SkipReason)]
    public void OverlayClick_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: true, showDefaultFooter: false);

        cut.Find(".tm-modal-overlay").Click();

        calls.Should().Equal(["show-false", "close"],
            "overlay click must raise ShowChanged(false) before OnClose");
    }

    [Fact(Skip = SkipReason)]
    public void Escape_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: false);

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "close"],
            "Escape must raise ShowChanged(false) before OnClose");
    }

    [Fact(Skip = SkipReason)]
    public void DefaultFooterCancel_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: true);

        cut.Find(".tm-modal-btn-cancel").Click();

        calls.Should().Equal(["show-false", "close"],
            "default-footer Cancel is a dismissal and must raise ShowChanged(false) before OnClose");
    }

    [Fact(Skip = SkipReason)]
    public void Ok_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: true);

        cut.Find(".tm-modal-btn-ok").Click();

        calls.Should().Equal(["ok"],
            "OK is not a dismissal — ShowChanged stays silent; the host drops Show in OnOk if it wants");
    }

    private IRenderedComponent<ContainerFragment> RenderShowChangedModal(
        List<string> calls, bool closeOnOverlayClick, bool showDefaultFooter) =>
        Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Title", "T");
            b.AddAttribute(3, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(4, "CloseOnOverlayClick", closeOnOverlayClick);
            b.AddAttribute(5, "ShowDefaultFooterButtons", showDefaultFooter);
            b.AddAttribute(6, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse("Tempo never raises ShowChanged(true)");
                calls.Add("show-false");
            }));
            b.AddAttribute(7, "OnClose", EventCallback.Factory.Create(this, () => calls.Add("close")));
            b.AddAttribute(8, "OnOk", EventCallback.Factory.Create(this, () => calls.Add("ok")));
            b.CloseComponent();
        });
}
