using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Demo.SharedUI.Pages;
using Tempo.Blazor.Demo.SharedUI.Services;
using Tempo.Blazor.Reporting.Components;
using Tempo.Blazor.Tests.Localization;
using Xunit;

namespace Tempo.Blazor.Tests.Reporting;

/// <summary>
/// bUnit coverage for the /report-embedding demo page's source-mode tabs. Fáze 4h (plan b75365fb):
/// <c>aria-selected</c> is an ARIA STATE attribute and must carry the strings "true"/"false". Plan
/// 146c7e1b phase 36: the pair follows the WAI-ARIA tabs pattern — a roving tabindex, Arrow / Home / End
/// with automatic activation, ids + <c>aria-controls</c> -> a <c>role="tabpanel"</c> named by its tab.
/// <para>
/// The tests are deterministic: the page's remote connect goes through a stub
/// <see cref="IHttpClientFactory"/> (no real client, no network) and the report viewer — the only part
/// that loads asynchronously and used to race the assertion under parallel full-suite load — is a stub,
/// so a mode switch renders synchronously and nothing waits on a timer.
/// </para>
/// </summary>
public class ReportEmbeddingPageAriaTests : LocalizationTestBase
{
    private const string Embedded = "[data-testid='embedding-mode-embedded']";
    private const string Remote = "[data-testid='embedding-mode-remote']";

    public ReportEmbeddingPageAriaTests()
    {
        Services.AddSingleton(new DemoReportEmbeddingSourceFactory());
        Services.AddSingleton<IHttpClientFactory>(new StubHttpClientFactory());
        ComponentFactories.AddStub<TmReportViewer>();
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new NoNetworkHandler());
    }

    private sealed class NoNetworkHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("The page tests never reach the network.");
    }

    [Fact]
    public void ModeTabs_RenderAriaSelectedAsStateStrings_InBothStates()
    {
        var cut = Render<ReportEmbeddingPage>();

        cut.Find(Embedded).GetAttribute("role").Should().Be("tab", "the mode buttons are tabs of the source-mode tablist");
        cut.Find(Remote).GetAttribute("role").Should().Be("tab");

        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("true", "the embedded source is the default mode");
        cut.Find(Remote).GetAttribute("aria-selected").Should().Be("false");

        cut.Find(Remote).Click();

        cut.Find(Remote).GetAttribute("aria-selected").Should().Be("true", "the clicked Remote tab is active now");
        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("false");
    }

    [Fact]
    public void ModeTabs_UseARovingTabindex_OnlyTheSelectedTabIsATabStop()
    {
        var cut = Render<ReportEmbeddingPage>();

        cut.Find(Embedded).GetAttribute("tabindex").Should().Be("0");
        cut.Find(Remote).GetAttribute("tabindex").Should().Be("-1");

        cut.Find(Remote).Click();

        cut.Find(Remote).GetAttribute("tabindex").Should().Be("0");
        cut.Find(Embedded).GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public void ModeTabs_TabControlsThePanelItNames_AndThePanelIsNamedByItsTab()
    {
        var cut = Render<ReportEmbeddingPage>();

        var embedded = cut.Find(Embedded);
        var panelId = embedded.GetAttribute("aria-controls");
        panelId.Should().NotBeNullOrWhiteSpace();
        var panel = cut.Find($"#{panelId}");
        panel.GetAttribute("role").Should().Be("tabpanel");
        panel.GetAttribute("aria-labelledby").Should().Be(embedded.GetAttribute("id"));
        panel.GetAttribute("data-testid").Should().Be("embedded-report-viewer", "the frozen test id stays on the panel");

        cut.Find(Remote).Click();

        var remote = cut.Find(Remote);
        var remotePanel = cut.Find($"#{remote.GetAttribute("aria-controls")}");
        remotePanel.GetAttribute("role").Should().Be("tabpanel");
        remotePanel.GetAttribute("aria-labelledby").Should().Be(remote.GetAttribute("id"));
        remotePanel.GetAttribute("data-testid").Should().Be("remote-report-viewer");
        cut.FindAll("[role='tabpanel']").Should().HaveCount(1, "only the active panel is rendered");
    }

    [Theory]
    [InlineData("ArrowRight")]
    [InlineData("End")]
    public void ModeTabs_ForwardKeys_ActivateTheNextTab(string key)
    {
        var cut = Render<ReportEmbeddingPage>();

        cut.Find(Embedded).KeyDown(new KeyboardEventArgs { Key = key });

        cut.Find(Remote).GetAttribute("aria-selected").Should().Be("true");
        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("false");
    }

    [Theory]
    [InlineData("ArrowLeft")]
    [InlineData("Home")]
    public void ModeTabs_BackwardKeys_ActivateThePreviousTab(string key)
    {
        var cut = Render<ReportEmbeddingPage>();
        cut.Find(Remote).Click();

        cut.Find(Remote).KeyDown(new KeyboardEventArgs { Key = key });

        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("true");
        cut.Find(Remote).GetAttribute("aria-selected").Should().Be("false");
    }

    [Fact]
    public void ModeTabs_ArrowKeys_WrapAround()
    {
        var cut = Render<ReportEmbeddingPage>();

        cut.Find(Embedded).KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        cut.Find(Remote).GetAttribute("aria-selected").Should().Be("true", "ArrowLeft on the first tab wraps to the last");

        cut.Find(Remote).KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("true", "ArrowRight on the last tab wraps to the first");
    }

    [Fact]
    public void ModeTabs_OtherKeys_ChangeNothing()
    {
        var cut = Render<ReportEmbeddingPage>();

        cut.Find(Embedded).KeyDown(new KeyboardEventArgs { Key = "a" });
        cut.Find(Embedded).KeyDown(new KeyboardEventArgs { Key = "Tab" });

        cut.Find(Embedded).GetAttribute("aria-selected").Should().Be("true");
    }
}
