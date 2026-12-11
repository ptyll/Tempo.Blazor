using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Overlay a11y Fáze 4: popover in popover in modal (filter TmPopover → TmDatePicker)
/// and a composed submenu in TmDialog. Product JS is unchanged unless these go RED.
/// Screenshots land in gitignored TestResults. Each test closes its Playwright context.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class OverlayNestedTwoLevelsInModalWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_1440()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 1440, 1000, touch: false, "wasm-nested-kb-1440");

    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_390()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 390, 844, touch: true, "wasm-nested-kb-390");

    [TestMethod]
    public Task FilterDatePicker_Mouse_ClosesCorrectLayer_1440()
        => OverlayNestedTwoLevels.RunMouseAsync(this, 1440, 1000, touch: false, "wasm-nested-mouse-1440");

    [TestMethod]
    public Task FilterDatePicker_Mouse_DimmedClosesPopupsOnly_390()
        => OverlayNestedTwoLevels.RunMouseDimmedAsync(this, 390, 844, touch: true, "wasm-nested-mouse-390");

    [TestMethod]
    public Task DialogSubmenu_Keyboard_PeelsOneLayer_1440()
        => OverlayNestedTwoLevels.RunDialogSubmenuKeyboardAsync(this, 1440, 1000, "wasm-dialog-submenu-kb-1440");

    [TestMethod]
    public Task DialogSubmenu_Keyboard_PeelsOneLayer_390()
        => OverlayNestedTwoLevels.RunDialogSubmenuKeyboardAsync(this, 390, 844, "wasm-dialog-submenu-kb-390");

    [TestMethod]
    public Task FilterDatePicker_Axe_OpenTwoLevels_1440()
        => OverlayNestedTwoLevels.RunAxeAsync(this, 1440, 1000, "wasm-nested-axe-1440");
}

/// <summary>The same two-level contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class OverlayNestedTwoLevelsInModalServerE2ETests : ServerTestBase
{
    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_1440()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 1440, 1000, touch: false, "server-nested-kb-1440");

    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_390()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 390, 844, touch: true, "server-nested-kb-390");

    [TestMethod]
    public Task FilterDatePicker_Mouse_ClosesCorrectLayer_1440()
        => OverlayNestedTwoLevels.RunMouseAsync(this, 1440, 1000, touch: false, "server-nested-mouse-1440");

    [TestMethod]
    public Task FilterDatePicker_Mouse_DimmedClosesPopupsOnly_390()
        => OverlayNestedTwoLevels.RunMouseDimmedAsync(this, 390, 844, touch: true, "server-nested-mouse-390");
}

/// <summary>The same two-level contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class OverlayNestedTwoLevelsInModalInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_1440()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 1440, 1000, touch: false, "auto-nested-kb-1440");

    [TestMethod]
    public Task FilterDatePicker_Keyboard_PeelsOneLayer_390()
        => OverlayNestedTwoLevels.RunKeyboardAsync(this, 390, 844, touch: true, "auto-nested-kb-390");

    [TestMethod]
    public Task FilterDatePicker_Mouse_ClosesCorrectLayer_1440()
        => OverlayNestedTwoLevels.RunMouseAsync(this, 1440, 1000, touch: false, "auto-nested-mouse-1440");

    [TestMethod]
    public Task FilterDatePicker_Mouse_DimmedClosesPopupsOnly_390()
        => OverlayNestedTwoLevels.RunMouseDimmedAsync(this, 390, 844, touch: true, "auto-nested-mouse-390");
}

internal static class OverlayNestedTwoLevels
{
    private const string Route = "/overlay";

