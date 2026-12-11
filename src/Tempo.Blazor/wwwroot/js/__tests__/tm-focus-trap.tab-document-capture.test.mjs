// Fáze 3 (plan 48c82ec9 / a6f4fa41): BeautyFans installDialogTabWrap is a
// document-capture Tab wrap. Tempo keeps the element keydown as the in-scope
// wrap guard (tm-focus-trap.test.mjs still dispatches on the element) AND
// registers the same handler on document capture so Tab while focus sits on
// <body> (or any node outside the scope) still wraps into the trap.
import test from 'node:test';
import assert from 'node:assert/strict';
import {
    activate, deactivate, __resetForTests,
} from '../tm-focus-trap.js';

test.beforeEach(() => __resetForTests());

function element(parent = null) {
    const listeners = new Map();
    const el = {
        parent,
        get parentElement() { return parent; },
        _children: [],
        attributes: new Set(),
        offsetParent: {},
        focusCalls: 0,
        isConnected: true,
        addEventListener(type, fn) { listeners.set(type, fn); },
        removeEventListener(type) { listeners.delete(type); },
        contains(other) {
            for (let node = other; node; node = node.parent) if (node === el) return true;
            return false;
        },
        querySelectorAll() { return []; },
        closest() { return null; },
        hasAttribute(name) { return el.attributes.has(name); },
        setAttribute(name) { el.attributes.add(name); },
        removeAttribute(name) { el.attributes.delete(name); },
        toggleAttribute(name, force) {
            const on = force === undefined ? !el.attributes.has(name) : force;
            if (on) el.attributes.add(name); else el.attributes.delete(name);
            return on;
        },
        get children() { return el._children; },
        set children(value) { el._children = value; },
        dataset: {},
        focus() {
            el.focusCalls++;
            if (globalThis.document) globalThis.document.activeElement = el;
        },
        dispatch(type, event) { listeners.get(type)?.(event); },
    };
    if (parent) parent.children.push(el);
    return el;
}

function installDom(body) {
    body.children = body.children ?? [];
    const documentListeners = new Map();
    globalThis.document = {
        activeElement: body,
        body,
        addEventListener(type, fn) {
            const list = documentListeners.get(type) ?? [];
            list.push(fn);
            documentListeners.set(type, list);
        },
        removeEventListener(type, fn) {
            const list = documentListeners.get(type) ?? [];
            documentListeners.set(type, list.filter(registered => registered !== fn));
        },
        dispatch(type, event) {
            for (const fn of documentListeners.get(type) ?? []) fn(event);
        },
        documentElement: { classList: { contains() { return false; }, add() {}, remove() {} } },
    };
}

test('Fáze 3 (a6f4fa41): Tab with focus on body is captured on document and wraps into the trap', () => {
    const body = element();
    const dialog = element(body);
    const first = element(dialog);
    const last = element(dialog);
    dialog.querySelectorAll = () => [first, last];
    installDom(body);

    activate(dialog, 'tab-document-capture', null, false, null, true);

    first.focusCalls = 0;
    last.focusCalls = 0;
    document.activeElement = body;

    const tab = { key: 'Tab', shiftKey: false, preventDefault() { tab.prevented = true; } };
    // Document-capture Tab (focus on body) — the same path BeautyFans installDialogTabWrap uses.
    document.dispatch('keydown', tab);

    assert.equal(tab.prevented, true,
        'document-capture Tab must preventDefault when focus is outside the trap (body)');
    assert.equal(first.focusCalls, 1,
        'Tab from body must wrap to the first tab stop (BeautyFans installDialogTabWrap / UC-SUB-006)');
});

test('sibling stacked modal traps: document-capture Tab from the top dialog is a no-op; Tab from body wraps into the top trap only', () => {
    // Drawer hosting a dialog as a sibling (not a descendant): both traps are
    // isInnermost. Document capture must not wrap a Tab whose focus sits in the
    // other trap, and an out-of-scope Tab must enter the TOPMOST modal (later seq).
    const body = element();
    const drawer = element(body);
    const drawerFirst = element(drawer);
    const drawerLast = element(drawer);
    drawer.querySelectorAll = () => [drawerFirst, drawerLast];
    const dialog = element(body);
    const dialogFirst = element(dialog);
    const dialogMid = element(dialog);
    const dialogLast = element(dialog);
    dialog.querySelectorAll = () => [dialogFirst, dialogMid, dialogLast];
    installDom(body);

    activate(drawer, 'sibling-drawer', null, false, null, true);
    activate(dialog, 'sibling-dialog', null, false, null, true);

    drawerFirst.focusCalls = 0;
    dialogFirst.focusCalls = 0;
    dialogLast.focusCalls = 0;
    document.activeElement = dialogMid;

    const midTab = { key: 'Tab', shiftKey: false, target: dialogMid, preventDefault() { midTab.prevented = true; } };
    document.dispatch('keydown', midTab);

    assert.equal(midTab.prevented, undefined,
        'document-capture must not prevent a Tab whose focus sits inside another active trap');
    assert.equal(dialogFirst.focusCalls, 0, 'middle Tab in the top dialog must not wrap');
    assert.equal(drawerFirst.focusCalls, 0, 'the underneath drawer must not steal the Tab');

    document.activeElement = body;
    const bodyTab = { key: 'Tab', shiftKey: false, target: body, preventDefault() { bodyTab.prevented = true; } };
    document.dispatch('keydown', bodyTab);

    assert.equal(bodyTab.prevented, true, 'Tab from body must wrap into the topmost modal');
    assert.equal(dialogFirst.focusCalls, 1, 'the wrap lands on the later-seq (top) dialog');
    assert.equal(drawerFirst.focusCalls, 0, 'the underneath drawer must not take an out-of-scope Tab');
});

test('deactivate removes the document-capture Tab listener', () => {
    const body = element();
    const dialog = element(body);
    const first = element(dialog);
    const last = element(dialog);
    dialog.querySelectorAll = () => [first, last];
    installDom(body);

    activate(dialog, 'tab-document-capture-off', null, false, null, true);
    deactivate('tab-document-capture-off');

    first.focusCalls = 0;
    document.activeElement = body;
    const tab = { key: 'Tab', shiftKey: false, target: body, preventDefault() { tab.prevented = true; } };
    document.dispatch('keydown', tab);

    assert.equal(tab.prevented, undefined, 'a deactivated trap must not claim document Tab');
    assert.equal(first.focusCalls, 0, 'a deactivated trap must not pull focus from body');
});

test('a non-modal trap ignores document-capture Tab', () => {
    const body = element();
    const sheet = element(body);
    const first = element(sheet);
    const last = element(sheet);
    sheet.querySelectorAll = () => [first, last];
    installDom(body);

    activate(sheet, 'non-modal-tab', null, false, null, false);

    first.focusCalls = 0;
    document.activeElement = body;
    const tab = { key: 'Tab', shiftKey: false, target: body, preventDefault() { tab.prevented = true; } };
    document.dispatch('keydown', tab);

    assert.equal(tab.prevented, undefined, 'a non-modal trap must not wrap Tab from outside');
    assert.equal(first.focusCalls, 0);
});
