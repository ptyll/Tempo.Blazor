// scheduler.js user-scroll detection for RescrollOnEventsLoaded: the scroller carries a
// data-tm-user-scrolled marker set by wheel / touchmove / a pointerdown in the scrollbar track /
// the scrolling keys — never by a programmatic scrollTo. userScrolled() reads and consumes the
// marker; resetUserScroll() clears it so a fresh (view, range) key starts clean. Hand-rolled
// elements; no DOM engine needed.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';

const schedulerUrl = pathToFileURL(
    path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../scheduler.js')).href;

let scheduler;

async function boot() {
    globalThis.document = {
        readyState: 'complete',
        currentScript: { src: schedulerUrl },
        contains: () => true,
        elementFromPoint: () => null,
        addEventListener() {},
        removeEventListener() {},
    };
    globalThis.window = {
        TempoBlazor: undefined,
        getComputedStyle: el => el.__tmStyle || { direction: '' },
    };
    globalThis.matchMedia = undefined;
    globalThis.requestAnimationFrame = () => 1;
    globalThis.cancelAnimationFrame = () => {};
    await import(`../scheduler.js?${Math.random()}`);
    scheduler = globalThis.window.TempoBlazor.Scheduler;
    await scheduler.ready;
}

test.beforeEach(boot);
test.afterEach(() => {
    scheduler?.destroy?.();
    delete globalThis.document;
    delete globalThis.window;
});

/** A vertical scroller with an 8px scrollbar track on the right and a grid-like client box. */
function scroller({
    clientWidth = 400,
    offsetWidth = 408,
    clientHeight = 300,
    offsetHeight = 300,
    direction = 'ltr',
    isConnected = true,
} = {}) {
    const listeners = new Map();
    const el = {
        clientWidth,
        offsetWidth,
        clientHeight,
        offsetHeight,
        clientLeft: 0,
        clientTop: 0,
        scrollTop: 0,
        scrollHeight: 1200,
        isConnected,
        __tmStyle: { direction },
        dataset: {},
        matches: selector => selector === '[data-tm-scroll]',
        querySelector: () => null,
        addEventListener(type, fn) {
            if (!listeners.has(type)) listeners.set(type, []);
            listeners.get(type).push(fn);
        },
        removeEventListener(type, fn) {
            const fns = listeners.get(type) || [];
            const at = fns.indexOf(fn);
            if (at >= 0) fns.splice(at, 1);
        },
        getAttribute(name) { return el.dataset[name.replace(/^data-tm-/, '').replace(/-([a-z])/g, (_, c) => c.toUpperCase())] ?? null; },
        setAttribute(name, value) {
            const key = name.replace(/^data-tm-/, '').replace(/-([a-z])/g, (_, c) => c.toUpperCase());
            el.dataset[key] = value;
        },
        removeAttribute(name) {
            const key = name.replace(/^data-tm-/, '').replace(/-([a-z])/g, (_, c) => c.toUpperCase());
            delete el.dataset[key];
        },
        getBoundingClientRect: () => ({ left: 0, top: 0, right: offsetWidth, bottom: offsetHeight, width: offsetWidth, height: offsetHeight }),
        fire(type, event = {}) {
            for (const fn of listeners.get(type) || []) fn({ preventDefault() {}, ...event });
        },
    };
    return el;
}

test('a fresh scroller reads as not scrolled and a programmatic scrollTo does not mark it', () => {
    const el = scroller();
    const root = { dataset: { rangeStart: '0', rangeMinutes: '1440' }, querySelector: () => el, matches: () => false };

    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });
    scheduler.scrollToTime(root, 8 * 60);
    assert.equal(scheduler.userScrolled(root), false, 'no wheel, no marker');
});

test('wheel and touchmove inside the scroller mark it; the read consumes the marker', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('wheel', { deltaY: 120 });
    assert.equal(scheduler.userScrolled(root), true, 'wheel marks the scroller');

    // Consumed: a second read sees nothing until the next user gesture.
    assert.equal(scheduler.userScrolled(root), false);

    el.fire('touchmove', { touches: [{}] });
    assert.equal(scheduler.userScrolled(root), true, 'touchmove marks the scroller');
});

test('registerInstance attaches the marker eagerly: a wheel before the first read is caught', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };

    // The real lifecycle: the grid registers at its first render; the user wheels while the
    // delayed provider is still pending; only then does the pending pass read the marker.
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });
    el.fire('wheel', { deltaY: 120 });

    assert.equal(scheduler.userScrolled(root), true);
});

test('scrolling keys mark it; other keys and clicks on the grid do not', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('keydown', { key: 'Enter', target: el });
    el.fire('pointerdown', { clientX: 100, clientY: 100 });
    assert.equal(scheduler.userScrolled(root), false, 'Enter and a content click are not scrolls');

    el.fire('keydown', { key: 'ArrowDown', target: el });
    assert.equal(scheduler.userScrolled(root), true, 'ArrowDown scrolls the container');
});

