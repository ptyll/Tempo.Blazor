import assert from 'node:assert/strict';
import test from 'node:test';
import { pageSignature } from '../../perf/tile-cache.mjs';
import { createCanvasStack } from '../canvas-stack.mjs';
import { createHeaderFooterSignature } from '../../layout/header-footer-layout.mjs';
import { layoutCanvasDocument } from '../../layout/pagination.mjs';
import { buildDisplayList, commandsForPage, createDisplayListPageCache } from '../display-list.mjs';

// Phase 24 (plan 146c7e1b, decision DE-DISPLAY-LIST-INCREMENTAL): typing in a long document must not
// re-assemble the whole display list. The display list is cached PER PAGE, keyed by what the page is made
// of (frame, block fragments, list labels, line numbers, header/footer, notes); an edit rebuilds only the
// pages whose key changed, and the output stays byte-identical to a fresh, uncached build.

const LONG = 500;

function caches() {
    return { layoutCache: new Map(), commandCache: new WeakMap(), pageCache: createDisplayListPageCache(), fontMetrics: metrics() };
}

test('one character typed on page 1 of a 500-block document rebuilds at most two pages', () => {
    const model = buildModel(LONG);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, options);
    assert.ok(cold.pageCount > 15, 'the fixture must span many pages');
    assert.equal(cold.pageCacheStats.rebuiltPages.length, cold.pageCount, 'the cold build assembles every page');

    const edited = editBlock(model, 2, 'keeps', 'keepX');
    const warm = buildDisplayList(edited, layout, options);
    assert.ok(warm.pageCacheStats.rebuiltPages.length <= 2, `rebuilt pages: ${warm.pageCacheStats.rebuiltPages.join(',')}`);
    assert.deepEqual(warm.pageCacheStats.rebuiltPages, [0]);
    assert.equal(warm.pageCacheStats.hits, cold.pageCount - 1);
    assert.equal(warm.commands.length, cold.commands.length);
});

test('the incremental display list is byte-identical to a fresh uncached build', () => {
    const model = buildModel(LONG);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    buildDisplayList(model, layout, options);
    const edited = editBlock(model, 2, 'keeps', 'keepX');
    const incremental = buildDisplayList(edited, layout, options);
    const fresh = buildDisplayList(edited, layout, { fontMetrics: metrics() });
    assert.equal(JSON.stringify(incremental.commands), JSON.stringify(fresh.commands));
    assert.equal(incremental.textRunCount, fresh.textRunCount);
    assert.equal(incremental.pageCount, fresh.pageCount);
});

test('an unchanged rebuild reuses every page and an edit in the middle rebuilds only its page', () => {
    const model = buildModel(LONG);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, options);
    const same = buildDisplayList(model, layout, options);
    assert.deepEqual(same.pageCacheStats.rebuiltPages, []);
    assert.equal(same.pageCacheStats.hits, cold.pageCount);

    const edited = editBlock(model, 250, 'keeps', 'keepX');
    const mid = buildDisplayList(edited, layout, options);
    assert.equal(mid.pageCacheStats.rebuiltPages.length, 1);
    assert.ok(mid.pageCacheStats.rebuiltPages[0] > 5 && mid.pageCacheStats.rebuiltPages[0] < cold.pageCount - 5);
});

test('commandsForPage returns the page commands in order, equal to filtering the whole list', () => {
    const model = buildModel(60);
    const layout = { pageSettings: model.pageSettings };
    const list = buildDisplayList(model, layout, caches());
    for (const page of list.pages) {
        const expected = list.commands.filter(command => command.pageIndex === page.index);
        assert.deepEqual(commandsForPage(list, page.index), expected);
    }
    assert.deepEqual(commandsForPage({ commands: list.commands }, 1), list.commands.filter(command => command.pageIndex === 1));
});

test('the tile-cache page signature equals the whole-list scan and an unchanged page keeps its signature across an edit', () => {
    const model = buildModel(120);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, options);
    for (const page of cold.pages) {
        assert.equal(pageSignature(cold, page.index), pageSignature({ commands: cold.commands }, page.index));
    }

    const warm = buildDisplayList(editBlock(model, 2, 'keeps', 'keepX'), layout, options);
    assert.notEqual(pageSignature(warm, 0), pageSignature(cold, 0), 'the edited page changes its signature');
    assert.equal(pageSignature(warm, 3), pageSignature(cold, 3), 'an untouched page keeps it');
    assert.equal(pageSignature(warm, 3), pageSignature({ commands: warm.commands }, 3));
});

