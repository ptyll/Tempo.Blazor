import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasSelectionController } from '../selection-controller.mjs';
import { createSelectionTestLayout } from './selection-test-helpers.mjs';

// DE-RIBBON-FOLLOWS-OBJECT-SELECTION: an object selection survives the re-layout that an image command (rotation, wrap, size, alignment, alt text) causes.
// The text selection that rides with it is parked at the object's own block, which has no caret stop: the re-layout must NOT replace it with the first text
// position of the document (the ribbon reads that position, so it would turn into the formatting of the first paragraph / heading).

function fakeElement(attributes = {}) {
    const listeners = new Map();
    const attrs = new Map(Object.entries(attributes));
    return {
        style: {},
        children: [],
        className: '',
        addEventListener(type, handler) { listeners.set(type, handler); },
        removeEventListener(type) { listeners.delete(type); },
        dispatch(type, event) { listeners.get(type)?.(event); },
        setAttribute(name, value) { attrs.set(name, String(value)); },
        getAttribute(name) { return attrs.has(name) ? attrs.get(name) : null; },
        removeAttribute(name) { attrs.delete(name); },
        getBoundingClientRect() { return { left: 0, top: 0, width: 420, height: 720 }; },
        closest() { return this; },
        appendChild() {},
        remove() {},
        querySelectorAll() { return []; },
        focus() {},
    };
}

function imageBlock(rotation, rect = { x: 120, y: 400, width: 100, height: 80 }) {
    return {
        type: 'image',
        objectId: 'img-1',
        blockId: 'img-block-1',
        runId: 'img-run-1',
        pageIndex: 0,
        sequence: 99,
        rect,
        object: { objectId: 'img-1', kind: 'image', rotation },
    };
}

function createHarness() {
    const { layout, model } = createSelectionTestLayout();
    layout.blocks.push(imageBlock(0));
    const root = fakeElement();
    const pageElement = fakeElement({ 'data-page-index': '0', 'data-canvas-page-zoom-scale': '1' });
    root.closest = () => pageElement;
    pageElement.closest = () => pageElement;
    const doc = fakeElement();
    doc.createElement = () => fakeElement();
    const keyInput = fakeElement();
    const reports = [];
    const controller = createCanvasSelectionController({
        document: doc,
        canvasStack: { root, pages: new Map() },
        inputBridge: { input: keyInput, focus() {}, subscribe: () => () => {} },
        onSelectionChanged: state => reports.push(state),
    });
    controller.mount();
    controller.update(layout, model);
    // what an image command commits: the object summary with the focus parked at the object's own block
    controller.setSelection({
        anchor: { blockId: 'img-block-1', offset: 0 },
        focus: { blockId: 'img-block-1', offset: 0 },
        object: { objectId: 'img-1', blockId: 'img-block-1', runId: 'img-run-1', role: 'imageBlock', rotation: 0, wrapMode: 'Inline' },
    });
    reports.length = 0;
    return { controller, layout, model, reports, root, doc, keyInput, pageElement };
}

function relaidOut(layout, rotation) {
    // a rotation turns the bounding box, the block of the object is rebuilt with the new rect and rotation
    const swapped = rotation % 180 === 90;
    const rect = swapped ? { x: 140, y: 380, width: 80, height: 100 } : { x: 120, y: 400, width: 100, height: 80 };
    return { ...layout, blocks: layout.blocks.filter(block => block.type !== 'image').concat(imageBlock(rotation, rect)) };
}

for (const rotation of [0, 45, 90, 180]) {
    test(`the object selection and the text focus on its block survive a re-layout at ${rotation} degrees`, () => {
        const { controller, layout, model, reports } = createHarness();

        controller.update(relaidOut(layout, rotation), model);

        const selection = controller.getSelection();
        assert.equal(selection.object?.objectId, 'img-1', 'the object stays selected');
        assert.equal(selection.focus.blockId, 'img-block-1', 'the focus stays at the object block, not the first text position');
        assert.equal(selection.anchor.blockId, 'img-block-1');
        assert.equal(controller.getState().focus.blockId, 'img-block-1');
        assert.equal(reports.at(-1)?.focus?.blockId, 'img-block-1', 'the report the host reads is the object state, not a caret state');
        assert.equal(reports.at(-1)?.object?.objectId, 'img-1');
    });
}

