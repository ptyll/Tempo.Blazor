using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Tempo demo guards for BeautyFans handoff N2 (plan bcf58df8 Fáze 3). On HEAD these
/// pass (not a red repro): Tab after overlay click stays in panel
/// (<c>open-static-modal</c>, <c>CloseOnOverlayClick=false</c>), overlay click closes when
/// true (<c>open-basic-modal</c>), and Escape raises <c>OnResult(false)</c> on a sticky
/// <c>TmDialog</c> (<c>open-sticky-confirm</c>). Remaining Fáze 3 work is
/// <c>OnFocusRestored</c>. Demo: <c>/modal-dialog</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ModalFocusAfterOverlayClickE2ETests : WasmTestBase
{
    private const string Route = "/modal-dialog";

    private async Task<IPage> OpenPageAsync()
    {
        var page = await OpenAppPageAsync($"{BaseUrl}{Route}");
        await page.SetViewportSizeAsync(1440, 1000);
        return page;
    }

    [TestMethod]
    public async Task Modal_TabAfterOverlayClick_StaysInPanel()
    {
        var page = await OpenPageAsync();

        await page.GetByTestId("open-static-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Mouse.ClickAsync(8, 8);
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Tab");

        var activeInside = await dialog.EvaluateAsync<bool>(
            """
            el => {
                const a = document.activeElement;
                return !!(a && (el === a || el.contains(a)));
            }
            """);
        Assert.IsTrue(activeInside, "Tab after an overlay click must stay inside the modal panel (N2).");
    }

    [TestMethod]
    public async Task Modal_OverlayClick_ClosesWhenCloseOnOverlayClickTrue()
    {
        var page = await OpenPageAsync();

        await page.GetByTestId("open-basic-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Mouse.ClickAsync(8, 8);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }

    [TestMethod]
    public async Task Dialog_Escape_FiresOnResultFalse_BeforeInitialFocus()
    {
        var page = await OpenPageAsync();

        await page.GetByTestId("open-sticky-confirm").ClickAsync();
        // Escape immediately — do not wait for role=dialog / initial focus. The trap's
        // document listener is installed only after ScopeActive (tm-focus-trap.js:327-346).
        await page.Keyboard.PressAsync("Escape");

        var result = page.GetByTestId("sticky-confirm-result");
        await result.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("false", (await result.InnerTextAsync()).Trim(),
            "TmDialog Escape must raise OnResult(false) even when the host does not reset Show.");
    }
}
