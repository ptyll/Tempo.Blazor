import { extractTextRects, firstRectForRange } from './render/text-rects.mjs';
import { createAccessibilityMirror } from './a11y/accessibility-mirror.mjs';
import { createCanvasLiveRegion } from './a11y/live-region.mjs';
import {
    addCommentToCanvasModel,
    createCanvasCommentOverlay,
    deleteCommentFromCanvasModel,
} from './annotations/comment-overlay.mjs';
import { createCanvasRevisionOverlay, applyReviewDecision, applyReviewDecisionAll, normalizeReviewDisplayMode } from './annotations/revision-render.mjs';
import { applyProtectionMode, createRestrictedEditingRuntime } from './annotations/restricted-editing.mjs';
import { createCanvasClipboardController } from './clipboard/clipboard-controller.mjs';
import { createCanvasOperationLog } from './collaboration/op-log.mjs';
import { createCanvasPresenceOverlay } from './collaboration/presence-overlay.mjs';
import { applyRemoteOperationBatch as applyCanvasRemoteOperationBatch } from './collaboration/transform.mjs';
import { createCanvasCommandRuntime } from './commands/dispatcher.mjs';
import { createCanvasProofingService } from './diagnostics/proofing-service.mjs';
import { createCanvasProofingSquiggleOverlay } from './diagnostics/squiggle-overlay.mjs';
import { createCanvasHistoryController } from './history/history-controller.mjs';
import { attachFocusModality } from './input/focus-modality.mjs';
import { createHiddenInputBridge } from './input/hidden-input-bridge.mjs';
import { createCanvasInputController } from './input/input-controller.mjs';
import { createLayoutService } from './layout/page-geometry.mjs';
import { imageObjectById } from './objects/object-handles.mjs';
import { rotatedObjectCardClearance } from './objects/object-card-clearance.mjs';
import { createModelStore } from './model/model-store.mjs';
import { createRecalcInfo } from './perf/recalc-info.mjs';
import { createPerformanceMetrics } from './perf/runtime-metrics.mjs';
import { CANVAS_LAYER_KINDS, createCanvasStack, resolveRootPaddingInline } from './render/canvas-stack.mjs';
import { createCanvasRulerOverlay, syncBlockVisualization } from './render/ruler.mjs';
import { createRulerTracking } from './render/ruler-tracking.mjs';
import { createCanvasPalette } from './render/canvas-palette.mjs';
import { createCanvasSearchOverlay } from './search/search-overlay.mjs';
import { createCanvasSelectionController } from './selection/selection-controller.mjs';
import { createCanvasShortcutManager } from './shortcuts/shortcut-manager.mjs';
import { createPrintDialogResult, createPrintPreviewSnapshot } from './view/print-preview.mjs';
import { createAutoFitObserver } from './view/auto-fit-observer.mjs';
import { computeTextColumnScrollLeft, isZoomCommand, normalizeAutoFitMode } from './view/zoom-controller.mjs';
import { attachCanvasPinch } from './view/touch-pinch.mjs';
import { normalizeReflowOptions, readingTextScale } from './layout/reflow.mjs';
import { findNoteTarget, isReflowNotesBlockId, isSafeNoteHref, normalizeReflowNotesLabels, noteInlineModel, noteReferenceAtOffset, notePlainText, offsetAfterReference } from './layout/reflow-notes.mjs';
import { findModelBlock } from './selection/selection-restore.mjs';
import { captureBlockAnchor, firstBlockOfPage, pageOfBlock, resolveBlockAnchor } from './view/reflow-anchor.mjs';

// Perf plan N11.2: page-chunk size for the idle continuation of the progressive first layout.
const PROGRESSIVE_LAYOUT_CHUNK_PAGES = 10;

export { CANVAS_LAYER_KINDS };
export { DEFAULT_PAGE_SETUP } from './layout/page-geometry.mjs';

export function createCanvasDocumentEngine(options = {}) {
    return new CanvasDocumentEngine(options);
}

// Phase 12 (the viewport-bounded editor frame): the editor marks the element that scrolls the document - its document region - with this attribute
// (`data-scroll-viewport="true"`; a FROZEN contract between the editor markup, the CSS and this engine - a host that mounts the engine in its own frame sets it
// on the element that scrolls the document)
// when a host bounds the frame (`Height`) or the editor is fullscreen. The marked element is THE scroll viewport whatever its overflow state says: it
// is the scroller even while the document is short enough that nothing scrolls yet, and the window is not.
const SCROLL_VIEWPORT_ATTRIBUTE = 'data-scroll-viewport';

function isMarkedScrollViewport(node) {
    return node?.getAttribute?.(SCROLL_VIEWPORT_ATTRIBUTE) === 'true';
}

// The marked scroller of an element is looked up on every viewport read and every scroll event: the last answer is kept per element and trusted while
// the node is still marked and still holds the element (it is re-resolved when the frame changes - fullscreen, a new Height).
const markedScrollViewportCache = new WeakMap();

function resolveMarkedScrollViewport(element) {
    if (element && typeof element === 'object') {
        const cached = markedScrollViewportCache.get(element);
        if (cached && isMarkedScrollViewport(cached) && cached.isConnected !== false && cached.contains?.(element) !== false) {
            return cached;
        }
    }

    let node = element?.parentElement || null;
    while (node) {
        if (isMarkedScrollViewport(node)) {
            if (element && typeof element === 'object') {
                markedScrollViewportCache.set(element, node);
            }

            return node;
        }

        node = node.parentElement;
    }

    markedScrollViewportCache.delete(element ?? {});
    return null;
}

// Brings an element into view the way `element.scrollIntoView` does, but by scrolling ONLY the marked scroller of a bounded frame: the native call
// scrolls every scrollable ancestor (the window and a host's own panels included), which a frame that is supposed to keep the page still must not do.
// Without a marked scroller it is the native call, unchanged.
export function scrollElementIntoViewWithin(host, element, options = {}) {
    const scroller = resolveMarkedScrollViewport(host);
    if (!scroller) {
        element?.scrollIntoView?.(options);
        return;
    }

    const view = scroller.getBoundingClientRect?.();
    const rect = element?.getBoundingClientRect?.();
    if (!view || !rect) {
        return;
    }

    // scroll-padding-top is the part of the scroller that something sticky covers (the ruler): an element revealed "at the top" lands below it.
    const style = (host?.ownerDocument?.defaultView || globalThis).getComputedStyle?.(scroller);
    const paddingTop = Math.max(0, parseFloat(style?.scrollPaddingTop) || 0);
    const viewHeight = (Number(scroller.clientHeight) || Number(view.height) || 0) - paddingTop;
    const viewWidth = Number(scroller.clientWidth) || Number(view.width) || 0;
    const viewLeft = Number(view.left) || 0;
    const delta = (start, end, viewStart, viewSize, mode) => {
        if (mode === 'start') {
            return start - viewStart;
        }

        if (mode === 'center') {
            return (start + end) / 2 - (viewStart + viewSize / 2);
        }

        if (mode === 'end') {
            return end - (viewStart + viewSize);
        }

        if (start < viewStart) {
            return start - viewStart;
        }

        return end > viewStart + viewSize ? end - (viewStart + viewSize) : 0;
    };
    const dy = delta(Number(rect.top) || 0, Number(rect.bottom) || 0, (Number(view.top) || 0) + paddingTop, viewHeight, options.block || 'nearest');
    const dx = delta(Number(rect.left) || 0, Number(rect.right) || 0, viewLeft, viewWidth, options.inline || 'nearest');
    if (Math.abs(dy) >= 1) {
        scroller.scrollTop = (Number(scroller.scrollTop) || 0) + dy;
    }

    if (Math.abs(dx) >= 1) {
        scroller.scrollLeft = (Number(scroller.scrollLeft) || 0) + dx;
    }
}

// The mount element is content-sized (it hugs the laid-out pages), so zoom presets that measure it
// feed back into themselves. The stable viewport is the nearest clipping scroll ancestor — the
// Blazor host wraps the mount in an overflow:auto shell; in bare/embedded mounts without one we
// fall back to the host itself (and then to the window) so engine math still has a sane viewport.
function resolveScrollViewportElement(element) {
    const marked = resolveMarkedScrollViewport(element);
    if (marked) {
        return marked;
    }

    let node = element?.parentElement || null;
    const view = element?.ownerDocument?.defaultView || globalThis;
    while (node) {
        const style = typeof view.getComputedStyle === 'function' ? view.getComputedStyle(node) : null;
        const overflow = style ? `${style.overflowX} ${style.overflowY}` : '';
        if (/(auto|scroll|hidden)/.test(overflow)) {
            return node;
        }
        node = node.parentElement;
    }
    return null;
}

// The element that really scrolls the document VERTICALLY: the nearest ancestor that clips and has something to scroll, otherwise the page itself.
// It is not always the horizontal viewport the fit measures (a host may clip the column with overflow:hidden and scroll the window).
function resolveVerticalScroller(element) {
    const marked = resolveMarkedScrollViewport(element);
    if (marked) {
        return { element: marked, isDocument: false };
    }

    const view = element?.ownerDocument?.defaultView || globalThis;
    let node = element?.parentElement || null;
    while (node) {
        const style = typeof view.getComputedStyle === 'function' ? view.getComputedStyle(node) : null;
        if (style && /(auto|scroll|overlay)/.test(String(style.overflowY || '')) && Number(node.scrollHeight) > Number(node.clientHeight) + 1) {
            return { element: node, isDocument: false };
        }
        node = node.parentElement;
    }

    const doc = element?.ownerDocument || null;
    const root = doc?.scrollingElement || doc?.documentElement || null;
    return root ? { element: root, isDocument: true } : null;
}

// The client Y of the top edge of what the reader sees through the scroller.
// When the window is the scroller, the bottom of the editor's sticky ribbon is the edge the reader actually sees from (page content scrolls
// beneath a stuck ribbon); without a stuck ribbon (or a host that has none) it is the top of the window.
function scrollerViewTop(scroller, host = null) {
    if (!scroller.isDocument) {
        return Number(scroller.element.getBoundingClientRect?.().top) || 0;
    }

    const ribbon = host?.closest?.('.tm-document-editor')?.querySelector?.('.tm-document-editor__ribbon') || null;
    const rect = ribbon?.getBoundingClientRect?.();
    if (rect && rect.height > 0 && rect.top <= 1 && rect.bottom > 0) {
        const view = ribbon.ownerDocument?.defaultView;
        const position = view?.getComputedStyle?.(ribbon)?.position;
        if (position === 'sticky' || position === 'fixed') {
            return rect.bottom;
        }
    }

    return 0;
}

// A fitted page lets go of the fit only when it would hold with this many spare pixels on top of the 2 px hysteresis: the vertical scrollbar
// that appears and disappears with the document's height must not flip the page between 100 percent and the fit.
const AUTO_FIT_SCROLLBAR_ALLOWANCE_PX = 16;

// The reading position is restored once synchronously and then again for this many frames: a page that was virtualized away is mounted by the
// repaint that follows the scroll, and only its real rectangle says where the reader's place is now.
const READING_ANCHOR_SETTLE_FRAMES = 3;

// Phase 31 (DE-PHONE-READING-REFLOW): a resize / rotation / text-size change lays the galley out again at most once per this pause (a drag of a splitter or a pinch
// reports on every frame); the column width the first reflow render uses when the scroll viewport cannot be measured yet (a detached host, a test).
const REFLOW_RELAYOUT_DEBOUNCE_MS = 120;
const REFLOW_FALLBACK_COLUMN_WIDTH = 360;

// The zoom commands that put the PAGED page back: while the reflow is on they are a layout switch (the reading place is a block, not a page + fraction).
const PAGED_ZOOM_COMMANDS = new Set(['fitpage', 'fitwidth', 'zoompagewidth', 'fittextcolumn', 'multiplepages', 'twopages', 'resetzoom', 'setautofit']);
const REFLOW_COMMANDS = new Set(['enterreflow', 'exitreflow', 'setreflow']);

export class CanvasDocumentEngine {
    constructor(options = {}) {
        const host = options.host;
        const doc = options.document || host?.ownerDocument || globalThis.document;
        if (!host || typeof host.appendChild !== 'function') {
            throw new Error('CanvasDocumentEngine requires a host element.');
        }
        if (!doc || typeof doc.createElement !== 'function') {
            throw new Error('CanvasDocumentEngine requires a DOM-like document.');
        }

        this.host = host;
        // The element the ruler is mounted in: a slot in front of the host (outside its scroller, so it can stick), else the host itself.
        this.rulerHost = options.rulerHost || host;
        this.document = doc;
        this.modelStore = createModelStore(options.model);
        this.recalcInfo = createRecalcInfo();
        this.recalcInfo.updateBlockOrder(this.modelStore.getModel());
        this.performanceMetrics = createPerformanceMetrics();
        this.engineOptions = {
            contentControlRenderMode: options.contentControlRenderMode || 'form',
            signingRoles: Array.isArray(options.signingRoles) ? options.signingRoles : [],
            // Perf plan N11.7: progressive first layout (budgeted mount + idle continuation).
            // Default ON; pass progressiveFirstLayout:false in the engine options to roll back to
            // the single-pass full layout.
            progressiveFirstLayout: options.progressiveFirstLayout !== false,
        };
        // Perf plan N11: progressive first-layout state. `complete:false` makes the mount render run
        // with a page budget; idle continuations extend the laid range until the document completes.
        this.progressiveLayout = { complete: false, model: null, resume: null, laidPages: 0 };
        this.progressiveContinuationQueued = false;
        this.scheduleProgressiveIdle = typeof options.scheduleProgressiveIdle === 'function'
            ? options.scheduleProgressiveIdle
            : null;
        this.pendingInputRender = null;
        this.inputRenderScheduled = false;
        // Deferred (debounced) proofing analysis + accessibility mirror rebuild — see refreshModelAnalysis.
        this.lastAnalyzedModelVersion = undefined;
        this.modelAnalysisTimer = 0;
        this.forceImmediateAnalysis = false;
        this.pendingTextInputSideEffects = null;
        this.textInputSideEffectsTimer = 0;
        this.trackChangesEnabled = options.trackChanges?.enabled === true;
        this.reviewDisplayMode = normalizeReviewDisplayMode(options.trackChanges?.reviewDisplayMode || options.reviewDisplayMode);
        this.author = options.author || options.trackChanges?.author || null;
        this.operationLog = createCanvasOperationLog({
            documentId: options.model?.documentId,
            clientId: options.collaboration?.clientId,
            model: options.model,
        });
        this.layoutService = createLayoutService({ pageSettings: options.pageSettings });
        this.canvasStack = createCanvasStack({
            document: doc,
            pixelRatioProvider: options.pixelRatioProvider,
            theme: options.theme,
        });
        this.rulerOverlay = createCanvasRulerOverlay({
            document: doc,
            executeCommand: (commandId, argument) => this.execCommand(commandId, argument),
            getModel: () => this.modelStore.getModel(),
            getSelection: () => this.selectionController?.getSelection?.() || null,
            getLayout: () => this.lastLayout,
            labels: options.rulerLabels,
        });
        this.accessibilityMirror = createAccessibilityMirror({
            document: doc,
            ariaLabel: options.ariaLabel,
            noteLabels: options.reflowNotes,
        });
        this.liveRegion = createCanvasLiveRegion({
            document: doc,
            ariaLabel: options.accessibility?.liveRegionLabel,
            messages: options.accessibility,
        });
        this.inputBridge = createHiddenInputBridge({
            document: doc,
            id: options.inputId,
            ariaLabel: options.inputAriaLabel || options.ariaLabel || '',
            controlsId: 'document-canvas-a11y-mirror',
            describedById: 'document-canvas-live-region',
        });
        // Permission enforcement at the input source: viewers/commenters (canEdit:false) and
        // read-only hosts must not be able to type — the bridge textarea is the only way keystrokes
        // enter the engine, so locking it here closes every keyboard path at once.
        this.applyEditability(options);
        this.selectionController = createCanvasSelectionController({
            document: doc,
            canvasStack: this.canvasStack,
            inputBridge: this.inputBridge,
            openLinkAtPosition: position => this.commandRuntime?.openLinkAtPosition(position) === true,
            executeCommand: (commandId, argument) => this.execCommand(commandId, argument),
            onSelectionChanged: state => this.notifySelectionChanged(state),
            ensureHitTestLayout: () => this.ensurePointerHitLayout(),
        });
        this.history = createCanvasHistoryController();
        this.commandRuntime = createCanvasCommandRuntime({
            // The configured automatic fit is the zoom's mode from the very first state, so turning it on at mount is not a view change of its own.
            viewState: { zoom: { autoFit: normalizeAutoFitMode(options.autoFit) } },
            getModel: () => this.modelStore.getModel(),
            getSelection: () => this.selectionController.getSelection(),
            getLayout: () => this.lastLayout,
            getViewportMetrics: () => this.getViewportMetrics(),
            commit: change => this.commitCommandChange(change),
            history: this.history,
            openUrl: href => this.openUrl(href),
            getTrackChangesState: () => ({ enabled: this.trackChangesEnabled, author: this.author }),
        });
        this.commandDispatcher = this.commandRuntime;
        this.inputController = createCanvasInputController({
            inputBridge: this.inputBridge,
            selectionController: this.selectionController,
            getModel: () => this.modelStore.getModel(),
            commit: change => this.commitInputChange(change),
            afterCommit: input => this.publishInputDiagnostics(input),
            getPendingMarkOverrides: () => this.commandRuntime.getPendingMarkOverrides(),
            getTrackChangesState: () => ({ enabled: this.trackChangesEnabled, author: this.author }),
            executeCommand: (commandId, argument) => {
                const result = this.execCommand(commandId, argument);
                if (String(commandId || '').replace(/[\s_-]/g, '').toLowerCase() === 'navigatetablecell') {
                    return result.handled === true && result.result?.selectionChanged === true;
                }

                if (/^(increase|decrease)listlevel$/i.test(String(commandId || '').replace(/[\s_-]/g, ''))) {
                    return result.handled === true && result.result?.changed === true;
                }

                if (/^(navigate|next|previous|focus)contentcontrol$/i.test(String(commandId || '').replace(/[\s_-]/g, ''))) {
                    return result.handled === true && result.result?.selectionChanged === true;
                }

                return result.handled === true;
            },
        });
        this.clipboardController = createCanvasClipboardController({
            root: this.canvasStack.root,
            inputBridge: this.inputBridge,
            selectionController: this.selectionController,
            getModel: () => this.modelStore.getModel(),
            commit: change => this.commitClipboardChange(change),
            history: this.history,
            uploadImage: options.uploadImage,
        });
        this.proofingService = createCanvasProofingService({
            ...(options.proofing || {}),
            enabled: options.proofing?.enabled !== false,
        });
        // The colours the engine paints on a canvas (the squiggle) are design tokens: resolved once, re-resolved when the theme flips (a repaint of the
        // squiggles and a new presence ink, never a layout). The DOM chrome (caret, selection, handles) reads the same tokens through var() and needs none of this.
        this.canvasPalette = createCanvasPalette({
            document: doc,
            getRoot: () => this.canvasStack.root,
            // The presence ink follows the TEXT colours of the theme, which are not palette tokens: it is re-measured on every theme signal; the squiggle is
            // painted again only when a palette colour really changed.
            onThemeSignal: () => this.presenceOverlay?.refreshTheme?.(),
            onChange: () => {
                this.proofingOverlay.repaint();
                // The note ink of the reading reflow is canvas text colour: a theme flip that changed it lays the galley out again (the layout cache is keyed by the ink).
                if (this.mounted && this.isReflowActive() && this.reflowNotesInk !== (this.canvasPalette.get().noteInk || '')) {
                    this.render({});
                }
            },
        });
        this.proofingOverlay = createCanvasProofingSquiggleOverlay({
            document: doc,
            canvasStack: this.canvasStack,
            getPalette: () => this.canvasPalette.get(),
        });
        this.searchOverlay = createCanvasSearchOverlay({
            document: doc,
            canvasStack: this.canvasStack,
        });
        this.commentOverlay = createCanvasCommentOverlay({ document: doc });
        this.revisionOverlay = createCanvasRevisionOverlay({ document: doc });
        this.restrictedEditing = createRestrictedEditingRuntime();
        this.presenceOverlay = createCanvasPresenceOverlay({ document: doc });
        this.shortcutManager = createCanvasShortcutManager({
            root: this.canvasStack.root,
            input: this.inputBridge.input,
            execCommand: (command, argument) => this.execCommand(command, argument),
            openCommandPalette: () => this.onCommandPaletteRequested?.(),
            focusRibbon: () => this.onRibbonFocusRequested?.(),
            openVersionsPanel: () => this.onVersionsPanelRequested?.(),
            stepFindResult: direction => this.requestFindStep(direction),
        });
        this.interop = createInteropBridge(this);
        this.viewport = null;
        this.lastLayout = null;
        this.lastRender = null;
        // Fáze 16: the page-navigator thumbnails ask to hear about every full render (never a repaint) to find the pages that changed.
        this.renderListeners = new Set();
        this.lastPrintPreview = null;
        this.lastPrintDialog = null;
        this.applyingRemoteBatch = false;
        this.onModelChanged = typeof options.onModelChanged === 'function' ? options.onModelChanged : null;
        this.onContextMenu = typeof options.onContextMenu === 'function' ? options.onContextMenu : null;
        this.onSelectionChange = typeof options.onSelectionChange === 'function' ? options.onSelectionChange : null;
        this.onCommandPaletteRequested = typeof options.onCommandPaletteRequested === 'function' ? options.onCommandPaletteRequested : null;
        this.onRibbonFocusRequested = typeof options.onRibbonFocusRequested === 'function' ? options.onRibbonFocusRequested : null;
        this.onVersionsPanelRequested = typeof options.onVersionsPanelRequested === 'function' ? options.onVersionsPanelRequested : null;
        this.onFindStepRequested = typeof options.onFindStepRequested === 'function' ? options.onFindStepRequested : null;
        this.findStepEnabled = false;
        // Set for a moment after the context-menu key opened a note: the contextmenu event of that very key press is swallowed (see handleContextMenu).
        this.suppressContextMenuUntil = 0;
        this.onAnnotationSelected = typeof options.onAnnotationSelected === 'function' ? options.onAnnotationSelected : null;
        // Phase 41 (DE-REFLOW-NOTES-BLOCK): a tap (or Ctrl+Enter) on a note reference of the galley asks the host to show the note; the labels name the closing notes block.
        this.onNoteActivated = typeof options.onNoteActivated === 'function' ? options.onNoteActivated : null;
        this.reflowNotesLabels = normalizeReflowNotesLabels(options.reflowNotes);
        this.contextMenuHandler = event => this.handleContextMenu(event);
        this.clickHandler = event => this.handleClick(event);
        this.wheelHandler = event => this.handleWheel(event);
        this.scrollHandler = () => this.handleScroll();
        // Phase 12: a scroll event does not bubble, so the scroller of a bounded frame (an element, not the window) is caught on its way down: ONE
        // capture-phase listener on the window that reacts only to the marked scroller that holds this engine's mount.
        this.boundedScrollHandler = event => {
            const target = event?.target;
            if (isMarkedScrollViewport(target) && target.contains?.(this.host) === true) {
                this.handleScroll();
            }
        };
        this.scrollRenderPending = false;
        // Phase 11: the configured automatic fit ('off' | 'narrow' | 'always'); the live state of the zoom (a reader's zoom turns it off
        // until fitWidth / resetZoom) is `zoom.autoFit` of the view state, this is the mode `resetZoom` returns to.
        this.autoFitMode = normalizeAutoFitMode(options.autoFit);
        this.autoFitObserver = null;
        // Phase 19: the two-finger pinch of a touch screen (the shared core pointer-gesture.js, see view/touch-pinch.mjs) on the document scroll viewport.
        this.pinchTarget = null;
        this.pinchDetach = null;
        this.pinchToken = 0;
        // The viewport width the fit was last computed for: a width that grows by no more than a scrollbar does not ask for another fit.
        this.autoFitComputedWidth = null;
        // Phase 31: the logical width the screen layout of the reading reflow was built for (the column in CSS px divided by the text scale; null = not laid out
        // yet / not in the reflow), the pending debounced relayout and an optional column width the host already knows (the engine measures its scroll viewport
        // otherwise).
        this.reflowLayoutWidth = null;
        this.reflowTimer = 0;
        this.reflowWidthOverride = null;
        this.reflowMetrics = null;
        // The page count of the last PAGED layout seen (a complete one): the cheap status reads answer with it while the screen is the galley.
        this.lastPagedPageCount = 0;
        this.reflowGutter = Number(options.reflowGutter) > 0 ? Number(options.reflowGutter) : undefined;
        this.onViewChanged = typeof options.onViewChanged === 'function' ? options.onViewChanged : null;
        this.mounted = false;
    }

