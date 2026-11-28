import { createRulerInteraction } from './ruler-interaction.mjs';

export function createCanvasRulerOverlay(options = {}) {
    const doc = options.document || globalThis.document;
    if (!doc || typeof doc.createElement !== 'function') {
        throw new Error('Canvas ruler overlay requires a DOM-like document.');
    }

    const root = doc.createElement('div');
    root.className = 'tm-document-canvas-ruler-shell';
    root.setAttribute('data-testid', 'document-canvas-ruler-shell');
    // The shell is NOT aria-hidden: it holds two focusable pickers (a focusable control inside an aria-hidden subtree is an axe aria-hidden-focus
    // violation). Only the track - the markers and the tab stops, which are pointer-only, tabindex -1 - is decoration for assistive technology.

    const ruler = doc.createElement('div');
    ruler.className = 'tm-document-canvas-ruler';
    ruler.setAttribute('data-testid', 'document-canvas-ruler');
    root.appendChild(ruler);

    const controls = doc.createElement('div');
    controls.className = 'tm-document-canvas-ruler__controls';
    ruler.appendChild(controls);

    const tabPicker = doc.createElement('button');
    tabPicker.type = 'button';
    tabPicker.className = 'tm-document-canvas-ruler__picker';
    tabPicker.setAttribute('data-testid', 'document-canvas-ruler-tab-picker');
    nameControl(tabPicker, options.labels?.tabType);
    controls.appendChild(tabPicker);

    const leaderPicker = doc.createElement('button');
    leaderPicker.type = 'button';
    leaderPicker.className = 'tm-document-canvas-ruler__picker';
    leaderPicker.setAttribute('data-testid', 'document-canvas-ruler-leader-picker');
    nameControl(leaderPicker, options.labels?.tabLeader);
    controls.appendChild(leaderPicker);

    const track = doc.createElement('div');
    track.className = 'tm-document-canvas-ruler__track';
    track.setAttribute('aria-hidden', 'true');
    ruler.appendChild(track);

    const leftMargin = marker(doc, 'document-canvas-ruler-margin-left', 'margin-left');
    const firstLine = marker(doc, 'document-canvas-ruler-first-line-indent', 'first-line');
    const leftIndent = marker(doc, 'document-canvas-ruler-left-indent', 'left-indent');
    const rightIndent = marker(doc, 'document-canvas-ruler-right-indent', 'right-indent');
    const rightMargin = marker(doc, 'document-canvas-ruler-margin-right', 'margin-right');
    track.append(leftMargin, firstLine, leftIndent, rightIndent, rightMargin);
    const interaction = createRulerInteraction({
        root,
        executeCommand: options.executeCommand,
        getState: () => root.__tmRulerState || {},
    });

    return {
        root,
        update(layout, model, viewState = {}) {
            updateRulerOverlay(root, layout, model, viewState);
        },
        destroy() {
            interaction.destroy();
            root.remove?.();
        },
    };
}

