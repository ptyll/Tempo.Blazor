using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Toolbar;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Toolbar;

/// <summary>
/// Redesign plan 146c7e1b, phase 29 (decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE): the ADDITIVE <c>DisabledReason</c> of
/// <see cref="TmToolbarButton"/> / <see cref="TmToolbarItem"/>. A disabled button that states why is aria-disabled (it stays in the Tab order) with the reason as
/// its description and as a tooltip; without a reason nothing changes.
/// </summary>
public sealed class TmToolbarButtonDisabledReasonTests : LocalizationTestBase
{
    private const string ToolbarModule = "./_content/Tempo.Blazor/js/tm-toolbar.js";

    private void SetupModule()
    {
        var module = JSInterop.SetupModule(ToolbarModule);
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
    }

    private IRenderedComponent<TmToolbarButton> RenderButton(bool disabled = true, string? reason = "Not available while comparing", Action? click = null)
        => Render<TmToolbarButton>(p => p
            .Add(c => c.Icon, "bold")
            .Add(c => c.Text, "Bold")
            .Add(c => c.Tooltip, "Bold")
            .Add(c => c.Disabled, disabled)
            .Add(c => c.DisabledReason, reason)
            .Add(c => c.OnClick, () => click?.Invoke()));

    [Fact]
    public void WithoutAReason_ADisabledButtonIsTheNativeDisabledButton_AsBefore()
    {
        var cut = RenderButton(reason: null);

        var button = cut.Find("button.tm-toolbar-btn");
        button.HasAttribute("disabled").Should().BeTrue();
        button.HasAttribute("aria-disabled").Should().BeFalse();
        button.HasAttribute("aria-describedby").Should().BeFalse();
        button.GetAttribute("title").Should().Be("Bold");
        cut.FindAll(".tm-toolbar-btn-reason").Should().BeEmpty();
    }

    [Fact]
    public void ABlankReason_IsNoReason()
    {
        var cut = RenderButton(reason: "   ");

        cut.Find("button.tm-toolbar-btn").HasAttribute("disabled").Should().BeTrue();
        cut.FindAll(".tm-toolbar-btn-reason").Should().BeEmpty();
    }

    [Fact]
    public void AnEnabledButton_IgnoresTheReason()
    {
        var cut = RenderButton(disabled: false);

        var button = cut.Find("button.tm-toolbar-btn");
        button.HasAttribute("disabled").Should().BeFalse();
        button.HasAttribute("aria-disabled").Should().BeFalse();
        button.HasAttribute("aria-describedby").Should().BeFalse();
        cut.FindAll(".tm-toolbar-btn-reason").Should().BeEmpty();
    }

    [Fact]
    public void ADisabledButtonWithAReason_IsAriaDisabled_StaysFocusable_AndIsDescribedByTheReason()
    {
        var cut = RenderButton();

        var button = cut.Find("button.tm-toolbar-btn");
        button.HasAttribute("disabled").Should().BeFalse("a natively disabled button is not in the Tab order, so its reason could not be reached");
        button.GetAttribute("aria-disabled").Should().Be("true");
        button.HasAttribute("title").Should().BeFalse("the native title is not the carrier of the reason");
        button.GetAttribute("aria-label").Should().Be("Bold", "the name is the label; the reason is the description");
        var reason = cut.Find("#" + button.GetAttribute("aria-describedby"));
        reason.ClassList.Should().Contain("tm-toolbar-btn-reason");
        reason.GetAttribute("role").Should().Be("tooltip");
        reason.QuerySelector("[aria-hidden='true']")!.TextContent.Should().Contain("Bold", "the visible label in front of the reason is decorative");
        reason.TextContent.Should().Contain("Not available while comparing");
    }

