using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 35 (decision <c>SIGNING-LOCKED-FIELDS-READONLY</c>): the signing field editor panel,
/// locked (lock note, readonly text editors) and unlocked, at 1440 in light and dark and at 390 (a phone; the sticky
/// demo top bar is made static and the layout is awaited to settle).
/// Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-35/</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase35CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string LockedCard = "[data-testid='field-editor-readonly-card']";
    private const string EditableCard = "[data-testid='field-editor-panel']";

    private static readonly (string Name, int Width, int Height, bool Touch)[] Viewports =
    [
        ("1440", 1440, 1100, false),
        ("390", 390, 844, true),
    ];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                DocumentEditorRedesignE2EHelpers.FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-35");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestMethod]
    [Description("The field editor panel locked and unlocked, light and dark, at 1440 and 390")]
    public async Task CaptureFieldEditorLockedAndUnlocked()
    {
        foreach (var (name, width, height, touch) in Viewports)
        {
            var page = await OpenAppPageAsync(
                $"{BaseUrl}/signing-components",
                new BrowserNewContextOptions
                {
                    ViewportSize = new ViewportSize { Width = width, Height = height },
                    Locale = "en-US",
                    IgnoreHTTPSErrors = true,
                    HasTouch = touch,
                    IsMobile = touch,
                },
                context => context.AddInitScriptAsync(
                    "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';"));
            await page.Locator(LockedCard).WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });

            // The demo's top bars would cover the top of an element screenshot taller than the viewport (Chromium
            // stitches it from scrolled slices): the desktop breadcrumb bar is sticky, the phone bar is fixed.
            // Make both static (they scroll away with the page) for every capture.
            await page.AddStyleTagAsync(new PageAddStyleTagOptions
            {
                Content = "[data-demo-shell='main'] > .sticky, .demo-shell > .fixed { position: static !important; }",
            });

            foreach (var theme in new[] { "light", "dark" })
            {
                await EnsureDemoThemeAsync(page, theme);
                foreach (var (state, selector) in new[] { ("unlocked", EditableCard), ("locked", LockedCard) })
                {
                    var target = page.Locator(selector).First;
                    await target.ScrollIntoViewIfNeededAsync();
                    await WaitForLayoutToSettleAsync(page, selector);
                    await WaitForAnimationsToFinishAsync(page, selector);
                    await WaitForLayoutToSettleAsync(page, selector);
                    // Content ABOVE the card (the demo page streams in) can still change the document height and
                    // move the card after its own box has settled: wait for the document to stop growing, then
                    // bring the card back into view and settle once more.
                    await WaitForDocumentHeightStableAsync(page);
                    await target.ScrollIntoViewIfNeededAsync();
                    await WaitForLayoutToSettleAsync(page, selector);
                    // A card taller than the viewport is cut and offset when Chromium stitches an element shot from
                    // scrolled slices, so the viewport is made tall enough for the whole card first (the width, which
                    // decides the layout, is unchanged) and the card is captured in one slice.
                    var tall = (int)Math.Ceiling(await target.EvaluateAsync<double>("e => e.getBoundingClientRect().height")) + 200;
                    await page.SetViewportSizeAsync(width, Math.Max(tall, 600));
                    await target.ScrollIntoViewIfNeededAsync();
                    await WaitForAnimationsToFinishAsync(page, selector);
                    await WaitForLayoutToSettleAsync(page, selector);
                    await WaitForDocumentHeightStableAsync(page);
                    await target.ScreenshotAsync(new LocatorScreenshotOptions
                    {
                        Path = Path.Combine(OutputDirectory, $"field-editor-{state}-{name}-{theme}.png"),
                        Type = ScreenshotType.Png,
                    });
                }
            }

            await page.Context.CloseAsync();
        }
    }

    private static Task WaitForDocumentHeightStableAsync(IPage page)
        => page.EvaluateAsync(
            """
            async () => {
                const deadline = performance.now() + 15000;
                let last = -1;
                let since = performance.now();
                while (performance.now() < deadline) {
                    await new Promise(resolve => setTimeout(resolve, 100));
                    const height = document.documentElement.scrollHeight;
                    if (height !== last) {
                        last = height;
                        since = performance.now();
                    } else if (performance.now() - since >= 1000) {
                        return;
                    }
                }
            }
            """);
}
