import { asArray, asText, sortObject } from '../../document-editor/core/helpers.mjs';
import { caretRectForPosition } from '../selection/selection-controller.mjs';
import { createCssColorResolver } from '../render/canvas-palette.mjs';

// The two ink tokens a label may use. Which one reads better on the colour of a user depends on that colour AND on the theme (the text ink is light in a dark
// theme), so the contrast is measured on the RESOLVED colours; the contrast token of the primary colour is the fallback when a colour cannot be resolved.
export const PRESENCE_INK_CANDIDATES = ['var(--tm-color-text)', 'var(--tm-color-primary-contrast)'];

export function presenceInkFor(background, resolve) {
    const back = resolve(background);
    const inks = PRESENCE_INK_CANDIDATES.map(candidate => ({ candidate, color: resolve(candidate) }));
    if (!back || inks.some(ink => !ink.color)) {
        return PRESENCE_INK_CANDIDATES[1];
    }

    const contrast = (a, b) => {
        const [lighter, darker] = relativeLuminance(a) >= relativeLuminance(b) ? [a, b] : [b, a];
        return (relativeLuminance(lighter) + 0.05) / (relativeLuminance(darker) + 0.05);
    };
    return inks.reduce((best, ink) => (contrast(back, ink.color) > contrast(back, best.color) ? ink : best)).candidate;
}

/**
 * presenceInkFor, cached by the user's colour. Presence runs inside every render, and the ink is a function of the colour and the THEME only (it measures
 * three resolved colours: three getComputedStyle reads), so it is computed once per colour; clear() when the theme changes.
 */
export function createPresenceInkCache(resolve) {
    const inks = new Map();
    return {
        get(background) {
            const key = String(background);
            let ink = inks.get(key);
            if (ink === undefined) {
                ink = presenceInkFor(background, resolve);
                inks.set(key, ink);
            }

            return ink;
        },
        clear() {
            inks.clear();
        },
    };
}

function relativeLuminance([r, g, b]) {
    const channel = value => {
        const c = value / 255;
        return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
    };
    return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
}

