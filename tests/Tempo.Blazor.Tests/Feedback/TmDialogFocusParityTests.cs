using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Plan bcf58df8 Fáze 10, amendment <c>BF-2.17-UPSTREAM-API</c> §13 (Pavel 2026-12-06, Q1 = A):
/// <see cref="TmDialog"/> gains the <see cref="TmModal"/> focus parameters with identical names
/// and semantics, forwarded to <see cref="TmFocusScope"/> — <c>InitialFocusTargetId</c>,
/// <c>InitialFocusSelector</c>, <c>RestoreFocus</c> (default <c>true</c>) and <c>DialogRole</c>
/// (null keeps the <c>IsDangerous ? alertdialog : dialog</c> logic). All additive: the defaults
/// leave the 2.16 DOM byte-identical.
/// </summary>
public class TmDialogFocusParityTests : LocalizationTestBase
{
    private const string TopLayerModule = "./_content/Tempo.Blazor/js/tm-top-layer.js";
    private const string FocusTrapModule = "./_content/Tempo.Blazor/js/tm-focus-trap.js";

    private IRenderedComponent<TmDialog> RenderPromotedDialog(
        Action<ComponentParameterCollectionBuilder<TmDialog>>? extra = null)
    {
        // Same promote gate as TmDialogAriaDescribedByTests: role/aria-modal render on the scope
        // only once ScopeActive flips (TmFocusScope.Role is null while Active is false).
        var top = JSInterop.SetupModule(TopLayerModule);
        top.SetupVoid("promote", _ => true).SetVoidResult();
        JSInterop.SetupModule(FocusTrapModule).SetupVoid("activate", _ => true).SetVoidResult();

        var cut = Render<TmDialog>(p =>
        {
            p.Add(d => d.Show, true)
             .Add(d => d.LayoutMode, TmLayoutMode.Desktop);
            extra?.Invoke(p);
        });

        cut.WaitForAssertion(() =>
        {
            var role = cut.Find(".tm-focus-scope").GetAttribute("role");
            role.Should().BeOneOf("dialog", "alertdialog");
        });
        return cut;
    }

    /// <summary>Generated ids (title, prompt input, footer buttons) are random per render; the
    /// byte-identity pin normalizes them so only the STRUCTURE is compared. Trailing spaces per
    /// line are trimmed on both sides so an editor cannot silently break the pin.</summary>
    private static string NormalizeGeneratedIds(string markup)
    {
        var normalized = Regex.Replace(markup, "[0-9a-f]{32}", "GUID").Replace("\r\n", "\n");
        return string.Join('\n', normalized.Split('\n').Select(line => line.TrimEnd()));
    }

