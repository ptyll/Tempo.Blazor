// Lifecycle tests for overlay.js — DOM-adjacent paths (open/close/dismiss) exercised with hand
// stubs instead of jsdom (per the phase spec: no new test dependency). In Node, HTMLElement is
// undefined so the module's supportsPopover constant is false — showPanel/hidePanel then never
// touch .matches()/showPopover(), which the stubs deliberately do not implement.
import test from 'node:test';
import assert from 'node:assert/strict';
import { open, close, dismiss, update } from '../overlay.js';

function stubWindow() {
    return { innerWidth: 1280, innerHeight: 800, addEventListener() {}, removeEventListener() {} };
}
function stubDocument({ activeElement = null } = {}) {
    const body = { isConnected: true };
    const documentElement = { isConnected: true };
    return {
        addEventListener() {}, removeEventListener() {},
        activeElement, body, documentElement,
    };
}
function stubPanel() {
    return {
        isConnected: true, offsetWidth: 100, offsetHeight: 40, style: {},
        classList: { add() {}, remove() {} }, setAttribute() {}, removeAttribute() {},
    };
}
function stubAnchor() {
    return {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 0, left: 0, right: 100, bottom: 20, width: 100, height: 20 }),
    };
}

function installDomStubs({ captureKeydown = null, activeElement = null } = {}) {
    globalThis.window = stubWindow();
    if (captureKeydown) {
        globalThis.window.addEventListener = (type, fn) => {
            if (type === 'keydown') {
                captureKeydown(fn);
            }
        };
    }
    globalThis.document = stubDocument({ activeElement });
    // Node has no CSSOM; open() reads the stylesheet max-height once per entry (N318), so every
    // test needs a computed-style stub. Default = "no stylesheet cap" (parseFloat('none') is NaN,
    // which the cap math treats as room-only). Tests that need a real cap override this AFTER
    // calling installDomStubs.
    globalThis.getComputedStyle = () => ({ maxHeight: 'none' });
    // maybeRestoreAnchorFocus checks `target instanceof Element` — Node has no DOM globals, so
    // give it a shape the plain stub objects below never satisfy.
    globalThis.Element = class Element {};
    const observed = [];
    const unobserved = [];
    globalThis.ResizeObserver = class {
        observe(el) { observed.push(el); }
        unobserve(el) { unobserved.push(el); }
    };
    return { observed, unobserved };
}

test('reopening an orphaned tracked entry re-observes the new panel and moves it to the end of the stacking order', () => {
    const { observed, unobserved } = installDomStubs();

    const key = 'n164-test-key';
    const panelA = stubPanel();
    open(key, panelA, stubAnchor(), {}, {});
    assert.deepEqual(observed, [panelA]);

    const panelB = stubPanel();
    open(key, panelB, stubAnchor(), {}, {});

    assert.deepEqual(unobserved, [panelA], 'the stale panel must stop being observed');
    assert.deepEqual(observed, [panelA, panelB], 'the new panel must start being observed');

    close(key);
});

test('a reopened entry counts as topmost for Escape — Map reinsertion, not just mutation', async () => {
    let onKeyDown;
    installDomStubs({ captureKeydown: fn => { onKeyDown = fn; } });

    const dismissed = [];
    const mkRef = tag => ({
        invokeMethodAsync: async () => { dismissed.push(tag); return true; },
    });

    const keyA = 'n164-order-a';
    const keyB = 'n164-order-b';
    open(keyA, stubPanel(), stubAnchor(), mkRef('a'), {});
    open(keyB, stubPanel(), stubAnchor(), mkRef('b'), {});
    // Reopen A — as if Blazor had deleted and re-rendered its panel. Without the tracked
    // reinsert the map keeps A in its ORIGINAL slot and Escape peels B instead.
    open(keyA, stubPanel(), stubAnchor(), mkRef('a'), {});

    onKeyDown({ key: 'Escape', preventDefault() {}, stopImmediatePropagation() {} });
    await new Promise(r => setTimeout(r, 0));

    assert.deepEqual(dismissed, ['a'],
        'the most recently (re)opened panel is topmost and must take the Escape');

    close(keyA);
    close(keyB);
});

