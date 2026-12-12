using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Fáze 5 (5e00e4e6): AllowCreate TagPicker combobox-outside-listbox inside a TmModal on
/// <c>/pickers</c>. Overlay-matrix TagPicker stays without AllowCreate. Screenshots land in
/// gitignored TestResults. Each test closes its Playwright context.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class TagPickerComboboxWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_1440()
        => TagPickerCombobox.RunKeyboardAsync(this, 1440, 1000, touch: false, "wasm-tagpicker-kb-1440");

    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_390()
        => TagPickerCombobox.RunKeyboardAsync(this, 390, 844, touch: true, "wasm-tagpicker-kb-390");

    [TestMethod]
    public Task ClickOption_ClosesAndSelects_1440()
        => TagPickerCombobox.RunClickOptionAsync(this, 1440, 1000, touch: false, "wasm-tagpicker-click-1440");

    [TestMethod]
    public Task Axe_OpenCombobox_HasNoAriaRequiredChildren_1440()
        => TagPickerCombobox.RunAxeAsync(this, 1440, 1000, "wasm-tagpicker-axe-1440");
}

/// <summary>The same AllowCreate-in-modal contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class TagPickerComboboxServerE2ETests : ServerTestBase
{
    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_1440()
        => TagPickerCombobox.RunKeyboardAsync(this, 1440, 1000, touch: false, "server-tagpicker-kb-1440");

    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_390()
        => TagPickerCombobox.RunKeyboardAsync(this, 390, 844, touch: true, "server-tagpicker-kb-390");

    [TestMethod]
    public Task ClickOption_ClosesAndSelects_1440()
        => TagPickerCombobox.RunClickOptionAsync(this, 1440, 1000, touch: false, "server-tagpicker-click-1440");

    [TestMethod]
    public Task Axe_OpenCombobox_HasNoAriaRequiredChildren_1440()
        => TagPickerCombobox.RunAxeAsync(this, 1440, 1000, "server-tagpicker-axe-1440");
}

/// <summary>The same AllowCreate-in-modal contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class TagPickerComboboxInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_1440()
        => TagPickerCombobox.RunKeyboardAsync(this, 1440, 1000, touch: false, "auto-tagpicker-kb-1440");

    [TestMethod]
    public Task Keyboard_CreateRowEnter_AndEscapeRestoresTrigger_390()
        => TagPickerCombobox.RunKeyboardAsync(this, 390, 844, touch: true, "auto-tagpicker-kb-390");

    [TestMethod]
    public Task ClickOption_ClosesAndSelects_1440()
        => TagPickerCombobox.RunClickOptionAsync(this, 1440, 1000, touch: false, "auto-tagpicker-click-1440");

    [TestMethod]
    public Task Axe_OpenCombobox_HasNoAriaRequiredChildren_1440()
        => TagPickerCombobox.RunAxeAsync(this, 1440, 1000, "auto-tagpicker-axe-1440");
}

internal static class TagPickerCombobox
{
    private const string Route = "/pickers";

    private static string ShotDir
        => Path.Combine(TestContextHelper.RepositoryRoot, "tests", "Tempo.Blazor.E2E", "TestResults", "tagpicker-combobox");