    mount() {
        if (this.mounted) {
            return this;
        }

        this.canvasStack.mount(this.host);
        this.rulerHost.appendChild(this.rulerOverlay.root);
        this.attachRulerTracking();
        this.canvasPalette.attach();
        // The root is in the document now: anything resolved before the mount (a detached root reads no tokens) is stale.
        this.canvasPalette.refresh();
        this.host.appendChild(this.accessibilityMirror.root);
        this.host.appendChild(this.liveRegion.root);
        this.host.appendChild(this.inputBridge.input);
        // The keyboard-only focus ring of the page region (phase 18): data-focus-visible on the host, read once per focus.
        this.focusModality = attachFocusModality({ document: this.document, host: this.host, input: this.inputBridge.input });
        this.commentOverlay.mount(this.canvasStack);
        this.revisionOverlay.mount(this.canvasStack);
        this.presenceOverlay.mount(this.canvasStack.root);
        this.selectionController.mount();
        this.inputController.mount();
        this.clipboardController.mount();
        this.shortcutManager.mount();
        this.canvasStack.root?.addEventListener?.('contextmenu', this.contextMenuHandler);
        this.canvasStack.root?.addEventListener?.('click', this.clickHandler);
        this.canvasStack.root?.addEventListener?.('wheel', this.wheelHandler, { passive: false });
        this.host?.addEventListener?.('scroll', this.scrollHandler, { passive: true });
        this.document?.defaultView?.addEventListener?.('scroll', this.scrollHandler, { passive: true });
        this.document?.defaultView?.addEventListener?.('scroll', this.boundedScrollHandler, { capture: true, passive: true });
        this.host.setAttribute?.('data-canvas-engine-ready', 'false');
        this.host.setAttribute?.('data-canvas-engine-page-strategy', this.layoutService.pageSurfaceStrategy);
        this.mounted = true;
        this.attachAutoFitObserver();
        this.attachTouchPinch();
        this.attachObjectCardModeObserver();
        return this;
    }

    // Phase 11: ONE observer on the scroll viewport re-applies the automatic fit whenever the width of the document column changes.
    attachAutoFitObserver() {
        this.autoFitObserver?.destroy?.();
        this.autoFitObserver = createAutoFitObserver({
            view: this.document?.defaultView || globalThis,
            resolveTarget: () => resolveScrollViewportElement(this.host),
            onResize: () => this.applyAutoFit(),
        });
    }

    // Phase 19: ONE shared pinch on the scroll viewport; it re-binds with the viewport like the fit observer does. The load is asynchronous, so a token
    // withdraws an attach that a newer attach / a destroy has overtaken.
    attachTouchPinch() {
        const target = resolveScrollViewportElement(this.host);
        if (!target || target === this.pinchTarget) {
            return;
        }

        this.detachTouchPinch();
        this.pinchTarget = target;
        const token = ++this.pinchToken;
        attachCanvasPinch({
            element: target,
            view: this.document?.defaultView || globalThis,
            execCommand: (commandId, argument) => this.execCommand(commandId, argument),
        }).then(detach => {
            if (token !== this.pinchToken || !this.mounted) {
                detach();
                return;
            }

            this.pinchDetach = detach;
        }).catch(() => {});
    }

    detachTouchPinch() {
        this.pinchToken += 1;
        this.pinchTarget = null;
        const detach = this.pinchDetach;
        this.pinchDetach = null;
        detach?.();
    }

    // The scroll viewport can be REPLACED after mount (a host re-parents the mount, a layout swaps the scroller): the observer then watches a
    // detached node and the fit silently stops following the column. Every fit notices that and binds the new element.
    ensureAutoFitObserverTarget() {
        const current = resolveScrollViewportElement(this.host);
        if (current !== (this.autoFitObserver?.target ?? null)) {
            this.attachAutoFitObserver();
        }

        this.attachTouchPinch();
    }

    // Sets (and applies at once) the configured automatic fit mode; a reader's zoom is replaced by it.
    setAutoFitMode(mode) {
        this.autoFitMode = normalizeAutoFitMode(mode);
        return this.runAutoFitCommand('setAutoFit', { mode: this.autoFitMode });
    }

    // Re-resolves the fit for the current column (a no-op while the zoom is the reader's).
    applyAutoFit() {
        // Phase 31: a width change in the reading reflow is not a fit of the page - it lays the galley out at the new column width (debounced).
        if (this.mounted && this.isReflowActive()) {
            this.ensureAutoFitObserverTarget();
            this.syncReflowLayout();
            return null;
        }

        if (!this.mounted || this.commandRuntime.getViewState().zoom?.autoFit === 'off') {
            return null;
        }

        this.ensureAutoFitObserverTarget();
        const zoom = this.commandRuntime.getViewState().zoom || {};
        const width = Number(resolveScrollViewportElement(this.host)?.clientWidth) || 0;
        const computed = this.autoFitComputedWidth;
        // A fitted page whose column grew by no more than a scrollbar is left alone: the scrollbar that disappeared with the shorter fitted
        // document would otherwise enlarge the page, bring the scrollbar back and shrink it again (the fit oscillating around the threshold).
        if (zoom.preset === 'fitWidth' && computed !== null && width > computed && width - computed <= AUTO_FIT_SCROLLBAR_ALLOWANCE_PX) {
            return null;
        }

        return this.runAutoFitCommand('applyAutoFit', null);
    }


    // ── Phase 31 (DE-PHONE-READING-REFLOW): the reading reflow of a phone ────────────────────────────────────────────────────────────────────────────────────
    // The SCREEN layout lays the model out at the width of the column (layout/reflow.mjs); everything that must paginate for real asks for the paged render
    // (`getPagedRender`). The reflow is a flag of the view state (view/view-modes.mjs: enterReflow / exitReflow, the paged zoom commands leave it); the engine
    // keeps the logical width the galley was laid out for (`reflowLayoutWidth`) and re-lays it out - debounced, keeping the reader's block - when the column or the
    // text size changes.

    // Whether the screen is the galley now. A print preview is the paged page by definition, so it suspends the reflow (the flag stays: it is back after it).
    isReflowActive(viewState = this.commandRuntime.getViewState()) {
        return viewState?.reflow?.active === true && viewState?.printPreview?.active !== true;
    }

    // The CSS width the page may take in the scroll viewport (the column minus the paddings), or null when nothing can be measured yet.
    measureReflowColumnWidth() {
        const override = Number(this.reflowWidthOverride);
        if (override > 0) {
            return Math.floor(override);
        }

        const viewport = resolveScrollViewportElement(this.host);
        const clientWidth = Number(viewport?.clientWidth) || 0;
        if (clientWidth <= 0) {
            return null;
        }

        return Math.max(1, Math.floor(clientWidth - this.getFitPaddingInline()));
    }

    // The logical page width for the column at the current text scale: the css width of the painted page (width * scale) is the column.
    targetReflowLayoutWidth(viewState = this.commandRuntime.getViewState()) {
        const column = this.measureReflowColumnWidth() ?? REFLOW_FALLBACK_COLUMN_WIDTH;
        const scale = Number(viewState?.zoom?.scale) > 0 ? Number(viewState.zoom.scale) : 1;
        return Math.max(1, Math.floor(column / scale));
    }

    // The reflow input of one render: null while the paged page is on screen; otherwise the width the galley was laid out for (measured once, then kept until
    // `syncReflowLayout` decides the column really changed - typing must not read the DOM).
    reflowRenderOptions(viewState = this.commandRuntime.getViewState()) {
        if (!this.isReflowActive(viewState)) {
            this.reflowLayoutWidth = null;
            return null;
        }

        if (this.reflowLayoutWidth === null) {
            this.reflowLayoutWidth = this.targetReflowLayoutWidth(viewState);
            this.reflowMetrics = this.measureReflowVerticalMetrics(viewState);
        }

        const metrics = this.reflowMetrics || { bottomInset: undefined, minTailHeight: 0, gutterPx: null };
        // The side margin: the host's explicit option, else the CSS token in css px (a constant margin on the screen at any text scale), else the layout's own default.
        const scale = Number(viewState?.zoom?.scale) > 0 ? Number(viewState.zoom.scale) : 1;
        const gutter = this.reflowGutter ?? ((metrics.gutterPx ?? null) !== null ? Math.round((metrics.gutterPx / scale) * 100) / 100 : undefined);
        // The ink of the note markers: the canvas accent token (the palette resolves it once per theme); the layout checks its contrast against the paper.
        const noteInk = this.canvasPalette?.get?.()?.noteInk || '';
        this.reflowNotesInk = noteInk;
        return normalizeReflowOptions({ width: this.reflowLayoutWidth, gutter, bottomInset: metrics.bottomInset, minTailHeight: metrics.minTailHeight, notes: this.reflowNotesLabels, noteInk });
    }

    // The two vertical sizes of the galley that depend on the screen, in layout units (css px / text scale): the room under the last line - it must clear the zoom pill that floats
    // over the bottom end of the document (the pill's touch target + its offset + one more space step, read from the design tokens through a probe) - and the height the last
    // chunk is at least (the visible height of the scroll viewport, so a short document still ends on paper, not on a workspace island). Measured with the width, not per render.
    measureReflowVerticalMetrics(viewState) {
        const scale = Number(viewState?.zoom?.scale) > 0 ? Number(viewState.zoom.scale) : 1;
        let clearance = 0;
        let gutterPx = null;
        let viewportHeight = 0;
        try {
            const view = this.document?.defaultView || globalThis;
            const probe = this.document?.createElement?.('div');
            if (probe && typeof view.getComputedStyle === 'function' && this.host?.appendChild) {
                probe.setAttribute?.('aria-hidden', 'true');
                // One probe, two tokens: the room under the last line (padding-block-end) and the side margin of the text column (the PHYSICAL padding-left - an inline-start
                // padding would read the right edge in a right-to-left editor - carrying the CSS token --tm-document-reflow-gutter; no token keeps the layout's own default,
                // a token of 0 is a real value: the presence is read from the custom property itself).
                probe.style.cssText = 'position:absolute;visibility:hidden;pointer-events:none;block-size:0;padding-block-end:calc(var(--tm-touch-target, 44px) + var(--tm-space-2, 8px) + var(--tm-space-4, 16px));padding-left:var(--tm-document-reflow-gutter, 0px);';
                this.host.appendChild(probe);
                const style = view.getComputedStyle(probe);
                clearance = Number.parseFloat(style.paddingBottom) || 0;
                const tokenValue = typeof style.getPropertyValue === 'function' ? String(style.getPropertyValue('--tm-document-reflow-gutter') || '').trim() : '';
                gutterPx = tokenValue !== '' ? (Number.parseFloat(style.paddingLeft) || 0) : null;
                probe.remove?.();
            }

            viewportHeight = Number(resolveScrollViewportElement(this.host)?.clientHeight) || Number(view.innerHeight) || 0;
        } catch {
            clearance = 0;
        }

        return {
            bottomInset: Math.ceil(Math.max(24, (clearance || 68) / scale)),
            minTailHeight: Math.floor(Math.max(0, viewportHeight) / scale),
            gutterPx,
        };
    }

    clearReflowTimer() {
        if (!this.reflowTimer) {
            return;
        }

        const view = this.document?.defaultView || globalThis.window || globalThis;
        (view.clearTimeout || clearTimeout).call(view, this.reflowTimer);
        this.reflowTimer = 0;
    }

    // Re-lays the galley out when the column or the text size moved the logical width. Debounced; keeps the reading place.
    syncReflowLayout({ immediate = false } = {}) {
        if (!this.mounted) {
            return;
        }

        if (!this.isReflowActive()) {
            this.clearReflowTimer();
            return;
        }

        if (this.targetReflowLayoutWidth() === this.reflowLayoutWidth) {
            this.clearReflowTimer();
            return;
        }

        const run = () => {
            this.reflowTimer = 0;
            if (!this.mounted || !this.isReflowActive()) {
                return;
            }

            const target = this.targetReflowLayoutWidth();
            if (target === this.reflowLayoutWidth) {
                return;
            }

            const scroller = this.resolveReadingScroller();
            const anchor = scroller ? this.captureReflowAnchor(scroller) : null;
            // How far down the new galley the anchored block will be, estimated from the old geometry (the text is longer in proportion to how much narrower the column got): the
            // layout is laid out up to there and the rest continues on idle - a resize never lays out a whole long document synchronously.
            const targetPages = this.estimateReflowAnchorPages(anchor, target);
            const previousMetricsScale = Number(this.commandRuntime.getViewState().zoom?.scale) || 1;
            this.reflowLayoutWidth = target;
            this.reflowMetrics = this.measureReflowVerticalMetrics({ zoom: { scale: previousMetricsScale } });
            this.invalidateProgressiveLayout();
            this.render(targetPages > 0 ? { progressiveTargetPages: targetPages } : {});
            this.finishReflowChange(anchor, scroller);
        };

        this.clearReflowTimer();
        if (immediate) {
            run();
            return;
        }

        const view = this.document?.defaultView || globalThis.window || globalThis;
        this.reflowTimer = (view.setTimeout || setTimeout).call(view, run, REFLOW_RELAYOUT_DEBOUNCE_MS);
    }

    // The number of galley chunks needed to reach the anchored block in a layout at `newWidth` (an estimate; 0 = no anchor).
    estimateReflowAnchorPages(anchor, newWidth) {
        const geometry = this.reflowGeometry();
        const oldWidth = Number(this.reflowLayoutWidth) || 0;
        if (!anchor || !geometry || !(oldWidth > 0) || !(newWidth > 0) || geometry.pages.length === 0) {
            return 0;
        }

        const y = resolveBlockAnchor(geometry, anchor);
        if (y === null) {
            return 0;
        }

        const chunk = Math.max(1, Number(geometry.pages[0].height) || 1) * geometry.scale;
        return Math.ceil((y * Math.max(1, oldWidth / newWidth)) / chunk) + 2;
    }

    // A layout of another geometry cannot continue the progressive layout of the previous one.
    invalidateProgressiveLayout() {
        this.progressiveLayout = { complete: false, model: null, resume: null, laidPages: 0 };
    }

    // The geometry the reading anchor is computed in: the blocks and pages of the SCREEN layout, the text scale, and the gap / padding of the engine root.
    reflowGeometry(render = this.lastRender) {
        const displayList = render?.displayList;
        if (!displayList) {
            return null;
        }

        const reflow = render.view?.reflow === true;
        return {
            blocks: displayList.layout?.blocks || [],
            pages: displayList.pages || [],
            scale: Number(render.view?.zoomScale) || 1,
            gap: reflow ? 0 : 24,
            padding: reflow ? 12 : 24,
        };
    }

    // The difference between where the DOM really puts the pages and where the geometry computes them (the grid gap around the spacers is the paged
    // layout's own convention); measured on any mounted page so the anchor is exact whatever the engine root's grid does.
    pageDomCorrection(geometry, rootTop) {
        const tops = [];
        let cursor = geometry.padding;
        for (const page of geometry.pages) {
            tops.push(cursor);
            cursor += (Number(page.height) || 0) * geometry.scale + geometry.gap;
        }

        for (const [key, mounted] of this.canvasStack.pages || []) {
            const index = Number(key);
            const rect = mounted?.pageElement?.getBoundingClientRect?.();
            if (rect && rect.height > 0 && Number.isFinite(index) && tops[index] !== undefined) {
                return rect.top - rootTop - tops[index];
            }
        }

        return 0;
    }

    // The reader's place as a block (and how far down it): survives any relayout.
    captureReflowAnchor(scroller) {
        const geometry = this.reflowGeometry();
        const root = this.canvasStack.root;
        if (!geometry || !root?.getBoundingClientRect || !scroller) {
            return null;
        }

        const rootTop = Number(root.getBoundingClientRect().top) || 0;
        const viewTop = scrollerViewTop(scroller, this.host);
        const correction = this.pageDomCorrection(geometry, rootTop);
        return captureBlockAnchor({ ...geometry, offsetY: viewTop - rootTop - correction });
    }

    // Scrolls so that the anchored place is at the top of the view again. Null when the block is not laid out (a progressive layout has not reached it).
    restoreReflowAnchor(anchor, scroller) {
        const geometry = this.reflowGeometry();
        const root = this.canvasStack.root;
        if (!anchor || !geometry || !root?.getBoundingClientRect || !scroller) {
            return null;
        }

        const y = resolveBlockAnchor(geometry, anchor);
        if (y === null) {
            return null;
        }

        const rootTop = Number(root.getBoundingClientRect().top) || 0;
        const correction = this.pageDomCorrection(geometry, rootTop);
        const delta = rootTop + y + correction - scrollerViewTop(scroller, this.host);
        if (Math.abs(delta) >= 1) {
            scroller.element.scrollTop = Math.max(0, (Number(scroller.element.scrollTop) || 0) + delta);
        }

        return true;
    }

    // After a layout change: put the reader's block back (finishing a progressive layout when it has not reached the block), then re-settle for a few frames
    // - a virtualized page is mounted by the repaint the scroll causes.
    finishReflowChange(anchor, scroller) {
        if (!anchor || !scroller || !this.mounted) {
            return;
        }

        if (this.restoreReflowAnchor(anchor, scroller) === null && this.progressiveLayout.complete !== true) {
            this.render({ fullLayout: true });
            this.restoreReflowAnchor(anchor, scroller);
        }

        this.handleScroll();
        const view = this.document?.defaultView || globalThis;
        const frame = view.requestAnimationFrame?.bind(view) || globalThis.requestAnimationFrame;
        const settle = framesLeft => {
            if (framesLeft <= 0 || typeof frame !== 'function') {
                return;
            }

            frame(() => {
                if (!this.mounted) {
                    return;
                }

                this.restoreReflowAnchor(anchor, scroller);
                settle(framesLeft - 1);
            });
        };
        settle(READING_ANCHOR_SETTLE_FRAMES);
    }