test('a vetoed dismissal (dotNetRef resolves false) resets entry.dismissed so the next Escape can dismiss it', async () => {
    installDomStubs();
    const entry = {
        key: 'n167-test-key',
        panel: stubPanel(),
        dotNetRef: { invokeMethodAsync: async () => false },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.equal(entry.dismissed, true, 'dismissed is set synchronously while the callback runs');
    await new Promise(r => setTimeout(r, 0));
    assert.equal(entry.dismissed, false, 'a veto must re-arm the entry for the next Escape');
});

test('escape dismiss does NOT steal focus from an element outside the panel (passive anchor)', async () => {
    // TmEntityPicker/TmQueryInput: the anchor is a tabindex="-1" WRAPPER and the focused
    // element is the input INSIDE it — Escape while typing means "close the popup", not
    // "leave the field" (20B carry-forward). Unconditional anchorEl.focus() yanked focus
    // onto the passive div.
    const focusCalls = [];
    const input = { isConnected: true };
    installDomStubs({ activeElement: input });
    const anchor = {
        isConnected: true,
        focus: () => focusCalls.push('anchor'),
    };
    const entry = {
        key: 'cf-passive-anchor',
        panel: { ...stubPanel(), contains: () => false },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => true },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.deepEqual(focusCalls, [],
        'focus was inside the anchor (typing), nowhere near the doomed panel — it must stay put');
    await new Promise(r => setTimeout(r, 0));
});

test('escape dismiss restores focus to the anchor when focus sat INSIDE the panel', async () => {
    // The panel node is about to be destroyed by the .NET re-render — focus inside it would
    // drop to <body>. That is the case the anchor restore exists for.
    const focusCalls = [];
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    const anchor = {
        isConnected: true,
        focus: () => focusCalls.push('anchor'),
    };
    const entry = {
        key: 'cf-focus-inside-panel',
        panel: { ...stubPanel(), contains: el => el === insidePanel },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => true },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.deepEqual(focusCalls, ['anchor'],
        'focus inside the doomed panel must land on the anchor, not die on <body>');
    await new Promise(r => setTimeout(r, 0));
});

test('escape dismiss restores the anchor when hidePopover already detached the focused node', async () => {
    // hidePopover() runs before dismiss() and moves document.activeElement onto a detached node,
    // so reading it again at restore time would see nothing and drop the focus.
    const focusCalls = [];
    const detached = { isConnected: false };
    installDomStubs({ activeElement: detached });
    const anchor = {
        isConnected: true,
        focus: () => focusCalls.push('anchor'),
    };
    const entry = {
        key: 'cf-focus-detached',
        panel: { ...stubPanel(), contains: () => false },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => true },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.deepEqual(focusCalls, ['anchor'],
        'a node hidePopover already detached still counts as focus that went nowhere');
    await new Promise(r => setTimeout(r, 0));
});

test('escape dismiss restores focus to the anchor when focus is on <body>', async () => {
    const focusCalls = [];
    installDomStubs();
    globalThis.document.activeElement = globalThis.document.body;
    const anchor = {
        isConnected: true,
        focus: () => focusCalls.push('anchor'),
    };
    const entry = {
        key: 'cf-focus-body',
        panel: { ...stubPanel(), contains: () => false },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => true },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.deepEqual(focusCalls, ['anchor'],
        'focus on <body> means it went nowhere — the anchor takes it (N168 contract)');
    await new Promise(r => setTimeout(r, 0));
});

test('escape on a focus trap defers the anchor restore until the panel hides', async () => {
    const focusCalls = [];
    let onKeyDown;
    const insidePanel = { isConnected: true };
    installDomStubs({
        activeElement: insidePanel,
        captureKeydown: fn => { onKeyDown = fn; },
    });
    const anchor = {
        ...stubAnchor(),
        focus: () => focusCalls.push('anchor'),
    };
    const panel = { ...stubPanel(), contains: el => el === insidePanel };
    open('trap-defer', panel, anchor, { invokeMethodAsync: async () => true }, { trapFocus: true });

    onKeyDown({ key: 'Escape', preventDefault() {}, stopImmediatePropagation() {} });
    assert.deepEqual(focusCalls, [],
        'the trap keeps the page inert, so the anchor cannot take focus until the panel hides');

    close('trap-defer');
    assert.deepEqual(focusCalls, ['anchor'],
        'hiding the trap panel is what restores the anchor');
    await new Promise(r => setTimeout(r, 0));
});

test('a vetoed trap dismissal keeps the deferred anchor restore armed (a REAL veto keeps the panel open)', async () => {
    // With NotifyDismissedAsync answering `_disposed || !IsVisible`, accepted=false means exactly
    // one thing: the consumer really keeps the panel open (a controlled veto). The deferred
    // restore stays armed — it can only fire on a later close, under hidePanel's focusWentNowhere
    // guard (see the next test) — and a dismissal through a DIFFERENT reason clears it outright
    // (see the outside-click test below).
    const focusCalls = [];
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    const anchor = { ...stubAnchor(), focus: () => focusCalls.push('anchor') };
    const entry = {
        key: 'trap-veto',
        panel: { ...stubPanel(), contains: el => el === insidePanel },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => false },
        options: { closeOnEscape: true, trapFocus: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    assert.equal(entry.restoreAnchorOnClose, anchor, 'the restore is armed while the callback runs');
    await new Promise(r => setTimeout(r, 0));
    assert.equal(entry.restoreAnchorOnClose, anchor,
        'a veto keeps the deferred restore armed; only hidePanel\u2019s focusWentNowhere guard may drop it');
    assert.equal(entry.dismissed, false, 'a veto still re-arms the entry for the next Escape');
    assert.deepEqual(focusCalls, [], 'the veto itself restores nothing — the trap still holds the page inert');
});

test('a vetoed Escape followed by an outside dismissal restores NOTHING — the pointer path owns that dismissal', async () => {
    // O1: a dismissal by another reason after a vetoed Escape must clear the still-armed anchor
    // restore. The user has now aimed at a concrete target; the deferred "focus went nowhere"
    // contract belongs to the keyboard path alone, so the outside dismissal may not pull focus
    // back to the anchor.
    const focusCalls = [];
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    const anchor = { ...stubAnchor(), focus: () => focusCalls.push('anchor') };
    const entry = {
        key: 'veto-then-outside',
        panel: { ...stubPanel(), contains: el => el === insidePanel },
        anchor,
        dotNetRef: { invokeMethodAsync: async () => false },
        options: { closeOnEscape: true, trapFocus: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'escape'), true);
    await new Promise(r => setTimeout(r, 0)); // the veto resolves; the restore stays armed
    assert.equal(entry.dismissed, false, 'precondition: the veto re-armed the entry');
    assert.equal(entry.restoreAnchorOnClose, anchor, 'precondition: the restore the Escape armed is still there');

    dismiss(entry, 'outside'); // the user clicks somewhere concrete instead
    assert.equal(entry.restoreAnchorOnClose, null,
        'the outside dismissal must drop the restore the vetoed Escape had armed');
    assert.equal(entry.dismissed, true, 'the outside dismissal runs (the entry was re-armed)');
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(focusCalls, [], 'no path may restore the anchor after the user clicked outside');
});

test('a kept restore still no-ops when the user focused a real target before the close', async () => {
    // The guard half of the contract above: vetoed Escape keeps restoreAnchorOnClose armed, but a
    // close that happens after the user focused something real must not yank that focus back.
    const focusCalls = [];
    let onKeyDown;
    const insidePanel = { isConnected: true };
    const realTarget = { isConnected: true };
    installDomStubs({
        activeElement: insidePanel,
        captureKeydown: fn => { onKeyDown = fn; },
    });
    const anchor = { ...stubAnchor(), focus: () => focusCalls.push('anchor') };
    const panel = { ...stubPanel(), contains: el => el === insidePanel };
    open('veto-guard', panel, anchor, { invokeMethodAsync: async () => false }, { trapFocus: true });

    onKeyDown({ key: 'Escape', preventDefault() {}, stopImmediatePropagation() {} });
    await new Promise(r => setTimeout(r, 0)); // the veto resolves; the restore stays armed

    globalThis.document.activeElement = realTarget; // the user engaged something else meanwhile
    close('veto-guard');
    assert.deepEqual(focusCalls, [],
        'hidePanel restores only when focus went nowhere — a real target keeps it');
    await new Promise(r => setTimeout(r, 0));
});

test('an accepted dismissal (dotNetRef resolves true) keeps entry.dismissed', async () => {
    installDomStubs();
    const entry = {
        key: 'n167-accept-key',
        panel: stubPanel(),
        dotNetRef: { invokeMethodAsync: async () => true },
        options: { closeOnEscape: true },
        dismissed: false,
    };

    assert.equal(dismiss(entry, 'outside'), true);
    await new Promise(r => setTimeout(r, 0));
    assert.equal(entry.dismissed, true,
        'an accepted dismissal stays dismissed — the entry is on its way to close()');
});

test('constrainHeight cap grows back when the room grows (N318)', () => {
    installDomStubs();
    const panel = stubPanel(); // offsetHeight 40 — fits on the bottom side in both passes, no flip
    // Stylesheet cap 320px, resolved like the real CSSOM: an inline max-height overrides the
    // stylesheet value. That read-back of our own previous inline cap is the N318 defect — the
    // entry must remember the STYLESHEET cap instead.
    globalThis.getComputedStyle = el =>
        el === panel ? { maxHeight: panel.style.maxHeight || '320px' } : { maxHeight: 'none' };

    // Anchor near the viewport bottom: room below = 800 − 688 − 4 − 8 = 100px.
    const lowAnchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 648, left: 100, right: 220, bottom: 688, width: 120, height: 40 }),
    };
    open('n318-grow', panel, lowAnchor, {}, { constrainHeight: true });
    assert.equal(panel.style.maxHeight, '100px', 'first pass caps to the available room');

    // The anchor scrolled back up: room below is now 800 − 388 − 4 − 8 = 400px, so the panel may
    // grow to the stylesheet cap 320px. Reading getComputedStyle HERE returns 100px (our own
    // inline override) and the buggy code keeps the cap at 100px forever.
    const highAnchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 348, left: 100, right: 220, bottom: 388, width: 120, height: 40 }),
    };
    update('n318-grow', highAnchor, { constrainHeight: true });
    assert.equal(panel.style.maxHeight, '320px',
        'cap must regrow to the stylesheet ceiling once the room returns');

    close('n318-grow');
});

