using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Red repro + 2.16 regression guards for BeautyFans handoff N1 (plan bcf58df8 Fáze 2).
/// Decision <c>BF-2.17-UPSTREAM-API</c>: unmatched attributes stay on the overlay;
/// <c>AriaDescribedBy</c> and <c>DialogAttributes</c> land on the <c>TmFocusScope</c>
/// <c>role=dialog</c> root. Unlock the skipped facts when Fáze 2 lands those parameters.
/// </summary>
public class TmDialogAriaDescribedByTests : LocalizationTestBase
{
    private const string TopLayerModule = "./_content/Tempo.Blazor/js/tm-top-layer.js";
    private const string FocusTrapModule = "./_content/Tempo.Blazor/js/tm-focus-trap.js";

    private IRenderedComponent<TmDialog> RenderPromotedDialog(
        Action<ComponentParameterCollectionBuilder<TmDialog>>? extra = null)
    {
        // Same promote gate as TmDialogFocusTests: role=dialog is on the scope only after
        // ScopeActive (TmFocusScope.Role is null while Active is false).
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true).SetVoidResult();
        JSInterop.SetupModule(FocusTrapModule).SetupVoid("activate", _ => true).SetVoidResult();

        var cut = Render<TmDialog>(p =>
        {
            p.Add(d => d.Show, true)
             .Add(d => d.Type, DialogType.Alert)
             .Add(d => d.Title, "Subscribe")
             .Add(d => d.Message, "99 Kč/měsíc");
            extra?.Invoke(p);
        });

        cut.WaitForAssertion(() =>
            cut.Find(".tm-focus-scope").GetAttribute("role").Should().Be("dialog"));
        return cut;
    }

    // Name-based parameter does not compile until Fáze 2 adds TmDialog.AriaDescribedBy.
    // Fáze 2: extra: p.Add(d => d.AriaDescribedBy, "lead")
    [Fact(Skip = "Plan bcf58df8 Fáze 2 (N1): TmDialog.AriaDescribedBy is not on the dialog root yet.")]
    public void AriaDescribedBy_LandsOnTheFocusScope()
    {
        var cut = RenderPromotedDialog();

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("dialog");
        scope.GetAttribute("aria-describedby").Should().Be("lead",
            "AriaDescribedBy is forwarded verbatim onto TmFocusScope (no auto-describe of Message)");
    }

    // Name-based parameter does not compile until Fáze 2 adds TmDialog.DialogAttributes.
    // Fáze 2: extra: p.Add(d => d.DialogAttributes, new Dictionary<string, object> { ["aria-describedby"] = "lead", ["data-x"] = "scope-hook" })
    [Fact(Skip = "Plan bcf58df8 Fáze 2 (N1): TmDialog.DialogAttributes is not on the dialog root yet.")]
    public void DialogAttributes_DropsReservedAriaDescribedBy_AndLandsDataXOnScope()
    {
        var cut = RenderPromotedDialog();

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("dialog");
        scope.GetAttribute("aria-describedby").Should().BeNull(
            "reserved DialogAttributes key aria-describedby is dropped; the dedicated parameter wins");
        scope.GetAttribute("data-x").Should().Be("scope-hook",
            "unreserved DialogAttributes land on the TmFocusScope root");
    }

    [Fact]
    public void UnmatchedDataTestId_StaysOnTheOverlay()
    {
        var cut = RenderPromotedDialog(p => p.AddUnmatched("data-testid", "host-overlay"));

        cut.Find(".tm-modal-overlay").GetAttribute("data-testid").Should().Be("host-overlay",
            "AdditionalAttributes stay on the overlay; unmatched attrs are not routed onto role=dialog");
    }

    [Fact]
    public void Dialog_WithoutDescription_RendersNoAriaDescribedBy_OnTheScope()
    {
        var cut = RenderPromotedDialog();

        var scope = cut.Find(".tm-focus-scope");
        scope.HasAttribute("aria-describedby").Should().BeFalse(
            "null AriaDescribedBy must stay byte-identical to 2.16 (no invented description)");
    }
}
