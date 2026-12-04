using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.Toolbar;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Toolbar;

/// <summary>
/// Redesign plan 146c7e1b, phase 39 (decision TOOLBAR-DISABLED-REASON-CORE): the opt-in <see cref="TmToolbarReasonProxy"/>, the stop that covers a DISABLED toolbar control that is not a
/// button (a select, a colour picker, a dropdown). It renders nothing while the control is enabled; while disabled it is ONE focusable stop that mirrors the control's role and states the
/// reason as its description and as a tooltip.
/// </summary>
public sealed class TmToolbarReasonProxyTests : LocalizationTestBase
{
    private IRenderedComponent<TmToolbarReasonProxy> RenderProxy(Action<ComponentParameterCollectionBuilder<TmToolbarReasonProxy>>? configure = null, bool disabled = true, string? reason = "Read-only document")
        => Render<TmToolbarReasonProxy>(p =>
        {
            p.Add(c => c.Disabled, disabled);
            p.Add(c => c.Label, "Font family");
            p.Add(c => c.Reason, reason);
            configure?.Invoke(p);
        });

    [Fact]
    public void AnEnabledControl_RendersNothing()
    {
        var cut = RenderProxy(disabled: false);

        cut.Markup.Trim().Should().BeEmpty("the proxy exists only while the control underneath is disabled");
    }

    [Fact]
    public void ASelectProxy_IsAFocusableComboboxStop_DescribedByItsReason()
    {
        var cut = RenderProxy(p => p.Add(c => c.DataTestId, "font-reason"));

        var proxy = cut.Find("[data-testid='font-reason']");
        proxy.GetAttribute("role").Should().Be("combobox");
        proxy.GetAttribute("tabindex").Should().Be("0");
        proxy.GetAttribute("aria-expanded").Should().Be("false");
        proxy.GetAttribute("aria-disabled").Should().Be("true");
        proxy.GetAttribute("aria-label").Should().Be("Font family");
        proxy.GetAttribute("aria-haspopup").Should().BeNull();
        proxy.HasAttribute("data-tm-toolbar-control").Should().BeTrue("it is the roving control of its toolbar item");
        proxy.GetAttribute("data-tm-reason").Should().Be("Read-only document", "the toolbar compares the reason text for its one-stop-per-group rule");
        proxy.GetAttribute("aria-describedby").Should().NotBeNullOrWhiteSpace();
        cut.Find(".tm-toolbar-btn-reason").GetAttribute("role").Should().Be("tooltip");
        cut.Find(".tm-toolbar-btn-reason").TextContent.Should().Contain("Read-only document");
        proxy.HasAttribute("title").Should().BeFalse("a native title is never the carrier of a reason");
    }

    [Fact]
    public void APickerProxy_IsAButton_MirroringTheRealTriggersPopup()
    {
        var cut = RenderProxy(p => p.Add(c => c.Kind, ToolbarReasonProxyKind.Picker).Add(c => c.PopupKind, "dialog"));

        var proxy = cut.Find(".tm-toolbar-reason-proxy");
        proxy.GetAttribute("role").Should().Be("button");
        proxy.GetAttribute("aria-haspopup").Should().Be("dialog");
        proxy.HasAttribute("aria-expanded").Should().BeFalse();

        RenderProxy(p => p.Add(c => c.Kind, ToolbarReasonProxyKind.Picker)).Find(".tm-toolbar-reason-proxy").GetAttribute("aria-haspopup").Should().Be("true");
    }

    [Fact]
    public void ABlankReason_FallsBackToTheLocalizedUnavailableText()
    {
        var cut = RenderProxy(reason: "  ");

        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason").Should().Be("Not available");
    }

    [Fact]
    public void ATap_RevealsTheReason_AndRaisesOnReasonRevealed()
    {
        var revealed = 0;
        var cut = RenderProxy(p => p.Add(c => c.OnReasonRevealed, () => { revealed++; }));

        cut.Find(".tm-toolbar-reason-proxy").Click();

        revealed.Should().Be(1);
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Fact]
    public void Escape_DismissesAShowingReason_RaisesOnReasonDismissed_AndNeverSwallowsAKey()
    {
        var dismissed = 0;
        var cut = RenderProxy(p => p.Add(c => c.OnReasonDismissed, () => { dismissed++; }));

        cut.Find(".tm-toolbar-reason-proxy").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        dismissed.Should().Be(0, "nothing showing: nothing to dismiss");

        cut.Find(".tm-toolbar-reason-proxy").Click();
        cut.Find(".tm-toolbar-reason-proxy").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        dismissed.Should().Be(1);
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-dismissed").Should().Be("true");
        cut.Find(".tm-toolbar-reason-proxy").Attributes.Select(a => a.Name).Should().NotContain("blazor:onkeydown:stoppropagation");
    }

