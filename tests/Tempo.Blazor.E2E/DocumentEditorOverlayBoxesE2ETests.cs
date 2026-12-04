using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 32: the overlay content of the editor always has its LAYOUT BOX once the overlay is open.
/// Chromium can promote a <c>popover="manual"</c> root (the command palette backdrop, every <c>TmOverlayPanel</c>) and leave the
/// subtree that was rendered before the promotion without boxes (computed <c>display</c> says flex, <c>getClientRects()</c> is empty): the
/// palette then opened with a 0x0 search header and the token panel with hidden items - the "overlay content without a box" family
/// that failed <c>PropertiesPanels_FitTheInspector_AndTheSidePanelIsBounded</c>, <c>Phase10_PropertiesCommands_OpenPropertiesSidePanel</c> and
/// <c>TokenList_StaysInsideItsPanel</c> intermittently under CPU load. The product fix is <c>flushStaleBoxes</c> in
/// <c>tm-top-layer.js</c> (decision <c>CORE-OVERLAY-OPEN-FIRST-RENDER</c>); this spec opens each surface repeatedly and measures the boxes
/// the moment the overlay is visible - no waiting for the content, so a regression of the promote shows as a failure, not as a slow pass.
/// <para>
/// What this spec proves and what it does not: with the default 12 rounds it is a fast SMOKE of the opens, not proof of the fix - the original defect needed the
/// open right after a selection sync under CPU load and did not reproduce here on the old code. The meaningful run is the STRESS lane:
/// <c>TM_OVERLAY_BOX_ROUNDS=50</c> under load (20 busy loops on the cores the test is pinned to). That same run, with the flush disabled, is the criterion for
/// removing <c>flushStaleBoxes</c> once Chromium no longer leaves a promoted subtree without boxes (docs/overlays.md). The 1440 token-panel leg opens an
/// anchored <c>TmOverlayPanel</c>, so it covers the overlay.js <c>showPanel</c> path (the flush after the open class); the palette covers the
/// <c>promote()</c> path of a modal root; the 390 leg covers the bottom sheet.
/// </para>
/// Writes no files.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[TestCategory("DocumentEditor:Floating")]
[DoNotParallelize]
public sealed class DocumentEditorOverlayBoxesE2ETests : WasmTestBase
{
    // TM_OVERLAY_BOX_ROUNDS raises the loop for a stress run (CPU load); the default keeps the spec cheap in an ordinary batch.
    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("TM_OVERLAY_BOX_ROUNDS"), out var rounds) && rounds > 0 ? rounds : 12;

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    // Every element that must be laid out: the failure names the first one that is not, with the ancestor chain that was measured.
    private const string BoxProbe = """
        (selectors) => {
            const missing = [];
            for (const selector of selectors) {
                const nodes = [...document.querySelectorAll(selector)];
                if (nodes.length === 0) { missing.push(selector + ': not in the DOM'); continue; }
                const node = nodes[0];
                if (node.getClientRects().length === 0) {
                    const chain = [];
                    for (let el = node; el && el !== document.documentElement; el = el.parentElement) {
                        const cs = getComputedStyle(el);
                        chain.push(el.tagName + '.' + (el.className || '').toString().slice(0, 32) + ' display=' + cs.display + ' rects=' + el.getClientRects().length);
                    }
                    missing.push(selector + ': no layout box\n  ' + chain.join('\n  '));
                }
            }
            return missing.join('\n');
        }
        """;

    [TestMethod]
    [Description("The command palette opens with its search header, input and rows laid out - repeated opens, measured as soon as the palette is visible")]
    public async Task CommandPalette_OpensWithItsLayoutBoxes_EveryTime()
    {
        var page = await OpenAsync(1440, 900, touch: false);
        for (var round = 1; round <= Rounds; round++)
        {
            await page.GetByTestId("document-canvas-hidden-input").FocusAsync();
            await page.Keyboard.PressAsync("Control+Shift+P");
            await Assertions.Expect(page.GetByTestId("document-command-palette")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var missing = await page.EvaluateAsync<string>(BoxProbe, new[]
            {
                ".tm-command-palette-header",
                "[data-testid='document-command-palette-search']",
                "[data-testid='document-command-palette-item']",
            });
            Assert.AreEqual(string.Empty, missing, $"command palette, open {round} of {Rounds}");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.GetByTestId("document-command-palette")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        }

        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The token panel opens with its first token and its list laid out - repeated opens, as the popover at 1440 and as the bottom sheet at 390")]
    public async Task TokenPanel_OpensWithItsLayoutBoxes_EveryTime()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("390", 390, 844, true) })
        {
            var page = await OpenAsync(width, height, touch);
            await ClickRibbonAsync(page, "document-ribbon-tab-insert");
            for (var round = 1; round <= Rounds; round++)
            {
                await ClickPopupItemAsync(page, "document-insert-menu", "Insert");
                await Assertions.Expect(page.GetByTestId("document-token-insert-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                // The sheet renders the panel body inside the core drawer; the popover renders the frame itself - the list and its first row are what matter.
                var missing = await page.EvaluateAsync<string>(BoxProbe, new[]
                {
                    ".tm-document-token-menu",
                    ".tm-document-token-menu .tm-rte-token-item",
                });
                Assert.AreEqual(string.Empty, missing, $"token panel at {name}, open {round} of {Rounds}");
                await page.Keyboard.PressAsync("Escape");
                await Assertions.Expect(page.GetByTestId("document-token-insert-panel")).ToBeHiddenAsync(new() { Timeout = 10_000 });
            }

            await page.Context.CloseAsync();
        }
    }

    private async Task<IPage> OpenAsync(int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, FlowingDocumentEditorUrl(BaseUrl, "documentId=contract-demo"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-toolbar"]')
            """, 60_000);
        await WaitForRibbonToSettleAsync(page);
        return page;
    }
}
