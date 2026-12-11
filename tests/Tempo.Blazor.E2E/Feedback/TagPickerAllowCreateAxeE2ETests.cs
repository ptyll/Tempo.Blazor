using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Fáze 1 red repro (plan 48c82ec9, backlog 5e00e4e6). Overlay matrix
/// <c>overlay-modal-tagpicker</c> has no <c>AllowCreate</c>, so the in-modal axe
/// pass never sees the search input inside <c>role=listbox</c>. Demo
/// <c>/pickers</c> does (<c>PickersPage.razor</c> AllowCreate=true). Un-skip in
/// Fáze 5 (5e00e4e6) after variant (a): combobox outside listbox, create row
/// <c>role=option</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class TagPickerAllowCreateAxeE2ETests : WasmTestBase
{
    private const string Route = "/pickers";

    [TestMethod]
    [Ignore("Fáze 5 (5e00e4e6): AllowCreate TagPicker must pass axe aria-required-children; un-skip in inputs/TagPicker/ImmediateByDefault phase")]
    public async Task AllowCreate_OpenListbox_HasNoAriaRequiredChildrenViolation()
    {
        var page = await OpenAppPageAsync($"{BaseUrl}{Route}");
        await page.SetViewportSizeAsync(1440, 1000);

        var trigger = page.Locator(".tm-tag-picker-trigger").First;
        await trigger.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await trigger.ClickAsync();

        var listbox = page.GetByRole(AriaRole.Listbox);
        await listbox.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var violations = await AxeScan.RunRulesAsync(page, ".tm-tag-picker", "aria-required-children");
        Assert.AreEqual(0, violations.Length,
            $"AllowCreate TagPicker listbox must not violate aria-required-children: {string.Join(" | ", violations)}");
    }
}
