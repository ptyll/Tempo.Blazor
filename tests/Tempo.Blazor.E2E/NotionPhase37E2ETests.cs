using System.Text.Json;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b phase 37 — the NotionEditor menus finish their ARIA/APG debt, proven in a real
/// browser on <c>/notion-editor</c>: ONE turn-into implementation (the shared block type switcher
/// inside the inline toolbar — roving tab stop, the real focus follows the arrows, Escape returns it
/// to the trigger), combobox wiring that names the active option (token dropdown, comment mention
/// input), APG mention tabs, an inline-disclosure settings menu without a false popup promise, a
/// page-history row without a nested interactive control, a phone sidebar sheet whose Recent section
/// clears the mobile action bar at the DEFAULT snap, and the three visual repairs (emoji picker in
/// the Choose icon modal, the decorative page-search icon, the seeded palette colours). Scoped axe
/// scans (the exact rules the plan names) run on every surface; with <c>TM_WRITE_BASELINES</c> the
/// captures land in <c>__screenshots__/document-editor-redesign/phase-37/</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class NotionPhase37E2ETests : NotionE2ETestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";

    private static readonly string[] MenuRules =
    [
        "aria-required-children", "aria-required-parent", "aria-allowed-attr", "aria-allowed-role",
        "aria-valid-attr-value", "aria-valid-attr", "aria-prohibited-attr", "nested-interactive",
    ];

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

    // ── Turn-into: the shared switcher, inside the inline toolbar ───────────────────────────

    [TestMethod]
    [Description("The inline toolbar's Turn into opens the SHARED block type switcher: no second panel, focus on the current type, arrows move the real focus (roving tab stop), Escape returns focus to the trigger, a pick converts the block")]
    public async Task InlineToolbar_TurnInto_IsTheSharedSwitcher_WithRovingFocus()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        await SelectParagraphAsync(page);

        var trigger = page.Locator(".tm-notion-inline-toolbar button[title='Turn into']").First;
        await trigger.ClickAsync();
        // 8b: TmNotionFloatingMenu puts Class on `.tm-notion-floating-menu__body`, while Role /
        // AriaLabel live on the overlay (popover root or sheet content). The listbox contract
        // is the overlay, not the body wrapper.
        var switcher = page.Locator(".tm-overlay-panel[role='listbox'], .tm-overlay-panel-sheet__content[role='listbox']").First;
        await switcher.WaitForAsync(Visible());

        Assert.AreEqual(0, await page.Locator(".tm-notion-inline-toolbar__turninto-panel").CountAsync(),
            "there is ONE turn-into implementation — the old inline panel is gone");
        Assert.AreEqual("true", await trigger.GetAttributeAsync("aria-expanded"));

        // The panel is anchored to the trigger: it opens below it - or flips above when the toolbar sits near the
        // viewport's foot - never over it, and aligned to its start edge.
        var triggerBox = (await trigger.BoundingBoxAsync())!;
        var panelBox = (await switcher.BoundingBoxAsync())!;
        var below = panelBox.Y >= triggerBox.Y + triggerBox.Height - 1;
        var above = panelBox.Y + panelBox.Height <= triggerBox.Y + 1;
        Assert.IsTrue(below || above,
            $"the switcher ({panelBox.Y}..{panelBox.Y + panelBox.Height}) does not overlap the Turn into button ({triggerBox.Y}..{triggerBox.Y + triggerBox.Height})");
        Assert.IsTrue(Math.Abs(panelBox.X - triggerBox.X) <= 32,
            $"the switcher's start edge ({panelBox.X}) is aligned with the button's ({triggerBox.X})");

        // The current type is selected, is the only tab stop, and owns the focus.
        var current = await switcher.Locator("[data-type-idx][aria-selected='true']").GetAttributeAsync("data-type-idx");
        Assert.IsNotNull(current);
        await WaitForActiveTypeIndexAsync(page, current);
        Assert.AreEqual(1, await switcher.Locator("[data-type-idx][tabindex='0']").CountAsync());
        Assert.AreEqual("listbox", await switcher.GetAttributeAsync("role"));
        Assert.AreEqual("Turn into", await switcher.GetAttributeAsync("aria-label"), "the listbox is named");

        var scrollBefore = await page.EvaluateAsync<double>("() => window.scrollY");
        var next = (int.Parse(current) + 1).ToString();
        await page.Keyboard.PressAsync("ArrowDown");
        await WaitForActiveTypeIndexAsync(page, next);
        Assert.AreEqual(next, await switcher.Locator("[data-type-idx][tabindex='0']").GetAttributeAsync("data-type-idx"),
            "the tab stop follows the arrows");
        Assert.AreEqual(scrollBefore, await page.EvaluateAsync<double>("() => window.scrollY"),
            "an arrow in the listbox never scrolls the page");

        await AssertNoAxeViolationsAsync(page, ".tm-notion-type-switcher", MenuRules, "turn-into switcher");
        // The capture shows the toolbar AND the panel under it: the union of the two boxes.
        await CaptureUnionAsync(page, [".tm-notion-inline-toolbar", ".tm-notion-type-switcher"], "turn-into-switcher-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureUnionAsync(page, [".tm-notion-inline-toolbar", ".tm-notion-type-switcher"], "turn-into-switcher-1440-dark");
        await EnsureDemoThemeAsync(page, "light");

        // Escape closes the switcher and gives the focus back to the trigger it came from.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(".tm-notion-type-switcher__item")).ToHaveCountAsync(0,
            new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
        await page.WaitForFunctionAsync(
            "() => document.activeElement?.getAttribute('title') === 'Turn into'",
            null, new PageWaitForFunctionOptions { Timeout = 10000 });

        // Tab closes the popup and does NOT pull the focus back onto the trigger.
        await page.Locator(".tm-notion-inline-toolbar button[title='Turn into']").First.ClickAsync();
        await page.Locator(".tm-notion-type-switcher__item").First.WaitForAsync(Visible());
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(page.Locator(".tm-notion-type-switcher__item")).ToHaveCountAsync(0,
            new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
        Assert.AreNotEqual("Turn into", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('title') ?? ''"),
            "Tab moved on; the trigger did not take the focus back");

        // Reopen and pick Heading 1: the block converts and the CONVERTED block owns the focus.
        await page.Locator(".tm-notion-inline-toolbar button[title='Turn into']").First.ClickAsync();
        await page.Locator(".tm-notion-type-switcher__item").Filter(new() { HasText = "Heading 1" }).First.ClickAsync();
        await page.Locator(".tm-notion-heading--h1").First.WaitForAsync(Visible());
        await page.WaitForFunctionAsync(
            "() => document.activeElement?.closest('.tm-notion-heading--h1') !== null && document.activeElement?.closest('.tm-notion-heading--h1') !== undefined",
            null, new PageWaitForFunctionOptions { Timeout = 10000 });
    }

    // ── Token dropdown + comment mention: combobox wiring ───────────────────────────────────

    [TestMethod]
    [Description("The {{ token dropdown input is a combobox over its listbox and names the highlighted option through aria-activedescendant; the arrows move it")]
    public async Task TokenDropdown_Input_NamesTheActiveOption()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        await TypeTriggerAsync(page, "{{");

        var dropdown = page.Locator(".tm-notion-token-dropdown").First;
        await dropdown.WaitForAsync(Visible());
        await dropdown.Locator("[role='option']").First.WaitForAsync(Visible());

        var before = await ComboboxStateAsync(page, ".tm-notion-token-dropdown__input", ".tm-notion-token-dropdown__item");
        Assert.AreEqual("combobox", before[0]);
        Assert.AreEqual("true", before[1], "aria-expanded");
        Assert.AreEqual("listbox", before[2], "aria-controls resolves to the listbox");
        Assert.IsFalse(string.IsNullOrEmpty(before[3]), "aria-activedescendant is set");
        Assert.AreEqual(before[3], before[4], "the active descendant IS the aria-selected option");

        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync(
            "([sel, was]) => document.querySelector(sel)?.getAttribute('aria-activedescendant') !== was",
            new object[] { ".tm-notion-token-dropdown__input", before[3]! },
            new PageWaitForFunctionOptions { Timeout = 5000 });
        var after = await ComboboxStateAsync(page, ".tm-notion-token-dropdown__input", ".tm-notion-token-dropdown__item");
        Assert.AreNotEqual(before[3], after[3], "a reader announces the option the arrow moved to");
        Assert.AreEqual(after[3], after[4]);

        await AssertNoAxeViolationsAsync(page, ".tm-notion-token-dropdown", MenuRules, "token dropdown");
        await CaptureAsync(page, dropdown, "token-dropdown-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-notion-token-dropdown").First, "token-dropdown-1440-dark");
    }

    [TestMethod]
    [Description("The block comment textarea is a combobox over the mention listbox and names the highlighted option through aria-activedescendant")]
    public async Task CommentMention_Textarea_NamesTheActiveOption()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var firstBlock = page.Locator("[data-notion-block]").First;
        await firstBlock.HoverAsync();
        await firstBlock.Locator(".tm-notion-handle__btn").Last.ClickAsync();
        await page.Locator(".tm-notion-ctx__item:has-text('Comment')").First.ClickAsync();
        await page.Locator(".tm-nbcp").First.WaitForAsync(Visible());

        var textarea = page.Locator(".tm-nbcp__reply-input").First;
        Assert.IsNull(await textarea.EvaluateAsync<string?>("e => e.getAttribute('role')"), "a multi-line field is not a combobox");
        Assert.IsNull(await textarea.EvaluateAsync<string?>("e => e.getAttribute('aria-expanded')"));
        Assert.AreEqual("list", await textarea.GetAttributeAsync("aria-autocomplete"));
        await textarea.FillAsync("Hi @a");
        var dropdown = page.Locator(".tm-comment-mention-dropdown").First;
        await dropdown.WaitForAsync(Visible());
        await dropdown.Locator("[role='option']").First.WaitForAsync(Visible());

        var before = await ComboboxStateAsync(page, ".tm-nbcp__reply-input", ".tm-comment-mention-dropdown__item");
        Assert.AreEqual("listbox", before[2], "aria-controls resolves to the listbox");
        Assert.IsFalse(string.IsNullOrEmpty(before[3]));
        Assert.AreEqual(before[3], before[4]);

        await textarea.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync(
            "([sel, was]) => document.querySelector(sel)?.getAttribute('aria-activedescendant') !== was",
            new object[] { ".tm-nbcp__reply-input", before[3]! },
            new PageWaitForFunctionOptions { Timeout = 5000 });
        var after = await ComboboxStateAsync(page, ".tm-nbcp__reply-input", ".tm-comment-mention-dropdown__item");
        Assert.AreEqual(after[3], after[4]);

        await AssertNoAxeViolationsAsync(page, ".tm-comment-mention-dropdown", MenuRules, "comment mention dropdown");
        await CaptureUnionAsync(page, [".tm-nbcp__reply-input", ".tm-comment-mention-dropdown"], "comment-mention-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureUnionAsync(page, [".tm-nbcp__reply-input", ".tm-comment-mention-dropdown"], "comment-mention-1440-dark");
    }

    // ── Mention tabs ────────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("The @ mention menu tabs are an APG tablist: aria-controls resolves to ONE tabpanel, roving tabindex, ArrowRight/Left/Home/End select AND focus the neighbour")]
    public async Task MentionMenu_Tabs_FollowTheApgTabPattern()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        await TypeTriggerAsync(page, "@");
        var menu = page.Locator(".tm-nmm").First;
        await menu.WaitForAsync(Visible());
        var tabs = menu.Locator("[role='tab']");
        Assert.AreEqual(3, await tabs.CountAsync());

        Assert.AreEqual("Mention", await menu.Locator("[role='tablist']").GetAttributeAsync("aria-label"), "the tablist is named");
        var panelId = await tabs.Nth(0).GetAttributeAsync("aria-controls");
        Assert.IsFalse(string.IsNullOrEmpty(panelId));
        var panel = menu.Locator("[role='tabpanel']");
        Assert.AreEqual(panelId, await panel.GetAttributeAsync("id"), "aria-controls resolves to the tabpanel");
        Assert.AreEqual(await tabs.Nth(0).GetAttributeAsync("id"), await panel.GetAttributeAsync("aria-labelledby"));
        Assert.AreEqual("0", await panel.GetAttributeAsync("tabindex"), "the panel is a tab stop while tabs render");
        Assert.AreEqual("0", await tabs.Nth(0).GetAttributeAsync("tabindex"));
        Assert.AreEqual("-1", await tabs.Nth(1).GetAttributeAsync("tabindex"));

        await tabs.Nth(0).FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(menu.Locator("[role='tab']").Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(menu.Locator("[role='tab']").Nth(1)).ToBeFocusedAsync();
        Assert.AreEqual("0", await menu.Locator("[role='tab']").Nth(1).GetAttributeAsync("tabindex"));
        Assert.AreEqual(await menu.Locator("[role='tab']").Nth(1).GetAttributeAsync("id"),
            await panel.GetAttributeAsync("aria-labelledby"), "the panel is labelled by the selected tab");

        await page.Keyboard.PressAsync("End");
        await Assertions.Expect(menu.Locator("[role='tab']").Nth(2)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(menu.Locator("[role='tab']").Nth(0)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Home");
        await Assertions.Expect(menu.Locator("[role='tab']").Nth(0)).ToHaveAttributeAsync("aria-selected", "true");

        await AssertNoAxeViolationsAsync(page, ".tm-nmm", MenuRules, "mention menu");
        await CaptureAsync(page, menu, "mention-tabs-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-nmm").First, "mention-tabs-1440-dark");
    }

    // ── Settings menu ───────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("Export / Import / Move to expand INLINE: they keep aria-expanded and carry no aria-haspopup (no popup exists)")]
    public async Task SettingsMenu_InlineSubmenus_CarryNoHaspopup()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var menu = await OpenSettingsMenuAsync(page);

        Assert.AreEqual(0, await menu.Locator(".tm-npsm__item[aria-expanded][aria-haspopup]").CountAsync(),
            "an inline disclosure promises no popup (Move to, which really opens a dialog, is not one - phase 43)");
        var disclosures = menu.Locator("button[role='menuitem'][aria-expanded]");
        Assert.IsTrue(await disclosures.CountAsync() >= 2, "Export and Import are disclosures");
        Assert.AreEqual("menu", await page.Locator(".tm-npsm-trigger").First.GetAttributeAsync("aria-haspopup"),
            "the trigger really opens a menu popup");

        await AssertNoAxeViolationsAsync(page, ".tm-npsm", MenuRules, "settings menu");

        // Expanded: the children are a named group of menu roles - the scan holds there too.
        await disclosures.First.ClickAsync();
        await Assertions.Expect(menu.Locator("button[role='menuitem'][aria-expanded]").First)
            .ToHaveAttributeAsync("aria-expanded", "true");
        var group = menu.Locator("[data-testid='notion-export-menu']");
        await group.WaitForAsync(Visible());
        Assert.AreEqual("group", await group.GetAttributeAsync("role"));
        Assert.IsFalse(string.IsNullOrEmpty(await group.GetAttributeAsync("aria-label")), "the group is named by its parent item");
        Assert.AreEqual(0, await group.Locator("button:not([role='menuitem'])").CountAsync(), "only menu roles inside the menu");
        await AssertNoAxeViolationsAsync(page, ".tm-npsm", MenuRules, "settings menu (Export expanded)");

        await CaptureAsync(page, page.Locator(".tm-npsm").First, "settings-menu-export-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-npsm").First, "settings-menu-export-1440-dark");
    }

    // ── Page history ────────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("A history row is a version BUTTON plus a SEPARATE compare checkbox: no role=option, no nested-interactive; arrows move the focus, Space on the checkbox picks")]
    public async Task PageHistory_Row_HasNoNestedInteractiveControl()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        await SeedHistoryDiffPageAsync();
        var menu = await OpenSettingsMenuAsync(page);
        await menu.Locator(".tm-npsm__item").Filter(new LocatorFilterOptions { HasText = "Page history" }).First.ClickAsync();
        var panel = page.Locator(".tm-nph").First;
        await panel.WaitForAsync(Visible());
        await panel.Locator(".tm-nph__version-item").Nth(3).WaitForAsync(Visible());

        Assert.AreEqual(0, await panel.Locator("[role='option']").CountAsync(), "the list is not a listbox of options");
        Assert.AreEqual(0, await panel.Locator(".tm-nph__version-btn input, .tm-nph__version-btn button").CountAsync());
        Assert.AreEqual("LI", await panel.Locator(".tm-nph__version-item").First.EvaluateAsync<string>("e => e.tagName"));

        await AssertNoAxeViolationsAsync(page, ".tm-nph", MenuRules, "page history");

        // One tab stop over the version buttons; ArrowDown moves the real focus.
        var buttons = panel.Locator(".tm-nph__version-btn");
        await buttons.Nth(0).FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(buttons.Nth(1)).ToBeFocusedAsync();
        Assert.AreEqual("0", await buttons.Nth(1).GetAttributeAsync("tabindex"));
        Assert.AreEqual("-1", await buttons.Nth(0).GetAttributeAsync("tabindex"));

        // The row's own checkbox sits BEFORE its button (reading and tab order = visual order): Shift+Tab
        // reaches it; Space picks it for the comparison.
        await page.Keyboard.PressAsync("Shift+Tab");
        var pick = panel.Locator(".tm-nph__version-item").Nth(1).Locator(".tm-nph__pick");
        await Assertions.Expect(pick).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(pick).ToBeCheckedAsync();

        // Name: the checkbox is named after the version it picks, and comes first in the row.
        var rowPick = panel.Locator(".tm-nph__version-item").Nth(1).Locator(".tm-nph__pick");
        StringAssert.StartsWith(await rowPick.GetAttributeAsync("aria-label"), "Compare version from ");
        Assert.AreEqual("LABEL", await panel.Locator(".tm-nph__version-item").Nth(1).Locator(":scope > *").First.EvaluateAsync<string>("e => e.tagName"));

        // A pick of a second version and a preview of another: the list shows both states at once.
        await panel.Locator(".tm-nph__version-item").Nth(3).Locator(".tm-nph__pick").CheckAsync();
        await buttons.Nth(2).ClickAsync();
        await Assertions.Expect(buttons.Nth(2)).ToHaveAttributeAsync("aria-current", "true");
        await CaptureAsync(page, panel.Locator("ul.tm-nph__versions"), "history-list-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-nph ul.tm-nph__versions").First, "history-list-1440-dark");
    }

    // ── Phone: the sidebar sheet clears the action bar ──────────────────────────────────────

    [TestMethod]
    [Description("At 390 px and the DEFAULT sheet snap, Recent is what a tap hits above the mobile action bar; the sidebar adds no reserve of its own and paints no slab inside the sheet")]
    public async Task Phone_SidebarSheet_RecentIsClickable_AtTheDefaultSnap()
    {
        var page = await OpenNotionEditorAsync(390, 844);
        HookClientErrors(page);
        await page.Locator(".tm-notion-sidebar-toggle").First.WaitForAsync(Visible());
        await page.Locator(".tm-notion-sidebar-toggle").First.ClickAsync();
        await page.Locator(".tm-npt-item").First.WaitForAsync(Visible());
        await page.Locator(".tm-editor-shell__main").First.ScrollIntoViewIfNeededAsync();
        await WaitForLayoutToSettleAsync(page, ".tm-editor-shell__sheet, .tm-notion-sidebar, .tm-mobile-action-bar");

        // The header - scrolled to the middle of the sheet's own scroller - is what a tap hits, never the bar
        // or the sheet chrome. The bar sits BELOW the sheet's stage, so the sidebar reserves nothing for it.
        var result = await page.EvaluateAsync<string[]>("""
            () => {
              const header = document.querySelector('.tm-nsr-header');
              header.scrollIntoView({ block: 'center' });
              const h = header.getBoundingClientRect();
              const b = document.querySelector('.tm-mobile-action-bar').getBoundingClientRect();
              const hit = document.elementFromPoint(h.left + h.width / 2, h.top + h.height / 2);
              const sidebar = getComputedStyle(document.querySelector('.tm-notion-sidebar'));
              return [String(h.bottom), String(b.top), header.contains(hit) ? '1' : '0', sidebar.paddingBottom, sidebar.backgroundColor, sidebar.borderInlineEndWidth];
            }
            """);
        Assert.IsTrue(double.Parse(result[0], System.Globalization.CultureInfo.InvariantCulture) <= double.Parse(result[1], System.Globalization.CultureInfo.InvariantCulture) + 1,
            $"the Recent header ends ({result[0]}) above the mobile action bar ({result[1]}) at the default snap");
        Assert.AreEqual("1", result[2], "what a tap on the Recent header hits is the header");
        Assert.AreEqual("0px", result[3], "no action-bar reserve inside the sheet (the bar is below the stage)");
        Assert.AreEqual("rgba(0, 0, 0, 0)", result[4], "the sidebar paints nothing inside the sheet");
        Assert.AreEqual("0px", result[5], "no docked-sidebar divider inside the sheet");
        await page.Locator(".tm-nsr-header").First.ClickAsync();
        await Assertions.Expect(page.Locator(".tm-nsr-header").First).ToHaveAttributeAsync("aria-expanded", "true");
        await page.EvaluateAsync("() => document.querySelector('.tm-nsr-header').scrollIntoView({ block: 'center' })");

        await CaptureAsync(page, page.Locator(".tm-editor-shell__main").First, "sidebar-sheet-390-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-editor-shell__main").First, "sidebar-sheet-390-dark");
    }

    // ── Visual repairs ──────────────────────────────────────────────────────────────────────

    [TestMethod]
    [Description("The Choose icon modal holds the whole emoji picker: Remove icon, the category tabs and the last emoji column sit inside the modal card")]
    public async Task EmojiPicker_InTheChooseIconModal_IsNotClipped()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        var icon = page.Locator(".tm-notion-header-icon");
        if (await icon.CountAsync() == 0)
        {
            await page.Locator(".tm-notion-header-meta").First.HoverAsync();
            await page.Locator(".tm-notion-header-meta__add-btn").First.ClickAsync();
        }
        else
        {
            await icon.First.ClickAsync();
        }

        var picker = page.Locator(".tm-notion-emoji-picker__panel").First;
        await picker.WaitForAsync(Visible());
        await WaitForLayoutToSettleAsync(page, ".tm-modal-container, .tm-notion-emoji-picker__body");

        var geometry = await page.EvaluateAsync<double[]>("""
            () => {
              const card = document.querySelector('.tm-modal-container').getBoundingClientRect();
              const body = document.querySelector('.tm-notion-emoji-picker__body').getBoundingClientRect();
              const remove = document.querySelector('.tm-notion-emoji-picker__remove').getBoundingClientRect();
              const tabs = [...document.querySelectorAll('.tm-notion-emoji-picker__tab')];
              const lastTab = tabs[tabs.length - 1].getBoundingClientRect();
              const emoji = [...document.querySelectorAll('.tm-notion-emoji-picker__scroll .tm-notion-emoji-picker__emoji')];
              const rightmost = Math.max(...emoji.map(e => e.getBoundingClientRect().right));
              return [card.right, body.right, remove.right, lastTab.right, rightmost, remove.width, card.left, body.left];
            }
            """);
        var cardRight = geometry[0] + 0.5;
        Assert.IsTrue(geometry[1] <= cardRight, $"the picker body ({geometry[1]}) fits the modal card ({geometry[0]})");
        Assert.IsTrue(geometry[2] <= cardRight, "Remove icon is not clipped at the right edge");
        Assert.IsTrue(geometry[3] <= cardRight, "the last category tab is inside the card");
        Assert.IsTrue(geometry[4] <= cardRight, "the last emoji column is inside the card");
        Assert.IsTrue(geometry[5] > 0, "Remove icon has a box");

        await CaptureAsync(page, page.Locator(".tm-modal-container").First, "emoji-picker-modal-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-modal-container").First, "emoji-picker-modal-1440-dark");
    }

    [TestMethod]
    [Description("A page-search block result keeps its page icon in an aria-hidden span, out of the accessible name")]
    public async Task PageSearch_BlockResult_KeepsTheIconOutOfTheTitle()
    {
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);
        await SeedSearchPageAsync();
        await page.Locator(".tm-notion-paragraph[contenteditable='true']").First.FocusAsync();
        await page.Keyboard.PressAsync("Control+p");
        var search = page.Locator(".tm-nps").First;
        await search.WaitForAsync(Visible());
        await search.Locator(".tm-nps__search-input").First.FillAsync("customer");
        await search.Locator(".tm-nps__item-snippet mark").First.WaitForAsync(Visible());

        var block = search.Locator(".tm-nps__item").Filter(new() { Has = page.Locator(".tm-nps__item-snippet") }).First;
        var title = block.Locator(".tm-nps__item-title");
        Assert.AreEqual(1, await title.Locator("> span[aria-hidden='true']").CountAsync(),
            "the icon is a decoration in its own aria-hidden span");
        var accessibleText = await title.EvaluateAsync<string>(
            "e => [...e.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent).join('').trim()");
        Assert.AreEqual("CF22 Escalation Notes", accessibleText, "the title text node carries the title alone");
    }

    [TestMethod]
    [Description("The seeded Priority options use palette names, so every option opens with exactly its own colour dot checked (green, yellow, red, purple)")]
    public async Task FieldEditor_SeededOptions_OpenWithTheirColourChecked()
    {
        await SeedDatabaseAsync("default");
        var page = await OpenNotionEditorAsync();
        HookClientErrors(page);

        var db = page.Locator(".tm-db").First;
        await db.WaitForAsync(new LocatorWaitForOptions { Timeout = 15000 });
        await db.ScrollIntoViewIfNeededAsync();
        await page.WaitForSelectorAsync(".tm-db__skeleton", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
        await db.Locator(".tm-dbt__th-inner").Filter(new LocatorFilterOptions { HasText = "Priority" }).First.ClickAsync();
        var editor = page.Locator(".tm-dbfe").First;
        await editor.WaitForAsync(Visible());

        var rows = editor.Locator(".tm-dbfe__opt-row");
        await rows.First.WaitForAsync(Visible());
        var expected = new[] { "green", "yellow", "red", "purple" };
        Assert.AreEqual(expected.Length, await rows.CountAsync(), "Low, Medium, High, Critical");
        for (var i = 0; i < expected.Length; i++)
        {
            var row = rows.Nth(i);
            Assert.AreEqual(1, await row.Locator(".tm-dbfe__color-dot[aria-checked='true']").CountAsync(), $"option #{i} has exactly one checked dot");
            await Assertions.Expect(row.Locator($".tm-dbfe__color-dot--{expected[i]}")).ToHaveAttributeAsync("aria-checked", "true");
        }

        await AssertNoAxeViolationsAsync(page, ".tm-dbfe", MenuRules, "field editor");
        await CaptureAsync(page, editor, "field-editor-seeded-colours-1440-light");
        await EnsureDemoThemeAsync(page, "dark");
        await CaptureAsync(page, page.Locator(".tm-dbfe").First, "field-editor-seeded-colours-1440-dark");
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────

    private static async Task SelectParagraphAsync(IPage page)
    {
        var para = page.Locator(".tm-notion-paragraph[contenteditable='true']").First;
        await para.WaitForAsync(Visible());
        await para.ClickAsync();
        await page.Keyboard.PressAsync("Control+a");
        await page.Locator(".tm-notion-inline-toolbar").First.WaitForAsync(Visible());
    }

    private static Task WaitForActiveTypeIndexAsync(IPage page, string index)
        => page.WaitForFunctionAsync(
            "idx => document.activeElement?.getAttribute('data-type-idx') === idx",
            index, new PageWaitForFunctionOptions { Timeout = 10000 });

    /// <summary>[role, aria-expanded, role of the aria-controls target, aria-activedescendant, id of the aria-selected option].</summary>
    private static async Task<string?[]> ComboboxStateAsync(IPage page, string inputSelector, string optionSelector)
    {
        var json = await page.EvaluateAsync<string>(
            """
            ([input, option]) => {
              const i = document.querySelector(input);
              const target = document.getElementById(i.getAttribute('aria-controls') ?? '');
              const selected = document.querySelector(option + '[aria-selected="true"]');
              return JSON.stringify([i.getAttribute('role'), i.getAttribute('aria-expanded'),
                target?.getAttribute('role') ?? null, i.getAttribute('aria-activedescendant'), selected?.id ?? null]);
            }
            """, new[] { inputSelector, optionSelector });
        return JsonSerializer.Deserialize<string?[]>(json)!;
    }

    private static async Task TypeTriggerAsync(IPage page, string trigger)
    {
        var firstPara = page.Locator(".tm-notion-paragraph[contenteditable='true']").First;
        await firstPara.WaitForAsync(Visible());
        await page.EvaluateAsync(@"() => {
            const el = document.querySelector('.tm-notion-paragraph[contenteditable=""true""]');
            if (!el) return;
            el.focus();
            const range = document.createRange();
            range.selectNodeContents(el);
            range.collapse(false);
            const sel = window.getSelection();
            sel.removeAllRanges();
            sel.addRange(range);
        }");
        var blocksBefore = await page.Locator("[data-notion-block]").CountAsync();
        await page.Keyboard.PressAsync("Enter");
        // the new block exists and holds the caret before the trigger is typed
        await page.WaitForFunctionAsync(
            "n => document.querySelectorAll('[data-notion-block]').length > n && document.activeElement?.isContentEditable === true",
            blocksBefore, new PageWaitForFunctionOptions { Timeout = 10000 });
        await page.Keyboard.TypeAsync(trigger);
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

    private static async Task AssertNoAxeViolationsAsync(IPage page, string selector, string[] rules, string label)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async ([selector, rules]) => {
                const host = document.querySelector(selector) || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, { runOnly: { type: 'rule', values: rules }, resultTypes: ['violations'] });
                return result.violations
                    .filter(v => v.impact === 'critical' || v.impact === 'serious' || v.impact === 'moderate')
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ') + ' => ' + (n.failureSummary ?? '').replace(/\s+/g, ' ').slice(0, 300)).join('; ')})`);
            }
            """,
            new object[] { selector, rules });
        Assert.AreEqual(0, violations.Length,
            $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>Writes a capture into <c>phase-37/</c> - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
    private static async Task CaptureAsync(IPage page, ILocator region, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        var selector = await region.First.EvaluateAsync<string>(
            "e => { e.setAttribute('data-p37-capture', ''); return '[data-p37-capture]'; }");
        await page.Mouse.MoveAsync(1, 1);
        await WaitForLayoutToSettleAsync(page, selector);
        await region.First.ScreenshotAsync(new LocatorScreenshotOptions { Path = CapturePath(name) });
        await region.First.EvaluateAsync("e => e.removeAttribute('data-p37-capture')");
    }

    /// <summary>A capture clipped to the union of several elements' boxes (the toolbar AND the panel under it).</summary>
    private static async Task CaptureUnionAsync(IPage page, string[] selectors, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await WaitForLayoutToSettleAsync(page, string.Join(", ", selectors));
        double left = double.MaxValue, top = double.MaxValue, right = 0, bottom = 0;
        foreach (var selector in selectors)
        {
            var box = await page.Locator(selector).First.BoundingBoxAsync();
            Assert.IsNotNull(box, $"{selector} has a box to capture");
            left = Math.Min(left, box.X);
            top = Math.Min(top, box.Y);
            right = Math.Max(right, box.X + box.Width);
            bottom = Math.Max(bottom, box.Y + box.Height);
        }

        const double pad = 8;
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = CapturePath(name),
            Clip = new Clip { X = (float)Math.Max(0, left - pad), Y = (float)Math.Max(0, top - pad), Width = (float)(right - left + 2 * pad), Height = (float)(bottom - top + 2 * pad) },
        });
    }

    private static string CapturePath(string name)
    {
        var directory = Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "__screenshots__",
            "document-editor-redesign", "phase-37");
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
