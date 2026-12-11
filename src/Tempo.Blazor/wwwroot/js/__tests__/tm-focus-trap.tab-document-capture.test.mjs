// Fáze 1 red repro (plan 48c82ec9, Skip until Fáze 3 / a6f4fa41).
// BeautyFans installDialogTabWrap is a document-capture Tab wrap because Tempo's
// tabHandler is on the trapped ELEMENT (tm-focus-trap.js element.addEventListener),
// not on document. Tab while focus sits on <body> (or any node outside the scope)
// never reaches that listener, so the trap cannot wrap.
//
// Un-skip in Fáze 3 after the Tab listener moves to document capture. The existing
// tm-focus-trap.test.mjs suite still dispatches keydown on the element — keep that
// as the in-scope wrap guard; this file is the outside-scope / body case.
import test from 'node:test';
import assert from 'node:assert/strict';
import {
    activate, __resetForTests,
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

test.skip('Fáze 3 (a6f4fa41): Tab with focus on body is captured on document and wraps into the trap', () => {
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
    // TODAY the Tab listener is on `dialog`, so a document-level Tab (focus on body) is a no-op.
    // Fáze 3 moves the listener to document capture — the same path BeautyFans installDialogTabWrap uses.
    document.dispatch('keydown', tab);

    assert.equal(tab.prevented, true,
        'document-capture Tab must preventDefault when focus is outside the trap (body)');
    assert.equal(first.focusCalls, 1,
        'Tab from body must wrap to the first tab stop (BeautyFans installDialogTabWrap / UC-SUB-006)');
});