    // enter / leave the reflow (and Fit page, Fit text column ... while it is on): the layout changes, so the reader's place is a block, never page + fraction.
    execReflowTransition(commandId, argument, normalized) {
        const scroller = this.resolveReadingScroller();
        let anchor = scroller ? this.captureReflowAnchor(scroller) : null;
        // The closing notes block exists only in the galley (phase 41): a reader who leaves the reflow while reading the notes lands at the end of the document.
        if (anchor && isReflowNotesBlockId(anchor.blockId) && this.isReflowActive() && !(normalized === 'enterreflow' || normalized === 'setreflow')) {
            const last = this.lastBodyBlockOfGalley();
            anchor = last ? { blockId: last, fraction: 1, leadPx: 0 } : null;
        }

        if (normalized === 'enterreflow' || normalized === 'setreflow') {
            const width = Number(argument?.width);
            this.reflowWidthOverride = width > 0 ? width : null;
            // The reading view starts at the text scale that brings the body to a comfortable size (see readingTextScale); a caller can name its own.
            if (!(Number(argument?.scale) > 0)) {
                argument = { ...(argument && typeof argument === 'object' ? argument : {}), scale: readingTextScale(this.modelStore.getModel()) };
            }
        }

        this.clearReflowTimer();
        this.reflowLayoutWidth = null;
        this.invalidateProgressiveLayout();
        // The warm layout of the side being left is handed to the other side's cache, so the transition does not lay a long document out cold.
        const entering = normalized === 'enterreflow' || (normalized === 'setreflow' && (argument === true || argument?.active === true));
        if (entering && !this.isReflowActive()) {
            this.canvasStack.swapLayoutCaches('enter');
        } else if (!entering && this.isReflowActive()) {
            this.canvasStack.swapLayoutCaches('leave');
        }

        const result = this.execCommandCore(commandId, argument);
        if (!this.isReflowActive()) {
            this.reflowLayoutWidth = null;
        }

        if (scroller) {
            if (normalized === 'fittextcolumn') {
                this.cropToTextColumn(scroller, Number(this.commandRuntime.getViewState().zoom?.scale) || 1);
            } else if (!this.isReflowActive() && scroller.element.scrollLeft > 0 && !scroller.isDocument) {
                scroller.element.scrollLeft = 0;
            }

            this.finishReflowChange(anchor, scroller);
        }

        this.onViewChanged?.(this.commandRuntime.getViewState().zoom || {});
        return result;
    }

    // Every consumer that needs the REAL pages - page metrics, the page of a find result, the page thumbnails, the page images, the print snapshot - reads the
    // paged render: the live render itself outside the reflow, and a complete, cached paged layout of the model (built on demand, never painted) inside it.
    getPagedRender() {
        if (!this.lastRender || !this.isReflowActive()) {
            return this.lastRender;
        }

        const model = this.modelStore.getModel();
        const layout = this.lastLayout || this.layoutService.layout(model, null);
        const plan = this.canvasStack.planPaged(layout, model, {
            contentControlRenderMode: this.engineOptions.contentControlRenderMode,
            signingRoles: this.engineOptions.signingRoles,
        });
        if (plan.layoutComplete !== false && Number(plan.pageCount) > 0) {
            this.lastPagedPageCount = Number(plan.pageCount);
        }

        return plan;
    }

    // The page count of the ORIGINAL layout for the cheap status reads (the status bar, the change notifications): never builds a layout. The live render outside the reflow; inside it
    // the cached paged plan of the current model, else the last paged count seen, else 0 (unknown - a reader treats it as "keep what you have").
    knownPagedPageCount() {
        if (!this.isReflowActive()) {
            const render = this.lastRender;
            return Number(render?.pageCount ?? render?.displayList?.pages?.length) || 0;
        }

        return this.canvasStack.getCachedPagedPageCount(this.modelStore.getModel()) ?? this.lastPagedPageCount ?? 0;
    }

    // The 0-based page of the ORIGINAL (paged) layout the reader is on while the galley is on screen: the page of the block at the top of the view.
    getReflowActivePageIndex() {
        const scroller = this.mounted ? this.resolveReadingScroller() : null;
        const anchor = scroller ? this.captureReflowAnchor(scroller) : null;
        if (!anchor) {
            return 0;
        }

        const paged = this.getPagedRender()?.displayList;
        // The closing notes block of the galley belongs to the end of the document: its page is the last original page (phase 41).
        if (isReflowNotesBlockId(anchor.blockId)) {
            return Math.max(0, (Array.isArray(paged?.pages) ? paged.pages.length : 1) - 1);
        }

        return pageOfBlock(paged?.layout?.blocks, anchor.blockId) ?? 0;
    }

    // The last block of the galley that belongs to the document (not to the closing notes block), or '' when there is none.
    lastBodyBlockOfGalley() {
        const blocks = this.lastRender?.displayList?.layout?.blocks;
        for (let index = (Array.isArray(blocks) ? blocks.length : 0) - 1; index >= 0; index -= 1) {
            const block = blocks[index];
            if (block?.blockId && !isReflowNotesBlockId(block.blockId) && block.type !== 'table' && Number(block.rect?.height) > 0) {
                return block.blockId;
            }
        }

        return '';
    }

    // Scrolls the galley so that `blockId` is at the top of the view (go-to-page and go-to-result in the reflow). False when the block is not laid out.
    scrollToBlockInReflow(blockId) {
        const scroller = this.resolveReadingScroller();
        if (!scroller) {
            return false;
        }

        const anchor = { blockId, fraction: 0, leadPx: 0 };
        let placed = this.restoreReflowAnchor(anchor, scroller);
        if (placed === null && this.progressiveLayout.complete !== true) {
            this.render({ fullLayout: true });
            placed = this.restoreReflowAnchor(anchor, scroller);
        }

        this.handleScroll();
        this.finishReflowChange(anchor, scroller);
        return placed === true;
    }

    runAutoFitCommand(commandId, argument) {
        if (!this.mounted) {
            return null;
        }

        this.ensureAutoFitObserverTarget();
        const result = this.execCommand(commandId, { ...(argument || {}), scrollbarAllowance: AUTO_FIT_SCROLLBAR_ALLOWANCE_PX });
        const after = this.commandRuntime.getViewState().zoom || {};
        this.autoFitComputedWidth = Number(resolveScrollViewportElement(this.host)?.clientWidth) || null;
        this.syncZoomAutoFitAttribute();
        if (result?.result?.viewChanged === true || result?.viewChanged === true) {
            this.onViewChanged?.(after);
        }

        return result;
    }

    // `data-canvas-zoom-auto-fit` follows the zoom state even when the change was the mode alone (no scale change, so no repaint wrote it).
    syncZoomAutoFitAttribute() {
        const mode = this.commandRuntime.getViewState().zoom?.autoFit || 'off';
        const root = this.canvasStack.root;
        if (root?.getAttribute?.('data-canvas-zoom-auto-fit') !== mode) {
            root?.setAttribute?.('data-canvas-zoom-auto-fit', mode);
        }
    }

    // The reader's place in the document: the page at the top of what is visible and how far down that page the top edge is (a fraction, so it
    // survives a change of the scale). Null when nothing measurable is mounted (a bare host in a test, a document without pages).
    captureReadingAnchor(scroller) {
        if (!scroller) {
            return null;
        }

        const viewTop = scrollerViewTop(scroller, this.host);
        let best = null;
        for (const [key, page] of this.canvasStack.pages || []) {
            const rect = page?.pageElement?.getBoundingClientRect?.();
            const index = Number(key);
            if (!rect || !Number.isFinite(index) || !(rect.height > 0) || rect.bottom <= viewTop + 1) {
                continue;
            }

            if (best === null || index < best.pageIndex) {
                // `leadPx` is the gap between the view's top edge and the page when the page starts below it (the document top: the gutter
                // above page one); without it a fit at the top would scroll the page up to the view edge, under a sticky ribbon.
                best = {
                    pageIndex: index,
                    fraction: Math.max(0, Math.min(1, (viewTop - rect.top) / rect.height)),
                    leadPx: Math.max(0, rect.top - viewTop),
                };
            }
        }

        return best;
    }

    // Client rectangle (top, height) of a page: the real one when it is mounted, otherwise estimated from the nearest mounted page with the
    // layout's own page heights (the repaint that follows the scroll mounts it and the next settle frame uses the real rectangle).
    pageClientBox(pageIndex) {
        const mounted = this.canvasStack.pages?.get?.(String(pageIndex))?.pageElement?.getBoundingClientRect?.();
        if (mounted && mounted.height > 0) {
            return { top: mounted.top, height: mounted.height, exact: true };
        }

        const layoutPages = Array.isArray(this.lastLayout?.pages) ? this.lastLayout.pages : [];
        const scale = Number(this.commandRuntime.getViewState().zoom?.scale) || 1;
        const gap = 24;
        let nearest = null;
        for (const [key, page] of this.canvasStack.pages || []) {
            const index = Number(key);
            const rect = page?.pageElement?.getBoundingClientRect?.();
            if (rect && rect.height > 0 && Number.isFinite(index) && (nearest === null || Math.abs(index - pageIndex) < Math.abs(nearest.index - pageIndex))) {
                nearest = { index, top: rect.top, height: rect.height };
            }
        }

        const heightOf = index => (Number(layoutPages[index]?.height) || Number(layoutPages[0]?.height) || 1123) * scale;
        if (nearest === null || layoutPages.length === 0) {
            return null;
        }

        let top = nearest.top;
        if (pageIndex > nearest.index) {
            for (let index = nearest.index; index < pageIndex; index += 1) {
                top += (index === nearest.index ? nearest.height : heightOf(index)) + gap;
            }
        } else {
            for (let index = nearest.index - 1; index >= pageIndex; index -= 1) {
                top -= heightOf(index) + gap;
            }
        }

        return { top, height: heightOf(pageIndex), exact: false };
    }

    // Scrolls so that the anchored page fraction sits at the top of the view again. Returns null when the page cannot be placed at all,
    // otherwise whether the position was exact (the page is mounted) or only estimated.
    restoreReadingAnchor(anchor, scroller) {
        const box = this.pageClientBox(anchor.pageIndex);
        if (!box) {
            return null;
        }

        const delta = box.top + anchor.fraction * box.height - (Number(anchor.leadPx) || 0) - scrollerViewTop(scroller, this.host);
        if (Math.abs(delta) >= 1) {
            scroller.element.scrollTop = (Number(scroller.element.scrollTop) || 0) + delta;
        }

        return box.exact;
    }

    // The element that scrolls the document vertically: the marked document region of a bounded frame, the nearest overflowing ancestor, or the page.
    resolveReadingScroller() {
        return resolveVerticalScroller(this.host);
    }

    // The frame around the document changes (fullscreen, a new Height): the scroller may be another box and its scroll position is gone. The host asks
    // for the reader's place BEFORE the change and restores it after the render - one shot, kept as page + fraction like the fit does.
    captureReadingPosition() {
        this.pendingReadingAnchor = this.mounted ? this.captureReadingAnchor(this.resolveReadingScroller()) : null;
        return this.pendingReadingAnchor !== null;
    }

    restoreReadingPosition() {
        const anchor = this.pendingReadingAnchor || null;
        this.pendingReadingAnchor = null;
        if (!anchor || !this.mounted) {
            return false;
        }

        const view = this.document?.defaultView || globalThis;
        const frame = view.requestAnimationFrame?.bind(view) || globalThis.requestAnimationFrame;
        const apply = framesLeft => {
            if (!this.mounted) {
                return;
            }

            // the scroller is resolved again every frame: the marker moves with the frame
            const scroller = this.resolveReadingScroller();
            if (scroller) {
                this.restoreReadingAnchor(anchor, scroller);
                this.handleScroll();
            }

            if (framesLeft > 0 && typeof frame === 'function') {
                frame(() => apply(framesLeft - 1));
            }
        };
        apply(0);
        if (typeof frame === 'function') {
            frame(() => apply(READING_ANCHOR_SETTLE_FRAMES + 3));
        }

        return true;
    }

    // The auto-fit family of commands (and the explicit fit) change the scale: the reader stays at the same place of the document instead of
    // at the same pixel offset. The scale changes the page size but not the layout, so "page + fraction" is exact; a document that cannot
    // be measured (no mounted page) keeps the proportional scroll offset.
    execZoomKeepingReadingPosition(commandId, argument) {
        const scroller = this.resolveReadingScroller();
        const anchor = this.captureReadingAnchor(scroller);
        const fallbackScrollTop = Number(scroller?.element?.scrollTop) || 0;
        const before = this.commandRuntime.getViewState().zoom || {};
        const result = this.execCommandCore(commandId, argument);
        const after = this.commandRuntime.getViewState().zoom || {};
        const beforeScale = Number(before.scale) || 1;
        const afterScale = Number(after.scale) || 1;
        if (!scroller || Math.abs(afterScale - beforeScale) <= 0.0001) {
            return result;
        }

        const normalizedCommand = String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        if (normalizedCommand === 'fittextcolumn') {
            this.cropToTextColumn(scroller, afterScale);
        } else if (scroller.element.scrollLeft > 0 && !scroller.isDocument) {
            scroller.element.scrollLeft = 0;
        }

        if (anchor && this.restoreReadingAnchor(anchor, scroller) !== null) {
            this.handleScroll();
            this.settleReadingAnchor(anchor, scroller, READING_ANCHOR_SETTLE_FRAMES);
        } else {
            scroller.element.scrollTop = fallbackScrollTop * (afterScale / beforeScale);
            this.handleScroll();
        }

        return result;
    }

    // Phase 19 (fit text column): the page is wider than the column by its margins - the left margin is scrolled out of view so the text fills the column.
    // The page is measured where it stands (its left edge inside the scrolled content), never assumed.
    cropToTextColumn(scroller, scale) {
        // The HORIZONTAL viewport (the clipping ancestor the fit measures) - not the vertical reading scroller, which is the window in a flowing editor.
        const element = resolveScrollViewportElement(this.host);
        const apply = () => {
            const pageElement = this.canvasStack.pages.get('0')?.pageElement;
            if (!this.mounted || !element || !pageElement?.getBoundingClientRect || !element.getBoundingClientRect) {
                return;
            }

            const marginLeft = Number(this.lastLayout?.pages?.[0]?.body?.x || 0) || 0;
            const pageLeft = pageElement.getBoundingClientRect().left - element.getBoundingClientRect().left + (Number(element.scrollLeft) || 0);
            // A small gutter keeps the first letters off the glass edge.
            element.scrollLeft = computeTextColumnScrollLeft({ pageLeft, marginLeft, scale, gutter: 8 });
        };
        apply();
        // The scaled page settles over the next frame (the column gets its scrollable width): measure again.
        const view = this.document?.defaultView || globalThis;
        view.requestAnimationFrame?.(() => apply());
    }

    settleReadingAnchor(anchor, scroller, framesLeft) {
        const view = this.document?.defaultView || globalThis;
        const frame = view.requestAnimationFrame?.bind(view) || globalThis.requestAnimationFrame;
        if (framesLeft <= 0 || typeof frame !== 'function') {
            return;
        }

        frame(() => {
            if (!this.mounted) {
                return;
            }

            this.restoreReadingAnchor(anchor, scroller);
            this.settleReadingAnchor(anchor, scroller, framesLeft - 1);
        });
    }

    render(renderOptions = {}) {
        if (!this.mounted) {
            this.mount();
        }

        const startedAt = now();
        const model = this.modelStore.getModel();
        this.recalcInfo.updateBlockOrder(model);
        const viewport = this.readViewport();
        const recalcOptions = this.recalcInfo.immediateRenderOptions(renderOptions);
        const layout = this.layoutService.layout(model, viewport);
        const viewState = this.commandRuntime.getViewState();
        // Phase 31: the screen layout of a phone's reading reflow (null for the paged page).
        const reflow = this.reflowRenderOptions(viewState);
        const reflowSignature = reflow?.signature || '';
        // Perf plan N11: progressive first layout. While the initial layout is incomplete, renders
        // run with a page budget (mount = viewport + buffer; idle continuations extend in ~10-page
        // chunks). An edit during the progressive phase re-runs a budgeted layout for the new model
        // reference — the incremental layout cache keeps the already-laid prefix cheap. A render with
        // fullLayout:true (or an active print preview, which needs every page) completes the layout
        // synchronously, reusing the resume token when the model is unchanged.
        const progressiveEnabled = this.engineOptions.progressiveFirstLayout === true;
        let layoutBudget = null;
        let layoutResume = null;
        if (progressiveEnabled && this.progressiveLayout.complete !== true) {
            const resumeMatches = this.progressiveLayout.resume !== null
                && this.progressiveLayout.model === model
                && (this.progressiveLayout.reflowSignature || '') === reflowSignature;
            if (resumeMatches) {
                layoutResume = this.progressiveLayout.resume;
            }

            if (renderOptions.fullLayout !== true && viewState.printPreview?.active !== true) {
                const targetPages = Math.max(0, Number(renderOptions.progressiveTargetPages) || 0);
                // Fáze 20 (code review): an EDIT swaps the model reference mid-progressive-layout
                // (resume token no longer matches). The re-layout budget must never fall below the
                // pages already laid nor below the current scroll viewport — otherwise typing on
                // page 30 collapsed the laid range back to the ≤8-page mount clamp, clipping the
                // scroll range and hiding the caret page until idle chunks caught up.
                const basePages = resumeMatches
                    ? (this.progressiveLayout.laidPages || 0) + PROGRESSIVE_LAYOUT_CHUNK_PAGES
                    : Math.max(
                        this.initialLayoutPageBudget(viewport),
                        this.progressivePagesForViewport(),
                        this.progressiveLayout.laidPages || 0);
                layoutBudget = { maxPages: Math.max(basePages, targetPages) };
            }
        }
        const render = this.canvasStack.render(layout, model, {
            contentControlRenderMode: this.engineOptions.contentControlRenderMode,
            signingRoles: this.engineOptions.signingRoles,
            ...renderOptions,
            ...recalcOptions,
            viewState,
            viewport,
            layoutBudget,
            layoutResume,
            reflow,
            // A phone's fitted page does not draw the body outline, the margin guide and the empty header / footer outlines (they are noise at 0.4).
            hidePageGuides: this.host?.closest?.('[data-layout]')?.getAttribute?.('data-layout') === 'mobile',
        });
        if (progressiveEnabled) {
            const layoutState = this.canvasStack.getLayoutState();
            this.progressiveLayout = {
                complete: layoutState.complete,
                model,
                resume: layoutState.resume,
                laidPages: layoutState.laidPages,
                reflowSignature,
            };
            if (!layoutState.complete) {
                this.scheduleProgressiveLayoutContinuation();
            }
        }
        if (reflow === null && render.layoutComplete !== false && Number(render.pageCount) > 0) {
            this.lastPagedPageCount = Number(render.pageCount);
        }
        this.selectionController.update(render.selectionLayout, model);
        // The note references of the accessibility mirror carry the shortcut hint only while the reading reflow is on (it is a no-op when nothing changed).
        this.accessibilityMirror.setReflow(this.isReflowActive());
        // Proofing analysis and the accessibility DOM mirror are O(document). Re-position the existing
        // squiggles against the new text (cheap, last analysis) here; the expensive re-analysis and
        // mirror rebuild are deferred to a debounced idle pass so typing stays fast (Phase 6).
        this.proofingOverlay.update(this.proofingService.snapshot(), render);
        this.searchOverlay.update(this.commandRuntime.getSearchState(), render);
        this.restrictedEditing.update(model);
        this.updateAnnotationOverlays(model, render);
        this.presenceOverlay.update(this.operationLog.cursors(), render, model);
        this.rulerOverlay.update(layout, model, {
            ...viewState,
            selection: this.selectionController.getSelection(),
        });
        this.alignRuler();
        // The ruler measures the A4 page; the galley has no margins to drag (and a phone has no ruler at all): it gives way while the reflow is on.
        if (this.rulerOverlay.root?.style) {
            this.rulerOverlay.root.style.display = reflow !== null ? 'none' : '';
        }
        // The galley is edge to edge: the stage (this mount) pads nothing on the sides while the reflow is on (getFitPaddingInline measures 0 then); inline, so no stylesheet order can undo it.
        if (this.host?.style) {
            this.host.style.paddingInline = reflow !== null ? '0px' : '';
        }
        syncBlockVisualization(this.canvasStack, render.selectionLayout, model, viewState);
        this.lastLayout = layout;
        this.lastRender = render;
        this.refreshModelAnalysis(model, render);
        // N6.3: the snapshot double-filters every display command — testing/preview contract only.
        // Computed eagerly when the preview is actually showing or on a settled (non-deferred)
        // render; the deferred input render marks it stale and getPrintPreviewSnapshot() rebuilds
        // on demand.
        if (viewState.printPreview?.active === true || renderOptions.deferPaintDiagnostics !== true) {
            this.lastPrintPreview = createPrintPreviewSnapshot(model, layout, render, viewState);
            this.printPreviewStale = false;
        } else {
            this.printPreviewStale = true;
        }
        this.host.setAttribute?.('data-canvas-engine-ready', 'true');
        // Keep the track-changes DOM contract honest from the very first render — hosts that force
        // tracked editing (SuggestOnly role) set it via mount options, not via the runtime toggle.
        this.canvasStack.root?.setAttribute?.('data-canvas-track-changes-enabled', String(this.trackChangesEnabled));
        this.publishPerformanceDiagnostics(this.performanceMetrics.recordRender(now() - startedAt, render), render);
        this.notifyRenderListeners();
        // The formatting diagnostics run the FULL command-state query (whole-document walks) and
        // write ~50 root attributes — diagnostics only, no runtime consumer. The per-keystroke input
        // render defers them; the debounced reconciliation render publishes the settled state.
        if (renderOptions.deferFormattingDiagnostics !== true) {
            this.publishFormattingDiagnostics();
        }

        return {
            ok: true,
            layout,
            render,
            architecture: this.getArchitecture(),
        };
    }

    // Fáze 16: subscribes to the end of every full render (the listener must stay O(1): it only flags a debounced reconcile). Returns the unsubscribe.
    addRenderListener(listener) {
        if (typeof listener !== 'function') {
            return () => {};
        }

        this.renderListeners.add(listener);
        return () => this.renderListeners.delete(listener);
    }

