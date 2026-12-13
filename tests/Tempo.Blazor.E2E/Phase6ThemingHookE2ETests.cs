using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// 2.17 Fáze 6 — computed styles of the approved theming hooks on the real demo.
/// Fine pointer first: dashboard switcher / toolbar buttons keep today's block size;
/// dropdown items stay content-height outside pointer:coarse and the sheet.
/// Opens through <see cref="PlaywrightTestBase.OpenAppPageAsync"/> (never
/// <c>browser.NewContextAsync</c>).
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class Phase6ThemingHookE2ETests : WasmTestBase
{
    private static Task PinCultureAsync(IBrowserContext context) =>
        context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");

    private Task<IPage> OpenAsync(string route, int width = 1440, int height = 900, bool touch = false) =>
        OpenAppPageAsync(
            $"{BaseUrl}{route}",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                HasTouch = touch,
                IsMobile = touch,
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
            },
            PinCultureAsync);

    [TestMethod]
    public async Task Dashboard_FinePointer_KeepsTodaysControlBlockSize()
    {
        var page = await OpenAsync("/dashboard");
        await page.Locator(".tm-dashboard-switcher").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<DashboardProbe>(
            """
            () => {
              const root = document.documentElement;
              const token = getComputedStyle(root).getPropertyValue('--tm-dashboard-control-min-height').trim();
              const switcher = document.querySelector('.tm-dashboard-switcher');
              const edit = document.querySelector('[data-testid="dashboard-edit"]');
              const s = getComputedStyle(switcher);
              const e = getComputedStyle(edit);
              return {
                token,
                switcherHeight: switcher.getBoundingClientRect().height,
                switcherMinBlock: s.minBlockSize,
                switcherHeightCss: s.height,
                editHeight: edit.getBoundingClientRect().height,
                editMinBlock: e.minBlockSize,
                pointerCoarse: matchMedia('(pointer: coarse)').matches,
              };
            }
            """);

        Assert.AreEqual("auto", probe.Token,
            "the published default is auto so fine-pointer size stays today's input-md box");
        Assert.IsFalse(probe.PointerCoarse, "this spec is the fine-pointer contract");
        Assert.AreEqual(38, probe.SwitcherHeight, 1.5,
            "fine-pointer switcher height stays 2.375rem (38px); a 44px default would be breaking");
        Assert.AreEqual(38, probe.EditHeight, 1.5,
            "toolbar .tm-btn on a fine pointer stays the medium button height, not --tm-touch-target");
        Assert.IsTrue(
            probe.SwitcherMinBlock is "auto" or "0px",
            $"min-block-size must stay auto (computed 0px), not a 44px floor; got {probe.SwitcherMinBlock}");
        Assert.AreNotEqual("44px", probe.SwitcherMinBlock);
    }

    [TestMethod]
    public async Task DropdownItem_FinePointer_StaysContentHeight_OutsideTheSheet()
    {
        var page = await OpenAsync("/overlay");
        var trigger = page.Locator("[data-testid='overlay-menu-dialog-dropdown'] .tm-dropdown-trigger");
        await trigger.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await trigger.ClickAsync();

        var menu = page.Locator("[data-testid='overlay-menu-dialog-dropdown'] .tm-dropdown-menu");
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        var probe = await page.EvaluateAsync<DropdownProbe>(
            """
            () => {
              const token = getComputedStyle(document.documentElement)
                .getPropertyValue('--tm-dropdown-item-min-height').trim();
              const item = document.querySelector('.tm-dropdown-item');
              const s = getComputedStyle(item);
              return {
                token,
                minHeight: s.minHeight,
                height: item.getBoundingClientRect().height,
                inSheet: !!item.closest('.tm-overlay-panel-sheet'),
                pointerCoarse: matchMedia('(pointer: coarse)').matches,
              };
            }
            """);

        Assert.AreEqual("auto", probe.Token);
        Assert.IsFalse(probe.PointerCoarse);
        Assert.IsFalse(probe.InSheet, "the overlay-menu-dialog dropdown is a popover, not a sheet");
        Assert.IsTrue(
            probe.MinHeight is "auto" or "0px",
            $"desktop always-44px was rejected; the base item keeps auto min-height, got {probe.MinHeight}");
        Assert.AreNotEqual("44px", probe.MinHeight);
        Assert.IsTrue(probe.Height < 40,
            $"a fine-pointer popover item must stay content-height, got {probe.Height:0}");
    }

    [TestMethod]
    public async Task SidebarActive_Wash_ReadsTheThemingHooks()
    {
        var page = await OpenAsync("/layout");
        await page.GetByTestId("sidebar-sectioned-demo").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<SidebarProbe>(
            """
            () => {
              const el = document.querySelector('[data-testid="sidebar-sectioned-demo"]')
                || document.querySelector('.tm-sidebar');
              const host = el.closest('[data-theme]') || document.documentElement;
              const token = getComputedStyle(host)
                .getPropertyValue('--tm-sidebar-item-active-bg').trim();
              const probe = document.createElement('div');
              probe.style.backgroundColor = 'var(--tm-sidebar-item-active-bg)';
              probe.style.color = 'var(--tm-sidebar-item-active-color)';
              host.appendChild(probe);
              const t = getComputedStyle(probe);
              const link = document.querySelector('[data-testid="sidebar-sectioned-demo"] .tm-sidebar-nav-item-active .tm-sidebar-nav-link');
              const s = link ? getComputedStyle(link) : null;
              const result = {
                tokenBg: token,
                computedBg: s ? s.backgroundColor : '',
                computedColor: s ? s.color : '',
                tokenBgResolved: t.backgroundColor,
                tokenColorResolved: t.color,
              };
              probe.remove();
              return result;
            }
            """);

        Assert.IsFalse(string.IsNullOrWhiteSpace(probe.TokenBg), "the active-wash token must be declared");
        Assert.AreEqual(probe.TokenBgResolved, probe.ComputedBg,
            "the AutoActive wash must paint --tm-sidebar-item-active-bg");
        Assert.AreEqual(probe.TokenColorResolved, probe.ComputedColor);
    }

    [TestMethod]
    public async Task ValidationSummary_UsesDangerTokens_InBothThemes()
    {
        var page = await OpenAsync("/forms");
        await page.Locator("main, .demo-section").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });
        // Probe the shipped stylesheet, not the FluentValidation demo submit path
        // (TmButton @onclick prevents native form submit). The class contract is
        // what Fáze 6 changed.
        await page.EvaluateAsync(
            """
            () => {
              if (document.getElementById('tm-phase6-summary-probe')) return;
              const host = document.querySelector('[data-theme]') || document.body;
              const el = document.createElement('div');
              el.id = 'tm-phase6-summary-probe';
              el.className = 'tm-validation-summary';
              el.innerHTML = '<h3 class="tm-validation-summary-title">probe</h3>'
                + '<ul class="tm-validation-summary-list"><li>Name is required</li></ul>';
              host.appendChild(el);
            }
            """);
        await page.Locator("#tm-phase6-summary-probe").WaitForAsync();

        var light = await ReadSummaryAsync(page);
        Assert.AreEqual(light.TokenSubtle, light.BackgroundComputed,
            "light summary fill must be --tm-color-danger-subtle, not a leftover hex");
        Assert.AreEqual("rgb(254, 242, 242)", light.BackgroundComputed,
            "light danger-subtle is the published #fef2f2 wash");
        Assert.AreEqual(light.TokenText, light.TitleComputed);
        Assert.AreEqual(light.TokenHover, light.ListComputed,
            "list ink is --tm-color-danger-hover (the pre-Fáze-6 #b91c1c), not the title's danger-text");

        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null && document.getElementById('tm-phase6-summary-probe')?.closest('[data-theme=\"dark\"]') !== null",
            null,
            new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(300);

        var dark = await ReadSummaryAsync(page);
        Assert.AreEqual(dark.TokenSubtle, dark.BackgroundComputed,
            "dark must inherit --tm-color-danger-subtle; the component-dark hex/rgba block is gone");
        Assert.AreEqual(dark.TokenText, dark.TitleComputed);
        Assert.AreEqual(dark.TokenHover, dark.ListComputed,
            "dark list ink is --tm-color-danger-hover (#fca5a5), the pre-Fáze-6 value");
        Assert.AreNotEqual(light.BackgroundComputed, dark.BackgroundComputed,
            "dark danger-subtle is a visible change from the light wash (CHANGELOG)");
    }

    [TestMethod]
    public async Task AlertActions_WrapAndCenter()
    {
        var page = await OpenAsync("/feedback");
        await page.Locator(".tm-alert__actions").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<AlertProbe>(
            """
            () => {
              const el = document.querySelector('.tm-alert__actions');
              const s = getComputedStyle(el);
              return { alignItems: s.alignItems, flexWrap: s.flexWrap, display: s.display };
            }
            """);

        Assert.AreEqual("flex", probe.Display);
        Assert.AreEqual("center", probe.AlignItems);
        Assert.AreEqual("wrap", probe.FlexWrap);
    }

    [TestMethod]
    public async Task AlertActions_WrapOntoMultipleRows_AtPhoneWidth()
    {
        var page = await OpenAsync("/feedback", width: 390, height: 844);
        await page.Locator(".tm-alert").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        await page.EvaluateAsync(
            """
            () => {
              if (document.getElementById('tm-phase6-alert-wrap-probe')) return;
              const host = document.querySelector('[data-theme]') || document.body;
              const el = document.createElement('div');
              el.id = 'tm-phase6-alert-wrap-probe';
              el.className = 'tm-alert tm-alert--soft tm-alert--info';
              el.innerHTML = '<div class="tm-alert__body">'
                + '<div class="tm-alert__title">probe</div>'
                + '<div class="tm-alert__actions">'
                + '<button type="button" class="tm-btn tm-btn-sm">Acknowledge this very long action</button>'
                + '<button type="button" class="tm-btn tm-btn-sm">Review the detailed incident report</button>'
                + '<button type="button" class="tm-btn tm-btn-sm">Dismiss and continue working anyway</button>'
                + '</div></div>';
              host.appendChild(el);
            }
            """);
        var probe = page.Locator("#tm-phase6-alert-wrap-probe");
        await probe.WaitForAsync();

        var geometry = await page.EvaluateAsync<AlertWrapProbe>(
            """
            () => {
              const alert = document.getElementById('tm-phase6-alert-wrap-probe');
              const actions = alert.querySelector('.tm-alert__actions');
              const buttons = [...actions.querySelectorAll('.tm-btn')];
              const alertBox = alert.getBoundingClientRect();
              const boxes = buttons.map(b => {
                const r = b.getBoundingClientRect();
                return { top: r.top, bottom: r.bottom, left: r.left, right: r.right };
              });
              const tops = [...new Set(boxes.map(b => Math.round(b.top)))];
              const inside = boxes.every(b =>
                b.left >= alertBox.left - 1
                && b.right <= alertBox.right + 1
                && b.top >= alertBox.top - 1
                && b.bottom <= alertBox.bottom + 1);
              return { buttonCount: buttons.length, rowCount: tops.length, inside };
            }
            """);

        Assert.IsTrue(geometry.ButtonCount >= 3, "the wrap probe mounts at least three long action labels");
        Assert.IsTrue(geometry.RowCount > 1,
            $"long action labels at 390 px must wrap onto more than one row, got {geometry.RowCount}");
        Assert.IsTrue(geometry.Inside, "wrapped action boxes must stay inside the alert");

        var shotDir = Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "phase6-theming");
        Directory.CreateDirectory(shotDir);
        var shotPath = Path.Combine(shotDir, "alert-actions-wrap-390.png");
        await probe.ScreenshotAsync(new LocatorScreenshotOptions { Path = shotPath });
        Assert.IsTrue(new FileInfo(shotPath).Length > 1024, "wrap screenshot looks empty");
    }

    // ── Fáze 11: scoped axe (target-size + color-contrast) on the four phase-6 surfaces at 1440
    // and 390, in BOTH themes. Computed-style assertions stay the primary contract (Pavel Q3:
    // no new PNG baselines) — this is the axe half of the deferred 01db2c1e/586b1727 items. ──

    [TestMethod]
    public async Task Faze6Surfaces_Axe_TargetSize_And_ColorContrast_1440_Light_And_Dark()
    {
        var page = await OpenAsync("/dashboard");
        await AssertFaze6AxeAsync(page, "1440 light", dark: false);
        await AssertFaze6AxeAsync(page, "1440 dark", dark: true);
        await page.CloseAsync();
    }

    [TestMethod]
    public async Task Faze6Surfaces_Axe_TargetSize_And_ColorContrast_390_Light_And_Dark()
    {
        var page = await OpenAsync("/dashboard", width: 390, height: 844);
        await AssertFaze6AxeAsync(page, "390 light", dark: false);
        await AssertFaze6AxeAsync(page, "390 dark", dark: true);
        await page.CloseAsync();
    }

    private async Task AssertFaze6AxeAsync(IPage page, string context, bool dark)
    {
        // /dashboard — the switcher and its toolbar controls (start here every pass: the method
        // walks through three more pages and the caller re-invokes it for the dark theme).
        await GotoAppReadyAsync(page, $"{BaseUrl}/dashboard");
        await page.Locator(".tm-dashboard-switcher").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });
        if (dark)
        {
            await ToggleDarkAsync(page);
        }
        var dashboard = await AxeScan.RunRulesAsync(
            page, ".tm-dashboard-switcher", "target-size", "color-contrast");
        Assert.AreEqual(0, dashboard.Length,
            $"dashboard switcher ({context}): {string.Join(" | ", dashboard)}");

        // /overlay — an OPEN dropdown menu. TmDropdown defaults to MobilePresentation.Auto, so at
        // 390 the same menu presents as the bottom sheet; both surfaces get the axe pass.
        await GotoAppReadyAsync(page, $"{BaseUrl}/overlay");
        var trigger = page.Locator("[data-testid='overlay-menu-dialog-dropdown'] .tm-dropdown-trigger");
        await trigger.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        if (dark)
        {
            await ToggleDarkAsync(page);
        }
        await trigger.ClickAsync();
        // OVERLAY-SHEET-CLASS: at 390 the sheet content also carries `.tm-dropdown-menu`, so
        // `.tm-dropdown-menu`.Or(`.tm-overlay-panel-sheet`) matches two nodes (strict-mode).
        // The popover compound and the sheet drawer are mutually exclusive.
        var sheet = page.Locator(".tm-overlay-panel-sheet");
        var popover = page.Locator(".tm-overlay-panel.tm-dropdown-menu");
        await Assertions.Expect(sheet.Or(popover)).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 15_000 });
        var dropdownHost = await sheet.IsVisibleAsync()
            ? ".tm-overlay-panel-sheet"
            : ".tm-overlay-panel.tm-dropdown-menu";
        var dropdown = await AxeScan.RunRulesAsync(page, dropdownHost, "target-size", "color-contrast");
        Assert.AreEqual(0, dropdown.Length,
            $"dropdown menu ({dropdownHost}, {context}): {string.Join(" | ", dropdown)}");
        await page.Keyboard.PressAsync("Escape");

        // /layout — the sidebar with its active-item wash.
        await GotoAppReadyAsync(page, $"{BaseUrl}/layout");
        var sidebarDemo = page.GetByTestId("sidebar-sectioned-demo");
        await sidebarDemo.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        if (dark)
        {
            await ToggleDarkAsync(page);
        }
        var sidebar = await AxeScan.RunRulesAsync(
            page, "[data-testid='sidebar-sectioned-demo']", "target-size", "color-contrast");
        Assert.AreEqual(0, sidebar.Length,
            $"sidebar active ({context}): {string.Join(" | ", sidebar)}");

        // /feedback — the alert actions row.
        await GotoAppReadyAsync(page, $"{BaseUrl}/feedback");
        var alertActions = page.Locator(".tm-alert__actions").First;
        await alertActions.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        if (dark)
        {
            await ToggleDarkAsync(page);
        }
        var alert = await AxeScan.RunRulesAsync(page, ".tm-alert__actions", "target-size", "color-contrast");
        Assert.AreEqual(0, alert.Length,
            $"alert actions ({context}): {string.Join(" | ", alert)}");
    }

    private static async Task ToggleDarkAsync(IPage page)
    {
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null", null, new() { Timeout = 10_000 });
    }

    [TestMethod]
    public async Task Dashboard_HostOverride_RaisesControlMinHeightTo44()
    {
        var page = await OpenAsync("/dashboard");
        await page.Locator(".tm-dashboard-switcher").First.WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<DashboardOverrideProbe>(
            """
            () => {
              const root = document.querySelector('.tm-dashboard');
              root.style.setProperty('--tm-dashboard-control-min-height', '44px');
              const switcher = document.querySelector('.tm-dashboard-switcher');
              const edit = document.querySelector('[data-testid="dashboard-edit"]');
              return {
                switcherHeight: switcher.getBoundingClientRect().height,
                editHeight: edit.getBoundingClientRect().height,
                token: getComputedStyle(root).getPropertyValue('--tm-dashboard-control-min-height').trim(),
              };
            }
            """);

        Assert.AreEqual("44px", probe.Token);
        Assert.AreEqual(44, probe.SwitcherHeight, 1.5,
            "a host that sets --tm-dashboard-control-min-height: 44px on .tm-dashboard must raise the switcher");
        Assert.AreEqual(44, probe.EditHeight, 1.5,
            "the same override must raise the toolbar Edit button");
    }

    [TestMethod]
    public async Task DropdownItem_HostOverride_RaisesMinHeightTo44()
    {
        var page = await OpenAsync("/overlay");
        var trigger = page.Locator("[data-testid='overlay-menu-dialog-dropdown'] .tm-dropdown-trigger");
        await trigger.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await trigger.ClickAsync();

        var menu = page.Locator("[data-testid='overlay-menu-dialog-dropdown'] .tm-dropdown-menu");
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        var probe = await page.EvaluateAsync<DropdownOverrideProbe>(
            """
            () => {
              const item = document.querySelector('.tm-dropdown-item');
              const host = item.closest('.tm-dropdown, .tm-dropdown-wrapper, .tm-dropdown-menu') || item.parentElement;
              host.style.setProperty('--tm-dropdown-item-min-height', '44px');
              const s = getComputedStyle(item);
              return {
                token: getComputedStyle(host).getPropertyValue('--tm-dropdown-item-min-height').trim(),
                minHeight: s.minHeight,
                height: item.getBoundingClientRect().height,
              };
            }
            """);

        Assert.AreEqual("44px", probe.Token);
        Assert.AreEqual("44px", probe.MinHeight);
        Assert.AreEqual(44, probe.Height, 1.5,
            "a host that sets --tm-dropdown-item-min-height: 44px must raise the item box");
    }

    [TestMethod]
    public async Task SidebarActive_HostOverride_PaintsCustomWash()
    {
        var page = await OpenAsync("/layout");
        await page.GetByTestId("sidebar-sectioned-demo").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<SidebarOverrideProbe>(
            """
            () => {
              const link = document.querySelector('[data-testid="sidebar-sectioned-demo"] .tm-sidebar-nav-item-active .tm-sidebar-nav-link');
              const sidebar = link.closest('.tm-sidebar');
              link.style.transition = 'none';
              sidebar.style.setProperty('--tm-sidebar-item-active-bg', 'rgb(255, 0, 128)');
              sidebar.style.setProperty('--tm-sidebar-item-active-color', 'rgb(0, 255, 128)');
              void link.offsetHeight;
              const s = getComputedStyle(link);
              return { background: s.backgroundColor, color: s.color };
            }
            """);

        Assert.AreEqual("rgb(255, 0, 128)", probe.Background,
            "a host that sets --tm-sidebar-item-active-bg on .tm-sidebar must retheme the active wash");
        Assert.AreEqual("rgb(0, 255, 128)", probe.Color,
            "a host that sets --tm-sidebar-item-active-color on .tm-sidebar must retheme the active ink");
    }

    private static async Task<SummaryProbe> ReadSummaryAsync(IPage page) =>
        await page.EvaluateAsync<SummaryProbe>(
            """
            () => {
              const el = document.getElementById('tm-phase6-summary-probe')
                || document.querySelector('.tm-validation-summary');
              const title = el.querySelector('.tm-validation-summary-title');
              const host = el.closest('[data-theme]') || document.documentElement;
              const probe = document.createElement('div');
              probe.style.backgroundColor = 'var(--tm-color-danger-subtle)';
              probe.style.color = 'var(--tm-color-danger-text)';
              probe.style.borderColor = 'var(--tm-color-danger-soft-border)';
              host.appendChild(probe);
              const hoverProbe = document.createElement('div');
              hoverProbe.style.color = 'var(--tm-color-danger-hover)';
              host.appendChild(hoverProbe);
              const token = getComputedStyle(probe);
              const hover = getComputedStyle(hoverProbe);
              const s = getComputedStyle(el);
              const t = getComputedStyle(title);
              const list = el.querySelector('.tm-validation-summary-list');
              const result = {
                tokenSubtle: token.backgroundColor,
                tokenText: token.color,
                tokenHover: hover.color,
                backgroundComputed: s.backgroundColor,
                titleComputed: t.color,
                listComputed: list ? getComputedStyle(list).color : '',
              };
              hoverProbe.remove();
              probe.remove();
              return result;
            }
            """);

    private sealed class DashboardProbe
    {
        public string Token { get; set; } = "";
        public double SwitcherHeight { get; set; }
        public string SwitcherMinBlock { get; set; } = "";
        public string SwitcherHeightCss { get; set; } = "";
        public double EditHeight { get; set; }
        public string EditMinBlock { get; set; } = "";
        public bool PointerCoarse { get; set; }
    }

    private sealed class DropdownProbe
    {
        public string Token { get; set; } = "";
        public string MinHeight { get; set; } = "";
        public double Height { get; set; }
        public bool InSheet { get; set; }
        public bool PointerCoarse { get; set; }
    }

    private sealed class SidebarProbe
    {
        public string TokenBg { get; set; } = "";
        public string ComputedBg { get; set; } = "";
        public string ComputedColor { get; set; } = "";
        public string TokenBgResolved { get; set; } = "";
        public string TokenColorResolved { get; set; } = "";
    }

    private sealed class SummaryProbe
    {
        public string TokenSubtle { get; set; } = "";
        public string TokenText { get; set; } = "";
        public string TokenHover { get; set; } = "";
        public string BackgroundComputed { get; set; } = "";
        public string TitleComputed { get; set; } = "";
        public string ListComputed { get; set; } = "";
    }

    private sealed class AlertProbe
    {
        public string AlignItems { get; set; } = "";
        public string FlexWrap { get; set; } = "";
        public string Display { get; set; } = "";
    }

    private sealed class AlertWrapProbe
    {
        public int ButtonCount { get; set; }
        public int RowCount { get; set; }
        public bool Inside { get; set; }
    }

    private sealed class DashboardOverrideProbe
    {
        public string Token { get; set; } = "";
        public double SwitcherHeight { get; set; }
        public double EditHeight { get; set; }
    }

    private sealed class DropdownOverrideProbe
    {
        public string Token { get; set; } = "";
        public string MinHeight { get; set; } = "";
        public double Height { get; set; }
    }

    private sealed class SidebarOverrideProbe
    {
        public string Background { get; set; } = "";
        public string Color { get; set; } = "";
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
