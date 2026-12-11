using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// A fail-closed list of text×surface token pairs that must keep WCAG AA (4.5:1) in the theme they
/// are measured in. Every pair is resolved through the real token graph — <see cref="ThemeCss.TokenGraph"/>
/// layers <c>tokens-dark.css</c> over <c>tokens.css</c> exactly as the theme does — so the number is
/// computed, not copied.
/// </summary>
/// <remarks>
/// 910c84fe is the pair this list exists for: <c>--tm-text-placeholder</c> was declared only on
/// <c>:root</c> as <c>var(--tm-text-tertiary)</c>, and a custom property substitutes its var() where
/// it is DECLARED — so every dark element inherited the LIGHT tertiary (#6b7280), which measures
/// 3,03:1 on <c>--tm-bg-surface</c>. The dark override re-declares the same expression, which is the
/// convention <c>tokens-dark.css</c> already documents for <c>--tm-sort-indicator-active</c> and
/// <c>--tm-color-on-primary</c>.
/// </remarks>
public sealed partial class TokenContrastTests
{
    /// <summary>
    /// Text×surface pairs held to AA. The denominator is this list itself: a token that vanishes from
    /// the graph fails the resolution, and a pair added here can never pass vacuously — the theme's
    /// own values are what get measured.
    /// </summary>
    private static readonly (string Foreground, string Surface, bool Dark, double Minimum)[] Pairs =
    [
        ("var(--tm-text-primary)", "var(--tm-bg-surface)", false, 4.5),
        ("var(--tm-text-secondary)", "var(--tm-bg-surface)", false, 4.5),
        ("var(--tm-text-placeholder)", "var(--tm-bg-surface)", false, 4.5),
        ("var(--tm-text-primary)", "var(--tm-bg-surface)", true, 4.5),
        ("var(--tm-text-secondary)", "var(--tm-bg-surface)", true, 4.5),
        ("var(--tm-text-tertiary)", "var(--tm-bg-surface)", true, 4.5),
        ("var(--tm-text-placeholder)", "var(--tm-bg-surface)", true, 4.5),
    ];

