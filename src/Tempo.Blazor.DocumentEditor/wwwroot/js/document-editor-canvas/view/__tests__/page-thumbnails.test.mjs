import test from 'node:test';
import assert from 'node:assert/strict';
import {
    PAGE_THUMBNAIL_DEFAULTS,
    createPageThumbnails,
    fingerprintPage,
    groupDisplayList,
} from '../page-thumbnails.mjs';

// ── fakes ───────────────────────────────────────────────────────────────────

class FakeCanvas {
    constructor() {
        this.width = 300;
        this.height = 300;
        this.parentNode = null;
        this.attributes = new Map();
    }

    setAttribute(name, value) { this.attributes.set(name, String(value)); }
}

class FakeSlot {
    constructor(pageIndex, width = 100, top = null) {
        this.pageIndex = pageIndex;
        this.clientWidth = width;
        this.top = top;
        this.attributes = new Map([['data-page-index', String(pageIndex)]]);
        this.children = [];
        this.styleValues = new Map();
        this.style = {
            setProperty: (name, value) => this.styleValues.set(name, value),
            removeProperty: name => this.styleValues.delete(name),
        };
    }

    getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; }
    setAttribute(name, value) { this.attributes.set(name, String(value)); }
    removeAttribute(name) { this.attributes.delete(name); }
    getBoundingClientRect() {
        if (this.top === null) { return { top: 0, bottom: 0, height: 0, left: 0, right: 0, width: 0 }; }
        return { top: this.top, bottom: this.top + 100, height: 100, left: 0, right: 100, width: 100 };
    }
    appendChild(child) {
        child.parentNode?.removeChild?.(child);
        this.children.push(child);
        child.parentNode = this;
        return child;
    }
    removeChild(child) {
        const index = this.children.indexOf(child);
        if (index >= 0) {
            this.children.splice(index, 1);
            child.parentNode = null;
        }
        return child;
    }
}

class FakeItem {
    constructor(label) {
        this.label = label;
        this.focused = false;
        this.attributes = new Map();
        this.rect = { top: 0, bottom: 40, height: 40 };
        this.offsetTop = 0;
    }
    closest(selector) { return selector.includes('item') ? this : null; }
    focus() { this.focused = true; }
    getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; }
    getBoundingClientRect() { return this.rect; }
}

class FakeResizeObserver {
    static instances = [];
    constructor(callback) { this.callback = callback; this.targets = new Set(); this.disconnected = false; FakeResizeObserver.instances.push(this); }
    observe(target) { this.targets.add(target); }
    disconnect() { this.disconnected = true; this.targets.clear(); }
}

class FakeRoot {
    constructor(slots, items = []) {
        this.slots = slots;
        this.items = items;
        this.listeners = new Map();
        this.ownerDocument = null;
    }
    querySelectorAll(selector) {
        if (selector.includes('thumbnail')) { return this.slots; }
        return this.items;
    }
    querySelector(selector) {
        return this.items.find(item => item.getAttribute('aria-current') === 'page') || null;
    }
    addEventListener(name, handler) { this.listeners.set(name, handler); }
    removeEventListener(name) { this.listeners.delete(name); }
    contains(node) { return this.items.includes(node); }
}

