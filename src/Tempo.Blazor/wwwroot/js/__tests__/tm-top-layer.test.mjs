// Node tests of the pinned-on-top registry in tm-top-layer.js (plan 4ce1b994, decision
// TOP-LAYER-PIN, docs/top-layer-pin.md §4.2–§4.3): explicit priority bands, the native modal
// <dialog> deferral and the close re-sync. The 2.11 behaviours (re-raise after promote, skip a
// closed root, drop a disconnected root, pusher lands last) stay pinned in tm-sheet.test.mjs.
import test from 'node:test';
import assert from 'node:assert/strict';
import {
    pinRoot, unpinRoot, promote, demote, raise, isNativeModalOpen, syncPinnedRoots, flushStaleBoxes, __resetForTests,
} from '../tm-top-layer.js';

// One shared paint log: the ORDER of show calls across roots is the top-layer order (the last
// shown paints topmost).
function stage() {
    const log = [];
    const root = (name, open = false) => {
        const el = {
            name,
            isConnected: true,
            _open: open,
            matches: (selector) => selector === ':popover-open' ? el._open : false,
            showPopover() { el._open = true; log.push(`${name}:show`); },
            hidePopover() { el._open = false; log.push(`${name}:hide`); },
        };
        return el;
    };
    // The topmost painted order: replay the log and keep every open root by its last show.
    const order = () => {
        const shown = [];
        for (const entry of log) {
            const [name, op] = entry.split(':');
            const at = shown.indexOf(name);
            if (at >= 0) shown.splice(at, 1);
            if (op === 'show') shown.push(name);
        }
        return shown;
    };
    return { log, root, order };
}

// A minimal document: the registry asks it for `dialog:modal` and installs ONE capture-phase
// close listener on it.
function installDocument() {
    const listeners = [];
    const doc = {
        modalOpen: false,
        querySelector(selector) {
            if (selector === 'dialog:modal') return doc.modalOpen ? { tagName: 'DIALOG' } : null;
            return null;
        },
        addEventListener(type, fn, capture) { listeners.push({ type, fn, capture }); },
        removeEventListener() { },
        listeners,
        fireClose() {
            for (const l of listeners.filter(entry => entry.type === 'close')) l.fn({ type: 'close' });
        },
    };
    globalThis.document = doc;
    return doc;
}

function cleanup() {
    __resetForTests();
    delete globalThis.document;
}

test('pinned roots re-raise in ascending priority, so the highest priority paints topmost', () => {
    const { root, order } = stage();
    const banner = root('banner', true);
    const toast = root('toast', true);
    try {
        // The banner registers FIRST but carries the higher priority: registration order alone
        // would leave it under the toasts.
        pinRoot(banner, { priority: 100 });
        pinRoot(toast);
        promote(root('modal'));
        assert.deepEqual(order(), ['modal', 'toast', 'banner']);
    }
    finally { cleanup(); }
});

test('equal priorities keep registration order', () => {
    const { root, order } = stage();
    const a = root('a', true);
    const b = root('b', true);
    try {
        pinRoot(a);
        pinRoot(b);
        promote(root('sheet'));
        assert.deepEqual(order(), ['sheet', 'a', 'b']);
    }
    finally { cleanup(); }
});

test('re-pinning a root updates its priority but keeps its registration slot', () => {
    const { root, order } = stage();
    const a = root('a', true);
    const b = root('b', true);
    const c = root('c', true);
    try {
        pinRoot(a);
        pinRoot(b);
        pinRoot(c);
        pinRoot(a, { priority: 5 });   // a jumps above b and c
        pinRoot(a, { priority: 0 });   // and back: its original (first) slot, not the last one
        promote(root('dialog'));
        assert.deepEqual(order(), ['dialog', 'a', 'b', 'c']);
    }
    finally { cleanup(); }
});

test('raise lands the pusher on top of its own band but never above a higher band', () => {
    const { root, order } = stage();
    const banner = root('banner', true);
    const toast = root('toast', true);
    const notifications = root('notifications', true);
    try {
        pinRoot(banner, { priority: 100 });
        pinRoot(toast);
        pinRoot(notifications);
        raise(toast);
        assert.deepEqual(order(), ['notifications', 'toast', 'banner'],
            'the pushed toast tops the priority-0 band, the priority-100 banner stays above it');
    }
    finally { cleanup(); }
});

