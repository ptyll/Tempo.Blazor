using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 26: screenshots for the UX review - the legacy WYSIWYG stylesheet cleanup (the same scenes captured before and after the rules were
/// deleted, <c>TM_P26_LABEL=before|after</c>), the review cards with three authors, the phase-18 capture nits (the editor header below the demo top bar, the
/// tooltip of a disabled command, a deterministic caret), the header / footer edit region menus and the table / cell alignment radio groups in light, dark and forced
/// colors. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-26/</c>. The behaviour is
/// asserted in <see cref="DocumentEditorRedesignPhase26E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase26CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";
    private const string TableDocumentId = "phase-14-canvas-tables";
    private const string ImageDocumentId = "phase-15-canvas-images";
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-26");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The same scenes before and after the legacy WYSIWYG rules were deleted from _document-editor.css (TM_P26_LABEL=before|after): no visual difference is the acceptance")]
    public async Task CaptureLegacyCssCleanup()
    {
        var label = Environment.GetEnvironmentVariable("TM_P26_LABEL") is { Length: > 0 } value ? value : "after";
        foreach (var (dark, theme) in Themes)
        {
            // the default document with the ribbon, the canvas and the page chrome
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false, dark);
            await ShotAsync(page, $"css-{label}-contract-1440-{theme}.png");
            await page.Context.CloseAsync();

            // review markers, the comments and revisions rail and the inspector's revisions tab
            page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await OpenInspectorTabAsync(page, "revisions");
            await page.WaitForTimeoutAsync(500);
            await ShotAsync(page, $"css-{label}-revisions-1600-{theme}.png");
            await page.Context.CloseAsync();

            // a table cell with the caret in it (table chrome, selection) and the Table inspector
            page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={TableDocumentId}&showToolbar=true&preferLocalDraft=false&pageFit=off", 1600, 900, false, dark);
            await ClickTextAsync(page, "Rendered");
            await page.WaitForTimeoutAsync(600);
            await ShotAsync(page, $"css-{label}-table-1600-{theme}.png");
            await page.Context.CloseAsync();

            // an image selected (object chrome, the mini toolbar)
            page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 1440, 900, false, dark);
            await page.EvaluateAsync("() => document.querySelector('[data-canvas-object][data-object-id]')?.scrollIntoView({ block: 'center', behavior: 'instant' })");
            await page.WaitForTimeoutAsync(500);
            var image = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => { const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + Math.min(r.height, 200) / 2 }; }
                """);
            await page.Mouse.ClickAsync((float)image.GetProperty("x").GetDouble(), (float)image.GetProperty("y").GetDouble());
            await page.WaitForTimeoutAsync(900);
            await ShotAsync(page, $"css-{label}-image-1440-{theme}.png", scrollEditorIntoView: false);
            await page.Context.CloseAsync();
        }

        // the phone layout of the revisions document
        var phone = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 390, 844, true, false);
        await ShotAsync(phone, $"css-{label}-revisions-390-light.png");
        await phone.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The review cards of the revisions document with three authors: each author's avatar has its own colour (TmAvatar ColorKey), light and dark")]
    public async Task CaptureReviewCardAvatars()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await OpenInspectorTabAsync(page, "revisions");
            await Assertions.Expect(page.Locator("[data-testid='document-side-panel'] .tm-document-review-card").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(600);
            var panel = page.GetByTestId("document-side-panel");
            await panel.ScrollIntoViewIfNeededAsync();
            await panel.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"review-cards-three-authors-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Phase-18 capture nits: the editor header BELOW the demo top bar (not ghosted through it), the disabled command with its reason, a steady caret in the centred table cell")]
    public async Task CapturePhase18Nits()
    {
        // The comparison is built once (the demo keeps the versions for the host run) and shot in both themes on the same page.
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1600, 900, false, false);
        await DocumentEditorRedesignPhase7E2ETests.CreateTwoVersionsAsync(page);
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Draft").GetByTestId("document-version-diff-base").ClickAsync();
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Final").GetByTestId("document-version-diff-compare").ClickAsync();
        await page.GetByTestId("document-version-show-diff").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        foreach (var (dark, theme) in Themes)
        {
            await SetDemoDarkAsync(page, dark);
            var ruler = page.GetByTestId("document-toggle-ruler");
            await ruler.ScrollIntoViewIfNeededAsync();
            // Phase 29: the reason is the described tooltip of an aria-disabled stop (no native title any more); it is shown beside the button as before so the scene keeps its shape.
            var reason = (await ruler.Locator(".tm-toolbar-btn-reason").TextContentAsync() ?? string.Empty).Trim();
            await page.EvaluateAsync("""
                title => {
                    const button = document.querySelector('[data-testid="document-toggle-ruler"]');
                    const rect = button.getBoundingClientRect();
                    const note = document.createElement('div');
                    note.setAttribute('data-p26-title-note', 'true');
                    note.textContent = 'reason="' + title + '" (aria-disabled: ' + button.getAttribute('aria-disabled') + ')';
                    note.style.cssText = 'position:fixed;z-index:99999;padding:4px 8px;border:1px solid CanvasText;background:Canvas;color:CanvasText;font:12px sans-serif;left:' + rect.left + 'px;top:' + (rect.bottom + 6) + 'px';
                    document.body.appendChild(note);
                }
                """, reason);
            await ShotAsync(page, $"header-below-top-bar-disabled-reason-{theme}.png");
            await page.EvaluateAsync("() => document.querySelector('[data-p26-title-note]')?.remove()");
        }

        await page.Context.CloseAsync();

        foreach (var (dark, theme) in Themes)
        {
            // reduced motion: the caret does not blink, so the capture has the same phase on every run
            page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={TableDocumentId}&showToolbar=true&preferLocalDraft=false&pageFit=off", 1440, 1000, false, dark);
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-table-cell][data-cell-id=\"canvas-table-phase14-c-state\"]')", 30_000);
            await ClickTextAsync(page, "Rendered");
            await page.Keyboard.PressAsync("End");
            await page.WaitForTimeoutAsync(500);
            await ShotAsync(page, $"table-centered-cell-steady-caret-{theme}.png", scrollEditorIntoView: false);
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The header and footer edit region menus (Insert field, Presets) at 1440 and 390, light and dark")]
    public async Task CaptureHeaderFooterMenus()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("390", 390, 844, true) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId=phase-16-canvas-headers-footers-notes&showToolbar=true&preferLocalDraft=false", width, height, touch, dark);
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-header-footer-region]')", 60_000);
                var point = await page.EvaluateAsync<double[]>("""
                    () => {
                        const node = document.querySelector('[data-canvas-header-footer-region][data-region="Header"]');
                        node.scrollIntoView({ block: 'center' });
                        const rect = node.getBoundingClientRect();
                        return [rect.x + rect.width / 2, rect.y + rect.height / 2];
                    }
                    """);
                await page.Mouse.DblClickAsync((float)point[0], (float)point[1]);
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-header-footer-editing') === 'true'", 10_000);
                await Assertions.Expect(page.GetByTestId("document-ribbon-tab-header-footer")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.GetByTestId("document-ribbon-tab-header-footer").ClickAsync();
                await page.WaitForTimeoutAsync(400);

                await ClickHeaderFooterMenuAsync(page, "document-header-footer-insert-field-menu", "Insert field");
                await Assertions.Expect(page.GetByTestId("document-header-footer-field-menu").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await ShotAsync(page, $"header-footer-fields-{name}-{theme}.png", scrollEditorIntoView: false);
                await page.Keyboard.PressAsync("Escape");
                await page.WaitForTimeoutAsync(250);

                await ClickHeaderFooterMenuAsync(page, "document-header-footer-preset-menu", "Presets");
                await Assertions.Expect(page.GetByTestId("document-header-footer-presets-menu").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await ShotAsync(page, $"header-footer-presets-{name}-{theme}.png", scrollEditorIntoView: false);
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The table alignment and the cell vertical alignment as radio groups: the checked segment is visible in light, dark and forced colors, with and without keyboard focus")]
    public async Task CaptureAlignmentRadioGroups()
    {
        foreach (var (mode, dark, forced) in new[] { ("light", false, false), ("dark", true, false), ("forced-colors", false, true) })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false, dark, forced);
            await OpenTableInspectorAsync(page);
            var panel = page.GetByTestId("document-table-selection-properties-panel");
            await panel.ScrollIntoViewIfNeededAsync();
            await page.WaitForTimeoutAsync(400);
            await panel.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"alignment-radiogroup-{mode}.png"), Type = ScreenshotType.Png });

            // a keyboard user: the focus ring on the FIRST segment (it used to be clipped by the tray), then an arrow moves both the focus and the checked state
            await page.Keyboard.PressAsync("Shift");
            await page.GetByTestId("document-table-properties-align-left").FocusAsync();
            await page.WaitForTimeoutAsync(300);
            await panel.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"alignment-radiogroup-{mode}-focus-first.png"), Type = ScreenshotType.Png });
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(400);
            await panel.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"alignment-radiogroup-{mode}-keyboard.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    internal static async Task OpenTableInspectorAsync(IPage page)
    {
        // the table sits on a later page: wheel-scroll the canvas until the cell exists and is on screen
        var cell = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-table-cell][data-cell-id='contract-pricing-table-r1-item']");
        await page.Mouse.ClickAsync((float)cell.X, (float)cell.Y);
        if (await page.GetByTestId("document-side-panel").CountAsync() == 0)
        {
            await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
        }

        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToHaveAttributeAsync("data-context", "table", new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-table-properties-panel")).ToBeVisibleAsync();
    }

    private static async Task ClickHeaderFooterMenuAsync(IPage page, string testId, string menuLabel)
    {
        var button = page.GetByTestId(testId);
        if (await button.CountAsync() > 0 && await button.First.IsVisibleAsync())
        {
            await button.First.ScrollIntoViewIfNeededAsync();
            await button.First.ClickAsync();
            await page.WaitForTimeoutAsync(200);
            return;
        }

        await ClickPopupItemAsync(page, testId, menuLabel);
    }

    private static async Task SetDemoDarkAsync(IPage page, bool dark)
    {
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
        }

        await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        await page.WaitForTimeoutAsync(450);
    }

    private async Task<IPage> OpenAsync(string url, int width, int height, bool touch, bool dark, bool forcedColors = false)
    {
        var options = ContextOptions(width, height, touch);
        // a steady caret and no running transition: the same pixels on every run, which is what a before / after comparison needs
        options.ReducedMotion = ReducedMotion.Reduce;
        if (forcedColors)
        {
            options.ForcedColors = ForcedColors.Active;
        }

        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }

    private static async Task ClickTextAsync(IPage page, string text)
    {
        var point = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            text => {
                const r = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => n.getAttribute('data-canvas-text') === text).getBoundingClientRect();
                return { x: (r.left + r.right) / 2, y: (r.top + r.bottom) / 2 };
            }
            """, text);
        await page.Mouse.ClickAsync((float)point.GetProperty("x").GetDouble(), (float)point.GetProperty("y").GetDouble());
    }

    // The editor below the demo's own top bar (its header is not ghosted through the translucent bar), the saved stamp masked (it is a clock).
    private static async Task ShotAsync(IPage page, string fileName, bool scrollEditorIntoView = true)
    {
        if (scrollEditorIntoView)
        {
            await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
            await page.WaitForTimeoutAsync(500);
        }

        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, fileName),
            Type = ScreenshotType.Png,
            FullPage = false,
            Mask = [page.Locator(".tm-document-saved-stamp, [data-testid$='saved-stamp'], [data-testid$='save-stamp']")],
        });
    }
}
