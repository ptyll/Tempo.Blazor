import test from 'node:test';
import assert from 'node:assert/strict';
import { anchorIntersectsViewport, resolvePlacement, positionFloating, readViewport } from '../overlay.js';

// Viewport used by all tests unless overridden.
const VIEW = { viewWidth: 1280, viewHeight: 800 };
const PANEL = { width: 200, height: 150 };

function anchor(over = {}) {
    return { top: 100, left: 100, right: 220, bottom: 140, width: 120, height: 40, ...over };
}

function opts(over = {}) {
    return { placement: 'bottom', align: 'start', offset: 4, margin: 8, ...VIEW, ...over };
}

test('bottom + start places below the anchor, left-aligned', () => {
    const r = resolvePlacement(anchor(), PANEL, opts());
    assert.equal(r.side, 'bottom');
    assert.equal(r.y, 144);       // anchor.bottom + offset
    assert.equal(r.x, 100);       // anchor.left
});

test('top + start places above the anchor when it fits', () => {
    // Anchor near the bottom leaves real room above — no flip.
    const a = anchor({ top: 700, bottom: 740 });
    const r = resolvePlacement(a, PANEL, opts({ placement: 'top' }));
    assert.equal(r.side, 'top');
    assert.equal(r.y, 700 - 4 - 150); // anchor.top - offset - height
    assert.equal(r.x, 100);
});

test('align end right-aligns the panel to the anchor', () => {
    const r = resolvePlacement(anchor(), PANEL, opts({ align: 'end' }));
    assert.equal(r.x, 220 - 200); // anchor.right - panel.width
});

test('align center centers the panel on the anchor', () => {
    const r = resolvePlacement(anchor(), PANEL, opts({ align: 'center' }));
    assert.equal(r.x, 100 + (120 - 200) / 2); // 60
});

test('flip: no room below flips to top', () => {
    // Anchor near the viewport bottom: only 60px below, plenty above.
    const a = anchor({ top: 700, bottom: 740 });
    const r = resolvePlacement(a, PANEL, opts());
    assert.equal(r.side, 'top');
    assert.equal(r.y, 700 - 4 - 150);
});

test('flip: no room above flips a top placement to bottom', () => {
    const a = anchor({ top: 60, bottom: 100 });
    const r = resolvePlacement(a, PANEL, opts({ placement: 'top' }));
    assert.equal(r.side, 'bottom');
    assert.equal(r.y, 104);
});

test('flip does not trigger when the opposite side is equally cramped', () => {
    // Panel taller than both sides -> preferred side wins.
    const a = anchor({ top: 300, bottom: 340 });
    const big = { width: 200, height: 700 };
    const r = resolvePlacement(a, big, opts());
    assert.equal(r.side, 'bottom');
});

test('flip: false keeps the preferred side even without room', () => {
    const a = anchor({ top: 700, bottom: 740 });
    const r = resolvePlacement(a, PANEL, opts({ flip: false }));
    assert.equal(r.side, 'bottom');
});

test('shift: panel wider than the space to the right clamps into the viewport', () => {
    const a = anchor({ left: 1200, right: 1240, width: 40 });
    const r = resolvePlacement(a, PANEL, opts());
    // 200-wide panel from x=1200 would end at 1400 > 1280-8; clamped to 1280-8-200.
    assert.equal(r.x, 1280 - 8 - 200);
});

test('shift: keeps the margin at the left edge', () => {
    const a = anchor({ left: -150, right: -30, width: 120 });
    const r = resolvePlacement(a, PANEL, opts());
    assert.equal(r.x, 8); // margin
});

test('shift: false leaves an off-viewport x alone', () => {
    const a = anchor({ left: 1200, right: 1240, width: 40 });
    const r = resolvePlacement(a, PANEL, opts({ shift: false }));
    assert.equal(r.x, 1200);
});

test('main-axis safety clamp: a panel taller than the viewport stays inside', () => {
    const a = anchor({ top: 400, bottom: 440 });
    const huge = { width: 200, height: 2000 };
    const r = resolvePlacement(a, huge, opts());
    // 2000-tall panel cannot fit anywhere; clamped to the top margin.
    assert.equal(r.y, 8);
});

test('right placement sits right of the anchor, start-aligned on the vertical axis', () => {
    const r = resolvePlacement(anchor(), PANEL, opts({ placement: 'right' }));
    assert.equal(r.side, 'right');
    assert.equal(r.x, 224);       // anchor.right + offset
    assert.equal(r.y, 100);       // anchor.top
});