test('sequence is assigned per page and keeps the paint order', () => {
    const model = buildModel(60);
    const list = buildDisplayList(model, { pageSettings: model.pageSettings }, caches());
    for (const page of list.pages) {
        const sequences = commandsForPage(list, page.index).map(command => command.sequence);
        assert.deepEqual(sequences, sequences.map((_, index) => index), 'page-local, gap-free, ascending');
    }
});

test('invalidation: a theme, style or page-setting change rebuilds the affected pages', () => {
    const model = buildModel(80);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, { ...options, theme: { bodyAreaPaint: '#fff' } });

    // theme/palette: every page frame changes
    const themed = buildDisplayList(model, layout, { ...options, theme: { bodyAreaPaint: '#000' } });
    assert.equal(themed.pageCacheStats.rebuiltPages.length, cold.pageCount);
    assert.ok(themed.commands.some(command => command.type === 'bodyArea' && command.fill === '#000'));
    assert.ok(!themed.commands.some(command => command.type === 'bodyArea' && command.fill === '#fff'));

    // page background of the model: frame token
    const withBackground = structuredClone(model);
    withBackground.pageBackground = { color: '#ffeecc' };
    const background = buildDisplayList(withBackground, layout, { ...options, theme: { bodyAreaPaint: '#000' } });
    const freshBackground = buildDisplayList(withBackground, layout, { fontMetrics: metrics(), theme: { bodyAreaPaint: '#000' } });
    assert.equal(JSON.stringify(background.commands), JSON.stringify(freshBackground.commands));

    // page settings: the whole flow moves, nothing may be served stale
    const resized = structuredClone(model);
    resized.pageSettings = { ...model.pageSettings, width: 520, marginLeft: 80 };
    const resizedCached = buildDisplayList(resized, { pageSettings: resized.pageSettings }, { ...options, theme: { bodyAreaPaint: '#000' } });
    const resizedFresh = buildDisplayList(resized, { pageSettings: resized.pageSettings }, { fontMetrics: metrics(), theme: { bodyAreaPaint: '#000' } });
    assert.equal(JSON.stringify(resizedCached.commands), JSON.stringify(resizedFresh.commands));
    assert.ok(resizedCached.pageCacheStats.rebuiltPages.length > 0);

    // a character-format change flows through the layout fragments (the page of the formatted block is rebuilt, the rest is served)
    const styled = structuredClone(resized);
    styled.body.blocks[3].content.runs[0].marks = [{ type: 'Bold' }];
    const styledCached = buildDisplayList(styled, { pageSettings: styled.pageSettings }, { ...options, theme: { bodyAreaPaint: '#000' } });
    // (same layout/command caches, an EMPTY page cache: isolates the page cache from the layout cache)
    const styledFresh = buildDisplayList(styled, { pageSettings: styled.pageSettings }, { ...options, pageCache: createDisplayListPageCache(), theme: { bodyAreaPaint: '#000' } });
    assert.equal(JSON.stringify(styledCached.commands), JSON.stringify(styledFresh.commands));
    assert.ok(styledCached.pageCacheStats.rebuiltPages.length <= 2, 'only the formatted block page (and a neighbour) rebuilds');
});

test('invalidation: signing roles, render mode and debug overlay are part of the cache context', () => {
    const model = buildModel(30);
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    buildDisplayList(model, layout, options);
    const debug = buildDisplayList(model, layout, { ...options, debug: true });
    assert.ok(debug.diagnosticCount > 0);
    const plain = buildDisplayList(model, layout, options);
    assert.equal(plain.diagnosticCount, 0);
    const roles = buildDisplayList(model, layout, { ...options, signingRoles: [{ uuid: 'r1', color: '#123456' }] });
    const rolesFresh = buildDisplayList(model, layout, { fontMetrics: metrics(), signingRoles: [{ uuid: 'r1', color: '#123456' }] });
    assert.equal(JSON.stringify(roles.commands), JSON.stringify(rolesFresh.commands));
});

