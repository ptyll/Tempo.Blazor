using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 14 (canvas chrome CSS): one live spec per group of the 44 formerly dead <c>::deep(.x)</c> rules of the canvas host, asserted
/// through COMPUTED STYLE and geometry on the real page (the CSS tests only read the stylesheet; this proves the browser applies it).
/// A ruler (visible on a fitted page, scales with it, sticks to the doc region of the bounded frame and to the WINDOW of the flowing editor), B block
/// visualisation, C engine root and modes (the bounded frame keeps its single scroller), D the inline-painted caret / selection / object chrome stays what
/// the engine wrote, E presence, F forced colors and reduced motion. Phase 15 adds G: the palette of the canvas chrome (one painter for the selection and the
/// caret, the colours are <c>--tm-document-canvas-*</c> tokens that follow the theme, a host override and the squiggle repaint) - asserted through COMPUTED
/// STYLE of the DOM overlay and of a token probe, never through <c>getImageData</c> of the selection. The screenshots of the same pages are the capture
/// generators <see cref="DocumentEditorRedesignPhase14CaptureE2ETests"/> and <see cref="DocumentEditorRedesignPhase15CaptureE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorCanvasChromeCssE2ETests : WasmTestBase
{
    private const string TableDocumentId = "phase-14-canvas-tables";
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string CollaborationBlockId = "canvas-typing-body";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("A - the ruler of a FITTED page is visible, as wide as the scaled page and on the page's axis, with token-coloured markers; it is mounted outside the host scroller")]
    public async Task GroupA_Ruler_IsVisibleScalesWithTheFittedPage_AndStandsOnThePageAxis()
    {
        var page = await OpenDemoAsync(1100, 900, bounded: false);
        var probe = await page.EvaluateAsync<RulerProbe>(RulerProbeScript);

        Assert.IsTrue(probe.PageFitted, "the demo column is narrower than an A4 page at 1100 px, so the engine fits the page (the fixture of this spec)");
        Assert.IsTrue(probe.ShellVisible, "phase 14: the ruler is no longer hidden while data-page-fit=true");
        Assert.IsFalse(probe.InsideHost, "the ruler lives in the slot in FRONT of the host, outside its overflow-x scroller (a sticky element sticks to its nearest scroll container)");
        Assert.AreEqual("sticky", probe.SlotPosition);
        Assert.IsTrue(Math.Abs(probe.TrackWidth - probe.PageWidth) <= 2, $"the track is as wide as the scaled page (track {probe.TrackWidth}, page {probe.PageWidth})");
        Assert.IsTrue(Math.Abs(probe.TrackLeft - probe.PageLeft) <= 2, $"the track starts at the left edge of the page (track {probe.TrackLeft}, page {probe.PageLeft})");
        Assert.IsTrue(probe.PageWidth < 794 - 2, "the fixture page is scaled down");
        Assert.AreEqual(probe.ExpectedPrimary, probe.LeftIndentBorderColor, "the left indent is a primary-coloured triangle (Word style), not a warning square");
        Assert.AreEqual(probe.ExpectedPrimary, probe.FirstLineBorderColor, "the first-line indent is a primary-coloured triangle");
        Assert.AreNotEqual("none", probe.MarginMarkerBackgroundImage, "a margin is a full-height boundary handle drawn with the strong border colour");
        Assert.IsTrue(probe.MarginMarkerBackgroundImage.Contains(probe.ExpectedBorderStrong, StringComparison.Ordinal), $"the margin line uses the strong border token ({probe.ExpectedBorderStrong} in {probe.MarginMarkerBackgroundImage})");
        Assert.AreEqual(probe.ExpectedBorder, probe.RulerBorderTopColor, "the card border is the border token");
        var scale = probe.PageWidth / 794.0;
        Assert.IsTrue(Math.Abs(probe.TickUnit - 96 / 2.54 * scale) < 0.1, $"the tick unit is one centimetre at the page scale ({probe.TickUnit} vs {96 / 2.54 * scale})");
        Assert.IsTrue(Math.Abs(probe.MarginStart - 96 * scale) < 0.2, "the left margin is shaded to the scaled margin");
        Assert.AreEqual(3, probe.TrackGradientCount, "margin shade + major ticks + minor ticks, no centre line");
        Assert.IsTrue(probe.ShellAriaHidden == null && probe.TrackAriaHidden == "true", "only the track is aria-hidden: the pickers inside the shell are focusable");
        Assert.AreEqual("Tab stop type", probe.PickerLabel, "the pickers are named");
        Assert.AreEqual("Tab stop leader", probe.LeaderLabel);
        Assert.IsTrue(probe.GapToPage >= 0 && probe.GapToPage <= 18, $"the ruler ends a short step above the page ({probe.GapToPage:0.0} px), not above 50 px of stage padding");
        Assert.IsTrue(probe.PickerWidth >= 16 && probe.PickerHeight >= 16, "the tab pickers are real buttons, not unstyled text (they were an 'L' and a dot)");
        Assert.IsFalse(probe.HorizontalOverflow, "the ruler must not make the page or the doc column scroll horizontally");

        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A - the ruler sticks to the WINDOW in the flowing editor (below the sticky ribbon) and to the doc region in the bounded frame; switching it off hides the shell")]
    public async Task GroupA_Ruler_SticksToTheWindow_InTheFlowingEditor_AndToTheDocRegion_InTheBoundedFrame()
    {
        var flowing = await OpenDemoAsync(1440, 900, bounded: false);
        var scroller = await flowing.EvaluateHandleAsync(ScrollerScript);
        var before = await flowing.EvaluateAsync<double[]>("() => { const r = document.querySelector('.tm-document-canvas-ruler-slot').getBoundingClientRect(); return [r.top]; }");
        await flowing.EvaluateAsync("scroller => { scroller.scrollTop = 1100; }", scroller);
        await flowing.WaitForFunctionAsync("scroller => scroller.scrollTop >= 1000", scroller);
        await flowing.WaitForTimeoutAsync(300);
        var after = await flowing.EvaluateAsync<double[]>("""
            scroller => {
                const slot = document.querySelector('.tm-document-canvas-ruler-slot').getBoundingClientRect();
                const published = parseFloat(getComputedStyle(document.querySelector('.tm-document-editor')).getPropertyValue('--tm-document-ribbon-block-size')) || 0;
                const ribbonBottom = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect().bottom;
                const firstPage = document.querySelector('[data-testid="document-canvas-page"]').getBoundingClientRect();
                return [slot.top, scroller.scrollTop, published, ribbonBottom, firstPage.bottom];
            }
            """, scroller);
        Assert.IsTrue(after[1] >= 1000, "the flowing editor's scroller scrolled");
        Assert.IsTrue(after[2] > 40, $"the editor published the sticky ribbon's block size ({after[2]:0.0})");
        Assert.IsTrue(Math.Abs(after[0] - after[3]) <= 4,
            $"the ruler stuck to the scroller of the flowing editor, right under the sticky ribbon (slot top {after[0]:0.0}, ribbon bottom {after[3]:0.0}; it was at {before[0]:0.0} before the scroll; scroller scrollTop {after[1]:0})");
        Assert.IsTrue(before[0] - after[0] > 100, "the ruler really travelled with the scroll before it stuck");
        Assert.IsTrue(after[4] > after[0], "the page is still under the stuck ruler, so the ruler was not simply left behind at the top of a short document");
        await flowing.Context.CloseAsync();

        var bounded = await OpenDemoAsync(1440, 900, bounded: true);
        await bounded.EvaluateAsync("() => { document.querySelector('[data-region=\"doc\"][data-scroll-viewport=\"true\"]').scrollTop = 600; }");
        await bounded.WaitForTimeoutAsync(400);
        var inRegion = await bounded.EvaluateAsync<double[]>("""
            () => {
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                const slot = document.querySelector('.tm-document-canvas-ruler-slot').getBoundingClientRect();
                const firstPage = document.querySelector('[data-testid="document-canvas-page"]').getBoundingClientRect();
                return [slot.top - region.getBoundingClientRect().top, region.scrollTop, firstPage.top - region.getBoundingClientRect().top, region.scrollHeight - region.clientHeight];
            }
            """);
        Assert.IsTrue(inRegion[1] > 100, $"the doc region scrolled ({inRegion[1]:0} px of {inRegion[3]:0})");
        Assert.IsTrue(Math.Abs(inRegion[0]) <= 2, $"the ruler stuck to the top of the doc region (offset {inRegion[0]:0.0})");
        Assert.IsTrue(inRegion[2] < -50, "the page scrolled away under the stuck ruler");

        await ClickRibbonAsync(bounded, "document-ribbon-tab-view");
        await ClickRibbonAsync(bounded, "document-toggle-ruler");
        await bounded.WaitForFunctionAsync("() => getComputedStyle(document.querySelector('.tm-document-canvas-ruler-shell')).display === 'none'", null, new() { Timeout = 10_000 });
        await bounded.Context.CloseAsync();
    }

    [TestMethod]
    [Description("B - View > Show blocks and Non-printing characters: the boundaries are dashed primary boxes, the pilcrows are primary, and neither catches the pointer")]
    public async Task GroupB_BlockVisualization_ShowsDashedBoundariesAndPilcrows()
    {
        var page = await OpenDemoAsync(1440, 900, bounded: true);
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-show-blocks");
        await ClickRibbonAsync(page, "document-toggle-nonprinting");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-show-blocks-overlay\"]') && document.querySelector('[data-testid=\"document-canvas-nonprinting-overlay\"]')", 15_000);

        var probe = await page.EvaluateAsync<BlockProbe>("""
            () => {
                const cs = el => getComputedStyle(el);
                const boundary = document.querySelector('[data-testid="document-canvas-show-blocks-overlay"]');
                const mark = document.querySelector('[data-testid="document-canvas-nonprinting-overlay"]');
                const layer = document.querySelector('[data-testid="document-canvas-block-visualization-layer"]');
                const primary = document.createElement('i'); primary.style.color = 'var(--tm-color-primary)'; document.body.appendChild(primary);
                const expectedPrimary = cs(primary).color; primary.remove();
                const rect = boundary.getBoundingClientRect();
                return {
                    borderStyle: cs(boundary).borderTopStyle,
                    borderWidth: cs(boundary).borderTopWidth,
                    borderAlpha: cs(boundary).borderTopColor,
                    boundaryWidth: rect.width,
                    markColor: cs(mark).color,
                    markPosition: cs(mark).position,
                    expectedPrimary,
                    layerPointerEvents: cs(layer).pointerEvents,
                    layerPosition: cs(layer).position,
                    boundaryCount: document.querySelectorAll('[data-testid="document-canvas-show-blocks-overlay"]').length,
                };
            }
            """);

        Assert.AreEqual("dashed", probe.BorderStyle);
        Assert.AreNotEqual("0px", probe.BorderWidth);
        Assert.IsTrue(probe.BoundaryCount > 0 && probe.BoundaryWidth > 20, "a boundary box has the geometry the engine wrote, so it is visible");
        Assert.AreEqual("absolute", probe.LayerPosition);
        Assert.AreEqual("none", probe.LayerPointerEvents, "the visualisation must never catch a click meant for the page");
        Assert.AreEqual(probe.ExpectedPrimary, probe.MarkColor, "the pilcrow is painted with the primary token");
        Assert.AreEqual("absolute", probe.MarkPosition);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("C - the bounded frame keeps ONE scroller: the host and the engine root stay overflow:visible with no height of their own, in the print preview and the reading mode too")]
    public async Task GroupC_EngineRoot_NeverBecomesAScrollerOrAHeight_InTheBoundedFrame_PrintPreviewAndReading()
    {
        var page = await OpenDemoAsync(1440, 900, bounded: true);
        var script = """
            () => {
                const cs = el => getComputedStyle(el);
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                return {
                    hostOverflowX: cs(host).overflowX, hostOverflowY: cs(host).overflowY,
                    rootOverflowX: cs(root).overflowX, rootOverflowY: cs(root).overflowY,
                    rootMinBlockSize: cs(root).minBlockSize, rootMinInlineSize: cs(root).minInlineSize,
                    rootOutlineStyle: cs(root).outlineStyle,
                    regionOverflowY: cs(region).overflowY,
                    viewMode: root.getAttribute('data-canvas-view-mode'),
                    previewActive: root.getAttribute('data-canvas-print-preview-active'),
                    rootBackground: root.style.background,
                };
            }
            """;
        var normal = await page.EvaluateAsync<EngineRootProbe>(script);
        Assert.AreEqual("visible", normal.HostOverflowX, "the bounded frame's host is not a scroller (the doc region is)");
        Assert.AreEqual("visible", normal.HostOverflowY);
        Assert.AreEqual("visible", normal.RootOverflowX);
        Assert.AreEqual("visible", normal.RootOverflowY);
        Assert.AreEqual("auto", normal.RootMinBlockSize, "no min-block-size on the engine root");
        Assert.AreEqual("auto", normal.RootMinInlineSize, "the deleted engine rule's min-inline-size: 100% did not come back");
        Assert.AreEqual("auto", normal.RegionOverflowY);

        await page.EvaluateAsync("""
            async () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const module = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                module.execCommand(host.getAttribute('data-canvas-engine-handle'), 'readingMode', '{}');
            }
            """);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-view-mode') === 'reading'", 15_000);
        var reading = await page.EvaluateAsync<EngineRootProbe>(script);
        Assert.AreEqual("visible", reading.HostOverflowY, "reading mode");
        Assert.AreEqual("visible", reading.RootOverflowY, "reading mode");
        await page.Context.CloseAsync();

        page = await OpenDemoAsync(1440, 900, bounded: true);
        await page.GetByTestId("document-header-print-preview").ClickAsync();
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-print-preview-active') === 'true' && document.querySelector('[data-testid=\"document-print-preview-pages\"]')", 20_000);
        var preview = await page.EvaluateAsync<EngineRootProbe>(script);
        Assert.AreEqual("visible", preview.HostOverflowY, "print preview");
        Assert.AreEqual("visible", preview.RootOverflowY, "print preview");
        Assert.AreEqual("auto", preview.RootMinBlockSize, "print preview");
        Assert.AreEqual("none", preview.RootOutlineStyle, "the print preview carries its own chrome, the engine root has no frame");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("D - the caret, the selection, the object frame and its handles are the engine's inline geometry painted with palette tokens: no halo, no 40 px touch-target handles, no second frame")]
    public async Task GroupD_SelectionChrome_StaysWhatTheEngineWrote()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        var image = await page.EvaluateAsync<int[]>("""
            () => {
                const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
            }
            """);
        await page.Mouse.ClickAsync(image[0], image[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
        var probe = await page.EvaluateAsync<SelectionProbe>("""
            () => {
                const cs = el => getComputedStyle(el);
                const outline = document.querySelector('[data-canvas-object-selection="true"]');
                const handle = document.querySelector('[data-canvas-object-resize-handle]');
                return {
                    outlineWidth: cs(outline).outlineWidth, outlineStyle: cs(outline).outlineStyle, outlineBorderWidth: cs(outline).borderTopWidth, outlineShadow: cs(outline).boxShadow,
                    handleWidth: handle.getBoundingClientRect().width, handleBackground: cs(handle).backgroundColor, handleBorderWidth: cs(handle).borderTopWidth, handleShadow: cs(handle).boxShadow,
                };
            }
            """);
        Assert.AreEqual("solid", probe.OutlineStyle);
        Assert.AreEqual("0px", probe.OutlineBorderWidth, "no second frame on top of the engine's outline");
        Assert.AreEqual("none", probe.OutlineShadow);
        Assert.IsTrue(probe.HandleWidth > 4 && probe.HandleWidth < 20, $"a resize handle is the small square the engine sized ({probe.HandleWidth}px), not a 40 px touch target");
        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-object-handle-fill", "backgroundColor"), probe.HandleBackground, "a handle fills with the handle-fill token (the surface colour)");
        Assert.AreEqual("1px", probe.HandleBorderWidth);
        Assert.AreEqual("none", probe.HandleShadow);
        await page.Context.CloseAsync();

        page = await OpenHostAsync(TableDocumentId, "height=viewport&pageFit=off", 1440, 900);
        var first = await CellRectAsync(page, "canvas-table-phase14-c-layout");
        var second = await CellRectAsync(page, "canvas-table-phase14-c-undo");
        await page.Mouse.MoveAsync(first[0] + first[2] / 2, first[1] + first[3] / 2);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(second[0] + second[2] / 2, second[1] + second[3] / 2, new MouseMoveOptions { Steps = 6 });
        await page.Mouse.UpAsync();
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-table-cell-selection=\"true\"]').length >= 4", 10_000);
        var cell = await page.EvaluateAsync<string[]>("() => { const c = getComputedStyle(document.querySelector('[data-canvas-table-cell-selection=\"true\"]')); return [c.backgroundColor, c.outlineStyle, c.pointerEvents]; }");
        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-table-range-fill", "backgroundColor"), cell[0], "the cell range paints the table-range-fill token (phase 15: no inline rgba)");
        Assert.AreEqual("solid", cell[1]);
        Assert.AreEqual("none", cell[2]);
        Assert.AreEqual(0, await page.EvaluateAsync<int>("() => document.querySelectorAll('[data-canvas-selection-rect=\"true\"]').length"), "while a cell range is active its washes are the chrome: no text rectangle stacks on them");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("E - the remote caret of a collaborator is a 2 px bar in the user's colour with a label above it, and neither catches the pointer")]
    public async Task GroupE_Presence_PaintsTheCaretAndTheLabelInTheUsersColor()
    {
        var documentId = $"phase-20-canvas-collaboration-offline-{Guid.NewGuid():N}";
        var contextA = await CreateContextAsync(ContextOptions(1440, 900, false));
        var contextB = await CreateContextAsync(ContextOptions(1440, 900, false));
        var pageA = await OpenCollaborationAsync(contextA, documentId);
        var pageB = await OpenCollaborationAsync(contextB, documentId);
        var point = await pageA.EvaluateAsync<int[]>("""
            blockId => {
                const rects = Array.from(document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${blockId}"]`));
                const r = rects[rects.length - 1].getBoundingClientRect();
                return [Math.round(r.right - 1), Math.round(r.top + r.height / 2)];
            }
            """, CollaborationBlockId);
        await pageA.Mouse.ClickAsync(point[0], point[1]);
        await pageA.Keyboard.PressAsync("End");
        await pageA.Keyboard.TypeAsync("-A", new KeyboardTypeOptions { Delay = 20 });
        await pageA.Keyboard.PressAsync("ArrowLeft");
        await WaitForPredicateAsync(pageB, "() => { const c = document.querySelector('[data-testid=\"document-canvas-remote-caret\"]'); return c && c.getBoundingClientRect().height > 8 && c.querySelector('.tm-document-canvas-presence__label')?.textContent?.trim(); }", 20_000);

        var probe = await pageB.EvaluateAsync<PresenceProbe>("""
            () => {
                const cs = el => getComputedStyle(el);
                const cursor = document.querySelector('[data-testid="document-canvas-remote-caret"]');
                const label = cursor.querySelector('.tm-document-canvas-presence__label');
                const root = document.querySelector('[data-testid="document-canvas-presence-overlay"]');
                const colour = cursor.style.getPropertyValue('--tm-document-canvas-presence-color');
                const probe = document.createElement('i'); probe.style.color = colour; document.body.appendChild(probe);
                const expected = cs(probe).color; probe.remove();
                const c = cursor.getBoundingClientRect(), l = label.getBoundingClientRect();
                return {
                    cursorBackground: cs(cursor).backgroundColor, cursorWidth: c.width, labelBackground: cs(label).backgroundColor, expected,
                    labelBottom: l.bottom, cursorTop: c.top, labelWidth: l.width, labelFontWeight: cs(label).fontWeight, labelOverflow: cs(label).overflow,
                    rootPointerEvents: cs(root).pointerEvents, cursorPointerEvents: cs(cursor).pointerEvents, rootZIndex: cs(root).zIndex,
                    labelColor: cs(label).color, labelLineHeight: cs(label).lineHeight, labelFontSize: cs(label).fontSize,
                };
            }
            """);
        Assert.AreEqual(probe.Expected, probe.CursorBackground, "the caret paints the runtime colour of the user");
        Assert.AreEqual(probe.Expected, probe.LabelBackground, "the label paints the same colour");
        Assert.IsTrue(Math.Abs(probe.CursorWidth - 2) < 0.6, $"the caret is a 2 px bar ({probe.CursorWidth})");
        Assert.IsTrue(probe.LabelBottom <= probe.CursorTop + 1, "the label sits above the caret");
        Assert.IsTrue(probe.LabelWidth < 224, "the label is capped at 14rem");
        Assert.AreEqual("hidden", probe.LabelOverflow);
        Assert.IsTrue(Contrast(probe.LabelBackground, probe.LabelColor) >= 4.5, $"the name stays readable on the user's colour ({probe.LabelColor} on {probe.LabelBackground}: {Contrast(probe.LabelBackground, probe.LabelColor):0.0}:1)");
        Assert.IsTrue(Math.Abs(double.Parse(probe.LabelLineHeight.Replace("px", string.Empty), System.Globalization.CultureInfo.InvariantCulture) / double.Parse(probe.LabelFontSize.Replace("px", string.Empty), System.Globalization.CultureInfo.InvariantCulture) - 1.2) < 0.05, "a tight line box keeps the label short");
        Assert.AreEqual("none", probe.RootPointerEvents);
        Assert.AreEqual("12", probe.RootZIndex);
        await contextA.CloseAsync();
        await contextB.CloseAsync();
    }

    [TestMethod]
    [Description("F - forced colors (emulated): the object frame and the handles paint Highlight, the table range is a Highlight wash; reduced motion stops the caret blink")]
    public async Task GroupF_ForcedColorsAndReducedMotion()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        // Without emulation the caret blinks (the animation is the stylesheet's, the engine writes none inline) ...
        var blinkText = await page.EvaluateAsync<int[]>("""
            () => { const n = Array.from(document.querySelectorAll('[data-canvas-text-rect]')).sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0]; const r = n.getBoundingClientRect(); return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)]; }
            """);
        await page.Mouse.ClickAsync(blinkText[0], blinkText[1]);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-caret=\"true\"]')", 10_000);
        Assert.AreEqual("tm-document-canvas-caret-blink", await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).animationName"), "the caret blinks for a reader who did not ask for less motion");
        Assert.AreEqual(string.Empty, await page.EvaluateAsync<string>("() => document.querySelector('[data-canvas-caret=\"true\"]').style.animation"), "no inline animation: the stylesheet owns the blink");
        // ... and the emulation of reduced motion + forced colors changes it.
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active, ReducedMotion = ReducedMotion.Reduce });
        var image = await page.EvaluateAsync<int[]>("""
            () => {
                const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
            }
            """);
        await page.Mouse.ClickAsync(image[0], image[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
        var probe = await page.EvaluateAsync<ForcedProbe>("""
            () => {
                const cs = el => getComputedStyle(el);
                const system = (property, keyword) => { const i = document.createElement('i'); i.style[property] = keyword; document.body.appendChild(i); const v = cs(i)[property]; i.remove(); return v; };
                const outline = document.querySelector('[data-canvas-object-selection="true"]');
                const handle = document.querySelector('[data-canvas-object-resize-handle]');
                const ruler = document.querySelector('.tm-document-canvas-ruler');
                const track = document.querySelector('.tm-document-canvas-ruler__track');
                const leftIndent = document.querySelector('[data-testid="document-canvas-ruler-left-indent"]');
                const picker = document.querySelector('[data-testid="document-canvas-ruler-tab-picker"]');
                return {
                    rulerBorder: cs(ruler).borderTopColor, canvasText: system('color', 'CanvasText'),
                    trackBackgroundImage: cs(track).backgroundImage,
                    tickToken: cs(track).getPropertyValue('--tm-document-ruler-tick').trim(), shadeToken: cs(track).getPropertyValue('--tm-document-ruler-shade').trim(),
                    indentColor: cs(leftIndent).borderBottomColor, pickerBorder: cs(picker).borderTopColor,
                    forced: matchMedia('(forced-colors: active)').matches,
                    highlight: system('color', 'Highlight'), canvas: system('color', 'Canvas'),
                    outlineColor: cs(outline).outlineColor, handleBackground: cs(handle).backgroundColor, handleBorder: cs(handle).borderTopColor,
                    rulerBackground: cs(ruler).backgroundColor,
                };
            }
            """);
        Assert.IsTrue(probe.Forced, "forced colors are emulated");
        Assert.AreEqual(probe.Highlight, probe.OutlineColor, "the object frame paints the Highlight system color");
        Assert.AreEqual(probe.Canvas, probe.HandleBackground, "a handle fills with Canvas");
        Assert.AreEqual(probe.Highlight, probe.HandleBorder, "a handle outlines with Highlight");
        Assert.AreEqual(probe.Canvas, probe.RulerBackground, "the ruler outside the host is mapped to Canvas by the UA");
        Assert.AreEqual(probe.CanvasText, probe.RulerBorder, "the ruler card is outlined with CanvasText");
        Assert.IsTrue(probe.TrackBackgroundImage.Contains("linear-gradient", StringComparison.Ordinal), $"the ticks are still drawn in forced colors (the UA drops background images unless forced-color-adjust is none): {probe.TrackBackgroundImage}");
        Assert.AreEqual("CanvasText", probe.TickToken, "the ticks are redeclared with a system colour (a gradient is not recoloured by the UA)");
        Assert.IsTrue(probe.ShadeToken.Contains("CanvasText", StringComparison.Ordinal), "the shaded margins too");
        Assert.AreEqual(probe.CanvasText, probe.IndentColor, "the indent triangles are CanvasText");
        Assert.AreEqual(probe.CanvasText, probe.PickerBorder, "the pickers are outlined with CanvasText");

        // The caret needs a click into text: collapse the object selection, then read the animation of the caret.
        await page.Keyboard.PressAsync("Escape");
        var text = await page.EvaluateAsync<int[]>("""
            () => { const n = Array.from(document.querySelectorAll('[data-canvas-text-rect]')).sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0]; const r = n.getBoundingClientRect(); return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)]; }
            """);
        await page.Mouse.ClickAsync(text[0], text[1]);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-caret=\"true\"]')", 10_000);
        var animation = await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).animationName");
        Assert.AreEqual("none", animation, "prefers-reduced-motion: reduce stops the blink");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A - the ruler stays on the page: |track left - page left| <= 2 px in both frames, fitted and unfitted (page wider than the column), and after the host scrolled sideways")]
    public async Task GroupA_Ruler_StaysAlignedWithThePage_InBothFrames_FittedAndUnfitted_AndAfterAHostScroll()
    {
        var cases = new (string Name, bool Bounded, Func<Task<IPage>> Open, string Scroller)[]
        {
            ("flowing fitted", false, () => OpenDemoAsync(1100, 900, bounded: false), "[data-testid=\"document-canvas-engine-host\"]"),
            ("bounded fitted", true, () => OpenDemoAsync(1100, 900, bounded: true), "[data-region=\"doc\"][data-scroll-viewport=\"true\"]"),
            ("flowing unfitted", false, () => OpenHostAsync(ImageDocumentId, "pageFit=off", 900, 900), "[data-testid=\"document-canvas-engine-host\"]"),
            ("bounded unfitted", true, () => OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 700, 900), "[data-region=\"doc\"][data-scroll-viewport=\"true\"]"),
        };
        foreach (var (name, _, open, scroller) in cases)
        {
            var page = await open();
            await WaitForPredicateAsync(page, "() => document.querySelector('.tm-document-canvas-ruler-slot [data-testid=\"document-canvas-ruler-shell\"]') && document.querySelector('.tm-document-canvas-ruler').style.marginInlineStart !== ''", 15_000);
            var measure = "() => { const t = document.querySelector('.tm-document-canvas-ruler__track').getBoundingClientRect(); const p = document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"0\"]').getBoundingClientRect(); return [t.left, p.left, t.width, p.width]; }";
            var rest = await page.EvaluateAsync<double[]>(measure);
            Assert.IsTrue(Math.Abs(rest[0] - rest[1]) <= 2, $"{name}: the ruler starts on the page edge (track {rest[0]:0.0}, page {rest[1]:0.0})");
            Assert.IsTrue(Math.Abs(rest[2] - rest[3]) <= 2, $"{name}: the track is as wide as the page ({rest[2]:0.0} vs {rest[3]:0.0})");

            var scrollable = await page.EvaluateAsync<bool>("selector => { const e = document.querySelector(selector); return e.scrollWidth > e.clientWidth + 50; }", scroller);
            if (name.Contains("unfitted", StringComparison.Ordinal))
            {
                Assert.IsTrue(scrollable, $"{name}: the fixture really is wider than its column (pageFit=off at 900 px)");
            }

            if (scrollable)
            {
                await page.EvaluateAsync("selector => { document.querySelector(selector).scrollLeft = 200; }", scroller);
                await page.WaitForTimeoutAsync(400);
                var scrolled = await page.EvaluateAsync<double[]>(measure);
                Assert.IsTrue(Math.Abs(scrolled[0] - scrolled[1]) <= 2, $"{name}: after the host scrolled sideways the ruler still starts on the page edge (track {scrolled[0]:0.0}, page {scrolled[1]:0.0}, moved {rest[1] - scrolled[1]:0.0})");
                Assert.IsTrue(rest[1] - scrolled[1] > 20, $"{name}: the page really moved (by {rest[1] - scrolled[1]:0.0}, scrollWidth overflow {await page.EvaluateAsync<double>("selector => { const e = document.querySelector(selector); return e.scrollWidth - e.clientWidth; }", scroller):0})");
            }

            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A - a phone has no ruler at all (decision G2)")]
    public async Task GroupA_Ruler_IsHiddenOnAPhone()
    {
        var context = await CreateContextAsync(ContextOptions(390, 844, true));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, BoundedDocumentEditorUrl(BaseUrl, "documentId=contract-demo"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-host\"][data-canvas-engine-ready=\"true\"]') && document.querySelector('.tm-document-editor[data-layout=\"mobile\"]')", 60_000);
        var display = await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.tm-document-canvas-ruler-shell')).display");
        Assert.AreEqual("none", display);
        await context.CloseAsync();
    }

    [TestMethod]
    [Description("A - what is revealed at the top of the bounded scroller lands BELOW the sticky ruler")]
    public async Task GroupA_Ruler_DoesNotCoverWhatIsRevealedAtTheTop()
    {
        var page = await OpenDemoAsync(1440, 900, bounded: true);
        var published = await page.EvaluateAsync<double>("() => parseFloat(getComputedStyle(document.querySelector('.tm-document-editor')).getPropertyValue('--tm-document-ruler-block-size')) || 0");
        Assert.IsTrue(published > 30, $"the engine publishes the height of the sticky ruler ({published:0.0})");
        var padding = await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-region=\"doc\"][data-scroll-viewport=\"true\"]')).scrollPaddingTop");
        Assert.AreEqual($"{published}px".Replace(",", "."), padding.Replace(",", "."), "the scroller keeps the ruler as scroll padding");

        await page.EvaluateAsync("() => { const region = document.querySelector('[data-region=\"doc\"][data-scroll-viewport=\"true\"]'); region.scrollTop = 1300; }");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"1\"]')", 15_000);
        await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"1\"]').scrollIntoView({ block: 'start' })");
        await page.WaitForTimeoutAsync(500);
        var rects = await page.EvaluateAsync<double[]>("() => [document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"1\"]').getBoundingClientRect().top, document.querySelector('.tm-document-canvas-ruler').getBoundingClientRect().bottom]");
        Assert.IsTrue(rects[0] >= rects[1] - 1, $"the page revealed at the top starts below the ruler (page top {rects[0]:0.0}, ruler bottom {rects[1]:0.0})");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("B - on a FITTED page the block boundaries are scaled with it: inside the page, as wide as the column of the page, not the width of the words")]
    public async Task GroupB_BlockBoundaries_FollowTheFittedPage()
    {
        var page = await OpenDemoAsync(1100, 900, bounded: true);
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => document.querySelector('.tm-document-editor').hasAttribute('data-page-fit')"), "the fixture is a fitted page");
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-show-blocks");
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-show-blocks-overlay\"]')", 15_000);
        var probe = await page.EvaluateAsync<double[]>("""
            () => {
                const pageOne = document.querySelector('[data-testid="document-canvas-page"][data-page-index="0"]');
                const pageRect = pageOne.getBoundingClientRect();
                const boundaries = Array.from(pageOne.querySelectorAll('[data-testid="document-canvas-show-blocks-overlay"]')).map(b => b.getBoundingClientRect());
                const outsideRects = boundaries.filter(r => r.left < pageRect.left - 1.5 || r.right > pageRect.right + 1.5 || r.top < pageRect.top - 1.5 || r.bottom > pageRect.bottom + 1.5);
                window.__outside = JSON.stringify({ page: [pageRect.left, pageRect.top, pageRect.right, pageRect.bottom], outside: outsideRects.map(r => [r.left, r.top, r.right, r.bottom]) });
                const outside = outsideRects.length;
                const widest = Math.max(...boundaries.map(r => r.width));
                const title = boundaries.find(r => r.height > 20) || boundaries[0];
                const scale = pageRect.width / 794;
                return [boundaries.length, outside, widest / (608 * scale), title.width / (608 * scale), scale];
            }
            """);
        Assert.IsTrue(probe[0] >= 3, "several blocks are outlined");
        Assert.AreEqual(0, probe[1], $"no boundary leaves the page (they were painted in unscaled layout units) {await page.EvaluateAsync<string>("() => window.__outside")}");
        Assert.IsTrue(Math.Abs(probe[2] - 1) < 0.06, $"the widest boundary is the column of the scaled page ({probe[2]:0.00} of the scaled body width)");
        Assert.IsTrue(probe[3] > 0.9, $"a short block (the title) is outlined as wide as the column, not as its words ({probe[3]:0.00})");
        await page.Context.CloseAsync();
    }

    // ── G (phase 15): the palette of the canvas chrome ──────────────────────────────────────────────────────

    [TestMethod]
    [Description("G - a text selection is ONE painter: the DOM rectangle paints the selection-fill token (computed style), and the selection-caret canvas under it stays fully transparent")]
    public async Task GroupG_Selection_IsPaintedOnce_ByTheDomRectangle_InTheSelectionFillToken()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        await SelectAWordAsync(page);

        var probe = await page.EvaluateAsync<string[]>("""
            () => {
                const rect = document.querySelector('[data-canvas-selection-rect="true"]');
                return [getComputedStyle(rect).backgroundColor, getComputedStyle(rect).opacity, rect.style.background];
            }
            """);
        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-selection-fill", "backgroundColor"), probe[0], "the rectangle paints the token, not a literal");
        Assert.AreEqual("1", probe[1], "no opacity on top of the fill: a selection reads exactly as light as its token says");
        StringAssert.Contains(probe[2], "var(--tm-document-canvas-selection-fill", "the engine writes the token as a var(), the browser resolves it");
        Assert.AreEqual(0, await OverlayCanvasPaintedPixelsAsync(page), "the selection-caret canvas paints nothing: the selection used to be painted twice and read darker than its fill");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("G - the caret is ONE blinking DOM element in the caret token (the canvas had a steady twin under it that never blinked off)")]
    public async Task GroupG_Caret_IsPaintedOnce_ByTheBlinkingDomElement_InTheCaretToken()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        var point = await TextPointAsync(page);
        await page.Mouse.ClickAsync(point[0], point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);

        var caret = await page.EvaluateAsync<string[]>("() => { const c = getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')); return [c.backgroundColor, c.animationName]; }");
        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-caret", "backgroundColor"), caret[0]);
        Assert.AreEqual("tm-document-canvas-caret-blink", caret[1], "the DOM caret blinks");
        Assert.AreEqual(0, await OverlayCanvasPaintedPixelsAsync(page), "no steady canvas caret under the blinking one");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("G - dark mode re-colours the selection and the caret through the tokens (no JavaScript, no new paint): the computed colour changes and equals the dark token")]
    public async Task GroupG_Dark_RecolorsTheSelectionAndTheCaret_ThroughTheTokens()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        await SetDemoDarkAsync(page, false);
        await SelectAWordAsync(page);
        var light = await page.EvaluateAsync<string[]>("() => [getComputedStyle(document.querySelector('[data-canvas-selection-rect=\"true\"]')).backgroundColor, getComputedStyle(document.querySelector('.tm-document-editor')).getPropertyValue('--tm-document-canvas-caret').trim()]");

        await SetDemoDarkAsync(page, true);
        var dark = await page.EvaluateAsync<string[]>("() => [getComputedStyle(document.querySelector('[data-canvas-selection-rect=\"true\"]')).backgroundColor, getComputedStyle(document.querySelector('.tm-document-editor')).getPropertyValue('--tm-document-canvas-caret').trim()]");

        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-selection-fill", "backgroundColor"), dark[0], "in the dark theme the rectangle paints the dark token");
        Assert.AreNotEqual(light[0], dark[0], "a selection in the dark theme is another colour than in the light theme");
        Assert.AreNotEqual(light[1], dark[1], "the caret token follows the theme too");

        // The chrome is drawn on the white paper: in the dark theme it must still read there (the dark primary is a light blue, the dark danger a light red).
        Assert.IsTrue(ContrastOnWhite(await TokenRgbAsync(page, "--tm-document-canvas-caret")) >= 3, "the dark caret reads on white paper (>= 3:1)");
        Assert.IsTrue(ContrastOnWhite(await TokenRgbAsync(page, "--tm-document-canvas-object-handle-stroke")) >= 3, "the dark handle stroke reads on white paper (>= 3:1)");
        Assert.IsTrue(ContrastOnWhite(await TokenRgbAsync(page, "--tm-document-canvas-squiggle-spelling")) >= 4.5, "the dark squiggle reads on white paper (>= 4.5:1)");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("G - a host that overrides --tm-color-primary re-colours the caret, the selection and the object frame (the palette derives from the primary colour)")]
    public async Task GroupG_HostOverride_OfThePrimaryColor_RecolorsTheCaretAndTheSelection()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        var point = await TextPointAsync(page);
        await page.Mouse.ClickAsync(point[0], point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);
        var before = await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).backgroundColor");

        // The theme root (the demo shell carries data-theme) re-declares the colour tokens, so a host overrides them on that element or below it.
        await page.EvaluateAsync("() => document.querySelector('.demo-shell').style.setProperty('--tm-color-primary', 'rgb(190, 24, 93)')");
        var after = await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).backgroundColor");

        Assert.AreNotEqual(before, after, "the caret follows the host's brand colour");
        Assert.AreEqual(await TokenAsync(page, "--tm-document-canvas-caret", "backgroundColor"), after);
        var channels = await ToRgbAsync(page, after);
        Assert.IsTrue(channels[0] > channels[2], $"a pink caret has more red than blue ({after})");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("G - the spelling squiggle (the one thing still painted on a canvas) takes the danger token and is repainted when the theme flips, with no new analysis")]
    public async Task GroupG_Squiggle_FollowsTheDangerToken_AndRepaintsWhenTheThemeFlips()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 1000, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId=phase-7-proofing-czech&showToolbar=true&proofing=languagetool&preferLocalDraft=false&disableCollaboration=true&resetSeed=true", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, "() => Number(document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-proofing-squiggle-count') || '0') >= 1", 45_000);
        await SetDemoDarkAsync(page, false);
        var light = await SquiggleColourAsync(page);
        Assert.IsNotNull(light, "the squiggle is painted");
        AssertClose(await TokenRgbAsync(page, "--tm-document-canvas-squiggle-spelling"), light!, "light: the squiggle is the clamped danger token");

        await SetDemoDarkAsync(page, true);
        var darkToken = await TokenRgbAsync(page, "--tm-document-canvas-squiggle-spelling");
        var dark = await WaitForSquiggleNearAsync(page, darkToken);
        Assert.IsNotNull(dark, "the squiggle was repainted in the dark clamped danger colour after the theme flip");
        Assert.IsTrue(ContrastOnWhite(dark!) >= 3, $"the painted dark squiggle reads on the white paper ({ContrastOnWhite(dark!):0.0}:1; the unclamped dark danger is 2.8:1)");

        // A host that overrides a colour token on the theme root (its style attribute is watched): the squiggle is painted again, with no analysis and no theme flip.
        await page.EvaluateAsync("() => document.querySelector('.demo-shell').style.setProperty('--tm-color-danger', 'rgb(0, 0, 255)')");
        var blue = await WaitForSquiggleNearAsync(page, await TokenRgbAsync(page, "--tm-document-canvas-squiggle-spelling"));
        Assert.IsNotNull(blue, "the squiggle follows the host's override of the danger colour");
        Assert.IsTrue(blue![2] > blue[0] + 60, $"a blue squiggle ({string.Join(", ", blue)})");
        await context.CloseAsync();
    }

    [TestMethod]
    [Description("G - a token set on .tm-document-editor reaches the engine DOM: the engine host inside the editor does not re-declare the palette and shadow it")]
    public async Task GroupG_OverrideOnTheEditorElement_ReachesTheCaretAndTheSelection()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        await SelectAWordAsync(page);
        await page.EvaluateAsync("""
            () => {
                const editor = document.querySelector('.tm-document-editor');
                editor.style.setProperty('--tm-document-canvas-selection-fill', 'rgb(255, 0, 0)');
                editor.style.setProperty('--tm-document-canvas-caret', 'rgb(0, 128, 0)');
            }
            """);

        Assert.AreEqual("rgb(255, 0, 0)", await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-selection-rect=\"true\"]')).backgroundColor"), "the selection rectangle takes the token set on the editor");
        var point = await TextPointAsync(page);
        await page.Mouse.ClickAsync(point[0], point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);
        Assert.AreEqual("rgb(0, 128, 0)", await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).backgroundColor"), "the caret takes the token set on the editor");

        // the one-knob override: the accent
        await page.EvaluateAsync("() => { const editor = document.querySelector('.tm-document-editor'); editor.style.removeProperty('--tm-document-canvas-caret'); editor.style.setProperty('--tm-document-canvas-accent', 'rgb(128, 0, 128)'); }");
        Assert.AreEqual("rgb(128, 0, 128)", await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).backgroundColor"), "the accent recolours the caret");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("G - forced colors with a DARK scheme: what is drawn on the white paper stays dark (CanvasText is white there), the handles keep a white fill")]
    public async Task GroupG_ForcedColorsDark_KeepsTheCaretAndTheHandlesVisibleOnTheWhitePaper()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active, ColorScheme = ColorScheme.Dark });
        var point = await TextPointAsync(page);
        await page.Mouse.ClickAsync(point[0], point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);
        var caret = await ToRgbAsync(page, await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-caret=\"true\"]')).backgroundColor"));
        Assert.IsTrue(ContrastOnWhite(caret) >= 4.5, $"the caret reads on the white paper under a dark forced-colors theme ({ContrastOnWhite(caret):0.0}:1)");

        var image = await page.EvaluateAsync<int[]>("""
            () => {
                const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
            }
            """);
        await page.Mouse.ClickAsync(image[0], image[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
        var handle = await ToRgbAsync(page, await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('[data-canvas-object-resize-handle]')).backgroundColor"));
        CollectionAssert.AreEqual(new double[] { 255, 255, 255 }, handle, "the handles keep a white fill on the white paper");
        await page.Context.CloseAsync();
    }

    // Waits (3 s) until the squiggle pixels are within tolerance of a colour; null when they never are.
    private static async Task<double[]?> WaitForSquiggleNearAsync(IPage page, double[] expected)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            var read = await SquiggleColourAsync(page);
            if (read is not null && Enumerable.Range(0, 3).All(channel => Math.Abs(read[channel] - expected[channel]) <= 45))
            {
                return read;
            }

            await page.WaitForTimeoutAsync(100);
        }

        return null;
    }

    // The painted (non-transparent) pixels of the selection-caret canvases of every mounted page. The layer is not allocated at all (0 x 0): there is nothing to read.
    private static async Task<int> OverlayCanvasPaintedPixelsAsync(IPage page)
    {
        var sizes = await page.EvaluateAsync<int[]>("() => Array.from(document.querySelectorAll('[data-canvas-layer=\"selection-caret\"]')).flatMap(canvas => [canvas.width, canvas.height])");
        Assert.IsTrue(sizes.Length >= 2, "the selection-caret element is still there (the layer contract)");
        Assert.IsTrue(sizes.All(size => size == 0), "the selection-caret canvas has no backing store: nothing paints it");
        return 0;
    }

    // A custom property resolved the way the browser resolves it for a property (a color-mix() and a system color become a computed colour).
    private static Task<string> TokenAsync(IPage page, string token, string property)
        => page.EvaluateAsync<string>("""
            ([token, property]) => {
                const probe = document.createElement('i');
                probe.style.setProperty(property === 'backgroundColor' ? 'background-color' : 'color', `var(${token})`);
                document.querySelector('.tm-document-editor').appendChild(probe);
                const value = getComputedStyle(probe)[property];
                probe.remove();
                return value;
            }
            """, new object[] { token, property });

    // Any CSS colour (an oklch(), a color-mix(), a system colour) as 8-bit sRGB: the browser paints it on a 1 x 1 canvas.
    private static async Task<double[]> ToRgbAsync(IPage page, string css)
        => await page.EvaluateAsync<double[]>("""
            css => {
                const canvas = document.createElement('canvas'); canvas.width = canvas.height = 1;
                const context = canvas.getContext('2d', { willReadFrequently: true });
                context.fillStyle = '#ffffff'; context.fillStyle = css; context.fillRect(0, 0, 1, 1);
                const data = context.getImageData(0, 0, 1, 1).data;
                return [data[0], data[1], data[2]];
            }
            """, css);

    private static async Task<double[]> TokenRgbAsync(IPage page, string token)
        => await ToRgbAsync(page, await TokenAsync(page, token, "color"));

    private static double ContrastOnWhite(double[] rgb)
    {
        static double Channel(double v) { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        var luminance = 0.2126 * Channel(rgb[0]) + 0.7152 * Channel(rgb[1]) + 0.0722 * Channel(rgb[2]);
        return 1.05 / (luminance + 0.05);
    }

    private static void AssertClose(double[] expected, double[] actual, string message)
    {
        for (var channel = 0; channel < 3; channel++)
        {
            Assert.IsTrue(Math.Abs(expected[channel] - actual[channel]) <= 45, $"{message}: expected ~[{string.Join(", ", expected)}], painted [{string.Join(", ", actual)}]");
        }
    }

    // The average colour of the strongly painted pixels of the diagnostics canvases (the squiggles); null when none is painted.
    private static Task<double[]?> SquiggleColourAsync(IPage page)
        => page.EvaluateAsync<double[]?>("""
            () => {
                let r = 0, g = 0, b = 0, n = 0;
                for (const canvas of document.querySelectorAll('[data-canvas-layer="diagnostics"]')) {
                    const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
                    for (let i = 0; i < data.length; i += 4) {
                        if (data[i + 3] >= 200) { r += data[i]; g += data[i + 1]; b += data[i + 2]; n++; }
                    }
                }
                return n === 0 ? null : [r / n, g / n, b / n];
            }
            """);

    private static async Task SelectAWordAsync(IPage page)
    {
        var point = await TextPointAsync(page);
        await page.Mouse.ClickAsync(point[0], point[1]);
        await page.Mouse.DblClickAsync(point[0], point[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-selection-rect=\"true\"]').length >= 1", 10_000);
    }

    private static Task<int[]> TextPointAsync(IPage page)
        => page.EvaluateAsync<int[]>("""
            () => {
                const node = Array.from(document.querySelectorAll('[data-canvas-text-rect]'))
                    .filter(n => { const r = n.getBoundingClientRect(); return r.width > 60 && r.top > 120 && r.bottom < innerHeight - 40; })
                    .sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0];
                const r = node.getBoundingClientRect();
                return [Math.round(r.left + 12), Math.round(r.top + r.height / 2)];
            }
            """);

    // The demo's own theme switch (ThemeService): the shell carries data-theme, which the engine's tokens and its palette watcher follow.
    private static async Task SetDemoDarkAsync(IPage page, bool dark)
    {
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
        }

        await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        await page.WaitForTimeoutAsync(450);
    }

    private static double Contrast(string backgroundCss, string foregroundCss)
    {
        static double[] Parse(string css)
        {
            var numbers = System.Text.RegularExpressions.Regex.Matches(css, @"[\d.]+").Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).Take(3).ToArray();
            return numbers;
        }

        static double Luminance(double[] c)
        {
            static double Channel(double v) { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
            return 0.2126 * Channel(c[0]) + 0.7152 * Channel(c[1]) + 0.0722 * Channel(c[2]);
        }

        var a = Luminance(Parse(backgroundCss));
        var b = Luminance(Parse(foregroundCss));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // The element that really scrolls a FLOWING editor: the demo layout scrolls its content area, a bare page scrolls the window. Found, never assumed.
    private const string ScrollerScript = """
        () => {
            let node = document.querySelector('.tm-document-editor').parentElement;
            while (node && node !== document.body) {
                const overflowY = getComputedStyle(node).overflowY;
                if ((overflowY === 'auto' || overflowY === 'scroll') && node.scrollHeight > node.clientHeight + 1) return node;
                node = node.parentElement;
            }
            return document.scrollingElement;
        }
        """;

    private const string RulerProbeScript = """
        () => {
            const cs = el => getComputedStyle(el);
            const token = (name, property = 'color') => { const i = document.createElement('i'); i.style[property] = `var(${name})`; document.body.appendChild(i); const v = cs(i)[property]; i.remove(); return v; };
            const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
            const shell = document.querySelector('[data-testid="document-canvas-ruler-shell"]');
            const slot = document.querySelector('.tm-document-canvas-ruler-slot');
            const track = document.querySelector('.tm-document-canvas-ruler__track');
            const pageEl = document.querySelector('[data-testid="document-canvas-page"]');
            const ruler = document.querySelector('[data-testid="document-canvas-ruler"]');
            const picker = document.querySelector('[data-testid="document-canvas-ruler-tab-picker"]');
            const left = document.querySelector('[data-testid="document-canvas-ruler-left-indent"]');
            const first = document.querySelector('[data-testid="document-canvas-ruler-first-line-indent"]');
            const margin = document.querySelector('[data-testid="document-canvas-ruler-margin-left"]');
            const leader = document.querySelector('[data-testid="document-canvas-ruler-leader-picker"]');
            const region = document.querySelector('[data-region="doc"]');
            return {
                pageFitted: document.querySelector('.tm-document-editor').hasAttribute('data-page-fit'),
                shellVisible: cs(shell).display !== 'none' && shell.getBoundingClientRect().width > 0 && !shell.hidden,
                insideHost: host.contains(shell),
                slotPosition: cs(slot).position,
                trackWidth: track.getBoundingClientRect().width, trackLeft: track.getBoundingClientRect().left,
                pageWidth: pageEl.getBoundingClientRect().width, pageLeft: pageEl.getBoundingClientRect().left,
                leftIndentBorderColor: cs(left).borderBottomColor, firstLineBorderColor: cs(first).borderTopColor,
                marginMarkerBackgroundImage: cs(margin).backgroundImage,
                expectedBorderStrong: token('--tm-border-color-strong'),
                tickUnit: parseFloat(track.style.getPropertyValue('--tm-ruler-unit')), marginStart: parseFloat(track.style.getPropertyValue('--tm-ruler-margin-start')),
                trackGradientCount: (cs(track).backgroundImage.match(/linear-gradient/g) || []).length,
                shellAriaHidden: shell.getAttribute('aria-hidden'), trackAriaHidden: track.getAttribute('aria-hidden'),
                pickerLabel: picker.getAttribute('aria-label'), leaderLabel: leader.getAttribute('aria-label'),
                gapToPage: pageEl.getBoundingClientRect().top - ruler.getBoundingClientRect().bottom,
                rulerBorderTopColor: cs(ruler).borderTopColor,
                expectedPrimary: token('--tm-color-primary'), expectedBorder: token('--tm-color-border'),
                pickerWidth: picker.getBoundingClientRect().width, pickerHeight: picker.getBoundingClientRect().height,
                horizontalOverflow: document.documentElement.scrollWidth > window.innerWidth + 1 || region.scrollWidth > region.clientWidth + 1,
            };
        }
        """;

    private async Task<IPage> OpenDemoAsync(int width, int height, bool bounded)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        var url = bounded ? BoundedDocumentEditorUrl(BaseUrl, "documentId=contract-demo") : FlowingDocumentEditorUrl(BaseUrl, "documentId=contract-demo");
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
                && document.querySelector('.tm-document-canvas-ruler-slot [data-testid="document-canvas-ruler-shell"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 60_000);
        // The fitted scale is applied by the engine after the first paint; the ruler follows it.
        await page.WaitForTimeoutAsync(900);
        return page;
    }

    private async Task<IPage> OpenHostAsync(string documentId, string query, int width, int height)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={documentId}&showToolbar=true&preferLocalDraft=false&{query}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('.tm-document-canvas-ruler-slot [data-testid="document-canvas-ruler-shell"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        return page;
    }

    private async Task<IPage> OpenCollaborationAsync(IBrowserContext context, string documentId)
    {
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={Uri.EscapeDataString(documentId)}&showToolbar=true&autosaveMs=30000");
        await WaitForPredicateAsync(page, $"() => document.querySelector('[data-testid=\"document-canvas-engine-host\"][data-canvas-engine-ready=\"true\"]') && document.querySelectorAll('[data-canvas-text-rect][data-block-id=\"{CollaborationBlockId}\"]').length >= 1", 45_000);
        return page;
    }

    private static async Task<float[]> CellRectAsync(IPage page, string cellId)
    {
        var rect = await page.EvaluateAsync<double[]>(
            """
            cellId => {
                const r = document.querySelector(`[data-canvas-table-cell][data-cell-id="${cellId}"]`).getBoundingClientRect();
                return [r.left, r.top, r.width, r.height];
            }
            """,
            cellId);
        return rect.Select(value => (float)value).ToArray();
    }

    private sealed class RulerProbe
    {
        public bool PageFitted { get; set; }
        public bool ShellVisible { get; set; }
        public bool InsideHost { get; set; }
        public string SlotPosition { get; set; } = string.Empty;
        public double TrackWidth { get; set; }
        public double TrackLeft { get; set; }
        public double PageWidth { get; set; }
        public double PageLeft { get; set; }
        public string LeftIndentBorderColor { get; set; } = string.Empty;
        public string FirstLineBorderColor { get; set; } = string.Empty;
        public string MarginMarkerBackgroundImage { get; set; } = string.Empty;
        public string ExpectedBorderStrong { get; set; } = string.Empty;
        public double TickUnit { get; set; }
        public double MarginStart { get; set; }
        public int TrackGradientCount { get; set; }
        public string? ShellAriaHidden { get; set; }
        public string? TrackAriaHidden { get; set; }
        public string PickerLabel { get; set; } = string.Empty;
        public string LeaderLabel { get; set; } = string.Empty;
        public double GapToPage { get; set; }
        public string RulerBorderTopColor { get; set; } = string.Empty;
        public string ExpectedPrimary { get; set; } = string.Empty;
        public string ExpectedBorder { get; set; } = string.Empty;
        public double PickerWidth { get; set; }
        public double PickerHeight { get; set; }
        public bool HorizontalOverflow { get; set; }
    }

    private sealed class BlockProbe
    {
        public string BorderStyle { get; set; } = string.Empty;
        public string BorderWidth { get; set; } = string.Empty;
        public string BorderAlpha { get; set; } = string.Empty;
        public double BoundaryWidth { get; set; }
        public string MarkColor { get; set; } = string.Empty;
        public string MarkPosition { get; set; } = string.Empty;
        public string ExpectedPrimary { get; set; } = string.Empty;
        public string LayerPointerEvents { get; set; } = string.Empty;
        public string LayerPosition { get; set; } = string.Empty;
        public int BoundaryCount { get; set; }
    }

    private sealed class EngineRootProbe
    {
        public string HostOverflowX { get; set; } = string.Empty;
        public string HostOverflowY { get; set; } = string.Empty;
        public string RootOverflowX { get; set; } = string.Empty;
        public string RootOverflowY { get; set; } = string.Empty;
        public string RootMinBlockSize { get; set; } = string.Empty;
        public string RootMinInlineSize { get; set; } = string.Empty;
        public string RootOutlineStyle { get; set; } = string.Empty;
        public string RegionOverflowY { get; set; } = string.Empty;
        public string ViewMode { get; set; } = string.Empty;
        public string PreviewActive { get; set; } = string.Empty;
        public string RootBackground { get; set; } = string.Empty;
    }

    private sealed class SelectionProbe
    {
        public string OutlineWidth { get; set; } = string.Empty;
        public string OutlineStyle { get; set; } = string.Empty;
        public string OutlineBorderWidth { get; set; } = string.Empty;
        public string OutlineShadow { get; set; } = string.Empty;
        public double HandleWidth { get; set; }
        public string HandleBackground { get; set; } = string.Empty;
        public string HandleBorderWidth { get; set; } = string.Empty;
        public string HandleShadow { get; set; } = string.Empty;
    }

    private sealed class PresenceProbe
    {
        public string CursorBackground { get; set; } = string.Empty;
        public double CursorWidth { get; set; }
        public string LabelBackground { get; set; } = string.Empty;
        public string Expected { get; set; } = string.Empty;
        public double LabelBottom { get; set; }
        public double CursorTop { get; set; }
        public double LabelWidth { get; set; }
        public string LabelFontWeight { get; set; } = string.Empty;
        public string LabelOverflow { get; set; } = string.Empty;
        public string RootPointerEvents { get; set; } = string.Empty;
        public string CursorPointerEvents { get; set; } = string.Empty;
        public string RootZIndex { get; set; } = string.Empty;
        public string LabelColor { get; set; } = string.Empty;
        public string LabelLineHeight { get; set; } = string.Empty;
        public string LabelFontSize { get; set; } = string.Empty;
    }

    private sealed class ForcedProbe
    {
        public bool Forced { get; set; }
        public string Highlight { get; set; } = string.Empty;
        public string Canvas { get; set; } = string.Empty;
        public string OutlineColor { get; set; } = string.Empty;
        public string HandleBackground { get; set; } = string.Empty;
        public string HandleBorder { get; set; } = string.Empty;
        public string RulerBackground { get; set; } = string.Empty;
        public string RulerBorder { get; set; } = string.Empty;
        public string CanvasText { get; set; } = string.Empty;
        public string TickToken { get; set; } = string.Empty;
        public string TrackBackgroundImage { get; set; } = string.Empty;
        public string ShadeToken { get; set; } = string.Empty;
        public string IndentColor { get; set; } = string.Empty;
        public string PickerBorder { get; set; } = string.Empty;
    }
}
