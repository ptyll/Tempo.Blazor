using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>
/// BeautyFans handoff N1 (plan bcf58df8 Fáze 2). Decision <c>BF-2.17-UPSTREAM-API</c>:
/// unmatched attributes stay on the overlay; <c>AriaDescribedBy</c>, <c>AriaLabelledBy</c>
/// and <c>DialogAttributes</c> land on the <c>TmFocusScope</c> <c>role=dialog</c> root.
/// Null/whitespace parameters stay byte-identical to 2.16 (no auto-describe of <c>Message</c>).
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
        {
            var role = cut.Find(".tm-focus-scope").GetAttribute("role");
            role.Should().BeOneOf("dialog", "alertdialog");
        });
        return cut;
    }

    [Fact]
    public void AriaDescribedBy_LandsOnTheFocusScope()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.AriaDescribedBy, "lead"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("dialog");
        scope.GetAttribute("aria-describedby").Should().Be("lead",
            "AriaDescribedBy is forwarded verbatim onto TmFocusScope (no auto-describe of Message)");
    }

    [Fact]
    public void DialogAttributes_DropsReservedAriaDescribedBy_AndLandsDataXOnScope()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.DialogAttributes, new Dictionary<string, object>
        {
            ["aria-describedby"] = "lead",
            ["data-x"] = "scope-hook",
        }));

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
        cut.Find(".tm-focus-scope").GetAttribute("data-testid").Should().NotBe("host-overlay");
    }

    [Fact]
    public void Dialog_WithoutDescription_RendersNoAriaDescribedBy_OnTheScope()
    {
        var cut = RenderPromotedDialog();

        var scope = cut.Find(".tm-focus-scope");
        scope.HasAttribute("aria-describedby").Should().BeFalse(
            "null AriaDescribedBy must stay byte-identical to 2.16 (no invented description)");
    }

    [Fact]
    public void AriaDescribedBy_Whitespace_RendersNoAttribute()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.AriaDescribedBy, "   "));

        cut.Find(".tm-focus-scope").HasAttribute("aria-describedby").Should().BeFalse(
            "whitespace AriaDescribedBy is treated as unset so the 2.16 DOM stays");
    }

    [Fact]
    public void DangerousDialog_DoesNotAutoDescribeMessage()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.IsDangerous, true));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("role").Should().Be("alertdialog");
        scope.HasAttribute("aria-describedby").Should().BeFalse(
            "IsDangerous must not invent an id on Message (breaking auto-id was rejected)");
        cut.Find(".tm-dialog-message").HasAttribute("id").Should().BeFalse();
    }

    [Fact]
    public void AriaLabelledBy_OverridesGeneratedTitleId()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.AriaLabelledBy, "host-title"));

        var scope = cut.Find(".tm-focus-scope");
        scope.GetAttribute("aria-labelledby").Should().Be("host-title");
        cut.Find(".tm-dialog-title").GetAttribute("id").Should().NotBe("host-title",
            "the generated title id stays on the heading; only the scope pointer is replaced");
    }

    [Fact]
    public void AriaLabelledBy_Whitespace_KeepsGeneratedTitleId()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.AriaLabelledBy, "  "));

        var titleId = cut.Find(".tm-dialog-title").GetAttribute("id");
        cut.Find(".tm-focus-scope").GetAttribute("aria-labelledby").Should().Be(titleId);
    }

    [Fact]
    public void DialogAttributes_AppendsClass_AndOverridesIdAndDataTestId()
    {
        var cut = RenderPromotedDialog(p => p.Add(d => d.DialogAttributes, new Dictionary<string, object>
        {
            ["class"] = "host-extra",
            ["id"] = "host-dialog",
            ["data-testid"] = "host-root",
            ["role"] = "alertdialog",
        }));

        var scope = cut.Find(".tm-focus-scope");
        scope.ClassList.Should().Contain("tm-dialog");
        scope.ClassList.Should().Contain("host-extra");
        scope.GetAttribute("id").Should().Be("host-dialog");
        scope.GetAttribute("data-testid").Should().Be("host-root");
        scope.GetAttribute("role").Should().Be("dialog",
            "reserved role is dropped; Alert stays dialog unless IsDangerous");
    }

    [Fact]
    public void DialogAttributes_ReservedKeys_LogWarningOncePerDictionaryInstance()
    {
        var log = new CapturingLogger<TmDialog>();
        Services.AddSingleton<ILogger<TmDialog>>(log);
        var attrs = new Dictionary<string, object>
        {
            ["role"] = "alertdialog",
            ["aria-describedby"] = "lead",
            ["data-x"] = "scope-hook",
        };

        var cut = RenderPromotedDialog(p => p.Add(d => d.DialogAttributes, attrs));
        // bUnit 2 dropped SetParametersAndRender, so a same-instance re-splat goes through
        // SetParametersAsync (the project-wide pattern).
        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(TmDialog.DialogAttributes)] = attrs })))
            .GetAwaiter().GetResult();

        log.Warnings.Should().ContainSingle()
            .Which.Should().Be("TmDialog: DialogAttributes key(s) role, aria-describedby are reserved by the dialog root and were ignored.");
    }

    [Fact]
    public void DialogAttributes_AriaBusy_IsDroppedWithOneWarning_AndBusyOwnsTheStamp()
    {
        var log = new CapturingLogger<TmDialog>();
        Services.AddSingleton<ILogger<TmDialog>>(log);
        var attrs = new Dictionary<string, object> { ["aria-busy"] = "true" };

        var cut = RenderPromotedDialog(p => p
            .Add(d => d.Busy, false)
            .Add(d => d.DialogAttributes, attrs));
        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(TmDialog.DialogAttributes)] = attrs })))
            .GetAwaiter().GetResult();

        cut.Find(".tm-focus-scope").HasAttribute("aria-busy").Should().BeFalse(
            "Busy=false omits aria-busy even when DialogAttributes tried to stamp it");
        log.Warnings.Should().ContainSingle()
            .Which.Should().Be("TmDialog: DialogAttributes key(s) aria-busy are reserved by the dialog root and were ignored.");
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
