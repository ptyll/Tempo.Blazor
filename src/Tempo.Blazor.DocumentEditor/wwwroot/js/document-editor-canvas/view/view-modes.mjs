import { applyZoomCommand, isZoomCommand, normalizeZoomMetrics, normalizeZoomState, ZOOM_PRESETS } from './zoom-controller.mjs';

// Phase 31 (DE-PHONE-READING-REFLOW): the text scale of a reflow (the pinch / zoom buttons of the reader) stays in a range where the column still holds
// words: the layout width is the column divided by this scale.
export const REFLOW_MIN_SCALE = 0.75;
export const REFLOW_MAX_SCALE = 3;

// The zoom commands that put the PAGE back (they fit or scale the paged page): they leave the reflow. The automatic-fit observer's `applyAutoFit` is not one
// of them - it is a no-op while the fit is off, which is what the reflow keeps it at.
const PAGED_ZOOM_COMMANDS = new Set(['fitpage', 'fitwidth', 'zoompagewidth', 'fittextcolumn', 'multiplepages', 'twopages', 'resetzoom', 'setautofit']);
const REFLOW_COMMANDS = new Set(['enterreflow', 'exitreflow', 'setreflow']);

export const CANVAS_VIEW_MODES = Object.freeze({
    PRINT: 'print',
    READING: 'reading',
    WEB: 'web',
    OUTLINE: 'outline',
});

export function createCanvasViewState(initial = {}) {
    return {
        viewMode: normalizeCanvasViewMode(initial.viewMode || initial.mode || CANVAS_VIEW_MODES.PRINT),
        zoom: normalizeZoomState(initial.zoom || initial),
        scrollAnchor: normalizeScrollAnchor(initial.scrollAnchor),
        printPreview: {
            active: initial.printPreview?.active === true,
        },
        reflow: {
            active: initial.reflow === true || initial.reflow?.active === true,
        },
    };
}

export function applyCanvasViewCommand(currentState = {}, commandId, argument = null, metrics = {}) {
    const normalized = normalizeViewCommand(commandId);
    const state = createCanvasViewState(currentState);

    if (REFLOW_COMMANDS.has(normalized)) {
        return applyReflowCommand(state, normalized, argument, metrics);
    }

    if (isZoomCommand(normalized)) {
        const zoomResult = applyZoomCommand(state.zoom, normalized, argument, normalizeZoomMetrics(metrics));
        if (!zoomResult.handled) {
            return { handled: false, changed: false, state };
        }

        // A paged zoom command puts the page back: it leaves the reflow (and was computed from the paged page, which is what the metrics describe).
        const leavesReflow = state.reflow.active && PAGED_ZOOM_COMMANDS.has(normalized);
        // The reader's text-size commands (pinch, ctrl+wheel, the buttons, a typed percent) stay in the reflow, clamped to the readable range.
        const inReflow = state.reflow.active && !leavesReflow;
        const zoom = inReflow ? clampReflowZoom(zoomResult.state) : zoomResult.state;
        const zoomChanged = inReflow
            ? (zoom.preset !== state.zoom.preset || Math.abs(zoom.scale - state.zoom.scale) > 0.0001 || zoom.autoFit !== state.zoom.autoFit)
            : zoomResult.changed;
        return {
            handled: true,
            changed: false,
            viewChanged: zoomChanged || leavesReflow,
            state: {
                ...state,
                zoom,
                reflow: { active: inReflow },
                scrollAnchor: normalizeScrollAnchor(argument?.scrollAnchor || state.scrollAnchor),
            },
            operation: 'zoom',
            zoom,
        };
    }

    if (normalized === 'setviewmode' || normalized === 'viewmode') {
        return setViewMode(state, argument?.mode || argument?.viewMode || argument);
    }

    if (normalized === 'printlayout') {
        return setViewMode(state, CANVAS_VIEW_MODES.PRINT);
    }

    if (normalized === 'readingmode' || normalized === 'readmode') {
        return setViewMode(state, CANVAS_VIEW_MODES.READING);
    }

    if (normalized === 'weblayout' || normalized === 'webmode') {
        return setViewMode(state, CANVAS_VIEW_MODES.WEB);
    }

    if (normalized === 'outlineview' || normalized === 'outlinemode') {
        return setViewMode(state, CANVAS_VIEW_MODES.OUTLINE);
    }

    if (normalized === 'openprintpreview' || normalized === 'printpreview') {
        const next = {
            ...state,
            printPreview: { active: true },
        };
        return viewResult(state, next, 'printPreview');
    }

    if (normalized === 'closeprintpreview') {
        const next = {
            ...state,
            printPreview: { active: false },
        };
        return viewResult(state, next, 'printPreview');
    }

    if (normalized === 'printdocument' || normalized === 'print') {
        const next = {
            ...state,
            printPreview: { active: true, printRequested: true },
        };
        return {
            ...viewResult(state, next, 'print'),
            printRequested: true,
        };
    }

    return { handled: false, changed: false, state };
}

