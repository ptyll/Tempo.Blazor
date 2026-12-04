import assert from 'node:assert/strict';
import { afterEach, beforeEach, test } from 'node:test';
import { buildMiniToolbarPayload, measureObjectPanelHeight, miniToolbarClipRect } from './entry.mjs';
import { ROTATE_HANDLE_CLEARANCE, ROTATE_HANDLE_OFFSET } from './objects/object-handles.mjs';

// Phase 13 (carry-forward of phase 12): the floating mini / object toolbar is fixed to the viewport, so a bounded frame's doc-region scroller must
// clip it. A selection scrolled out of that scroller reports isVisible:false ('canvas-selection-scrolled-out'); a partly visible one is clamped
// into the clip rect instead of floating over the ribbon.

const saved = { innerWidth: globalThis.innerWidth, innerHeight: globalThis.innerHeight };

beforeEach(() => {
    globalThis.innerWidth = 1200;
    globalThis.innerHeight = 800;
});

afterEach(() => {
    globalThis.innerWidth = saved.innerWidth;
    globalThis.innerHeight = saved.innerHeight;
});

const stack = (pageTop, pageLeft = 100) => ({
    pages: new Map([['0', {
        pageElement: {
            getBoundingClientRect: () => ({ left: pageLeft, top: pageTop, width: 600, height: 800 }),
            getAttribute: () => null,
        },
    }]]),
});

const range = (y = 100, height = 18) => ({
    anchor: { blockId: 'p1', offset: 0 },
    focus: { blockId: 'p1', offset: 5 },
    isCollapsed: false,
    pageIndex: 0,
    boundingRect: { pageIndex: 0, x: 40, y, width: 120, height },
});

const objectState = (y = 100, source = 'pointer') => ({
    anchor: { blockId: 'p1', offset: 0 },
    focus: { blockId: 'p1', offset: 0 },
    isCollapsed: true,
    pageIndex: 0,
    objectSelectionSource: source,
    object: { objectId: 'img1', blockId: 'p1', rect: { x: 40, y, width: 200, height: 120 } },
});

// The same object turned by `rotation` degrees (the rotate handle turns with it).
const rotatedObjectState = (y, rotation) => {
    const state = objectState(y);
    return { ...state, object: { ...state.object, rotation } };
};

const clip = { left: 50, top: 200, right: 750, bottom: 600 };

test('a range inside the clip rect stays visible', () => {
    const payload = buildMiniToolbarPayload(stack(150), range(200), clip);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.reason, 'canvas-selection-range');
    assert.ok(payload.top >= clip.top + 8 && payload.top + payload.height <= clip.bottom - 8);
    assert.ok(payload.left >= clip.left + 8 && payload.left + payload.width <= clip.right - 8);
});

test('a range scrolled above the clip rect is hidden as scrolled out', () => {
    const payload = buildMiniToolbarPayload(stack(-400), range(100), clip);
    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-selection-scrolled-out');
    assert.equal(payload.selection.isCollapsed, false, 'the selection snapshot still rides along');
});

test('a range scrolled below the clip rect is hidden as scrolled out', () => {
    const payload = buildMiniToolbarPayload(stack(700), range(100), clip);
    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-selection-scrolled-out');
});

test('a range with no room above it (it touches the clip top) puts the toolbar BELOW the selection instead of covering it', () => {
    // selection top = 190 + 20 = 210, bottom 228 -> above it the toolbar would sit at 156, outside the clip (top 200).
    const payload = buildMiniToolbarPayload(stack(190), range(20), clip);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.top, 228 + 10, 'under the selection, never over it');
    assert.ok(payload.top >= clip.top + 8);
});

test('a range with no room above AND below stays inside the clip rect', () => {
    // selection spans nearly the whole clip: the toolbar is clamped into the rect.
    const payload = buildMiniToolbarPayload(stack(190), range(20, 400), clip);
    assert.equal(payload.isVisible, true);
    assert.ok(payload.top >= clip.top + 8 && payload.top + payload.height <= clip.bottom - 8);
});

test('the toolbar is clamped to the clip rect horizontally', () => {
    const payload = buildMiniToolbarPayload(stack(150, -100), range(200), clip);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.left, clip.left + 8);
});

test('without a marked scroller the window is the clip: a selection below the fold is hidden', () => {
    const payload = buildMiniToolbarPayload(stack(5000), range(100), null);
    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-selection-scrolled-out');
});

test('without a marked scroller a visible selection keeps today\'s payload', () => {
    const payload = buildMiniToolbarPayload(stack(150), range(200), null);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.reason, 'canvas-selection-range');
    assert.equal(payload.viewportWidth, 1200);
    assert.equal(payload.viewportHeight, 800);
});

test('an object selected inside the clip keeps the object reason and its source', () => {
    const payload = buildMiniToolbarPayload(stack(150), objectState(100, 'keyboard'), clip);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.reason, 'canvas-object-selection');
    assert.equal(payload.objectSelectionSource, 'keyboard');
});

test('the object panel takes the room of the CLIP rect into account, not the window', () => {
    // object top = 150 + 50 = 200, bottom 320; room in the clip below = 600 - 8 - 330 = 262 (< 420) although the window has 462. Above it there is no room either
    // and the clip is too narrow to take the card beside the object (340 .. 560 + 330): the card lies on the image ('overlap'), pulled up to the clip top -
    // never above (over the ribbon).
    const narrowClip = { left: 50, top: 200, right: 560, bottom: 600 };
    const bounded = buildMiniToolbarPayload(stack(150), objectState(50), narrowClip);
    assert.equal(bounded.placement, 'overlap');
    assert.equal(bounded.top, clip.top + 8, 'a card taller than the clip starts at the top of the clip');
    const flowing = buildMiniToolbarPayload(stack(150), objectState(50), null);
    assert.equal(flowing.placement, 'below');
    assert.equal(flowing.top, 320 + 8, 'with room below (none above) the card sits right under the object');
});

