import assert from 'node:assert/strict';
import test from 'node:test';
import { layoutCanvasDocument } from '../pagination.mjs';
import { buildDisplayList } from '../../render/display-list.mjs';
import {
    REFLOW_DEFAULTS,
    buildBlockPageMap,
    fitImageToColumn,
    normalizeReflowOptions,
    projectReflowModel,
    readingTextScale,
    reflowPageSettings,
} from '../reflow.mjs';

// Redesign 146c7e1b, phase 31 (decision DE-PHONE-READING-REFLOW): the model is laid out at the width of a phone column instead of its A4 page. These tests
// pin the layout side: the column width, the untouched model, the table / image / float rules, the seamless galley, the block -> original page map and
// the cache contract (a reflow layout never poisons a paged one).

const A4 = { width: 794, height: 1123, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 };
const COLUMN = 374;
const REFLOW = { width: COLUMN, gutter: 20, chunkHeight: 800, topInset: 16, bottomInset: 24 };
const BODY_WIDTH = COLUMN - 40;

test('normalizeReflowOptions: null / false / inactive are not a reflow, the numbers are clamped and the signature names the geometry', () => {
    assert.equal(normalizeReflowOptions(null), null);
    assert.equal(normalizeReflowOptions(false), null);
    assert.equal(normalizeReflowOptions({ active: false, width: 300 }), null);

    const normalized = normalizeReflowOptions({ width: 10, gutter: 500, chunkHeight: 5, topInset: -4 });
    assert.equal(normalized.width, REFLOW_DEFAULTS.minWidth, 'a column narrower than the minimum is clamped up');
    assert.ok(normalized.gutter <= (normalized.width - 80) / 2, 'the gutter never eats the column');
    assert.ok(normalized.chunkHeight >= 200);
    assert.equal(normalized.topInset, 0);

    const a = normalizeReflowOptions({ width: 360 });
    const b = normalizeReflowOptions({ width: 361 });
    assert.notEqual(a.signature, b.signature);
    assert.equal(normalizeReflowOptions({ width: 360 }).signature, a.signature);
});

test('the gutter follows the column: 5 percent between 12 and 20 px, an explicit value wins; a short document still fills the minimum tail height', () => {
    assert.equal(normalizeReflowOptions({ width: 320 }).gutter, 16);
    assert.equal(normalizeReflowOptions({ width: 200 }).gutter, 12, 'never below 12');
    assert.equal(normalizeReflowOptions({ width: 800 }).gutter, 20, 'never above 20');
    assert.equal(normalizeReflowOptions({ width: 320, gutter: 30 }).gutter, 30, 'explicit');

    const short = layoutCanvasDocument(createModel({ paragraphs: 2 }), { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 3000, minTailHeight: 700 }) });
    assert.equal(short.pages.length, 1);
    assert.equal(short.pages[0].height, 700, 'the only (last) chunk is as tall as the screen');
    const plain = layoutCanvasDocument(createModel({ paragraphs: 2 }), { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 3000 }) });
    assert.ok(plain.pages[0].height < 700, 'without a minimum the chunk ends under the text');
    const tall = layoutCanvasDocument(createModel({ paragraphs: 80 }), { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 3000, minTailHeight: 700 }) });
    assert.ok(tall.pages.at(-1).height >= 700);
});

test('the text is laid out on the width of the column: page width, gutter body and every line inside it', () => {
    const model = createModel();
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });

    assert.equal(layout.pages[0].width, COLUMN);
    assert.equal(layout.pages[0].body.x, 20);
    assert.equal(layout.pages[0].body.width, BODY_WIDTH);
    for (const page of layout.pages) {
        assert.equal(page.width, COLUMN);
        assert.equal(page.body.width, BODY_WIDTH);
        assert.equal(page.columns.length, 1, 'a multi-column section reads as one column');
    }

    for (const rect of layout.textRects) {
        const page = layout.pages[rect.pageIndex];
        assert.ok(rect.rect.x >= page.body.x - 0.001, 'a run starts inside the text column');
        assert.ok(rect.rect.x + rect.rect.width <= page.body.x + page.body.width + 0.001, 'a run ends inside the text column');
    }
});

