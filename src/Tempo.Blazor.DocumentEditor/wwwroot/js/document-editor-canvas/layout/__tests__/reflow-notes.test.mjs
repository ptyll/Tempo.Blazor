import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { layoutCanvasDocument } from '../pagination.mjs';
import { buildDisplayList } from '../../render/display-list.mjs';
import { createSelectionLayout } from '../../render/canvas-stack.mjs';
import {
    REFLOW_NOTES_PREFIX,
    buildNoteTargets,
    buildReflowNotes,
    findNoteTarget,
    formatNoteReference,
    isReflowNotesBlockId,
    isSafeNoteHref,
    normalizeNoteHref,
    noteInlineModel,
    normalizeReflowNotesLabels,
    noteReferenceAtOffset,
    notePlainText,
    offsetAfterReference,
    pointInNotesBlock,
} from '../reflow-notes.mjs';
import { applyCanvasTextEdit } from '../../input/text-editing.mjs';
import { contrastRatio, noteInkOnPaper, parseCssColor } from '../reflow-notes.mjs';
import { normalizeReflowOptions, projectReflowModel, reflowNotesOf } from '../reflow.mjs';

// Redesign 146c7e1b, phase 41 (decision DE-REFLOW-NOTES-BLOCK): the galley of the reading reflow ends with the notes of the document (a "Footnotes" and an "Endnotes"
// block, one numbered paragraph per note with a back link) and every reference marker of the body is a tap target. These tests pin the layout side.

const A4 = { width: 794, height: 1123, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 };
const REFLOW = { width: 374, gutter: 20, chunkHeight: 800, topInset: 16, bottomInset: 24 };

test('the galley ends with a Footnotes block and an Endnotes block laid out after the whole body, one paragraph per note with its marker and a back link', () => {
    const model = createModel();
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });

    const noteBlocks = layout.blocks.filter(block => isReflowNotesBlockId(block.blockId));
    assert.ok(noteBlocks.length >= 4, 'two headings and two notes');
    const text = textOf(layout, id => isReflowNotesBlockId(id));
    assert.match(text, /Footnotes/);
    assert.match(text, /Endnotes/);
    assert.match(text, /Footnote body of the contract/);
    assert.match(text, /Endnote body on the last page/);
    assert.ok(text.indexOf('Footnotes') < text.indexOf('Endnotes'), 'footnotes come before endnotes');
    assert.match(text, /(^| )1( |$)/, 'the marker of the footnote');
    assert.match(text, /(^| )i( |$)/, 'the marker of the endnote');
    assert.match(text, /\u21a9/, 'the back link');

    const lastBodyBottom = Math.max(...layout.blocks.filter(block => !isReflowNotesBlockId(block.blockId)).map(block => absoluteBottom(layout, block)));
    const firstNoteTop = Math.min(...noteBlocks.map(block => absoluteTop(layout, block)));
    assert.ok(firstNoteTop >= lastBodyBottom - 0.001, `the notes start (${firstNoteTop}) under the body (${lastBodyBottom})`);
    for (const block of noteBlocks) {
        const page = layout.pages[block.pageIndex];
        assert.ok(block.rect.x >= page.body.x - 0.001 && block.rect.x + block.rect.width <= page.body.x + page.body.width + 0.001, 'inside the text column');
    }
});

test('the block names come from the labels of the options and join the signature', () => {
    const czech = normalizeReflowOptions({ ...REFLOW, notes: { footnotes: 'Poznámky pod čarou', endnotes: 'Vysvětlivky' } });
    const english = normalizeReflowOptions(REFLOW);
    assert.notEqual(czech.signature, english.signature, 'a heading is canvas text: a layout cached for one language is never served for another');

    const layout = layoutCanvasDocument(createModel(), { fontMetrics: metrics(), reflow: czech });
    const text = textOf(layout, id => isReflowNotesBlockId(id));
    assert.match(text, /Poznámky pod čarou/);
    assert.match(text, /Vysvětlivky/);
    assert.doesNotMatch(text, /Footnotes/);
    assert.equal(normalizeReflowNotesLabels({ footnotes: '  ' }).footnotes, 'Footnotes', 'a blank label falls back to the default');
    assert.equal(formatNoteReference({ referenceFootnote: 'Poznámka {0}' }, 0, '3'), 'Poznámka 3');
    assert.equal(formatNoteReference(null, 1, 'ii'), 'Endnote ii');
});

test('only the kinds the document has get a heading, and a document without notes lays out exactly as before', () => {
    const footnotesOnly = createModel({ endnote: false });
    const text = textOf(layoutCanvasDocument(footnotesOnly, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) }), id => isReflowNotesBlockId(id));
    assert.match(text, /Footnotes/);
    assert.doesNotMatch(text, /Endnotes/);

    const plain = createModel({ footnote: false, endnote: false });
    const reflow = normalizeReflowOptions(REFLOW);
    assert.equal(projectReflowModel(plain, reflow), plain, 'no notes, nothing to project: the model itself is the layout input');
    const layout = layoutCanvasDocument(plain, { fontMetrics: metrics(), reflow });
    assert.equal(layout.reflowNotes, null);
    assert.equal(layout.blocks.some(block => isReflowNotesBlockId(block.blockId)), false);
});