test('modifier chords and keys typed into an editable child are not scrolls', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    // Alt+arrows move events (the shared move contract), Ctrl/⌘+arrows leave the grid — none of
    // them scroll the container.
    el.fire('keydown', { key: 'ArrowDown', altKey: true, target: el });
    el.fire('keydown', { key: 'ArrowDown', ctrlKey: true, target: el });
    el.fire('keydown', { key: 'ArrowDown', metaKey: true, target: el });
    assert.equal(scheduler.userScrolled(root), false, 'modifier chords are not scroll gestures');

    // A scrolling key typed into a nested editable belongs to that field.
    const input = { closest: sel => (sel.includes('input') ? input : null) };
    el.fire('keydown', { key: 'ArrowDown', target: input });
    el.fire('keydown', { key: 'Home', target: input });
    assert.equal(scheduler.userScrolled(root), false, 'keys inside input/textarea/select/contenteditable are not scrolls');

    // Space activates a focused child control instead of scrolling; only Space on the scroller
    // itself counts.
    const button = { closest: () => null };
    el.fire('keydown', { key: ' ', target: button });
    assert.equal(scheduler.userScrolled(root), false, 'Space on a role=button child activates the control');
    el.fire('keydown', { key: ' ', target: el });
    assert.equal(scheduler.userScrolled(root), true, 'Space on the scroller itself scrolls');
});

test('a pointerdown in the scrollbar track marks it; one over the grid does not', () => {
    const el = scroller({ offsetWidth: 408, clientWidth: 400 });
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('pointerdown', { clientX: 404, clientY: 150 });
    assert.equal(scheduler.userScrolled(root), true, 'the track is the 8px strip at the right edge');
});

test('clicks on the top or the LTR-left strip are grid clicks, not scrollbar clicks', () => {
    // A grid with both scrollbars: the 10px bottom strip is the horizontal track; the 8px right
    // strip the vertical one. The top strip and (in LTR) the left strip belong to the grid.
    const el = scroller({ offsetWidth: 408, clientWidth: 400, offsetHeight: 310, clientHeight: 300 });
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('pointerdown', { clientX: 100, clientY: 2 });
    el.fire('pointerdown', { clientX: 2, clientY: 150 });
    assert.equal(scheduler.userScrolled(root), false, 'the top strip is the grid, and the LTR-left strip is too');

    el.fire('pointerdown', { clientX: 100, clientY: 308 });
    assert.equal(scheduler.userScrolled(root), true, 'the bottom strip is the horizontal track');
});

test('in RTL the vertical track sits at the left edge', () => {
    const el = scroller({ offsetWidth: 408, clientWidth: 400, direction: 'rtl' });
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('pointerdown', { clientX: 2, clientY: 150 });
    assert.equal(scheduler.userScrolled(root), true, 'RTL places the vertical track at the left edge');
});

test('a remounted grid drops disconnected scrollers from the tracked list', () => {
    const stale = scroller({ isConnected: false });
    const root = { querySelector: () => stale, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });
    stale.fire('wheel', { deltaY: 120 });
    assert.equal(scheduler._userScrollScrollers.length, 1);

    // The grid remounts: the fresh scroller attaches and the disconnected one is pruned.
    const fresh = scroller();
    const root2 = { querySelector: () => fresh, matches: () => false };
    scheduler.registerInstance(root2, { invokeMethodAsync: () => Promise.resolve() });
    assert.equal(scheduler._userScrollScrollers.length, 1, 'the disconnected scroller was dropped on attach');
    assert.equal(scheduler._userScrollScrollers[0], fresh);
});

test('resetUserScroll clears a pending marker for a fresh key', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('wheel', { deltaY: 120 });
    scheduler.resetUserScroll(root);
    assert.equal(scheduler.userScrolled(root), false, 'a stale marker from a seen key cannot block a fresh key');

    el.fire('wheel', { deltaY: 120 });
    assert.equal(scheduler.userScrolled(root), true, 'a scroll made after the reset still wins');
});

test('destroy detaches the marker listeners and clears the attribute', () => {
    const el = scroller();
    const root = { querySelector: () => el, matches: () => false };
    scheduler.registerInstance(root, { invokeMethodAsync: () => Promise.resolve() });

    el.fire('wheel', { deltaY: 120 });
    scheduler.destroy();

    el.fire('wheel', { deltaY: 120 });
    assert.equal(el.dataset.userScrolled, undefined, 'destroy removed the marker and its listeners');
    assert.equal(scheduler.userScrolled(root), false);
});

test('the source carries the userScrolled contract the C# interop calls', () => {
    const src = readFileSync(
        path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../scheduler.js'), 'utf8');
    for (const name of ['userScrolled', 'resetUserScroll', 'data-tm-user-scrolled']) {
        assert.ok(src.includes(name), `scheduler.js exposes ${name}`);
    }
});
