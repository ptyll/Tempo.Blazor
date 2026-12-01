using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b phase 44 - <c>HeadingLevel</c> (the header button wrapped in an <c>h3</c>) and the exact
/// DOM order after a pure re-order of retained keyed items on the /feedback
/// <c>accordion-heading-order-card</c>. The headings are verified in the live DOM and in the accessibility
/// role tree, the card is scanned with the full axe wcag2a/2aa + best-practice set in both themes and on a
/// phone, and (only with <c>TM_WRITE_BASELINES</c>) the captures land in
/// <c>__screenshots__/document-editor-redesign/phase-44/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class AccordionHeadingOrderPhase44E2ETests : WasmTestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string Card = "[data-testid='accordion-heading-order-card']";

    private readonly List<string> _clientErrors = [];

    private async Task<IPage> OpenAsync(int width = 1440, int height = 1000)
    {
        var context = await CreateContextAsync();
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => { lock (_clientErrors) _clientErrors.Add("PAGEERROR: " + error); };
        await page.SetViewportSizeAsync(width, height);
        await GotoAppReadyAsync(page, $"{BaseUrl}/feedback");
        await page.Locator(Card).WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
        await page.Locator(Card).ScrollIntoViewIfNeededAsync();
        await WaitForLayoutToSettleAsync(page, Card);
        return page;
    }

    [TestMethod]
    public async Task HeadingLevel_WrapsEveryHeaderInAnH3_InTheLiveDom_AndPassesAxe()
    {
        var page = await OpenAsync();
        var headings = page.Locator($"{Card} h3.tm-accordion-item__heading");

        await Assertions.Expect(headings).ToHaveCountAsync(3);
        await Assertions.Expect(page.Locator($"{Card} h3.tm-accordion-item__heading > button.tm-accordion-item__header"))
            .ToHaveCountAsync(3);

        // The accessibility tree sees three level-3 headings, each named by its title.
        var roleHeadings = page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 3 })
            .Filter(new LocatorFilterOptions { Has = page.Locator("button.tm-accordion-item__header") });
        await Assertions.Expect(roleHeadings).ToHaveCountAsync(3);
        await Assertions.Expect(roleHeadings.Nth(0)).ToContainTextAsync("Install");

        // The heading is named by the title only: the subtitle is the button's description, not part of the name.
        var named = page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 3, Name = "Install", Exact = true });
        await Assertions.Expect(named).ToHaveCountAsync(1);
        var button = page.Locator($"{Card} h3.tm-accordion-item__heading > button").Nth(0);
        var wiring = await button.EvaluateAsync<string[]>(
            "b => [document.getElementById(b.getAttribute('aria-labelledby'))?.textContent, document.getElementById(b.getAttribute('aria-describedby'))?.textContent]");
        Assert.AreEqual("Install", wiring[0], "aria-labelledby -> the title");
        Assert.AreEqual("One package", wiring[1], "aria-describedby -> the subtitle");
        Assert.AreEqual(0, await page.Locator($"{Card} .tm-accordion-item__header div").CountAsync(), "the header holds phrasing content only");

        // The reset keeps the typography of the heading-free DOM: no browser heading margin, button font untouched.
        var metrics = await page.Locator($"{Card} h3.tm-accordion-item__heading").First.EvaluateAsync<string[]>(
            "h => [getComputedStyle(h).marginTop, getComputedStyle(h).marginBottom, getComputedStyle(h.firstElementChild).fontSize]");
        Assert.AreEqual("0px", metrics[0], "heading margin-top reset");
        Assert.AreEqual("0px", metrics[1], "heading margin-bottom reset");
        Assert.AreEqual("14px", metrics[2], "the header button keeps its own 0.875rem font size");

        await AssertAxeAsync(page, "heading card (collapsed)");
        await page.Locator($"{Card} .tm-accordion-item__header").Nth(0).ClickAsync();
        await Assertions.Expect(page.Locator($"{Card} .tm-accordion-item__body")).ToHaveCountAsync(1);
        var ariaExpanded = await page.Locator($"{Card} h3.tm-accordion-item__heading > button").Nth(0).GetAttributeAsync("aria-expanded");
        Assert.AreEqual("true", ariaExpanded, "aria-expanded stays on the button");
        Assert.IsNull(await headings.Nth(0).GetAttributeAsync("aria-expanded"));
        await AssertAxeAsync(page, "heading card (expanded)");
        await CaptureAsync(page, "accordion-heading-expanded-light-1440");
        await ToggleDarkModeAsync(page);
        await WaitForLayoutToSettleAsync(page, Card);
        await AssertAxeAsync(page, "heading card (expanded, dark)");
        await CaptureAsync(page, "accordion-heading-expanded-dark-1440");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task PureReorder_IsKnownAtTheFirstToggle_IndexAndSnapshotFollowTheDom()
    {
        var page = await OpenAsync();
        var keys = page.Locator("[data-testid='accordion-heading-keys']");
        var last = page.Locator("[data-testid='accordion-heading-last']");
        var titles = page.Locator($"{Card} .tm-accordion-item__title");

        await Assertions.Expect(titles).ToHaveTextAsync(["Install", "Theme", "Ship"]);
        await page.Locator("[data-testid='accordion-heading-reverse']").ClickAsync();
        await Assertions.Expect(titles).ToHaveTextAsync(["Ship", "Theme", "Install"]);

        // The first interaction after the move: the browser order, not the order the items were created in.
        var headers = page.Locator($"{Card} .tm-accordion-item__header");
        await headers.Nth(0).ClickAsync();
        await Assertions.Expect(last).ToHaveTextAsync("heading-ship -> open at index 0");
        await headers.Nth(2).ClickAsync();
        await Assertions.Expect(last).ToHaveTextAsync("heading-install -> open at index 2");
        await Assertions.Expect(keys).ToHaveTextAsync("heading-ship, heading-install");

        // Moving back keeps the contract: the snapshot follows the DOM again.
        await page.Locator("[data-testid='accordion-heading-reverse']").ClickAsync();
        await Assertions.Expect(titles).ToHaveTextAsync(["Install", "Theme", "Ship"]);
        await headers.Nth(1).ClickAsync();
        await Assertions.Expect(last).ToHaveTextAsync("heading-theme -> open at index 1");
        await Assertions.Expect(keys).ToHaveTextAsync("heading-install, heading-theme, heading-ship");

        await AssertAxeAsync(page, "heading card (re-ordered, all open)");
        await CaptureAsync(page, "accordion-heading-reordered-light-1440");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task Phone_FitsWithoutOverflow_AndPassesAxe()
    {
        var page = await OpenAsync(390, 844);
        await page.Locator($"{Card} .tm-accordion-item__header").Nth(0).ClickAsync();
        await Assertions.Expect(page.Locator($"{Card} .tm-accordion-item__body")).ToHaveCountAsync(1);
        await WaitForLayoutToSettleAsync(page, Card);

        var overflow = await page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.IsFalse(overflow, "the heading card must not stretch the page horizontally");
        var cardOverflow = await page.Locator(Card).EvaluateAsync<bool>("c => c.scrollWidth > c.clientWidth + 1");
        Assert.IsFalse(cardOverflow, "the chips must not overflow the card");
        await AssertAxeAsync(page, "heading card (phone)");
        await CaptureAsync(page, "accordion-heading-expanded-light-390");
        await ToggleDarkModeAsync(page);
        await WaitForLayoutToSettleAsync(page, Card);
        await AssertAxeAsync(page, "heading card (phone, dark)");
        await CaptureAsync(page, "accordion-heading-expanded-dark-390");
        AssertNoClientErrors();
    }

    private static async Task AssertAxeAsync(IPage page, string label)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async (selector) => {
                const host = document.querySelector(selector) || document.body;
                await Promise.all(document.getAnimations()
                    .filter(a => a.effect && a.effect.getComputedTiming().iterations !== Infinity)
                    .map(a => a.finished.catch(() => { })));
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'best-practice'] },
                    resultTypes: ['violations']
                });
                return result.violations
                    .filter(v => ['critical', 'serious', 'moderate'].includes(v.impact))
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """,
            Card);
        Assert.AreEqual(0, violations.Length,
            $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>Writes a capture into <c>phase-44/</c> - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
    private async Task CaptureAsync(IPage page, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await WaitForLayoutToSettleAsync(page, Card);
        var directory = Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "__screenshots__",
            "document-editor-redesign", "phase-44");
        Directory.CreateDirectory(directory);
        await page.Locator(Card).ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(directory, name + ".png") });
    }

    private void AssertNoClientErrors()
    {
        lock (_clientErrors)
        {
            Assert.IsTrue(_clientErrors.Count == 0, "Unhandled client-side errors occurred:\n" + string.Join("\n", _clientErrors));
        }
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent!;
        }

        throw new InvalidOperationException("repo root not found");
    }
}
