using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.DocumentEditor.Registry;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 29 (decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE): the reason a ribbon command is unavailable is reachable by the keyboard, by a tap and by a
/// screen reader across the WHOLE ribbon - an aria-disabled stop in the Tab order, described by the reason, with no native <c>title</c> as its only carrier.
/// </summary>
public sealed class DocumentEditorRibbonDisabledReasonTests : LocalizationTestBase
{
    private static readonly string[] Tabs = ["home", "insert", "math", "layout", "references", "review", "view"];

    // The reasons the ribbon can state: none of them may ride a native title.
    private static readonly string[] ReasonTexts =
    [
        "Read-only document", "Command is unavailable", "Not available while comparing versions", "Command is already running",
        "Nothing to undo", "Nothing to redo", "Not available in protected text",
    ];

    private IRenderedComponent<TmDocumentEditorToolbar> RenderRibbon(Action<Bunit.ComponentParameterCollectionBuilder<TmDocumentEditorToolbar>>? configure = null)
        => Render<TmDocumentEditorToolbar>(p =>
        {
            p.Add(x => x.ReadOnly, true);
            configure?.Invoke(p);
        });

    private static DocumentEditorCommandRegistry EmptyRegistry()
    {
        var registry = new DocumentEditorCommandRegistry();
        registry.RefreshAllAsync(new DocumentEditorCommandContext()).GetAwaiter().GetResult();
        return registry;
    }

