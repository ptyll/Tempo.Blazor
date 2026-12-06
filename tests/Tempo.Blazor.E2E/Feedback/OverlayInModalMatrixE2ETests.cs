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

internal enum OverlayInModalCase
{
    MultiSelect,
    DatePicker,
    TimePicker,
    FilterableDropdown,
    EntityPicker,
    DialogMultiSelect,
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
        OverlayInModalCase.MultiSelect or OverlayInModalCase.DialogMultiSelect
            => page.Locator(".tm-overlay-panel.tm-multiselect__popup"),
        OverlayInModalCase.DatePicker => page.Locator(".tm-date-picker-popup"),
        OverlayInModalCase.TimePicker => page.Locator(".tm-time-picker__popup"),
        OverlayInModalCase.FilterableDropdown => page.Locator(".tm-filterable-dropdown-menu"),
        OverlayInModalCase.EntityPicker => page.Locator(".tm-entity-picker__dropdown"),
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
            default:
                throw new ArgumentOutOfRangeException(nameof(c), c, null);
        }
    }
}
