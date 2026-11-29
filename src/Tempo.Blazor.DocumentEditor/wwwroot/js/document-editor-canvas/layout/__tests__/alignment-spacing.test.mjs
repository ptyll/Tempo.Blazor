import assert from 'node:assert/strict';
import test from 'node:test';
import { layoutCanvasDocument } from '../pagination.mjs';

test('alignment, paragraph spacing, indents, and hanging indents affect line placement', () => {
    const layout = layoutCanvasDocument({
        documentId: 'phase-6-alignment-spacing',
        pageSettings: { width: 560, height: 760, marginTop: 60, marginRight: 60, marginBottom: 60, marginLeft: 60 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11, paragraphSpacingAfter: 6 },
        body: {
            blocks: [
                paragraph('left', 'Left aligned paragraph.', { alignment: 'left', spacingAfter: 12 }),
                paragraph('center', 'Centered paragraph.', { alignment: 'center', leftIndent: 18, rightIndent: 18, spacingBefore: 10, spacingAfter: 12 }),
                paragraph('right', 'Right aligned paragraph.', { alignment: 'right', firstLineIndent: 24, spacingAfter: 12 }),
                paragraph('hanging', 'Hanging indent continues on following wrapped lines with a stable left edge for readable list-like prose.', { alignment: 'left', leftIndent: 36, firstLineIndent: -18, spacingAfter: 0 }),
            ],
        },
    }, { fontMetrics: createDeterministicMetrics() });

    const blocks = new Map(layout.blocks.map(block => [block.blockId, block]));
    const leftLine = blocks.get('left').lines[0];
    const centerLine = blocks.get('center').lines[0];
    const rightLine = blocks.get('right').lines[0];
    const hangingLines = blocks.get('hanging').lines;

    assert.equal(leftLine.rect.x, 60);
    assert.ok(centerLine.rect.x > leftLine.rect.x);
    assert.ok(rightLine.rect.x > centerLine.rect.x);
    assert.ok(blocks.get('center').rect.y > blocks.get('left').rect.y + blocks.get('left').rect.height);
    assert.ok(hangingLines.length >= 2);
    assert.ok(hangingLines[0].rect.x < hangingLines[1].rect.x);
});

// Phase 18: the alignment shift reached the segments TWICE (materializeLineDraft shifted the live segment refs and the line breaker shifted them again), so the
// text of a centre / right aligned line was painted away from its caret stops: in a table cell right off the cell, the caret "at the left edge" of the text.
test('the caret stop of an aligned line sits at the glyph: segment x equals the caret x (+-1 px) for left, centre and right paragraphs', () => {
    const layout = layoutCanvasDocument({
        documentId: 'phase-18-aligned-caret',
        pageSettings: { width: 560, height: 760, marginTop: 60, marginRight: 60, marginBottom: 60, marginLeft: 60 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11, paragraphSpacingAfter: 6 },
        body: {
            blocks: [
                paragraph('left', 'Left aligned paragraph.', { alignment: 'left' }),
                paragraph('center', 'Centered paragraph.', { alignment: 'center' }),
                paragraph('right', 'Right aligned paragraph.', { alignment: 'right' }),
                paragraph('right-num', 'Right aligned by number.', { alignment: 2 }),
            ],
        },
    }, { fontMetrics: createDeterministicMetrics() });

    for (const block of layout.blocks) {
        const first = block.segments[0];
        const last = block.segments[block.segments.length - 1];
        const startStop = block.caretStops.find(stop => stop.offset === 0);
        const endStop = block.caretStops.reduce((best, stop) => (stop.offset >= best.offset ? stop : best), block.caretStops[0]);
        assert.ok(Math.abs(first.rect.x - startStop.rect.x) <= 1, `${block.blockId}: the text starts at x=${first.rect.x}, the caret at ${startStop.rect.x}`);
        assert.ok(Math.abs(last.rect.x + last.rect.width - endStop.rect.x) <= 1, `${block.blockId}: the text ends at ${last.rect.x + last.rect.width}, the end caret at ${endStop.rect.x}`);
        assert.ok(first.rect.x >= 60 - 0.5 && last.rect.x + last.rect.width <= 560 - 60 + 0.5, `${block.blockId}: the text stays inside the page body`);
    }

    const right = layout.blocks.find(block => block.blockId === 'right');
    assert.ok(Math.abs(right.segments.at(-1).rect.x + right.segments.at(-1).rect.width - 500) <= 1, 'a right aligned line ends at the right margin');
});

