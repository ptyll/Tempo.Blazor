import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasCommandRuntime } from '../../commands/dispatcher.mjs';
import { layoutCanvasDocument } from '../../layout/pagination.mjs';
import { queryImageCommandState } from '../image-commands.mjs';

// Redesign plan 146c7e1b, phase 39: the alignment segments of the image inspector (Start / Center / End) must change what the document shows.
// An INLINE picture sits in the line of its paragraph, so the only thing that moves it is the paragraph's alignment (what Word does too); the
// inspector then reads the alignment back from the same place, so the checked segment follows the canvas instead of a stored value nobody paints.

const BODY_X = 72;
const BODY_WIDTH = 650;

test('setImagePosition on an inline picture in a paragraph aligns the PARAGRAPH, and the picture really moves on the page', () => {
    const { runtime, model } = mountInlineDrawing({ paragraphAlignment: 0 });
    const body = () => resolvedRect(model(), 'inline-img');
    const left = body();
    assert.equal(left.x, BODY_X, 'a left paragraph keeps the picture at the left edge of the text column');

    const result = runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Right' }).result;
    assert.equal(result.changed, true);
    assert.equal(paragraphOf(model(), 'inline-block').paragraphProperties.alignment, 2, 'the paragraph is right aligned');
    const right = body();
    assert.ok(right.x > left.x + 100, `the picture moved to the right (x ${left.x} -> ${right.x})`);

    runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Center' });
    const centre = body();
    assert.equal(paragraphOf(model(), 'inline-block').paragraphProperties.alignment, 1);
    assert.ok(centre.x > left.x && centre.x < right.x, `centred between the edges (x ${centre.x})`);

    runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Left' });
    assert.equal(paragraphOf(model(), 'inline-block').paragraphProperties.alignment, 0);
    assert.equal(body().x, BODY_X, 'back at the left edge');
});

test('an alignment that is already in force is not a change (no empty undo step)', () => {
    const { runtime } = mountInlineDrawing({ paragraphAlignment: 1 });

    const result = runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Center' }).result;
    assert.equal(result.changed, false);
});

test('the image state reports the alignment the PICTURE has: the paragraph\'s for an inline run, the layout\'s for a floating one', () => {
    const inline = mountInlineDrawing({ paragraphAlignment: 2 });
    assert.equal(summaryOf(inline, 'inline-img').horizontalAlignment, 'End');
    assert.equal(summaryOf(mountInlineDrawing({ paragraphAlignment: 1 }), 'inline-img').horizontalAlignment, 'Center');
    assert.equal(summaryOf(mountInlineDrawing({ paragraphAlignment: 0 }), 'inline-img').horizontalAlignment, 'Start');
    assert.equal(summaryOf(mountInlineDrawing({ paragraphAlignment: 3 }), 'inline-img').horizontalAlignment, 'Start', 'a justified line has no centre: start');

    const floating = mountInlineDrawing({ paragraphAlignment: 0, floatingAlignment: 2 });
    assert.equal(summaryOf(floating, 'inline-img').horizontalAlignment, 'End', 'a floating picture reads its own horizontal alignment');
});

test('an inline picture BLOCK honours Start (it used to stay centred whatever its alignment said)', () => {
    const start = resolvedRect(imageBlockModel(0), 'block-img');
    const centre = resolvedRect(imageBlockModel(1), 'block-img');
    const end = resolvedRect(imageBlockModel(2), 'block-img');

    assert.equal(start.x, BODY_X, 'Start = the left edge of the text column');
    assert.ok(centre.x > start.x && centre.x < end.x, 'Center sits between');
    assert.equal(Math.round(end.x + end.width), Math.round(BODY_X + BODY_WIDTH), 'End = the right edge of the text column');
});

test('resizing an inline picture BLOCK keeps its alignment (the rebuilt layout used to reset it to Left)', () => {
    let model = imageBlockModel(1);
    const runtime = createRuntime(() => model, next => { model = next; });
    const before = resolvedRect(model, 'block-img');

    runtime.execCommand('updateImageLayout', { objectId: 'block-img', width: 100, height: 60 });

    const after = resolvedRect(model, 'block-img');
    assert.equal(after.width, 100);
    assert.ok(Math.abs((after.x + after.width / 2) - (before.x + before.width / 2)) <= 1, 'still centred after the resize');
});

