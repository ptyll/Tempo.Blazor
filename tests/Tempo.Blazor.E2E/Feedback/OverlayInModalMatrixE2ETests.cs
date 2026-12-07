using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Fáze 4 / N8 matrix: popover inputs nested under <c>TmModal</c> / <c>TmDialog</c>.
/// Fixture: <c>/overlay</c> (<c>overlay-open-modal</c>, <c>overlay-open-dialog</c>).
/// WASM covers every in-modal input; Server covers MultiSelect + DatePicker.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class OverlayInModalMatrixWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public Task MultiSelect_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task DialogMultiSelect_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task DialogMultiSelect_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task DialogMultiSelect_ClickDialogBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task MultiSelect_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task MultiSelect_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task MultiSelect_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task MultiSelect_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task DialogMultiSelect_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.DialogMultiSelect);

    // ── Fáze 11: the previously-inferred OverlayPanel inputs get real fixtures and the full
    // gesture matrix, plus the original double nesting (TmDialog → TmModal → MultiSelect). ──

    [TestMethod]
    public Task Dropdown_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_Escape_ClosesPopupThenModalThenDialog()
        => OverlayInModalMatrix.EscapeNestedAsync(this);

    [TestMethod]
    public Task Dropdown_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task Dropdown_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task Dropdown_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedNestedClosesPopupOnlyAsync(this);

    [TestMethod]
    public Task Dropdown_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_CommitsValue_NestedModalStaysOpen()
        => OverlayInModalMatrix.CommitNestedValueAsync(this);

    // ── Fáze 11: scoped axe on the OPEN state of every matrix popup (wcag2a/wcag2aa on the
    // .tm-modal-overlay, which still owns the promoted popup — promote never reparents). ──

    [TestMethod]
    public Task MultiSelect_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task DialogMultiSelect_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task Dropdown_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenPopupAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_OpenPopup_AxeClean()
        => OverlayInModalMatrix.AxeOpenNestedPopupAsync(this);

    // ── Fáze 11: dark-theme pass — the promoted popup paints the dark tokens and holds AA. ──

    [TestMethod]
    public Task MultiSelect_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task DialogMultiSelect_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task Dropdown_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenPopupAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_OpenPopup_Dark_UsesDarkTokens_AndHoldsContrast()
        => OverlayInModalMatrix.DarkOpenNestedPopupAsync(this);
}

/// <summary>The same MultiSelect + DatePicker contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class OverlayInModalMatrixServerE2ETests : ServerTestBase
{
    [TestMethod]
    public Task MultiSelect_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.DatePicker);
}

/// <summary>
/// The in-modal matrix on the InteractiveAuto demo (:7108, Fáze 11): the promote/layer contract
/// (Escape peels popup → host) for EVERY matrix input, the commit for the new fixtures, and the
/// full gesture set for the two representative inputs (MultiSelect + DatePicker, mirroring the
/// Server lane).
/// </summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class OverlayInModalMatrixInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public Task MultiSelect_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task TimePicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.TimePicker);

    [TestMethod]
    public Task FilterableDropdown_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.FilterableDropdown);

    [TestMethod]
    public Task EntityPicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.EntityPicker);

    [TestMethod]
    public Task DialogMultiSelect_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.DialogMultiSelect);

    [TestMethod]
    public Task Dropdown_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_Escape_ClosesPopupThenHost()
        => OverlayInModalMatrix.EscapeAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_Escape_ClosesPopupThenModalThenDialog()
        => OverlayInModalMatrix.EscapeNestedAsync(this);

    [TestMethod]
    public Task MultiSelect_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_TabFromPopup_StaysInsideModalOverlay()
        => OverlayInModalMatrix.TabStaysInsideOverlayAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickModalBody_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickInsideHostClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_ClickDimmedOverlay_ClosesPopupOnly()
        => OverlayInModalMatrix.ClickDimmedClosesPopupOnlyAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task MultiSelect_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.MultiSelect);

    [TestMethod]
    public Task DatePicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.DatePicker);

    [TestMethod]
    public Task Dropdown_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.Dropdown);

    [TestMethod]
    public Task TagPicker_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.TagPicker);

    [TestMethod]
    public Task MultiColumnCombo_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.MultiColumnCombo);

    [TestMethod]
    public Task ContextMenu_CommitsValue_HostStaysOpen()
        => OverlayInModalMatrix.CommitValueAsync(this, OverlayInModalCase.ContextMenu);

    [TestMethod]
    public Task NestedModalMultiSelect_CommitsValue_NestedModalStaysOpen()
        => OverlayInModalMatrix.CommitNestedValueAsync(this);
}