test('the object card is pulled up so that its whole height stays inside the clip when the object is low', () => {
    const roomy = { left: 50, top: 100, right: 750, bottom: 780 };
    // object top = 400 + 100 = 500, bottom 620: 780 - 620 - 10 = 150 below (< 420), 500 - 10 - 100 - 8 = 382 above (< 420): below, pulled up to 780 - 420 - 8.
    // The clip is narrow enough that there is no room beside the object either, so the card overlaps it.
    const narrowRoomy = { left: 50, top: 100, right: 560, bottom: 780 };
    const payload = buildMiniToolbarPayload(stack(400), objectState(100), narrowRoomy);
    assert.equal(payload.placement, 'overlap');
    assert.equal(payload.top, 780 - 420 - 8);
    assert.ok(payload.top + 420 <= narrowRoomy.bottom - 8 + 0.001);
});

test('an object near the bottom of a tall clip with room above grows UP from the object top, inside the clip', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    // object top = 500 + 100 = 600, bottom 720: 70 below, 522 above.
    const payload = buildMiniToolbarPayload(stack(500), objectState(100), tall);
    assert.equal(payload.placement, 'above');
    // The card clears the rotate handle too: gap 8 + the handle's 24 px offset and 6 px of its own size / hit padding.
    assert.equal(payload.top, 600 - 8 - ROTATE_HANDLE_CLEARANCE);
    assert.ok(payload.top - 420 >= tall.top + 8, 'the card translated up by its own height stays under the clip top');
});

test('an image near the top of the frame (no room above) never flips above: the card goes below it, not over the ribbon', () => {
    const frame = { left: 50, top: 200, right: 750, bottom: 520 };
    // object top = 190 + 20 = 210, bottom 330: 180 below, none above.
    // (a frame too narrow for a card beside the image: the card stays pulled into the frame, never above it)
    const narrowFrame = { left: 50, top: 200, right: 560, bottom: 520 };
    const payload = buildMiniToolbarPayload(stack(190), objectState(20), narrowFrame);
    assert.equal(payload.isVisible, true);
    assert.equal(payload.placement, 'overlap');
    assert.ok(payload.top >= frame.top + 8);
});

test('miniToolbarClipRect of a flowing editor starts below the sticky ribbon and the ruler', () => {
    const rect = bottom => ({ left: 0, top: bottom - 40, right: 900, bottom, width: 900, height: 40 });
    const ribbon = { getBoundingClientRect: () => rect(120) };
    const ruler = { getBoundingClientRect: () => rect(160) };
    const root = {
        querySelector: selector => selector === '.tm-document-editor__ribbon' ? ribbon : selector.includes('ruler-shell') ? ruler : null,
    };
    const host = { parentElement: null, closest: selector => selector === '.tm-document-editor' ? root : null };

    const clipRect = miniToolbarClipRect(host);

    assert.equal(clipRect.top, 160, 'below the lower of the two sticky bars');
    assert.equal(clipRect.left, 0);
});

test('miniToolbarClipRect of a flowing editor stays between the edges of the document region (the docked inspector is not part of it)', () => {
    const region = { getBoundingClientRect: () => ({ left: 300, top: 150, right: 980, bottom: 900, width: 680, height: 750 }) };
    const root = { querySelector: selector => (selector === '[data-region="doc"]' ? region : null) };
    const host = { parentElement: null, closest: selector => (selector === '.tm-document-editor' ? root : null) };

    const clipRect = miniToolbarClipRect(host);

    assert.equal(clipRect.left, 300);
    assert.equal(clipRect.right, 980);
    assert.equal(clipRect.bottom, Infinity);
});

test('miniToolbarClipRect of a bounded frame never starts above the sticky ruler that covers the top of its scroller', () => {
    const scroller = {
        getAttribute: name => (name === 'data-scroll-viewport' ? 'true' : null),
        getBoundingClientRect: () => ({ left: 10, top: 60, right: 710, bottom: 560, width: 700, height: 500 }),
        contains: () => true,
        isConnected: true,
        parentElement: null,
    };
    const ruler = { getBoundingClientRect: () => ({ left: 10, top: 60, right: 710, bottom: 100, width: 700, height: 40 }) };
    const root = { querySelector: selector => selector.includes('ruler-shell') ? ruler : null };
    const host = { parentElement: scroller, closest: () => root };

    assert.deepEqual(miniToolbarClipRect(host), { left: 10, top: 100, right: 710, bottom: 560 });
});

test('an object scrolled out of the clip is hidden but keeps its source and the object selection', () => {
    const payload = buildMiniToolbarPayload(stack(-600), objectState(100, 'pointer'), clip);
    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-selection-scrolled-out');
    assert.equal(payload.objectSelectionSource, 'pointer');
    assert.equal(payload.selection.objectSelection.objectId, 'img1');
});

test('miniToolbarClipRect is the marked scroller\'s rect, or null without one', () => {
    const scroller = {
        getAttribute: name => (name === 'data-scroll-viewport' ? 'true' : null),
        getBoundingClientRect: () => ({ left: 10, top: 60, right: 710, bottom: 560, width: 700, height: 500 }),
        contains: () => true,
        isConnected: true,
        parentElement: null,
    };
    const host = { parentElement: scroller };
    assert.deepEqual(miniToolbarClipRect(host), { left: 10, top: 60, right: 710, bottom: 560 });
    assert.equal(miniToolbarClipRect({ parentElement: null }), null);
});

