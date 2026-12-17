using System.Text.Json.Serialization;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Overlay-busy contract (plan 48c82ec9 Fáze 2 / 3d804d82 Fáze 2). Demo
/// <c>/modal-dialog</c> section <c>dialog-busy-section</c>: <c>Busy</c> stamps
/// <c>aria-busy</c> on the trap root and Escape does not close. Un-busy (option
/// 2c) leaves focus on the root; real Tab/Shift+Tab (Playwright
/// <c>Keyboard.PressAsync</c>) move to the first/last tab stop and stay
/// inside. Axe (<c>aria-dialog-name</c>, <c>aria-allowed-attr</c>) and 1440/390
/// light+dark screenshots land in gitignored TestResults.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class DialogBusyE2ETests : WasmTestBase
{
    private const string Route = "/modal-dialog";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string BusyName = "Saving";

    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "dialog-busy");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent!;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    private async Task<IPage> OpenAsync(int width = 1440, int height = 1000, int? busyMs = null)
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        var url = busyMs is int ms ? $"{BaseUrl}{Route}?busyMs={ms}" : $"{BaseUrl}{Route}";
        await GotoAppReadyAsync(page, url);
        var section = page.GetByTestId("dialog-busy-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();
        return page;
    }

    private static async Task OpenAndLockAsync(IPage page, string openTestId, ILocator finish, string statusTestId)
    {
        await page.GetByTestId(openTestId).ClickAsync();
        await finish.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await finish.ClickAsync();
        await page.GetByTestId(statusTestId).GetByText("Saving…").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
    }

    private async Task ShotAsync(IPage page, string name)
    {
        await page.Mouse.MoveAsync(0, 0);
        await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
        await page.WaitForTimeoutAsync(250);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(ShotDir, $"{name}.png"),
            FullPage = false,
        });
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

    private static async Task AssertBusyNamedDialogAsync(IPage page, ILocator dialog, string label)
    {
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-busy"),
            $"{label}: Busy stamps aria-busy on the trap root (OVERLAY-BUSY-CONTRACT)");
        var violations = await RunAxeOnDialogAsync(page);
        Assert.AreEqual(0, violations.Length,
            $"open busy {label} must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");
    }

    [TestMethod]
    public async Task BusyDialog_StampsAriaBusy_AndEscapeDoesNotClose()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-dialog", page.GetByTestId("busy-dialog-ok"), "busy-dialog-status");
        var dialog = page.GetByTestId("busy-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-busy"),
            "Busy stamps aria-busy on the trap root (OVERLAY-BUSY-CONTRACT)");
        Assert.AreEqual("dialog", await dialog.GetAttributeAsync("role"));

        await page.Keyboard.PressAsync("Escape");
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy claims Escape — the dialog stays open");
    }

    [TestMethod]
    public async Task BusyModal_StampsAriaBusy_AndEscapeDoesNotClose()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-modal", page.Locator(".tm-modal-btn-ok"), "busy-modal-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Saving" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-busy"));
        await page.Keyboard.PressAsync("Escape");
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy claims Escape — the modal stays open");
    }

    [TestMethod]
    public async Task BusyDialog_Axe_HasNoDialogNameOrAllowedAttrViolations()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-dialog", page.GetByTestId("busy-dialog-ok"), "busy-dialog-status");
        var dialog = page.GetByTestId("busy-dialog-root");
        await AssertBusyNamedDialogAsync(page, dialog, "TmDialog");
        Assert.AreEqual("dialog", await dialog.GetAttributeAsync("role"));
        Assert.AreEqual(1, await page.GetByRole(AriaRole.Dialog, new() { Name = BusyName }).CountAsync(),
            "named role=dialog is on the first paint — no promote wait");
    }

    [TestMethod]
    public async Task BusyModal_Axe_HasNoDialogNameOrAllowedAttrViolations()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-modal", page.Locator(".tm-modal-btn-ok"), "busy-modal-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await AssertBusyNamedDialogAsync(page, dialog, "TmModal");
    }

    [TestMethod]
    public async Task BusyDrawer_Axe_HasNoDialogNameOrAllowedAttrViolations()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-drawer", page.GetByTestId("busy-drawer-finish"), "busy-drawer-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await AssertBusyNamedDialogAsync(page, dialog, "TmDrawer");
    }

    [TestMethod]
    public async Task BusyModal_OverlayClick_DoesNotClose()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-modal", page.Locator(".tm-modal-btn-ok"), "busy-modal-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Locator(".tm-modal-overlay").ClickAsync(new LocatorClickOptions { Position = new() { X = 4, Y = 4 } });
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy vetoes overlay click");
    }

    [TestMethod]
    public async Task BusyDrawer_EscapeDoesNotClose()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-drawer", page.GetByTestId("busy-drawer-finish"), "busy-drawer-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Keyboard.PressAsync("Escape");
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy claims Escape — the drawer stays open");
    }

    [TestMethod]
    public async Task BusyDrawer_OverlayClick_DoesNotClose()
    {
        var page = await OpenAsync(busyMs: 4000);
        await OpenAndLockAsync(page, "open-busy-drawer", page.GetByTestId("busy-drawer-finish"), "busy-drawer-status");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Locator(".tm-drawer__overlay").ClickAsync(new LocatorClickOptions { Position = new() { X = 4, Y = 4 } });
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy vetoes drawer overlay click");
    }

    [TestMethod]
    public async Task FinishSaving_UnBusyThenEscapeCloses()
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}{Route}?busyMs=200");
        var section = page.GetByTestId("dialog-busy-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();

        await page.GetByTestId("open-busy-dialog").ClickAsync();
        var dialog = page.GetByTestId("busy-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.GetByTestId("busy-dialog-ok").ClickAsync();
        await page.GetByTestId("busy-dialog-status").GetByText("Saved").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
        Assert.AreNotEqual("true", await dialog.GetAttributeAsync("aria-busy"),
            "un-busy omits aria-busy; overlay stays open so the host can close");

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
    }

    [TestMethod]
    public async Task FinishSaving_ModalUnBusyThenEscapeAndCloseButtonClose()
    {
        var page = await OpenAsync(busyMs: 200);
        await page.GetByTestId("open-busy-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Locator(".tm-modal-btn-ok").ClickAsync();
        await page.GetByTestId("busy-modal-status").GetByText("Saved").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
        Assert.AreNotEqual("true", await dialog.GetAttributeAsync("aria-busy"),
            "un-busy omits aria-busy; overlay stays open so the host can close");

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });

        await page.GetByTestId("open-busy-modal").ClickAsync();
        dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Locator(".tm-modal-btn-ok").ClickAsync();
        await page.GetByTestId("busy-modal-status").GetByText("Saved").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
        await page.Locator(".tm-modal-close").ClickAsync();
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
    }

    [TestMethod]
    public async Task FinishSaving_DrawerUnBusyThenEscapeAndCloseButtonClose()
    {
        var page = await OpenAsync(busyMs: 200);
        await page.GetByTestId("open-busy-drawer").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.GetByTestId("busy-drawer-finish").ClickAsync();
        await page.GetByTestId("busy-drawer-status").GetByText("Saved").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
        Assert.AreNotEqual("true", await dialog.GetAttributeAsync("aria-busy"),
            "un-busy omits aria-busy; overlay stays open so the host can close");

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });

        await page.GetByTestId("open-busy-drawer").ClickAsync();
        dialog = page.GetByRole(AriaRole.Dialog, new() { Name = BusyName });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.GetByTestId("busy-drawer-finish").ClickAsync();
        await page.GetByTestId("busy-drawer-status").GetByText("Saved").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 10_000 });
        await page.Locator(".tm-drawer__close").ClickAsync();
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
    }

    [TestMethod]
    public async Task BusyDialog_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDialogAsync(this);

    [TestMethod]
    public async Task BusyModal_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunModalAsync(this);

    [TestMethod]
    public async Task BusyDrawer_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDrawerAsync(this);

    [TestMethod]
    public async Task FinishSaving_ParksFocusOnDialogRoot()
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}{Route}?busyMs=4000");
        var section = page.GetByTestId("dialog-busy-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();

        await page.GetByTestId("open-busy-dialog").ClickAsync();
        var dialog = page.GetByTestId("busy-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.GetByTestId("busy-dialog-ok").ClickAsync();
        await page.WaitForFunctionAsync(
            """() => document.querySelector('[data-testid="busy-dialog-root"]')?.getAttribute('aria-busy') === 'true'""");
        var role = await page.EvaluateAsync<string>(
            """() => document.activeElement?.closest('[role="dialog"], [role="alertdialog"]') === document.activeElement ? document.activeElement.getAttribute('role') : document.activeElement?.tagName""");
        Assert.AreEqual("dialog", role,
            "Busy false→true parks focus on the [role=dialog] trap root after the render that stamps aria-busy");
    }

    [TestMethod]
    public async Task BusyDialog_Screenshots_1440And390_LightAndDark()
    {
        foreach (var (width, height, size) in new[] { (1440, 1000, "1440"), (390, 844, "390") })
        {
            // One WASM boot per viewport; switch theme in-page. Four cold boots plus
            // the 4 s busy windows starve later GotoAppReady (boot-gate timeout).
            var page = await OpenAsync(width, height, busyMs: 4000);
            try
            {
                foreach (var theme in new[] { "light", "dark" })
                {
                    await EnsureDemoThemeAsync(page, theme);

                    await OpenAndLockAsync(page, "open-busy-dialog", page.GetByTestId("busy-dialog-ok"), "busy-dialog-status");
                    await ShotAsync(page, $"busy-dialog-{size}-{theme}");
                    await page.GetByTestId("busy-dialog-status").GetByText("Saved").WaitForAsync(
                        new LocatorWaitForOptions { Timeout = 10_000 });
                    await page.Keyboard.PressAsync("Escape");
                    await page.GetByTestId("busy-dialog-root").WaitForAsync(
                        new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });

                    await OpenAndLockAsync(page, "open-busy-modal", page.Locator(".tm-modal-btn-ok"), "busy-modal-status");
                    await ShotAsync(page, $"busy-modal-{size}-{theme}");
                    await page.GetByTestId("busy-modal-status").GetByText("Saved").WaitForAsync(
                        new LocatorWaitForOptions { Timeout = 10_000 });
                    await page.Locator(".tm-modal-close").ClickAsync();
                    await page.GetByRole(AriaRole.Dialog, new() { Name = BusyName }).WaitForAsync(
                        new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });

                    await OpenAndLockAsync(page, "open-busy-drawer", page.GetByTestId("busy-drawer-finish"), "busy-drawer-status");
                    await ShotAsync(page, $"busy-drawer-{size}-{theme}");
                    await page.GetByTestId("busy-drawer-status").GetByText("Saved").WaitForAsync(
                        new LocatorWaitForOptions { Timeout = 10_000 });
                    await page.Locator(".tm-drawer__close").ClickAsync();
                    await page.GetByRole(AriaRole.Dialog, new() { Name = BusyName }).WaitForAsync(
                        new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
                }
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
    }
}

/// <summary>Busy overlay lock on the Blazor Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class DialogBusyServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task BusyDialog_Renders_On_The_Server_Host()
        => await DialogBusySmoke.RunAsync(this);

    [TestMethod]
    public async Task BusyDialog_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDialogAsync(this);

    [TestMethod]
    public async Task BusyModal_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunModalAsync(this);

    [TestMethod]
    public async Task BusyDrawer_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDrawerAsync(this);
}

