import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasSelectionController } from '../selection-controller.mjs';
import { createSelectionTestLayout } from './selection-test-helpers.mjs';

// Phase 41 review (DE-REFLOW-NOTES-BLOCK): a press on a note target of the reading reflow - a reference marker, a back link, anywhere in the closing notes block - is NOT a caret placement.
// The selection stays where it was, the press is cancelled (so the hidden input does not take the focus and no soft keyboard opens), and the click handler of the engine opens the note.

function fakeElement(attributes = {}) {
    const listeners = new Map();
    const attrs = new Map(Object.entries(attributes));
    return {
        style: {}, children: [], className: '',
        addEventListener(type, handler) { listeners.set(type, handler); },
        removeEventListener(type) { listeners.delete(type); },
        dispatch(type, event) { listeners.get(type)?.(event); },
        setAttribute(name, value) { attrs.set(name, String(value)); },
        getAttribute(name) { return attrs.has(name) ? attrs.get(name) : null; },
        removeAttribute(name) { attrs.delete(name); },
        getBoundingClientRect() { return { left: 0, top: 0, width: 420, height: 720 }; },
        closest() { return this; }, appendChild() {}, remove() {}, querySelectorAll() { return []; }, focus() {},
    };
}

function createHarness() {
    const { layout, model } = createSelectionTestLayout();
    // the engine's selection layout of a galley with notes: the targets, the paragraph rectangles of the closing block
    layout.reflowNoteTargets = [
        { role: 'reference', noteId: 'n1', runId: 'ref', blockId: 'paragraph-1', pageIndex: 0, x: 200, y: 60, width: 4, height: 19 },
        { role: 'back', noteId: 'n1', runId: 'back', blockId: 'reflow-notes:n1:0', pageIndex: 0, x: 300, y: 600, width: 10, height: 19 },
    ];
    layout.reflowNoteBlocks = [{ pageIndex: 0, x: 56, y: 580, width: 308, height: 60 }];
    layout.reflowNoteTextRects = [];
    const root = fakeElement();
    const pageElement = fakeElement({ 'data-page-index': '0', 'data-canvas-page-zoom-scale': '1' });
    root.closest = () => pageElement;
    pageElement.closest = () => pageElement;
    const doc = fakeElement();
    doc.createElement = () => fakeElement();
    let focused = 0;
    const controller = createCanvasSelectionController({
        document: doc,
        canvasStack: { root, pages: new Map() },
        inputBridge: { input: fakeElement(), focus() { focused += 1; }, subscribe: () => () => {} },
    });
    controller.mount();
    controller.update(layout, model);
    const press = (x, y) => {
        const event = { clientX: x, clientY: y, button: 0, detail: 1, target: pageElement, prevented: false, preventDefault() { this.prevented = true; } };
        root.dispatch('mousedown', event);
        return event;
    };
    return { controller, press, focused: () => focused };
}

test('a press on a reference marker, on a back link or anywhere in the notes block changes no selection, takes no focus and is cancelled', () => {
    const { controller, press, focused } = createHarness();
    const before = JSON.stringify(controller.getSelection());

    for (const [name, x, y] of [['marker', 202, 70], ['back link', 305, 610], ['notes block text area', 80, 600], ['notes block gap', 200, 635]]) {
        const event = press(x, y);
        assert.equal(event.prevented, true, `${name}: the press is cancelled`);
        assert.equal(JSON.stringify(controller.getSelection()), before, `${name}: the selection is unchanged`);
    }

    assert.equal(focused(), 0, 'the hidden input never took the focus');
});

test('a press anywhere else still places the caret as before', () => {
    const { controller, press, focused } = createHarness();
    const before = JSON.stringify(controller.getSelection());

    const event = press(120, 100);

    assert.equal(event.prevented, true);
    assert.notEqual(JSON.stringify(controller.getSelection()), before, 'the caret moved');
    assert.ok(focused() >= 1, 'and the input took the focus');
});

test('without a notes layout (Fit page, a document without notes) nothing changes: the press places the caret', () => {
    const { controller, press } = createHarness();
    controller.update(Object.assign(createSelectionTestLayout().layout, {}), createSelectionTestLayout().model);
    const before = JSON.stringify(controller.getSelection());

    press(120, 100);

    assert.notEqual(JSON.stringify(controller.getSelection()), before);
});
