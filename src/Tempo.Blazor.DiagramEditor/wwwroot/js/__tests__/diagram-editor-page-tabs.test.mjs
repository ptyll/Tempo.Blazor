// Plan 146c7e1b phase 42: the page tabs (.tm-diagram-editor__page-tabs) own Arrow / Home / End and Alt+Arrow. The browser must not also
// act on them (tablist scroll, Back / Forward): a CAPTURE guard cancels the default; Ctrl / Meta chords and text fields are left alone.
// The rename field's Escape is consumed by the editor so a host overlay (the open-editor dialog) does not close under the caret.
import test from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm'; import fs from 'node:fs'; import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const SRC_PATH = path.resolve(here, '../diagram-editor.js');
const SRC = fs.readFileSync(SRC_PATH, 'utf8');

function loadEngine(doc = {}) {
    const window = { innerWidth: 1280, innerHeight: 800 };
    const document = doc;
    if (typeof document.addEventListener !== 'function') document.addEventListener = () => {};
    if (typeof document.removeEventListener !== 'function') document.removeEventListener = () => {};
    const ctx = vm.createContext({ window, document, URL, console, setTimeout, clearTimeout, performance });
    vm.runInContext(SRC, ctx, { filename: SRC_PATH });
    return window.tmDiagramEditor;
}

/** A target whose closest() answers true only for the listed selectors. */
function target(selectors, tagName = 'BUTTON') {
    return { tagName, closest: (sel) => (selectors.includes(sel) ? {} : null) };
}

function key(k, extra = {}) {
    return Object.assign({ key: k, ctrlKey: false, metaKey: false, altKey: false, defaultPrevented: false,
        preventDefault() { this.defaultPrevented = true; } }, extra);
}

function inst(rootContains = true, readOnly = false) {
    const root = { contains: () => rootContains };
    return { readOnly, container: { closest: (sel) => (sel === '.tm-diagram-editor' ? root : null) } };
}

const TABS = '.tm-diagram-editor__page-tabs';

for (const k of ['ArrowLeft', 'ArrowRight', 'Home', 'End']) {
    test(`${k} on a page tab cancels the browser default`, () => {
        const engine = loadEngine();
        const e = key(k, { target: target([TABS]) });
        engine._onPageTabKeyDownCapture(e, inst());
        assert.equal(e.defaultPrevented, true);
    });
}

test('Alt+ArrowLeft / Alt+ArrowRight on a page tab cancel the browser Back / Forward', () => {
    const engine = loadEngine();
    for (const k of ['ArrowLeft', 'ArrowRight']) {
        const e = key(k, { altKey: true, target: target([TABS]) });
        engine._onPageTabKeyDownCapture(e, inst());
        assert.equal(e.defaultPrevented, true, k);
    }
});

test('read-only: Alt+Arrow does nothing in the editor, so the browser keeps its Back / Forward; Arrow / Home / End still cancel the scroll', () => {
    const engine = loadEngine();
    for (const k of ['ArrowLeft', 'ArrowRight']) {
        const alt = key(k, { altKey: true, target: target([TABS]) });
        engine._onPageTabKeyDownCapture(alt, inst(true, true));
        assert.equal(alt.defaultPrevented, false, 'Alt+' + k + ' is not ours while read-only');
        const plain = key(k, { target: target([TABS]) });
        engine._onPageTabKeyDownCapture(plain, inst(true, true));
        assert.equal(plain.defaultPrevented, true, k + ' still navigates the tabs');
    }
});

test('Ctrl / Meta chords are left to the browser', () => {
    const engine = loadEngine();
    for (const extra of [{ ctrlKey: true }, { metaKey: true }]) {
        const e = key('ArrowLeft', { ...extra, target: target([TABS]) });
        engine._onPageTabKeyDownCapture(e, inst());
        assert.equal(e.defaultPrevented, false);
    }
});

test('other keys (F2, Delete, letters) are untouched', () => {
    const engine = loadEngine();
    for (const k of ['F2', 'Delete', 'a', 'Enter', 'ArrowUp']) {
        const e = key(k, { target: target([TABS]) });
        engine._onPageTabKeyDownCapture(e, inst());
        assert.equal(e.defaultPrevented, false, k);
    }
});

test('a key outside the tablist, in a text field, or in another editor is untouched', () => {
    const engine = loadEngine();
    const outside = key('ArrowLeft', { target: target([]) });
    engine._onPageTabKeyDownCapture(outside, inst());
    assert.equal(outside.defaultPrevented, false, 'outside the tablist');

    const field = key('ArrowLeft', { target: target([TABS], 'INPUT') });
    engine._onPageTabKeyDownCapture(field, inst());
    assert.equal(field.defaultPrevented, false, 'a text field keeps its caret keys');

    const other = key('ArrowLeft', { target: target([TABS]) });
    engine._onPageTabKeyDownCapture(other, inst(false));
    assert.equal(other.defaultPrevented, false, 'a tab of ANOTHER editor is that editor listener business');
});