test('the reflow does not change the model: same bytes before and after, its page settings stay A4, and a paged layout of it is still A4', () => {
    const model = createModel({ floatingImage: { width: 200, height: 120, x: 260 }, table: true });
    // The first layout of any model materializes its style store (existing behaviour): the snapshot is taken after it.
    layoutCanvasDocument(model, { fontMetrics: metrics() });
    const before = JSON.stringify(model);
    layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });

    assert.ok(JSON.stringify(model) === before, 'the model is byte-identical after a reflow layout');
    assert.equal(model.pageSettings.width, 794);
    assert.equal(model.sections[0].pageSettings.width, 794);
    assert.equal(model.sections[0].properties.columns.count, 2, 'the section keeps its columns');

    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    assert.equal(paged.pages[0].width, 794, 'export / print keep laying the page out as A4');
    assert.equal(paged.pages[0].body.x, 72);
});

test('a table wider than the column fits it: the table and every cell stay inside the text column and the cells wrap', () => {
    const model = createModel({ table: true });
    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });

    const pagedTable = paged.blocks.find(block => block.type === 'table');
    const table = reflowed.blocks.find(block => block.type === 'table');
    assert.ok(pagedTable.rect.width > BODY_WIDTH, 'the fixture table is wider than the phone column when paged');
    // a table may use the side gutters of the text column (all but 4 px of them): it stays inside the PAGE, 4 px from its edges
    assert.ok(table.rect.width <= COLUMN - 8 + 0.001, `the table (${table.rect.width}) fits the page (${COLUMN})`);
    assert.ok(table.rect.x >= 4 - 0.001);

    const nested = reflowed.blocks.filter(block => block.cell?.tableId === 'table-1');
    assert.ok(nested.length >= 8);
    for (const block of nested) {
        assert.ok(block.rect.x >= table.rect.x - 0.001 && block.rect.x + block.rect.width <= table.rect.x + table.rect.width + 0.001, `${block.blockId} stays inside the table`);
    }

    const pagedCell = paged.blocks.find(block => block.blockId === 'table-1-r2c3-p');
    const cell = reflowed.blocks.find(block => block.blockId === 'table-1-r2c3-p');
    assert.ok(cell.lines.length > pagedCell.lines.length, 'a narrower cell wraps onto more lines');
});

test('a floating image is laid out inline in the reflow: it no longer narrows the text beside it and sits in the flow', () => {
    const model = createModel({ floatingImage: { width: 200, height: 120, x: 260 } });
    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const pagedImage = paged.objectLayouts.find(item => item.blockId === 'img');
    assert.equal(pagedImage.object.isFloating, true, 'precondition: the fixture image floats when paged');

    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    const image = reflowed.objectLayouts.find(item => item.blockId === 'img');
    assert.equal(image.object.isFloating, false);
    assert.equal(image.object.wrapMode, 'Inline');
    assert.equal(image.object.layoutKind, 'Inline');

    // The flow runs past the image (an inline image pushes the following text down) and the text keeps the full column width.
    const after = reflowed.blocks.find(block => block.blockId === 'after');
    assert.ok(after.rect.y >= image.rect.y + image.rect.height - 1, 'the paragraph after the image starts below it');
    for (const line of after.lines.filter(item => (item.segments || []).some(segment => segment.type !== 'space')).slice(0, -1)) {
        assert.ok(line.rect.width > BODY_WIDTH - 60, `a line of the paragraph is not narrowed by a float (width ${line.rect.width})`);
        assert.ok(line.rect.x <= 20 + 1, 'the text keeps the left edge of the column');
    }
});

