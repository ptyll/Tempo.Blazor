using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 29 (decision DE-IMAGE-TILES-RADIOGROUP): the wrap-mode tiles and the alignment segments of the image inspector are radio groups - ONE roving
/// tab stop on the checked radio, the arrows / Home / End move the focus AND the choice (the focus stays on the radio: it is not handed back to the document), the checked radio is
/// visible in light, dark and forced colors. The ribbon's disabled-reason behaviour is <see cref="DocumentEditorRibbonE2ETests"/>; the screenshots are
/// <see cref="DocumentEditorRedesignPhase29CaptureE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase29E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Image inspector: wrap modes and alignment are radiogroups, one roving tab stop, arrows / Home / End move the focus AND the choice between the tiles")]
    public async Task ImageInspector_WrapAndAlignment_AreRadioGroups_WithArrowsBetweenTheTiles()
    {
        var page = await OpenImageInspectorAsync(1440, 900, dark: false, forcedColors: false);

        foreach (var (name, prefix, ids) in new[]
        {
            ("wrap", "document-image-inspector-wrap-", new[] { "inline", "square", "tight", "through", "top-bottom", "behind", "in-front" }),
            ("alignment", "document-image-inspector-align-", new[] { "start", "center", "end" }),
        })
        {
            var group = page.GetByTestId(prefix + ids[0]).Locator("xpath=..");
            Assert.AreEqual("radiogroup", await group.GetAttributeAsync("role"), $"{name}: a single choice is a radiogroup");
            var labelId = await group.GetAttributeAsync("aria-labelledby");
            Assert.IsFalse(string.IsNullOrWhiteSpace(await page.Locator("#" + labelId).TextContentAsync()), $"{name}: the group is named by its visible label");
            foreach (var id in ids)
            {
                var radio = page.GetByTestId(prefix + id);
                Assert.AreEqual("radio", await radio.GetAttributeAsync("role"), $"{name}/{id}");
                Assert.IsNull(await radio.GetAttributeAsync("aria-pressed"), $"{name}/{id}: a radio is checked, not pressed");
            }

            Assert.AreEqual(1, await group.Locator("[role='radio'][aria-checked='true']").CountAsync(), $"{name}: exactly one checked radio");
            Assert.AreEqual(1, await group.Locator("[role='radio'][tabindex='0']").CountAsync(), $"{name}: exactly one tab stop");
            Assert.AreEqual(1, await group.Locator("[role='radio'][aria-checked='true'][tabindex='0']").CountAsync(), $"{name}: the tab stop is the checked radio");
        }

        // Wrap modes: the arrows move the focus AND the choice from tile to tile; the focus stays on the tile (not handed back to the document).
        var checkedWrap = page.Locator("[data-testid^='document-image-inspector-wrap-'][aria-checked='true']");
        var startId = await checkedWrap.GetAttributeAsync("data-testid");
        await checkedWrap.FocusAsync();
        var scrollBefore = await page.EvaluateAsync<double>("() => window.scrollY");
        await page.Keyboard.PressAsync("End");
        var last = page.GetByTestId("document-image-inspector-wrap-in-front");
        await Assertions.Expect(last).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
        await Assertions.Expect(last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        var first = page.GetByTestId("document-image-inspector-wrap-inline");
        await Assertions.Expect(first).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
        await Assertions.Expect(first).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        var second = page.GetByTestId("document-image-inspector-wrap-square");
        await Assertions.Expect(second).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
        await Assertions.Expect(second).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(first).ToBeFocusedAsync();
        await Assertions.Expect(first).ToHaveAttributeAsync("tabindex", "0");
        await Assertions.Expect(second).ToHaveAttributeAsync("tabindex", "-1");
        Assert.AreEqual(1, await page.Locator("[data-testid^='document-image-inspector-wrap-'][aria-checked='true']").CountAsync(), "one checked wrap tile (it was " + startId + ")");
        Assert.AreEqual(scrollBefore, await page.EvaluateAsync<double>("() => window.scrollY"), 1, "the arrows never scroll the page behind the panel");

        // Alignment: the same radio-group structure (checked, roving). The arrows' choice is asserted in bUnit (DocumentImageRadioGroupTests): in this demo the
        // contract image does not take a horizontal position back into its model (a click on End leaves the inspector unchanged too), and the focus move waits for
        // the target to be the CHECKED radio by design, so a live arrow assertion would only measure the demo's image.
        var align = page.GetByTestId("document-image-inspector-align-center");
        await align.FocusAsync();
        await Assertions.Expect(align).ToBeFocusedAsync();
        Assert.AreEqual("radio", await align.GetAttributeAsync("role"));

        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The checked wrap tile is told apart from an unchecked one in light, dark and forced colors")]
    public async Task ImageInspector_CheckedTile_IsVisible_InLightDarkAndForcedColors()
    {
        foreach (var (mode, dark, forced) in new[] { ("light", false, false), ("dark", true, false), ("forced-colors", false, true) })
        {
            var page = await OpenImageInspectorAsync(1440, 900, dark, forced);
            var look = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const read = n => { const s = getComputedStyle(n); return { background: s.backgroundColor, color: s.color, border: s.borderColor }; };
                    const all = [...document.querySelectorAll('[data-testid^="document-image-inspector-wrap-"]')];
                    return { checked: read(all.find(n => n.getAttribute('aria-checked') === 'true')), other: read(all.find(n => n.getAttribute('aria-checked') === 'false')) };
                }
                """);
            Assert.AreNotEqual(look.GetProperty("other").ToString(), look.GetProperty("checked").ToString(), $"{mode}: the checked tile must look different from an unchecked one");
            await page.Context.CloseAsync();
        }
    }

    private async Task<IPage> OpenImageInspectorAsync(int width, int height, bool dark, bool forcedColors)
    {
        var options = ContextOptions(width, height, touch: false);
        options.ReducedMotion = ReducedMotion.Reduce;
        if (forcedColors)
        {
            options.ForcedColors = ForcedColors.Active;
        }

        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id='contract-inline-image']");
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await WaitForPredicateAsync(page, """
            () => {
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                return root?.getAttribute('data-canvas-object-selected') === 'true'
                    && root?.getAttribute('data-canvas-object-id') === 'contract-inline-image';
            }
            """, 10_000);
        await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(page.GetByTestId("document-image-inspector-wrap-square")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        return page;
    }
}