// A scroll frame that extends the progressive first layout takes the early-return path: the toolbar clip is still re-evaluated there.
import { CanvasDocumentEngine } from './entry.mjs';

test('handleScroll re-evaluates the toolbar clip on the progressive-layout path too', () => {
    const calls = [];
    const fake = {
        scrollRenderPending: false,
        mounted: true,
        document: { defaultView: { requestAnimationFrame: callback => callback() } },
        performanceMetrics: { recordScrollFrame() {} },
        engineOptions: { progressiveFirstLayout: true },
        progressiveLayout: { complete: false, laidPages: 1 },
        progressivePagesForViewport: () => 5,
        render: options => calls.push(['render', options.progressiveTargetPages]),
        repaint: () => calls.push(['repaint']),
        refreshMiniToolbarClip: () => calls.push(['refresh']),
    };

    CanvasDocumentEngine.prototype.handleScroll.call(fake);

    assert.deepEqual(calls.map(call => call[0]), ['render', 'refresh']);
});

test('handleScroll re-evaluates the toolbar clip after a plain repaint', () => {
    const calls = [];
    const fake = {
        scrollRenderPending: false,
        mounted: true,
        document: { defaultView: { requestAnimationFrame: callback => callback() } },
        performanceMetrics: { recordScrollFrame() {} },
        engineOptions: { progressiveFirstLayout: false },
        progressiveLayout: { complete: true },
        render: () => calls.push(['render']),
        repaint: () => calls.push(['repaint']),
        refreshMiniToolbarClip: () => calls.push(['refresh']),
    };

    CanvasDocumentEngine.prototype.handleScroll.call(fake);

    assert.deepEqual(calls.map(call => call[0]), ['repaint', 'refresh']);
});

test('the card height is MEASURED from the rendered object toolbar (offsetHeight), 420 only as the fallback', () => {
    const card = { offsetHeight: 300 };
    const root = { querySelector: selector => (selector === '.tm-document-editor__mini-toolbar--object' ? card : null) };
    assert.equal(measureObjectPanelHeight({ closest: () => root }), 300);
    assert.equal(measureObjectPanelHeight({ closest: () => ({ querySelector: () => null }) }), 420, 'no card rendered yet');
    assert.equal(measureObjectPanelHeight({ closest: () => ({ querySelector: () => ({ offsetHeight: 0 }) }) }), 420, 'an unmeasurable card');
    assert.equal(measureObjectPanelHeight({}), 420);
});

test('a measured card height decides the placement: a 300 px card fits below where the 420 px estimate would not', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    // object top = 380 + 100 = 480, bottom 600: 800 - 8 - 610 = 182 below, 480 - 8 - 30 (rotate handle) - 60 - 8 = 374 above.
    assert.equal(buildMiniToolbarPayload(stack(380), objectState(100), tall).placement, 'side', 'the 420 px estimate fits neither above nor below -> beside the object');
    const above = buildMiniToolbarPayload(stack(380), objectState(100), tall, 300);
    assert.equal(above.placement, 'above', 'a measured 300 px card fits above the object');
    assert.equal(above.top, 480 - 8 - ROTATE_HANDLE_CLEARANCE);
});

// Phase 20 (carry-forward of the phase 18 UX review): the image card used to land ON the image when the frame had no room above or below it, and then
// repeated the open Image inspector. It now goes BESIDE the object first; only with room on no side is it reported as 'overlap'.
test('with no room above or below the card goes beside the object, on its right edge, at the object top', () => {
    const frame = { left: 50, top: 200, right: 900, bottom: 520 };
    // object x 140 .. 340 (page left 100 + 40, width 200), top = 190 + 20 = 210, bottom 330; right side: 900 - 8 - 350 = 542 >= 320.
    const payload = buildMiniToolbarPayload(stack(190), objectState(20), frame);
    assert.equal(payload.placement, 'side');
    assert.equal(payload.left, 340 + 8, 'the card starts a gap to the right of the object');
    assert.ok(payload.left + payload.width <= frame.right - 8 + 0.001, 'the card stays inside the clip');
    // top = max(clip top + 8, min(object top 210, clip bottom - 420 - 8)) = max(208, 92): inside the clip, never above its top
    assert.equal(payload.top, 208);
    assert.ok(payload.top >= frame.top + 8);
});

test('the side card moves to the LEFT of the object when its right edge has no room', () => {
    const frame = { left: 50, top: 200, right: 700, bottom: 520 };
    // object x 340 .. 540 (page left 300 + 40): right: 700 - 8 - 550 = 142 < 320; left: 340 - 10 - 58 = 272 < 320 too -> overlap with page left 300.
    const none = buildMiniToolbarPayload(stack(190, 300), objectState(20), frame);
    assert.equal(none.placement, 'overlap', 'no side has 320 px');
    const wide = { left: 0, top: 200, right: 700, bottom: 520 };
    // page left 380: object x 420 .. 620; right: 700 - 8 - 630 = 62 < 320; left: 420 - 10 - 8 = 402 >= 320 -> left side.
    const left = buildMiniToolbarPayload(stack(190, 380), objectState(20), wide);
    assert.equal(left.placement, 'side');
    assert.equal(left.left, 420 - 8 - left.width, 'the card ends a gap before the object');
    assert.ok(left.left >= wide.left + 8);
});

