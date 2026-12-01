import assert from 'node:assert/strict';
import { test } from 'node:test';
import { createCanvasShortcutManager } from '../shortcut-manager.mjs';

// Phase 41 review (DE-REFLOW-NOTES-BLOCK): the keyboard path to a note besides Ctrl+Enter is the context-menu key and Shift+F10 with the caret just after a reference marker of the reading
// reflow. The engine answers "handled" only then; otherwise Shift+F10 stays what it was (the ribbon) and the context-menu key reaches the browser.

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

function setup(handled) {
    const root = createTarget();
    const input = createTarget();
    const commands = [];
    let ribbon = 0;
    createCanvasShortcutManager({
        root,
        input,
        focusRibbon: () => { ribbon += 1; },
        execCommand: (id, argument) => { commands.push([id, argument]); return { handled }; },
    }).mount();
    return { input, commands, ribbon: () => ribbon };
}

test('the context-menu key and Shift+F10 open the note when the engine handles them, and the key is consumed', () => {
    for (const event of [{ key: 'ContextMenu' }, { key: 'F10', shiftKey: true }]) {
        const { input, commands, ribbon } = setup(true);

        const calls = input.press(event);

        assert.deepEqual(commands[0], ['openNoteAtCaret', { source: 'keyboard', suppressContextMenu: true }], 'the engine is told to swallow the contextmenu event the key raises on Windows / Firefox');
        assert.equal(calls.prevented, 1, `${event.key}: the browser menu is cancelled`);
        assert.equal(ribbon(), 0, 'and the ribbon is not activated');
    }
});

test('not handled (no marker at the caret, Fit page): Shift+F10 is the ribbon key it was, the context-menu key is left to the browser', () => {
    const shift = setup(false);
    const calls = shift.input.press({ key: 'F10', shiftKey: true });
    assert.equal(shift.ribbon(), 1);
    assert.equal(calls.prevented, 1, 'the ribbon activation consumes it, as before');

    const menu = setup(false);
    const menuCalls = menu.input.press({ key: 'ContextMenu' });
    assert.equal(menuCalls.prevented, 0, 'the context menu is the browser\'s');
    assert.equal(menu.ribbon(), 0);
});

test('other modifiers never ask: plain F10, Ctrl+Shift+F10, Alt+ContextMenu', () => {
    const { input, commands } = setup(true);
    input.press({ key: 'F10' });
    input.press({ key: 'F10', shiftKey: true, ctrlKey: true });
    input.press({ key: 'ContextMenu', altKey: true });
    assert.deepEqual(commands.filter(([id]) => id === 'openNoteAtCaret'), []);
});
