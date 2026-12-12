using FluentAssertions;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Overlay;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Overlay;

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8b
/// (<c>02002345-15ee-488c-904d-180cdb27b471</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. TestMaster §16 #4: Auto without a viewport
/// scope paints a desktop popover for ~80–90 ms before the probe flips it
/// to a sheet. Host <c>Class</c> lands on
/// <c>.tm-overlay-panel-sheet__content</c>, not the drawer root.
/// Fáze 8b must also keep Tempo popover chrome off that content
/// (scope <c>.tm-overlay-panel.&lt;class&gt;</c> or reset under the
/// content node) and add visual/E2E coverage for Dashboard, Dropdown
/// and UserMenu sheets.
/// </summary>
public class OverlayPanelAutoNoPopoverOnPhoneTests : LocalizationTestBase
{
    private const string SkipReason =
        "Fáze 8b (02002345): Auto panel without popover flash + sheet Class — docs/testmaster-upstream-2.19-inventory.md";

    [Fact(Skip = SkipReason)]
    public void AutoWithoutViewport_DoesNotMountAPopoverOnTheFirstPaint()
    {
        var cut = Render<TmOverlayPanel>(p => p
            .Add(c => c.IsOpen, true)
            .Add(c => c.MobilePresentation, PanelPresentation.Auto)
            .Add(c => c.Title, "Views")
            .Add(c => c.Class, "tm-dashboard-menu")
            .AddChildContent("<div>Body</div>"));

        cut.FindAll(".tm-overlay-panel").Should().BeEmpty(
            "Auto without a viewport must not mount the InitialMode desktop popover before the probe measures (OVERLAY-AUTO-NO-POPOVER-FLASH)");
        cut.FindAll(".tm-overlay-panel-sheet").Should().BeEmpty(
            "the sheet must also wait for the first measurement — a guessed InitialMode sheet would flicker the other way on desktop");
        cut.FindAll(".tm-viewport-probe").Should().ContainSingle(
            "the hidden probe still mounts so the first measurement can arrive");
    }

    [Fact(Skip = SkipReason)]
    public void Sheet_AppliesHostClassOnTheSheetContent()
    {
        var cut = Render<TmOverlayPanel>(p => p
            .Add(c => c.IsOpen, true)
            .Add(c => c.MobilePresentation, PanelPresentation.Sheet)
            .Add(c => c.Title, "Views")
            .Add(c => c.Class, "tm-dashboard-menu")
            .AddChildContent("<div>Body</div>"));

        var content = cut.Find(".tm-overlay-panel-sheet__content");
        content.ClassList.Should().Contain("tm-dashboard-menu",
            "host Class rides the sheet CONTENT the way it rides the popover root (OVERLAY-SHEET-CLASS / TempoSelectors.Dashboard.OpenMenu)");
        content.ClassList.Should().Contain("tm-overlay-panel-sheet__content");

        cut.Find(".tm-drawer").ClassList.Should().NotContain("tm-dashboard-menu",
            "Class must not land on the drawer root — hosts that keyed .tm-drawer.tm-dashboard-menu migrate to the content node");
    }
}
