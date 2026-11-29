import assert from 'node:assert/strict';
import test from 'node:test';
import { layoutCanvasDocument } from '../pagination.mjs';

// Phase 30 (decision DE-LAYOUT-CACHE-THEME-KEYED): a cached (incremental) layout must ALWAYS equal a fresh full layout of the same model -
// pages, blocks (lines, y positions), text rects, list labels - when the theme changes between passes and when the document ends on a page
// break or on an empty paragraph after one (the trailing empty page must not be lost by block reuse).

function snapshot(layout) {
    return JSON.stringify({
        pages: layout.pages,
        blocks: layout.blocks,
        objectLayouts: layout.objectLayouts,
        textRects: layout.textRects,
        listLabels: layout.listLabels,
        lineNumbers: layout.lineNumbers,
    });
}

function assertCachedEqualsFresh(model, cache, label) {
    const incremental = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    const fresh = layoutCanvasDocument(model, { fontMetrics: metrics() });
    assert.equal(incremental.pages.length, fresh.pages.length, `${label}: page count`);
    assert.equal(snapshot(incremental), snapshot(fresh), `${label}: cached layout equals fresh layout`);
    return { incremental, fresh };
}

for (const [key, from, to] of [
    ['bodyFontSize', 12, 20],
    ['bodyFontFamily', 'Arial', 'Georgia'],
    ['paragraphSpacingAfter', 8, 30],
    ['bodyTextColor', '#111827', '#aa0000'],
]) {
    test(`a theme change of ${key} invalidates the cached block layouts`, () => {
        const cache = new Map();
        const model = buildModel(14);
        model.theme[key] = from;
        assertCachedEqualsFresh(model, cache, 'cold');

        const changed = { ...model, theme: { ...model.theme, [key]: to } };
        const { incremental } = assertCachedEqualsFresh(changed, cache, `after ${key} change`);
        assert.equal(incremental.cacheStats.hits, 0, `${key}: no stale block may be reused`);
    });
}

// The model is immutable by convention (a theme edit produces a NEW theme object, exactly like a block edit produces a new block); mutating
// `model.theme` in place is unsupported and is not exercised here.
test('a new theme object with a changed and then a restored font size is detected', () => {
    const cache = new Map();
    const model = buildModel(10);
    assertCachedEqualsFresh(model, cache, 'cold');
    const changed = { ...model, theme: { ...model.theme, bodyFontSize: 18 } };
    assertCachedEqualsFresh(changed, cache, 'changed');
    const back = { ...model, theme: { ...model.theme, bodyFontSize: 12 } };
    assertCachedEqualsFresh(back, cache, 'back');
});

test('a theme change that only touches paint-only keys keeps the cache warm', () => {
    const cache = new Map();
    const model = buildModel(10);
    model.theme.pageBackgroundPaint = '#ffffff';
    layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    const changed = { ...model, theme: { ...model.theme, pageBackgroundPaint: '#fafafa', pageShadow: 'none', marginGuidePaint: '#abcdef' } };
    const second = layoutCanvasDocument(changed, { fontMetrics: metrics(), layoutCache: cache });
    assert.equal(second.cacheStats.misses, 0, 'paint-only theme keys are not part of the block cache key');
    const fresh = layoutCanvasDocument(changed, { fontMetrics: metrics() });
    assert.equal(snapshot(second), snapshot(fresh));
});

test('a document ending on a page break keeps its trailing page when an unrelated block is edited', () => {
    const cache = new Map();
    const model = buildModel(6);
    model.body.blocks.push(pageBreak('br-end'));
    const cold = assertCachedEqualsFresh(model, cache, 'cold');

    const edited = structuredClone(model);
    edited.body.blocks[2].content.runs[0].text = edited.body.blocks[2].content.runs[0].text.replace('keeps', 'keepX');
    const { incremental, fresh } = assertCachedEqualsFresh(edited, cache, 'edited');
    assert.equal(incremental.pages.length, cold.fresh.pages.length, 'the page count does not change');
    assert.equal(incremental.pages.length, fresh.pages.length);
    assert.ok(incremental.cacheStats.hits > 0, 'the unchanged blocks are still reused');
});

test('a reused paragraph opens the same trailing page its fresh layout opened (line-breaker probe past the page bottom)', () => {
    // Some paragraph counts end a body so close to the page bottom that the line breaker probes the next page for one more line: the fresh layout
    // then owns a trailing page with no block on it. Every such document must keep that page when an early block is edited and the rest is reused.
    let probed = 0;
    for (let count = 6; count <= 40; count += 1) {
        const model = buildModel(count);
        const fresh = layoutCanvasDocument(model, { fontMetrics: metrics() });
        const lastPage = Math.max(...fresh.blocks.map(block => block.pageIndex));
        if (fresh.pages.length - 1 === lastPage) {
            continue;
        }

        probed += 1;
        const cache = new Map();
        layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
        const edited = structuredClone(model);
        edited.body.blocks[0].content.runs[0].text = edited.body.blocks[0].content.runs[0].text.replace('keeps', 'keepX');
        const { incremental } = assertCachedEqualsFresh(edited, cache, `${count} paragraphs`);
        assert.equal(incremental.pages.length, fresh.pages.length, `${count} paragraphs: trailing page kept`);
        assert.ok(incremental.cacheStats.hits > 0, `${count} paragraphs: the rest is reused`);
    }

    assert.ok(probed > 0, 'the sweep finds at least one document with a trailing probe page');
});

