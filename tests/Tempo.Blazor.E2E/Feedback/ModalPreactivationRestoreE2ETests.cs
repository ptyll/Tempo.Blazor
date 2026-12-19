using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// How a gated overlay is closed during the promote window. Markup uses
/// <c>.tm-modal-close</c> (not BEM <c>__close</c>). Playwright Keyboard/mouse
/// only — never synthetic <c>dispatchEvent</c> for focus proofs.
/// </summary>
internal enum CloseVia
{
    Escape,
    CloseButton,
    Overlay,
    Programmatic,
}

/// <summary>
/// Plan 4a211c3f Fáze 2: a gated overlay closed during the promote RTT notes the
/// opener and arms pending Escape; <c>deactivate(id, element)</c> restores.
/// Demo: <c>/modal-dialog</c> <c>open-preactivation-restore-modal</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class ModalPreactivationRestoreWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "wasm-preactivation-1440-light", CloseVia.Escape);

    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_390()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 390, 844, "wasm-preactivation-390-light", CloseVia.Escape);

    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440_Dark()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "wasm-preactivation-1440-dark", CloseVia.Escape, theme: "dark");

    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_390_Dark()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 390, 844, "wasm-preactivation-390-dark", CloseVia.Escape, theme: "dark");

    [TestMethod]
    public Task CloseButtonDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "wasm-preactivation-closebutton-1440-light", CloseVia.CloseButton);

    [TestMethod]
    public Task OverlayDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "wasm-preactivation-overlay-1440-light", CloseVia.Overlay);

    [TestMethod]
    public Task ProgrammaticDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "wasm-preactivation-programmatic-1440-light", CloseVia.Programmatic);

    [TestMethod]
    public Task RestoreFocusTargetIdDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunRestoreFocusTargetIdAsync(this, 1440, 1000, "wasm-preactivation-targetid-1440-light");

    [TestMethod]
    public Task LayeredRestoreFocusFalseDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunLayeredRestoreFocusFalseAsync(this, 1440, 1000, "wasm-preactivation-layered-1440-light");
}

/// <summary>The same pre-activation restore contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class ModalPreactivationRestoreServerE2ETests : ServerTestBase
{
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "server-preactivation-1440-light", CloseVia.Escape);

    [TestMethod]
    public Task CloseButtonDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "server-preactivation-closebutton-1440-light", CloseVia.CloseButton);

    [TestMethod]
    public Task OverlayDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "server-preactivation-overlay-1440-light", CloseVia.Overlay);

    [TestMethod]
    public Task ProgrammaticDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "server-preactivation-programmatic-1440-light", CloseVia.Programmatic);

    [TestMethod]
    public Task RestoreFocusTargetIdDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunRestoreFocusTargetIdAsync(this, 1440, 1000, "server-preactivation-targetid-1440-light");

    [TestMethod]
    public Task LayeredRestoreFocusFalseDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunLayeredRestoreFocusFalseAsync(this, 1440, 1000, "server-preactivation-layered-1440-light");
}

/// <summary>The same pre-activation restore contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class ModalPreactivationRestoreAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public Task EscapeDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "auto-preactivation-1440-light", CloseVia.Escape);

    [TestMethod]
    public Task CloseButtonDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "auto-preactivation-closebutton-1440-light", CloseVia.CloseButton);

    [TestMethod]
    public Task OverlayDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "auto-preactivation-overlay-1440-light", CloseVia.Overlay);

    [TestMethod]
    public Task ProgrammaticDuringPromote_RestoresFocusToOpener_1440()
        => ModalPreactivationRestoreSmoke.RunCloseAsync(this, 1440, 1000, "auto-preactivation-programmatic-1440-light", CloseVia.Programmatic);

    [TestMethod]
    public Task RestoreFocusTargetIdDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunRestoreFocusTargetIdAsync(this, 1440, 1000, "auto-preactivation-targetid-1440-light");

    [TestMethod]
    public Task LayeredRestoreFocusFalseDuringPromote_1440()
        => ModalPreactivationRestoreSmoke.RunLayeredRestoreFocusFalseAsync(this, 1440, 1000, "auto-preactivation-layered-1440-light");
}

