import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { createCanvasSelectionController } from '../selection-controller.mjs';
import { createSelectionTestLayout } from './selection-test-helpers.mjs';
import { layoutCanvasDocument } from '../../layout/pagination.mjs';
import { canvasPaletteVar } from '../../render/canvas-palette.mjs';

// Redesign plan 146c7e1b, phase 15: the selection chrome has ONE painter - the DOM overlay - and its colours are design tokens written as var(--tm-document-canvas-*).
// The selection-caret <canvas> layer carries nothing the DOM does not already show (a selection used to read darker than its 0.28 fill because both painted it),
// and the controller injects no forced-colors stylesheet of its own: the tokens are redeclared for forced colors in the chrome stylesheet.

function fakeElement(attributes = {}) {
    const listeners = new Map();
    const attrs = new Map(Object.entries(attributes));
    const element = {
        style: {},
        children: [],
        className: '',
        parentNode: null,
        addEventListener(type, handler) { listeners.set(type, handler); },
        removeEventListener(type) { listeners.delete(type); },
        setAttribute(name, value) { attrs.set(name, String(value)); },
        getAttribute(name) { return attrs.has(name) ? attrs.get(name) : null; },
        removeAttribute(name) { attrs.delete(name); },
        appendChild(child) { child.parentNode = element; element.children.push(child); return child; },
        removeChild(child) { element.children.splice(element.children.indexOf(child), 1); },
        replaceChildren() { element.children.length = 0; },
        getBoundingClientRect() { return { left: 0, top: 0, width: 420, height: 720 }; },
        closest() { return element; },
        focus() {},
    };
    return element;
}

function walk(element, visit) {
    for (const child of element.children) {
        visit(child);
        walk(child, visit);
    }
}

function createHarness(fixture = createSelectionTestLayout()) {
    const { layout, model } = fixture;
    const root = fakeElement();
    const pageElement = fakeElement({ 'data-page-index': '0', 'data-canvas-page-zoom-scale': '1' });
    const overlayCalls = [];
    const overlayContext = new Proxy({}, {
        get: (target, name) => (name === 'save' || name === 'restore' ? () => {} : (...args) => overlayCalls.push([name, ...args])),
        set: (target, name, value) => { overlayCalls.push(['set', name, value]); return true; },
    });
    const page = {
        pageElement,
        layout: { width: 420, height: 720 },
        layers: new Map([['selection-caret', { getContext: () => overlayContext }]]),
    };
    const injected = [];
    const doc = fakeElement();
    doc.head = { appendChild: node => injected.push(node) };
    doc.getElementById = () => null;
    doc.createElement = () => fakeElement();
    const controller = createCanvasSelectionController({
        document: doc,
        canvasStack: { root, pages: new Map([['0', page]]) },
        inputBridge: { input: fakeElement(), focus() {}, subscribe: () => () => {} },
    });
    controller.mount();
    controller.update(layout, model);
    return { controller, layout, model, pageElement, overlayCalls, injected };
}

function overlayElements(pageElement) {
    const found = [];
    walk(pageElement, element => found.push(element));
    return found;
}

test('a range selection is ONE DOM rectangle per line painted with the selection-fill token, and nothing is drawn on the canvas layer', () => {
    const { controller, pageElement, overlayCalls } = createHarness();
    controller.setSelection({ anchor: { blockId: 'paragraph-1', offset: 2 }, focus: { blockId: 'paragraph-1', offset: 40 } });

    const rects = overlayElements(pageElement).filter(element => element.getAttribute?.('data-canvas-selection-rect') === 'true');
    assert.ok(rects.length >= 1);
    for (const rect of rects) {
        assert.equal(rect.style.background, canvasPaletteVar('selectionFill'));
    }

    assert.deepEqual(overlayCalls, [], 'the selection-caret canvas is not a second painter of the selection');
});

test('a collapsed selection paints one caret (the DOM one, which blinks) with the caret token and nothing on the canvas', () => {
    const { controller, pageElement, overlayCalls } = createHarness();
    controller.setSelection({ anchor: { blockId: 'paragraph-1', offset: 4 }, focus: { blockId: 'paragraph-1', offset: 4 } });

    const carets = overlayElements(pageElement).filter(element => element.getAttribute?.('data-canvas-caret') === 'true');
    assert.equal(carets.length, 1);
    assert.equal(carets[0].style.background, canvasPaletteVar('caret'));
    assert.deepEqual(overlayCalls, []);
});

