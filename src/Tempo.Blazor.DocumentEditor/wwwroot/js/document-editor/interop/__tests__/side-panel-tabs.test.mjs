import assert from 'node:assert/strict';
import test from 'node:test';
import { attachTabScroller, detachTabScroller, inlineScrollOffset, nextTabsCompact, overflowState, scrollLeftForOffset, scrollLeftForTab, syncTabScroller } from '../side-panel-tabs.mjs';

test('scrollLeftForTab: a tab already inside the scroller keeps the scroll', () => {
    assert.equal(scrollLeftForTab({ scrollLeft: 0, clientWidth: 300, tabStart: 20, tabEnd: 90 }), 0);
    assert.equal(scrollLeftForTab({ scrollLeft: 50, clientWidth: 300, tabStart: 120, tabEnd: 220 }), 50);
});

test('scrollLeftForTab: a tab past the end scrolls it in to the nearest edge, with a small margin', () => {
    const left = scrollLeftForTab({ scrollLeft: 0, clientWidth: 300, tabStart: 280, tabEnd: 380 });
    assert.equal(left, 380 - 300 + 8);
});

test('scrollLeftForTab: a tab before the start scrolls back to it', () => {
    assert.equal(scrollLeftForTab({ scrollLeft: 200, clientWidth: 300, tabStart: 60, tabEnd: 130 }), 60 - 8);
    assert.equal(scrollLeftForTab({ scrollLeft: 200, clientWidth: 300, tabStart: 2, tabEnd: 80 }), 0, 'never below zero');
});

test('scrollLeftForTab: a tab wider than the scroller aligns its start', () => {
    assert.equal(scrollLeftForTab({ scrollLeft: 0, clientWidth: 100, tabStart: 150, tabEnd: 400 }), 150 - 8);
});

test('overflowState reports the sides that still have tabs hidden', () => {
    assert.deepEqual(overflowState({ scrollLeft: 0, clientWidth: 300, scrollWidth: 300 }), { start: false, end: false });
    assert.deepEqual(overflowState({ scrollLeft: 0, clientWidth: 300, scrollWidth: 500 }), { start: false, end: true });
    assert.deepEqual(overflowState({ scrollLeft: 100, clientWidth: 300, scrollWidth: 500 }), { start: true, end: true });
    assert.deepEqual(overflowState({ scrollLeft: 200, clientWidth: 300, scrollWidth: 500 }), { start: true, end: false });
});

function fakeTablist({ clientWidth = 300, scrollWidth = 500, scrollLeft = 0, tabs }) {
    const attributes = new Map();
    const listeners = new Map();
    const list = {
        clientWidth,
        scrollWidth,
        scrollLeft,
        getBoundingClientRect: () => ({ left: 1000 }),
        querySelector: selector => (selector === '[role="tab"][aria-selected="true"]' ? tabs.find(tab => tab.selected) ?? null : null),
        setAttribute: (name, value) => attributes.set(name, String(value)),
        getAttribute: name => attributes.get(name) ?? null,
        addEventListener: (name, handler) => listeners.set(name, handler),
        removeEventListener: name => listeners.delete(name),
        listeners,
    };
    for (const tab of tabs) {
        tab.getBoundingClientRect = () => ({ left: 1000 + tab.start - list.scrollLeft, width: tab.end - tab.start });
    }

    return list;
}

test('syncTabScroller scrolls the active tab into view and publishes the overflow sides', () => {
    const list = fakeTablist({ tabs: [{ start: 0, end: 100 }, { start: 100, end: 200 }, { start: 400, end: 500, selected: true }] });

    syncTabScroller(list);

    assert.equal(list.scrollLeft, 500 - 300 + 8);
    assert.equal(list.getAttribute('data-overflow-start'), 'true');
    assert.equal(list.getAttribute('data-overflow-end'), 'false', '208 + 300 reaches the 500 px scroll width');
});