export function updateRulerOverlay(root, layout, model, viewState = {}) {
    if (!root) {
        return;
    }

    const showRuler = viewState.showRuler !== false;
    const page = Array.isArray(layout?.pages) ? layout.pages[0] : null;
    const pageSettings = model?.pageSettings || {};
    const block = firstSelectedOrBodyBlock(model, viewState.selection);
    const props = block?.paragraphProperties || {};
    const pageWidth = Math.max(1, Number(page?.width || pageSettings.width || 794) || 794);
    const marginLeft = nonNegative(page?.body?.x ?? pageSettings.marginLeft, 96);
    const marginRight = nonNegative(pageSettings.marginRight ?? (pageWidth - ((page?.body?.x || marginLeft) + (page?.body?.width || 0))), 96);
    const leftIndentPoints = nonNegative(props.leftIndent ?? props.LeftIndent, 0);
    const rightIndentPoints = nonNegative(props.rightIndent ?? props.RightIndent, 0);
    const firstLineIndentPoints = Number(props.firstLineIndent ?? props.FirstLineIndent ?? 0) || 0;
    const leftIndent = pointsToCssPixels(leftIndentPoints);
    const rightIndent = pointsToCssPixels(rightIndentPoints);
    const firstLineIndent = pointsToCssPixels(firstLineIndentPoints);

    root.hidden = !showRuler;
    root.setAttribute('data-canvas-ruler-visible', String(showRuler));
    root.setAttribute('data-canvas-ruler-show-blocks', String(viewState.showBlocks === true));
    root.setAttribute('data-canvas-ruler-show-nonprinting', String(viewState.showNonPrintingCharacters === true));
    const ruler = root.querySelector?.('[data-testid="document-canvas-ruler"]');
    ruler?.setAttribute?.('data-canvas-ruler-visible', String(showRuler));
    ruler?.setAttribute?.('data-canvas-ruler-show-blocks', String(viewState.showBlocks === true));
    ruler?.setAttribute?.('data-canvas-ruler-show-nonprinting', String(viewState.showNonPrintingCharacters === true));

    // A page the engine fitted smaller (or a reader zoomed) than itself: the ruler follows the scale, so it is never wider than the page column.
    const scale = Math.max(0.01, Number(viewState.zoom?.scale) || 1);
    const track = root.querySelector?.('.tm-document-canvas-ruler__track');
    if (track) {
        track.style.width = `${Math.round(pageWidth * scale * 100) / 100}px`;
    }

    // The track is a real scale: the unit (a centimetre, or an inch with viewState.rulerUnit = 'in') and the two margins, in the pixels of the SCALED page.
    // The stylesheet draws the ticks from these (minor / major, anchored at the left margin) and shades the margins.
    if (track?.style?.setProperty) {
        const unit = (viewState.rulerUnit === 'in' ? 96 : 96 / 2.54) * scale;
        track.style.setProperty('--tm-ruler-unit', `${Math.round(unit * 1000) / 1000}px`);
        track.style.setProperty('--tm-ruler-margin-start', `${Math.round(marginLeft * scale * 100) / 100}px`);
        track.style.setProperty('--tm-ruler-margin-end', `${Math.round(marginRight * scale * 100) / 100}px`);
    }

    root.__tmRulerState = {
        scale,
        blockId: block?.id || '',
        marginLeftPx: marginLeft,
        marginRightPx: marginRight,
        leftIndentPx: leftIndent,
        rightIndentPx: rightIndent,
        leftIndentPoints,
        rightIndentPoints,
        firstLineIndentPoints,
        pageBodyWidthPoints: Math.max(1, ((page?.body?.width || pageWidth - marginLeft - marginRight) * 72 / 96)),
        track,
    };

    setMarker(root, 'document-canvas-ruler-margin-left', marginLeft, scale);
    setMarker(root, 'document-canvas-ruler-first-line-indent', marginLeft + leftIndent + firstLineIndent, scale);
    setMarker(root, 'document-canvas-ruler-left-indent', marginLeft + leftIndent, scale);
    setMarker(root, 'document-canvas-ruler-right-indent', Math.max(0, pageWidth - marginRight - rightIndent), scale);
    setMarker(root, 'document-canvas-ruler-margin-right', Math.max(0, pageWidth - marginRight), scale);
    renderTabStops(root, props, marginLeft + leftIndent, scale);
}

/**
 * READS only: where the ruler card and the page-inset must be for the page as it is laid out now - the left margin of the card (so the track stands on the
 * page's left edge) and how far page one starts below the engine root. null when there is nothing to align. A caller that batches (the scroll handler) does
 * all its reads first and its writes after, so a burst of scroll events is never a read-write-read-write layout thrash.
 */
export function measureRulerAlignment(root, pageElement, engineRoot = null) {
    const card = root?.querySelector?.('.tm-document-canvas-ruler');
    const track = root?.querySelector?.('.tm-document-canvas-ruler__track');
    if (!card || !track || !pageElement || typeof pageElement.getBoundingClientRect !== 'function') {
        return null;
    }

    const pageRect = pageElement.getBoundingClientRect();
    const shellRect = root.getBoundingClientRect();
    const trackWidth = parseFloat(track.style?.width) || 0;
    const alignment = { marginInlineStart: null, inset: null };
    if (trackWidth > 0) {
        const pageOneLeft = pageRect.left + pageRect.width / 2 - trackWidth / 2;
        alignment.marginInlineStart = `${Math.round((pageOneLeft - shellRect.left) * 100) / 100}px`;
    }

    if (engineRoot && typeof engineRoot.getBoundingClientRect === 'function' && Number(pageElement.getAttribute?.('data-page-index') ?? 0) === 0) {
        const inset = Math.round((pageRect.top - engineRoot.getBoundingClientRect().top) * 100) / 100;
        if (Number.isFinite(inset) && inset >= 0) {
            alignment.inset = `${inset}px`;
        }
    }

    return alignment;
}

/** WRITES only: the numbers measureRulerAlignment returned. A value that is already there is not written again. */
export function applyRulerAlignment(root, alignment) {
    if (!alignment) {
        return;
    }

    const card = root?.querySelector?.('.tm-document-canvas-ruler');
    if (card && alignment.marginInlineStart !== null && card.style.marginInlineStart !== alignment.marginInlineStart) {
        card.style.marginInlineStart = alignment.marginInlineStart;
    }

    if (alignment.inset !== null && root.style?.getPropertyValue?.('--tm-document-canvas-page-inset-block') !== alignment.inset) {
        root.style?.setProperty?.('--tm-document-canvas-page-inset-block', alignment.inset);
    }
}