    [Fact]
    public void CloseReason_ClosesATappedCard()
    {
        var cut = RenderProxy();
        cut.Find(".tm-toolbar-reason-proxy").Click();

        cut.InvokeAsync(() => cut.Instance.CloseReason());

        cut.Find(".tm-toolbar-reason-proxy").HasAttribute("data-tm-reason-open").Should().BeFalse();
    }

    [Fact]
    public void InsideAToolbar_OnlyOneTappedCardIsOpen_AcrossAButtonAndAProxy()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toolbar.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var cut = Render<TmToolbar>(p => p.AddChildContent(b =>
        {
            b.OpenComponent<TmToolbarButton>(0);
            b.AddAttribute(1, nameof(TmToolbarButton.Text), "Bold");
            b.AddAttribute(2, nameof(TmToolbarButton.Disabled), true);
            b.AddAttribute(3, nameof(TmToolbarButton.DisabledReason), "Read-only");
            b.CloseComponent();
            b.OpenComponent<TmToolbarReasonProxy>(10);
            b.AddAttribute(11, nameof(TmToolbarReasonProxy.Disabled), true);
            b.AddAttribute(12, nameof(TmToolbarReasonProxy.Label), "Font");
            b.AddAttribute(13, nameof(TmToolbarReasonProxy.Reason), "Read-only");
            b.CloseComponent();
        }));

        cut.Find("button.tm-toolbar-btn").Click();
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-open").Should().Be("true");
        cut.Find(".tm-toolbar-reason-proxy").Click();