test('an image never exceeds the column: width clamped to the text column, aspect ratio kept, centred in it', () => {
    const model = createModel({ inlineImage: { width: 700, height: 350 } });
    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    const image = reflowed.objectLayouts.find(item => item.blockId === 'img');

    assert.ok(image.rect.width <= BODY_WIDTH + 0.001);
    assert.ok(Math.abs(image.rect.height / image.rect.width - 0.5) < 0.01, 'the aspect ratio of the picture is kept');
    assert.ok(image.rect.x >= 20 - 0.001 && image.rect.x + image.rect.width <= 20 + BODY_WIDTH + 0.001);

    const small = layoutCanvasDocument(createModel({ inlineImage: { width: 120, height: 60 } }), { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    assert.equal(small.objectLayouts.find(item => item.blockId === 'img').rect.width, 120, 'a small image is not enlarged');
});

test('fitImageToColumn is pure: it shrinks, never enlarges and keeps the ratio', () => {
    assert.deepEqual(fitImageToColumn(700, 350, 334), { width: 334, height: 167 });
    assert.deepEqual(fitImageToColumn(100, 50, 334), { width: 100, height: 50 });
});

test('the galley is seamless: chunk pages of one height with no vertical margin, the first has the top inset and the last ends under the last line', () => {
    const layout = layoutCanvasDocument(createModel({ paragraphs: 40 }), { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });

    assert.ok(layout.pages.length >= 3, `the text needs several chunks (${layout.pages.length})`);
    assert.equal(layout.pages[0].body.y, 16, 'the first chunk starts with the top inset');
    for (let index = 1; index < layout.pages.length; index += 1) {
        assert.equal(layout.pages[index].body.y, 0, 'a seam adds no vertical margin');
    }

    for (const page of layout.pages.slice(0, -1)) {
        assert.equal(page.height, 800, 'a full chunk has the chunk height');
        assert.equal(page.body.y + page.body.height, 800);
    }

    const last = layout.pages.at(-1);
    assert.ok(last.height < 800, 'the last chunk is trimmed to the text');
    const lastBottom = Math.max(...layout.blocks.filter(block => block.pageIndex === last.index).map(block => block.rect.y + block.rect.height));
    assert.ok(last.height >= lastBottom, 'the trimmed chunk still holds its last line');
    assert.ok(last.height <= lastBottom + 24 + 12, `the trimmed chunk ends close under the last line (${last.height} vs ${lastBottom})`);

    // no line crosses a seam
    for (const block of layout.blocks) {
        const page = layout.pages[block.pageIndex];
        for (const line of block.lines || []) {
            assert.ok(line.rect.y + line.rect.height <= page.height + 0.001, 'a line ends inside its chunk');
        }
    }
});

test('a document that ends exactly at a chunk seam leaves no empty trailing page', () => {
    const layout = layoutCanvasDocument(createModel({ paragraphs: 40 }), { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 800 }) });
    const lastPageWithContent = Math.max(...layout.blocks.map(block => block.pageIndex));
    assert.equal(layout.pages.length - 1, lastPageWithContent);
});

test('page breaks only end the chunk in the reflow: the text after one continues in the flow, not on a fresh A4 page', () => {
    const model = createModel({ pageBreak: true });
    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, chunkHeight: 6000 }) });

    assert.ok(paged.pages.length >= 2, 'precondition: the page break starts a second A4 page');
    assert.equal(reflowed.pages.length, 1, 'the whole short document fits one galley chunk');
    const before = reflowed.blocks.find(block => block.blockId === 'before-break');
    const after = reflowed.blocks.find(block => block.blockId === 'after-break');
    assert.ok(after.rect.y >= before.rect.y + before.rect.height - 1);
});

test('the display list of a reflow draws no header, footer, page guides or border; the page keeps only its fill', () => {
    const model = createModel({ headerFooter: true });
    const paged = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics() });
    assert.ok(paged.commands.some(command => command.type === 'headerFooterFrame'), 'precondition: the paged page has a header / footer');
    assert.ok(paged.commands.some(command => command.type === 'marginGuide'));

    const reflowed = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    assert.equal(reflowed.commands.some(command => command.type === 'headerFooterFrame'), false);
    assert.equal(reflowed.commands.some(command => command.type === 'marginGuide' || command.type === 'pageBorder' || command.type === 'bodyArea'), false);
    assert.ok(reflowed.commands.some(command => command.type === 'pageFill'), 'the page is still filled');
    assert.ok(reflowed.commands.some(command => command.type === 'textRun'), 'the body text is painted');
    assert.equal(reflowed.pages[0].width, COLUMN);
});

