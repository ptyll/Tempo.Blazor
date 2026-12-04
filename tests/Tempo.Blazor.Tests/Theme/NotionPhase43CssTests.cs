using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// Plan 146c7e1b phase 43 — the page settings menu's format glyphs share one icon cell (the ODT letters no
/// longer spill out of a 14 px box) and the Move to dialog paints in token terms, in both presentations.
/// Source scans over the package stylesheets (the rules are what a host's browser would read).
/// </summary>
public sealed class NotionPhase43CssTests
{
    private static string Package(params string[] parts) =>
        Path.Combine(new[] { ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.NotionEditor" }.Concat(parts).ToArray());

    private static string Css(params string[] parts) => ThemeCss.StripComments(File.ReadAllText(Package(parts)));

    private static string Rule(string css, string selector)
    {
        var bodies = new List<string>();
        foreach (Match match in Regex.Matches(css, @"(?<sel>[^{}]+)\{(?<body>[^{}]*)\}", RegexOptions.None, TimeSpan.FromSeconds(5)))
        {
            var selectors = match.Groups["sel"].Value.Split(',').Select(part => Regex.Replace(part.Trim(), @"\s+", " "));
            if (selectors.Contains(selector, StringComparer.Ordinal))
                bodies.Add(match.Groups["body"].Value);
        }

        return string.Join("\n", bodies);
    }

    private static string Menu() => Css("Components", "NotionEditor", "Page", "TmNotionPageSettingsMenu.razor.css");

    [Fact]
    public void FormatGlyph_IsOneFixedCell_WideEnoughForThreeLetters_AndCentersItsGlyph()
    {
        var body = Rule(Menu(), ".tm-npsm__sub-icon");

        body.Should().MatchRegex(@"width:\s*var\(--tm-space-6\)", "a 24 px cell holds the three letters of ODT");
        body.Should().MatchRegex(@"justify-content:\s*center");
        body.Should().MatchRegex(@"align-items:\s*center");
        body.Should().NotMatchRegex(@"width:\s*14px", "the 14 px box clipped / spilled the ODT letters");
        body.Should().MatchRegex(@"flex-shrink:\s*0");
    }

    [Fact]
    public void FormatGlyph_Letters_UseTheCompactBadgeType()
    {
        Rule(Menu(), ".tm-npsm__sub-icon").Should().MatchRegex(@"font-size:\s*calc\(var\(--tm-font-size-xs\) \* 0\.85\)");
        Rule(Menu(), ".tm-npsm__sub-icon").Should().MatchRegex(@"line-height:\s*1\b");
    }

    [Fact]
    public void MoveToDialog_PaintsACardOnDesktop_AndFillsTheSheet()
    {
        var css = Css("wwwroot", "css", "components", "_notion-floating-menus.css");

        var card = Rule(css, ".tm-overlay-panel .tm-npsm-moveto");
        card.Should().MatchRegex(@"background:\s*var\(--tm-bg-elevated\)");
        card.Should().MatchRegex(@"border:\s*1px solid var\(--tm-border-color\)");
        card.Should().MatchRegex(@"box-shadow:\s*var\(--tm-shadow-popover\)");

        var sheet = Rule(css, ".tm-overlay-panel-sheet__content .tm-npsm-moveto");
        sheet.Should().MatchRegex(@"width:\s*100%");
        sheet.Should().MatchRegex(@"border:\s*0");
        sheet.Should().MatchRegex(@"box-shadow:\s*none");
    }

    [Fact]
    public void MoveToOptions_MeetTheTouchTarget_InTheSheet_AndMarkTheActiveOption()
    {
        var menu = Menu();
        Rule(menu, ".tm-npsm__moveto-page--active").Should().MatchRegex(@"background:\s*var\(--tm-color-surface-hover\)");
        var css = Css("wwwroot", "css", "components", "_notion-floating-menus.css");
        css.Should().Contain(".tm-overlay-panel-sheet__content [role=\"option\"]",
            "the generic sheet rule keeps every option at the touch target");
    }

    [Fact]
    public void MoveToOption_WhileMoving_IsDimmedWithTheDisabledToken_AndNotAllowed()
    {
        var body = Rule(Menu(), ".tm-npsm__moveto-page--disabled");
        body.Should().MatchRegex(@"opacity:\s*var\(--tm-opacity-disabled\)");
        body.Should().MatchRegex(@"cursor:\s*not-allowed");
    }

    [Fact]
    public void IncludeSubpagesRow_StartsAtTheSameIndentAsTheFormatRows()
    {
        Rule(Menu(), ".tm-npsm__sub-toggle").Should().MatchRegex(@"padding:[^;]*var\(--tm-space-8\)")
            .And.MatchRegex(@"gap:\s*10px", "the same gap as the format rows, so the label shares their left edge");
        Rule(Menu(), ".tm-npsm__sub-item").Should().MatchRegex(@"padding:[^;]*var\(--tm-space-8\)");
    }

    [Fact]
    public void ReducedMotion_ListsTheMoveToOptionTransition()
    {
        Css("wwwroot", "css", "tempo-blazor-notion-editor.css").Should().Contain(".tm-npsm__moveto-page");
    }
}
