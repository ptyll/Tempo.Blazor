using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Overlay a11y Fáze 3 (plan 48c82ec9): document-capture Tab wrap (UC-SUB-006),
/// <c>TmDrawer.RestoreFocus</c> default true / false, and RestoreFocusTargetId IDREFS.
/// Demo <c>/modal-dialog</c>. Screenshots land in gitignored TestResults.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class OverlayA11yPhase3WasmE2ETests : WasmTestBase
{
    [TestMethod]
    public async Task DialogTabEscape_TabFromBody_WrapsIntoTheDialog_1440()
        => await OverlayA11yPhase3Smoke.RunDialogTabAsync(this, 1440, 1000, "wasm-dialog-tab-1440");

    [TestMethod]
    public async Task DialogTabEscape_TabFromBody_WrapsIntoTheDialog_390()
        => await OverlayA11yPhase3Smoke.RunDialogTabAsync(this, 390, 844, "wasm-dialog-tab-390");

    [TestMethod]
    public async Task DrawerRestoreFocus_DefaultTrue_ReturnsToOpener_1440()
        => await OverlayA11yPhase3Smoke.RunDrawerRestoreAsync(this, 1440, 1000, "wasm-drawer-restore-1440");

    [TestMethod]
    public async Task DrawerRestoreFocus_DefaultTrue_ReturnsToOpener_390()
        => await OverlayA11yPhase3Smoke.RunDrawerRestoreAsync(this, 390, 844, "wasm-drawer-restore-390");

    [TestMethod]
    public async Task DrawerRestoreFocus_False_PlacesHostTarget_1440()
        => await OverlayA11yPhase3Smoke.RunDrawerNoRestoreAsync(this, 1440, 1000, "wasm-drawer-no-restore-1440");

    [TestMethod]
    public async Task DrawerRestoreFocus_False_PlacesHostTarget_390()
        => await OverlayA11yPhase3Smoke.RunDrawerNoRestoreAsync(this, 390, 844, "wasm-drawer-no-restore-390");

    [TestMethod]
    public async Task ModalTabEscape_TabFromBody_WrapsIntoTheModal_1440()
        => await OverlayA11yPhase3Smoke.RunModalTabAsync(this, 1440, 1000, "wasm-modal-tab-1440");

    [TestMethod]
    public async Task ModalTabEscape_TabFromBody_WrapsIntoTheModal_390()
        => await OverlayA11yPhase3Smoke.RunModalTabAsync(this, 390, 844, "wasm-modal-tab-390");

    [TestMethod]
    public async Task DrawerTabEscape_TabFromBody_WrapsIntoTheDrawer_1440()
        => await OverlayA11yPhase3Smoke.RunDrawerTabAsync(this, 1440, 1000, "wasm-drawer-tab-1440");

    [TestMethod]
    public async Task DrawerTabEscape_TabFromBody_WrapsIntoTheDrawer_390()
        => await OverlayA11yPhase3Smoke.RunDrawerTabAsync(this, 390, 844, "wasm-drawer-tab-390");

    [TestMethod]
    public async Task DrawerDialog_TabStaysInTopDialog_1440()
        => await OverlayA11yPhase3Smoke.RunDrawerDialogTabAsync(this, 1440, 1000, "wasm-drawer-dialog-tab-1440");

    [TestMethod]
    public async Task DrawerDialog_TabStaysInTopDialog_390()
        => await OverlayA11yPhase3Smoke.RunDrawerDialogTabAsync(this, 390, 844, "wasm-drawer-dialog-tab-390");

    [TestMethod]
    public async Task RestoreFocusMultiId_FirstLiveIdWins_1440()
        => await OverlayA11yPhase3Smoke.RunMultiIdAsync(this, 1440, 1000, "wasm-restore-multi-id-1440");

    [TestMethod]
    public async Task RestoreFocusMultiId_FirstLiveIdWins_390()
        => await OverlayA11yPhase3Smoke.RunMultiIdAsync(this, 390, 844, "wasm-restore-multi-id-390");

    [TestMethod]
    public async Task LateFieldDialog_MovesFocusOnceTheFieldAppears_1440()
        => await OverlayA11yPhase3Smoke.RunLateFieldAsync(this, 1440, 1000, "wasm-late-field-1440");

    [TestMethod]
    public async Task NoScopeDropdownAuto_At390_NeverMountsAPopover()
        => await OverlayA11yPhase3Smoke.RunAutoNoPopoverFlashAsync(this, "wasm-auto-no-popover-390");
}