test('a phone\'s fitted page (hidePageGuides) draws no body outline, margin guide or empty header / footer outlines - and keeps the header / footer text', () => {
    const model = createModel({ headerFooter: true });
    const normal = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics() });
    const phone = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: metrics(), hidePageGuides: true });

    for (const type of ['bodyArea', 'marginGuide', 'headerFooterFrame']) {
        assert.ok(normal.commands.some(command => command.type === type), `precondition: a normal page draws ${type}`);
        assert.equal(phone.commands.some(command => command.type === type), false, `${type} is not drawn on the phone`);
    }

    assert.ok(phone.commands.some(command => command.type === 'pageFill'));
    assert.ok(phone.commands.some(command => command.type === 'textRun' && /Header text/.test(command.text)), 'the header text stays');
    assert.equal(phone.pages[0].width, 794, 'still the paged A4 page');
});

test('the block -> page map of a PAGED layout names the original page of every block; it differs from the galley', () => {
    const model = createModel({ paragraphs: 60 });
    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const map = buildBlockPageMap(paged);

    assert.equal(map.get('heading'), 0);
    assert.equal(map.get('p0'), 0);
    assert.ok(map.get('p59') >= 1, 'a late paragraph is on a later A4 page');

    let previous = 0;
    for (let index = 0; index < 60; index += 1) {
        const page = map.get(`p${index}`);
        assert.ok(page >= previous, 'the map is monotonic over the document order');
        previous = page;
    }

    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions(REFLOW) });
    assert.ok(reflowed.pages.length > paged.pages.length, 'the narrow galley is longer than the A4 pages - the map must come from the paged layout');
});

test('the layout cache: the same reflow is served from it, another width is not, and a reflow never poisons a paged layout', () => {
    const model = createModel({ paragraphs: 12 });
    const cache = new Map();
    layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache, reflow: normalizeReflowOptions(REFLOW) });
    const again = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache, reflow: normalizeReflowOptions(REFLOW) });
    assert.ok(again.cacheStats.hits > 0, 'an unchanged reflow reuses the cached blocks');

    const narrower = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache, reflow: normalizeReflowOptions({ ...REFLOW, width: 320 }) });
    const freshNarrower = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions({ ...REFLOW, width: 320 }) });
    assert.deepEqual(stripVolatile(narrower), stripVolatile(freshNarrower), 'a cached layout at another width equals the fresh one');

    const pagedAfter = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    const pagedFresh = layoutCanvasDocument(model, { fontMetrics: metrics() });
    assert.deepEqual(stripVolatile(pagedAfter), stripVolatile(pagedFresh), 'the paged layout after a reflow equals a fresh paged layout');
});

test('a partial (budgeted) reflow layout resumes into the same galley as a full one', () => {
    const model = createModel({ paragraphs: 60 });
    const reflow = normalizeReflowOptions(REFLOW);
    const full = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow });
    const first = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow, budget: { maxPages: 1 } });
    assert.equal(first.layoutComplete, false);
    const resumed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow, resume: first.resume });

    assert.equal(resumed.layoutComplete, true);
    assert.equal(resumed.pages.length, full.pages.length);
    assert.equal(resumed.pages.at(-1).height, full.pages.at(-1).height, 'the trimmed last chunk is the same');
});

test('reflowPageSettings: the column is the page, the gutter the side margins, no vertical margin', () => {
    const settings = reflowPageSettings(A4, normalizeReflowOptions(REFLOW));
    assert.deepEqual(
        [settings.width, settings.height, settings.marginLeft, settings.marginRight, settings.marginTop, settings.marginBottom],
        [COLUMN, 800, 20, 20, 0, 0]);
});

