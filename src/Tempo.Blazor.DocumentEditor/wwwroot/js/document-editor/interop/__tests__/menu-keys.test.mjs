import assert from 'node:assert/strict';
import test from 'node:test';
import { attachMenuKeys, detachMenuKeys, isMenuNavigationKey } from '../menu-keys.mjs';

const item = role => ({ closest: selector => (selector.includes(role) ? item : null) });
const makeRoot = () => {
    const listeners = new Map();
    const root = {
        addEventListener: (name, handler) => listeners.set(name, handler),
        removeEventListener: name => listeners.delete(name),
        contains: () => true,
        listeners,
    };
    return root;
};
const press = (root, key, extra = {}) => {
    const event = { key, target: item('menuitemradio'), prevented: false, preventDefault() { this.prevented = true; }, ...extra };
    root.listeners.get('keydown')?.(event);
    return event;
};

test('the arrows, Home and End are cancelled on a menu item', () => {
    const root = makeRoot();
    attachMenuKeys(root);
    for (const key of ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']) {
        assert.equal(press(root, key).prevented, true, key);
    }
});

test('Tab, Escape, Enter, Space and letters keep their default', () => {
    const root = makeRoot();
    attachMenuKeys(root);
    for (const key of ['Tab', 'Escape', 'Enter', ' ', 'a']) {
        assert.equal(press(root, key).prevented, false, key);
    }
});

test('a modified arrow (Alt+Left = history back) and a key outside a menu item are left alone', () => {
    const root = makeRoot();
    attachMenuKeys(root);
    assert.equal(press(root, 'ArrowLeft', { altKey: true }).prevented, false);
    assert.equal(press(root, 'ArrowDown', { ctrlKey: true }).prevented, false);
    assert.equal(press(root, 'ArrowDown', { target: { closest: () => null } }).prevented, false);
    assert.equal(isMenuNavigationKey(null, root), false);
});

test('attach is idempotent per root and detach removes the listener', () => {
    const root = makeRoot();
    attachMenuKeys(root);
    attachMenuKeys(root);
    assert.equal(root.listeners.size, 1);
    detachMenuKeys(root);
    assert.equal(root.listeners.size, 0);
    detachMenuKeys(root);
    attachMenuKeys(null);
});

test('the arrows, Home and End are cancelled on a radio of a radio group (the alignment segments, phase 26)', () => {
    const root = makeRoot();
    attachMenuKeys(root);
    for (const key of ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']) {
        assert.equal(press(root, key, { target: item('radio') }).prevented, true, key);
    }

    for (const key of ['Tab', 'Enter', ' ']) {
        assert.equal(press(root, key, { target: item('radio') }).prevented, false, key);
    }
});
