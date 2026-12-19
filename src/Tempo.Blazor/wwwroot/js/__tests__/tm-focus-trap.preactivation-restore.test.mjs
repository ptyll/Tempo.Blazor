// Plan 4a211c3f Fáze 1 red repro: deactivate(id) before activate() drops the noted
// opener (openers.delete + early return when traps.get(id) is missing) so a gated
// overlay closed during the promote RTT never restores focus.
// Unlock in Fáze 2 after BF-2.19.2-UPSTREAM-API. Tests 8 and 10 pin today's
// no-element / no-leak contract and stay green on HEAD. Skip (a)/(b)/(c) pin the
// approved 1c / 6 shape: bare deactivate(id) clears the mapped root without
// restore; deactivate(id, true) restores; document.documentElement is lost.
import test from 'node:test';
import assert from 'node:assert/strict';
import {
    activate, deactivate, ensureLoaded, noteReturnTarget, __resetForTests,
} from '../tm-focus-trap.js';

test.beforeEach(() => __resetForTests());

function focusable(el) {
    const original = el.closest.bind(el);
    el.closest = (selector) => (
        typeof selector === 'string' && selector.includes('button:not([disabled])')
            ? el
            : original(selector));
    return el;
}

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

function classList(initial = []) {
    const classes = new Set(initial);
    return {
        contains: name => classes.has(name),
        add: name => classes.add(name),
        remove: name => classes.delete(name),
    };
}

function installDom(body) {
    body.children = body.children ?? [];
    const documentListeners = new Map();
    const byId = new Map();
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
        getElementById(id) { return byId.get(id) ?? null; },
        querySelector() { return null; },
        _byId: byId,
    };
}

function registerId(el, id) {
    el.id = id;
    document._byId.set(id, el);
}

function handler() {
    const calls = [];
    return { calls, invokeMethodAsync(name) { calls.push(name); return Promise.resolve(); } };
}

function escapeEvent() {
    const e = {
        key: 'Escape',
        defaultPrevented: false,
        preventDefault() { e.defaultPrevented = true; },
    };
    return e;
}

function notedSurface() {
    const body = element();
    body.focus = () => { body.focusCalls = (body.focusCalls ?? 0) + 1; };
    const opener = focusable(element(body));
    opener.focus = () => { opener.focusCalls++; document.activeElement = opener; };
    const root = element(body);
    const field = element(root);
    field.focus = () => { field.focusCalls++; document.activeElement = field; };
    installDom(body);
    document.activeElement = opener;
    return { body, opener, root, field };
}

const skipUntilPhase2 = test;

// (1) note → focus inside → deactivate(id, element) before activate restores the opener.
skipUntilPhase2('pre-activation: focus on an input inside the root restores the noted opener', () => {
    const { opener, root, field } = notedSurface();
    noteReturnTarget('scope');
    document.activeElement = field;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 1,
        'a close that beat activate() must still restore the opener noted at mount');
    assert.equal(document.activeElement, opener);
    assert.equal(field.focusCalls, 0);
});

// (2) pending Escape then deactivate restores the opener and drops the listener.
skipUntilPhase2('pre-activation: pending Escape close restores the opener and drops the listener', () => {
    const { opener, root, field } = notedSurface();
    const pending = handler();
    noteReturnTarget('scope', pending);
    document.activeElement = field;
    document.dispatch('keydown', escapeEvent());
    assert.deepEqual(pending.calls, ['HandleFocusTrapEscapeAsync'],
        'Escape in the promote window still reaches C#');

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 1, 'the pending-Escape close restores the opener');
    document.dispatch('keydown', escapeEvent());
    assert.deepEqual(pending.calls, ['HandleFocusTrapEscapeAsync'],
        'deactivate must drop the pending listener so a later Escape cannot double-fire');
});

// (3) programmatic / button close (no pending Escape) restores the opener.
skipUntilPhase2('pre-activation: a programmatic close without pending Escape restores the opener', () => {
    const { opener, root, field } = notedSurface();
    noteReturnTarget('scope'); // CloseOnEscape=false — no handler
    document.activeElement = field;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 1,
        '× / overlay click / Show=false must restore even when Escape was never armed');
    assert.equal(document.activeElement, opener);
});

// (4a) RestoreFocus=false leaves focus untouched (no opener restore).
skipUntilPhase2('pre-activation: data-restore-focus=false does not restore the opener', () => {
    const { opener, root, field } = notedSurface();
    root.dataset = { restoreFocus: 'false' };
    noteReturnTarget('scope');
    document.activeElement = field;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 0, 'RestoreFocus=false vetoes the opener restore before activate too');
});