    [Fact]
    public void Default_Dom_IsByteIdentical_To216()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Confirm action")
            .Add(d => d.Message, "Are you sure?"));

        // Captured from the 2.16-shape render (no focus parameters passed): the scope carries
        // only the per-type initial focus and the IsDangerous role logic — no data-restore-focus,
        // no data-initial-focus-selector, no host role.
        NormalizeGeneratedIds(cut.Markup).Should().Be(DefaultConfirmDialog216Markup);
    }

    [Fact]
    public void InitialFocusTargetId_OverridesTheInternalPerTypeId()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Confirm action")
            .Add(d => d.Message, "Are you sure?")
            .Add(d => d.InitialFocusTargetId, "host-field"));

        cut.Find(".tm-focus-scope").GetAttribute("data-initial-focus").Should().Be("host-field",
            "a non-null InitialFocusTargetId beats the internal per-type initial focus (Confirm → Cancel)");
    }

    [Fact]
    public void InitialFocusTargetId_Null_KeepsTheInternalPerTypeId()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Confirm action")
            .Add(d => d.Message, "Are you sure?"));

        var scope = cut.Find(".tm-focus-scope");
        var cancelId = cut.Find(".tm-dialog-btn-cancel").GetAttribute("id");
        scope.GetAttribute("data-initial-focus").Should().Be(cancelId,
            "null keeps today's per-type choice (a confirm starts on Cancel)");
    }

    [Fact]
    public void InitialFocusSelector_IsForwarded_AndKeepsTheIdFallback()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Custom)
            .Add(d => d.Title, "Custom")
            .Add(d => d.InitialFocusSelector, "[data-autofocus]")
            .AddChildContent("<button data-autofocus>Pick</button>"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("data-initial-focus-selector").Should().Be("[data-autofocus]",
            "the selector goes to the scope; on a miss the module falls back to the id, then the first focusable");
    }

    [Fact]
    public void RestoreFocus_DefaultTrue_RendersNoAttribute()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Info")
            .Add(d => d.Message, "Hello"));

        cut.Find(".tm-focus-scope").HasAttribute("data-restore-focus").Should().BeFalse(
            "RestoreFocus defaults to true — the 2.16 DOM has no marker");
    }

    [Fact]
    public void RestoreFocus_False_RendersTheVetoMarker()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Info")
            .Add(d => d.Message, "Hello")
            .Add(d => d.RestoreFocus, false));

        cut.Find(".tm-focus-scope").GetAttribute("data-restore-focus").Should().Be("false",
            "RestoreFocus=false renders data-restore-focus=\"false\" so the module hands focus to the layer underneath");
    }

    [Fact]
    public void DialogRole_Null_KeepsTheIsDangerousLogic()
    {
        var plain = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Alert)
            .Add(d => d.Title, "Info")
            .Add(d => d.Message, "Hello"));
        plain.Find(".tm-focus-scope").GetAttribute("role").Should().Be("dialog");

        var dangerous = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Delete?")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.IsDangerous, true));
        dangerous.Find(".tm-focus-scope").GetAttribute("role").Should().Be("alertdialog");
    }

    [Fact]
    public void DialogRole_NonEmpty_OverridesTheIsDangerousLogic()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Delete?")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.IsDangerous, true)
            .Add(d => d.DialogRole, "dialog"));

        cut.Find(".tm-focus-scope").GetAttribute("role").Should().Be("dialog",
            "a non-empty DialogRole wins over the IsDangerous alertdialog default");
    }

    [Fact]
    public void DialogRole_Whitespace_KeepsTheIsDangerousLogic()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Delete?")
            .Add(d => d.Message, "Sure?")
            .Add(d => d.IsDangerous, true)
            .Add(d => d.DialogRole, "   "));

        cut.Find(".tm-focus-scope").GetAttribute("role").Should().Be("alertdialog",
            "a whitespace-only DialogRole falls back to the IsDangerous default");
    }

    [Fact]
    public void DialogAttributes_ReservedFocusKeys_StillLoseToTheDedicatedParameters()
    {
        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.Title, "Confirm action")
            .Add(d => d.Message, "Are you sure?")
            .Add(d => d.InitialFocusTargetId, "host-field")
            .Add(d => d.RestoreFocus, false)
            .Add(d => d.DialogAttributes, new Dictionary<string, object>
            {
                ["data-initial-focus"] = "sneaky",
                ["data-initial-focus-selector"] = ".sneaky",
                ["data-restore-focus"] = "true",
                ["data-restore-target"] = "sneaky-row",
            }));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("data-initial-focus").Should().Be("host-field",
            "the reserved data-initial-focus key is dropped; the dedicated parameter wins");
        scope.HasAttribute("data-initial-focus-selector").Should().BeFalse(
            "the reserved data-initial-focus-selector key is dropped; no dedicated parameter was passed");
        scope.GetAttribute("data-restore-focus").Should().Be("false",
            "the reserved data-restore-focus key is dropped; RestoreFocus=false wins");
        cut.Find(".tm-dialog-btn-cancel").GetAttribute("id").Should().NotBe("sneaky-row");
    }

    /// <summary>The 2.16-shape markup of a promoted Confirm dialog (generated ids normalized).</summary>
    private const string DefaultConfirmDialog216Markup = """
        <div class="tm-modal-overlay tm-modal--animated tm-modal--visible tm-modal--dialog " data-layout="desktop" popover="manual" blazor:onclick="1" blazor:elementReference=""><div class="tm-modal-container tm-modal--center" blazor:onclick:stopPropagation blazor:elementReference=""><div class="tm-focus-scope tm-dialog tm-dialog--confirm tm-dialog--centered tm-dialog--info" role="dialog" aria-modal="true" aria-labelledby="GUID" tabindex="-1" data-initial-focus="tm-dialog-GUID-cancel" data-testid="tm-focus-scope" blazor:elementReference=""><div class="tm-dialog-icon"><svg class="tm-icon tm-icon-xl tm-icon-current" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><circle cx='12' cy='12' r='10'/><path d='M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3'/><line x1='12' y1='17' x2='12.01' y2='17'/></svg></div>

                        <div class="tm-dialog-content" blazor:elementReference=""><h3 id="GUID" class="tm-dialog-title">Confirm action</h3><p class="tm-dialog-message">Are you sure?</p></div>

                        <div class="tm-dialog-footer tm-modal-footer--inline "><button type="button" class="tm-btn tm-btn-ghost tm-btn-md tm-dialog-btn-cancel" tabindex="0" blazor:onclick="2" id="tm-dialog-GUID-cancel"><span class="tm-btn-label">Cancel</span></button>
                                <button type="button" class="tm-btn tm-btn-primary tm-btn-md tm-dialog-btn-ok" tabindex="0" blazor:onclick="3" id="tm-dialog-GUID-ok"><span class="tm-btn-label">OK</span></button></div></div></div></div>
        """;
}