/// <summary>The same Fáze 3 overlay a11y contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class OverlayA11yPhase3ServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task DialogTabEscape_TabFromBody_WrapsIntoTheDialog()
        => await OverlayA11yPhase3Smoke.RunDialogTabAsync(this, 1440, 1000, "server-dialog-tab-1440");

    [TestMethod]
    public async Task DrawerRestoreFocus_DefaultTrue_ReturnsToOpener()
        => await OverlayA11yPhase3Smoke.RunDrawerRestoreAsync(this, 1440, 1000, "server-drawer-restore-1440");

    [TestMethod]
    public async Task RestoreFocusMultiId_FirstLiveIdWins()
        => await OverlayA11yPhase3Smoke.RunMultiIdAsync(this, 1440, 1000, "server-restore-multi-id-1440");

    [TestMethod]
    public async Task LateFieldDialog_MovesFocusOnceTheFieldAppears()
        => await OverlayA11yPhase3Smoke.RunLateFieldAsync(this, 1440, 1000, "server-late-field-1440");

    [TestMethod]
    public async Task NoScopeDropdownAuto_At390_NeverMountsAPopover()
        => await OverlayA11yPhase3Smoke.RunAutoNoPopoverFlashAsync(this, "server-auto-no-popover-390");
}

/// <summary>The same Fáze 3 overlay a11y contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class OverlayA11yPhase3InteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task DialogTabEscape_TabFromBody_WrapsIntoTheDialog()
        => await OverlayA11yPhase3Smoke.RunDialogTabAsync(this, 1440, 1000, "auto-dialog-tab-1440");

    [TestMethod]
    public async Task DrawerRestoreFocus_DefaultTrue_ReturnsToOpener()
        => await OverlayA11yPhase3Smoke.RunDrawerRestoreAsync(this, 1440, 1000, "auto-drawer-restore-1440");

    [TestMethod]
    public async Task RestoreFocusMultiId_FirstLiveIdWins()
        => await OverlayA11yPhase3Smoke.RunMultiIdAsync(this, 1440, 1000, "auto-restore-multi-id-1440");

    [TestMethod]
    public async Task LateFieldDialog_MovesFocusOnceTheFieldAppears()
        => await OverlayA11yPhase3Smoke.RunLateFieldAsync(this, 1440, 1000, "auto-late-field-1440");

    [TestMethod]
    public async Task NoScopeDropdownAuto_At390_NeverMountsAPopover()
        => await OverlayA11yPhase3Smoke.RunAutoNoPopoverFlashAsync(this, "auto-auto-no-popover-390");
}

internal static class OverlayA11yPhase3Smoke
{
    private const string Route = "/modal-dialog";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";