test('right flips to left when the right side lacks room', () => {
    const a = anchor({ left: 1100, right: 1220, width: 120 });
    const r = resolvePlacement(a, PANEL, opts({ placement: 'right' }));
    assert.equal(r.side, 'left');
    assert.equal(r.x, 1100 - 4 - 200);
});

test('left placement with end align bottoms the panel to the anchor bottom', () => {
    // Far enough right that a 200-wide panel fits on the left — no flip.
    const a = anchor({ left: 400, right: 520, top: 400, bottom: 440 });
    const r = resolvePlacement(a, PANEL, opts({ placement: 'left', align: 'end' }));
    assert.equal(r.side, 'left');
    assert.equal(r.x, 400 - 4 - 200);
    assert.equal(r.y, 440 - 150); // anchor.bottom - height
});

test('margin is respected in room math', () => {
    // 140px below the anchor: fits a 150-high panel only with margin 0+offset.
    const a = anchor({ top: 600, bottom: 640 });
    const flipped = resolvePlacement(a, PANEL, opts({ margin: 8 }));
    assert.equal(flipped.side, 'top');
    const kept = resolvePlacement(a, PANEL, opts({ margin: 0, offset: 0 }));
    assert.equal(kept.side, 'bottom');
});

// ── anchorIntersectsViewport (place() hides the panel when this goes false) ──

test('anchor fully inside the viewport intersects', () => {
    assert.equal(anchorIntersectsViewport(anchor(), VIEW.viewWidth, VIEW.viewHeight), true);
});

test('anchor scrolled above the viewport does not intersect', () => {
    const a = anchor({ top: -200, bottom: -160 });
    assert.equal(anchorIntersectsViewport(a, VIEW.viewWidth, VIEW.viewHeight), false);
});

test('anchor scrolled below the viewport does not intersect', () => {
    const a = anchor({ top: 820, bottom: 860 });
    assert.equal(anchorIntersectsViewport(a, VIEW.viewWidth, VIEW.viewHeight), false);
});

test('anchor fully left/right of the viewport does not intersect', () => {
    const left = anchor({ left: -300, right: -180 });
    assert.equal(anchorIntersectsViewport(left, VIEW.viewWidth, VIEW.viewHeight), false);
    const right = anchor({ left: 1300, right: 1420 });
    assert.equal(anchorIntersectsViewport(right, VIEW.viewWidth, VIEW.viewHeight), false);
});

test('anchor clipped to a viewport edge still intersects (strict >)', () => {
    // One pixel still on screen → panel stays visible.
    const a = anchor({ top: -39, bottom: 1 });
    assert.equal(anchorIntersectsViewport(a, VIEW.viewWidth, VIEW.viewHeight), true);
});

test('anchor with a zeroed rect (display:none) does not intersect', () => {
    const a = anchor({ top: 0, bottom: 0, left: 0, right: 0 });
    assert.equal(anchorIntersectsViewport(a, VIEW.viewWidth, VIEW.viewHeight), false);
});

// ── readViewport: the visible viewport (visualViewport) drives placement, so an on-screen
//    keyboard shrinking the visible area flips/clamps panels into view. ────────────────────

function stubWindow(over = {}) {
    return { innerWidth: 1280, innerHeight: 800, visualViewport: null, ...over };
}

test('readViewport: falls back to the layout viewport when visualViewport is missing', () => {
    const view = readViewport(stubWindow());
    assert.deepEqual(view, { width: 1280, height: 800, left: 0, top: 0 });
});

test('readViewport: prefers visualViewport when present (on-screen keyboard shrinks it)', () => {
    const win = stubWindow({
        innerWidth: 390,
        innerHeight: 844,
        visualViewport: { width: 390, height: 420, offsetLeft: 0, offsetTop: 180 },
    });
    // Height = the visible part above the keyboard; top = the panned layout offset (>= 0:
    // the layout viewport is panned DOWN so the focused field stays visible).
    assert.deepEqual(readViewport(win), { width: 390, height: 420, left: 0, top: 180 });
});

test('readViewport: ignores a degenerate visualViewport (1x1 metrics-emulation screenshot)', () => {
    const win = stubWindow({
        innerWidth: 390,
        innerHeight: 844,
        visualViewport: { width: 1, height: 1, offsetLeft: 0, offsetTop: 0 },
    });
    assert.deepEqual(readViewport(win), { width: 390, height: 844, left: 0, top: 0 });
});