/**
 * A capped scrolling panel the way a browser reports it: the content is `content` px tall plus `chrome` px of border, the inline max-height
 * caps the box, and clearing the cap while the panel is scrolled clamps scrollTop to 0 (the layout read that follows sees the full height).
 */
function cappedPanel({ content = 600, chrome = 2 } = {}) {
    const panel = stubPanel();
    const log = { capsSeenByMeasure: [], scrollTopWrites: 0 };
    let scrollTop = 0;
    const box = () => {
        const cap = parseFloat(panel.style.maxHeight);
        return Number.isNaN(cap) ? content + chrome : Math.min(content + chrome, cap);
    };
    const read = (fn) => { log.capsSeenByMeasure.push(panel.style.maxHeight ?? ''); if (!panel.style.maxHeight) scrollTop = 0; return fn(); };
    Object.defineProperty(panel, 'offsetHeight', { get: () => read(box) });
    Object.defineProperty(panel, 'clientHeight', { get: () => read(() => box() - chrome) });
    Object.defineProperty(panel, 'scrollHeight', { get: () => read(() => content) });
    Object.defineProperty(panel, 'scrollTop', {
        get: () => scrollTop,
        set: (value) => { log.scrollTopWrites++; scrollTop = value; },
    });
    panel.scroll = (value) => { scrollTop = value; };
    return { panel, log };
}