internal enum OverlayInModalCase
{
    MultiSelect,
    DatePicker,
    TimePicker,
    FilterableDropdown,
    EntityPicker,
    DialogMultiSelect,
    Dropdown,
    TagPicker,
    MultiColumnCombo,
    ContextMenu,
    /// <summary>The double-nesting TmDialog → TmModal → MultiSelect (own host opener).</summary>
    NestedModal,
}

internal static class OverlayInModalMatrix
{
    private const string Route = "/overlay";

    public static async Task EscapeAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);

        await page.Keyboard.PressAsync("Escape");
        await ExpectPopupClosedAsync(page, c);
        await ExpectHostOpenAsync(page);

        await page.Keyboard.PressAsync("Escape");
        await ExpectHostClosedAsync(page);
    }

    public static async Task TabStaysInsideOverlayAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);

        var before = await page.EvaluateAsync<string?>(
            "() => document.activeElement === document.body ? null : document.activeElement?.outerHTML ?? null");
        await page.Keyboard.PressAsync("Tab");
        var isBody = await page.EvaluateAsync<bool>("() => document.activeElement === document.body");
        var inside = await page.EvaluateAsync<bool>(
            """
            () => {
                const active = document.activeElement;
                const overlay = document.querySelector('.tm-modal-overlay');
                return !!(active && overlay && overlay.contains(active));
            }
            """);
        var after = await page.EvaluateAsync<string?>(
            "() => document.activeElement === document.body ? null : document.activeElement?.outerHTML ?? null");
        Assert.IsFalse(isBody, $"{c}: Tab from the open popup must not dump focus onto document.body");
        Assert.IsTrue(inside, $"{c}: Tab from the open popup must keep focus inside .tm-modal-overlay");
        Assert.AreNotEqual(before, after, $"{c}: Tab must move focus");
        await ExpectHostOpenAsync(page);
    }

    public static async Task ClickInsideHostClosesPopupOnlyAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);

        var body = page.GetByTestId(c == OverlayInModalCase.DialogMultiSelect
            ? "overlay-dialog-body"
            : "overlay-modal-body");
        await page.EvaluateAsync(
            """
            () => {
                window.__tmOverlayBodyClickInside = null;
                window.addEventListener('click', e => {
                    window.__tmOverlayBodyClickInside = !!(e.target
                        && typeof e.target.closest === 'function'
                        && e.target.closest('.tm-modal-container'));
                }, { capture: true, once: true });
            }
            """);
        // DatePicker/TimePicker TrapFocus marks the rest of the modal inert; force the click so
        // overlay.js capture pointerdown still dismisses without Playwright actionability blocking.
        await body.ClickAsync(new LocatorClickOptions { Force = true });
        Assert.IsTrue(
            await page.EvaluateAsync<bool>("() => window.__tmOverlayBodyClickInside === true"),
            $"{c}: the host-body click must land inside .tm-modal-container");
        await ExpectPopupClosedAsync(page, c);
        await ExpectHostOpenAsync(page);
    }

    public static async Task ClickDimmedClosesPopupOnlyAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);

        await page.Mouse.ClickAsync(8, 8);
        await ExpectPopupClosedAsync(page, c);
        await ExpectHostOpenAsync(page);
    }

    public static async Task CommitValueAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);
        await CommitAsync(page, c);
        await ExpectHostOpenAsync(page);
    }

    // ── Fáze 11: the double nesting TmDialog → TmModal → MultiSelect ──────────────────────────

    public static async Task EscapeNestedAsync(PlaywrightTestBase test)
    {
        var page = await OpenNestedHostAsync(test);
        await OpenNestedPopupAsync(page);

        await page.Keyboard.PressAsync("Escape");
        await ExpectPopupClosedAsync(page, OverlayInModalCase.NestedModal);
        await ExpectHostCountAsync(test, page, 2);

        await page.Keyboard.PressAsync("Escape");
        await ExpectHostCountAsync(test, page, 1);

        await page.Keyboard.PressAsync("Escape");
        // All layers closed: the settle helper needs ≥1 matching element, so the closed state
        // is a plain detached wait, not a count+settle.
        await ExpectHostClosedAsync(page);
    }

    public static async Task ClickDimmedNestedClosesPopupOnlyAsync(PlaywrightTestBase test)
    {
        var page = await OpenNestedHostAsync(test);
        await OpenNestedPopupAsync(page);

        await page.Mouse.ClickAsync(8, 8);
        await ExpectPopupClosedAsync(page, OverlayInModalCase.NestedModal);
        await ExpectHostCountAsync(test, page, 2);
    }

    public static async Task CommitNestedValueAsync(PlaywrightTestBase test)
    {
        var page = await OpenNestedHostAsync(test);
        await OpenNestedPopupAsync(page);

        await Popup(page, OverlayInModalCase.NestedModal)
            .GetByRole(AriaRole.Option, new() { Name = "Alpha" }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("overlay-nested-multiselect").Locator(".tm-multiselect__chip"))
            .ToContainTextAsync("Alpha");
        await ExpectHostCountAsync(test, page, 2);
    }

    // ── Fáze 11: scoped axe on the OPEN popup state ────────────────────────────────────────────

    public static async Task AxeOpenPopupAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);
        await OpenPopupAsync(page, c);

        var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
        Assert.AreEqual(0, violations.Length,
            $"{c}: the open in-modal popup must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
    }

    public static async Task AxeOpenNestedPopupAsync(PlaywrightTestBase test)
    {
        var page = await OpenNestedHostAsync(test);
        await OpenNestedPopupAsync(page);

        var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
        Assert.AreEqual(0, violations.Length,
            $"NestedModal: the open in-modal popup must have no critical/serious a11y violations: {string.Join(" | ", violations)}");
    }

    // ── Fáze 11: dark-theme pass — the promoted popup paints the dark tokens and holds AA ──────

    public static async Task DarkOpenPopupAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await OpenHostAsync(test, c);

        var lightProbe = await ProbeSurfaceTokenAsync(page);
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null", null, new() { Timeout = 10_000 });
        var darkProbe = await ProbeSurfaceTokenAsync(page);
        Assert.AreNotEqual(lightProbe, darkProbe,
            $"{c}: the dark theme must change the surface token the popup paints");

        await OpenPopupAsync(page, c);

        var popupBackground = await Popup(page, c).EvaluateAsync<string>(
            "el => getComputedStyle(el).backgroundColor");
        Assert.AreEqual(darkProbe, popupBackground,
            $"{c}: the promoted popup must paint var(--tm-bg-surface) resolved in dark");

        var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
        Assert.AreEqual(0, violations.Length,
            $"{c}: the dark open popup must hold color-contrast (and every wcag2a/2aa rule): {string.Join(" | ", violations)}");
    }

    public static async Task DarkOpenNestedPopupAsync(PlaywrightTestBase test)
    {
        var page = await OpenNestedHostAsync(test);

        var lightProbe = await ProbeSurfaceTokenAsync(page);
        await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-theme=\"dark\"]') !== null", null, new() { Timeout = 10_000 });
        var darkProbe = await ProbeSurfaceTokenAsync(page);
        Assert.AreNotEqual(lightProbe, darkProbe,
            "NestedModal: the dark theme must change the surface token the popup paints");

        await OpenNestedPopupAsync(page);

        var popupBackground = await Popup(page, OverlayInModalCase.NestedModal).EvaluateAsync<string>(
            "el => getComputedStyle(el).backgroundColor");
        Assert.AreEqual(darkProbe, popupBackground,
            "NestedModal: the promoted popup must paint var(--tm-bg-surface) resolved in dark");

        var violations = await AxeScan.RunAsync(page, ".tm-modal-overlay");
        Assert.AreEqual(0, violations.Length,
            $"NestedModal: the dark open popup must hold color-contrast (and every wcag2a/2aa rule): {string.Join(" | ", violations)}");
    }

    /// <summary>Resolves <c>var(--tm-bg-surface)</c> in the page's current theme (probe element).</summary>
    private static async Task<string> ProbeSurfaceTokenAsync(IPage page) =>
        await page.EvaluateAsync<string>(
            """
            () => {
                const host = document.querySelector('[data-theme]') || document.body;
                const probe = document.createElement('div');
                probe.style.backgroundColor = 'var(--tm-bg-surface)';
                host.appendChild(probe);
                const value = getComputedStyle(probe).backgroundColor;
                probe.remove();
                return value;
            }
            """);

    private static async Task<IPage> OpenNestedHostAsync(PlaywrightTestBase test)
    {
        var page = await test.OpenAppPageAsync($"{test.AppBaseUrl}{Route}",
            new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1440, Height = 1000 } });
        await page.GetByTestId("overlay-open-dialog").ClickAsync();
        await page.Locator(".tm-modal-overlay").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GetByTestId("overlay-open-nested-modal").ClickAsync();
        await ExpectHostCountAsync(test, page, 2);
        return page;
    }

    private static async Task OpenNestedPopupAsync(IPage page)
    {
        await ScrollAndClickAsync(page.GetByTestId("overlay-nested-multiselect").Locator("[role=combobox]"));
        var popup = Popup(page, OverlayInModalCase.NestedModal);
        await popup.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => el.matches(':popover-open') || !!el.closest('[popover]:popover-open')"),
            "NestedModal: the doubly-nested popup must reach :popover-open");
        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => !!el.closest('.tm-modal-overlay')"),
            "NestedModal: promote must not reparent the popup out of the modal overlay");
    }

    private static async Task<IPage> OpenHostAsync(PlaywrightTestBase test, OverlayInModalCase c)
    {
        var page = await test.OpenAppPageAsync($"{test.AppBaseUrl}{Route}",
            new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1440, Height = 1000 } });
        await page.GetByTestId(OpenHostTestId(c)).ClickAsync();
        var overlay = page.Locator(".tm-modal-overlay");
        await overlay.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        return page;
    }

    private static string OpenHostTestId(OverlayInModalCase c)
        => c == OverlayInModalCase.DialogMultiSelect ? "overlay-open-dialog" : "overlay-open-modal";

    private static async Task OpenPopupAsync(IPage page, OverlayInModalCase c)
    {
        switch (c)
        {
            case OverlayInModalCase.MultiSelect:
            case OverlayInModalCase.DialogMultiSelect:
                await ScrollAndClickAsync(page.GetByTestId(TriggerTestId(c)).Locator("[role=combobox]"));
                break;
            case OverlayInModalCase.DatePicker:
                await ScrollAndClickAsync(page.Locator("[data-testid='overlay-datepicker'] .tm-date-picker-trigger"));
                break;
            case OverlayInModalCase.TimePicker:
                await ScrollAndClickAsync(page.Locator("[data-testid='overlay-modal-timepicker'] .tm-time-picker__trigger"));
                break;
            case OverlayInModalCase.FilterableDropdown:
                await ScrollAndClickAsync(page.GetByTestId("overlay-modal-filterable").Locator("[role=combobox]"));
                break;
            case OverlayInModalCase.EntityPicker:
                var input = page.Locator("[data-testid='overlay-modal-entity'] .tm-entity-picker__input");
                await input.ScrollIntoViewIfNeededAsync();
                await input.ClickAsync();
                await input.FillAsync("Ada");
                await page.Locator(".tm-entity-picker__option").Filter(new() { HasText = "Ada Lovelace" })
                    .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
                break;
            case OverlayInModalCase.Dropdown:
                await ScrollAndClickAsync(page.Locator("[data-testid='overlay-modal-dropdown'] .tm-dropdown-trigger"));
                break;
            case OverlayInModalCase.TagPicker:
                await ScrollAndClickAsync(page.Locator("[data-testid='overlay-modal-tagpicker'] .tm-tag-picker-trigger"));
                break;
            case OverlayInModalCase.MultiColumnCombo:
                await ScrollAndClickAsync(page.Locator("[data-testid='overlay-modal-multicolumn'] .tm-multi-column-combo-box__trigger"));
                break;
            case OverlayInModalCase.ContextMenu:
                await ScrollAndClickAsync(page.GetByTestId("overlay-modal-contextmenu").Locator(".tm-context-menu__trigger"));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(c), c, null);
        }

        var popup = Popup(page, c);
        await popup.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => el.matches(':popover-open') || !!el.closest('[popover]:popover-open')"),
            $"{c}: nested popup must reach :popover-open");
        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => !!el.closest('.tm-modal-overlay')"),
            $"{c}: promote must not reparent the popup out of the modal overlay");
    }

    private static async Task ScrollAndClickAsync(ILocator trigger)
    {
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();
    }

    private static ILocator Popup(IPage page, OverlayInModalCase c) => c switch
    {
        OverlayInModalCase.MultiSelect or OverlayInModalCase.DialogMultiSelect or OverlayInModalCase.NestedModal
            => page.Locator(".tm-overlay-panel.tm-multiselect__popup"),
        OverlayInModalCase.DatePicker => page.Locator(".tm-date-picker-popup"),
        OverlayInModalCase.TimePicker => page.Locator(".tm-time-picker__popup"),
        OverlayInModalCase.FilterableDropdown => page.Locator(".tm-filterable-dropdown-menu"),
        OverlayInModalCase.EntityPicker => page.Locator(".tm-entity-picker__dropdown"),
        OverlayInModalCase.Dropdown => page.Locator(".tm-dropdown-menu"),
        OverlayInModalCase.TagPicker => page.Locator(".tm-tag-picker-dropdown"),
        OverlayInModalCase.MultiColumnCombo => page.Locator(".tm-multi-column-combo-box__dropdown"),
        OverlayInModalCase.ContextMenu => page.Locator(".tm-context-menu.tm-overlay-panel"),
        _ => throw new ArgumentOutOfRangeException(nameof(c), c, null),
    };

    private static string TriggerTestId(OverlayInModalCase c) => c switch
    {
        OverlayInModalCase.MultiSelect => "overlay-modal-multiselect",
        OverlayInModalCase.DialogMultiSelect => "overlay-dialog-multiselect",
        _ => throw new ArgumentOutOfRangeException(nameof(c), c, null),
    };

    private static async Task ExpectPopupClosedAsync(IPage page, OverlayInModalCase c)
    {
        await Popup(page, c).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 15_000,
        });
    }

    private static async Task ExpectHostOpenAsync(IPage page)
    {
        var overlay = page.Locator(".tm-modal-overlay");
        // A late Server OnClose must not sneak through a one-shot Count==1.
        await Assertions.Expect(overlay).ToHaveCountAsync(1);
        await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-modal-overlay");
        await Assertions.Expect(overlay).ToHaveCountAsync(1);
    }

    private static async Task ExpectHostCountAsync(PlaywrightTestBase test, IPage page, int count)
    {
        var overlay = page.Locator(".tm-modal-overlay");
        await Assertions.Expect(overlay).ToHaveCountAsync(count);
        try
        {
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-modal-overlay");
        }
        catch (AssertFailedException)
        {
            var diag = await page.EvaluateAsync<string>(
                """
                () => {
                    const transitions = document.getAnimations()
                        .filter(a => a.constructor.name === 'CSSTransition' && a.playState === 'running')
                        .map(a => `${a.transitionProperty} on ${a.effect?.target?.className || a.effect?.target?.tagName} t=${a.currentTime}`);
                    const overlays = [...document.querySelectorAll('.tm-modal-overlay')]
                        .map(n => { const r = n.getBoundingClientRect(); return `${n.className} @${r.left},${r.top},${r.width}x${r.height}`; });
                    const popups = [...document.querySelectorAll('.tm-overlay-panel')]
                        .map(n => `${n.className} open=${n.classList.contains('tm-overlay-panel--open')} popoverOpen=${n.matches(':popover-open')}`);
                    return JSON.stringify({ fonts: document.fonts.status, transitions, overlays, popups });
                }
                """);
            test.TestContext.WriteLine($"SETTLE DIAG (count={count}): {diag}");
            throw;
        }
        await Assertions.Expect(overlay).ToHaveCountAsync(count);
    }

    private static async Task ExpectHostClosedAsync(IPage page)
    {
        await page.Locator(".tm-modal-overlay").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
            Timeout = 15_000,
        });
    }

    private static async Task CommitAsync(IPage page, OverlayInModalCase c)
    {
        switch (c)
        {
            case OverlayInModalCase.MultiSelect:
            case OverlayInModalCase.DialogMultiSelect:
                await Popup(page, c).GetByRole(AriaRole.Option, new() { Name = "Alpha" }).ClickAsync();
                await Assertions.Expect(page.GetByTestId(TriggerTestId(c)).Locator(".tm-multiselect__chip"))
                    .ToContainTextAsync("Alpha");
                break;
            case OverlayInModalCase.DatePicker:
                await page.Locator(".tm-date-picker-popup .tm-date-today-btn").ClickAsync();
                await Popup(page, c).WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Hidden,
                    Timeout = 15_000,
                });
                await Assertions.Expect(
                    page.Locator("[data-testid='overlay-datepicker'] .tm-picker-placeholder")).ToHaveCountAsync(0);
                break;
            case OverlayInModalCase.TimePicker:
                var hours = page.Locator(".tm-time-picker__popup [data-tm-time-segment='hours']");
                var before = await hours.InnerTextAsync();
                await page.Locator(".tm-time-picker__popup [data-tm-time-step='hours'][data-tm-time-delta='1']").ClickAsync();
                await Assertions.Expect(hours).Not.ToHaveTextAsync(before);
                break;
            case OverlayInModalCase.FilterableDropdown:
                await Popup(page, c).GetByRole(AriaRole.Option, new() { Name = "Alpha" }).ClickAsync();
                await Assertions.Expect(page.GetByTestId("overlay-modal-filterable"))
                    .ToContainTextAsync("Alpha");
                break;
            case OverlayInModalCase.EntityPicker:
                await page.Locator(".tm-entity-picker__option").Filter(new() { HasText = "Ada Lovelace" }).ClickAsync();
                await Assertions.Expect(page.Locator("[data-testid='overlay-modal-entity'] .tm-entity-picker__input"))
                    .ToHaveValueAsync("Ada Lovelace");
                break;
            case OverlayInModalCase.Dropdown:
                await Popup(page, c).GetByRole(AriaRole.Menuitem, new() { Name = "Alpha" }).ClickAsync();
                await Assertions.Expect(page.Locator("[data-testid='overlay-modal-dropdown'] .tm-dropdown-trigger"))
                    .ToContainTextAsync("Alpha");
                break;
            case OverlayInModalCase.TagPicker:
                await Popup(page, c).Locator(".tm-tag-option").Filter(new() { HasText = "Design" }).ClickAsync();
                await Assertions.Expect(page.Locator("[data-testid='overlay-modal-tagpicker'] .tm-tag-chip"))
                    .ToContainTextAsync("Design");
                break;
            case OverlayInModalCase.MultiColumnCombo:
                await Popup(page, c).Locator(".tm-multi-column-combo-box__tr").Filter(new() { HasText = "Alpha board" })
                    .ClickAsync();
                await Assertions.Expect(
                        page.Locator("[data-testid='overlay-modal-multicolumn'] .tm-multi-column-combo-box__value"))
                    .ToContainTextAsync("Alpha board", new() { Timeout = 15_000 });
                break;
            case OverlayInModalCase.ContextMenu:
                await Popup(page, c).GetByRole(AriaRole.Menuitem, new() { Name = "Duplicate" }).ClickAsync();
                await Assertions.Expect(page.GetByTestId("overlay-modal-contextmenu-result"))
                    .ToContainTextAsync("Duplicate");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(c), c, null);
        }
    }
}