test('an RTL paragraph keeps its text at its caret stops (the engine lays it out left aligned today; the shift fix must not move it)', () => {
    const layout = layoutCanvasDocument({
        documentId: 'phase-18-rtl-caret',
        pageSettings: { width: 560, height: 760, marginTop: 60, marginRight: 60, marginBottom: 60, marginLeft: 60 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11, paragraphSpacingAfter: 6 },
        body: { blocks: [{ id: 'rtl', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'rtl-run', type: 'text', text: 'שלום עולם', marks: [] }] } }] },
    }, { fontMetrics: createDeterministicMetrics() });

    const block = layout.blocks.find(item => item.blockId === 'rtl');
    for (const segment of block.segments.filter(item => item.type !== 'space')) {
        const stop = block.caretStops.filter(item => item.offset === segment.start).sort((a, b) => Math.abs(a.rect.x - segment.rect.x) - Math.abs(b.rect.x - segment.rect.x))[0];
        assert.ok(Math.abs(stop.rect.x - segment.rect.x) <= 1.5, `segment at ${segment.rect.x} vs its caret stop at ${stop.rect.x}`);
    }
});

test('a centred line split by a float (two ranges) sits at its caret stops in BOTH ranges', () => {
    const layout = layoutCanvasDocument({
        documentId: 'phase-18-float-split-caret',
        pageSettings: { width: 600, height: 1200, marginTop: 48, marginRight: 48, marginBottom: 48, marginLeft: 48 },
        theme: { bodyFontFamily: 'Arial', bodyFontSize: 12, paragraphSpacingAfter: 10 },
        body: {
            blocks: [
                {
                    id: 'img', type: 'image', order: 1,
                    content: { type: 'image', image: { objectId: 'img', url: 'data:image/png;base64,iVBORw0KGgo=', layout: { kind: 1, wrapMode: 'Square', transform: { width: 100, height: 70 }, position: { x: 200, y: 0, verticalRelativeTo: 'paragraph' } } } },
                },
                paragraph('split', Array.from({ length: 12 }, () => 'centred words split by a float').join(' '), { alignment: 'center' }),
            ],
        },
    }, { fontMetrics: createDeterministicMetrics() });

    const block = layout.blocks.find(item => item.blockId === 'split');
    let split = 0;
    for (const line of block.lines) {
        if (new Set(line.segments.map(item => item.rangeIndex)).size > 1) {
            split += 1;
        }
    }
    for (const segment of block.segments.filter(item => item.type !== 'space')) {
        const stop = block.caretStops.filter(item => item.offset === segment.start).sort((a, b) => Math.abs(a.rect.x - segment.rect.x) - Math.abs(b.rect.x - segment.rect.x))[0];
        assert.ok(Math.abs(stop.rect.x - segment.rect.x) <= 1.5, `segment at ${segment.rect.x} vs its caret stop at ${stop.rect.x}`);
    }

    assert.ok(split >= 1 || block.lines.length > 1, 'the paragraph wraps around the float');
});

test('justify marks non-final lines with gap expansion metadata', () => {
    const layout = layoutCanvasDocument({
        documentId: 'phase-6-justify',
        pageSettings: { width: 420, height: 760, marginTop: 60, marginRight: 60, marginBottom: 60, marginLeft: 60 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11, paragraphSpacingAfter: 6 },
        body: {
            blocks: [
                paragraph('justify', 'Justified text spreads words across the measure while the final line remains natural.', { alignment: 'justify' }),
            ],
        },
    }, { fontMetrics: createDeterministicMetrics() });

    const lines = layout.blocks[0].lines;
    assert.ok(lines.length >= 2);
    assert.ok(lines.slice(0, -1).some(line => line.justify?.enabled === true));
});

function paragraph(id, text, paragraphProperties) {
    return {
        id,
        type: 'paragraph',
        order: id === 'left' ? 1 : id === 'center' ? 2 : id === 'right' ? 3 : 4,
        paragraphProperties,
        content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }] },
    };
}

function createDeterministicMetrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const text = String(request.text || '');
            return {
                width: Math.max(1, Array.from(text).reduce((sum, ch) => sum + (/\s/.test(ch) ? fontSize * 0.32 : fontSize * 0.52), 0)),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.25),
            };
        },
    };
}
