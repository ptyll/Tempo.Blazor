using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// 2.17 Fáze 5 — chip remove hit-area, avatar image-error fallback and the BeautyFans Lucide
/// names on the real <c>/data-display</c> demo. Opens through <see cref="PlaywrightTestBase.OpenAppPageAsync"/>
/// (never <c>browser.NewContextAsync</c>). Assertions read behaviour, not screenshots.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class DataDisplayChipAvatarIconE2ETests : WasmTestBase
{
    private static Task PinCultureAsync(IBrowserContext context) =>
        context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");

    private async Task<IPage> OpenAsync()
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}/data-display",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
            },
            PinCultureAsync);
        await page.GetByTestId("data-display-chip-hit").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });
        return page;
    }

    [TestMethod]
    public async Task Chip_Default_HasNoRemoveHitModifier_OptIn_Does()
    {
        var page = await OpenAsync();

        var glyph = page.GetByTestId("chip-hit-default");
        await Assertions.Expect(glyph).ToBeVisibleAsync();
        var glyphClass = await glyph.GetAttributeAsync("class") ?? string.Empty;
        Assert.IsFalse(glyphClass.Contains("tm-chip--remove-hit"),
            "RemoveHitArea defaults to false, so the 2.16 glyph-sized target stays");
        await Assertions.Expect(glyph.Locator(".tm-chip__remove")).ToBeVisibleAsync();

        var touch = page.GetByTestId("chip-hit-opt-in");
        var touchClass = await touch.GetAttributeAsync("class") ?? string.Empty;
        Assert.IsTrue(touchClass.Contains("tm-chip--remove-hit"),
            "RemoveHitArea=true paints the centred --tm-touch-target overlay");
        await Assertions.Expect(touch.Locator(".tm-chip__remove")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task Chip_PressedRemovable_HitModifierLivesOnTheShell()
    {
        var page = await OpenAsync();

        var toggle = page.GetByTestId("chip-hit-pressed");
        await Assertions.Expect(toggle).ToBeVisibleAsync();
        var toggleClass = await toggle.GetAttributeAsync("class") ?? string.Empty;
        Assert.IsTrue(toggleClass.Contains("tm-chip--remove-hit"));

        var shell = toggle.Locator("xpath=..");
        var shellClass = await shell.GetAttributeAsync("class") ?? string.Empty;
        Assert.IsTrue(shellClass.Contains("tm-chip__shell"));
        Assert.IsTrue(shellClass.Contains("tm-chip--remove-hit"),
            "the remove button is a sibling of the pressed toggle, so the overlay ancestor is the shell");
        await Assertions.Expect(shell.Locator(".tm-chip__remove")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task Chip_RemoveHitArea_DoesNotStealToggleOrNeighbour()
    {
        var page = await OpenAsync();
        await page.GetByTestId("chip-hit-pressed").ScrollIntoViewIfNeededAsync();

        var hits = await page.EvaluateAsync<string[]>(
            """
            () => {
                const classify = (el) => {
                    if (!el) return 'null';
                    if (el.closest('.tm-chip__remove')) return 'remove';
                    if (el.closest('[data-testid="chip-hit-pressed"]')) return 'toggle';
                    if (el.closest('[data-testid="chip-hit-opt-in"]')) return 'neighbour';
                    return (el.tagName + '.' + (el.className || '')).slice(0, 80);
                };
                const point = (el, x, y) => {
                    el.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
                    return classify(document.elementFromPoint(x, y));
                };

                const toggle = document.querySelector('[data-testid="chip-hit-pressed"]');
                const neighbour = document.querySelector('[data-testid="chip-hit-opt-in"]');
                const optInRemove = neighbour.querySelector('.tm-chip__remove');
                const toggleRect = toggle.getBoundingClientRect();
                const neighbourRect = neighbour.getBoundingClientRect();
                const glyphRect = optInRemove.querySelector('svg').getBoundingClientRect();
                const gx = glyphRect.left + glyphRect.width / 2;
                const gy = glyphRect.top + glyphRect.height / 2;

                return [
                    point(toggle, toggleRect.right - 1, toggleRect.top + toggleRect.height / 2),
                    point(toggle, toggleRect.left + 1, toggleRect.top + toggleRect.height / 2),
                    point(neighbour, neighbourRect.left + 1, neighbourRect.top + neighbourRect.height / 2),
                    point(optInRemove, gx, gy),
                    point(optInRemove, gx - 20, gy),
                    point(optInRemove, gx + 20, gy),
                ];
            }
            """);

        Assert.AreEqual("toggle", hits[0],
            "elementFromPoint at the pressed toggle right edge must hit the toggle, not the sibling remove overlay");
        Assert.AreEqual("toggle", hits[1],
            "elementFromPoint at the pressed toggle left edge must hit the toggle, not the neighbour overlay");
        Assert.AreEqual("neighbour", hits[2],
            "elementFromPoint at the neighbour chip leading edge must hit the neighbour, not a remove overlay");
        Assert.AreEqual("remove", hits[3], "opt-in remove glyph centre must hit .tm-chip__remove");
        Assert.AreEqual("remove", hits[4], "20 px left of the opt-in remove glyph centre must still hit .tm-chip__remove");
        Assert.AreEqual("remove", hits[5], "20 px right of the opt-in remove glyph centre must still hit .tm-chip__remove");
    }

    [TestMethod]
    public async Task Avatar_BrokenSrc_FallsBackToInitials_OptOutKeepsImg()
    {
        var page = await OpenAsync();
        await page.GetByTestId("data-display-avatar-error").ScrollIntoViewIfNeededAsync();

        var fallback = page.GetByTestId("avatar-error-fallback");
        await Assertions.Expect(fallback.Locator(".tm-avatar-fallback")).ToHaveTextAsync(
            "AL", new() { Timeout = 15_000 });
        await Assertions.Expect(fallback.Locator(".tm-avatar-fallback")).ToHaveAttributeAsync("role", "img");
        await Assertions.Expect(fallback.Locator(".tm-avatar-fallback")).ToHaveAttributeAsync("aria-label", "Ada Lovelace");
        Assert.AreEqual(0, await fallback.Locator("img").CountAsync(),
            "ImageErrorFallback=true hides the broken img and reuses the no-Src initials");

        var optOut = page.GetByTestId("avatar-error-opt-out");
        await Assertions.Expect(optOut.Locator("img.tm-avatar-image")).ToBeVisibleAsync();
        Assert.AreEqual(0, await optOut.Locator(".tm-avatar-fallback").CountAsync());
    }

    [TestMethod]
    public async Task Avatar_BrokenSrc_NoName_KeepsAccessibleNameFromAlt()
    {
        // Fáze 10: a broken Src with an empty Name renders the decorative user icon; a non-empty
        // Alt names it (role=img), so the accessible name survives the hidden img.
        var page = await OpenAsync();
        await page.GetByTestId("data-display-avatar-error").ScrollIntoViewIfNeededAsync();

        var tile = page.GetByTestId("avatar-error-icon");
        var img = tile.GetByRole(AriaRole.Img, new() { Name = "Profile photo" });
        await Assertions.Expect(img).ToBeVisibleAsync();
        await Assertions.Expect(img).ToHaveAttributeAsync("aria-label", "Profile photo");
        await Assertions.Expect(img).ToHaveClassAsync(
            new System.Text.RegularExpressions.Regex(".*tm-avatar-fallback--icon.*"));
        Assert.AreEqual(0, await tile.Locator("img").CountAsync(),
            "the broken img is hidden; the icon fallback carries the name");
        await Assertions.Expect(img.Locator("svg.tm-icon[aria-hidden='true']")).ToBeVisibleAsync();

        // axe scoped to the avatar: image-alt / role-img-alt are wcag2a rules.
        var violations = await AxeScan.RunAsync(page, "[data-testid='avatar-error-icon']");
        Assert.AreEqual(0, violations.Length,
            $"the no-name avatar fallback must pass image-alt / role-img-alt: {string.Join(" | ", violations)}");
    }

    [TestMethod]
    public async Task BeautyFansIcons_RenderAsSvg_NotUnknown()
    {
        var page = await OpenAsync();
        await page.GetByTestId("data-display-beautyfans-icons").ScrollIntoViewIfNeededAsync();

        foreach (var name in new[]
                 {
                     "coins", "credit-card", "image-off", "video-off",
                     "clapperboard", "shield-alert", "user-x"
                 })
        {
            var tile = page.GetByTestId($"beautyfans-icon-{name}");
            await Assertions.Expect(tile.Locator("svg.tm-icon")).ToBeVisibleAsync();
            Assert.AreEqual(0, await tile.Locator(".tm-icon-unknown").CountAsync(), name);
        }
    }

    // ── Fáze 11: the deferred chip lanes — 390 coarse pointer, dark theme, forced-colors and the
    // focus-visible ring. Measurements are computed-style / elementFromPoint only (Pavel Q3: no
    // new committed PNG baselines). ────────────────────────────────────────────────────────────

    [TestMethod]
    public async Task Chip_RemoveHitArea_CoarsePointer390_HitAreaSurvivesTouchEmulation()
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}/data-display",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 390, Height = 844 },
                HasTouch = true,
                IsMobile = true,
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
            },
            PinCultureAsync);
        await page.GetByTestId("data-display-chip-hit").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<ChipHitProbe>(
            """
            () => {
                const chip = document.querySelector('[data-testid="chip-hit-opt-in"]');
                chip.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
                const remove = chip.querySelector('.tm-chip__remove');
                const after = getComputedStyle(remove, '::after');
                const svg = remove.querySelector('svg').getBoundingClientRect();
                const r = remove.getBoundingClientRect();
                const classify = (x, y) => {
                    const el = document.elementFromPoint(x, y);
                    return el ? (el.closest('.tm-chip__remove') ? 'remove' : el.closest('[data-testid]')?.getAttribute('data-testid') ?? el.tagName) : 'null';
                };
                return {
                    pointerCoarse: matchMedia('(pointer: coarse)').matches,
                    afterWidth: after.width,
                    afterHeight: after.height,
                    glyphCenter: classify(svg.left + svg.width / 2, svg.top + svg.height / 2),
                    left20: classify(svg.left + svg.width / 2 - 20, svg.top + svg.height / 2),
                    right20: classify(svg.left + svg.width / 2 + 20, svg.top + svg.height / 2),
                    removeBoxWidth: r.width,
                };
            }
            """);

        Assert.IsTrue(probe.PointerCoarse, "this spec is the coarse-pointer (touch) contract");
        Assert.AreEqual("44px", probe.AfterWidth, "the ::after hit overlay is --tm-touch-target wide");
        Assert.AreEqual("44px", probe.AfterHeight, "the ::after hit overlay is --tm-touch-target tall");
        Assert.AreEqual("remove", probe.GlyphCenter, "glyph centre hits the remove button");
        Assert.AreEqual("remove", probe.Left20, "20 px left of the glyph still hits the remove button");
        Assert.AreEqual("remove", probe.Right20, "20 px right of the glyph still hits the remove button");
        Assert.IsTrue(probe.RemoveBoxWidth < 30,
            $"the remove BUTTON stays glyph-sized; only the ::after overlay reaches 44 px (got {probe.RemoveBoxWidth})");
    }

    [TestMethod]
    public async Task Chip_RemoveHitArea_DarkTheme_HitAreaAndGlyphIntact()
    {
        var page = await OpenAsync();

        var light = await ReadChipProbeAsync(page);
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null", null, new() { Timeout = 10_000 });
        var dark = await ReadChipProbeAsync(page);

        Assert.AreNotEqual(light.Color, dark.Color,
            "the chip ink must follow the theme (the dark chip paints the dark token)");
        Assert.AreEqual("remove", dark.GlyphCenter, "dark: glyph centre hits the remove button");
        Assert.AreEqual("remove", dark.Left20, "dark: 20 px left of the glyph still hits the remove button");
        Assert.AreEqual("remove", dark.Right20, "dark: 20 px right of the glyph still hits the remove button");
        Assert.AreEqual("44px", dark.AfterWidth, "dark: the hit overlay is still --tm-touch-target wide");
    }

    [TestMethod]
    public async Task Chip_RemoveHitArea_ForcedColors_GlyphVisible_AfterPaintsNothingOpaque()
    {
        var page = await OpenAsync();
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        await ReloadAppReadyAsync(page);
        await page.GetByTestId("data-display-chip-hit").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<ForcedColorsProbe>(
            """
            () => {
                const chip = document.querySelector('[data-testid="chip-hit-opt-in"]');
                chip.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
                const remove = chip.querySelector('.tm-chip__remove');
                const after = getComputedStyle(remove, '::after');
                const svg = remove.querySelector('svg').getBoundingClientRect();
                const glyph = document.elementFromPoint(svg.left + svg.width / 2, svg.top + svg.height / 2);
                return {
                    glyphHitsRemove: !!(glyph && glyph.closest('.tm-chip__remove')),
                    glyphVisible: svg.width > 0 && svg.height > 0,
                    afterBackground: after.backgroundColor,
                    afterBorderWidth: after.borderWidth,
                    afterBoxShadow: after.boxShadow,
                };
            }
            """);

        Assert.IsTrue(probe.GlyphVisible, "forced-colors: the × glyph keeps a measurable box");
        Assert.IsTrue(probe.GlyphHitsRemove, "forced-colors: the glyph centre still hits the remove button");
        Assert.IsTrue(probe.AfterBackground.EndsWith(", 0)", StringComparison.Ordinal),
            $"forced-colors: the ::after overlay must stay fully transparent (paint nothing), got {probe.AfterBackground}");
        Assert.AreEqual("0px", probe.AfterBorderWidth, "forced-colors: the ::after must not draw a border");
        Assert.AreEqual("none", probe.AfterBoxShadow, "forced-colors: the ::after must not draw a shadow");
    }

    [TestMethod]
    public async Task Chip_RemoveHitArea_FocusVisibleRingWrapsTheGlyph_NotThe44PxOverlay()
    {
        var page = await OpenAsync();
        await page.GetByTestId("chip-hit-opt-in").ScrollIntoViewIfNeededAsync();

        // Real keyboard Tab sets Chromium's keyboard-modality flag; the subsequent focus() then
        // matches :focus-visible (a bare JS focus would not).
        await page.Keyboard.PressAsync("Tab");
        await page.EvaluateAsync(
            """
            () => {
                const remove = document.querySelector('[data-testid="chip-hit-opt-in"] .tm-chip__remove');
                remove.focus();
                window.__tmChipRemove = remove;
            }
            """);

        var ring = await page.EvaluateAsync<FocusRingProbe>(
            """
            () => {
                const remove = window.__tmChipRemove;
                const s = getComputedStyle(remove);
                const r = remove.getBoundingClientRect();
                return {
                    focusVisible: remove.matches(':focus-visible'),
                    outlineStyle: s.outlineStyle,
                    outlineWidth: s.outlineWidth,
                    outlineColor: s.outlineColor,
                    buttonWidth: r.width,
                    buttonHeight: r.height,
                };
            }
            """);

        Assert.IsTrue(ring.FocusVisible, "the remove button must hold :focus-visible after keyboard focus");
        Assert.AreNotEqual("none", ring.OutlineStyle, "a keyboard focus paints a ring");
        Assert.AreNotEqual("0px", ring.OutlineWidth, "the ring has a measurable width");
        Assert.IsTrue(ring.ButtonWidth < 30 && ring.ButtonHeight < 30,
            "the ring wraps the glyph-sized button — never the 44 px ::after hit overlay "
          + $"(button {ring.ButtonWidth}×{ring.ButtonHeight})");
    }

    [TestMethod]
    public async Task Chip_Clickable_BodyClickFiresOnClick_GlyphHitFiresOnRemove()
    {
        var page = await OpenAsync();
        await page.GetByTestId("chip-hit-clickable").ScrollIntoViewIfNeededAsync();

        // The clickable chip's ::after anchors at the remove button's inline-START and reaches
        // 44 px toward inline-end: the LABEL stays the body's territory, the button and its
        // trailing reach fire OnRemove. Geometry first (elementFromPoint), then real clicks.
        var hits = await page.EvaluateAsync<string[]>(
            """
            () => {
                const chip = document.querySelector('[data-testid="chip-hit-clickable"]');
                const remove = chip.querySelector('.tm-chip__remove');
                const svg = remove.querySelector('svg').getBoundingClientRect();
                const classify = (x, y) => {
                    const el = document.elementFromPoint(x, y);
                    if (el && el.closest('.tm-chip__remove')) return 'remove';
                    if (el && el.closest('[data-testid="chip-hit-clickable"]')) return 'body';
                    return el ? el.tagName : 'null';
                };
                const cx = svg.left + svg.width / 2;
                const cy = svg.top + svg.height / 2;
                return [classify(cx - 20, cy), classify(cx, cy), classify(cx + 20, cy)];
            }
            """);
        Assert.AreEqual("body", hits[0],
            "20 px left of the glyph (the label side) must stay the chip body's click target — the overlay never covers the label");
        Assert.AreEqual("remove", hits[1], "the glyph centre fires OnRemove");
        Assert.AreEqual("remove", hits[2], "20 px toward inline-end still fires OnRemove");

        // 1. Clicking the chip BODY fires OnClick (and nothing else).
        await page.GetByTestId("chip-hit-clickable").Locator(".tm-chip__label").ClickAsync();
        var clickedToast = page.Locator(".tm-toast-message").Filter(new() { HasText = "Chip clicked" });
        await clickedToast.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await Assertions.Expect(page.GetByTestId("chip-hit-clickable")).ToBeVisibleAsync();

        // 2. Clicking within the 44 px hit reach next to the glyph fires OnRemove
        //    (@onclick:stopPropagation keeps the chip body handler out of it).
        var point = await page.EvaluateAsync<double[]>(
            """
            () => {
                const remove = document.querySelector('[data-testid="chip-hit-clickable"] .tm-chip__remove');
                const svg = remove.querySelector('svg').getBoundingClientRect();
                return [svg.left + svg.width / 2 + 20, svg.top + svg.height / 2];
            }
            """);
        await page.Mouse.ClickAsync((float)point[0], (float)point[1]);
        var removedToast = page.Locator(".tm-toast-message").Filter(new() { HasText = "Chip removed" });
        await removedToast.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await Assertions.Expect(page.GetByTestId("chip-hit-clickable")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 15_000 });
    }

    private static async Task<ChipThemeProbe> ReadChipProbeAsync(IPage page)
    {
        await page.GetByTestId("chip-hit-opt-in").ScrollIntoViewIfNeededAsync();
        return await page.EvaluateAsync<ChipThemeProbe>(
            """
            () => {
                const chip = document.querySelector('[data-testid="chip-hit-opt-in"]');
                const remove = chip.querySelector('.tm-chip__remove');
                const after = getComputedStyle(remove, '::after');
                const svg = remove.querySelector('svg').getBoundingClientRect();
                const classify = (x, y) => {
                    const el = document.elementFromPoint(x, y);
                    return el && el.closest('.tm-chip__remove') ? 'remove' : 'other';
                };
                return {
                    color: getComputedStyle(chip).color,
                    afterWidth: after.width,
                    glyphCenter: classify(svg.left + svg.width / 2, svg.top + svg.height / 2),
                    left20: classify(svg.left + svg.width / 2 - 20, svg.top + svg.height / 2),
                    right20: classify(svg.left + svg.width / 2 + 20, svg.top + svg.height / 2),
                };
            }
            """);
    }

    private sealed class ChipHitProbe
    {
        public bool PointerCoarse { get; set; }
        public string AfterWidth { get; set; } = "";
        public string AfterHeight { get; set; } = "";
        public string GlyphCenter { get; set; } = "";
        public string Left20 { get; set; } = "";
        public string Right20 { get; set; } = "";
        public double RemoveBoxWidth { get; set; }
    }

    private sealed class ChipThemeProbe
    {
        public string Color { get; set; } = "";
        public string AfterWidth { get; set; } = "";
        public string GlyphCenter { get; set; } = "";
        public string Left20 { get; set; } = "";
        public string Right20 { get; set; } = "";
    }

    private sealed class ForcedColorsProbe
    {
        public bool GlyphVisible { get; set; }
        public bool GlyphHitsRemove { get; set; }
        public string AfterBackground { get; set; } = "";
        public string AfterBorderWidth { get; set; } = "";
        public string AfterBoxShadow { get; set; } = "";
    }

    private sealed class FocusRingProbe
    {
        public bool FocusVisible { get; set; }
        public string OutlineStyle { get; set; } = "";
        public string OutlineWidth { get; set; } = "";
        public string OutlineColor { get; set; } = "";
        public double ButtonWidth { get; set; }
        public double ButtonHeight { get; set; }
    }
}
