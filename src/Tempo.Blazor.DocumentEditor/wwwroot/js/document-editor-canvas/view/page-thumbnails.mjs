// Fáze 16 (plan 146c7e1b): the real page thumbnails of TmDocumentPageNavigator, and the navigator's keyboard.
//
// Blazor renders only an EMPTY `<span class="tm-document-page-navigator__thumbnail" data-page-index>` per page (with an @key); this module owns
// everything inside it - one JS-owned <canvas> per thumbnail, painted straight from the engine's CURRENT display list through the same
// renderer the page export uses (`renderDisplayListPageToCanvas`: printable layers only, never the caret/selection/diagnostics, never the canvas
// palette), at a small scale. No data URL ever crosses the interop boundary.
//
// The scheduler is what keeps a 100+ page document responsive:
//   - lazy: an IntersectionObserver rooted at the navigator's own scroller (one screen of margin above and below) decides which slots matter;
//   - bounded: a queue painted at most `batchSize` (2) pages per idle callback / animation frame, the pages nearest the middle of what the reader
//     sees first, and never a page that the cap of `maxPainted` live canvases would give back at once;
//   - honest: a page is painted only when its layout is COMPLETE. While the engine still lays the document out progressively, the last laid page may
//     still be filling and the later ones do not exist: they stay `pending` (the placeholder) and paint when the next full render completes them;
//   - cached: a painted page keeps its canvas until its content FINGERPRINT (a hash of its printable commands) changes - a scroll back to a page,
//     a repaint of the editor and an edit on another page paint nothing. The fingerprint is computed in `paint()` (never in the engine listener);
//   - invalidating only what changed: the engine reports every full render, a trailing debounce (300 ms, with a max wait) waits for the typing to
//     pause, then RECONCILE only queues the visible pages; `paint()` compares the fingerprint and repaints just the pages that really changed;
//   - released: a slot that leaves the window gives its canvas back (backing store zeroed, a few canvases pooled);
//   - resized: one ResizeObserver on the navigator re-queues the visible pages when the column width changes (a page whose slot had no width yet
//     is painted then, a page whose slot is more than 25 % off its painted scale is repainted).
// A page the display list does not have, an unfinished one or a paint that throws keeps today's CSS placeholder.
//
// The slot carries the observable state for hosts and tests: `data-thumbnail-state` (pending | painted | missing | failed) and
// `data-thumbnail-revision` (how many times THIS page was painted). The module also owns two navigator behaviours that need the DOM and work with
// or without painting (`config.paint === false` is the keys-only session of a host that keeps the placeholder): the arrow / Home / End focus moves
// between the page buttons (Up/Down step by the number of columns the grid really has, Left/Right by one, mirrored in a right-to-left list;
// preventDefault keeps the list from scrolling twice) and following the active page (`aria-current="page"`) inside the navigator's own region -
// never by calling focus() and never by scrolling an ancestor outside it.
//
// Everything environment-specific is injectable (`view`, `renderPage`, `scrollRoot`, the observers), so the logic runs under node tests with fakes.
import { EXPORT_LAYER_KINDS, renderDisplayListPageToCanvas } from '../render/page-image-export.mjs';

export const PAGE_THUMBNAIL_DEFAULTS = Object.freeze({
    // Backing-store caps: the device pixel ratio is capped at 2 and no thumbnail canvas is wider than 320 device pixels.
    maxDpr: 2,
    maxBackingWidth: 320,
    // Edit debounce: trailing, restarted by every render, but never later than maxWaitMs after the first unreported one.
    debounceMs: 300,
    maxWaitMs: 1500,
    // Alive canvases and pages painted per idle callback / frame.
    maxPainted: 30,
    batchSize: 2,
    // One screen of the navigator's scroller above and below the visible slots.
    rootMargin: '100% 0px',
    poolSize: 4,
    // false = the keys-only session: no observers, no painting, only the keyboard and the active-page follow.
    paint: true,
});