test('headers/footers are cached per page and a page-count change refreshes the NUMPAGES text', () => {
    const model = buildModel(40);
    model.headersFooters = [{
        id: 'footer-1', type: 1, scope: 0,
        blocks: [{ id: 'f1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [
            { id: 'f1-r1', type: 'text', text: 'Page ' },
            { id: 'f1-r2', type: 'field', field: { fieldType: 2 } },
        ] } }],
    }];
    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, options);
    assert.ok(cold.commands.some(command => command.type === 'headerFooterFrame'));
    const edited = editBlock(model, 1, 'keeps', 'keepX');
    const warm = buildDisplayList(edited, layout, options);
    assert.deepEqual(warm.pageCacheStats.rebuiltPages, [0]);
    assert.equal(warm.headerFooterRegions.length, cold.headerFooterRegions.length);
    const fresh = buildDisplayList(edited, layout, { fontMetrics: metrics() });
    assert.equal(JSON.stringify(warm.commands), JSON.stringify(fresh.commands));

    // one more page: every footer shows a new total
    const longer = buildModel(60);
    longer.headersFooters = model.headersFooters;
    const grown = buildDisplayList(longer, layout, options);
    const grownFresh = buildDisplayList(longer, layout, { fontMetrics: metrics() });
    assert.equal(JSON.stringify(grown.commands), JSON.stringify(grownFresh.commands));
});

test('a mixed document (table across pages, list, floating image, notes) edits incrementally and stays identical', () => {
    const model = buildModel(90);
    for (let index = 0; index < model.body.blocks.length; index += 5) {
        const block = model.body.blocks[index];
        block.type = 'list';
        block.content = { type: 'list', ordered: true, indentLevel: 0, runs: block.content.runs };
    }
    model.body.blocks.splice(20, 0, tableBlock('tbl', 60));
    model.body.blocks.splice(2, 0, {
        id: 'float-img', type: 'image', order: 2.5,
        content: { type: 'image', image: { url: 'https://example.test/a.png', width: 180, height: 200, layout: { mode: 'anchored', wrapMode: 'Square', offsetX: 12, offsetY: 6 } } },
    });
    model.body.blocks[0].content.runs.push({ id: 'ref-run', type: 'noteReference', noteReference: { noteId: 'n1', noteType: 0, displayMarker: '1' } });
    model.notes = [{ id: 'n1', type: 0, marker: '1', referenceIds: ['ref-run'], blocks: [{ id: 'nb', type: 'paragraph', content: { runs: [{ id: 'nr', type: 'text', text: 'A footnote.' }] } }] }];

    const layout = { pageSettings: model.pageSettings };
    const options = caches();
    const cold = buildDisplayList(model, layout, options);
    assert.ok(cold.commands.some(command => command.type === 'tableCell' && command.pageIndex > 0), 'the table spans pages');
    assert.ok(cold.commands.some(command => command.type === 'imageObject'));
    assert.ok(cold.commands.some(command => command.type === 'noteMarker'));
    assert.ok(cold.commands.some(command => command.type === 'listLabel'));

    const edited = editBlock(model, 60, 'keeps', 'keepX');
    const warm = buildDisplayList(edited, layout, options);
    const isolated = buildDisplayList(edited, layout, { ...options, pageCache: createDisplayListPageCache() });
    assert.equal(JSON.stringify(warm.commands), JSON.stringify(isolated.commands));
    assert.equal(JSON.stringify(warm.noteRegions), JSON.stringify(isolated.noteRegions));
    assert.ok(warm.pageCacheStats.hits > 0, 'untouched pages are served from the cache');
    assert.ok(warm.pageCacheStats.rebuiltPages.length < cold.pageCount);

    const again = buildDisplayList(edited, layout, options);
    assert.equal(JSON.stringify(again.commands), JSON.stringify(isolated.commands));
});

function tableBlock(id, rowCount) {
    const cell = (cellId, text) => ({
        id: cellId,
        blocks: [{ id: `${cellId}-p`, type: 'paragraph', content: { type: 'paragraph', runs: [{ id: `${cellId}-run`, type: 'text', text, marks: [] }] } }],
    });
    return {
        id, type: 'table', order: 0,
        content: { type: 'table', table: { layout: { cellPadding: 5 }, rows: Array.from({ length: rowCount }, (_, row) => ({
            id: `${id}-r${row}`, cells: [cell(`${id}-r${row}c1`, `Row ${row}`), cell(`${id}-r${row}c2`, `Value ${row}`)],
        })) } },
    };
}

// ---- review round (coordinator): stale-cache and key-size fixes --------------------------------------------------------

