import assert from 'node:assert/strict';
import test from 'node:test';
import { attachScrollCue, blockOverflowState, detachScrollCue, focusFirstControl, FIRST_CONTROL_SELECTOR, editorIsPhone, lastInputWasKeyboard, leavesTheFocusAlone } from '../floating-panel.mjs';

// Redesign 146c7e1b, phase 40 (decisions DE-FLOATING-PANEL-INITIAL-FOCUS and the page-layout scroll cue): the two jobs of a floating panel's BODY that CSS and
// Blazor cannot do - which control is the first one, and which edge of a scrolling body still hides content.

test('blockOverflowState reports the edges of a scrolling body that still hide content', () => {
    assert.deepEqual(blockOverflowState({ scrollTop: 0, clientHeight: 300, scrollHeight: 300 }), { start: false, end: false });
    assert.deepEqual(blockOverflowState({ scrollTop: 0, clientHeight: 300, scrollHeight: 500 }), { start: false, end: true });
    assert.deepEqual(blockOverflowState({ scrollTop: 100, clientHeight: 300, scrollHeight: 500 }), { start: true, end: true });
    assert.deepEqual(blockOverflowState({ scrollTop: 200, clientHeight: 300, scrollHeight: 500 }), { start: true, end: false });
    assert.deepEqual(blockOverflowState({ scrollTop: 199.4, clientHeight: 300, scrollHeight: 500 }), { start: true, end: false }, 'a sub-pixel remainder is not overflow');
});

function fakeBody({ clientHeight = 300, scrollHeight = 500, scrollTop = 0, children = [] } = {}) {
    const attributes = new Map();
    const listeners = new Map();
    return {
        clientHeight,
        scrollHeight,
        scrollTop,
        children,
        ownerDocument: { defaultView: {} },
        setAttribute: (name, value) => attributes.set(name, String(value)),
        getAttribute: name => attributes.get(name) ?? null,
        removeAttribute: name => attributes.delete(name),
        addEventListener: (name, handler) => listeners.set(name, handler),
        removeEventListener: name => listeners.delete(name),
        listeners,
    };
}

test('attachScrollCue publishes the overflow edges at once and on every scroll', () => {
    const body = fakeBody();
    attachScrollCue(body);

    assert.equal(body.getAttribute('data-scroll-start'), 'false');
    assert.equal(body.getAttribute('data-scroll-end'), 'true');

    body.scrollTop = 200;
    body.listeners.get('scroll')();
    assert.equal(body.getAttribute('data-scroll-start'), 'true');
    assert.equal(body.getAttribute('data-scroll-end'), 'false');
    detachScrollCue(body);
});

test('attachScrollCue is idempotent and detachScrollCue removes the listener and the markers', () => {
    const body = fakeBody();
    attachScrollCue(body);
    const first = body.listeners.get('scroll');
    attachScrollCue(body);
    assert.equal(body.listeners.get('scroll'), first, 'a second attach keeps the first listener');

    detachScrollCue(body);
    assert.equal(body.listeners.has('scroll'), false);
    assert.equal(body.getAttribute('data-scroll-end'), null);
    detachScrollCue(body);
    detachScrollCue(null);
    attachScrollCue(null);
});

function fakeControl({ disabled = false, hidden = false, tag = 'INPUT' } = {}) {
    let focused = 0;
    return {
        tagName: tag,
        disabled,
        hidden,
        focus: () => { focused += 1; },
        get focused() { return focused; },
        getClientRects: () => (hidden ? [] : [{ width: 10, height: 10 }]),
    };
}

test('focusFirstControl focuses the first visible, enabled form control of the body and reports it', () => {
    const disabled = fakeControl({ disabled: true });
    const hiddenOne = fakeControl({ hidden: true });
    const first = fakeControl();
    const second = fakeControl();
    const body = { querySelectorAll: selector => (selector === FIRST_CONTROL_SELECTOR ? [disabled, hiddenOne, first, second] : []) };

    assert.equal(focusFirstControl(body), true);
    assert.equal(first.focused, 1);
    assert.equal(second.focused, 0);
    assert.equal(disabled.focused, 0);
    assert.equal(hiddenOne.focused, 0);
});

test('focusFirstControl reports false (and focuses nothing) when the body holds no usable control', () => {
    const body = { querySelectorAll: () => [fakeControl({ disabled: true })] };
    assert.equal(focusFirstControl(body), false);
    assert.equal(focusFirstControl({ querySelectorAll: () => [] }), false);
    assert.equal(focusFirstControl(null), false);
});

test('the first-control selector names form controls only - never a button, a link or the header', () => {
    assert.match(FIRST_CONTROL_SELECTOR, /input/);
    assert.match(FIRST_CONTROL_SELECTOR, /select/);
    assert.match(FIRST_CONTROL_SELECTOR, /textarea/);
    assert.doesNotMatch(FIRST_CONTROL_SELECTOR, /button|\ba\b/);
});

// The popover of a form field opens whenever the caret enters a field. A reader who walks the fields with Tab must keep the keyboard in the canvas (the next Tab goes to the
// next field), so the panel asks first: the canvas host publishes the modality of the last input as data-last-input (focus-modality.mjs). The answer is scoped to the editor
// the panel belongs to - a page can hold several editors.
function editorWith(modality) {
    const host = { getAttribute: name => (name === 'data-last-input' ? modality : null) };
    return { querySelector: selector => (selector === '[data-last-input]' ? host : null), host };
}

