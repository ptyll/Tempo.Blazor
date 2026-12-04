import assert from 'node:assert/strict';
import { test } from 'node:test';
import { attachFocusModality } from '../focus-modality.mjs';

// Phase 18: the canvas region draws its focus outline only for a focus that arrived from the KEYBOARD. The hidden textarea always matches :focus-visible
// (it is a text field), so :focus-within painted the ring after every mouse click into the page; the engine tracks the modality of the last input
// instead and publishes it as data-focus-visible on the host.

function createTarget() {
    const listeners = new Map();
    return {
        children: new Set(),
        contains(node) { return node === this || this.children.has(node); },
        attributes: new Map(),
        setAttribute(name, value) { this.attributes.set(name, String(value)); },
        getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; },
        removeAttribute(name) { this.attributes.delete(name); },
        addEventListener(type, handler, options) { (listeners.get(type) || listeners.set(type, new Set()).get(type)).add({ handler, options }); },
        removeEventListener(type, handler) {
            for (const entry of listeners.get(type) || []) { if (entry.handler === handler) listeners.get(type).delete(entry); }
        },
        emit(type, event = {}) { for (const { handler } of [...(listeners.get(type) || [])]) handler({ type, ...event }); },
        count(type) { return (listeners.get(type) || new Set()).size; },
    };
}

function setup() {
    const doc = createTarget();
    const host = createTarget();
    const input = createTarget();
    const modality = attachFocusModality({ document: doc, host, input });
    return { doc, host, input, modality };
}

test('a focus that follows a keydown (Tab into the page) marks the host data-focus-visible=true', () => {
    const { doc, host, input } = setup();
    doc.emit('keydown', { key: 'Tab' });
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), 'true');
});

test('a focus that follows a pointerdown (a click into the page) leaves the host without the marker', () => {
    const { doc, host, input } = setup();
    doc.emit('pointerdown', { pointerType: 'mouse' });
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), null);
});

test('typing after a click does not make the ring appear: the modality is read when the focus arrives', () => {
    const { doc, host, input } = setup();
    doc.emit('pointerdown');
    input.emit('focus');
    doc.emit('keydown', { key: 'a' });
    assert.equal(host.getAttribute('data-focus-visible'), null);
});

test('blur removes the marker', () => {
    const { doc, host, input } = setup();
    doc.emit('keydown', { key: 'Tab' });
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), 'true');
    input.emit('blur');
    assert.equal(host.getAttribute('data-focus-visible'), null);
});

test('modifier-only keys do not count as keyboard modality (Ctrl/Alt/Shift/Meta pressed with the mouse)', () => {
    const { doc, host, input } = setup();
    doc.emit('pointerdown');
    doc.emit('keydown', { key: 'Shift' });
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), null);
});

test('before any input the first focus is not a keyboard focus (the page was focused by script)', () => {
    const { host, input } = setup();
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), null);
});

test('destroy detaches every listener and clears the marker; it is idempotent', () => {
    const { doc, host, input, modality } = setup();
    doc.emit('keydown', { key: 'Tab' });
    input.emit('focus');
    modality.destroy();
    modality.destroy();
    assert.equal(host.getAttribute('data-focus-visible'), null);
    assert.equal(doc.count('keydown'), 0);
    assert.equal(doc.count('pointerdown'), 0);
    assert.equal(input.count('focus'), 0);
    assert.equal(input.count('blur'), 0);
});

test('a pointerdown INSIDE the host clears the marker while the textarea keeps its focus (no focus event fires for a click into the focused page)', () => {
    const { doc, host, input } = setup();
    const inside = createTarget();
    host.children.add(inside);
    doc.emit('keydown', { key: 'Tab' });
    input.emit('focus');
    assert.equal(host.getAttribute('data-focus-visible'), 'true');

    doc.emit('pointerdown', { target: inside });

    assert.equal(host.getAttribute('data-focus-visible'), null, 'the reader switched to the mouse: the ring goes');
});

test('a pointerdown OUTSIDE the host leaves the marker alone (the focus is leaving anyway)', () => {
    const { doc, host, input } = setup();
    const outside = createTarget();
    doc.emit('keydown', { key: 'Tab' });
    input.emit('focus');

    doc.emit('pointerdown', { target: outside });

    assert.equal(host.getAttribute('data-focus-visible'), 'true');
});

// Phase 40 (DE-FLOATING-PANEL-INITIAL-FOCUS): a popover that opens while the reader walks the fields with Tab must not take the keyboard away, so the modality of the
// last input is ALSO published, on every change, as data-last-input on the host (floating-panel.mjs reads it before it moves the focus).
test('the modality of the last input is published as data-last-input, and only written when it changes', () => {
    const { doc, host } = setup();
    assert.equal(host.getAttribute('data-last-input'), null, 'no input seen yet');

    doc.emit('keydown', { key: 'Tab' });
    assert.equal(host.getAttribute('data-last-input'), 'keyboard');

    let writes = 0;
    const setAttribute = host.setAttribute.bind(host);
    host.setAttribute = (name, value) => { if (name === 'data-last-input') { writes += 1; } setAttribute(name, value); };
    doc.emit('keydown', { key: 'ArrowRight' });
    doc.emit('keydown', { key: 'a' });
    assert.equal(writes, 0, 'typing keeps the same value: no DOM write per key');

    doc.emit('pointerdown', { pointerType: 'mouse' });
    assert.equal(host.getAttribute('data-last-input'), 'pointer');
    assert.equal(writes, 1);
});

test('a bare modifier key does not turn the modality into keyboard, and destroy removes the marker', () => {
    const { doc, host, modality } = setup();
    doc.emit('pointerdown', { pointerType: 'mouse' });
    doc.emit('keydown', { key: 'Shift' });
    assert.equal(host.getAttribute('data-last-input'), 'pointer');

    modality.destroy();
    assert.equal(host.getAttribute('data-last-input'), null);
});