    notifyRenderListeners() {
        for (const listener of Array.from(this.renderListeners)) {
            try {
                listener();
            } catch {
                // A thumbnail listener must never break the editor's own render.
            }
        }
    }

    // Perf plan N6.2: rebuilding the comment/revision marker DOM is O(display list) + a
    // replaceChildren per render. When the document has NO annotations of a kind and none were
    // rendered before (the typical typing document), the update is a guaranteed no-op — skip it.
    // Any present annotation keeps the per-render update: marker geometry moves with the layout.
    updateAnnotationOverlays(model, render) {
        const comments = Array.isArray(model?.comments) ? model.comments : [];
        const commentSignature = `${comments.length}|${this.selectedCommentId || ''}`;
        if (comments.length > 0 || this.lastCommentOverlaySignature !== commentSignature) {
            this.commentOverlay.update(model, render, { selectedCommentId: this.selectedCommentId || '' });
            this.lastCommentOverlaySignature = commentSignature;
        }

        const revisions = Array.isArray(model?.revisions) ? model.revisions : [];
        const revisionSignature = `${revisions.length}|${this.selectedRevisionId || ''}|${this.reviewDisplayMode || ''}`;
        if (revisions.length > 0 || this.lastRevisionOverlaySignature !== revisionSignature) {
            this.revisionOverlay.update(model, render, {
                selectedRevisionId: this.selectedRevisionId || '',
                reviewMode: this.reviewDisplayMode,
            });
            this.lastRevisionOverlaySignature = revisionSignature;
        }
    }

    // Refreshes the O(document) proofing analysis + accessibility mirror without blocking typing:
    // the first analysis (and any model replacement, e.g. import/load) runs immediately; incremental
    // edits are coalesced into a single debounced pass that fires once typing pauses.
    refreshModelAnalysis(model, render) {
        const version = this.modelStore.getVersion();
        if (version === this.lastAnalyzedModelVersion && !this.forceImmediateAnalysis) {
            return;
        }

        if (this.forceImmediateAnalysis || this.lastAnalyzedModelVersion === undefined) {
            this.forceImmediateAnalysis = false;
            this.clearModelAnalysisTimer();
            this.runModelAnalysis(model, render);
            return;
        }

        this.scheduleModelAnalysis();
    }

    runModelAnalysis(model = this.modelStore.getModel(), render = this.lastRender) {
        const proofing = this.proofingService.analyze(model, render);
        this.proofingOverlay.update(proofing, render);
        this.accessibilityMirror.update(model);
        this.lastAnalyzedModelVersion = this.modelStore.getVersion();
    }

    scheduleModelAnalysis() {
        this.clearModelAnalysisTimer();
        const view = this.document?.defaultView || globalThis.window || globalThis;
        const run = () => {
            this.modelAnalysisTimer = 0;
            if (this.mounted) {
                this.runModelAnalysis();
            }
        };
        this.modelAnalysisTimer = view.setTimeout ? view.setTimeout(run, 180) : setTimeout(run, 180);
    }

    clearModelAnalysisTimer() {
        if (!this.modelAnalysisTimer) {
            return;
        }

        const view = this.document?.defaultView || globalThis.window || globalThis;
        if (view.clearTimeout) {
            view.clearTimeout(this.modelAnalysisTimer);
        } else {
            clearTimeout(this.modelAnalysisTimer);
        }

        this.modelAnalysisTimer = 0;
    }

    // Paint-only re-render for scroll/zoom: the model and layout are unchanged, so we reuse the
    // cached display list (no document re-layout) and only re-position the viewport-dependent
    // surfaces. The expensive model-only passes — proofing analysis, the accessibility DOM mirror,
    // restricted-editing and ruler — are deliberately skipped because their inputs did not change.
    repaint(repaintOptions = {}) {
        if (!this.mounted) {
            return null;
        }

        const model = this.modelStore.getModel();
        const viewState = this.commandRuntime.getViewState();
        const viewport = this.readViewport();
        const render = this.canvasStack.repaint({ viewState, viewport, ...repaintOptions });
        if (!render) {
            // No cached plan yet (first frame): fall back to a full recalc.
            return this.render({ forceRepaint: false });
        }

        this.selectionController.update(render.selectionLayout, model);
        // The note references of the accessibility mirror carry the shortcut hint only while the reading reflow is on (it is a no-op when nothing changed).
        this.accessibilityMirror.setReflow(this.isReflowActive());
        this.proofingOverlay.update(this.proofingService.snapshot(), render);
        this.searchOverlay.update(this.commandRuntime.getSearchState(), render);
        this.updateAnnotationOverlays(model, render);
        this.presenceOverlay.update(this.operationLog.cursors(), render, model);
        syncBlockVisualization(this.canvasStack, render.selectionLayout, model, viewState);
        this.lastRender = render;
        this.publishPerformanceDiagnostics(this.performanceMetrics.snapshot(), render);

        return {
            ok: true,
            layout: this.lastLayout,
            render,
            architecture: this.getArchitecture(),
        };
    }

    setModel(model) {
        this.modelStore.setModel(model);
        // A full model replacement (import / document load) should refresh proofing + a11y immediately,
        // not on the typing debounce.
        this.forceImmediateAnalysis = true;
        // Perf plan N11: a wholesale model replacement restarts the progressive first layout.
        this.progressiveLayout = { complete: false, model: null, resume: null, laidPages: 0 };
        return this;
    }

    // Caret race fix (root-caused in Phase 7): a click landing right after a replaceModel push
    // used to hit-test against a freshly reset (partial) progressive layout and resolve to offset
    // 0 in the hit block. The selection controller calls this seam on pointer-down so the layout
    // is synchronously completed BEFORE the hit-test — the same pattern getPrintPreviewSnapshot
    // uses for full-document reads.
    ensurePointerHitLayout() {
        if (this.engineOptions.progressiveFirstLayout === true && this.progressiveLayout.complete !== true) {
            this.render({ fullLayout: true });
        }
    }

    applyEditability(options = {}) {
        if (options.readOnly !== undefined || options.canEdit !== undefined) {
            const input = this.inputBridge?.input;
            if (input) {
                input.readOnly = options.readOnly === true || options.canEdit === false;
            }
        }
    }

    updateOptions(options = {}) {
        this.engineOptions = {
            ...this.engineOptions,
            contentControlRenderMode: options.contentControlRenderMode || this.engineOptions.contentControlRenderMode,
            signingRoles: Array.isArray(options.signingRoles) ? options.signingRoles : this.engineOptions.signingRoles,
        };
        this.applyEditability(options);
        const autoFitRequested = options.autoFit !== undefined && options.autoFit !== null
            ? normalizeAutoFitMode(options.autoFit)
            : null;
        if (autoFitRequested !== null && autoFitRequested !== this.autoFitMode) {
            this.setAutoFitMode(autoFitRequested);
        }
        // Async proofing providers (ITempoProofingProvider) push refreshed word lists through this
        // path long after mount — swap the proofing config and re-analyze immediately instead of
        // waiting for the next typing debounce.
        if (options.proofing && typeof options.proofing === 'object') {
            this.proofingService.setOptions(options.proofing);
            this.forceImmediateAnalysis = true;
        }
        return this.render({ forceRepaint: true, structural: true });
    }

    setViewport(viewport) {
        this.viewport = viewport || null;
        return this;
    }

    focusInput() {
        this.inputBridge.focus();
        return true;
    }

    // O(1) accessors for the interop boundary (Phase N2): reading the model or the selection must not
    // assemble the full snapshot — getSnapshot() runs queryCommandState() whose outline/bookmark walk
    // is O(document), which made every settled-typing model pull pay a document-sized cost.
    getModel() {
        return this.modelStore.getModel();
    }

    getSelectionState() {
        return this.selectionController.getState();
    }

    // On-demand print-preview snapshot (N6.3): rebuilt lazily when a deferred input render marked
    // the cached one stale.
    getPrintPreviewSnapshot(options = {}) {
        // Perf plan N11: the print preview needs every page — finish a still-progressive layout
        // synchronously (the resume token continues where the last idle chunk stopped). The generic
        // getSnapshot() embed passes allowPartial:true so routine host state reads right after mount
        // do NOT force the full layout — the idle continuations keep chunking instead.
        if (options.allowPartial !== true
            && this.engineOptions.progressiveFirstLayout === true
            && this.progressiveLayout.complete !== true) {
            this.render({ fullLayout: true });
        }

        if (this.printPreviewStale === true || !this.lastPrintPreview) {
            this.lastPrintPreview = createPrintPreviewSnapshot(
                this.modelStore.getModel(), this.lastLayout, this.lastRender, this.commandRuntime.getViewState());
            this.printPreviewStale = false;
        }

        return this.lastPrintPreview;
    }

    getSnapshot() {
        return {
            mounted: this.mounted,
            model: this.modelStore.getModel(),
            modelVersion: this.modelStore.getVersion(),
            layout: this.lastLayout,
            render: this.lastRender,
            selection: this.selectionController.getState(),
            input: this.inputController.getState(),
            clipboard: this.clipboardController.getState(),
            proofing: this.proofingService.snapshot(),
            proofingOverlay: this.proofingOverlay.snapshot(),
            comments: this.commentOverlay.snapshot(),
            revisions: this.revisionOverlay.snapshot(),
            restrictedEditing: this.restrictedEditing.snapshot(),
            collaboration: this.operationLog.snapshot(),
            presence: this.presenceOverlay.snapshot(),
            search: this.commandRuntime.getSearchState(),
            searchOverlay: this.searchOverlay.snapshot(),
            printPreview: this.getPrintPreviewSnapshot({ allowPartial: true }),
            printDialog: this.lastPrintDialog,
            shortcuts: this.shortcutManager.snapshot(),
            formatting: this.commandRuntime.queryCommandState(),
            history: this.history.snapshot(),
            performance: this.performanceMetrics.snapshot(),
            recalc: this.recalcInfo.snapshot(),
            architecture: this.getArchitecture(),
        };
    }

    getArchitecture() {
        return {
            name: 'CanvasDocumentEngine',
            pageSurfaceStrategy: this.layoutService.pageSurfaceStrategy,
            modelAuthority: 'model-store',
            layoutPipeline: ['model-store', 'layout-service', 'display-list', 'canvas-renderer'],
            layerKinds: CANVAS_LAYER_KINDS.slice(),
            accessibilityMirror: 'semantic-dom-mirror',
            liveRegion: 'localized-status-region',
            inputBridge: 'hidden-textarea-beforeinput',
            inputRuntime: 'canvas-input-controller',
            clipboardRuntime: 'canvas-clipboard-controller',
            proofingRuntime: 'canvas-proofing-service',
            proofingOverlay: 'diagnostics-canvas-squiggle-overlay',
            searchRuntime: 'canvas-search-outline-toc-runtime',
            searchOverlay: 'dom-search-highlight-overlay',
            commentOverlay: 'dom-comment-highlight-overlay',
            revisionRuntime: 'canvas-track-changes-review-runtime',
            revisionOverlay: 'dom-revision-highlight-overlay',
            restrictedEditing: 'canvas-protected-region-gate',
            pageVirtualization: 'visible-pages-with-buffer',
            tileCache: 'per-page-content-signature-cache',
            recalcInfo: 'dirty-block-incremental-reconciliation',
            performanceMetrics: 'first-paint-typing-scroll-samples',
            collaborationRuntime: 'serializable-operation-log',
            collaborationMerge: 'deterministic-operation-transform',
            presenceOverlay: 'dom-caret-presence-overlay',
            selectionRuntime: 'canvas-selection-controller',
            shortcutRuntime: 'canvas-shortcut-manager',
            commandPipeline: 'canvas-command-runtime',
            history: 'transaction-history-controller',
            interop: 'marshalable-engine-bridge',
        };
    }

    // The palette watches the theme attributes of the root and of its ancestors as they were at the mount. A host that moves the editor under another
    // parent (another theme root) tells the engine: the palette is resolved again and the canvas painters follow.
    refreshTheme() {
        return this.canvasPalette.refresh();
    }

    // The ruler sits in a slot OUTSIDE the host (so it can stick), where nothing ties it to the horizontal position of the page: the column resizing and the
    // host scrolling sideways (a flowing editor with a page wider than its column) move the page, and the ruler re-aligns to it by measurement. The tracking
    // (render/ruler-tracking.mjs) batches a scroll into one animation frame, reads before it writes and publishes the ruler's height only from its ResizeObserver.
    attachRulerTracking() {
        if (this.rulerHost === this.host || this.rulerTracking) {
            return;
        }

        this.rulerTracking = createRulerTracking({
            view: this.document?.defaultView || globalThis,
            scroller: resolveScrollViewportElement(this.host),
            root: this.rulerOverlay.root,
            observe: [this.host, this.rulerOverlay.root],
            getPage: () => {
                const pages = this.canvasStack.pages;
                return (pages.get('0') || pages.values().next().value)?.pageElement;
            },
            getEngineRoot: () => this.canvasStack.root,
        });
    }

    detachRulerTracking() {
        const tracking = this.rulerTracking;
        this.rulerTracking = null;
        tracking?.dispose();
    }

    alignRuler() {
        this.rulerTracking?.alignNow();
    }

    destroy() {
        this.clipboardController.destroy();
        this.shortcutManager.destroy();
        this.canvasStack.root?.removeEventListener?.('contextmenu', this.contextMenuHandler);
        this.canvasStack.root?.removeEventListener?.('click', this.clickHandler);
        this.canvasStack.root?.removeEventListener?.('wheel', this.wheelHandler);
        this.host?.removeEventListener?.('scroll', this.scrollHandler);
        this.document?.defaultView?.removeEventListener?.('scroll', this.scrollHandler);
        this.document?.defaultView?.removeEventListener?.('scroll', this.boundedScrollHandler, { capture: true });
        this.pendingInputRender = null;
        this.inputRenderScheduled = false;
        this.clearIdleReconciliationTimer();
        this.clearModelAnalysisTimer();
        this.clearTextInputSideEffectsTimer();
        this.flushPendingTextInputSideEffects();
        this.searchOverlay.destroy();
        this.commentOverlay.destroy();
        this.revisionOverlay.destroy();
        this.presenceOverlay.destroy();
        this.proofingOverlay.destroy();
        this.inputController.destroy();
        this.focusModality?.destroy();
        this.focusModality = null;
        this.inputBridge.destroy();
        this.selectionController.destroy();
        this.detachRulerTracking();
        this.canvasPalette.dispose();
        this.rulerOverlay.destroy();
        this.autoFitObserver?.destroy?.();
        this.autoFitObserver = null;
        this.clearReflowTimer();
        this.detachTouchPinch();
        this.objectCardObserver?.disconnect?.();
        this.objectCardObserver = null;
        this.inspectorParentObserver?.disconnect?.();
        this.inspectorParentObserver = null;
        this.inspectorSheetObserver?.disconnect?.();
        this.inspectorSheetObserver = null;
        if (this.inspectorRegion && this.onInspectorTransitionEnd) {
            this.inspectorRegion.removeEventListener?.('transitionend', this.onInspectorTransitionEnd);
        }
        this.inspectorRegion = null;
        this.onInspectorTransitionEnd = null;
        this.renderListeners?.clear();
        this.canvasStack.destroy();
        if (this.accessibilityMirror.root.parentNode) {
            this.accessibilityMirror.root.parentNode.removeChild(this.accessibilityMirror.root);
        }
        if (this.liveRegion.root.parentNode) {
            this.liveRegion.root.parentNode.removeChild(this.liveRegion.root);
        }
        this.host.removeAttribute?.('data-canvas-engine-ready');
        this.mounted = false;
    }

    commitInputChange(change) {
        const startedAt = now();
        const modelSetStartedAt = now();
        this.modelStore.setModel(change.model, { normalize: false });
        const modelSetMs = now() - modelSetStartedAt;
        const sideEffectsStartedAt = now();
        this.queueTextInputSideEffects(change);
        const sideEffectsMs = now() - sideEffectsStartedAt;
        const recalcStartedAt = now();
        this.recalcInfo.markDirty(change.result?.dirtyBlockIds || change.input?.dirtyBlockIds || [], {
            structural: change.result?.insertedBlockId != null || (change.result?.removedBlockIds || []).length > 0,
        });
        const recalcMs = now() - recalcStartedAt;
        const selectionStartedAt = now();
        if (change.selection) {
            this.selectionController.setSelection(change.selection, { render: false });
        }
        const selectionMs = now() - selectionStartedAt;

        const renderOptions = {
            dirtyBlockIds: change.result?.dirtyBlockIds || change.input?.dirtyBlockIds || [],
            structural: change.result?.insertedBlockId != null || (change.result?.removedBlockIds || []).length > 0,
        };
        const inputLatencyMs = now() - startedAt;
        this.performanceMetrics.recordTypingLatency(inputLatencyMs);
        this.publishPerformanceDiagnostics(this.performanceMetrics.snapshot(), this.lastRender);
        const root = this.canvasStack.root;
        root?.setAttribute?.('data-canvas-input-model-set-ms', String(roundMetric(modelSetMs)));
        root?.setAttribute?.('data-canvas-input-side-effects-ms', String(roundMetric(sideEffectsMs)));
        root?.setAttribute?.('data-canvas-input-recalc-ms', String(roundMetric(recalcMs)));
        root?.setAttribute?.('data-canvas-input-selection-ms', String(roundMetric(selectionMs)));
        root?.setAttribute?.('data-canvas-input-hot-path-ms', String(roundMetric(inputLatencyMs)));
        const render = this.scheduleInputRender(renderOptions);
        this.notifyExternalModelChanged(change);
        return render;
    }

    queueTextInputSideEffects(change) {
        if (change?.input?.compositionPreview === true || change?.result?.changed === false) {
            return;
        }

        const dirtyBlockIds = new Set(this.pendingTextInputSideEffects?.result?.dirtyBlockIds || []);
        for (const id of change.result?.dirtyBlockIds || change.input?.dirtyBlockIds || []) {
            dirtyBlockIds.add(String(id || ''));
        }

        const before = change.result?.autoCorrect === true || change.result?.autoformat === true
            ? change.before
            : this.pendingTextInputSideEffects?.before || change.before;

        this.pendingTextInputSideEffects = {
            ...change,
            before,
            after: {
                model: change.model,
                selection: change.selection,
                formatState: change.formatState || null,
                paragraphState: change.paragraphState || null,
            },
            model: change.model,
            selection: change.selection,
            result: {
                ...(change.result || {}),
                dirtyBlockIds: Array.from(dirtyBlockIds).filter(Boolean),
            },
            input: {
                ...(change.input || {}),
                dirtyBlockIds: Array.from(dirtyBlockIds).filter(Boolean),
            },
        };

        this.scheduleTextInputSideEffectsFlush();
    }

    scheduleTextInputSideEffectsFlush() {
        this.clearTextInputSideEffectsTimer();
        const view = this.document?.defaultView || globalThis.window || globalThis;
        this.textInputSideEffectsTimer = view.setTimeout
            ? view.setTimeout(() => this.flushPendingTextInputSideEffects(), 180)
            : setTimeout(() => this.flushPendingTextInputSideEffects(), 180);
    }

    clearTextInputSideEffectsTimer() {
        if (!this.textInputSideEffectsTimer) {
            return;
        }

        const view = this.document?.defaultView || globalThis.window || globalThis;
        if (view.clearTimeout) {
            view.clearTimeout(this.textInputSideEffectsTimer);
        } else {
            clearTimeout(this.textInputSideEffectsTimer);
        }

        this.textInputSideEffectsTimer = 0;
    }

    flushPendingTextInputSideEffects() {
        this.clearTextInputSideEffectsTimer();
        const pending = this.pendingTextInputSideEffects;
        this.pendingTextInputSideEffects = null;
        if (!pending) {
            return null;
        }
        if (!pending.before?.model || !pending.after?.model) {
            return null;
        }

        this.history.recordTextInput?.(pending);
        return this.recordLocalCollaborationChange(pending.before?.model, pending.after?.model, pending);
    }

    scheduleInputRender(renderOptions) {
        const dirtyBlockIds = new Set(this.pendingInputRender?.dirtyBlockIds || []);
        for (const id of renderOptions?.dirtyBlockIds || []) {
            dirtyBlockIds.add(id);
        }

        this.pendingInputRender = {
            dirtyBlockIds: Array.from(dirtyBlockIds),
            structural: this.pendingInputRender?.structural === true || renderOptions?.structural === true,
        };

        if (this.inputRenderScheduled) {
            return {
                ok: true,
                scheduled: true,
                coalesced: true,
                pending: { ...this.pendingInputRender },
            };
        }

        this.inputRenderScheduled = true;
        scheduleFrame(this.document, () => {
            this.inputRenderScheduled = false;
            const pending = this.pendingInputRender;
            this.pendingInputRender = null;
            if (!this.mounted || !pending) {
                return;
            }

            const result = this.render({
                ...pending,
                deferTextRectMetadata: true,
                deferFormattingDiagnostics: true,
                // N6: page/root diagnostic attributes and the print-preview snapshot are testing
                // contract only — the idle reconciliation render publishes the settled values.
                deferPaintDiagnostics: true,
            });
            this.publishInputRenderDiagnostics(result?.render);
            this.scheduleIdleReconciliation();
        });

        return {
            ok: true,
            scheduled: true,
            coalesced: false,
            pending: { ...this.pendingInputRender },
        };
    }

