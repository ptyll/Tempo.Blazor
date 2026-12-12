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
/// <c>OnResult(false)</c> / <c>OnPromptResult(null)</c>. Tempo never assigns
/// <c>Show</c> and never raises <c>ShowChanged(true)</c>. The C# host below is
/// the compileable equivalent of <c>@bind-Show</c> (this test project is not a Razor SDK).
/// </summary>
public class TmDialogShowChangedTests : LocalizationTestBase
{
    [Fact]
    public void ShowChanged_Parameter_Exists()
    {
        typeof(TmDialog).GetProperty("ShowChanged").Should().NotBeNull(
            "TmDialog.ShowChanged is the 2.19 two-way Show bind (TestMaster TempoParameterGateTests)");
    }

    [Fact]
    public void Cancel_InvokesShowChangedFalse_BeforeOnResult()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.Find(".tm-dialog-btn-cancel").Click();

        calls.Should().Equal(["show-false", "result-false"],
            "Cancel must raise ShowChanged(false) BEFORE OnResult(false); the host still owns Show (MODAL-SHOWCHANGED)");
    }

    [Fact]
    public void OverlayClick_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm, closeOnOverlayClick: true);

        cut.Find(".tm-modal-overlay").Click();

        calls.Should().Equal(["show-false", "result-false"],
            "overlay click must raise ShowChanged(false) before OnResult(false)");
    }

    [Fact]
    public void Escape_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "result-false"],
            "Escape must raise ShowChanged(false) before OnResult(false)");
    }

    [Fact]
    public void Ok_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.Find(".tm-dialog-btn-ok").Click();

        calls.Should().Equal(["result-true"],
            "OK is not a dismissal — ShowChanged stays silent; the host drops Show in OnResult(true) if it wants");
    }

    [Fact]
    public void PromptSubmit_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Prompt, defaultValue: "Ada");

        cut.Find(".tm-dialog-btn-ok").Click();

        calls.Should().Equal(["prompt-Ada"],
            "Prompt submit is not a dismissal — ShowChanged stays silent");
    }

    [Fact]
    public void PromptCancel_InvokesShowChangedFalse_BeforeOnPromptResultNull()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Prompt, defaultValue: "Ada");

        cut.Find(".tm-dialog-btn-cancel").Click();

        calls.Should().Equal(["show-false", "prompt-null"],
            "Prompt Cancel is a dismissal: ShowChanged(false) then OnPromptResult(null)");
    }

    [Fact]
    public void BindShow_Cancel_SetsHostFalse_AndUnmounts()
    {
        var cut = Render<BindShowDialogHost>();
        cut.Instance.Open.Should().BeTrue();
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();

        cut.Find(".tm-dialog-btn-cancel").Click();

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
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Busy", true);
            b.AddAttribute(3, "Title", "T");
            b.AddAttribute(4, "Type", DialogType.Confirm);
            b.AddAttribute(5, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(6, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(7, "CloseOnOverlayClick", true);
            b.AddAttribute(8, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse();
                calls.Add("show-false");
            }));
            b.AddAttribute(9, "OnResult", EventCallback.Factory.Create<bool?>(this, v =>
                calls.Add(v is true ? "result-true" : "result-false")));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();
        cut.Find(".tm-dialog-btn-cancel").Click();
        cut.InvokeAsync(() => cut.FindComponent<TmDialog>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        calls.Should().BeEmpty("Busy vetoes Escape / Cancel / swipe before ShowChanged and OnResult");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();
    }

    [Fact]
    public void Swipe_InvokesShowChangedFalse_BeforeOnResult()
    {
        var calls = new List<string>();
        var cut = Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Title", "T");
            b.AddAttribute(3, "Type", DialogType.Confirm);
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Mobile);
            b.AddAttribute(5, "MobilePresentation", MobilePresentation.Sheet);
            b.AddAttribute(6, "CloseOnOverlayClick", true);
            b.AddAttribute(7, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse("Tempo never raises ShowChanged(true)");
                calls.Add("show-false");
            }));
            b.AddAttribute(8, "OnResult", EventCallback.Factory.Create<bool?>(this, v =>
                calls.Add(v is true ? "result-true" : "result-false")));
            b.CloseComponent();
        });

        cut.InvokeAsync(() => cut.FindComponent<TmDialog>().Instance.HandleSheetDismissedAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "result-false"],
            "swipe goes through OnCancelClick and raises ShowChanged(false) before OnResult(false)");
    }

    [Fact]
    public void Unbound_Dismissal_DoesNotAssignShow_OverlayStays()
    {
        var result = (bool?)null;
        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Title, "T")
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .Add(d => d.OnResult, EventCallback.Factory.Create<bool?>(this, v => result = v)));

        var before = cut.Markup;
        cut.Find(".tm-dialog-btn-cancel").Click();

        result.Should().BeFalse();
        cut.Instance.Show.Should().BeTrue(
            "unbound: Tempo never assigns Show — 2.18 DOM stays until the host drops it");
        cut.FindAll(".tm-modal-overlay").Should().ContainSingle();
        cut.Markup.Should().Be(before,
            "unbound dismissal is byte-identical to 2.18: Show stays true so the overlay markup does not change");
    }

    private IRenderedComponent<ContainerFragment> RenderShowChangedDialog(
        List<string> calls,
        DialogType type,
        bool closeOnOverlayClick = false,
        string? defaultValue = null) =>
        Render(b =>
        {
            b.OpenComponent<TmDialog>(0);
            b.AddAttribute(1, "Show", true);
            b.AddAttribute(2, "Title", "T");
            b.AddAttribute(3, "Type", type);
            b.AddAttribute(4, "LayoutMode", TmLayoutMode.Desktop);
            b.AddAttribute(5, "CloseOnOverlayClick", closeOnOverlayClick);
            if (defaultValue is not null)
                b.AddAttribute(6, "DefaultValue", defaultValue);
            b.AddAttribute(7, "ShowChanged", EventCallback.Factory.Create<bool>(this, v =>
            {
                v.Should().BeFalse("Tempo never raises ShowChanged(true)");
                calls.Add("show-false");
            }));
            b.AddAttribute(8, "OnResult", EventCallback.Factory.Create<bool?>(this, v =>
                calls.Add(v is true ? "result-true" : "result-false")));
            b.AddAttribute(9, "OnPromptResult", EventCallback.Factory.Create<string?>(this, v =>
                calls.Add(v is null ? "prompt-null" : $"prompt-{v}")));
            b.CloseComponent();
        });

    /// <summary>C# equivalent of <c>&lt;TmDialog @bind-Show="Open" /&gt;</c>.</summary>
    private sealed class BindShowDialogHost : ComponentBase
    {
        public bool Open { get; set; } = true;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmDialog>(0);
            builder.AddAttribute(1, nameof(TmDialog.Show), Open);
            builder.AddAttribute(2, nameof(TmDialog.ShowChanged), EventCallback.Factory.Create<bool>(this, v => Open = v));
            builder.AddAttribute(3, nameof(TmDialog.Title), "T");
            builder.AddAttribute(4, nameof(TmDialog.Type), DialogType.Confirm);
            builder.AddAttribute(5, nameof(TmDialog.LayoutMode), TmLayoutMode.Desktop);
            builder.CloseComponent();
        }
    }
}
