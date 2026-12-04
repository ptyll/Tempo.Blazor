using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 41 (decision <c>DE-REFLOW-NOTES-BLOCK</c>, an extension of <c>DE-PHONE-READING-REFLOW</c>): the phone's reading reflow shows the TEXT of footnotes and endnotes - a
/// closing "Footnotes / Endnotes" block at the end of the galley and a popover (a bottom sheet on a phone) that opens on a tap on the reference marker or on Ctrl+Enter with the caret next to it.
/// Fit page and the desktop are unchanged (the notes stay on their pages), the accessibility mirror carries the notes everywhere. The layout is pinned by the node tests (<c>reflow-notes.test.mjs</c>,
/// <c>interop-reflow.test.mjs</c>); this class pins what a real browser does with it, axe-scans the surfaces and, only with <c>TM_WRITE_BASELINES</c>, captures them into
/// <c>__screenshots__/document-editor-redesign/phase-41/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase41E2ETests : WasmTestBase
{
    private const string DocumentId = "phase-18-canvas-search-outline-toc";
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string FootnoteText = "See annex B for the definitions used in this clause.";
    private const string EndnoteText = "Endnote: the parties signed the annex on the same day.";

    private static readonly (string Name, int Width, int Height)[] PhoneViewports = [("390", 390, 844), ("320", 320, 640)];

    private const string EnginePrelude =
        """
        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
        const handle = host?.getAttribute('data-canvas-engine-handle') || '';
        const interop = window.__tmCanvasInterop;
        const engine = interop.getEngineForTest(handle);
        """;

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(int width, int height, bool touch, bool dark = false, string? query = null)
    {
        var options = ContextOptions(width, height, touch);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        page.Console += (_, message) =>
        {
            // (the demo API answers 404 for the documents that live only in the provider seed - the autosave of this document is one of them; that is not an editor error)
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase) && !message.Text.Contains("Failed to load resource", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"console: {message.Text}");
            }
        };

        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={DocumentId}{query}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        if (dark)
        {
            await ApplyDarkThemeAsync(page);
        }
        else
        {
            await ApplyLightThemeAsync(page);
        }

        return (page, errors);
    }

    private static Task WaitForReflowAsync(IPage page, bool on)
        => WaitForPredicateAsync(
            page,
            $"() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-reflow') === '{(on ? "true" : "false")}'",
            20_000);

    // The galley has been laid out at the column and painted: the zoom, the width and the top of the first page stopped moving.
    private static Task SettleAsync(IPage page)
        => WaitForPredicateAsync(page, """
            () => {
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                const pageEl = document.querySelector('[data-testid="document-canvas-page"]');
                const key = root?.getAttribute('data-canvas-zoom-percent') + '|' + Math.round(pageEl?.getBoundingClientRect().width || 0);
                const now = performance.now();
                if (window.__p41Key !== key) { window.__p41Key = key; window.__p41At = now; }
                return now - window.__p41At > 600 && root?.getAttribute('data-canvas-layout-complete') === 'true';
            }
            """, 30_000);

    // Puts a footnote at offset 10 and an endnote at offset 30 of the first long paragraph through the engine's own commands (the demo documents carry no notes). Returns the block id.
    private static async Task<string> InsertNotesAsync(IPage page, string footnoteText = FootnoteText, string endnoteText = EndnoteText)
    {
        var blockId = await CanvasInteropBridge.EvaluateAsync<string>(page, "([footnote, endnote]) => {" + EnginePrelude +
            """
            const model = engine.modelStore.getModel();
            const blocks = [...(model.body?.blocks || []), ...(model.sections || []).flatMap(s => s.blocks || [])];
            const block = blocks.find(b => b.type === 'paragraph' && (b.content?.runs || [])[0]?.type === 'text' && (b.content.runs[0].text || '').length > 45);
            if (!block) { throw new Error('no long text paragraph: ' + JSON.stringify(blocks.slice(0, 5).map(b => [b.id, b.type, (b.content?.runs || []).length]))); }
            interop.execCommand(handle, 'insertEndnote', JSON.stringify({ blockId: block.id, offset: 30, text: endnote }));
            interop.execCommand(handle, 'insertFootnote', JSON.stringify({ blockId: block.id, offset: 10, text: footnote }));
            return block.id;
            }
            """, new[] { footnoteText, endnoteText });
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-a11y-note-count]')?.getAttribute('data-canvas-a11y-note-count') === '2'", 20_000);
        return blockId;
    }

    private static Task<JsonElement> TargetsAsync(IPage page)
        => CanvasInteropBridge.EvaluateAsync<JsonElement>(page, "() => {" + EnginePrelude +
            """
            const targets = engine.lastRender?.selectionLayout?.reflowNoteTargets || null;
            return {
                reflow: engine.isReflowActive(),
                hasNotesMeta: !!engine.lastRender?.displayList?.layout?.reflowNotes,
                targets: targets && targets.map(t => ({ role: t.role, noteId: t.noteId, blockId: t.blockId, pageIndex: t.pageIndex })),
                noteRegions: (engine.lastRender?.displayList?.noteRegions || []).length,
            };
            }
            """);

    private static async Task WaitForTargetsAsync(IPage page)
        => await WaitForPredicateAsync(page, """
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const engine = window.__tmCanvasInterop?.getEngineForTest(host?.getAttribute('data-canvas-engine-handle') || '');
                const targets = engine?.lastRender?.selectionLayout?.reflowNoteTargets || [];
                return targets.filter(t => t.role === 'reference').length === 2 && targets.filter(t => t.role === 'back').length === 2
                    && engine.lastRender.layoutComplete !== false;
            }
            """, 30_000);

    // Scrolls the target into the middle of the screen and returns where a finger should land (viewport px).
    private static async Task<(double X, double Y)> ScrollToTargetAsync(IPage page, string role, string noteId)
    {
        var point = await CanvasInteropBridge.EvaluateAsync<double[]>(page, "([role, noteId]) => {" + EnginePrelude +
            """
            const target = engine.lastRender.selectionLayout.reflowNoteTargets.find(t => t.role === role && t.noteId === noteId);
            const pageEl = engine.canvasStack.pages.get(String(target.pageIndex)).pageElement;
            const scale = Number(pageEl.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
            const rect = pageEl.getBoundingClientRect();
            const y = rect.top + (target.y + target.height / 2) * scale;
            const delta = y - window.innerHeight * 0.45;
            const scroller = engine.resolveReadingScroller();
            if (scroller && !scroller.isDocument) { scroller.element.scrollTop += delta; } else { window.scrollBy({ top: delta, behavior: 'instant' }); }
            const after = pageEl.getBoundingClientRect();
            return [after.left + (target.x + target.width / 2) * scale, after.top + (target.y + target.height / 2) * scale];
            }
            """, new[] { role, noteId });
        await page.WaitForTimeoutAsync(250);
        // the page may have moved while the scroll settled: ask again
        var settled = await CanvasInteropBridge.EvaluateAsync<double[]>(page, "([role, noteId]) => {" + EnginePrelude +
            """
            const target = engine.lastRender.selectionLayout.reflowNoteTargets.find(t => t.role === role && t.noteId === noteId);
            const pageEl = engine.canvasStack.pages.get(String(target.pageIndex)).pageElement;
            const scale = Number(pageEl.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
            const rect = pageEl.getBoundingClientRect();
            return [rect.left + (target.x + target.width / 2) * scale, rect.top + (target.y + target.height / 2) * scale];
            }
            """, new[] { role, noteId });
        Assert.IsTrue(settled[0] > 0 && settled[0] < 400 && settled[1] > 60 && settled[1] < 640, $"the {role} of {noteId} is on the screen after the scroll: {string.Join(",", settled)}");
        return (settled[0], settled[1]);
    }

    // A phone's sheet closes with the Done of its header (the core sheet has no X); a popover has the X of the frame.
    private static async Task CloseNoteAsync(IPage page)
    {
        var done = page.Locator(".tm-overlay-panel-sheet__done");
        if (await done.CountAsync() > 0)
        {
            await done.First.ClickAsync();
            return;
        }

        await page.GetByTestId("document-note-popover-close").ClickAsync();
    }

    private static Task<double> ReadScrollAsync(IPage page)
        => CanvasInteropBridge.EvaluateAsync<double>(page, "() => {" + EnginePrelude + " const s = engine.resolveReadingScroller(); return s && !s.isDocument ? s.element.scrollTop : window.scrollY; }");

    private static string NoteIdOf(string kind, string[] ids) => ids.Single(id => id.StartsWith(kind, StringComparison.Ordinal));

    private static async Task<string[]> NoteIdsAsync(IPage page)
        => await CanvasInteropBridge.EvaluateAsync<string[]>(page, "() => {" + EnginePrelude + " return engine.modelStore.getModel().notes.map(n => n.id); }");

    // ─── 1. the closing block ────────────────────────────────────────────────

    [TestMethod]
    [Description("Phone reflow: a document with a footnote and an endnote ends with a Footnotes and an Endnotes block, the notes are tap targets, no sideways scroll, mirror carries the notes; light and dark captures")]
    public async Task Phone_Reflow_EndsWithTheNotesBlock_AndMirrorsTheNotes()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var dark in name == "320" ? new[] { false } : new[] { false, true })
            {
                var (page, errors) = await OpenAsync(width, height, touch: true, dark: dark);
                await WaitForReflowAsync(page, on: true);
                await SettleAsync(page);

                var before = await TargetsAsync(page);
                Assert.IsTrue(before.GetProperty("targets").ValueKind == JsonValueKind.Undefined || before.GetProperty("targets").ValueKind == JsonValueKind.Null || before.GetProperty("targets").GetArrayLength() == 0,
                    $"{name}: a document without notes has no notes block and no targets: {before}");
                Assert.IsFalse(before.GetProperty("hasNotesMeta").GetBoolean());

                await InsertNotesAsync(page);
                await WaitForTargetsAsync(page);
                await SettleAsync(page);

                var painted = await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude +
                    " return engine.lastRender.displayList.commands.filter(c => c.type === 'textRun').map(c => c.text).join(' ').replace(/\\s+/g, ' '); }");
                StringAssert.Contains(painted, "Footnotes", $"{name}: the galley has the Footnotes heading");
                StringAssert.Contains(painted, "Endnotes", $"{name}: and the Endnotes heading");
                StringAssert.Contains(painted, FootnoteText, $"{name}: and the text of the footnote is on the canvas");
                StringAssert.Contains(painted, EndnoteText, $"{name}: and the text of the endnote");

                // no sideways scroll, nothing wider than the column
                var scroll = await page.EvaluateAsync<double[]>("() => { const h = document.querySelector('[data-testid=\"document-canvas-engine-host\"]'); return [h.scrollWidth, h.clientWidth, document.documentElement.scrollWidth, window.innerWidth]; }");
                Assert.IsTrue(scroll[0] <= scroll[1] + 1 && scroll[2] <= scroll[3] + 1, $"{name}: no sideways scroll: {string.Join(",", scroll)}");

                // the text alternative: the references and the two lists of the accessibility mirror
                var mirror = await page.EvaluateAsync<JsonElement>(
                    """
                    () => ({
                        references: [...document.querySelectorAll('[data-canvas-a11y-note-reference="true"]')].map(e => e.textContent),
                        groups: [...document.querySelectorAll('[data-canvas-a11y-notes]')].map(e => [e.getAttribute('data-canvas-a11y-notes'), e.tagName + '|' + e.getAttribute('aria-labelledby') + '|' + document.getElementById(e.getAttribute('aria-labelledby'))?.textContent, e.getAttribute('role'), e.textContent]),
                    })
                    """);
                var references = mirror.GetProperty("references").EnumerateArray().Select(e => e.GetString()).OrderBy(x => x == "Endnote 1").ToArray();
                Assert.AreEqual("Footnote 1|Endnote 1", string.Join("|", references), $"{name}: references read by name");
                var groups = mirror.GetProperty("groups").EnumerateArray().Select(g => g.EnumerateArray().Select(x => x.GetString()!).ToArray()).ToArray();
                Assert.AreEqual(2, groups.Length, $"{name}: two lists");
                Assert.AreEqual("footnotes", groups[0][0]);
                Assert.AreEqual("SECTION|" + groups[0][1].Split('|')[1] + "|Footnotes", groups[0][1], $"{name}: a section named by its heading");
                StringAssert.StartsWith(groups[0][3], "Footnotes", $"{name}: the section is led by its heading");
                StringAssert.Contains(groups[0][3], FootnoteText);
                StringAssert.Contains(groups[1][3], EndnoteText);

                if (!dark)
                {
                    await AssertAxeAsync(page, "#document-canvas-a11y-mirror", $"accessibility mirror with notes ({name})");
                    var hint = await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('[data-canvas-a11y-note-reference=\"true\"]')].map(e => e.getAttribute('aria-keyshortcuts') + '|' + e.getAttribute('aria-details'))");
                    Assert.IsTrue(hint.All(h => h.StartsWith("Control+Enter|", StringComparison.Ordinal) && !h.EndsWith("|null", StringComparison.Ordinal)), $"{name}: the references carry the shortcut hint and point at their note: {string.Join(",", hint)}");
                }

                await ScrollToNotesAsync(page);
                await CaptureAsync(page, $"notes-block-{name}-{(dark ? "dark" : "light")}");

                Assert.AreEqual(0, errors.Count, $"{name}: no console or page error: " + string.Join(" | ", errors));
                await page.Context.CloseAsync();
            }
        }
    }

    private static async Task ScrollToNotesAsync(IPage page)
    {
        await CanvasInteropBridge.EvaluateAsync<bool>(page, "() => {" + EnginePrelude +
            """
            const back = engine.lastRender.selectionLayout.reflowNoteTargets.find(t => t.role === 'back' && t.noteId.startsWith('footnote'));
            const pageEl = engine.canvasStack.pages.get(String(back.pageIndex)).pageElement;
            const scale = Number(pageEl.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
            const delta = pageEl.getBoundingClientRect().top + back.y * scale - window.innerHeight * 0.3;
            const scroller = engine.resolveReadingScroller();
            if (scroller && !scroller.isDocument) { scroller.element.scrollTop += delta; } else { window.scrollBy({ top: delta, behavior: 'instant' }); }
            return true;
            }
            """);
        await page.WaitForTimeoutAsync(500);
    }

    // ─── 2. a tap on a marker ────────────────────────────────────────────────

    [TestMethod]
    [Description("Phone reflow: a tap on a reference marker opens the note in a bottom sheet, a tap on plain text does not, the back link scrolls to the reference, Close returns the keyboard to the canvas; axe clean; light and dark captures")]
    public async Task Phone_TapOnTheMarker_OpensTheNoteSheet_AndTheBackLinkScrollsToTheReference()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var dark in name == "320" ? new[] { false } : new[] { false, true })
            {
                var (page, errors) = await OpenAsync(width, height, touch: true, dark: dark);
                await WaitForReflowAsync(page, on: true);
                await SettleAsync(page);
                var insertedBlockId = await InsertNotesAsync(page);
                await WaitForTargetsAsync(page);
                await SettleAsync(page);
                var ids = await NoteIdsAsync(page);
                var footnoteId = NoteIdOf("footnote", ids);
                var endnoteId = NoteIdOf("endnote", ids);

                // a tap in the middle of the text is not a note
                var (textX, textY) = await ScrollToTargetAsync(page, "reference", footnoteId);
                // the caret that the insertion left next to the marker would hide it in the capture: park it at the start of the paragraph
                await PlaceCaretAsync(page, insertedBlockId, 0);
                await CaptureAsync(page, $"reference-markers-{name}-{(dark ? "dark" : "light")}");
                await page.Touchscreen.TapAsync((float)textX, (float)(textY + 70));
                await page.WaitForTimeoutAsync(400);
                Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), $"{name}: a tap on plain text opens no note");

                // a tap on the footnote marker
                var (x, y) = await ScrollToTargetAsync(page, "reference", footnoteId);
                var selectionBefore = await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return JSON.stringify(engine.selectionController.getSelection()); }");
                await page.EvaluateAsync("() => { window.__p41Clicks = []; document.addEventListener('click', e => window.__p41Clicks.push([e.target.tagName, e.target.getAttribute('data-testid'), Math.round(e.clientX), Math.round(e.clientY), e.target.outerHTML.slice(0, 160), !!e.target.closest('[data-testid=\"document-canvas-page\"]'), e.target.parentElement?.className]), true); }");
                await page.Touchscreen.TapAsync((float)x, (float)y);
                var panel = page.GetByTestId("document-note-popover");
                try
                {
                    await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
                }
                catch (PlaywrightException)
                {
                    var dump = await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " const t = engine.lastRender.selectionLayout.reflowNoteTargets.find(t => t.role === 'reference'); return JSON.stringify({ clicks: window.__p41Clicks, tap: " + $"[{x}, {y}]" + ", reflow: engine.isReflowActive(), target: t, scroll: [window.scrollY], inner: [innerWidth, innerHeight], pageRect: engine.canvasStack.pages.get(String(t.pageIndex)).pageElement.getBoundingClientRect(), scale: engine.canvasStack.pages.get(String(t.pageIndex)).pageElement.getAttribute('data-canvas-page-zoom-scale') }); }");
                    Assert.Fail($"{name}: the tap on the marker opened no note: {dump}");
                    throw;
                }

                await Assertions.Expect(page.GetByTestId("document-note-popover-text")).ToHaveTextAsync(FootnoteText);
                await Assertions.Expect(page.Locator(".tm-overlay-panel-sheet")).ToContainTextAsync("Footnote 1");
                Assert.AreEqual("pointer", await panel.GetAttributeAsync("data-note-source"));
                Assert.AreEqual(selectionBefore, await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return JSON.stringify(engine.selectionController.getSelection()); }"), $"{name}: the tap on a marker placed no caret");
                Assert.IsTrue(await page.Locator(".tm-overlay-panel-sheet").CountAsync() >= 1, $"{name}: on a phone the popover is a bottom sheet");
                await WaitForLayoutToSettleAsync(page, "[data-testid='document-note-popover']");
                await CaptureAsync(page, $"note-sheet-footnote-{name}-{(dark ? "dark" : "light")}");
                if (!dark)
                {
                    await AssertAxeAsync(page, ".tm-overlay-panel-sheet", $"note sheet ({name})");
                }

                // a bottom sheet is anchored to the screen, not to the marker: a scroll of the page behind it does not close it (a popover would)
                await page.EvaluateAsync("() => window.scrollBy({ top: 60, behavior: 'instant' })");
                await CanvasInteropBridge.WaitForFramesAsync(page, 30);
                Assert.AreEqual(1, await page.GetByTestId("document-note-popover").CountAsync(), $"{name}: the sheet stays while the page scrolls behind it");

                await CloseNoteAsync(page);
                await Assertions.Expect(panel).ToHaveCountAsync(0, new() { Timeout = 10_000 });
                await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-canvas-hidden-input'", 10_000);

                // the endnote opens its own note; a second tap on the same marker is a fresh popover
                var (ex, ey) = await ScrollToTargetAsync(page, "reference", endnoteId);
                await page.Touchscreen.TapAsync((float)ex, (float)ey);
                await Assertions.Expect(page.GetByTestId("document-note-popover-text")).ToHaveTextAsync(EndnoteText, new() { Timeout = 10_000 });
                await Assertions.Expect(page.Locator(".tm-overlay-panel-sheet")).ToContainTextAsync("Endnote 1");
                await CloseNoteAsync(page);
                await Assertions.Expect(panel).ToHaveCountAsync(0);

                // the back link of the closing block scrolls to the reference and opens no note
                await ScrollToNotesAsync(page);
                var (bx, by) = await ScrollToTargetAsync(page, "back", footnoteId);
                var scrollBefore = await ReadScrollAsync(page);
                await page.Touchscreen.TapAsync((float)bx, (float)by);
                await WaitForPredicateAsync(page, "before => { const h = document.querySelector('[data-testid=\"document-canvas-engine-host\"]'); const e = window.__tmCanvasInterop.getEngineForTest(h.getAttribute('data-canvas-engine-handle')); const s = e.resolveReadingScroller(); return (s && !s.isDocument ? s.element.scrollTop : window.scrollY) < before - 40; }", scrollBefore, 10_000);
                // the caret resumes right after the marker the note was cited by (the footnote was inserted at offset 10: its marker ends at 11)
                var resumed = await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " const f = engine.selectionController.getSelection().focus; return f.blockId + ':' + f.offset; }");
                Assert.AreEqual($"{insertedBlockId}:11", resumed, $"{name}: the back link puts the caret after the marker");
                Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), $"{name}: the back link opens no note");

                Assert.AreEqual(0, errors.Count, $"{name}: no console or page error: " + string.Join(" | ", errors));
                await page.Context.CloseAsync();
            }
        }
    }

    // ─── 3. the keyboard path ────────────────────────────────────────────────

    [TestMethod]
    [Description("Phone reflow: Ctrl+Enter with the caret next to a marker opens the note and moves the focus into it, Escape returns it to the canvas; Ctrl+Enter anywhere else is the plain Enter")]
    public async Task Phone_CtrlEnterNextToTheMarker_OpensTheNote_EscapeReturnsTheFocus()
    {
        var (page, errors) = await OpenAsync(390, 844, touch: true);
        await WaitForReflowAsync(page, on: true);
        await SettleAsync(page);
        var blockId = await InsertNotesAsync(page);
        await WaitForTargetsAsync(page);
        await SettleAsync(page);

        // the caret far from every marker: Ctrl+Enter is a plain Enter (a new paragraph), no note
        var blockCount = await CanvasInteropBridge.EvaluateAsync<int>(page, "() => {" + EnginePrelude + " return engine.modelStore.getModel().body.blocks.length; }");
        await PlaceCaretAsync(page, blockId, 5);
        await page.Keyboard.PressAsync("Control+Enter");
        await WaitForPredicateAsync(page, "count => { const h = document.querySelector('[data-testid=\"document-canvas-engine-host\"]'); const e = window.__tmCanvasInterop.getEngineForTest(h.getAttribute('data-canvas-engine-handle')); return e.modelStore.getModel().body.blocks.length === count + 1; }", blockCount, 10_000);
        Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), "Ctrl+Enter away from a marker opens no note");
        await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return interop.execCommand(handle, 'undo', null); }");
        await WaitForTargetsAsync(page);

        // the caret just after the footnote marker (offset 10 + the one-character marker)
        await PlaceCaretAsync(page, blockId, 11);
        await page.Keyboard.PressAsync("Control+Enter");
        var panel = page.GetByTestId("document-note-popover");
        await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual("keyboard", await panel.GetAttributeAsync("data-note-source"));
        await Assertions.Expect(page.GetByTestId("document-note-popover-text")).ToHaveTextAsync(FootnoteText);
        try
        {
            await WaitForPredicateAsync(page, "() => { const p = document.querySelector('.tm-overlay-panel-sheet') || document.querySelector('[data-testid=\"document-note-popover\"]'); return !!p && p.contains(document.activeElement); }", 10_000);
        }
        catch (TimeoutException)
        {
            Assert.Fail("the keyboard did not move into the note: active = " + await page.EvaluateAsync<string>("() => (document.activeElement?.outerHTML || '').slice(0, 300)"));
        }
        await CaptureAsync(page, "note-sheet-keyboard-390-light");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(panel).ToHaveCountAsync(0, new() { Timeout = 10_000 });
        await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-canvas-hidden-input'", 10_000);

        // the caret right BEFORE the marker belongs to the word that follows: no note, Ctrl+Enter is the plain Enter
        var paragraphs = await CanvasInteropBridge.EvaluateAsync<int>(page, "() => {" + EnginePrelude + " return engine.modelStore.getModel().body.blocks.length; }");
        await PlaceCaretAsync(page, blockId, 10);
        await page.Keyboard.PressAsync("Control+Enter");
        await WaitForPredicateAsync(page, "count => { const h = document.querySelector('[data-testid=\"document-canvas-engine-host\"]'); const e = window.__tmCanvasInterop.getEngineForTest(h.getAttribute('data-canvas-engine-handle')); return e.modelStore.getModel().body.blocks.length === count + 1; }", paragraphs, 10_000);
        Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), "a caret before the marker opens no note");
        await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return interop.execCommand(handle, 'undo', null); }");
        await WaitForTargetsAsync(page);

        // the context-menu key and Shift+F10 reach the same note, and with no marker at the caret Shift+F10 is the ribbon key it was
        foreach (var key in new[] { "ContextMenu", "Shift+F10" })
        {
            await PlaceCaretAsync(page, blockId, 11);
            await page.Keyboard.PressAsync(key);
            await Assertions.Expect(page.GetByTestId("document-note-popover-text")).ToHaveTextAsync(FootnoteText, new() { Timeout = 10_000 });
            Assert.AreEqual("keyboard", await page.GetByTestId("document-note-popover").GetAttributeAsync("data-note-source"), key);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.GetByTestId("document-note-popover")).ToHaveCountAsync(0, new() { Timeout = 10_000 });
            await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-canvas-hidden-input'", 10_000);
        }

        Assert.AreEqual(0, errors.Count, $"no console or page error: " + string.Join(" | ", errors));
        await page.Context.CloseAsync();
    }

    private static async Task PlaceCaretAsync(IPage page, string blockId, int offset)
    {
        await CanvasInteropBridge.EvaluateAsync<string>(page, "([blockId, offset]) => {" + EnginePrelude + " engine.inputBridge.focus(); return interop.selectTextRange(handle, blockId, offset, offset) || ''; }", new object[] { blockId, offset });
        await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-canvas-hidden-input'", 10_000);
    }

    // ─── 4. Fit page, the desktop and an empty note ──────────────────────────

    [TestMethod]
    [Description("Fit page on a phone and the desktop are unchanged: no closing block, no targets, the notes stay in their page areas, a tap opens nothing; the mirror still carries the notes")]
    public async Task FitPage_AndDesktop_KeepTheNotesOnTheirPages()
    {
        var (phone, phoneErrors) = await OpenAsync(390, 844, touch: true);
        await WaitForReflowAsync(phone, on: true);
        await SettleAsync(phone);
        await InsertNotesAsync(phone);
        await WaitForTargetsAsync(phone);

        await phone.GetByTestId("document-zoom-pill-button").ClickAsync();
        await phone.GetByTestId("document-zoom-pill-fit-page").ClickAsync();
        await WaitForReflowAsync(phone, on: false);
        await SettleAsync(phone);
        var fit = await TargetsAsync(phone);
        Assert.IsFalse(fit.GetProperty("reflow").GetBoolean());
        Assert.IsFalse(fit.GetProperty("hasNotesMeta").GetBoolean(), "Fit page has no closing notes block");
        Assert.IsTrue(fit.GetProperty("targets").ValueKind is JsonValueKind.Null or JsonValueKind.Undefined, "and no tap targets");
        Assert.IsTrue(fit.GetProperty("noteRegions").GetInt32() >= 1, "the notes are printed in their page areas");
        var painted = await CanvasInteropBridge.EvaluateAsync<string>(phone, "() => {" + EnginePrelude + " return engine.lastRender.displayList.commands.filter(c => c.type === 'textRun').map(c => c.text).join(' ').replace(/\\s+/g, ' '); }");
        Assert.IsFalse(painted.Contains("Footnotes", StringComparison.Ordinal) && painted.Contains("Endnotes", StringComparison.Ordinal), "no Footnotes / Endnotes headings on a page");
        Assert.AreEqual(2, await phone.Locator("[data-canvas-a11y-note-reference='true']").CountAsync(), "the mirror carries the references in every layout");
        Assert.AreEqual(2, await phone.Locator("[data-canvas-a11y-notes]").CountAsync(), "and the notes");
        Assert.AreEqual(0, await phone.Locator("[data-canvas-a11y-note-reference='true'][aria-keyshortcuts]").CountAsync(), "the shortcut hint is for the reflow only");
        Assert.AreEqual(0, phoneErrors.Count, $"phone: no console or page error: " + string.Join(" | ", phoneErrors));
        await phone.Context.CloseAsync();

        var (desktop, desktopErrors) = await OpenAsync(1440, 900, touch: false);
        await InsertNotesAsync(desktop);
        await SettleAsync(desktop);
        var wide = await TargetsAsync(desktop);
        Assert.IsFalse(wide.GetProperty("reflow").GetBoolean());
        Assert.IsFalse(wide.GetProperty("hasNotesMeta").GetBoolean());
        Assert.IsTrue(wide.GetProperty("noteRegions").GetInt32() >= 1);
        Assert.AreEqual(0, await desktop.GetByTestId("document-note-popover").CountAsync());
        Assert.AreEqual(0, desktopErrors.Count, $"desktop: no console or page error: " + string.Join(" | ", desktopErrors));
        await desktop.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phone reflow: a long unbroken word wraps inside the sheet and the note text is shown as text, never as markup; a note without text still opens and says so")]
    public async Task Phone_TheNoteText_IsPlainText_AndAnEmptyNoteSaysSo()
    {
        const string hostile = "<img src=x onerror=alert(1)> https://example.com/a/very/long/path/that/never/breaks/and/keeps/going/and/going/and/going/without/a/space";
        foreach (var (kind, noteText) in new[] { ("long", hostile), ("empty", string.Empty) })
        {
            var (page, errors) = await OpenAsync(320, 640, touch: true);
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);
            await InsertNotesAsync(page, noteText);
            await WaitForTargetsAsync(page);
            await SettleAsync(page);
            var (x, y) = await ScrollToTargetAsync(page, "reference", NoteIdOf("footnote", await NoteIdsAsync(page)));
            await page.Touchscreen.TapAsync((float)x, (float)y);
            var text = page.GetByTestId("document-note-popover-text");
            if (kind == "long")
            {
                await Assertions.Expect(text).ToContainTextAsync("<img src=x onerror=alert(1)>", new() { Timeout = 10_000 });
                Assert.AreEqual(0, await page.Locator("[data-testid='document-note-popover'] img").CountAsync(), "markup in a note is text");
                var overflow = await text.EvaluateAsync<double[]>("e => [e.scrollWidth, e.clientWidth]");
                Assert.IsTrue(overflow[0] <= overflow[1] + 1, $"a long word wraps inside the sheet ({overflow[0]} > {overflow[1]})");
                await CaptureAsync(page, "note-sheet-long-text-320-light");
            }
            else
            {
                await Assertions.Expect(text).ToHaveTextAsync("This note has no text.", new() { Timeout = 10_000 });
                await CaptureAsync(page, "note-sheet-empty-320-light");
            }

            Assert.AreEqual(0, errors.Count, $"{kind}: no console or page error: " + string.Join(" | ", errors));
            await page.Context.CloseAsync();
        }
    }

    // ─── helpers ─────────────────────────────────────────────────────────────

    private static async Task AssertAxeAsync(IPage page, string selector, string label)
    {
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });
        var violations = await page.EvaluateAsync<string[]>(
            """
            async (selector) => {
                const host = document.querySelector(selector) || document.body;
                await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                const result = await axe.run(host, {
                    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'best-practice'] },
                    resultTypes: ['violations']
                });
                return result.violations
                    .filter(v => ['critical', 'serious', 'moderate'].includes(v.impact))
                    // the page-level rules do not belong to one surface
                    .filter(v => !['region', 'landmark-one-main', 'page-has-heading-one'].includes(v.id))
                    .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
            }
            """,
            selector);
        Assert.AreEqual(0, violations.Length, $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    /// <summary>A VIEWPORT capture (an element capture taller than the viewport makes Chromium emulate the viewport, which closes a popover) with the mouse moved away. Only with <c>TM_WRITE_BASELINES</c>.</summary>
    private static async Task CaptureAsync(IPage page, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(350);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory(), name + ".png"), Type = ScreenshotType.Png });
    }

    private static string OutputDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        var path = Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-41");
        Directory.CreateDirectory(path);
        return path;
    }
}
