import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasStack } from '../canvas-stack.mjs';
import { CANVAS_UNALLOCATED_LAYER_KINDS } from '../layers.mjs';

// Phase 15 fix round: the DOM overlay is the only painter of the selection chrome, so the selection-caret canvas of every page is an empty element kept for
// the layer contract (the data-canvas-layer hook, the layer constants and filters). It must cost nothing: no backing store (0 x 0), no clear on every repaint,
// and a page whose other layers are in sync must not count as "backing store changed" only because of it.

const layout = { pageSettings: { width: 794, height: 1123, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 } };
const model = {
    documentId: 'p15-selection-layer',
    body: { blocks: [{ id: 'p0', type: 'paragraph', content: { runs: [{ id: 'p0-run', type: 'text', text: 'One paragraph on one page.' }] } }] },
};

function layers(root) {
    const found = [];
    const walk = node => { for (const child of node.children || []) { if (child.getAttribute?.('data-canvas-layer')) found.push(child); walk(child); } };
    walk(root);
    return found;
}

test('the selection-caret layer is declared unallocated, the painted layers are not', () => {
    assert.deepEqual([...CANVAS_UNALLOCATED_LAYER_KINDS], ['selection-caret']);
});

test('the selection-caret canvas has no backing store, and is never configured or cleared on a render or a repaint', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    const root = stack.mount(document.createElement('main'));

    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 } });
    stack.repaint({ viewport: { scrollTop: 0, height: 900 } });

    const selection = layers(root).filter(canvas => canvas.getAttribute('data-canvas-layer') === 'selection-caret');
    const content = layers(root).filter(canvas => canvas.getAttribute('data-canvas-layer') === 'content');
    assert.ok(selection.length >= 1 && content.length >= 1);
    for (const canvas of selection) {
        assert.equal(canvas.width, 0, 'no pixel buffer');
        assert.equal(canvas.height, 0);
        assert.deepEqual(canvas.context.calls, [], 'never cleared');
    }

    for (const canvas of content) {
        assert.ok(canvas.width > 0 && canvas.height > 0, 'the painted layers keep their backing store');
    }
});

test('a second render of an unchanged page does not repaint it because of the empty layer', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    const root = stack.mount(document.createElement('main'));
    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 } });
    const content = layers(root).find(canvas => canvas.getAttribute('data-canvas-layer') === 'content');
    content.context.calls.length = 0;

    stack.repaint({ viewport: { scrollTop: 0, height: 900 } });

    assert.deepEqual(content.context.calls.filter(call => call.name === 'clearRect'), [], 'the content layer was not cleared again: the page is in sync');
});

// Fáze 16 fix round (the AutoFit_* regression of phase 15): the empty layer is still a flow child of the page, so its CSS box must follow the page's zoom -
// at 0.8 it was left at the unscaled 794 x 1123 and made the page wider than the fitted column (a horizontal scroll). Only the BACKING STORE stays 0 x 0.
test('the unallocated layer follows the zoomed CSS box of the page while its backing store stays empty', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 2 });
    const root = stack.mount(document.createElement('main'));
    const viewState = { zoom: { scale: 0.8 } };

    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 }, viewState });
    stack.repaint({ viewport: { scrollTop: 0, height: 900 }, viewState });

    const selection = layers(root).find(canvas => canvas.getAttribute('data-canvas-layer') === 'selection-caret');
    const content = layers(root).find(canvas => canvas.getAttribute('data-canvas-layer') === 'content');
    assert.equal(content.style.width, '635.2px', 'the painted layer is the zoomed box');
    assert.equal(selection.style.width, content.style.width, 'the empty layer has the same zoomed width');
    assert.equal(selection.style.height, content.style.height, 'and the same zoomed height');
    assert.equal(selection.width, 0);
    assert.equal(selection.height, 0, 'the backing store is still not allocated');
    assert.deepEqual(selection.context.calls, [], 'and never configured or cleared');
});

function createFakeDocument() {
    return {
        createElement(tagName) {
            const normalized = String(tagName).toUpperCase();
            return normalized === 'CANVAS' ? new FakeCanvasElement(this) : new FakeElement(this, normalized);
        },
    };
}

class FakeElement {
    constructor(ownerDocument, tagName) {
        this.ownerDocument = ownerDocument;
        this.tagName = tagName;
        this.children = [];
        this.attributes = new Map();
        this.style = {};
        this.parentNode = null;
        this.className = '';
        this.textContent = '';
    }

    appendChild(child) {
        child.parentNode = this;
        this.children.push(child);
        return child;
    }

    insertBefore(child, reference) {
        child.parentNode = this;
        const index = this.children.indexOf(reference);
        if (index < 0) {
            this.children.push(child);
        } else {
            this.children.splice(index, 0, child);
        }

        return child;
    }

    removeChild(child) {
        this.children = this.children.filter(item => item !== child);
        child.parentNode = null;
        return child;
    }

    remove() {
        this.parentNode?.removeChild(this);
    }

    replaceChildren(...children) {
        for (const child of this.children) {
            child.parentNode = null;
        }

        this.children = [];
        for (const child of children) {
            this.appendChild(child);
        }
    }

    setAttribute(name, value) {
        this.attributes.set(String(name), String(value));
    }

    removeAttribute(name) {
        this.attributes.delete(String(name));
    }

    getAttribute(name) {
        return this.attributes.has(String(name)) ? this.attributes.get(String(name)) : null;
    }

    querySelector(selector) {
        const testId = String(selector || '').match(/^\[data-testid="([^"]+)"\]$/)?.[1];
        return testId ? findOne(this, node => node.getAttribute?.('data-testid') === testId) : null;
    }
}

class FakeCanvasElement extends FakeElement {
    constructor(ownerDocument) {
        super(ownerDocument, 'CANVAS');
        this.width = 0;
        this.height = 0;
        this.context = new RecordingContext();
    }

    getContext(type) {
        assert.equal(type, '2d');
        return this.context;
    }
}

class RecordingContext {
    constructor() {
        this.calls = [];
    }

    save() {}
    restore() {}
    beginPath() {}
    rect() {}
    clip() {}
    clearRect() { this.calls.push({ name: 'clearRect' }); }
    fillRect() {}
    strokeRect() {}
    fillText() {}
    measureText(text) { return { width: String(text).length * 7 }; }
    setTransform() {}
    translate() {}
    scale() {}
    rotate() {}
    set fillStyle(_value) {}
    get fillStyle() { return '#000'; }
    set strokeStyle(_value) {}
    get strokeStyle() { return '#000'; }
    set font(_value) {}
    get font() { return '12px Arial'; }
    set textBaseline(_value) {}
    set textAlign(_value) {}
    set globalAlpha(_value) {}
    get globalAlpha() { return 1; }
    set lineWidth(_value) {}
}

function findOne(node, predicate) {
    for (const child of node.children || []) {
        if (predicate(child)) {
            return child;
        }

        const nested = findOne(child, predicate);
        if (nested) {
            return nested;
        }
    }

    return null;
}