test('promoting a pinned root ranks it inside its band instead of under every other pin', () => {
    const { root, order } = stage();
    const banner = root('banner');
    const toast = root('toast');
    const late = root('late');
    try {
        pinRoot(banner, { priority: 100 });
        pinRoot(toast);
        pinRoot(late);
        toast.showPopover();
        promote(banner);
        assert.deepEqual(order(), ['toast', 'banner'], 'a higher-band pin lands above the open lower band');
        promote(late);
        assert.deepEqual(order(), ['toast', 'late', 'banner'],
            'a lower-band pin promoted later stays under the higher band (the banner re-raises above it)');
    }
    finally { cleanup(); }
});

test('a native modal dialog stops every re-raise: pins are inert outside it, so they must not cover it', () => {
    const doc = installDocument();
    const { root, log } = stage();
    const toast = root('toast', true);
    pinRoot(toast);
    try {
        doc.modalOpen = true;
        assert.equal(isNativeModalOpen(), true);
        promote(root('drawer'));
        raise(toast);
        assert.deepEqual(log.filter(entry => entry.startsWith('toast')), [],
            'neither a later promotion nor a push may lift the toast above the open dialog');
    }
    finally { cleanup(); }
});

test('a raise while a native modal dialog is open is deferred and lands when the dialog closes', () => {
    const doc = installDocument();
    const { root, order } = stage();
    const toast = root('toast', false);
    pinRoot(toast);
    try {
        doc.modalOpen = true;
        raise(toast);
        assert.equal(toast._open, false, 'a container that was not up yet stays hidden while the dialog is open');

        doc.modalOpen = false;
        doc.fireClose();
        assert.equal(toast._open, true, 'the close re-sync shows the deferred container');
        assert.deepEqual(order(), ['toast']);
    }
    finally { cleanup(); }
});

test('a deferred show dispatches tm-pin-shown once, so the owner can re-announce', () => {
    const doc = installDocument();
    const { root } = stage();
    const toast = root('toast', false);
    const open = root('open', true);
    const events = [];
    toast.dispatchEvent = (event) => events.push(`toast:${event.type}`);
    open.dispatchEvent = (event) => events.push(`open:${event.type}`);
    pinRoot(toast);
    pinRoot(open);
    try {
        doc.modalOpen = true;
        raise(toast);
        doc.modalOpen = false;
        doc.fireClose();
        doc.fireClose();
        assert.deepEqual(events, ['toast:tm-pin-shown'],
            'only the root whose show was DEFERRED is told, and only once; a root that stayed open was never hidden');
    }
    finally { cleanup(); }
});

test('demote while deferred cancels the pending show', () => {
    const doc = installDocument();
    const { root } = stage();
    const toast = root('toast', false);
    pinRoot(toast);
    try {
        doc.modalOpen = true;
        raise(toast);
        demote(toast);   // the last toast left while the dialog was still open
        doc.modalOpen = false;
        doc.fireClose();
        assert.equal(toast._open, false, 'an emptied container must not pop up after the dialog closes');
    }
    finally { cleanup(); }
});

test('the close re-sync re-raises open pins above every surface promoted during the dialog', () => {
    const doc = installDocument();
    const { root, order } = stage();
    const toast = root('toast', true);
    pinRoot(toast);
    try {
        doc.modalOpen = true;
        promote(root('sheet'));   // a Tempo surface opened from inside the native dialog
        doc.modalOpen = false;
        doc.fireClose();
        assert.deepEqual(order(), ['sheet', 'toast'],
            'the pin must not stay lost under a surface opened while the dialog blocked the re-raise');
    }
    finally { cleanup(); }
});

test('a close event while ANOTHER native modal dialog is still open does not re-sync', () => {
    const doc = installDocument();
    const { root } = stage();
    const toast = root('toast', false);
    pinRoot(toast);
    try {
        doc.modalOpen = true;
        raise(toast);
        doc.fireClose();   // the inner dialog closed, the outer one is still modal
        assert.equal(toast._open, false);
    }
    finally { cleanup(); }
});

test('the registry installs exactly one capture-phase close listener', () => {
    const doc = installDocument();
    const { root } = stage();
    try {
        pinRoot(root('a'));
        pinRoot(root('b'));
        unpinRoot(root('c'));
        const close = doc.listeners.filter(entry => entry.type === 'close');
        assert.equal(close.length, 1);
        assert.equal(close[0].capture, true, 'close does not bubble, only a capture listener on document sees it');
    }
    finally { cleanup(); }
});