test('an image whose URL differs only in the middle (same length, same head and tail) is not served stale', () => {
    const head = `data:image/png;base64,${'A'.repeat(200)}`;
    const tail = 'Z'.repeat(200);
    const urlA = head + 'x'.repeat(5000) + tail;
    const urlB = head + 'y'.repeat(5000) + tail;
    const make = url => ({
        id: 'd',
        body: { blocks: [
            { id: 'p1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'r', text: 'Hello' }] } },
            { id: 'img', type: 'image', order: 2, content: { type: 'image', image: { url, width: 100, height: 100 } } },
        ] },
    });
    const options = caches();
    const first = buildDisplayList(make(urlA), null, options);
    const second = buildDisplayList(make(urlB), null, options);
    assert.equal(first.commands.find(command => command.type === 'imageObject').url, urlA);
    assert.equal(second.commands.find(command => command.type === 'imageObject').url, urlB, 'the changed image source must reach the page');
    assert.deepEqual(second.pageCacheStats.rebuiltPages, [0]);
    const unchanged = buildDisplayList(make(urlB), null, options);
    assert.deepEqual(unchanged.pageCacheStats.rebuiltPages, [], 'the same source is still a hit');
});

test('the header/footer page signature is short, even for a large theme/style store', () => {
    const model = buildModel(5);
    model.headersFooters = footerModel().headersFooters;
    model.styles = Array.from({ length: 200 }, (_, index) => ({ id: `style-${index}`, name: `Style ${index}`, type: 'paragraph', characterFormat: { fontFamily: 'Arial', fontSize: 11 + (index % 5) } }));
    model.metadata = { title: 'T'.repeat(2000) };
    const page = layoutCanvasDocument(model, { fontMetrics: metrics() }).pages[0];
    const signature = createHeaderFooterSignature(model, 3)(page);
    assert.ok(signature.length < 400, `signature length ${signature.length}`);
    const changedStyles = structuredClone(model);
    changedStyles.styles[10].characterFormat.fontSize = 30;
    assert.notEqual(createHeaderFooterSignature(changedStyles, 3)(page), signature, 'a style change still changes the key');
});

test('the header/footer signature follows the page body, the date and the locale', () => {
    const model = buildModel(5);
    model.headersFooters = footerModel().headersFooters;
    const page = layoutCanvasDocument(model, { fontMetrics: metrics() }).pages[0];
    const base = createHeaderFooterSignature(model, 3)(page);
    const moved = structuredClone(page);
    moved.body = { ...page.body, y: page.body.y + 10 };
    assert.notEqual(createHeaderFooterSignature(model, 3)(moved), base, 'page.body is part of the key');

    const RealDate = globalThis.Date;
    try {
        const fixed = new RealDate('2031-03-04T10:00:00Z');
        globalThis.Date = class extends RealDate {
            constructor(...args) { super(...(args.length ? args : [fixed.getTime() + 3 * 86400000])); }
            static now() { return fixed.getTime() + 3 * 86400000; }
        };
        assert.notEqual(createHeaderFooterSignature(model, 3)(page), base, 'the current day (DATE field fallback) is part of the key');
    } finally {
        globalThis.Date = RealDate;
    }
});

test('line numbers restarting per page: a line added on page 1 does not invalidate the later pages', () => {
    const settings = { width: 500, height: 360, marginTop: 44, marginRight: 44, marginBottom: 44, marginLeft: 44 };
    let order = 0;
    const para = (id, text) => ({ id, type: 'paragraph', order: ++order, content: { type: 'paragraph', runs: [{ id: `${id}-r`, type: 'text', text, marks: [] }] } });
    const build = firstText => {
        const blocks = [
            para('a1', firstText),
            { id: 'brk', type: 'pagebreak', order: ++order, content: { type: 'pageBreak', breakType: 'nextPage' } },
            ...Array.from({ length: 50 }, (_, index) => para(`b${index}`, `Later page paragraph ${index} keeps the flow going over several pages.`)),
        ];
        return {
            documentId: 'ln', pageSettings: settings, theme: { bodyFontFamily: 'Arial', bodyFontSize: 12 },
            sections: [{ id: 's1', order: 0, pageSettings: settings, properties: { lineNumbering: { enabled: true, startAt: 1, increment: 1, restart: 'page', distanceFromText: 10 } }, blocks }],
            body: { blocks },
        };
    };
    const options = caches();
    const cold = buildDisplayList(build('Short first page text.'), {}, options);
    assert.ok(cold.commands.some(command => command.type === 'lineNumber'));
    assert.ok(cold.pageCount > 3);
    const warm = buildDisplayList(build('Short first page text. ' + 'More words on the first page. '.repeat(12)), {}, options);
    assert.deepEqual(warm.pageCacheStats.rebuiltPages, [0], `rebuilt: ${warm.pageCacheStats.rebuiltPages}`);
    const isolated = buildDisplayList(build('Short first page text. ' + 'More words on the first page. '.repeat(12)), {}, { ...options, pageCache: createDisplayListPageCache() });
    assert.equal(JSON.stringify(warm.commands), JSON.stringify(isolated.commands));
});

test('without a page cache no tokens are built and every page is assembled', () => {
    const model = buildModel(40);
    const layout = { pageSettings: model.pageSettings };
    const list = buildDisplayList(model, layout, { fontMetrics: metrics() });
    assert.equal(list.pageCacheStats.hits, 0);
    assert.equal(list.pageCacheStats.rebuiltPages.length, list.pageCount);
    const cached = buildDisplayList(model, layout, caches());
    assert.equal(JSON.stringify(list.commands), JSON.stringify(cached.commands));
});

test('the canvas stack drops the display and layout caches when the device pixel ratio changes', () => {
    let ratio = 1;
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => ratio });
    const host = document.createElement('main');
    const root = stack.mount(host);
    const model = buildModel(60);
    const layout = { pageSettings: model.pageSettings };
    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 } });
    const pageCount = root.getAttribute('data-canvas-page-count');
    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 } });
    assert.equal(root.getAttribute('data-canvas-page-cache-rebuilt-count'), '0', 'an unchanged model reuses every page');
    ratio = 2;
    stack.render(layout, model, { viewport: { scrollTop: 0, height: 900 } });
    assert.equal(root.getAttribute('data-canvas-page-cache-rebuilt-count'), pageCount, 'a pixel-ratio change re-assembles every page');
    assert.equal(root.getAttribute('data-canvas-layout-cache-hit-count'), '0', 'and re-lays-out every block');
});