test('the reflow does not change the model and a paged layout never shows the closing block', () => {
    const model = createModel();
    layoutCanvasDocument(model, { fontMetrics: metrics() });
    const before = JSON.stringify(model);
    layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    assert.equal(JSON.stringify(model), before, 'the model is byte-identical after a reflow layout');

    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    assert.equal(paged.reflowNotes, null);
    assert.equal(paged.blocks.some(block => isReflowNotesBlockId(block.blockId)), false, 'Fit page / export / print keep the notes where the page puts them');
});

test('the display list of the reflow paints the notes block and keeps no footnote region (the page area stays a paged thing)', () => {
    const model = createModel();
    const display = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    assert.deepEqual(display.noteRegions, []);
    const painted = display.commands.filter(command => command.type === 'textRun').map(command => command.text).join(' ').replace(/\s+/g, ' ');
    assert.match(painted, /Footnote body of the contract/);
    assert.match(painted, /Endnote body on the last page/);
    assert.equal(display.commands.some(command => command.type === 'noteSeparator'), false);
});

test('the reference markers of the body are superscript and bold in the galley, the paragraph text is unchanged', () => {
    const model = createModel();
    const reflow = normalizeReflowOptions(REFLOW);
    const projected = projectReflowModel(model, reflow);
    const run = projected.sections[0].blocks.find(block => block.id === 'p1').content.runs.find(item => item.type === 'noteReference');
    assert.ok(run.marks.some(mark => mark.type === 'superscript'));
    assert.ok(run.marks.some(mark => mark.type === 'bold'));
    const original = model.sections[0].blocks.find(block => block.id === 'p1').content.runs.find(item => item.type === 'noteReference');
    assert.deepEqual(original.marks, [], 'the model keeps its plain marker');
});

test('a reference inside a table cell is styled too, and the table is not memoized by reference', () => {
    const model = createModel({ tableReference: true });
    const projected = projectReflowModel(model, normalizeReflowOptions(REFLOW));
    const table = projected.sections[0].blocks.find(block => block.type === 'table');
    const cellRun = table.content.table.rows[0].cells[0].blocks[0].content.runs.find(item => item.type === 'noteReference');
    assert.ok(cellRun.marks.some(mark => mark.type === 'superscript'));
});

test('typing in the body keeps the very same synthetic blocks even though the real insertText path COPIES the notes collection (the memo is per note, not per array)', () => {
    const model = createModel();
    const reflow = normalizeReflowOptions(REFLOW);
    const first = projectReflowModel(model, reflow);
    const typed = applyCanvasTextEdit(model, { anchor: { blockId: 'p2', offset: 4 }, focus: { blockId: 'p2', offset: 4 } }, { type: 'insertText', text: 'x' });
    assert.equal(typed.changed, true);
    assert.notEqual(typed.model.notes, model.notes, 'precondition: the real edit path copies the notes array and every note object');
    assert.equal(typed.model.notes[0].blocks[0], model.notes[0].blocks[0], 'but the note blocks are shared');
    const second = projectReflowModel(typed.model, reflow);
    assert.notEqual(first, second);
    const notesFirst = first.sections[0].blocks.filter(block => isReflowNotesBlockId(block.id));
    const notesSecond = second.sections[0].blocks.filter(block => isReflowNotesBlockId(block.id));
    assert.ok(notesFirst.length >= 4);
    assert.equal(notesFirst.length, notesSecond.length);
    notesFirst.forEach((block, index) => assert.equal(block, notesSecond[index], 'same object'));
    assert.deepEqual(reflowNotesOf(first).entries, reflowNotesOf(second).entries);
    assert.equal(reflowNotesOf(second).references.get('fn-ref'), 'note-footnote');
});