test('syncTabScroller leaves the scroll alone when the active tab is visible, and still publishes the cue', () => {
    const list = fakeTablist({ tabs: [{ start: 0, end: 100, selected: true }, { start: 400, end: 500 }] });

    syncTabScroller(list);

    assert.equal(list.scrollLeft, 0);
    assert.equal(list.getAttribute('data-overflow-start'), 'false');
    assert.equal(list.getAttribute('data-overflow-end'), 'true');
});

test('syncTabScroller tolerates no active tab and a missing element', () => {
    syncTabScroller(null);
    const list = fakeTablist({ tabs: [{ start: 0, end: 100 }] });
    syncTabScroller(list);
    assert.equal(list.scrollLeft, 0);
});

test('attach listens for scroll and keeps the cue in step; detach is idempotent', () => {
    const list = fakeTablist({ tabs: [{ start: 0, end: 100, selected: true }] });
    attachTabScroller(list);
    attachTabScroller(list);
    assert.equal(list.listeners.size, 1, 'a second attach does not stack listeners');

    list.scrollLeft = 120;
    list.listeners.get('scroll')();
    assert.equal(list.getAttribute('data-overflow-start'), 'true');

    detachTabScroller(list);
    detachTabScroller(list);
    assert.equal(list.listeners.size, 0);
});

test('nextTabsCompact drops the badges only on a REAL overflow and brings them back at the width they needed', () => {
    const roomy = nextTabsCompact(undefined, { clientWidth: 352, scrollWidth: 352 });
    assert.equal(roomy.compact, false, 'four labels and their badges fit: nothing is hidden');

    const tight = nextTabsCompact(roomy, { clientWidth: 330, scrollWidth: 372 });
    assert.deepEqual(tight, { compact: true, fullWidth: 372 });

    // with the badges hidden the row no longer overflows - that must not flip them back
    const stillCompact = nextTabsCompact(tight, { clientWidth: 330, scrollWidth: 330 });
    assert.equal(stillCompact.compact, true, 'no flapping');
    assert.equal(nextTabsCompact(stillCompact, { clientWidth: 371, scrollWidth: 371 }).compact, true, 'one pixel short of the full width');
    assert.equal(nextTabsCompact(stillCompact, { clientWidth: 372, scrollWidth: 372 }).compact, false, 'the row has grown to the full width again');
});

test('syncTabScroller publishes data-tabs-overflow next to the overflow sides', () => {
    const fits = fakeTablist({ clientWidth: 400, scrollWidth: 400, tabs: [{ start: 0, end: 100, selected: true }] });
    syncTabScroller(fits);
    assert.equal(fits.getAttribute('data-tabs-overflow'), 'false');

    const overflows = fakeTablist({ clientWidth: 300, scrollWidth: 500, tabs: [{ start: 0, end: 100, selected: true }] });
    syncTabScroller(overflows);
    assert.equal(overflows.getAttribute('data-tabs-overflow'), 'true');
});

// Phase 33 (RTL): a right-to-left row starts at its RIGHT edge and reports scrollLeft as 0 at rest and NEGATIVE values as it moves left.
function fakeRtlTablist({ clientWidth = 300, scrollWidth = 500, scrollLeft = 0, tabs }) {
    const list = fakeTablist({ clientWidth, scrollWidth, scrollLeft, tabs });
    list.ownerDocument = { defaultView: { getComputedStyle: () => ({ direction: 'rtl' }) } };
    list.getBoundingClientRect = () => ({ left: 1000, right: 1000 + clientWidth });
    for (const tab of tabs) {
        tab.getBoundingClientRect = () => ({ right: 1000 + clientWidth - tab.start + Math.abs(list.scrollLeft), left: 0, width: tab.end - tab.start });
    }

    return list;
}

