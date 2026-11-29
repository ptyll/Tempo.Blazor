// Phase 30 (decision DE-LAYOUT-CACHE-THEME-KEYED): a page break with nothing after it is followed by an empty paragraph of the same section, and the caret
// lands in it - the page the break opens must hold a caret stop, or the reader cannot click or type on it.
import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasCommandRuntime } from '../dispatcher.mjs';
import { createHistoryStore } from '../../history/history-store.mjs';

function paragraph(id, text, order) {
    return {
        id,
        sectionId: 'section-1',
        type: 'paragraph',
        order,
        paragraphProperties: {},
        content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }] },
    };
}

function createRuntime() {
    const state = {
        model: { documentId: 'p30', version: 0, body: { blocks: [paragraph('intro', 'Intro', 10), paragraph('outro', 'Outro', 20)] }, sections: [{ id: 'section-1', blocks: [] }] },
        selection: { anchor: { blockId: 'outro', offset: 5 }, focus: { blockId: 'outro', offset: 5 } },
    };
    const runtime = createCanvasCommandRuntime({
        getModel: () => state.model,
        getSelection: () => state.selection,
        history: createHistoryStore(),
        commit(change) {
            state.model = change.model;
            state.selection = change.selection ?? state.selection;
        },
    });
    return { runtime, state };
}

test('a page break at the end of the document appends an empty paragraph and puts the caret in it', () => {
    const { runtime, state } = createRuntime();
    const result = runtime.execCommand('insertPageBreak', { id: 'break-end', blockId: 'outro' });
    assert.equal(result.result?.changed, true);

    const blocks = state.model.body.blocks;
    assert.deepEqual(blocks.map(block => block.type), ['paragraph', 'paragraph', 'pageBreak', 'paragraph']);
    const trailing = blocks[3];
    assert.equal(trailing.sectionId, 'section-1', 'the same section as the break');
    assert.ok(trailing.order > blocks[2].order, 'ordered after the break');
    assert.equal(trailing.content.runs.map(run => run.text).join(''), '', 'the paragraph is empty');
    assert.equal(state.selection.focus.blockId, trailing.id, 'the caret is in the new paragraph');
    assert.equal(state.selection.focus.offset, 0);
    assert.ok(result.result.dirtyBlockIds.includes(trailing.id), 'reported as dirty');
    assert.ok(state.model.sections[0].blocks.some(block => block.id === trailing.id), 'the section block list holds it');
});

test('a page break in the middle of the document does not add a paragraph', () => {
    const { runtime, state } = createRuntime();
    runtime.execCommand('insertPageBreak', { id: 'break-mid', blockId: 'intro' });
    assert.deepEqual(state.model.body.blocks.map(block => block.id), ['intro', 'break-mid', 'outro']);
});