    // Debounce the idle reconciliation render to the typing pause. Each input render already runs a
    // full layout plus a per-page tile-signature check, so cross-block shifts repaint immediately;
    // running the reconciliation render after every keystroke just doubled the layout work between
    // keys. One pass once typing settles clears the accumulated dirty-block bookkeeping.
    scheduleIdleReconciliation() {
        const view = this.document?.defaultView || globalThis.window || globalThis;
        const clear = view.clearTimeout || clearTimeout;
        const set = view.setTimeout || setTimeout;
        if (this.idleReconcileTimer) {
            clear(this.idleReconcileTimer);
        }

        this.idleReconcileTimer = set(() => {
            this.idleReconcileTimer = 0;
            if (!this.mounted) {
                return;
            }

            this.recalcInfo.queueIdleReconciliation(() => this.render({ forceRepaint: false }));
        }, 180);
    }

    // Perf plan N11.2: the first-render page budget — enough pages to cover the viewport (plus one
    // page of buffer), clamped so the mount stays fast even on huge viewports and small pages.
    initialLayoutPageBudget(viewport) {
        const approxPageHeight = 900;
        const viewportBottom = (Math.max(0, Number(viewport?.scrollTop) || 0)) + (Math.max(0, Number(viewport?.height) || 0));
        const pagesForViewport = Math.ceil(viewportBottom / approxPageHeight);
        return Math.min(8, Math.max(2, pagesForViewport + 1));
    }

    // Perf plan N11.3: pages needed so the laid-out range covers the current scroll viewport (used
    // by the scroll handler to synchronously extend a still-progressive layout).
    progressivePagesForViewport() {
        const viewport = this.readViewport();
        const pages = this.lastRender?.displayList?.pages || [];
        const zoom = Number(this.lastRender?.view?.zoomScale || 1) || 1;
        const pageHeight = ((Number(pages[0]?.height) || 900) * zoom) + 24;
        const viewportBottom = (Math.max(0, Number(viewport?.scrollTop) || 0)) + (Math.max(0, Number(viewport?.height) || 0));
        return Math.max(1, Math.ceil(viewportBottom / Math.max(1, pageHeight)) + 1);
    }

    // Perf plan N11.2: single-flight idle continuation of the progressive first layout. Each firing
    // extends the laid range by ~PROGRESSIVE_LAYOUT_CHUNK_PAGES pages until the layout completes.
    scheduleProgressiveLayoutContinuation() {
        if (this.progressiveContinuationQueued || !this.mounted) {
            return;
        }

        this.progressiveContinuationQueued = true;
        const schedule = this.scheduleProgressiveIdle || (callback => {
            const view = this.document?.defaultView || globalThis.window || globalThis;
            if (typeof view.requestIdleCallback === 'function') {
                view.requestIdleCallback(callback, { timeout: 250 });
            } else {
                (view.setTimeout || setTimeout)(callback, 16);
            }
        });
        schedule(() => {
            this.progressiveContinuationQueued = false;
            if (!this.mounted || this.progressiveLayout.complete === true) {
                return;
            }

            this.render({ progressiveContinue: true });
        });
    }

    clearIdleReconciliationTimer() {
        if (!this.idleReconcileTimer) {
            return;
        }

        const view = this.document?.defaultView || globalThis.window || globalThis;
        if (view.clearTimeout) {
            view.clearTimeout(this.idleReconcileTimer);
        } else {
            clearTimeout(this.idleReconcileTimer);
        }

        this.idleReconcileTimer = 0;
    }

    publishInputDiagnostics(input) {
        const root = this.canvasStack.root;
        root?.setAttribute?.('data-canvas-input-revision', String(input.revision || 0));
        root?.setAttribute?.('data-canvas-input-operation', String(input.operation || ''));
        root?.setAttribute?.('data-canvas-input-source', String(input.source || ''));
        root?.setAttribute?.('data-canvas-input-render-duration-ms', String(Math.round((Number(input.durationMs) || 0) * 100) / 100));
        root?.setAttribute?.('data-canvas-input-dirty-block-ids', (input.dirtyBlockIds || []).join(','));
        root?.setAttribute?.('data-canvas-input-composition-preview', String(input.compositionPreview === true));
        const incremental = this.lastRender?.incremental || {};
        root?.setAttribute?.('data-canvas-input-incremental-repaint', String(incremental.enabled === true));
        root?.setAttribute?.('data-canvas-input-repaint-page-indexes', Array.isArray(incremental.repaintPageIndexes) ? incremental.repaintPageIndexes.join(',') : '');
        this.liveRegion.announceSelection(this.selectionController.getSelection());
    }

    publishInputRenderDiagnostics(render) {
        const root = this.canvasStack.root;
        const incremental = render?.incremental || {};
        root?.setAttribute?.('data-canvas-input-incremental-repaint', String(incremental.enabled === true));
        root?.setAttribute?.('data-canvas-input-repaint-page-indexes', Array.isArray(incremental.repaintPageIndexes) ? incremental.repaintPageIndexes.join(',') : '');
    }

    commitCommandChange(change) {
        const viewOnlyChange = change?.result?.viewChanged === true || change?.result?.printRequested === true;
        const structuralChange = (change.result?.insertedBlockIds || []).length > 0
            || (change.result?.removedBlockIds || []).length > 0
            || (change.result?.insertedRunIds || []).length > 0
            || (change.result?.removedRunIds || []).length > 0;
        const beforeModel = this.modelStore.getModel();
        if (!viewOnlyChange || change?.result?.changed === true) {
            this.modelStore.setModel(change.model);
            this.recordLocalCollaborationChange(beforeModel, change.model, change);
        }
        this.recalcInfo.markDirty(change.result?.dirtyBlockIds || [], {
            structural: structuralChange,
        });
        if (change.selection) {
            this.selectionController.setSelection(change.selection);
        }

        const result = this.render({
            dirtyBlockIds: change.result?.dirtyBlockIds || [],
            structural: structuralChange,
        });
        this.publishCommandDiagnostics(change);
        if (change?.command?.printRequested === true || change?.result?.printRequested === true) {
            this.lastPrintDialog = createPrintDialogResult(this.document?.defaultView || globalThis, this.lastPrintPreview);
            this.canvasStack.root?.setAttribute?.('data-canvas-print-dialog-requested', String(this.lastPrintDialog.requested === true));
            this.canvasStack.root?.setAttribute?.('data-canvas-print-dialog-invoked', String(this.lastPrintDialog.invoked === true));
        }
        if (!viewOnlyChange || change?.result?.changed === true) {
            this.notifyExternalModelChanged(change);
        }
        return result;
    }

    commitClipboardChange(change) {
        const beforeModel = this.modelStore.getModel();
        this.modelStore.setModel(change.model);
        this.recordLocalCollaborationChange(beforeModel, change.model, change);
        this.recalcInfo.markDirty(change.result?.dirtyBlockIds || [], {
            structural: (change.result?.insertedBlockIds || []).length > 0 || (change.result?.removedBlockIds || []).length > 0,
        });
        if (change.selection) {
            this.selectionController.setSelection(change.selection);
        }

        const result = this.render({
            dirtyBlockIds: change.result?.dirtyBlockIds || [],
            structural: (change.result?.insertedBlockIds || []).length > 0 || (change.result?.removedBlockIds || []).length > 0,
        });
        this.publishClipboardDiagnostics(change);
        this.notifyExternalModelChanged(change);
        return result;
    }

    publishClipboardDiagnostics(change) {
        const root = this.canvasStack.root;
        if (change?.command) {
            root?.setAttribute?.('data-canvas-command-last', String(change.command.id || ''));
            root?.setAttribute?.('data-canvas-command-changed', String(change.command.changed === true));
        }
        const state = this.clipboardController.getState();
        const debug = state.debug || {};
        root?.setAttribute?.('data-canvas-clipboard-revision', String(debug.revision || state.revision || 0));
        root?.setAttribute?.('data-canvas-clipboard-operation', String(debug.operation || ''));
        root?.setAttribute?.('data-canvas-clipboard-source', String(debug.source || ''));
        root?.setAttribute?.('data-canvas-clipboard-block-count', String(debug.blockCount || 0));
        root?.setAttribute?.('data-canvas-clipboard-warning-count', String((debug.warnings || []).length));
    }

    notifyExternalModelChanged(change) {
        this.onModelChanged?.({
            modelVersion: this.modelStore.getVersion(),
            operation: change?.result?.operation || change?.clipboard?.operation || '',
        });
    }

    recordLocalCollaborationChange(beforeModel, afterModel, change) {
        if (this.applyingRemoteBatch) {
            return null;
        }

        return this.operationLog.recordLocalChange({
            beforeModel,
            afterModel,
            operation: change?.result?.operation || change?.clipboard?.operation || change?.command?.id || '',
            selection: change?.selection || null,
        });
    }

    applyRemoteOperationBatch(batch) {
        const normalized = this.operationLog.appendRemoteBatch(batch);
        const pendingLocalOperations = this.operationLog.snapshot().pendingLocalBatches
            .flatMap(item => Array.isArray(item.operations) ? item.operations : []);
        this.applyingRemoteBatch = true;
        try {
            const result = applyCanvasRemoteOperationBatch(this.modelStore.getModel(), normalized || batch, {
                localOperations: pendingLocalOperations,
            });
            if (result.changed) {
                this.modelStore.setModel(result.model);
                this.recalcInfo.markDirty(affectedBlockIds(batch), {
                    structural: hasStructuralOperation(batch),
                });
                this.render({
                    dirtyBlockIds: affectedBlockIds(batch),
                    structural: hasStructuralOperation(batch),
                });
            }

            return result;
        } finally {
            this.applyingRemoteBatch = false;
        }
    }

    applyRemoteCursor(cursor) {
        this.operationLog.upsertCursor(cursor);
        this.presenceOverlay.update(this.operationLog.cursors(), this.lastRender, this.modelStore.getModel());
        return this.presenceOverlay.snapshot();
    }

    applyRemoteCursors(cursors) {
        this.operationLog.replaceCursors(cursors);
        this.presenceOverlay.update(this.operationLog.cursors(), this.lastRender, this.modelStore.getModel());
        return this.presenceOverlay.snapshot();
    }

    setTrackChangesEnabled(enabled, author = null) {
        this.trackChangesEnabled = enabled === true;
        if (author) {
            this.author = author;
        }

        this.canvasStack.root?.setAttribute?.('data-canvas-track-changes-enabled', String(this.trackChangesEnabled));
        return this.trackChangesEnabled;
    }

    setReviewDisplayMode(mode) {
        this.reviewDisplayMode = normalizeReviewDisplayMode(mode);
        this.render();
        return this.reviewDisplayMode;
    }

    selectComment(commentId) {
        const marker = this.commentOverlay.select(commentId);
        this.selectedCommentId = String(commentId || '');
        if (marker) {
            const offset = Math.max(0, Number(marker.startOffset || 0) || 0);
            this.selectionController.setSelection({
                anchor: { blockId: marker.blockId, offset },
                focus: { blockId: marker.blockId, offset },
            });
            this.scrollMarkerIntoView(marker);
        }

        return marker;
    }

    selectRevision(revisionId) {
        const marker = this.revisionOverlay.select(revisionId);
        this.selectedRevisionId = String(revisionId || '');
        if (marker) {
            this.selectionController.setSelection({
                anchor: { blockId: marker.blockId, offset: 0 },
                focus: { blockId: marker.blockId, offset: 0 },
            });
            this.scrollMarkerIntoView(marker);
        }

        return marker;
    }

    // Programmatic object selection by id (test/automation seam). A synthetic pointer click is unreliable on
    // the full editor (canvas reflow), so this selects the object directly — building the same selection the
    // pointer-down path produces — and lets the normal selection notification push the object mini toolbar.
    selectObjectById(objectId) {
        const layout = this.lastRender?.selectionLayout || this.lastLayout;
        const info = imageObjectById(layout, objectId);
        if (!info) {
            return { selected: false, objectId: String(objectId || '') };
        }

        this.focusInput();
        this.selectionController.setSelection({
            anchor: { blockId: info.blockId, offset: 0 },
            focus: { blockId: info.blockId, offset: 0 },
            object: info,
        });
        return { selected: true, objectId: info.objectId, blockId: info.blockId };
    }

    // Programmatic text-range selection by block id + offsets (test/automation seam) — selects a range
    // (e.g. inside a table cell) without a synthetic drag, then the normal selection push surfaces the mini
    // toolbar. Returns whether the resulting selection is non-collapsed and in a table.
    selectTextRange(blockId, startOffset, endOffset) {
        const id = String(blockId || '');
        if (!id) {
            return { selected: false };
        }

        this.focusInput();
        this.selectionController.setSelection({
            anchor: { blockId: id, offset: Math.max(0, Number(startOffset) || 0) },
            focus: { blockId: id, offset: Math.max(0, Number(endOffset) || 0) },
        });
        const state = this.selectionController.getState();
        return {
            selected: state.isCollapsed === false,
            inTable: state.table?.inTable === true,
            blockId: id,
        };
    }

    // B6: enter header/footer editing (place the caret in the first header/footer block of the type) — the
    // host calls this for the ribbon "Edit header / Edit footer" entries; the dim/label visual + contextual
    // tab follow from the caret region.
    editHeaderFooter(type) {
        const entered = this.selectionController.enterHeaderFooter(type);
        return { entered, region: entered ? (String(type || '').toLowerCase() === 'footer' ? 'Footer' : 'Header') : 'Body' };
    }

    // B6: close header/footer editing (move the caret back to the body).
    closeHeaderFooter() {
        const closed = this.selectionController.exitHeaderFooterToBody();
        return { closed };
    }

    reviewRevision(revisionId, action) {
        const before = this.modelStore.getModel();
        const result = applyReviewDecision(before, revisionId, action);
        if (!result.changed) {
            return { changed: false, revisionId, action };
        }

        this.history.push?.({
            id: `canvas-review-${revisionId}-${Date.now()}`,
            kind: 'revision-review',
            before: { model: before, selection: this.selectionController.getSelection() },
            after: { model: result.model, selection: this.selectionController.getSelection() },
        });
        this.modelStore.setModel(result.model);
        this.recordLocalCollaborationChange(before, result.model, { result: { operation: 'reviewRevision' } });
        this.render({ structural: true });
        this.notifyExternalModelChanged({ result: { operation: 'reviewRevision' } });
        return { changed: true, revisionId, action };
    }

    reviewAllRevisions(action, filter = {}) {
        const before = this.modelStore.getModel();
        const result = applyReviewDecisionAll(before, action, filter);
        if (!result.changed) {
            return { changed: false, revisionIds: [] };
        }

        this.history.push?.({
            id: `canvas-review-all-${Date.now()}`,
            kind: 'revision-review-all',
            before: { model: before, selection: this.selectionController.getSelection() },
            after: { model: result.model, selection: this.selectionController.getSelection() },
        });
        this.modelStore.setModel(result.model);
        this.recordLocalCollaborationChange(before, result.model, { result: { operation: 'reviewAllRevisions' } });
        this.render({ structural: true });
        this.notifyExternalModelChanged({ result: { operation: 'reviewAllRevisions' } });
        return { changed: true, revisionIds: result.revisionIds || [] };
    }

    getOfflineState() {
        return {
            schemaVersion: 1,
            engine: 'CanvasDocumentEngine',
            modelVersion: this.modelStore.getVersion(),
            dirtyEpoch: this.modelStore.getVersion(),
            undoEpoch: this.history.snapshot().revision || this.history.snapshot().undoDepth || 0,
            model: this.modelStore.getModel(),
            collaboration: this.operationLog.snapshot(),
            selection: this.selectionController.getState(),
            history: this.history.snapshot(),
            presence: this.presenceOverlay.snapshot(),
        };
    }

    publishCommandDiagnostics(change) {
        this.publishFormattingDiagnostics(change);
    }

    publishFormattingDiagnostics(change = null) {
        const root = this.canvasStack.root;
        const state = this.commandRuntime.queryCommandState();
        root?.setAttribute?.('data-canvas-command-revision', String(state.revision || 0));
        if (change?.command) {
            root?.setAttribute?.('data-canvas-command-last', String(change.command.id || ''));
            root?.setAttribute?.('data-canvas-command-changed', String(change.command.changed === true));
            root?.setAttribute?.('data-canvas-command-view-changed', String(change.command.viewChanged === true));
        }
        root?.setAttribute?.('data-canvas-view-mode', String(state.view?.viewMode || 'print'));
        root?.setAttribute?.('data-canvas-view-toolbar-hidden', String(state.view?.toolbarHidden === true));
        root?.setAttribute?.('data-canvas-zoom-percent', String(Number(state.view?.zoomPercent || 100) || 100));
        root?.setAttribute?.('data-canvas-zoom-preset', String(state.view?.zoomPreset || 'custom'));
        root?.setAttribute?.('data-canvas-print-preview-active', String(state.view?.printPreview?.active === true));
        root?.setAttribute?.('data-canvas-paragraph-left-indent', String(state.paragraph?.leftIndent ?? 0));
        root?.setAttribute?.('data-canvas-paragraph-right-indent', String(state.paragraph?.rightIndent ?? 0));
        root?.setAttribute?.('data-canvas-paragraph-first-line-indent', String(state.paragraph?.firstLineIndent ?? 0));
        root?.setAttribute?.('data-canvas-paragraph-default-tab-width', String(state.paragraph?.defaultTabWidth ?? 36));
        root?.setAttribute?.('data-canvas-paragraph-tab-stops', JSON.stringify(state.paragraph?.tabStops || []));
        for (const [id, commandState] of Object.entries(state.commands || {})) {
            root?.setAttribute?.(`data-canvas-command-${id}-state`, commandState.state || 'inactive');
            if (commandState.value != null) {
                root?.setAttribute?.(`data-canvas-command-${id}-value`, String(commandState.value));
            } else {
                root?.removeAttribute?.(`data-canvas-command-${id}-value`);
            }
        }
    }

    // F3 / Shift+F3 with the focus in the document step the open FIND PANEL. The panel is the one owner of "armed" (setFindStepEnabled: true when it opens, false
    // when it closes and clears its search), so a search started any other way never takes the key. Armed and with matches the host steps the result - the panel
    // owns the active index and its navigation drives the engine (findNext / findPrev), so both stay in sync. False = the key is left to the browser.
    setFindStepEnabled(enabled) {
        this.findStepEnabled = enabled === true;
    }

    requestFindStep(direction) {
        if (!this.findStepEnabled || !this.onFindStepRequested) {
            return false;
        }

        const matches = this.commandRuntime.getSearchState()?.matches;
        if (!Array.isArray(matches) || matches.length === 0) {
            return false;
        }

        this.onFindStepRequested(direction < 0 ? -1 : 1);
        return true;
    }

    announceCommand(commandId, result, searchState) {
        const normalized = String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        if (['find', 'findnext', 'findprev', 'gotosearchresult'].includes(normalized)) {
            this.liveRegion.announceSearch(searchState);
            return;
        }

        if (normalized === 'save' || result?.result?.saved === true) {
            this.liveRegion.announceSaved();
            return;
        }

        if (result?.result?.mathSlot) {
            this.liveRegion.announceMathSlot(result.result.mathSlot);
        }
    }

    // The last payload's reason, published on the editor root (data-mini-toolbar-reason) so a host or a spec can tell WHY the toolbar is hidden (canvas-selection-no-room,
    // canvas-selection-scrolled-out, ...) without reading engine state.
    publishMiniToolbarReason(payload) {
        this.host?.closest?.('.tm-document-editor')?.setAttribute?.('data-mini-toolbar-reason', String(payload?.reason || ''));
    }

    notifySelectionChanged(state) {
        this.lastSelectionStateForToolbar = state;
        const payload = buildMiniToolbarPayload(this.canvasStack, state, miniToolbarClipRect(this.host), measureObjectPanelHeight(this.host));
        this.lastMiniToolbarPayload = payload;
        this.publishMiniToolbarReason(payload);
        this.rulerOverlay?.update?.(this.lastLayout, this.modelStore.getModel(), {
            ...this.commandRuntime.getViewState(),
            selection: this.selectionController.getSelection(),
        });
        this.liveRegion.announceSelection(state);
        this.onSelectionChange?.(payload);
    }

    // The host flips the object card between the full toolbar and the one-row card (data-image-card on the editor root) when the Image inspector opens or closes. The card
    // grows UP from the object when it is placed above, so a placement computed for the other size would lay it over the ribbon: the placement is computed again
    // once the card is rendered in its new mode.
    attachObjectCardModeObserver() {
        const root = this.host?.closest?.('.tm-document-editor');
        const Observer = this.document?.defaultView?.MutationObserver || globalThis.MutationObserver;
        if (!root || typeof Observer !== 'function') {
            return;
        }

        this.objectCardObserver = new Observer(() => this.replaceObjectCardPlacement());
        this.objectCardObserver.observe(root, { attributes: true, attributeFilter: ['data-image-card'] });

        // An overlay inspector sheet opening or CLOSING changes the room the toolbar has: the placement is computed again (a toolbar hidden for lack of room comes back when the
        // sheet goes, one shown is hidden when the sheet opens over it) - not only on the next selection or scroll. The region itself can be REPLACED (phone <-> tablet renders another
        // element), so its parent is watched too and both the observer and the transitionend listener move to the new element.
        this.bindInspectorRegion();
        const parent = this.inspectorRegion?.parentElement || root;
        this.inspectorParentObserver = new Observer(() => {
            this.bindInspectorRegion();
            this.recomputeMiniToolbar();
        });
        this.inspectorParentObserver.observe(parent, { childList: true });
    }