test('a placement pass measures a capped panel WITHOUT clearing its cap: scrollTop is neither clamped nor written (N318)', () => {
    installDomStubs();
    const { panel, log } = cappedPanel();
    globalThis.getComputedStyle = el => (el === panel ? { maxHeight: '400px' } : { maxHeight: 'none' });
    const anchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 300, left: 100, right: 220, bottom: 340, width: 120, height: 40 }),
    };
    open('n318-measure', panel, anchor, {}, { constrainHeight: true });
    assert.equal(panel.style.maxHeight, '400px', 'the first pass caps the tall panel to the stylesheet ceiling');

    panel.scroll(201); // the reader scrolled the capped panel; the scroll event schedules the next pass
    log.capsSeenByMeasure.length = 0;
    log.scrollTopWrites = 0;
    update('n318-measure', anchor, { constrainHeight: true });

    assert.ok(log.capsSeenByMeasure.length > 0, 'the pass measured the box');
    assert.ok(log.capsSeenByMeasure.every(cap => cap === '400px'), `the cap stayed set during every measurement: ${log.capsSeenByMeasure}`);
    assert.equal(panel.scrollTop, 201, 'the pass must not snap the panel back to the top');
    assert.equal(log.scrollTopWrites, 0, 'the scrollTop setter is never called by a placement pass');
    assert.equal(panel.style.maxHeight, '400px');

    close('n318-measure');
});

test('the natural height of a capped panel is its content, limited by the stylesheet cap - the cap regrows with the room (N318)', () => {
    installDomStubs();
    const { panel } = cappedPanel({ content: 600 });
    globalThis.getComputedStyle = el => (el === panel ? { maxHeight: '500px' } : { maxHeight: 'none' });

    // Room below = 800 - 420 - 12 = 368 on BOTH sides of this anchor: the panel stays below, capped to 368.
    const tight = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 380, left: 100, right: 220, bottom: 420, width: 120, height: 40 }),
    };
    open('n318-regrow', panel, tight, {}, { constrainHeight: true });
    assert.equal(panel.style.maxHeight, '368px');

    // The anchor moved up: 648px below. The cap must grow back to the stylesheet ceiling although the box was only 368px tall.
    const roomy = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 100, left: 100, right: 220, bottom: 140, width: 120, height: 40 }),
    };
    update('n318-regrow', roomy, { constrainHeight: true });
    assert.equal(panel.style.maxHeight, '500px', 'cap regrows to the stylesheet ceiling');

    close('n318-regrow');
});

test('a fresh open starts at the top of a reused panel', () => {
    installDomStubs();
    const { panel } = cappedPanel();
    globalThis.getComputedStyle = el => (el === panel ? { maxHeight: '400px' } : { maxHeight: 'none' });
    const anchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 300, left: 100, right: 220, bottom: 340, width: 120, height: 40 }),
    };
    open('fresh-open', panel, anchor, {}, { constrainHeight: true });
    panel.scroll(150);
    open('fresh-open', panel, anchor, {}, { constrainHeight: true }); // reopen of the same entry
    assert.equal(panel.scrollTop, 0);

    close('fresh-open');
});


test('hiding a panel that holds focus dismisses it and restores anchor focus (N329)', async () => {
    const focusCalls = [];
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    const panel = { ...stubPanel(), contains: el => el === insidePanel };
    const dismissed = [];
    const anchor = {
        isConnected: true,
        focus: () => focusCalls.push('anchor'),
        // Fully above the viewport — anchorIntersectsViewport goes false on this pass.
        getBoundingClientRect: () => ({ top: -120, left: 0, right: 100, bottom: -100, width: 100, height: 20 }),
    };

    open('n329-focused', panel, anchor, {
        invokeMethodAsync: async (method, reason) => { dismissed.push(reason); return true; },
    }, {});

    assert.equal(panel.style.visibility, 'hidden', 'the doomed panel is still parked invisible');
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(dismissed, ['anchor-hidden'],
        'a hidden panel holding focus is dismissed through the same path as outside-dismiss');
    assert.deepEqual(focusCalls, ['anchor'],
        'focus returns to the anchor instead of dropping to <body>');

    close('n329-focused');
});

test('hiding a panel without focus only hides it (N329)', () => {
    installDomStubs({ activeElement: { isConnected: true } });
    const panel = { ...stubPanel(), contains: () => false };
    const dismissed = [];
    const anchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: -120, left: 0, right: 100, bottom: -100, width: 100, height: 20 }),
    };

    open('n329-unfocused', panel, anchor, {
        invokeMethodAsync: async (method, reason) => { dismissed.push(reason); return true; },
    }, {});

    assert.equal(panel.style.visibility, 'hidden');
    assert.deepEqual(dismissed, [],
        'no focus inside → the park-and-reappear behaviour is unchanged');
    close('n329-unfocused');
});

// ── First visibility after a parked open (the More menu opened mid-scroll) ──────────────────

// The stub anchors carry a real `contains`, so the m1 reporting gate (focus free OR on the
// anchor) has an anchor to reason about. `contains` answers for the anchor itself, which is
// exactly the "focus still parked on the trigger" case.
function anchorAt(top, bottom) {
    const anchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top, left: 0, right: 100, bottom, width: 100, height: 20 }),
    };
    anchor.contains = el => el === anchor;
    return anchor;
}
const OFF_SCREEN_ANCHOR = () => anchorAt(-120, -100);
const ON_SCREEN_ANCHOR = () => anchorAt(0, 20);