    public static async Task RunKeyboardAsync(
        PlaywrightTestBase test, int width, int height, bool touch, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch);
        try
        {
            await OpenModalAsync(page);
            var picker = ModalPicker(page);
            var trigger = picker.Locator(".tm-tag-picker-trigger");
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-haspopup", "dialog");
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            Assert.IsNull(await trigger.GetAttributeAsync("aria-controls"),
                "aria-controls is omitted while the panel is closed");

            await trigger.ClickAsync();
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
            var listboxId = await trigger.GetAttributeAsync("aria-controls");
            Assert.IsFalse(string.IsNullOrWhiteSpace(listboxId), "open trigger must set aria-controls");
            Assert.IsTrue(listboxId!.EndsWith("-listbox", StringComparison.Ordinal),
                $"panel id must end with -listbox, got {listboxId}");
            await Assertions.Expect(page.Locator($"#{listboxId}")).ToBeVisibleAsync();

            var search = picker.Locator(".tm-tag-picker-search");
            await search.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await Assertions.Expect(search).ToBeFocusedAsync();

            await search.FillAsync("E2ETag");
            await picker.Locator(".tm-tag-create-option").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await search.PressAsync("ArrowDown");
            await Assertions.Expect(search).ToHaveAttributeAsync(
                "aria-activedescendant",
                new System.Text.RegularExpressions.Regex("-opt-create$"),
                new() { Timeout = 15_000 });

            await search.PressAsync("Enter");
            await picker.Locator(".tm-tag-picker-dropdown").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
            await Assertions.Expect(picker.Locator(".tm-tag-chip")).ToContainTextAsync("E2ETag");
            await Assertions.Expect(trigger).ToBeFocusedAsync();
            await Assertions.Expect(page.GetByTestId("tagpicker-allowcreate-modal-form"))
                .ToHaveAttributeAsync("data-submits", "0",
                    new() { Timeout = 5_000 });

            await trigger.ClickAsync();
            await search.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await Assertions.Expect(search).ToHaveValueAsync(string.Empty);
            await ShotPairAsync(test, page, shotName);

            await page.Keyboard.PressAsync("Escape");
            await picker.Locator(".tm-tag-picker-dropdown").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
            await Assertions.Expect(trigger).ToBeFocusedAsync();
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            Assert.IsNull(await trigger.GetAttributeAsync("aria-controls"),
                "aria-controls is omitted again after Escape");
            await Assertions.Expect(page.Locator(".tm-modal-overlay")).ToHaveCountAsync(1);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    public static async Task RunClickOptionAsync(
        PlaywrightTestBase test, int width, int height, bool touch, string shotName)
    {
        var page = await OpenPageAsync(test, width, height, touch);
        try
        {
            await OpenModalAsync(page);
            var picker = ModalPicker(page);
            var trigger = picker.Locator(".tm-tag-picker-trigger");
            await trigger.ClickAsync();

            var option = picker.Locator(".tm-tag-option").First;
            await option.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            var name = (await option.InnerTextAsync()).Trim();
            await option.ClickAsync();

            await picker.Locator(".tm-tag-picker-dropdown").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
            await Assertions.Expect(picker.Locator(".tm-tag-chip")).ToContainTextAsync(name);
            await Assertions.Expect(trigger).ToBeFocusedAsync();
            await ShotPairAsync(test, page, shotName);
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
            var picker = ModalPicker(page);
            await picker.Locator(".tm-tag-picker-trigger").ClickAsync();
            await picker.Locator("[role='listbox']").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            var requiredChildren = await AxeScan.RunRulesAsync(
                page, "[data-testid='tagpicker-allowcreate-modal-picker']", "aria-required-children");
            Assert.AreEqual(0, requiredChildren.Length,
                $"AllowCreate TagPicker listbox must not violate aria-required-children: {string.Join(" | ", requiredChildren)}");

            var targetSize = await AxeScan.RunRulesAsync(
                page, "[data-testid='tagpicker-allowcreate-modal-picker']", "target-size");
            Assert.AreEqual(0, targetSize.Length,
                $"AllowCreate TagPicker must not violate target-size: {string.Join(" | ", targetSize)}");

            await ShotAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static ILocator ModalPicker(IPage page)
        => page.GetByTestId("tagpicker-allowcreate-modal-picker");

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
        await page.GetByTestId("tagpicker-allowcreate-modal-open").WaitForAsync(
            new LocatorWaitForOptions { Timeout = 30_000 });
        return page;
    }

    private static async Task OpenModalAsync(IPage page)
    {
        await page.GetByTestId("tagpicker-allowcreate-modal-open").ClickAsync();
        await page.Locator(".tm-modal-overlay").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, ".tm-modal-overlay");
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
        Assert.IsTrue(File.Exists(path), $"the tagpicker-combobox screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }
}