// ── positionFloating: measure + resolve + write, driven through stub elements so the whole
//    pipeline (flip, clamp, visualViewport) is exercised without a DOM. ────────────────────

function stubPanel({ width = 200, height = 150 } = {}) {
    return {
        style: {},
        offsetWidth: width,
        offsetHeight: height,
        previousElementSibling: null,
        attributes: {},
        setAttribute(name, value) { this.attributes[name] = value; },
        getAttribute(name) { return this.attributes[name]; },
    };
}

function stubAnchor(rect) {
    return { isConnected: true, getBoundingClientRect: () => rect };
}

function floatOpts(over = {}) {
    return {
        anchor: stubAnchor({ top: 100, left: 100, right: 220, bottom: 140, width: 120, height: 40 }),
        placement: 'bottom',
        align: 'start',
        offset: 4,
        margin: 8,
        flip: true,
        shift: true,
        matchAnchorWidth: false,
        ...over,
    };
}

test('positionFloating: places below the anchor and writes the placement attribute', () => {
    const panel = stubPanel();
    const result = positionFloating(panel, floatOpts(), stubWindow());
    assert.equal(result.side, 'bottom');
    assert.equal(panel.style.top, '144px');
    assert.equal(panel.style.left, '100px');
    assert.equal(panel.getAttribute('data-tm-placement'), 'bottom');
});

test('positionFloating: flips to top when the visible space below the anchor is too small', () => {
    const panel = stubPanel();
    // Phone with the keyboard open, layout viewport panned 180px down (visualViewport.offsetTop
    // is POSITIVE). Anchor LAYOUT rect 560..604 → VISIBLE rect 380..424 in a 420-tall viewport.
    const anchorEl = stubAnchor({ top: 560, left: 20, right: 160, bottom: 604, width: 140, height: 44 });
    const win = stubWindow({
        innerWidth: 390,
        innerHeight: 844,
        visualViewport: { width: 390, height: 420, offsetLeft: 0, offsetTop: 180 },
    });
    const result = positionFloating(panel, floatOpts({ anchor: anchorEl }), win);
    assert.equal(result.side, 'top');
    // Above the anchor in visible space (380-4-150=226), written back in LAYOUT space (+180) —
    // i.e. exactly flush above the layout anchor (560-4-150=406).
    assert.equal(panel.style.top, `${560 - 4 - 150}px`);
    // …and the placed panel must not overlap the VISIBLE anchor rect.
    const panelVisualBottom = parseInt(panel.style.top, 10) - 180 + 150;
    assert.ok(panelVisualBottom <= 380, `panel visual bottom ${panelVisualBottom} must clear the anchor's visible top 380`);
});

test('positionFloating: a panned-down visible anchor stays visible (N329 dismissal must not fire)', () => {
    // Layout viewport panned 180px down (visualViewport.offsetTop positive): the anchor's
    // LAYOUT rect 560..604 maps to the VISIBLE rect 380..424, which intersects a 420-tall
    // visible viewport. place() translates the rect before running anchorIntersectsViewport,
    // so this anchor must read as visible — not parked hidden and not dismissed.
    const anchorRect = { top: 560, bottom: 604, left: 20, right: 160 };
    const view = { width: 390, height: 420, left: 0, top: 180 };
    const anchorVisible = anchorIntersectsViewport(
        {
            top: anchorRect.top - view.top,
            bottom: anchorRect.bottom - view.top,
            left: anchorRect.left - view.left,
            right: anchorRect.right - view.left,
        },
        view.width,
        view.height,
    );
    assert.equal(anchorVisible, true);
});

test('positionFloating: clamps the panel inside the visible viewport (shift)', () => {
    const panel = stubPanel({ width: 200, height: 150 });
    const anchorEl = stubAnchor({ top: 100, left: 340, right: 380, bottom: 140, width: 40, height: 40 });
    const win = stubWindow({ innerWidth: 390, innerHeight: 844 });
    const result = positionFloating(panel, floatOpts({ anchor: anchorEl }), win);
    assert.equal(panel.style.left, `${390 - 8 - 200}px`);
});

