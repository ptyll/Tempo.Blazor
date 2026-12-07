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

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_1440()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 1440, 1000, "wasm-layered-restored-1440");

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_390()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 390, 844, "wasm-layered-restored-390");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_1440()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 1440, 1000, "wasm-row-restored-1440");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_390()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 390, 844, "wasm-row-restored-390");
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

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_1440()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 1440, 1000, "server-layered-restored-1440");

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_390()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 390, 844, "server-layered-restored-390");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_1440()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 1440, 1000, "server-row-restored-1440");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_390()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 390, 844, "server-row-restored-390");
}

/// <summary>The same OnFocusRestored contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class ModalOnFocusRestoredInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 1440, 1000, "auto-modal-restored-1440");

    [TestMethod]
    public async Task BasicModal_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunModalAsync(this, 390, 844, "auto-modal-restored-390");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_1440()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 1440, 1000, "auto-dialog-restored-1440");

    [TestMethod]
    public async Task BasicDialog_Escape_RestoresFocusToOpener_390()
        => await ModalOnFocusRestoredSmoke.RunDialogAsync(this, 390, 844, "auto-dialog-restored-390");

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_1440()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 1440, 1000, "auto-layered-restored-1440");

    [TestMethod]
    public async Task LayeredDialog_RestoreFocusFalse_HandsFocusBackToTheModal_390()
        => await ModalOnFocusRestoredSmoke.RunLayeredAsync(this, 390, 844, "auto-layered-restored-390");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_1440()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 1440, 1000, "auto-row-restored-1440");

    [TestMethod]
    public async Task RowDialog_RestoreFocusTargetId_ReRenderedRow_TakesFocus_390()
        => await ModalOnFocusRestoredSmoke.RunRowAsync(this, 390, 844, "auto-row-restored-390");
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

    /// <summary>
    /// Fáze 10: a nested TmDialog with <c>RestoreFocus=false</c> hands focus back to the modal
    /// underneath (the remaining top modal trap) instead of stranding it on <c>&lt;body&gt;</c>.
    /// </summary>
    public static async Task RunLayeredAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);

        await page.GetByTestId("open-layered-modal").ClickAsync();
        var dialogs = page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(dialogs).ToHaveCountAsync(1,
            new() { Timeout = 15_000 });

        await page.GetByTestId("open-layered-dialog").ClickAsync();
        await Assertions.Expect(dialogs).ToHaveCountAsync(2,
            new() { Timeout = 15_000 });

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialogs).ToHaveCountAsync(1,
            new() { Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.closest('.tm-modal-overlay') !== null",
            null,
            new PageWaitForFunctionOptions { Timeout = 15_000 });

        await ShotAsync(test, page, shotName);
    }

    /// <summary>
    /// Fáze 10: a <c>RestoreFocusTargetId</c> whose row the close handler re-renders in the same
    /// handler — focus lands on the re-created row, not on <c>&lt;body&gt;</c>.
    /// </summary>
    public static async Task RunRowAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);

        var menuButton = page.GetByTestId("layered-row-menu");
        await menuButton.ScrollIntoViewIfNeededAsync();
        await menuButton.ClickAsync();

        var menu = page.GetByRole(AriaRole.Menu);
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        // The single "Edit" item opens the row dialog (the row leaves the DOM while it is edited).
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Edit" }).ClickAsync();

        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Edit row" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.id === 'layered-restore-row'",
            null,
            new PageWaitForFunctionOptions { Timeout = 15_000 });

        await ShotAsync(test, page, shotName);
    }

    private static async Task<IPage> OpenPageAsync(PlaywrightTestBase test, int width, int height)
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
        var section = page.GetByTestId("layered-focus-restore-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();
        return page;
    }

    private static async Task ShotAsync(PlaywrightTestBase test, IPage page, string shotName)
    {
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{shotName}.png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = false });
        Assert.IsTrue(File.Exists(path), $"the restored-state screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }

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