test('a model theme change (body text colour / font family) invalidates the cached block layouts', () => {
    const model = buildModel(30);
    const cache = new Map();
    const first = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    assert.equal(first.blocks[0].lines[0].segments[0].style.color, '#111827');
    for (const [key, value] of [['bodyTextColor', '#ff0000'], ['bodyFontFamily', 'Georgia']]) {
        const themed = structuredClone(model);
        themed.theme = { ...themed.theme, [key]: value };
        const cached = layoutCanvasDocument(themed, { fontMetrics: metrics(), layoutCache: cache });
        const fresh = layoutCanvasDocument(themed, { fontMetrics: metrics() });
        assert.equal(cached.cacheStats.hits, 0, `${key}: nothing may be reused across a theme change`);
        assert.equal(JSON.stringify(cached.blocks), JSON.stringify(fresh.blocks), key);
    }
    const warm = new Map();
    layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: warm });
    const again = layoutCanvasDocument(structuredClone(model), { fontMetrics: metrics(), layoutCache: warm });
    assert.ok(again.cacheStats.hits >= 29, 'an equal theme still reuses the cache');
});

test('the tile-cache page signature reacts to an image source and to text style colour/font', () => {
    const base = { type: 'imageObject', id: 'i', layer: 'objects', pageIndex: 0, x: 1, y: 1, width: 5, height: 5, url: 'a.png' };
    const sig = commands => pageSignature({ commands }, 0);
    assert.notEqual(sig([base]), sig([{ ...base, url: 'b.png' }]), 'url');
    const text = { type: 'textRun', id: 't', layer: 'content', pageIndex: 0, x: 1, y: 1, width: 5, height: 5, text: 'a', style: { color: '#111', fontFamily: 'Arial', fontSize: 12, fontWeight: '400' } };
    for (const [key, value] of [['color', '#f00'], ['fontFamily', 'Times'], ['fontSize', 14], ['fontWeight', '700']]) {
        assert.notEqual(sig([text]), sig([{ ...text, style: { ...text.style, [key]: value } }]), key);
    }
});