    // (Re)binds the sheet watchers to the CURRENT inspector region: the old observer and listener are released first, a region that did not change is left alone.
    bindInspectorRegion() {
        const root = this.host?.closest?.('.tm-document-editor');
        const Observer = this.document?.defaultView?.MutationObserver || globalThis.MutationObserver;
        const inspector = root?.querySelector?.('[data-region="inspector"]') || null;
        if (inspector === this.inspectorRegion) {
            return;
        }

        this.inspectorSheetObserver?.disconnect?.();
        this.inspectorSheetObserver = null;
        if (this.inspectorRegion && this.onInspectorTransitionEnd) {
            this.inspectorRegion.removeEventListener?.('transitionend', this.onInspectorTransitionEnd);
        }

        this.inspectorRegion = inspector;
        this.onInspectorTransitionEnd = null;
        if (!inspector || typeof Observer !== 'function') {
            return;
        }

        this.inspectorSheetObserver = new Observer(() => this.recomputeMiniToolbar());
        this.inspectorSheetObserver.observe(inspector, { childList: true, subtree: true, attributes: true, attributeFilter: ['class', 'hidden', 'data-presentation', 'aria-hidden', 'data-open'] });
        this.onInspectorTransitionEnd = () => this.recomputeMiniToolbar();
        inspector.addEventListener?.('transitionend', this.onInspectorTransitionEnd);
    }

    // Recomputes the toolbar placement for the current selection and reports it when ANYTHING about it changed (visibility, place, or the reason it is hidden).
    recomputeMiniToolbar() {
        const run = () => {
            const state = this.lastSelectionStateForToolbar;
            if (!state || !this.onSelectionChange) {
                return;
            }

            const previous = this.lastMiniToolbarPayload;
            const payload = buildMiniToolbarPayload(this.canvasStack, { ...state, objectSelectionSource: 'layout' }, miniToolbarClipRect(this.host), measureObjectPanelHeight(this.host));
            if (previous && payload.isVisible === previous.isVisible && payload.placement === previous.placement && payload.top === previous.top && payload.left === previous.left && payload.reason === previous.reason) {
                return;
            }

            this.lastMiniToolbarPayload = payload;
            this.publishMiniToolbarReason(payload);
            this.onSelectionChange(payload);
        };
        const frame = this.document?.defaultView?.requestAnimationFrame;
        if (typeof frame === 'function') {
            frame.call(this.document.defaultView, run);
        } else {
            run();
        }
    }

    replaceObjectCardPlacement() {
        const run = () => {
            const state = this.lastSelectionStateForToolbar;
            const previous = this.lastMiniToolbarPayload;
            if (!state?.object || !previous?.isVisible || !this.onSelectionChange) {
                return;
            }

            const payload = buildMiniToolbarPayload(this.canvasStack, { ...state, objectSelectionSource: 'layout' }, miniToolbarClipRect(this.host), measureObjectPanelHeight(this.host));
            if (payload.isVisible === previous.isVisible && payload.placement === previous.placement && payload.top === previous.top && payload.left === previous.left) {
                return;
            }

            this.lastMiniToolbarPayload = payload;
            this.publishMiniToolbarReason(payload);
            this.onSelectionChange(payload);
        };
        const frame = this.document?.defaultView?.requestAnimationFrame;
        if (typeof frame === 'function') {
            frame.call(this.document.defaultView, run);
        } else {
            run();
        }
    }

    // A scroll never changes the selection, but it can move it out of (or back into) the frame's scroller: the toolbar is told ONLY when its
    // visibility flips, so a scroll frame costs no host round trip while the selection stays on one side of the clip edge.
    refreshMiniToolbarClip() {
        const state = this.lastSelectionStateForToolbar;
        const previous = this.lastMiniToolbarPayload;
        if (!state || !previous || !this.onSelectionChange) {
            return;
        }

        // A re-report is never a deliberate selection: it must not reopen an inspector the reader closed.
        const payload = buildMiniToolbarPayload(this.canvasStack, { ...state, objectSelectionSource: 'layout' }, miniToolbarClipRect(this.host), measureObjectPanelHeight(this.host));
        if (payload.isVisible === previous.isVisible) {
            return;
        }

        this.lastMiniToolbarPayload = payload;
        this.publishMiniToolbarReason(payload);
        this.onSelectionChange(payload);
    }

    handleContextMenu(event) {
        if (this.suppressContextMenuUntil > 0) {
            const swallow = Date.now() <= this.suppressContextMenuUntil;
            this.suppressContextMenuUntil = 0;
            if (swallow) {
                event?.preventDefault?.();
                event?.stopPropagation?.();
                return;
            }
        }

        const pageElement = findPageElement(event?.target);
        if (!pageElement) {
            return;
        }

        const point = viewportPointToPage(event, pageElement);
        if (!point) {
            return;
        }

        const hit = this.selectionController.hitTestPoint(point.pageIndex, point.x, point.y);
        const selection = this.selectionController.getState();
        const blockHit = blockAtPoint(this.lastRender?.selectionLayout, point.pageIndex, point.x, point.y);
        const diagnostic = hit
            ? this.proofingService.diagnosticAtPosition(hit.blockId, hit.offset) || this.proofingOverlay.diagnosticAtPoint(point.pageIndex, point.x, point.y)
            : this.proofingOverlay.diagnosticAtPoint(point.pageIndex, point.x, point.y);

        if (!hit && !blockHit && !diagnostic) {
            return;
        }

        event.preventDefault?.();
        event.stopPropagation?.();
        if (diagnostic?.blockId) {
            this.selectionController.setSelection({
                anchor: { blockId: diagnostic.blockId, offset: diagnostic.start },
                focus: { blockId: diagnostic.blockId, offset: diagnostic.end },
            });
        }

        const currentSelection = this.selectionController.getState();
        const win = this.document?.defaultView;
        this.onContextMenu?.({
            x: Math.round(Number(event.clientX || 0) || 0),
            y: Math.round(Number(event.clientY || 0) || 0),
            // Viewport size lets the Blazor side clamp the menu into view — without it a
            // right-click near the bottom edge pushes the lower menu items off-screen.
            viewportWidth: Math.round(Number(win?.innerWidth || 0) || 0),
            viewportHeight: Math.round(Number(win?.innerHeight || 0) || 0),
            pageIndex: point.pageIndex,
            blockId: diagnostic?.blockId || hit?.blockId || blockHit?.blockId || '',
            offset: diagnostic?.start ?? hit?.offset ?? 0,
            hasSelection: currentSelection.isCollapsed === false || diagnostic != null,
            inTable: String(blockHit?.type || '').toLowerCase() === 'table',
            tableId: String(blockHit?.type || '').toLowerCase() === 'table' ? blockHit.blockId : '',
            cellId: currentSelection.table?.cellId || '',
            imageBlockId: String(blockHit?.type || '').toLowerCase() === 'image' ? blockHit.blockId : '',
            pageBreakBlockId: String(blockHit?.type || '').toLowerCase() === 'pagebreak' ? blockHit.blockId : '',
            misspelling: diagnostic ? {
                word: diagnostic.word || '',
                start: diagnostic.start || 0,
                end: diagnostic.end || 0,
                blockId: diagnostic.blockId || '',
                suggestions: diagnostic.suggestions || [],
                canApplyFix: diagnostic.canApplyFix !== false,
            } : null,
            selection: toWysiwygSelectionSnapshot(currentSelection),
        });
    }

    handleClick(event) {
        const annotation = closestElement(event?.target, '[data-comment-id], [data-revision-id]');
        if (annotation) {
            // A marker lies over the text it marks, so a drag or a double click that ends on it also raises a click: the range (or word) the gesture just
            // selected is the result - only a plain click (a collapsed caret, placed by the press itself) selects the thread.
            const current = this.selectionController?.getSelection?.();
            const isRange = !!current?.anchor && !!current?.focus
                && (current.anchor.blockId !== current.focus.blockId || current.anchor.offset !== current.focus.offset);
            if (isRange) {
                return;
            }

            const commentId = annotation.getAttribute?.('data-comment-id') || '';
            const revisionId = annotation.getAttribute?.('data-revision-id') || '';
            if (commentId) {
                this.selectComment(commentId);
                this.liveRegion.announceComment(commentId);
                this.onAnnotationSelected?.({ kind: 'comment', id: commentId });
            } else if (revisionId) {
                this.selectRevision(revisionId);
                this.liveRegion.announceRevision(revisionId);
                this.onAnnotationSelected?.({ kind: 'revision', id: revisionId });
            }

            event.preventDefault?.();
            event.stopPropagation?.();
            return;
        }

        if (this.handleReflowNoteClick(event)) {
            return;
        }

        const tocEntry = closestElement(event?.target, '[data-canvas-toc-target-block-id]');
        if (!tocEntry) {
            return;
        }

        const targetBlockId = tocEntry.getAttribute?.('data-canvas-toc-target-block-id') || '';
        if (!targetBlockId) {
            return;
        }

        event.preventDefault?.();
        event.stopPropagation?.();
        const result = this.execCommand('gotoHeading', { blockId: targetBlockId });
        this.canvasStack.root?.setAttribute?.('data-canvas-toc-last-target-block-id', targetBlockId);
        this.canvasStack.root?.setAttribute?.('data-canvas-toc-last-navigation', String(result?.result?.selectionChanged === true || result?.selectionChanged === true));
    }

