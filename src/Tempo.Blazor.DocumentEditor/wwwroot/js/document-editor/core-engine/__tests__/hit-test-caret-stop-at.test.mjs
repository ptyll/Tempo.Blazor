import assert from 'node:assert/strict';
import test from 'node:test';
import { caretStopAt } from '../hit-test.mjs';

// Phase 18 (typing cost on a long document): caretStopAt flattened the caret stops of EVERY block of the document (hundreds of thousands of stops on a 640
// paragraph document, per call, several calls per key) before it looked for one offset of one block. It must look only at the blocks of that blockId.

function block(blockId, offsets, reads) {
    const stops = offsets.map((offset, index) => ({ blockId, offset, lineId: `${blockId}-line-${index > 2 ? 1 : 0}`, affinity: 'after', rect: { x: offset * 7, y: 0, width: 1, height: 18 } }));
    return {
        blockId,
        get caretStops() {
            reads.push(blockId);
            return stops;
        },
    };
}

test('caretStopAt reads the caret stops of the blocks of that blockId only', () => {
    const reads = [];
    const layout = { blocks: Array.from({ length: 40 }, (_, index) => block(`b${index}`, [0, 1, 2, 3, 4], reads)) };

    const stop = caretStopAt(layout, { blockId: 'b17', offset: 3 });

    assert.equal(stop.blockId, 'b17');
    assert.equal(stop.offset, 3);
    assert.deepEqual([...new Set(reads)], ['b17'], 'the other 39 blocks were never opened');
});

test('a block split over several fragments (a paragraph across pages) is found in every fragment, and the lineId / affinity rules still apply', () => {
    const reads = [];
    const first = block('split', [0, 1, 2, 3], reads);
    const second = { blockId: 'split', caretStops: [{ blockId: 'split', offset: 3, lineId: 'split-next-line', affinity: 'after', rect: { x: 0, y: 40, width: 1, height: 18 } }] };
    const layout = { blocks: [block('other', [0, 1], reads), first, second] };

    assert.equal(caretStopAt(layout, { blockId: 'split', offset: 3, lineId: 'split-next-line' }).rect.y, 40, 'the requested visual line wins');
    assert.equal(caretStopAt(layout, { blockId: 'split', offset: 1 }).offset, 1);
    assert.equal(caretStopAt(layout, { blockId: 'missing', offset: 0 }), null);
});

test('a block whose own blockId is missing (stops carry the id) is still found by the fallback scan', () => {
    const layout = { blocks: [{ caretStops: [{ blockId: 'orphan', offset: 2, rect: { x: 5, y: 0, width: 1, height: 18 } }] }] };

    assert.equal(caretStopAt(layout, { blockId: 'orphan', offset: 2 }).rect.x, 5);
});