const SLOT_SELECTOR = '.tm-document-page-navigator__thumbnail[data-page-index]';
const ITEM_SELECTOR = '.tm-document-page-navigator__item';
// The navigator's own region: the scroll-root walk and the active-page follow never leave it.
const REGION_SELECTOR = '.tm-document-navigation, .tm-document-print-pages, .tm-document-side-panel, [data-region], .tm-modal, .tm-document-editor';
const PRINTABLE_LAYERS = new Set(EXPORT_LAYER_KINDS);
const MOVE_KEYS = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']);
const MAX_FINGERPRINT_DEPTH = 6;
const FULL_TEXT_LIMIT = 4096;
const URL_KEYS = /^(src|url|href|dataurl|data|imagesrc|source)$/i;

// ── fingerprint ─────────────────────────────────────────────────────────────

function mixInt(hash, value) {
    return Math.imul((hash ^ (value | 0)) >>> 0, 16777619) >>> 0;
}

function mixRange(hash, text, from, to, step) {
    let next = hash;
    for (let index = from; index < to; index += step) {
        next = mixInt(next, text.charCodeAt(index));
    }

    return next;
}

// Text is hashed in full up to 4 KB (every character of a paragraph run counts: a same-length edit in the middle must repaint); a longer text is hashed
// at both ends and sampled between. An image source (a data URL can be megabytes) is identified by its length and both ends only.
function mixString(hash, text, key) {
    const length = text.length;
    let next = mixInt(hash, length);
    if (URL_KEYS.test(key || '') || text.startsWith('data:')) {
        if (length <= 256) {
            return mixRange(next, text, 0, length, 1);
        }

        return mixRange(mixRange(next, text, 0, 128, 1), text, length - 128, length, 1);
    }

    if (length <= FULL_TEXT_LIMIT) {
        return mixRange(next, text, 0, length, 1);
    }

    next = mixRange(next, text, 0, 2048, 1);
    next = mixRange(next, text, 2048, length - 2048, 64);
    return mixRange(next, text, length - 2048, length, 1);
}

function mixValue(hash, value, depth, key) {
    switch (typeof value) {
        case 'number':
            // Hundredths of a pixel: a sub-pixel jitter of the layout is not a visible change of a 100 px thumbnail.
            return mixInt(hash, Number.isFinite(value) ? Math.round(value * 100) : 7);
        case 'string':
            return mixString(hash, value, key);
        case 'boolean':
            return mixInt(hash, value ? 11 : 13);
        case 'object': {
            if (value === null) {
                return mixInt(hash, 17);
            }

            if (depth >= MAX_FINGERPRINT_DEPTH) {
                return hash;
            }

            if (Array.isArray(value)) {
                let next = mixInt(hash, value.length + 19);
                const limit = Math.min(value.length, 256);
                for (let index = 0; index < limit; index += 1) {
                    next = mixValue(next, value[index], depth + 1, key);
                }

                return next;
            }

            let next = hash;
            for (const name of Object.keys(value)) {
                // `sequence` is the position of the command in the whole document list: an edit on page 1 renumbers every later page.
                if (name === 'sequence') {
                    continue;
                }

                next = mixValue(mixString(next, name, ''), value[name], depth + 1, name);
            }

            return next;
        }
        default:
            return hash;
    }
}

/// A stable hash of the printable commands of one page plus its size: equal when a page would paint the same pixels.
export function fingerprintPage(page, commands) {
    let hash = 2166136261;
    hash = mixValue(hash, Number(page?.width) || 0, 0, 'width');
    hash = mixValue(hash, Number(page?.height) || 0, 0, 'height');
    for (const command of commands) {
        hash = mixValue(hash, command, 0, '');
    }

    return `${hash.toString(36)}:${commands.length}`;
}

// ── display list grouping (once per display list) ──────────────────────────

const groupCache = new WeakMap();