    [Fact]
    public void AClick_OnTheAriaDisabledButton_RunsNothing_AndRevealsTheReason()
    {
        var clicks = 0;
        var cut = RenderButton(click: () => clicks++);

        cut.Find("button.tm-toolbar-btn").Click();

        clicks.Should().Be(0);
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-open").Should().Be("true", "a tap has no hover or focus to show the reason");
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void EnterAndSpace_OnTheAriaDisabledButton_ActivateNothing(string key)
    {
        var clicks = 0;
        var cut = RenderButton(click: () => clicks++);

        // A native <button> turns Enter / Space into a click; ClickAsync is the one gate, so the activation is a no-op.
        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = key });
        cut.Find("button.tm-toolbar-btn").Click();

        clicks.Should().Be(0);
    }

    [Fact]
    public void EnablingTheButtonAgain_ForgetsATappedCard_SoTheNextDisabledPeriodStartsClosed()
    {
        var cut = RenderButton();
        cut.Find("button.tm-toolbar-btn").Click();
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Render(p => p.Add(c => c.Disabled, false));
        cut.Render(p => p.Add(c => c.Disabled, true));

        cut.Find("button.tm-toolbar-btn").HasAttribute("data-tm-reason-open").Should().BeFalse("the tapped card of the earlier disabled period must not come back");
    }

    [Fact]
    public void EnablingTheButtonAgain_ForgetsADismissedCard()
    {
        var cut = RenderButton();
        cut.Find("button.tm-toolbar-btn").Click();
        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-dismissed").Should().Be("true");

        cut.Render(p => p.Add(c => c.Disabled, false));
        cut.Render(p => p.Add(c => c.Disabled, true));

        cut.Find("button.tm-toolbar-btn").HasAttribute("data-tm-reason-dismissed").Should().BeFalse();
    }

    [Fact]
    public void Escape_DismissesTheReason_UntilTheNextFocusOrHover()
    {
        var cut = RenderButton();
        cut.Find("button.tm-toolbar-btn").Click();
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        var button = cut.Find("button.tm-toolbar-btn");
        button.HasAttribute("data-tm-reason-open").Should().BeFalse();
        button.GetAttribute("data-tm-reason-dismissed").Should().Be("true", "WCAG 1.4.13: dismissible without moving the pointer or the focus");

        button.Blur();
        cut.Find("button.tm-toolbar-btn").HasAttribute("data-tm-reason-dismissed").Should().BeFalse("it comes back with the next focus");
    }

    [Fact]
    public void AnOrdinaryButton_RegistersNoReasonEvents()
    {
        var plain = Render<TmToolbarButton>(p => p.Add(c => c.Text, "Plain").Add(c => c.Icon, "bold"));
        var withReason = RenderButton();

        plain.Find("button").Attributes.Select(a => a.Name).Should().NotContain(["blazor:onkeydown", "blazor:onblur", "blazor:onmouseleave"], "an ordinary button re-renders on none of them");
        withReason.Find("button").Attributes.Select(a => a.Name).Should().Contain("blazor:onkeydown");
    }

    [Fact]
    public void TheReason_FollowsTheDisabledState()
    {
        var cut = RenderButton();
        cut.Find("button.tm-toolbar-btn").GetAttribute("aria-disabled").Should().Be("true");

        cut.Render(p => p.Add(c => c.Disabled, false));

        var button = cut.Find("button.tm-toolbar-btn");
        button.HasAttribute("aria-disabled").Should().BeFalse();
        button.GetAttribute("title").Should().Be("Bold");
        cut.FindAll(".tm-toolbar-btn-reason").Should().BeEmpty();
    }

    [Fact]
    public void AToggle_KeepsItsPressedState_WhileDisabledWithAReason()
    {
        var cut = Render<TmToolbarButton>(p => p
            .Add(c => c.Icon, "bold").Add(c => c.Text, "Bold").Add(c => c.Pressed, true)
            .Add(c => c.Disabled, true).Add(c => c.DisabledReason, "Read-only"));

        var button = cut.Find("button");
        button.GetAttribute("aria-pressed").Should().Be("true");
        button.GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public void ATextOnlyButton_WithAReason_StillHasTheLabelAsItsName_NotTheReason()
    {
        var cut = Render<TmToolbarButton>(p => p
            .Add(c => c.Text, "Export").Add(c => c.Disabled, true).Add(c => c.DisabledReason, "Busy"));

        cut.Find("button").GetAttribute("aria-label").Should().Be("Export");
    }

    private RenderFragment Bar(bool disabled, string? reason) => builder =>
    {
        builder.OpenComponent<TmToolbarButton>(0);
        builder.AddComponentParameter(1, nameof(TmToolbarButton.Text), "Alpha");
        builder.AddComponentParameter(2, nameof(TmToolbarButton.Icon), "plus");
        builder.AddComponentParameter(3, nameof(TmToolbarButton.Disabled), disabled);
        builder.AddComponentParameter(4, nameof(TmToolbarButton.DisabledReason), reason);
        builder.AddComponentParameter(5, nameof(TmToolbarButton.Priority), ToolbarButtonPriority.OverflowOnly);
        builder.AddComponentParameter(6, nameof(TmToolbarButton.OnClick), EventCallback.Factory.Create(this, () => Clicks++));
        builder.CloseComponent();
    };

    private int Clicks { get; set; }

    private IRenderedComponent<TmToolbar> RenderBar(RenderFragment content)
    {
        SetupModule();
        return Render<TmToolbar>(p => p
            .Add(c => c.Overflow, ToolbarOverflow.Menu)
            .Add(c => c.ChildContent, content)
            .AddCascadingValue(TmLayoutScopes.Viewport, new TmLayoutContext(TmLayoutMode.Auto, TmLayoutMode.Desktop)));
    }

    [Fact]
    public void TheMoreEntry_OfADisabledButtonWithAReason_IsAriaDisabled_Described_AndKeepsTheMenuOpen()
    {
        var cut = RenderBar(Bar(disabled: true, reason: "Not available while comparing"));
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));
        cut.Find("button.tm-toolbar-more").Click();

        var entry = cut.Find("[role='menu'] [role='menuitem']");
        entry.HasAttribute("disabled").Should().BeFalse();
        entry.GetAttribute("aria-disabled").Should().Be("true");
        var reason = cut.Find("#" + entry.GetAttribute("aria-describedby"));
        reason.TextContent.Trim().Should().Be("Not available while comparing");
        reason.ClassList.Should().Contain("tm-toolbar-more__reason");

        entry.Click();

        Clicks.Should().Be(0);
        cut.FindAll("[role='menu']").Should().HaveCount(1, "activating a disabled entry does nothing and does not close the menu");
    }

    [Fact]
    public void TheMoreEntry_WithoutAReason_StaysTheNativeDisabledEntry()
    {
        var cut = RenderBar(Bar(disabled: true, reason: null));
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));
        cut.Find("button.tm-toolbar-more").HasAttribute("disabled").Should().BeTrue("only disabled entries: nothing to invoke, exactly as before");
    }

    [Fact]
    public void TheMoreTrigger_StaysEnabled_WhenAnEntryStatesItsReason()
    {
        var cut = RenderBar(Bar(disabled: true, reason: "Not available while comparing"));
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));

        cut.Find("button.tm-toolbar-more").HasAttribute("disabled").Should().BeFalse("the menu is worth opening: its aria-disabled entries carry the reasons");
    }

    [Fact]
    public void TheMoreEntry_ReasonIdsAreUniquePerEntry()
    {
        var content = (RenderFragment)(builder =>
        {
            builder.AddContent(0, Bar(true, "One"));
            builder.OpenComponent<TmToolbarButton>(1);
            builder.AddComponentParameter(2, nameof(TmToolbarButton.Text), "Beta");
            builder.AddComponentParameter(3, nameof(TmToolbarButton.Disabled), true);
            builder.AddComponentParameter(4, nameof(TmToolbarButton.DisabledReason), "Two");
            builder.AddComponentParameter(5, nameof(TmToolbarButton.Priority), ToolbarButtonPriority.OverflowOnly);
            builder.CloseComponent();
        });
        var cut = RenderBar(content);
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));
        cut.Find("button.tm-toolbar-more").Click();

        var ids = cut.FindAll("[role='menuitem']").Select(i => i.GetAttribute("aria-describedby")).ToList();
        ids.Should().HaveCount(2).And.OnlyHaveUniqueItems();
        ids.Should().OnlyContain(id => !string.IsNullOrWhiteSpace(id) && !id!.Contains(' '));
    }

    [Fact]
    public void ToolbarItem_WithAReason_PassesItToItsMoreEntry()
    {
        SetupModule();
        var cut = Render<TmToolbar>(p => p
            .Add(c => c.Overflow, ToolbarOverflow.Menu)
            .AddCascadingValue(TmLayoutScopes.Viewport, new TmLayoutContext(TmLayoutMode.Auto, TmLayoutMode.Desktop))
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<TmToolbarItem>(0);
                builder.AddComponentParameter(1, nameof(TmToolbarItem.Priority), ToolbarButtonPriority.OverflowOnly);
                builder.AddComponentParameter(2, nameof(TmToolbarItem.MenuLabel), "Font family");
                builder.AddComponentParameter(3, nameof(TmToolbarItem.OnMenuInvoke), EventCallback.Factory.Create(this, () => Clicks++));
                builder.AddComponentParameter(4, nameof(TmToolbarItem.Disabled), true);
                builder.AddComponentParameter(5, nameof(TmToolbarItem.DisabledReason), "Read-only");
                builder.CloseComponent();
            })));
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));
        cut.Find("button.tm-toolbar-more").Click();

        var entry = cut.Find("[role='menu'] [role='menuitem']");
        entry.GetAttribute("aria-disabled").Should().Be("true");
        cut.Find("#" + entry.GetAttribute("aria-describedby")).TextContent.Trim().Should().Be("Read-only");
    }
    [Fact]
    public void TheReasonMarker_CarriesTheReasonText_ForTheToolbarsGroupRule()
    {
        var cut = RenderButton(reason: "Read-only document");

        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason").Should().Be("Read-only document",
            "tm-toolbar.js compares the text: a group whose controls state the SAME reason is one roving stop");
    }

    [Fact]
    public void Escape_OnAReasonButtonWhoseTooltipIsNotShowing_IsLeftAlone()
    {
        var cut = RenderButton();

        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.Find("button.tm-toolbar-btn").HasAttribute("data-tm-reason-dismissed").Should().BeFalse("nothing is showing: nothing to dismiss");
        cut.Find("button.tm-toolbar-btn").Attributes.Select(a => a.Name).Should().NotContain("blazor:onkeydown:stoppropagation");
    }

    [Fact]
    public void NoKeyIsEverSwallowed_AndTheDismissingEscape_IsReportedOnce()
    {
        var dismissed = 0;
        var cut = Render<TmToolbarButton>(p => p
            .Add(c => c.Icon, "bold").Add(c => c.Text, "Bold").Add(c => c.Tooltip, "Bold")
            .Add(c => c.Disabled, true).Add(c => c.DisabledReason, "Read-only")
            .Add(c => c.OnReasonDismissed, () => { dismissed++; }));
        cut.Find("button.tm-toolbar-btn").Focus();

        cut.Find("button.tm-toolbar-btn").Attributes.Select(a => a.Name).Should().NotContain("blazor:onkeydown:stoppropagation", "the card shows on focus, but Ctrl+F, F10 ... must still reach the host");

        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "f", CtrlKey = true });
        dismissed.Should().Be(0);
        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        dismissed.Should().Be(1, "this Escape dismissed the card: the host is told so it can skip its own Escape handling");
        cut.Find("button.tm-toolbar-btn").GetAttribute("data-tm-reason-dismissed").Should().Be("true");
        cut.Find("button.tm-toolbar-btn").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        dismissed.Should().Be(1, "the second Escape dismisses nothing");
    }

    [Fact]
    public void RevealingASecondCard_ClosesTheFirstTappedOne_InsideOneToolbar()
    {
        SetupModule();
        var cut = Render<TmToolbar>(p => p
            .Add(c => c.Overflow, ToolbarOverflow.None)
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                for (var i = 0; i < 2; i++)
                {
                    builder.OpenComponent<TmToolbarButton>(i);
                    builder.AddComponentParameter(1, nameof(TmToolbarButton.Text), "B" + i);
                    builder.AddComponentParameter(2, nameof(TmToolbarButton.Icon), "plus");
                    builder.AddComponentParameter(3, nameof(TmToolbarButton.Disabled), true);
                    builder.AddComponentParameter(4, nameof(TmToolbarButton.DisabledReason), "Reason " + i);
                    builder.CloseComponent();
                }
            })));

        var buttons = cut.FindAll("button.tm-toolbar-btn");
        buttons[0].Click();
        cut.FindAll("button.tm-toolbar-btn")[0].GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.FindAll("button.tm-toolbar-btn")[1].Click();

        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-btn")[0].HasAttribute("data-tm-reason-open").Should().BeFalse("one tapped card at a time"));
        cut.FindAll("button.tm-toolbar-btn")[1].GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Fact]
    public void TheAccessibleName_IsTheLabel_NeverTheReasonInsideTheButton()
    {
        var cut = Render<TmToolbarButton>(p => p.Add(c => c.Text, "Export").Add(c => c.Disabled, true).Add(c => c.DisabledReason, "Busy"));

        var button = cut.Find("button");
        button.GetAttribute("aria-label").Should().Be("Export");
        // A text-only button's name comes from its label; the reason lives in the description only.
        var noLabel = Render<TmToolbarButton>(p => p.Add(c => c.Text, "Export").Add(c => c.Disabled, true).Add(c => c.DisabledReason, "Busy").Add(c => c.AdditionalAttributes, new Dictionary<string, object>()));
        noLabel.Find("button").GetAttribute("aria-label").Should().Be("Export");
    }

    [Fact]
    public void AGroupOfEntriesDisabledForOneReason_StatesItOnce_UnderTheGroupHeader()
    {
        SetupModule();
        var cut = Render<TmToolbar>(p => p
            .Add(c => c.Overflow, ToolbarOverflow.Menu)
            .AddCascadingValue(TmLayoutScopes.Viewport, new TmLayoutContext(TmLayoutMode.Auto, TmLayoutMode.Desktop))
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<TmToolbarItem>(0);
                builder.AddComponentParameter(1, nameof(TmToolbarItem.Priority), ToolbarButtonPriority.OverflowOnly);
                builder.AddComponentParameter(2, nameof(TmToolbarItem.MenuLabel), "Font size");
                builder.AddComponentParameter(3, nameof(TmToolbarItem.MenuItems), (IReadOnlyList<Tempo.Blazor.Components.Actions.TmActionItem>)new[]
                {
                    new Tempo.Blazor.Components.Actions.TmActionItem { Id = "10", Label = "10 pt" },
                    new Tempo.Blazor.Components.Actions.TmActionItem { Id = "12", Label = "12 pt" },
                    new Tempo.Blazor.Components.Actions.TmActionItem { Id = "14", Label = "14 pt" },
                });
                builder.AddComponentParameter(4, nameof(TmToolbarItem.Disabled), true);
                builder.AddComponentParameter(5, nameof(TmToolbarItem.DisabledReason), "Read-only document");
                builder.CloseComponent();
            })));
        cut.WaitForAssertion(() => cut.FindAll("button.tm-toolbar-more").Should().HaveCount(1));
        cut.Find("button.tm-toolbar-more").Click();

        cut.FindAll(".tm-toolbar-more__reason").Should().HaveCount(1, "the reason is stated ONCE for the group, not under every entry");
        var group = cut.Find("[role='group']");
        var reasonId = group.GetAttribute("aria-describedby");
        cut.Find("#" + reasonId).TextContent.Trim().Should().Be("Read-only document");
        cut.FindAll("[role='menuitem']").Should().OnlyContain(item => item.GetAttribute("aria-disabled") == "true" && item.GetAttribute("aria-describedby") == reasonId);
    }
}
