using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Tempo demo guards for BeautyFans handoff N2 (plan bcf58df8 Fáze 3). Tab after overlay
/// click stays in panel (<c>open-static-modal</c>, <c>CloseOnOverlayClick=false</c>), overlay
/// click closes when true (<c>open-basic-modal</c> and the XLarge / sheet fixtures), and
/// Escape raises <c>OnResult(false)</c> on a sticky <c>TmDialog</c> even before
/// <c>role=dialog</c> — pending Escape is armed in the same JS call as the mount note.
/// The pending-Escape spec dispatches the key inside the pre-activation window
/// (overlay present, <c>[data-tm-focus-trap-active]</c> absent). Demo: <c>/modal-dialog</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ModalFocusAfterOverlayClickE2ETests : WasmTestBase
{
    private const string Route = "/modal-dialog";

    private async Task<IPage> OpenPageAsync(int width = 1440, int height = 1000)
    {
        var page = await OpenAppPageAsync($"{BaseUrl}{Route}");
        await page.SetViewportSizeAsync(width, height);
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
        await page.GetByTestId("basic-modal-focus-restored").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    [TestMethod]
    public async Task Dialog_Escape_FiresOnResultFalse_BeforeInitialFocus()
    {
        var page = await OpenPageAsync();
        await PendingEscapeWindow.PressEscapeInPreActivationWindowAsync(page, widenNetwork: false);
    }

    [TestMethod]
    public async Task XlModal_OverlayClick_Closes_PanelClick_StaysOpen()
    {
        var page = await OpenPageAsync(1440, 1000);

        await page.GetByTestId("open-xl-overlay-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "XLarge overlay modal" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GetByTestId("xl-overlay-modal-body").ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.Mouse.ClickAsync(8, 8);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }

    [TestMethod]
    public async Task SheetModal_BackdropAboveSheet_Closes()
    {
        var page = await OpenPageAsync(390, 844);

        await page.GetByTestId("toggle-sheet-presentation").CheckAsync();
        await page.GetByTestId("open-sheet").ClickAsync();
        var sheet = page.Locator(".tm-modal--sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Mouse.ClickAsync(195, 20);
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }
}

/// <summary>The same pending-Escape + overlay-click contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class ModalFocusAfterOverlayClickServerE2ETests : ServerTestBase
{
    private const string Route = "/modal-dialog";

    private async Task<IPage> OpenPageAsync(int width = 1440, int height = 1000)
    {
        var context = await CreateContextAsync();
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, height);
        await GotoAppReadyAsync(page, $"{BaseUrl}{Route}");
        return page;
    }

    [TestMethod]
    public async Task Dialog_Escape_FiresOnResultFalse_BeforeInitialFocus()
    {
        var page = await OpenPageAsync();
        // Blazor Server's promote/activate interop is ≥2 RTT; extra CDP latency widens the
        // overlay-present / trap-inactive window so this spec cannot pass by racing activate().
        await PendingEscapeWindow.PressEscapeInPreActivationWindowAsync(page, widenNetwork: true);
    }

    [TestMethod]
    public async Task XlModal_OverlayClick_Closes()
    {
        var page = await OpenPageAsync(1440, 1000);

        await page.GetByTestId("open-xl-overlay-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "XLarge overlay modal" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Mouse.ClickAsync(8, 8);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }
}

/// <summary>
/// The same contract on the InteractiveAuto demo (:7108). The host is Server-interactive from
/// the first render (WASM takes over later), so the pending-Escape spec uses the widened-network
/// variant exactly like the Server lane.
/// </summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class ModalFocusAfterOverlayClickInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    private const string Route = "/modal-dialog";

    private async Task<IPage> OpenPageAsync(int width = 1440, int height = 1000)
    {
        var context = await CreateContextAsync();
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, height);
        await GotoAppReadyAsync(page, $"{BaseUrl}{Route}");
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
        await page.GetByTestId("basic-modal-focus-restored").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    [TestMethod]
    public async Task Dialog_Escape_FiresOnResultFalse_BeforeInitialFocus()
    {
        var page = await OpenPageAsync();
        await PendingEscapeWindow.PressEscapeInPreActivationWindowAsync(page, widenNetwork: true);
    }

    [TestMethod]
    public async Task XlModal_OverlayClick_Closes_PanelClick_StaysOpen()
    {
        var page = await OpenPageAsync(1440, 1000);

        await page.GetByTestId("open-xl-overlay-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "XLarge overlay modal" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GetByTestId("xl-overlay-modal-body").ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.Mouse.ClickAsync(8, 8);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }
}

/// <summary>
/// Dispatches Escape in the SAME in-page call that observes the pre-activation window:
/// <c>.tm-modal-overlay</c> present and <c>[data-tm-focus-trap-active]</c> absent.
/// Playwright <c>Keyboard.PressAsync</c> after the click is too late — WASM activates
/// before the next CDP input — so this is the proof that pending Escape (armed at the
/// mount note) actually owns the key.
/// </summary>
internal static class PendingEscapeWindow
{
    private const string CatchAndDispatch = """
        () => new Promise(resolve => {
            const deadline = performance.now() + 4000;
            let dispatchedInWindow = false;
            let started = false;
            const sample = () => {
                const overlay = document.querySelector('.tm-modal-overlay');
                const trap = document.querySelector('[data-tm-focus-trap-active]');
                if (overlay && !trap) return 'window';
                if (overlay && trap) return 'missed';
                return 'idle';
            };
            const dispatchEscape = () => {
                // Document target so the pending bubble listener (and a window capture
                // overlay.js listener, if any) both see the same keydown.
                document.dispatchEvent(new KeyboardEvent('keydown', {
                    key: 'Escape',
                    code: 'Escape',
                    keyCode: 27,
                    which: 27,
                    bubbles: true,
                    cancelable: true,
                    composed: true
                }));
                dispatchedInWindow = true;
            };
            // Overlay can paint a turn before noteReturnTarget arms pending, and WASM can
            // activate in the next frame. Yield via setTimeout(0) so Blazor JS interop can
            // arm the listener, and keep dispatching in THIS EvaluateAsync until the trap
            // marker appears or the overlay leaves.
            const pump = () => {
                const state = sample();
                if (state === 'window') {
                    dispatchEscape();
                    if (performance.now() >= deadline) { resolve(true); return; }
                    setTimeout(pump, 0);
                    return;
                }
                resolve(dispatchedInWindow);
            };
            const begin = () => {
                if (started) return true;
                const state = sample();
                if (state === 'window') { started = true; pump(); return true; }
                if (state === 'missed') { started = true; resolve(false); return true; }
                return false;
            };
            if (begin()) return;
            const obs = new MutationObserver(() => {
                if (begin()) obs.disconnect();
            });
            obs.observe(document.documentElement, {
                subtree: true,
                childList: true,
                attributes: true,
                attributeFilter: ['data-tm-focus-trap-active']
            });
            const tick = () => {
                if (begin()) { obs.disconnect(); return; }
                if (performance.now() >= deadline) {
                    obs.disconnect();
                    resolve(false);
                    return;
                }
                requestAnimationFrame(tick);
            };
            requestAnimationFrame(tick);
        })
        """;

    public static async Task PressEscapeInPreActivationWindowAsync(IPage page, bool widenNetwork)
    {
        if (widenNetwork)
        {
            var cdp = await page.Context.NewCDPSessionAsync(page);
            await cdp.SendAsync("Network.enable");
            await cdp.SendAsync("Network.emulateNetworkConditions", new Dictionary<string, object>
            {
                ["offline"] = false,
                ["latency"] = 400,
                ["downloadThroughput"] = -1,
                ["uploadThroughput"] = -1
            });
        }

        var result = page.GetByTestId("sticky-confirm-result");
        var overlay = page.Locator(".tm-modal-overlay");
        var caught = false;

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            var windowTask = page.EvaluateAsync<bool>(CatchAndDispatch);
            await page.GetByTestId("open-sticky-confirm").ClickAsync();
            caught = await windowTask;
            if (caught) break;

            // Missed the window (trap already active). Close and retry a fresh open.
            await page.Keyboard.PressAsync("Escape");
            try
            {
                await overlay.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Hidden,
                    Timeout = 5_000
                });
            }
            catch (TimeoutException)
            {
                // Best-effort: a leftover overlay must not poison the next attempt.
            }
        }

        Assert.IsTrue(caught,
            "Never caught the pre-activation window (.tm-modal-overlay present AND [data-tm-focus-trap-active] absent). Pending Escape is unproven.");

        await result.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("false", (await result.InnerTextAsync()).Trim(),
            "TmDialog Escape dispatched before activate() must raise OnResult(false).");
    }
}