test('a floating drawing RUN inside a paragraph is projected to an inline one no wider than the column - the model keeps its own copy, a model without one is shared', () => {
    const plain = createModel({ paragraphs: 2 });
    const reflow = normalizeReflowOptions(REFLOW);
    assert.equal(projectReflowModel(plain, reflow), plain, 'nothing to project: the very same model');

    const model = createModel({ paragraphs: 1 });
    const run = {
        id: 'drawing-run',
        type: 'drawing',
        drawing: {
            objectId: 'drawing-1',
            url: 'data:image/png;base64,iVBORw0KGgo=',
            layout: { kind: 1, wrapMode: 'Square', transform: { width: 600, height: 300 }, position: { x: 200, y: 0 } },
        },
    };
    model.sections[0].blocks[1].content.runs.push(run);
    model.body.blocks = model.sections[0].blocks;
    layoutCanvasDocument(model, { fontMetrics: metrics() });
    const before = JSON.stringify(model);

    const projected = projectReflowModel(model, reflow);
    assert.notEqual(projected, model);
    assert.ok(JSON.stringify(model) === before, 'the source model is untouched');
    assert.equal(projectReflowModel(model, reflow), projected, 'memoized: a resume token that compares the model by reference stays valid');

    const drawing = projected.sections[0].blocks[1].content.runs.at(-1).drawing;
    assert.equal(drawing.layout.wrapMode, 'Inline');
    assert.equal(drawing.layout.kind, 'Inline');
    assert.ok(drawing.layout.transform.width <= BODY_WIDTH);
    assert.ok(Math.abs(drawing.layout.transform.height / drawing.layout.transform.width - 0.5) < 0.01, 'the ratio is kept');

    const paged = layoutCanvasDocument(model, { fontMetrics: metrics() });
    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow });
    assert.ok(paged.pages.length >= 1);
    assert.equal((reflowed.objectLayouts || []).some(item => item.object?.isFloating === true), false, 'nothing floats in the galley');
});

test('readingTextScale: 1 for a body of 16 px or more, otherwise the scale that reaches 16 px, capped, rounded to a percent', () => {
    const normalAt = pt => ({ styles: [{ id: 'normal', name: 'Normal', type: 'paragraph', isPrimary: true, characterFormat: { fontSize: pt } }] });
    assert.equal(readingTextScale(normalAt(12)), 1, '12 pt = 16 px');
    assert.equal(readingTextScale(normalAt(14)), 1, 'above the floor');
    assert.equal(readingTextScale(normalAt(11)), 1.1, '11 pt = 14.67 px');
    assert.equal(readingTextScale({}), 1.1, 'the default body is 11 pt');
    assert.equal(readingTextScale(normalAt(6)), 1.25, 'capped: a tiny body is not blown up past a quarter');
    assert.equal(readingTextScale(null), 1.1);
    assert.equal(readingTextScale(normalAt(11), { minBodyPx: 14 }), 1, 'the floor is a parameter');
});

// Review round: a table in the reflow never breaks a word in the middle - the columns get at least the width of their longest word.
test('a narrow table keeps every word whole: columns never shrink below their longest word (padding halved when that is what makes it fit)', () => {
    const model = createModel();
    const words = ['Alignment', 'Centered', 'properties'];
    const rows = [0, 1].map(rowIndex => ({
        id: `wr${rowIndex}`,
        cells: words.map((word, columnIndex) => ({
            id: `w-r${rowIndex}c${columnIndex}`, columnSpan: 1, rowSpan: 1, merge: { isOrigin: true }, padding: 6,
            blocks: [{ id: `w-r${rowIndex}c${columnIndex}-p`, type: 'paragraph', order: 1, paragraphProperties: { alignment: 0, lineSpacing: 1.1 },
                content: { type: 'paragraph', runs: [{ id: `w-r${rowIndex}c${columnIndex}-run`, type: 'text', text: word, marks: [] }] } }],
        })),
    }));
    const block = { id: 'word-table', sectionId: 's1', type: 'table', order: 5, content: { type: 'table', table: { layout: { cellPadding: 6 }, rows } } };
    model.sections[0].blocks.push(block);
    model.body.blocks = model.sections[0].blocks;

    const reflowed = layoutCanvasDocument(model, { fontMetrics: metrics(), reflow: normalizeReflowOptions({ width: 262, gutter: 20 }) });
    const table = reflowed.blocks.find(item => item.blockId === 'word-table');
    assert.ok(table.rect.width <= 262 - 8 + 0.001 && table.rect.x >= 4 - 0.001, 'the table is inside the page (the side gutters minus 4 px are the table\'s too)');
    for (const rowIndex of [0, 1]) {
        words.forEach((word, columnIndex) => {
            const cell = reflowed.blocks.find(item => item.blockId === `w-r${rowIndex}c${columnIndex}-p`);
            assert.equal(cell.lines.length, 1, `"${word}" stays on one line (no mid-word break)`);
        });
    }
});

function stripVolatile(layout) {
    return JSON.parse(JSON.stringify({
        pages: layout.pages,
        blocks: layout.blocks,
        objectLayouts: layout.objectLayouts,
        textRects: layout.textRects,
    }));
}