test('editing ONE note rebuilds only that note: every other note and the headings keep their block objects (the memo is per note)', () => {
    const model = createModel();
    const reflow = normalizeReflowOptions(REFLOW);
    const before = projectReflowModel(model, reflow).sections[0].blocks.filter(block => isReflowNotesBlockId(block.id));
    // a note edit is a new notes array with a NEW note object (new block objects) at that position - the other note object stays
    const edited = { ...model, notes: [note('note-footnote', 0, '1', ['fn-ref'], ['Footnote body, corrected.']), model.notes[1]] };
    const after = projectReflowModel(edited, reflow).sections[0].blocks.filter(block => isReflowNotesBlockId(block.id));

    assert.equal(after.length, before.length);
    const byId = blocks => Object.fromEntries(blocks.map(block => [block.id, block]));
    const was = byId(before);
    const now = byId(after);
    assert.notEqual(now[`${REFLOW_NOTES_PREFIX}note-footnote:0`], was[`${REFLOW_NOTES_PREFIX}note-footnote:0`], 'the edited note has new blocks');
    assert.match(JSON.stringify(now[`${REFLOW_NOTES_PREFIX}note-footnote:0`]), /corrected/);
    assert.equal(now[`${REFLOW_NOTES_PREFIX}note-endnote:0`], was[`${REFLOW_NOTES_PREFIX}note-endnote:0`], 'the other note keeps its block');
    assert.equal(now[`${REFLOW_NOTES_PREFIX}heading:footnotes`], was[`${REFLOW_NOTES_PREFIX}heading:footnotes`], 'and so do the headings');
    assert.equal(now[`${REFLOW_NOTES_PREFIX}heading:endnotes`], was[`${REFLOW_NOTES_PREFIX}heading:endnotes`]);
});

test('typography: a heading is bold, about 1.15 x the body, with room above; the back link is the return arrow', () => {
    const model = createModel();
    const blocks = projectReflowModel(model, normalizeReflowOptions(REFLOW)).sections[0].blocks.filter(block => isReflowNotesBlockId(block.id));
    const heading = blocks.find(block => block.id.endsWith('heading:footnotes'));
    const bodyPx = 16 * 96 / 72;
    const size = heading.content.runs[0].marks.find(mark => mark.type === 'fontSize').value;
    assert.ok(Math.abs(size / bodyPx - 1.15) < 0.01, `heading ${size} px over body ${bodyPx}`);
    assert.ok(heading.content.runs[0].marks.some(mark => mark.type === 'bold'));
    assert.equal(heading.paragraphProperties.spacingBefore, 24);

    const noteBlock = blocks.find(block => block.id === `${REFLOW_NOTES_PREFIX}note-footnote:0`);
    const lastRun = noteBlock.content.runs.at(-1);
    assert.equal(lastRun.text, ' \u21a9');
});

// ── ink ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('the ink of the markers and the back links: from the given colour, contrast-checked against the paper (>= 4.5:1), darkened when it does not read', () => {
    const paper = { r: 255, g: 255, b: 255 };
    for (const css of ['#1d4ed8', 'rgb(37, 99, 235)', 'color(srgb 0.1 0.3 0.8)', 'oklch(0.5 0.2 260)', 'oklch(55% 0.2 260)']) {
        const ink = noteInkOnPaper(css);
        assert.match(ink, /^rgb\(/, css);
        assert.ok(contrastRatio(parseCssColor(ink), paper) >= 4.5, `${css} -> ${ink}`);
    }

    const pale = noteInkOnPaper('#93c5fd');
    assert.ok(contrastRatio(parseCssColor('#93c5fd'), paper) < 4.5, 'precondition: the pale blue does not read on white');
    assert.ok(contrastRatio(parseCssColor(pale), paper) >= 4.5, `darkened to ${pale}`);
    assert.equal(noteInkOnPaper('#1d4ed8', '#101828') === '' || contrastRatio(parseCssColor(noteInkOnPaper('#1d4ed8', '#101828')), parseCssColor('#101828')) >= 4.5, true, 'a dark paper either gets a reading ink or the text colour');
    assert.equal(noteInkOnPaper(''), '');
    assert.equal(noteInkOnPaper('var(--x)'), '', 'a colour that cannot be parsed keeps the text colour');
    assert.equal(parseCssColor('#fff').r, 255);
});

test('the darkening never goes below black: an unreachable ratio ends at rgb(0, 0, 0), never at a negative channel', () => {
    const ink = noteInkOnPaper('#ffffff', '#ffffff', 21);
    assert.equal(ink, 'rgb(0, 0, 0)');
    assert.doesNotMatch(noteInkOnPaper('#808080', '#ffffff', 21), /-/);
});

test('the galley paints the markers and back links in the ink, the reference markers of the body too; no ink keeps the text colour', () => {
    const model = createModel();
    const inked = projectReflowModel(model, normalizeReflowOptions({ ...REFLOW, noteInk: 'rgb(29, 78, 216)' }));
    const colours = run => (run.marks || []).filter(mark => mark.type === 'textColor').map(mark => mark.value);
    const reference = inked.sections[0].blocks.find(block => block.id === 'p1').content.runs.find(run => run.type === 'noteReference');
    assert.equal(colours(reference).length, 1);
    const noteBlock = inked.sections[0].blocks.find(block => block.id === `${REFLOW_NOTES_PREFIX}note-footnote:0`);
    assert.equal(colours(noteBlock.content.runs[0]).length, 1, 'the marker');
    assert.equal(colours(noteBlock.content.runs.at(-1)).length, 1, 'the back link');
    assert.equal(colours(noteBlock.content.runs[1]).length, 0, 'the text keeps its own colour');

    const plain = projectReflowModel(model, normalizeReflowOptions(REFLOW));
    const plainNote = plain.sections[0].blocks.find(block => block.id === `${REFLOW_NOTES_PREFIX}note-footnote:0`);
    assert.equal(colours(plainNote.content.runs[0]).length, 0);
    assert.notEqual(normalizeReflowOptions({ ...REFLOW, noteInk: 'rgb(1, 2, 3)' }).signature, normalizeReflowOptions(REFLOW).signature, 'canvas text colour joins the signature');
});