    [Fact]
    public void DarkTheme_DeclaresItsOwnPlaceholderToken()
    {
        var darkDeclarations = ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));

        darkDeclarations.Should().ContainKey(
            "--tm-text-placeholder",
            "910c84fe: the token exists only as a :root alias — the dark file must name it itself, "
            + "or a future refactor of the light alias silently decides what dark placeholders paint");
    }

    [Fact]
    public void EveryTextToken_KeepsAaContrast_OnItsSurface()
    {
        Pairs.Should().NotBeEmpty("bez dvojic by prázdný seznam hlídal nic — jmenovatel je seznam sám");

        foreach (var (foreground, surface, dark, minimum) in Pairs)
        {
            var tokens = ThemeCss.TokenGraph(dark);
            var ratio = ThemeCss.Ratio(foreground, surface, dark);
            ratio.Should().BeGreaterThanOrEqualTo(
                minimum,
                "{0} na {1} ({2}) musí držet {3}:1 — změřeno {4:0.00}:1; "
                + "text, který se pod povrchem ztratí, je afordance bez mechanismu",
                foreground, surface, dark ? "dark" : "light", minimum, ratio);
        }
    }

    /// <summary>
    /// Application gap register #11: <c>.tm-btn-default</c> painted its border from the decorative
    /// <c>--tm-border-color</c> — 1,24:1 light / 1,41:1 dark against <c>--tm-bg-surface</c>, under
    /// the 3:1 a control boundary needs. The declaration now reads
    /// <c>--tm-border-color-control</c> (4,83:1 / 5,71:1), the same fix
    /// <c>.tm-btn-outline-secondary</c> got in 2.8.17. The test reads the DECLARED value out of
    /// <c>_button.css</c> and then measures it — a revert to the decorative token fails on the
    /// value, a token re-tune fails on the ratio.
    /// </summary>
    /// <summary>
    /// F8 review L3: the checked segment's fill measured 1.10:1 against the tray and its border
    /// 1.13:1 (dark 1.41 / 1.0), so the selected state had no WCAG 1.4.11 boundary. The border must
    /// be the strong token and hold 3:1 against the tray in light, dark and the indigo theme.
    /// </summary>
    [Fact]
    public void SegmentedCheckedBorder_KeepsThreeToOne_AgainstTheTray()
    {
        var declared = ThemeCss.Property("_radio-group.css", ".tm-radio-segment--checked", "border-color");
        declared.Should().Be("var(--tm-border-color-strong)");

        foreach (var dark in new[] { false, true })
        {
            var graph = ThemeCss.TokenGraph(dark);
            foreach (var (name, value) in ThemeCss.Declarations(ThemeCss.CssPath("theme-indigo.css")))
            {
                graph[name] = value;
            }

            var ratio = ThemeCss.Contrast(
                ThemeCss.ResolveColour(declared, graph),
                ThemeCss.ResolveColour("var(--tm-bg-muted)", graph));
            ratio.Should().BeGreaterThanOrEqualTo(3.0,
                "hranice vybraného segmentu proti liště ({0}, indigo) musí držet 3:1 — změřeno {1:0.00}:1",
                dark ? "dark" : "light", ratio);
        }

        var css = ThemeCss.ComponentCss("_radio-group.css");
        css.Should().Contain("forced-colors: active");
        css.Should().Contain("background: Highlight");
        css.Should().Contain("color: HighlightText");
        css.Should().Contain("forced-color-adjust: none");
    }

    [Fact]
    public void DefaultButtonBorder_IsAControlToken_AndKeepsThreeToOne()
    {
        var declared = ThemeCss.Property("_button.css", ".tm-btn.tm-btn-default", "border-color");

        declared.Should().Be("var(--tm-border-color-control)",
            "dekorační --tm-border-color měřil 1,24:1/1,41:1 — pod prahem 3:1 pro hranici " +
            "ovládacího prvku; kontrolní token je tentýž fix jako .tm-btn-outline-secondary v 2.8.17");

        foreach (var dark in new[] { false, true })
        {
            ThemeCss.Ratio(declared, "var(--tm-bg-surface)", dark).Should().BeGreaterThanOrEqualTo(
                3.0,
                "hranice .tm-btn-default na --tm-bg-surface ({0}) musí držet 3:1 — změřeno {1:0.00}:1",
                dark ? "dark" : "light",
                ThemeCss.Ratio(declared, "var(--tm-bg-surface)", dark));
        }
    }

    /// <summary>
    /// UX review Fáze 17 retarget (N150): <c>.tm-btn-secondary</c> painted its border from the same
    /// decorative <c>--tm-border-color</c> register #11 measured at 1,24:1 light / 1,41:1 dark —
    /// under the 3:1 a control boundary needs. Secondary is the heavy Cancel/Discard surface, so it
    /// moves to <c>--tm-border-color-control</c> (4,83:1 / 5,71:1) like .tm-btn-default and
    /// .tm-btn-outline-secondary before it. The test reads the DECLARED value out of
    /// <c>_button.css</c> and then measures it — a revert to the decorative token fails on the
    /// value, a token re-tune fails on the ratio.
    /// </summary>
    [Fact]
    public void SecondaryButtonBorder_IsAControlToken_AndKeepsThreeToOne()
    {
        var declared = ThemeCss.Property("_button.css", ".tm-btn.tm-btn-secondary", "border-color");

        declared.Should().Be("var(--tm-border-color-control)",
            "N150: dekorační --tm-border-color měřil 1,24:1/1,41:1 — pod prahem 3:1 pro hranici " +
            "ovládacího prvku; kontrolní token je tentýž fix jako .tm-btn-default (register #11) " +
            "a .tm-btn-outline-secondary (2.8.17)");

        foreach (var dark in new[] { false, true })
        {
            ThemeCss.Ratio(declared, "var(--tm-bg-surface)", dark).Should().BeGreaterThanOrEqualTo(
                3.0,
                "hranice .tm-btn-secondary na --tm-bg-surface ({0}) musí držet 3:1 — změřeno {1:0.00}:1",
                dark ? "dark" : "light",
                ThemeCss.Ratio(declared, "var(--tm-bg-surface)", dark));
        }
    }

    /// <summary>
    /// Application gap register B: <c>.tm-btn-danger</c> and <c>.tm-badge-danger.tm-badge-filled</c>
    /// paint WHITE ink on <c>--tm-color-danger</c>, and the old #ef4444 measured 3,76:1 — under the
    /// 4,5:1 AA asks of text. The token moved one step darker (#dc2626 → 4,83:1, hover #b91c1c →
    /// 6,47:1). Dark is deliberately NOT darkened: it keeps the light #f87171 under
    /// <c>--tm-text-inverse</c> ink. The test measures the pair the elements actually render, in the
    /// theme they render it in.
    /// </summary>
    [Fact]
    public void DangerTokens_KeepTheirInkAtAa_InTheThemeEachPaints()
    {
        var light = ThemeCss.TokenGraph(dark: false);
        light["--tm-color-danger"].Should().Be("#dc2626",
            "gap register B: red-500 #ef4444 put white ink at 3,76:1 — the fill must be the "
            + "darker step the application proved (4,83:1)");
        light["--tm-color-danger-hover"].Should().Be("#b91c1c",
            "the hover step must keep white ink ≥4,5:1 as well (measured 6,47:1)");

        ThemeCss.Ratio("var(--tm-color-danger)", "var(--tm-color-white)", dark: false)
            .Should().BeGreaterThanOrEqualTo(4.5,
                "white ink on the light danger fill must hold AA — measured {0:0.00}:1",
                ThemeCss.Ratio("var(--tm-color-danger)", "var(--tm-color-white)", dark: false));
        ThemeCss.Ratio("var(--tm-color-danger-hover)", "var(--tm-color-white)", dark: false)
            .Should().BeGreaterThanOrEqualTo(4.5,
                "white ink on the light danger hover must hold AA — measured {0:0.00}:1",
                ThemeCss.Ratio("var(--tm-color-danger-hover)", "var(--tm-color-white)", dark: false));

        // Dark keeps the BRIGHT accent under dark ink — darkening it would sink the pair.
        ThemeCss.Ratio("var(--tm-text-inverse)", "var(--tm-color-danger)", dark: true)
            .Should().BeGreaterThanOrEqualTo(4.5,
                "dark ink on the dark danger fill must hold AA — measured {0:0.00}:1",
                ThemeCss.Ratio("var(--tm-text-inverse)", "var(--tm-color-danger)", dark: true));
        ThemeCss.Ratio("var(--tm-text-inverse)", "var(--tm-color-danger-hover)", dark: true)
            .Should().BeGreaterThanOrEqualTo(4.5,
                "dark ink on the dark danger hover must hold AA — measured {0:0.00}:1",
                ThemeCss.Ratio("var(--tm-text-inverse)", "var(--tm-color-danger-hover)", dark: true));
    }

    /// <summary>
    /// Fáze 6 (TG-033): the Full editor's highlight toolbar glyph is a labelled control, not
    /// <c>execCommand hiliteColor</c> content. Raw <c>yellow</c> under inherited dark secondary ink
    /// measured 1.38:1. The glyph paints heat-ink on heat-1 in both themes (≥4.5:1) — never
    /// <c>--tm-color-gray-900</c>, which inverts to white in dark.
    /// </summary>
    [Fact]
    public void RichEditorHighlightGlyph_PaintsHeatInkOnHeatFill_AtAaInBothThemes()
    {
        ThemeCss.Property("_editor-toolbar.css", ".tm-rte-highlight-btn .tm-rte-highlight-glyph", "color")
            .Should().Be("var(--tm-color-heat-ink)",
                "the H glyph must pin heat-ink (#1f2937 in both themes, 11.79:1 on heat-1 #fde68a), never inherited secondary and never gray-900");
        ThemeCss.Property("_editor-toolbar.css", ".tm-rte-highlight-btn .tm-rte-highlight-glyph", "background-color")
            .Should().Be("var(--tm-color-heat-1)",
                "the highlight swatch is the heat-1 token, never a raw yellow literal");

        foreach (var dark in new[] { false, true })
        {
            var theme = dark ? "dark" : "light";
            ThemeCss.Ratio("var(--tm-color-heat-ink)", "var(--tm-color-heat-1)", dark)
                .Should().BeGreaterThanOrEqualTo(4.5,
                    "heat-ink on heat-1 must hold AA in {0} — measured {1:0.00}:1",
                    theme,
                    ThemeCss.Ratio("var(--tm-color-heat-ink)", "var(--tm-color-heat-1)", dark));
        }

        File.ReadAllText(Path.Combine(ThemeCss.RepositoryRoot().FullName,
                "src", "Tempo.Blazor", "Components", "Activity", "EditorToolbar.razor"))
            .Should().NotContain("background-color: yellow",
                "the glyph fill belongs in CSS tokens, not an inline yellow");
    }

    /// <summary>
    /// Fáze 6 (TG-034): the timeline timestamp sits on page, surface AND the internal-note
    /// (warning-subtle) card. Dark tertiary on that wash measured 4.36:1 — under AA — so the
    /// timestamp speaks secondary ink. This gate pins the token and the three backgrounds.
    /// </summary>
    [Fact]
    public void TimelineTimestamp_HoldsAa_OnPageSurfaceAndInternalCard_InBothThemes()
    {
        ThemeCss.Property("_timeline.css", ".tm-timeline-timestamp", "color")
            .Should().Be("var(--tm-text-secondary)",
                "the timestamp speaks secondary, never tertiary: dark tertiary on the internal-note wash is 4.36:1");

        foreach (var dark in new[] { false, true })
        {
            var theme = dark ? "dark" : "light";
            foreach (var background in new[] { "var(--tm-bg-page)", "var(--tm-bg-surface)" })
            {
                ThemeCss.Ratio("var(--tm-text-secondary)", background, dark)
                    .Should().BeGreaterThanOrEqualTo(4.5,
                        "secondary on {0} must hold AA in {1} — measured {2:0.00}:1",
                        background, theme,
                        ThemeCss.Ratio("var(--tm-text-secondary)", background, dark));
            }

            // Dark warning-subtle is a translucent rgba wash; light is opaque #fffbeb.
            var tokens = ThemeCss.TokenGraph(dark);
            var warning = ThemeCss.ResolveColour("var(--tm-color-warning-subtle)", tokens);
            var warningPainted = warning.StartsWith('#')
                ? warning
                : OverScrim("var(--tm-color-warning-subtle)", tokens,
                    ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens));
            var ink = ThemeCss.ResolveColour("var(--tm-text-secondary)", tokens);
            ThemeCss.Contrast(ink, warningPainted)
                .Should().BeGreaterThanOrEqualTo(4.5,
                    "secondary on the internal-note (warning-subtle) card must hold AA in {0} — measured {1:0.00}:1",
                    theme, ThemeCss.Contrast(ink, warningPainted));
        }
    }

    /// <summary>
    /// Application gap register C: filled success/warning/info badges painted white ink on the
    /// semantic accents — 2,28 / 2,15 / 2,43:1 in light, all under AA. They now fill from
    /// <c>--tm-color-*-strong</c> (the 700-steps: 5,02 / 5,02 / 5,36:1 in light); dark re-points
    /// those tokens to the brightened accents and swaps the ink to <c>--tm-text-inverse</c>. The
    /// test reads the background AND the ink from the real rules in <c>_badge.css</c> — the light
    /// ink from the base rule, the dark ink from the dark override — so a drift in either half of
    /// either theme's pair goes red.
    /// </summary>
    [Fact]
    public void FilledBadges_KeepAaContrast_InBothThemes()
    {
        foreach (var style in new[] { "success", "warning", "info" })
        {
            var background = ThemeCss.Property("_badge.css", $".tm-badge-{style}.tm-badge-filled", "background");
            var inkLight = ThemeCss.Property("_badge.css", $".tm-badge-{style}.tm-badge-filled", "color");
            var inkDark = ThemeCss.Property("_badge.css",
                $"[data-theme=\"dark\"] .tm-badge-{style}.tm-badge-filled", "color");

            ThemeCss.Ratio(inkLight, background, dark: false).Should().BeGreaterThanOrEqualTo(4.5,
                "{0}: ink {1} on fill {2} must hold AA in light — measured {3:0.00}:1",
                style, inkLight, background,
                ThemeCss.Ratio(inkLight, background, dark: false));
            ThemeCss.Ratio(inkDark, background, dark: true).Should().BeGreaterThanOrEqualTo(4.5,
                "{0}: ink {1} on fill {2} must hold AA in dark — measured {3:0.00}:1",
                style, inkDark, background,
                ThemeCss.Ratio(inkDark, background, dark: true));
        }
    }

    /// <summary>
    /// Application gap register D: the alpha-composited primary tokens were literals in Tempo blue,
    /// so repointing the primary scale left the focus ring, the subtle wash and the soft border
    /// behind. They now derive via relative colour syntax — light reads primary-500, dark reads
    /// primary-500 for the wash and primary-400 (the dark primary step) for border and ring. The
    /// assertions pin the DECLARED expressions: a revert to a literal fails on the string, a wrong
    /// source step fails on it too.
    /// </summary>
    [Fact]
    public void FocusTokens_DeriveFromThePrimaryScale_InBothThemes()
    {
        var light = ThemeCss.Declarations(ThemeCss.CssPath("tokens.css"));
        var dark = ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));

        light["--tm-shadow-focus"].Should().Be(
            "0 0 0 3px rgb(from var(--tm-color-primary-500) r g b / 0.4)",
            "the light ring must derive from the 500 step — a literal stays Tempo blue on rebrand");
        light["--tm-shadow-focus-danger"].Should().Be(
            "0 0 0 3px rgb(from var(--tm-color-danger) r g b / 0.3)",
            "the danger ring must derive from the danger token — same defect class");

        dark["--tm-color-primary-subtle"].Should().Be(
            "rgb(from var(--tm-color-primary-500) r g b / 0.15)",
            "the dark subtle wash must derive from the 500 step, not a blue literal");
        dark["--tm-color-primary-soft-border"].Should().Be(
            "rgb(from var(--tm-color-primary-400) r g b / 0.3)",
            "the dark soft border must derive from the dark primary step (400), not a blue literal");
        dark["--tm-shadow-focus"].Should().Be(
            "0 0 0 3px rgb(from var(--tm-color-primary-400) r g b / 0.5)",
            "the dark ring must derive from the dark primary step (400), not a blue literal");
    }

    /// <summary>
    /// The same register item, proven at the graph level instead of the string level: replacing
    /// <c>--tm-color-primary-500</c> must alter the computed focus-ring colour (light), and
    /// replacing <c>--tm-color-primary-400</c> must alter the dark one.
    /// </summary>
    [Fact]
    public void RepointingTheScaleStep_ChangesTheComputedFocusColour()
    {
        var tokens = ThemeCss.TokenGraph(dark: false);
        var declared = ThemeCss.TokenGraph(dark: false)["--tm-shadow-focus"];
        var original = ThemeCss.ResolveColour(declared, tokens);

        tokens["--tm-color-primary-500"] = "#6366f1";
        ThemeCss.ResolveColour(declared, tokens).Should().Be("#6366f1",
            "a primary-500 rebrand must repaint the focus ring — the literal never did");
        original.Should().Be("#3b82f6", "sanity: the default ring hue is primary-500");

        var darkTokens = ThemeCss.TokenGraph(dark: true);
        var darkDeclared = darkTokens["--tm-shadow-focus"];
        ThemeCss.ResolveColour(darkDeclared, darkTokens).Should().Be("#60a5fa",
            "sanity: the default dark ring hue is the dark primary step (primary-400)");
        darkTokens["--tm-color-primary-400"] = "#818cf8";
        ThemeCss.ResolveColour(darkDeclared, darkTokens).Should().Be("#818cf8",
            "a primary-400 rebrand must repaint the dark focus ring — the literal never did");
    }

    /// <summary>
    /// <c>--tm-color-primary-500-rgb</c> cannot derive in CSS (no syntax extracts channels from a
    /// colour), so what keeps it honest is this invariant: in light it names the channels of
    /// <c>--tm-color-primary-500</c>, in dark the channels of the dark primary step
    /// (<c>--tm-color-primary</c> → primary-400). A rebrand that moves the step but forgets the
    /// triplet goes red here instead of desaturating somebody's alpha-composited fills.
    /// </summary>
    [Fact]
    public void PrimaryRgbTriplet_TracksTheScaleStep_ItShadows()
    {
        static string ChannelsOf(string hex) =>
            string.Join(", ", Enumerable.Range(0, 3)
                .Select(i => int.Parse(hex.TrimStart('#').Substring(i * 2, 2),
                    NumberStyles.HexNumber, CultureInfo.InvariantCulture)));

        var light = ThemeCss.TokenGraph(dark: false);
        light["--tm-color-primary-500-rgb"].Should().Be(
            ChannelsOf(ThemeCss.ResolveColour("var(--tm-color-primary-500)", light)),
            "the light triplet must be the channels of primary-500");

        var dark = ThemeCss.TokenGraph(dark: true);
        dark["--tm-color-primary-500-rgb"].Should().Be(
            ChannelsOf(ThemeCss.ResolveColour("var(--tm-color-primary)", dark)),
            "the dark triplet must be the channels of the dark primary step (primary-400)");
    }

    /// <summary>
    /// The mutation: a placeholder tone that only passes in light must go red in dark. #64748b —
    /// the step this defect actually painted before the fix — measures 3,07:1 on the dark surface,
    /// so a regression to it is caught by the same arithmetic the pair list uses.
    /// </summary>
    [Fact]
    public void TheCheck_DiscriminatesABelowAaToken()
    {
        var tokens = ThemeCss.TokenGraph(dark: true);
        tokens["--tm-text-placeholder"] = "#64748b";

        var ratio = ThemeCss.Contrast(
            ThemeCss.ResolveColour("var(--tm-text-placeholder)", tokens),
            ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens));

        ratio.Should().BeLessThan(
            4.5,
            "mutace na hodnotu, která na tmavém povrchu AA nedrží, musí být červená — "
            + "sonda, která tohle propustí, nehlídá kontrast ale existenci tokenu");
    }

    /// <summary>
    /// f4057a47: the command palette's focused row painted <c>--tm-color-gray-50</c>, which in dark
    /// IS <c>--tm-bg-surface</c> (1:1 — the highlight vanished exactly where keyboard users need it)
    /// and about 1.04:1 on white in light. The row now paints the muted fill with a
    /// <c>--tm-color-primary</c> outline, the <c>_multiselect.css</c> focused-option precedent. The
    /// declarations are pinned (a revert to gray-50 fails on the string, a missing outline fails on
    /// the null) and the outline colour is measured against the surface the palette paints on AND
    /// against the muted fill the row itself paints — the boundary a user actually sees the outline
    /// drawn over — each ≥3:1 (WCAG 1.4.11 non-text) in light, dark and the indigo theme, both
    /// brightness modes.
    /// </summary>
    [Fact]
    public void CommandPaletteHighlight_IsPaintedFromTokens_AndHoldsThreeToOne()
    {
        var fill = ThemeCss.TryProperty("_command-palette.css", ".tm-command-palette-item-focused", "background-color");
        fill.Should().Be("var(--tm-bg-muted)",
            "f4057a47: --tm-color-gray-50 IS the dark surface (1:1) and 1.04:1 on white — the focused row must paint the muted fill");

        var hover = ThemeCss.TryProperty("_command-palette.css", ".tm-command-palette-item:hover", "background-color");
        hover.Should().Be("var(--tm-bg-muted)",
            "hover and focus share the muted fill; only the outline marks the active row");

        var outline = ThemeCss.TryProperty("_command-palette.css", ".tm-command-palette-item-focused", "outline");
        outline.Should().NotBeNull(
            "the muted fill alone is ~1.1:1 against the surface, so the ≥3:1 cue is the outline");
        var outlineToken = Regex.Match(outline!, @"var\((--tm-[\w-]+)", RegexOptions.None, TimeSpan.FromSeconds(5));
        outlineToken.Success.Should().BeTrue("the outline must be painted from a token, not a hex");
        outlineToken.Groups[1].Value.Should().Be("--tm-color-primary",
            "primary is the accent the focused-option precedent outlines with");

        foreach (var indigo in new[] { false, true })
        {
            foreach (var dark in new[] { false, true })
            {
                var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);
                var boundary = ThemeCss.ResolveColour($"var({outlineToken.Groups[1].Value})", tokens);
                var surface = ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens);
                ThemeCss.Contrast(boundary, surface).Should().BeGreaterThanOrEqualTo(
                    3.0,
                    "the focused row's outline is a non-text indicator and must hold 3:1 against " +
                    "the palette surface ({0}, {1}) — measured {2:0.00}:1",
                    indigo ? "indigo" : "default", dark ? "dark" : "light",
                    ThemeCss.Contrast(boundary, surface));

                var rowFill = ThemeCss.ResolveColour("var(--tm-bg-muted)", tokens);
                ThemeCss.Contrast(boundary, rowFill).Should().BeGreaterThanOrEqualTo(
                    3.0,
                    "the outline must also hold 3:1 against the muted fill the focused row paints " +
                    "({0}, {1}) — that is the boundary it is drawn over — measured {2:0.00}:1",
                    indigo ? "indigo" : "default", dark ? "dark" : "light",
                    ThemeCss.Contrast(boundary, rowFill));
            }
        }
    }

    /// <summary>
    /// F0 semantic tokens (00-cross-cutting §1 and §7.3). Each one must exist in BOTH themes:
    /// a token declared only on <c>:root</c> substitutes its <c>var()</c> where it is declared, so a
    /// dark theme switched on a parent element would inherit the light value. Status and priority
    /// pairs are held to AA because chips paint their text on the status fill.
    /// </summary>
    private static readonly string[] SemanticTokens =
    [
        "--tm-bg-workspace",
        "--tm-radius-card",
        "--tm-radius-control",
        "--tm-shadow-card",
        "--tm-shadow-popover",
        "--tm-touch-target",
        "--tm-focus-ring",
        "--tm-border-color-strong",
        "--tm-status-open-bg", "--tm-status-open-fg",
        "--tm-status-inprogress-bg", "--tm-status-inprogress-fg",
        "--tm-status-done-bg", "--tm-status-done-fg",
        "--tm-status-closed-bg", "--tm-status-closed-fg",
        "--tm-priority-lowest", "--tm-priority-low", "--tm-priority-medium",
        "--tm-priority-high", "--tm-priority-highest",
        "--tm-scheduler-event-fg",
    ];

    [Fact]
    public void SemanticTokens_ExistInBothThemes()
    {
        var light = ThemeCss.Declarations(ThemeCss.CssPath("tokens.css"));
        var dark = ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));

        foreach (var token in SemanticTokens)
        {
            light.Should().ContainKey(token, "{0} must be declared in tokens.css", token);

            // A var()-valued token computes where it is declared, so it must be repeated. A literal
            // computes to the same value everywhere, so repeating it in the dark file adds nothing —
            // it only has to exist in tokens.css.
            if (light[token].Contains("var(", StringComparison.Ordinal))
            {
                dark.Should().ContainKey(token,
                    "{0} must be declared in tokens-dark.css — a :root-only alias computes with the light value",
                    token);
            }
        }
    }

    /// <summary>
    /// The nested topology the demo actually uses: <c>&lt;html data-tm-theme="indigo"&gt;</c> with a
    /// <c>&lt;div data-theme="dark"&gt;</c> inside it. A custom property substitutes its <c>var()</c>
    /// where it is declared, so an alias declared only on <c>:root</c> computes with the light value and
    /// the dark region inherits that finished colour. Every alias whose chain reaches a token the dark or
    /// indigo theme re-declares must therefore be repeated in <c>tokens-dark.css</c>. The allowlist is
    /// empty on purpose: a new alias of that shape should fail here, not ship.
    /// </summary>
    [Fact]
    public void Aliases_WhoseChainReachesAThemedToken_AreRedeclaredInDark()
    {
        var light = ThemeCss.Declarations(ThemeCss.CssPath("tokens.css"));
        var dark = ThemeCss.Declarations(ThemeCss.CssPath("tokens-dark.css"));
        var indigo = ThemeCss.Declarations(ThemeCss.CssPath("theme-indigo.css"));
        var redeclared = dark.Keys.Concat(indigo.Keys).ToHashSet(StringComparer.Ordinal);

        var missing = light
            .Where(pair => pair.Value.Contains("var(", StringComparison.Ordinal))
            .Where(pair => Closure(pair.Key, light).Any(token => token != pair.Key && redeclared.Contains(token)))
            .Select(pair => pair.Key)
            .Where(token => !dark.ContainsKey(token))
            .OrderBy(token => token, StringComparer.Ordinal)
            .ToList();

        missing.Should().BeEmpty(
            "these aliases compute on :root with the light value, so a nested dark region inherits the wrong colour: {0}",
            string.Join(", ", missing));

        // The stricter gate: a :root custom property declared in a component stylesheet computes on
        // <html> and escapes this closure entirely. Every token belongs in the token files.
        var componentRoot = ThemeCss.CssPath("components");
        var offenders = Directory.EnumerateFiles(componentRoot, "*.css")
            .Select(file => (file, css: ThemeCss.StripComments(File.ReadAllText(file))))
            .SelectMany(item => RootCustomProperties(item.css).Select(token => $"{Path.GetFileName(item.file)}: {token}"))
            .OrderBy(item => item, StringComparer.Ordinal)
            .ToList();

        offenders.Should().BeEmpty(
            "a component stylesheet must not declare :root custom properties — they belong in tokens.css: {0}",
            string.Join(", ", offenders));

        // A dark re-declaration that drifts from the light expression computes a different colour than
        // the light theme for no reason. Differences are allowed only when they are named here.
        // The dark palette legitimately points these at a different step or a literal. Anything else
        // that drifts is an alias that should have repeated the light expression and did not.
        var intentionalDifferences = new HashSet<string>(StringComparer.Ordinal)
        {
            "--tm-bg-muted", "--tm-bg-page", "--tm-bg-surface", "--tm-bg-surface-secondary",
            // 2.12 EmusCz item: the TmAiMessage user bubble is a primary TINT — light rides the 100 step
            // on the light transcript, dark lifts to the 900 step (the control-hover-fill convention),
            // because the light step would stay a near-white pill on the dark transcript. The difference
            // IS the point of the token; the contrast is measured by
            // AiUserBubbleFill_HoldsTheAnswerInk_AndStaysDistinguishable.
            "--tm-ai-user-bubble-bg",
            "--tm-border-color", "--tm-border-color-control", "--tm-border-color-strong",
            "--tm-cal-range-bg",
            "--tm-cal-comparison-border",
            // TG-002 (plan 92e96b25, phase 2): the chart series palette is THEME-RELATIVE. Series 1
            // follows the primary step the way the rest of the dark theme does (500 light → 400 dark,
            // same convention as --tm-shadow-focus), and the paired label ink is the theme's dark ink —
            // near-black on the light fills in light mode, --tm-text-inverse on the lifted 400-tones
            // in dark mode. Both differences are the point of the tokens, not drift.
            "--tm-chart-series-1",
            "--tm-chart-series-1-ink", "--tm-chart-series-2-ink", "--tm-chart-series-3-ink",
            "--tm-chart-series-4-ink", "--tm-chart-series-5-ink", "--tm-chart-series-6-ink",
            "--tm-chart-series-7-ink", "--tm-chart-series-8-ink",
            // TG-005 (plan 92e96b25, phase 5): the kanban column tones are THEME-RELATIVE like the
            // chart series palette — the light values are the strong tones that clear the non-text
            // 3:1 level on the light header panel, and dark lifts every slot to its 400-tone
            // (todo/doing/done ride the brightened dark semantic tokens, review follows primary-400,
            // backlog the dark gray-400). The difference IS the point of the tokens, not drift.
            "--tm-kanban-column-backlog", "--tm-kanban-column-todo", "--tm-kanban-column-doing",
            "--tm-kanban-column-review", "--tm-kanban-column-done",
            // Phase 15b: the canvas backdrop is deliberately THEME-AWARE — light keeps the
            // paper-backdrop gray, dark rides the workspace tone so the white page floats on
            // a dark canvas (docs/diagram-editor.md, carry-forward F8 m5). Renamed to the
            // generic --tm-canvas-backdrop in the phase 15b review; the DiagramEditor keeps
            // a --tm-diagram-backdrop alias on .tm-diagram-canvas.
            "--tm-canvas-backdrop",
            // TG-004 (plan 92e96b25, phase 4): the DIAGRAM canvas paints are theme-relative —
            // a drawing page is a canvas surface, not a printed page, so the dark theme flips
            // the page/ink/border/grid to the DiagramSvgPalette.Dark steps. The --stencil-*
            // defaults repeat the light expression and recompute through these; the printed
            // --tm-paper* tokens stay the theme-invariant exception (never re-declared here).
            "--tm-canvas-paper", "--tm-canvas-paper-border",
            "--tm-canvas-paper-ink", "--tm-canvas-paper-ink-muted",
            "--tm-calendar-view-event-bg", "--tm-calendar-view-event-border",
            "--tm-calendar-view-event-fg", "--tm-calendar-view-highlight",
            "--tm-calendar-view-today-bg", "--tm-calendar-view-today-fg",
            "--tm-color-border-subtle", "--tm-color-primary", "--tm-color-primary-hover",
            // Fáze 4 Soft button: the hover/pressed fill is a primary TINT — light rides the 100
            // step, dark a translucent primary-500 wash (like --tm-color-primary-subtle), because
            // the light primary-100 would stay a light pastel under light dark-theme ink (~2:1).
            // The contrast is measured by SoftButtonHoverAndPressedInk_HoldsAa_OnTheSubtleHoverFill.
            "--tm-color-primary-subtle-hover",
            "--tm-color-primary-soft-border", "--tm-color-primary-subtle", "--tm-color-primary-text",
            "--tm-color-surface-elevated", "--tm-color-surface-hover", "--tm-control-hover-fill",
            "--tm-priority-lowest", "--tm-shadow-focus", "--tm-sort-indicator-idle",
            "--tm-status-closed-bg", "--tm-status-closed-fg", "--tm-status-done-bg",
            "--tm-status-inprogress-bg", "--tm-status-inprogress-fg",
            "--tm-status-open-bg", "--tm-status-open-fg",
            "--tm-text-disabled", "--tm-text-inverse", "--tm-text-primary",
            "--tm-text-secondary", "--tm-text-tertiary",
        };
        var drifted = light.Keys
            .Where(token => light[token].Contains("var(", StringComparison.Ordinal))
            .Where(token => dark.TryGetValue(token, out var darkValue) && darkValue != light[token])
            .Where(token => !intentionalDifferences.Contains(token))
            .OrderBy(token => token, StringComparer.Ordinal)
            .Select(token => $"{token}: light '{light[token]}' vs dark '{dark[token]}'")
            .ToList();

        drifted.Should().BeEmpty(
            "a dark alias must repeat the tokens.css expression unless it is on the intentional-difference list: {0}",
            string.Join(", ", drifted));
    }

    /// <summary>The <c>--tm-*</c> names declared inside <c>:root</c> blocks of a stylesheet.</summary>
    private static IEnumerable<string> RootCustomProperties(string css)
    {
        foreach (Match block in Regex.Matches(
            css, @"(^|[\s{])\:root\s*\{", RegexOptions.None, TimeSpan.FromSeconds(5)))
        {
            var open = css.IndexOf('{', block.Index);
            var depth = 0;
            var close = open;
            for (; close < css.Length; close++)
            {
                depth += css[close] == '{' ? 1 : css[close] == '}' ? -1 : 0;
                if (depth == 0)
                {
                    break;
                }
            }

            foreach (Match property in Regex.Matches(
                css[open..close], @"--tm-[\w-]+", RegexOptions.None, TimeSpan.FromSeconds(5)))
            {
                yield return property.Value;
            }
        }
    }

    /// <summary>
    /// <c>--tm-border-color-focus</c> is the focus outline (<c>base.css</c>). Resolved the way the dark
    /// region resolves it — the dark graph, with the indigo scale layered on for the indigo case — it must
    /// clear 3:1 against the dark surface. The light value inherited into the dark region does not.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FocusBorder_HoldsThreeToOne_AgainstTheDarkSurface(bool indigo)
    {
        var tokens = ThemeCss.TokenGraph(dark: true);
        if (indigo)
        {
            foreach (var (name, value) in ThemeCss.Declarations(ThemeCss.CssPath("theme-indigo.css")))
            {
                tokens[name] = value;
            }
        }

        var ring = ThemeCss.ResolveColour("var(--tm-border-color-focus)", tokens);
        var surface = ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens);

        ThemeCss.Contrast(ring, surface).Should().BeGreaterThanOrEqualTo(3,
            "{0} on {1} ({2} dark) must clear 3:1 — it is the focus outline",
            ring, surface, indigo ? "indigo" : "default");
    }

    private static HashSet<string> Closure(string token, Dictionary<string, string> light)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>();
        pending.Push(token);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!seen.Add(current) || !light.TryGetValue(current, out var value))
            {
                continue;
            }

            foreach (Match reference in VarReference.Matches(value))
            {
                pending.Push(reference.Groups[1].Value);
            }
        }

        return seen;
    }

    private static readonly Regex VarReference =
        new(@"var\(\s*(--tm-[\w-]+)", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    [Fact]
    public void StatusChipText_KeepsAaContrast_OnItsFill()
    {
        var pairs = new[]
        {
            ("var(--tm-status-open-fg)", "var(--tm-status-open-bg)"),
            ("var(--tm-status-inprogress-fg)", "var(--tm-status-inprogress-bg)"),
            ("var(--tm-status-done-fg)", "var(--tm-status-done-bg)"),
            ("var(--tm-status-closed-fg)", "var(--tm-status-closed-bg)"),
        };

        foreach (var dark in new[] { false, true })
        {
            foreach (var (foreground, surface) in pairs)
            {
                PaintedRatio(foreground, surface, dark).Should().BeGreaterThanOrEqualTo(
                    4.5,
                    "{0} na {1} ({2}) musí držet 4.5:1 — status chip je text na výplni",
                    foreground, surface, dark ? "dark" : "light");
            }
        }
    }

    /// <summary>
    /// Decision G4: indigo is an opt-in theme layered over the defaults, not a replacement. White
    /// text on the indigo primary must keep AA, the subtle wash must stay distinguishable from the
    /// page, and the focus ring must keep the 3:1 a non-text indicator needs against the surface.
    /// </summary>
    [Fact]
    public void IndigoTheme_KeepsContrast_ForTextWashAndFocusRing()
    {
        var path = ThemeCss.CssPath("theme-indigo.css");
        File.Exists(path).Should().BeTrue("theme-indigo.css is the opt-in theme (decision G4)");

        foreach (var dark in new[] { false, true })
        {
            var tokens = IndigoTokens(dark);

            ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-color-on-primary)", tokens),
                ThemeCss.ResolveColour("var(--tm-color-primary)", tokens))
                .Should().BeGreaterThanOrEqualTo(4.5, "bílý text na indigo primary musí držet AA ({0})", dark ? "dark" : "light");

            var subtle = ThemeCss.Luminance(PaintedColour("var(--tm-color-primary-subtle)", tokens));
            var page = ThemeCss.Luminance(ThemeCss.ResolveColour("var(--tm-bg-page)", tokens));
            Math.Abs(subtle - page).Should().BeGreaterThan(0.02,
                "primary-subtle pill se nesmí ztratit na pozadí stránky ({0})", dark ? "dark" : "light");

            var ring = ThemeCss.LastShadowColour(tokens["--tm-focus-ring"], tokens);
            ThemeCss.Contrast(ring, ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens))
                .Should().BeGreaterThanOrEqualTo(3,
                    "focus ring je non-text indikátor a musí držet 3:1 proti povrchu ({0})", dark ? "dark" : "light");
        }
    }

    /// <summary>
    /// TG-002 review: the indigo theme retints series 1 to the indigo primary (<c>#6366f1</c> in
    /// light) — the paired <c>--tm-chart-series-1-ink</c> must keep WCAG AA on THAT fill, resolved
    /// through the indigo token graph exactly as a consumer loads it. Pins the exact pair so a
    /// retune of either half goes red.
    /// </summary>
    [Fact]
    public void IndigoSeriesOneInk_HoldsAa_OnTheIndigoSeriesOneFill_InLight()
    {
        var tokens = IndigoTokens(dark: false);
        var fill = ThemeCss.ResolveColour("var(--tm-chart-series-1)", tokens);
        var ink = ThemeCss.ResolveColour("var(--tm-chart-series-1-ink)", tokens);

        fill.Should().Be("#6366f1", "the indigo theme retints series 1 to the indigo primary-500");
        ThemeCss.Contrast(ink, fill).Should().BeGreaterThanOrEqualTo(4.5,
            "the paired series-1 ink ({0}) must clear WCAG AA on the indigo series-1 fill ({1}) — measured {2:0.00}:1",
            ink, fill, ThemeCss.Contrast(ink, fill));
    }

    /// <summary>The indigo file layered over the theme it customises, exactly as a consumer loads it.</summary>
    private static Dictionary<string, string> IndigoTokens(bool dark)
    {
        var tokens = ThemeCss.TokenGraph(dark);
        var css = ThemeCss.StripComments(File.ReadAllText(ThemeCss.CssPath("theme-indigo.css")));
        var marker = css.IndexOf("data-theme=\"dark\"", StringComparison.Ordinal);
        var lightBlock = marker < 0 ? css : css[..marker];
        var darkBlock = marker < 0 ? string.Empty : css[marker..];

        foreach (var (name, value) in DeclarationsOf(lightBlock))
        {
            tokens[name] = value;
        }

        if (dark)
        {
            foreach (var (name, value) in DeclarationsOf(darkBlock))
            {
                tokens[name] = value;
            }
        }

        return tokens;
    }

    private static Dictionary<string, string> DeclarationsOf(string css)
    {
        var declarations = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in Regex.Matches(
            css, @"(?<name>--tm-[\w-]+)\s*:\s*(?<value>[^;{}]+);", RegexOptions.None, TimeSpan.FromSeconds(5)))
        {
            declarations[match.Groups["name"].Value] = ThemeCss.Normalise(match.Groups["value"].Value);
        }

        return declarations;
    }

    [Fact]
    public void IndigoDarkSelectors_CoverANestedDarkRegion()
    {
        var css = ThemeCss.StripComments(File.ReadAllText(ThemeCss.CssPath("theme-indigo.css")));
        var marker = css.IndexOf("data-theme=\"dark\"", StringComparison.Ordinal);
        var selector = css[..css.IndexOf('{', marker)].Trim();

        selector.Should().Contain(":root[data-tm-theme=\"indigo\"] [data-theme=\"dark\"]",
            "a dark region nested inside the indigo root must pick up the dark indigo scale");
        selector.Should().Contain(":root[data-tm-theme=\"indigo\"] .tm-dark");
    }

    [Fact]
    public void IndigoDarkBlock_RedeclaresTheWholeGrayScale()
    {
        var light = IndigoTokens(false);
        var dark = IndigoTokens(true);

        foreach (var step in new[] { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" })
        {
            var token = $"--tm-color-gray-{step}";
            light.Should().ContainKey(token);
            dark.Should().ContainKey(token);
            (dark[token] != light[token]
                || ThemeCss.TokenGraph(true).GetValueOrDefault(token) == light[token])
                .Should().BeTrue(
                    "{0} must come from the dark indigo block unless the dark theme already declares the same value",
                    token);
        }
    }

    [Fact]
    public void IndigoDark_GrayHoldsOnTheSurface_AndPrimaryChannelsFollowTheStep()
    {
        var tokens = IndigoTokens(true);

        ThemeCss.Contrast(
            ThemeCss.ResolveColour("var(--tm-color-gray-800)", tokens),
            ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens))
            .Should().BeGreaterThanOrEqualTo(3, "gray-800 na tmavém povrchu musí držet 3:1");

        tokens["--tm-color-primary-500-rgb"].Should().Be("129, 140, 248",
            "the dark primary step is -400, so the channels must be 129, 140, 248");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FocusRing_HoldsThreeToOne_AgainstTheSurface(bool dark)
    {
        foreach (var indigo in new[] { false, true })
        {
            var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);
            var ring = ThemeCss.LastShadowColour(tokens["--tm-focus-ring"], tokens);
            ThemeCss.Contrast(ring, ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens))
                .Should().BeGreaterThanOrEqualTo(3,
                    "focus ring proti povrchu ({0}, {1})", dark ? "dark" : "light", indigo ? "indigo" : "default");
        }
    }

    /// <summary>
    /// Contrast of text on a fill, compositing the fill over the surface when it is a translucent
    /// <c>rgb(from …)</c> wash. A translucent fill is not a colour a viewer sees on its own.
    /// </summary>
    private static double PaintedRatio(string foreground, string surface, bool dark)
        => ThemeCss.PaintedRatio(foreground, surface, dark);

    /// <summary>
    /// The colour a viewer sees for a token, composited over the surface when it is a translucent
    /// wash — the shared <see cref="ThemeCss.PaintedColour"/> resolver, so two guards can no longer
    /// composite differently.
    /// </summary>
    private static string PaintedColour(string tokenExpr, Dictionary<string, string> tokens)
        => ThemeCss.PaintedColour(tokenExpr, tokens);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PrimaryText_HoldsAa_OnTheSubtleWash(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-color-primary-text)", tokens),
                PaintedColour("var(--tm-color-primary-subtle)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "primary-text na subtle wash ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");
    }

    /// <summary>
    /// The pair <c>--tm-color-primary</c> on <c>--tm-color-primary-subtle</c> (the active tree node and the view toggle of
    /// the open dialog, other accent-on-wash chrome) is measured against the wash COMPOSITED over its surface — never the
    /// bare translucent token. The default theme holds AA in light and dark. The indigo dark theme does NOT (4.19:1: its
    /// primary is the filled-button step, -400), which is why text-size ink on the wash reads
    /// <c>--tm-color-primary-text</c> instead — see <see cref="DialogInkOnTheSubtleWash_ReadsThePrimaryTextToken_AndHoldsAaEverywhere"/>.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void PrimaryInk_HoldsAa_OnThePrimarySubtleWash(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        var ratio = ThemeCss.Contrast(
            ThemeCss.ResolveColour("var(--tm-color-primary)", tokens),
            PaintedColour("var(--tm-color-primary-subtle)", tokens));

        ratio.Should().BeGreaterThanOrEqualTo(4.5,
            "--tm-color-primary on --tm-color-primary-subtle (active tree node / view toggle) ({0} {1}) must hold 4.5:1 - measured {2:0.00}:1",
            indigo ? "indigo" : "default", dark ? "dark" : "light", ratio);
    }

    /// <summary>
    /// The mode-card hint of the open dialog (<c>.tm-dod-mode-card--selected .tm-dod-mode-hint</c>) is secondary text on the
    /// selected card's primary-subtle wash; <c>--tm-text-secondary</c> is measured on the wash COMPOSITED over its surface in
    /// the default and indigo themes, light and dark. A failure here is fixed by setting the hint to
    /// <c>--tm-text-primary</c> in the selected card.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void SecondaryText_HoldsAa_OnThePrimarySubtleWash(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        var ratio = ThemeCss.Contrast(
            ThemeCss.ResolveColour("var(--tm-text-secondary)", tokens),
            PaintedColour("var(--tm-color-primary-subtle)", tokens));

        ratio.Should().BeGreaterThanOrEqualTo(4.5,
            "--tm-text-secondary on --tm-color-primary-subtle (hint of the selected Link / Copy card) ({0} {1}) must hold 4.5:1 - measured {2:0.00}:1",
            indigo ? "indigo" : "default", dark ? "dark" : "light", ratio);
    }

    /// <summary>
    /// The rules of <c>TmDocumentOpenDialog.razor.css</c> that paint ink on the subtle wash (active tree node, active view
    /// toggle, the document thumbnail chip) read <c>--tm-color-primary-text</c>, the token made for text on that wash. The
    /// declarations are pinned (a revert to the fill token fails on the string) and the ink is measured in the default and
    /// indigo themes, light and dark.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DialogInkOnTheSubtleWash_ReadsThePrimaryTextToken_AndHoldsAaEverywhere(bool indigo, bool dark)
    {
        var css = ThemeCss.StripComments(File.ReadAllText(Path.Combine(
            ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor", "Components", "Files", "TmDocumentOpenDialog.razor.css")));

        foreach (var selector in new[] { ".tm-dod-tree-node--active,", ".tm-dod-view--active {" })
        {
            var start = css.IndexOf(selector, StringComparison.Ordinal);
            start.Should().BeGreaterThanOrEqualTo(0, "{0} must exist", selector);
            var block = css[start..css.IndexOf('}', start)];
            block.Should().Contain("background: var(--tm-color-primary-subtle)");
            block.Should().Contain("color: var(--tm-color-primary-text)", "{0} paints text ink on the subtle wash", selector);
        }

        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);
        var ratio = ThemeCss.Contrast(
            ThemeCss.ResolveColour("var(--tm-color-primary-text)", tokens),
            PaintedColour("var(--tm-color-primary-subtle)", tokens));
        ratio.Should().BeGreaterThanOrEqualTo(4.5, "{0} {1}: measured {2:0.00}:1", indigo ? "indigo" : "default", dark ? "dark" : "light", ratio);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void SchedulerEventText_HoldsAa_OnTheDefaultEventColour(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-scheduler-event-fg)", tokens),
                ThemeCss.ResolveColour("var(--tm-scheduler-event-bg)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "text události na výchozí výplni události ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CalendarSelectedDay_HoldsAa(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-cal-selected-fg)", tokens),
                ThemeCss.ResolveColour("var(--tm-cal-selected-bg)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "text vybraného dne na jeho výplni ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");
    }

    /// <summary>
    /// 421a41ce: the in-range fill used to stay the LIGHT <c>primary-100</c> in the dark theme, so
    /// dark day text (<c>--tm-text-primary</c>) sat on a light fill at 1.11:1 (indigo 1.12:1).
    /// The dark <c>--tm-cal-range-bg</c> is <c>primary-900</c> — 9.45:1 / 10.43:1, and already the
    /// dark convention for a primary-tinted fill (<c>--tm-control-hover-fill</c>). The guard reads
    /// the real declarations out of <c>_calendar-grid.css</c> first, so a revert to a hardcoded
    /// fill fails on the value, not only on the ratio.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CalendarInRangeDayText_HoldsAa(bool indigo, bool dark)
    {
        ThemeCss.Property("_calendar-grid.css", ".tm-cal-day--in-range", "background")
            .Should().Be("var(--tm-cal-range-bg)");
        ThemeCss.Property("_calendar-grid.css", ".tm-cal-day", "color")
            .Should().Be("var(--tm-text-primary)");

        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);
        ThemeCss.Contrast(ThemeCss.ResolveColour("var(--tm-text-primary)", tokens),
                          PaintedColour("var(--tm-cal-range-bg)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "text dne v rozsahu ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");
    }

    /// <summary>
    /// 8b3c2021 §1b: <c>TmCalendarView</c> today/event pairs come from the
    /// <c>--tm-calendar-view-*</c> tokens (light/dark pairs in the token files, not a component
    /// dark block). Today text must hold AA on the today fill and event text on the event fill;
    /// the highlighted-date dot is a non-text indicator held to 3:1 against the surface. The
    /// light dot moved <c>primary-400</c> → <c>primary-500</c> because 400 measured 2.54:1
    /// (indigo 2.98:1) against white, under the 1.4.11 floor.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CalendarViewTodayAndEvents_HoldAa(bool indigo, bool dark)
    {
        var tokens = indigo ? IndigoTokens(dark) : ThemeCss.TokenGraph(dark);

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-calendar-view-today-fg)", tokens),
                ThemeCss.ResolveColour("var(--tm-calendar-view-today-bg)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "text dnešního dne na jeho výplni ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-calendar-view-event-fg)", tokens),
                ThemeCss.ResolveColour("var(--tm-calendar-view-event-bg)", tokens))
            .Should().BeGreaterThanOrEqualTo(4.5,
                "text události na její výplni ({0} {1})", indigo ? "indigo" : "default", dark ? "dark" : "light");

        ThemeCss.Contrast(
                ThemeCss.ResolveColour("var(--tm-calendar-view-highlight)", tokens),
                ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens))
            .Should().BeGreaterThanOrEqualTo(3.0,
                "tečka zvýrazněného data je non-text indikátor a musí držet 3:1 proti povrchu ({0} {1})",
                indigo ? "indigo" : "default", dark ? "dark" : "light");
    }

    /// <summary>
    /// 8b3c2021 §1b: <c>_calendar-view.css</c> used to carry two component dark blocks and ten hex
    /// fallbacks (one not even the real scale value — <c>#1e3a5f</c> vs <c>primary-900</c>'s
    /// <c>#1e3a8a</c>). Light/dark pairs live in the token files now; the component stylesheet is
    /// theme-agnostic. The selected day paints <c>--tm-cal-selected-fg</c>, which removes the
    /// white-on-primary baseline entry.
    /// </summary>
    [Fact]
    public void CalendarView_HasNoComponentDarkBlocksOrHexFallbacks()
    {
        var css = ThemeCss.ComponentCss("_calendar-view.css");

        css.Should().NotContain("data-theme", "the component has no dark block of its own anymore");
        css.Should().NotContain(".tm-dark", "the component has no dark block of its own anymore");
        Regex.IsMatch(css, @"#[0-9a-fA-F]{3,8}\b", RegexOptions.None, TimeSpan.FromSeconds(5))
            .Should().BeFalse("hex fallbacks moved into the token files");

        ThemeCss.Property(
                "_calendar-view.css", ".tm-calendar-view__day-cell .tm-cal-day--selected", "color")
            .Should().Be("var(--tm-cal-selected-fg)");
    }


    /// <summary>
    /// b32847d0: the lightbox chrome paints from the <c>--tm-lightbox-*</c> tokens instead of the
    /// literals the strict CSS audit carried, and the ink keeps its threshold over the WORST case
    /// the stack can paint — a pure white image under the whole scrim → control-fill composite
    /// (a darker image only raises the ratio). The round controls carry ICONS, so 3:1 (WCAG
    /// 1.4.11); the loading line is text on the bare scrim, so 4.5:1. Both themes are measured:
    /// the tokens resolve identically in dark by design — the chrome rides the near-black scrim,
    /// where a themed ink would flip dark and sink into its own fill (tokens.css documents this).
    /// The declaration pins make a revert to a literal fail on the string, before any ratio runs.
    /// </summary>
    [Fact]
    public void LightboxControls_KeepContrast_OverTheScrim_WorstCaseImage()
    {
        ThemeCss.Property("_lightbox.css", ".tm-lightbox-backdrop", "background")
            .Should().Be("var(--tm-lightbox-scrim)",
                "the recorded CSS-audit debt was the literal backdrop; a revert re-opens it");
        ThemeCss.Property("_lightbox.css", ".tm-lightbox-prev", "background")
            .Should().Be("var(--tm-lightbox-control-bg)");
        ThemeCss.Property("_lightbox.css", ".tm-lightbox-prev", "color")
            .Should().Be("var(--tm-lightbox-control-fg)");
        ThemeCss.Property("_lightbox.css", ".tm-lightbox-next:hover", "background")
            .Should().Be("var(--tm-lightbox-control-bg-hover)");
        ThemeCss.Property("_lightbox.css", ".tm-lightbox-loading", "color")
            .Should().Be("var(--tm-lightbox-loading-fg)");

        foreach (var dark in new[] { false, true })
        {
            var tokens = ThemeCss.TokenGraph(dark);
            var scrim = OverScrim("var(--tm-lightbox-scrim)", tokens, "#ffffff");
            var ink = ThemeCss.ResolveColour("var(--tm-lightbox-control-fg)", tokens);

            foreach (var fill in new[] { "--tm-lightbox-control-bg", "--tm-lightbox-control-bg-hover" })
            {
                var painted = OverScrim($"var({fill})", tokens, scrim);
                ThemeCss.Contrast(ink, painted).Should().BeGreaterThanOrEqualTo(
                    3.0,
                    "{0} ink over {1} painted to {2} over a white image ({3}) is icon chrome and "
                        + "holds the 1.4.11 floor — measured {4:0.00}:1",
                    ink, fill, painted, dark ? "dark" : "light", ThemeCss.Contrast(ink, painted));
            }

            var loading = OverScrim("var(--tm-lightbox-loading-fg)", tokens, scrim);
            ThemeCss.Contrast(loading, scrim).Should().BeGreaterThanOrEqualTo(
                4.5,
                "the loading line is text on the scrim painted over a white image ({0}) — AA floor; "
                    + "measured {1:0.00}:1",
                dark ? "dark" : "light", ThemeCss.Contrast(loading, scrim));
        }
    }

    /// <summary>
    /// The opaque colour a translucent <c>--tm-lightbox-*</c> wash paints over
    /// <paramref name="background"/>. <see cref="ThemeCss.ResolveColour"/> stops at the raw
    /// <c>rgb(… / a)</c> literal (only the <c>rgb(from var(…))</c> form resolves deeper), so the
    /// channels and the alpha are read out of the DECLARED value here — the same one-value source
    /// the stylesheet ships, never a number copied into the test.
    /// </summary>
    private static string OverScrim(string tokenExpr, Dictionary<string, string> tokens, string background)
    {
        var value = ThemeCss.ResolveColour(tokenExpr, tokens);
        var match = Regex.Match(
            value,
            @"rgba?\(\s*([0-9.]+)(?:\s*,\s*|\s+)([0-9.]+)(?:\s*,\s*|\s+)([0-9.]+)(?:\s*[,/]\s*([0-9.]+))?\s*\)",
            RegexOptions.None, TimeSpan.FromSeconds(5));
        match.Success.Should().BeTrue("'{0}' must be an rgb()/rgba() wash", value);

        var channels = new[] { match.Groups[1], match.Groups[2], match.Groups[3] }
            .Select(group => (int)Math.Round(
                double.Parse(group.Value, CultureInfo.InvariantCulture), MidpointRounding.AwayFromZero));
        var hex = "#" + string.Concat(channels.Select(channel => channel.ToString("x2", CultureInfo.InvariantCulture)));
        var alpha = match.Groups[4].Success
            ? double.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture)
            : 1.0;
        return alpha >= 1.0 ? hex : ThemeCss.Composite(hex, alpha, background);
    }

}