/**
 * Aligns the ruler card to the page by MEASUREMENT. The ruler lives in a slot outside the canvas host (so it can stick), where nothing ties it to the
 * horizontal position of the page: the page is centred in the stage (or starts at its left edge when it is wider), and the host - the horizontal scroller
 * of a flowing editor - moves it. The card's left edge is put on the left edge of page one (the track is exactly as wide as the scaled page), derived from
 * the centre of ANY mounted page and the width of the track, so a virtualized page one or a narrower section does not matter. Positions are measured
 * relative to the shell, never from the window. Also publishes how far page one starts below the engine root (<c>--tm-document-canvas-page-inset-block</c>,
 * padding plus gap), which the stylesheet uses to keep the gap between the ruler and the page short.
 */
export function alignRulerToPage(root, pageElement, engineRoot = null) {
    applyRulerAlignment(root, measureRulerAlignment(root, pageElement, engineRoot));
}

function nameControl(control, label) {
    if (typeof label === 'string' && label.length > 0) {
        control.setAttribute('aria-label', label);
        control.setAttribute('title', label);
    }
}

export function syncBlockVisualization(canvasStack, layout, model, viewState = {}) {
    if (!canvasStack?.pages) {
        return;
    }

    const showBlocks = viewState.showBlocks === true;
    const showNonPrinting = viewState.showNonPrintingCharacters === true;
    const blocks = Array.isArray(layout?.blocks) ? layout.blocks : [];
    for (const page of canvasStack.pages.values()) {
        const doc = page.pageElement.ownerDocument;
        let overlay = page.pageElement.querySelector?.('[data-testid="document-canvas-block-visualization-layer"]');
        if (!overlay) {
            overlay = doc.createElement('div');
            overlay.className = 'tm-document-canvas-block-visualization-layer';
            overlay.setAttribute('data-testid', 'document-canvas-block-visualization-layer');
            overlay.setAttribute('aria-hidden', 'true');
            page.pageElement.appendChild(overlay);
        }

        overlay.replaceChildren?.();
        overlay.hidden = !showBlocks && !showNonPrinting;
        if (overlay.hidden) {
            continue;
        }

        // The page is painted at data-canvas-page-zoom-scale (a fitted page is smaller than its layout units); the overlay lives inside the page element.
        const scale = Math.max(0.01, Number(page.pageElement.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
        for (const block of blocks.filter(item => Number(item.pageIndex || 0) === Number(page.layout?.index || 0))) {
            if (showBlocks && block.rect) {
                const box = blockBox(block);
                const rect = doc.createElement('div');
                rect.className = 'tm-document-canvas-block-boundary';
                rect.setAttribute('data-testid', 'document-canvas-show-blocks-overlay');
                rect.setAttribute('data-block-id', block.blockId || '');
                rect.style.left = `${box.x * scale}px`;
                rect.style.top = `${box.y * scale}px`;
                rect.style.width = `${Math.max(1, box.width) * scale}px`;
                rect.style.height = `${Math.max(1, box.height) * scale}px`;
                overlay.appendChild(rect);
            }

            if (showNonPrinting && block.rect) {
                const mark = doc.createElement('span');
                mark.className = 'tm-document-canvas-nonprinting-mark';
                mark.setAttribute('data-testid', 'document-canvas-nonprinting-overlay');
                mark.textContent = '¶';
                mark.style.left = `${(block.rect.x + Math.max(1, block.rect.width) + 6) * scale}px`;
                mark.style.top = `${block.rect.y * scale}px`;
                overlay.appendChild(mark);
            }
        }
    }
}

// The layout box of a block: the vertical extent of its rect and the horizontal extent of the intervals its lines may use (the column), so a short title
// is outlined as wide as the column and not as wide as its words. Without line data the rect is the box.
function blockBox(block) {
    const rect = block.rect;
    const intervals = (Array.isArray(block.lines) ? block.lines : [])
        .flatMap(line => (Array.isArray(line?.availableIntervals) ? line.availableIntervals : []))
        .filter(interval => Number.isFinite(Number(interval?.x)) && Number(interval?.width) > 0);
    if (intervals.length === 0) {
        return { x: Number(rect.x) || 0, y: Number(rect.y) || 0, width: Number(rect.width) || 0, height: Number(rect.height) || 0 };
    }

    const left = Math.min(...intervals.map(interval => Number(interval.x)));
    const right = Math.max(...intervals.map(interval => Number(interval.x) + Number(interval.width)));
    return { x: left, y: Number(rect.y) || 0, width: right - left, height: Number(rect.height) || 0 };
}

function marker(doc, testId, type) {
    const item = doc.createElement('button');
    item.type = 'button';
    item.className = `tm-document-canvas-ruler__marker tm-document-canvas-ruler__marker--${type}`;
    item.setAttribute('data-testid', testId);
    item.setAttribute('data-ruler-marker', type);
    item.tabIndex = -1;
    return item;
}

function setMarker(root, testId, x, scale = 1) {
    const item = root.querySelector?.(`[data-testid="${testId}"]`);
    if (!item) {
        return;
    }

    const value = Math.round((Number(x) || 0) * 100) / 100;
    item.style.left = `${Math.round(value * scale * 100) / 100}px`;
    item.setAttribute('data-ruler-position', String(value));
}

function renderTabStops(root, props, baseX, scale = 1) {
    const doc = root.ownerDocument;
    const track = root.querySelector?.('.tm-document-canvas-ruler__track');
    if (!doc || !track) {
        return;
    }

    for (const existing of track.querySelectorAll?.('[data-ruler-tab-stop]') || []) {
        existing.remove();
    }

    const stops = normalizeTabStops(props);
    for (const stop of stops) {
        const item = doc.createElement('button');
        item.type = 'button';
        item.className = `tm-document-canvas-ruler__tab-stop tm-document-canvas-ruler__tab-stop--${stop.alignment}`;
        item.setAttribute('data-testid', 'document-canvas-ruler-tab-stop');
        item.setAttribute('data-ruler-tab-stop', stop.alignment);
        item.setAttribute('data-tab-position', String(stop.position));
        item.setAttribute('data-tab-alignment', stop.alignment);
        item.setAttribute('data-tab-leader', stop.leader);
        item.style.left = `${Math.round((baseX + pointsToCssPixels(stop.position)) * scale * 100) / 100}px`;
        item.style.width = stop.alignment === 'bar' ? '4px' : '13px';
        item.style.height = '13px';
        item.style.position = 'absolute';
        item.style.top = '50%';
        item.tabIndex = -1;
        track.appendChild(item);
    }
}

function normalizeTabStops(props = {}) {
    const stops = Array.isArray(props.tabStops)
        ? props.tabStops
        : Array.isArray(props.TabStops) ? props.TabStops : [];
    return stops
        .map((stop, index) => {
            const position = Number(stop?.position ?? stop?.Position);
            if (!Number.isFinite(position) || position < 0) {
                return null;
            }

            return {
                id: String(stop?.id ?? stop?.Id ?? `tab-${index}`),
                position,
                alignment: normalizeTabAlignment(stop?.alignment ?? stop?.Alignment),
                leader: normalizeTabLeader(stop?.leader ?? stop?.Leader),
            };
        })
        .filter(Boolean)
        .sort((left, right) => left.position - right.position);
}

function normalizeTabAlignment(value) {
    if (typeof value === 'number') {
        return ['left', 'center', 'right', 'decimal', 'bar'][Math.max(0, Math.min(4, Math.trunc(value)))] || 'left';
    }

    const normalized = String(value || '').replace(/[\s_-]/g, '').toLowerCase();
    if (normalized === 'center' || normalized === 'centre' || normalized === 'middle') return 'center';
    if (normalized === 'right' || normalized === 'end') return 'right';
    if (normalized === 'decimal') return 'decimal';
    if (normalized === 'bar') return 'bar';
    return 'left';
}

function normalizeTabLeader(value) {
    if (typeof value === 'number') {
        return ['none', 'dots', 'dash', 'underline'][Math.max(0, Math.min(3, Math.trunc(value)))] || 'none';
    }

    const normalized = String(value || '').replace(/[\s_-]/g, '').toLowerCase();
    if (normalized === 'dot' || normalized === 'dots' || normalized === 'dotted') return 'dots';
    if (normalized === 'dash' || normalized === 'dashes' || normalized === 'dashed') return 'dash';
    if (normalized === 'underline' || normalized === 'line') return 'underline';
    return 'none';
}

function firstSelectedOrBodyBlock(model, selection) {
    const blocks = Array.isArray(model?.body?.blocks) ? model.body.blocks : [];
    if (selection?.focus?.blockId) {
        const selected = blocks.find(block => String(block.id || '') === String(selection.focus.blockId));
        if (selected) {
            return selected;
        }
    }

    return blocks[0] || null;
}

function nonNegative(value, fallback) {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed >= 0 ? parsed : fallback;
}

function pointsToCssPixels(value) {
    return (Number(value) || 0) * 96 / 72;
}