test('setImagePosition on an inline picture BLOCK stores the alignment on the picture and the canvas follows', () => {
    let model = imageBlockModel(1);
    const runtime = createRuntime(() => model, next => { model = next; });

    runtime.execCommand('setImagePosition', { objectId: 'block-img', horizontalPosition: 'Left' });
    assert.equal(resolvedRect(model, 'block-img').x, BODY_X);
    runtime.execCommand('setImagePosition', { objectId: 'block-img', horizontalPosition: 'Right' });
    const right = resolvedRect(model, 'block-img');
    assert.equal(Math.round(right.x + right.width), Math.round(BODY_X + BODY_WIDTH));
});

// Phase 39 fix round.

test('an inline picture with an explicit x of 0 (what a C#-authored picture serializes) is centred by a centred paragraph, not pinned to the left', () => {
    const model = inlineDrawingModel(1, null);
    const drawing = model.body.blocks[1].content.runs[0].drawing;
    drawing.layout.position.x = 0;
    drawing.layout.position.y = 0;

    const rect = resolvedRect(model, 'inline-img');
    assert.ok(rect.x > BODY_X + 100, `centred, not at the left edge (x ${rect.x})`);
});

test('the paragraph alignment is read in every spelling the model carries (a number, a camelCase or a Pascal string, a PascalCase property bag)', () => {
    const centre = resolvedRect(withParagraph({ alignment: 'center' }), 'inline-img').x;
    const centrePascal = resolvedRect(withParagraph({ Alignment: 'Center' }), 'inline-img').x;
    const right = resolvedRect(withParagraph({ alignment: 'right' }), 'inline-img').x;
    const left = resolvedRect(withParagraph({ alignment: 'left' }), 'inline-img').x;
    const pascalBag = resolvedRect(withParagraph({ Alignment: 2 }, 'ParagraphProperties'), 'inline-img').x;

    assert.equal(left, BODY_X);
    assert.ok(centre > left && centre < right);
    assert.equal(centrePascal, centre);
    assert.equal(pascalBag, right, 'a PascalCase ParagraphProperties bag is honoured too');
});

test('setImagePosition merges into a PascalCase ParagraphProperties bag instead of replacing it', () => {
    const { runtime, model } = mountFromModel(withParagraph({ Alignment: 0, LineSpacing: 1.5, LeftIndent: 12 }, 'ParagraphProperties'));

    runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Right' });

    const block = paragraphOf(model(), 'inline-block');
    assert.equal(block.paragraphProperties, undefined, 'no second, camelCase bag is created');
    assert.equal(block.ParagraphProperties.LineSpacing, 1.5, 'the other properties survive');
    assert.equal(block.ParagraphProperties.LeftIndent, 12);
    const alignment = block.ParagraphProperties.alignment ?? block.ParagraphProperties.Alignment;
    assert.equal(alignment, 2);
    assert.equal(Object.keys(block.ParagraphProperties).filter(key => key.toLowerCase() === 'alignment').length, 1, 'one alignment key, not two');
});

test('ONE undo restores both the paragraph alignment and the picture\'s own alignment', () => {
    const { runtime, model } = mountInlineDrawing({ paragraphAlignment: 0 });
    // the runtime normalises the model around a commit (styles, version): the blocks are what the command edits
    const blocks = () => JSON.stringify(model().body.blocks);
    const before = blocks();

    runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Right' });
    assert.notEqual(blocks(), before);
    assert.equal(paragraphOf(model(), 'inline-block').paragraphProperties.alignment, 2);
    runtime.execCommand('undo');

    assert.equal(blocks(), before, 'one undo step puts the paragraph AND the picture back');
});

