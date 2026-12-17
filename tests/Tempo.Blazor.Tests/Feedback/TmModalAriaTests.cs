using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// TmModal N1 parity (plan bcf58df8 Fáze 2, decision <c>BF-2.17-UPSTREAM-API</c>):
/// <c>AriaLabelledBy</c> and <c>DialogAttributes</c> on the focus-scope root;
/// unmatched attributes stay on the overlay; subtitle join order is unchanged.
/// </summary>
public class TmModalAriaTests : LocalizationTestBase
{
    private IRenderedComponent<TmModal> RenderModal(
        Action<ComponentParameterCollectionBuilder<TmModal>>? extra = null)
    {
        var cut = Render<TmModal>(p =>
        {
            p.Add(m => m.Show, true)
             .Add(m => m.Title, "Price")
             .Add(m => m.LayoutMode, TmLayoutMode.Desktop)
             .AddChildContent("<p>Body</p>");
            extra?.Invoke(p);
        });

        cut.WaitForAssertion(() =>
            cut.Find(".tm-focus-scope").GetAttribute("role").Should().Be("dialog"));
        return cut;
    }

    [Fact]
    public void AriaLabelledBy_OverridesGeneratedTitleId_TitleKeepsGeneratedId()
    {
        var cut = RenderModal(p => p.Add(m => m.AriaLabelledBy, "host-title"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("aria-labelledby").Should().Be("host-title");
        cut.Find(".tm-modal-title").GetAttribute("id").Should().NotBe("host-title",
            "the built-in title keeps its generated id; AriaLabelledBy only replaces the scope (and region) pointer");
    }

    [Fact]
    public void AriaLabelledBy_Whitespace_KeepsGeneratedTitleId()
    {
        var cut = RenderModal(p => p.Add(m => m.AriaLabelledBy, "  "));

        var titleId = cut.Find(".tm-modal-title").GetAttribute("id");
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be(titleId);
    }

    [Fact]
    public void DialogAttributes_DropsReserved_AndLandsDataXOnScope()
    {
        var cut = RenderModal(p => p.Add(m => m.DialogAttributes, new Dictionary<string, object>
        {
            ["aria-describedby"] = "lead",
            ["role"] = "alertdialog",
            ["data-x"] = "scope-hook",
        }));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("dialog");
        scope.GetAttribute("aria-describedby").Should().BeNull(
            "reserved DialogAttributes key aria-describedby is dropped; AriaDescribedBy/Subtitle win");
        scope.GetAttribute("data-x").Should().Be("scope-hook");
    }

    [Fact]
    public void DialogAttributes_AppendsClass_AndOverridesIdAndDataTestId()
    {
        var cut = RenderModal(p => p.Add(m => m.DialogAttributes, new Dictionary<string, object>
        {
            ["class"] = "host-extra",
            ["id"] = "host-modal",
            ["data-testid"] = "host-root",
        }));

        var scope = cut.Find(".tm-focus-scope");
        scope.ClassList.Should().Contain("tm-modal");
        scope.ClassList.Should().Contain("host-extra");
        scope.GetAttribute("id").Should().Be("host-modal");
        scope.GetAttribute("data-testid").Should().Be("host-root");
    }

    [Fact]
    public void UnmatchedDataTestId_StaysOnTheOverlay()
    {
        var cut = RenderModal(p => p.AddUnmatched("data-testid", "host-overlay"));

        cut.Find(".tm-modal-overlay").GetAttribute("data-testid").Should().Be("host-overlay");
        cut.Find(".tm-focus-scope").GetAttribute("data-testid").Should().NotBe("host-overlay");
    }

    [Fact]
    public void AriaDescribedBy_JoinsHostIdThenSubtitleId()
    {
        var cut = RenderModal(p => p
            .Add(m => m.Subtitle, "Monthly")
            .Add(m => m.AriaDescribedBy, "price-summary"));

        var described = cut.Find(".tm-focus-scope").GetAttribute("aria-describedby");
        var subtitleId = cut.Find(".tm-modal-subtitle").GetAttribute("id");
        described.Should().Be($"price-summary {subtitleId}",
            "EffectiveAriaDescribedBy keeps host id first, then the subtitle");
    }

    [Fact]
    public void Default_RendersNoDialogAttributesAndNoHostDescribedBy()
    {
        var cut = RenderModal();

        var scope = cut.Find(".tm-focus-scope");
        scope.HasAttribute("aria-describedby").Should().BeFalse();
        scope.GetAttribute("id").Should().BeNull();
        scope.ClassList.Should().Contain("tm-modal");
        scope.ClassList.Should().NotContain("host-extra");
    }

    [Fact]
    public void DialogAttributes_ReservedKeys_LogWarningOncePerDictionaryInstance()
    {
        var log = new CapturingLogger<TmModal>();
        Services.AddSingleton<ILogger<TmModal>>(log);
        var attrs = new Dictionary<string, object>
        {
            ["role"] = "alertdialog",
            ["aria-describedby"] = "lead",
            ["data-x"] = "scope-hook",
        };

        var cut = RenderModal(p => p.Add(m => m.DialogAttributes, attrs));
        // bUnit 2 dropped SetParametersAndRender, so a same-instance re-splat goes through
        // SetParametersAsync (the project-wide pattern).
        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(TmModal.DialogAttributes)] = attrs })))
            .GetAwaiter().GetResult();

        log.Warnings.Should().ContainSingle()
            .Which.Should().Be("TmModal: DialogAttributes key(s) role, aria-describedby are reserved by the dialog root and were ignored.");
    }

    [Fact]
    public void DialogAttributes_AriaBusy_IsDroppedWithOneWarning_AndBusyOwnsTheStamp()
    {
        var log = new CapturingLogger<TmModal>();
        Services.AddSingleton<ILogger<TmModal>>(log);
        var attrs = new Dictionary<string, object> { ["aria-busy"] = "true" };

        var cut = RenderModal(p => p
            .Add(m => m.Busy, false)
            .Add(m => m.DialogAttributes, attrs));
        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(TmModal.DialogAttributes)] = attrs })))
            .GetAwaiter().GetResult();

        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy even when DialogAttributes tried to stamp it");
        log.Warnings.Should().ContainSingle()
            .Which.Should().Be("TmModal: DialogAttributes key(s) aria-busy are reserved by the dialog root and were ignored.");
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }
}