test('a long note breaks across the seams of the galley like any text and the galley still ends under the last line', () => {
    const model = createModel({ longNote: true });
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 400 }) });
    assert.ok(layout.pages.length > 2, 'the long notes need more than one chunk');
    const noteTexts = layout.textRects.filter(item => isReflowNotesBlockId(item.blockId));
    assert.ok(new Set(noteTexts.map(item => item.pageIndex)).size > 1, 'the notes block spans chunks');
    const last = layout.pages.at(-1);
    const bottom = Math.max(...layout.blocks.map(block => block.rect.y + block.rect.height).filter((_, index) => layout.blocks[index].pageIndex === layout.pages.length - 1));
    assert.ok(Math.abs(last.height - (bottom + 24)) < 40, 'the last chunk ends under the last line of the notes');
});

test('the targets: every reference marker and every back link is a box of the page, a tap within the slop finds it, a far one does not', () => {
    const model = createModel();
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    const targets = buildNoteTargets(layout, layout.reflowNotes);
    const references = targets.filter(target => target.role === 'reference');
    const backs = targets.filter(target => target.role === 'back');
    assert.deepEqual(references.map(target => target.noteId).sort(), ['note-endnote', 'note-footnote']);
    assert.deepEqual(backs.map(target => target.noteId).sort(), ['note-endnote', 'note-footnote']);

    const marker = references.find(target => target.noteId === 'note-footnote');
    const centerX = marker.x + marker.width / 2;
    const centerY = marker.y + marker.height / 2;
    assert.equal(findNoteTarget(targets, marker.pageIndex, centerX, centerY)?.noteId, 'note-footnote');
    assert.equal(findNoteTarget(targets, marker.pageIndex, marker.x - 8, centerY)?.noteId, 'note-footnote', 'a finger beside a tiny superscript still lands');
    assert.equal(findNoteTarget(targets, marker.pageIndex, marker.x - 80, centerY), null);
    assert.equal(findNoteTarget(targets, marker.pageIndex + 5, centerX, centerY), null, 'another page');
    assert.equal(findNoteTarget([], 0, 1, 1), null);
});

test('the selection layout of the stack drops the synthetic blocks (no caret can enter the notes) and keeps the targets', () => {
    const model = createModel();
    const display = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    const selection = createSelectionLayout(display);
    assert.equal(selection.blocks.some(block => isReflowNotesBlockId(block.blockId)), false);
    assert.equal(selection.textRects.some(item => isReflowNotesBlockId(item.blockId)), false);
    assert.ok(selection.blocks.some(block => block.blockId === 'p1'));
    assert.ok(selection.reflowNoteTargets.some(target => target.role === 'reference' && target.noteId === 'note-footnote'));
    assert.ok(selection.reflowNoteTargets.some(target => target.role === 'back' && target.noteId === 'note-endnote'));
});

test('the caret on a reference: only just AFTER its marker (a caret before it belongs to the word that follows), nowhere else', () => {
    const block = createModel().sections[0].blocks.find(item => item.id === 'p1');
    // 'Contract recital ' is 17 characters, the marker '1' follows
    assert.equal(noteReferenceAtOffset(block, 17), null, 'before the marker: not on it');
    assert.equal(noteReferenceAtOffset(block, 18)?.noteId, 'note-footnote', 'at its end');
    assert.equal(noteReferenceAtOffset(block, 18)?.runId, 'fn-ref');
    assert.equal(noteReferenceAtOffset(block, 3), null);
    assert.equal(noteReferenceAtOffset({ content: { runs: [] } }, 0), null);
    assert.equal(offsetAfterReference(block, 'fn-ref'), 18);
    assert.equal(offsetAfterReference(block, 'nope'), null);
});

test('the hit area is a touch area in CSS px: at least 24 px per axis, 12 px of slop, whatever the text scale', () => {
    const marker = { role: 'reference', noteId: 'n', runId: 'r', blockId: 'b', pageIndex: 0, x: 100, y: 50, width: 4, height: 19 };
    const near = (dx, scale) => findNoteTarget([marker], 0, 102 + dx, 59.5, { scale });
    // scale 1: the box is 24 wide around the centre (90 .. 114) plus 12 of slop
    assert.ok(near(0, 1) && near(11, 1) && near(11 + 12, 1), 'inside the minimum box and the slop');
    assert.equal(near(12 + 12 + 1, 1), null, 'beyond the slop');
    // scale 2 (200 % text): 24 css px are 12 layout units, the slop 6 - the touch area is the same size ON THE SCREEN
    assert.ok(near(5, 2) && near(5 + 6, 2));
    assert.equal(near(5 + 6 + 2, 2), null);
    // scale 0.5: the same 24 css px are 48 layout units
    assert.ok(near(23 + 24, 0.5));
});

