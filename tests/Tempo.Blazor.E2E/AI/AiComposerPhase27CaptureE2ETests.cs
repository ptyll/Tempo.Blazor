using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.AI;

/// <summary>
/// Redesign plan 146c7e1b, phase 27 (AI composer on the shared <c>tm-visual-viewport.js</c> tracker): the sticky
/// composer on a 390 px phone with an emulated on-screen keyboard (the knob and the marker written by the core
/// module), in light and dark. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-27/</c>. The behaviour is asserted in
/// <see cref="AiConversationE2ETests"/>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AiComposerPhase27CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string EmulateKeyboardScript = """
        height => {
            const viewport = window.visualViewport;
            Object.defineProperty(viewport, 'height', { configurable: true, get: () => height });
            viewport.dispatchEvent(new Event('resize'));
        }
        """;

    [TestMethod]
    [Description("The sticky composer at 390 px with an emulated keyboard, light and dark")]
    public async Task CaptureComposerWithKeyboardInset()
    {
        var directory = Path.Combine(
            DocumentEditorRedesignE2EHelpers.FindRepositoryRootDirectory(),
            "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-27");
        Directory.CreateDirectory(directory);

        foreach (var (dark, theme) in new[] { (false, "light"), (true, "dark") })
        {
            var context = await CreateContextAsync();
            await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
            var page = await context.NewPageAsync();
            await page.SetViewportSizeAsync(390, 844);
            await GotoAppReadyAsync(page, $"{BaseUrl}/ai-conversation");
            await page.Locator("[data-testid='ai-conversation-empty']").WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
            if (dark)
            {
                await ToggleDarkModeAsync(page);
            }

            var composer = page.Locator("[data-testid='ai-composer']");
            await composer.ScrollIntoViewIfNeededAsync();
            await page.WaitForTimeoutAsync(1000);
            await page.EvaluateAsync(EmulateKeyboardScript, 844 - 320);
            await page.WaitForFunctionAsync(
                "() => document.querySelector('[data-testid=\"ai-composer\"]').hasAttribute('data-tm-keyboard-open')",
                null,
                new PageWaitForFunctionOptions { Timeout = 10000 });
            await page.WaitForTimeoutAsync(500);

            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = Path.Combine(directory, $"composer-keyboard-inset-{theme}-390.png"),
            });
            await context.CloseAsync();
        }
    }
}
