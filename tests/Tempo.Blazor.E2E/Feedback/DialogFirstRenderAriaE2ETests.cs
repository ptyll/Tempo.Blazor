using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E.Feedback;

/// <summary>
/// First-render dialog ARIA (plan 48c82ec9 Fáze 2, <c>DIALOG-ARIA-FIRST-RENDER</c>).
/// Demo <c>/modal-dialog?ssrDialog=true</c> opens a dialog from the query string so
/// the first paint already has <c>role=dialog</c>. Axe (<c>aria-dialog-name</c>,
/// <c>aria-allowed-attr</c>) runs on that first-paint root.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class DialogFirstRenderAriaE2ETests : WasmTestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string SsrDialogName = "Open on first paint";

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
                    runOnly: { type: 'rule', values: ['aria-dialog-name', 'aria-allowed-attr'] },
                    resultTypes: ['violations']
                });
                return result.violations.map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """);
    }

    [TestMethod]
    public async Task SsrOpenDialog_ExposesRoleDialogOnFirstPaint()
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        await context.AddInitScriptAsync(
            "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';");
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/modal-dialog?ssrDialog=true");

        var dialog = page.GetByTestId("ssr-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        Assert.AreEqual("dialog", await dialog.GetAttributeAsync("role"),
            "ExposeSemanticsWhileGated stamps role=dialog on the first paint");
        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-modal"));
        Assert.IsFalse(string.IsNullOrWhiteSpace(await dialog.GetAttributeAsync("aria-labelledby")));

        var named = page.GetByRole(AriaRole.Dialog, new() { Name = SsrDialogName });
        Assert.AreEqual(1, await named.CountAsync(),
            "getByRole('dialog', { name }) finds the SSR dialog without a promote wait");

        var violations = await RunAxeOnDialogAsync(page);
        Assert.AreEqual(0, violations.Length,
            $"first-paint TmDialog must pass aria-dialog-name / aria-allowed-attr: {string.Join(" | ", violations)}");
    }
}

/// <summary>First-render dialog ARIA on the Blazor Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class DialogFirstRenderAriaServerE2ETests : ServerTestBase
{
    [TestMethod]
    public async Task SsrOpenDialog_Renders_On_The_Server_Host()
        => await DialogFirstRenderAriaSmoke.RunAsync(this);
}

/// <summary>First-render dialog ARIA on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class DialogFirstRenderAriaInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    public async Task SsrOpenDialog_Renders_On_The_InteractiveAuto_Host()
        => await DialogFirstRenderAriaSmoke.RunAsync(this);
}

internal static class DialogFirstRenderAriaSmoke
{
    public static async Task RunAsync(PlaywrightTestBase test)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 1000 },
            Locale = "en-US",
        });
        var page = await context.NewPageAsync();
        await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}/modal-dialog?ssrDialog=true");
        var dialog = page.GetByTestId("ssr-dialog-root");
        await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 90_000 });
        Assert.AreEqual("dialog", await dialog.GetAttributeAsync("role"));
        Assert.AreEqual("true", await dialog.GetAttributeAsync("aria-modal"));

        // Raw HTML GET: first paint already carries role=dialog (no JS). Server and Auto
        // prerender the query-opened dialog; WASM has no prerendered markup.
        if (test is ServerTestBase or InteractiveAutoTestBase)
        {
            var response = await context.APIRequest.GetAsync($"{test.AppBaseUrl}/modal-dialog?ssrDialog=true");
            Assert.AreEqual(200, response.Status);
            var html = await response.TextAsync();
            StringAssert.Contains(html, "ssr-dialog-root",
                "raw HTML GET of ?ssrDialog=true already includes the dialog root");
            StringAssert.Contains(html, "role=\"dialog\"",
                "first paint stamps role=dialog (DIALOG-ARIA-FIRST-RENDER)");
        }
    }
}