/// Groups the printable commands of a display list by page index, once per display list object. `lastPageIndex` is the last page the layout has laid.
export function groupDisplayList(displayList) {
    if (!displayList || typeof displayList !== 'object') {
        return { pages: new Map(), commands: new Map(), lastPageIndex: -1, complete: true };
    }

    const cached = groupCache.get(displayList);
    if (cached) {
        return cached;
    }

    const pages = new Map();
    let lastPageIndex = -1;
    (Array.isArray(displayList.pages) ? displayList.pages : []).forEach((page, ordinal) => {
        const index = Number(page?.index ?? ordinal) || 0;
        pages.set(index, page);
        lastPageIndex = Math.max(lastPageIndex, index);
    });
    const commands = new Map();
    for (const command of Array.isArray(displayList.commands) ? displayList.commands : []) {
        if (!PRINTABLE_LAYERS.has(command.layer)) {
            continue;
        }

        const pageIndex = Number(command.pageIndex) || 0;
        const list = commands.get(pageIndex);
        if (list) {
            list.push(command);
        } else {
            commands.set(pageIndex, [command]);
        }
    }

    const grouped = { pages, commands, lastPageIndex, complete: displayList.layoutComplete !== false };
    groupCache.set(displayList, grouped);
    return grouped;
}

// ── the scheduler ───────────────────────────────────────────────────────────

