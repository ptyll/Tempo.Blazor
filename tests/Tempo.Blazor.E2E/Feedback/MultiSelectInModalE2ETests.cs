using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Tempo demo guard for BeautyFans handoff N8 (plan bcf58df8 Fáze 4). On HEAD a
/// <c>TmMultiSelect</c> <c>popover=manual</c> popup nested under <c>TmModal</c> already
/// reaches <c>:popover-open</c> and the filter takes focus (not a red repro).
/// Fixture: <c>/overlay</c> modal body <c>overlay-modal-multiselect</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class MultiSelectInModalE2ETests : WasmTestBase
{
    private const string Route = "/overlay";

    [TestMethod]
    public async Task MultiSelect_InsideTmModal_PopupReachesPopoverOpen_AndFilterTakesFocus()
    {
        var page = await OpenAppPageAsync($"{BaseUrl}{Route}");
        await page.SetViewportSizeAsync(1440, 1000);

        await page.GetByTestId("overlay-open-modal").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GetByTestId("overlay-modal-multiselect").Locator("[role=combobox]").ClickAsync();
        var popup = page.Locator(".tm-overlay-panel.tm-multiselect__popup");
        await popup.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => el.matches(':popover-open') || !!el.closest('[popover]:popover-open')"),
            "nested MultiSelect popup under TmModal must reach :popover-open (N8).");

        Assert.IsTrue(
            await popup.EvaluateAsync<bool>("el => !!el.closest('.tm-modal-overlay')"),
            "promote paints in the top layer without reparenting the popup out of the modal trap.");

        var filter = popup.Locator(".tm-multiselect__filter-input");
        await filter.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await Assertions.Expect(filter).ToBeFocusedAsync();

        var filterInsideTrap = await page.EvaluateAsync<bool>(
            """
            () => {
                const filter = document.querySelector('.tm-multiselect__filter-input');
                const trap = document.querySelector('.tm-modal-overlay [data-tm-focus-trap-active], .tm-modal-overlay .tm-focus-scope');
                return !!(filter && trap && trap.contains(filter));
            }
            """);
        Assert.IsTrue(filterInsideTrap,
            "the focused MultiSelect filter stays inside the modal trap tree (no ownedPopovers helper).");

        await popup.GetByRole(AriaRole.Option, new() { Name = "Alpha" }).ClickAsync();
        await Assertions.Expect(dialog.Locator(".tm-multiselect__chip")).ToContainTextAsync("Alpha");
    }
}
