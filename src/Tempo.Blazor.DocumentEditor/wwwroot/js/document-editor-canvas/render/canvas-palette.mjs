// The colours the canvas engine paints as chrome - the selection, the table range, the object frame and its handles, the caret, the IME underline,
// the table resize preview, the spelling squiggle and the header / footer edit frame - come from design tokens, never from a literal in the painter (redesign plan 146c7e1b, phase 15).
//
// THE TOKENS ARE CSS. _document-editor-canvas-chrome.css declares every `--tm-document-canvas-*` entry below on the editor root from the core tokens
// (color-mix over --tm-color-primary / --tm-color-danger / --tm-color-surface / --tm-color-text), so dark mode, a host's own `--tm-color-primary` and
// the forced-colors system colours (Highlight / Canvas / CanvasText) all reach the canvas through the cascade. This module is the one place that names them:
//
//   - canvasPaletteVar(key)          the `var(--token, fallback)` string a DOM overlay writes inline: the browser resolves it, so a theme flip repaints
//                                    the overlay with no JavaScript at all;
//   - resolveCanvasPalette(getStyle) the RESOLVED colours for the painters that draw on a <canvas> (it cannot read a var()): the squiggle;
//   - createCanvasPalette(...)       a cache of the resolved colours that re-resolves when the theme flips (data-theme / data-tm-theme / the tm-dark class /
//                                    the inline style on the root or any ancestor of it / prefers-color-scheme / forced-colors) and calls onChange ONLY when a colour really changed.
//
// The fallback column is the colour the engine painted before the tokens existed: it keeps the chrome visible when the stylesheet is not loaded (a host that
// forgot the link) and is the only place a colour literal of the canvas chrome may live.

/** key -> [custom property, fallback]. The fallback is the colour of the light theme with the stock primary colour. */
export const CANVAS_PALETTE_ENTRIES = Object.freeze({
    selectionFill: ['--tm-document-canvas-selection-fill', 'rgba(37, 99, 235, 0.28)'],
    tableRangeFill: ['--tm-document-canvas-table-range-fill', 'rgba(37, 99, 235, 0.16)'],
    tableRangeStroke: ['--tm-document-canvas-table-range-stroke', 'rgba(29, 78, 216, 0.62)'],
    tableResizeStroke: ['--tm-document-canvas-table-resize-stroke', 'rgba(29, 78, 216, 0.9)'],
    objectHandleStroke: ['--tm-document-canvas-object-handle-stroke', '#1d4ed8'],
    objectHandleFill: ['--tm-document-canvas-object-handle-fill', '#ffffff'],
    objectSelectionStroke: ['--tm-document-canvas-object-selection-stroke', 'rgba(29, 78, 216, 0.95)'],
    caret: ['--tm-document-canvas-caret', '#1d4ed8'],
    compositionUnderline: ['--tm-document-canvas-composition-underline', 'rgba(37, 99, 235, 0.92)'],
    squiggleSpelling: ['--tm-document-canvas-squiggle-spelling', '#dc2626'],
    headerFooterDim: ['--tm-document-canvas-header-footer-dim', 'rgba(107, 114, 128, 0.16)'],
    headerFooterFrame: ['--tm-document-canvas-header-footer-frame', 'rgba(37, 99, 235, 0.85)'],
    headerFooterLabelInk: ['--tm-document-canvas-header-footer-label-ink', '#2563eb'],
    headerFooterLabelFill: ['--tm-document-canvas-header-footer-label-fill', 'rgba(255, 255, 255, 0.92)'],
    // The ink of the note markers and back links of the reading reflow (phase 41): the canvas accent (a dark forced-colors step), which the stylesheet already keeps readable on the paper.
    noteInk: ['--tm-document-canvas-note-ink', '#1d4ed8'],
});

export const CANVAS_PALETTE_KEYS = Object.freeze(Object.keys(CANVAS_PALETTE_ENTRIES));

function entryFor(key) {
    const entry = CANVAS_PALETTE_ENTRIES[key];
    if (!entry) {
        throw new Error(`Unknown canvas palette key: ${key}`);
    }

    return entry;
}

