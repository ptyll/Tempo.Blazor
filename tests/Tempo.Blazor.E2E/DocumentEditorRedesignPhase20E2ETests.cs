using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 20 (the phase 18 nits and the library polish): the Page width ribbon icon is not the status bar's Fullscreen glyph, the image
/// card never lands on the image when there is room beside it, "Page X of Y" names the page the reader looks at while the caret stays elsewhere, and the phone's
/// zoom pill shows the current zoom as its pressed entry. The diff punctuation and the plural counts are asserted in bUnit
/// (<c>DocumentTextDiffHelperTests</c>, <c>TmDocumentDiffViewerTests</c>, <c>TmDocumentEditorPluralCountsTests</c>).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase20E2ETests : WasmTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string LongDocumentId = "phase-22-canvas-performance";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The ribbon Page width button and the status bar Fullscreen button draw different glyphs (they used to be the same four-arrow icon)")]
    public async Task PageWidthIcon_DiffersFromTheFullscreenIcon()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 900, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, FlowingDocumentEditorUrl(BaseUrl), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-ribbon-tab-view\"]') && document.querySelector('[data-testid=\"document-status-fullscreen\"]')", 60_000);
        await page.GetByTestId("document-ribbon-tab-view").ClickAsync();
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-zoom-page-width\"] svg')", 15_000);

        var glyphs = await page.EvaluateAsync<JsonElement>("""
            () => ({
                pageWidth: document.querySelector('[data-testid="document-zoom-page-width"] svg').innerHTML,
                fullscreen: document.querySelector('[data-testid="document-status-fullscreen"] svg').innerHTML,
            })
            """);
        var pageWidth = glyphs.GetProperty("pageWidth").GetString();
        var fullscreen = glyphs.GetProperty("fullscreen").GetString();
        Assert.AreNotEqual(fullscreen, pageWidth, "Page width and Fullscreen are told apart by their glyph");
        StringAssert.Contains(pageWidth, "points=\"18 8 22 12 18 16\"", "Page width is the double-headed horizontal arrow");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("An image just under the ribbon with its Image inspector open: the card is its first row only (no wrap group, no More), never lies on the image and stays inside the window - on a wide and a narrow frame")]
    public async Task ImageCard_BesideTheOpenInspector_IsTheFirstRowOnly_AndNeverOnTheImage()
    {
        foreach (var width in new[] { 1920, 1440 })
        {
            var context = await CreateContextAsync(ContextOptions(width, 760, false));
            var page = await context.NewPageAsync();
            await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", WaitUntilState.DOMContentLoaded);
            await WaitForPredicateAsync(page, """
                () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                    && document.querySelector('[data-canvas-object][data-object-id]')
                """, 60_000);
            await page.WaitForTimeoutAsync(600);
            await page.EvaluateAsync("""
                () => {
                    const image = document.querySelector('[data-canvas-object][data-object-id]');
                    const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                    window.scrollBy(0, image.getBoundingClientRect().top - (ribbon.bottom + 60));
                }
                """);
            await page.WaitForTimeoutAsync(500);
            var center = await page.EvaluateAsync<JsonElement>("""
                () => {
                    const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect();
                    return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
                }
                """);
            await page.Mouse.ClickAsync((float)center.GetProperty("x").GetDouble(), (float)center.GetProperty("y").GetDouble());
            // the deliberate selection opens the Image inspector; give the card's report time to land
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 15_000);
            await page.WaitForTimeoutAsync(900);

            var probe = await page.EvaluateAsync<JsonElement>("""
                () => {
                    const card = document.querySelector('[data-testid="document-mini-toolbar"][data-mini-toolbar-mode="object"]');
                    if (!card) return { present: false };
                    const c = card.getBoundingClientRect();
                    const panel = card.querySelector('[data-testid="document-image-wrap-panel"]');
                    const i = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect();
                    const overlap = Math.max(0, Math.min(c.right, i.right) - Math.max(c.left, i.left)) * Math.max(0, Math.min(c.bottom, i.bottom) - Math.max(c.top, i.top));
                    return {
                        present: true, placement: card.getAttribute('data-placement'), overlap, cardBottom: c.bottom, cardHeight: c.height, innerHeight: window.innerHeight,
                        actionsOnly: panel?.getAttribute('data-actions-only') || '',
                        wrapButtons: card.querySelectorAll('[data-wrap-mode]').length,
                        moreButtons: card.querySelectorAll('[data-testid="document-image-more-options"]').length,
                    };
                }
                """);
            Assert.IsTrue(probe.GetProperty("present").GetBoolean(), $"{width}: the card is shown (its first row), it does not vanish: {probe}");
            var placement = probe.GetProperty("placement").GetString();
            Assert.IsTrue(placement is "below" or "above" or "side" or "overlap", $"{width}: {probe}");
            Assert.AreEqual("true", probe.GetProperty("actionsOnly").GetString(), $"{width}: the inspector is open, so the card is the first row only: {probe}");
            Assert.AreEqual(0, probe.GetProperty("wrapButtons").GetInt32(), $"{width}: no wrap group (the inspector's Text wrapping section has it): {probe}");
            Assert.AreEqual(0, probe.GetProperty("moreButtons").GetInt32(), $"{width}: no More image options: {probe}");
            Assert.AreEqual(0, probe.GetProperty("overlap").GetDouble(), 0.5, $"{width}: the card does not cover the image ({placement}): {probe}");
            Assert.IsTrue(probe.GetProperty("cardBottom").GetDouble() <= probe.GetProperty("innerHeight").GetDouble() + 0.5, $"{width}: inside the window: {probe}");
            Assert.IsTrue(probe.GetProperty("cardHeight").GetDouble() < 140, $"{width}: one row of actions is a short card: {probe}");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("'Page X of Y' follows the page in view: the caret stays on page 1 while the reader scrolled to page 10")]
    public async Task StatusBarPage_FollowsTheView_WhileTheCaretStaysOnPageOne()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 900, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-canvas-text-rect]')
            """, 60_000);
        await page.WaitForTimeoutAsync(500);

        // the caret goes into the first text of page 1 ...
        var firstText = await page.EvaluateAsync<JsonElement>("""
            () => { const r = document.querySelector('[data-canvas-text-rect]').getBoundingClientRect(); return { x: r.left + 6, y: r.top + r.height / 2 }; }
            """);
        await page.Mouse.ClickAsync((float)firstText.GetProperty("x").GetDouble(), (float)firstText.GetProperty("y").GetDouble());
        await page.WaitForTimeoutAsync(300);

        // ... and the reader scrolls to page 10 without touching it
        await page.EvaluateAsync("""
            () => {
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                const first = document.querySelector('[data-testid="document-canvas-page"][data-page-index="0"]');
                region.scrollTop = 9 * (first.getBoundingClientRect().height + 24);
            }
            """);
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-testid=\"document-status-page-count\"]').getAttribute('data-current-page') === '10'",
            null,
            new PageWaitForFunctionOptions { Timeout = 15_000 });
        Assert.AreEqual("10", await page.GetByTestId("document-status-page-count").GetAttributeAsync("data-current-page"), "the number is the page in view, not the caret's page 1");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The phone's zoom pill marks the current zoom: Fit page at load, Fit text column after the reader chose it")]
    public async Task Phone_ZoomPill_MarksTheCurrentZoom()
    {
        var context = await CreateContextAsync(ContextOptions(390, 844, true));
        var page = await context.NewPageAsync();
        // phoneReading=fitpage (phase 31): the pill is checked over the scaled A4 page; the reflow default is asserted in DocumentEditorRedesignPhase31E2ETests.
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}&phoneReading=fitpage", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-zoom-pill-button"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(800);

        await page.GetByTestId("document-zoom-pill-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual("menu", await page.Locator(".tm-document-zoom-pill__menu").GetAttributeAsync("role"), "the menu is an APG menu");
        Assert.AreEqual("menuitemradio", await page.GetByTestId("document-zoom-pill-fit-text").GetAttributeAsync("role"));
        Assert.AreEqual("true", await page.GetByTestId("document-zoom-pill-fit-page").GetAttributeAsync("aria-checked"), "the fitted page is the Fit page entry");
        Assert.AreEqual("false", await page.GetByTestId("document-zoom-pill-fit-text").GetAttributeAsync("aria-checked"));
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-page").Locator(".tm-document-zoom-pill__check")).ToHaveCountAsync(1);

        await page.GetByTestId("document-zoom-pill-fit-text").ClickAsync();
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-zoom-pill-menu\"]') === null", 10_000);
        await page.WaitForTimeoutAsync(900);
        await page.GetByTestId("document-zoom-pill-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-zoom-pill-fit-text\"]')?.getAttribute('aria-checked') === 'true'", 10_000);
        Assert.AreEqual("false", await page.GetByTestId("document-zoom-pill-fit-page").GetAttributeAsync("aria-checked"), "the automatic fit let go");
        await page.Context.CloseAsync();
    }
}