/// Attaches the thumbnails to a navigator root. Options:
///   root          the navigator element that holds the thumbnail spans
///   getDisplayList() -> the engine's current display list (or null)
///   subscribe(listener) -> unsubscribe; the listener is called after every full engine render
///   view          the window (injectable: observers, requestIdleCallback, requestAnimationFrame, timers, getComputedStyle, devicePixelRatio)
///   document      the owner document (canvas factory)
///   scrollRoot    the navigator's scroller (resolved inside the navigator's region when omitted)
///   renderPage    (displayList, pageIndex, options) -> render result (defaults to the export renderer)
///   config        overrides of PAGE_THUMBNAIL_DEFAULTS
export function createPageThumbnails(options = {}) {
    const root = options.root;
    if (!root || typeof root.querySelectorAll !== 'function') {
        return createInertSession();
    }

    const config = { ...PAGE_THUMBNAIL_DEFAULTS, ...(options.config || {}) };
    const painting = config.paint !== false;
    const doc = options.document || root.ownerDocument || globalThis.document;
    const view = options.view || doc?.defaultView || globalThis;
    const getDisplayList = typeof options.getDisplayList === 'function' ? options.getDisplayList : () => null;
    const renderPage = typeof options.renderPage === 'function' ? options.renderPage : renderDisplayListPageToCanvas;
    const IntersectionObserverCtor = options.IntersectionObserver !== undefined ? options.IntersectionObserver : view.IntersectionObserver;
    const MutationObserverCtor = options.MutationObserver !== undefined ? options.MutationObserver : view.MutationObserver;
    const ResizeObserverCtor = options.ResizeObserver !== undefined ? options.ResizeObserver : view.ResizeObserver;
    const setTimer = (view.setTimeout || globalThis.setTimeout).bind(view);
    const clearTimer = (view.clearTimeout || globalThis.clearTimeout).bind(view);
    // The navigator's own scroller, when it really scrolls INSIDE its region: a column that grows to the height of its list (a flowing editor, a sheet
    // that fits) has no scroller and the page / viewport is what moves, so the observer is rooted at the viewport then. Re-resolved whenever the slots
    // or the size of the navigator change - and never above the region (an outer scroller of the host page is not ours to read or to write).
    const rootIsFixed = options.scrollRoot !== undefined;
    let scrollRoot = rootIsFixed ? options.scrollRoot : resolveScrollRoot(root, view);

    const states = new Map(); // slot element -> state
    const visible = new Set(); // states inside the window
    const queue = new Set(); // states waiting for a paint
    const pool = [];
    const stats = { paints: 0, cacheHits: 0, releases: 0, reconciles: 0, failures: 0 };
    let destroyed = false;
    let pumpHandle = null;
    let debounceTimer = 0;
    let maxWaitTimer = 0;
    let lastReconciledList = null;

    const createIntersection = () => (painting && typeof IntersectionObserverCtor === 'function'
        ? new IntersectionObserverCtor(entries => onIntersect(entries), { root: scrollRoot || null, rootMargin: config.rootMargin })
        : null);
    let intersection = createIntersection();

    const unsubscribe = painting && typeof options.subscribe === 'function' ? options.subscribe(() => onEngineRender()) : null;
    const mutations = typeof MutationObserverCtor === 'function'
        ? new MutationObserverCtor(records => onMutations(records))
        : null;
    mutations?.observe(root, { childList: true, subtree: true, attributes: true, attributeFilter: ['aria-current'] });
    const resize = painting && typeof ResizeObserverCtor === 'function'
        ? new ResizeObserverCtor(() => onResize())
        : null;
    resize?.observe(root);
    const onKeyDown = event => handleKeyDown(event);
    root.addEventListener?.('keydown', onKeyDown, true);

    if (painting) {
        scanSlots();
    }

    followActive();

    // ── slots ────────────────────────────────────────────────────────────────

    // A new scroller (the list started to overflow, a layout moved it) needs a new observer: IntersectionObserver cannot change its root. The new
    // observer reports every slot once, so the visible set and the queue rebuild themselves from its first callback.
    function ensureScrollRoot() {
        if (rootIsFixed || destroyed) {
            return;
        }

        const next = resolveScrollRoot(root, view);
        if (next === scrollRoot) {
            return;
        }

        scrollRoot = next;
        if (!painting) {
            return;
        }

        intersection?.disconnect();
        intersection = createIntersection();
        visible.clear();
        queue.clear();
        for (const slot of states.keys()) {
            intersection?.observe(slot);
        }
    }

    function scanSlots() {
        ensureScrollRoot();
        const found = new Set(Array.from(root.querySelectorAll(SLOT_SELECTOR)));
        for (const [slot, state] of states) {
            if (!found.has(slot)) {
                release(state);
                queue.delete(state);
                visible.delete(state);
                intersection?.unobserve(slot);
                states.delete(slot);
            }
        }

        for (const slot of found) {
            if (states.has(slot)) {
                continue;
            }

            const pageIndex = Number(slot.getAttribute('data-page-index')) || 0;
            const state = { slot, pageIndex, canvas: null, fingerprint: '', scale: 0, revision: 0, capped: false };
            states.set(slot, state);
            if (!slot.getAttribute('data-thumbnail-state')) {
                slot.setAttribute('data-thumbnail-state', 'pending');
            }

            if (intersection) {
                intersection.observe(slot);
            } else {
                // No IntersectionObserver: every slot counts as visible, the cap still bounds the live canvases.
                visible.add(state);
                enqueue(state);
            }
        }
    }

    function onMutations(records) {
        if (destroyed) {
            return;
        }

        let structural = false;
        let activeChanged = false;
        for (const record of records || []) {
            if (record.type === 'attributes') {
                activeChanged = true;
            } else if (!isOwnCanvasChange(record)) {
                structural = true;
            }
        }

        if (structural && painting) {
            scanSlots();
            schedulePump();
        }

        // Only a change of the ACTIVE PAGE moves the list. A structural change must not: the canvases this module appends are structural changes
        // too, and following the active page on each of them would drag the list back while the reader scrolls it.
        if (activeChanged) {
            followActive();
        }
    }

    // The canvases this module adds and removes inside a slot are not news for Blazor's list.
    function isOwnCanvasChange(record) {
        const nodes = [...Array.from(record.addedNodes || []), ...Array.from(record.removedNodes || [])];
        return nodes.length > 0 && nodes.every(node => String(node?.nodeName || '').toUpperCase() === 'CANVAS');
    }

    function onIntersect(entries) {
        if (destroyed) {
            return;
        }

        for (const entry of entries || []) {
            const state = states.get(entry.target);
            if (!state) {
                continue;
            }

            if (entry.isIntersecting) {
                visible.add(state);
                enqueue(state);
            } else {
                visible.delete(state);
                queue.delete(state);
                state.capped = false;
                release(state);
            }
        }

        retryCapped();
        schedulePump();
    }

    // The column of the navigator changed size (a splitter, a layout switch): the scroller may have changed, a slot that had no width has one now, a
    // slot that is much wider or narrower than its painted scale needs a new picture.
    function onResize() {
        if (destroyed) {
            return;
        }

        ensureScrollRoot();
        for (const state of visible) {
            enqueue(state);
        }

        schedulePump();
    }

    // A visible page the cap turned away is painted as soon as room appears (another page left the window).
    function retryCapped() {
        let painted = 0;
        for (const state of states.values()) {
            if (state.canvas) {
                painted += 1;
            }
        }

        for (const state of visible) {
            if (state.capped && painted < config.maxPainted) {
                state.capped = false;
                painted += 1;
                enqueue(state);
            }
        }
    }

    // ── queue + pump ─────────────────────────────────────────────────────────

    function enqueue(state) {
        if (state.capped) {
            return;
        }

        queue.add(state);
        schedulePump();
    }

    function schedulePump() {
        if (destroyed || pumpHandle !== null || queue.size === 0) {
            return;
        }

        const idle = view.requestIdleCallback;
        if (typeof idle === 'function') {
            pumpHandle = { kind: 'idle', id: idle.call(view, runPump, { timeout: 250 }) };
        } else if (typeof view.requestAnimationFrame === 'function') {
            pumpHandle = { kind: 'frame', id: view.requestAnimationFrame(runPump) };
        } else {
            pumpHandle = { kind: 'timer', id: setTimer(runPump, 16) };
        }
    }

    function cancelPump() {
        if (pumpHandle === null) {
            return;
        }

        if (pumpHandle.kind === 'idle') {
            view.cancelIdleCallback?.call(view, pumpHandle.id);
        } else if (pumpHandle.kind === 'frame') {
            view.cancelAnimationFrame?.call(view, pumpHandle.id);
        } else {
            clearTimer(pumpHandle.id);
        }

        pumpHandle = null;
    }

    // How far a slot is from the middle of what the reader sees: the real geometry when the slots have one, the page-index distance from the middle of
    // the window otherwise (a navigator that is not laid out yet, a test).
    function distanceFromMiddle(state, fallbackCenter) {
        const rect = state.slot.getBoundingClientRect?.();
        if (rect && (rect.height > 0 || rect.width > 0)) {
            const area = scrollRoot?.getBoundingClientRect?.();
            const middle = area && area.height > 0 ? (area.top + area.bottom) / 2 : (Number(view.innerHeight) || 0) / 2;
            return Math.abs((rect.top + rect.bottom) / 2 - middle);
        }

        return Math.abs(state.pageIndex - fallbackCenter);
    }

    function fallbackCenterIndex() {
        const indexes = Array.from(visible).map(state => state.pageIndex).sort((a, b) => a - b);
        return indexes.length > 0 ? indexes[Math.floor(indexes.length / 2)] : 0;
    }

    // The pages that may hold a canvas: the `maxPainted` nearest the middle of the view. A visible page outside that set is not painted at all (it
    // would be given back at once) and a painted one that fell outside it is released.
    function allowedStates() {
        if (visible.size <= config.maxPainted) {
            return null;
        }

        const center = fallbackCenterIndex();
        return new Set(Array.from(visible)
            .sort((a, b) => distanceFromMiddle(a, center) - distanceFromMiddle(b, center) || a.pageIndex - b.pageIndex)
            .slice(0, config.maxPainted));
    }

    function runPump() {
        pumpHandle = null;
        if (destroyed) {
            return;
        }

        const allowed = allowedStates();
        // Without geometry (a navigator that is not laid out yet) the order is simply the page order.
        const batch = Array.from(queue)
            .sort((a, b) => distanceFromMiddle(a, 0) - distanceFromMiddle(b, 0) || a.pageIndex - b.pageIndex)
            .slice(0, Math.max(1, config.batchSize));
        for (const state of batch) {
            queue.delete(state);
            if (!visible.has(state) || states.get(state.slot) !== state) {
                continue;
            }

            if (allowed && !allowed.has(state)) {
                // Over the cap: it stays the placeholder until another page leaves the window.
                state.capped = true;
                continue;
            }

            paint(state);
        }

        if (allowed) {
            for (const state of states.values()) {
                if (state.canvas && !allowed.has(state)) {
                    release(state);
                    state.capped = true;
                }
            }
        }

        schedulePump();
    }

    // ── paint / cache / release ─────────────────────────────────────────────

    function paint(state) {
        const displayList = getDisplayList();
        const grouped = groupDisplayList(displayList);
        const page = grouped.pages.get(state.pageIndex);
        // An unfinished layout: the last laid page may still be filling and the later ones do not exist yet - never a half picture of a page.
        const unfinished = !grouped.complete && (!page || state.pageIndex >= grouped.lastPageIndex);
        if (!page || unfinished) {
            release(state);
            setState(state, grouped.complete ? 'missing' : 'pending');
            return;
        }

        const width = Number(state.slot.clientWidth) || Number(state.slot.getBoundingClientRect?.().width) || 0;
        if (width <= 0) {
            // A hidden navigator (a closed sheet) or a slot that has no width yet: the resize observer queues it again when it has one.
            return;
        }

        const pageWidth = Math.max(1, Number(page.width) || 1);
        const pageHeight = Math.max(1, Number(page.height) || 1);
        const dpr = Math.min(config.maxDpr, Math.max(1, Number(view.devicePixelRatio) || 1));
        const scale = Math.max(0.01, Math.min((width * dpr) / pageWidth, config.maxBackingWidth / pageWidth));
        const commands = grouped.commands.get(state.pageIndex) || [];
        const fingerprint = fingerprintPage(page, commands);
        const sameScale = state.scale > 0 && Math.abs(state.scale - scale) / state.scale < 0.25;
        if (state.canvas && state.fingerprint === fingerprint && sameScale) {
            stats.cacheHits += 1;
            return;
        }

        const canvas = state.canvas || takeCanvas();
        try {
            renderPage(displayList, state.pageIndex, { scale, exactScale: true, canvas, pageCommands: commands });
        } catch {
            stats.failures += 1;
            if (!state.canvas) {
                recycle(canvas);
            }

            release(state);
            state.fingerprint = '';
            setState(state, 'failed');
            return;
        }

        if (canvas.parentNode !== state.slot) {
            state.slot.appendChild(canvas);
        }

        state.canvas = canvas;
        state.fingerprint = fingerprint;
        state.scale = scale;
        state.revision += 1;
        stats.paints += 1;
        state.slot.style?.setProperty?.('--tm-document-thumbnail-aspect', `${pageWidth} / ${pageHeight}`);
        state.slot.setAttribute('data-thumbnail-revision', String(state.revision));
        setState(state, 'painted');
    }

    function setState(state, value) {
        if (state.slot.getAttribute('data-thumbnail-state') !== value) {
            state.slot.setAttribute('data-thumbnail-state', value);
        }
    }

    function takeCanvas() {
        const pooled = pool.pop();
        if (pooled) {
            return pooled;
        }

        const canvas = doc.createElement('canvas');
        canvas.setAttribute?.('aria-hidden', 'true');
        return canvas;
    }

    function recycle(canvas) {
        canvas.parentNode?.removeChild?.(canvas);
        // Zeroing the size frees the backing store; a few empty canvases are kept to avoid allocation churn while scrolling.
        canvas.width = 0;
        canvas.height = 0;
        if (pool.length < config.poolSize) {
            pool.push(canvas);
        }
    }

    function release(state) {
        if (state.canvas) {
            recycle(state.canvas);
            state.canvas = null;
            state.fingerprint = '';
            state.scale = 0;
            stats.releases += 1;
        }

        if (state.slot.getAttribute('data-thumbnail-state') === 'painted') {
            setState(state, 'pending');
        }
    }

    // ── edits ────────────────────────────────────────────────────────────────

    function onEngineRender() {
        if (destroyed) {
            return;
        }

        if (debounceTimer) {
            clearTimer(debounceTimer);
        }

        debounceTimer = setTimer(() => {
            debounceTimer = 0;
            clearMaxWait();
            reconcile();
        }, config.debounceMs);
        if (!maxWaitTimer) {
            maxWaitTimer = setTimer(() => {
                maxWaitTimer = 0;
                if (debounceTimer) {
                    clearTimer(debounceTimer);
                    debounceTimer = 0;
                }

                reconcile();
            }, config.maxWaitMs);
        }
    }

    function clearMaxWait() {
        if (maxWaitTimer) {
            clearTimer(maxWaitTimer);
            maxWaitTimer = 0;
        }
    }

    // Queues the visible pages. It decides nothing: `paint()` compares the fingerprint, so an unchanged page costs a cache hit and a changed one a paint.
    // Pages outside the window hold no canvas.
    function reconcile() {
        if (destroyed) {
            return;
        }

        const displayList = getDisplayList();
        if (!displayList || displayList === lastReconciledList) {
            return;
        }

        lastReconciledList = displayList;
        stats.reconciles += 1;
        for (const state of visible) {
            enqueue(state);
        }
    }

    // ── keyboard + active page ───────────────────────────────────────────────

    // The number of columns the list really has: the items that share the top of the first one. A single row or a single column steps by one.
    function columnCount(items) {
        const first = items[0]?.getBoundingClientRect?.();
        if (!first) {
            return 1;
        }

        let columns = 0;
        for (const item of items) {
            const rect = item.getBoundingClientRect?.();
            if (rect && Math.abs(rect.top - first.top) < 4) {
                columns += 1;
            }
        }

        return columns > 1 && columns < items.length ? columns : 1;
    }

    function handleKeyDown(event) {
        if (destroyed || !event || event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
            return;
        }

        if (!MOVE_KEYS.has(event.key)) {
            return;
        }

        const target = event.target;
        const current = typeof target?.closest === 'function' ? target.closest(ITEM_SELECTOR) : null;
        if (!current || !root.contains?.(current)) {
            return;
        }

        const items = Array.from(root.querySelectorAll(ITEM_SELECTOR));
        const index = items.indexOf(current);
        if (index < 0 || items.length === 0) {
            return;
        }

        const rtl = (view.getComputedStyle?.(root)?.direction || '') === 'rtl';
        const columns = columnCount(items);
        let next = index;
        if (event.key === 'ArrowUp') {
            next = index - columns;
        } else if (event.key === 'ArrowDown') {
            next = index + columns;
        } else if (event.key === 'ArrowLeft') {
            next = rtl ? index + 1 : index - 1;
        } else if (event.key === 'ArrowRight') {
            next = rtl ? index - 1 : index + 1;
        } else if (event.key === 'Home') {
            next = 0;
        } else {
            next = items.length - 1;
        }

        // The keys belong to the list: without this the scroller also scrolls by a line and the focus move scrolls it again.
        event.preventDefault();
        if (next !== index && next >= 0 && next < items.length) {
            items[next].focus?.();
        }
    }

    // Keeps the active page inside the navigator's own scroller. Pure arithmetic on the two rectangles; the page and every other ancestor stay
    // where they are, and the focus is never touched (a reader typing in the document keeps the caret). The scroller is the one resolved INSIDE the
    // navigator's region, so an outer scroller of the host page is never written.
    function followActive() {
        if (!scrollRoot || typeof scrollRoot.getBoundingClientRect !== 'function') {
            return;
        }

        const active = root.querySelector?.(`${ITEM_SELECTOR}[aria-current="page"]`);
        if (!active || typeof active.getBoundingClientRect !== 'function') {
            return;
        }

        const container = scrollRoot.getBoundingClientRect();
        const item = active.getBoundingClientRect();
        if (item.height <= 0 || container.height <= 0) {
            return;
        }

        if (item.top < container.top) {
            scrollRoot.scrollTop += item.top - container.top;
        } else if (item.bottom > container.bottom) {
            scrollRoot.scrollTop += item.bottom - container.bottom;
        }
    }

    // ── teardown ─────────────────────────────────────────────────────────────

    function destroy() {
        if (destroyed) {
            return;
        }

        destroyed = true;
        cancelPump();
        if (debounceTimer) {
            clearTimer(debounceTimer);
            debounceTimer = 0;
        }

        clearMaxWait();
        intersection?.disconnect();
        mutations?.disconnect();
        resize?.disconnect();
        unsubscribe?.();
        root.removeEventListener?.('keydown', onKeyDown, true);
        for (const state of states.values()) {
            if (state.canvas) {
                state.canvas.parentNode?.removeChild?.(state.canvas);
                state.canvas.width = 0;
                state.canvas.height = 0;
                state.canvas = null;
            }

            state.slot.removeAttribute?.('data-thumbnail-state');
            state.slot.removeAttribute?.('data-thumbnail-revision');
            state.slot.style?.removeProperty?.('--tm-document-thumbnail-aspect');
        }

        states.clear();
        visible.clear();
        queue.clear();
        pool.length = 0;
    }

    return {
        destroy,
        /// Re-scans the slots and queues the visible pages (also what the debounce calls).
        refresh() {
            if (painting) {
                scanSlots();
                lastReconciledList = null;
                reconcile();
            }
        },
        /// Test-only: the numbers behind the budget tests (paints, cache hits, releases, reconciles, painted/queued/visible counts).
        getStats() {
            return {
                ...stats,
                painted: Array.from(states.values()).filter(state => state.canvas).length,
                queued: queue.size,
                visible: visible.size,
                slots: states.size,
                pooled: pool.length,
            };
        },
    };
}