test('overflowState (rtl): the magnitude of a negative scrollLeft is how far the row has moved from its start', () => {
    assert.deepEqual(overflowState({ scrollLeft: 0, clientWidth: 300, scrollWidth: 500, rtl: true }), { start: false, end: true });
    assert.deepEqual(overflowState({ scrollLeft: -100, clientWidth: 300, scrollWidth: 500, rtl: true }), { start: true, end: true });
    assert.deepEqual(overflowState({ scrollLeft: -200, clientWidth: 300, scrollWidth: 500, rtl: true }), { start: true, end: false });
    assert.deepEqual(overflowState({ scrollLeft: 0, clientWidth: 300, scrollWidth: 300, rtl: true }), { start: false, end: false });
});

test('overflowState (rtl): the raw negative value used to read as "at the start" - and an LTR row is unchanged', () => {
    // the pre-normalisation arithmetic: -200 > 1 is false (no start cue) and -200 + 300 < 499 is true (end cue still on) - wrong on both counts
    assert.equal(overflowState({ scrollLeft: -200, clientWidth: 300, scrollWidth: 500, rtl: true }).start, true);
    assert.equal(overflowState({ scrollLeft: -200, clientWidth: 300, scrollWidth: 500, rtl: true }).end, false);
    assert.deepEqual(overflowState({ scrollLeft: 100, clientWidth: 300, scrollWidth: 500 }), { start: true, end: true });
});

test('inlineScrollOffset / scrollLeftForOffset are inverses in both directions', () => {
    for (const rtl of [false, true]) {
        for (const offset of [0, 8, 208]) {
            assert.equal(inlineScrollOffset(scrollLeftForOffset(offset, rtl), rtl), offset);
        }
    }

    assert.equal(scrollLeftForOffset(208, true), -208);
});

test('syncTabScroller (rtl) brings the active tab in with a NEGATIVE scrollLeft and publishes the logical cue', () => {
    const list = fakeRtlTablist({ tabs: [{ start: 0, end: 100 }, { start: 100, end: 200 }, { start: 400, end: 500, selected: true }] });

    syncTabScroller(list);

    assert.equal(list.scrollLeft, -(500 - 300 + 8));
    assert.equal(list.getAttribute('data-overflow-start'), 'true');
    assert.equal(list.getAttribute('data-overflow-end'), 'false');
});

test('syncTabScroller (rtl) leaves a visible active tab alone', () => {
    const list = fakeRtlTablist({ tabs: [{ start: 0, end: 100, selected: true }, { start: 400, end: 500 }] });

    syncTabScroller(list);

    assert.equal(list.scrollLeft, 0);
    assert.equal(list.getAttribute('data-overflow-start'), 'false');
    assert.equal(list.getAttribute('data-overflow-end'), 'true');
});

test('the row publishes data-tabs-dir (the computed direction) for the stylesheet', () => {
    const ltr = fakeTablist({ tabs: [{ start: 0, end: 100, selected: true }] });
    syncTabScroller(ltr);
    assert.equal(ltr.getAttribute('data-tabs-dir'), 'ltr');

    const rtl = fakeRtlTablist({ tabs: [{ start: 0, end: 100, selected: true }] });
    syncTabScroller(rtl);
    assert.equal(rtl.getAttribute('data-tabs-dir'), 'rtl');
});

test('the direction is read once per render, not on every scroll event', () => {
    const list = fakeRtlTablist({ tabs: [{ start: 0, end: 100, selected: true }] });
    let reads = 0;
    list.ownerDocument = { defaultView: { getComputedStyle: () => { reads++; return { direction: 'rtl' }; } } };
    attachTabScroller(list);
    syncTabScroller(list);
    const afterSync = reads;
    assert.ok(afterSync >= 1);

    for (let i = 0; i < 10; i++) {
        list.scrollLeft = -i * 10;
        list.listeners.get('scroll')();
    }

    assert.equal(reads, afterSync, 'ten scroll events cost no style read');
    assert.equal(list.getAttribute('data-tabs-dir'), 'rtl');
    detachTabScroller(list);
});
