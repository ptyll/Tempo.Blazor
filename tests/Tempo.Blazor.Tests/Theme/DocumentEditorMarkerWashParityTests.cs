using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// Phase 33, decision <c>DE-MARKER-WASH-PARITY</c>: the comment and revision markers of the canvas editor are translucent washes painted on the
/// PAGE, and the page is white in every theme (<c>--tm-paper</c>). They used the themed info/success/danger tokens, which brighten in dark mode
/// (#06b6d4 -> #38bdf8, #dc2626 -> #f87171 ...): the same alpha of a lighter hue on white is a weaker wash, so the markers read fainter in dark.
/// The fix is a paper-bound hue (<c>--tm-paper-marker-*</c>, literal, declared only in <c>tokens.css</c>), so the wash is the SAME pixel in both
/// themes, and this test measures it: parity, readable paper ink through the wash, and a wash that is visible at all.
/// </summary>
public sealed class DocumentEditorMarkerWashParityTests
{
    private const string Paper = "var(--tm-paper)";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static readonly Regex Mix = new(@"color-mix\(\s*in srgb\s*,\s*var\((?<token>--tm-[\w-]+)(?:\s*,\s*var\(--tm-[\w-]+\))?\)\s+(?<pct>[0-9.]+)%\s*,\s*transparent\s*\)",
        RegexOptions.Compiled, Timeout);

    /// <summary>marker selector -> the editor knob its wash is made of, and the knob of its underline / strike (null: the same knob).</summary>
    public static TheoryData<string, string, string?> Markers => new()
    {
        { ".tm-document-canvas-engine-host .tm-document-canvas-comment-overlay__marker", "--tm-document-marker-comment", "--tm-document-marker-comment-stroke" },
        { ".tm-document-canvas-engine-host .tm-document-canvas-comment-overlay__marker[data-canvas-comment-status=\"resolved\"]", "--tm-document-marker-resolved", null },
        { ".tm-document-canvas-engine-host .tm-document-canvas-revision-overlay__marker", "--tm-document-marker-change", null },
        { ".tm-document-canvas-engine-host .tm-document-canvas-revision-overlay__marker--insertion", "--tm-document-marker-insert", "--tm-document-marker-insert-stroke" },
        { ".tm-document-canvas-engine-host .tm-document-canvas-revision-overlay__marker--deletion", "--tm-document-marker-delete", "--tm-document-marker-delete-stroke" },
        { ".tm-document-canvas-engine-host .tm-document-canvas-revision-overlay__marker--formatting", "--tm-document-marker-change", null },
    };