// enterReflow / setReflow({ active: true }): the text is laid out at the column width, the scale is the reader's text size (1) and nothing is fitted.
// exitReflow / setReflow({ active: false }): the PAGED page again at a reader's 100 percent (the 100 % entry of the zoom pill); the other way back is a
// paged zoom command (Fit page = resetZoom), which leaves the reflow by itself.
function applyReflowCommand(state, normalized, argument, metrics) {
    const wantsActive = normalized === 'enterreflow'
        ? true
        : normalized === 'exitreflow'
            ? false
            : (argument === true || argument?.active === true);
    const scale = wantsActive ? clampReflowScale(Number(argument?.scale) || 1) : 1;
    const zoom = normalizeZoomState({ preset: ZOOM_PRESETS.CUSTOM, scale, autoFit: 'off' });
    const next = { ...state, zoom, reflow: { active: wantsActive } };
    const changed = state.reflow.active !== wantsActive
        || Math.abs(state.zoom.scale - zoom.scale) > 0.0001
        || state.zoom.autoFit !== 'off'
        || state.zoom.preset !== zoom.preset;
    return {
        handled: true,
        changed: false,
        viewChanged: changed,
        state: next,
        operation: 'reflow',
        zoom,
        metrics: normalizeZoomMetrics(metrics),
    };
}

function clampReflowScale(scale) {
    return Math.round(Math.max(REFLOW_MIN_SCALE, Math.min(REFLOW_MAX_SCALE, Number(scale) || 1)) * 1000) / 1000;
}

function clampReflowZoom(zoom) {
    return normalizeZoomState({ preset: ZOOM_PRESETS.CUSTOM, scale: clampReflowScale(zoom.scale), autoFit: 'off' });
}

export function isCanvasViewModeCommand(commandId) {
    const normalized = normalizeViewCommand(commandId);
    return isZoomCommand(normalized) || REFLOW_COMMANDS.has(normalized) || [
        'setviewmode',
        'viewmode',
        'printlayout',
        'readingmode',
        'readmode',
        'weblayout',
        'webmode',
        'outlineview',
        'outlinemode',
        'openprintpreview',
        'printpreview',
        'closeprintpreview',
        'printdocument',
        'print',
    ].includes(normalized);
}

export function queryCanvasViewCommandState(state = {}) {
    const current = createCanvasViewState(state);
    const mode = current.viewMode;
    return {
        commands: {
            setViewMode: commandState(false, mode),
            printLayout: commandState(mode === CANVAS_VIEW_MODES.PRINT, CANVAS_VIEW_MODES.PRINT),
            readingMode: commandState(mode === CANVAS_VIEW_MODES.READING, CANVAS_VIEW_MODES.READING),
            webLayout: commandState(mode === CANVAS_VIEW_MODES.WEB, CANVAS_VIEW_MODES.WEB),
            outlineView: commandState(mode === CANVAS_VIEW_MODES.OUTLINE, CANVAS_VIEW_MODES.OUTLINE),
            setZoom: commandState(false, current.zoom.percent),
            fitPage: commandState(current.zoom.preset === ZOOM_PRESETS.FIT_PAGE, current.zoom.percent),
            fitWidth: commandState(current.zoom.preset === ZOOM_PRESETS.FIT_WIDTH, current.zoom.percent),
            multiplePages: commandState(current.zoom.preset === ZOOM_PRESETS.MULTIPLE_PAGES, current.zoom.percent),
            enterReflow: commandState(current.reflow.active === true, current.reflow.active === true),
            openPrintPreview: commandState(current.printPreview.active === true, current.printPreview.active === true),
            printDocument: commandState(false, current.printPreview.active === true),
        },
        view: {
            viewMode: mode,
            mode,
            toolbarHidden: mode === CANVAS_VIEW_MODES.READING,
            zoom: current.zoom,
            zoomPercent: current.zoom.percent,
            zoomPreset: current.zoom.preset,
            zoomAutoFit: current.zoom.autoFit,
            scrollAnchor: current.scrollAnchor,
            printPreview: {
                active: current.printPreview.active === true,
            },
            reflow: { active: current.reflow.active === true },
            zoomReflow: current.reflow.active === true,
        },
    };
}