internal static class ModalPreactivationRestoreSmoke
{
    private const string Route = "/modal-dialog";
    private const string Opener = "[data-testid='open-preactivation-restore-modal']";
    private const string Overlay = ".tm-modal-overlay";
    private const string Field = "[data-testid='preactivation-restore-field']";
    private const string Section = "[data-testid='preactivation-restore-section']";
    private const string CloseButton = ".tm-modal-close";
    private const string Programmatic = "[data-testid='close-preactivation-restore-programmatic']";
    /// <summary>How long the routed <c>promote</c> wrapper holds ScopeActive.</summary>
    private const int PromoteDelayMs = 600;

    private static string ShotDir
        => Path.Combine(TestContextHelper.RepositoryRoot, "tests", "Tempo.Blazor.E2E", "TestResults", "preactivation-restore");

    internal static async Task RunCloseAsync(
        PlaywrightTestBase host, int width, int height, string shot, CloseVia via, string theme = "light")
    {
        var delayedHits = 0;
        var openerClicked = false;
        var page = await OpenDelayedPageAsync(host, width, height, () => openerClicked, () => Interlocked.Increment(ref delayedHits));

        await EnsureThemeAsync(page, theme);

        var opener = page.Locator(Opener).First;
        await opener.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await opener.ScrollIntoViewIfNeededAsync();
        await opener.FocusAsync();

        openerClicked = true;
        await opener.ClickAsync();
        await WaitGatedOverlayAsync(page, Field);

        Assert.IsTrue(Volatile.Read(ref delayedHits) > 0,
            "promote module was not delayed — test is vacuous");

        await CloseViaAsync(page, via);
        await page.Locator(Overlay).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 10_000 });

        await page.WaitForFunctionAsync(
            "() => { const a = document.activeElement; return !!a && a.matches(\"[data-testid='open-preactivation-restore-modal']\"); }",
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });

        if (via == CloseVia.Escape)
        {
            Assert.IsTrue(await page.EvaluateAsync<bool>("() => document.activeElement.matches(':focus-visible')"),
                "keyboard Escape restore must land :focus-visible on the opener");
        }

        await ShotAndAxeAsync(host, page, shot, Section);
    }

    /// <summary>
    /// RestoreFocusTargetId whose row the close handler re-renders: close during
    /// delayed promote still lands on the re-created row.
    /// </summary>
    internal static async Task RunRestoreFocusTargetIdAsync(
        PlaywrightTestBase host, int width, int height, string shot)
    {
        var page = await OpenDelayedPageAsync(host, width, height, () => true, () => { });
        await EnsureThemeAsync(page, "light");

        var menuButton = page.GetByTestId("layered-row-menu");
        await menuButton.ScrollIntoViewIfNeededAsync();
        await menuButton.ClickAsync();

        var menu = page.GetByRole(AriaRole.Menu);
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Edit" }).ClickAsync();

        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Edit row" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await AssertTrapGatedAsync(page);

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 10_000 });

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.id === 'layered-restore-row'",
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });

        await ShotAndAxeAsync(host, page, shot, "[data-testid='layered-focus-restore-section']");
    }

    /// <summary>
    /// Nested dialog RestoreFocus=false, promote delayed: Escape before
    /// activate leaves focus inside the parent modal on the approved target
    /// (remaining trap), not body, not the page opener.
    /// </summary>
    internal static async Task RunLayeredRestoreFocusFalseAsync(
        PlaywrightTestBase host, int width, int height, string shot)
    {
        var page = await OpenDelayedPageAsync(host, width, height, () => true, () => { });
        await EnsureThemeAsync(page, "light");

        var pageOpener = page.GetByTestId("open-layered-modal");
        await pageOpener.ScrollIntoViewIfNeededAsync();
        await pageOpener.ClickAsync();
        var dialogs = page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(dialogs).ToHaveCountAsync(1, new() { Timeout = 15_000 });
        await page.Locator("[data-tm-focus-trap-active]").First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GetByTestId("open-layered-dialog").ClickAsync();
        await Assertions.Expect(dialogs).ToHaveCountAsync(2, new() { Timeout = 15_000 });
        await AssertTrapGatedAsync(page, expectedActive: 1);

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialogs).ToHaveCountAsync(1, new() { Timeout = 15_000 });

        await page.WaitForFunctionAsync(
            """
            () => {
                const a = document.activeElement;
                if (!a || a === document.body || a === document.documentElement) return false;
                if (a.matches("[data-testid='open-layered-modal']")) return false;
                return !!a.closest('.tm-modal-overlay');
            }
            """,
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });

        await ShotAndAxeAsync(host, page, shot, ".tm-modal-overlay");
    }

    private static async Task CloseViaAsync(IPage page, CloseVia via)
    {
        switch (via)
        {
            case CloseVia.Escape:
                await page.Keyboard.PressAsync("Escape");
                break;
            case CloseVia.CloseButton:
                await page.Locator(CloseButton).First.ClickAsync();
                break;
            case CloseVia.Overlay:
                await page.Mouse.ClickAsync(8, 8);
                break;
            case CloseVia.Programmatic:
                await page.Locator(Programmatic).First.ClickAsync();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(via), via, null);
        }
    }

    private static async Task WaitGatedOverlayAsync(IPage page, string field)
    {
        await page.Locator(Overlay).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Locator(field).First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await page.WaitForFunctionAsync(
            "() => { const a = document.activeElement; return !!a && a.matches(\"[data-testid='preactivation-restore-field']\"); }",
            null,
            new PageWaitForFunctionOptions { Timeout = 5_000 });
        await AssertTrapGatedAsync(page);
    }

    private static async Task AssertTrapGatedAsync(IPage page, int expectedActive = 0)
    {
        var trapActive = await page.Locator("[data-tm-focus-trap-active]").CountAsync();
        Assert.AreEqual(expectedActive, trapActive,
            "the nested/pre-activation trap must still be gated — close is pending, not an activated trap");
    }

    private static async Task ShotAndAxeAsync(PlaywrightTestBase host, IPage page, string shotName, string axeSelector)
    {
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{shotName}.png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = false });
        Assert.IsTrue(File.Exists(path), $"the restored-state screenshot must exist: {path}");
        host.TestContext.AddResultFile(path);

        var violations = await AxeScan.RunAsync(page, axeSelector);
        Assert.AreEqual(0, violations.Length,
            $"axe violations after pre-activation restore ({shotName}):"
            + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Nested promote reuses the already-imported module, so a click-time network delay is
    /// vacuous. Fetch the real <c>tm-top-layer.js</c> and wrap the exported <c>promote</c>
    /// so every call holds ScopeActive for <see cref="PromoteDelayMs"/> ms.
    /// </summary>
    private static async Task FulfillDelayedPromoteAsync(IRoute route)
    {
        var response = await route.FetchAsync();
        var body = await response.TextAsync();
        const string exportPrefix = "export function promote(";
        Assert.IsTrue(body.Contains(exportPrefix, StringComparison.Ordinal),
            "tm-top-layer.js must export function promote — delay wrapper cannot apply");

        var rewritten = body.Replace(exportPrefix, "function __tmPromoteOriginal(", StringComparison.Ordinal);
        Assert.AreNotEqual(body, rewritten, "promote export was not rewritten");
        rewritten += $$"""

export function promote(root) {
    return new Promise((resolve) => {
        setTimeout(() => {
            try { __tmPromoteOriginal(root); } finally { resolve(); }
        }, {{PromoteDelayMs}});
    });
}
""";

        await route.FulfillAsync(new RouteFulfillOptions
        {
            Status = response.Status,
            ContentType = "text/javascript",
            Body = rewritten,
        });
    }

    private static Task<IPage> OpenDelayedPageAsync(
        PlaywrightTestBase host, int width, int height, Func<bool> delayGate, Action onDelayedHit)
        => host.OpenAppPageAsync($"{host.AppBaseUrl}{Route}", new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        }, async context =>
        {
            await context.AddInitScriptAsync(
                "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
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
                if (!delayGate())
                {
                    await r.FallbackAsync();
                    return;
                }
                onDelayedHit();
                await FulfillDelayedPromoteAsync(r);
            });
        });

    private static async Task EnsureThemeAsync(IPage page, string theme)
    {
        var shell = page.Locator(".demo-shell").First;
        if (!string.Equals(await shell.GetAttributeAsync("data-theme"), theme, StringComparison.Ordinal))
        {
            await page.EvaluateAsync("() => { const t = [...document.querySelectorAll('[data-testid=theme-toggle]')].find(e => e.offsetParent !== null) ?? document.querySelector('[data-testid=theme-toggle]'); t?.click(); }");
        }

        await Assertions.Expect(shell).ToHaveAttributeAsync("data-theme", theme,
            new LocatorAssertionsToHaveAttributeOptions { Timeout = 15_000 });
        await page.WaitForTimeoutAsync(400);
    }
}