    private static bool IsHiddenFromAssistiveTechnology(IElement element, IElement ribbon)
    {
        for (var node = element; node is not null && node != ribbon; node = node.ParentElement)
        {
            if (node.GetAttribute("aria-hidden") == "true")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The contract, asserted on every ribbon tab of <paramref name="cut"/>.</summary>
    private static void AssertTheDisabledContractOnEveryTab(IRenderedComponent<TmDocumentEditorToolbar> cut, int minimumAriaDisabled)
    {
        var total = 0;
        foreach (var tab in Tabs)
        {
            if (cut.FindAll($"[data-testid='document-ribbon-tab-{tab}']").Count == 0)
            {
                continue;
            }

            cut.Find($"[data-testid='document-ribbon-tab-{tab}']").Click();
            var ribbon = cut.Find("[data-testid='document-ribbon-toolbar']");

            // 1. Every aria-disabled stop is Tab-reachable, named, and described by a non-empty reason.
            foreach (var stop in ribbon.QuerySelectorAll("[aria-disabled='true']").Where(e => !IsHiddenFromAssistiveTechnology(e, ribbon)))
            {
                var id = stop.GetAttribute("data-testid") ?? stop.TagName;
                total++;
                stop.HasAttribute("disabled").Should().BeFalse($"{tab}/{id}: a natively disabled control is not in the Tab order");
                stop.GetAttribute("tabindex").Should().NotBe("-1", $"{tab}/{id}: it must be a Tab stop");
                (stop.TagName == "BUTTON" || stop.GetAttribute("tabindex") == "0").Should().BeTrue($"{tab}/{id}: only a button or a tabindex=0 element is focusable");
                (stop.GetAttribute("aria-label") ?? stop.TextContent).Trim().Should().NotBeEmpty($"{tab}/{id}: a stop without a name is unusable");
                stop.AccessibleDescription().Should().NotBeNullOrWhiteSpace($"{tab}/{id}: aria-describedby must lead to a non-empty reason");
                stop.HasAttribute("title").Should().BeFalse($"{tab}/{id}: the reason is not carried by a native title");
            }

            // 2. No native title anywhere in the ribbon carries a reason (a title is a hint for an ENABLED control, never the sole carrier of why it is not).
            foreach (var titled in ribbon.QuerySelectorAll("[title]"))
            {
                ReasonTexts.Should().NotContain(reason => titled.GetAttribute("title")!.Contains(reason, StringComparison.Ordinal),
                    $"{tab}/{titled.GetAttribute("data-testid")}: a native title is not the carrier of a reason");
            }

            // 3. A natively disabled control (a select, a picker trigger) is hidden from assistive technology BEHIND its reason proxy: it sits inside an aria-hidden
            //    ancestor, so a reader meets the focusable proxy and not a dead control. (An <option> is a part of its select.)
            foreach (var dead in ribbon.QuerySelectorAll("button[disabled], select[disabled], input[disabled]"))
            {
                var hidden = IsHiddenFromAssistiveTechnology(dead, ribbon);
                hidden.Should().BeTrue($"{tab}/{dead.OuterHtml[..Math.Min(dead.OuterHtml.Length, 220)]}: a natively disabled control must be aria-hidden behind a focusable reason proxy");
            }
        }

        total.Should().BeGreaterThanOrEqualTo(minimumAriaDisabled, "the ribbon must actually have disabled commands for the guard to mean anything");
    }

    [Fact]
    public void ReadOnlyRibbon_EveryDisabledCommandOnEveryTab_IsAFocusableStopDescribedByItsReason()
        => AssertTheDisabledContractOnEveryTab(RenderRibbon(), minimumAriaDisabled: 30);

    [Fact]
    public void RibbonWithAnEmptyRegistry_EveryUnregisteredCommand_StatesTheGenericReason()
        => AssertTheDisabledContractOnEveryTab(
            Render<TmDocumentEditorToolbar>(p => p.Add(x => x.CommandRegistry, EmptyRegistry())),
            minimumAriaDisabled: 30);

    [Fact]
    public void ReadOnlyBold_IsDescribedByTheReadOnlyReason_AndKeepsItsPlainName()
    {
        var cut = RenderRibbon();

        var bold = cut.Find("[data-testid='document-bold']");
        bold.GetAttribute("aria-label").Should().Be("Bold", "the name is the label; the reason is the description");
        bold.AccessibleDescription().Should().Be("Read-only document");
        cut.Find("#" + bold.GetAttribute("aria-describedby")).QuerySelector("[aria-hidden='true']")!.TextContent
            .Should().Contain("Bold", "the visible tooltip names the command, but that part is not read as the description");
    }

    [Fact]
    public void AnEnabledRibbon_HasNoAriaDisabledStop_AndNoReasonTooltip()
    {
        var cut = Render<TmDocumentEditorToolbar>();

        var ribbon = cut.Find("[data-testid='document-ribbon-toolbar']");
        ribbon.QuerySelectorAll("[data-tm-reason]").Where(e => e.GetAttribute("data-testid")?.Contains("document-save") != true)
            .Should().NotContain(e => e.GetAttribute("data-testid") == "document-bold");
        cut.Find("[data-testid='document-bold']").HasAttribute("aria-disabled").Should().BeFalse();
        cut.Find("[data-testid='document-bold']").GetAttribute("title").Should().Be("Bold", "an enabled command keeps its native title hint");
        cut.FindAll("[data-testid$='-reason']").Should().BeEmpty("the reason proxies of the selects exist only while the control is disabled");
    }

    [Fact]
    public void UndoAndRedo_WithNothingToDo_SayWhy()
    {
        var cut = Render<TmDocumentEditorToolbar>();

        cut.Find("[data-testid='document-undo']").AccessibleDescription().Should().Be("Nothing to undo");
        cut.Find("[data-testid='document-redo']").AccessibleDescription().Should().Be("Nothing to redo");
    }

    [Fact]
    public void ASaveInFlight_SaysItIsBusy()
    {
        var cut = Render<TmDocumentEditorToolbar>(p => p.Add(x => x.IsSaving, true));

        cut.Find("[data-testid='document-save']").AccessibleDescription().Should().Be("Command is already running");
    }

    [Fact]
    public void ADisabledProtectedCommand_UsesTheRegistryReason_TheSameOneThePaletteShows()
    {
        var registry = new DocumentEditorCommandRegistry();
        registry.Register(new FuncDocumentEditorCommandEntry("bold", affectsData: true, computeEnabled: _ => true, computeValue: _ => null, execute: (_, _) => Task.CompletedTask));
        registry.RefreshAllAsync(new DocumentEditorCommandContext { IsProtected = true, IsInEditableRegion = false }).GetAwaiter().GetResult();

        var cut = Render<TmDocumentEditorToolbar>(p => p.Add(x => x.CommandRegistry, registry));

        cut.Find("[data-testid='document-bold']").AccessibleDescription().Should().Be("Not available in protected text");
    }

    [Theory]
    [InlineData("document-font-family")]
    [InlineData("document-font-size")]
    [InlineData("document-line-spacing")]
    public void ADisabledSelect_IsCoveredByAFocusableProxy_AndTheSelectIsHiddenBehindIt(string selectTestId)
    {
        var cut = RenderRibbon();

        var select = cut.Find($"[data-testid='{selectTestId}']");
        select.HasAttribute("disabled").Should().BeTrue("nothing can change a read-only value");
        select.ParentElement!.GetAttribute("aria-hidden").Should().Be("true", "a reader meets the proxy, not a dead select");
        select.ParentElement.HasAttribute("title").Should().BeFalse();

        var proxy = cut.Find($"[data-testid='{selectTestId}-reason']");
        proxy.GetAttribute("tabindex").Should().Be("0");
        proxy.GetAttribute("aria-disabled").Should().Be("true");
        proxy.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        proxy.AccessibleDescription().Should().Be("Read-only document");
        proxy.GetAttribute("role").Should().Be("combobox", "the proxy mirrors the select it covers");
        proxy.GetAttribute("aria-expanded").Should().Be("false", "a combobox states its popup state");
        proxy.GetAttribute("data-tm-reason").Should().Be("Read-only document", "the toolbar compares the reason text for its one-stop-per-group rule");
        proxy.HasAttribute("data-tm-toolbar-control").Should().BeTrue();
    }

    [Fact]
    public void AProxy_NeverSwallowsAKey()
    {
        var cut = RenderRibbon();
        cut.Find("[data-testid='document-font-family-reason']").Focus();

        cut.Find("[data-testid='document-font-family-reason']").Attributes.Select(a => a.Name).Should().NotContain("blazor:onkeydown:stoppropagation");
    }

    [Fact]
    public void RevealingASecondReasonControl_ClosesTheFirstTappedCard_AcrossTheRibbon_Proxies_And_Buttons()
    {
        var cut = RenderRibbon();

        cut.Find("[data-testid='document-bold']").Click();
        cut.Find("[data-testid='document-bold']").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Find("[data-testid='document-font-family-reason']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-bold']").HasAttribute("data-tm-reason-open").Should().BeFalse("a core button's card closes when a proxy's opens"));
        cut.Find("[data-testid='document-font-family-reason']").GetAttribute("data-tm-reason-open").Should().Be("true");

        cut.Find("[data-testid='document-italic']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-font-family-reason']").HasAttribute("data-tm-reason-open").Should().BeFalse("and the other way round"));
        cut.Find("[data-testid='document-italic']").GetAttribute("data-tm-reason-open").Should().Be("true");
    }