/** The custom property that carries a palette colour. */
export function canvasPaletteToken(key) {
    return entryFor(key)[0];
}

/** The colour the engine used before the tokens (the fallback of the palette entry). */
export function canvasPaletteFallback(key) {
    return entryFor(key)[1];
}

/** The inline value of a DOM overlay: the token, degrading to the fallback when the stylesheet is not there. */
export function canvasPaletteVar(key) {
    const [token, fallback] = entryFor(key);
    return `var(${token}, ${fallback})`;
}

/**
 * The resolved palette. `getStyle(token)` returns the custom property's value (a string, empty when it is not declared); `resolveColor(css)` (optional)
 * turns whatever the token holds - a color-mix(), a system colour keyword - into a colour a canvas context accepts, or null when it cannot.
 * A token that is missing, blank or unresolvable degrades to its fallback, so the result always has every key.
 */
export function resolveCanvasPalette(getStyle, resolveColor = null) {
    const palette = {};
    for (const key of CANVAS_PALETTE_KEYS) {
        const [token, fallback] = CANVAS_PALETTE_ENTRIES[key];
        let value = '';
        try {
            value = String(getStyle?.(token) ?? '').trim();
        } catch {
            value = '';
        }

        if (value && typeof resolveColor === 'function') {
            value = resolveColor(value) || '';
        }

        palette[key] = value || fallback;
    }

    return palette;
}

/**
 * A resolver that asks the browser: a hidden element takes the colour and reports it computed (an rgb()/color() the canvas understands, a system colour
 * already mapped). forced-color-adjust: none, or the probe itself would be forced to CanvasText. Returns null for a value the browser refuses.
 */
export function createCssColorResolver(doc, getParent) {
    let probe = null;
    const resolve = css => {
        const view = doc?.defaultView;
        const parent = getParent?.() || doc?.body;
        if (!view?.getComputedStyle || !parent || typeof doc.createElement !== 'function') {
            return null;
        }

        if (!probe) {
            probe = doc.createElement('i');
            probe.setAttribute?.('aria-hidden', 'true');
            probe.style.cssText = 'display:none;forced-color-adjust:none';
        }

        if (probe.parentNode !== parent) {
            parent.appendChild(probe);
        }

        probe.style.color = '';
        probe.style.color = css;
        if (!probe.style.color) {
            return null;
        }

        return view.getComputedStyle(probe).color || null;
    };

    // The probe is a node in the document: it leaves with its owner.
    resolve.dispose = () => {
        probe?.remove?.();
        probe = null;
    };

    return resolve;
}

// What can change a token for the canvas: the theme attributes and the dark class of the root or of ANY ancestor of it (the demo puts data-theme on a shell
// div, a host may put tm-dark on a wrapper), and the inline style of <html>, <body> and the theme root (a host overriding --tm-color-primary there). The style of the nodes in
// between is not watched (a host that moves the engine under another parent calls the engine's refreshTheme()): the engine and the editor write their own custom properties into it all the time and none of them is a palette colour.
const THEME_ATTRIBUTES = ['class', 'data-theme', 'data-tm-theme'];
const ROOT_ATTRIBUTES = [...THEME_ATTRIBUTES, 'style'];
const THEME_ROOT_SELECTOR = '[data-theme],[data-tm-theme],.tm-dark';
const MEDIA_QUERIES = ['(prefers-color-scheme: dark)', '(forced-colors: active)'];

/**
 * The cache the canvas painters read. get() resolves lazily once and serves the same object until refresh(); attach() starts watching what can change a
 * token (the theme attributes, the class and the theme attributes of the root and of each of its ancestors, the inline style of <html> and <body>, the two media queries) and refreshes on any of it,
 * calling onChange(palette) only when the resolved colours differ - a class that toggles for an unrelated reason never repaints anything.
 *
 * Signals are coalesced: any number of them in one frame is ONE refresh. onThemeSignal() runs on every refresh BEFORE the colours are compared (a consumer
 * whose own cache depends on the theme - the presence ink follows the text colours, which are not palette tokens - drops it there).
 *
 * options: { document, getRoot, onChange, onThemeSignal, resolveColor, getComputedStyle, MutationObserver, matchMedia, requestAnimationFrame,
 * cancelAnimationFrame } - everything after resolveColor is the test seam.
 */
