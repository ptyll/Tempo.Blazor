// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8b
// (02002345-15ee-488c-904d-180cdb27b471) after TM-2.19-UPSTREAM-API.
// InitialFocusSelector that is missing at activate falls through to the first
// focusable; the 2-rAF retry only runs when focus NEVER landed inside, so a
// field that appears after GetSuiteAsync never receives focus
// (TestMaster TestRepositoryDialogFocusTests / FOCUS-TRAP-LATE-INITIAL-TARGET).
//
// 8b contract (docs/testmaster-upstream-2.19-inventory.md §4):
//   - 1000 ms window, trap-owned
//   - MutationObserver { childList, subtree, attributes } on the trap root
//     (fake the observer — node stubs have none; pattern tm-focus-trap.test.mjs:1361)
//   - move only while still on the fallback (first focusable / trap root)
//   - InitialFocusTargetId / initialTarget wins — no selector wait
//   - no late wait while Busy park (aria-busy=true)
//   - cleanup idempotent on deactivate / __resetForTests
//   - dead queueMicrotask branch from the 8a draft is gone
import test from 'node:test';
import assert from 'node:assert/strict';
import {
    activate, deactivate, parkBusyFocus, __resetForTests,
} from '../tm-focus-trap.js';

test.beforeEach(() => __resetForTests());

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

function classList() {
    const classes = new Set();
    return {
        contains: name => classes.has(name),
        add: name => classes.add(name),
        remove: name => classes.delete(name),
    };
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
        documentElement: { classList: classList() },
    };
}

function installFakeMutationObserver() {
    const mutationCallbacks = [];
    const observeCalls = [];
    const disconnectCalls = [];
    globalThis.MutationObserver = class {
        constructor(callback) { mutationCallbacks.push(callback); }
        observe(target, options) { observeCalls.push({ target, options }); }
        disconnect() { disconnectCalls.push(true); }
    };
    return { mutationCallbacks, observeCalls, disconnectCalls };
}

test('Fáze 8b (02002345): a selector match that appears after activate receives initial focus', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    const done = element(scope);
    const late = element(scope);
    let match = null;
    scope.querySelectorAll = () => match ? [done, late] : [done];
    scope.querySelector = (selector) => {
        if (selector === '[data-suite-name]') return match;
        return null;
    };
    installDom(body);
    const { mutationCallbacks, observeCalls } = installFakeMutationObserver();
    const frames = [];
    globalThis.requestAnimationFrame = (cb) => { frames.push(cb); return frames.length; };
    const timeouts = [];
    globalThis.setTimeout = (cb, ms) => { timeouts.push({ cb, ms }); return timeouts.length; };
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-initial', null, false, null, true);

        assert.equal(done.focusCalls, 1, 'the missing selector falls through to the first focusable');
        assert.equal(late.focusCalls, 0);
        assert.equal(mutationCallbacks.length, 1, 'a MutationObserver watches for the late selector match');
        assert.equal(observeCalls[0].target, scope, 'the trap root is the observed node');
        assert.deepEqual(observeCalls[0].options,
            { childList: true, subtree: true, attributes: true },
            'late fields arrive as new nodes OR as an attribute on an existing input');
        assert.equal(timeouts[0]?.ms, 1000, 'the late wait is a 1000 ms trap-owned window');

        match = late;
        mutationCallbacks[0]();

        assert.equal(late.focusCalls, 1,
            'the late InitialFocusSelector match must receive focus once it exists (FOCUS-TRAP-LATE-INITIAL-TARGET)');
        assert.ok(done.focusCalls >= 1);
        assert.equal(globalThis.document.activeElement, late);
    }
    finally {
        deactivate('late-initial');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});

test('Fáze 8b (02002345): late selector must not steal focus that left the fallback', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    const done = element(scope);
    const other = element(scope);
    const late = element(scope);
    let match = null;
    scope.querySelectorAll = () => match ? [done, other, late] : [done, other];
    scope.querySelector = (selector) => selector === '[data-suite-name]' ? match : null;
    installDom(body);
    const { mutationCallbacks } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    globalThis.setTimeout = () => 1;
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-elsewhere', null, false, null, true);
        assert.equal(done.focusCalls, 1);
        other.focus();
        match = late;
        mutationCallbacks[0]();
        assert.equal(late.focusCalls, 0,
            'still-on-fallback: a user who moved off the first focusable keeps their field');
        assert.equal(globalThis.document.activeElement, other);
    }
    finally {
        deactivate('late-elsewhere');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});

