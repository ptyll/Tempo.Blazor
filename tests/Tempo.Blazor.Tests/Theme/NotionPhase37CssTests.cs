using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// Plan 146c7e1b phase 37, fix round — the NotionEditor menu surfaces keep their paint contract in token
/// terms: the phone sheet's sidebar and top edge, the emoji picker's Remove icon affordance, the turn-into
/// switcher's type scale and touch targets, the history checkbox's hit area and the token dropdown's footer.
/// Source scans over the package stylesheets (the rules are what a host's browser would read).
/// </summary>
public sealed class NotionPhase37CssTests
{
    private static string Package(params string[] parts) =>
        Path.Combine(new[] { ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.NotionEditor" }.Concat(parts).ToArray());

    private static string Css(params string[] parts) => ThemeCss.StripComments(File.ReadAllText(Package(parts)));

    /// <summary>The declarations of EVERY rule whose selector list contains <paramref name="selector"/> exactly, joined.</summary>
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

    [Fact]
    public void SheetSidebar_FillsTheSheetSurface_WithoutItsOwnBackgroundOrSideBorder()
    {
        var css = Css("Components", "NotionEditor", "TmNotionEditor.razor.css");
        var body = Rule(css, ".tm-editor-shell__sheet .tm-notion-sidebar");

        body.Should().NotBeEmpty();
        body.Should().MatchRegex(@"background:\s*transparent");
        body.Should().MatchRegex(@"border-inline-end:\s*0");
    }

    [Fact]
    public void SheetSidebar_DoesNotReserveTheActionBarAgain()
    {
        // The mobile action bar sits BELOW the sheet's stage in TmEditorShell, never over it, so a reserve
        // inside the sheet double-booked an empty band (measured: ~80 px of blank under the last section).
        Css("Components", "NotionEditor", "TmNotionEditor.razor.css")
            .Should().NotContain("--tm-mobile-action-bar-reserve-block-size");
    }

    [Fact]
    public void NotionSheetPanel_HasATopEdge_InTheGlobalStylesheet()
    {
        var css = Css("wwwroot", "css", "components", "_notion-floating-menus.css")
            + Css("wwwroot", "css", "tempo-blazor-notion-editor.css");
        var body = Rule(css, ".tm-notion-editor--mobile .tm-editor-shell__sheet .tm-drawer__panel");

        body.Should().MatchRegex(@"border-block-start:\s*1px solid var\(--tm-border-color\)");
        body.Should().MatchRegex(@"box-shadow:\s*var\(--tm-shadow-");
    }

    [Fact]
    public void EmojiPicker_RemoveIcon_IsAButton_AndTheDiceOnlyTurnsWhenMotionIsFine()
    {
        var css = Css("Components", "NotionEditor", "UI", "TmNotionEmojiPicker.razor.css");

        var remove = Rule(css, ".tm-notion-emoji-picker__remove");
        remove.Should().MatchRegex(@"padding:\s*var\(--tm-space-");
        remove.Should().MatchRegex(@"border-radius:\s*var\(--tm-radius-");
        Rule(css, ".tm-notion-emoji-picker__remove:hover").Should().NotBeEmpty();
        Rule(css, ".tm-notion-emoji-picker__remove:focus-visible").Should().Contain("outline");

        var outsideMedia = Regex.Replace(css, @"@media[^{]*\{(?:[^{}]*\{[^{}]*\})*[^{}]*\}", " ", RegexOptions.None, TimeSpan.FromSeconds(5));
        Rule(outsideMedia, ".tm-notion-emoji-picker__random:hover").Should().NotContain("rotate",
            "the rotate is a motion — it lives under prefers-reduced-motion: no-preference");
        Regex.IsMatch(css, @"@media \(prefers-reduced-motion: no-preference\)\s*\{[^@]*\.tm-notion-emoji-picker__random:hover[^}]*rotate",
            RegexOptions.None, TimeSpan.FromSeconds(5)).Should().BeTrue();
    }

    [Fact]
    public void TypeSwitcher_UsesTheTypeScaleAndSpacingTokens_AndTheTouchTargetOnCoarsePointers()
    {
        var css = Css("Components", "NotionEditor", "UI", "TmNotionBlockTypeSwitcher.razor.css");

        var label = Rule(css, ".tm-notion-type-switcher__group-label");
        label.Should().MatchRegex(@"font-size:\s*var\(--tm-text-xs\)");
        label.Should().MatchRegex(@"padding:\s*var\(--tm-space-");

        var item = Rule(css, ".tm-notion-type-switcher__item");
        item.Should().MatchRegex(@"padding:\s*var\(--tm-space-");
        item.Should().NotMatchRegex(@"padding:[^;]*\d+px");

        Regex.IsMatch(css, @"@media \(pointer: coarse\)\s*\{[^@]*\.tm-notion-type-switcher__item[^}]*min-height:\s*var\(--tm-touch-target\)",
            RegexOptions.None, TimeSpan.FromSeconds(5)).Should().BeTrue();
    }

    [Fact]
    public void HistoryCheckbox_IsPrimaryColoured_AndTheLabelIsTheTouchHitArea_WithoutCssReordering()
    {
        var css = Css("Components", "NotionEditor", "UI", "TmNotionPageHistory.razor.css");

        Rule(css, ".tm-nph__pick").Should().MatchRegex(@"accent-color:\s*var\(--tm-color-primary\)");
        css.Should().NotMatchRegex(@"order:\s*-1", "the checkbox is first in the DOM — reading, tab and visual order agree");
        Regex.IsMatch(css, @"@media \(pointer: coarse\)\s*\{[^@]*\.tm-nph__pick-hit[^}]*min-(width|height):\s*var\(--tm-touch-target\)",
            RegexOptions.None, TimeSpan.FromSeconds(5)).Should().BeTrue();
    }

    [Fact]
    public void TokenDropdown_ListFlexes_AndTheFooterPaintsTheSurface()
    {
        var css = Css("Components", "NotionEditor", "UI", "TmNotionTokenDropdown.razor.css");

        var list = Rule(css, ".tm-notion-token-dropdown__list");
        list.Should().MatchRegex(@"flex:\s*1 1 auto");
        list.Should().MatchRegex(@"min-height:\s*0");
        var footer = Rule(css, ".tm-notion-token-dropdown__footer");
        footer.Should().MatchRegex(@"background:\s*var\(--tm-bg-(surface|elevated)\)");
    }
}