test('a panel parked at open reports its first visibility to .NET exactly once', () => {
    // Focus still sits on the anchor (the trigger that opened the menu): the m1 gate reports,
    // because re-running the pending initial focus takes it from the trigger into the panel —
    // the whole point of the first-visibility report.
    const anchor = OFF_SCREEN_ANCHOR();
    installDomStubs({ activeElement: anchor });
    const panel = { ...stubPanel(), contains: () => false };
    const reported = [];
    const dotNetRef = {
        invokeMethodAsync: async (method, openSeq) => { reported.push([method, openSeq]); return true; },
    };

    // The anchor scrolled out of view mid-gesture: the panel opens but is parked invisible —
    // the host's OnOpened focus move no-op'd against visibility:hidden.
    open('parked-first-visible', panel, anchor, dotNetRef, {});
    assert.equal(panel.style.visibility, 'hidden', 'the panel is parked while the anchor is off-screen');
    assert.deepEqual(reported, [], 'still hidden — nothing to report yet');

    // The scroll brings the SAME anchor element back into view (the rect moves, the node does
    // not — a real scroll never swaps the element) and the panel becomes visible; the host must
    // learn it so the pending initial focus can land for real.
    anchor.getBoundingClientRect = ON_SCREEN_ANCHOR().getBoundingClientRect;
    update('parked-first-visible', anchor, {});
    assert.equal(panel.style.visibility, '', 'the panel is visible again');
    assert.deepEqual(reported, [['NotifyPanelVisibleAsync', 1]],
        'the first real visibility is reported to the host with this open\'s sequence');

    // Scrolling out and back again must NOT re-report: a re-focus could yank focus the user
    // has already placed.
    anchor.getBoundingClientRect = OFF_SCREEN_ANCHOR().getBoundingClientRect;
    update('parked-first-visible', anchor, {});
    anchor.getBoundingClientRect = ON_SCREEN_ANCHOR().getBoundingClientRect;
    update('parked-first-visible', anchor, {});
    assert.deepEqual(reported, [['NotifyPanelVisibleAsync', 1]], 'once per open');

    close('parked-first-visible');
});

test('a panel that opened on-screen never reports a first visibility', () => {
    installDomStubs({ activeElement: { isConnected: true } });
    const panel = { ...stubPanel(), contains: () => false };
    const reported = [];

    open('visible-open', panel, ON_SCREEN_ANCHOR(), {
        invokeMethodAsync: async method => { reported.push(method); return true; },
    }, {});
    update('visible-open', ON_SCREEN_ANCHOR(), {});
    update('visible-open', ON_SCREEN_ANCHOR(), {});

    assert.equal(panel.style.visibility, '');
    assert.deepEqual(reported, [],
        'OnOpened already fired against a visible panel — no re-report, no re-focus');
    close('visible-open');
});

test('a fresh open re-arms the first-visibility report', () => {
    // Focus went nowhere between the opens (body): the m1 gate is the focusWentNowhere branch.
    installDomStubs();
    globalThis.document.activeElement = globalThis.document.body;
    const panel = { ...stubPanel(), contains: () => false };
    const reported = [];
    const dotNetRef = {
        invokeMethodAsync: async (method, openSeq) => { reported.push([method, openSeq]); return true; },
    };

    open('rearm-open', panel, OFF_SCREEN_ANCHOR(), dotNetRef, {});
    update('rearm-open', ON_SCREEN_ANCHOR(), {});
    close('rearm-open');
    assert.deepEqual(reported, [['NotifyPanelVisibleAsync', 1]]);

    // Reopen parked: the report must be armed again for the new open, not consumed by the last —
    // and the sequence must move on, so .NET can drop a stale report of the first open (m2).
    open('rearm-open', panel, OFF_SCREEN_ANCHOR(), dotNetRef, {});
    update('rearm-open', ON_SCREEN_ANCHOR(), {});
    assert.deepEqual(reported,
        [['NotifyPanelVisibleAsync', 1], ['NotifyPanelVisibleAsync', 2]],
        'the second open reports its own first visibility under its own sequence');
    close('rearm-open');
});

test('focus moved elsewhere while parked consumes the report without firing it (m1)', () => {
    // The user tabbed away while the panel sat parked invisible. When the anchor scrolls back
    // the panel becomes visible, but re-running the pending initial focus would YANK focus off
    // the element the user placed it on — so nothing is reported. The flag is still consumed:
    // this open never gets a second chance to re-focus.
    installDomStubs({ activeElement: { isConnected: true } }); // a live element outside anchor and panel
    const panel = { ...stubPanel(), contains: () => false };
    const reported = [];

    open('parked-focus-elsewhere', panel, OFF_SCREEN_ANCHOR(), {
        invokeMethodAsync: async (method, openSeq) => { reported.push([method, openSeq]); return true; },
    }, {});
    assert.equal(panel.style.visibility, 'hidden');

    update('parked-focus-elsewhere', ON_SCREEN_ANCHOR(), {});
    assert.equal(panel.style.visibility, '', 'the panel itself is visible again');
    assert.deepEqual(reported, [], 'a user-placed focus must not be yanked back');

    // And no later park/unpark cycle revives the report — once per open, consumed silently.
    update('parked-focus-elsewhere', OFF_SCREEN_ANCHOR(), {});
    update('parked-focus-elsewhere', ON_SCREEN_ANCHOR(), {});
    assert.deepEqual(reported, []);

    close('parked-focus-elsewhere');
});

test('a parked panel holding focus is dismissed, never reported visible', async () => {
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    const panel = { ...stubPanel(), contains: el => el === insidePanel };
    const reported = [];
    const dismissed = [];
    const anchor = OFF_SCREEN_ANCHOR();

    open('parked-focused', panel, anchor, {
        invokeMethodAsync: async (method, reason) => {
            if (reason !== undefined) dismissed.push(reason); else reported.push(method);
            return true;
        },
    }, {});

    assert.equal(panel.style.visibility, 'hidden');
    assert.deepEqual(reported, [],
        'a hidden panel holding focus closes through the anchor-hidden path instead');
    await new Promise(r => setTimeout(r, 0)); // dismiss() reports through a promise continuation
    assert.deepEqual(dismissed, ['anchor-hidden']);
    close('parked-focused');
});