function createHarness(options = {}) {
    const slots = options.slots || [0, 1, 2].map(index => new FakeSlot(index));
    const root = new FakeRoot(slots, options.items || []);
    const intersections = [];
    class FakeIntersectionObserver {
        constructor(callback, init) {
            this.callback = callback;
            this.init = init;
            this.observed = new Set();
            this.disconnected = false;
            intersections.push(this);
        }
        observe(target) { this.observed.add(target); }
        unobserve(target) { this.observed.delete(target); }
        disconnect() { this.disconnected = true; this.observed.clear(); }
        report(...pairs) {
            this.callback(pairs.map(([target, isIntersecting]) => ({ target, isIntersecting })));
        }
    }

    const mutationObservers = [];
    class FakeMutationObserver {
        constructor(callback) { this.callback = callback; this.disconnected = false; mutationObservers.push(this); }
        observe() {}
        disconnect() { this.disconnected = true; }
        emit(type = 'childList') { this.callback([{ type }]); }
    }

    // Scheduling: one idle/frame queue the test steps by hand, plus a virtual-time timer list.
    const idleCallbacks = [];
    const timers = [];
    let clock = 0;
    const view = {
        devicePixelRatio: options.dpr || 1,
        innerHeight: 800,
        getComputedStyle: () => ({ direction: options.rtl ? 'rtl' : 'ltr', overflowY: 'visible', overflow: 'visible' }),
        requestIdleCallback: callback => { idleCallbacks.push(callback); return idleCallbacks.length; },
        cancelIdleCallback: id => { idleCallbacks[id - 1] = null; },
        setTimeout: (callback, delay) => { timers.push({ callback, due: clock + delay, id: timers.length + 1 }); return timers.length; },
        clearTimeout: id => { const timer = timers.find(entry => entry.id === id); if (timer) { timer.cancelled = true; } },
    };
    const documentLike = { createElement: () => new FakeCanvas(), defaultView: view };
    root.ownerDocument = documentLike;

    let displayList = options.displayList || createDisplayList(3);
    const listeners = new Set();
    const renders = [];
    const session = createPageThumbnails({
        root,
        document: documentLike,
        view,
        IntersectionObserver: FakeIntersectionObserver,
        MutationObserver: FakeMutationObserver,
        ResizeObserver: FakeResizeObserver,
        scrollRoot: options.scrollRoot || null,
        getDisplayList: () => displayList,
        subscribe: listener => { listeners.add(listener); return () => listeners.delete(listener); },
        renderPage: (list, pageIndex, renderOptions) => {
            renders.push({ pageIndex, scale: renderOptions.scale, canvas: renderOptions.canvas, commands: renderOptions.pageCommands });
            if (options.failPage === pageIndex) {
                throw new Error('paint failed');
            }
            renderOptions.canvas.width = Math.round(100 * renderOptions.scale);
            return { canvas: renderOptions.canvas };
        },
        config: options.config,
    });

    const resizeObserver = FakeResizeObserver.instances[FakeResizeObserver.instances.length - 1];
    return {
        resizeObserver,
        slots,
        root,
        session,
        intersection: intersections[0],
        mutation: mutationObservers[0],
        mutationObservers,
        intersections,
        renders,
        listeners,
        get displayList() { return displayList; },
        setDisplayList(next) { displayList = next; },
        engineRendered() { for (const listener of Array.from(listeners)) { listener(); } },
        runIdle() {
            const pending = idleCallbacks.splice(0).filter(Boolean);
            for (const callback of pending) { callback(); }
            return pending.length;
        },
        drain() { let guard = 0; while (this.runIdle() > 0 && guard++ < 50) { /* run until the queue is empty */ } },
        advance(ms) {
            clock += ms;
            const due = timers.filter(timer => !timer.cancelled && !timer.fired && timer.due <= clock);
            for (const timer of due) { timer.fired = true; timer.callback(); }
        },
        pendingTimers: () => timers.filter(timer => !timer.cancelled && !timer.fired).length,
    };
}

function createDisplayList(pageCount, variant = 0, layoutComplete = true) {
    const pages = [];
    const commands = [];
    for (let index = 0; index < pageCount; index += 1) {
        pages.push({ index, width: 800, height: 1100 });
        commands.push(
            { id: `p${index}-fill`, type: 'pageFill', layer: 'page-background', pageIndex: index, x: 0, y: 0, width: 800, height: 1100, fill: '#fff', sequence: index * 10 },
            { id: `p${index}-text`, type: 'textRun', layer: 'content', pageIndex: index, x: 96, y: 96, text: `page ${index} v${index === 0 ? variant : 0}`, sequence: index * 10 + 1 },
            { id: `p${index}-caret`, type: 'caret', layer: 'selection-caret', pageIndex: index, x: 1, y: 1 });
    }
    return { pages, commands, layoutComplete };
}

// ── fingerprint ─────────────────────────────────────────────────────────────