test('syncPinnedRoots without a document and without the Popover API is a silent no-op', () => {
    const inert = { isConnected: true, matches: () => false };
    pinRoot(inert);
    try {
        assert.equal(isNativeModalOpen(), false);
        assert.doesNotThrow(() => syncPinnedRoots());
        assert.doesNotThrow(() => promote(inert));
        assert.doesNotThrow(() => raise(inert));
    }
    finally { cleanup(); }
});

test('a document without :modal support reads as no native modal', () => {
    globalThis.document = { querySelector() { throw new SyntaxError("':modal' is not a valid selector"); }, addEventListener() { } };
    try {
        assert.equal(isNativeModalOpen(), false);
    }
    finally { cleanup(); }
});

// A host can end up with TWO instances of this module: a <script type="module"> tag with the plain
// URL next to an IJSRuntime import that an import map rewrites to the fingerprinted URL. Two
// registries would split the contract (a toast pinned through one copy is never re-raised by a
// promote through the other), so the registry state lives on globalThis and every copy shares it.
test('a second copy of the module shares the one registry', async () => {
    const copy = await import('../tm-top-layer.js?second-instance');
    const { root, order } = stage();
    const toast = root('toast', true);
    try {
        pinRoot(toast);
        copy.promote(root('drawer'));
        assert.deepEqual(order(), ['drawer', 'toast'],
            'a promote through the second copy must re-raise a root pinned through the first');
    }
    finally { cleanup(); }
});

// A subtree rendered while its root was outside the top layer can come out of the promote with elements that have no layout box
// (offsetParent null although the computed display is not none): the command palette lost its search header that way, and the same
// family hid the content of the editor's token panel (a list of plain divs - no control in the stale subtree at all). The stale state is
// usually the WHOLE wrapper (the header AND the input in it), so an element whose parent has no box either must still be recognised -
// only a style (or the nature of the parent) explains a missing box. Only the HIGHEST stale element of a branch is toggled.
// A tiny element tree: every node is { parentElement, children, offsetParent, computed, hidden, localName, style, ... }; getComputedStyle reads `computed`.
function makeEnv() {
    const env = { writes: [], styleReads: 0, focusCalls: [], activeElement: null, dropFocusOnToggle: false };
    env.node = (parentElement, opts = {}) => {
        const { stale = false, display = 'flex', position = 'static', contentVisibility = 'visible', hidden = false, localName = 'div', name = localName } = opts;
        let inlineDisplay = '';
        const el = {
            name, parentElement, children: [], offsetParent: stale ? null : {}, hidden, localName,
            isConnected: true,
            computed: { display, position, contentVisibility },
            style: {
                get display() { return inlineDisplay; },
                set display(value) { inlineDisplay = value; env.writes.push(`${name}.display=${value}`); },
            },
            get offsetWidth() {
                env.writes.push(`${name}.reflow`);
                if (env.dropFocusOnToggle && env.activeElement && el.contains(env.activeElement)) env.activeElement = null;
                // Re-creating the boxes: the element and everything under it gets a layout box again, as in the browser.
                const repair = (n) => { n.offsetParent = {}; n.children.forEach(repair); };
                repair(el);
                return 100;
            },
            contains(other) { for (let n = other; n; n = n.parentElement) if (n === el) return true; return false; },
            querySelectorAll: () => [],
            focus: undefined,
        };
        Object.assign(el, opts.extra ?? {});
        parentElement?.children.push(el);
        return el;
    };
    env.root = () => {
        const root = env.node(null, { name: 'root', display: 'flex', position: 'fixed' });
        root.offsetParent = {};
        root._open = false;
        root.matches = (selector) => selector === ':popover-open' ? root._open : false;
        root.showPopover = () => { root._open = true; };
        root.hidePopover = () => { root._open = false; };
        return root;
    };
    return env;
}

function promoteIn(env, root, { controls = [] } = {}) {
    root.querySelectorAll = () => controls;
    globalThis.getComputedStyle = (el) => { env.styleReads++; return el.computed; };
    globalThis.document = { get activeElement() { return env.activeElement; }, querySelector: () => null, addEventListener() {}, removeEventListener() {} };
    delete globalThis.__tmTopLayerFlushCount;
    try {
        promote(root);
    }
    finally {
        delete globalThis.getComputedStyle;
        delete globalThis.document;
    }
    return env.writes;
}

