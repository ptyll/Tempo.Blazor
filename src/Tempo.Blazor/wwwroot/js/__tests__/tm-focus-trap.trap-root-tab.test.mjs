// Plan 3d804d82 Fáze 1 red repros (Skip until Fáze 2). Defect 1: tabHandler
// ignores Tab/Shift+Tab when document.activeElement === the trap root
// (.tm-focus-scope[tabindex=-1]). parkBusyFocus parks there; OVERLAY-BUSY-CONTRACT
// leaves focus on the root after un-busy (option c — no releaseBusyFocus).
// Unlock these Skip tests in Fáze 2; do not implement the wrap in Fáze 1.
import test from 'node:test';
import assert from 'node:assert/strict';
import * as trap from '../tm-focus-trap.js';

test.beforeEach(() => trap.__resetForTests());

const skipFaze2 = 'plan 3d804d82 Fáze 2: Tab/Shift+Tab from the trap root';

function element(parent = null) {
    const listeners = new Map();
    const el = {
        parent,
        get parentElement() { return parent; },
        _children: [],
        attributes: new Map(),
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
        getAttribute(name) { return el.attributes.has(name) ? el.attributes.get(name) : null; },
        setAttribute(name, value) {
            el.attributes.set(name, value === undefined ? '' : String(value));
        },
        removeAttribute(name) { el.attributes.delete(name); },
        toggleAttribute(name, force) {
            const on = force === undefined ? !el.attributes.has(name) : force;
            if (on) el.attributes.set(name, ''); else el.attributes.delete(name);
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

function tabEvent(shiftKey, target) {
    const event = {
        key: 'Tab',
        shiftKey,
        target,
        preventDefault() { event.prevented = true; },
    };
    return event;
}

function trappedDialog() {
    const body = element();
    const dialog = element(body);
    const first = element(dialog);
    const last = element(dialog);
    dialog.querySelectorAll = () => [first, last];
    dialog.setAttribute('tabindex', '-1');
    installDom(body);
    trap.activate(dialog, 'trap-root', null, false, null, true);
    first.focusCalls = 0;
    last.focusCalls = 0;
    dialog.focusCalls = 0;
    return { body, dialog, first, last };
}

// ── Already green on 2.19.0: keep unskipped so Fáze 1 still pins them ────────

test('empty tab-stop list still parks Tab on the trap root', () => {
    const body = element();
    const dialog = element(body);
    dialog.querySelectorAll = () => [];
    installDom(body);
    trap.activate(dialog, 'empty-list', null, false, null, true);
    dialog.focusCalls = 0;
    document.activeElement = dialog;

    const tab = tabEvent(false, dialog);
    dialog.dispatch('keydown', tab);

    assert.equal(tab.prevented, true, 'an empty trap must still claim Tab');
    assert.equal(tab.tmTabHandled, true, 'claimTab stamps tmTabHandled so document-capture cannot wrap twice');
    assert.equal(dialog.focusCalls, 1, 'list.length === 0 already focuses the root');
});

test('a nested outer trap does not handle Tab sitting on the outer root', () => {
    const body = element();
    const outer = element(body);
    const outerFirst = element(outer);
    const inner = element(outer);
    const innerFirst = element(inner);
    outer.querySelectorAll = () => [outerFirst, inner, innerFirst];
    inner.querySelectorAll = () => [innerFirst];
    installDom(body);
    trap.activate(outer, 'outer', null, false, null, true);
    trap.activate(inner, 'inner', null, false, null, true);
    outerFirst.focusCalls = 0;
    innerFirst.focusCalls = 0;
    document.activeElement = outer;

    const tab = tabEvent(false, outer);
    outer.dispatch('keydown', tab);

    assert.equal(tab.prevented, undefined, 'isInnermost(outer) is false; the outer wrap must not run');
    assert.equal(outerFirst.focusCalls, 0);
    assert.equal(innerFirst.focusCalls, 0);
});

// ── Red until Fáze 2: Tab/Shift+Tab from the trap root ───────────────────────

test('Tab from the trap root wraps to the first tab stop', { skip: skipFaze2 }, () => {
    const { dialog, first, last } = trappedDialog();
    document.activeElement = dialog;

    const tab = tabEvent(false, dialog);
    dialog.dispatch('keydown', tab);

    assert.equal(tab.prevented, true, 'Tab on the tabindex=-1 root must be claimed (native Shift+Tab would leave the inert page)');
    assert.equal(tab.tmTabHandled, true, 'claimTab must stamp tmTabHandled');
    assert.equal(first.focusCalls, 1, 'Tab from the root lands on the first tab stop');
    assert.equal(last.focusCalls, 0);
});

test('Shift+Tab from the trap root wraps to the last tab stop', { skip: skipFaze2 }, () => {
    const { dialog, first, last } = trappedDialog();
    document.activeElement = dialog;

    const shiftTab = tabEvent(true, dialog);
    dialog.dispatch('keydown', shiftTab);

    assert.equal(shiftTab.prevented, true, 'Shift+Tab on the root is the Chromium escape-to-body path');
    assert.equal(shiftTab.tmTabHandled, true);
    assert.equal(last.focusCalls, 1, 'Shift+Tab from the root lands on the last tab stop');
    assert.equal(first.focusCalls, 0);
});

test('document-capture then element keydown on the trap root wraps once', { skip: skipFaze2 }, () => {
    const { dialog, first, last } = trappedDialog();
    document.activeElement = dialog;

    const tab = tabEvent(false, dialog);
    document.dispatch('keydown', tab);
    dialog.dispatch('keydown', tab);

    assert.equal(tab.prevented, true);
    assert.equal(first.focusCalls, 1, 'in-scope wrap from the root runs once');
    assert.equal(last.focusCalls, 0, 'document-capture must not wrap again after the element handler moves focus');
});

// ── Red until Fáze 2: un-busy leaves the park; wrap from the root ────────────

test('parkBusyFocus then un-busy: Shift+Tab from the root claims last, Tab claims first', { skip: skipFaze2 }, () => {
    const { dialog, first, last } = trappedDialog();
    dialog.setAttribute('aria-busy', 'true');
    first.setAttribute('disabled', '');
    document.activeElement = first;
    trap.parkBusyFocus(dialog);
    assert.equal(document.activeElement, dialog, 'false→true parks on the trap root');

    first.removeAttribute('disabled');
    dialog.removeAttribute('aria-busy');
    assert.equal(document.activeElement, dialog,
        'OVERLAY-BUSY-CONTRACT option (c): true→false leaves focus on the root');

    first.focusCalls = 0;
    last.focusCalls = 0;

    const shiftTab = tabEvent(true, dialog);
    dialog.dispatch('keydown', shiftTab);
    assert.equal(shiftTab.prevented, true, 'Shift+Tab on the parked root must be claimed');
    assert.equal(shiftTab.tmTabHandled, true);
    assert.equal(last.focusCalls, 1, 'Shift+Tab from the root lands on the last tab stop');
    assert.equal(first.focusCalls, 0);

    document.activeElement = dialog;
    first.focusCalls = 0;
    last.focusCalls = 0;
    const tab = tabEvent(false, dialog);
    dialog.dispatch('keydown', tab);
    assert.equal(tab.prevented, true, 'Tab on the parked root must be claimed');
    assert.equal(tab.tmTabHandled, true);
    assert.equal(first.focusCalls, 1, 'Tab from the root lands on the first tab stop');
    assert.equal(last.focusCalls, 0);
});
