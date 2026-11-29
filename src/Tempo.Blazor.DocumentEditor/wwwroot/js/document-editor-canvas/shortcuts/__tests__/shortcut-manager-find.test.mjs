import assert from 'node:assert/strict';
import { test } from 'node:test';
import { createCanvasShortcutManager } from '../shortcut-manager.mjs';

// Phase 18: F3 / Shift+F3 with the focus in the DOCUMENT step the find result while a search is active (the find panel is open), exactly as they do inside the
// panel. The panel owns the active index and the engine follows it, so the engine only asks the host to step; without an active search the key is left alone.

function createTarget() {
    const listeners = new Map();
    return {
        attributes: new Map(),
        setAttribute(name, value) { this.attributes.set(name, String(value)); },
        getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; },
        removeAttribute(name) { this.attributes.delete(name); },
        addEventListener(type, handler) { (listeners.get(type) || listeners.set(type, new Set()).get(type)).add(handler); },
        removeEventListener(type, handler) { listeners.get(type)?.delete(handler); },
        press(event) {
            const calls = { prevented: 0, stopped: 0 };
            const full = { ...event, preventDefault() { calls.prevented += 1; }, stopPropagation() { calls.stopped += 1; } };
            for (const handler of [...(listeners.get('keydown') || [])]) handler(full);
            return calls;
        },
    };
}

function setup(stepFindResult) {
    const root = createTarget();
    const input = createTarget();
    const manager = createCanvasShortcutManager({ root, input, stepFindResult, execCommand: () => ({ handled: false }) });
    manager.mount();
    return { root, input, manager };
}

test('F3 asks the host to step forward and cancels the browser find bar', () => {
    const steps = [];
    const { input, root } = setup(direction => { steps.push(direction); return true; });

    const calls = input.press({ key: 'F3' });

    assert.deepEqual(steps, [1]);
    assert.equal(calls.prevented, 1);
    assert.equal(calls.stopped, 1);
    assert.equal(root.getAttribute('data-canvas-shortcut-last'), 'find-step');
});

test('Shift+F3 steps backward', () => {
    const steps = [];
    const { input } = setup(direction => { steps.push(direction); return true; });

    input.press({ key: 'F3', shiftKey: true });

    assert.deepEqual(steps, [-1]);
});

test('without an active search the engine does not take the key (the browser keeps F3)', () => {
    const { input } = setup(() => false);

    const calls = input.press({ key: 'F3' });

    assert.equal(calls.prevented, 0);
});

test('a modified F3 (Ctrl / Alt / Meta) belongs to the browser or the OS', () => {
    const steps = [];
    const { input } = setup(direction => { steps.push(direction); return true; });

    for (const modifier of ['ctrlKey', 'altKey', 'metaKey']) {
        input.press({ key: 'F3', [modifier]: true });
    }

    assert.deepEqual(steps, []);
});

test('without a host step callback F3 is not handled', () => {
    const { input } = setup(undefined);
    assert.equal(input.press({ key: 'F3' }).prevented, 0);
});
