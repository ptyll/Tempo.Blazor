// notion-editor.js: the listbox key guard (plan 146c7e1b, phase 37).
//
// The block type switcher moves the REAL focus with ArrowUp / ArrowDown / Home / End. The browser's
// default for those keys is to scroll the page, and Blazor cannot cancel a default per key, so the
// switcher hands its container to guardListboxKeys: one keydown listener that cancels exactly the
// navigation keys (never a modified chord, never a text control's own caret keys) and is attached
// once per element.
import test from 'node:test';
import assert from 'node:assert/strict';

globalThis.window = { addEventListener() {}, removeEventListener() {} };
globalThis.document = { addEventListener() {}, removeEventListener() {} };

const { guardListboxKeys, guardComboboxKeys, isListboxScrollKey } = await import('../notion-editor.js').then(
    () => globalThis.window.tmNotionEditor);

function fakeContainer() {
    const listeners = [];
    return {
        listeners,
        addEventListener(type, fn) { listeners.push({ type, fn }); },
        press(key, extra = {}, target = { tagName: 'BUTTON' }) {
            const event = { key, target, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; }, ...extra };
            for (const l of listeners) if (l.type === 'keydown') l.fn(event);
            return event;
        },
    };
}

test('isListboxScrollKey: the navigation keys only, never a modified chord', () => {
    for (const key of ['ArrowUp', 'ArrowDown', 'Home', 'End', 'PageUp', 'PageDown']) {
        assert.equal(isListboxScrollKey({ key }), true, key);
    }
    for (const key of ['Enter', ' ', 'Tab', 'Escape', 'ArrowLeft', 'a']) {
        assert.equal(isListboxScrollKey({ key }), false, key);
    }
    assert.equal(isListboxScrollKey({ key: 'ArrowDown', altKey: true }), false, 'Alt+Arrow is the browser history chord');
    assert.equal(isListboxScrollKey({ key: 'Home', ctrlKey: true }), false);
    assert.equal(isListboxScrollKey({ key: 'End', metaKey: true }), false);
    assert.equal(isListboxScrollKey({ key: 'ArrowDown', shiftKey: true }), false);
    assert.equal(isListboxScrollKey(null), false);
});

test('guardListboxKeys: cancels a navigation key on an option, leaves Enter / Space / Tab / Escape alone', () => {
    const el = fakeContainer();
    guardListboxKeys(el);
    assert.equal(el.press('ArrowDown').defaultPrevented, true);
    assert.equal(el.press('Home').defaultPrevented, true);
    for (const key of ['Enter', ' ', 'Tab', 'Escape']) {
        assert.equal(el.press(key).defaultPrevented, false, `${key} keeps the native button activation / focus move`);
    }
});

test('guardListboxKeys: a text control inside keeps its own caret keys', () => {
    const el = fakeContainer();
    guardListboxKeys(el);
    assert.equal(el.press('End', {}, { tagName: 'INPUT' }).defaultPrevented, false);
    assert.equal(el.press('ArrowUp', {}, { tagName: 'TEXTAREA' }).defaultPrevented, false);
    assert.equal(el.press('Home', {}, { tagName: 'DIV', isContentEditable: true }).defaultPrevented, false);
});

test('guardListboxKeys: attaching twice registers ONE listener, and a missing element is a no-op', () => {
    const el = fakeContainer();
    guardListboxKeys(el);
    guardListboxKeys(el);
    assert.equal(el.listeners.length, 1);
    assert.doesNotThrow(() => guardListboxKeys(null));
});

test('guardComboboxKeys: cancels ArrowUp / ArrowDown on the input, leaves the caret keys and chords alone', () => {
    const el = fakeContainer();
    guardComboboxKeys(el);
    assert.equal(el.press('ArrowDown', {}, { tagName: 'INPUT' }).defaultPrevented, true);
    assert.equal(el.press('ArrowUp', {}, { tagName: 'INPUT' }).defaultPrevented, true);
    for (const key of ['Home', 'End', 'ArrowLeft', 'ArrowRight', 'Enter', 'Escape', 'a']) {
        assert.equal(el.press(key, {}, { tagName: 'INPUT' }).defaultPrevented, false, `${key} stays the input's`);
    }
    assert.equal(el.press('ArrowDown', { altKey: true }, { tagName: 'INPUT' }).defaultPrevented, false, 'Alt+Arrow is the browser chord');
    assert.equal(el.press('ArrowDown', { shiftKey: true }, { tagName: 'INPUT' }).defaultPrevented, false, 'Shift+Arrow extends the selection');
});

test('guardComboboxKeys: a key typed during an IME composition never reaches Blazor and is not cancelled', () => {
    const el = fakeContainer();
    guardComboboxKeys(el);
    for (const extra of [{ isComposing: true }, { keyCode: 229 }]) {
        let stopped = false;
        const event = el.press('Enter', { ...extra, stopPropagation() { stopped = true; } }, { tagName: 'INPUT' });
        assert.equal(stopped, true, JSON.stringify(extra));
        assert.equal(event.defaultPrevented, false);
    }
    let stopped = false;
    el.press('Enter', { stopPropagation() { stopped = true; } }, { tagName: 'INPUT' });
    assert.equal(stopped, false, 'a plain Enter is left to the component');
});

test('guardComboboxKeys: attaching twice registers ONE listener, and a missing element is a no-op', () => {
    const el = fakeContainer();
    guardComboboxKeys(el);
    guardComboboxKeys(el);
    assert.equal(el.listeners.length, 1);
    assert.doesNotThrow(() => guardComboboxKeys(null));
});
