import assert from 'node:assert/strict';
import test from 'node:test';
import { attachFindKeys, detachFindKeys, findStepDirection, isShortFrame, SHORT_FRAME_PX } from '../find-panel-keys.mjs';

function keyEvent(overrides = {}) {
    return {
        key: 'F3',
        shiftKey: false,
        ctrlKey: false,
        altKey: false,
        metaKey: false,
        defaultPrevented: false,
        propagationStopped: false,
        preventDefault() { this.defaultPrevented = true; },
        stopPropagation() { this.propagationStopped = true; },
        ...overrides,
    };
}

function fakeRoot() {
    const listeners = new Map();
    return {
        addEventListener: (name, handler) => listeners.set(name, handler),
        removeEventListener: (name, handler) => { if (listeners.get(name) === handler) { listeners.delete(name); } },
        listeners,
    };
}

test('findStepDirection: F3 steps forward, Shift+F3 backward, anything else (or a modified F3) is not a step', () => {
    assert.equal(findStepDirection(keyEvent()), 1);
    assert.equal(findStepDirection(keyEvent({ shiftKey: true })), -1);
    assert.equal(findStepDirection(keyEvent({ ctrlKey: true })), 0);
    assert.equal(findStepDirection(keyEvent({ altKey: true })), 0);
    assert.equal(findStepDirection(keyEvent({ metaKey: true })), 0);
    assert.equal(findStepDirection(keyEvent({ key: 'F4' })), 0);
    assert.equal(findStepDirection(keyEvent({ key: 'Enter' })), 0);
    assert.equal(findStepDirection(null), 0);
});

test('an F3 inside the panel never reaches the browser (its own find bar) and asks the component to step', () => {
    const root = fakeRoot();
    const calls = [];
    attachFindKeys(root, { invokeMethodAsync: (name, direction) => { calls.push([name, direction]); return Promise.resolve(); } });

    const forward = keyEvent();
    root.listeners.get('keydown')(forward);
    const backward = keyEvent({ shiftKey: true });
    root.listeners.get('keydown')(backward);

    assert.equal(forward.defaultPrevented, true);
    assert.equal(forward.propagationStopped, true, 'the editor shell must not see it as a second step');
    assert.equal(backward.defaultPrevented, true);
    assert.deepEqual(calls, [['OnFindStepKeyAsync', 1], ['OnFindStepKeyAsync', -1]]);
});

test('a key that is not F3 is left alone', () => {
    const root = fakeRoot();
    const calls = [];
    attachFindKeys(root, { invokeMethodAsync: (...args) => { calls.push(args); return Promise.resolve(); } });

    const typing = keyEvent({ key: 'a' });
    root.listeners.get('keydown')(typing);

    assert.equal(typing.defaultPrevented, false);
    assert.equal(typing.propagationStopped, false);
    assert.equal(calls.length, 0);
});

test('attach is idempotent per root (one listener) and detach removes it; a rejected call never throws out of the handler', () => {
    const root = fakeRoot();
    attachFindKeys(root, { invokeMethodAsync: () => Promise.reject(new Error('disposed')) });
    attachFindKeys(root, { invokeMethodAsync: () => Promise.reject(new Error('disposed')) });
    assert.equal(root.listeners.size, 1);

    assert.doesNotReject(async () => root.listeners.get('keydown')(keyEvent()));

    detachFindKeys(root);
    assert.equal(root.listeners.size, 0);
    assert.doesNotThrow(() => detachFindKeys(root));
    assert.doesNotThrow(() => detachFindKeys(null));
    assert.doesNotThrow(() => attachFindKeys(null, null));
});

test('a held F3 (event.repeat) is cancelled for the browser but steps ONCE - the results are not scrolled through at the key repeat rate', () => {
    const root = fakeRoot();
    const calls = [];
    attachFindKeys(root, { invokeMethodAsync: (name, direction) => { calls.push([name, direction]); return Promise.resolve(); } });

    const first = keyEvent();
    const repeated = keyEvent({ repeat: true });
    root.listeners.get('keydown')(first);
    root.listeners.get('keydown')(repeated);

    assert.equal(repeated.defaultPrevented, true, 'the browser find bar must not open on the repeats either');
    assert.equal(repeated.propagationStopped, true);
    assert.deepEqual(calls, [['OnFindStepKeyAsync', 1]]);
});

test('isShortFrame: a scroller shorter than 16rem (256px) is a short frame, the boundary is not', () => {
    assert.equal(SHORT_FRAME_PX, 256);
    assert.equal(isShortFrame(200), true);
    assert.equal(isShortFrame(255), true);
    assert.equal(isShortFrame(256), false);
    assert.equal(isShortFrame(0), false, 'an unmeasured (hidden) frame is not "short"');
    assert.equal(isShortFrame(Number.NaN), false);
});

test('attach publishes data-short-frame from the nearest scroller and keeps it up to date; detach disconnects', () => {
    const attributes = new Map();
    const scroller = { clientHeight: 200 };
    const observed = [];
    let callback = null;
    const root = {
        ...fakeRoot(),
        setAttribute: (name, value) => attributes.set(name, String(value)),
        removeAttribute: name => attributes.delete(name),
    };
    const env = {
        findScroller: () => scroller,
        createResizeObserver: cb => { callback = cb; return { observe: element => observed.push(element), disconnect: () => { observed.length = 0; } }; },
    };

    attachFindKeys(root, { invokeMethodAsync: () => Promise.resolve() }, env);
    assert.equal(attributes.get('data-short-frame'), 'true');
    assert.deepEqual(observed, [scroller]);

    scroller.clientHeight = 700;
    callback();
    assert.equal(attributes.get('data-short-frame'), 'false');

    detachFindKeys(root);
    assert.equal(observed.length, 0);
    assert.equal(attributes.has('data-short-frame'), false);
});

test('the scroller keeps scroll-padding-block-end = the sticky footer height, follows its size, is cleared in a short frame and on detach', () => {
    const attributes = new Map();
    const scroller = { clientHeight: 700, style: { scrollPaddingBlockEnd: '' } };
    const footer = { offsetHeight: 44 };
    const observed = [];
    let callback = null;
    const root = {
        ...fakeRoot(),
        querySelector: selector => (selector === '.tm-document-find-panel__footer' ? footer : null),
        setAttribute: (name, value) => attributes.set(name, String(value)),
        removeAttribute: name => attributes.delete(name),
    };
    const env = {
        findScroller: () => scroller,
        createResizeObserver: cb => { callback = cb; return { observe: element => observed.push(element), disconnect() {} }; },
    };

    attachFindKeys(root, { invokeMethodAsync: () => Promise.resolve() }, env);
    assert.equal(scroller.style.scrollPaddingBlockEnd, '44px', 'a focused result stops above the folded footer');
    assert.deepEqual(observed, [scroller, footer], 'the footer is observed too: Replace unfolds');

    footer.offsetHeight = 83;
    callback();
    assert.equal(scroller.style.scrollPaddingBlockEnd, '83px');

    scroller.clientHeight = 200;
    callback();
    assert.equal(scroller.style.scrollPaddingBlockEnd, '', 'a short frame\'s footer is static: nothing to keep clear');

    scroller.clientHeight = 700;
    callback();
    detachFindKeys(root);
    assert.equal(scroller.style.scrollPaddingBlockEnd, '', 'detach gives the host scroller back untouched');
});
