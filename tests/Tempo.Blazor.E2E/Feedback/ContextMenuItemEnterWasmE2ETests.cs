using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Tempo demo guard for plan bcf58df8 Fáze 7. On HEAD Enter on a
/// <c>TmContextMenuItem</c> (native <c>&lt;button role=menuitem&gt;</c>) already fires
/// <c>OnClick</c> in WASM when the menu is keyboard-opened and the item is scoped to
/// the open <c>AriaRole.Menu</c> (not a red repro). Demo: <c>/feedback</c> AsChild menu.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ContextMenuItemEnterWasmE2ETests : WasmTestBase
{
    private const string Route = "/feedback";

    [TestMethod]
    public async Task ContextMenuItem_Enter_FiresOnClick_InWasm()
    {
        var page = await OpenAppPageAsync($"{BaseUrl}{Route}");
        await page.SetViewportSizeAsync(1440, 1000);

        var trigger = page.GetByTestId("context-menu-as-child-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        var menu = page.GetByRole(AriaRole.Menu);
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var item = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Edit" });
        await item.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Keyboard.PressAsync("Enter");

        var toast = page.Locator(".tm-toast-message").Filter(new() { HasText = "Edit clicked" });
        await toast.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var violations = await AxeScan.RunAsync(page, ".tm-toast-container");
        Assert.AreEqual(0, violations.Length,
            $"context-menu Enter toast must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
    }
}