export function normalizeCanvasViewMode(value) {
    const normalized = String(value || '').replace(/[\s_-]/g, '').toLowerCase();
    if (normalized === 'reading' || normalized === 'read') {
        return CANVAS_VIEW_MODES.READING;
    }

    if (normalized === 'web' || normalized === 'weblayout') {
        return CANVAS_VIEW_MODES.WEB;
    }

    if (normalized === 'outline' || normalized === 'outlineview') {
        return CANVAS_VIEW_MODES.OUTLINE;
    }

    return CANVAS_VIEW_MODES.PRINT;
}

export function viewPresentation(state = {}) {
    const current = createCanvasViewState(state);
    // Phase 31: the galley of a reflow is one continuous sheet - its chunks touch, and a frame around each would show the seams.
    if (current.reflow.active) {
        return {
            mode: current.viewMode,
            toolbarHidden: current.viewMode === CANVAS_VIEW_MODES.READING,
            reflow: true,
            rootGap: 0,
            rootPadding: 12,
            // The galley is the whole width of the column: the stage pads nothing on the sides (the paper reaches the edges, no island on the workspace).
            rootPaddingInline: 0,
            pageShadow: 'none',
            pageBorder: 'none',
        };
    }

    if (current.viewMode === CANVAS_VIEW_MODES.READING) {
        return {
            mode: current.viewMode,
            toolbarHidden: true,
            rootGap: 16,
            rootPadding: 16,
            pageShadow: '0 8px 20px rgba(15, 23, 42, 0.10)',
            pageBorder: '1px solid rgba(148, 163, 184, 0.32)',
        };
    }

    if (current.viewMode === CANVAS_VIEW_MODES.WEB) {
        return {
            mode: current.viewMode,
            toolbarHidden: false,
            rootGap: 12,
            rootPadding: 18,
            pageShadow: 'none',
            pageBorder: '1px solid rgba(148, 163, 184, 0.28)',
        };
    }

    if (current.viewMode === CANVAS_VIEW_MODES.OUTLINE) {
        return {
            mode: current.viewMode,
            toolbarHidden: false,
            rootGap: 18,
            rootPadding: 20,
            pageShadow: '0 10px 24px rgba(15, 23, 42, 0.12)',
            pageBorder: '1px dashed rgba(79, 70, 229, 0.42)',
        };
    }

    return {
        mode: current.viewMode,
        toolbarHidden: false,
        rootGap: 24,
        rootPadding: 24,
        // Tokens first (dark mode swaps them: a light page on a dark workspace is told apart by the 1px outline and the dark-aware shadow); the literal is only the
        // fallback of a host without the design tokens.
        pageShadow: 'var(--tm-shadow-lg, 0 14px 34px rgba(15, 23, 42, 0.18))',
        pageBorder: '1px solid var(--tm-border-color, rgba(148, 163, 184, 0.45))',
    };
}

function setViewMode(state, mode) {
    const next = {
        ...state,
        viewMode: normalizeCanvasViewMode(mode),
    };
    return viewResult(state, next, 'viewMode');
}

function viewResult(before, after, operation) {
    const changed = JSON.stringify(before) !== JSON.stringify(after);
    return {
        handled: true,
        changed: false,
        viewChanged: changed,
        state: after,
        operation,
    };
}

function normalizeViewCommand(commandId) {
    return String(commandId || '').replace(/[\s_-]/g, '').toLowerCase();
}

function normalizeScrollAnchor(value) {
    if (!value || typeof value !== 'object') {
        return null;
    }

    return {
        pageIndex: Number(value.pageIndex || 0) || 0,
        blockId: String(value.blockId || ''),
        offset: Number(value.offset || 0) || 0,
        viewportTop: Number(value.viewportTop || 0) || 0,
    };
}

function commandState(active, value) {
    return {
        disabled: false,
        active: active === true,
        mixed: false,
        value,
        state: active === true ? 'active' : 'inactive',
    };
}