test('a document ending on an empty paragraph after a page break keeps its trailing page', () => {
    const cache = new Map();
    const model = buildModel(6);
    model.body.blocks.push(pageBreak('br-end'), emptyParagraph('empty-end'));
    const cold = assertCachedEqualsFresh(model, cache, 'cold');
    assert.equal(cold.fresh.pages.length, 2, 'fresh layout has the trailing empty page');

    const edited = structuredClone(model);
    edited.body.blocks[1].content.runs[0].text = edited.body.blocks[1].content.runs[0].text.replace('keeps', 'keepX');
    const { incremental } = assertCachedEqualsFresh(edited, cache, 'edited');
    assert.equal(incremental.pages.length, 2, 'cached layout keeps the trailing empty page');

    const trailingEdited = structuredClone(edited);
    trailingEdited.body.blocks.push(emptyParagraph('empty-extra'));
    assertCachedEqualsFresh(trailingEdited, cache, 'extra trailing paragraph');
});

test('a body that fills a page exactly and ends on empty paragraphs matches fresh through edits', () => {
    const cache = new Map();
    const model = buildModel(40);
    model.body.blocks.push(emptyParagraph('e1'), emptyParagraph('e2'), emptyParagraph('e3'));
    assertCachedEqualsFresh(model, cache, 'cold');
    for (let index = 0; index < 8; index += 1) {
        model.body.blocks.push(emptyParagraph(`more-${index}`));
        assertCachedEqualsFresh({ ...model, body: { blocks: [...model.body.blocks] } }, cache, `growing ${index}`);
    }
});

test('a table that ends at, or spills past, the page bottom is reused with the pages its fresh layout opened', () => {
    let tableOnLaterPage = 0;
    for (let count = 2; count <= 36; count += 1) {
        const model = buildModel(count);
        model.body.blocks.push(buildTableBlock('tbl'), paragraph('tail', 'tail'));
        model.body.blocks.forEach((block, index) => { block.order = index + 1; });
        const cache = new Map();
        const cold = assertCachedEqualsFresh(model, cache, `${count} paragraphs before a table, cold`);
        if (cold.fresh.blocks.some(block => block.type === 'table' && block.pageIndex > 0)) {
            tableOnLaterPage += 1;
        }

        const edited = structuredClone(model);
        edited.body.blocks[0].content.runs[0].text = edited.body.blocks[0].content.runs[0].text.replace('keeps', 'keepX');
        const { incremental } = assertCachedEqualsFresh(edited, cache, `${count} paragraphs before a table, edited`);
        assert.ok(incremental.cacheStats.reusedBlockIds.includes('tbl'), `${count}: the table is reused from the cache`);
    }

    assert.ok(tableOnLaterPage > 0, 'the sweep covers a table that moves to a later page');
});

test('a table that ends the document keeps its trailing page through an earlier edit', () => {
    for (let count = 2; count <= 36; count += 1) {
        const model = buildModel(count);
        model.body.blocks.push(buildTableBlock('tbl'));
        const cache = new Map();
        assertCachedEqualsFresh(model, cache, `${count}: cold`);
        const edited = structuredClone(model);
        edited.body.blocks[0].content.runs[0].text = edited.body.blocks[0].content.runs[0].text.replace('keeps', 'keepX');
        assertCachedEqualsFresh(edited, cache, `${count}: edited`);
    }
});