// (4b) RestoreFocus=false + remaining modal: layered hand-off (chosen 4a).
skipUntilPhase2('pre-activation: RestoreFocus=false hands focus to the remaining modal trap', () => {
    const { body, opener, root, field } = notedSurface();
    const outer = element(body);
    const outerField = element(outer);
    outerField.focus = () => { outerField.focusCalls++; document.activeElement = outerField; };
    root.dataset = { restoreFocus: 'false' };

    document.activeElement = outerField;
    activate(outer, 'outer', null, false, null, true);
    outer.dispatch('focusin', { target: outerField });

    document.activeElement = opener;
    noteReturnTarget('inner');
    document.activeElement = field;
    field.isConnected = false;
    document.activeElement = body;

    deactivate('inner', root);

    assert.equal(outerField.focusCalls, 1,
        'a nested RestoreFocus=false close that beat activate still hands focus to the remaining modal');
    assert.equal(opener.focusCalls, 0);
});

// (5) RestoreFocusTargetId IDREFS: first live id wins; inside / disabled / disconnected skipped.
skipUntilPhase2('pre-activation: RestoreFocusTargetId first live id wins over the opener', () => {
    const { body, opener, root, field } = notedSurface();
    const inside = element(root);
    inside.focus = () => { inside.focusCalls++; document.activeElement = inside; };
    const disabled = element(body);
    disabled.focus = () => { disabled.focusCalls++; document.activeElement = disabled; };
    disabled.toggleAttribute('disabled', true);
    const gone = element(body);
    gone.isConnected = false;
    gone.focus = () => { gone.focusCalls++; document.activeElement = gone; };
    const live = element(body);
    live.focus = () => { live.focusCalls++; document.activeElement = live; };
    registerId(inside, 'inside-id');
    registerId(disabled, 'disabled-id');
    registerId(gone, 'gone-id');
    registerId(live, 'live-id');
    root.dataset = { restoreTarget: 'inside-id disabled-id gone-id live-id' };

    noteReturnTarget('scope');
    document.activeElement = field;
    deactivate('scope', root);

    assert.equal(inside.focusCalls, 0, 'a target inside the closing root is skipped');
    assert.equal(disabled.focusCalls, 0, 'a disabled target is skipped');
    assert.equal(gone.focusCalls, 0, 'a disconnected target is skipped');
    assert.equal(live.focusCalls, 1, 'the first live IDREF wins over the opener');
    assert.equal(opener.focusCalls, 0);
    assert.equal(document.activeElement, live);
});

// (6) late target inside the bounded settle window (chosen 3a: scheduleLateRestore).
skipUntilPhase2('pre-activation: a RestoreFocusTargetId that appears after unmount beats the opener', async () => {
    const { opener, root, field } = notedSurface();
    root.dataset = { restoreTarget: 'late-row' };
    noteReturnTarget('scope');
    document.activeElement = field;

    const frames = [];
    globalThis.requestAnimationFrame = (fn) => { frames.push(fn); return frames.length; };
    try {
        document.getElementById = () => null;
        const late = deactivate('scope', root);
        assert.ok(late && typeof late.then === 'function',
            'deactivate returns the settle promise so OnDeactivated can wait');
        assert.equal(opener.focusCalls, 0, 'the opener waits while the named target is pending');

        await Promise.resolve();
        const row = element(document.body);
        row.focus = () => { row.focusCalls++; document.activeElement = row; };
        document.getElementById = (id) => (id === 'late-row' ? row : null);
        assert.equal(frames.length, 1, 'the settle window scheduled exactly one frame');
        frames.shift()();

        assert.equal(row.focusCalls, 1, 'the late-resolved target wins over the opener');
        assert.equal(opener.focusCalls, 0);
        await late;
    } finally {
        delete globalThis.requestAnimationFrame;
    }
});

// (7) a live focus outside the root is never stolen.
skipUntilPhase2('pre-activation: a live focus outside the root is never stolen', () => {
    const { body, opener, root, field } = notedSurface();
    const live = element(body);
    live.focus = () => { live.focusCalls++; document.activeElement = live; };
    noteReturnTarget('scope');
    document.activeElement = field;
    document.activeElement = live;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 0, 'an app-placed live focus outside is not yanked to the opener');
    assert.equal(live.focusCalls, 0, 'deactivate must not re-focus the live element either');
    assert.equal(document.activeElement, live);
});

// (8) GREEN pin: deactivate(id) without an element stays a no-restore cleanup
// (NoteReturnTargetAsync racing close, tm-focus-trap.test.mjs:951).
test('pre-activation: deactivate(id) without an element still restores nothing', () => {
    const { opener, field } = notedSurface();
    noteReturnTarget('scope');
    document.activeElement = field;

    deactivate('scope');

    assert.equal(opener.focusCalls, 0,
        'the racing cleanup from NoteReturnTargetAsync must not restore — it has no root');
    assert.equal(document.activeElement, field);
});