test('an inline picture honours the left and right indents of its paragraph', () => {
    const indented = withParagraph({ alignment: 2, leftIndent: 36, rightIndent: 72 });
    const plain = withParagraph({ alignment: 2 });
    const a = resolvedRect(indented, 'inline-img');
    const b = resolvedRect(plain, 'inline-img');
    assert.ok(Math.abs((b.x - a.x) - indentPx(72)) <= 1, `right-aligned: the right indent pulls the picture in (x ${b.x} -> ${a.x})`);

    const leftIndented = resolvedRect(withParagraph({ alignment: 0, leftIndent: 36 }), 'inline-img');
    assert.ok(Math.abs(leftIndented.x - (BODY_X + indentPx(36))) <= 1, `left-aligned: the left indent pushes it right (x ${leftIndented.x})`);
});

test('the reading reflow keeps the paragraph alignment of an inline picture', () => {
    const layout = layoutCanvasDocument(withParagraph({ alignment: 2 }), { fontMetrics: metrics(), reflow: { width: 360, gutter: 16 } });
    const block = (layout.blocks || []).find(item => String(item.objectId || item.object?.objectId || '') === 'inline-img');
    assert.ok(block?.rect, 'the picture is laid out in the reflow');
    assert.ok(block.rect.x > 120, `right aligned in the column (x ${block.rect.x}, width ${block.rect.width})`);
    assert.ok(Math.abs(block.rect.x + block.rect.width - (360 - 16)) <= 2, 'at the right edge of the column');
});

test('a FLOATING picture with an explicit x drops the offset when an alignment is chosen (Word: align replaces posOffset)', () => {
    const { runtime, model } = mountInlineDrawing({ paragraphAlignment: 0, floatingAlignment: 0 });
    const drawing = () => model().body.blocks[1].content.runs[0].drawing;
    runtime.execCommand('updateImageLayout', { objectId: 'inline-img', x: 50, y: 20 });
    assert.equal(drawing().layout.position.x, 50);

    runtime.execCommand('setImagePosition', { objectId: 'inline-img', horizontalPosition: 'Right' });

    assert.equal(drawing().layout.position.x, undefined, 'the explicit x is gone');
    assert.equal(drawing().layout.position.y, 20, 'the vertical offset is not touched');
    assert.equal(drawing().layout.position.horizontalAlignment, 2);
    const rect = resolvedRect(model(), 'inline-img');
    assert.equal(Math.round(rect.x + rect.width), Math.round(BODY_X + BODY_WIDTH), 'the picture is at the right edge now');
    assert.equal(paragraphOf(model(), 'inline-block').paragraphProperties.alignment, 0, 'a floating picture never touches its paragraph');
});

function indentPx(points) {
    return points * (96 / 72);
}

function withParagraph(properties, key = 'paragraphProperties') {
    const model = inlineDrawingModel(0, null);
    const block = model.body.blocks[1];
    delete block.paragraphProperties;
    block[key] = properties;
    return model;
}

function mountFromModel(initial) {
    let model = initial;
    const runtime = createRuntime(() => model, next => { model = next; });
    return { runtime, model: () => model };
}

// ── fixtures ────────────────────────────────────────────────────────────────────────────────────────────────

function mountInlineDrawing({ paragraphAlignment, floatingAlignment = null }) {
    let model = inlineDrawingModel(paragraphAlignment, floatingAlignment);
    const runtime = createRuntime(() => model, next => { model = next; });
    return { runtime, model: () => model };
}

function createRuntime(getModel, setModel) {
    let selection = { anchor: { blockId: 'text', offset: 0 }, focus: { blockId: 'text', offset: 0 } };
    return createCanvasCommandRuntime({
        getModel,
        getSelection: () => selection,
        commit(change) {
            setModel(change.model);
            selection = change.selection;
        },
        history: createHistory(),
    });
}

function summaryOf(mounted, objectId) {
    const state = queryImageCommandState(mounted.model(), { object: { objectId }, anchor: { blockId: 'text', offset: 0 }, focus: { blockId: 'text', offset: 0 } });
    return state.image;
}

function paragraphOf(model, id) {
    return model.body.blocks.find(block => block.id === id);
}

