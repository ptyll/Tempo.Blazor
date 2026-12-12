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
/// Dismissal-only: Cancel / overlay / Escape raise <c>ShowChanged(false)</c>
/// before <c>OnResult(false)</c> / <c>OnPromptResult(null)</c>. OK and Prompt
/// submit never do.
/// </summary>
public class TmDialogShowChangedTests : LocalizationTestBase
{
    private const string SkipReason =
        "Fáze 8b (02002345): TmDialog.ShowChanged — docs/testmaster-upstream-2.19-inventory.md";

    [Fact(Skip = SkipReason)]
    public void ShowChanged_Parameter_Exists()
    {
        typeof(TmDialog).GetProperty("ShowChanged").Should().NotBeNull(
            "TmDialog.ShowChanged is the 2.19 two-way Show bind (TestMaster TempoParameterGateTests)");
    }

    [Fact(Skip = SkipReason)]
    public void Cancel_InvokesShowChangedFalse_BeforeOnResult()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.Find(".tm-dialog-btn-cancel").Click();

        calls.Should().Equal(["show-false", "result-false"],
            "Cancel must raise ShowChanged(false) BEFORE OnResult(false); the host still owns Show (MODAL-SHOWCHANGED)");
    }

    [Fact(Skip = SkipReason)]
    public void OverlayClick_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm, closeOnOverlayClick: true);

        cut.Find(".tm-modal-overlay").Click();

        calls.Should().Equal(["show-false", "result-false"],
            "overlay click must raise ShowChanged(false) before OnResult(false)");
    }

    [Fact(Skip = SkipReason)]
    public void Escape_InvokesShowChangedFalse()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync())
            .GetAwaiter().GetResult();

        calls.Should().Equal(["show-false", "result-false"],
            "Escape must raise ShowChanged(false) before OnResult(false)");
    }

    [Fact(Skip = SkipReason)]
    public void Ok_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Confirm);

        cut.Find(".tm-dialog-btn-ok").Click();

        calls.Should().Equal(["result-true"],
            "OK is not a dismissal — ShowChanged stays silent; the host drops Show in OnResult(true) if it wants");
    }

    [Fact(Skip = SkipReason)]
    public void PromptSubmit_DoesNotInvokeShowChanged()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Prompt, defaultValue: "Ada");

        cut.Find(".tm-dialog-btn-ok").Click();

        calls.Should().Equal(["prompt-Ada"],
            "Prompt submit is not a dismissal — ShowChanged stays silent");
    }

    [Fact(Skip = SkipReason)]
    public void PromptCancel_InvokesShowChangedFalse_BeforeOnPromptResultNull()
    {
        var calls = new List<string>();
        var cut = RenderShowChangedDialog(calls, DialogType.Prompt, defaultValue: "Ada");

        cut.Find(".tm-dialog-btn-cancel").Click();

        calls.Should().Equal(["show-false", "prompt-null"],
            "Prompt Cancel is a dismissal: ShowChanged(false) then OnPromptResult(null)");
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
}