    // ── Phase 41 (DE-REFLOW-NOTES-BLOCK): the notes of the reading reflow ──────────────────────────────────────────────────────────────────────────────────
    // A tap on a note reference of the galley opens the note in the host's popover / sheet; a tap on the back link of the closing notes block scrolls to the reference.
    // The tap targets come with the selection layout (layout/reflow-notes.mjs), never from the model: the closing block is not text the reader can put a caret into.
    handleReflowNoteClick(event) {
        if (!this.isReflowActive()) {
            return false;
        }

        const targets = this.lastRender?.selectionLayout?.reflowNoteTargets;
        if (!Array.isArray(targets) || targets.length === 0) {
            return false;
        }

        // A drag (or a double click) that ends on a marker also raises a click: the range it selected is the result, not a note.
        const current = this.selectionController?.getSelection?.();
        const isRange = !!current?.anchor && !!current?.focus
            && (current.anchor.blockId !== current.focus.blockId || current.anchor.offset !== current.focus.offset);
        if (isRange) {
            return false;
        }

        const pageElement = findPageElement(event?.target);
        const point = pageElement ? viewportPointToPage(event, pageElement) : null;
        const layout = this.lastRender.selectionLayout;
        const scale = Math.max(0.01, Number(pageElement?.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
        const target = point
            ? findNoteTarget(targets, point.pageIndex, point.x, point.y, { scale, textRects: [...(layout.textRects || []), ...(layout.reflowNoteTextRects || [])] })
            : null;
        if (!target) {
            return false;
        }

        event.preventDefault?.();
        event.stopPropagation?.();
        if (target.role === 'back') {
            this.returnToNoteReference(target.noteId, targets);
            return true;
        }

        // A hyperlink inside a note of the closing block (DE-REFLOW-NOTES-RICH-INLINE): a tap opens it - the block is no text the reader can put a caret into, so there is no Ctrl+click here.
        // The href already passed the allow-list when the block was built; it is checked again at the door.
        if (target.role === 'link') {
            if (isSafeNoteHref(target.href)) {
                this.openUrl(target.href);
            }

            return true;
        }

        return this.openNoteReference(target, 'pointer');
    }

    // The back link of the closing notes block: scrolls to the paragraph of the reference (a paragraph inside a table cell is a fragment of the galley of its own) and puts the caret right after
    // the marker, so the reader resumes where the note was cited. The selection moves without taking the keyboard (no soft keyboard).
    returnToNoteReference(noteId, targets = this.lastRender?.selectionLayout?.reflowNoteTargets) {
        const reference = (Array.isArray(targets) ? targets : []).find(item => item.role === 'reference' && item.noteId === noteId);
        if (!reference) {
            return false;
        }

        const scrolled = this.scrollToBlockInReflow(reference.blockId);
        const block = findModelBlock(this.modelStore.getModel(), reference.blockId);
        const offset = block ? offsetAfterReference(block, reference.runId) : null;
        if (offset !== null) {
            const position = { blockId: reference.blockId, offset };
            this.selectionController.setSelection({ anchor: position, focus: { ...position } });
        }

        return scrolled === true;
    }

    // Tells the host to show the note of a reference target: the note text, its marker and kind, and where the marker is in the viewport (the popover anchors to it).
    openNoteReference(target, source) {
        const model = this.modelStore.getModel();
        const notes = Array.isArray(model?.notes) ? model.notes : (Array.isArray(model?.Notes) ? model.Notes : []);
        const note = notes.find(item => String(item?.id ?? item?.Id ?? '') === target.noteId);
        if (!note || !this.onNoteActivated) {
            return false;
        }

        const typeValue = note.type ?? note.Type;
        const isEndnote = typeValue === 1 || String(typeValue || '').toLowerCase() === 'endnote';
        const page = this.canvasStack.pages.get(String(target.pageIndex));
        const bounds = page?.pageElement?.getBoundingClientRect?.();
        const scale = Math.max(0.01, Number(page?.pageElement?.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
        this.onNoteActivated({
            noteId: target.noteId,
            noteType: isEndnote ? 'Endnote' : 'Footnote',
            marker: String(note.marker ?? note.Marker ?? ''),
            text: notePlainText(note),
            // The structured inline model (formatting + allow-listed hyperlinks) of the same text; the host renders it with components (decision DE-REFLOW-NOTES-RICH-INLINE).
            content: noteInlineModel(note),
            source,
            anchor: bounds
                ? {
                    left: bounds.left + target.x * scale,
                    top: bounds.top + target.y * scale,
                    width: Math.max(1, target.width * scale),
                    height: Math.max(1, target.height * scale),
                }
                : null,
        });
        return true;
    }

    // Ctrl+Enter, the context-menu key or Shift+F10 with the caret just AFTER a note reference (the keyboard paths of the tap): opens the note. Handled only while the galley is on screen and the
    // caret really has just passed a reference - everywhere else the keys keep meaning what they meant. (Ctrl+Enter is reserved for a future page break outside the reflow.)
    execOpenNoteAtCaret(argument = null) {
        // The keys that ask (Ctrl+Enter, the context-menu key, Shift+F10) mostly find nothing to open: an unhandled answer is cheap, the full command envelope is for the handled one.
        const result = (handled, extra = {}) => ({
            handled,
            commandId: 'opennoteatcaret',
            result: { changed: false, opened: handled, ...extra },
            ...(handled ? { formattingState: this.commandRuntime.queryCommandState(), history: this.history.snapshot() } : {}),
        });
        const selection = this.selectionController?.getSelection?.();
        if (!this.isReflowActive() || !selection?.focus || selection.anchor?.blockId !== selection.focus.blockId || selection.anchor?.offset !== selection.focus.offset) {
            return result(false);
        }

        const block = findModelBlock(this.modelStore.getModel(), selection.focus.blockId);
        const reference = block ? noteReferenceAtOffset(block, selection.focus.offset) : null;
        if (!reference) {
            return result(false);
        }

        const targets = this.lastRender?.selectionLayout?.reflowNoteTargets;
        const target = (Array.isArray(targets) ? targets : []).find(item => item.role === 'reference' && item.runId === reference.runId)
            || (Array.isArray(targets) ? targets : []).find(item => item.role === 'reference' && item.noteId === reference.noteId);
        const opened = target ? this.openNoteReference(target, 'keyboard') : false;
        // The context-menu key (and Shift+F10) raises a `contextmenu` event of its own on Windows / Firefox right after the keydown: it must not open the context menu over the note. One shot, and
        // short-lived so a real right-click later is never swallowed.
        if (opened && argument?.suppressContextMenu === true) {
            this.suppressContextMenuUntil = Date.now() + 600;
        }

        return result(opened, { noteId: reference.noteId });
    }

    handleWheel(event) {
        const startedAt = now();
        this.performanceMetrics.recordScrollFrame(0);
        this.canvasStack.root?.setAttribute?.('data-canvas-scroll-frame-count', String(this.performanceMetrics.snapshot().scroll.count));
        if (event?.ctrlKey !== true && event?.metaKey !== true) {
            return;
        }

        event.preventDefault?.();
        this.execCommand('ctrlWheelZoom', {
            deltaY: Number(event.deltaY || 0) || 0,
            scrollAnchor: {
                viewportTop: Number(this.host?.scrollTop || 0) || 0,
            },
        });
        this.performanceMetrics.recordScrollFrame(now() - startedAt);
    }

    handleScroll() {
        if (this.scrollRenderPending || !this.mounted) {
            return;
        }

        this.scrollRenderPending = true;
        const schedule = this.document?.defaultView?.requestAnimationFrame || globalThis.requestAnimationFrame || (callback => setTimeout(callback, 16));
        const startedAt = now();
        schedule(() => {
            this.scrollRenderPending = false;
            this.performanceMetrics.recordScrollFrame(now() - startedAt);
            // Perf plan N11.3: scrolling past the laid-out boundary while the progressive first
            // layout is still running synchronously extends the layout to the scroll target
            // (resume continues where the last chunk stopped), then paints.
            if (this.engineOptions.progressiveFirstLayout === true && this.progressiveLayout.complete !== true) {
                const neededPages = this.progressivePagesForViewport();
                if (neededPages > (this.progressiveLayout.laidPages || 0)) {
                    this.render({ progressiveTargetPages: neededPages + 1 });
                    this.refreshMiniToolbarClip();
                    return;
                }
            }

            // Scroll never changes the model/layout — paint visible pages from the cached plan.
            this.repaint({ forceRepaint: false });
            this.refreshMiniToolbarClip();
        });
    }

    execCommand(commandId, argument = null) {
        const normalized = String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        if (normalized === 'opennoteatcaret') {
            return this.execOpenNoteAtCaret(argument);
        }

        // Phase 31: entering / leaving the reading reflow (and the paged zoom commands while it is on) switches the layout: the reader's place is a block.
        if (this.mounted && (REFLOW_COMMANDS.has(normalized) || (PAGED_ZOOM_COMMANDS.has(normalized) && this.isReflowActive()))) {
            return this.execReflowTransition(commandId, argument, normalized);
        }

        // A layout switch of the editor re-resolves the fit (applyAutoFit): in the reflow that is a re-measure of the column.
        if (this.mounted && normalized === 'applyautofit' && this.isReflowActive()) {
            this.ensureAutoFitObserverTarget();
            this.syncReflowLayout();
            return this.execCommandCore(commandId, argument);
        }

        // The automatic fit family changes the scale of the page on the reader's behalf: the reader keeps their place (the explicit zoom
        // gestures - wheel, pinch, the zoom buttons - keep their own scroll behaviour).
        if (this.mounted && ['applyautofit', 'setautofit', 'resetzoom', 'fitwidth', 'zoompagewidth', 'fittextcolumn'].includes(normalized) && isZoomCommand(normalized)) {
            return this.execZoomKeepingReadingPosition(commandId, argument);
        }

        const result = this.execCommandCore(commandId, argument);
        // The reader's text size (pinch, the buttons) in the reflow moves the logical width of the column: the galley is laid out again once the gesture settles.
        if (this.mounted && isZoomCommand(normalized) && this.isReflowActive()) {
            this.syncReflowLayout();
        }

        return result;
    }

    execCommandCore(commandId, argument = null) {
        this.flushPendingTextInputSideEffects();
        const annotationResult = this.execAnnotationCommand(commandId, argument);
        if (annotationResult) {
            return annotationResult;
        }

        const proofingResult = this.execProofingCommand(commandId, argument);
        if (proofingResult) {
            return proofingResult;
        }

        const result = this.commandRuntime.execCommand(commandId, argument);
        const searchState = this.commandRuntime.getSearchState();
        this.searchOverlay.update(searchState, this.lastRender);
        this.announceCommand(commandId, result, searchState);
        this.scrollActiveSearchIntoView(result);
        return result;
    }

    execAnnotationCommand(commandId, argument = null) {
        const normalized = String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        if (normalized === 'trackchanges') {
            return {
                handled: true,
                commandId: normalized,
                result: { changed: false, enabled: this.setTrackChangesEnabled(argument === true || argument?.enabled === true, argument?.author || null) },
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'setreviewdisplaymode' || normalized === 'reviewdisplaymode') {
            return {
                handled: true,
                commandId: normalized,
                result: { changed: false, reviewDisplayMode: this.setReviewDisplayMode(argument?.mode || argument) },
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'gotocomment' || normalized === 'selectcomment') {
            const marker = this.selectComment(argument?.commentId || argument?.id || argument);
            return {
                handled: true,
                commandId: normalized,
                result: {
                    changed: false,
                    selected: marker != null,
                    commentId: marker?.commentId || '',
                    blockId: marker?.blockId || '',
                    offset: Math.max(0, Number(marker?.startOffset || 0) || 0),
                },
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'setprotectionmode' || normalized === 'protectdocument') {
            // Protection lives IN the model (isProtected + restrictedMarkers), so it survives
            // replaceModel document switches and the C#↔canvas save round-trip without extra
            // options plumbing. Deliberately NOT pushed to history — undoing back into an
            // unprotected document with Ctrl+Z would be a protection bypass.
            const before = this.modelStore.getModel();
            const result = applyProtectionMode(before, argument || {});
            if (result.changed) {
                this.modelStore.setModel(result.model);
                this.restrictedEditing.update(result.model);
                this.recordLocalCollaborationChange(before, result.model, { result });
                this.render({ dirtyBlockIds: [], structural: false });
                this.publishCommandDiagnostics({ result, command: { id: normalized, changed: true } });
                this.notifyExternalModelChanged({ result });
            }

            return {
                handled: true,
                commandId: normalized,
                result,
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'addcomment' || normalized === 'upsertcomment') {
            const before = this.modelStore.getModel();
            const result = addCommentToCanvasModel(before, this.selectionController.getSelection(), argument || {});
            if (result.changed) {
                this.history.push?.({
                    id: `canvas-comment-add-${result.commentId}-${Date.now()}`,
                    kind: 'comment',
                    before: { model: before, selection: this.selectionController.getSelection() },
                    after: { model: result.model, selection: result.selection },
                });
                this.modelStore.setModel(result.model);
                this.recordLocalCollaborationChange(before, result.model, { result });
                if (result.selection) {
                    this.selectionController.setSelection(result.selection);
                }
                this.selectedCommentId = result.commentId || this.selectedCommentId || '';
                this.render({ dirtyBlockIds: result.dirtyBlockIds || [], structural: false });
                this.publishCommandDiagnostics({ result, command: { id: normalized, changed: true } });
                this.notifyExternalModelChanged({ result });
            }

            return {
                handled: true,
                commandId: normalized,
                result,
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'deletecomment' || normalized === 'removecomment') {
            const before = this.modelStore.getModel();
            const result = deleteCommentFromCanvasModel(before, argument || {});
            if (result.changed) {
                this.history.push?.({
                    id: `canvas-comment-delete-${result.commentId}-${Date.now()}`,
                    kind: 'comment',
                    before: { model: before, selection: this.selectionController.getSelection() },
                    after: { model: result.model, selection: this.selectionController.getSelection() },
                });
                this.modelStore.setModel(result.model);
                this.recordLocalCollaborationChange(before, result.model, { result });
                if (this.selectedCommentId === result.commentId) {
                    this.selectedCommentId = '';
                }
                this.render({ dirtyBlockIds: result.dirtyBlockIds || [], structural: false });
                this.publishCommandDiagnostics({ result, command: { id: normalized, changed: true } });
                this.notifyExternalModelChanged({ result });
            }

            return {
                handled: true,
                commandId: normalized,
                result,
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'gotorevision' || normalized === 'selectrevision') {
            const marker = this.selectRevision(argument?.revisionId || argument?.id || argument);
            return {
                handled: true,
                commandId: normalized,
                result: { changed: false, selected: marker != null, revisionId: marker?.revisionId || '' },
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'acceptrevision' || normalized === 'rejectrevision') {
            const action = normalized === 'acceptrevision' ? 'accepted' : 'rejected';
            const result = this.reviewRevision(argument?.revisionId || argument?.id || argument, action);
            return {
                handled: true,
                commandId: normalized,
                result,
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        if (normalized === 'acceptallrevisions' || normalized === 'rejectallrevisions') {
            const action = normalized === 'acceptallrevisions' ? 'accepted' : 'rejected';
            const result = this.reviewAllRevisions(action, argument || {});
            return {
                handled: true,
                commandId: normalized,
                result,
                formattingState: this.commandRuntime.queryCommandState(),
                history: this.history.snapshot(),
            };
        }

        return null;
    }

    execProofingCommand(commandId, argument = null) {
        const normalized = String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        let snapshot = null;
        if (normalized === 'ignoreonce') {
            snapshot = this.proofingService.ignoreOnce(argument);
        } else if (normalized === 'ignoreall') {
            snapshot = this.proofingService.ignoreAll(argument?.word || argument);
        } else if (normalized === 'addtodictionary') {
            snapshot = this.proofingService.addToDictionary(argument?.word || argument);
        } else {
            return null;
        }

        this.proofingOverlay.update(snapshot, this.lastRender);
        return {
            handled: true,
            commandId: normalized,
            result: {
                changed: false,
                proofingDiagnosticCount: snapshot.diagnosticCount,
            },
            formattingState: this.commandRuntime.queryCommandState(),
            history: this.history.snapshot(),
        };
    }

    queryCommand(commandId = null) {
        return this.commandRuntime.queryCommand(commandId);
    }

    openUrl(href) {
        const url = String(href || '');
        if (!url) {
            return false;
        }

        this.canvasStack.root?.setAttribute?.('data-canvas-last-opened-link', url);
        const view = this.document?.defaultView || globalThis;
        if (typeof view?.open === 'function') {
            view.open(url, '_blank', 'noopener,noreferrer');
            return true;
        }

        return false;
    }

    readViewport() {
        const explicit = this.viewport || {};
        const view = this.document?.defaultView || globalThis;
        const bounds = this.host?.getBoundingClientRect?.() || null;
        const rootBounds = this.canvasStack.root?.getBoundingClientRect?.() || null;
        // Phase 12: in a bounded frame the document region scrolls (not the window): the reader's place is how far the engine root is above the top
        // edge of THAT scroller, and the visible height is the scroller's own.
        const boundedScroller = resolveMarkedScrollViewport(this.host);
        if (boundedScroller) {
            const viewTop = Number(boundedScroller.getBoundingClientRect?.().top) || 0;
            return {
                scrollTop: Number(explicit.scrollTop ?? (rootBounds ? Math.max(0, viewTop - (Number(rootBounds.top) || 0)) : boundedScroller.scrollTop) ?? 0) || 0,
                height: Number(explicit.height ?? boundedScroller.clientHeight ?? bounds?.height ?? view?.innerHeight ?? globalThis.innerHeight ?? 900) || 900,
                width: Number(explicit.width ?? this.host?.clientWidth ?? bounds?.width ?? view?.innerWidth ?? globalThis.innerWidth ?? 1280) || 1280,
                overscanPages: Number(explicit.overscanPages ?? 1) || 1,
            };
        }

        const hostHasOwnScroll = Number(this.host?.scrollHeight || 0) > Number(this.host?.clientHeight || 0);
        const inferredScrollTop = rootBounds
            ? Math.max(0, -Number(rootBounds.top || 0))
            : Number(this.host?.scrollTop ?? view?.scrollY ?? this.document?.documentElement?.scrollTop ?? 0) || 0;
        return {
            scrollTop: Number(explicit.scrollTop ?? (hostHasOwnScroll ? this.host?.scrollTop : inferredScrollTop) ?? 0) || 0,
            height: Number(explicit.height ?? (hostHasOwnScroll ? this.host?.clientHeight : view?.innerHeight) ?? bounds?.height ?? view?.innerHeight ?? globalThis.innerHeight ?? 900) || 900,
            width: Number(explicit.width ?? this.host?.clientWidth ?? bounds?.width ?? view?.innerWidth ?? globalThis.innerWidth ?? 1280) || 1280,
            overscanPages: Number(explicit.overscanPages ?? 1) || 1,
        };
    }

    publishPerformanceDiagnostics(stats, render) {
        const root = this.canvasStack.root;
        const typing = stats.typing || {};
        const scroll = stats.scroll || {};
        const recalc = this.recalcInfo.snapshot();
        const currentFirstDirtyIndex = Number(recalc.firstDirtyBlockIndex ?? -1);
        const lastFirstDirtyIndex = Number(recalc.lastFirstDirtyBlockIndex ?? -1);
        const diagnosticFirstDirtyIndex = currentFirstDirtyIndex >= 0 ? currentFirstDirtyIndex : lastFirstDirtyIndex;
        const measurementStats = render?.measurementStats || {};
        root?.setAttribute?.('data-canvas-first-paint-ms', String(stats.firstPaintMs || 0));
        root?.setAttribute?.('data-canvas-render-count', String(stats.renderCount || 0));
        root?.setAttribute?.('data-canvas-render-p50-ms', String(stats.renderP50Ms || 0));
        root?.setAttribute?.('data-canvas-render-p95-ms', String(stats.renderP95Ms || 0));
        root?.setAttribute?.('data-canvas-typing-latency-p50-ms', String(typing.p50Ms || 0));
        root?.setAttribute?.('data-canvas-typing-latency-p95-ms', String(typing.p95Ms || 0));
        root?.setAttribute?.('data-canvas-typing-latency-count', String(typing.count || 0));
        root?.setAttribute?.('data-canvas-scroll-p50-ms', String(scroll.p50Ms || 0));
        root?.setAttribute?.('data-canvas-scroll-p95-ms', String(scroll.p95Ms || 0));
        root?.setAttribute?.('data-canvas-scroll-frame-count', String(scroll.count || 0));
        root?.setAttribute?.('data-canvas-tile-cache-entry-count', String(render?.tileCache?.entryCount || 0));
        root?.setAttribute?.('data-canvas-tile-cache-hit-count', String(render?.tileCache?.hits || 0));
        root?.setAttribute?.('data-canvas-measure-cache-size', String(measurementStats.MeasureCacheSize || 0));
        root?.setAttribute?.('data-canvas-measure-cache-eviction-count', String(measurementStats.MeasureEvictions || 0));
        root?.setAttribute?.('data-canvas-measure-cache-hit-count', String(measurementStats.MeasureCacheHits || 0));
        root?.setAttribute?.('data-canvas-measure-count', String(measurementStats.MeasureCount || 0));
        root?.setAttribute?.('data-canvas-recalc-dirty-block-count', String(recalc.dirtyBlockCount || 0));
        root?.setAttribute?.('data-canvas-recalc-first-dirty-block-index', String(diagnosticFirstDirtyIndex));
        root?.setAttribute?.('data-canvas-recalc-last-first-dirty-block-index', String(lastFirstDirtyIndex));
        root?.setAttribute?.('data-canvas-recalc-idle-count', String(recalc.idleReconciliationCount || 0));
    }

    // The room the fit leaves around the page: the real inline padding of the mount plus the padding of the engine root (24 px a side on a desktop, never below 48 px; a hairline on a
    // tablet and a phone, data-layout of the editor root), so a page fitted to a 390 px column fills it instead of leaving a bezel of 24 px a side. Reading the padding flushes the layout the
    // render just produced, which is what makes a fit requested right after a layout switch measure the NEW arrangement.
    getFitPaddingInline() {
        // The galley of the reading reflow is edge to edge: the stage pads nothing on the sides (CSS: the mount with a reflow root has no inline padding; the root's own is 0).
        if (this.isReflowActive?.() === true) {
            return 0;
        }

        const fallback = 48;
        try {
            const layout = this.host?.closest?.('[data-layout]')?.getAttribute?.('data-layout');
            const style = globalThis.getComputedStyle?.(this.host);
            if (!style) {
                return fallback;
            }

            const mountPadding = (Number.parseFloat(style.paddingLeft) || 0) + (Number.parseFloat(style.paddingRight) || 0);
            // The engine root inside the mount pads the page column too (a hairline on a tablet / a phone, see resolveRootPaddingInline).
            const rootPadding = 2 * resolveRootPaddingInline(this.host, 24);
            // The column the page needs is the root padding PLUS the mount padding in every layout; a desktop never takes less than its 48 px.
            return !layout || layout === 'desktop'
                ? Math.max(fallback, mountPadding + rootPadding)
                : Math.max(8, mountPadding + rootPadding);
        } catch {
            return fallback;
        }
    }

    getViewportMetrics() {
        const layoutPage = Array.isArray(this.lastLayout?.pages) && this.lastLayout.pages.length > 0
            ? this.lastLayout.pages[0]
            : null;
        // `this.host` is the content-sized mount, not the scrollport: the mount element grows with
        // the laid-out page width, so measuring it feeds back into fit-width/fit-page math (page
        // gets wider → mount gets wider → next preset computes a bigger scale). The stable viewport
        // is the clipping scroll ancestor — its client box never depends on the content inside it.
        const viewportEl = resolveScrollViewportElement(this.host) || this.host;
        const hostBounds = viewportEl?.getBoundingClientRect?.() || null;
        const viewportWidth = Number(viewportEl?.clientWidth || hostBounds?.width || 0) || 0;
        const viewportHeight = Number(viewportEl?.clientHeight || hostBounds?.height || 0) || 0;
        return {
            pageWidth: Number(layoutPage?.width || 794) || 794,
            pageHeight: Number(layoutPage?.height || 1123) || 1123,
            // Phase 19 (fit text column): the page without its margins.
            textColumnWidth: Number(layoutPage?.body?.width || 0) || 0,
            marginLeft: Number(layoutPage?.body?.x || 0) || 0,
            viewportWidth: viewportWidth || this.document?.defaultView?.innerWidth || globalThis.innerWidth || 1280,
            viewportHeight: viewportHeight || this.document?.defaultView?.innerHeight || globalThis.innerHeight || 900,
            pageGap: 24,
            paddingInline: this.getFitPaddingInline(),
            paddingBlock: 48,
            // Context of the zoom commands, not a measurement: the mode `resetZoom` returns to.
            autoFitMode: this.autoFitMode,
        };
    }

    scrollActiveSearchIntoView(commandResult) {
        const normalized = String(commandResult?.commandId || '').replace(/[\s_-]/g, '').toLowerCase();
        if (!['find', 'findnext', 'findprev', 'gotosearchresult'].includes(normalized)) {
            return;
        }

        const state = this.commandRuntime.getSearchState();
        const match = state.matches?.[state.activeIndex] || null;
        if (!match) {
            return;
        }

        const rect = firstRectForMatch(extractTextRects(this.lastRender), match);
        const pageIndex = rect?.pageIndex ?? 0;
        const view = this.document?.defaultView || globalThis;
        const frame = view.requestAnimationFrame?.bind(view);
        const mounted = () => this.canvasStack.pages.get(String(pageIndex))?.pageElement;

        if (!mounted()) {
            // The match is on a virtualized page that is not mounted yet: bring the page in (it mounts on a later frame). `pageIndex` is a page of the
            // SCREEN layout (a galley chunk in the reflow), not an original page.
            this.scrollToRenderedPage(pageIndex);
        } else {
            scrollElementIntoViewWithin(this.host, mounted(), { block: 'nearest', inline: 'nearest' });
            this.scrollMatchRectIntoView(rect);
        }

        // A page that was just mounted re-measures (the estimate gives way to the real page height) and moves what is below it, so the
        // match is brought into view again once the layout has settled: wait for the page, then two more frames.
        let attempts = 0;
        const settle = () => {
            if (!mounted() && attempts < 12) {
                attempts += 1;
                frame?.(settle);
                return;
            }

            this.scrollMatchRectIntoView(rect);
            frame?.(() => frame(() => this.scrollMatchRectIntoView(rect)));
        };
        frame?.(settle);
    }

    // A page can be taller than the viewport, so "the page is visible" says nothing about the match: scroll a transient probe placed at the
    // match's rectangle into the middle of whatever scrolls (the host or the window).
    scrollMatchRectIntoView(rect) {
        const page = this.canvasStack.pages.get(String(rect?.pageIndex ?? 0));
        const element = page?.pageElement;
        const doc = this.document;
        if (!rect || !element || !doc?.createElement || !element.appendChild) {
            return;
        }

        const scale = Math.max(0.01, Number(element.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
        const probe = doc.createElement('div');
        probe.setAttribute?.('aria-hidden', 'true');
        probe.style.cssText = `position:absolute;left:${(Number(rect.x) || 0) * scale}px;top:${(Number(rect.y) || 0) * scale}px;`
            + `width:1px;height:${Math.max(1, (Number(rect.height) || 0) * scale)}px;pointer-events:none;visibility:hidden;`;
        element.appendChild(probe);
        try {
            scrollElementIntoViewWithin(this.host, probe, { block: 'center', inline: 'nearest' });
        } finally {
            probe.remove?.();
        }
    }

    scrollMarkerIntoView(marker) {
        const page = this.canvasStack.pages.get(String(marker?.pageIndex ?? 0));
        scrollElementIntoViewWithin(this.host, page?.pageElement, { block: 'nearest', inline: 'nearest' });
    }

    // Phase 12: the estimate above lands near the page; once the repaint of that scroll has mounted it, the real element takes the exact position.
    // The loop gives up as soon as the scroll position is no longer the one the estimate set: a reader who scrolled meanwhile is not pulled back.
    settleBoundedPageScroll(pageIndex, expectedScrollTop) {
        const view = this.document?.defaultView || globalThis;
        const frame = view.requestAnimationFrame?.bind(view);
        if (!frame) {
            return;
        }

        let attempts = 0;
        const settle = () => {
            if (!this.mounted) {
                return;
            }

            const scroller = resolveMarkedScrollViewport(this.host);
            if (!scroller || Math.abs((Number(scroller.scrollTop) || 0) - expectedScrollTop) > 2) {
                return;
            }

            const element = this.canvasStack.pages.get(String(pageIndex))?.pageElement;
            if (element) {
                scrollElementIntoViewWithin(this.host, element, { block: 'start', inline: 'nearest' });
                return;
            }

            attempts += 1;
            if (attempts < 12) {
                frame(settle);
            }
        };
        frame(settle);
    }

    // B9: scroll a page into view from the navigator. A mounted page scrolls directly; a virtualized
    // (unmounted) page is reached by scrolling the host/window to the page's estimated top, then re-planning
    // virtualization for the new viewport so it mounts.
    scrollToPage(pageIndex) {
        // Phase 31: in the reflow the pages are the ORIGINAL ones - the reader lands on the first block of that page of the paged layout.
        if (this.isReflowActive()) {
            const paged = this.getPagedRender()?.displayList;
            const pagedPages = Array.isArray(paged?.pages) ? paged.pages : [];
            if (pagedPages.length === 0) {
                return { scrolled: false, pageIndex: 0 };
            }

            const index = Math.max(0, Math.min(pagedPages.length - 1, Number(pageIndex) || 0));
            const blockId = firstBlockOfPage(paged.layout?.blocks, index);
            const scrolled = blockId ? this.scrollToBlockInReflow(blockId) : false;
            return { scrolled, pageIndex: index, mounted: false };
        }

        return this.scrollToRenderedPage(pageIndex);
    }

    // Scrolls a page of the SCREEN layout (the paged page, or a galley chunk of the reflow) into view.
    scrollToRenderedPage(pageIndex) {
        const pages = Array.isArray(this.lastRender?.displayList?.pages) && this.lastRender.displayList.pages.length > 0
            ? this.lastRender.displayList.pages
            : (Array.isArray(this.lastLayout?.pages) ? this.lastLayout.pages : []);
        if (!pages.length) {
            return { scrolled: false, pageIndex: 0 };
        }

        const idx = Math.max(0, Math.min(pages.length - 1, Number(pageIndex) || 0));
        const mounted = this.canvasStack.pages.get(String(idx));
        if (mounted?.pageElement?.scrollIntoView || (mounted?.pageElement && resolveMarkedScrollViewport(this.host))) {
            scrollElementIntoViewWithin(this.host, mounted.pageElement, { block: 'start', inline: 'nearest' });
            return { scrolled: true, pageIndex: idx, mounted: true };
        }

        // Estimate the page's top in scroll coordinates (uniform page stride: height + gap, plus top padding).
        const pageHeight = Math.max(1, Number(pages[0]?.height) || 1123);
        // The galley of the reading reflow has no gap between its chunks and a smaller padding.
        const stride = this.reflowGeometry();
        const gap = stride ? stride.gap : 24;
        const padding = stride ? stride.padding : 24;
        const top = padding + idx * (pageHeight + gap);
        const host = this.host;
        const view = this.document?.defaultView || globalThis;
        const boundedScroller = resolveMarkedScrollViewport(host);
        if (boundedScroller) {
            // Phase 12: the bounded frame scrolls its document region. The page top is the engine root's offset inside the scroller's content plus the
            // padding and the SCALED page stride (the estimate must follow the zoom the fit set); a mounted page then takes the exact position.
            const scale = Number(this.lastRender?.view?.zoomScale || 1) || 1;
            const rootTop = Number(this.canvasStack.root?.getBoundingClientRect?.().top) || 0;
            const viewTop = Number(boundedScroller.getBoundingClientRect?.().top) || 0;
            const rootOffset = rootTop - viewTop + (Number(boundedScroller.scrollTop) || 0);
            boundedScroller.scrollTop = Math.max(0, rootOffset + padding + idx * (pageHeight * scale + gap));
            this.handleScroll();
            this.settleBoundedPageScroll(idx, Number(boundedScroller.scrollTop) || 0);
            return { scrolled: true, pageIndex: idx, mounted: false };
        }

        if (host && Number(host.scrollHeight || 0) > Number(host.clientHeight || 0)) {
            host.scrollTop = top;
        } else if (typeof view.scrollTo === 'function') {
            view.scrollTo(0, top);
        }

        this.handleScroll();
        return { scrolled: true, pageIndex: idx, mounted: false };
    }
}

function affectedBlockIds(batch) {
    return operationsOf(batch)
        .map(operation => operation?.target?.blockId || operation?.Target?.BlockId)
        .filter(Boolean)
        .map(String);
}

function hasStructuralOperation(batch) {
    return operationsOf(batch).some(operation => {
        const type = String(operation?.type || operation?.Type || '').toLowerCase();
        return type === 'insertblock' || type === 'deleteblock' || type === 'moveblock' || type === 'updateblock';
    });
}

function operationsOf(batch) {
    return Array.isArray(batch?.batch?.operations)
        ? batch.batch.operations
        : Array.isArray(batch?.operations)
            ? batch.operations
            : [];
}

function firstRectForMatch(textRects, match) {
    // The overlap rule lives in text-rects.mjs: the page of a find result (search/page-for-offset.mjs) uses the same one.
    return firstRectForRange(textRects, match?.blockId, match?.start, match?.end);
}

// The rectangle the floating mini / object toolbar may live in. The toolbar is fixed to the viewport, so it must be clipped to the DOCUMENT region:
//  - a bounded frame: the marked doc-region scroller (without it the toolbar floats over the ribbon and the header once the selection scrolled out);
//  - a flowing editor: the window, below the sticky ribbon (phase 18: an image near the top of the page opened its panel OVER the ribbon) and between the
//    left / right edges of the document region (phase 20: the docked inspector is not a place for the card);
//  - in both, below the sticky ruler that covers the top of the scroller.
// null = the window (a bare mount with no chrome around the host).
export function miniToolbarClipRect(host) {
    const scrollerRect = resolveMarkedScrollViewport(host)?.getBoundingClientRect?.();
    const chromeBottom = stickyChromeBottom(host);
    // A tablet's (or a narrow desktop's) inspector is a side sheet that OVERLAYS the document: the card must not float over it either.
    const sheetLeft = overlayInspectorLeft(host);
    const capRight = right => (sheetLeft === null ? right : Math.min(right, sheetLeft - OBJECT_CARD_GAP));
    if (!scrollerRect) {
        // A flowing editor still has side chrome: the docked inspector sits to the right of the document region, so the card (the beside-the-image placement
        // reaches sideways) must stay inside the region's own left / right edges, not float over the inspector.
        const regionRect = host?.closest?.('.tm-document-editor')?.querySelector?.('[data-region="doc"]')?.getBoundingClientRect?.();
        const regionWidth = Number(regionRect?.width) || 0;
        const left = regionWidth > 0 ? Number(regionRect.left) || 0 : 0;
        const right = capRight(regionWidth > 0 ? Number(regionRect.right) || Infinity : Infinity);
        return chromeBottom > 0 || regionWidth > 0 || sheetLeft !== null ? { left, top: chromeBottom, right, bottom: Infinity, ...(sheetLeft !== null ? { limitedBySheet: true } : {}) } : null;
    }

    return {
        left: Number(scrollerRect.left) || 0,
        top: Math.max(Number(scrollerRect.top) || 0, chromeBottom),
        right: capRight(Number(scrollerRect.right) || 0),
        bottom: Number(scrollerRect.bottom) || 0,
        ...(sheetLeft !== null ? { limitedBySheet: true } : {}),
    };
}

// The left edge (viewport coordinates) of an open inspector that overlays the document region (a tablet side sheet, a narrow desktop's sheet), or null
// when the inspector is docked beside the region, closed, or the editor has none.
function overlayInspectorLeft(host) {
    const root = host?.closest?.('.tm-document-editor');
    const region = root?.querySelector?.('[data-region="inspector"][data-presentation="sheet"]');
    const panel = region?.querySelector?.('.tm-document-side-panel');
    const rect = panel?.getBoundingClientRect?.();
    return rect && Number(rect.width) > 0 && Number(rect.height) > 0 ? Number(rect.left) : null;
}

// The bottom edge (viewport coordinates) of the sticky chrome that can cover the top of the document region: the editor's ribbon and the ruler shell.
// 0 when neither is rendered or visible.
function stickyChromeBottom(host) {
    const root = host?.closest?.('.tm-document-editor') || null;
    let bottom = 0;
    for (const element of [
        root?.querySelector?.('.tm-document-editor__ribbon') || null,
        root?.querySelector?.('[data-testid="document-canvas-ruler-shell"]') || null,
    ]) {
        const rect = element?.getBoundingClientRect?.();
        if (rect && Number(rect.height) > 0) {
            bottom = Math.max(bottom, Number(rect.bottom) || 0);
        }
    }

    return bottom;
}

// The gap between the card and the object it belongs to (the space-2 token, 8 px at the default root).
const OBJECT_CARD_GAP = 8;

// The estimate of the tall object card (image panel) until it has been rendered once: measureObjectPanelHeight reads the real offsetHeight afterwards.
const OBJECT_PANEL_HEIGHT = 420;
// Beside an open Image inspector the card is its first row only (the host marks the editor root data-image-card="actions"): one row of buttons in a padded frame.
const OBJECT_PANEL_ACTIONS_HEIGHT = 60;
// The card is 360 px wide (phase 20: the action row and the wrap group each fit one line).
const OBJECT_PANEL_WIDTH = 360;

export function measureObjectPanelHeight(host) {
    const root = host?.closest?.('.tm-document-editor');
    const card = root?.querySelector?.('.tm-document-editor__mini-toolbar--object');
    const wantsActionsOnly = root?.getAttribute?.('data-image-card') === 'actions';
    const height = Number(card?.offsetHeight);
    // The rendered card is only a measurement of the card the NEXT placement is for when it is in the same mode: the host flips it between the full toolbar and the
    // one-row card (the Image inspector opened / closed), and a 60 px one-row measurement taken for a card that is 300 px tall once re-rendered put it above the object
    // and over the ribbon. A card in the other mode still has to re-render, so the estimate of the wanted mode stands in.
    const renderedActionsOnly = card?.querySelector?.('[data-actions-only="true"]') ? true : card?.querySelector ? false : wantsActionsOnly;
    if (Number.isFinite(height) && height > 0 && renderedActionsOnly === wantsActionsOnly) {
        return height;
    }

    return wantsActionsOnly ? OBJECT_PANEL_ACTIONS_HEIGHT : OBJECT_PANEL_HEIGHT;
}

function normalizeClipRect(clip, viewportWidth, viewportHeight) {
    return {
        left: Math.max(0, Number(clip?.left ?? 0) || 0),
        top: Math.max(0, Number(clip?.top ?? 0) || 0),
        right: Math.min(viewportWidth, Number(clip?.right ?? viewportWidth) || viewportWidth),
        bottom: Math.min(viewportHeight, Number(clip?.bottom ?? viewportHeight) || viewportHeight),
        limitedBySheet: clip?.limitedBySheet === true,
    };
}

// True when the whole box lies outside the clip rect (a box that only touches an edge is still partly visible).
function isOutsideClip(clip, left, top, right, bottom) {
    return bottom <= clip.top || top >= clip.bottom || right <= clip.left || left >= clip.right;
}

// The text mini toolbar is 360 px wide and keeps 8 px from the clip edges. The same two numbers decide whether it fits (the no-room check) and where it sits (the clamp), so the
// two can never disagree by a pixel.
const MINI_TOOLBAR_WIDTH = 360;
const MINI_TOOLBAR_MARGIN = 8;

function miniToolbarFitsClip(clip) {
    return clip.right - clip.left - 2 * MINI_TOOLBAR_MARGIN >= MINI_TOOLBAR_WIDTH;
}

export function buildMiniToolbarPayload(canvasStack, selectionState, clipRect = null, objectPanelHeight = OBJECT_PANEL_HEIGHT) {
    const selection = toWysiwygSelectionSnapshot(selectionState);
    if (selectionState?.object?.rect) {
        const object = selectionState.object;
        const page = canvasStack?.pages?.get?.(String(object.pageIndex || 0));
        const pageBounds = page?.pageElement?.getBoundingClientRect?.();
        if (pageBounds) {
            const width = OBJECT_PANEL_WIDTH;
            const height = 44;
            const scale = Number(page?.pageElement?.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1;
            const viewportWidth = Number(globalThis.innerWidth || pageBounds.width || 1024) || 1024;
            const viewportHeight = Number(globalThis.innerHeight || pageBounds.height || 768) || 768;
            const clip = normalizeClipRect(clipRect, viewportWidth, viewportHeight);
            // Everything below works on the object as the reader SEES it: the bounding box of the rotated rectangle (all four corners) and, united with it, the target of the rotate
            // handle (rotatedObjectCardClearance, pure, node-tested at 0 / 45 / 90 / 135 / 180 / 270 degrees).
            const geometry = rotatedObjectCardClearance(object.rect, object.rotation);
            const toViewportX = pageX => pageBounds.left + pageX * scale;
            const toViewportY = pageY => pageBounds.top + pageY * scale;
            const objectTop = toViewportY(geometry.bounds.top);
            // The caption belongs to the image: the card below it starts under the caption, not on it.
            const captionBottom = object.captionRect
                ? pageBounds.top + ((Number(object.captionRect.y || 0) || 0) + (Number(object.captionRect.height || 0) || 0)) * scale
                : 0;
            const objectBottom = Math.max(toViewportY(geometry.bounds.bottom), captionBottom);
            const objectLeft = toViewportX(geometry.bounds.left);
            const objectRight = toViewportX(geometry.bounds.right);
            const centerX = (objectLeft + objectRight) / 2;
            if (isOutsideClip(clip, objectLeft, objectTop, objectRight, objectBottom)) {
                // Scrolled out of the frame's scroller: hidden, but the report keeps the deliberate-selection source so the host still
                // opens the inspector for the object the reader just chose.
                return {
                    isVisible: false,
                    reason: 'canvas-selection-scrolled-out',
                    objectSelectionSource: selectionState.objectSelectionSource || 'layout',
                    selection,
                };
            }

            // The card is wider than the room the clip leaves because an overlay inspector sheet took the right of the region: it is hidden, never laid over the sheet.
            // (Without a sheet a narrow region is a phone, whose card is docked and ignores the position.)
            if (clip.limitedBySheet && clip.right - clip.left - 2 * OBJECT_CARD_GAP < width) {
                return {
                    isVisible: false,
                    reason: 'canvas-object-no-room',
                    objectSelectionSource: selectionState.objectSelectionSource || 'layout',
                    selection,
                };
            }

            // The image panel is a tall multi-row card (OBJECT_PANEL_HEIGHT), not a 44px strip. Order of preference (phase 25, UX review: ABOVE first, so a card never
            // covers the caption and the text under the image): ABOVE the object (it grows upward from the object top, so it must fit above INSIDE the clip - a clamp
            // to the clip top would put it over the ribbon); BELOW it (under the caption); BESIDE it (the right edge, else the left, at the object's top, kept whole
            // inside the clip); only with room on no side ('overlap') the card sits below, pulled up so it stays in the clip - the host gives way entirely then while
            // the Image inspector is open, because it lies on the image and repeats the inspector.
            // The card also clears the rotate handle: it floats ROTATE_HANDLE_OFFSET from the object's edge on the object's OWN axis, so a rotated object carries it
            // round (45 degrees: up and to the right; 90: on the right; 180: under the object; 270: on the left). The card keeps off the united box of the rotated object and
            // the handle's target on every side: ABOVE ends over it, BELOW starts under it, a SIDE card stands beyond it. A card on the handle made a pointer rotation
            // impossible while the card was up (PhaseE7 rotation spec).
            const clearTop = Math.min(objectTop, toViewportY(geometry.clear.top));
            const clearBottom = Math.max(objectBottom, toViewportY(geometry.clear.bottom));
            const clearLeft = toViewportX(geometry.clear.left);
            const clearRight = toViewportX(geometry.clear.right);
            const spaceBelow = clip.bottom - OBJECT_CARD_GAP - (clearBottom + OBJECT_CARD_GAP);
            const spaceAbove = clearTop - OBJECT_CARD_GAP - clip.top - OBJECT_CARD_GAP;
            const spaceRight = clip.right - OBJECT_CARD_GAP - (clearRight + OBJECT_CARD_GAP);
            const spaceLeft = clearLeft - OBJECT_CARD_GAP - (clip.left + OBJECT_CARD_GAP);
            let placement;
            if (spaceAbove >= objectPanelHeight) {
                placement = 'above';
            } else if (spaceBelow >= objectPanelHeight) {
                placement = 'below';
            } else if (spaceRight >= width || spaceLeft >= width) {
                placement = 'side';
            } else {
                placement = 'overlap';
            }

            const pulledUp = Math.max(clip.top + OBJECT_CARD_GAP, Math.min(clearBottom + OBJECT_CARD_GAP, clip.bottom - objectPanelHeight - OBJECT_CARD_GAP));
            const top = placement === 'above'
                ? clearTop - OBJECT_CARD_GAP
                : placement === 'side'
                    ? Math.max(clip.top + OBJECT_CARD_GAP, Math.min(objectTop, clip.bottom - objectPanelHeight - OBJECT_CARD_GAP))
                    : pulledUp;
            // Above / below / overlap the card is centred on the object but kept inside the PAGE (the body) as well as the clip: a picture at the right edge of the page
            // (End aligned) used to push its 360 px card out past the page's edge. A page narrower than the card leaves the clip alone.
            const pageMin = pageBounds.left + OBJECT_CARD_GAP;
            const pageMax = pageBounds.left + pageBounds.width - width - OBJECT_CARD_GAP;
            const minLeft = pageMax >= pageMin ? Math.max(clip.left + OBJECT_CARD_GAP, pageMin) : clip.left + OBJECT_CARD_GAP;
            const maxLeft = pageMax >= pageMin ? Math.min(clip.right - width - OBJECT_CARD_GAP, pageMax) : clip.right - width - OBJECT_CARD_GAP;
            const left = placement === 'side'
                ? (spaceRight >= width ? clearRight + OBJECT_CARD_GAP : clearLeft - OBJECT_CARD_GAP - width)
                : Math.max(minLeft, Math.min(maxLeft, centerX - width / 2));
            return {
                isVisible: true,
                left,
                top,
                width,
                height,
                viewportWidth,
                viewportHeight,
                placement,
                reason: 'canvas-object-selection',
                // 'pointer' | 'keyboard' (a deliberate selection) or 'layout' (a re-report): the host opens its inspector only for the former.
                objectSelectionSource: selectionState.objectSelectionSource || 'layout',
                selection,
            };
        }
    }

    if (!selection || selection.isCollapsed) {
        return {
            isVisible: false,
            reason: 'canvas-selection-collapsed',
            selection,
        };
    }

    const rect = selectionState?.boundingRect;
    const page = rect ? canvasStack?.pages?.get?.(String(rect.pageIndex || 0)) : null;
    const pageBounds = page?.pageElement?.getBoundingClientRect?.();
    if (!rect || !pageBounds) {
        return {
            isVisible: false,
            reason: 'canvas-selection-unplaced',
            selection,
        };
    }

    const width = MINI_TOOLBAR_WIDTH;
    const height = 44;
    const viewportWidth = Number(globalThis.innerWidth || pageBounds.width || 1024) || 1024;
    const viewportHeight = Number(globalThis.innerHeight || pageBounds.height || 768) || 768;
    const clip = normalizeClipRect(clipRect, viewportWidth, viewportHeight);
    const selectionLeft = pageBounds.left + (Number(rect.x || 0) || 0);
    const selectionTop = pageBounds.top + (Number(rect.y || 0) || 0);
    const selectionRight = selectionLeft + Math.max(1, Number(rect.width || 0) || 0);
    const selectionBottom = selectionTop + Math.max(1, Number(rect.height || 0) || 0);
    if (isOutsideClip(clip, selectionLeft, selectionTop, selectionRight, selectionBottom)) {
        return {
            isVisible: false,
            reason: 'canvas-selection-scrolled-out',
            selection,
        };
    }

    // An overlay inspector sheet took the right of the region and what is left is narrower than the toolbar plus its margins: it is hidden, never laid over the sheet (the clamp
    // below would otherwise pin it to the clip's left edge and let it run on under the sheet). Without a sheet a narrow region is a phone, whose toolbar keeps the clamp.
    if (clip.limitedBySheet && !miniToolbarFitsClip(clip)) {
        return {
            isVisible: false,
            reason: 'canvas-selection-no-room',
            selection,
        };
    }

    const centerX = pageBounds.left + (Number(rect.x || 0) || 0) + Math.max(1, Number(rect.width || 0) || 0) / 2;
    // Above the selection when there is room for it inside the clip; otherwise BELOW it (a clamp would lay the toolbar over the selected text).
    const above = selectionTop - height - 10;
    const top = above >= clip.top + 8
        ? Math.min(clip.bottom - height - 8, above)
        : Math.max(clip.top + 8, Math.min(clip.bottom - height - 8, selectionBottom + 10));
    return {
        isVisible: true,
        left: Math.max(clip.left + MINI_TOOLBAR_MARGIN, Math.min(clip.right - width - MINI_TOOLBAR_MARGIN, centerX - width / 2)),
        top,
        width,
        height,
        viewportWidth,
        viewportHeight,
        reason: 'canvas-selection-range',
        selection,
    };
}

function toWysiwygSelectionSnapshot(selectionState) {
    if (!selectionState?.anchor || !selectionState?.focus) {
        return null;
    }

    const anchor = selectionState.anchor;
    const focus = selectionState.focus;
    const inTable = selectionState.table?.inTable === true;
    const object = selectionState.object || null;
    // B6: header/footer caret reports its region so the host enables the Header & Footer contextual tab.
    const headerFooterRegion = selectionState.region === 'Header' || selectionState.region === 'Footer'
        ? selectionState.region
        : null;
    return {
        region: headerFooterRegion || (inTable ? 'TableCell' : 'Body'),
        selectionMode: object ? 'Object' : 'Text',
        pageIndex: Number(selectionState.pageIndex || 0) || 0,
        anchorBlockId: String(anchor.blockId || ''),
        anchorOffset: Number(anchor.offset || 0) || 0,
        anchorBlockOffset: Number(anchor.offset || 0) || 0,
        focusBlockId: String(focus.blockId || ''),
        focusOffset: Number(focus.offset || 0) || 0,
        focusBlockOffset: Number(focus.offset || 0) || 0,
        isCollapsed: selectionState.isCollapsed !== false,
        direction: 'forward',
        textSelection: {
            region: inTable ? 'TableCell' : 'Body',
            anchorBlockId: String(anchor.blockId || ''),
            anchorOffset: Number(anchor.offset || 0) || 0,
            focusBlockId: String(focus.blockId || ''),
            focusOffset: Number(focus.offset || 0) || 0,
            isCollapsed: selectionState.isCollapsed !== false,
            direction: 'forward',
        },
        selectionToken: `canvas:${anchor.blockId}:${anchor.offset}:${focus.blockId}:${focus.offset}`,
        stableSelectionToken: `canvas:${anchor.blockId}:${anchor.offset}:${focus.blockId}:${focus.offset}`,
        tableId: selectionState.table?.tableId || '',
        cellId: selectionState.table?.cellId || '',
        activeTableId: selectionState.table?.tableId || '',
        activeTableCellId: selectionState.table?.cellId || '',
        rowIndex: Number(selectionState.table?.rowIndex || 0) || 0,
        cellIndex: Number(selectionState.table?.cellIndex || 0) || 0,
        objectSelection: object ? {
            objectId: object.objectId || '',
            blockId: object.blockId || '',
            runId: object.runId || '',
            role: object.role || '',
            wrapMode: object.wrapMode || '',
            width: Number(object.width || object.rect?.width || 0) || 0,
            height: Number(object.height || object.rect?.height || 0) || 0,
        } : null,
    };
}

function findPageElement(target) {
    if (target?.closest) {
        return target.closest('[data-testid="document-canvas-page"]');
    }

    let node = target;
    while (node) {
        if (node.getAttribute?.('data-testid') === 'document-canvas-page') {
            return node;
        }

        node = node.parentNode;
    }

    return null;
}

function closestElement(target, selector) {
    if (target?.closest) {
        return target.closest(selector);
    }

    let node = target;
    while (node) {
        if (typeof node.matches === 'function' && node.matches(selector)) {
            return node;
        }

        node = node.parentNode;
    }

    return null;
}

function viewportPointToPage(event, pageElement) {
    const bounds = pageElement?.getBoundingClientRect?.();
    if (!bounds) {
        return null;
    }

    const scale = Math.max(0.01, Number(pageElement.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
    return {
        pageIndex: Number(pageElement.getAttribute?.('data-page-index') || 0) || 0,
        x: ((Number(event.clientX || 0) || 0) - bounds.left) / scale,
        y: ((Number(event.clientY || 0) || 0) - bounds.top) / scale,
    };
}

function now() {
    return Number(globalThis.performance?.now?.() || Date.now()) || 0;
}

function roundMetric(value) {
    return Math.round((Number(value) || 0) * 100) / 100;
}

function scheduleFrame(document, callback) {
    const view = document?.defaultView || globalThis.window || globalThis;
    if (typeof view?.requestAnimationFrame === 'function') {
        view.requestAnimationFrame(callback);
        return;
    }

    setTimeout(callback, 16);
}

function blockAtPoint(selectionLayout, pageIndex, x, y) {
    const blocks = selectionLayout?.blocks || [];

    // Page-break markers lay out as zero-height lines and neighbouring paragraph rects overlap
    // them, so a plain first-match scan can never hit one. Give breaks a padded first-pass band
    // so right-clicking the visible marker resolves the page-break block.
    const pageBreakPad = 6;
    for (const block of blocks) {
        if (String(block?.type || '').toLowerCase() !== 'pagebreak') {
            continue;
        }

        const rect = block?.rect;
        if (!rect || Number(block?.pageIndex || 0) !== Number(pageIndex || 0)) {
            continue;
        }

        const left = Number(rect.x || 0) || 0;
        const top = Number(rect.y || 0) || 0;
        const width = Math.max(1, Number(rect.width || 0) || 0);
        const height = Math.max(1, Number(rect.height || 0) || 0);
        if (x >= left && x <= left + width && y >= top - pageBreakPad && y <= top + height + pageBreakPad) {
            return {
                blockId: String(block.blockId || block.id || ''),
                type: String(block.type || ''),
            };
        }
    }

    for (const block of blocks) {
        const rect = block?.rect;
        if (!rect || Number(block?.pageIndex || 0) !== Number(pageIndex || 0)) {
            continue;
        }

        const left = Number(rect.x || 0) || 0;
        const top = Number(rect.y || 0) || 0;
        const width = Math.max(1, Number(rect.width || 0) || 0);
        const height = Math.max(1, Number(rect.height || 0) || 0);
        if (x >= left && x <= left + width && y >= top && y <= top + height) {
            return {
                blockId: String(block.blockId || block.id || ''),
                type: String(block.type || ''),
            };
        }
    }

    return null;
}

function createInteropBridge(engine) {
    if (!engine || typeof engine.getSnapshot !== 'function') {
        throw new Error('CanvasDocumentEngine interop bridge requires an engine instance.');
    }

    return {
        ready() {
            return engine.getSnapshot().mounted;
        },
        snapshot() {
            return engine.getSnapshot();
        },
        focus() {
            return engine.focusInput();
        },
        destroy() {
            engine.destroy();
        },
    };
}