test('a card that fits below or above is never moved beside the object', () => {
    const roomy = { left: 50, top: 60, right: 1100, bottom: 800 };
    assert.equal(buildMiniToolbarPayload(stack(100), objectState(0), roomy).placement, 'below');
    assert.equal(buildMiniToolbarPayload(stack(500), objectState(100), roomy).placement, 'above');
});

test('the side card keeps its whole height inside the clip: it is pulled up from the object top when it would hang below', () => {
    const frame = { left: 50, top: 100, right: 900, bottom: 520 };
    // object top = 400 + 0 = 400, bottom 520: no room below (0), above 400 - 10 - 100 - 8 = 282 < 420 -> side; top clamp: 520 - 420 - 8 = 92 -> max(108, ...) = 108.
    const payload = buildMiniToolbarPayload(stack(400), objectState(0), frame);
    assert.equal(payload.placement, 'side');
    assert.equal(payload.top, frame.top + 8);
});

// Phase 20 (fix round): beside an open Image inspector the card is its first row only, so the engine sizes it by that - the host marks the editor root with
// data-image-card="actions" - and the card is 360 wide so the action row fits on one line.
test('the card height estimate is the compact row while the editor root says the card is actions-only', () => {
    const root = { querySelector: () => null, getAttribute: name => (name === 'data-image-card' ? 'actions' : null) };
    assert.equal(measureObjectPanelHeight({ closest: () => root }), 60);
    const full = { querySelector: () => null, getAttribute: () => null };
    assert.equal(measureObjectPanelHeight({ closest: () => full }), 420);
});

test('a rendered card is measured even when the root says actions-only (the measurement wins over the estimate)', () => {
    const root = { querySelector: () => ({ offsetHeight: 58 }), getAttribute: () => 'actions' };
    assert.equal(measureObjectPanelHeight({ closest: () => root }), 58);
});

test('an actions-only card fits ABOVE an object with a small room where the full card would not', () => {
    const tall = { left: 50, top: 60, right: 640, bottom: 800 };
    // object top = 380 + 100 = 480, bottom 600: 800 - 8 - 610 = 182 below; a clip this narrow has no room beside the object either.
    assert.equal(buildMiniToolbarPayload(stack(380), objectState(100), tall, 420).placement, 'overlap');
    assert.equal(buildMiniToolbarPayload(stack(380), objectState(100), tall, 60).placement, 'above');
});

test('the object card is 360 px wide', () => {
    const payload = buildMiniToolbarPayload(stack(150), objectState(100), { left: 0, top: 0, right: 1200, bottom: 900 });
    assert.equal(payload.width, 360);
});

// Phase 25 (UX review of the card): ABOVE first. A card below the image covered the caption and the text under it.
test('the card goes ABOVE the object when the room above holds it, even when the room below would hold it too', () => {
    const roomy = { left: 50, top: 60, right: 1100, bottom: 900 };
    // object top = 500 + 100 = 600 (room above 600 - 8 - 30 (the rotate handle) - 60 - 8 = 494), bottom 720 (room below 900 - 8 - 728 = 164 < 420): above.
    assert.equal(buildMiniToolbarPayload(stack(500), objectState(100), roomy).placement, 'above');
    // object top = 320 + 100 = 420 (room above 420 - 106 = 314 < 420), bottom 540 (room below 900 - 8 - 548 = 344 < 420) -> side; with a 300 px card: above wins over below.
    assert.equal(buildMiniToolbarPayload(stack(320), objectState(100), roomy, 300).placement, 'above');
    const both = { left: 50, top: 0, right: 1100, bottom: 1400 };
    assert.equal(buildMiniToolbarPayload(stack(500), objectState(100), both).placement, 'above', 'room on both sides: above');
    assert.equal(buildMiniToolbarPayload(stack(0), objectState(20), both).placement, 'below', 'no room above: below');
});

test('the card below an image starts under its caption, never on it', () => {
    const caption = { x: 40, y: 124, width: 200, height: 22 };
    // image rect y 20 .. 140 on a page at 190 -> bottom 330; the caption reaches 190 + 146 = 336.
    const state = { ...objectState(20), object: { ...objectState(20).object, captionRect: caption } };
    const below = buildMiniToolbarPayload(stack(190), state, { left: 0, top: 200, right: 1200, bottom: 900 });
    assert.equal(below.placement, 'below');
    assert.equal(below.top, 190 + 146 + 8, 'a gap under the caption');
    const bare = buildMiniToolbarPayload(stack(190), objectState(20), { left: 0, top: 200, right: 1200, bottom: 900 });
    assert.equal(bare.top, 190 + 140 + 8, 'without a caption the card starts under the image');
});

// An open inspector sheet (tablet, a narrow desktop) overlays the right of the document region: the card may neither lie on it nor sit under its edge.
const hostWithSheet = (sheetLeft, regionRight = 1000) => {
    const rect = (left, right) => ({ left, right, top: 100, bottom: 800, width: right - left, height: 700 });
    const root = {
        querySelector: selector => {
            if (selector === '[data-region="doc"]') return { getBoundingClientRect: () => rect(380, regionRight) };
            if (selector.startsWith('[data-region="inspector"]')) {
                return sheetLeft == null ? null : { querySelector: () => ({ getBoundingClientRect: () => rect(sheetLeft, regionRight) }) };
            }
            return null;
        },
    };
    return { closest: () => root, parentElement: null };
};

test('miniToolbarClipRect stops at the left edge of an open overlay inspector sheet (a gap before it)', () => {
    assert.equal(miniToolbarClipRect(hostWithSheet(600)).right, 600 - 8);
    assert.equal(miniToolbarClipRect(hostWithSheet(null)).right, 1000, 'no sheet: the region edge');
});