test('fingerprint ignores the document-wide sequence and non-printable layers but sees a text or size change', () => {
    const list = createDisplayList(2);
    const grouped = groupDisplayList(list);
    assert.equal(grouped.commands.get(0).length, 2, 'the caret layer is not a printable layer');
    const base = fingerprintPage(grouped.pages.get(0), grouped.commands.get(0));

    const renumbered = createDisplayList(2);
    renumbered.commands.forEach(command => { if ('sequence' in command) { command.sequence += 500; } });
    const g2 = groupDisplayList(renumbered);
    assert.equal(fingerprintPage(g2.pages.get(0), g2.commands.get(0)), base, 'an edit on an earlier page renumbers `sequence` only');

    const edited = createDisplayList(2, 1);
    const g3 = groupDisplayList(edited);
    assert.notEqual(fingerprintPage(g3.pages.get(0), g3.commands.get(0)), base, 'different text, different thumbnail');
    assert.equal(fingerprintPage(g3.pages.get(1), g3.commands.get(1)), fingerprintPage(grouped.pages.get(1), grouped.commands.get(1)), 'the other page is unchanged');

    const resized = createDisplayList(2);
    resized.pages[0].width = 600;
    const g4 = groupDisplayList(resized);
    assert.notEqual(fingerprintPage(g4.pages.get(0), g4.commands.get(0)), base, 'a page size change repaints');
});

test('groupDisplayList is computed once per display list object', () => {
    const list = createDisplayList(2);
    assert.equal(groupDisplayList(list), groupDisplayList(list));
});

// ── lazy painting ───────────────────────────────────────────────────────────

test('only the slots the observer reports as visible are painted, with the root margin of one screen', () => {
    const h = createHarness();
    assert.equal(h.intersection.init.rootMargin, PAGE_THUMBNAIL_DEFAULTS.rootMargin);
    assert.deepEqual(Array.from(h.intersection.observed), h.slots, 'every slot is observed');
    h.drain();
    assert.equal(h.renders.length, 0, 'nothing is painted before a slot is visible');

    h.intersection.report([h.slots[0], true], [h.slots[1], true]);
    h.drain();
    assert.deepEqual(h.renders.map(entry => entry.pageIndex), [0, 1]);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), 'painted');
    assert.equal(h.slots[0].getAttribute('data-thumbnail-revision'), '1');
    assert.equal(h.slots[2].getAttribute('data-thumbnail-state'), 'pending', 'the third page was never visible');
    assert.equal(h.slots[0].children.length, 1, 'one JS-owned canvas inside the slot');
    assert.equal(h.slots[0].styleValues.get('--tm-document-thumbnail-aspect'), '800 / 1100');
});

test('the queue paints at most batchSize pages per idle callback', () => {
    const h = createHarness({ displayList: createDisplayList(6), slots: [0, 1, 2, 3, 4, 5].map(index => new FakeSlot(index)) });
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    assert.equal(h.runIdle(), 1);
    assert.equal(h.renders.length, 2, 'two pages in the first callback');
    assert.equal(h.runIdle(), 1);
    assert.equal(h.renders.length, 4);
    h.drain();
    assert.equal(h.renders.length, 6);
});

test('the backing store is capped: DPR 2 at most and never wider than maxBackingWidth', () => {
    const h = createHarness({ dpr: 3, slots: [new FakeSlot(0, 100)] });
    h.intersection.report([h.slots[0], true]);
    h.drain();
    assert.equal(h.renders[0].scale, (100 * 2) / 800, 'a 100 px slot at DPR 3 is painted at the capped DPR 2');

    const wide = createHarness({ dpr: 2, slots: [new FakeSlot(0, 900)] });
    wide.intersection.report([wide.slots[0], true]);
    wide.drain();
    assert.equal(wide.renders[0].scale, PAGE_THUMBNAIL_DEFAULTS.maxBackingWidth / 800, 'a huge slot never allocates more than the width cap');
});

test('a hidden slot (no width) is skipped, a page the display list lacks stays the placeholder', () => {
    const h = createHarness({ slots: [new FakeSlot(0, 0), new FakeSlot(7)] });
    h.intersection.report([h.slots[0], true], [h.slots[1], true]);
    h.drain();
    assert.equal(h.renders.length, 0);
    assert.equal(h.slots[1].getAttribute('data-thumbnail-state'), 'missing');
    assert.equal(h.slots[1].children.length, 0);
});

test('a paint that throws keeps the placeholder and does not break the other pages', () => {
    const h = createHarness({ failPage: 1 });
    h.intersection.report([h.slots[0], true], [h.slots[1], true], [h.slots[2], true]);
    h.drain();
    assert.equal(h.slots[1].getAttribute('data-thumbnail-state'), 'failed');
    assert.equal(h.slots[1].children.length, 0, 'no half-painted canvas is left behind');
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), 'painted');
    assert.equal(h.slots[2].getAttribute('data-thumbnail-state'), 'painted');
    assert.equal(h.session.getStats().failures, 1);
});