test('a missing target never throws', () => {
    const engine = loadEngine();
    assert.doesNotThrow(() => engine._onPageTabKeyDownCapture(key('Home', { target: null }), inst()));
    assert.doesNotThrow(() => engine._onPageTabKeyDownCapture(null, inst()));
});

test('attach registers the page-tab guard in the CAPTURE phase and detach removes it', () => {
    const added = [], removed = [];
    const doc = {
        activeElement: null,
        addEventListener(type, fn, options) { if (type === 'keydown') added.push({ fn, capture: options === true }); },
        removeEventListener(type, fn, options) { if (type === 'keydown') removed.push({ fn, capture: options === true }); },
    };
    const engine = loadEngine(doc);
    const i = { container: { addEventListener() {}, removeEventListener() {}, closest: () => null }, selectedIds: new Set() };
    engine._attachEvents(i);
    const guard = i._onPageTabKeyDownCapture;
    assert.equal(typeof guard, 'function');
    assert.ok(added.some(a => a.fn === guard && a.capture === true));
    engine._detachEvents(i);
    assert.ok(removed.some(r => r.fn === guard && r.capture === true));
    assert.equal(i._onPageTabKeyDownCapture, null);
});

test('focusSelect focuses the field and selects its text', () => {
    const engine = loadEngine();
    const calls = [];
    const el = { focus: (o) => calls.push(['focus', o]), select: () => calls.push(['select']) };
    assert.equal(engine.focusSelect(el), true);
    assert.equal(JSON.stringify(calls), JSON.stringify([['focus', { preventScroll: true }], ['select']]));
    assert.equal(engine.focusSelect(null), false);
    assert.equal(engine.focusSelect({}), false);
});

test('focusSelect scrolls the renaming tab into view (nearest on both axes) so a long tablist shows what is being renamed', () => {
    const engine = loadEngine();
    const calls = [];
    const el = { focus: () => {}, select: () => {} };
    const tab = { scrollIntoView: (o) => calls.push(JSON.stringify(o)) };
    assert.equal(engine.focusSelect(el, tab), true);
    assert.deepEqual(calls, [JSON.stringify({ block: 'nearest', inline: 'nearest' })]);
    assert.equal(engine.focusSelect(el, null), true, 'no tab: nothing to scroll');
    assert.equal(engine.focusSelect(el, {}), true, 'a tab without scrollIntoView is harmless');
});

test('Escape in the rename field is consumed BEFORE the view menu and the search panel (it never closes them)', () => {
    const doc = { activeElement: null };
    const engine = loadEngine(doc);
    const input = { closest: (sel) => (sel === '.tm-diagram-editor__page-tab-input' ? {} : null) };
    doc.activeElement = input;
    const invoked = [];
    const root = {
        querySelector: (sel) => (sel === '.tm-diagram-editor__view-menu[data-open]' || sel === '.tm-diagram-search-panel' ? {} : null),
        contains: (el) => el === input,
    };
    const container = { closest: (sel) => (sel === '.tm-diagram-editor' ? root : null), contains: () => false };
    const i = { container, dotNetRef: { invokeMethodAsync: (name) => { invoked.push(name); return Promise.resolve(); } }, _menuOpen: false };
    const e = key('Escape');
    e.tmEscapeHandled = false;
    engine._onSearchEscape(e, i);
    assert.equal(e.defaultPrevented, true);
    assert.equal(e.tmEscapeHandled, true);
    assert.equal(invoked.length, 0, 'neither OnViewMenuEscape nor OnSearchEscape was raised');
});

test('Escape in the page-tab rename field is consumed (a host overlay stays open)', () => {
    const doc = { activeElement: null };
    const engine = loadEngine(doc);
    const input = { closest: (sel) => (sel === '.tm-diagram-editor__page-tab-input' ? {} : null) };
    doc.activeElement = input;
    const root = { querySelector: () => null, contains: (el) => el === input };
    const container = { closest: (sel) => (sel === '.tm-diagram-editor' ? root : null), contains: () => false };
    const i = { container, dotNetRef: { invokeMethodAsync: () => Promise.resolve() }, _menuOpen: false };
    const e = key('Escape');
    e.tmEscapeHandled = false;
    engine._onSearchEscape(e, i);
    assert.equal(e.defaultPrevented, true);
    assert.equal(e.tmEscapeHandled, true);
});