function createModel(options = {}) {
    const blocks = [];
    let order = 1;
    blocks.push(paragraph('heading', 'Project Aurora - a proposal that is long enough to wrap on a phone column', order++));
    if (options.floatingImage) {
        blocks.push(image('img', { ...options.floatingImage, mode: 'Square', y: 0 }, order++));
    }

    if (options.inlineImage) {
        blocks.push(image('img', { ...options.inlineImage, mode: 'Inline', x: 0, y: 0 }, order++));
    }

    if (options.floatingImage || options.inlineImage) {
        blocks.push(paragraph('after', Array.from({ length: 6 }, () => 'The text after the picture has to keep the whole width of the column.').join(' '), order++));
    }

    if (options.table) {
        blocks.push(table(order++));
    }

    if (options.pageBreak) {
        blocks.push(paragraph('before-break', 'Text before the break.', order++));
        blocks.push({ id: 'break', type: 'pageBreak', order: order++, content: { type: 'pageBreak' } });
        blocks.push(paragraph('after-break', 'Text after the break.', order++));
    }

    for (let index = 0; index < (options.paragraphs || 0); index += 1) {
        blocks.push(paragraph(`p${index}`, `Paragraph ${index}: ${Array.from({ length: 5 }, () => 'the parties agree to the stated terms and conditions').join(', ')}.`, order++));
    }

    const model = {
        documentId: 'reflow-layout',
        pageSettings: A4,
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 16, paragraphSpacingAfter: 8 },
        sections: [{
            id: 's1',
            order: 0,
            pageSettings: A4,
            properties: {
                columns: { count: 2, spacing: 12 },
                ...(options.headerFooter ? { headerFooterReferences: [{ id: 'h1', type: 0, scope: 0 }, { id: 'f1', type: 1, scope: 0 }] } : {}),
            },
            blocks,
        }],
        body: { blocks },
    };
    if (options.headerFooter) {
        model.headersFooters = [
            { id: 'h1', type: 0, scope: 0, sectionId: 's1', blocks: [paragraph('hb', 'Header text', 1)] },
            { id: 'f1', type: 1, scope: 0, sectionId: 's1', blocks: [paragraph('fb', 'Footer text', 1)] },
        ];
    }

    return model;
}

function paragraph(id, text, order) {
    return {
        id,
        sectionId: 's1',
        type: 'paragraph',
        order,
        paragraphProperties: { alignment: 'left', lineSpacing: 1.1 },
        content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }] },
    };
}

function image(id, { width, height, x = 0, y = 0, mode }, order) {
    return {
        id,
        sectionId: 's1',
        type: 'image',
        order,
        content: {
            type: 'image',
            image: {
                objectId: id,
                url: 'data:image/png;base64,iVBORw0KGgo=',
                layout: {
                    kind: mode === 'Inline' ? 0 : 1,
                    wrapMode: mode,
                    transform: { width, height },
                    position: { x, y, verticalRelativeTo: 'paragraph' },
                },
            },
        },
    };
}

function table(order) {
    const row = (rowIndex, texts) => ({
        id: `row-${rowIndex}`,
        cells: texts.map((text, columnIndex) => ({
            id: `table-1-r${rowIndex}c${columnIndex + 1}`,
            columnSpan: 1,
            rowSpan: 1,
            width: 200,
            merge: { isOrigin: true },
            padding: 6,
            blocks: [{
                id: `table-1-r${rowIndex}c${columnIndex + 1}-p`,
                type: 'paragraph',
                order: 1,
                paragraphProperties: { alignment: 0, lineSpacing: 1.1 },
                content: { type: 'paragraph', runs: [{ id: `table-1-r${rowIndex}c${columnIndex + 1}-run`, type: 'text', text, marks: [] }] },
            }],
        })),
    });
    return {
        id: 'table-1',
        sectionId: 's1',
        type: 'table',
        order,
        content: {
            type: 'table',
            table: {
                layout: { cellPadding: 6 },
                rows: [
                    row(1, ['Phase', 'Date', 'Description', 'Owner']),
                    row(2, ['Preparation', 'Q2 2025', 'Analysis of the requirements and the design of the solution', 'Team A']),
                    row(3, ['Implementation', 'Q3 2025', 'Deployment of the system and migration of the data', 'Team B']),
                ],
            },
        },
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
