using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// Plan 3d804d82 Fáze 3 / BF-2.19.1-UPSTREAM-API option 3a: a HeaderContent
/// drawer names its overflowing <c>[data-tm-scroll-region]</c> from host
/// <c>aria-labelledby</c>. Demo <c>/modal-dialog</c>. Screenshots land in
/// gitignored TestResults.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class NamedOverflowDrawerWasmE2ETests : WasmTestBase
{
    [TestMethod]
    public async Task HeaderContentDrawer_OverflowingBody_HasAccessibleName_1440()
        => await NamedOverflowDrawerSmoke.RunDrawerAsync(this, 1440, 1000, "wasm-named-overflow-drawer-1440");

    [TestMethod]
    public async Task HeaderContentSheet_OverflowingBody_HasAccessibleName_390()
        => await NamedOverflowDrawerSmoke.RunSheetAsync(this, 390, 844, "wasm-named-overflow-sheet-390");
}

/// <summary>The same named overflowing-drawer contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class NamedOverflowDrawerServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task HeaderContentDrawer_OverflowingBody_HasAccessibleName_1440()
        => await NamedOverflowDrawerSmoke.RunDrawerAsync(this, 1440, 1000, "server-named-overflow-drawer-1440");

    [TestMethod]
    public async Task HeaderContentSheet_OverflowingBody_HasAccessibleName_390()
        => await NamedOverflowDrawerSmoke.RunSheetAsync(this, 390, 844, "server-named-overflow-sheet-390");
}

/// <summary>The same named overflowing-drawer contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class NamedOverflowDrawerInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task HeaderContentDrawer_OverflowingBody_HasAccessibleName_1440()
        => await NamedOverflowDrawerSmoke.RunDrawerAsync(this, 1440, 1000, "auto-named-overflow-drawer-1440");

    [TestMethod]
    public async Task HeaderContentSheet_OverflowingBody_HasAccessibleName_390()
        => await NamedOverflowDrawerSmoke.RunSheetAsync(this, 390, 844, "auto-named-overflow-sheet-390");
}

internal static class NamedOverflowDrawerSmoke
{
    private const string Route = "/modal-dialog";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string RegionName = "Invoice details";
    private const string SheetRegionName = "Invoice lines";

    private static string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "named-overflow-drawer");

    public static Task RunDrawerAsync(PlaywrightTestBase test, int width, int height, string shotName)
        => RunAsync(test, width, height, shotName, "open-named-overflow-drawer",
            "named-overflow-drawer", RegionName);

    public static Task RunSheetAsync(PlaywrightTestBase test, int width, int height, string shotName)
        => RunAsync(test, width, height, shotName, "open-named-overflow-sheet",
            "named-overflow-sheet", SheetRegionName);

    private static async Task RunAsync(
        PlaywrightTestBase test,
        int width,
        int height,
        string shotName,
        string openTestId,
        string hostTestId,
        string expectedName)
    {
        var page = await OpenPageAsync(test, width, height);
        try
        {
            await page.GetByTestId(openTestId).ClickAsync();
            var host = page.GetByTestId(hostTestId);
            var region = host.Locator("[data-tm-scroll-region]");
            await region.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 15_000,
            });
            await PlaywrightTestBase.WaitForLayoutToSettleAsync(page, $"[data-testid='{hostTestId}'] [data-tm-scroll-region]");

            await Assertions.Expect(host.GetByRole(AriaRole.Region, new LocatorGetByRoleOptions { Name = expectedName }))
                .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10_000 });

            var nameState = await page.EvaluateAsync<NameState>(
                """
                (hostTestId) => {
                    const host = document.querySelector(`[data-testid="${hostTestId}"]`);
                    const region = host?.querySelector('[data-tm-scroll-region]');
                    if (!region) return { HasRegion: false, LabelledBy: '', IdsExist: false, Name: '', Role: '' };
                    const labelledBy = region.getAttribute('aria-labelledby') || '';
                    const ids = labelledBy.trim().split(/\s+/).filter(Boolean);
                    const idsExist = ids.length > 0 && ids.every(id => !!document.getElementById(id));
                    const name = ids.map(id => (document.getElementById(id)?.textContent || '').trim())
                        .filter(Boolean).join(' ');
                    return {
                        HasRegion: true,
                        LabelledBy: labelledBy,
                        IdsExist: idsExist,
                        Name: name,
                        Role: region.getAttribute('role') || '',
                    };
                }
                """,
                hostTestId);
            Assert.IsTrue(nameState.HasRegion, "the overflowing drawer body must carry data-tm-scroll-region");
            Assert.AreEqual("region", nameState.Role, "the overflowing body is a named region");
            Assert.IsFalse(string.IsNullOrWhiteSpace(nameState.LabelledBy),
                "aria-labelledby on the scroll region must be non-empty");
            Assert.IsTrue(nameState.IdsExist,
                $"aria-labelledby '{nameState.LabelledBy}' must resolve to existing elements");
            Assert.AreEqual(expectedName, nameState.Name,
                "the scroll region name must match the HeaderContent title");

            await TabUntilScrollRegionAsync(page, hostTestId);
            await Assertions.Expect(page.Locator(":focus")).ToHaveAccessibleNameAsync(expectedName);

            var violations = await RunAxeOnDrawerAsync(page, hostTestId);
            Assert.AreEqual(0, violations.Length,
                $"named overflowing drawer must pass scrollable-region-focusable / aria-allowed-role / aria-valid-attr-value / aria-dialog-name / landmark-unique: {string.Join(" | ", violations)}");

            await ShotPairAsync(test, page, shotName);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static async Task TabUntilScrollRegionAsync(IPage page, string hostTestId)
    {
        for (var i = 0; i < 12; i++)
        {
            var onRegion = await page.EvaluateAsync<bool>(
                """
                (hostTestId) => {
                    const host = document.querySelector(`[data-testid="${hostTestId}"]`);
                    const active = document.activeElement;
                    return !!host && !!active && host.contains(active)
                        && active.hasAttribute('data-tm-scroll-region');
                }
                """,
                hostTestId);
            if (onRegion) return;
            await page.Keyboard.PressAsync("Tab");
        }

        Assert.Fail("Tab from the open drawer never reached the overflowing [data-tm-scroll-region]");
    }

    private static async Task<IPage> OpenPageAsync(PlaywrightTestBase test, int width, int height)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{Route}");
        var section = page.GetByTestId("named-overflow-drawer-section");
        await section.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        await section.ScrollIntoViewIfNeededAsync();
        return page;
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
        Assert.IsTrue(File.Exists(path), $"the named-overflow-drawer screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }

    private static async Task<string[]> RunAxeOnDrawerAsync(IPage page, string hostTestId)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        return await page.EvaluateAsync<string[]>(
            """
            async (hostTestId) => {
                const host = document.querySelector(`[data-testid="${hostTestId}"]`)
                    || document.querySelector('.tm-drawer.tm-focus-scope')
                    || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: {
                        type: 'rule',
                        values: ['scrollable-region-focusable', 'aria-allowed-role', 'aria-valid-attr-value', 'aria-dialog-name', 'landmark-unique']
                    },
                    resultTypes: ['violations']
                });
                return result.violations.map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """,
            hostTestId);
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

    private sealed class NameState
    {
        public bool HasRegion { get; set; }
        public string LabelledBy { get; set; } = "";
        public bool IdsExist { get; set; }
        public string Name { get; set; } = "";
        public string Role { get; set; } = "";
    }
}