// ── cache + invalidation ────────────────────────────────────────────────────

test('a repeated report of an unchanged page is a cache hit: no repaint, same revision', () => {
    const h = createHarness();
    h.intersection.report([h.slots[0], true]);
    h.drain();
    h.session.refresh();
    h.drain();
    assert.equal(h.renders.length, 1);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-revision'), '1');
});

test('an edit invalidates only the dirty page after the debounce', () => {
    const h = createHarness();
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    assert.equal(h.renders.length, 3);

    // The engine renders on every key: nothing is repainted until the typing pauses for debounceMs.
    h.setDisplayList(createDisplayList(3, 1));
    h.engineRendered();
    h.advance(100);
    h.engineRendered();
    h.advance(200);
    h.drain();
    assert.equal(h.renders.length, 3, 'a render inside the debounce window repaints nothing');

    h.advance(150);
    h.drain();
    assert.equal(h.renders.length, 4, 'exactly one page is repainted');
    assert.equal(h.renders[3].pageIndex, 0);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-revision'), '2');
    assert.equal(h.slots[2].getAttribute('data-thumbnail-revision'), '1', 'page 3 was not repainted');
    assert.equal(h.renders[3].canvas, h.slots[0].children[0], 'the canvas is reused, not reallocated');
});

test('typing for longer than maxWait still reports once, never one repaint per key', () => {
    const h = createHarness({ config: { debounceMs: 300, maxWaitMs: 1500 } });
    h.intersection.report([h.slots[0], true]);
    h.drain();
    let variant = 1;
    for (let key = 0; key < 50; key += 1) {
        h.setDisplayList(createDisplayList(3, variant++));
        h.engineRendered();
        h.advance(100);
        h.drain();
    }

    // 50 keys over 5 s of continuous typing: the max wait forces a handful of paints, far fewer than the keys.
    assert.ok(h.renders.length <= 5, `expected at most 4 repaints of page 1, got ${h.renders.length - 1}`);
    assert.ok(h.renders.length >= 2, 'the max wait does let a long burst show up');
});

test('a render that did not change the display list object is ignored', () => {
    const h = createHarness();
    h.intersection.report([h.slots[0], true]);
    h.drain();
    h.engineRendered();
    h.advance(400);
    h.engineRendered();
    h.advance(400);
    h.drain();
    assert.equal(h.renders.length, 1);
    assert.equal(h.session.getStats().reconciles, 1);
});

test('a page that disappears from the display list falls back to the placeholder', () => {
    const h = createHarness();
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    h.setDisplayList(createDisplayList(2));
    h.engineRendered();
    h.advance(400);
    h.drain();
    assert.equal(h.slots[2].getAttribute('data-thumbnail-state'), 'missing');
    assert.equal(h.slots[2].children.length, 0);
});

// ── release + cap ───────────────────────────────────────────────────────────

test('a slot that leaves the window releases its canvas and pools it', () => {
    const h = createHarness();
    h.intersection.report([h.slots[0], true]);
    h.drain();
    const canvas = h.slots[0].children[0];
    h.intersection.report([h.slots[0], false]);
    assert.equal(h.slots[0].children.length, 0);
    assert.equal(canvas.width, 0, 'the backing store is zeroed');
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), 'pending');
    assert.equal(h.session.getStats().painted, 0);
    assert.equal(h.session.getStats().pooled, 1);

    // Coming back paints again with the pooled canvas, and the revision keeps counting for the page.
    h.intersection.report([h.slots[0], true]);
    h.drain();
    assert.equal(h.slots[0].children[0], canvas);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-revision'), '2');
});

test('no more than maxPainted canvases stay alive; the farthest from the middle are given back', () => {
    const count = 12;
    const h = createHarness({
        displayList: createDisplayList(count),
        slots: Array.from({ length: count }, (_, index) => new FakeSlot(index)),
        config: { maxPainted: 5 },
    });
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    assert.equal(h.session.getStats().painted, 5);
    const painted = h.slots.filter(slot => slot.children.length > 0).map(slot => slot.pageIndex);
    assert.ok(painted.includes(6), 'the middle of the window survives');

    // Pages that left the window free room for a capped page.
    h.intersection.report(...h.slots.slice(0, 4).map(slot => [slot, false]));
    h.drain();
    assert.ok(h.session.getStats().painted <= 5);
});

// ── lifecycle ───────────────────────────────────────────────────────────────