        cut.WaitForAssertion(() => cut.Find("button.tm-toolbar-btn").HasAttribute("data-tm-reason-open").Should().BeFalse());
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Fact]
    public void AdditionalAttributes_LandOnTheStop_AndTheClassIsAppended()
    {
        var cut = RenderProxy(p => p
            .Add(c => c.Class, "host-proxy")
            .AddUnmatched("data-command", "fontFamily"));

        var proxy = cut.Find(".tm-toolbar-reason-proxy");
        proxy.ClassList.Should().Contain("host-proxy");
        proxy.GetAttribute("data-command").Should().Be("fontFamily");
    }

    [Fact]
    public void WithoutTheOptIn_ATmToolbar_HasIdenticalMarkup()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toolbar.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var plain = Render<TmToolbar>(p => p.AddChildContent(b =>
        {
            b.OpenComponent<TmToolbarButton>(0);
            b.AddAttribute(1, nameof(TmToolbarButton.Text), "Bold");
            b.AddAttribute(2, nameof(TmToolbarButton.Disabled), true);
            b.CloseComponent();
        }));
        var withEnabledProxy = Render<TmToolbar>(p => p.AddChildContent(b =>
        {
            b.OpenComponent<TmToolbarButton>(0);
            b.AddAttribute(1, nameof(TmToolbarButton.Text), "Bold");
            b.AddAttribute(2, nameof(TmToolbarButton.Disabled), true);
            b.CloseComponent();
            b.OpenComponent<TmToolbarReasonProxy>(10);
            b.AddAttribute(11, nameof(TmToolbarReasonProxy.Label), "Font");
            b.CloseComponent();
        }));

        static string Normalise(string markup) => System.Text.RegularExpressions.Regex.Replace(markup, @"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f-]+|tm-[a-z]+-[0-9a-f]{8,}|\d{6,}| blazor:[a-z:]+=""\d+""", string.Empty);
        Normalise(withEnabledProxy.Markup).Should().Be(Normalise(plain.Markup), "an enabled proxy renders nothing: the toolbar DOM is the one it always had");
        plain.Markup.Should().NotContain("tm-toolbar-reason-proxy").And.NotContain("data-tm-reason").And.NotContain("tm-toolbar-btn-reason");
    }

    // ── phase 39 fix round ────────────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void EnterAndSpace_RevealTheReason_LikeATap(string key)
    {
        var revealed = 0;
        var cut = RenderProxy(p => p.Add(c => c.OnReasonRevealed, () => { revealed++; }));

        cut.Find(".tm-toolbar-reason-proxy").KeyDown(new KeyboardEventArgs { Key = key });

        revealed.Should().Be(1, "the proxy is a span: Enter / Space have no native action, so the component stands in for them (keyboard-activation convention)");
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Theory]
    [InlineData("Enter", true, false, false)]
    [InlineData("Enter", false, true, false)]
    [InlineData(" ", false, false, true)]
    [InlineData("a", false, false, false)]
    public void AChordOrAnotherKey_RevealsNothing(string key, bool ctrl, bool alt, bool meta)
    {
        var revealed = 0;
        var cut = RenderProxy(p => p.Add(c => c.OnReasonRevealed, () => { revealed++; }));

        cut.Find(".tm-toolbar-reason-proxy").KeyDown(new KeyboardEventArgs { Key = key, CtrlKey = ctrl, AltKey = alt, MetaKey = meta });

        revealed.Should().Be(0);
        cut.Find(".tm-toolbar-reason-proxy").HasAttribute("data-tm-reason-open").Should().BeFalse();
    }

    [Fact]
    public void WhenTheControlIsEnabledAgain_ATappedOrDismissedCardDoesNotComeBack()
    {
        var cut = RenderProxy();
        cut.Find(".tm-toolbar-reason-proxy").Click();
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Render(p => p.Add(c => c.Disabled, false).Add(c => c.Label, "Font family").Add(c => c.Reason, "Read-only document"));
        cut.Markup.Trim().Should().BeEmpty();
        cut.Render(p => p.Add(c => c.Disabled, true).Add(c => c.Label, "Font family").Add(c => c.Reason, "Read-only document"));

        cut.Find(".tm-toolbar-reason-proxy").HasAttribute("data-tm-reason-open").Should().BeFalse("the state of the previous disabled period is gone");

        cut.Find(".tm-toolbar-reason-proxy").Click();
        cut.Find(".tm-toolbar-reason-proxy").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("data-tm-reason-dismissed").Should().Be("true");
        cut.Render(p => p.Add(c => c.Disabled, false).Add(c => c.Label, "Font family").Add(c => c.Reason, "Read-only document"));
        cut.Render(p => p.Add(c => c.Disabled, true).Add(c => c.Label, "Font family").Add(c => c.Reason, "Read-only document"));
        cut.Find(".tm-toolbar-reason-proxy").HasAttribute("data-tm-reason-dismissed").Should().BeFalse();
    }

    [Fact]
    public void HostAttributes_CannotOverrideTheStopsOwnContract()
    {
        var cut = RenderProxy(p => p
            .AddUnmatched("role", "link")
            .AddUnmatched("tabindex", "-1")
            .AddUnmatched("aria-label", "Hijacked")
            .AddUnmatched("aria-disabled", "false")
            .AddUnmatched("aria-describedby", "elsewhere")
            .AddUnmatched("data-tm-reason", "other")
            .AddUnmatched("data-tm-toolbar-control", "no")
            .AddUnmatched("data-command", "fontFamily"));

        var proxy = cut.Find(".tm-toolbar-reason-proxy");
        proxy.GetAttribute("role").Should().Be("combobox");
        proxy.GetAttribute("tabindex").Should().Be("0");
        proxy.GetAttribute("aria-label").Should().Be("Font family");
        proxy.GetAttribute("aria-disabled").Should().Be("true");
        proxy.GetAttribute("aria-describedby").Should().NotBe("elsewhere");
        proxy.GetAttribute("data-tm-reason").Should().Be("Read-only document");
        proxy.ClassList.Should().Contain("tm-toolbar-reason-proxy");
        proxy.GetAttribute("data-command").Should().Be("fontFamily", "any other attribute still lands");
    }

    [Theory]
    [InlineData("dialog", "dialog")]
    [InlineData(" Dialog ", "dialog")]
    [InlineData("menu", "menu")]
    [InlineData("listbox", "listbox")]
    [InlineData("true", "true")]
    [InlineData("false", "true")]
    [InlineData("bogus", "true")]
    [InlineData("", "true")]
    [InlineData(null, "true")]
    public void APickerPopupKind_IsValidated_AgainstTheAriaHasPopupTokens(string? given, string expected)
    {
        var cut = RenderProxy(p => p.Add(c => c.Kind, ToolbarReasonProxyKind.Picker).Add(c => c.PopupKind, given));

        cut.Find(".tm-toolbar-reason-proxy").GetAttribute("aria-haspopup").Should().Be(expected);
    }

    [Fact]
    public void TheTestId_IsTheRootTestId_AndIsNotPrefixed()
    {
        var cut = RenderProxy(p => p.Add(c => c.DataTestId, "font-reason").Add(c => c.TestIdPrefix, "ribbon"));

        cut.Find("[data-testid='font-reason']").Should().NotBeNull();
        RenderProxy().Find(".tm-toolbar-reason-proxy").HasAttribute("data-testid").Should().BeFalse();
    }
}