test('the card is hidden - never laid over the sheet - when the sheet leaves less room than its width', () => {
    const narrow = { left: 382, top: 200, right: 592, bottom: 800, limitedBySheet: true };
    const payload = buildMiniToolbarPayload(stack(150, 382), objectState(100), narrow);
    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-object-no-room');
    assert.equal(payload.objectSelectionSource, 'pointer', 'the deliberate selection still opens the inspector');
    const roomy = buildMiniToolbarPayload(stack(150, 382), objectState(100), { left: 382, top: 200, right: 800, bottom: 800, limitedBySheet: true });
    assert.equal(roomy.isVisible, true);
    assert.ok(roomy.left + roomy.width <= 800 - 8 + 0.001);
});

test('a narrow region WITHOUT an overlay sheet (a phone: the card is docked) never hides the card', () => {
    const phone = { left: 16, top: 100, right: 374, bottom: 800 };
    assert.equal(buildMiniToolbarPayload(stack(150, 16), objectState(100), phone).isVisible, true);
});

test('miniToolbarClipRect reports limitedBySheet only while an overlay sheet caps it', () => {
    assert.equal(miniToolbarClipRect(hostWithSheet(600)).limitedBySheet, true);
    assert.notEqual(miniToolbarClipRect(hostWithSheet(null)).limitedBySheet, true);
});

// Phase 25 (review C1): a revision / comment marker lies over its text; the click that ends a drag or a double click on it must not replace the range the gesture selected.
test('a click on a marker selects its thread only when the press left a caret; after a drag or a double click (a range) it leaves the selection alone', () => {
    const marker = { closest: selector => (selector.includes('data-revision-id') ? marker : null), getAttribute: name => (name === 'data-revision-id' ? 'rev-1' : '') };
    const run = selection => {
        const calls = [];
        const fake = {
            selectionController: { getSelection: () => selection },
            selectRevision: id => calls.push(['select', id]),
            liveRegion: { announceRevision: () => {} },
            onAnnotationSelected: () => {},
        };
        let prevented = false;
        CanvasDocumentEngine.prototype.handleClick.call(fake, { target: marker, preventDefault: () => { prevented = true; }, stopPropagation: () => {} });
        return { calls, prevented };
    };

    const caret = run({ anchor: { blockId: 'p1', offset: 3 }, focus: { blockId: 'p1', offset: 3 } });
    assert.deepEqual(caret.calls, [['select', 'rev-1']]);
    assert.equal(caret.prevented, true);

    const range = run({ anchor: { blockId: 'p1', offset: 3 }, focus: { blockId: 'p1', offset: 9 } });
    assert.deepEqual(range.calls, []);
    assert.equal(range.prevented, false);
});

// Phase 25: the card flips between the full toolbar and the one-row card; a measurement of the card in the OTHER mode is stale for the next placement.
test('a measurement of the card in the other mode (full vs one-row) is ignored in favour of the estimate of the wanted mode', () => {
    const cardOf = (height, actionsOnly) => ({ offsetHeight: height, querySelector: selector => (selector === '[data-actions-only="true"]' && actionsOnly ? {} : null) });
    const hostOf = (card, rootMode) => ({ closest: () => ({ querySelector: () => card, getAttribute: name => (name === 'data-image-card' ? rootMode : null) }) });

    assert.equal(measureObjectPanelHeight(hostOf(cardOf(58, true), null)), 420, 'a one-row card measured, the full one wanted');
    assert.equal(measureObjectPanelHeight(hostOf(cardOf(300, false), 'actions')), 60, 'the full card measured, the one-row one wanted');
    assert.equal(measureObjectPanelHeight(hostOf(cardOf(300, false), null)), 300, 'same mode: the measurement wins');
    assert.equal(measureObjectPanelHeight(hostOf(cardOf(58, true), 'actions')), 58, 'same mode: the measurement wins');
});

test('replaceObjectCardPlacement reports a new placement once the card changed mode, and nothing when the placement is the same', () => {
    const reports = [];
    const objectSelection = objectState(100, 'pointer');
    const fake = {
        host: { closest: () => ({ querySelector: () => null, getAttribute: name => (name === 'data-image-card' ? 'actions' : null) }) },
        document: {},
        canvasStack: stack(150),
        lastSelectionStateForToolbar: objectSelection,
        lastMiniToolbarPayload: { isVisible: true, placement: 'below', top: 1, left: 1 },
        onSelectionChange: payload => reports.push(payload),
        publishMiniToolbarReason: CanvasDocumentEngine.prototype.publishMiniToolbarReason,
    };

    CanvasDocumentEngine.prototype.replaceObjectCardPlacement.call(fake);
    assert.equal(reports.length, 1, 'the one-row card needs another placement than the old one');
    assert.equal(reports[0].objectSelectionSource, 'layout', 'a re-report never reopens an inspector the reader closed');
    assert.equal(fake.lastMiniToolbarPayload, reports[0]);

    CanvasDocumentEngine.prototype.replaceObjectCardPlacement.call(fake);
    assert.equal(reports.length, 1, 'the same placement is not reported again');

    fake.lastMiniToolbarPayload = { isVisible: false };
    CanvasDocumentEngine.prototype.replaceObjectCardPlacement.call(fake);
    assert.equal(reports.length, 1, 'a hidden card is left to the next selection report');
});