    private static string EditorCss()
        => ThemeCss.StripComments(File.ReadAllText(Path.Combine(ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", "_document-editor.css")));

    /// <summary>The colour of an editor knob in one theme, resolved THROUGH the alias the editor declares (knob -> paper token -> literal).</summary>
    private static string Knob(string knob, bool dark)
    {
        var match = Regex.Match(EditorCss(), @"(?<![\w-])" + Regex.Escape(knob) + @"\s*:\s*var\((?<target>--tm-[\w-]+)\)", RegexOptions.None, Timeout);
        match.Success.Should().BeTrue($"{knob} is declared on .tm-document-editor");
        return ThemeCss.ResolveColour($"var({match.Groups["target"].Value})", ThemeCss.TokenGraph(dark));
    }

    private static string Target(string knob)
        => Regex.Match(EditorCss(), @"(?<![\w-])" + Regex.Escape(knob) + @"\s*:\s*var\((?<target>--tm-[\w-]+)\)", RegexOptions.None, Timeout).Groups["target"].Value;

    private static string OverlaysCss()
        => ThemeCss.StripComments(File.ReadAllText(Path.Combine(ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components",
            "_document-editor-canvas-overlays.css")));

    private static string Body(string selector)
    {
        // A rule of its OWN: the first occurrence that is not the tail of a selector list ("a,\nb {").
        var css = OverlaysCss().Replace("\r\n", "\n");
        var needle = "\n" + selector + " {";
        for (var start = css.IndexOf(needle, StringComparison.Ordinal); start >= 0; start = css.IndexOf(needle, start + 1, StringComparison.Ordinal))
        {
            if (start > 0 && css[start - 1] == ',')
            {
                continue;
            }

            var open = css.IndexOf('{', start);
            return css[(open + 1)..css.IndexOf("\n}", open, StringComparison.Ordinal)];
        }

        throw new InvalidOperationException($"No rule of its own for {selector}.");
    }

    private static List<(string Token, double Alpha)> Mixes(string body)
        => Mix.Matches(body).Select(m => (m.Groups["token"].Value, double.Parse(m.Groups["pct"].Value, CultureInfo.InvariantCulture) / 100)).ToList();

    [Theory]
    [MemberData(nameof(Markers))]
    public void TheMarkerPaintsOnlyWithTheEditorKnobs_WhichDefaultToPaperTokens(string selector, string knob, string? strokeKnob)
    {
        var body = Body(selector);

        Mixes(body).Select(m => m.Token).Distinct().Should().Equal([knob], "the wash is made of the editor knob, never of a themed token");
        body.Should().NotContain("--tm-color-").And.NotContain("--tm-document-highlight-");
        // every knob carries a fallback to its paper token, so the overlay still paints where the editor root's declaration is out of reach (a host that mounts the engine elsewhere)
        System.Text.RegularExpressions.Regex.Matches(body, @"var\(--tm-document-marker-[a-z-]+\)").Should().BeEmpty("no knob without its paper fallback");
        Target(knob).Should().StartWith("--tm-paper", "the knob defaults to a paper token, which brightens with no theme");
        if (strokeKnob is not null)
        {
            body.Should().Contain($"var({strokeKnob}, var(--tm-paper");
            Target(strokeKnob).Should().StartWith("--tm-paper");
        }
    }

    [Theory]
    [MemberData(nameof(Markers))]
    public void TheWash_IsTheSamePixel_InLightAndDark(string selector, string knob, string? strokeKnob)
    {
        _ = strokeKnob;
        var wash = Mixes(Body(selector)).MinBy(m => m.Alpha);

        var light = Painted(knob, wash.Alpha, dark: false);
        var dark = Painted(knob, wash.Alpha, dark: true);

        dark.Should().Be(light, "the page is white in both themes, so the wash on it has to be the same colour");
    }

    [Theory]
    [MemberData(nameof(Markers))]
    public void ThePaperInk_StaysReadable_ThroughTheWash_InBothThemes(string selector, string knob, string? strokeKnob)
    {
        _ = strokeKnob;
        var wash = Mixes(Body(selector)).MinBy(m => m.Alpha);

        foreach (var dark in new[] { false, true })
        {
            var ink = ThemeCss.ResolveColour("var(--tm-paper-ink)", ThemeCss.TokenGraph(dark));
            ThemeCss.Contrast(ink, Painted(knob, wash.Alpha, dark)).Should().BeGreaterThanOrEqualTo(4.5,
                $"the text under the {knob} wash is paper ink (dark: {dark})");
        }
    }

    [Theory]
    [MemberData(nameof(Markers))]
    public void TheWash_IsVisibleOnThePaper_InBothThemes(string selector, string knob, string? strokeKnob)
    {
        _ = strokeKnob;
        var wash = Mixes(Body(selector)).MinBy(m => m.Alpha);

        foreach (var dark in new[] { false, true })
        {
            ThemeCss.Contrast(Painted(knob, wash.Alpha, dark), ThemeCss.ResolveColour(Paper, ThemeCss.TokenGraph(dark))).Should().BeGreaterThanOrEqualTo(1.08,
                $"a wash the reader cannot see is not a marker (dark: {dark})");
        }
    }

    /// <summary>SC 1.4.11: the underline / strike line carries the state, so it is a graphical object and clears 3:1 against the paper, at FULL strength, in both themes.</summary>
    [Theory]
    [InlineData("--tm-document-marker-comment-stroke")]
    [InlineData("--tm-document-marker-resolved")]
    [InlineData("--tm-document-marker-insert-stroke")]
    [InlineData("--tm-document-marker-delete-stroke")]
    [InlineData("--tm-document-marker-change")]
    public void TheMarkerLine_ClearsThreeToOne_OnThePaper_InBothThemes(string knob)
    {
        foreach (var dark in new[] { false, true })
        {
            ThemeCss.Contrast(Knob(knob, dark), ThemeCss.ResolveColour(Paper, ThemeCss.TokenGraph(dark))).Should().BeGreaterThanOrEqualTo(3.0, $"{knob} (dark: {dark})");
        }
    }

    [Theory]
    [MemberData(nameof(Markers))]
    public void TheLine_IsPaintedAtFullStrength_NotAsAWash(string selector, string knob, string? strokeKnob)
    {
        _ = knob;
        var body = Body(selector);

        // the line (inset shadow / strike) names a knob directly; only the wash and the 1-2 px ring are mixed
        body.Should().MatchRegex(@"inset 0 -\d+px 0 var\(--tm-document-marker-[a-z-]+, var\(--tm-paper-[a-z-]+\)\)|var\(--tm-document-marker-delete-stroke, var\(--tm-paper-marker-danger-stroke\)\) calc");
        Mixes(body).Where(m => m.Alpha > 0.4).Should().BeEmpty("no translucent line: a 78 % underline of a bright hue did not clear 3:1");
        _ = strokeKnob;
    }

    [Fact]
    public void TheForcedColorsBlock_PaintsLines_NotAFill()
    {
        var css = OverlaysCss().Replace("\r\n", "\n");
        var block = css[css.IndexOf("@media (forced-colors: active) {", StringComparison.Ordinal)..];

        block.Should().Contain("background: transparent").And.Contain("opacity: 1")
            .And.Contain("box-shadow: inset 0 -2px 0 Highlight")
            .And.Contain("linear-gradient(to bottom, transparent calc(50% - 1px), Highlight calc(50% - 1px)")
            .And.Contain("outline: 2px solid Highlight");
        block.Should().NotContain("background: Highlight", "a solid Highlight fill hides the text it marks");
    }

    [Fact]
    public void TheThemedTokenWouldHaveBeenWeaker_InDark_WhichIsWhyTheMarkersLeftThem()
    {
        // The measurement behind the decision: the old light/dark pair on white (comment wash, 18 %).
        var light = ThemeCss.Contrast(ThemeCss.Composite(ThemeCss.ResolveColour("var(--tm-color-info)", ThemeCss.TokenGraph(false)), 0.18, "#ffffff"), "#ffffff");
        var dark = ThemeCss.Contrast(ThemeCss.Composite(ThemeCss.ResolveColour("var(--tm-color-info)", ThemeCss.TokenGraph(true)), 0.18, "#ffffff"), "#ffffff");

        dark.Should().BeLessThan(light, "the lighter dark hue is the fade the paper tokens remove");
    }

    [Theory]
    [InlineData("--tm-paper-marker-info")]
    [InlineData("--tm-paper-marker-info-stroke")]
    [InlineData("--tm-paper-marker-success")]
    [InlineData("--tm-paper-marker-success-stroke")]
    [InlineData("--tm-paper-marker-danger")]
    [InlineData("--tm-paper-marker-danger-stroke")]
    [InlineData("--tm-paper-marker-change")]
    public void ThePaperMarkerToken_IsALiteral_DeclaredOnlyInTokensCss(string token)
    {
        var light = ThemeCss.Declarations(ThemeCss.CssPath("tokens.css"));
        var dark = ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));

        light.Should().ContainKey(token);
        light[token].Should().NotContain("var(");
        dark.Should().NotContainKey(token, "absence from the dark file is what keeps the hue on the white page");
    }

    private static string Painted(string knob, double alpha, bool dark)
    {
        var tokens = ThemeCss.TokenGraph(dark);
        return ThemeCss.Composite(Knob(knob, dark), alpha, ThemeCss.ResolveColour(Paper, tokens));
    }
}