function createInertSession() {
    return { destroy() {}, refresh() {}, getStats: () => ({ paints: 0, cacheHits: 0, releases: 0, reconciles: 0, failures: 0, painted: 0, queued: 0, visible: 0, slots: 0, pooled: 0 }) };
}

// The nearest ancestor of the navigator that really scrolls, searched only up to the navigator's own REGION (the left column, the print strip, the side
// panel, a modal, the editor): where the observer is rooted and the active page is kept. null when nothing in between overflows: the viewport is then
// the window. Without a known region (a standalone navigator) the whole ancestor chain is searched.
function resolveScrollRoot(root, view) {
    const compute = view.getComputedStyle || globalThis.getComputedStyle;
    if (typeof compute !== 'function') {
        return null;
    }

    let boundary = null;
    try {
        boundary = typeof root.closest === 'function' ? root.closest(REGION_SELECTOR) : null;
    } catch {
        boundary = null;
    }

    for (let element = root; element; element = element.parentElement) {
        let style = null;
        try {
            style = compute.call(view, element);
        } catch {
            return null;
        }

        const overflow = `${style?.overflowY || ''} ${style?.overflow || ''}`;
        if (/(auto|scroll|overlay)/.test(overflow) && element.scrollHeight > element.clientHeight + 1) {
            return element;
        }

        // The region itself was the last one to look at: whatever scrolls above it belongs to the host page.
        if (boundary && element === boundary) {
            return null;
        }
    }

    return null;
}
