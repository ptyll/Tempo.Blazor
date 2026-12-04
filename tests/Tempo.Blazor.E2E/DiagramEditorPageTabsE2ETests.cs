using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b phase 42 (decision <c>WIREFRAME-PAGE-TAB-ACTIONS-OUTSIDE-TABLIST</c>, extended to the DiagramEditor): the page
/// tabs of <c>TmDiagramEditor</c> are the WAI-ARIA tabs pattern - the tablist owns only <c>role="tab"</c> buttons, the Add / Duplicate /
/// Delete page actions are a group after it - so the full wcag2a / wcag2aa axe scan of the page bar (and of the Modeling editor that
/// embeds the editor) has no <c>aria-required-children</c> / <c>nested-interactive</c> violation, at a desktop, tablet and phone
/// container. The keys follow APG tabs (Arrow / Home / End move and activate, F2 renames, Delete asks first for a page with
/// content, Alt+Arrow reorders without leaving the page).
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class DiagramEditorPageTabsE2ETests : WasmTestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string Editor = ".tm-diagram-editor";
    private const string PageBar = ".tm-diagram-editor__page-bar";
    private const string Tab = ".tm-diagram-editor__page-tab";

    private readonly List<string> _clientErrors = [];

    private static Task PinCultureAsync(IBrowserContext context) =>
        context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");

    private async Task<IPage> OpenAsync(string path, string readySelector, int width, int height, bool touch = false)
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}{path}",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
                HasTouch = touch,
                IsMobile = touch,
            },
            PinCultureAsync);
        page.PageError += (_, error) => { lock (_clientErrors) _clientErrors.Add("PAGEERROR: " + error); };
        await page.Locator(readySelector).First.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
        return page;
    }

    // ── /diagram-editor ────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("1440: the page bar is axe-clean with one and with two pages, the structure and the APG keys hold, the focus ring fits")]
    public async Task DiagramEditor_Desktop_PageTabs_AreAxeCleanAndFollowApgKeys()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 1440, 1000);
        var tabs = page.Locator(Tab);
        var bar = page.Locator(PageBar).First;

        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (one page)");

        await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
        await Assertions.Expect(tabs).ToHaveCountAsync(2);
        await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (two pages)");
        await AssertStructureAsync(page);

        // Arrow / Home / End move the focus AND the selection (roving tabindex, automatic activation, wrap).
        await tabs.Nth(0).ClickAsync();
        Assert.AreEqual("0", await tabs.Nth(0).GetAttributeAsync("tabindex"), "the selected tab is the single tab stop");
        Assert.AreEqual("-1", await tabs.Nth(1).GetAttributeAsync("tabindex"));
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Home");
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();
        await Assertions.Expect(tabs.Nth(0)).ToHaveAttributeAsync("aria-selected", "true");

        // The tabpanel follows the active tab.
        var panel = page.Locator(".tm-diagram-editor__canvas-wrap[role='tabpanel']").First;
        Assert.AreEqual(await tabs.Nth(0).GetAttributeAsync("id"), await panel.GetAttributeAsync("aria-labelledby"));
        Assert.AreEqual(await panel.GetAttributeAsync("id"), await tabs.Nth(0).GetAttributeAsync("aria-controls"));

        // The keyboard focus ring is an INSET ring: it never leaves the tab (the scrolling tablist would clip it) and the active page's
        // bottom underline stays visible next to it.
        var ring = await tabs.Nth(0).EvaluateAsync<string>(
            """
            tab => {
                const cs = getComputedStyle(tab);
                if (!cs.boxShadow || !cs.boxShadow.includes('inset')) return 'no inset focus ring painted (' + cs.boxShadow + ')';
                if (cs.borderBottomColor === 'rgba(0, 0, 0, 0)' || parseFloat(cs.borderBottomWidth) < 1) return 'the active underline is gone while focused';
                return 'fits';
            }
            """);
        Assert.AreEqual("fits", ring, "a focused page tab paints its ring inside the tab and keeps the active underline");

        // Alt+Arrow reorders, keeps the focus on the moved tab and never triggers the browser Back / Forward.
        var urlBefore = page.Url;
        var firstName = (await tabs.Nth(0).InnerTextAsync()).Trim();
        await page.Keyboard.PressAsync("Alt+ArrowRight");
        await Assertions.Expect(tabs.Nth(1)).ToContainTextAsync(firstName);
        await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
        Assert.AreEqual(urlBefore, page.Url, "Alt+Arrow on a tab is not the browser's history navigation");
        await page.Keyboard.PressAsync("Alt+ArrowLeft");
        await Assertions.Expect(tabs.Nth(0)).ToContainTextAsync(firstName);
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();

        // Rename: F2 -> a named input BESIDE the tablist, text selected; Enter commits and returns the focus; Escape discards.
        await page.Keyboard.PressAsync("F2");
        var input = page.Locator(".tm-diagram-editor__page-tab-input");
        await Assertions.Expect(input).ToBeFocusedAsync();
        Assert.IsTrue(await input.EvaluateAsync<bool>("i => i.selectionStart === 0 && i.selectionEnd === i.value.length && i.value.length > 0"),
            "the rename field's text is selected, so typing replaces the name");
        Assert.AreEqual(0, await page.Locator(".tm-diagram-editor__page-tabs input").CountAsync(), "the rename field is never inside the tablist");
        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (renaming)");
        await page.Keyboard.TypeAsync("Landing");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(tabs.Nth(0)).ToContainTextAsync("Landing");
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("F2");
        await page.Keyboard.TypeAsync("Discarded");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tabs.Nth(0)).ToContainTextAsync("Landing");
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();

        // Delete: the demo's first page holds a diagram, so the key asks first; Cancel keeps it and returns the focus.
        await page.Keyboard.PressAsync("Delete");
        var dialog = page.Locator(".tm-dialog-message");
        await Assertions.Expect(dialog).ToContainTextAsync("Landing");
        await page.Locator(".tm-dialog-btn-cancel").ClickAsync();
        await Assertions.Expect(tabs).ToHaveCountAsync(2);
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();

        // Cancel from the group's Delete button returns the focus to the selected tab as well (the button is not the place to leave it).
        await page.Locator(".tm-diagram-editor__page-close").ClickAsync();
        await Assertions.Expect(page.Locator(".tm-dialog-message")).ToBeVisibleAsync();
        await page.Locator(".tm-dialog-btn-cancel").ClickAsync();
        await Assertions.Expect(page.Locator(".tm-dialog-message")).ToHaveCountAsync(0);
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();

        // The empty second page goes at once and the focus lands on the page that is active afterwards.
        await tabs.Nth(1).ClickAsync();
        await page.Keyboard.PressAsync("Delete");
        await Assertions.Expect(tabs).ToHaveCountAsync(1);
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();
        await Assertions.Expect(tabs.Nth(0)).ToHaveAttributeAsync("aria-selected", "true");

        // The tab keys never reached the canvas shortcuts: the diagram is still there.
        Assert.IsTrue(await page.Locator(".tm-diagram-node").CountAsync() > 0, "Delete on a tab never deletes the canvas selection");

        // Dark theme, one more full scan.
        await EnsureDemoThemeAsync(page, "dark");
        await WaitForLayoutToSettleAsync(page, PageBar);
        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (dark)");
        AssertNoClientErrors();
        await bar.WaitForAsync();
    }

    [TestMethod]
    [Description("Delete asks for a page with content; confirming removes it and hands the focus to the neighbour; the group Delete and the tab X share the path")]
    public async Task DiagramEditor_DeletePage_ConfirmsContent_AndTheGroupButtonActsOnTheActivePage()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 1440, 1000);
        var tabs = page.Locator(Tab);

        await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
        await Assertions.Expect(tabs).ToHaveCountAsync(2);
        await tabs.Nth(0).ClickAsync();

        // The first page holds the demo diagram: the group's Delete page names the active page and asks first.
        var del = page.Locator(".tm-diagram-editor__page-close");
        Assert.IsTrue((await del.GetAttributeAsync("aria-label"))!.StartsWith("Delete page", StringComparison.Ordinal));
        await del.ClickAsync();
        await Assertions.Expect(page.Locator(".tm-dialog-message")).ToBeVisibleAsync();
        await page.Locator(".tm-dialog-btn-ok").ClickAsync();
        await Assertions.Expect(tabs).ToHaveCountAsync(1);
        await Assertions.Expect(tabs.Nth(0)).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator(".tm-diagram-editor__page-close")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".tm-diagram-editor__page-tab-close")).ToHaveCountAsync(0);
        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("1024 tablet container: the page bar is axe-clean with two pages")]
    public async Task DiagramEditor_Tablet_PageTabs_AreAxeClean()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 1024, 900);
        await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
        await Assertions.Expect(page.Locator(Tab)).ToHaveCountAsync(2);
        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (tablet)");
        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("390 touch: the page bar is axe-clean, the group actions reach the touch target and a tap switches the page")]
    public async Task DiagramEditor_Phone_PageTabs_AreAxeClean_AndTouchSized()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 390, 844, touch: true);
        var tabs = page.Locator(Tab);
        await page.Locator(".tm-diagram-editor__page-tab-add").First.TapAsync();
        await Assertions.Expect(tabs).ToHaveCountAsync(2);
        await AssertNoAxeViolationsAsync(page, PageBar, "diagram editor page bar (phone)");

        foreach (var selector in new[] { ".tm-diagram-editor__page-tab-add", ".tm-diagram-editor__page-tab-duplicate", ".tm-diagram-editor__page-close" })
        {
            var box = await page.Locator(selector).First.BoundingBoxAsync();
            Assert.IsNotNull(box, selector);
            Assert.IsTrue(box!.Width >= 43.5 && box.Height >= 43.5, $"{selector} reaches the touch target ({box.Width:0.#}x{box.Height:0.#})");
        }

        await tabs.Nth(0).TapAsync();
        await Assertions.Expect(tabs.Nth(0)).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "false");
        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("390 with a MOUSE (no coarse pointer): the phone layout still gives the page controls the touch target")]
    public async Task DiagramEditor_PhoneLayout_WithAMouse_StillHasFingerSizedPageControls()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 390, 844);
        await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
        await Assertions.Expect(page.Locator(Tab)).ToHaveCountAsync(2);

        foreach (var selector in new[] { ".tm-diagram-editor__page-tab-add", ".tm-diagram-editor__page-tab-duplicate", ".tm-diagram-editor__page-close", Tab })
        {
            var box = await page.Locator(selector).First.BoundingBoxAsync();
            Assert.IsNotNull(box, selector);
            Assert.IsTrue(box!.Height >= 43.5, $"{selector} is at least the touch target tall with a mouse in the phone layout ({box.Height:0.#}px)");
        }

        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("Alt+Arrow is announced (a polite status), and a long tablist scrolls the renaming tab into view on the phone")]
    public async Task DiagramEditor_PageTabs_AnnounceAMove_AndManyPagesRenameStaysVisible()
    {
        var page = await OpenAsync("/diagram-editor", Tab, 390, 844);
        var tabs = page.Locator(Tab);
        for (var i = 0; i < 9; i++)
        {
            await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
        }

        await Assertions.Expect(tabs).ToHaveCountAsync(10);
        await tabs.Nth(9).FocusAsync();
        await page.Keyboard.PressAsync("Alt+ArrowLeft");
        await Assertions.Expect(page.Locator(".tm-diagram-editor__page-bar [role='status']")).ToContainTextAsync("position 9 of 10");

        await tabs.Nth(0).ClickAsync();
        await page.Keyboard.PressAsync("F2");
        var input = page.Locator(".tm-diagram-editor__page-tab-input");
        await Assertions.Expect(input).ToBeFocusedAsync();
        var inView = await page.EvaluateAsync<bool>(
            """
            () => {
                const bar = document.querySelector('.tm-diagram-editor__page-bar').getBoundingClientRect();
                const i = document.querySelector('.tm-diagram-editor__page-tab-input').getBoundingClientRect();
                return i.left >= bar.left - 0.5 && i.right <= bar.right + 0.5;
            }
            """);
        Assert.IsTrue(inView, "the rename field stays inside the page bar (it does not shrink out of it)");
        await page.Keyboard.PressAsync("Escape");
        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("Firefox leg (skipped where Firefox is not installed): dragging a page tab onto another reorders them (draggable buttons)")]
    public async Task DiagramEditor_Firefox_PageTabDrag_Reorders()
    {
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await FirefoxAvailability.LaunchOrSkipAsync(playwright, new BrowserTypeLaunchOptions { Headless = true });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            IgnoreHTTPSErrors = true,
            Locale = "en-US",
        });
        try
        {
            var page = await context.NewPageAsync();
            await GotoAppReadyAsync(page, $"{BaseUrl}/diagram-editor");
            var tabs = page.Locator(Tab);
            await tabs.First.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
            await page.Locator(".tm-diagram-editor__page-tab-add").First.ClickAsync();
            await Assertions.Expect(tabs).ToHaveCountAsync(2);
            var firstName = (await tabs.Nth(0).InnerTextAsync()).Trim();

            await tabs.Nth(0).DragToAsync(tabs.Nth(1));

            await Assertions.Expect(tabs.Nth(1)).ToContainTextAsync(firstName);
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    // ── /modeling-editor (embeds the DiagramEditor) ────────────────────────────────────────

    [TestMethod]
    [Description("1440 / 1024: the Modeling editor and the open-in-editor DiagramEditor have no page-tab axe violation")]
    public async Task ModelingEditor_DesktopAndTablet_AreAxeClean_IncludingTheEmbeddedEditor()
    {
        foreach (var width in new[] { 1440, 1024 })
        {
            var page = await OpenAsync("/modeling-editor?scenario=issues-empty", "[data-testid='modeling-editor'][data-state='loaded']", width, 900);
            await AssertNoAxeViolationsAsync(page, "[data-testid='modeling-editor']", $"modeling editor ({width})");

            await page.Locator("[data-testid='modeling-open-in-editor-button']").First.ClickAsync();
            var dialog = page.Locator("[data-testid='modeling-open-diagram-editor']");
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
            await dialog.Locator(PageBar).First.WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
            await AssertNoAxeViolationsAsync(page, $"[data-testid='modeling-open-diagram-editor'] {PageBar}", $"modeling open-in-editor page bar ({width})");
            await AssertStructureAsync(page, "[data-testid='modeling-open-diagram-editor'] ");

            // F2 then Escape on a tab of the embedded editor: the rename ends and the dialog STAYS open (the Escape belongs to the rename),
            // the tab keeps the focus; a second Escape (nothing to consume) is what closes the dialog.
            var dialogTab = dialog.Locator(Tab).First;
            await dialogTab.FocusAsync();
            await page.Keyboard.PressAsync("F2");
            var renameInput = dialog.Locator(".tm-diagram-editor__page-tab-input");
            await Assertions.Expect(renameInput).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(renameInput).ToHaveCountAsync(0);
            await Assertions.Expect(dialog).ToBeVisibleAsync();
            await Assertions.Expect(dialogTab).ToBeFocusedAsync();

            // Delete on a tab of the embedded editor never reaches the Modeling editor root shortcut (it would delete the selected model element).
            await page.Keyboard.PressAsync("Delete");
            await Assertions.Expect(dialog).ToBeVisibleAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            AssertNoClientErrors();
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("390 touch: the Modeling editor and its fullscreen open-in-editor dialog have no page-tab axe violation")]
    public async Task ModelingEditor_Phone_IsAxeClean_IncludingTheEmbeddedEditor()
    {
        var page = await OpenAsync("/modeling-editor?scenario=issues-empty", "[data-testid='modeling-editor'][data-state='loaded']", 390, 844, touch: true);
        await AssertNoAxeViolationsAsync(page, "[data-testid='modeling-editor']", "modeling editor (phone)");

        await page.Locator(".tm-mobile-action-bar__more").TapAsync(new LocatorTapOptions { Timeout = 10_000 });
        var entry = page.Locator("[data-testid='modeling-action-open-editor']");
        await entry.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await entry.TapAsync();
        var dialog = page.Locator("[data-testid='modeling-open-diagram-editor']");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await dialog.Locator(PageBar).First.WaitForAsync(new LocatorWaitForOptions { Timeout = 15_000 });
        await AssertNoAxeViolationsAsync(page, $"[data-testid='modeling-open-diagram-editor'] {PageBar}", "modeling open-in-editor page bar (phone)");
        AssertNoClientErrors();
    }

    // ── Helpers ────────────────────────────────────────────────────────────────────────────

    /// <summary>The tablist owns only role=tab buttons, no tab holds an interactive child, the actions group follows the tablist.</summary>
    private static async Task AssertStructureAsync(IPage page, string scope = "")
    {
        var problems = await page.EvaluateAsync<string[]>(
            """
            scope => {
                const root = scope ? document.querySelector(scope.trim()) : document;
                const list = root.querySelector('.tm-diagram-editor__page-tabs');
                const problems = [];
                if (!list) return ['no tablist'];
                if (list.getAttribute('role') !== 'tablist') problems.push('tablist role');
                for (const c of list.children) {
                    if (c.getAttribute('role') !== 'tab' || c.tagName !== 'BUTTON') problems.push('tablist child ' + c.tagName + '[role=' + c.getAttribute('role') + ']');
                    if (c.querySelector('button, input, a[href], select, [tabindex], [role=button]')) problems.push('interactive inside a tab');
                }
                const actions = root.querySelector('.tm-diagram-editor__page-actions');
                if (actions) {
                    if (actions.getAttribute('role') !== 'group') problems.push('actions group role');
                    if (list.contains(actions)) problems.push('actions inside the tablist');
                    if (!(list.compareDocumentPosition(actions) & Node.DOCUMENT_POSITION_FOLLOWING)) problems.push('actions before the tablist');
                }
                return problems;
            }
            """,
            scope);
        Assert.AreEqual(0, problems.Length, "page tab structure: " + string.Join("; ", problems));
    }

    private static async Task AssertNoAxeViolationsAsync(IPage page, string selector, string label, string[]? rules = null)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async ({ selector, rules }) => {
                const host = document.querySelector(selector) || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const runOnly = rules && rules.length
                    ? { type: 'rule', values: rules }
                    : { type: 'tag', values: ['wcag2a', 'wcag2aa'] };
                const result = await axe.run(host, { runOnly, resultTypes: ['violations'] });
                return result.violations
                    .filter(v => v.impact === 'critical' || v.impact === 'serious')
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """,
            new { selector, rules });
        Assert.AreEqual(0, violations.Length,
            $"axe critical/serious violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    private void AssertNoClientErrors()
    {
        lock (_clientErrors)
        {
            Assert.IsTrue(_clientErrors.Count == 0, "Unhandled client-side errors occurred:\n" + string.Join("\n", _clientErrors));
        }
    }
}
