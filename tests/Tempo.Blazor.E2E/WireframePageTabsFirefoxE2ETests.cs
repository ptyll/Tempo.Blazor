using Microsoft.Playwright;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Firefox leg of the Wireframe editor's page tabs (plan 146c7e1b, phase 48): the tabs are <c>draggable</c> buttons and a drag onto another tab reorders them (the HTML5 drag
/// is a pointer extra; Alt+Arrow is the keyboard alternative). Skipped where Playwright Firefox is not installed (<c>TM_E2E_REQUIRE_FIREFOX=true</c> fails it instead).
/// The Chromium behaviour of the same strip is covered by <c>WireframeEditorE2ETests</c> and the page-tabs structure tests.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class WireframePageTabsFirefoxE2ETests : WasmTestBase
{
    private const string WireframeEditorUrl = "/wireframe-editor";
    // the tab buttons carry data-testid="wd-page-tab-{pageId}" (the add button has no test id of its own: it is found by its class)
    private const string Tab = "[data-testid*='wd-page-tab-']";

    [TestMethod]
    [Description("Firefox leg (skipped where Firefox is not installed): dragging a page tab onto another reorders them (draggable buttons); Alt+Arrow is the keyboard alternative")]
    public async Task WireframeEditor_Firefox_PageTabDrag_Reorders()
    {
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await FirefoxAvailability.LaunchOrSkipAsync(playwright, new BrowserTypeLaunchOptions { Headless = true });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1600, Height = 1000 },
            IgnoreHTTPSErrors = true,
            Locale = "en-US",
        });
        try
        {
            var page = await context.NewPageAsync();
            // the layout resolves from the editor CONTAINER: drop the demo sidebar margin before the app boots
            await page.AddInitScriptAsync("document.addEventListener('DOMContentLoaded', () => { const s = document.createElement('style'); s.textContent = 'aside.fixed.inset-y-0.left-0.z-30 { display: none !important; } main { margin-left: 0 !important; width: 100vw !important; max-width: 100vw !important; }'; document.head.appendChild(s); });");
            await GotoAppReadyAsync(page, $"{BaseUrl}{WireframeEditorUrl}", WaitUntilState.DOMContentLoaded);

            // the "custom" demo section holds the editor that keeps the default PageNavigation=Tabs
            var editor = page.GetByTestId("wf-demo-custom").Locator(".tm-wd-editor");
            var tabs = editor.Locator(Tab);
            await tabs.First.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
            await tabs.First.ScrollIntoViewIfNeededAsync();
            var before = await tabs.CountAsync();
            await editor.Locator(".tm-wd-editor__page-tab-add").First.ClickAsync();
            await Assertions.Expect(tabs).ToHaveCountAsync(before + 1);
            var firstName = (await tabs.Nth(0).InnerTextAsync()).Trim();
            var secondName = (await tabs.Nth(1).InnerTextAsync()).Trim();

            await tabs.Nth(0).DragToAsync(tabs.Nth(1));

            await Assertions.Expect(tabs.Nth(1)).ToContainTextAsync(firstName);
            await Assertions.Expect(tabs.Nth(0)).ToContainTextAsync(secondName);
        }
        finally
        {
            await context.CloseAsync();
        }
    }
}
