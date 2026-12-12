using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// F3: anchored panels present as a bottom sheet on a narrow viewport and as the anchored popover
/// otherwise — against the real demo components at 1440 / 1024 / 390. The 390 leg runs with touch
/// emulation; screenshots are viewport-sized because a full-page capture resets touch emulation.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class OverlayMobilePresentationE2ETests : WasmTestBase
{
    private static readonly string ShotDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "TestResults", "f3-mobile-presentation");

    private async Task<IPage> OpenOverlayPageAsync(int width, int height = 844, bool touch = false, string culture = "en")
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            HasTouch = touch,
            IsMobile = touch,
            ViewportSize = new ViewportSize { Width = width, Height = height },
            IgnoreHTTPSErrors = true,
            Locale = culture + "-US",
        });
        // The demo's default culture follows the browser — pin it so the localized Done label is
        // deterministic.
        await context.AddInitScriptAsync(
            $"""
            localStorage.setItem('tm-demo-culture', '{culture}');
            document.cookie = 'tm-demo-culture={culture};path=/;max-age=31536000;samesite=lax';
            """);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/overlay");
        return page;
    }

    private static async Task<string> ShootAsync(IPage page, string name)
    {
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{name}.png");
        // FullPage resets touch emulation; a viewport shot keeps (pointer: coarse) honest.
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = path,
            FullPage = false,
            Timeout = 60_000,
        });
        return path;
    }

    private static async Task AssertCoarsePointerStillMatchesAsync(IPage page)
    {
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => matchMedia('(pointer: coarse)').matches"),
            "a viewport screenshot must not reset touch emulation — (pointer: coarse) still expected");
    }

    private static async Task<string> ActiveElementDescriptionAsync(IPage page)
    {
        return await page.EvaluateAsync<string>(
            """
            () => {
                const a = document.activeElement;
                if (!a) return '(null)';
                return a.tagName.toLowerCase() + '.' + (a.className || '').toString().trim().split(/\s+/).join('.');
            }
            """);
    }

    [TestMethod]
    [DataRow(1440, 900)]
    [DataRow(1024, 768)]
    public async Task Dropdown_AtDesktopWidths_OpensAsAnchoredPopover(int width, int height)
    {
        var page = await OpenOverlayPageAsync(width, height);
        try
        {
            var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.ClickAsync();

            var menu = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-menu");
            await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

            // Popover contract: a live top-layer panel anchored below the trigger, no sheet anywhere.
            Assert.IsTrue(await menu.EvaluateAsync<bool>("el => el.matches(':popover-open')"),
                "at desktop widths the menu must stay a top-layer popover");
            Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet").CountAsync(),
                "no sheet may render at desktop widths");

            var triggerBox = await trigger.BoundingBoxAsync();
            var menuBox = await menu.BoundingBoxAsync();
            Assert.IsNotNull(triggerBox);
            Assert.IsNotNull(menuBox);
            Assert.IsTrue(menuBox!.Y >= triggerBox!.Y + triggerBox.Height - 1,
                $"the popover must sit at/below the trigger (menu {menuBox.Y}, trigger bottom {triggerBox.Y + triggerBox.Height})");

            await ShootAsync(page, $"{width}-dropdown-popover");
            await page.Keyboard.PressAsync("Escape");
            await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task Dropdown_At390_OpensAsBottomSheet_WithTitleAndDone()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();

        // The same menu is a content-height bottom sheet, titled with the trigger text.
        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.IsTrue(await page.EvaluateAsync<bool>(
            "() => { const s = document.querySelector('.tm-overlay-panel-sheet'); return !!s && s.classList.contains('tm-drawer--bottom') && s.classList.contains('tm-sheet'); }"),
            "the sheet must compose TmDrawer Position=Bottom");

        Assert.AreEqual("Export", await sheet.Locator(".tm-overlay-panel-sheet__title").InnerTextAsync());
        Assert.AreEqual("Done", (await sheet.Locator(".tm-overlay-panel-sheet__done").InnerTextAsync()).Trim());
        // The sheet dialog is named (title without a label is an axe failure).
        Assert.AreEqual("Export", await sheet.GetAttributeAsync("aria-label"));
        // Menu items render inside the sheet body, each a 44px tap target on the coarse pointer.
        Assert.AreEqual(3, await sheet.Locator(".tm-dropdown-item").CountAsync());
        var firstItemBox = await sheet.Locator(".tm-dropdown-item").First.BoundingBoxAsync();
        Assert.IsTrue(firstItemBox!.Height >= 44,
            $"a menu item must be a 44px tap target on touch, got {firstItemBox.Height}");
        // No floating popover in sheet mode. Host Class may land on sheet content
        // (.tm-overlay-panel-sheet__content.tm-dropdown-menu); the popover compound must not.
        Assert.AreEqual(0, await page.Locator(".tm-overlay-panel.tm-dropdown-menu").CountAsync());
        Assert.AreEqual(0, await page.Locator(".tm-overlay-panel:popover-open").CountAsync());
        Assert.AreEqual("true", await trigger.GetAttributeAsync("aria-expanded"));

        // The sheet panel spans the viewport width and, once the slide-up settles, is anchored to
        // its bottom edge (during the animation the transform shifts the rect — wait first).
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
        var panelBox = await sheet.Locator(".tm-drawer__panel").BoundingBoxAsync();
        Assert.IsNotNull(panelBox);
        Assert.IsTrue(panelBox!.X <= 1 && panelBox.Width >= 389,
            $"the sheet panel must be full-bleed at 390px (x {panelBox.X}, width {panelBox.Width})");
        Assert.IsTrue(Math.Abs(panelBox.Y + panelBox.Height - 844) <= 2,
            $"the sheet panel bottom must sit on the viewport bottom ({panelBox.Y + panelBox.Height})");

        await ShootAsync(page, "390-dropdown-sheet");
        await AssertCoarsePointerStillMatchesAsync(page);

        // Done closes without selecting and returns focus to the trigger.
        await sheet.Locator(".tm-overlay-panel-sheet__done").TapAsync();
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        Assert.AreEqual("false", await trigger.GetAttributeAsync("aria-expanded"));
        var active = await ActiveElementDescriptionAsync(page);
        Assert.IsTrue(active.Contains("tm-dropdown-trigger"),
            $"focus must return to the trigger after Done, got '{active}'");

        await ShootAsync(page, "390-dropdown-sheet-done-closed");
        await AssertCoarsePointerStillMatchesAsync(page);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task Dropdown_At390_Escape_ClosesSheet_AndReturnsFocus()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();

        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");

        await page.Keyboard.PressAsync("Escape");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });

        var active = await ActiveElementDescriptionAsync(page);
        Assert.IsTrue(active.Contains("tm-dropdown-trigger"),
            $"Escape must hand focus back to the trigger, got '{active}'");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task Popover_At390_OpensAsSheet_WithItsOwnTitle()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        await page.GetByTestId("overlay-mobile-popover").Locator(".tm-popover__trigger").TapAsync();

        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.AreEqual("Filter options", await sheet.Locator(".tm-overlay-panel-sheet__title").InnerTextAsync());
        Assert.IsTrue(await sheet.GetByText("Any content").IsVisibleAsync(),
            "the popover body content must render inside the sheet");
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
        await ShootAsync(page, "390-popover-sheet");
        await AssertCoarsePointerStillMatchesAsync(page);

        await page.Keyboard.PressAsync("Escape");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    /// <summary>
    /// The architect's stacking rule: a sheet opened inside a TmModal stays inside the modal's DOM
    /// (no teleport), stacks above the modal content, and the two focus traps nest — the first
    /// Escape closes the calendar sheet, the second closes the modal.
    /// </summary>
    [TestMethod]
    public async Task DatePicker_At390_InModalSheet_OpensNestedSheet()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        await page.GetByTestId("overlay-open-modal").TapAsync();
        var modal = page.Locator(".tm-modal-overlay");
        await modal.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });

        var trigger = page.Locator("[data-testid='overlay-datepicker'] .tm-date-picker-trigger");
        await trigger.EvaluateAsync("el => el.scrollIntoView({ block: 'center' })");
        await WaitForAnimationsToFinishAsync(page, ".tm-modal-overlay");
        await WaitForLayoutToSettleAsync(page,
            "[data-testid='overlay-datepicker'] .tm-date-picker-trigger, .tm-modal-overlay");
        await trigger.TapAsync();

        // The calendar popup presents as a sheet…
        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.AreEqual(2, await page.Locator(".tm-drawer--bottom, .tm-modal--sheet").CountAsync(),
            "modal sheet + calendar sheet");

        // …rendered INSIDE the modal's DOM (stacking — no teleport to the body root)…
        Assert.IsTrue(await page.EvaluateAsync<bool>(
            "() => !!document.querySelector('.tm-modal-overlay .tm-overlay-panel-sheet')"),
            "the calendar sheet must stay inside the modal's DOM");

        // …with the picker's label as its title and a live calendar inside.
        Assert.AreEqual("Date near the modal's bottom edge",
            await sheet.Locator(".tm-overlay-panel-sheet__title").InnerTextAsync());
        Assert.AreEqual(1, await sheet.Locator(".tm-calendar").CountAsync());

        await WaitForAnimationsToFinishAsync(page, ".tm-overlay-panel-sheet");
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
        await ShootAsync(page, "390-datepicker-nested-sheet");
        await AssertCoarsePointerStillMatchesAsync(page);

        // One gesture peels one layer: calendar first, modal second.
        await page.Keyboard.PressAsync("Escape");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        Assert.AreEqual(1, await modal.CountAsync(), "the modal must survive the calendar's Escape");

        await page.Keyboard.PressAsync("Escape");
        await modal.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    // ── F19: the sheet gesture runs on the shared pointer-drag helper ──────────
    // A swipe down the grabber dismisses a content sheet; Escape during a swipe cancels the drag
    // first (the sheet stays open) and only a second Escape closes it. Touch-typed pointer events
    // are dispatched in-page — what a finger sends. They carry real browser timestamps:
    // PointerEventInit has no timeStamp, so passing one does nothing.

    private static async Task SwipeSheetHandleAsync(IPage page, double dy, int steps = 12, int stepMs = 16)
    {
        await page.EvaluateAsync(
            """
            async ({ dy, steps, stepMs }) => {
                const root = document.querySelector('.tm-overlay-panel-sheet');
                const handle = root.querySelector('.tm-sheet__handle') ?? root.querySelector('.tm-drawer__header');
                const r = handle.getBoundingClientRect();
                const x = r.left + r.width / 2, y = r.top + r.height / 2;
                const fire = (type, offset) => handle.dispatchEvent(new PointerEvent(type, {
                    pointerId: 41, pointerType: 'touch', isPrimary: true, button: 0, buttons: 1,
                    clientX: x, clientY: y + offset, bubbles: true, cancelable: true,
                }));
                const wait = ms => new Promise(res => setTimeout(res, ms));
                fire('pointerdown', 0);
                for (let i = 1; i <= steps; i++) { await wait(stepMs); fire('pointermove', dy * i / steps); }
                await wait(stepMs);
                fire('pointerup', dy);
            }
            """, new Dictionary<string, object> { ["dy"] = dy, ["steps"] = steps, ["stepMs"] = stepMs });
    }

    [TestMethod]
    public async Task Dropdown_At390_SwipeDownOnHandle_DismissesTheSheet()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();
        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");

        // A 420px swipe down the grabber is a downward flick: a content sheet dismisses on it.
        await SwipeSheetHandleAsync(page, 420);
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        Assert.AreEqual("false", await trigger.GetAttributeAsync("aria-expanded"),
            "a swipe-dismiss closes the sheet the same way Done does");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    public async Task Dropdown_At390_EscapeMidSwipe_KeepsTheSheetOpen_ThenSecondEscapeClosesIt()
    {
        var page = await OpenOverlayPageAsync(390, 844, touch: true);
        try
        {
        var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();
        var sheet = page.Locator(".tm-overlay-panel-sheet");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        var panel = sheet.Locator(".tm-drawer__panel");
        await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");

        // Focus inside the sheet so the drawer's own Escape handling is armed for the second press.
        await sheet.Locator(".tm-dropdown-item").First.FocusAsync();

        // Finger down, drag live (no pointerup yet).
        await page.EvaluateAsync(
            """
            async () => {
                const root = document.querySelector('.tm-overlay-panel-sheet');
                const handle = root.querySelector('.tm-sheet__handle') ?? root.querySelector('.tm-drawer__header');
                const r = handle.getBoundingClientRect();
                const x = r.left + r.width / 2, y = r.top + r.height / 2;
                const fire = (type, offset) => handle.dispatchEvent(new PointerEvent(type, {
                    pointerId: 41, pointerType: 'touch', isPrimary: true, button: 0, buttons: 1,
                    clientX: x, clientY: y + offset, bubbles: true, cancelable: true,
                }));
                const wait = ms => new Promise(res => setTimeout(res, ms));
                fire('pointerdown', 0);
                for (let i = 1; i <= 6; i++) { await wait(32); fire('pointermove', 35 * i); }
            }
            """);
        Assert.IsTrue(await panel.EvaluateAsync<bool>(
            "el => /(^|;)\\s*height:/.test(el.getAttribute('style') ?? '')"),
            "the drag must be live before Escape (an inline height is written)");

        // The first Escape cancels the DRAG: the inline height rolls back, the sheet stays open,
        // and the key is consumed — it must not reach the drawer.
        await page.Keyboard.PressAsync("Escape");
        Assert.IsFalse(await panel.EvaluateAsync<bool>(
            "el => /(^|;)\\s*height:/.test(el.getAttribute('style') ?? '')"),
            "Escape rolls the drag back and clears the inline height");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5000 });

        // Release the (synthetic) finger — the cancelled gesture holds no session any more.
        await page.EvaluateAsync(
            """
            () => {
                const root = document.querySelector('.tm-overlay-panel-sheet');
                const handle = root.querySelector('.tm-sheet__handle') ?? root.querySelector('.tm-drawer__header');
                const r = handle.getBoundingClientRect();
                handle.dispatchEvent(new PointerEvent('pointerup', {
                    pointerId: 41, pointerType: 'touch', isPrimary: true, button: 0, buttons: 0,
                    clientX: r.left + r.width / 2, clientY: r.top + r.height / 2 + 210,
                    bubbles: true, cancelable: true,
                }));
            }
            """);

        // The second Escape reaches the drawer and closes the sheet.
        await page.Keyboard.PressAsync("Escape");
        await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    // ── Fáze 8b: Dashboard + UserMenu sheets, no popover chrome on sheet content ──

    private async Task<IPage> OpenDemoPageAsync(string path, int width, int height, bool touch, string theme = "light")
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            HasTouch = touch,
            IsMobile = touch,
            ViewportSize = new ViewportSize { Width = width, Height = height },
            IgnoreHTTPSErrors = true,
            Locale = "en-US",
            ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light,
        });
        await context.AddInitScriptAsync(
            """
            localStorage.setItem('tm-demo-culture', 'en');
            document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';
            """);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}{path}");
        await EnsureDemoThemeAsync(page, theme);
        return page;
    }

    private static async Task AssertSheetContentHasNoPopoverChromeAsync(IPage page, string hostClass)
    {
        var content = page.Locator($".tm-overlay-panel-sheet__content.{hostClass}");
        await content.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        var chrome = await content.EvaluateAsync<string[]>(
            """
            el => {
                const s = getComputedStyle(el);
                return [s.boxShadow, s.borderTopWidth];
            }
            """);
        Assert.IsTrue(chrome[0] is "none" or "",
            $"{hostClass} sheet content must not inherit popover box-shadow, got '{chrome[0]}'");
        Assert.AreEqual("0px", chrome[1],
            $"{hostClass} sheet content must not inherit a popover border, got '{chrome[1]}'");
        Assert.AreEqual(0, await page.Locator($".tm-overlay-panel.{hostClass}").CountAsync(),
            "the popover compound must not mount in sheet mode");
    }

    [TestMethod]
    [DataRow(1440, 900, false, "light")]
    [DataRow(1440, 900, false, "dark")]
    [DataRow(390, 844, true, "light")]
    [DataRow(390, 844, true, "dark")]
    public async Task Dashboard_OpensAsPopoverOrSheet_WithoutPopoverChromeOnSheet(int width, int height, bool touch, string theme)
    {
        var page = await OpenDemoPageAsync("/dashboard", width, height, touch, theme);
        try
        {
            var trigger = page.Locator(".tm-dashboard-switcher").First;
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.ClickAsync();

            if (width <= 390)
            {
                var sheet = page.Locator(".tm-overlay-panel-sheet");
                await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
                await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
                await AssertSheetContentHasNoPopoverChromeAsync(page, "tm-dashboard-menu");
                await ShootAsync(page, $"{width}-dashboard-sheet-{theme}");
            }
            else
            {
                var menu = page.Locator(".tm-overlay-panel.tm-dashboard-menu");
                await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
                Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet").CountAsync());
                await ShootAsync(page, $"{width}-dashboard-popover-{theme}");
            }
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [DataRow(1440, 900, false, "light")]
    [DataRow(1440, 900, false, "dark")]
    [DataRow(390, 844, true, "light")]
    [DataRow(390, 844, true, "dark")]
    public async Task UserMenu_OpensAsPopoverOrSheet_WithoutPopoverChromeOnSheet(int width, int height, bool touch, string theme)
    {
        var page = await OpenDemoPageAsync("/app-shell", width, height, touch, theme);
        try
        {
            var trigger = page.GetByTestId("standalone-user-menu-trigger");
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.ClickAsync();

            if (width <= 390)
            {
                var sheet = page.Locator(".tm-overlay-panel-sheet");
                await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
                await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
                await AssertSheetContentHasNoPopoverChromeAsync(page, "tm-user-menu__panel");
                await ShootAsync(page, $"{width}-user-menu-sheet-{theme}");
            }
            else
            {
                var menu = page.Locator(".tm-overlay-panel.tm-user-menu__panel");
                await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
                Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet").CountAsync());
                await ShootAsync(page, $"{width}-user-menu-popover-{theme}");
            }
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [DataRow("light")]
    [DataRow("dark")]
    public async Task Dropdown_At390_SheetContent_HasNoPopoverChrome(string theme)
    {
        var page = await OpenDemoPageAsync("/overlay", 390, 844, touch: true, theme);
        try
        {
            var trigger = page.Locator("[data-testid='overlay-mobile-dropdown'] .tm-dropdown-trigger");
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.ClickAsync();
            var sheet = page.Locator(".tm-overlay-panel-sheet");
            await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
            await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
            await AssertSheetContentHasNoPopoverChromeAsync(page, "tm-dropdown-menu");
            await ShootAsync(page, $"390-dropdown-sheet-chrome-{theme}");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [DataRow("light")]
    [DataRow("dark")]
    public async Task ModelPicker_At390_SheetContent_HasNoPopoverChrome(string theme)
    {
        var page = await OpenDemoPageAsync("/model-picker", 390, 844, touch: true, theme);
        try
        {
            var trigger = page.Locator("[data-testid='model-picker-basic'] [data-testid='model-picker-trigger']");
            await trigger.ScrollIntoViewIfNeededAsync();
            await trigger.ClickAsync();
            var sheet = page.Locator(".tm-overlay-panel-sheet");
            await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
            await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
            await AssertSheetContentHasNoPopoverChromeAsync(page, "tm-model-picker__panel");
            await ShootAsync(page, $"390-model-picker-sheet-chrome-{theme}");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [DataRow("light")]
    [DataRow("dark")]
    public async Task DocumentFloatingPanel_At390_SheetContent_HasNoPopoverChrome(string theme)
    {
        var page = await OpenDemoPageAsync("/document-editor", 390, 844, touch: true, theme);
        try
        {
            // Phone ribbon has no Math tab (G2: equations are tablet-and-up). Insert → Table is the
            // floating panel that still opens as a sheet at 390.
            await DocumentEditorRedesignE2EHelpers.ClickRibbonAsync(page, "document-ribbon-tab-insert");
            await DocumentEditorRedesignE2EHelpers.ClickPopupItemAsync(page, "document-toolbar-table", "Table");
            var sheet = page.Locator(".tm-overlay-panel-sheet");
            await sheet.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
            await WaitForLayoutToSettleAsync(page, ".tm-overlay-panel-sheet");
            await AssertSheetContentHasNoPopoverChromeAsync(page, "tm-document-floating-panel");
            await ShootAsync(page, $"390-document-floating-sheet-chrome-{theme}");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }
}