    private static string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "overlay-a11y-f4");

    public static async Task RunKeyboardAsync(
        PlaywrightTestBase test, int width, int height, bool touch, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch);
        try
        {
            await OpenModalAsync(page);
            await OpenFilterAsync(page);
            await OpenDatePickerAsync(page);
            await ExpectDescendantOfModalAsync(page, "[data-testid='overlay-nested-filter-datepicker'] .tm-calendar");
            await ShotPairAsync(test, page, shotName);

            await page.Keyboard.PressAsync("Escape");
            await ExpectDateClosedAsync(page);
            await ExpectFilterOpenAsync(page);
            await ExpectModalOpenAsync(page);

            await page.Keyboard.PressAsync("Escape");
            await ExpectFilterClosedAsync(page);
            await ExpectModalOpenAsync(page);

            await page.Keyboard.PressAsync("Escape");
            await ExpectModalClosedAsync(page);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunMouseAsync(
        PlaywrightTestBase test, int width, int height, bool touch, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch);
        try
        {
            await OpenModalAsync(page);
            await OpenFilterAsync(page);
            await OpenDatePickerAsync(page);

            // The calendar often flips over the filter body, so a visual click would hit
            // the inner panel. Dispatch pointerdown on the body itself — overlay.js keys
            // off event.target, not hit-testing. Do not click the outer trigger (Toggle).
            await DispatchPointerDownAsync(page.GetByTestId("overlay-nested-filter-body"));
            await ExpectDateClosedAsync(page);
            await ExpectFilterOpenAsync(page);
            await ExpectModalOpenAsync(page);

            await DispatchPointerDownAsync(page.GetByTestId("overlay-modal-body"));
            await ExpectFilterClosedAsync(page);
            await ExpectModalOpenAsync(page);

            await OpenFilterAsync(page);
            await DispatchPointerDownAsync(page.Locator(".tm-modal-overlay").First);
            await ExpectFilterClosedAsync(page);
            await ExpectModalOpenAsync(page);
            await ShotAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunMouseDimmedAsync(
        PlaywrightTestBase test, int width, int height, bool touch, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch);
        try
        {
            await OpenModalAsync(page);
            await OpenFilterAsync(page);
            await OpenDatePickerAsync(page);
            // 390 Auto presents both panels as TmDrawer sheets. overlay.js is not in
            // that path — a click on the innermost sheet backdrop peels one layer
            // (same as Escape). Do not click .tm-modal-overlay: that is the host.
            // The calendar sheet (not .Last — WASM can render another sheet after it)
            // and a click in the dimmed strip above the bottom panel, not the panel centre.
            var innerSheetOverlay = page.GetByTestId("overlay-nested-filter-datepicker")
                .Locator(".tm-overlay-panel-sheet .tm-drawer__overlay");
            await innerSheetOverlay.WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
            await innerSheetOverlay.ClickAsync(new LocatorClickOptions
            {
                Force = true,
                Position = new Position { X = 20, Y = 20 },
            });
            await ExpectDateClosedAsync(page);
            await ExpectFilterOpenAsync(page);
            await ExpectModalOpenAsync(page);
            await ShotAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunDialogSubmenuKeyboardAsync(
        PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch: width <= 390);
        try
        {
            await page.GetByTestId("overlay-open-dialog").ClickAsync();
            await page.Locator(".tm-modal-overlay").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            await ActivateTriggerWithKeyAsync(page, "overlay-dialog-menu", "Enter");
            await ExpectExpandedAsync(page, "overlay-dialog-menu", true);

            await ActivateTriggerWithKeyAsync(page, "overlay-dialog-submenu", "Space");
            await ExpectExpandedAsync(page, "overlay-dialog-submenu", true);
            await Assertions.Expect(page.GetByTestId("overlay-dialog-submenu-inbox")).ToBeVisibleAsync();

            var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
            Assert.AreEqual(0, violations.Length,
                $"open dialog submenu must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
            await ShotAsync(test, page, shotName);

            await page.Keyboard.PressAsync("Escape");
            await ExpectExpandedAsync(page, "overlay-dialog-submenu", false);
            await ExpectExpandedAsync(page, "overlay-dialog-menu", true);
            await ExpectModalOpenAsync(page);

            await page.Keyboard.PressAsync("Escape");
            await ExpectExpandedAsync(page, "overlay-dialog-menu", false);
            await ExpectModalOpenAsync(page);

            await ActivateTriggerWithKeyAsync(page, "overlay-dialog-menu", "Enter");
            await ExpectExpandedAsync(page, "overlay-dialog-menu", true);
            await ActivateTriggerWithKeyAsync(page, "overlay-dialog-submenu", "Space");
            await ExpectExpandedAsync(page, "overlay-dialog-submenu", true);

            await page.GetByTestId("overlay-dialog-submenu-inbox").ClickAsync();
            // Inbox closes both panels; the inner trigger lives in the outer
            // ChildContent, so it leaves the DOM with the outer panel.
            await ExpectExpandedAsync(page, "overlay-dialog-menu", false);
            await Assertions.Expect(page.GetByTestId("overlay-dialog-submenu")).ToHaveCountAsync(0);
            await ExpectModalOpenAsync(page);
            await Assertions.Expect(page.GetByTestId("overlay-dialog-submenu-result"))
                .ToContainTextAsync("Moved to Inbox.", new() { Timeout = 15_000 });

            await page.Keyboard.PressAsync("Escape");
            await ExpectModalClosedAsync(page);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunAxeAsync(
        PlaywrightTestBase test, int width, int height, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch: false);
        try
        {
            await OpenModalAsync(page);
            await OpenFilterAsync(page);
            await OpenDatePickerAsync(page);
            var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
            Assert.AreEqual(0, violations.Length,
                $"two-level in-modal popovers must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
            await ShotAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static async Task<IPage> OpenPageAsync(PlaywrightTestBase test, int width, int height, bool touch)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            HasTouch = touch,
            IsMobile = touch,
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{Route}");
        await page.GetByTestId("overlay-open-modal").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        return page;
    }

    private static async Task OpenModalAsync(IPage page)
    {
        await page.GetByTestId("overlay-open-modal").ClickAsync();
        await page.Locator(".tm-modal-overlay").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-modal-overlay");
    }

    private static async Task OpenFilterAsync(IPage page)
    {
        await ScrollAndClickAsync(OuterTrigger(page, "overlay-nested-filter"));
        await ExpectFilterOpenAsync(page);
        await ExpectDescendantOfModalAsync(page, "[data-testid='overlay-nested-filter']");
    }

    private static async Task OpenDatePickerAsync(IPage page)
    {
        await ScrollAndClickAsync(
            page.Locator("[data-testid='overlay-nested-filter-datepicker'] .tm-date-picker-trigger"));
        await ExpectDateOpenAsync(page);
        await ExpectDescendantOfModalAsync(page, "[data-testid='overlay-nested-filter-datepicker'] .tm-calendar");
    }

    private static async Task ScrollAndClickAsync(ILocator trigger)
    {
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync(new LocatorClickOptions { Force = true });
    }

    /// <summary>
    /// Activates a <c>div[role=button]</c> popover trigger with Enter (keydown) or
    /// Space (keyup) — no Force click. The trigger must already be in the page.
    /// </summary>
    private static async Task ActivateTriggerWithKeyAsync(IPage page, string testId, string key)
    {
        var trigger = OuterTrigger(page, testId);
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.FocusAsync();
        await page.Keyboard.PressAsync(key);
    }

    /// <summary>
    /// Fires a bubbling PointerEvent on <paramref name="locator"/> so overlay.js capture
    /// pointerdown sees that element as <c>event.target</c>, even when another top-layer
    /// panel visually covers it.
    /// </summary>
    private static async Task DispatchPointerDownAsync(ILocator locator)
    {
        await locator.EvaluateAsync(
            """
            el => el.dispatchEvent(new PointerEvent('pointerdown', {
                bubbles: true,
                cancelable: true,
                composed: true,
                pointerId: 1,
                pointerType: 'mouse',
                isPrimary: true,
                button: 0,
                buttons: 1
            }))
            """);
    }

    private static async Task ExpectFilterOpenAsync(IPage page)
        => await ExpectExpandedAsync(page, "overlay-nested-filter", true);

    private static async Task ExpectFilterClosedAsync(IPage page)
        => await ExpectExpandedAsync(page, "overlay-nested-filter", false);

    private static ILocator NestedCalendar(IPage page)
        => page.GetByTestId("overlay-nested-filter-datepicker").Locator(".tm-calendar");

    private static async Task ExpectDateOpenAsync(IPage page)
    {
        await NestedCalendar(page).WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    private static async Task ExpectDateClosedAsync(IPage page)
    {
        await NestedCalendar(page).WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }

    private static ILocator OuterTrigger(IPage page, string testId)
        => page.GetByTestId(testId).Locator(".tm-popover__trigger").First;

    private static async Task ExpectExpandedAsync(IPage page, string testId, bool expanded)
    {
        await Assertions.Expect(OuterTrigger(page, testId))
            .ToHaveAttributeAsync("aria-expanded", expanded ? "true" : "false",
                new() { Timeout = 15_000 });
    }

    private static async Task ExpectModalOpenAsync(IPage page)
    {
        var overlay = page.Locator(".tm-modal-overlay");
        await Assertions.Expect(overlay).ToHaveCountAsync(1);
        await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-modal-overlay");
        await Assertions.Expect(overlay).ToHaveCountAsync(1);
    }

    private static async Task ExpectModalClosedAsync(IPage page)
    {
        await page.Locator(".tm-modal-overlay").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }

    private static async Task ExpectDescendantOfModalAsync(IPage page, string selector)
    {
        Assert.IsTrue(
            await page.EvaluateAsync<bool>(
                "sel => !!document.querySelector('.tm-modal-overlay')?.querySelector(sel)",
                selector),
            $"{selector} must stay a descendant of .tm-modal-overlay (promote does not reparent)");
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
