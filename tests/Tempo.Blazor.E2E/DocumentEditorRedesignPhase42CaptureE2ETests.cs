using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 42 (decision <c>WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST</c>, extended to the DiagramEditor): the
/// DiagramEditor page bar (the tablist plus the Add / Duplicate / Delete page actions after it) with two pages, the keyboard focus ring
/// on a tab and the rename state, at a desktop (1440), tablet (1024) and phone (390) container in light and dark. Gated by
/// <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-42/</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase42CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string PageBar = ".tm-diagram-editor__page-bar";
    private const string Tab = ".tm-diagram-editor__page-tab";

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                DocumentEditorRedesignE2EHelpers.FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-42");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestMethod]
    [Description("The DiagramEditor page bar with two pages (focused tab, then renaming), desktop / tablet / phone, light and dark")]
    public async Task CapturePageTabs()
    {
        foreach (var (name, width, touch) in new[] { ("1440", 1440, false), ("1024", 1024, false), ("390", 390, true) })
        {
            var page = await OpenAppPageAsync(
                $"{BaseUrl}/diagram-editor",
                new BrowserNewContextOptions
                {
                    ViewportSize = new ViewportSize { Width = width, Height = 1000 },
                    Locale = "en-US",
                    IgnoreHTTPSErrors = true,
                    HasTouch = touch,
                    IsMobile = touch,
                },
                context => context.AddInitScriptAsync(
                    "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';"));
            await page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "[data-demo-shell='main'] > .sticky { position: static !important; }" });
            await page.Locator(PageBar).First.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });

            var tabs = page.Locator(Tab);
            var add = page.Locator(".tm-diagram-editor__page-tab-add").First;
            await add.ScrollIntoViewIfNeededAsync();
            if (touch) await add.TapAsync(); else await add.ClickAsync();
            await Assertions.Expect(tabs).ToHaveCountAsync(2);
            if (touch) await tabs.Nth(0).TapAsync(); else await tabs.Nth(0).ClickAsync();
            // Keyboard focus ring (desktop / tablet): ArrowRight focuses the second tab and selects it.
            if (!touch)
            {
                await page.Keyboard.PressAsync("ArrowRight");
                await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
            }

            foreach (var theme in new[] { "light", "dark" })
            {
                await EnsureDemoThemeAsync(page, theme);
                await WaitForLayoutToSettleAsync(page, PageBar);
                await WaitForAnimationsToFinishAsync(page, PageBar);
                await page.Locator(PageBar).First.ScrollIntoViewIfNeededAsync();
                // No hover wash from a resting pointer on a tab or an action in the capture.
                await page.Mouse.MoveAsync(0, 0);
                await page.Locator(PageBar).First.ScreenshotAsync(new LocatorScreenshotOptions
                {
                    Path = Path.Combine(OutputDirectory, $"page-tabs-{name}-{theme}.png"),
                    Type = ScreenshotType.Png,
                });
            }

            // The rename state (F2 / double-click): the named input beside the tablist, its text selected.
            if (touch) await tabs.Nth(1).DblClickAsync(); else { await tabs.Nth(1).FocusAsync(); await page.Keyboard.PressAsync("F2"); }
            await Assertions.Expect(page.Locator(".tm-diagram-editor__page-tab-input")).ToBeVisibleAsync();
            foreach (var theme in new[] { "light", "dark" })
            {
                await EnsureDemoThemeAsync(page, theme);
                await WaitForLayoutToSettleAsync(page, PageBar);
                await page.Mouse.MoveAsync(0, 0);
                await page.Locator(PageBar).First.ScreenshotAsync(new LocatorScreenshotOptions
                {
                    Path = Path.Combine(OutputDirectory, $"page-tabs-renaming-{name}-{theme}.png"),
                    Type = ScreenshotType.Png,
                });
            }

            // Many pages (12): the tablist scrolls (thin scrollbar), the last tab is the focused one (End) and scrolled into view.
            if (name != "1440")
            {
                await page.Keyboard.PressAsync("Escape");
                for (var i = 0; i < 10; i++)
                {
                    if (touch) await add.TapAsync(); else await add.ClickAsync();
                }

                await Assertions.Expect(tabs).ToHaveCountAsync(12);
                if (!touch)
                {
                    await tabs.Nth(11).FocusAsync();
                    await page.Keyboard.PressAsync("Home");
                    await page.Keyboard.PressAsync("End");
                    await Assertions.Expect(tabs.Nth(11)).ToBeFocusedAsync();
                }

                foreach (var theme in new[] { "light", "dark" })
                {
                    await EnsureDemoThemeAsync(page, theme);
                    await WaitForLayoutToSettleAsync(page, PageBar);
                    await page.Locator(PageBar).First.ScrollIntoViewIfNeededAsync();
                    await page.Mouse.MoveAsync(0, 0);
                    await page.Locator(PageBar).First.ScreenshotAsync(new LocatorScreenshotOptions
                    {
                        Path = Path.Combine(OutputDirectory, $"page-tabs-many-{name}-{theme}.png"),
                        Type = ScreenshotType.Png,
                    });
                }
            }

            await page.Context.CloseAsync();
        }
    }
}
