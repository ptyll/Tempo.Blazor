using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// BeautyFans handoff N1 (plan bcf58df8 Fáze 2). Demo <c>/modal-dialog</c> section
/// <c>dialog-aria-section</c>: <c>AriaDescribedBy</c> and <c>DialogAttributes</c> land on
/// the promoted <c>role=dialog</c> root. Diagnostic screenshots go to gitignored
/// TestResults, never a committed baseline.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class DialogAriaE2ETests : WasmTestBase
{
    private const string Route = "/modal-dialog";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string DescribedDialogName = "Subscribe";
    private const string DescribedModalName = "Dialog description and attributes";

    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "dialog-aria");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent!;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    private async Task<IPage> OpenAsync(int width, int height)
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}{Route}");
        var section = page.GetByTestId("dialog-aria-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();
        return page;
    }

    private async Task ShotAsync(IPage page, string name)
    {
        await page.Mouse.MoveAsync(0, 0);
        await page.EvaluateAsync("() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
        await page.WaitForTimeoutAsync(250);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(ShotDir, $"{name}.png"),
            FullPage = false,
        });
    }

    private static ILocator DescribedDialog(IPage page)
        => page.GetByRole(AriaRole.Dialog, new() { Name = DescribedDialogName });

    private static ILocator DescribedModal(IPage page)
        => page.GetByRole(AriaRole.Dialog, new() { Name = DescribedModalName });

    private static async Task<ILocator> OpenDescribedDialogAsync(IPage page)
    {
        await page.GetByTestId("open-described-dialog").ClickAsync();
        var dialog = DescribedDialog(page);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        return dialog;
    }

    private static async Task<ILocator> OpenDescribedModalAsync(IPage page)
    {
        await page.GetByTestId("open-described-modal").ClickAsync();
        var dialog = DescribedModal(page);
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        return dialog;
    }

    private static async Task DismissDialogAsync(IPage page, ILocator dialog)
    {
        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 15_000,
        });
    }

    private static async Task AssertDescribedByResolvesAsync(IPage page, ILocator dialog)
    {
        var described = await dialog.GetAttributeAsync("aria-describedby");
        Assert.IsFalse(string.IsNullOrWhiteSpace(described), "role=dialog must expose aria-describedby");
        foreach (var id in described!.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Assert.AreEqual(1, await page.Locator($"[id='{id}']").CountAsync(),
                $"aria-describedby id '{id}' must resolve to exactly one element");
        }
    }

    private static async Task<string[]> RunAxeOnDialogAsync(IPage page)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        return await page.EvaluateAsync<string[]>(
            """
            async () => {
                const host = document.querySelector('[role="dialog"], [role="alertdialog"]') || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'rule', values: ['aria-dialog-name', 'aria-valid-attr-value'] },
                    resultTypes: ['violations']
                });
                return result.violations.map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """);
    }

    [TestMethod]
    public async Task DescribedDialog_WiresAriaDescribedBy_AndDialogAttributesOnTheRoot()
    {
        var page = await OpenAsync(1440, 1000);
        var dialog = await OpenDescribedDialogAsync(page);

        Assert.AreEqual("dialog-aria-lead", await dialog.GetAttributeAsync("aria-describedby"),
            "AriaDescribedBy must land on role=dialog, not the overlay");
        await AssertDescribedByResolvesAsync(page, dialog);
        Assert.AreEqual("described-dialog-root", await dialog.GetAttributeAsync("data-testid"),
            "DialogAttributes data-testid overrides the scope's default test id");
        Assert.AreEqual("dialog", await dialog.GetAttributeAsync("role"));
        Assert.IsFalse(string.IsNullOrWhiteSpace(await dialog.GetAttributeAsync("aria-labelledby")),
            "the generated title id still names the dialog");

        var violations = await RunAxeOnDialogAsync(page);
        Assert.AreEqual(0, violations.Length,
            $"open described TmDialog must pass aria-dialog-name / aria-valid-attr-value: {string.Join(" | ", violations)}");
    }

    [TestMethod]
    public async Task DescribedModal_JoinsHostDescribedByAndLandsDialogAttributes()
    {
        var page = await OpenAsync(1440, 1000);
        var dialog = await OpenDescribedModalAsync(page);

        Assert.AreEqual("dialog-aria-heading", await dialog.GetAttributeAsync("aria-labelledby"),
            "AriaLabelledBy must point the modal at the section heading");
        var described = await dialog.GetAttributeAsync("aria-describedby");
        Assert.IsNotNull(described);
        StringAssert.StartsWith(described, "modal-price-summary",
            "TmModal EffectiveAriaDescribedBy keeps the host id first, then the subtitle");
        await AssertDescribedByResolvesAsync(page, dialog);
        Assert.AreEqual("described-modal-root", await dialog.GetAttributeAsync("data-testid"));

        var violations = await RunAxeOnDialogAsync(page);
        Assert.AreEqual(0, violations.Length,
            $"open described TmModal must pass aria-dialog-name / aria-valid-attr-value: {string.Join(" | ", violations)}");
    }

    [TestMethod]
    public async Task DescribedDialog_Screenshots_1440And390_LightAndDark()
    {
        foreach (var (width, height, size) in new[] { (1440, 1000, "1440"), (390, 844, "390") })
        {
            var page = await OpenAsync(width, height);
            await EnsureDemoThemeAsync(page, "light");
            var dialog = await OpenDescribedDialogAsync(page);
            await ShotAsync(page, $"described-dialog-{size}-light");
            await DismissDialogAsync(page, dialog);

            await EnsureDemoThemeAsync(page, "dark");
            await OpenDescribedDialogAsync(page);
            await ShotAsync(page, $"described-dialog-{size}-dark");
        }
    }

    [TestMethod]
    public async Task DescribedModal_Screenshots_1440And390_LightAndDark()
    {
        foreach (var (width, height, size) in new[] { (1440, 1000, "1440"), (390, 844, "390") })
        {
            var page = await OpenAsync(width, height);
            await EnsureDemoThemeAsync(page, "light");
            var dialog = await OpenDescribedModalAsync(page);
            await ShotAsync(page, $"described-modal-{size}-light");
            await DismissDialogAsync(page, dialog);

            await EnsureDemoThemeAsync(page, "dark");
            await OpenDescribedModalAsync(page);
            await ShotAsync(page, $"described-modal-{size}-dark");
        }
    }

    /// <summary>
    /// Fáze 10 (BF-2.17-UPSTREAM-API §13): TmDialog speaks <c>DialogRole</c> and
    /// <c>InitialFocusSelector</c> with the TmModal names — the role override paints
    /// <c>alertdialog</c> and the selector picks the initial focus.
    /// </summary>
    [TestMethod]
    public async Task SelectorDialog_DialogRoleOverride_AndInitialFocusSelector()
    {
        var page = await OpenAsync(1440, 1000);
        await page.GetByTestId("open-selector-dialog").ClickAsync();

        var dialog = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Discard changes?" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("alertdialog", await dialog.GetAttributeAsync("role"),
            "DialogRole=\"alertdialog\" overrides the IsDangerous logic on TmDialog");

        await page.WaitForFunctionAsync(
            "() => document.activeElement && document.activeElement.getAttribute('data-testid') === 'selector-dialog-field'",
            null,
            new PageWaitForFunctionOptions { Timeout = 15_000 });

        var violations = await RunAxeOnDialogAsync(page);
        Assert.AreEqual(0, violations.Length,
            $"open selector TmDialog must pass aria-dialog-name / aria-valid-attr-value: {string.Join(" | ", violations)}");

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });
    }
}