test('Fáze 8b (02002345): InitialFocusTargetId wins — no late selector observer', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]', initialFocus: 'preferred' };
    const done = element(scope);
    const preferred = element(scope);
    preferred.id = 'preferred';
    const late = element(scope);
    scope.querySelectorAll = () => [done, preferred];
    scope.querySelector = () => { throw new Error('the selector must not run while InitialFocusTargetId wins'); };
    installDom(body);
    globalThis.document.getElementById = (id) => id === 'preferred' ? preferred : null;
    const { mutationCallbacks } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    globalThis.setTimeout = () => 1;
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-id-wins', null, false, null, true);
        assert.equal(preferred.focusCalls, 1, 'InitialFocusTargetId wins at activate');
        assert.equal(mutationCallbacks.length, 0,
            'no late selector observer while an explicit target claimed the choice');
        assert.equal(late.focusCalls, 0);
    }
    finally {
        deactivate('late-id-wins');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
        delete globalThis.document.getElementById;
    }
});

test('Fáze 8b (02002345): no late selector wait while Busy', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    scope.setAttribute('aria-busy', 'true');
    const done = element(scope);
    const late = element(scope);
    let match = null;
    scope.querySelectorAll = () => match ? [done, late] : [done];
    scope.querySelector = (selector) => selector === '[data-suite-name]' ? match : null;
    installDom(body);
    const { mutationCallbacks } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    globalThis.setTimeout = () => 1;
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-busy', null, false, null, true);
        parkBusyFocus(scope);
        match = late;
        if (mutationCallbacks[0]) mutationCallbacks[0]();
        assert.equal(late.focusCalls, 0,
            'no late wait while Busy (aria-busy=true) — park / first-focusable must not be stolen');
    }
    finally {
        deactivate('late-busy');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});

test('Fáze 8b (02002345): tryMove keeps waiting when focus() does not move activeElement', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    const done = element(scope);
    const late = element(scope);
    late.focus = () => { late.focusCalls++; };
    let match = null;
    scope.querySelectorAll = () => match ? [done, late] : [done];
    scope.querySelector = (selector) => selector === '[data-suite-name]' ? match : null;
    installDom(body);
    const { mutationCallbacks, disconnectCalls } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    globalThis.setTimeout = () => 1;
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-noop-focus', null, false, null, true);
        match = late;
        mutationCallbacks[0]();
        assert.equal(late.focusCalls, 1, 'tryMove still calls focus() on the match');
        assert.equal(globalThis.document.activeElement, done,
            'a no-op focus() leaves the fallback as activeElement');
        assert.equal(disconnectCalls.length, 0,
            'stop only after document.activeElement === match — keep observing');
        late.focus = function () {
            late.focusCalls++;
            if (globalThis.document) globalThis.document.activeElement = late;
        };
        mutationCallbacks[0]();
        assert.equal(late.focusCalls, 2);
        assert.equal(globalThis.document.activeElement, late);
        assert.ok(disconnectCalls.length >= 1, 'observer stops once focus actually lands');
    }
    finally {
        deactivate('late-noop-focus');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});

test('Fáze 8b (02002345): tryMove re-evaluates fallback after the match is found', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    const done = element(scope);
    const other = element(scope);
    const late = element(scope);
    let match = null;
    scope.querySelectorAll = () => match ? [done, other, late] : [done, other];
    scope.querySelector = (selector) => {
        if (selector === '[data-suite-name]') {
            other.focus();
            return match;
        }
        return null;
    };
    installDom(body);
    const { mutationCallbacks } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    globalThis.setTimeout = () => 1;
    globalThis.clearTimeout = () => {};
    try {
        activate(scope, 'late-recheck-fallback', null, false, null, true);
        match = late;
        mutationCallbacks[0]();
        assert.equal(late.focusCalls, 0,
            'tryMove must not steal focus that left the fallback between querySelector and focus()');
        assert.equal(globalThis.document.activeElement, other);
    }
    finally {
        deactivate('late-recheck-fallback');
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});

test('Fáze 8b (02002345): late-wait cleanup is idempotent', () => {
    const body = element();
    const scope = element(body);
    scope.dataset = { initialFocusSelector: '[data-suite-name]' };
    const done = element(scope);
    scope.querySelectorAll = () => [done];
    scope.querySelector = () => null;
    installDom(body);
    const { disconnectCalls } = installFakeMutationObserver();
    globalThis.requestAnimationFrame = (cb) => 1;
    const cleared = [];
    globalThis.setTimeout = () => 7;
    globalThis.clearTimeout = (id) => cleared.push(id);
    try {
        activate(scope, 'late-cleanup', null, false, null, true);
        deactivate('late-cleanup');
        deactivate('late-cleanup');
        __resetForTests();
        assert.ok(disconnectCalls.length >= 1, 'deactivate disconnects the late observer');
        assert.ok(cleared.length >= 1, 'deactivate clears the 1000 ms timer');
    }
    finally {
        delete globalThis.requestAnimationFrame;
        delete globalThis.setTimeout;
        delete globalThis.clearTimeout;
        delete globalThis.MutationObserver;
    }
});
