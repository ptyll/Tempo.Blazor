using Bunit;
using FluentAssertions;
using Tempo.Blazor.Demo.SharedUI.Pages.TestSuiteManager;
using Tempo.Blazor.Tests.Localization;
using Xunit;

namespace Tempo.Blazor.Tests.TestSuiteManager;

/// <summary>
/// Plan 146c7e1b phase 36: the phone accordion toggle of /test-suite-manager names the region it
/// expands (<c>aria-controls</c> -> the id of <c>.tsm-tree-body</c>), in both states.
/// </summary>
public class TestSuiteManagerTreeToggleControlsTests : LocalizationTestBase
{
    [Fact]
    public void TreeToggle_AriaControls_PointsAtTheTreeBody_InBothStates()
    {
        var cut = Render<TestSuiteManagerPage>();

        var bodyId = cut.Find(".tsm-tree-body").GetAttribute("id");
        bodyId.Should().NotBeNullOrWhiteSpace("the controlled region needs an id");
        cut.Find(".tsm-tree-toggle").GetAttribute("aria-controls").Should().Be(bodyId);

        cut.Find(".tsm-tree-toggle").Click();

        cut.Find(".tsm-tree-body").GetAttribute("id").Should().Be(bodyId, "the id is stable across toggles");
        cut.Find(".tsm-tree-toggle").GetAttribute("aria-controls").Should().Be(bodyId);
        cut.FindAll($"#{bodyId}").Should().HaveCount(1, "the id is unique");
    }
}
