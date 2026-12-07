using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Tempo demo guard for plan bcf58df8 Fáze 7/11. On HEAD Enter AND Space on a
/// <c>TmContextMenuItem</c> (native <c>&lt;button role=menuitem&gt;</c>) fire
/// <c>OnClick</c> when the menu is keyboard-opened and the item is scoped to the open
/// <c>AriaRole.Menu</c> (not a red repro — the original "repro" was a wrapper-click /
/// unscoped-menuitem test on the BeautyFans side). Fáze 11 adds the Space lane, the Server and
/// InteractiveAuto lanes, and an item that opens a <c>TmDialog</c> (the dialog opens exactly
/// once, focus lands inside it, and after Escape the Fáze 10 <c>RestoreFocusTargetId</c> row
/// takes focus again). Demos: <c>/feedback</c> AsChild menu, <c>/modal-dialog</c> row menu.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ContextMenuItemEnterWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public Task ContextMenuItem_Enter_FiresOnClick_InWasm()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_FiresOnClick_InWasm()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Space");

    [TestMethod]
    public Task ContextMenuItem_Enter_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Space");
}

/// <summary>The same activation contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class ContextMenuItemEnterServerE2ETests : ServerTestBase
{
    [TestMethod]
    public Task ContextMenuItem_Enter_FiresOnClick_OnServer()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_FiresOnClick_OnServer()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Space");

    [TestMethod]
    public Task ContextMenuItem_Enter_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Space");
}

/// <summary>The same activation contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class ContextMenuItemEnterInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public Task ContextMenuItem_Enter_FiresOnClick_OnAuto()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_FiresOnClick_OnAuto()
        => ContextMenuItemSmoke.RunToastAsync(this, key: "Space");

    [TestMethod]
    public Task ContextMenuItem_Enter_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Enter");

    [TestMethod]
    public Task ContextMenuItem_Space_OpensDialog_Once_WithFocusRestore()
        => ContextMenuItemSmoke.RunDialogItemAsync(this, key: "Space");
}

internal static class ContextMenuItemSmoke
{
    /// <summary>
    /// Keyboard-opens the AsChild menu with Enter and activates the "Edit" item with
    /// <paramref name="key"/>; the toast proves the callback ran exactly once.
    /// </summary>
    public static async Task RunToastAsync(PlaywrightTestBase test, string key)
    {
        var page = await test.OpenAppPageAsync($"{test.AppBaseUrl}/feedback");
        await page.SetViewportSizeAsync(1440, 1000);

        var trigger = page.GetByTestId("context-menu-as-child-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        var menu = page.GetByRole(AriaRole.Menu);
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var item = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Edit" });
        await item.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Keyboard.PressAsync(key);

        var toast = page.Locator(".tm-toast-message").Filter(new() { HasText = "Edit clicked" });
        await toast.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var violations = await AxeScan.RunAsync(page, ".tm-toast-container");
        Assert.AreEqual(0, violations.Length,
            $"context-menu {key} toast must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
    }

    /// <summary>
    /// The row-menu item opens the "Edit row" TmDialog: the dialog opens EXACTLY once, focus is
    /// inside it, and after Escape the Fáze 10 RestoreFocusTargetId row (re-created by the close
    /// handler) takes focus — all driven by keyboard (<paramref name="key"/> activates the item).
    /// </summary>
    public static async Task RunDialogItemAsync(PlaywrightTestBase test, string key)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}/modal-dialog");

        var menuButton = page.GetByTestId("layered-row-menu");
        await menuButton.ScrollIntoViewIfNeededAsync();
        await menuButton.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        var menu = page.GetByRole(AriaRole.Menu);
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Keyboard.PressAsync(key);

        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Edit row" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await Assertions.Expect(dialog).ToHaveCountAsync(1, new() { Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.closest('.tm-dialog') !== null",
            null, new PageWaitForFunctionOptions { Timeout = 15_000 });

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.id === 'layered-restore-row'",
            null, new PageWaitForFunctionOptions { Timeout = 15_000 });
    }
}
