using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 146c7e1b phase 38 - <c>TmAccordionItem.AssociateIds</c> (header id, body id, aria-controls,
/// aria-labelledby) and the DOM order of a conditionally inserted item on the /feedback
/// <c>accordion-apg-ids-card</c>. The ids are verified in the live DOM, the card is scanned with
/// the full axe wcag2a/2aa + best-practice set in both themes and on a phone, and (only with
/// <c>TM_WRITE_BASELINES</c>) the captures land in
/// <c>__screenshots__/document-editor-redesign/phase-38/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class AccordionApgIdsPhase38E2ETests : WasmTestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string Card = "[data-testid='accordion-apg-ids-card']";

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
    public async Task AssociateIds_BindHeaderAndBody_InTheLiveDom_AndPassAxe()
    {
        var page = await OpenAsync();
        var headers = page.Locator($"{Card} .tm-accordion-item__header");

        // Collapsed: every header has an id, none carries a dangling aria-controls.
        Assert.AreEqual(2, await headers.CountAsync());
        for (var i = 0; i < 2; i++)
        {
            Assert.IsFalse(string.IsNullOrEmpty(await headers.Nth(i).GetAttributeAsync("id")), "header id");
            Assert.IsNull(await headers.Nth(i).GetAttributeAsync("aria-controls"));
        }
        await AssertAxeAsync(page, "APG card (collapsed)");

        await headers.Nth(0).ClickAsync();
        var body = page.Locator($"{Card} .tm-accordion-item__body");
        await Assertions.Expect(body).ToHaveCountAsync(1);

        var headerId = await headers.Nth(0).GetAttributeAsync("id");
        var bodyId = await body.GetAttributeAsync("id");
        Assert.IsFalse(string.IsNullOrEmpty(bodyId));
        Assert.AreEqual(bodyId, await headers.Nth(0).GetAttributeAsync("aria-controls"), "aria-controls -> body");
        Assert.AreEqual(headerId, await body.GetAttributeAsync("aria-labelledby"), "aria-labelledby -> header");
        Assert.AreEqual("region", await body.GetAttributeAsync("role"));
        var resolves = await page.EvaluateAsync<bool>(
            """
            () => {
                const card = document.querySelector("[data-testid='accordion-apg-ids-card']");
                const h = card.querySelector('.tm-accordion-item__header[aria-controls]');
                const b = card.querySelector('.tm-accordion-item__body');
                return document.getElementById(h.getAttribute('aria-controls')) === b
                    && document.getElementById(b.getAttribute('aria-labelledby')) === h
                    && document.querySelectorAll('[id="' + h.id + '"]').length === 1;
            }
            """);
        Assert.IsTrue(resolves, "the ids resolve to exactly the associated elements");

        await AssertAxeAsync(page, "APG card (expanded)");
        await CaptureAsync(page, "accordion-apg-ids-expanded-light-1440");
        await ToggleDarkModeAsync(page);
        await WaitForLayoutToSettleAsync(page, Card);
        await AssertAxeAsync(page, "APG card (expanded, dark)");
        await CaptureAsync(page, "accordion-apg-ids-expanded-dark-1440");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task InsertedMiddleItem_TakesItsDomIndex_AndTheSnapshotFollowsTheDom()
    {
        var page = await OpenAsync();
        var keys = page.Locator("[data-testid='accordion-apg-keys']");
        var last = page.Locator("[data-testid='accordion-apg-last']");

        await page.Locator("[data-testid='accordion-apg-extra-checkbox'] input[type='checkbox']").CheckAsync();
        var headers = page.Locator($"{Card} .tm-accordion-item__header");
        await Assertions.Expect(headers).ToHaveCountAsync(3);
        await Assertions.Expect(headers.Nth(1)).ToContainTextAsync("Inserted in the middle");

        // Open the LAST item first, then the inserted one: the snapshot must follow the DOM order.
        await headers.Nth(2).ClickAsync();
        await Assertions.Expect(last).ToHaveTextAsync("apg-returns -> open at index 2");
        await headers.Nth(1).ClickAsync();
        await Assertions.Expect(last).ToHaveTextAsync("apg-extra -> open at index 1");
        await Assertions.Expect(keys).ToHaveTextAsync("apg-extra, apg-returns");

        // Edge: every header keeps a unique id after the insertion.
        var ids = await page.Locator($"{Card} .tm-accordion-item__header").EvaluateAllAsync<string[]>("els => els.map(e => e.id)");
        Assert.AreEqual(3, ids.Distinct().Count());
        Assert.IsTrue(ids.All(id => !string.IsNullOrEmpty(id)));

        await AssertAxeAsync(page, "APG card (inserted item, two open)");
        await CaptureAsync(page, "accordion-apg-ids-inserted-light-1440");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task Phone_FitsWithoutOverflow_AndPassesAxe()
    {
        var page = await OpenAsync(390, 844);
        await page.Locator($"{Card} .tm-accordion-item__header").Nth(0).ClickAsync();
        await WaitForLayoutToSettleAsync(page, Card);

        var overflow = await page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.IsFalse(overflow, "the APG card must not stretch the page horizontally");
        var broken = await page.EvaluateAsync<string[]>(
            """
            () => [...document.querySelectorAll("[data-testid='accordion-apg-keys'], [data-testid='accordion-apg-last']")]
                .filter(c => {
                    const range = document.createRange();
                    range.selectNodeContents(c);
                    return range.getClientRects().length > 1;
                })
                .map(c => c.dataset.testid)
            """);
        Assert.AreEqual(0, broken.Length, "a read-out chip must not wrap mid-word: " + string.Join(", ", broken));
        var cardOverflow = await page.Locator(Card).EvaluateAsync<bool>("c => c.scrollWidth > c.clientWidth + 1");
        Assert.IsFalse(cardOverflow, "the chips must not overflow the card");
        await AssertAxeAsync(page, "APG card (phone)");
        await CaptureAsync(page, "accordion-apg-ids-expanded-light-390");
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

    /// <summary>Writes a capture into <c>phase-38/</c> - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
    private async Task CaptureAsync(IPage page, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await WaitForLayoutToSettleAsync(page, Card);
        var directory = Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "__screenshots__",
            "document-editor-redesign", "phase-38");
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