test('lastInputWasKeyboard reads the modality of the editor the panel belongs to, not of another editor on the page', () => {
    const mine = editorWith('pointer');
    const other = editorWith('keyboard');
    const body = {
        closest: selector => (selector === '.tm-document-editor' ? mine : null),
        // the document-wide lookup would find the OTHER editor first
        ownerDocument: { querySelector: () => other.host },
    };
    assert.equal(lastInputWasKeyboard(body), false, 'my editor saw a click; the other one saw Tab');

    mine.host.getAttribute = () => 'keyboard';
    assert.equal(lastInputWasKeyboard(body), true);
});

test('lastInputWasKeyboard falls back to the canvas host (never any element) when the panel is outside an editor root', () => {
    const queried = [];
    const host = { getAttribute: () => 'keyboard' };
    const body = { closest: () => null, ownerDocument: { querySelector: selector => { queried.push(selector); return host; } } };
    assert.equal(lastInputWasKeyboard(body), true);
    assert.deepEqual(queried, ['.tm-document-canvas-engine-host[data-last-input]']);
});

test('lastInputWasKeyboard is false when nothing was seen (a script moved the selection) and for a body with no document', () => {
    assert.equal(lastInputWasKeyboard({ closest: () => editorWith(null), ownerDocument: { querySelector: () => null } }), false);
    assert.equal(lastInputWasKeyboard({ closest: () => null, ownerDocument: { querySelector: () => null } }), false);
    assert.equal(lastInputWasKeyboard({}), false);
    assert.equal(lastInputWasKeyboard(null), false);
});

test('the first-control selector leaves a file input alone (focusing it is not "an editor to type into")', () => {
    assert.match(FIRST_CONTROL_SELECTOR, /:not\(\[type="file"\]\)/);
});

// The cue follows the body AND its children: the body is height-capped, so its own box does not change when its content does.
test('attachScrollCue observes the body and its children with a ResizeObserver, and a child added later through a MutationObserver', () => {
    const resizeObserved = [];
    const mutationConfigs = [];
    let mutationCallback = null;
    let resizeDisconnected = 0;
    let mutationDisconnected = 0;
    const previousResize = globalThis.ResizeObserver;
    const previousMutation = globalThis.MutationObserver;
    globalThis.ResizeObserver = class { constructor(callback) { this.callback = callback; } observe(node) { resizeObserved.push(node); } disconnect() { resizeDisconnected += 1; } };
    globalThis.MutationObserver = class {
        constructor(callback) { mutationCallback = callback; }
        observe(node, config) { mutationConfigs.push(config); }
        disconnect() { mutationDisconnected += 1; }
    };
    try {
        const first = {};
        const body = fakeBody({ children: [first] });
        attachScrollCue(body);

        assert.deepEqual(resizeObserved, [body, first]);
        assert.deepEqual(mutationConfigs, [{ childList: true }]);

        const added = {};
        body.children = [first, added];
        mutationCallback([{ addedNodes: [added] }]);
        assert.ok(resizeObserved.includes(added), 'the new child is observed too');

        detachScrollCue(body);
        assert.equal(resizeDisconnected, 1);
        assert.equal(mutationDisconnected, 1);
    } finally {
        globalThis.ResizeObserver = previousResize;
        globalThis.MutationObserver = previousMutation;
        if (previousResize === undefined) { delete globalThis.ResizeObserver; }
        if (previousMutation === undefined) { delete globalThis.MutationObserver; }
    }
});

// A panel that opens as a popover first and flips to a sheet once the layout probe has measured (the Auto layout) cannot know it is a sheet when it asks - so the answer comes from
// the layout the EDITOR resolved (data-layout on its root, the repo's convention for every structural rule).
function editorRoot(layout, modality = null) {
    const host = { getAttribute: name => (name === 'data-last-input' ? modality : null) };
    return { getAttribute: name => (name === 'data-layout' ? layout : null), querySelector: selector => (selector === '[data-last-input]' ? host : null) };
}

test('editorIsPhone reads the layout the editor resolved', () => {
    assert.equal(editorIsPhone({ closest: () => editorRoot('mobile') }), true);
    assert.equal(editorIsPhone({ closest: () => editorRoot('tablet') }), false);
    assert.equal(editorIsPhone({ closest: () => editorRoot('desktop') }), false);
    assert.equal(editorIsPhone({ closest: () => null }), false);
    assert.equal(editorIsPhone(null), false);
});

test('leavesTheFocusAlone is true for the keyboard OR a phone layout, false for a click on a tablet or desktop', () => {
    assert.equal(leavesTheFocusAlone({ closest: () => editorRoot('desktop', 'keyboard') }), true);
    assert.equal(leavesTheFocusAlone({ closest: () => editorRoot('mobile', 'pointer') }), true, 'a phone: the soft keyboard must not open under a field the caret arrived at');
    assert.equal(leavesTheFocusAlone({ closest: () => editorRoot('desktop', 'pointer') }), false);
    assert.equal(leavesTheFocusAlone({ closest: () => editorRoot('tablet', null) }), false);
});