    private static string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "overlay-a11y-f3");

    public static async Task RunDialogTabAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            await page.GetByTestId("open-basic-dialog").ClickAsync();
            var dialog = page.GetByRole(AriaRole.Dialog);
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, "[role='dialog'], [role='alertdialog']");

            await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
            await page.WaitForFunctionAsync(
                "() => !document.activeElement || document.activeElement === document.body",
                null,
                new PageWaitForFunctionOptions { Timeout = 5_000 });

            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync(
                """
                () => {
                    const el = document.activeElement;
                    if (!el) return false;
                    const dialog = el.closest('[role="dialog"], [role="alertdialog"]');
                    return !!dialog;
                }
                """,
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            var violations = await RunAxeOnDialogAsync(page);
            Assert.AreEqual(0, violations.Length,
                $"open dialog after Tab-from-body must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");
            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunModalTabAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            await page.GetByTestId("open-basic-modal").ClickAsync();
            var overlay = page.Locator(".tm-modal-overlay");
            await overlay.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, "[role='dialog'], [role='alertdialog']");

            await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
            await page.WaitForFunctionAsync(
                "() => !document.activeElement || document.activeElement === document.body",
                null,
                new PageWaitForFunctionOptions { Timeout = 5_000 });

            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync(
                """
                () => {
                    const el = document.activeElement;
                    return !!el && !!el.closest('.tm-modal, [role="dialog"], [role="alertdialog"]');
                }
                """,
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunDrawerTabAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            var opener = page.GetByTestId("open-restore-drawer");
            await opener.ScrollIntoViewIfNeededAsync();
            await opener.ClickAsync();

            var drawer = page.GetByRole(AriaRole.Dialog, new() { Name = "Restoring drawer" });
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-drawer__panel");

            await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
            await page.WaitForFunctionAsync(
                "() => !document.activeElement || document.activeElement === document.body",
                null,
                new PageWaitForFunctionOptions { Timeout = 5_000 });

            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync(
                """
                () => {
                    const el = document.activeElement;
                    return !!el && !!el.closest('.tm-drawer, [role="dialog"]');
                }
                """,
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunDrawerDialogTabAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            await page.GetByTestId("open-drawer-dialog").ClickAsync();
            var drawer = page.Locator(".tm-drawer");
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            await page.GetByTestId("drawer-open-dialog").ClickAsync();
            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Dialog over the drawer" });
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, "[role='dialog'], [role='alertdialog']");

            await page.WaitForFunctionAsync(
                "() => document.activeElement && document.activeElement.closest('.tm-dialog') !== null",
                null, new PageWaitForFunctionOptions { Timeout = 15_000 });

            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync(
                "() => document.activeElement && document.activeElement.closest('.tm-dialog') !== null && document.activeElement.closest('.tm-drawer') === null",
                null, new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunDrawerRestoreAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            var opener = page.GetByTestId("open-restore-drawer");
            await opener.ScrollIntoViewIfNeededAsync();
            await opener.ClickAsync();

            var drawer = page.GetByRole(AriaRole.Dialog, new() { Name = "Restoring drawer" });
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-drawer__panel");

            var violations = await RunAxeOnDialogAsync(page);
            Assert.AreEqual(0, violations.Length,
                $"open restore drawer must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");

            await page.Keyboard.PressAsync("Escape");
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

            var marker = page.GetByTestId("restore-drawer-focus-restored");
            await marker.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            await page.WaitForFunctionAsync(
                "() => document.activeElement && document.activeElement.getAttribute('data-testid') === 'open-restore-drawer'",
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunDrawerNoRestoreAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            var opener = page.GetByTestId("open-no-restore-drawer");
            await opener.ScrollIntoViewIfNeededAsync();
            await opener.ClickAsync();

            var drawer = page.GetByRole(AriaRole.Dialog, new() { Name = "No-restore drawer" });
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-drawer__panel");

            await page.Keyboard.PressAsync("Escape");
            await drawer.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

            await page.WaitForFunctionAsync(
                """
                () => {
                    const el = document.activeElement;
                    if (!el) return false;
                    const id = el.getAttribute('data-testid');
                    return id === 'no-restore-host-target'
                        && id !== 'open-no-restore-drawer'
                        && el !== document.body;
                }
                """,
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunMultiIdAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            var opener = page.GetByTestId("open-multi-id-dialog");
            await opener.ScrollIntoViewIfNeededAsync();
            await opener.ClickAsync();

            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Multi-id restore" });
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, "[role='dialog'], [role='alertdialog']");

            await page.Keyboard.PressAsync("Escape");
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

            await page.WaitForFunctionAsync(
                "() => document.activeElement && document.activeElement.id === 'restore-multi-live'",
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunLateFieldAsync(PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            var opener = page.GetByTestId("open-late-field-dialog");
            await opener.ScrollIntoViewIfNeededAsync();
            await opener.ClickAsync();

            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Rename" });
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, "[role='dialog'], [role='alertdialog']");

            var field = page.GetByTestId("late-field-dialog-field");
            await field.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.WaitForFunctionAsync(
                "() => document.activeElement && document.activeElement.getAttribute('data-testid') === 'late-field-dialog-field'",
                null,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            var violations = await RunAxeOnDialogAsync(page);
            Assert.AreEqual(0, violations.Length,
                $"late-field dialog must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");
            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunAutoNoPopoverFlashAsync(PlaywrightTestBase test, string shotName)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            HasTouch = true,
            IsMobile = true,
            ViewportSize = new ViewportSize { Width = 390, Height = 844 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            """
            localStorage.setItem('tm-demo-culture', 'en');
            document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';
            window.__tmOverlayMounts = [];
            const start = () => {
                if (window.__tmOverlayMountObserver || !document.documentElement) return;
                const mo = new MutationObserver(records => {
                    for (const rec of records) {
                        for (const node of rec.addedNodes) {
                            if (!(node instanceof Element)) continue;
                            if (node.matches?.('.tm-overlay-panel') || node.querySelector?.('.tm-overlay-panel')) {
                                window.__tmOverlayMounts.push(Date.now());
                            }
                        }
                    }
                });
                mo.observe(document.documentElement, { childList: true, subtree: true });
                window.__tmOverlayMountObserver = mo;
            };
            if (document.documentElement) start();
            else document.addEventListener('DOMContentLoaded', start);
            """);
        var page = await context.NewPageAsync();
        try
        {
            // NoScopeLayout has no viewport scope: Auto must wait for the probe instead of
            // flashing InitialMode (desktop popover). Dashboard under MainLayout cannot prove that.
            await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}/overlay-no-scope");
            var trigger = page.Locator("[data-testid='noscope-dropdown'] .tm-dropdown-trigger");
            await trigger.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
            await page.EvaluateAsync("() => { window.__tmOverlayMounts = []; }");
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.TapAsync();

            var sheet = page.Locator(".tm-overlay-panel-sheet");
            await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");

            var popoverMounts = await page.EvaluateAsync<int>("() => (window.__tmOverlayMounts || []).length");
            Assert.AreEqual(0, popoverMounts,
                "Auto at 390×844 on /overlay-no-scope must never mount .tm-overlay-panel (OVERLAY-AUTO-NO-POPOVER-FLASH)");
            Assert.AreEqual(0, await page.Locator(".tm-overlay-panel").CountAsync());

            var violations = await RunAxeOnDialogAsync(page);
            Assert.AreEqual(0, violations.Length,
                $"noscope Auto dropdown sheet must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");
            // NoScopeLayout has no theme-toggle; light evidence is enough for this probe-path.
            await ShotAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static async Task<IPage> OpenPageAsync(PlaywrightTestBase test, int width, int height)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{Route}");
        var section = page.GetByTestId("drawer-restore-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();
        return page;
    }

    private static async Task ShotPairAsync(PlaywrightTestBase test, IPage page, string shotName)
    {
        await ShotAsync(test, page, shotName);
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null",
            null,
            new PageWaitForFunctionOptions { Timeout = 10_000 });
        await ShotAsync(test, page, $"{shotName}-dark");
    }

    private static async Task ShotAsync(PlaywrightTestBase test, IPage page, string shotName)
    {
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{shotName}.png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = false });
        Assert.IsTrue(File.Exists(path), $"the overlay-a11y screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }

    private static async Task<string[]> RunAxeOnDialogAsync(IPage page)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        return await page.EvaluateAsync<string[]>(
            """
            async () => {
                const host = document.querySelector('[role="dialog"], [role="alertdialog"]') || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'rule', values: ['aria-dialog-name', 'aria-allowed-attr'] },
                    resultTypes: ['violations']
                });
                return result.violations.map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """);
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
