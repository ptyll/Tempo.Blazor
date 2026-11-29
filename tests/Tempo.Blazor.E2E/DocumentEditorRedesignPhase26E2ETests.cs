using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 26: the review cards of the demo show three authors with three avatar colours, and the table / cell alignment segments are radio groups
/// (one roving tab stop, arrows move AND check, the checked segment is visible in light, dark and forced colors). The screenshots are written by
/// <see cref="DocumentEditorRedesignPhase26CaptureE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase26E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The revisions demo document has three reviewers: the review cards carry three distinct avatar colours")]
    public async Task ReviewCards_ShowThreeAuthors_WithThreeAvatarColours()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900);
        await OpenInspectorTabAsync(page, "revisions");
        var cards = page.Locator("[data-testid='document-side-panel'] .tm-document-review-card");
        await Assertions.Expect(cards.First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.IsTrue(await cards.CountAsync() >= 3, "one card per seeded revision");

        var authors = await page.EvaluateAsync<string[]>("() => [...new Set([...document.querySelectorAll('[data-testid=\"document-side-panel\"] .tm-document-review-card__author')].map(n => n.textContent.trim()))].sort()");
        CollectionAssert.AreEqual(new[] { "Alex Novak", "Demo Reviewer", "Jana Dvorakova" }, authors);

        var colours = await page.EvaluateAsync<string[]>("""
            () => [...new Set([...document.querySelectorAll('[data-testid="document-side-panel"] .tm-document-review-card .tm-avatar')].map(n => getComputedStyle(n).backgroundColor))]
            """);
        Assert.AreEqual(3, colours.Length, $"three authors, three avatar colours ({string.Join(" | ", colours)})");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Table and cell alignment: role=radiogroup / radio, aria-checked (no aria-pressed), ONE roving tab stop on the checked radio, arrows move the focus and the choice, Home / End, and no page scroll")]
    public async Task AlignmentGroups_AreRadioGroups_WithRovingTabindexAndArrowSelection()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900);
        await DocumentEditorRedesignPhase26CaptureE2ETests.OpenTableInspectorAsync(page);

        foreach (var (groupLabelKey, prefix, ids) in new[]
        {
            ("Table alignment", "document-table-properties-align-", new[] { "left", "center", "right" }),
            ("Vertical alignment", "document-cell-properties-valign-", new[] { "top", "middle", "bottom" }),
        })
        {
            var first = page.GetByTestId(prefix + ids[0]);
            var group = first.Locator("xpath=..");
            Assert.AreEqual("radiogroup", await group.GetAttributeAsync("role"), $"{groupLabelKey}: the group is a radiogroup");
            var labelId = await group.GetAttributeAsync("aria-labelledby");
            Assert.IsFalse(string.IsNullOrWhiteSpace(labelId), $"{groupLabelKey}: the group is named by its visible label");
            Assert.IsFalse(string.IsNullOrWhiteSpace(await page.Locator("#" + labelId).TextContentAsync()), $"{groupLabelKey}: the label has text");

            foreach (var id in ids)
            {
                var radio = page.GetByTestId(prefix + id);
                Assert.AreEqual("radio", await radio.GetAttributeAsync("role"), id);
                Assert.IsNull(await radio.GetAttributeAsync("aria-pressed"), $"{id}: a radio is checked, not pressed");
                Assert.IsNotNull(await radio.GetAttributeAsync("aria-checked"), id);
            }

            Assert.AreEqual(1, await group.Locator("[role='radio'][aria-checked='true']").CountAsync(), $"{groupLabelKey}: exactly one checked radio");
            Assert.AreEqual(1, await group.Locator("[role='radio'][tabindex='0']").CountAsync(), $"{groupLabelKey}: exactly one tab stop");
            Assert.AreEqual(1, await group.Locator("[role='radio'][aria-checked='true'][tabindex='0']").CountAsync(), $"{groupLabelKey}: the tab stop is the checked radio");

            // Home selects the first, End the last; an arrow moves to the next one and wraps. The focus follows the choice.
            await page.GetByTestId(prefix + ids[1]).FocusAsync();
            var scrollBefore = await page.EvaluateAsync<double>("() => window.scrollY");
            await page.Keyboard.PressAsync("End");
            await Assertions.Expect(page.GetByTestId(prefix + ids[2])).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
            await Assertions.Expect(page.GetByTestId(prefix + ids[2])).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await Assertions.Expect(page.GetByTestId(prefix + ids[0])).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
            await Assertions.Expect(page.GetByTestId(prefix + ids[0])).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(page.GetByTestId(prefix + ids[1])).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
            await page.Keyboard.PressAsync("ArrowLeft");
            await Assertions.Expect(page.GetByTestId(prefix + ids[0])).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
            await page.Keyboard.PressAsync("Home");
            await Assertions.Expect(page.GetByTestId(prefix + ids[0])).ToBeFocusedAsync();
            Assert.AreEqual(1, await group.Locator("[role='radio'][aria-checked='true'][tabindex='0']").CountAsync(), $"{groupLabelKey}: the tab stop followed the choice");
            var scrollAfter = await page.EvaluateAsync<double>("() => window.scrollY");
            Assert.AreEqual(scrollBefore, scrollAfter, 1, $"{groupLabelKey}: the arrows never scroll the page behind the panel");
        }

        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The checked alignment segment is told apart from the rest by more than a state attribute: a different fill in light and dark, a Highlight fill in forced colors")]
    public async Task AlignmentGroups_CheckedSegment_IsVisible_InLightDarkAndForcedColors()
    {
        foreach (var (mode, dark, forced) in new[] { ("light", false, false), ("dark", true, false), ("forced-colors", false, true) })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, dark, forced);
            await DocumentEditorRedesignPhase26CaptureE2ETests.OpenTableInspectorAsync(page);

            foreach (var selector in new[] { "[data-testid^='document-table-properties-align-']", "[data-testid^='document-cell-properties-valign-']" })
            {
                var look = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                    selector => {
                        const read = n => { const s = getComputedStyle(n); return { background: s.backgroundColor, color: s.color, outline: s.outlineStyle + ' ' + s.outlineWidth + ' ' + s.outlineColor, border: s.borderColor }; };
                        const all = [...document.querySelectorAll(selector)];
                        return { checked: read(all.find(n => n.getAttribute('aria-checked') === 'true')), other: read(all.find(n => n.getAttribute('aria-checked') === 'false')) };
                    }
                    """, selector);
                var checkedLook = look.GetProperty("checked").ToString();
                var otherLook = look.GetProperty("other").ToString();
                Assert.AreNotEqual(otherLook, checkedLook, $"{mode} {selector}: the checked segment must look different from an unchecked one");
                if (forced)
                {
                    // forced colors: the checked segment is a Highlight fill (a system color), not the user agent's Canvas
                    Assert.AreNotEqual(look.GetProperty("other").GetProperty("background").GetString(), look.GetProperty("checked").GetProperty("background").GetString(), $"{mode} {selector}: forced colors fill the checked segment");
                }
            }

            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The keyboard focus ring of the first segment is an outline INSIDE the tray (an inset shadow clipped it), and the checked segment carries the non-hue bar")]
    public async Task AlignmentSegments_FocusRingIsInsideTheTray_AndTheCheckedSegmentHasABar()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900);
        await DocumentEditorRedesignPhase26CaptureE2ETests.OpenTableInspectorAsync(page);

        await page.Keyboard.PressAsync("Shift");
        var first = page.GetByTestId("document-table-properties-align-left");
        await first.FocusAsync();
        var look = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            () => {
                const radios = [...document.querySelectorAll('[data-testid^="document-table-properties-align-"]')];
                const focused = document.activeElement;
                const checked = radios.find(n => n.getAttribute('aria-checked') === 'true');
                const tray = focused.parentElement.getBoundingClientRect();
                const box = focused.getBoundingClientRect();
                const cs = getComputedStyle(focused);
                const ck = getComputedStyle(checked);
                return { outlineStyle: cs.outlineStyle, outlineWidth: cs.outlineWidth, outlineOffset: parseFloat(cs.outlineOffset), insideTray: box.left >= tray.left && box.right <= tray.right, checkedShadow: ck.boxShadow };
            }
            """);
        Assert.AreEqual("solid", look.GetProperty("outlineStyle").GetString(), "a focus ring is drawn");
        Assert.IsTrue(look.GetProperty("outlineOffset").GetDouble() < 0, "the ring is inside the segment, so the tray's overflow cannot clip it");
        Assert.IsTrue(look.GetProperty("insideTray").GetBoolean());
        StringAssert.Contains(look.GetProperty("checkedShadow").GetString(), "inset", "the checked segment has the primary bar (a cue that is not a hue)");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("While a header / footer region menu is open the selection mini toolbar is hidden, and it is back when the menu closes")]
    public async Task HeaderFooterMenu_HidesTheSelectionMiniToolbar_WhileItIsOpen()
    {
        var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId=phase-16-canvas-headers-footers-notes&showToolbar=true&preferLocalDraft=false", 1440, 900);
        var point = await page.EvaluateAsync<double[]>("""
            () => {
                const node = document.querySelector('[data-canvas-header-footer-region][data-region="Header"]');
                node.scrollIntoView({ block: 'center' });
                const rect = node.getBoundingClientRect();
                return [rect.x + rect.width / 2, rect.y + rect.height / 2];
            }
            """);
        await page.Mouse.DblClickAsync((float)point[0], (float)point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-header-footer-editing') === 'true'", 10_000);
        await page.GetByTestId("document-ribbon-tab-header-footer").ClickAsync();
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-mini-toolbar\"]')?.getClientRects().length > 0", 10_000);

        await page.GetByTestId("document-header-footer-preset-menu").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-header-footer-presets-menu").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var visible = await page.EvaluateAsync<bool>("() => [...document.querySelectorAll('.tm-document-editor__mini-toolbar')].some(n => getComputedStyle(n).visibility !== 'hidden')");
        Assert.IsFalse(visible, "the selection mini toolbar steps aside while the presets menu is open");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("document-header-footer-presets-menu")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await WaitForPredicateAsync(page, "() => [...document.querySelectorAll('.tm-document-editor__mini-toolbar')].some(n => getComputedStyle(n).visibility !== 'hidden')", 10_000);
        await page.Context.CloseAsync();
    }

    private async Task<IPage> OpenAsync(string url, int width, int height, bool dark = false, bool forcedColors = false)
    {
        var options = ContextOptions(width, height, false);
        if (forcedColors)
        {
            options.ForcedColors = ForcedColors.Active;
        }

        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        if (dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, "() => !!document.querySelector('.demo-shell')?.classList.contains('dark')", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }
}