test('the slop never steals a tap from text: a point on ANOTHER run text belongs to that text, the marker itself always wins', () => {
    const marker = { role: 'reference', noteId: 'n', runId: 'r', blockId: 'b', pageIndex: 0, x: 100, y: 50, width: 4, height: 19 };
    const word = { pageIndex: 0, runId: 'other', rect: { x: 104, y: 50, width: 30, height: 19 } };
    assert.equal(findNoteTarget([marker], 0, 110, 59, { textRects: [word] }), null, 'on the word after the marker');
    assert.equal(findNoteTarget([marker], 0, 110, 59, { textRects: [] })?.noteId, 'n', 'the same point without text there lands on the marker');
    assert.equal(findNoteTarget([marker], 0, 102, 59, { textRects: [{ ...word, rect: { x: 90, y: 50, width: 30, height: 19 } }] })?.noteId, 'n', 'on the marker itself, text or not');
    assert.equal(findNoteTarget([marker], 0, 110, 59, { textRects: [{ ...word, pageIndex: 1 }] })?.noteId, 'n', 'text of another page is no obstacle');
});

test('pointInNotesBlock: the paragraph rectangles of the closing block, per page', () => {
    const blocks = [{ pageIndex: 1, x: 10, y: 100, width: 300, height: 40 }];
    assert.equal(pointInNotesBlock(blocks, 1, 50, 120), true);
    assert.equal(pointInNotesBlock(blocks, 0, 50, 120), false);
    assert.equal(pointInNotesBlock(blocks, 1, 50, 200), false);
    assert.equal(pointInNotesBlock(undefined, 0, 0, 0), false);
});

test('the plain text of a note joins its blocks by a line break and a field reads as its display text', () => {
    const note = {
        id: 'n',
        blocks: [
            { id: 'a', content: { runs: [{ type: 'text', text: 'First ' }, { type: 'field', field: { displayText: '7' } }] } },
            { id: 'b', content: { runs: [{ type: 'text', text: 'Second' }] } },
            { id: 'c', content: { runs: [{ type: 'text', text: '  ' }] } },
        ],
    };
    assert.equal(notePlainText(note), 'First 7\nSecond');
    assert.equal(notePlainText(null), '');
});

test('buildReflowNotes: ids are reserved, references map to notes and the result is frozen', () => {
    const result = buildReflowNotes(createModel(), null, 's1');
    assert.ok(result.blocks.every(block => block.id.startsWith(REFLOW_NOTES_PREFIX) && block.sectionId === 's1'));
    assert.equal(result.references.get('fn-ref'), 'note-footnote');
    assert.equal(result.references.get('en-ref'), 'note-endnote');
    assert.ok(Object.isFrozen(result));
    assert.equal(buildReflowNotes({ notes: [] }, null).blocks.length, 0);
});

// Item 13 of the phase 41 review: the marker is a run of its own, and the line breaker used to split a word at a run boundary when the whole word did not fit
// ("qq" at the end of one line, "1des" at the start of the next). In the galley a marker never leaves the word it is glued to.
test('a line never breaks at a reference marker: the word before it, the marker and the characters after it stay on one line (every width of a narrow column)', () => {
    const word = (id, value) => ({ id, type: 'text', text: value, marks: [] });
    const blocks = [paragraph('p1', [
        word('t1', 'aaa bbb ccc ddd eee fff ggg hhh iii jjj kkk lll mmm nnn ooo ppp qq'),
        noteReference('r1', 'n1', 0, '1'),
        word('t2', 'des tail words follow here for a while'),
    ], 1)];
    const model = { documentId: 'glue', pageSettings: A4, theme: { bodyFontSize: 12 }, sections: [{ id: 's1', order: 0, pageSettings: A4, properties: {}, blocks }], body: { blocks }, notes: [note('n1', 0, '1', ['r1'], ['x'])] };
    let sampled = 0;
    for (let width = 160; width <= 420; width += 2) {
        const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, width }) });
        const lines = layout.blocks.find(block => block.blockId === 'p1').lines.map(line => line.segments.map(segment => segment.text).join(''));
        const text = lines.join('|');
        assert.ok(!/qq\|1|1\|des/.test(text), `width ${width}: the marker was split from its word: ${JSON.stringify(lines)}`);
        sampled += 1;
    }

    assert.ok(sampled > 100);
});