export function createCanvasPalette(options = {}) {
    const doc = options.document || globalThis.document;
    const view = doc?.defaultView || globalThis;
    const getRoot = typeof options.getRoot === 'function' ? options.getRoot : () => doc?.documentElement;
    const onChange = typeof options.onChange === 'function' ? options.onChange : null;
    const readComputed = options.getComputedStyle || view.getComputedStyle?.bind(view) || null;
    const ObserverCtor = options.MutationObserver || view.MutationObserver || globalThis.MutationObserver;
    const matchMedia = options.matchMedia || view.matchMedia?.bind(view) || null;
    const onThemeSignal = typeof options.onThemeSignal === 'function' ? options.onThemeSignal : null;
    const resolveColor = options.resolveColor === undefined ? createCssColorResolver(doc, getRoot) : options.resolveColor;
    const schedule = options.requestAnimationFrame || view.requestAnimationFrame?.bind(view) || null;
    const cancelSchedule = options.cancelAnimationFrame || view.cancelAnimationFrame?.bind(view) || null;
    let frame = 0;

    let current = null;
    let attached = false;
    const observers = [];
    const mediaLists = [];
    const mediaHandler = () => scheduleRefresh();

    function resolve() {
        const root = getRoot();
        const style = root && readComputed ? readComputed(root) : null;
        return resolveCanvasPalette(token => style?.getPropertyValue?.(token), resolveColor);
    }

    function get() {
        current ||= resolve();
        return current;
    }

    // A signal (a mutation, a media change) only SCHEDULES the refresh: a burst of them in one frame is one resolve.
    function scheduleRefresh() {
        if (frame || !attached) {
            return;
        }

        if (typeof schedule !== 'function') {
            refresh();
            return;
        }

        frame = schedule(() => {
            frame = 0;
            refresh();
        });
    }

    function refresh() {
        onThemeSignal?.();
        const next = resolve();
        const changed = current === null || CANVAS_PALETTE_KEYS.some(key => next[key] !== current[key]);
        current = next;
        if (changed && attached) {
            onChange?.(next);
        }

        return changed;
    }

    function attach() {
        if (attached) {
            return;
        }

        attached = true;
        const documentElement = doc?.documentElement;
        if (typeof ObserverCtor === 'function') {
            // One observer over the chain root -> <html>, each node on its own (no subtree): a class that toggles deep inside the page is not our business, and
            // a change that touches no colour repaints nothing anyway (refresh compares).
            const chain = [];
            for (let node = getRoot(); node; node = node.parentElement) {
                chain.push(node);
            }

            if (documentElement && !chain.includes(documentElement)) {
                chain.push(documentElement);
            }

            const themeRoot = getRoot()?.closest?.(THEME_ROOT_SELECTOR) || null;
            const observer = new ObserverCtor(() => scheduleRefresh());
            for (const node of chain) {
                const watchesStyle = node === documentElement || node === doc?.body || node === themeRoot;
                observer.observe(node, { attributes: true, attributeFilter: watchesStyle ? ROOT_ATTRIBUTES : THEME_ATTRIBUTES });
            }

            observers.push(observer);
        }

        if (typeof matchMedia === 'function') {
            for (const query of MEDIA_QUERIES) {
                try {
                    const list = matchMedia(query);
                    list?.addEventListener?.('change', mediaHandler);
                    mediaLists.push(list);
                } catch {
                    // a host without the query keeps the other triggers
                }
            }
        }
    }

    function dispose() {
        attached = false;
        if (frame) {
            cancelSchedule?.(frame);
            frame = 0;
        }

        resolveColor?.dispose?.();
        for (const observer of observers.splice(0)) {
            observer.disconnect?.();
        }

        for (const list of mediaLists.splice(0)) {
            list?.removeEventListener?.('change', mediaHandler);
        }

        current = null;
    }

    return { get, refresh, attach, dispose };
}