    [Theory]
    [InlineData("document-font-color-reason")]
    [InlineData("document-highlight-color-reason")]
    [InlineData("document-align-reason")]
    public void ADisabledPickerOrDropdown_HasTheSameFocusableProxy(string proxyTestId)
    {
        var cut = RenderRibbon();

        var proxy = cut.Find($"[data-testid='{proxyTestId}']");
        proxy.GetAttribute("tabindex").Should().Be("0");
        proxy.AccessibleDescription().Should().Be("Read-only document");
        proxy.GetAttribute("role").Should().Be("button", "a picker / dropdown proxy mirrors the button that opens its popup");
        proxy.GetAttribute("aria-haspopup").Should().Be(proxyTestId == "document-align-reason" ? "true" : "dialog", "it mirrors the real trigger's aria-haspopup");
        proxy.HasAttribute("aria-expanded").Should().BeFalse();
        proxy.ParentElement!.QuerySelector("[aria-hidden='true'][data-command]").Should().NotBeNull("the control next to the proxy is hidden from assistive technology");
    }

    [Fact]
    public void TheReviewDisplayMode_WithoutTrackChanges_SaysItIsUnavailable()
    {
        var cut = Render<TmDocumentEditorToolbar>(p => p.Add(x => x.CommandRegistry, EmptyRegistry()));
        cut.Find("[data-testid='document-ribbon-tab-review']").Click();

        var proxy = cut.Find("[data-testid='document-review-display-mode-reason']");
        proxy.AccessibleDescription().Should().Be("Command is unavailable");
    }
}