/// <summary>Busy overlay lock on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class DialogBusyInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task BusyDialog_Renders_On_The_InteractiveAuto_Host()
        => await DialogBusySmoke.RunAsync(this);

    [TestMethod]
    public async Task BusyDialog_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDialogAsync(this);

    [TestMethod]
    public async Task BusyModal_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunModalAsync(this);

    [TestMethod]
    public async Task BusyDrawer_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab()
        => await DialogBusyTrapRoot.RunDrawerAsync(this);
}

/// <summary>
/// Plan 3d804d82 Fáze 2 / BF-2.19.1-UPSTREAM-API option 2c: Busy parks on the
/// <c>.tm-focus-scope</c> root; un-busy leaves it there; real Tab/Shift+Tab from
/// that root (Playwright <c>Keyboard.PressAsync</c>, trusted keyboard input)
/// move to the first/last tab stop and stay inside.
/// </summary>
internal static class DialogBusyTrapRoot
{
    private const string Route = "/modal-dialog";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";

    private static readonly Surface Dialog = new(
        "TmDialog",
        "open-busy-dialog",
        page => page.GetByTestId("busy-dialog-ok"),
        "busy-dialog-status",
        "[data-testid='busy-dialog-root']");

    private static readonly Surface Modal = new(
        "TmModal",
        "open-busy-modal",
        page => page.Locator(".tm-modal-btn-ok"),
        "busy-modal-status",
        ".tm-modal-overlay .tm-focus-scope");