test('positionFloating: a capped panel is measured at its natural height (content, limited by cssMaxHeight) without clearing the cap', () => {
    // A box capped to 120px by our own inline max-height, content 600px + 2px of border.
    const capped = () => Object.assign(stubPanel({ height: 120 }), { scrollHeight: 600, clientHeight: 118, style: { maxHeight: '120px', overflowY: 'auto' } });
    const anchorEl = stubAnchor({ top: 460, left: 100, right: 220, bottom: 500, width: 120, height: 40 });

    // Room below = 800 - 500 - 12 = 288, above = 448. Natural 602 limited by a 400px stylesheet cap: does not fit below, opposite is better.
    const tall = capped();
    assert.equal(positionFloating(tall, floatOpts({ anchor: anchorEl, cssMaxHeight: 400 }), stubWindow()).side, 'top');
    assert.equal(tall.style.maxHeight, '120px', 'the inline cap is left alone');
    assert.equal(tall.style.overflowY, 'auto');

    // A 200px stylesheet cap fits below, so the panel stays there (the capped 120px measurement alone could not tell the difference).
    assert.equal(positionFloating(capped(), floatOpts({ anchor: anchorEl, cssMaxHeight: 200 }), stubWindow()).side, 'bottom');

    // No stylesheet cap (NaN, like getComputedStyle 'none'): the whole content counts.
    assert.equal(positionFloating(capped(), floatOpts({ anchor: anchorEl, cssMaxHeight: NaN }), stubWindow()).side, 'top');
});

test('positionFloating: a degenerate viewport returns before any inline style is touched', () => {
    const panel = Object.assign(stubPanel(), { style: { maxHeight: '120px', overflowY: 'auto', width: '300px' } });
    const win = stubWindow({ innerWidth: 1, innerHeight: 1 });
    assert.equal(positionFloating(panel, floatOpts({ matchAnchorWidth: false }), win), null);
    assert.deepEqual(panel.style, { maxHeight: '120px', overflowY: 'auto', width: '300px' });
});

test('positionFloating: matchAnchorWidth stretches the panel to the anchor before measuring', () => {
    const panel = stubPanel();
    positionFloating(panel, floatOpts({ matchAnchorWidth: true }), stubWindow());
    assert.equal(panel.style.width, '120px');
    const unstyled = stubPanel();
    positionFloating(unstyled, floatOpts({ matchAnchorWidth: false }), stubWindow());
    assert.equal(unstyled.style.width, '');
});

test('positionFloating: subtracts a fallback containing-block origin (no Popover API)', () => {
    const panel = stubPanel();
    const result = positionFloating(panel, floatOpts({ originLeft: 50, originTop: 30 }), stubWindow());
    assert.equal(panel.style.left, `${100 - 50}px`);
    assert.equal(panel.style.top, `${144 - 30}px`);
    assert.equal(result.side, 'bottom');
});

// cluster-B 9: offset/margin/flip/shift is the SINGLE vocabulary (the TmOverlayPanel parameter
// names). The retired anchorGap/clamp aliases never shipped — positionFloating must ignore them,
// so a stray alias cannot silently change a panel's position.
test('positionFloating ignores the retired anchorGap/clamp aliases', () => {
    const panel = stubPanel();
    // offset 10 puts the panel 10px below the anchor bottom (140 → 150); the alias value 99 would
    // place it at 239 — it must not win.
    positionFloating(panel, floatOpts({ offset: 10, anchorGap: 99 }), stubWindow());
    assert.equal(panel.style.top, '150px', 'the real `offset` decides, the retired `anchorGap` does not');
});

// A modal popup (a date picker sets TrapFocus, so its calendar is a dialog) reaches the top layer
// through overlay.js, not TopLayerInterop. A raw showPopover() leaves a toast that was already
// pinned on top BEHIND that popup until it closes. Promoting must re-raise pinned toasts.
test('promoteOpenPanel re-raises a pinned toast above the panel it just promoted', async () => {
    const { promoteOpenPanel } = await import('../overlay.js');
    assert.equal(typeof promoteOpenPanel, 'function',
        'overlay.js must promote an open panel through the shared top layer, so pinned toasts are re-raised');

    const { pinRoot, unpinRoot } = await import('../tm-top-layer.js');
    const log = [];
    const popover = (name, open) => ({
        isConnected: true,
        open,
        matches(selector) { return selector === ':popover-open' && this.open; },
        showPopover() { log.push(`${name}:show`); this.open = true; },
        hidePopover() { log.push(`${name}:hide`); this.open = false; },
    });

    const toast = popover('toast', true);
    pinRoot(toast);
    try {
        promoteOpenPanel(popover('panel', false));
    }
    finally {
        unpinRoot(toast);
    }

    assert.deepEqual(log, ['panel:show', 'toast:hide', 'toast:show']);
});

