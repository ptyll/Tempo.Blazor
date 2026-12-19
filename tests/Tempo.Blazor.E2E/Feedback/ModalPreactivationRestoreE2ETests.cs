using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Plan 4a211c3f Fáze 1 red repro: a gated overlay closed during the promote RTT notes the
/// opener and arms pending Escape, but JS <c>deactivate(id)</c> early-returns without restore
/// because no trap was registered. Demo: <c>/modal-dialog</c>
/// <c>open-preactivation-restore-modal</c>. Unlock in Fáze 2 after
/// <c>BF-2.19.2-UPSTREAM-API</c>. Playwright Keyboard/mouse only — never synthetic
/// <c>dispatchEvent</c> for focus proofs.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ModalPreactivationRestoreWasmE2ETests : WasmTestBase
{
    [Ignore("plan 4a211c3f Fáze 1 red repro; unlock in Fáze 2 after BF-2.19.2-UPSTREAM-API")]
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunEscapeAsync(this, 1440, 1000);
}

/// <summary>The same pre-activation restore contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class ModalPreactivationRestoreServerE2ETests : ServerTestBase
{
    [Ignore("plan 4a211c3f Fáze 1 red repro; unlock in Fáze 2 after BF-2.19.2-UPSTREAM-API")]
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunEscapeAsync(this, 1440, 1000);
}

/// <summary>The same pre-activation restore contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class ModalPreactivationRestoreAutoE2ETests : InteractiveAutoTestBase
{
    [Ignore("plan 4a211c3f Fáze 1 red repro; unlock in Fáze 2 after BF-2.19.2-UPSTREAM-API")]
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunEscapeAsync(this, 1440, 1000);
}

internal static class ModalPreactivationRestoreSmoke
{
    private const string Route = "/modal-dialog";
    private const string Opener = "[data-testid='open-preactivation-restore-modal']";
    private const string Overlay = ".tm-modal-overlay";
    private const string Field = "[data-testid='preactivation-restore-field']";

    internal static async Task RunEscapeAsync(PlaywrightTestBase host, int width, int height)
    {
        var delayedHits = 0;
        var openerClicked = false;
        var page = await host.OpenAppPageAsync($"{host.AppBaseUrl}{Route}", new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        }, async context =>
        {
            await context.AddInitScriptAsync(
                "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
            // Same boot-script stubs as OverlayInitialFocusE2ETests: pin/notion import
            // tm-top-layer.js at boot and would make the click-time delay vacuous.
            await context.RouteAsync("**/tm-pin-on-top*.js*", r => r.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "text/javascript",
                Body = "// stubbed by ModalPreactivationRestoreE2ETests: no boot-time import of tm-top-layer.js",
            }));
            await context.RouteAsync("**/notion-editor*.js*", r => r.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "text/javascript",
                Body = "// stubbed by ModalPreactivationRestoreE2ETests: no boot-time overlay.js prewarm",
            }));
            await context.RouteAsync("**/tm-top-layer*.js*", async r =>
            {
                if (!openerClicked)
                {
                    await r.FallbackAsync();
                    return;
                }
                Interlocked.Increment(ref delayedHits);
                await Task.Delay(600);
                await r.FallbackAsync();
            });
        });

        var opener = page.Locator(Opener).First;
        await opener.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await opener.ScrollIntoViewIfNeededAsync();
        await opener.FocusAsync();

        openerClicked = true;
        await opener.ClickAsync();
        await page.Locator(Overlay).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Locator(Field).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });

        // Content autofocus lands on the field while the trap is still gated (promote delayed).
        await page.WaitForFunctionAsync(
            "() => { const a = document.activeElement; return !!a && a.matches(\"[data-testid='preactivation-restore-field']\"); }",
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });

        Assert.IsTrue(Volatile.Read(ref delayedHits) > 0,
            "promote module was not delayed — test is vacuous");
        var trapActive = await page.Locator("[data-tm-focus-trap-active]").CountAsync();
        Assert.AreEqual(0, trapActive,
            "the trap must still be gated — Escape is pending, not an activated trap");

        await page.Keyboard.PressAsync("Escape");
        await page.Locator(Overlay).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 10_000 });

        await page.WaitForFunctionAsync(
            "() => { const a = document.activeElement; return !!a && a.matches(\"[data-testid='open-preactivation-restore-modal']\"); }",
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });

        Assert.IsTrue(await page.EvaluateAsync<bool>("() => document.activeElement.matches(':focus-visible')"),
            "keyboard Escape restore must land :focus-visible on the opener");
    }
}