function resolvedRect(model, objectId) {
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const block = (layout.blocks || []).find(item => String(item.objectId || item.object?.objectId || '') === objectId);
    assert.ok(block?.rect, `resolved rect for ${objectId}`);
    return { x: Number(block.rect.x), y: Number(block.rect.y), width: Number(block.rect.width) };
}

function inlineDrawingModel(paragraphAlignment, floatingAlignment) {
    const floating = floatingAlignment != null;
    return {
        documentId: 'phase-39-inline-alignment',
        body: {
            blocks: [
                { id: 'text', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'text-run', type: 'text', text: 'Intro' }] } },
                {
                    id: 'inline-block',
                    type: 'paragraph',
                    order: 2,
                    paragraphProperties: { alignment: paragraphAlignment },
                    content: {
                        type: 'paragraph',
                        runs: [{
                            id: 'inline-run',
                            type: 'drawing',
                            drawing: {
                                objectId: 'inline-img',
                                kind: 0,
                                source: 1,
                                assetId: 'asset-1',
                                size: { width: 156, height: 88, lockAspectRatio: true },
                                naturalSize: { width: 156, height: 88 },
                                layout: {
                                    kind: floating ? 1 : 0,
                                    anchor: { blockId: 'inline-block', offset: 0, moveWithText: floating },
                                    position: floating
                                        ? { horizontalRelativeTo: 2, verticalRelativeTo: 3, horizontalAlignment: floatingAlignment, verticalAlignment: 1 }
                                        : { horizontalRelativeTo: 2, verticalRelativeTo: 3, verticalAlignment: 1 },
                                    wrap: { mode: floating ? 1 : 0, distanceLeft: 12, distanceRight: 12, distanceTop: 8, distanceBottom: 8 },
                                    transform: { width: 156, height: 88, rotation: 0, lockAspectRatio: true },
                                    stacking: { zIndex: 0 },
                                },
                                metadata: {},
                            },
                        }],
                    },
                },
            ],
        },
    };
}

function imageBlockModel(alignment) {
    return {
        documentId: 'phase-39-image-block',
        body: {
            blocks: [
                { id: 'text', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'text-run', type: 'text', text: 'Intro' }] } },
                {
                    id: 'block-img',
                    type: 'image',
                    order: 2,
                    paragraphProperties: {},
                    content: {
                        type: 'image',
                        image: {
                            source: 1,
                            url: '',
                            assetId: 'asset-1',
                            altText: 'x',
                            size: { width: 156, height: 88, lockAspectRatio: true },
                            naturalSize: { width: 156, height: 88, lockAspectRatio: true },
                            alignment,
                            layout: {
                                kind: 0,
                                anchor: { blockId: 'block-img', offset: 0, moveWithText: false },
                                position: { horizontalRelativeTo: 2, verticalRelativeTo: 3, verticalAlignment: 1 },
                                wrap: { mode: 0, distanceLeft: 12, distanceRight: 12, distanceTop: 8, distanceBottom: 8 },
                                transform: { width: 156, height: 88, rotation: 0, lockAspectRatio: true },
                                stacking: { zIndex: 0 },
                            },
                        },
                    },
                },
            ],
        },
    };
}

function metrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const text = String(request.text || '');
            return { width: Math.max(1, text.length * fontSize * 0.5), ascent: fontSize * 0.8, descent: fontSize * 0.2, lineHeight: Math.ceil(fontSize * 1.25) };
        },
    };
}

function createHistory() {
    const undoStack = [];
    const redoStack = [];
    return {
        push(transaction) { undoStack.push(transaction); redoStack.length = 0; return this.snapshot(); },
        undo() { const t = undoStack.pop(); if (t) redoStack.push(t); return t || null; },
        redo() { const t = redoStack.pop(); if (t) undoStack.push(t); return t || null; },
        snapshot() { return { canUndo: undoStack.length > 0, canRedo: redoStack.length > 0, undoDepth: undoStack.length, redoDepth: redoStack.length }; },
    };
}