test('matchAnchorWidth respects panel min-width when clamping (N324)', () => {
    installDomStubs();

    // TmMultiColumnComboBox contract: a 240px trigger under a panel with min-width 320px.
    // offsetWidth must therefore answer 320 once style.width is written to 240px.
    const panel = stubPanel();
    Object.defineProperty(panel, 'offsetWidth', {
        configurable: true,
        get() {
            const w = parseFloat(panel.style.width);
            return Number.isNaN(w) ? 320 : Math.max(320, w);
        },
    });
    const anchor = {
        isConnected: true,
        getBoundingClientRect: () => ({ top: 0, left: 1040, right: 1280, bottom: 20, width: 240, height: 20 }),
    };

    open('n324-min-width', panel, anchor, {}, { matchAnchorWidth: true, align: 'start' });

    // The inline width still honours the trigger…
    assert.equal(panel.style.width, '240px');
    // …but the shift clamp must have used the RENDERED 320px, so the right edge stays inside
    // the viewport margin. Under the bug the 240px math placed x at 1280-8-240=1032 and the
    // real panel overhung the edge by 72px.
    const x = parseFloat(panel.style.left);
    assert.ok(x + 320 <= 1280 - 8 + 0.5,
        `min-width-clamped panel must stay inside the viewport (left=${x})`);

    close('n324-min-width');
});

test('a degenerate viewport pass is a no-op — no park, no anchor-hidden dismiss (CF18-7)', async () => {
    // Chromium applies a 1×1 device-metrics emulation mid-way through a full-page
    // screenshot capture; the resulting resize pass used to see every anchor as
    // out-of-view and kill a focused panel via 'anchor-hidden'.
    const insidePanel = { isConnected: true };
    installDomStubs({ activeElement: insidePanel });
    globalThis.window.innerWidth = 1;
    globalThis.window.innerHeight = 1;

    const panel = { ...stubPanel(), contains: el => el === insidePanel };
    const dismissed = [];
    const anchor = {
        isConnected: true,
        // A zero-size virtual anchor mid-viewport (the mention-menu caret pin): inside any
        // real viewport, "outside" the emulated 1×1 one.
        getBoundingClientRect: () => ({ top: 430, left: 720, right: 720, bottom: 430, width: 0, height: 0 }),
    };

    open('degenerate-viewport', panel, anchor, {
        invokeMethodAsync: async (method, reason) => { dismissed.push(reason); return true; },
    }, {});

    assert.equal(panel.style.visibility, undefined,
        'a 1×1 emulation pass leaves visibility alone — no park');
    assert.equal(panel.style.top, undefined,
        'placement math at a meaningless viewport writes nothing');
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(dismissed, [],
        'a transient emulated viewport must not dismiss a focused panel');

    close('degenerate-viewport');
});

function closestFor(overlayHit, containerHit) {
    return {
        closest(sel) {
            if (sel === '.tm-modal-overlay') return overlayHit;
            if (sel === '.tm-modal-container') return containerHit;
            return null;
        },
    };
}

function installClickSuppressorDom() {
    installDomStubs();
    const doc = {};
    const win = {};
    const removed = [];
    const listen = (bucket, type, fn, opts) => {
        if (!bucket[type]) {
            bucket[type] = [];
        }
        bucket[type].push({ fn, opts });
    };
    const unlisten = (target, bucket, type, fn, opts) => {
        removed.push({ target, type, opts });
        if (!bucket[type]) {
            return;
        }
        bucket[type] = bucket[type].filter(l => l.fn !== fn);
    };
    globalThis.document.addEventListener = (type, fn, opts) => listen(doc, type, fn, opts);
    globalThis.document.removeEventListener = (type, fn, opts) => unlisten('document', doc, type, fn, opts);
    globalThis.window.addEventListener = (type, fn, opts) => listen(win, type, fn, opts);
    globalThis.window.removeEventListener = (type, fn, opts) => unlisten('window', win, type, fn, opts);
    return { doc, win, removed };
}

function openClickSuppressorFixture(key = 'n8-click-suppress') {
    const { doc, win, removed } = installClickSuppressorDom();
    const overlay = {};
    const dimmed = closestFor(overlay, null);
    const inside = closestFor(overlay, {});
    const outside = closestFor(null, null);
    const panel = { ...stubPanel(), contains() { return false; } };
    const anchor = stubAnchor();
    anchor.contains = () => false;
    const dismissed = [];
    const ref = {
        invokeMethodAsync: async (_method, reason) => {
            dismissed.push(reason);
            return true;
        },
    };
    open(key, panel, anchor, ref, {});
    const onPointerDown = doc.pointerdown?.[0]?.fn;
    assert.equal(typeof onPointerDown, 'function', 'open() must bind capture pointerdown');
    const clickCount = () => win.click?.length ?? 0;
    const fireClick = (target) => {
        let stopped = 0;
        let prevented = 0;
        const handlers = [...(win.click ?? [])];
        for (const { fn } of handlers) {
            fn({
                target,
                stopImmediatePropagation() { stopped++; },
                preventDefault() { prevented++; },
            });
        }
        return { stopped, prevented, handlers: handlers.length };
    };
    return {
        key, doc, win, removed, dimmed, inside, outside, panel, anchor, dismissed,
        onPointerDown, clickCount, fireClick, overlay, ref,
        primary(target, pointerId = 1) {
            return { target, button: 0, pointerId };
        },
    };
}

