using System.Text.RegularExpressions;
using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// 2.17 Fáze 6 / decision <c>BF-2.17-UPSTREAM-API</c> §9–10: additive CSS tokens for
/// sidebar active wash, dropdown item min-height, dashboard control min-height, validation
/// summary danger tokens, and TmAlert actions wrap. Defaults keep today's fine-pointer
/// computed sizes; there is no overlay-item token, no any-pointer 44 px default, no
/// <c>TmAlert.ActionsAlignment</c>, and no global <c>.tm-btn</c> height change.
/// </summary>
public class Phase6ThemingHookCssTests
{
    private static Dictionary<string, string> LightTokens() =>
        ThemeCss.Declarations(ThemeCss.CssPath("tokens.css"));

    private static Dictionary<string, string> DarkTokens() =>
        ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));

    private static string DarkFile() =>
        File.ReadAllText(ThemeCss.CssPath("tokens-dark.css"));

    [Fact]
    public void SidebarActive_Tokens_DefaultToTodaysPrimaryWash()
    {
        var light = LightTokens();

        light.Should().ContainKey("--tm-sidebar-item-active-bg");
        light.Should().ContainKey("--tm-sidebar-item-active-color");
        light["--tm-sidebar-item-active-bg"].Should().Be("var(--tm-color-primary-subtle)",
            "the published default is today's active wash, not a new colour");
        light["--tm-sidebar-item-active-color"].Should().Be("var(--tm-color-primary)");
    }

    [Fact]
    public void SidebarActive_Tokens_AreRedeclaredOnEveryDarkRoot()
    {
        var dark = DarkTokens();
        var file = DarkFile();

        dark.Should().ContainKey("--tm-sidebar-item-active-bg",
            "a :root-only var() alias computes with the light value inside a nested dark region");
        dark.Should().ContainKey("--tm-sidebar-item-active-color");
        dark["--tm-sidebar-item-active-bg"].Should().Be("var(--tm-color-primary-subtle)");
        dark["--tm-sidebar-item-active-color"].Should().Be("var(--tm-color-primary)");

        file.Should().Contain("[data-theme=\"dark\"]");
        CountDeclarations(file, "--tm-sidebar-item-active-bg").Should().Be(2,
            "dark block and light-island must both redeclare the alias");
        CountDeclarations(file, "--tm-sidebar-item-active-color").Should().Be(2);
    }

    [Fact]
    public void SidebarActive_Wash_ReadsTheThemingHooks()
    {
        ThemeCss.Property(
                "_sidebar-nav.css",
                ".tm-sidebar-nav-item-active > .tm-sidebar-nav-link",
                "background-color")
            .Should().Be("var(--tm-sidebar-item-active-bg)");
        ThemeCss.Property(
                "_sidebar-nav.css",
                ".tm-sidebar-nav-item-active > .tm-sidebar-nav-link",
                "color")
            .Should().Be("var(--tm-sidebar-item-active-color)");
    }

    [Fact]
    public void DropdownItem_MinHeightToken_DefaultsToAuto_AndDoesNotBreakFinePointer()
    {
        var light = LightTokens();
        light.Should().ContainKey("--tm-dropdown-item-min-height");
        light["--tm-dropdown-item-min-height"].Should().Be("auto",
            "desktop always-44px is breaking; the token default must leave today's content height");

        ThemeCss.Property("_dropdown.css", ".tm-dropdown-item", "min-height")
            .Should().Be("var(--tm-dropdown-item-min-height)");

        var css = ThemeCss.ComponentCss("_dropdown.css");
        css.Should().MatchRegex(
            @"@media\s*\(\s*pointer:\s*coarse\s*\)\s*\{[^}]*\.tm-dropdown-item\s*\{[^}]*min-height:\s*var\(--tm-touch-target\)",
            "the coarse 44 px floor stays a pointer:coarse rule, not the base default");
        css.Should().MatchRegex(
            @"\.tm-overlay-panel-sheet\s+\.tm-dropdown-item\s*\{[^}]*min-height:\s*var\(--tm-touch-target\)",
            "the sheet presentation already is the always-44 px path");
        css.Should().NotContain("--tm-overlay-item-min-height",
            "decision BF-2.17-UPSTREAM-API rejected a shared overlay-item token");
    }

    [Fact]
    public void DropdownItem_MinHeightToken_IsRedeclaredOnDarkRoots()
    {
        LightTokens()["--tm-dropdown-item-min-height"].Should().Be("auto");
        DarkTokens().Should().ContainKey("--tm-dropdown-item-min-height");
        DarkTokens()["--tm-dropdown-item-min-height"].Should().Be("auto");
        CountDeclarations(DarkFile(), "--tm-dropdown-item-min-height").Should().Be(2);
    }

    [Fact]
    public void DashboardControl_MinHeightToken_DefaultsToAuto_OnEveryPointerSelector()
    {
        var light = LightTokens();
        light.Should().ContainKey("--tm-dashboard-control-min-height");
        light["--tm-dashboard-control-min-height"].Should().Be("auto",
            "default must keep today's fine-pointer computed block size (height: --tm-input-height-md)");

        var css = ThemeCss.ComponentCss("_dashboard.css");
        var switcher = ThemeCss.RuleDeclarations(css, ".tm-dashboard-switcher");
        switcher.Should().Contain("height: var(--tm-input-height-md)",
            "fine-pointer height stays the input-md box; the token is a min-block-size floor");
        switcher.Should().Contain("min-block-size: var(--tm-dashboard-control-min-height)");

        css.Should().MatchRegex(
            @"\.tm-dashboard-toolbar\s+\.tm-btn\s*[,{][^}]*min-block-size:\s*var\(--tm-dashboard-control-min-height\)");
        css.Should().MatchRegex(
            @"\.tm-dashboard-empty\s+\.tm-btn\s*[,{][^}]*min-block-size:\s*var\(--tm-dashboard-control-min-height\)");
    }

    [Fact]
    public void DashboardControl_DoesNotChangeGlobalButtonHeight_AndHasNoTouchModifier()
    {
        ThemeCss.Property("_button.css", ".tm-btn", "height")
            .Should().Be("var(--tm-input-height-md)",
                "breaking global height:auto + min-block-size: var(--tm-touch-target) was rejected");

        var button = ThemeCss.ComponentCss("_button.css");
        button.Should().NotContain(".tm-btn--touch");
        button.Should().NotContain("--tm-dashboard-control-min-height");

        ThemeCss.ComponentCss("_dashboard.css").Should().NotContain(".tm-btn--touch");
        CountDeclarations(DarkFile(), "--tm-dashboard-control-min-height").Should().Be(2);
        DarkTokens()["--tm-dashboard-control-min-height"].Should().Be("auto");
    }

    [Fact]
    public void ValidationSummary_UsesDangerTokens_AndDropsComponentDarkHex()
    {
        var css = ThemeCss.ComponentCss("_validation-summary.css");

        ThemeCss.Property("_validation-summary.css", ".tm-validation-summary", "background")
            .Should().Be("var(--tm-color-danger-subtle)");
        ThemeCss.Property("_validation-summary.css", ".tm-validation-summary", "border")
            .Should().Contain("var(--tm-color-danger-soft-border)");
        ThemeCss.Property("_validation-summary.css", ".tm-validation-summary-title", "color")
            .Should().Be("var(--tm-color-danger-text)");
        ThemeCss.Property("_validation-summary.css", ".tm-validation-summary-list", "color")
            .Should().Be("var(--tm-color-danger-hover)",
                "the list keeps the pre-Fáze-6 ink (#b91c1c light / #fca5a5 dark), which is danger-hover, not the title's danger-text");

        css.Should().NotContain("#fef2f2");
        css.Should().NotContain("#fecaca");
        css.Should().NotContain("#991b1b");
        css.Should().NotContain("#b91c1c");
        css.Should().NotContain("#dc2626");
        css.Should().NotContain("#fca5a5");
        css.Should().NotContain("[data-theme=\"dark\"]",
            "dark inherits the danger tokens; a component-dark hex block is a strict-audit violation");
        css.Should().NotContain(".tm-dark");
    }

    [Fact]
    public void AlertActions_WrapAndCenter_WithoutAnAlignmentParameter()
    {
        var body = ThemeCss.RuleDeclarations(
            ThemeCss.ComponentCss("_alert.css"), ".tm-alert__actions");
        body.Should().Contain("align-items: center");
        body.Should().Contain("flex-wrap: wrap");
        body.Should().Contain("display: flex");

        var alert = File.ReadAllText(Path.Combine(
            ThemeCss.RepositoryRoot().FullName,
            "src", "Tempo.Blazor", "Components", "Feedback", "TmAlert.razor"));
        alert.Should().NotContain("ActionsAlignment",
            "decision BF-2.17-UPSTREAM-API is CSS-only wrap + align-items:center");
    }

    [Fact]
    public void BundledStylesheet_CarriesThePhase6Hooks()
    {
        var bundled = ThemeCss.BundledCss();
        bundled.Should().Contain("var(--tm-sidebar-item-active-bg)");
        bundled.Should().Contain("var(--tm-sidebar-item-active-color)");
        bundled.Should().Contain("var(--tm-dropdown-item-min-height)");
        bundled.Should().Contain("var(--tm-dashboard-control-min-height)");
        bundled.Should().Contain("var(--tm-color-danger-subtle)");
        bundled.Should().MatchRegex(
            @"\.tm-validation-summary-list\{[^}]*color:\s*var\(--tm-color-danger-hover\)",
            "the committed bundle must carry the list's danger-hover ink, not leftover danger-text");
        bundled.Should().Contain(".tm-alert__actions{");
        bundled.Should().Contain("align-items:center");
        bundled.Should().NotContain("--tm-overlay-item-min-height");
    }

    [Fact]
    public void GettingStarted_DocumentsThePhase6Tokens()
    {
        var path = Path.Combine(ThemeCss.RepositoryRoot().FullName, "JsonDocumentation", "gettingStarted.json");
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        var tokens = document.RootElement
            .GetProperty("cssFramework").GetProperty("designTokens").GetProperty("categories")
            .GetProperty("componentDimensions").GetProperty("tokens");

        tokens.GetProperty("--tm-sidebar-item-active-bg").GetString()
            .Should().Be("var(--tm-color-primary-subtle)");
        tokens.GetProperty("--tm-sidebar-item-active-color").GetString()
            .Should().Be("var(--tm-color-primary)");
        tokens.GetProperty("--tm-dropdown-item-min-height").GetString().Should().Be("auto");
        tokens.GetProperty("--tm-dashboard-control-min-height").GetString().Should().Be("auto");
    }

    private static int CountDeclarations(string css, string token)
    {
        var matches = Regex.Matches(
            ThemeCss.StripComments(css),
            Regex.Escape(token) + @"\s*:");
        return matches.Count;
    }
}