test('new slots added by Blazor are observed, removed ones are released', () => {
    const h = createHarness({ displayList: createDisplayList(4) });
    h.intersection.report([h.slots[0], true]);
    h.drain();
    const added = new FakeSlot(3);
    h.slots.push(added);
    h.mutation.emit('childList');
    assert.ok(h.intersection.observed.has(added));

    const removed = h.slots.shift();
    h.mutation.emit('childList');
    assert.equal(h.intersection.observed.has(removed), false);
    assert.equal(removed.children.length, 0, 'the canvas of a removed slot is released');
});

test('detach disconnects every observer, the engine subscription and the pending timers; it is idempotent', () => {
    const h = createHarness();
    h.intersection.report([h.slots[0], true]);
    h.drain();
    h.engineRendered();
    assert.equal(h.listeners.size, 1);
    h.session.destroy();
    h.session.destroy();
    assert.equal(h.intersection.disconnected, true);
    assert.equal(h.mutation.disconnected, true);
    assert.equal(h.listeners.size, 0, 'the render listener is removed');
    assert.equal(h.pendingTimers(), 0, 'no timer survives the detach');
    assert.equal(h.slots[0].children.length, 0);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), null, 'the observable state is removed too');
    assert.equal(h.root.listeners.size, 0, 'the key handler is removed');

    h.engineRendered();
    h.advance(2000);
    h.drain();
    assert.equal(h.renders.length, 1, 'a destroyed session paints nothing');
});

test('a destroyed session ignores late observer reports', () => {
    const a = createHarness();
    a.session.destroy();
    a.intersection.report([a.slots[0], true]);
    a.drain();
    assert.equal(a.renders.length, 0);
});

test('a root without querySelectorAll yields an inert session', () => {
    const session = createPageThumbnails({ root: null });
    session.refresh();
    session.destroy();
    assert.equal(session.getStats().slots, 0);
});

// ── keyboard + active page ──────────────────────────────────────────────────

test('arrow keys move the focus between the page buttons and are prevented; Home/End jump; modified keys are left alone', () => {
    const items = [new FakeItem('1'), new FakeItem('2'), new FakeItem('3')];
    const h = createHarness({ items });
    const handler = h.root.listeners.get('keydown');
    const press = (key, target, extra = {}) => {
        const event = { key, target, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; }, ...extra };
        handler(event);
        return event;
    };

    assert.equal(press('ArrowDown', items[0]).defaultPrevented, true);
    assert.equal(items[1].focused, true);
    press('End', items[1]);
    assert.equal(items[2].focused, true);
    items.forEach(item => { item.focused = false; });
    press('ArrowUp', items[0]);
    assert.equal(items[0].focused, false, 'the first item has no previous one, the focus stays');
    press('Home', items[2]);
    assert.equal(items[0].focused, true);
    assert.equal(press('ArrowDown', items[0], { ctrlKey: true }).defaultPrevented, false);
    assert.equal(press('Enter', items[0]).defaultPrevented, false);
});

test('the active page is followed inside the navigator scroller by arithmetic, never by focus()', () => {
    const active = new FakeItem('3');
    active.attributes.set('aria-current', 'page');
    active.rect = { top: 300, bottom: 360, height: 60 };
    const scroller = { scrollTop: 10, getBoundingClientRect: () => ({ top: 0, bottom: 200, height: 200 }) };
    const h = createHarness({ items: [new FakeItem('1'), active], scrollRoot: scroller });
    assert.equal(scroller.scrollTop, 10 + 160, 'scrolled by the part below the visible area');
    assert.equal(active.focused, false);

    active.rect = { top: 20, bottom: 80, height: 60 };
    h.mutation.emit('attributes');
    assert.equal(scroller.scrollTop, 170, 'an item already inside does not scroll');
    active.rect = { top: -50, bottom: 10, height: 60 };
    h.mutation.emit('attributes');
    assert.equal(scroller.scrollTop, 120, 'scrolled back up by the part above');
});

// ── the observer root follows the scroller that really scrolls ──────────────