// Phase 33 (UX 1 closed): the TEXT mini toolbar never lies over an overlay inspector sheet either. The clip rect stops at the sheet; when what is left of the document region is
// narrower than the 360 px toolbar (+ its margins) the toolbar is hidden - the old `max(clip.left + 8, ...)` clamp pushed it over the sheet instead (measured at 820: 14 px of the toolbar on the sheet).
test('a text selection with an overlay inspector sheet that leaves too little room hides the toolbar instead of laying it over the sheet', () => {
    const sheetClip = { left: 41, top: 200, right: 387, bottom: 600, limitedBySheet: true };

    const payload = buildMiniToolbarPayload(stack(150, 60), range(200), sheetClip);

    assert.equal(payload.isVisible, false);
    assert.equal(payload.reason, 'canvas-selection-no-room');
});

test('a text selection beside an overlay sheet keeps the toolbar whole inside the room the sheet leaves', () => {
    const sheetClip = { left: 41, top: 200, right: 700, bottom: 600, limitedBySheet: true };

    const payload = buildMiniToolbarPayload(stack(150, 60), range(200), sheetClip);

    assert.equal(payload.isVisible, true);
    assert.ok(payload.left + payload.width <= sheetClip.right - 8, `the toolbar ends before the sheet: ${payload.left + payload.width} <= ${sheetClip.right - 8}`);
    assert.ok(payload.left >= sheetClip.left + 8);
});

test('a narrow clip WITHOUT a sheet (a phone) keeps the old clamp: the toolbar is never hidden for lack of room', () => {
    const payload = buildMiniToolbarPayload(stack(150, 0), range(200), { left: 0, top: 200, right: 340, bottom: 600 });

    assert.equal(payload.isVisible, true);
});

// The room is measured with the SAME two numbers the clamp uses (360 px + 8 px a side): 376 px of clip fits, 375 does not.
test('the no-room boundary: a clip 376 px wide keeps the text toolbar, 375 px hides it (named constants shared by the check and the clamp)', () => {
    const fits = buildMiniToolbarPayload(stack(150, 60), range(200), { left: 100, top: 200, right: 476, bottom: 600, limitedBySheet: true });
    const short = buildMiniToolbarPayload(stack(150, 60), range(200), { left: 100, top: 200, right: 475, bottom: 600, limitedBySheet: true });

    assert.equal(fits.isVisible, true);
    assert.ok(fits.left >= 108 && fits.left + fits.width <= 476 - 8 + 1e-9, `inside the clip with the margins: ${fits.left}..${fits.left + fits.width}`);
    assert.equal(short.isVisible, false);
    assert.equal(short.reason, 'canvas-selection-no-room');
    // without a sheet the same narrow clip is a phone: never hidden
    assert.equal(buildMiniToolbarPayload(stack(150, 60), range(200), { left: 100, top: 200, right: 475, bottom: 600 }).isVisible, true);
});

test('closing the inspector sheet recomputes the text toolbar, and the reason is published on the editor root', () => {
    let sheetLeft = 500;
    const attributes = new Map();
    const rect = (left, right) => ({ left, right, top: 100, bottom: 800, width: right - left, height: 700 });
    const root = {
        setAttribute: (name, value) => attributes.set(name, String(value)),
        querySelector: selector => {
            if (selector === '[data-region="doc"]') return { getBoundingClientRect: () => rect(380, 1000) };
            if (selector.startsWith('[data-region="inspector"]')) {
                return sheetLeft == null ? null : { querySelector: () => ({ getBoundingClientRect: () => rect(sheetLeft, 1000) }) };
            }
            return null;
        },
    };
    const reports = [];
    const fake = {
        host: { closest: () => root, parentElement: null },
        document: {},
        canvasStack: stack(150, 400),
        lastSelectionStateForToolbar: range(200),
        lastMiniToolbarPayload: null,
        onSelectionChange: payload => reports.push(payload),
        publishMiniToolbarReason: CanvasDocumentEngine.prototype.publishMiniToolbarReason,
    };

    CanvasDocumentEngine.prototype.recomputeMiniToolbar.call(fake);
    assert.equal(reports.length, 1);
    assert.equal(reports[0].isVisible, false, 'the sheet leaves 112 px: no room');
    assert.equal(attributes.get('data-mini-toolbar-reason'), 'canvas-selection-no-room');

    CanvasDocumentEngine.prototype.recomputeMiniToolbar.call(fake);
    assert.equal(reports.length, 1, 'nothing changed: nothing reported');

    sheetLeft = null;
    CanvasDocumentEngine.prototype.recomputeMiniToolbar.call(fake);
    assert.equal(reports.length, 2);
    assert.equal(reports[1].isVisible, true, 'the sheet closed: the toolbar is back');
    assert.equal(attributes.get('data-mini-toolbar-reason'), 'canvas-selection-range');
});

