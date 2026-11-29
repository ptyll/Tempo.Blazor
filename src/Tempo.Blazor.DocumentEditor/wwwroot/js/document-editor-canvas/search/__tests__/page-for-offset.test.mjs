import assert from 'node:assert/strict';
import test from 'node:test';
import { createPageResolver, resolvePageForOffset, resolvePagesForRequests } from '../page-for-offset.mjs';
import { firstRectForRange, rectOverlapsRange } from '../../render/text-rects.mjs';

// The display list's textRun commands carry the block id, the [start, end) offsets of the run inside the block's flattened text and the
// 0-based page index; the resolver answers with the 1-based page NUMBER of the line the offset sits on (the page "go to result" scrolls to).
function run(blockId, start, end, pageIndex) {
    return { type: 'textRun', blockId, start, end, pageIndex, x: 0, y: 0, width: 10, height: 12 };
}

const render = {
    displayList: {
        commands: [
            { type: 'rect', pageIndex: 0 },
            run('intro', 0, 30, 0),
            // A block that is split over a page break: the first line on page 1, the rest on page 2.
            run('split', 0, 40, 0),
            run('split', 40, 90, 1),
            run('later', 0, 20, 2),
            { type: 'field', blockId: 'later', start: 20, end: 24, pageIndex: 2, x: 0, y: 0, width: 4, height: 12 },
        ],
    },
};

test('a block on one page resolves to that 1-based page number', () => {
    assert.equal(resolvePageForOffset(render, 'intro', 0), 1);
    assert.equal(resolvePageForOffset(render, 'intro', 12), 1);
    assert.equal(resolvePageForOffset(render, 'later', 5), 3);
});

test('a block split over pages resolves to the page of the line the offset is on', () => {
    assert.equal(resolvePageForOffset(render, 'split', 10), 1);
    assert.equal(resolvePageForOffset(render, 'split', 60), 2);
});

test('an offset on the boundary belongs to the run that STARTS there (the line the match begins on)', () => {
    assert.equal(resolvePageForOffset(render, 'split', 39), 1);
    assert.equal(resolvePageForOffset(render, 'split', 40), 2);
});

test('the end of the block (past the last run) stays on the last page of the block', () => {
    assert.equal(resolvePageForOffset(render, 'split', 90), 2);
    assert.equal(resolvePageForOffset(render, 'later', 24), 3, 'a field run counts as text');
});

test('a block that is not laid out (or an empty request) is null, never page 0 or a guess', () => {
    assert.equal(resolvePageForOffset(render, 'unknown', 0), null);
    assert.equal(resolvePageForOffset(render, '', 0), null);
    assert.equal(resolvePageForOffset(render, 'intro', -1), null, 'a negative offset is no offset');
    assert.equal(resolvePageForOffset(render, 'intro', Number.NaN), null);
    assert.equal(resolvePageForOffset(null, 'intro', 0), null);
    assert.equal(resolvePageForOffset({}, 'intro', 0), null);
});

test('the layout rects are the fallback when the display list has no run offsets - a one-page block answers, a block over several pages is null', () => {
    const layoutOnly = {
        displayList: {
            commands: [],
            textRects: [
                { blockId: 'a', pageIndex: 1, rect: { x: 0, y: 0, width: 5, height: 5 } },
                { blockId: 'a', pageIndex: 1, rect: { x: 0, y: 9, width: 5, height: 5 } },
                { blockId: 'split', pageIndex: 0, rect: { x: 0, y: 0, width: 5, height: 5 } },
                { blockId: 'split', pageIndex: 1, rect: { x: 0, y: 0, width: 5, height: 5 } },
            ],
        },
    };
    // Layout rects carry no offsets: all of them on one page name it, rects on several pages cannot say where an offset is - null, not the first page.
    assert.equal(resolvePageForOffset(layoutOnly, 'a', 3), 2);
    assert.equal(resolvePageForOffset(layoutOnly, 'split', 3), null);
});

test('the page is the one go-to-result scrolls to: the FIRST run that overlaps the whole match, so a match that starts before a page break names the earlier page', () => {
    // 'split' = [0,40) on page 1 and [40,90) on page 2: a match of 5 characters at 38 touches both runs, the first one wins.
    assert.equal(resolvePageForOffset(render, 'split', 38, 5), 1);
    assert.equal(resolvePageForOffset(render, 'split', 40, 5), 2);
    assert.equal(resolvePageForOffset(render, 'split', 41, 3), 2);
});

test('a match in a gap between runs (no overlapping run) falls back to the last run that starts at or before it', () => {
    const gapped = { displayList: { commands: [run('g', 0, 10, 0), run('g', 12, 20, 1)] } };
    assert.equal(resolvePageForOffset(gapped, 'g', 10, 1), 1, 'the gap belongs to the run before it');
    assert.equal(resolvePageForOffset(gapped, 'g', 11, 1), 1);
    assert.equal(resolvePageForOffset(gapped, 'g', 12, 1), 2);
});

test('a block repeated on every page (a header) resolves to the FIRST page it is on', () => {
    const repeated = { displayList: { commands: [run('hdr', 0, 12, 0), run('hdr', 0, 12, 1), run('hdr', 0, 12, 2)] } };
    assert.equal(resolvePageForOffset(repeated, 'hdr', 3, 2), 1);
});

test('the overlap predicate is ONE function: go-to-result (firstRectForRange) and the page resolver agree on every offset', () => {
    const rects = [run('split', 0, 40, 0), run('split', 40, 90, 1), run('later', 0, 20, 2)];
    for (const offset of [0, 10, 38, 39, 40, 60, 89]) {
        const rect = firstRectForRange(rects, 'split', offset, offset + 3);
        assert.equal(resolvePageForOffset({ displayList: { commands: rects } }, 'split', offset, 3), rect.pageIndex + 1, `offset ${offset}`);
    }
    assert.equal(rectOverlapsRange(run('x', 5, 9, 0), 'x', 9, 10), false, 'a run that ends where the range starts does not overlap it');
    assert.equal(rectOverlapsRange(run('x', 5, 9, 0), 'y', 5, 9), false, 'another block never overlaps');
    assert.equal(rectOverlapsRange(run('x', 5, 9, 0), 'x', 6, 6), true, 'an empty range counts as one character');
});

test('a batch resolves each request, null for the unknown, in the order given - with one index over the render', () => {
    const answers = resolvePagesForRequests(render, [
        { blockId: 'split', offset: 60, length: 4 },
        { blockId: 'nope', offset: 0 },
        { blockId: 'intro', offset: 0 },
        null,
        { blockId: 'later' },
    ]);
    assert.deepEqual(answers, [2, null, 1, null, null]);
});

test('the resolver is built once and answers many offsets (a large result set)', () => {
    const commands = [];
    for (let block = 0; block < 2000; block += 1) {
        commands.push(run(`b${block}`, 0, 50, Math.floor(block / 50)));
    }
    const resolver = createPageResolver({ displayList: { commands } });
    assert.equal(resolver.resolve('b0', 0), 1);
    assert.equal(resolver.resolve('b1999', 49), 40);
    assert.equal(resolver.resolve('b1999', 50), 40, 'past the run stays on the block\'s last page');
});
