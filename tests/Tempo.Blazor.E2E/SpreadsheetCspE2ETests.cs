using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b, phase 46 — CSP guard for the Spreadsheet package and the shared demo shell. The demo
/// Server host serves <c>/spreadsheet?csp=1</c> with a Content-Security-Policy WITHOUT
/// <c>unsafe-eval</c>. The two former eval call paths of <c>TmSpreadsheet</c> (the XLSX file chooser and
/// the workbook download) and the demo's own download/culture helpers must keep working there: they run
/// through the ES modules <c>spreadsheet-interop.js</c> / <c>demo-interop.js</c>.
/// <para>
/// Like <see cref="ModelingCspE2ETests"/> this spec avoids <c>WaitForFunctionAsync</c> (Playwright evaluates
/// its predicate with <c>eval</c>); every wait is a locator wait.
/// </para>
/// </summary>
[TestClass]
[TestCategory("Server")]
public sealed class SpreadsheetCspE2ETests : ServerTestBase
{
    private const string CspSpreadsheetUrl = "/spreadsheet?csp=1";

    [TestMethod]
    [Description("The header Download action saves an .xlsx under a CSP without unsafe-eval")]
    public async Task CspPage_HeaderDownload_SavesWorkbook_WithoutEval()
    {
        var (page, violations) = await OpenAsync();

        var download = await page.RunAndWaitForDownloadAsync(
            () => page.Locator("[data-testid='spreadsheet-header-demo'] [data-testid$='tm-spreadsheet-header-download']").ClickAsync(),
            new PageRunAndWaitForDownloadOptions { Timeout = 30_000 });

        StringAssert.EndsWith(download.SuggestedFilename, ".xlsx");
        await page.GetByText("Downloaded ", new PageGetByTextOptions { Exact = false }).First
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        AssertNoEvalViolations(violations);
    }

    [TestMethod]
    [Description("The header Open action opens the native file chooser under a CSP without unsafe-eval")]
    public async Task CspPage_HeaderOpen_OpensTheFileChooser_WithoutEval()
    {
        var (page, violations) = await OpenAsync();

        var chooser = await page.RunAndWaitForFileChooserAsync(
            () => page.Locator("[data-testid='spreadsheet-header-demo'] [data-testid$='tm-spreadsheet-header-open']").ClickAsync(),
            new PageRunAndWaitForFileChooserOptions { Timeout = 30_000 });

        Assert.IsNotNull(chooser, "Open must reach the hidden XLSX <input> through the package module.");
        AssertNoEvalViolations(violations);
    }

    [TestMethod]
    [Description("The demo page's own Export XLSX button downloads under a CSP without unsafe-eval")]
    public async Task CspPage_DemoExportXlsx_Downloads_WithoutEval()
    {
        var (page, violations) = await OpenAsync();

        var download = await page.RunAndWaitForDownloadAsync(
            () => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Export XLSX" }).ClickAsync(),
            new PageRunAndWaitForDownloadOptions { Timeout = 30_000 });

        StringAssert.StartsWith(download.SuggestedFilename, "spreadsheet_");
        AssertNoEvalViolations(violations);
    }

    private async Task<(IPage Page, List<string> Violations)> OpenAsync()
    {
        var context = await CreateContextAsync();
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var violations = new List<string>();
        var page = await context.NewPageAsync();
        page.Console += (_, message) =>
        {
            if (message.Type == "error"
                && (message.Text.Contains("Refused to evaluate a string as JavaScript", StringComparison.OrdinalIgnoreCase)
                    || message.Text.Contains("unsafe-eval", StringComparison.OrdinalIgnoreCase)))
            {
                violations.Add(message.Text);
            }
        };
        page.PageError += (_, error) =>
        {
            if (error.Contains("EvalError", StringComparison.OrdinalIgnoreCase))
            {
                violations.Add(error);
            }
        };

        await GotoWithoutBootRecoveryAsync(page, $"{BaseUrl}{CspSpreadsheetUrl}", "CSP without unsafe-eval forbids WaitForFunction eval used by the boot gate; this spec waits via locators instead");
        await page.Locator("body[data-blazor-ready]").First
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached, Timeout = 60_000 });
        await page.Locator("[data-testid='spreadsheet-header-demo'] [data-testid$='tm-spreadsheet-header-download']")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        return (page, violations);
    }

    private static void AssertNoEvalViolations(List<string> violations)
        => Assert.IsEmpty(violations, "A CSP eval violation occurred: " + string.Join(" | ", violations));
}