test('an outside pointerdown that dismisses a nested panel suppresses the following click on the dimmed overlay', async () => {
    // Dual-close RED: capture pointerdown dismisses the popup; the same gesture's bubbling
    // click then hits .tm-modal-overlay (TmModal CloseOnOverlayClick) and would close the
    // host too. suppressNextOverlayClick() must eat that one click on the dimmed overlay
    // and leave a click inside .tm-modal-container alone.
    const fx = openClickSuppressorFixture();
    fx.onPointerDown(fx.primary(fx.dimmed));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, ['outside']);
    assert.equal(fx.clickCount(), 1, 'dismissing outside must arm suppressNextOverlayClick');

    const eaten = fx.fireClick(fx.dimmed);
    assert.equal(eaten.stopped, 1, 'the dimmed-overlay click of the same gesture must be eaten');
    assert.equal(eaten.prevented, 1);

    close(fx.key);
    fx.dismissed.length = 0;
    open(fx.key, fx.panel, fx.anchor, fx.ref, {});
    fx.onPointerDown(fx.primary(fx.dimmed, 2));
    await new Promise(r => setTimeout(r, 0));
    assert.equal(fx.clickCount(), 1);

    const inside = fx.fireClick(fx.inside);
    assert.equal(inside.stopped, 0, 'a click inside .tm-modal-container must reach the host');

    close(fx.key);
});

test('pointerdown inside the panel or the anchor arms nothing', async () => {
    const fx = openClickSuppressorFixture('n8-inside-panel');
    fx.panel.contains = target => target === fx.panel;
    fx.onPointerDown(fx.primary(fx.panel));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, []);
    assert.equal(fx.clickCount(), 0, 'a pointerdown inside the panel must not arm the suppressor');

    fx.panel.contains = () => false;
    fx.anchor.contains = target => target === fx.anchor;
    fx.onPointerDown(fx.primary(fx.anchor));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, []);
    assert.equal(fx.clickCount(), 0, 'a pointerdown on the anchor must not arm the suppressor');
    close(fx.key);
});

test('a click without a .tm-modal-overlay ancestor is not eaten and disarms (one-shot)', async () => {
    const fx = openClickSuppressorFixture('n8-one-shot');
    fx.onPointerDown(fx.primary(fx.dimmed));
    await new Promise(r => setTimeout(r, 0));
    assert.equal(fx.clickCount(), 1);

    const first = fx.fireClick(fx.outside);
    assert.equal(first.stopped, 0, 'a click with no .tm-modal-overlay ancestor must not be eaten');
    assert.equal(fx.clickCount(), 0, 'that miss still disarms the one-shot suppressor');

    const second = fx.fireClick(fx.dimmed);
    assert.equal(second.handlers, 0, 'a second dimmed click must not be eaten — the suppressor is one-shot');
    assert.equal(second.stopped, 0);
    close(fx.key);
});

test('the overlay click suppressor timeout and pointercancel disarm', (t) => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    try {
        const fx = openClickSuppressorFixture('n8-timeout');
        fx.onPointerDown(fx.primary(fx.dimmed));
        assert.equal(fx.clickCount(), 1);

        t.mock.timers.tick(999);
        assert.equal(fx.clickCount(), 1, 'the 1 s backstop must not fire early');
        t.mock.timers.tick(1);
        assert.equal(fx.clickCount(), 0, 'the 1 s backstop disarms when no click/up/cancel arrives');

        close(fx.key);
        const fx2 = openClickSuppressorFixture('n8-cancel');
        fx2.onPointerDown(fx2.primary(fx2.dimmed, 7));
        assert.equal(fx2.clickCount(), 1);
        const cancel = fx2.doc.pointercancel[0].fn;
        cancel({ pointerId: 8 });
        assert.equal(fx2.clickCount(), 1, 'pointercancel for a different pointer must leave the suppressor armed');
        cancel({ pointerId: 7 });
        assert.equal(fx2.clickCount(), 0, 'pointercancel for the armed pointer disarms');
        const late = fx2.fireClick(fx2.dimmed);
        assert.equal(late.stopped, 0);
        close(fx2.key);
    }
    finally {
        t.mock.timers.reset();
    }
});

test('re-arming a dismissing gesture resets the suppressor window', (t) => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    try {
        const fx = openClickSuppressorFixture('n8-rearm');
        fx.onPointerDown(fx.primary(fx.dimmed, 1));
        assert.equal(fx.clickCount(), 1);
        t.mock.timers.tick(600);

        close(fx.key);
        open(fx.key, fx.panel, fx.anchor, fx.ref, {});
        fx.dismissed.length = 0;
        fx.onPointerDown(fx.primary(fx.dimmed, 2));
        assert.equal(fx.clickCount(), 1, 're-arm replaces the previous click listener');

        t.mock.timers.tick(600);
        assert.equal(fx.clickCount(), 1,
            'the first gesture\'s remaining 400 ms must not disarm the reset window');

        const eaten = fx.fireClick(fx.dimmed);
        assert.equal(eaten.stopped, 1, 'the second gesture still owns a live suppressor');
        close(fx.key);
    }
    finally {
        t.mock.timers.reset();
    }
});

test('pointerup plus one task disarms the overlay click suppressor', (t) => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    try {
        const fx = openClickSuppressorFixture('n8-pointerup');
        fx.onPointerDown(fx.primary(fx.dimmed, 3));
        assert.equal(fx.clickCount(), 1);
        const onUp = fx.doc.pointerup[0].fn;
        onUp({ pointerId: 9 });
        assert.equal(fx.clickCount(), 1, 'pointerup for a different pointer must not schedule disarm');
        onUp({ pointerId: 3 });
        assert.equal(fx.clickCount(), 1, 'the click of this gesture still runs before the pointerup task');
        t.mock.timers.tick(0);
        assert.equal(fx.clickCount(), 0, 'one task after pointerup disarms');
        const late = fx.fireClick(fx.dimmed);
        assert.equal(late.stopped, 0);
        close(fx.key);
    }
    finally {
        t.mock.timers.reset();
    }
});

