// overlay.js showPanel and the stale-box flush (plan 146c7e1b, phase 32, decision CORE-OVERLAY-OPEN-FIRST-RENDER). A TmOverlayPanel is display:none until it carries
// its open class (the stylesheet shows it only then), so the look for a subtree without layout boxes that promote() makes finds nothing: every child of a
// display:none panel has no box for a legitimate reason. showPanel has to look AGAIN once the open class is on. The Popover API is stubbed BEFORE the module
// is imported, because overlay.js decides once, at evaluation, whether the browser has it (node --test runs every file in its own process).
import test from 'node:test';
import assert from 'node:assert/strict';

globalThis.HTMLElement = class HTMLElement { showPopover() {} };
const { open, close } = await import('../overlay.js');

test('a panel that is display:none until its open class is flushed AFTER the class is on', () => {
    const writes = [];
    const classes = new Set();
    const child = {
        localName: 'div', offsetParent: null, hidden: false, children: [], isConnected: true,
        computed: { display: 'block', position: 'static', contentVisibility: 'visible' },
        style: { get display() { return ''; }, set display(value) { writes.push(`child.display=${value}`); } },
        get offsetWidth() { writes.push('child.reflow'); child.offsetParent = {}; return 10; },
    };
    const panel = Object.assign(new HTMLElement(), {
        isConnected: true, offsetWidth: 100, offsetHeight: 40, parentElement: null, children: [child], offsetParent: null,
        localName: 'div', hidden: false, style: {},
        classList: { add: (name) => { classes.add(name); panel.offsetParent = {}; }, remove: (name) => classes.delete(name), contains: (name) => classes.has(name) },
        setAttribute() {}, removeAttribute() {}, matches: () => false, hidePopover() {},
        querySelectorAll: () => [],
    });
    child.parentElement = panel;
    // display:none until the open class is there: exactly what _overlay-panel.css does.
    panel.computed = { get display() { return classes.has('tm-overlay-panel--open') ? 'block' : 'none'; }, position: 'fixed', contentVisibility: 'visible' };
    globalThis.window = { innerWidth: 1280, innerHeight: 800, addEventListener() {}, removeEventListener() {} };
    globalThis.document = { addEventListener() {}, removeEventListener() {}, activeElement: null, body: { isConnected: true }, documentElement: { isConnected: true }, querySelector: () => null };
    globalThis.Element = class Element {};
    globalThis.ResizeObserver = class { observe() {} unobserve() {} };
    globalThis.getComputedStyle = (el) => el.computed ?? { maxHeight: 'none', display: 'block' };
    const anchor = { isConnected: true, getBoundingClientRect: () => ({ top: 0, left: 0, right: 100, bottom: 20, width: 100, height: 20 }) };

    open('flush-key', panel, anchor, {}, {});

    assert.ok(classes.has('tm-overlay-panel--open'));
    assert.deepEqual(writes, ['child.display=none', 'child.reflow', 'child.display='],
        'the stale child of the now displayed panel is re-created, and only after the open class (before it the panel itself is display:none)');
    close('flush-key');
});
