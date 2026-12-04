using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 28: ONE control capture (desktop 1440, light) after the legacy DOM WYSIWYG JavaScript was deleted - the proof that the canvas editor is
/// unchanged. Gated by <c>TM_WRITE_BASELINES</c>; the PNG lands in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-28/</c>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase28CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-28");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Control capture after the legacy WYSIWYG JavaScript removal: the contract document at desktop 1440, light - no visual change is the acceptance")]
    public async Task CaptureControlAfterLegacyJsRemoval()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900);
        await ShotAsync(page, "control-contract-1440-light.png");
        await page.Context.CloseAsync();
    }

    private async Task<IPage> OpenAsync(string url, int width, int height)
    {
        var options = ContextOptions(width, height, false);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, "() => !document.querySelector('.demo-shell')?.classList.contains('dark')", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }

    private static async Task ShotAsync(IPage page, string fileName)
    {
        await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
        await page.WaitForTimeoutAsync(500);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, fileName),
            Type = ScreenshotType.Png,
            FullPage = false,
            Mask = [page.Locator(".tm-document-saved-stamp, [data-testid$='saved-stamp'], [data-testid$='save-stamp']")],
        });
    }
}
