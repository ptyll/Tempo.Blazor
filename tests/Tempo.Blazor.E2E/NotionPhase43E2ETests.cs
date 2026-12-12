using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b phase 43 — the page settings menu's expanded states, proven in a real browser on
/// <c>/notion-editor</c>: Export, Import and Move to are each axe clean on desktop and in the phone
/// sheet (the full wcag2a/2aa rule set plus the menu rules), Move to is NOT a text field inside
/// <c>role=menu</c> any more but its own <c>role=dialog</c> with a named combobox and a listbox of
/// options, Escape returns the focus to the trigger, and the ODT glyph of the Export list sits in
/// the same icon column as the other formats. With <c>TM_WRITE_BASELINES</c> the captures land in
/// <c>__screenshots__/document-editor-redesign/phase-43/</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class NotionPhase43E2ETests : NotionE2ETestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";

    private readonly List<string> _clientErrors = [];

    [TestCleanup]
    public void Cleanup()
    {
        lock (_clientErrors)
        {
            Assert.IsTrue(_clientErrors.Count == 0,
                "Unhandled client-side errors occurred:\n" + string.Join("\n", _clientErrors));
        }
    }

    private static LocatorWaitForOptions Visible()
        => new() { State = WaitForSelectorState.Visible, Timeout = 10000 };

    private void HookClientErrors(IPage page)
        => page.PageError += (_, error) => { lock (_clientErrors) _clientErrors.Add("PAGEERROR: " + error); };

    // ── Desktop ─────────────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("Export expanded (the six formats incl. ODT) is axe clean and the ODT glyph shares the icon column of the other formats")]
    public async Task Desktop_ExportExpanded_AxeClean_OdtGlyphAligned()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);

        await menu.Locator("button[role='menuitem'][aria-expanded]").Nth(0).ClickAsync();
        var group = menu.Locator("[data-testid='notion-export-menu']");
        await group.WaitForAsync(Visible());
        await AssertNoAxeViolationsAsync(page, ".tm-npsm", "settings menu (Export expanded)");
        await AssertIconColumnAlignedAsync(group);

        await CaptureAsync(page, page.Locator(".tm-npsm").First, "export-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-npsm").First, "export-1440-dark");
    }

    [TestMethod]
    [Description("Import expanded: a named group of three menuitems, the hidden file input is not inside the menu, axe clean")]
    public async Task Desktop_ImportExpanded_AxeClean()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);

        await menu.Locator("button[role='menuitem'][aria-expanded]").Nth(1).ClickAsync();
        var group = menu.Locator("[data-testid='notion-import-menu']");
        await group.WaitForAsync(Visible());
        Assert.AreEqual("group", await group.GetAttributeAsync("role"));
        Assert.AreEqual(3, await group.Locator("[role='menuitem']").CountAsync(), "Markdown, HTML and Word");
        Assert.AreEqual(0, await group.Locator("button:not([role='menuitem'])").CountAsync(), "only menu roles inside the group");
        Assert.AreEqual(0, await page.Locator("[role='menu'] input").CountAsync(),
            "no form control (the hidden file input included) lives inside role=menu");
        await AssertNoAxeViolationsAsync(page, ".tm-npsm", "settings menu (Import expanded)");
        await AssertIconColumnAlignedAsync(group);

        await CaptureAsync(page, page.Locator(".tm-npsm").First, "import-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-npsm").First, "import-1440-dark");
    }

    [TestMethod]
    [Description("Move to opens its OWN dialog (combobox + listbox) - no text input inside role=menu - axe clean; Arrow/Enter move the page; Escape returns the focus to the trigger")]
    public async Task Desktop_MoveTo_IsADialogWithACombobox_AxeClean_EscapeReturnsToTrigger()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);

        var moveTo = menu.Locator("button[role='menuitem'][aria-haspopup='dialog']");
        Assert.AreEqual(1, await moveTo.CountAsync(), "Move to promises a dialog");
        await moveTo.ClickAsync();

        var dialog = page.Locator(".tm-overlay-panel[role='dialog']:has(.tm-npsm-moveto)").First;
        await dialog.WaitForAsync(Visible());
        Assert.IsFalse(string.IsNullOrWhiteSpace(await dialog.GetAttributeAsync("aria-label")), "the dialog is named");
        Assert.AreEqual(0, await page.Locator("[role='menu'] input, [role='menu'] [role='listbox'], [role='menu'] [role='combobox']").CountAsync(),
            "no text input or listbox inside role=menu");

        var combobox = dialog.Locator("input[role='combobox']");
        await Assertions.Expect(combobox).ToBeFocusedAsync();
        Assert.IsFalse(string.IsNullOrWhiteSpace(await combobox.GetAttributeAsync("aria-label")), "the combobox is named");
        var listbox = dialog.Locator("[role='listbox']");
        await listbox.WaitForAsync(Visible());
        Assert.AreEqual(await listbox.GetAttributeAsync("id"), await combobox.GetAttributeAsync("aria-controls"));
        Assert.AreEqual("true", await combobox.GetAttributeAsync("aria-expanded"));
        var options = listbox.Locator("[role='option']");
        Assert.IsTrue(await options.CountAsync() >= 2, "the demo has pages to move to");
        Assert.AreEqual(0, await listbox.Locator("button").CountAsync(), "an option holds no nested interactive control");

        await AssertNoAxeViolationsAsync(page, ".tm-npsm-moveto", "Move to dialog");

        await page.Keyboard.PressAsync("ArrowDown");
        var firstId = await options.Nth(0).GetAttributeAsync("id");
        var secondId = await options.Nth(1).GetAttributeAsync("id");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-activedescendant", secondId!);
        await page.Keyboard.PressAsync("ArrowUp");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-activedescendant", firstId!);

        await CaptureAsync(page, dialog, "moveto-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, dialog, "moveto-1440-dark");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(".tm-npsm-moveto")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".tm-npsm-trigger").First).ToBeFocusedAsync();
    }

    [TestMethod]
    [Description("An outside press on the desktop popover closes it and leaves the focus where the press aimed - never pulled back to the trigger")]
    public async Task Desktop_MoveTo_OutsidePress_DoesNotPullTheFocusBackToTheTrigger()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);
        await menu.Locator("button[role='menuitem'][aria-haspopup='dialog']").ClickAsync();
        var dialog = page.Locator(".tm-overlay-panel[role='dialog']:has(.tm-npsm-moveto)").First;
        await dialog.WaitForAsync(Visible());

        await page.Mouse.ClickAsync(8, 400);

        await Assertions.Expect(page.Locator(".tm-npsm-moveto")).ToHaveCountAsync(0);
        var triggerFocused = await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('tm-npsm-trigger') === true");
        Assert.IsFalse(triggerFocused, "an outside press leaves the focus where it was aimed");
    }

    [TestMethod]
    [Description("Typing in the Move to combobox filters the listbox; a query without a match shows the status OUTSIDE an (absent) empty listbox and stays axe clean")]
    public async Task Desktop_MoveTo_NoResults_IsAStatus_NotAnEmptyListbox()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);
        await menu.Locator("button[role='menuitem'][aria-haspopup='dialog']").ClickAsync();
        var dialog = page.Locator(".tm-overlay-panel[role='dialog']:has(.tm-npsm-moveto)").First;
        await dialog.WaitForAsync(Visible());
        var combobox = dialog.Locator("input[role='combobox']");
        await dialog.Locator("[role='listbox']").WaitForAsync(Visible());

        await combobox.FillAsync("zzzz-no-such-page-zzzz");
        await Assertions.Expect(dialog.Locator("[role='status']")).ToBeVisibleAsync();
        await Assertions.Expect(dialog.Locator("[role='listbox']")).ToHaveCountAsync(0);
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "false");
        await AssertNoAxeViolationsAsync(page, ".tm-npsm-moveto", "Move to dialog (no results)");
        await CaptureAsync(page, dialog, "moveto-empty-1440-light");
    }

    // ── Phone sheet ─────────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("At 390 px the Export, Import and Move to states are axe clean inside the core sheet")]
    public async Task Phone_ExpandedStates_AxeClean()
    {
        var page = await OpenNotionEditorAsync(390, 844);
        HookClientErrors(page);
        var menu = await OpenSettingsMenuOnPhoneAsync(page);

        await menu.Locator("button[role='menuitem'][aria-expanded]").Nth(0).ClickAsync();
        await menu.Locator("[data-testid='notion-export-menu']").WaitForAsync(Visible());
        await AssertNoAxeViolationsAsync(page, ".tm-overlay-panel-sheet", "phone settings sheet (Export expanded)");
        await AssertIconColumnAlignedAsync(menu.Locator("[data-testid='notion-export-menu']"));
        await CaptureAsync(page, page.Locator(".tm-overlay-panel-sheet").First, "export-390-light");

        await menu.Locator("button[role='menuitem'][aria-expanded]").Nth(1).ClickAsync();
        await menu.Locator("[data-testid='notion-import-menu']").WaitForAsync(Visible());
        await AssertNoAxeViolationsAsync(page, ".tm-overlay-panel-sheet", "phone settings sheet (Import expanded)");
        await CaptureAsync(page, page.Locator(".tm-overlay-panel-sheet").First, "import-390-light");

        await menu.Locator("button[role='menuitem'][aria-haspopup='dialog']").ClickAsync();
        var dialog = page.Locator(".tm-npsm-moveto").First;
        await dialog.WaitForAsync(Visible());
        await dialog.Locator("[role='listbox'] [role='option']").First.WaitForAsync(Visible());
        Assert.AreEqual(0, await page.Locator("[role='menu'] input").CountAsync(), "no text input inside role=menu");
        var sheet = page.Locator(".tm-overlay-panel-sheet").First;
        Assert.AreEqual("dialog", await sheet.GetAttributeAsync("role"), "the phone presentation is a dialog too");
        var sheetName = await sheet.GetAttributeAsync("aria-label")
            ?? await page.Locator("#" + await sheet.GetAttributeAsync("aria-labelledby")).InnerTextAsync();
        Assert.IsFalse(string.IsNullOrWhiteSpace(sheetName), "the sheet dialog is named");
        Assert.AreEqual(0, await page.Locator(".tm-overlay-panel-sheet__done").CountAsync(), "one way out - the Close button - not Done + Close");
        await AssertNoAxeViolationsAsync(page, ".tm-overlay-panel-sheet", "phone Move to sheet");
        await CaptureAsync(page, sheet, "moveto-390-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, sheet, "moveto-390-dark");

        // Escape hands the focus to the trigger ...
        await dialog.Locator("input[role='combobox']").PressAsync("Escape");
        await Assertions.Expect(page.Locator(".tm-npsm-moveto")).ToHaveCountAsync(0);
        await AssertTriggerFocusedAsync(page, "Escape on the phone sheet");

        // ... and so does the sheet's own Close button.
        await OpenSettingsMenuOnPhoneAsync(page);
        await page.Locator("button[role='menuitem'][aria-haspopup='dialog']").First.ClickAsync();
        await page.Locator(".tm-overlay-panel-sheet .tm-notion-floating-menu__close").First.ClickAsync();
        await Assertions.Expect(page.Locator(".tm-npsm-moveto")).ToHaveCountAsync(0);
        await AssertTriggerFocusedAsync(page, "the phone sheet's Close button");
    }

    private static async Task AssertTriggerFocusedAsync(IPage page, string how)
    {
        await page.WaitForFunctionAsync("() => document.activeElement?.classList.contains('tm-npsm-trigger') === true",
            null, new PageWaitForFunctionOptions { Timeout = 5000 });
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('tm-npsm-trigger') === true"),
            $"{how} returns the focus to the trigger");
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Every format row keeps its icon in ONE column: the icon boxes share a left edge, a width, and
    /// each glyph (text or svg) fits inside its box - ODT used to spill out of a 14 px box.
    /// </summary>
    private static async Task AssertIconColumnAlignedAsync(ILocator group)
    {
        var report = await group.EvaluateAsync<double[][]>(
            """
            g => [...g.querySelectorAll('.tm-npsm__sub-icon')].map(icon => {
                const box = icon.getBoundingClientRect();
                const row = icon.closest('.tm-npsm__sub-item, .tm-npsm__sub-toggle').getBoundingClientRect();
                let glyphWidth;
                if (icon.firstElementChild) {
                    glyphWidth = icon.firstElementChild.getBoundingClientRect().width;
                } else {
                    const range = document.createRange();
                    range.selectNodeContents(icon);
                    glyphWidth = range.getBoundingClientRect().width;
                }
                return [box.left, box.width, box.top + box.height / 2 - (row.top + row.height / 2), glyphWidth, icon.clientWidth];
            })
            """);
        Assert.IsTrue(report.Length >= 3, "the group lists its formats");
        foreach (var entry in report)
        {
            Assert.AreEqual(report[0][0], entry[0], 0.6, "all icon boxes share one left edge");
            Assert.AreEqual(report[0][1], entry[1], 0.6, "all icon boxes share one width");
            Assert.AreEqual(0, entry[2], 1.0, "each icon box is vertically centred in its row");
            Assert.IsTrue(entry[3] <= entry[4] + 0.6, $"the glyph ({entry[3]}) fits its icon box ({entry[4]}) - no spill into the label");
        }
    }

    private static async Task<ILocator> OpenSettingsMenuAsync(IPage page)
    {
        await page.Locator(".tm-notion-page").First.HoverAsync();
        var trigger = page.Locator(".tm-npsm-trigger").First;
        await trigger.WaitForAsync(Visible());
        await trigger.ClickAsync(new LocatorClickOptions { Force = true });
        var menu = page.Locator(".tm-npsm").First;
        await menu.WaitForAsync(Visible());
        return menu;
    }

    /// <summary>On the phone band the page settings are an action-bar "More" entry; the trigger is not on screen.</summary>
    private static async Task<ILocator> OpenSettingsMenuOnPhoneAsync(IPage page)
    {
        await page.Locator(".tm-notion-editor[data-editor-layout]").First.WaitForAsync(Visible());
        var entry = page.Locator("[data-testid='notion-page-settings']:visible, [data-menu-testid='notion-page-settings']:visible");
        if (await entry.CountAsync() == 0)
        {
            var more = page.Locator(".tm-mobile-action-bar__more, .tm-notion-topbar .tm-toolbar-more").Last;
            await more.ScrollIntoViewIfNeededAsync();
            await more.ClickAsync();
            await page.Locator(".tm-overlay-panel-sheet:visible, .tm-toolbar-more__menu:visible").First.WaitForAsync(Visible());
        }

        await entry.First.ClickAsync();
        var menu = page.Locator(".tm-npsm").First;
        await menu.WaitForAsync(Visible());
        return menu;
    }

    private static async Task AssertNoAxeViolationsAsync(IPage page, string selector, string label)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async (selector) => {
                const host = document.querySelector(selector) || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'best-practice'] },
                    rules: { region: { enabled: false }, 'landmark-one-main': { enabled: false }, 'page-has-heading-one': { enabled: false } },
                    resultTypes: ['violations']
                });
                return result.violations
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ') + ' => ' + (n.failureSummary ?? '').replace(/\s+/g, ' ').slice(0, 300)).join('; ')})`);
            }
            """,
            selector);
        Assert.AreEqual(0, violations.Length,
            $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>Writes a capture into <c>phase-43/</c> - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
    private static async Task CaptureAsync(IPage page, ILocator region, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        var selector = await region.First.EvaluateAsync<string>(
            "e => { e.setAttribute('data-p43-capture', ''); return '[data-p43-capture]'; }");
        await page.Mouse.MoveAsync(1, 1);
        await WaitForLayoutToSettleAsync(page, selector);
        await region.First.ScreenshotAsync(new LocatorScreenshotOptions { Path = CapturePath(name) });
        await region.First.EvaluateAsync("e => e.removeAttribute('data-p43-capture')");
    }

    private static string CapturePath(string name)
    {
        var directory = Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "__screenshots__",
            "document-editor-redesign", "phase-43");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, name + ".png");
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent!;
        }

        throw new InvalidOperationException("repo root not found");
    }
}
