import assert from 'node:assert/strict';
import test from 'node:test';
import { layoutCanvasDocument } from '../../layout/pagination.mjs';
import { normalizeReflowOptions } from '../../layout/reflow.mjs';
import { captureBlockAnchor, firstBlockOfPage, pageOfBlock, pageTopsOf, resolveBlockAnchor } from '../reflow-anchor.mjs';

// Phase 31: the reading position survives a relayout (rotation, resize, the way in and out of the reflow) by naming the BLOCK at the top of the view.

test('pageTopsOf: the CSS top of every page from the heights, scale, gap and padding', () => {
    assert.deepEqual(pageTopsOf([{ height: 100 }, { height: 50 }, { height: 10 }], 2, 0, 12), [12, 212, 312]);
    assert.deepEqual(pageTopsOf([{ height: 100 }, { height: 100 }], 0.5, 24, 24), [24, 98]);
});

test('capture and resolve in the SAME layout agree: the anchor resolves to the offset it was taken at', () => {
    const geometry = galley(374);
    for (const offsetY of [40, 300, 1234, 4000]) {
        const anchor = captureBlockAnchor({ ...geometry, offsetY });
        assert.ok(anchor.blockId, `an anchor at ${offsetY}`);
        const resolved = resolveBlockAnchor(geometry, anchor);
        assert.ok(Math.abs(resolved - offsetY) <= 1.5, `resolved ${resolved} vs ${offsetY}`);
    }
});

test('the anchor survives another column width: the same block ends up at (about) the same place in its text', () => {
    const wide = galley(374);
    const offsetY = 1500;
    const anchor = captureBlockAnchor({ ...wide, offsetY });

    const narrow = galley(300);
    const resolved = resolveBlockAnchor(narrow, anchor);
    assert.ok(resolved !== null);
    const atResolved = captureBlockAnchor({ ...narrow, offsetY: resolved });
    assert.equal(atResolved.blockId, anchor.blockId, 'the same block is at the top of the narrower layout');
    assert.ok(Math.abs(atResolved.fraction - anchor.fraction) < 0.08, `fraction ${atResolved.fraction} vs ${anchor.fraction}`);
    assert.ok(resolved > offsetY, 'a narrower column is longer: the same block is further down');
});

test('the anchor survives the text scale: a larger scale puts the block at a larger CSS offset', () => {
    const layout = galley(374);
    const anchor = captureBlockAnchor({ ...layout, offsetY: 900 });
    const scaled = resolveBlockAnchor({ ...layout, scale: 2 }, anchor);
    assert.ok(Math.abs(scaled - (900 - 12) * 2 - 12) < 4, `scaled offset ${scaled}`);
});

test('the top of the document keeps its lead: a view edge above the first block restores above it, not at it', () => {
    const layout = galley(374);
    const anchor = captureBlockAnchor({ ...layout, offsetY: 0 });
    assert.equal(anchor.fraction, 0);
    assert.ok(anchor.leadPx > 0, 'the first block starts below the view edge (the root padding and the top inset)');
    assert.ok(Math.abs(resolveBlockAnchor(layout, anchor) - 0) <= 1);
});

test('a block that is not laid out gives no position, an empty layout gives no anchor', () => {
    const layout = galley(374);
    assert.equal(resolveBlockAnchor(layout, { blockId: 'no-such-block', fraction: 0.5 }), null);
    assert.equal(resolveBlockAnchor(layout, null), null);
    assert.equal(captureBlockAnchor({ blocks: [], pages: [], offsetY: 10 }), null);
});

test('a paragraph that continues on the next chunk is one extent: its fraction runs over the fragments', () => {
    const layout = galley(374, { chunkHeight: 260 });
    const split = layout.blocks.filter(block => block.type !== 'table').reduce((acc, block) => {
        acc[block.blockId] = (acc[block.blockId] || 0) + 1;
        return acc;
    }, {});
    const blockId = Object.keys(split).find(id => split[id] > 1);
    assert.ok(blockId, 'precondition: a paragraph straddles a seam');

    const tops = pageTopsOf(layout.pages, 1, 0, 12);
    const fragments = layout.blocks.filter(block => block.blockId === blockId);
    const second = fragments[1];
    const offsetY = tops[second.pageIndex] + second.rect.y + 1;
    const anchor = captureBlockAnchor({ ...layout, offsetY });
    assert.equal(anchor.blockId, blockId);
    const firstShare = fragments[0].rect.height / fragments.reduce((sum, fragment) => sum + fragment.rect.height, 0);
    assert.ok(anchor.fraction >= firstShare - 0.001, `the second fragment is past the first (fraction ${anchor.fraction}, the first is ${firstShare})`);
    assert.ok(Math.abs(resolveBlockAnchor(layout, anchor) - offsetY) <= 1.5);
});

test('pageOfBlock / firstBlockOfPage read a PAGED layout: where a block starts and what a page starts with', () => {
    const model = documentModel();
    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    assert.equal(pageOfBlock(paged.blocks, 'p0'), 0);
    assert.ok(pageOfBlock(paged.blocks, 'p59') >= 1);
    assert.equal(pageOfBlock(paged.blocks, 'missing'), null);
    assert.equal(firstBlockOfPage(paged.blocks, 0), 'heading');
    const second = firstBlockOfPage(paged.blocks, 1);
    assert.ok(second && second !== 'heading');
    assert.equal(pageOfBlock(paged.blocks, second), 1, 'the first block of page 1 starts on page 1');
    assert.equal(firstBlockOfPage(paged.blocks, 99), null);
});

function galley(width, extra = {}) {
    const layout = layoutCanvasDocument(documentModel(), {
        fontMetrics: metrics(),
        reflow: normalizeReflowOptions({ width, gutter: 20, chunkHeight: 800, ...extra }),
    });
    return { blocks: layout.blocks, pages: layout.pages, scale: 1, gap: 0, padding: 12 };
}

function documentModel() {
    const blocks = [{ id: 'heading', sectionId: 's1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'h-run', type: 'text', text: 'Project Aurora', marks: [] }] } }];
    for (let index = 0; index < 60; index += 1) {
        blocks.push({
            id: `p${index}`,
            sectionId: 's1',
            type: 'paragraph',
            order: index + 2,
            content: { type: 'paragraph', runs: [{ id: `p${index}-run`, type: 'text', text: `Paragraph ${index}: ${Array.from({ length: 6 }, () => 'the parties agree to the stated terms and conditions').join(', ')}.`, marks: [] }] },
        });
    }

    return {
        documentId: 'reflow-anchor',
        pageSettings: { width: 794, height: 1123, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 16, paragraphSpacingAfter: 8 },
        sections: [{ id: 's1', blocks }],
        body: { blocks },
    };
}

function metrics() {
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