const toggleOf = (name) => [`${name}.display=none`, `${name}.reflow`, `${name}.display=`];

test('a stale control is re-laid out by toggling THAT element, not the whole root', () => {
    const env = makeEnv(); const root = env.root();
    env.node(root, { name: 'healthy' });
    const input = env.node(root, { name: 'input', stale: true, localName: 'input' });

    assert.deepEqual(promoteIn(env, root, { controls: [input] }), toggleOf('input'));
    assert.equal(globalThis.__tmTopLayerFlushCount, 1, 'the test-only counter names the flush');
});

test('a stale WRAPPER and the control inside it are one branch: only the wrapper (the highest stale element) is toggled', () => {
    // The shape that failed PropertiesPanels_FitTheInspector under CPU load: header display:flex rect 0x0, the input inside it 0x0 as well,
    // the list next to the header laid out. The parent having no box either is the bug, not a reason to leave it alone.
    const env = makeEnv(); const root = env.root();
    const header = env.node(root, { name: 'header', stale: true });
    const input = env.node(header, { name: 'input', stale: true, localName: 'input' });
    env.node(root, { name: 'list' });

    assert.deepEqual(promoteIn(env, root, { controls: [input] }), toggleOf('header'));
});

test('a stale subtree that holds no control at all (the token panel list) is found by the breadth-first sample', () => {
    // The shape that failed TokenList_StaysInsideItsPanel in the bottom sheet: the frame is laid out, the menu inside it and the items in that
    // are 0x0 - plain divs, nothing a control selector would find.
    const env = makeEnv(); const root = env.root();
    const frame = env.node(root, { name: 'frame' });
    const menu = env.node(frame, { name: 'menu', stale: true });
    env.node(menu, { name: 'item', stale: true });

    assert.deepEqual(promoteIn(env, root), toggleOf('menu'));
});

test('two separate stale branches are both re-created', () => {
    const env = makeEnv(); const root = env.root();
    env.node(root, { name: 'a', stale: true });
    env.node(root, { name: 'b', stale: true });

    assert.deepEqual(promoteIn(env, root), [...toggleOf('a'), ...toggleOf('b')]);
});

test('focus that was inside the toggled element and got dropped is given back without scrolling', () => {
    const env = makeEnv(); const root = env.root();
    const header = env.node(root, { name: 'header', stale: true });
    const input = env.node(header, { name: 'input', stale: true, localName: 'input' });
    input.focus = (options) => { env.focusCalls.push(options); env.activeElement = input; };
    env.activeElement = input;
    env.dropFocusOnToggle = true;

    promoteIn(env, root, { controls: [input] });

    assert.deepEqual(env.focusCalls, [{ preventScroll: true }]);
    assert.equal(env.activeElement, input);
});

test('focus that stays where it was is left alone', () => {
    const env = makeEnv(); const root = env.root();
    const header = env.node(root, { name: 'header', stale: true });
    const input = env.node(header, { name: 'input', stale: true, localName: 'input' });
    input.focus = (options) => { env.focusCalls.push(options); };
    env.activeElement = input;

    promoteIn(env, root, { controls: [input] });

    assert.deepEqual(env.focusCalls, []);
});

test('promote ignores elements inside an ancestor the stylesheet hides (an inactive tab panel is not a stale box)', () => {
    const env = makeEnv(); const root = env.root();
    const panel = env.node(root, { name: 'panel', stale: true, display: 'none' });
    const input = env.node(panel, { name: 'input', stale: true, localName: 'input' });

    assert.deepEqual(promoteIn(env, root, { controls: [input] }), []);
});

test('promote ignores elements inside a [hidden] ancestor and inside content-visibility:hidden', () => {
    for (const opts of [{ hidden: true }, { contentVisibility: 'hidden' }]) {
        const env = makeEnv(); const root = env.root();
        const panel = env.node(root, { name: 'panel', stale: true, ...opts });
        const input = env.node(panel, { name: 'input', stale: true, localName: 'input' });
        assert.deepEqual(promoteIn(env, root, { controls: [input] }), [], JSON.stringify(opts));
    }
});