// The inspector region can be REPLACED (phone <-> tablet render another element): the sheet watchers follow it.
test('when the inspector region is replaced, the observer and the transitionend listener move to the new element and the old ones are released', () => {
    const observers = [];
    class FakeObserver {
        constructor(callback) { this.callback = callback; this.targets = []; this.disconnected = false; observers.push(this); }
        observe(target, options) { this.targets.push({ target, options }); }
        disconnect() { this.disconnected = true; }
    }
    const makeRegion = () => ({ listeners: new Map(), parentElement: null,
        addEventListener(name, fn) { this.listeners.set(name, fn); }, removeEventListener(name) { this.listeners.delete(name); } });
    const parent = { };
    const first = makeRegion();
    const second = makeRegion();
    first.parentElement = parent;
    second.parentElement = parent;
    let current = first;
    const root = { setAttribute() {}, querySelector: selector => (selector === '[data-region="inspector"]' ? current : null) };
    const reports = [];
    const fake = {
        host: { closest: () => root },
        document: { defaultView: { MutationObserver: FakeObserver } },
        lastSelectionStateForToolbar: null,
        recomputeMiniToolbar() { reports.push('recompute'); },
        replaceObjectCardPlacement() {},
        bindInspectorRegion: CanvasDocumentEngine.prototype.bindInspectorRegion,
    };

    CanvasDocumentEngine.prototype.attachObjectCardModeObserver.call(fake);
    const sheetObserver = fake.inspectorSheetObserver;
    assert.equal(fake.inspectorRegion, first);
    assert.ok(first.listeners.has('transitionend'));
    const parentObserver = fake.inspectorParentObserver;
    assert.deepEqual(parentObserver.targets[0], { target: parent, options: { childList: true } }, 'the parent of the region is watched for child changes');

    current = second;
    parentObserver.callback();

    assert.equal(fake.inspectorRegion, second, 'rebound to the new element');
    assert.ok(second.listeners.has('transitionend'));
    assert.equal(first.listeners.size, 0, 'the old listener is gone');
    assert.equal(sheetObserver.disconnected, true, 'the old observer is released');
    assert.notEqual(fake.inspectorSheetObserver, sheetObserver);
    assert.equal(fake.inspectorSheetObserver.targets[0].target, second);
    assert.deepEqual(reports, ['recompute'], 'the placement is computed again for the new region');

    parentObserver.callback();
    assert.equal(fake.inspectorSheetObserver.targets.length, 1, 'an unchanged region is not rebound');
});

// Phase 39: an end-aligned picture sits at the right edge of the page; the card (360 wide) centred on it used to stick out past the page's edge (and, with a docked
// inspector, nearly onto it). The card is kept inside the PAGE (the body rect) as well as inside the clip.
test('the object card of a picture at the right edge of the page stays inside the page', () => {
    const state = objectState(300);
    state.object.rect = { x: 400, y: 300, width: 200, height: 120 };
    const payload = buildMiniToolbarPayload(stack(150), state, { left: 50, top: 100, right: 900, bottom: 780 });
    assert.equal(payload.isVisible, true);
    // page: left 100, width 600 -> right 700
    assert.ok(payload.left + payload.width <= 700 - 8 + 0.001, `the card ends inside the page (left ${payload.left}, width ${payload.width})`);
    assert.ok(payload.left >= 100 + 8 - 0.001, 'and starts inside it');
});

test('the object card of a picture at the left edge of the page stays inside the page', () => {
    const state = objectState(300);
    state.object.rect = { x: 0, y: 300, width: 100, height: 120 };
    const payload = buildMiniToolbarPayload(stack(150, 300), state, { left: 50, top: 100, right: 1100, bottom: 780 });
    assert.ok(payload.left >= 300 + 8 - 0.001, `the card starts inside the page (left ${payload.left})`);
});

test('a page narrower than the card falls back to the clip', () => {
    const narrowPage = {
        pages: new Map([['0', { pageElement: { getBoundingClientRect: () => ({ left: 100, top: 150, width: 300, height: 800 }), getAttribute: () => null } }]]),
    };
    const state = objectState(300);
    const payload = buildMiniToolbarPayload(narrowPage, state, { left: 50, top: 100, right: 900, bottom: 780 });
    assert.equal(payload.isVisible, true);
    assert.ok(payload.left >= 50 + 8 && payload.left + payload.width <= 900 - 8);
});

test('an ABOVE card never lies on the rotate handle: its bottom edge is above the handle, scaled with the zoom', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    const payload = buildMiniToolbarPayload(stack(500), objectState(100), tall);
    assert.equal(payload.placement, 'above');
    const objectTop = 600;
    const handleTop = objectTop - ROTATE_HANDLE_CLEARANCE; // the handle's offset over the top edge plus half a handle and its hit padding
    assert.ok(payload.top <= handleTop - 8 + 0.001, 'the card (which grows up from payload.top) ends above the handle with a gap');
});

// The handle turns with the object (it floats ROTATE_HANDLE_OFFSET from the edge on the object's own axis).
// Object: page top 500, rect y 100 / height 120 -> top 600, centre 660, bottom 720; the handle sits (60 + 24) px from the centre.
test('a rotated object carries its rotate handle round: at 180 degrees the handle is UNDER the object and the card above it needs no extra clearance', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    const payload = buildMiniToolbarPayload(stack(500), rotatedObjectState(100, 180), tall);
    assert.equal(payload.placement, 'above');
    assert.equal(payload.top, 600 - 8, 'nothing sits over the top edge, so the card is right above the object');
});

test('at 180 degrees a card BELOW the object starts under the handle, not on it', () => {
    const both = { left: 50, top: 0, right: 1100, bottom: 1400 };
    // page top 0: the object spans 100 .. 220 (centre 160); the turned handle is at 160 + 84 = 244, its target reaches 6 px further.
    const payload = buildMiniToolbarPayload(stack(0), rotatedObjectState(100, 180), both);
    assert.equal(payload.placement, 'below');
    const handleBottom = 160 + (60 + ROTATE_HANDLE_OFFSET) + (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET);
    assert.equal(payload.top, handleBottom + 8);
    assert.ok(payload.top > 220 + 8, 'lower than the card of an unrotated object');
    assert.equal(buildMiniToolbarPayload(stack(0), objectState(100), both).top, 220 + 8, 'an unrotated object keeps the card right under it');
});