// Fáze 4 / N8: overlay.js promoteOpenPanel is showPopover through the shared
// helper. A nested panel inside a TmModal stays where Blazor rendered it.
test('promoteOpenPanel does not reparent a nested panel', async () => {
    const { promoteOpenPanel } = await import('../overlay.js');
    const parent = { name: 'tm-focus-scope' };
    const bodyCalls = { appendChild: 0, insertBefore: 0, moveBefore: 0 };
    const panelCalls = { remove: 0, before: 0, after: 0 };
    const fakeBody = {
        appendChild() { bodyCalls.appendChild++; },
        insertBefore() { bodyCalls.insertBefore++; },
        moveBefore() { bodyCalls.moveBefore++; },
    };
    const previousDocument = globalThis.document;
    globalThis.document = { ...(previousDocument ?? {}), body: fakeBody };
    const panel = {
        parentElement: parent,
        isConnected: true,
        open: false,
        matches(selector) { return selector === ':popover-open' && this.open; },
        showPopover() { this.open = true; },
        hidePopover() { this.open = false; },
        remove() { panelCalls.remove++; },
        before() { panelCalls.before++; },
        after() { panelCalls.after++; },
    };
    try {
        promoteOpenPanel(panel);
        assert.equal(panel.parentElement, parent,
            'a MultiSelect/DatePicker popup inside a modal stays a descendant of the trap');
        assert.equal(panel.open, true);
        assert.deepEqual(bodyCalls, { appendChild: 0, insertBefore: 0, moveBefore: 0 },
            'promoteOpenPanel must not append/insert/move the panel onto document.body');
        assert.deepEqual(panelCalls, { remove: 0, before: 0, after: 0 },
            'promoteOpenPanel must not remove/before/after the panel');
    }
    finally {
        globalThis.document = previousDocument;
    }
});

// Phase 5 review (document editor floating panels): a tall panel with constrainHeight must stay on its side of the anchor. The cap is
// applied after placement, so the position has to be computed for the CAPPED height - with the natural height the main-axis safety
// clamp pulled the panel up over its own trigger.
test('constrainHeight: a tall panel below the anchor starts below it (not clamped up over the anchor)', () => {
    const tall = { width: 200, height: 700 };
    const a = anchor({ top: 470, bottom: 514 });
    const free = resolvePlacement(a, tall, opts({ flip: false }));
    assert.ok(free.y < a.bottom, 'without constrainHeight the safety clamp pulls the panel over the anchor');

    const capped = resolvePlacement(a, tall, opts({ flip: false, constrainHeight: true }));
    assert.equal(capped.side, 'bottom');
    assert.equal(capped.y, a.bottom + 4, 'the panel starts right below the anchor');
});

test('constrainHeight: a panel that fits keeps its natural position', () => {
    const r = resolvePlacement(anchor(), PANEL, opts({ constrainHeight: true }));
    assert.equal(r.y, 144);
});

test('constrainHeight: a tall panel on the top side ends at the anchor', () => {
    const tall = { width: 200, height: 700 };
    const a = anchor({ top: 600, bottom: 640 });
    const r = resolvePlacement(a, tall, opts({ placement: 'top', flip: false, constrainHeight: true }));
    assert.equal(r.side, 'top');
    // room above = anchor.top - margin - offset = 588; the capped panel (588 high) ends offset above the anchor.
    assert.equal(r.y + 588, a.top - 4);
});

test('flipMinRoom: the preferred side is kept while it offers a useful amount of room', () => {
    const tall = { width: 200, height: 700 };
    // anchor bottom 514 in an 800 view: 800 - 514 - 8 - 4 = 274 below, 470 - 12 = 458 above.
    const a = anchor({ top: 470, bottom: 514 });
    const classic = resolvePlacement(a, tall, opts({ constrainHeight: true }));
    assert.equal(classic.side, 'top', 'the classic rule flips: the natural height does not fit below');

    const useful = resolvePlacement(a, tall, opts({ constrainHeight: true, flipMinRoom: 240 }));
    assert.equal(useful.side, 'bottom', '274 px >= 240: stays below');
    assert.equal(useful.y, a.bottom + 4);

    const cramped = resolvePlacement(a, tall, opts({ constrainHeight: true, flipMinRoom: 300 }));
    assert.equal(cramped.side, 'top', '274 px < 300 and the other side is better: flips');
});