test('the glue is a reflow thing: only the galley projection marks the reference for the line breaker, the model keeps its plain marker', () => {
    const blocks = [paragraph('p1', [{ id: 't1', type: 'text', text: 'aaa bbb ccc ddd eee fff ggg hhh iii jjj kkk lll mmm nnn ooo ppp qq', marks: [] }, noteReference('r1', 'n1', 0, '1'), { id: 't2', type: 'text', text: 'des', marks: [] }], 1)];
    const model = { documentId: 'glue', pageSettings: A4, theme: { bodyFontSize: 12 }, sections: [{ id: 's1', order: 0, pageSettings: A4, properties: {}, blocks }], body: { blocks }, notes: [note('n1', 0, '1', ['r1'], ['x'])] };
    const projected = projectReflowModel(model, normalizeReflowOptions(REFLOW));
    assert.ok(projected.sections[0].blocks[0].content.runs.some(run => run.marks?.some(mark => mark.type === 'noBreakGlue')), 'the galley marks the reference');
    assert.ok(!model.sections[0].blocks[0].content.runs.some(run => run.marks?.some(mark => mark.type === 'noBreakGlue')), 'the model is untouched');
});

// ── phase 50 (decision DE-REFLOW-NOTES-RICH-INLINE): formatting and safe hyperlinks of a note ─────────────────────────────────────────────────────────────

function richNote() {
    const run = (id, value, marks = []) => ({ id, type: 'text', text: value, marks });
    return {
        id: 'rich',
        type: 0,
        marker: '3',
        referenceIds: ['rich-ref'],
        blocks: [
            { id: 'rb1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [
                run('a', 'See '),
                run('b', 'bold', [{ type: 'bold' }]),
                run('c', ' and ', []),
                run('d', 'italic', [{ type: 'Italic' }, { type: 'underline' }]),
                run('e', ' x', [{ type: 'strikethrough' }]),
                run('f', '2', [{ type: 'superscript' }]),
                run('g', 'i', [{ type: 'subscript' }]),
                run('h', 'code()', [{ type: 'fontFamily', value: 'Consolas, monospace' }]),
                run('i', ' docs', [{ type: 'link', value: 'https://example.com/a', link: { href: 'https://example.com/a' } }]),
                run('j', ' bad', [{ type: 'link', value: 'javascript:alert(1)', link: { href: 'javascript:alert(1)' } }]),
                { id: 'k', type: 'field', text: '', marks: [{ type: 'bold' }], field: { displayText: ' #7' } },
                run('l', '', [{ type: 'bold' }]),
            ] } },
            { id: 'rb2', type: 'paragraph', order: 2, content: { type: 'paragraph', runs: [run('m', '   ')] } },
            { id: 'rb3', type: 'paragraph', order: 3, content: { type: 'paragraph', runs: [run('n', 'Second block')] } },
        ],
    };
}

test('noteInlineModel: marks, a link, a field as its display text, empty runs dropped, neighbours with the same formatting merged', () => {
    const model = noteInlineModel(richNote());
    assert.equal(model.length, 2, 'the whitespace-only block is skipped');
    const runs = model[0].paragraphs[0].runs;
    const find = text => runs.find(run => run.text === text);
    assert.equal(runs.map(run => run.text).join(''), 'See bold and italic x2icode() docs bad #7');
    assert.deepEqual(find('bold'), { text: 'bold', bold: true, italic: false, underline: false, strike: false, script: null, code: false, href: null });
    assert.equal(find('italic').italic, true);
    assert.equal(find('italic').underline, true);
    assert.equal(find(' x').strike, true);
    assert.equal(find('2').script, 'superscript');
    assert.equal(find('i').script, 'subscript');
    assert.equal(find('code()').code, true);
    assert.equal(find(' docs').href, 'https://example.com/a');
    assert.equal(find(' bad').href, null, 'a javascript: link is text');
    assert.equal(find(' #7').bold, true, 'a field reads as its display text and keeps its marks');
    assert.equal(runs.some(run => run.text === ''), false, 'an empty run is dropped');
    assert.equal(model[1].paragraphs[0].runs[0].text, 'Second block');
});

test('noteInlineModel: a note without text, or no note, is an empty model; the plain text and the model agree', () => {
    assert.deepEqual(noteInlineModel(null), []);
    assert.deepEqual(noteInlineModel({ id: 'x', blocks: [] }), []);
    assert.deepEqual(noteInlineModel({ id: 'x', blocks: [{ content: { runs: [{ type: 'text', text: ' ' }] } }] }), []);
    const note = richNote();
    const joined = noteInlineModel(note).map(block => block.paragraphs.map(paragraph => paragraph.runs.map(run => run.text).join('')).join('')).join('\n');
    assert.equal(joined, notePlainText(note));
});

// ONE list of vectors for the two implementations: DocumentNoteInlineLinksTests (C#) reads the very same file, so the allow-list of the engine and of the host cannot drift apart.
const HREF_VECTORS = JSON.parse(readFileSync(new URL('../../../../../../../tests/TestData/document-editor/note-href-vectors.json', import.meta.url), 'utf8')).cases;