test('at 45 degrees the card above clears the raised corners of the rotated box and the handle that swung up and to the right', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    const payload = buildMiniToolbarPayload(stack(500), rotatedObjectState(100, 45), tall);
    assert.equal(payload.placement, 'above');
    const cornerTop = 660 - (200 + 120) / 2 * Math.SQRT1_2;
    const handleTop = 660 - (60 + ROTATE_HANDLE_OFFSET) * Math.cos(Math.PI / 4) - (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET) * Math.SQRT2; // the turned square target
    assert.ok(cornerTop < 600, 'the rotated corner rises over the unrotated top edge');
    assert.ok(Math.abs(payload.top - (Math.min(cornerTop, handleTop) - 8)) < 0.001, `the card ends ${payload.top} over the corner at ${cornerTop} / handle at ${handleTop}`);
    assert.ok(payload.top < 600 - 8, 'higher than the card of an object that is not rotated');
});

test('at 135 degrees a card BELOW starts under the lowered corners and the handle', () => {
    const both = { left: 50, top: 0, right: 1100, bottom: 1400 };
    const payload = buildMiniToolbarPayload(stack(0), rotatedObjectState(100, 135), both);
    assert.equal(payload.placement, 'below');
    const cornerBottom = 160 + (200 + 120) / 2 * Math.SQRT1_2;
    const handleBottom = 160 + (60 + ROTATE_HANDLE_OFFSET) * Math.SQRT1_2 + (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET) * Math.SQRT2;
    assert.ok(Math.abs(payload.top - (Math.max(cornerBottom, handleBottom) + 8)) < 0.001);
});

// Phase 48: a SIDE card is placed from the rotated box and the handle, which at 90 / 270 degrees lies on the right / left of the object.
// Object x 40 + page left, 200 x 120, centre 140 over the page left; turned 90 degrees it spans 120 high x 200 wide -> 120..? (60 each way in x, 100 in y).
test('at 90 degrees the handle is on the right and a SIDE card on the right starts beyond its target', () => {
    const shallow = { left: 50, top: 520, right: 1100, bottom: 800 };
    const payload = buildMiniToolbarPayload(stack(500), rotatedObjectState(100, 90), shallow);
    assert.equal(payload.placement, 'side');
    const handleRight = 100 + 140 + (60 + ROTATE_HANDLE_OFFSET) + (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET);
    assert.equal(payload.left, handleRight + 8);
    assert.ok(payload.left > 100 + 140 + 60 + 8, 'further right than the rotated edge of the object');
});

test('at 90 degrees a SIDE card on the LEFT starts at the rotated edge, left of the object (the handle is on the other side)', () => {
    // page left 500: the turned box spans 580 .. 700, its handle target reaches 730; only 154 px are free on the right, so the card goes to the left.
    const narrow = buildMiniToolbarPayload(stack(500, 500), rotatedObjectState(100, 90), { left: 50, top: 520, right: 900, bottom: 800 });
    assert.equal(narrow.placement, 'side');
    assert.equal(narrow.left, 580 - 8 - 360);
    assert.ok(narrow.left + narrow.width <= 572, 'the card ends a gap before the rotated edge');
});

test('at 270 degrees the handle is on the left and a SIDE card on the left ends before its target', () => {
    const shallow = { left: 50, top: 520, right: 1000, bottom: 800 };
    const payload = buildMiniToolbarPayload(stack(500, 700), rotatedObjectState(100, 270), shallow);
    assert.equal(payload.placement, 'side');
    const handleLeft = 700 + 140 - (60 + ROTATE_HANDLE_OFFSET) - (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET);
    assert.equal(payload.left, handleLeft - 8 - 360);
    assert.ok(payload.left + payload.width <= handleLeft - 8);
});

// Object turned by 90 degrees, page top 0: the unrotated rect spans 100 .. 220 high, the turned box 60 .. 260 (centre 160, 100 each way).
test('a rotated object is judged by its TURNED box: visible while a corner of it reaches into the clip, hidden once the box is above it', () => {
    const visible = buildMiniToolbarPayload(stack(0), rotatedObjectState(100, 90), { left: 50, top: 230, right: 1100, bottom: 800 });
    assert.equal(visible.isVisible, true, 'the unrotated rect (bottom 220) is above the clip top 230, the turned box (bottom 260) is not');
    const hidden = buildMiniToolbarPayload(stack(0), rotatedObjectState(100, 90), { left: 50, top: 261, right: 1100, bottom: 800 });
    assert.equal(hidden.isVisible, false);
    assert.equal(hidden.reason, 'canvas-selection-scrolled-out');
});

test('at 45 degrees a SMALL object puts the card above its handle (the turned square target), not above its box', () => {
    const tall = { left: 50, top: 60, right: 750, bottom: 800 };
    const state = objectState(100);
    const small = { ...state, object: { ...state.object, rect: { x: 40, y: 100, width: 20, height: 20 }, rotation: 45 } };
    const payload = buildMiniToolbarPayload(stack(500), small, tall);
    assert.equal(payload.placement, 'above');
    // centre y 610; the handle centre is 34 px out on the turned axis, its target reaches 6 * (sin + cos) around it.
    const handleTop = 610 - (10 + ROTATE_HANDLE_OFFSET) * Math.SQRT1_2 - (ROTATE_HANDLE_CLEARANCE - ROTATE_HANDLE_OFFSET) * Math.SQRT2;
    const boxTop = 610 - 20 * Math.SQRT1_2;
    assert.ok(handleTop < boxTop, 'the handle decides');
    assert.ok(Math.abs(payload.top - (handleTop - 8)) < 0.001, `${payload.top} vs ${handleTop - 8}`);
});
