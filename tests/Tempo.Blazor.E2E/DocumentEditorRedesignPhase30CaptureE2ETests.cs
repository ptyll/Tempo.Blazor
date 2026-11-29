using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 30: a page break at the END of a document. The command now follows the break with an empty paragraph (so the page it opens holds a caret stop), the
/// page count stays the same when an unrelated block is edited afterwards (the cached layout keeps the trailing page), the status bar names "Page 4 of 4" when the trailing page is in
/// view, and a click on that page puts the caret there so typing works. The screenshots show the page navigator with the trailing empty page and the editor with that page in view, in light
/// and dark. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-30/</c>. NOTE: this class exercises the page-break
/// command and the browser page flow; the cache-versus-fresh divergence itself (the line-breaker probe past the page bottom, the theme key) is pinned by the node tests
/// <c>layout/__tests__/layout-cache-fresh-equivalence.test.mjs</c> and <c>layout-theme-keys.test.mjs</c>, which need deterministic font metrics.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase30CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-30");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The page navigator of a document ending on a page break keeps the trailing empty page after an edit of an unrelated block, light")]
    public Task CaptureTrailingEmptyPage_Light() => CaptureTrailingEmptyPageAsync("light", dark: false);

    [TestMethod]
    [Description("The page navigator of a document ending on a page break keeps the trailing empty page after an edit of an unrelated block, dark")]
    public Task CaptureTrailingEmptyPage_Dark() => CaptureTrailingEmptyPageAsync("dark", dark: true);

    private async Task CaptureTrailingEmptyPageAsync(string mode, bool dark)
    {
        var page = await OpenAsync(1600, 900, dark);
        try
        {
            var pagesBeforeBreak = await ReadPageCountAsync(page);

            // End the document on a page break: the command inserts it after the LAST body block of the model.
            var inserted = await page.EvaluateAsync<string>(
                """
                async () => {
                    const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                    const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                    const model = JSON.parse(interop.getModelJson(handle));
                    const blocks = model?.body?.blocks || model?.Body?.Blocks || [];
                    const last = blocks[blocks.length - 1];
                    return interop.execCommand(handle, 'insertPageBreak', JSON.stringify({ id: 'phase30-trailing-break', blockId: last?.id || last?.Id }));
                }
                """);
            StringAssert.Contains(inserted, "\"changed\":true");
            await WaitForLayoutAsync(page, pagesBeforeBreak + 1);

            // The break is followed by an empty paragraph: the page it opens holds a caret stop.
            var tail = await ReadTailBlocksAsync(page);
            Assert.AreEqual("pagebreak", tail.BreakType.ToLowerInvariant(), "the last-but-one block is the page break");
            Assert.AreEqual("paragraph", tail.LastType.ToLowerInvariant(), "an empty paragraph follows the break");
            Assert.AreEqual(string.Empty, tail.LastText, "the paragraph is empty");

            // An edit of an unrelated block at the start: every later block is reused from the layout cache.
            var versionBeforeEdit = await ReadModelVersionAsync(page);
            var point = await page.EvaluateAsync<int[]>(
                """
                () => {
                    const node = Array.from(document.querySelectorAll('[data-canvas-text-rect]')).find(n => n.getBoundingClientRect().width > 40);
                    node.scrollIntoView({ block: 'center' });
                    const rect = node.getBoundingClientRect();
                    return [Math.round(rect.right - 4), Math.round(rect.top + rect.height / 2)];
                }
                """);
            await page.Mouse.ClickAsync(point[0], point[1]);
            await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-hidden-input\"]')?.focus()");
            await page.Keyboard.PressAsync("Control+Home");
            await page.Keyboard.TypeAsync("x");
            await WaitForPredicateAsync(
                page,
                """
                async before => {
                    const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                    const model = JSON.parse(interop.getModelJson(host?.getAttribute('data-canvas-engine-handle') || ''));
                    return Number(model.version || 0) > before;
                }
                """,
                versionBeforeEdit,
                15_000);
            await WaitForLayoutAsync(page, pagesBeforeBreak + 1);
            Assert.AreEqual(pagesBeforeBreak + 1, await ReadPageCountAsync(page), "the page count (the trailing empty page included) does not change when an unrelated block is edited");

            var expand = page.GetByTestId("document-navigation-expand");
            if (await expand.CountAsync() > 0 && await expand.IsVisibleAsync())
            {
                await expand.ClickAsync();
            }

            var items = page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']");
            await WaitForPredicateAsync(page, $"() => document.querySelectorAll(\"[data-region='nav'] [data-testid='document-page-navigator-item']\").length === {pagesBeforeBreak + 1}", 15_000);
            await items.Last.ScrollIntoViewIfNeededAsync();
            var nav = await page.Locator("[data-region='nav']").First.BoundingBoxAsync();
            var last = await items.Last.BoundingBoxAsync();
            var top = Math.Max(0, nav!.Y);
            var bottom = Math.Min(900, Math.Max(last!.Y + last.Height + 16, top + 200));
            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = Path.Combine(OutputDirectory, $"page-navigator-trailing-empty-page-{mode}.png"),
                Type = ScreenshotType.Png,
                Clip = new Clip { X = (float)Math.Max(0, nav.X), Y = (float)top, Width = (float)Math.Min(nav.Width, 600), Height = (float)(bottom - top) },
            });

            // The trailing page in view: the status bar names it ("Page 4 of 4").
            var lastIndex = pagesBeforeBreak;
            await ScrollToPageAsync(page, lastIndex);
            await WaitForPredicateAsync(
                page,
                $"() => {{ const s = document.querySelector('[data-testid=\"document-status-page-count\"]'); return s?.getAttribute('data-current-page') === '{pagesBeforeBreak + 1}' && s?.getAttribute('data-page-count') === '{pagesBeforeBreak + 1}'; }}",
                15_000);
            var status = page.GetByTestId("document-status-page-count");
            await Assertions.Expect(status).ToContainTextAsync($"Page {pagesBeforeBreak + 1} of {pagesBeforeBreak + 1}");
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"{lastIndex}\"]')", 15_000);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"trailing-page-in-view-{mode}.png"), Type = ScreenshotType.Png, FullPage = false });

            // A click on the trailing page puts the caret there, and typing works. The page top sits under the sticky ribbon, so the page is scrolled down by a
            // header's worth first; the click lands in the upper part of the body (nearer to the empty paragraph than to the footer).
            await page.EvaluateAsync(
                """
                () => {
                    const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                    if (region) { region.scrollTop -= 160; } else { window.scrollBy(0, -160); }
                }
                """);
            var trailingPage = page.Locator($"[data-testid='document-canvas-page'][data-page-index='{lastIndex}']");
            await WaitForPredicateAsync(page, $"() => document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"{lastIndex}\"]').getBoundingClientRect().top > 130", 15_000);
            var box = await trailingPage.BoundingBoxAsync();
            await page.Mouse.ClickAsync((float)(box!.X + box.Width / 2), (float)(box.Y + box.Height * 0.12));
            await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-hidden-input\"]')?.focus()");
            await page.Keyboard.TypeAsync("Z");
            try
            {
                await WaitForPredicateAsync(
                    page,
                    """
                    async () => {
                        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                        const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                        const model = JSON.parse(interop.getModelJson(host?.getAttribute('data-canvas-engine-handle') || ''));
                        const blocks = model?.body?.blocks || [];
                        const lastBlock = blocks[blocks.length - 1];
                        return (lastBlock?.content?.runs || []).map(run => run.text || '').join('') === 'Z';
                    }
                    """,
                    15_000);
            }
            catch (TimeoutException)
            {
                var diagnostics = await page.EvaluateAsync<string>(
                    """
                    async () => {
                        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                        const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                        const model = JSON.parse(interop.getModelJson(host?.getAttribute('data-canvas-engine-handle') || ''));
                        const blocks = model?.body?.blocks || [];
                        const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                        const pointer = ['page-index', 'x', 'y', 'hit-block-id'].map(k => root?.getAttribute('data-canvas-pointer-' + k));
                        return JSON.stringify({ pointer, tail: blocks.slice(-3).map(b => [b.id, b.type, (b.content?.runs || []).map(r => r.text || '').join('')]), first: (blocks[0]?.content?.runs || []).map(r => r.text || '').join('').slice(0, 30) });
                    }
                    """);
                Assert.Fail($"typing on the trailing page did not reach the trailing paragraph; the last blocks are {diagnostics}");
            }

            await WaitForLayoutAsync(page, pagesBeforeBreak + 1);
            Assert.AreEqual(pagesBeforeBreak + 1, await ReadPageCountAsync(page), "typing on the trailing page keeps it the last page");
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    private static async Task<int> ReadModelVersionAsync(IPage page)
        => await page.EvaluateAsync<int>(
            """
            async () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                return Number(JSON.parse(interop.getModelJson(host?.getAttribute('data-canvas-engine-handle') || '')).version || 0);
            }
            """);

    private static Task WaitForLayoutAsync(IPage page, int expectedPageCount)
        => WaitForPredicateAsync(
            page,
            $"() => {{ const r = document.querySelector('[data-testid=\"document-canvas-engine-root\"]'); return r?.getAttribute('data-canvas-layout-complete') === 'true' && r?.getAttribute('data-canvas-page-count') === '{expectedPageCount}'; }}",
            20_000);

    private static Task ScrollToPageAsync(IPage page, int pageIndex)
        => page.EvaluateAsync(
            """
            index => {
                const first = document.querySelector('[data-testid="document-canvas-page"][data-page-index="0"]');
                const stride = first.getBoundingClientRect().height + 24;
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                if (region) {
                    region.scrollTop = index * stride;
                } else {
                    window.scrollTo(0, window.scrollY + first.getBoundingClientRect().top + index * stride);
                }
            }
            """,
            pageIndex);

    private static async Task<(string BreakType, string LastType, string LastText)> ReadTailBlocksAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>(
            """
            async () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const interop = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                const model = JSON.parse(interop.getModelJson(host?.getAttribute('data-canvas-engine-handle') || ''));
                const blocks = model?.body?.blocks || [];
                const last = blocks[blocks.length - 1];
                const before = blocks[blocks.length - 2];
                return JSON.stringify([String(before?.type || ''), String(last?.type || ''), (last?.content?.runs || []).map(run => run.text || '').join('')]);
            }
            """);
        var parts = System.Text.Json.JsonSerializer.Deserialize<string[]>(json)!;
        return (parts[0], parts[1], parts[2]);
    }

    private static async Task<int> ReadPageCountAsync(IPage page)
        => int.Parse(await page.EvaluateAsync<string>("() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-page-count') || '0'"));

    private async Task<IPage> OpenAsync(int width, int height, bool dark)
    {
        var options = ContextOptions(width, height, false);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 60_000);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        }

        return page;
    }
}
