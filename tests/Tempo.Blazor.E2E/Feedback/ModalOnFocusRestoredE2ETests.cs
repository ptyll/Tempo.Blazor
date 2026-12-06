using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// BeautyFans handoff N2 C2 (plan bcf58df8 Fáze 3): after Escape close,
/// <c>OnFocusRestored</c> fires and focus is back on the opener. Demo:
/// <c>/modal-dialog</c> <c>open-basic-modal</c> / <c>open-basic-dialog</c>.
/// Screenshots of the restored state go to gitignored TestResults, never a committed baseline.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ModalOnFocusRestoredWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 1440, 1000, "wasm-modal-restored-1440");

    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 390, 844, "wasm-modal-restored-390");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 1440, 1000, "wasm-dialog-restored-1440");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 390, 844, "wasm-dialog-restored-390");
}

/// <summary>The same OnFocusRestored contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class ModalOnFocusRestoredServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 1440, 1000, "server-modal-restored-1440");

    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 390, 844, "server-modal-restored-390");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 1440, 1000, "server-dialog-restored-1440");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 390, 844, "server-dialog-restored-390");
}

internal static class ModalOnFocusRestoredSmoke
{
    private const string Route = "/modal-dialog";

    private static string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "focus-restored");

    public static async Task RunModalAsync(PlaywrightTestBase test, int width, int height, string shotName)
        => await RunAsync(test, width, height, shotName,
            openTestId: "open-basic-modal",
            restoredTestId: "basic-modal-focus-restored");

    public static async Task RunDialogAsync(PlaywrightTestBase test, int width, int height, string shotName)
        => await RunAsync(test, width, height, shotName,
            openTestId: "open-basic-dialog",
            restoredTestId: "basic-dialog-focus-restored");

    private static async Task RunAsync(
        PlaywrightTestBase test,
        int width,
        int height,
        string shotName,
        string openTestId,
        string restoredTestId)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{Route}");

        var opener = page.GetByTestId(openTestId);
        await opener.ScrollIntoViewIfNeededAsync();
        await opener.ClickAsync();

        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

        var marker = page.GetByTestId(restoredTestId);
        await marker.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            "testid => document.activeElement && document.activeElement.getAttribute('data-testid') === testid",
            openTestId,
            new PageWaitForFunctionOptions { Timeout = 15_000 });

        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{shotName}.png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = false });
        Assert.IsTrue(File.Exists(path), $"the restored-state screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent!;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
