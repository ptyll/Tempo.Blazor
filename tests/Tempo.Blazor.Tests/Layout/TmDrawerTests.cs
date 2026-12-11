using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.Layout;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>TDD tests for TmDrawer.</summary>
public class TmDrawerTests : LocalizationTestBase
{
    // ── Open / Closed ──────────────────────────────────────

    [Fact]
    public void Drawer_WhenClosed_RendersNothing()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, false)
            .AddChildContent("Content"));

        cut.FindAll(".tm-drawer").Should().BeEmpty();
    }

    [Fact]
    public void Drawer_WhenOpen_RendersDrawer()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .AddChildContent("Drawer content"));

        cut.Find(".tm-drawer").Should().NotBeNull();
        cut.Markup.Should().Contain("Drawer content");
    }

    // ── ARIA roles ─────────────────────────────────────────

    [Fact]
    public void Drawer_HasRoleDialog()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .AddChildContent("Content"));

        var dialog = cut.Find("[role='dialog']");
        dialog.Should().NotBeNull();
        dialog.GetAttribute("aria-modal").Should().Be("true");
    }

    // ── Position ───────────────────────────────────────────

    [Theory]
    [InlineData(DrawerPosition.Right, "tm-drawer--right")]
    [InlineData(DrawerPosition.Left, "tm-drawer--left")]
    public void Drawer_Position_AppliesCssClass(DrawerPosition pos, string expectedClass)
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Position, pos)
            .AddChildContent("Content"));

        cut.Find(".tm-drawer").ClassList.Should().Contain(expectedClass);
    }

    // ── Title ──────────────────────────────────────────────

    [Fact]
    public void Drawer_Title_RendersInHeader()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Title, "Edit Record")
            .AddChildContent("Content"));

        cut.Find(".tm-drawer__title").TextContent.Should().Contain("Edit Record");
    }

    // ── Width ──────────────────────────────────────────────

    [Fact]
    public void Drawer_CustomWidth_AppliesStyle()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Width, "600px")
            .AddChildContent("Content"));

        var panel = cut.Find(".tm-drawer__panel");
        panel.GetAttribute("style").Should().Contain("600px");
    }

    // ── Close button ───────────────────────────────────────

    [Fact]
    public void Drawer_CloseButton_IsShownByDefault()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .AddChildContent("Content"));

        cut.FindAll(".tm-drawer__close").Should().HaveCount(1);
    }

    [Fact]
    public void Drawer_CloseButton_CanBeHidden()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.ShowCloseButton, false)
            .AddChildContent("Content"));

        cut.FindAll(".tm-drawer__close").Should().BeEmpty();
    }

    [Fact]
    public void Drawer_CloseButtonClick_FiresIsOpenChanged()
    {
        bool isOpen = true;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, v => isOpen = v))
            .AddChildContent("Content"));

        cut.Find(".tm-drawer__close").Click();

        isOpen.Should().BeFalse();
    }

    // ── Overlay ────────────────────────────────────────────

    [Fact]
    public void Drawer_Overlay_IsShownByDefault()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .AddChildContent("Content"));

        cut.FindAll(".tm-drawer__overlay").Should().HaveCount(1);
        cut.Find(".tm-focus-scope").QuerySelector(".tm-drawer__overlay").Should().NotBeNull(
            "the backdrop is a child of the trapped root, so the trap cannot mark it inert");
    }

    [Fact]
    public void Drawer_Overlay_CanBeHidden()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.ShowOverlay, false)
            .AddChildContent("Content"));

        cut.FindAll(".tm-drawer__overlay").Should().BeEmpty();
    }

    [Fact]
    public void Drawer_OverlayClick_ClosesDrawer()
    {
        bool isOpen = true;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, v => isOpen = v))
            .AddChildContent("Content"));

        cut.Find(".tm-drawer__overlay").Click();

        isOpen.Should().BeFalse();
    }

    [Fact]
    public void Drawer_OverlayClick_DoesNotClose_WhenDisabled()
    {
        bool isOpen = true;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.CloseOnOverlayClick, false)
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, v => isOpen = v))
            .AddChildContent("Content"));

        cut.Find(".tm-drawer__overlay").Click();

        isOpen.Should().BeTrue();
    }

    // ── Escape key (document-level via focus-trap module) ──

    [Fact]
    public async Task Drawer_EscapeKey_ClosesDrawer()
    {
        bool isOpen = true;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, v => isOpen = v))
            .AddChildContent("Content"));

        // Esc is delivered by the shared focus-trap module at the document level so it works
        // regardless of where focus sits; the module calls the scope, which the drawer forwards.
        await cut.InvokeAsync(() => cut.FindComponent<Tempo.Blazor.Components.Feedback.TmFocusScope>().Instance.HandleFocusTrapEscapeAsync());

        isOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Drawer_EscapeKey_DoesNotClose_WhenCloseOnEscapeFalse()
    {
        bool isOpen = true;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.CloseOnEscape, false)
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, v => isOpen = v))
            .AddChildContent("Content"));

        await cut.InvokeAsync(() => cut.FindComponent<Tempo.Blazor.Components.Feedback.TmFocusScope>().Instance.HandleFocusTrapEscapeAsync());

        isOpen.Should().BeTrue();
    }

    [Fact]
    public async Task Drawer_EscapeKey_WithAnOnEscapeHandler_RaisesIt_AndLeavesTheClosingToTheConsumer()
    {
        // Phase 40 fix round: a consumer that must report the Escape BEFORE it closes (the core sheet raises OnDismissed("escape") first) takes the key itself.
        var escapes = 0;
        var closes = 0;
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnEscape, EventCallback.Factory.Create(this, () => escapes++))
            .Add(x => x.IsOpenChanged, EventCallback.Factory.Create<bool>(this, _ => closes++))
            .AddChildContent("Content"));

        await cut.InvokeAsync(() => cut.FindComponent<Tempo.Blazor.Components.Feedback.TmFocusScope>().Instance.HandleFocusTrapEscapeAsync());

        escapes.Should().Be(1);
        closes.Should().Be(0, "the handler decides when the drawer closes");
    }

    // ── Header / Footer slots ──────────────────────────────

    [Fact]
    public void Drawer_HeaderContent_RendersInHeader()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.HeaderContent, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Custom Header</span>")))
            .AddChildContent("Body content"));

        cut.Find(".tm-drawer__header").InnerHtml.Should().Contain("Custom Header");
    }

    [Fact]
    public void Drawer_FooterContent_Renders()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.FooterContent, (RenderFragment)(b => b.AddMarkupContent(0, "<button>Save</button>")))
            .AddChildContent("Body"));

        cut.Find(".tm-drawer__footer").InnerHtml.Should().Contain("Save");
    }

    // ── Activate after promote (F3 follow-up, c51ddf81 #1) ────────────────────

    [Fact]
    public void TmDrawer_FocusTrap_ActivatesOnlyAfterPromotion()
    {
        var top = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js");
        var promote = top.SetupVoid("promote", _ => true); // no result: the call stays pending
        var trap = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-focus-trap.js");
        var activate = trap.SetupVoid("activate", _ => true).SetVoidResult();

        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, true)
            .AddChildContent("Drawer content"));

        activate.Invocations["activate"].Should().BeEmpty(
            "a modal drawer's trap must not activate while the promote interop is still pending — " +
            "an unpromoted popover root can be display:none and the initial-focus move would land on <body>");

        promote.SetVoidResult();
        cut.WaitForAssertion(() => activate.Invocations["activate"].Should().HaveCount(1, "completing the promote is what releases the trap's activation"));
    }

    // ── Overlay a11y parity (2.19.0, BF-2.19-UPSTREAM-API §4) ───────────────

    [Fact]
    public void RestoreFocus_DefaultsToTrue_AndRendersTheRestoreTarget()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Title, "T")
            .Add(x => x.RestoreFocusTargetId, "grid-root")
            .AddChildContent("Content"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("data-restore-target").Should().Be("grid-root");
        scope.HasAttribute("data-restore-focus").Should().BeFalse(
            "the default restore path is byte-identical to the pre-existing contract");
    }

    [Fact]
    public void RestoreFocus_False_StampsDataRestoreFocusFalse_OnModalAndInline()
    {
        var modal = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, true)
            .Add(x => x.RestoreFocus, false)
            .Add(x => x.RestoreFocusTargetId, "grid-root")
            .AddChildContent("Content"));

        var modalScope = modal.Find(".tm-focus-scope");
        modalScope.GetAttribute("data-restore-focus").Should().Be("false");
        modalScope.HasAttribute("data-restore-target").Should().BeFalse(
            "the host that switched the restore off owns the destination");

        var inline = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Modal, false)
            .Add(x => x.RestoreFocus, false)
            .Add(x => x.RestoreFocusTargetId, "grid-root")
            .AddChildContent("Content"));

        inline.Find(".tm-focus-scope").GetAttribute("data-restore-focus").Should().Be("false",
            "an inline non-modal drawer stamps the same data-restore-focus as a modal one");
    }

    [Fact]
    public void InitialFocusTargetId_AndAriaDescribedBy_ForwardToTheScope()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Title, "Filters")
            .Add(x => x.InitialFocusTargetId, "drawer-search")
            .Add(x => x.AriaDescribedBy, "drawer-hint")
            .AddChildContent("<input id=\"drawer-search\" /><p id=\"drawer-hint\">hint</p>"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("data-initial-focus").Should().Be("drawer-search");
        scope.GetAttribute("aria-describedby").Should().Be("drawer-hint");
    }

    [Fact]
    public void RestoreFocusTargetId_Idrefs_PassThroughAsTheRawString()
    {
        var cut = Render<TmDrawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.RestoreFocusTargetId, "gone live-target")
            .AddChildContent("Content"));

        cut.Find(".tm-focus-scope").GetAttribute("data-restore-target").Should().Be("gone live-target",
            "C# keeps the IDREFS string; JS splits it");
    }
}