test('the IME composition underline is the DOM element in the composition-underline token', () => {
    const { controller, pageElement, overlayCalls } = createHarness();
    controller.setSelection({ anchor: { blockId: 'paragraph-1', offset: 4 }, focus: { blockId: 'paragraph-1', offset: 4 } });
    controller.setCompositionRange({ anchor: { blockId: 'paragraph-1', offset: 2 }, focus: { blockId: 'paragraph-1', offset: 8 } });

    const underline = overlayElements(pageElement).find(element => element.getAttribute?.('data-canvas-composition-underline') === 'true');
    assert.ok(underline);
    assert.equal(underline.style.background, canvasPaletteVar('compositionUnderline'));
    assert.deepEqual(overlayCalls, []);
});

test('the controller injects no stylesheet of its own: forced colors are the tokens redeclared in the chrome sheet, not an !important rule', () => {
    const { injected } = createHarness();
    assert.deepEqual(injected, []);
});

test('the controller source carries no colour literal and no !important', () => {
    const source = readFileSync(new URL('../selection-controller.mjs', import.meta.url), 'utf8');
    assert.equal(/#[0-9a-fA-F]{3,8}\b/.test(source), false, 'a hex colour');
    assert.equal(/rgba?\(/.test(source), false, 'an rgb() colour');
    assert.equal(/!important/.test(source), false, 'an !important');
});

// ── a cell range is ONE chrome: the cell washes, not the text rectangles of the lines inside them ──

function tableFixture() {
    const cell = (id, text) => ({
        id, columnSpan: 1, rowSpan: 1, isHeader: false, merge: { isOrigin: true }, verticalAlignment: 'top', padding: 6,
        blocks: [{ id: `${id}-p`, type: 'paragraph', order: 1, paragraphProperties: { alignment: 0, lineSpacing: 1.1 }, content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }] } }],
    });
    const model = {
        documentId: 'p15-cell-range',
        pageSettings: { width: 720, height: 960, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11 },
        body: { blocks: [{ id: 'table-p15', type: 'table', order: 1, content: { type: 'table', table: { layout: { cellPadding: 6 }, rows: [
            { id: 'row-1', cells: [cell('t-r1c1', 'Header A'), cell('t-r1c2', 'Header B')] },
            { id: 'row-2', cells: [cell('t-r2c1', 'Wrapped value for the left cell'), cell('t-r2c2', 'Right value')] },
        ] } } }] },
    };
    const metrics = { measureRun: request => ({ width: Math.max(1, String(request.text || '').length * (Number(request.fontSize) || 16) * 0.52), ascent: 9, descent: 3, lineHeight: 14 }) };
    return { model, layout: layoutCanvasDocument(model, { fontMetrics: metrics }) };
}

test('while a cell range is active the cell washes are the chrome and the text rectangles inside them are skipped (they stacked an alpha on the wash)', () => {
    const { controller, pageElement } = createHarness(tableFixture());
    controller.setSelection({ anchor: { blockId: 't-r1c1-p', offset: 2 }, focus: { blockId: 't-r2c2-p', offset: 3 } });

    const found = overlayElements(pageElement);
    assert.ok(found.filter(element => element.getAttribute?.('data-canvas-table-cell-selection') === 'true').length >= 4, 'the range washes the four cells');
    assert.equal(found.filter(element => element.getAttribute?.('data-canvas-selection-rect') === 'true').length, 0, 'no text rectangle on top of the washes');
});

test('a text selection inside ONE cell is not a cell range: its text rectangles stay', () => {
    const { controller, pageElement } = createHarness(tableFixture());
    controller.setSelection({ anchor: { blockId: 't-r2c1-p', offset: 0 }, focus: { blockId: 't-r2c1-p', offset: 7 } });

    const found = overlayElements(pageElement);
    assert.equal(found.filter(element => element.getAttribute?.('data-canvas-table-cell-selection') === 'true').length, 0);
    assert.ok(found.filter(element => element.getAttribute?.('data-canvas-selection-rect') === 'true').length >= 1);
});