    private static readonly Surface Drawer = new(
        "TmDrawer",
        "open-busy-drawer",
        page => page.GetByTestId("busy-drawer-finish"),
        "busy-drawer-status",
        ".tm-drawer.tm-focus-scope");

    public static Task RunDialogAsync(PlaywrightTestBase test) => RunSurfaceAsync(test, Dialog);

    public static Task RunModalAsync(PlaywrightTestBase test) => RunSurfaceAsync(test, Modal);

    public static Task RunDrawerAsync(PlaywrightTestBase test) => RunSurfaceAsync(test, Drawer);

    private static async Task RunSurfaceAsync(PlaywrightTestBase test, Surface surface)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        try
        {
            await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{Route}?busyMs=1200");
            var section = page.GetByTestId("dialog-busy-section");
            await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 90_000 });
            await section.ScrollIntoViewIfNeededAsync();

            await page.GetByTestId(surface.OpenTestId).ClickAsync();
            var root = page.Locator(surface.RootSelector);
            await root.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            Assert.IsTrue(
                await root.EvaluateAsync<bool>("el => el.classList.contains('tm-focus-scope')"),
                $"{surface.Label}: trap root is .tm-focus-scope");

            var finish = surface.Finish(page);
            await finish.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await finish.ClickAsync();

            await page.WaitForFunctionAsync(
                @"sel => {
                    const el = document.querySelector(sel);
                    return !!el
                        && el.getAttribute('aria-busy') === 'true'
                        && document.activeElement === el;
                }",
                surface.RootSelector,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            await page.GetByTestId(surface.StatusTestId).GetByText("Saved").WaitForAsync(
                new LocatorWaitForOptions { Timeout = 15_000 });
            await page.WaitForFunctionAsync(
                @"sel => {
                    const el = document.querySelector(sel);
                    return !!el
                        && el.getAttribute('aria-busy') !== 'true'
                        && document.activeElement === el;
                }",
                surface.RootSelector,
                new PageWaitForFunctionOptions { Timeout = 15_000 });

            var parked = await SnapshotAsync(root);
            Assert.IsTrue(parked.ActiveIsRoot,
                $"{surface.Label}: option 2c — un-busy leaves focus on the trap root (was {parked.Active})");
            Assert.IsFalse(parked.ActiveIsBody, $"{surface.Label}: un-busy must not drop focus to body");

            var violations = await RunAxeOnDialogAsync(page);
            Assert.AreEqual(0, violations.Length,
                $"{surface.Label} after un-busy must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");

            // Natural un-busy park already left focus on the root — no root.focus() here.
            await page.Keyboard.PressAsync("Shift+Tab");
            var afterShift = await SnapshotAsync(root);
            Assert.IsFalse(afterShift.ActiveIsBody,
                $"{surface.Label}: Shift+Tab from the trap root must not land on body (was {afterShift.Active})");
            Assert.IsTrue(afterShift.Inside,
                $"{surface.Label}: Shift+Tab from the trap root stays inside (was {afterShift.Active})");
            Assert.IsTrue(afterShift.IsLast,
                $"{surface.Label}: Shift+Tab from the trap root lands on the last tab stop (active={afterShift.Active}, last={afterShift.Last}, first={afterShift.First})");

            await root.EvaluateAsync("el => el.focus()");
            await page.WaitForFunctionAsync(
                "sel => document.activeElement === document.querySelector(sel)",
                surface.RootSelector,
                new PageWaitForFunctionOptions { Timeout = 5_000 });
            await page.Keyboard.PressAsync("Tab");
            var afterTab = await SnapshotAsync(root);
            Assert.IsTrue(afterTab.Inside,
                $"{surface.Label}: Tab from the trap root stays inside (was {afterTab.Active})");
            Assert.IsTrue(afterTab.IsFirst,
                $"{surface.Label}: Tab from the trap root lands on the first tab stop (active={afterTab.Active}, first={afterTab.First}, last={afterTab.Last})");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static Task<FocusSnap> SnapshotAsync(ILocator root)
        => root.EvaluateAsync<FocusSnap>(
            """
            el => {
                const FOCUSABLE = [
                    'a[href]', 'button:not([disabled])', 'textarea:not([disabled])',
                    'input:not([disabled]):not([type="hidden"])', 'select:not([disabled])',
                    'audio[controls]', 'video[controls]', '[contenteditable]:not([contenteditable="false"])',
                    '[tabindex]:not([tabindex="-1"])'
                ].join(',');
                const describe = node => {
                    if (!node) return '(null)';
                    if (node === document.body) return 'body';
                    const tag = (node.tagName || '?').toLowerCase();
                    const tid = node.getAttribute && node.getAttribute('data-testid');
                    if (tid) return tag + '[data-testid=' + tid + ']';
                    const raw = typeof node.className === 'string' ? node.className.trim() : '';
                    return tag + (raw ? '.' + raw.split(/\s+/).join('.') : '');
                };
                const stops = Array.from(el.querySelectorAll(FOCUSABLE)).filter(node => {
                    if (node.offsetParent === null || node.hasAttribute('disabled')) return false;
                    const ti = node.getAttribute('tabindex');
                    if (ti === null) return true;
                    const n = Number.parseInt(ti, 10);
                    return Number.isNaN(n) || n >= 0;
                });
                const active = document.activeElement;
                const first = stops[0] || null;
                const last = stops.length ? stops[stops.length - 1] : null;
                return {
                    activeIsRoot: active === el,
                    activeIsBody: active === document.body,
                    inside: !!(active && el.contains(active) && active !== document.body),
                    isFirst: active === first,
                    isLast: active === last,
                    active: describe(active),
                    first: describe(first),
                    last: describe(last),
                    stopCount: stops.length
                };
            }
            """);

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

    private sealed record Surface(
        string Label,
        string OpenTestId,
        Func<IPage, ILocator> Finish,
        string StatusTestId,
        string RootSelector);

    private sealed class FocusSnap
    {
        [JsonPropertyName("activeIsRoot")]
        public bool ActiveIsRoot { get; set; }

        [JsonPropertyName("activeIsBody")]
        public bool ActiveIsBody { get; set; }

        [JsonPropertyName("inside")]
        public bool Inside { get; set; }

        [JsonPropertyName("isFirst")]
        public bool IsFirst { get; set; }

        [JsonPropertyName("isLast")]
        public bool IsLast { get; set; }

        [JsonPropertyName("active")]
        public string? Active { get; set; }

        [JsonPropertyName("first")]
        public string? First { get; set; }

        [JsonPropertyName("last")]
        public string? Last { get; set; }

        [JsonPropertyName("stopCount")]
        public int StopCount { get; set; }
    }
}

internal static class DialogBusySmoke
{
    public static async Task RunAsync(PlaywrightTestBase test)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}/modal-dialog?busyMs=4000");
        var section = page.GetByTestId("dialog-busy-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 90_000 });
        await section.ScrollIntoViewIfNeededAsync();

        await page.GetByTestId("open-busy-dialog").ClickAsync();
        await page.GetByTestId("busy-dialog-ok").ClickAsync();
        await page.GetByTestId("busy-dialog-status").GetByText("Saving…").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 15_000 });
        var dialog = page.GetByTestId("busy-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-busy"));

        await page.Keyboard.PressAsync("Escape");
        await page.WaitForTimeoutAsync(400);
        Assert.IsTrue(await dialog.IsVisibleAsync(), "Busy claims Escape on every host");
    }
}
