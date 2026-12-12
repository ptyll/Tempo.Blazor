using Bunit;
using Bunit.Rendering;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Fáze 8b <c>MODAL-SHOWCHANGED</c>: dismissal-only <c>ShowChanged(false)</c> before
/// <c>OnClose</c>. Tempo never assigns <c>Show</c> and never raises
/// <c>ShowChanged(true)</c>. The C# host below is the compileable equivalent of
/// <c>@bind-Show</c> (this test project is not a Razor SDK).
/// </summary>
public class TmModalShowChangedTests : LocalizationTestBase
{
    [Fact]
    public void ShowChanged_Parameter_Exists()
    {
        typeof(TmModal).GetProperty("ShowChanged").Should().NotBeNull(
            "TmModal.ShowChanged is the 2.19 two-way Show bind (TestMaster TempoParameterGateTests)");
    }

    [Fact]
    public void CloseButton_InvokesShowChangedFalse_BeforeOnClose()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: true, showDefaultFooter: false);

        cut.Find(".tm-modal-close").Click();

        calls.Should().Equal(["show-false", "close"],
            "× must raise ShowChanged(false) BEFORE OnClose; the host still owns Show (MODAL-SHOWCHANGED)");
    }

    [Fact]
    public void OverlayClick_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: true, showDefaultFooter: false);

        cut.Find(".tm-modal-overlay").Click();

        calls.Should().Equal(["show-false", "close"],
            "overlay click must raise ShowChanged(false) before OnClose");
    }

    [Fact]
    public void Escape_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: false);

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "close"],
            "Escape must raise ShowChanged(false) before OnClose");
    }

    [Fact]
    public void DefaultFooterCancel_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: true);

        cut.Find(".tm-modal-btn-cancel").Click();

        calls.Should().Equal(["show-false", "close"],
            "default-footer Cancel is a dismissal and must raise ShowChanged(false) before OnClose");
    }

    [Fact]
    public void Ok_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedModal(calls, closeOnOverlayClick: false, showDefaultFooter: true);

        cut.Find(".tm-modal-btn-ok").Click();

        calls.Should().Equal(["ok"],
            "OK is not a dismissal — ShowChanged stays silent; the host drops Show in OnOk if it wants");
    }

    [Fact]
    public void BindShow_CloseButton_SetsHostFalse_AndUnmounts()
    {
        var cut = Render<BindShowModalHost>();
        cut.Instance.Open.Should().BeTrue();
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();

        cut.Find(".tm-modal-close").Click();

        cut.Instance.Open.Should().BeFalse(
            "@bind-Show equivalent: ShowChanged(false) writes the host field");
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty(
            "the overlay unmounts once the host field is false");
    }

    [Fact]
    public void Busy_EscapeCloseAndSwipe_RaiseNothing()
    {
        var calls = new List<string>();
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(5, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(6, "CloseOnOverlayClick", true);
            b.AddAttribute(7, "ShowDefaultFooterButtons", false);
            b.AddAttribute(8, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse();
                calls.Add("show-false");
            }));
            b.AddAttribute(9, "OnClose", EventCallback.Factory.Create(this, () => calls.Add("close")));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();
        cut.Find(".tm-modal-close").Click();
        cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        calls.Should().BeEmpty("Busy vetoes Escape / × / swipe before ShowChanged and OnClose");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();
    }

    [Fact]
    public void Swipe_InvokesShowChangedFalse_BeforeOnClose()
    {
        var calls = new List<string>();
        var cut = Render(b =>
        {
            b.OpenComponent<TmModal>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Title", "T");
            b.AddAttribute(3, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(4, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(5, "CloseOnOverlayClick", true);
            b.AddAttribute(6, "ShowDefaultFooterButtons", false);
            b.AddAttribute(7, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse("Tempo never raises ShowChanged(true)");
                calls.Add("show-false");
            }));
            b.AddAttribute(8, "OnClose", EventCallback.Factory.Create(this, () => calls.Add("close")));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "close"],
            "swipe goes through RequestCloseAsync and raises ShowChanged(false) before OnClose");
    }

    [Fact]
    public void Unbound_Dismissal_DoesNotAssignShow_OverlayStays()
    {
        var closed = false;
        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "T")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .Add(m => m.ShowDefaultFooterButtons, false)
            .Add(m => m.OnClose, EventCallback.Factory.Create(this, () => closed = true)));

        var before = cut.Markup;
        cut.Find(".tm-modal-close").Click();

        closed.Should().BeTrue();
        cut.Instance.Show.Should().BeTrue(
            "unbound: Tempo never assigns Show — 2.18 DOM stays until the host drops it");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();
        cut.Markup.Should().Be(before,
            "unbound dismissal is byte-identical to 2.18: Show stays true so the overlay markup does not change");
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

    /// <summary>C# equivalent of <c>&lt;TmModal @bind-Show="Open" /&gt;</c>.</summary>
    private sealed class BindShowModalHost : ComponentBase
    {
        public bool Open { get; set; } = true;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmModal>(0);
            builder.AddAttribute(1, nameof(TmModal.Show), Open);
            builder.AddAttribute(2, nameof(TmModal.ShowChanged), EventCallback.Factory.Create<bool>(this, v => Open = v));
            builder.AddAttribute(3, nameof(TmModal.Title), "T");
            builder.AddAttribute(4, nameof(TmModal.LayoutMode), TmLayoutMode.Desktop);
            builder.AddAttribute(5, nameof(TmModal.ShowDefaultFooterButtons), false);
            builder.CloseComponent();
        }
    }
}
