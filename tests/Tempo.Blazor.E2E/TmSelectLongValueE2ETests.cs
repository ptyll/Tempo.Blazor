using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Fáze 5 (3959d2ef): a long selected <c>TmSelect</c> value ellipsizes at 320/390 without
/// overflowing the control; the native <c>title</c> keeps the full label. WASM / Server / Auto
/// with light+dark screenshots in gitignored TestResults. Each test closes its Playwright context.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class TmSelectLongValueWasmE2ETests : WasmTestBase
{
    [TestMethod]
    [DataRow(390)]
    [DataRow(320)]
    public Task LongSelectedValue_Ellipsizes_AndKeepsTitle(int width)
        => TmSelectLongValue.RunAsync(this, width, $"wasm-select-long-{width}");
}

/// <summary>The same long-value contract on the Server demo (:7107).</summary>
[TestClass]
[TestCategory("Server")]
public sealed class TmSelectLongValueServerE2ETests : ServerTestBase
{
    [TestMethod]
    [DataRow(390)]
    [DataRow(320)]
    public Task LongSelectedValue_Ellipsizes_AndKeepsTitle(int width)
        => TmSelectLongValue.RunAsync(this, width, $"server-select-long-{width}");
}

/// <summary>The same long-value contract on the InteractiveAuto demo (:7108).</summary>
[TestClass]
[TestCategory("InteractiveAuto")]
public sealed class TmSelectLongValueInteractiveAutoE2ETests : InteractiveAutoTestBase
{
    [TestMethod]
    [DataRow(390)]
    [DataRow(320)]
    public Task LongSelectedValue_Ellipsizes_AndKeepsTitle(int width)
        => TmSelectLongValue.RunAsync(this, width, $"auto-select-long-{width}");
}

internal static class TmSelectLongValue
{
    private const string FormsPage = "/forms";
    private const string LongLabel =
        "A very long selected value that must ellipsize at three hundred and ninety pixels without overflowing the control";

    private static string ShotDir
        => Path.Combine(TestContextHelper.RepositoryRoot, "tests", "Tempo.Blazor.E2E", "TestResults", "select-long-value");

    public static async Task RunAsync(PlaywrightTestBase test, int width, string shotName)
    {
        var context = await test.CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = 900 },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
        });
        try
        {
            var page = await context.NewPageAsync();
            await test.GotoAppReadyAsync(page, $"{test.AppBaseUrl}{FormsPage}");

            var card = page.Locator("[data-testid='select-long-value-card']");
            await card.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
            await card.ScrollIntoViewIfNeededAsync();

            var select = card.Locator("select.tm-select");
            await Assertions.Expect(select).ToBeVisibleAsync();

            var title = await select.GetAttributeAsync("title");
            Assert.AreEqual(LongLabel, title, "the native title keeps the full selected label");

            var box = await select.EvaluateAsync<int[]>("el => [el.clientWidth, el.scrollWidth]");
            Assert.IsTrue(box[0] > 0, "the select has a laid-out width");
            Assert.IsTrue(box[0] < width - 8,
                $"at {width}px the select must be narrower than the viewport (clientWidth={box[0]})");

            var pageOverflow = await page.EvaluateAsync<bool>(
                "() => document.documentElement.scrollWidth > document.documentElement.clientWidth + 1");
            Assert.IsFalse(pageOverflow, $"the /forms page must not scroll sideways at {width}px");

            await ShotAsync(test, page, shotName);
            await page.Locator("[data-testid='theme-toggle']").First.DispatchEventAsync("click");
            await page.WaitForFunctionAsync(
                "() => document.querySelector('[data-theme=\"dark\"]') !== null",
                null,
                new PageWaitForFunctionOptions { Timeout = 10_000 });
            await ShotAsync(test, page, $"{shotName}-dark");
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    private static async Task ShotAsync(PlaywrightTestBase test, IPage page, string shotName)
    {
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, $"{shotName}.png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = false });
        Assert.IsTrue(File.Exists(path), $"the select-long-value screenshot must exist: {path}");
        test.TestContext.AddResultFile(path);
    }
}
