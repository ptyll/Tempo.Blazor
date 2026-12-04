import { strict as assert } from 'node:assert';
import { test } from 'node:test';
import { createCanvasProofingSquiggleOverlay } from '../squiggle-overlay.mjs';
import { canvasPaletteFallback } from '../../render/canvas-palette.mjs';

// Redesign plan 146c7e1b, phase 15: the spelling squiggle is painted in the colour of the palette (a token), not in a literal of the painter, and it is
// painted again - from the last snapshot, without a layout - when the palette changes (a theme flip).

function fakeElement() {
    const children = [];
    const element = {
        style: {},
        children,
        className: '',
        setAttribute() {},
        appendChild(child) { children.push(child); return child; },
        replaceChildren() { children.length = 0; },
        querySelector() { return null; },
    };
    return element;
}

function createHarness(palette) {
    const strokes = [];
    const context = {
        strokeStyle: '',
        lineWidth: 0,
        save() {},
        restore() {},
        beginPath() {},
        moveTo() {},
        lineTo() {},
        stroke() { strokes.push(this.strokeStyle); },
        clearRect() {},
    };
    const diagnostics = { getContext: () => context, width: 400, height: 400 };
    const page = {
        pageElement: fakeElement(),
        layout: { width: 400, height: 400 },
        layers: new Map([['diagnostics', diagnostics]]),
    };
    const root = fakeElement();
    const canvasStack = { root, pages: new Map([['0', page]]) };
    const doc = { createElement: () => fakeElement() };
    const overlay = createCanvasProofingSquiggleOverlay({ document: doc, canvasStack, getPalette: palette ? () => palette.value : undefined });
    const snapshot = { revision: 3, diagnostics: [{ id: 'd1', blockId: 'b1', start: 0, end: 5, word: 'wrngg', suggestions: [] }] };
    const render = { commands: [{ type: 'textRun', blockId: 'b1', start: 0, end: 5, pageIndex: 0, x: 10, y: 10, width: 50, height: 16 }] };
    return { overlay, strokes, snapshot, render };
}

test('the squiggle is stroked in the palette colour', () => {
    const palette = { value: { squiggleSpelling: 'rgb(220, 38, 38)' } };
    const { overlay, strokes, snapshot, render } = createHarness(palette);

    overlay.update(snapshot, render);

    assert.deepEqual(strokes, ['rgb(220, 38, 38)']);
});

test('without a palette the squiggle keeps the colour the engine always had (the palette fallback)', () => {
    const { overlay, strokes, snapshot, render } = createHarness(null);

    overlay.update(snapshot, render);

    assert.deepEqual(strokes, [canvasPaletteFallback('squiggleSpelling')]);
});

test('repaint() paints the last snapshot again in the NEW palette colour, without a new analysis', () => {
    const palette = { value: { squiggleSpelling: 'rgb(220, 38, 38)' } };
    const { overlay, strokes, snapshot, render } = createHarness(palette);
    overlay.update(snapshot, render);
    strokes.length = 0;

    palette.value = { squiggleSpelling: 'rgb(248, 113, 113)' };
    overlay.repaint();

    assert.deepEqual(strokes, ['rgb(248, 113, 113)']);
    assert.equal(overlay.snapshot().squiggleCount, 1, 'the hit areas of the squiggles are unchanged');
});

test('repaint() before any update paints nothing and does not throw', () => {
    const { overlay, strokes } = createHarness(null);
    assert.doesNotThrow(() => overlay.repaint());
    assert.deepEqual(strokes, []);
});

test('the squiggle overlay source carries no colour literal (the palette owns the fallback)', async () => {
    const { readFile } = await import('node:fs/promises');
    const source = await readFile(new URL('../squiggle-overlay.mjs', import.meta.url), 'utf8');
    assert.doesNotMatch(source, /#[0-9a-fA-F]{3,8}\b|rgba?\(/);
});