// (9) opener inside the root / disconnected is not restored; body is not forced
// while the inside field is still connected (lost, but restorable(opener) is false).
skipUntilPhase2('pre-activation: an opener inside the root is not restored and body is not forced', () => {
    const { body, root, field } = notedSurface();
    const insideOpener = element(root);
    insideOpener.focus = () => { insideOpener.focusCalls++; document.activeElement = insideOpener; };
    document.activeElement = insideOpener;
    noteReturnTarget('scope');
    document.activeElement = field;

    deactivate('scope', root);

    assert.equal(insideOpener.focusCalls, 0, 'an opener that lives inside the surface is not a restore target');
    assert.equal(body.focusCalls ?? 0, 0,
        'pre-activation restore must not force <body> when the opener is unrestorable');
});

// (10) GREEN pin: a cancelled open must not leak its note into the next open of the same id.
test('pre-activation: a cancelled open does not leak its opener into the next open of the same id', () => {
    const { body, opener, root, field } = notedSurface();
    const stale = opener;
    noteReturnTarget('scope');
    deactivate('scope');

    const fresh = element(body);
    fresh.focus = () => { fresh.focusCalls++; document.activeElement = fresh; };
    document.activeElement = fresh;
    noteReturnTarget('scope');
    document.activeElement = field;
    activate(root, 'scope', null, false, null, true);
    deactivate('scope');

    assert.equal(stale.focusCalls, 0, 'the cancelled open must not leave a note behind');
    assert.equal(fresh.focusCalls, 1, 'the next open restores ITS OWN opener');
});

// (a) 1c: map entry present + bare deactivate(id) never restores and clears the entry
// (FocusTrap.cs ~:98 racing cleanup). Unlock in Fáze 2.
skipUntilPhase2('pre-activation: bare deactivate(id) does not restore and clears the noted root', () => {
    const { opener, root, field } = notedSurface();
    noteReturnTarget('scope', null, root);
    document.activeElement = field;

    deactivate('scope');

    assert.equal(opener.focusCalls, 0,
        'bare deactivate(id) is racing cleanup — restore intent is not present');
    assert.equal(document.activeElement, field);

    deactivate('scope', true);

    assert.equal(opener.focusCalls, 0,
        'the map entry is cleared wherever openers.delete(id) runs, so deactivate(id, true) cannot restore');
    assert.equal(document.activeElement, field);
});

// (b) 1c: deactivate(id, true) with a noted root restores ("use mapped root").
skipUntilPhase2('pre-activation: deactivate(id, true) restores from the noted root', () => {
    const { opener, root, field } = notedSurface();
    noteReturnTarget('scope', null, root);
    document.activeElement = field;

    deactivate('scope', true);

    assert.equal(opener.focusCalls, 1,
        'true means use the mapped root so a late-import callback whose _element is gone can still restore');
    assert.equal(document.activeElement, opener);
});

// (c) document.documentElement counts as lost — pre-activation and the active trap path.
skipUntilPhase2('pre-activation: focus on document.documentElement counts as lost and is restored', () => {
    const { opener, root, field } = notedSurface();
    const html = document.documentElement;
    html.isConnected = true;
    noteReturnTarget('scope', null, root);
    document.activeElement = field;
    document.activeElement = html;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 1,
        'isFocusLost treats document.documentElement like body — pre-activation restore must run');
    assert.equal(document.activeElement, opener);
});

// WASM: the mount note can land after autofocus (poisoned opener) and Escape
// clears lastPointerDown. Focus-history still names the trigger.
skipUntilPhase2('pre-activation: a poisoned note is rescued by focus-history outside the root', () => {
    const { opener, root, field } = notedSurface();
    ensureLoaded();
    document.activeElement = opener;
    document.dispatch('focusin', { target: opener });
    document.activeElement = field;
    noteReturnTarget('scope', null, root);
    document.dispatch('keydown', { key: 'Escape' });

    deactivate('scope', true);

    assert.equal(opener.focusCalls, 1,
        'a note that named the autofocused field must still restore the outside history opener');
    assert.equal(document.activeElement, opener);
});

// Without a mount note, history/pointer must not yank focus — the vote is
// the WASM poisoned-note rescue, gated on openers.has.
skipUntilPhase2('pre-activation: without a note, deactivate(id, root) with focus lost does not restore', () => {
    const { opener, root, field, body } = notedSurface();
    ensureLoaded();
    document.activeElement = opener;
    document.dispatch('focusin', { target: opener });
    document.activeElement = field;
    document.activeElement = body;

    deactivate('scope', root);

    assert.equal(opener.focusCalls, 0,
        'history/pointer must not restore when no mount note existed');
    assert.equal(document.activeElement, body);
});

skipUntilPhase2('activated: focus on document.documentElement counts as lost and is restored', () => {
    const { opener, root, field } = notedSurface();
    const html = document.documentElement;
    html.isConnected = true;
    document.activeElement = opener;
    activate(root, 'scope', null, false, null, true);
    document.activeElement = field;
    document.activeElement = html;

    deactivate('scope');

    assert.equal(opener.focusCalls, 1,
        'isFocusLost is shared with restoreFocus — an active trap must restore when focus sits on <html>');
    assert.equal(document.activeElement, opener);
});