test('isSafeNoteHref / normalizeNoteHref: every vector of the shared file (the C# allow-list reads the same file)', () => {
    assert.ok(HREF_VECTORS.length >= 40);
    for (const vector of HREF_VECTORS) {
        assert.equal(isSafeNoteHref(vector.href), vector.safe, `${vector.name}: ${JSON.stringify(vector.href)}`);
        if (vector.safe) {
            assert.equal(normalizeNoteHref(vector.href), vector.normalized, `${vector.name}: the emitted href`);
        }
    }

    for (const bad of [null, undefined, 42, {}]) {
        assert.equal(isSafeNoteHref(bad), false, String(bad));
        assert.equal(normalizeNoteHref(bad), '');
    }
});

test('normalizeNoteHref strips ASCII C0 controls and spaces at the ends only, never Unicode whitespace', () => {
    assert.equal(normalizeNoteHref('\u0001 \thttps://x.test/ \n'), 'https://x.test/');
    assert.equal(normalizeNoteHref('\u00a0https://x.test/'), '\u00a0https://x.test/');
    assert.equal(normalizeNoteHref('\ufeffhttps://x.test/'), '\ufeffhttps://x.test/');
});

test('the tap target of a link is its own box grown to 24 css px, with NO slop; a marker keeps its 12 px slop', () => {
    const marker = { role: 'reference', noteId: 'n', runId: 'm', blockId: 'b', pageIndex: 0, x: 100, y: 100, width: 6, height: 10 };
    const link = { role: 'link', noteId: '', href: 'https://example.com/', runId: 'l', blockId: 'b', pageIndex: 0, x: 100, y: 100, width: 6, height: 10 };
    // the 24 px box around the centre (103, 105) is x 91..115, y 93..117; (123, 105) is 8 units right of it: inside the 12 px slop of a marker
    const inSlop = [123, 105];
    assert.equal(findNoteTarget([marker], 0, inSlop[0], inSlop[1], { scale: 1, textRects: [] })?.role, 'reference', 'the marker still lands within its slop');
    assert.equal(findNoteTarget([link], 0, inSlop[0], inSlop[1], { scale: 1, textRects: [] }), null, 'a point in the slop but outside the box is not a link tap');
    assert.equal(findNoteTarget([link], 0, 114, 105, { scale: 1, textRects: [] })?.role, 'link', 'inside the grown 24 px box it is');
    assert.equal(findNoteTarget([link], 0, 103, 116, { scale: 1, textRects: [] })?.role, 'link');
    assert.equal(findNoteTarget([link], 0, 116, 105, { scale: 1, textRects: [] }), null, 'just outside the grown box');
    assert.equal(findNoteTarget([link], 0, 103, 118, { scale: 1, textRects: [] }), null, 'and on the other axis');
    // the box is 24 CSS px, whatever the zoom: at scale 2 it is 12 layout units (x 97..109)
    assert.equal(findNoteTarget([link], 0, 108, 105, { scale: 2, textRects: [] })?.role, 'link');
    assert.equal(findNoteTarget([link], 0, 111, 105, { scale: 2, textRects: [] }), null);
});

test('the closing block keeps the marks of a note run and underlines a safe hyperlink; an unsafe link loses its link mark and is plain text', () => {
    const model = createModel();
    model.notes = [richNote(), ...model.notes.filter(item => item.id !== 'note-footnote')];
    const built = buildReflowNotes(model, null, 's1');
    const runs = built.blocks.filter(block => block.id.startsWith(`${REFLOW_NOTES_PREFIX}rich:`)).flatMap(block => block.content.runs);
    const byText = value => runs.find(run => run.text === value);
    assert.ok(byText('bold').marks.some(mark => mark.type === 'bold'));
    assert.ok(byText('italic').marks.some(mark => mark.type === 'Italic') && byText('italic').marks.some(mark => mark.type === 'underline'));
    assert.ok(byText('2').marks.some(mark => mark.type === 'superscript'));
    assert.ok(byText(' #7').marks.some(mark => mark.type === 'bold'), 'a field keeps its marks');
    const link = byText(' docs');
    assert.ok(link.marks.some(mark => mark.type === 'link'));
    assert.equal(built.linkRuns.get(link.id), 'https://example.com/a');
    const bad = byText(' bad');
    assert.equal(bad.marks.some(mark => mark.type === 'link'), false);
    assert.equal(built.linkRuns.has(bad.id), false);
    assert.equal(built.linkRuns.size, 1);
    const lastParagraph = built.blocks.filter(block => block.id.startsWith(`${REFLOW_NOTES_PREFIX}rich:`)).at(-1);
    assert.equal(lastParagraph.content.runs.at(-1).id, `${REFLOW_NOTES_PREFIX}rich:back`, 'the back link stays the last run of the note');
});