test('property: random edits and theme changes keep the cached layout equal to a fresh one', () => {
    const rand = mulberry32(0x30c0ffee);
    const pick = list => list[Math.floor(rand() * list.length)];
    const cache = new Map();
    let model = buildModel(12);
    let counter = 0;
    assertCachedEqualsFresh(model, cache, 'cold');
    const iterations = 240;

    for (let iteration = 0; iteration < iterations; iteration += 1) {
        const blocks = [...model.body.blocks];
        let theme = model.theme;
        const action = pick(['text', 'text', 'text', 'insertPara', 'insertEmpty', 'insertBreak', 'insertTable', 'editCell', 'remove', 'theme', 'theme', 'swap']);
        if (action === 'text' && blocks.length > 0) {
            const index = Math.floor(rand() * blocks.length);
            const block = structuredClone(blocks[index]);
            const run = block.content?.runs?.[0];
            if (run) {
                run.text = rand() < 0.5 ? `${run.text} ${'word '.repeat(Math.floor(rand() * 30))}`.trimEnd() : run.text.slice(0, Math.max(0, run.text.length - Math.floor(rand() * 20)));
                blocks[index] = block;
            }
        } else if (action === 'insertPara') {
            blocks.splice(Math.floor(rand() * (blocks.length + 1)), 0, paragraph(`n${counter++}`, 'inserted '.repeat(Math.floor(rand() * 60))));
        } else if (action === 'insertEmpty') {
            blocks.splice(Math.floor(rand() * (blocks.length + 1)), 0, emptyParagraph(`n${counter++}`));
        } else if (action === 'insertTable') {
            blocks.splice(Math.floor(rand() * (blocks.length + 1)), 0, buildTableBlock(`n${counter++}`));
        } else if (action === 'editCell') {
            const tables = blocks.map((block, index) => ({ block, index })).filter(entry => entry.block.type === 'table');
            if (tables.length > 0) {
                const { block, index } = pick(tables);
                const edited = structuredClone(block);
                const cell = edited.content.table.rows[1 + Math.floor(rand() * 2)].cells[Math.floor(rand() * 2)];
                cell.blocks[0].content.runs[0].text += ` ${'cell '.repeat(Math.floor(rand() * 12))}`.trimEnd();
                blocks[index] = edited;
            }
        } else if (action === 'insertBreak') {
            blocks.splice(Math.floor(rand() * (blocks.length + 1)), 0, pageBreak(`n${counter++}`));
        } else if (action === 'remove' && blocks.length > 2) {
            blocks.splice(Math.floor(rand() * blocks.length), 1);
        } else if (action === 'swap' && blocks.length > 2) {
            const a = Math.floor(rand() * blocks.length);
            const b = Math.floor(rand() * blocks.length);
            [blocks[a], blocks[b]] = [blocks[b], blocks[a]];
        } else if (action === 'theme') {
            theme = {
                ...theme,
                bodyFontSize: pick([10, 11, 12, 14, 18]),
                bodyFontFamily: pick(['Arial', 'Georgia', 'Aptos, Arial, sans-serif']),
                paragraphSpacingAfter: pick([0, 6, 8, 16]),
                bodyTextColor: pick(['#111827', '#223344']),
            };
        }

        model = { ...model, theme, body: { blocks: blocks.map((block, order) => ({ ...block, order: order + 1 })) } };
        assertCachedEqualsFresh(model, cache, `iteration ${iteration} (${action})`);
    }
});

function buildTableBlock(id) {
    const cell = (cellId, value) => ({
        id: cellId,
        blocks: [{ id: `${cellId}-p`, type: 'paragraph', content: { type: 'paragraph', runs: [{ id: `${cellId}-run`, type: 'text', text: value, marks: [] }] } }],
    });
    return {
        id,
        type: 'table',
        order: 0,
        content: {
            type: 'table',
            table: {
                layout: { cellPadding: 5 },
                rows: [
                    { id: `${id}-r1`, cells: [cell(`${id}-r1c1`, 'Name'), cell(`${id}-r1c2`, 'Value')] },
                    { id: `${id}-r2`, cells: [cell(`${id}-r2c1`, 'Item one'), cell(`${id}-r2c2`, 'First value')] },
                    { id: `${id}-r3`, cells: [cell(`${id}-r3c1`, 'Item two'), cell(`${id}-r3c2`, 'Second value')] },
                ],
            },
        },
    };
}

function mulberry32(seed) {
    let state = seed >>> 0;
    return () => {
        state = (state + 0x6D2B79F5) >>> 0;
        let t = state;
        t = Math.imul(t ^ (t >>> 15), t | 1);
        t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}

function paragraph(id, text) {
    return {
        id,
        type: 'paragraph',
        order: 0,
        paragraphProperties: { alignment: 'left', lineSpacing: 1.1 },
        content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text: `${id} keeps deterministic descriptive contract text here. ${text}`.trim(), marks: [] }] },
    };
}

function emptyParagraph(id) {
    return { id, type: 'paragraph', order: 0, content: { type: 'paragraph', runs: [] } };
}

function pageBreak(id) {
    return { id, type: 'pageBreak', order: 0, content: { type: 'pageBreak' } };
}

function buildModel(count) {
    return {
        documentId: 'phase30-cache-equivalence',
        pageSettings: { width: 600, height: 500, marginTop: 48, marginRight: 48, marginBottom: 48, marginLeft: 48 },
        theme: { bodyFontFamily: 'Arial', bodyFontSize: 12, paragraphSpacingAfter: 8 },
        body: { blocks: Array.from({ length: count }, (_, index) => ({ ...paragraph(`p${index}`, ''), order: index + 1 })) },
    };
}

function metrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const text = String(request.text || '');
            const family = String(request.fontFamily || '');
            const factor = family.startsWith('Georgia') ? 0.58 : 0.52;
            return {
                width: Math.max(1, Array.from(text).reduce((sum, ch) => sum + (/\s/.test(ch) ? fontSize * 0.32 : fontSize * factor), 0)),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.25),
            };
        },
    };
}