test('the observer is rooted at the navigator scroller only while it overflows, and is rebuilt when that changes', () => {
    const scroller = { scrollHeight: 100, clientHeight: 100, parentElement: null };
    const slots = [new FakeSlot(0), new FakeSlot(1)];
    const root = new FakeRoot(slots);
    root.parentElement = scroller;
    const intersections = [];
    class FakeIO {
        constructor(callback, init) { this.callback = callback; this.init = init; this.observed = new Set(); this.disconnected = false; intersections.push(this); }
        observe(target) { this.observed.add(target); }
        unobserve(target) { this.observed.delete(target); }
        disconnect() { this.disconnected = true; }
    }
    class FakeMO { constructor(callback) { this.callback = callback; FakeMO.last = this; } observe() {} disconnect() {} }
    const view = {
        getComputedStyle: element => ({ overflowY: element === scroller ? 'auto' : 'visible', overflow: element === scroller ? 'auto' : 'visible' }),
        requestAnimationFrame: () => 1,
        setTimeout: () => 1,
        clearTimeout: () => {},
    };
    root.ownerDocument = { createElement: () => new FakeCanvas(), defaultView: view };
    const session = createPageThumbnails({
        root, view, document: root.ownerDocument, IntersectionObserver: FakeIO, MutationObserver: FakeMO,
        getDisplayList: () => createDisplayList(2), subscribe: () => () => {},
    });

    assert.equal(intersections.length, 1);
    assert.equal(intersections[0].init.root, null, 'a scroller that does not overflow is not a root: the viewport is');

    scroller.scrollHeight = 900;
    FakeMO.last.callback([{ type: 'childList' }]);
    assert.equal(intersections.length, 2, 'the list started to overflow: a new observer');
    assert.equal(intersections[0].disconnected, true);
    assert.equal(intersections[1].init.root, scroller, 'rooted at the scroller now');
    assert.deepEqual(Array.from(intersections[1].observed), slots, 'every slot is observed again');

    scroller.scrollHeight = 100;
    FakeMO.last.callback([{ type: 'childList' }]);
    assert.equal(intersections.length, 3);
    assert.equal(intersections[2].init.root, null);
    session.destroy();
});

test('the canvases the module itself adds never move the list: only a change of the active page follows', () => {
    const active = new FakeItem('1');
    active.attributes.set('aria-current', 'page');
    active.rect = { top: -400, bottom: -340, height: 60 };
    const scroller = { scrollTop: 500, getBoundingClientRect: () => ({ top: 0, bottom: 200, height: 200 }) };
    const h = createHarness({ items: [active], scrollRoot: scroller });
    const afterAttach = scroller.scrollTop;
    assert.notEqual(afterAttach, 500, 'the active page above the view is followed once at attach');

    scroller.scrollTop = 500; // the reader scrolled the list away from the active page
    h.mutation.callback([{ type: 'childList', addedNodes: [{ nodeName: 'CANVAS' }], removedNodes: [] }]);
    h.mutation.callback([{ type: 'childList', addedNodes: [], removedNodes: [{ nodeName: 'canvas' }] }]);
    assert.equal(scroller.scrollTop, 500, 'a painted / released canvas does not drag the list back');

    h.mutation.callback([{ type: 'childList', addedNodes: [{ nodeName: 'LI' }], removedNodes: [] }]);
    assert.equal(scroller.scrollTop, 500, 'a new list item rescans the slots but does not scroll either');

    h.mutation.emit('attributes');
    assert.notEqual(scroller.scrollTop, 500, 'the active page changed: now it is followed');
});

// ═══ Fáze 16 fix round ═══════════════════════════════════════════════════════

test('an unfinished layout paints no page it has not completed: the laid prefix minus its last page, the rest stays pending', () => {
    const h = createHarness({ displayList: createDisplayList(2, 0, false), slots: [0, 1, 2, 3].map(index => new FakeSlot(index)) });
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    assert.deepEqual(h.renders.map(entry => entry.pageIndex), [0], 'page 1 is complete; page 2 is the last laid page of an unfinished layout and may still be filling');
    assert.equal(h.slots[1].getAttribute('data-thumbnail-state'), 'pending');
    assert.equal(h.slots[2].getAttribute('data-thumbnail-state'), 'pending', 'an unlaid page is pending, not missing');
    assert.equal(h.slots[3].getAttribute('data-thumbnail-state'), 'pending');

    // The layout finishes: the next render reports a complete list and the pending pages paint.
    h.setDisplayList(createDisplayList(4, 0, true));
    h.engineRendered();
    h.advance(400);
    h.drain();
    assert.deepEqual(h.slots.map(slot => slot.getAttribute('data-thumbnail-state')), ['painted', 'painted', 'painted', 'painted']);
    assert.equal(h.slots[0].getAttribute('data-thumbnail-revision'), '1', 'the page that was complete all along is not repainted');
});