test('layout: the link of a note is underlined in the closing block, gets a tap target of its own and the back link stays', () => {
    const model = createModel();
    model.notes = [richNote(), ...model.notes.filter(item => item.id !== 'note-footnote')];
    const reflow = normalizeReflowOptions(REFLOW);
    const display = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics(), reflow });
    const runs = display.commands.filter(command => command.type === 'textRun');
    const bold = runs.find(command => String(command.text).includes('bold'));
    assert.ok(bold, 'the note text is painted');
    assert.equal(bold.style.fontWeight, '700', 'bold survives into the painted run');
    const docs = runs.find(command => String(command.text).includes('docs'));
    assert.ok(docs && docs.style.decorations.includes('underline'), 'the link is underlined like in the body');

    const selection = createSelectionLayout(display);
    const links = selection.reflowNoteTargets.filter(target => target.role === 'link');
    assert.ok(links.length >= 1);
    assert.ok(links.every(target => target.href === 'https://example.com/a'));
    const back = selection.reflowNoteTargets.find(target => target.role === 'back' && target.noteId === 'rich');
    assert.ok(back, 'the back link is still a target');
    const hit = findNoteTarget(selection.reflowNoteTargets, links[0].pageIndex, links[0].x + 1, links[0].y + 1, { textRects: selection.reflowNoteTextRects });
    assert.equal(hit.role, 'link');
});

// ── fixtures ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

function createModel(options = {}) {
    const footnote = options.footnote !== false;
    const endnote = options.endnote !== false;
    const blocks = [
        paragraph('p1', [
            text('Contract recital '),
            ...(footnote ? [noteReference('fn-ref', 'note-footnote', 0, '1')] : []),
            text(' continues with binding language and supporting references. '),
            ...(endnote ? [noteReference('en-ref', 'note-endnote', 1, 'i')] : []),
        ], 1),
        ...Array.from({ length: 12 }, (_, index) => paragraph(`p${index + 2}`, [text(`Body paragraph ${index + 1} keeps the galley long enough to need several chunks of text.`)], index + 2)),
    ];
    if (options.tableReference) {
        blocks.push({
            id: 'table-1',
            sectionId: 's1',
            type: 'table',
            order: 30,
            content: { type: 'table', table: { id: 'table-1', rows: [{ id: 'r1', cells: [{ id: 'c1', blocks: [paragraph('c1-p', [text('Cell '), noteReference('cell-ref', 'note-footnote', 0, '1')], 1)] }] }] } },
        });
    }

    const longText = Array.from({ length: 60 }, (_, index) => `sentence ${index} of a very long explanatory note`).join(', ');
    const notes = [
        ...(footnote ? [note('note-footnote', 0, '1', ['fn-ref'], [options.longNote ? longText : 'Footnote body of the contract.'])] : []),
        ...(endnote ? [note('note-endnote', 1, 'i', ['en-ref'], [options.longNote ? longText : 'Endnote body on the last page.'])] : []),
    ];

    return {
        documentId: 'reflow-notes',
        pageSettings: A4,
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 16, paragraphSpacingAfter: 8 },
        sections: [{ id: 's1', order: 0, pageSettings: A4, properties: {}, blocks }],
        body: { blocks },
        notes,
    };
}

function paragraph(id, runs, order) {
    return { id, sectionId: 's1', type: 'paragraph', order, paragraphProperties: { alignment: 'left', lineSpacing: 1.1 }, content: { type: 'paragraph', runs } };
}

function note(id, type, marker, referenceIds, texts) {
    return {
        id,
        type,
        sectionId: 's1',
        marker,
        referenceIds,
        blocks: texts.map((value, index) => ({ id: `${id}-body-${index}`, sectionId: 's1', type: 'paragraph', order: index + 1, paragraphProperties: {}, content: { type: 'paragraph', runs: [text(value, `${id}-t${index}`)] } })),
    };
}

function text(value, id = `t-${value.replace(/[^a-z0-9]+/gi, '-').slice(0, 24)}`) {
    return { id, type: 'text', text: value, marks: [] };
}

function noteReference(id, noteId, noteType, displayMarker) {
    return { id, type: 'noteReference', text: '', marks: [], noteReference: { noteId, noteType, displayMarker } };
}

function textOf(layout, predicate) {
    const words = layout.blocks
        .filter(block => predicate(block.blockId))
        .flatMap(block => (block.segments || []).filter(segment => segment.type !== 'space' && segment.type !== 'tab'));
    return words.map(segment => segment.text ?? '').join(' ');
}

function absoluteTop(layout, block) {
    return layout.pages.slice(0, block.pageIndex).reduce((sum, page) => sum + page.height, 0) + block.rect.y;
}

function absoluteBottom(layout, block) {
    return absoluteTop(layout, block) + block.rect.height;
}

function metrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const value = String(request.text || '');
            return {
                width: Math.max(1, Array.from(value).reduce((sum, ch) => sum + (/\s/.test(ch) ? fontSize * 0.32 : fontSize * 0.52), 0)),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.25),
            };
        },
    };
}
