using AngleSharp.Dom;
using FluentAssertions;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Gallery;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9, backlog 605972e5). Gated overlays
/// (TmDialog / TmModal / modal TmDrawer / TmLightbox / TmCommandPalette /
/// TmKeyboardShortcutsHelp) wait on <c>PromotedScopeGate.ScopeActive</c>
/// before <c>TmFocusScope.Active</c>, so the first paint / SSR has no
/// <c>role=dialog</c>. Fáze 2 adds hidden <c>ExposeSemanticsWhileGated</c> on the
/// scope; those overlays opt in. A bare inactive <c>TmFocusScope</c> must keep
/// dropping the role
/// (<see cref="TmFocusScopeTests.Inactive_DropsTheDialogSemantics"/>). Un-skip
/// the overlay cases in Fáze 2.
/// </summary>
public class TmFocusScopeFirstRenderAriaTests : LocalizationTestBase
{
    private const string TopLayerModule = "./_content/Tempo.Blazor/js/tm-top-layer.js";

    private const string SkipUntilPhase2 =
        "Fáze 2 (605972e5): ExposeSemanticsWhileGated stamps role/aria-modal/labelledby on first render; un-skip in overlay-a11y-i-busy phase";

    /// <summary>
    /// Holds <c>promote</c> pending so <c>ScopeActive</c> stays false — the first-paint
    /// window. Loose JSInterop alone can complete promote and flip Active.
    /// </summary>
    private void HoldPromotePending()
    {
        JSInterop.SetupModule(TopLayerModule).SetupVoid("promote", _ => true);
    }

    [Fact]
    public void BareInactiveScope_DropsTheDialogSemantics()
    {
        var cut = Render<TmFocusScope>(p => p
            .Add(s => s.Active, false)
            .AddChildContent("<button>Save</button>"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().BeNull(
            "ExposeSemanticsWhileGated is overlay-owned; a bare inactive scope must not grow a role");
        scope.GetAttribute("aria-modal").Should().BeNull();
        scope.GetAttribute("tabindex").Should().BeNull();
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmModal_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Price")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .AddChildContent("<p>Body</p>"));

        AssertGatedDialog(cut.Find(".tm-focus-scope"), cut.Find(".tm-modal-title").GetAttribute("id"));
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmDialog_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmDialog>(p => p
            .Add(d => d.Show, true)
            .Add(d => d.Title, "Confirm")
            .Add(d => d.Type, DialogType.Confirm)
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop));

        AssertGatedDialog(cut.Find(".tm-focus-scope"), cut.Find(".tm-dialog-title").GetAttribute("id"));
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void ModalTmDrawer_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmDrawer>(p => p
            .Add(d => d.IsOpen, true)
            .Add(d => d.Modal, true)
            .Add(d => d.Title, "Filters")
            .Add(d => d.LayoutMode, TmLayoutMode.Desktop)
            .AddChildContent("<p>Body</p>"));

        AssertGatedDialog(cut.Find(".tm-focus-scope"), cut.Find(".tm-drawer__title").GetAttribute("id"));
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmLightbox_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmLightbox>(p => p.Add(l => l.IsOpen, true));

        var scope = cut.Find(".tm-focus-scope.tm-lightbox");
        AssertGatedDialog(scope, titleId: null);
        scope.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace(
            "TmLightbox names the gated dialog via aria-label (TmLightbox_Aria)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmCommandPalette_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmCommandPalette>(p => p
            .Add(c => c.IsOpen, true)
            .Add(c => c.Actions, new List<ICommandPaletteAction>()));

        var scope = cut.Find(".tm-focus-scope.tm-command-palette");
        AssertGatedDialog(scope, titleId: null);
        scope.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace(
            "TmCommandPalette names the gated dialog via aria-label (TmCommandPalette_Aria)");
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmKeyboardShortcutsHelp_FirstRender_ExposesDialogSemanticsWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmKeyboardShortcutsHelp>(p => p.Add(h => h.IsVisible, true));

        var scope = cut.Find(".tm-focus-scope.tm-keyboard-shortcuts-modal");
        var titleId = cut.Find(".tm-keyboard-shortcuts-title").GetAttribute("id");
        AssertGatedDialog(scope, titleId);
    }

    [Fact(Skip = SkipUntilPhase2)]
    public void TmModal_FirstRender_ExposesAriaDescribedByWhileGated()
    {
        HoldPromotePending();

        var cut = Render<TmModal>(p => p
            .Add(m => m.Show, true)
            .Add(m => m.Title, "Price")
            .Add(m => m.AriaDescribedBy, "host-desc")
            .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
            .AddChildContent("<p id=\"host-desc\">Body</p>"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("dialog");
        scope.GetAttribute("aria-describedby").Should().Be("host-desc",
            "ExposeSemanticsWhileGated stamps aria-describedby on the first paint (TmModal.AriaDescribedBy)");
        scope.GetAttribute("tabindex").Should().BeNull();
        scope.HasAttribute("data-tm-focus-trap-active").Should().BeFalse();
    }

    private static void AssertGatedDialog(AngleSharp.Dom.IElement scope, string? titleId)
    {
        scope.GetAttribute("role").Should().Be("dialog",
            "gated overlays are visible before ScopeActive; AT must see role=dialog on the first paint");
        scope.GetAttribute("aria-modal").Should().Be("true");
        scope.GetAttribute("aria-labelledby").Should().Be(titleId);
        scope.GetAttribute("tabindex").Should().BeNull(
            "tabindex=-1 and data-tm-focus-trap-active stay Active-only");
        scope.HasAttribute("data-tm-focus-trap-active").Should().BeFalse();
    }
}
