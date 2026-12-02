// tm-textarea-expand.js: the caret hand-over between the inline and the fullscreen textarea (TmTextArea AllowExpand).
import { describe, test } from 'node:test';
import assert from 'node:assert/strict';
import { getSelection, setSelection, attachShortcut, detachShortcut } from '../tm-textarea-expand.js';

function textarea(value, selectionStart = 0, selectionEnd = 0) {
    const el = {
        value, selectionStart, selectionEnd, focused: 0, focusArgs: null,
        focus(options) { this.focused++; this.focusArgs = options; },
        setSelectionRange(s, e) { this.selectionStart = s; this.selectionEnd = e; },
    };
    return el;
}

describe('tm-textarea-expand', () => {
    test('getSelection reports the range of the element', () => {
        assert.deepEqual(getSelection(textarea('hello', 1, 4)), { start: 1, end: 4, value: 'hello' });
    });

    test('getSelection answers null for a missing element or one without a selection', () => {
        assert.equal(getSelection(null), null);
        assert.equal(getSelection(undefined), null);
        assert.equal(getSelection({}), null);
    });

    test('setSelection focuses without scrolling the page and restores the range', () => {
        const el = textarea('hello world');
        assert.equal(setSelection(el, 2, 5), true);
        assert.equal(el.focused, 1);
        assert.deepEqual(el.focusArgs, { preventScroll: true });
        assert.deepEqual([el.selectionStart, el.selectionEnd], [2, 5]);
    });

    test('setSelection clamps a range beyond a shrunken text and never inverts it', () => {
        const el = textarea('abc');
        setSelection(el, 10, 20);
        assert.deepEqual([el.selectionStart, el.selectionEnd], [3, 3]);
        setSelection(el, 2, 1);
        assert.deepEqual([el.selectionStart, el.selectionEnd], [2, 2]);
        setSelection(el, -4, 2);
        assert.deepEqual([el.selectionStart, el.selectionEnd], [0, 2]);
    });

    test('a null range only focuses and leaves the caret alone', () => {
        const el = textarea('abc', 1, 1);
        assert.equal(setSelection(el, null, null), true);
        assert.equal(el.focused, 1);
        assert.deepEqual([el.selectionStart, el.selectionEnd], [1, 1]);
    });

    test('a missing element answers false and does not throw', () => {
        assert.equal(setSelection(null, 0, 0), false);
        assert.equal(setSelection({}, 0, 0), false);
    });

    test('a focus that rejects the options object retries plainly, a throwing setSelectionRange is swallowed', () => {
        let calls = 0;
        const el = { value: 'abc', focus(options) { calls++; if (options) throw new Error('no options'); }, setSelectionRange() { throw new Error('x'); } };
        assert.equal(setSelection(el, 1, 2), true);
        assert.equal(calls, 2);
    });

    test('idempotent: the same call twice leaves the same state', () => {
        const el = textarea('abcdef');
        setSelection(el, 1, 3);
        setSelection(el, 1, 3);
        assert.deepEqual([el.selectionStart, el.selectionEnd], [1, 3]);
    });

    test('getSelection also reports the live text, so an uncommitted edit can be committed before the modal opens', () => {
        const el = textarea('typed but not blurred', 3, 3);
        assert.equal(getSelection(el).value, 'typed but not blurred');
    });
});

function shortcutTarget() {
    const listeners = new Map();
    return {
        listeners,
        addEventListener(type, fn) { listeners.set(type, fn); },
        removeEventListener(type, fn) { if (listeners.get(type) === fn) listeners.delete(type); },
    };
}

function key(init) {
    const e = { key: 'F', ctrlKey: true, shiftKey: true, altKey: false, metaKey: false, prevented: 0, ...init };
    e.preventDefault = () => { e.prevented++; };
    return e;
}

describe('tm-textarea-expand shortcut', () => {
    test('Ctrl+Shift+F is swallowed and reported to .NET exactly once', () => {
        const el = shortcutTarget();
        const calls = [];
        attachShortcut(el, { invokeMethodAsync: (name) => { calls.push(name); return Promise.resolve(); } });
        const e = key({});
        el.listeners.get('keydown')(e);
        assert.equal(e.prevented, 1);
        assert.deepEqual(calls, ['OnExpandShortcut']);
    });

    test('a lowercase f counts, other chords and keys are left alone and never reach .NET', () => {
        const el = shortcutTarget();
        const calls = [];
        attachShortcut(el, { invokeMethodAsync: (name) => { calls.push(name); return Promise.resolve(); } });
        const fire = init => { const e = key(init); el.listeners.get('keydown')(e); return e; };
        assert.equal(fire({ key: 'f' }).prevented, 1);
        for (const init of [{ shiftKey: false }, { ctrlKey: false }, { altKey: true }, { metaKey: true }, { key: 'g' }, { key: 'Enter' }]) {
            assert.equal(fire(init).prevented, 0, JSON.stringify(init));
        }
        assert.equal(calls.length, 1);
    });

    test('a rejected .NET call never leaks as an unhandled rejection', async () => {
        const el = shortcutTarget();
        attachShortcut(el, { invokeMethodAsync: () => Promise.reject(new Error('circuit closed')) });
        el.listeners.get('keydown')(key({}));
        await new Promise(resolve => setImmediate(resolve));
    });

    test('attach is idempotent per element (one listener, the latest reference wins) and detach removes it', () => {
        const el = shortcutTarget();
        const first = [], second = [];
        attachShortcut(el, { invokeMethodAsync: n => { first.push(n); return Promise.resolve(); } });
        attachShortcut(el, { invokeMethodAsync: n => { second.push(n); return Promise.resolve(); } });
        el.listeners.get('keydown')(key({}));
        assert.equal(first.length, 0);
        assert.equal(second.length, 1);
        detachShortcut(el);
        assert.equal(el.listeners.has('keydown'), false);
        detachShortcut(el);
    });

    test('a missing element is tolerated', () => {
        assert.doesNotThrow(() => { attachShortcut(null, {}); detachShortcut(undefined); });
    });
});