test('a page beyond a COMPLETE layout is missing, not pending', () => {
    const h = createHarness({ displayList: createDisplayList(1), slots: [new FakeSlot(0), new FakeSlot(5)] });
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    assert.equal(h.slots[1].getAttribute('data-thumbnail-state'), 'missing');
});

test('the fingerprint sees a nested mark change and a same-length change in the middle of a long text, but not the middle of an image URL', () => {
    const page = { index: 0, width: 800, height: 1100 };
    const make = overrides => [{ id: 'run', type: 'textRun', layer: 'content', pageIndex: 0, text: 'x'.repeat(3000), style: { marks: [{ type: 'color', attributes: { value: { rgb: '#112233' } } }] }, ...overrides }];
    const base = fingerprintPage(page, make({}));
    assert.notEqual(fingerprintPage(page, make({ style: { marks: [{ type: 'color', attributes: { value: { rgb: '#112234' } } }] } })), base, 'a colour mark five levels deep');
    const middle = 'x'.repeat(1500) + 'y' + 'x'.repeat(1499);
    assert.notEqual(fingerprintPage(page, make({ text: middle })), base, 'one character changed in the middle of 3000');

    const image = src => [{ id: 'img', type: 'image', layer: 'objects', pageIndex: 0, src, x: 0, y: 0 }];
    const longUrl = 'data:image/png;base64,' + 'A'.repeat(100000);
    const edited = longUrl.slice(0, 50000) + 'B' + longUrl.slice(50001);
    assert.equal(fingerprintPage(page, image(edited)), fingerprintPage(page, image(longUrl)), 'a megabyte data URL is identified by its length and ends only');
    assert.notEqual(fingerprintPage(page, image(longUrl + 'C')), fingerprintPage(page, image(longUrl)), 'a longer one differs');
});

test('the scroll root never leaves the navigator region: an overflowing outer ancestor is not a root and its scrollTop is never written', () => {
    const outer = { scrollHeight: 5000, clientHeight: 500, scrollTop: 0, parentElement: null, matches: () => false };
    const boundary = { scrollHeight: 100, clientHeight: 100, scrollTop: 0, parentElement: outer, matches: selector => selector.includes('.tm-document-navigation') };
    const slots = [new FakeSlot(0)];
    const active = new FakeItem('1');
    active.attributes.set('aria-current', 'page');
    active.rect = { top: -900, bottom: -840, height: 60 };
    const root = new FakeRoot(slots, [active]);
    root.parentElement = boundary;
    root.closest = selector => (selector.includes('.tm-document-navigation') ? boundary : null);
    const intersections = [];
    class FakeIO { constructor(callback, init) { this.init = init; intersections.push(this); } observe() {} unobserve() {} disconnect() {} }
    class FakeMO { constructor(callback) { FakeMO.last = this; this.callback = callback; } observe() {} disconnect() {} }
    const view = {
        getComputedStyle: element => ({ overflowY: element === boundary || element === outer ? 'auto' : 'visible', overflow: 'visible' }),
        requestAnimationFrame: () => 1, setTimeout: () => 1, clearTimeout: () => {},
    };
    root.ownerDocument = { createElement: () => new FakeCanvas(), defaultView: view };
    createPageThumbnails({ root, view, document: root.ownerDocument, IntersectionObserver: FakeIO, MutationObserver: FakeMO, getDisplayList: () => createDisplayList(1), subscribe: () => () => {} });
    assert.equal(intersections[0].init.root, null, 'the boundary does not overflow and the outer ancestor is out of bounds: the viewport');

    boundary.scrollHeight = 900;
    boundary.getBoundingClientRect = () => ({ top: 0, bottom: 100, height: 100 });
    FakeMO.last.callback([{ type: 'childList' }]);
    assert.equal(intersections.at(-1).init.root, boundary, 'the boundary itself may be the scroller');
    FakeMO.last.callback([{ type: 'attributes' }]);
    assert.equal(outer.scrollTop, 0, 'the outer scroller is never written, however far the active page is');
});