export function parseCssColor(css) {
    const raw = String(css ?? '').trim();
    let match = /^#([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(raw);
    if (match) {
        const hex = match[1].length === 3 ? [...match[1]].map(c => c + c).join('') : match[1];
        return [0, 2, 4].map(i => parseInt(hex.slice(i, i + 2), 16));
    }

    match = /^rgba?\(\s*([\d.]+)[\s,]+([\d.]+)[\s,]+([\d.]+)/i.exec(raw);
    if (match) {
        return [match[1], match[2], match[3]].map(Number);
    }

    match = /^hsla?\(\s*([\d.]+)[\s,]+([\d.]+)%[\s,]+([\d.]+)%/i.exec(raw);
    if (match) {
        const h = Number(match[1]) % 360;
        const sat = Number(match[2]) / 100;
        const light = Number(match[3]) / 100;
        const k = n => (n + h / 30) % 12;
        const a = sat * Math.min(light, 1 - light);
        const f = n => light - a * Math.max(-1, Math.min(k(n) - 3, Math.min(9 - k(n), 1)));
        return [f(0), f(8), f(4)].map(v => Math.round(v * 255));
    }

    return null;
}

export function createCanvasPresenceOverlay(options = {}) {
    const doc = options.document || globalThis.document;
    const root = doc.createElement('div');
    root.className = 'tm-document-canvas-presence';
    root.setAttribute('data-testid', 'document-canvas-presence-overlay');
    root.setAttribute('aria-hidden', 'true');
    // Presence (remote caret/label) is purely decorative — it must NOT capture pointer events, otherwise a
    // remote collaborator's caret sitting at the end of the text intercepts the local user's click there,
    // the canvas never receives the mousedown, the hidden input is not focused and the user cannot type.
    root.style.pointerEvents = 'none';
    const cursorsBySession = new Map();
    // Resolves any CSS colour (a literal or a token) to rgb through the browser, in the current theme (the palette module's probe, forced-color-adjust: none);
    // null where the DOM cannot (a bare test document).
    const probeResolver = createCssColorResolver(doc, () => root);
    const resolveColor = css => parseCssColor(css) || parseCssColor(probeResolver(css));
    const inkCache = createPresenceInkCache(resolveColor);
    let lastSnapshot = [];
    let lastUpdateSignature = null;

    function mount(host) {
        if (host && root.parentNode !== host) {
            host.appendChild(root);
        }

        return api;
    }

    function update(cursors = [], render = {}, model = {}) {
        // Presence runs inside every render. Re-resolving caret rects + rewriting cursor DOM per
        // keystroke is wasted work when nothing that places a remote caret changed: same cursor
        // payload, same zoom/visible pages, and no repaint touching a cursor's block. The common
        // single-user case (no cursors at all) exits here for free.
        const cursorList = asArray(cursors);
        const incremental = render?.incremental || {};
        const dirtyIds = new Set((incremental.dirtyBlockIds || []).map(String));
        const geometry = `${render?.view?.zoomScale ?? ''}|${(render?.virtualization?.visiblePageIndexes || []).join(',')}|${render?.mountedPageCount ?? ''}`;
        const updateSignature = `${JSON.stringify(cursorList)}|${geometry}`;
        const cursorBlockRepainted = cursorList.some(cursor => dirtyIds.has(asText(cursor?.blockId)));
        if (incremental.enabled === true && !cursorBlockRepainted && updateSignature === lastUpdateSignature) {
            return snapshot();
        }
        lastUpdateSignature = updateSignature;

        const selectionLayout = render?.selectionLayout || render?.displayList?.layout || {};
        const pages = render?.displayList?.pages || render?.layout?.pages || [];
        const nextKeys = new Set();
        lastSnapshot = [];

        for (const cursor of asArray(cursors)) {
            const sessionId = asText(cursor.sessionId || cursor.clientId);
            const blockId = asText(cursor.blockId);
            const offset = cursor.offset == null ? null : Number(cursor.offset);
            if (!sessionId || !blockId || offset == null || !Number.isFinite(offset) || offset < 0) {
                continue;
            }

            const caret = caretRectForPosition(selectionLayout, { blockId, offset });
            const pageElement = pageElementForIndex(root, caret?.pageIndex);
            if (!caret?.rect || !pageElement) {
                continue;
            }

            const color = normalizedColor(cursor.color, sessionId);
            const item = ensureCursor(sessionId);
            const scale = Number(pageElement.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1;
            item.style.setProperty('--tm-document-canvas-presence-color', color);
            item.style.setProperty('--tm-document-canvas-presence-ink', inkCache.get(color));
            item.style.left = `${pageElement.offsetLeft + Number(caret.rect.x || 0) * scale}px`;
            item.style.top = `${pageElement.offsetTop + Number(caret.rect.y || 0) * scale}px`;
            item.style.height = `${Math.max(12, Number(caret.rect.height || 16) * scale)}px`;
            item.dataset.sessionId = sessionId;
            item.dataset.blockId = blockId;
            item.dataset.offset = String(offset);

            const label = item.querySelector?.('.tm-document-canvas-presence__label');
            if (label) {
                label.textContent = asText(cursor.displayName || cursor.clientId || sessionId);
            }

            nextKeys.add(sessionId);
            lastSnapshot.push(sortObject({
                sessionId,
                blockId,
                offset,
                pageIndex: caret.pageIndex,
                x: Number(caret.rect.x || 0) * scale,
                y: Number(caret.rect.y || 0) * scale,
                color,
            }));
        }

        for (const [sessionId, element] of cursorsBySession) {
            if (!nextKeys.has(sessionId)) {
                element.remove?.();
                cursorsBySession.delete(sessionId);
            }
        }

        root.setAttribute('data-canvas-presence-count', String(cursorsBySession.size));
        return snapshot();
    }

    function ensureCursor(sessionId) {
        if (cursorsBySession.has(sessionId)) {
            return cursorsBySession.get(sessionId);
        }

        const element = doc.createElement('div');
        element.className = 'tm-document-canvas-presence__cursor';
        element.setAttribute('data-testid', 'document-canvas-remote-caret');
        element.style.position = 'absolute';
        element.style.width = '2px';
        element.style.minHeight = '14px';
        const label = doc.createElement('span');
        // The shape of the label (position, cap, ellipsis) is the stylesheet's; the colour of the user and its ink are the runtime inputs.
        label.className = 'tm-document-canvas-presence__label';
        element.appendChild(label);
        root.appendChild(element);
        cursorsBySession.set(sessionId, element);
        return element;
    }

    // The theme changed: the ink of a user is measured against the resolved --tm-color-text / --tm-color-primary-contrast, so the cache is dropped and every
    // cursor on the page gets the ink of the new theme from the colour it already carries (no cursor payload, no layout).
    function refreshTheme() {
        inkCache.clear();
        for (const element of cursorsBySession.values()) {
            const color = element.style.getPropertyValue?.('--tm-document-canvas-presence-color');
            if (color) {
                element.style.setProperty('--tm-document-canvas-presence-ink', inkCache.get(color));
            }
        }
    }

    function snapshot() {
        return sortObject({
            cursorCount: cursorsBySession.size,
            cursors: lastSnapshot.slice(),
        });
    }

    function destroy() {
        probeResolver.dispose();
        root.remove?.();
        cursorsBySession.clear();
        lastSnapshot = [];
    }

    const api = Object.freeze({
        root,
        mount,
        update,
        refreshTheme,
        snapshot,
        destroy,
    });
    return api;
}

function pageElementForIndex(root, pageIndex) {
    const index = String(Number(pageIndex || 0) || 0);
    return root.parentNode?.querySelector?.(`[data-testid="document-canvas-page"][data-page-index="${index}"]`) || null;
}

function normalizedColor(color, key) {
    const raw = asText(color).trim();
    if (/^#[0-9a-f]{3}([0-9a-f]{3})?$/i.test(raw)
        || /^rgb(a)?\(/i.test(raw)
        || /^hsl(a)?\(/i.test(raw)) {
        return raw;
    }

    const palette = [
        'var(--tm-color-primary)',
        'var(--tm-color-success)',
        'var(--tm-color-warning)',
        'var(--tm-color-danger)',
        'var(--tm-color-info)',
    ];
    let hash = 0;
    for (const char of asText(key)) {
        hash = ((hash << 5) - hash + char.charCodeAt(0)) | 0;
    }

    return palette[Math.abs(hash) % palette.length];
}