test('disarm removes the capture click listener with {capture:true}', async () => {
    const fx = openClickSuppressorFixture('n8-remove-opts');
    fx.onPointerDown(fx.primary(fx.dimmed));
    await new Promise(r => setTimeout(r, 0));
    assert.equal(fx.clickCount(), 1);
    fx.fireClick(fx.dimmed);
    const clickRemoves = fx.removed.filter(r => r.target === 'window' && r.type === 'click');
    assert.ok(clickRemoves.length >= 1, 'disarm must call window.removeEventListener for click');
    assert.ok(
        clickRemoves.every(r => r.opts && r.opts.capture === true),
        'removeEventListener must be called with {capture:true} (the same capture flag add used)');
    close(fx.key);
});

// ── Fáze 4: two overlay layers (popover in popover) ──────────────────────────

function mkDismissRef(bucket, tag) {
    return {
        invokeMethodAsync: async () => {
            bucket.push(tag);
            return true;
        },
    };
}

test('Escape peels the inner popup, then the outer popup, and never a third host layer', async () => {
    let onKeyDown;
    installDomStubs({ captureKeydown: fn => { onKeyDown = fn; } });
    const dismissed = [];
    open('f4-outer', stubPanel(), stubAnchor(), mkDismissRef(dismissed, 'outer'), {});
    open('f4-inner', stubPanel(), stubAnchor(), mkDismissRef(dismissed, 'inner'), {});

    const pressEscape = () => onKeyDown({
        key: 'Escape',
        preventDefault() {},
        stopImmediatePropagation() {},
    });

    pressEscape();
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(dismissed, ['inner'], 'the first Escape peels only the inner popup');

    pressEscape();
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(dismissed, ['inner', 'outer'], 'the second Escape peels the outer popup');

    pressEscape();
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(dismissed, ['inner', 'outer'],
        'a third Escape is a no-op in overlay.js — the modal host is not a tracked panel');

    close('f4-inner');
    close('f4-outer');
});

function openTwoLayerClickFixture() {
    const { doc, win, removed } = installClickSuppressorDom();
    const overlay = {};
    const dimmed = closestFor(overlay, null);
    const inside = closestFor(overlay, {});
    const innerTarget = { id: 'inner-body' };
    const outerTarget = { id: 'outer-body' };
    const innerPanel = {
        ...stubPanel(),
        contains(t) { return t === innerTarget || t === innerPanel; },
    };
    const outerPanel = {
        ...stubPanel(),
        contains(t) {
            return t === innerTarget || t === outerTarget || t === innerPanel || t === outerPanel;
        },
    };
    const innerAnchor = stubAnchor();
    innerAnchor.contains = () => false;
    const outerAnchor = stubAnchor();
    outerAnchor.contains = () => false;
    const dismissed = [];
    open('f4-outer', outerPanel, outerAnchor, mkDismissRef(dismissed, 'outer'), {});
    open('f4-inner', innerPanel, innerAnchor, mkDismissRef(dismissed, 'inner'), {});
    const onPointerDown = doc.pointerdown?.[0]?.fn;
    assert.equal(typeof onPointerDown, 'function', 'two open() calls still share one capture pointerdown');
    const clickCount = () => win.click?.length ?? 0;
    const fireClick = (target) => {
        let stopped = 0;
        let prevented = 0;
        const handlers = [...(win.click ?? [])];
        for (const { fn } of handlers) {
            fn({
                target,
                stopImmediatePropagation() { stopped++; },
                preventDefault() { prevented++; },
            });
        }
        return { stopped, prevented, handlers: handlers.length };
    };
    return {
        dimmed, inside, innerTarget, outerTarget, dismissed, onPointerDown, clickCount, fireClick,
        primary(target, pointerId = 1) {
            return { target, button: 0, pointerId };
        },
        closeAll() {
            close('f4-inner');
            close('f4-outer');
        },
        removed,
    };
}

test('outside pointerdown closes only the layers the pointer landed outside', async () => {
    const fx = openTwoLayerClickFixture();

    fx.onPointerDown(fx.primary(fx.innerTarget));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, [],
        'a pointerdown inside the inner panel is inside both layers (inner is a descendant)');

    fx.onPointerDown(fx.primary(fx.outerTarget));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, ['inner'],
        'a pointerdown on the outer panel (outside the inner) peels only the inner layer');

    fx.closeAll();
});

test('suppressNextOverlayClick across two layers still eats one dimmed click and leaves the host', async () => {
    const fx = openTwoLayerClickFixture();
    fx.onPointerDown(fx.primary(fx.dimmed));
    await new Promise(r => setTimeout(r, 0));
    assert.deepEqual(fx.dismissed, ['inner', 'outer'],
        'a pointerdown outside both panels dismisses every panel the pointer landed outside');
    assert.equal(fx.clickCount(), 1,
        'two dismissals in one gesture still arm the suppressor once');

    const eaten = fx.fireClick(fx.dimmed);
    assert.equal(eaten.stopped, 1, 'the dimmed-overlay click of the same gesture must be eaten');
    assert.equal(eaten.prevented, 1);

    const inside = fx.fireClick(fx.inside);
    assert.equal(inside.stopped, 0,
        'a click inside .tm-modal-container is not eaten — the suppressor is one-shot');

    fx.closeAll();
});