test('the refreshed object carries the rotation of the new layout', () => {
    const { controller, layout, model } = createHarness();

    controller.update(relaidOut(layout, 90), model);

    assert.equal(controller.getSelection().object.rotation, 90);
});

test('an object that left the layout drops the parked focus: the caret falls back to the first text position', () => {
    const { controller, layout, model } = createHarness();
    const without = { ...layout, blocks: layout.blocks.filter(block => block.type !== 'image') };

    controller.update(without, model);

    assert.equal(controller.getSelection().focus.blockId, 'paragraph-1');
});

test('a caret in text is untouched by a re-layout', () => {
    const { controller, layout, model } = createHarness();
    controller.setSelection({ anchor: { blockId: 'paragraph-2', offset: 3 }, focus: { blockId: 'paragraph-2', offset: 3 } });

    controller.update(relaidOut(layout, 45), model);

    assert.equal(controller.getSelection().focus.blockId, 'paragraph-2');
    assert.equal(controller.getSelection().focus.offset, 3);
});

// What ends a parked focus: the reader's own gesture, or an object that is not the one the focus is parked at.

test('a click into text after a re-layout ends the object selection and puts the focus in the text', () => {
    const { controller, layout, model, root, doc, pageElement } = createHarness();
    controller.update(relaidOut(layout, 90), model);
    assert.equal(controller.getSelection().focus.blockId, 'img-block-1', 'precondition: the focus is parked');

    const point = { clientX: 80, clientY: 64, button: 0, detail: 1, target: pageElement, preventDefault() {} };
    root.dispatch('mousedown', point);
    doc.dispatch('mouseup', point);

    const selection = controller.getSelection();
    assert.equal(selection.object, undefined, 'the object selection is gone');
    assert.equal(selection.focus.blockId, 'paragraph-1', 'the focus is in the text that was clicked');
});

test('Escape ends the object selection and the next re-layout moves the parked focus to the first text position', () => {
    const { controller, layout, model, keyInput } = createHarness();
    controller.update(relaidOut(layout, 45), model);
    assert.equal(controller.getSelection().focus.blockId, 'img-block-1', 'precondition: the focus is parked');

    keyInput.dispatch('keydown', { key: 'Escape', ctrlKey: false, shiftKey: false, altKey: false, metaKey: false, preventDefault() {}, stopPropagation() {} });
    assert.equal(controller.getSelection().object, undefined, 'Escape clears the object selection');

    controller.update(relaidOut(layout, 45), model);

    assert.equal(controller.getSelection().focus.blockId, 'paragraph-1', 'no object, so the parked focus is a lost caret and falls back');
});

test('a focus parked on the block of picture A is still reset while picture B is the selected object', () => {
    const { controller, layout, model } = createHarness();
    const second = { ...imageBlock(0, { x: 120, y: 500, width: 90, height: 60 }), objectId: 'img-2', blockId: 'img-block-2', runId: 'img-run-2', object: { objectId: 'img-2', kind: 'image', rotation: 0 } };
    controller.setSelection({
        anchor: { blockId: 'img-block-1', offset: 0 },
        focus: { blockId: 'img-block-1', offset: 0 },
        object: { objectId: 'img-2', blockId: 'img-block-2', runId: 'img-run-2', role: 'imageBlock', rotation: 0, wrapMode: 'Inline' },
    });

    controller.update({ ...layout, blocks: [...layout.blocks, second] }, model);

    assert.equal(controller.getSelection().focus.blockId, 'paragraph-1', 'the parked focus belongs to the object it is parked at, not to any object');
});