function footerModel() {
    return {
        headersFooters: [{
            id: 'footer-1', type: 1, scope: 0,
            blocks: [{ id: 'f1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [
                { id: 'f1-r1', type: 'text', text: 'Page ' },
                { id: 'f1-r2', type: 'field', field: { fieldType: 3 } },
            ] } }],
        }],
    };
}

function editBlock(model, index, from, to) {
    const edited = structuredClone(model);
    const run = edited.body.blocks[index].content.runs[0];
    run.text = run.text.replace(from, to);
    return edited;
}

function buildModel(count) {
    return {
        documentId: 'phase24-page-cache',
        pageSettings: { width: 600, height: 900, marginTop: 48, marginRight: 48, marginBottom: 48, marginLeft: 48 },
        theme: { bodyFontFamily: 'Arial', bodyFontSize: 12, paragraphSpacingAfter: 8 },
        body: {
            blocks: Array.from({ length: count }, (_, index) => ({
                id: `p${index}`,
                type: 'paragraph',
                order: index + 1,
                paragraphProperties: { alignment: 'left', lineSpacing: 1.1 },
                content: { type: 'paragraph', runs: [{ id: `p${index}-run`, type: 'text', text: `Paragraph ${index + 1} keeps deterministic descriptive contract text here.`, marks: [] }] },
            })),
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

function createFakeDocument() {
    return {
        createElement(tagName) {
            const normalized = String(tagName).toUpperCase();
            return normalized === 'CANVAS' ? new FakeCanvasElement(this) : new FakeElement(this, normalized);
        },
    };
}
class FakeElement {
    constructor(ownerDocument, tagName) {
        this.ownerDocument = ownerDocument;
        this.tagName = tagName;
        this.children = [];
        this.attributes = new Map();
        this.style = {};
        this.parentNode = null;
        this.className = '';
        this.textContent = '';
    }

    appendChild(child) {
        child.parentNode = this;
        this.children.push(child);
        return child;
    }

    insertBefore(child, reference) {
        child.parentNode = this;
        const index = this.children.indexOf(reference);
        if (index < 0) {
            this.children.push(child);
        } else {
            this.children.splice(index, 0, child);
        }

        return child;
    }

    removeChild(child) {
        this.children = this.children.filter(item => item !== child);
        child.parentNode = null;
        return child;
    }

    remove() {
        this.parentNode?.removeChild(this);
    }

    replaceChildren(...children) {
        for (const child of this.children) {
            child.parentNode = null;
        }

        this.children = [];
        for (const child of children) {
            this.appendChild(child);
        }
    }

    setAttribute(name, value) {
        this.attributes.set(String(name), String(value));
    }

    removeAttribute(name) {
        this.attributes.delete(String(name));
    }

    getAttribute(name) {
        return this.attributes.has(String(name)) ? this.attributes.get(String(name)) : null;
    }

    querySelector(selector) {
        const testId = String(selector || '').match(/^\[data-testid="([^"]+)"\]$/)?.[1];
        return testId ? findOne(this, node => node.getAttribute?.('data-testid') === testId) : null;
    }
}

class FakeCanvasElement extends FakeElement {
    constructor(ownerDocument) {
        super(ownerDocument, 'CANVAS');
        this.width = 0;
        this.height = 0;
        this.context = new RecordingContext();
    }

    getContext(type) {
        assert.equal(type, '2d');
        return this.context;
    }
}

class RecordingContext {
    constructor() {
        this.calls = [];
    }

    save() {}
    restore() {}
    beginPath() {}
    rect() {}
    clip() {}
    clearRect() { this.calls.push({ name: 'clearRect' }); }
    fillRect() {}
    strokeRect() {}
    fillText() {}
    measureText(text) { return { width: String(text).length * 7 }; }
    setTransform() {}
    translate() {}
    scale() {}
    rotate() {}
    set fillStyle(_value) {}
    get fillStyle() { return '#000'; }
    set strokeStyle(_value) {}
    get strokeStyle() { return '#000'; }
    set font(_value) {}
    get font() { return '12px Arial'; }
    set textBaseline(_value) {}
    set textAlign(_value) {}
    set globalAlpha(_value) {}
    get globalAlpha() { return 1; }
    set lineWidth(_value) {}
}

function findOne(node, predicate) {
    for (const child of node.children || []) {
        if (predicate(child)) {
            return child;
        }

        const nested = findOne(child, predicate);
        if (nested) {
            return nested;
        }
    }

    return null;
}