test('promote does not mistake a position:fixed, display:contents or option element for a stale box', () => {
    for (const opts of [{ position: 'fixed' }, { display: 'contents' }, { localName: 'option' }]) {
        const env = makeEnv(); const root = env.root();
        const el = env.node(root, { name: 'el', stale: true, ...opts });
        assert.deepEqual(promoteIn(env, root, { controls: [el] }), [], JSON.stringify(opts));
    }
});

test('the content of a closed <details> (everything but its summary) is not a stale box', () => {
    const env = makeEnv(); const root = env.root();
    const details = env.node(root, { name: 'details', localName: 'details', extra: { open: false } });
    const body = env.node(details, { name: 'body', stale: true });

    assert.deepEqual(promoteIn(env, root), [], 'the collapsed body has no box for a reason');
    assert.equal(body.offsetParent, null);
});

test('the fallback content of canvas / video / audio / object / iframe / embed is not a stale box', () => {
    for (const localName of ['canvas', 'video', 'audio', 'object', 'iframe', 'embed']) {
        const env = makeEnv(); const root = env.root();
        const host = env.node(root, { name: 'host', localName });
        env.node(host, { name: 'fallback', stale: true });
        assert.deepEqual(promoteIn(env, root), [], localName);
    }
});

test('the unslotted children of a shadow host are not a stale box; a slotted one is judged in the flat tree', () => {
    const env = makeEnv(); const root = env.root();
    const host = env.node(root, { name: 'host', extra: { shadowRoot: {} } });
    env.node(host, { name: 'unslotted', stale: true, extra: { assignedSlot: null } });
    assert.deepEqual(promoteIn(env, root), [], 'no slot, no rendering');

    // A child assigned to a slot whose shadow ancestor is display:none: hidden through the SLOT chain, not through its light parent.
    const env2 = makeEnv(); const root2 = env2.root();
    const host2 = env2.node(root2, { name: 'host2', extra: { shadowRoot: {} } });
    const hiddenWrapper = env2.node(null, { name: 'wrapper', stale: true, display: 'none' });
    hiddenWrapper.getRootNode = () => ({ host: host2 });
    const slot = env2.node(hiddenWrapper, { name: 'slot', localName: 'slot', stale: true });
    env2.node(host2, { name: 'slotted', stale: true, extra: { assignedSlot: slot } });
    assert.deepEqual(promoteIn(env2, root2), [], 'the hidden shadow wrapper explains it');
});

test('5000 controls inside a display:none wrapper cost a handful of style reads, not one per control', () => {
    const env = makeEnv(); const root = env.root();
    const wrapper = env.node(root, { name: 'wrapper', stale: true, display: 'none' });
    const controls = [];
    for (let i = 0; i < 5000; i++) controls.push(env.node(wrapper, { name: `c${i}`, stale: true, localName: 'button' }));

    assert.deepEqual(promoteIn(env, root, { controls }), []);
    assert.ok(env.styleReads <= 8, `the ancestor verdict is memoised (read ${env.styleReads} styles)`);
});

test('the style-read budget bounds a subtree of rendered-but-boxless elements that cannot be judged', () => {
    const env = makeEnv(); const root = env.root();
    // 500 hidden-by-nothing siblings that all HAVE a box are cheap; 500 with no box and a rendered chain would each need a style read - the budget stops it.
    for (let i = 0; i < 500; i++) env.node(root, { name: `s${i}`, stale: true, display: 'contents' });

    promoteIn(env, root);

    assert.ok(env.styleReads <= 70, `at most about 64 style reads per flush (read ${env.styleReads})`);
});

test('the candidate pass is capped: a huge list of healthy controls is not walked', () => {
    const env = makeEnv(); const root = env.root();
    const list = env.node(root, { name: 'list' });
    let reads = 0;
    const controls = [];
    for (let i = 0; i < 5000; i++) {
        const row = env.node(list, { name: `r${i}`, localName: 'button' });
        Object.defineProperty(row, 'offsetParent', { get() { reads++; return {}; } });
        controls.push(row);
    }

    promoteIn(env, root, { controls });

    assert.ok(reads <= 480, `the sample (120, read twice) plus the candidate cap (200) bound the reads (read ${reads})`);
});

test('promote leaves a healthy subtree alone', () => {
    const env = makeEnv(); const root = env.root();
    const wrapper = env.node(root, { name: 'wrapper' });
    const input = env.node(wrapper, { name: 'input', localName: 'input' });

    assert.deepEqual(promoteIn(env, root, { controls: [input] }), []);
    assert.equal(globalThis.__tmTopLayerFlushCount, undefined, 'no flush, no count');
});