test('the queue paints the pages nearest the real viewport first, and a page that would be evicted at once is never painted', () => {
    const count = 8;
    const slots = Array.from({ length: count }, (_, index) => new FakeSlot(index, 100, (index - 3) * 100 + 350)); // page 3 is in the middle of an 800 px viewport
    const h = createHarness({ displayList: createDisplayList(count), slots, config: { maxPainted: 3 } });
    h.intersection.report(...slots.map(slot => [slot, true]));
    h.drain();
    const painted = h.renders.map(entry => entry.pageIndex);
    assert.equal(painted.length, 3, 'only as many pages as the cap allows are painted: nothing is painted and evicted in the same breath');
    assert.deepEqual(painted.slice().sort((a, b) => a - b), [2, 3, 4], 'the three nearest the middle of the viewport (y = 400) win');
    assert.equal(h.session.getStats().releases, 0, 'nothing was painted only to be released');
});

test('reconcile only queues: an unchanged page costs a cache hit, a changed one a paint', () => {
    const h = createHarness();
    h.intersection.report(...h.slots.map(slot => [slot, true]));
    h.drain();
    h.setDisplayList(createDisplayList(3, 1));
    h.engineRendered();
    h.advance(400);
    h.drain();
    const stats = h.session.getStats();
    assert.equal(stats.paints, 4, 'three first paints and one repaint');
    assert.equal(stats.cacheHits, 2, 'the two unchanged pages were looked at and found equal');
});

test('a change of the slot width re-queues the visible pages, and a zero-width slot is painted once it has a width', () => {
    const slots = [new FakeSlot(0, 0), new FakeSlot(1, 100)];
    const h = createHarness({ slots });
    h.intersection.report(...slots.map(slot => [slot, true]));
    h.drain();
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), 'pending', 'no width yet: deferred');
    assert.equal(h.slots[1].getAttribute('data-thumbnail-state'), 'painted');
    assert.ok(h.resizeObserver.targets.has(h.root), 'one ResizeObserver watches the navigator root');

    slots[0].clientWidth = 100;
    slots[1].clientWidth = 200;
    h.resizeObserver.callback([{ target: h.root }]);
    h.drain();
    assert.equal(h.slots[0].getAttribute('data-thumbnail-state'), 'painted', 'the deferred page painted when the width arrived');
    assert.equal(h.slots[1].getAttribute('data-thumbnail-revision'), '2', 'a doubled width repaints at the new scale');
});

test('the grid keys: Up/Down step by the column count, Left/Right by one, and RTL mirrors Left/Right', () => {
    const makeItems = () => {
        const items = Array.from({ length: 6 }, (_, index) => new FakeItem(String(index)));
        items.forEach((item, index) => { item.rect = { top: Math.floor(index / 2) * 120, bottom: Math.floor(index / 2) * 120 + 100, height: 100, left: (index % 2) * 90, right: (index % 2) * 90 + 80 }; });
        return items;
    };
    const press = (h, key, target) => h.root.listeners.get('keydown')({ key, target, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } });

    let items = makeItems();
    let h = createHarness({ items });
    press(h, 'ArrowDown', items[0]);
    assert.equal(items[2].focused, true, 'two columns: one row down is two pages on');
    press(h, 'ArrowUp', items[3]);
    assert.equal(items[1].focused, true);
    press(h, 'ArrowRight', items[0]);
    assert.equal(items[1].focused, true);
    items.forEach(item => { item.focused = false; });
    press(h, 'ArrowDown', items[5]);
    assert.equal(items.some(item => item.focused), false, 'no page below the last row: the focus stays');

    items = makeItems();
    h = createHarness({ items, rtl: true });
    press(h, 'ArrowRight', items[1]);
    assert.equal(items[0].focused, true, 'in a right-to-left list ArrowRight goes back');
    press(h, 'ArrowLeft', items[0]);
    assert.equal(items[1].focused, true);
});

test('a keys-only session (paint: false) binds no observer and paints nothing, but the keys and the active page still work', () => {
    const items = [new FakeItem('1'), new FakeItem('2')];
    const h = createHarness({ items, config: { paint: false } });
    assert.equal(h.intersections.length, 0, 'no IntersectionObserver');
    assert.equal(h.listeners.size, 0, 'no engine subscription');
    h.root.listeners.get('keydown')({ key: 'ArrowDown', target: items[0], defaultPrevented: false, preventDefault() {} });
    assert.equal(items[1].focused, true);
    h.session.destroy();
    assert.equal(h.root.listeners.size, 0);
});