/// <summary>The described-dialog wiring on the Blazor Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class DialogAriaServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task DescribedDialog_Renders_On_The_Server_Host()
        => await DialogAriaSmoke.RunAsync(this);
}

/// <summary>The described-dialog wiring on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class DialogAriaInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task DescribedDialog_Renders_On_The_InteractiveAuto_Host()
        => await DialogAriaSmoke.RunAsync(this);
}

/// <summary>The host-independent smoke both non-WASM lanes run.</summary>
internal static class DialogAriaSmoke
{
    public static async Task RunAsync(PlaywrightTestBase test)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
        });
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add(message);

        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}/modal-dialog");
        var section = page.GetByTestId("dialog-aria-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 90_000 });
        await section.ScrollIntoViewIfNeededAsync();

        await page.GetByTestId("open-described-dialog").ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Subscribe" });
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("dialog-aria-lead", await dialog.GetAttributeAsync("aria-describedby"));
        Assert.AreEqual(1, await page.Locator("[id='dialog-aria-lead']").CountAsync());
        Assert.AreEqual("described-dialog-root", await dialog.GetAttributeAsync("data-testid"));

        await page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 15_000 });

        await page.GetByTestId("open-described-modal").ClickAsync();
        var modal = page.GetByRole(AriaRole.Dialog, new() { Name = "Dialog description and attributes" });
        await modal.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.AreEqual("dialog-aria-heading", await modal.GetAttributeAsync("aria-labelledby"));
        var described = await modal.GetAttributeAsync("aria-describedby");
        Assert.IsFalse(string.IsNullOrWhiteSpace(described));
        foreach (var id in described!.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Assert.AreEqual(1, await page.Locator($"[id='{id}']").CountAsync(),
                $"aria-describedby id '{id}' must resolve to exactly one element");
        }
        Assert.AreEqual("described-modal-root", await modal.GetAttributeAsync("data-testid"));

        Assert.AreEqual(0, errors.Count, "The page raised: " + string.Join(" | ", errors));
    }
}
