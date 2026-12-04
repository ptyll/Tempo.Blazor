using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 36 (decision <c>WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST</c>): the wireframe editor's page
/// bar (the tablist plus the Add / Duplicate / Close page actions after it) with two pages, the keyboard focus ring on a tab,
/// at a desktop (1440) and a tablet (1024) container in light and dark. The Format Cells Font tab is captured by
/// <c>SpreadsheetE2ETests.Phase4h_FormatCellsDialog_Tabs_AnnounceTheStringState_InBothStates</c> into the same folder.
/// Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-36/</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase36CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string Editor = "[data-testid='wf-demo-custom'] .tm-wd-editor";
    private const string PageBar = "[data-testid='wf-demo-custom'] .tm-wd-editor__page-bar";

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                DocumentEditorRedesignE2EHelpers.FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-36");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestMethod]
    [Description("The wireframe page bar with two pages (and a focused tab), desktop and tablet, light and dark")]
    public async Task CapturePageTabs()
    {
        foreach (var (name, width, expectedLayout) in new[] { ("1440", 1440, "desktop"), ("1024", 1024, "tablet") })
        {
            var page = await OpenAppPageAsync(
                $"{BaseUrl}/wireframe-editor",
                new BrowserNewContextOptions
                {
                    ViewportSize = new ViewportSize { Width = width, Height = 1000 },
                    Locale = "en-US",
                    IgnoreHTTPSErrors = true,
                },
                context => context.AddInitScriptAsync(
                    "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';"));
            await page.Locator(Editor).First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached, Timeout = 30000 });
            // The demo sidebar and the page margin shrink the editor's own container below 768 at a 1024 viewport (a phone layout with
            // no page tabs): hide the shell sidebar so the editor measures as the tablet container it is captured as.
            await page.AddStyleTagAsync(new PageAddStyleTagOptions
            {
                Content = "[data-demo-shell='main'] > .sticky { position: static !important; }"
                    + (width <= 1024
                        ? " [data-demo-shell='sidebar'] { display: none !important; }"
                          + " [data-demo-shell='main'] { margin-left: 0 !important; width: 100vw !important; max-width: 100vw !important; }"
                          + " [data-demo-shell='page-body'], .max-w-7xl, .demo-page, .demo-section { max-width: 100vw !important; }"
                        : string.Empty),
            });
            await page.EvaluateAsync("() => window.dispatchEvent(new Event('resize'))");
            await page.Locator(PageBar).WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });

            var editor = page.Locator(Editor);
            Assert.AreEqual(expectedLayout, await editor.GetAttributeAsync("data-editor-layout"),
                $"the {name} px capture must show the {expectedLayout} layout of the editor");

            var tabs = editor.Locator(".tm-wd-editor__page-tab");
            await editor.Locator(".tm-wd-editor__page-tab-add").ScrollIntoViewIfNeededAsync();
            await editor.Locator(".tm-wd-editor__page-tab-add").ClickAsync();
            await Assertions.Expect(tabs).ToHaveCountAsync(2);
            await tabs.Nth(0).ClickAsync();
            // Keyboard focus ring: ArrowRight moves the focus to the second tab (and selects it), ArrowLeft back.
            await page.Keyboard.PressAsync("ArrowRight");
            await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();

            foreach (var theme in new[] { "light", "dark" })
            {
                await EnsureDemoThemeAsync(page, theme);
                await WaitForLayoutToSettleAsync(page, PageBar);
                await WaitForAnimationsToFinishAsync(page, PageBar);
                await page.Locator(PageBar).ScrollIntoViewIfNeededAsync();
                // No hover wash from a resting pointer on a tab or an action in the capture.
                await page.Mouse.MoveAsync(0, 0);
                await page.Locator(PageBar).ScreenshotAsync(new LocatorScreenshotOptions
                {
                    Path = Path.Combine(OutputDirectory, $"page-tabs-{name}-{theme}.png"),
                    Type = ScreenshotType.Png,
                });
            }

            // The rename state (F2): the named input beside the tablist, its text selected.
            await tabs.Nth(1).FocusAsync();
            await page.Keyboard.PressAsync("F2");
            await Assertions.Expect(editor.Locator(".tm-wd-editor__page-tab-input")).ToBeFocusedAsync();
            foreach (var theme in new[] { "light", "dark" })
            {
                await EnsureDemoThemeAsync(page, theme);
                await WaitForLayoutToSettleAsync(page, PageBar);
                await page.Mouse.MoveAsync(0, 0);
                await page.Locator(PageBar).ScreenshotAsync(new LocatorScreenshotOptions
                {
                    Path = Path.Combine(OutputDirectory, $"page-tabs-renaming-{name}-{theme}.png"),
                    Type = ScreenshotType.Png,
                });
            }

            await page.Context.CloseAsync();
        }
    }
}