test('flushStaleBoxes is exported so a panel that is displayed only AFTER its promote (overlay.js) can look again', () => {
    const env = makeEnv(); const root = env.root();
    env.node(root, { name: 'content', stale: true });
    globalThis.getComputedStyle = (el) => el.computed;
    try {
        assert.equal(flushStaleBoxes(root), 1);
    }
    finally {
        delete globalThis.getComputedStyle;
    }
    assert.deepEqual(env.writes, toggleOf('content'));
});

test('a big stale branch (a menu of 100 stale rows) is flushed: the rows do not spend the style budget before the hit is visited', () => {
    const env = makeEnv(); const root = env.root();
    const menu = env.node(root, { name: 'menu', stale: true });
    for (let i = 0; i < 100; i++) env.node(menu, { name: `row${i}`, stale: true });

    assert.deepEqual(promoteIn(env, root), toggleOf('menu'));
    assert.ok(env.styleReads <= 64, `at most 64 style reads (read ${env.styleReads})`);
});

test('many stale SIBLINGS each cost one style read (the verdict reads are cached per element)', () => {
    const env = makeEnv(); const root = env.root();
    for (let i = 0; i < 40; i++) env.node(root, { name: `s${i}`, stale: true });

    promoteIn(env, root);

    assert.equal(env.writes.filter(w => w.endsWith('.reflow')).length, 40, 'every stale sibling is re-created');
    assert.ok(env.styleReads <= 64, `at most 64 style reads (read ${env.styleReads})`);
});

test('a stale element that is itself the focused one gets its focus back', () => {
    const env = makeEnv(); const root = env.root();
    const input = env.node(root, { name: 'input', stale: true, localName: 'input' });
    input.focus = (options) => { env.focusCalls.push(options); env.activeElement = input; };
    env.activeElement = input;
    env.dropFocusOnToggle = true;

    promoteIn(env, root, { controls: [input] });

    assert.deepEqual(env.focusCalls, [{ preventScroll: true }]);
});

// Fáze 4 / N8: showPopover() paints in the top layer. It must not move the node
// out of its modal ancestor — tm-focus-trap.js uses element.contains(active),
// which would treat a reparented panel as outside the trap (BeautyFans
// ownedPopovers). Tempo never reparents.
test('promote shows a nested popover without reparenting it', () => {
    const parent = { name: 'modal-scope' };
    const bodyCalls = { appendChild: 0, insertBefore: 0, moveBefore: 0 };
    const panelCalls = { remove: 0, before: 0, after: 0 };
    const fakeBody = {
        appendChild() { bodyCalls.appendChild++; },
        insertBefore() { bodyCalls.insertBefore++; },
        moveBefore() { bodyCalls.moveBefore++; },
    };
    const doc = installDocument();
    doc.body = fakeBody;
    const panel = {
        parentElement: parent,
        isConnected: true,
        _open: false,
        matches: (selector) => selector === ':popover-open' ? panel._open : false,
        showPopover() { panel._open = true; },
        hidePopover() { panel._open = false; },
        remove() { panelCalls.remove++; },
        before() { panelCalls.before++; },
        after() { panelCalls.after++; },
    };
    try {
        promote(panel);
        assert.equal(panel.parentElement, parent,
            'the DOM parent stays the modal tree so contains() still owns the popup');
        assert.equal(panel._open, true, 'the nested panel still reaches :popover-open');
        assert.deepEqual(bodyCalls, { appendChild: 0, insertBefore: 0, moveBefore: 0 },
            'promote must not append/insert/move the panel onto document.body');
        assert.deepEqual(panelCalls, { remove: 0, before: 0, after: 0 },
            'promote must not remove/before/after the panel');
    }
    finally { cleanup(); }
});

test('two nested promotes re-raise pinned roots after each show', () => {
    const { root, order } = stage();
    const toast = root('toast', true);
    try {
        pinRoot(toast);
        promote(root('modal'));
        promote(root('outer'));
        promote(root('inner'));
        assert.deepEqual(order(), ['modal', 'outer', 'inner', 'toast'],
            'each promote shows that panel then re-raises pins, so the toast stays topmost');
    }
    finally { cleanup(); }
});
