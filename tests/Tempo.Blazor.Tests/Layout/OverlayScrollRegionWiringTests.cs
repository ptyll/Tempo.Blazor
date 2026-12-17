using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>
/// F6 review round 1, F17: TmDrawer and TmModal bodies adopted <c>syncScrollRegion</c> (a body that
/// overflows becomes a named, keyboard-reachable scroll region and so adds a tab stop). The
/// attach/stop calls are part of that behaviour change and are pinned here.
/// </summary>
public class OverlayScrollRegionWiringTests : LocalizationTestBase
{
    private const string FocusTrapModule = "./_content/Tempo.Blazor/js/tm-focus-trap.js";

    private BunitJSModuleInterop FocusTrap()
    {
        var module = JSInterop.SetupModule(FocusTrapModule);
        module.SetupVoid("activate", _ => true).SetVoidResult();
        module.SetupVoid("deactivate", _ => true).SetVoidResult();
        module.SetupVoid("syncScrollRegion", _ => true).SetVoidResult();
        module.SetupVoid("stopScrollRegion", _ => true).SetVoidResult();
        module.SetupVoid("updateScrollRegionLabel", _ => true).SetVoidResult();
        return module;
    }

    [Fact]
    public void Drawer_OpenSyncsTheBodyAsAScrollRegion_NamedByItsTitle()
    {
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.Position, DrawerPosition.Right)
            .Add(x => x.Title, "Details")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().NotBeNull("a titled drawer names its scroll region by the title id");
    }

    [Fact]
    public void Drawer_WithoutATitle_NamesItsScrollRegionByTheAriaLabel()
    {
        // F6 r2 G9: an inline sheet has header content, not a Title - its overflowing body used to be
        // a nameless tab stop.
        var module = FocusTrap();

        Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.Position, DrawerPosition.Bottom)
            .Add(x => x.AriaLabel, "Panels")
            .AddChildContent("Body"));

        module.Invocations["syncScrollRegion"].Single().Arguments[3].Should().Be("Panels");
    }
    [Fact]
    public void Drawer_CloseStopsTheScrollRegion()
    {
        var module = FocusTrap();
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.Title, "Details")
            .AddChildContent("Body"));
        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));

        cut.Render(p => p.Add(x => x.IsOpen, false));

        cut.WaitForAssertion(() => module.VerifyInvoke("stopScrollRegion"));
    }

    [Fact]
    public async Task Drawer_DisposeStopsTheScrollRegion()
    {
        var module = FocusTrap();
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .AddChildContent("Body"));
        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

        module.VerifyInvoke("stopScrollRegion");
    }

    [Fact]
    public void Modal_OpenSyncsTheBodyAsAScrollRegion_AndCloseStopsIt()
    {
        var module = FocusTrap();
        var cut = Render<TmModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Details")
            .AddChildContent("Body"));
        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));

        cut.Render(p => p.Add(x => x.Show, false));

        cut.WaitForAssertion(() => module.VerifyInvoke("stopScrollRegion"));
    }

    [Fact]
    public void Modal_TitleChangedWhileOpen_RePointsTheRegionName()
    {
        // cluster-B 8.3: a title that renders (or changes) after the attach must re-point the
        // region's aria wiring — a late title never named the region at all before. The wiring
        // keys on the title's PRESENCE: while untitled the attach forwarded no name at all.
        var module = FocusTrap();
        var cut = Render<TmModal>(p => p
            .Add(x => x.Show, true)
            .AddChildContent("Body"));
        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        module.Invocations["syncScrollRegion"].Single().Arguments[2].Should().BeNull(
            "an untitled modal attaches a nameless region");

        cut.Render(p => p.Add(x => x.Title, "Late title"));

        cut.WaitForAssertion(() => module.VerifyInvoke("updateScrollRegionLabel"));
        var sync = module.Invocations["syncScrollRegion"].Single();
        var update = module.Invocations["updateScrollRegionLabel"].Single();
        update.Arguments.Should().HaveCount(3);
        update.Arguments[0].Should().Be(sync.Arguments[1], "the update targets the same region id");
        update.Arguments[1].Should().Be(cut.Find(".tm-modal-title").Id,
            "the region is re-pointed at the title element that just rendered");
        update.Arguments[2].Should().BeNull();
    }

    /// <summary>
    /// Plan 3d804d82 Fáze 3: a HeaderContent drawer named by host
    /// <c>aria-labelledby</c> forwards that id to the overflowing body
    /// (trimmed, verbatim). AriaLabel is not this path.
    /// </summary>
    [Fact]
    public void Drawer_HeaderContent_HostAriaLabelledBy_NamesTheScrollRegion_WithoutStampingAriaLabel()
    {
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.Position, DrawerPosition.Right)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<h2 id=\"host-drawer-title\">Invoice</h2>")))
            .AddUnmatched("aria-labelledby", "host-drawer-title")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-drawer-title",
            "the overflowing .tm-drawer__body must be named by the same id that names the dialog root");
        call.Arguments[3].Should().BeNull("a labelledby id wins; AriaLabel must not also stamp the region");
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be("host-drawer-title");
        cut.Find(".tm-focus-scope").HasAttribute("aria-label").Should().BeFalse(
            "no AriaLabel was passed; host aria-labelledby names the root and the region");
    }

    /// <summary>
    /// Multiple host ids are HTML IDREFS — pass the attribute value verbatim,
    /// do not take only the first token.
    /// </summary>
    [Fact]
    public void Drawer_HeaderContent_HostAriaLabelledBy_TwoIds_PassedVerbatim()
    {
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<h2 id=\"a\">Invoice</h2><span id=\"b\">#42</span>")))
            .AddUnmatched("aria-labelledby", "a b")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("a b",
            "host aria-labelledby may be multiple ids; LabelledBy is the trimmed string as-is");
        call.Arguments[3].Should().BeNull();
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be("a b");
    }

    /// <summary>
    /// HeaderContent + host <c>aria-label</c> (no labelledby) names the overflowing
    /// body as syncScrollRegion argument 3. Host aria-label wins over
    /// <see cref="TmDrawer.AriaLabel"/>.
    /// </summary>
    [Fact]
    public void Drawer_HeaderContent_HostAriaLabel_NamesTheScrollRegion()
    {
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<span>Custom Header</span>")))
            .AddUnmatched("aria-label", "Invoice drawer")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().BeNull("no labelledby — the region is named by the host aria-label");
        call.Arguments[3].Should().Be("Invoice drawer",
            "host AdditionalAttributes[\"aria-label\"] is syncScrollRegion arg 3");
    }

    /// <summary>
    /// HeaderContent with no host aria-labelledby / aria-label falls back to the
    /// <see cref="TmDrawer.AriaLabel"/> parameter.
    /// </summary>
    [Fact]
    public void Drawer_HeaderContent_AriaLabel_NamesTheScrollRegion_WhenHostAttrsAbsent()
    {
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<span>Custom Header</span>")))
            .Add(x => x.AriaLabel, "Invoice drawer")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().BeNull("no labelledby — the region is named by AriaLabel");
        call.Arguments[3].Should().Be("Invoice drawer",
            "AriaLabel is the HeaderContent fallback after unmatched host aria-labelledby / aria-label");
        cut.Find(".tm-focus-scope").GetAttribute("aria-label").Should().Be("Invoice drawer");
    }

    /// <summary>
    /// Changing unmatched host <c>aria-labelledby</c> while open re-points the
    /// overflowing body (bUnit 2 dropped SetParametersAndRender; same-instance
    /// re-splat goes through Render).
    /// </summary>
    [Fact]
    public void Drawer_HeaderContent_HostAriaLabelledBy_ChangedWhileOpen_RePointsTheRegionName()
    {
        var module = FocusTrap();
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<h2 id=\"first\">First</h2><h2 id=\"second\">Second</h2>")))
            .AddUnmatched("aria-labelledby", "first")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        module.Invocations["syncScrollRegion"].Single().Arguments[2].Should().Be("first");

        cut.Render(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<h2 id=\"first\">First</h2><h2 id=\"second\">Second</h2>")))
            .AddUnmatched("aria-labelledby", "second")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("updateScrollRegionLabel"));
        var sync = module.Invocations["syncScrollRegion"].Single();
        var update = module.Invocations["updateScrollRegionLabel"].Single();
        update.Arguments[0].Should().Be(sync.Arguments[1], "the update targets the same region id");
        update.Arguments[1].Should().Be("second",
            "a later host aria-labelledby re-points the overflowing body");
        update.Arguments[2].Should().BeNull();
    }

    /// <summary>
    /// A modal HeaderContent drawer still forwards host labelledby to the overflowing
    /// body (promote does not change the naming rule).
    /// </summary>
    [Fact]
    public void Drawer_Modal_HeaderContent_HostAriaLabelledBy_NamesTheScrollRegion()
    {
        var top = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js");
        top.SetupVoid("promote", _ => true).SetVoidResult();
        var module = FocusTrap();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, true)
            .Add(x => x.HeaderContent, (RenderFragment)(b =>
                b.AddMarkupContent(0, "<h2 id=\"host-drawer-title\">Invoice</h2>")))
            .AddUnmatched("aria-labelledby", "host-drawer-title")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-drawer-title");
        call.Arguments[3].Should().BeNull();
    }

    /// <summary>
    /// Untitled TmModal with <c>AriaLabelledBy</c> names the overflowing body by
    /// the host id, never dangling <c>_titleId</c> from EffectiveAriaLabelledBy.
    /// </summary>
    [Fact]
    public void Modal_Untitled_AriaLabelledBy_NamesTheScrollRegion()
    {
        var module = FocusTrap();
        var cut = Render<TmModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.AriaLabelledBy, "host-modal-title")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-modal-title",
            "AriaLabelledBy without Title must name the overflowing .tm-modal-body, not dangling _titleId");
        call.Arguments[3].Should().BeNull();
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be("host-modal-title");
        cut.Find(".tm-focus-scope").HasAttribute("aria-label").Should().BeFalse();
    }

    /// <summary>
    /// When both Title and AriaLabelledBy are set, the overflowing body uses the
    /// host id (RegionLabelledBy), not the built-in <c>_titleId</c>.
    /// </summary>
    [Fact]
    public void Modal_TitleAndAriaLabelledBy_RegionUsesHostId()
    {
        var module = FocusTrap();
        var cut = Render<TmModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Details")
            .Add(x => x.AriaLabelledBy, "host-modal-title")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-modal-title",
            "AriaLabelledBy wins over Title for the scroll region; do not pass EffectiveAriaLabelledBy/_titleId");
        call.Arguments[3].Should().BeNull();
        cut.Find(".tm-modal-title").Id.Should().NotBe("host-modal-title");
    }

    /// <summary>
    /// <c>AriaLabelledBy</c> null → a host id while open re-points the overflowing
    /// body (bUnit 2 dropped SetParametersAndRender; same-instance re-splat goes
    /// through Render).
    /// </summary>
    [Fact]
    public void Modal_AriaLabelledBy_NullToHostId_RePointsTheRegionName()
    {
        var module = FocusTrap();
        var cut = Render<TmModal>(p => p
            .Add(x => x.Show, true)
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        module.Invocations["syncScrollRegion"].Single().Arguments[2].Should().BeNull(
            "an untitled modal without AriaLabelledBy attaches a nameless region");

        cut.Render(p => p
            .Add(x => x.Show, true)
            .Add(x => x.AriaLabelledBy, "x")
            .AddChildContent("Body"));

        cut.WaitForAssertion(() => module.VerifyInvoke("updateScrollRegionLabel"));
        var sync = module.Invocations["syncScrollRegion"].Single();
        var update = module.Invocations["updateScrollRegionLabel"].Single();
        update.Arguments[0].Should().Be(sync.Arguments[1], "the update targets the same region id");
        update.Arguments[1].Should().Be("x",
            "AriaLabelledBy null→x re-points the overflowing body at the host id");
        update.Arguments[2].Should().BeNull();
    }

    /// <summary>
    /// Untitled TmDialog with <c>AriaLabelledBy</c> names the overflowing content
    /// by the host id, never dangling <c>_titleId</c>.
    /// </summary>
    [Fact]
    public void Dialog_Untitled_AriaLabelledBy_NamesTheScrollRegion()
    {
        var module = FocusTrap();
        var cut = Render<TmDialog>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.AriaLabelledBy, "host-dialog-title")
            .Add(x => x.Message, "Body")
            .Add(x => x.LayoutMode, TmLayoutMode.Desktop));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-dialog-title",
            "AriaLabelledBy without Title must name the overflowing .tm-dialog-content, not dangling _titleId");
        call.Arguments[3].Should().BeNull();
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be("host-dialog-title");
        cut.Find(".tm-focus-scope").HasAttribute("aria-label").Should().BeFalse();
    }

    /// <summary>
    /// When both Title and AriaLabelledBy are set, the overflowing content uses
    /// the host id.
    /// </summary>
    [Fact]
    public void Dialog_TitleAndAriaLabelledBy_RegionUsesHostId()
    {
        var module = FocusTrap();
        var cut = Render<TmDialog>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Confirm")
            .Add(x => x.AriaLabelledBy, "host-dialog-title")
            .Add(x => x.Message, "Body")
            .Add(x => x.LayoutMode, TmLayoutMode.Desktop));

        cut.WaitForAssertion(() => module.VerifyInvoke("syncScrollRegion"));
        var call = module.Invocations["syncScrollRegion"].Single();
        call.Arguments[2].Should().Be("host-dialog-title",
            "AriaLabelledBy wins over Title for the scroll region; do not pass EffectiveAriaLabelledBy/_titleId");
        call.Arguments[3].Should().BeNull();
        cut.Find(".tm-dialog-title").Id.Should().NotBe("host-dialog-title");
    }
}