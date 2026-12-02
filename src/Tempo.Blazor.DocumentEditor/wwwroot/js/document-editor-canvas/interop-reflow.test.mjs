import assert from 'node:assert/strict';
import test from 'node:test';
import * as interop from './interop.mjs';

// Redesign 146c7e1b, phase 31 (decision DE-PHONE-READING-REFLOW) at the engine boundary: with the reading reflow on, the SCREEN shows the galley at the
// column width, while everything that paginates for real - page metrics, "Page N" of a find result, the page images, the print snapshot, go-to-page -
// still answers from the paged A4 layout, and the model is never touched.

const COLUMN = 360;

test('enterReflow lays the screen out at the column width; exitReflow and Fit page bring the paged page back', () => {
    const { handle } = mountEngine(createModel(80));
    const engine = engineOf(handle);
    assert.equal(engine.lastRender.displayList.pages[0].width, 794, 'precondition: paged A4');

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    assert.equal(engine.isReflowActive(), true);
    const galley = engine.lastRender.displayList.pages;
    assert.equal(galley[0].width, COLUMN, 'the page is the column');
    assert.ok(galley.length >= 1);
    assert.equal(engine.lastRender.view.reflow, true);
    assert.equal(engine.lastRender.view.zoomScale, 1, 'type is CSS 1:1');
    assert.equal(engine.canvasStack.root.getAttribute('data-canvas-reflow'), 'true');

    interop.execCommand(handle, 'exitReflow', null);
    assert.equal(engine.isReflowActive(), false);
    assert.equal(engine.lastRender.displayList.pages[0].width, 794);
    assert.equal(engine.canvasStack.root.getAttribute('data-canvas-reflow'), 'false');

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    interop.execCommand(handle, 'resetZoom', null);
    assert.equal(engine.isReflowActive(), false, 'Fit page leaves the reflow');
    assert.equal(engine.lastRender.displayList.pages[0].width, 794, 'and the page is A4 again');
    interop.dispose(handle);
});

test('the reading view starts at a body of at least 16 css px: the scale that reaches it for an 11 pt body, exactly 1 for a 12 pt one, and the caller can name its own', () => {
    const { handle } = mountEngine(createModel(20));
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN }));
    assert.equal(engine.lastRender.view.zoomScale, 1.1, '11 pt = 14.67 px -> 16 / 14.67');
    const bodyPx = engine.lastRender.displayList.commands.find(command => command.type === 'textRun' && command.text?.startsWith('Clause')).style.fontSize;
    assert.ok(bodyPx * engine.lastRender.view.zoomScale >= 16 - 0.01, `the body is ${bodyPx} px at scale ${engine.lastRender.view.zoomScale}`);
    assert.equal(engine.lastRender.displayList.pages[0].width, Math.floor(COLUMN / 1.1), 'the column is laid out at column / scale, so it is painted as wide as the column');

    interop.execCommand(handle, 'exitReflow', null);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1.4 }));
    assert.equal(engine.lastRender.view.zoomScale, 1.4);
    interop.dispose(handle);

    const big = mountEngine({ ...createModel(20), styles: [{ id: 'normal', name: 'Normal', type: 'paragraph', isPrimary: true, characterFormat: { fontSize: 12 } }] });
    interop.execCommand(big.handle, 'enterReflow', JSON.stringify({ width: COLUMN }));
    assert.equal(engineOf(big.handle).lastRender.view.zoomScale, 1, 'a 12 pt (16 px) body needs no help');
    interop.dispose(big.handle);
});

test('the page count pushed to the host while the galley is on screen is the ORIGINAL count and builds no paged layout', () => {
    const { handle } = mountEngine(createModel(120));
    const engine = engineOf(handle);
    engine.render({ fullLayout: true });
    const pagedCount = engine.lastRender.pageCount;
    assert.ok(pagedCount >= 3);

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const galleyChunks = engine.lastRender.pageCount;
    let builds = 0;
    const planPaged = engine.canvasStack.planPaged;
    engine.canvasStack.planPaged = (...args) => { builds += 1; return planPaged(...args); };

    assert.equal(JSON.parse(interop.getAnnotationsJson(handle)).pageCount, pagedCount, `the original ${pagedCount} pages, not ${galleyChunks} chunks`);
    const ui = JSON.parse(interop.execCommand(handle, 'zoomIn', null)).uiState;
    assert.equal(ui.pageCount, pagedCount);
    assert.equal(builds, 0, 'a cheap status read never builds the paged layout');
    interop.dispose(handle);
});

test('a resize relayout is progressive: no synchronous full layout of the whole document', async () => {
    const { handle } = mountEngine(createModel(200));
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const calls = [];
    const render = engine.render.bind(engine);
    engine.render = options => { calls.push(options || {}); return render(options); };

    engine.reflowWidthOverride = 300;
    engine.syncReflowLayout({ immediate: true });

    assert.equal(engine.reflowLayoutWidth, 300);
    assert.ok(calls.length >= 1, 'it laid the galley out again');
    assert.ok(calls.every(options => options.fullLayout !== true), 'without fullLayout');
    assert.equal(engine.lastRender.displayList.pages[0].width, 300);
    interop.dispose(handle);
});

test('the galley reserves room under the last line for the zoom pill and a last chunk as tall as the screen', () => {
    const { handle } = mountEngine(createModel(3));
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const options = engine.reflowRenderOptions();
    assert.ok(options.bottomInset >= 68, `the bottom inset (${options.bottomInset}) clears the pill (44 + 8 + 16)`);
    assert.ok(options.minTailHeight >= 0);
    interop.dispose(handle);
});

// Phase 40 (DE-PHONE-READING-REFLOW): the side margin of the text column is the CSS token `--tm-document-reflow-gutter` (a narrower one on a 320 px phone),
// read through a probe like the bottom clearance; no token (a host without the stylesheet) keeps the layout's own 5 % default.
function withComputedStyle(resolver, run) {
    const previous = globalThis.getComputedStyle;
    globalThis.getComputedStyle = resolver;
    try {
        return run();
    } finally {
        if (previous === undefined) { delete globalThis.getComputedStyle; } else { globalThis.getComputedStyle = previous; }
    }
}

// The probe: ONE element whose padding-block-end carries the pill clearance and whose PHYSICAL padding-left carries the token (inline-start would be the right edge in a right-to-left
// editor). `raw` is the custom property as the cascade resolved it ('' = no stylesheet / no token), read through getPropertyValue so a token of 0 is told from a missing one.
const tokenStyle = (gutterPx, { rtl = false, raw = gutterPx === null ? '' : `${gutterPx}px` } = {}) => element => {
    const css = String(element?.style?.cssText || '');
    const physical = css.includes('padding-left:var(--tm-document-reflow-gutter');
    const logical = css.includes('padding-inline-start:var(--tm-document-reflow-gutter');
    return {
        paddingBottom: '68px',
        // a logical padding would resolve to the RIGHT edge in rtl, so the left padding would read 0
        paddingLeft: physical || (logical && !rtl) ? `${gutterPx ?? 0}px` : '0px',
        getPropertyValue: name => (name === '--tm-document-reflow-gutter' ? raw : ''),
    };
};

test('the reflow gutter is the token in css px: the layout margin is that many px at the text scale', () => {
    withComputedStyle(tokenStyle(12), () => {
        const { handle } = mountEngine(createModel(3));
        const engine = engineOf(handle);
        interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: 320, scale: 1 }));
        assert.equal(engine.reflowRenderOptions().gutter, 12, 'a 12 px token at scale 1');

        interop.execCommand(handle, 'pinchZoom', JSON.stringify({ scaleDelta: 1.5 }));
        assert.equal(engine.reflowRenderOptions().gutter, 8, 'the margin stays 12 css px at a text scale of 1.5');
        interop.dispose(handle);
    });
});

test('the probe reads the PHYSICAL left padding, so a right-to-left editor gets the same gutter', () => {
    withComputedStyle(tokenStyle(12, { rtl: true }), () => {
        const { handle } = mountEngine(createModel(3));
        const engine = engineOf(handle);
        interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: 320, scale: 1 }));
        assert.equal(engine.reflowRenderOptions().gutter, 12, 'padding-inline-start would have read the right edge (0) in rtl');
        interop.dispose(handle);
    });
});

test('an explicit reflowGutter option wins over the token, and no token keeps the 5 % default', () => {
    withComputedStyle(tokenStyle(12), () => {
        const { handle } = mountEngine(createModel(3));
        const engine = engineOf(handle);
        engine.reflowGutter = 30;
        interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: 320, scale: 1 }));
        assert.equal(engine.reflowRenderOptions().gutter, 30);
        interop.dispose(handle);
    });

    withComputedStyle(tokenStyle(null), () => {
        const { handle } = mountEngine(createModel(3));
        const engine = engineOf(handle);
        interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: 320, scale: 1 }));
        assert.equal(engine.reflowRenderOptions().gutter, 16, 'a 320 px column: 5 % between 12 and 20');
        interop.dispose(handle);
    });
});

test('a token of 0 is honoured (a host that wants an edge-to-edge column), unlike a missing token', () => {
    withComputedStyle(tokenStyle(0, { raw: '0px' }), () => {
        const { handle } = mountEngine(createModel(3));
        const engine = engineOf(handle);
        interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: 320, scale: 1 }));
        assert.equal(engine.reflowRenderOptions().gutter, 0);
        interop.dispose(handle);
    });
});

test('the model is byte-identical after a round trip through the reflow', () => {
    const { handle } = mountEngine(createModel(40));
    const before = interop.getModelJson(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    assert.ok(interop.getModelJson(handle) === before, 'entering the reflow does not touch the model');
    interop.execCommand(handle, 'exitReflow', null);
    assert.ok(interop.getModelJson(handle) === before);
    interop.dispose(handle);
});

test('page metrics in the reflow answer from the PAGED layout: the A4 page count, never the galley chunks', () => {
    const { handle } = mountEngine(createModel(120));
    engineOf(handle).render({ fullLayout: true }); // completes the progressive layout of the 120-paragraph document
    const paged = JSON.parse(interop.getPageMetricsJson(handle));
    assert.ok(paged.totalPages >= 2);

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const galleyChunks = engineOf(handle).lastRender.displayList.pages.length;
    const reflowed = JSON.parse(interop.getPageMetricsJson(handle));

    assert.equal(reflowed.totalPages, paged.totalPages, `${paged.totalPages} A4 pages, not ${galleyChunks} galley chunks`);
    assert.equal(reflowed.pages.length, paged.totalPages);
    assert.ok(reflowed.activePageIndex >= 0 && reflowed.activePageIndex < reflowed.totalPages);
    interop.dispose(handle);
});

test('the "Page N" of find results in the reflow is the page of the paged layout', () => {
    const { handle } = mountEngine(createModel(120));
    engineOf(handle).render({ fullLayout: true }); // completes the progressive layout of the 120-paragraph document
    const requests = JSON.stringify([0, 30, 60, 100, 119].map(index => ({ blockId: `paragraph-${index}`, offset: 8, length: 3 })));
    const paged = JSON.parse(interop.getBlockPageMapJson(handle, requests)).pages;
    assert.ok(paged[4] > paged[0], 'precondition: the results are on several A4 pages');

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const reflowed = JSON.parse(interop.getBlockPageMapJson(handle, requests));
    assert.deepEqual(reflowed.pages, paged);
    assert.equal(reflowed.layoutComplete, true, 'the paged map is built to completion');
    interop.dispose(handle);
});

test('exports and the print snapshot in the reflow are the paged A4 pages, not the galley', () => {
    const { handle } = mountEngine(createModel(120));
    engineOf(handle).render({ fullLayout: true }); // completes the progressive layout of the 120-paragraph document
    const pagedSnapshot = JSON.parse(interop.getLayoutSnapshotJson(handle));
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));

    const snapshot = JSON.parse(interop.getLayoutSnapshotJson(handle));
    assert.equal(snapshot.pageCount, pagedSnapshot.pageCount);
    assert.equal(snapshot.pages[0].width, pagedSnapshot.pages[0].width, 'A4 width');
    assert.equal(snapshot.pages[0].width, 794);

    const image = JSON.parse(interop.exportPageImage(handle, 1, JSON.stringify({ scale: 1 })));
    assert.equal(image.width, 794);
    const images = JSON.parse(interop.exportPageImages(handle, JSON.stringify({})));
    assert.equal(images.length, pagedSnapshot.pageCount);
    interop.dispose(handle);
});

test('the page thumbnails of the navigator paint the paged pages in the reflow', () => {
    const { handle, doc } = mountEngine(createModel(60));
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const engine = engineOf(handle);
    const paged = engine.getPagedRender();
    assert.equal(paged.displayList.pages[0].width, 794);
    assert.notEqual(paged, engine.lastRender, 'the navigator is fed the paged render, not the galley');
    assert.equal(engine.getPagedRender(), paged, 'cached for an unchanged model');
    interop.dispose(handle);
    assert.ok(doc);
});

test('the paged render is rebuilt after an edit and is the live render again outside the reflow', () => {
    const { handle } = mountEngine(createModel(40));
    const engine = engineOf(handle);
    assert.equal(engine.getPagedRender(), engine.lastRender, 'not in the reflow: the live render itself');

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const first = engine.getPagedRender();
    engine.modelStore.setModel({ ...engine.modelStore.getModel() });
    assert.notEqual(engine.getPagedRender(), first, 'a new model reference rebuilds the paged layout');
    interop.dispose(handle);
});

test('go to page in the reflow scrolls to the first block of the ORIGINAL page', () => {
    const { handle } = mountEngine(createModel(120));
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const engine = engineOf(handle);
    const targets = [];
    engine.scrollToBlockInReflow = (blockId, ...rest) => { targets.push(blockId); return true; };

    const result = JSON.parse(interop.scrollToPage(handle, 1));
    assert.equal(result.pageIndex, 1);
    assert.equal(result.scrolled, true);
    const paged = engine.getPagedRender().displayList.layout.blocks;
    const firstOnPageTwo = paged.filter(block => block.pageIndex === 1 && block.blockId).sort((a, b) => a.rect.y - b.rect.y)[0].blockId;
    assert.deepEqual(targets, [firstOnPageTwo]);
    interop.dispose(handle);
});

test('the text size (pinch) in the reflow keeps the reflow and, once settled, lays the column out at the column / scale', async () => {
    const { handle } = mountEngine(createModel(60));
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    assert.equal(engine.lastRender.displayList.pages[0].width, COLUMN);

    interop.execCommand(handle, 'pinchZoom', JSON.stringify({ scaleDelta: 1.5 }));
    assert.equal(engine.isReflowActive(), true, 'a pinch stays in the reflow');
    assert.equal(engine.lastRender.view.zoomScale, 1.5);

    for (let waited = 0; engine.lastRender.displayList.pages[0].width !== Math.floor(COLUMN / 1.5) && waited < 2000; waited += 20) {
        await new Promise(resolve => setTimeout(resolve, 20));
    }

    assert.equal(engine.lastRender.displayList.pages[0].width, Math.floor(COLUMN / 1.5), 'the logical width follows the text size, so the css width stays the column');
    interop.dispose(handle);
});

test('a print preview shows the paged pages even while the reflow is the reader choice, and the reflow is back after it', () => {
    const { handle } = mountEngine(createModel(40));
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));

    interop.execCommand(handle, 'openPrintPreview', null);
    assert.equal(engine.isReflowActive(), false);
    assert.equal(engine.lastRender.displayList.pages[0].width, 794);

    interop.execCommand(handle, 'closePrintPreview', null);
    assert.equal(engine.isReflowActive(), true);
    assert.equal(engine.lastRender.displayList.pages[0].width, COLUMN);
    interop.dispose(handle);
});

test('the view state reports the reflow to the host', () => {
    const { handle } = mountEngine(createModel(10));
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const formatting = JSON.parse(interop.getFormattingStateJson(handle));
    assert.equal(formatting.zoomReflow, true);
    interop.execCommand(handle, 'exitReflow', null);
    assert.equal(JSON.parse(interop.getFormattingStateJson(handle)).zoomReflow, false);
    interop.dispose(handle);
});

// ── Phase 41 (DE-REFLOW-NOTES-BLOCK): the notes of the reading reflow at the engine boundary ───────────────────────────────────────────────────────────────

function createNotesModel() {
    const model = createModel(30);
    const block = model.body.blocks.find(item => item.id === 'paragraph-0');
    block.content.runs = [
        { id: 'r-text', type: 'text', text: 'Clause one ', marks: [] },
        { id: 'r-ref', type: 'noteReference', text: '', marks: [], noteReference: { noteId: 'note-1', noteType: 0, displayMarker: '1' } },
        { id: 'r-tail', type: 'text', text: ' and more binding text follows here.', marks: [] },
    ];
    model.notes = [{
        id: 'note-1',
        type: 0,
        sectionId: 'section-1',
        marker: '1',
        referenceIds: ['r-ref'],
        blocks: [{ id: 'note-1-body', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'note-1-text', type: 'text', text: 'See annex B for the definitions.', marks: [] }] } }],
    }, {
        id: 'note-2',
        type: 1,
        sectionId: 'section-1',
        marker: 'i',
        referenceIds: [],
        blocks: [{ id: 'note-2-body', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [{ id: 'note-2-text', type: 'text', text: 'Endnote text.', marks: [] }] } }],
    }];
    return model;
}

function mountNotesEngine() {
    const calls = [];
    const doc = createFakeDocument();
    const host = doc.createElement('div');
    const mountElement = doc.createElement('div');
    const dotNetRef = { invokeMethodAsync(name, json) { calls.push({ name, payload: JSON.parse(json) }); return Promise.resolve(); } };
    const handle = interop.mount(host, mountElement, JSON.stringify(createNotesModel()), JSON.stringify({
        reflowNotes: { footnotes: 'Poznámky pod čarou', endnotes: 'Vysvětlivky', referenceFootnote: 'Poznámka pod čarou {0}', referenceEndnote: 'Vysvětlivka {0}' },
    }), dotNetRef);
    return { handle, calls, doc };
}

function tapAt(engine, target, dx = 0, dy = 0) {
    const page = engine.canvasStack.pages.get(String(target.pageIndex)).pageElement;
    page.getBoundingClientRect = () => ({ left: 10, top: 20, width: 360, height: 800 });
    const scale = Number(page.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
    let prevented = false;
    engine.handleClick({
        target: page,
        clientX: 10 + (target.x + target.width / 2 + dx) * scale,
        clientY: 20 + (target.y + target.height / 2 + dy) * scale,
        preventDefault() { prevented = true; },
        stopPropagation() {},
    });
    return prevented;
}

test('a tap on a reference marker of the galley tells the host the note, its text and where the marker is; a tap far from it does nothing', () => {
    const { handle, calls } = mountNotesEngine();
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const targets = engine.lastRender.selectionLayout.reflowNoteTargets;
    const reference = targets.find(target => target.role === 'reference');
    assert.equal(reference.noteId, 'note-1');
    assert.equal(engine.canvasStack.root.getAttribute('data-canvas-reflow'), 'true');

    assert.equal(tapAt(engine, reference, 0, 120), false, 'a tap in the middle of the text is not a note');
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').length, 0);

    assert.equal(tapAt(engine, reference), true, 'the tap on the marker is consumed');
    const activated = calls.filter(call => call.name === 'OnCanvasNoteActivated');
    assert.equal(activated.length, 1);
    assert.equal(activated[0].payload.noteId, 'note-1');
    assert.equal(activated[0].payload.noteType, 'Footnote');
    assert.equal(activated[0].payload.marker, '1');
    assert.equal(activated[0].payload.text, 'See annex B for the definitions.');
    assert.deepEqual(activated[0].payload.content, [{ paragraphs: [{ runs: [{ text: 'See annex B for the definitions.', bold: false, italic: false, underline: false, strike: false, script: null, code: false, href: null }] }] }], 'the structured inline model travels with the plain text');
    assert.equal(activated[0].payload.source, 'pointer');
    assert.ok(activated[0].payload.anchor.width >= 1 && activated[0].payload.anchor.left >= 10, 'the anchor is a viewport rectangle');
    interop.dispose(handle);
});

// Phase 50 (DE-REFLOW-NOTES-RICH-INLINE): the tap on a hyperlink of the closing notes block opens it (no Ctrl+click on a phone), an unsafe one is plain text, the marks reach the host.
test('a tap on a hyperlink of the notes block opens a safe target and selects nothing; the note payload carries bold and the link', () => {
    const calls = [];
    const doc = createFakeDocument();
    const dotNetRef = { invokeMethodAsync(name, json) { calls.push({ name, payload: JSON.parse(json) }); return Promise.resolve(); } };
    const model = createNotesModel();
    model.notes[0].blocks[0].content.runs = [
        { id: 'n1-a', type: 'text', text: 'Read ', marks: [{ type: 'bold' }] },
        { id: 'n1-b', type: 'text', text: 'the docs', marks: [{ type: 'link', value: 'https://example.com/docs', link: { href: 'https://example.com/docs' } }] },
        { id: 'n1-c', type: 'text', text: ' or this', marks: [{ type: 'link', value: 'javascript:alert(1)', link: { href: 'javascript:alert(1)' } }] },
    ];
    const handle = interop.mount(doc.createElement('div'), doc.createElement('div'), JSON.stringify(model), JSON.stringify({}), dotNetRef);
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const targets = engine.lastRender.selectionLayout.reflowNoteTargets;
    const links = targets.filter(target => target.role === 'link');
    assert.ok(links.length >= 1 && links.every(target => target.href === 'https://example.com/docs'), 'only the safe link is a target');

    const opened = [];
    const view = engine.document.defaultView || globalThis;
    const original = view.open;
    view.open = (...args) => { opened.push(args); };
    try {
        assert.equal(tapAt(engine, links[0]), true, 'the tap is consumed');
    } finally {
        view.open = original;
    }

    assert.equal(opened.length, 1);
    assert.equal(opened[0][0], 'https://example.com/docs');
    assert.match(String(opened[0][2]), /noopener/);
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').length, 0, 'a link opens no note');

    const reference = targets.find(target => target.role === 'reference' && target.noteId === 'note-1');
    tapAt(engine, reference);
    const payload = calls.filter(call => call.name === 'OnCanvasNoteActivated').at(-1).payload;
    const runs = payload.content[0].paragraphs[0].runs;
    assert.equal(runs[0].bold, true);
    assert.equal(runs[1].href, 'https://example.com/docs');
    assert.equal(runs[2].href, null, 'the javascript: link reaches the host as text');
    interop.dispose(handle);
});

test('a tap on the back link of the notes block scrolls to the block of the reference and opens no note', () => {
    const { handle, calls } = mountNotesEngine();
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const back = engine.lastRender.selectionLayout.reflowNoteTargets.find(target => target.role === 'back' && target.noteId === 'note-1');
    assert.ok(back, 'the closing block is laid out');
    const scrolled = [];
    engine.scrollToBlockInReflow = blockId => { scrolled.push(blockId); return true; };

    engine.selectionController.setSelection({ anchor: { blockId: 'paragraph-5', offset: 3 }, focus: { blockId: 'paragraph-5', offset: 3 } });
    assert.equal(tapAt(engine, back), true);
    assert.deepEqual(scrolled, ['paragraph-0']);
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').length, 0);
    // the caret resumes right after the marker the note was cited by ('Clause one ' is 11 characters, the marker '1' makes 12)
    const selection = engine.selectionController.getSelection();
    assert.deepEqual(selection.focus, { blockId: 'paragraph-0', offset: 12 });
    assert.deepEqual(selection.anchor, selection.focus, 'collapsed');
    interop.dispose(handle);
});

test('a reference inside a table cell: the tap opens its note and the back link returns to the paragraph of the cell', () => {
    const calls = [];
    const doc = createFakeDocument();
    const dotNetRef = { invokeMethodAsync(name, json) { calls.push({ name, payload: JSON.parse(json) }); return Promise.resolve(); } };
    const model = createNotesModel();
    model.body.blocks.push({
        id: 'tbl', sectionId: 'section-1', type: 'table', order: 900,
        content: { type: 'table', table: { id: 'tbl', rows: [{ id: 'r1', cells: [{ id: 'c1', blocks: [{ id: 'cell-p', sectionId: 'section-1', type: 'paragraph', order: 1, content: { type: 'paragraph', runs: [
            { id: 'cell-text', type: 'text', text: 'Cell ', marks: [] },
            { id: 'cell-ref', type: 'noteReference', text: '', marks: [], noteReference: { noteId: 'note-2', noteType: 1, displayMarker: 'i' } },
        ] } }] }] }] } },
    });
    model.notes[1].referenceIds = ['cell-ref'];
    const handle = interop.mount(doc.createElement('div'), doc.createElement('div'), JSON.stringify(model), JSON.stringify({}), dotNetRef);
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const targets = engine.lastRender.selectionLayout.reflowNoteTargets;
    const reference = targets.find(target => target.role === 'reference' && target.noteId === 'note-2');
    assert.equal(reference.blockId, 'cell-p', 'the marker belongs to the paragraph of the cell');

    assert.equal(tapAt(engine, reference), true);
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').at(-1).payload.noteId, 'note-2');

    const scrolled = [];
    engine.scrollToBlockInReflow = blockId => { scrolled.push(blockId); return true; };
    tapAt(engine, targets.find(target => target.role === 'back' && target.noteId === 'note-2'));
    assert.deepEqual(scrolled, ['cell-p']);
    assert.deepEqual(engine.selectionController.getSelection().focus, { blockId: 'cell-p', offset: 6 });

    // a document that ENDS with a table: leaving the reflow from the notes lands on the last paragraph of that table, not on a block above it
    assert.equal(engine.lastBodyBlockOfGalley(), 'cell-p');
    interop.dispose(handle);
});

test('Fit page: no targets, no closing block, a tap does nothing', () => {
    const { handle, calls } = mountNotesEngine();
    const engine = engineOf(handle);
    assert.equal(engine.isReflowActive(), false);
    assert.equal(engine.lastRender.selectionLayout.reflowNoteTargets, undefined);
    assert.equal(engine.lastRender.displayList.layout.reflowNotes, null);
    assert.equal(engine.handleReflowNoteClick({ target: null }), false);
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').length, 0);
    interop.dispose(handle);
});

test('Ctrl+Enter path: openNoteAtCaret opens the note only in the galley and only with the caret next to a reference', () => {
    const { handle, calls } = mountNotesEngine();
    const engine = engineOf(handle);
    const caret = offset => engine.selectionController.setSelection({ anchor: { blockId: 'paragraph-0', offset }, focus: { blockId: 'paragraph-0', offset } });

    caret(12);
    assert.equal(engine.execCommand('openNoteAtCaret').handled, false, 'Fit page: not handled, Ctrl+Enter stays what it was');

    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    caret(3);
    assert.equal(engine.execCommand('openNoteAtCaret').handled, false, 'the caret is not next to a marker');
    assert.equal(calls.filter(call => call.name === 'OnCanvasNoteActivated').length, 0);

    caret(12);
    const opened = engine.execCommand('openNoteAtCaret');
    assert.equal(opened.handled, true);
    const activated = calls.filter(call => call.name === 'OnCanvasNoteActivated');
    assert.equal(activated.length, 1);
    assert.equal(activated[0].payload.source, 'keyboard');
    assert.equal(activated[0].payload.noteId, 'note-1');
    interop.dispose(handle);
});

test('while the reader is in the notes block the ORIGINAL page is the last one, and leaving the reflow from there lands at the end of the document', () => {
    const { handle } = mountNotesEngine();
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    const pagedPages = engine.getPagedRender().displayList.pages.length;
    engine.resolveReadingScroller = () => ({ element: engine.host, isDocument: false });
    engine.captureReflowAnchor = () => ({ blockId: 'reflow-notes:note-1:0', fraction: 0, leadPx: 0 });
    assert.equal(engine.getReflowActivePageIndex(), pagedPages - 1, 'not page 1 of N while the reader reads the notes at the end');

    assert.match(engine.lastBodyBlockOfGalley(), /^paragraph-\d+$/, 'the last block of the document, never a block of the notes');
    let restored = null;
    engine.finishReflowChange = anchor => { restored = anchor; };
    interop.execCommand(handle, 'exitReflow', null);
    assert.match(restored.blockId, /^paragraph-\d+$/);
    assert.ok(!restored.blockId.startsWith('reflow-notes:'), 'a block the paged layout does not have is never the anchor');
    assert.equal(restored.fraction, 1);
    interop.dispose(handle);
});

test('the note markers and back links are painted in the canvas accent token, contrast-checked against the paper (>= 4.5:1)', () => {
    const { handle } = mountNotesEngine();
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    assert.equal(engine.reflowRenderOptions().noteInk, engine.canvasPalette.get().noteInk, 'the layout gets the resolved token');

    const runs = engine.lastRender.displayList.commands.filter(command => command.type === 'textRun');
    const marker = runs.find(command => command.text === '1' && /reflow-notes:/.test(String(command.blockId || command.id || '')) ) || runs.find(command => command.text === '\u21a9');
    assert.ok(marker, 'a marker or a back link is painted');
    const color = /rgb\((\d+), (\d+), (\d+)\)/.exec(marker.style.color);
    assert.ok(color, `an rgb() ink: ${marker.style.color}`);
    const luminance = [color[1], color[2], color[3]].map(Number).map(value => { const unit = value / 255; return unit <= 0.03928 ? unit / 12.92 : ((unit + 0.055) / 1.055) ** 2.4; });
    const ratio = 1.05 / (0.2126 * luminance[0] + 0.7152 * luminance[1] + 0.0722 * luminance[2] + 0.05);
    assert.ok(ratio >= 4.5, `contrast ${ratio.toFixed(2)}`);
    interop.dispose(handle);
});

test('the context-menu key: when it opened the note, the contextmenu event the key raises right after is cancelled once; a later real right-click is not', () => {
    const { handle } = mountNotesEngine();
    const engine = engineOf(handle);
    interop.execCommand(handle, 'enterReflow', JSON.stringify({ width: COLUMN, scale: 1 }));
    engine.selectionController.setSelection({ anchor: { blockId: 'paragraph-0', offset: 12 }, focus: { blockId: 'paragraph-0', offset: 12 } });
    const contextMenu = () => { const event = { prevented: false, target: null, preventDefault() { this.prevented = true; }, stopPropagation() {} }; engine.handleContextMenu(event); return event; };

    assert.equal(engine.execCommand('openNoteAtCaret', { source: 'keyboard', suppressContextMenu: true }).handled, true);
    assert.equal(contextMenu().prevented, true, 'the event of the key is swallowed');
    assert.equal(contextMenu().prevented, false, 'one-shot: the next one is not');

    // not handled (caret far from a marker) arms nothing
    engine.selectionController.setSelection({ anchor: { blockId: 'paragraph-0', offset: 3 }, focus: { blockId: 'paragraph-0', offset: 3 } });
    assert.equal(engine.execCommand('openNoteAtCaret', { source: 'keyboard', suppressContextMenu: true }).handled, false);
    assert.equal(contextMenu().prevented, false);

    // Ctrl+Enter (no flag) arms nothing; a stale flag expires
    engine.selectionController.setSelection({ anchor: { blockId: 'paragraph-0', offset: 12 }, focus: { blockId: 'paragraph-0', offset: 12 } });
    engine.execCommand('openNoteAtCaret', { source: 'keyboard' });
    assert.equal(contextMenu().prevented, false);
    engine.execCommand('openNoteAtCaret', { source: 'keyboard', suppressContextMenu: true });
    engine.suppressContextMenuUntil = Date.now() - 1;
    assert.equal(contextMenu().prevented, false, 'a stale flag never swallows a real right-click');
    interop.dispose(handle);
});

function engineOf(handle) {
    return interop.getEngineForTest(handle);
}

function mountEngine(model) {
    const doc = createFakeDocument();
    const host = doc.createElement('div');
    const mountElement = doc.createElement('div');
    const handle = interop.mount(host, mountElement, JSON.stringify(model), JSON.stringify({}), null);
    return { handle, doc, host };
}

function createModel(paragraphCount) {
    const blocks = [{
        id: 'heading-1',
        sectionId: 'section-1',
        type: 'heading',
        order: 1,
        content: { type: 'heading', headingLevel: 1, runs: [{ id: 'heading-run', type: 'text', text: 'Service agreement', marks: [] }] },
    }];
    for (let index = 0; index < paragraphCount; index += 1) {
        blocks.push({
            id: `paragraph-${index}`,
            sectionId: 'section-1',
            type: 'paragraph',
            order: index + 2,
            content: { type: 'paragraph', runs: [{ id: `paragraph-${index}-run`, type: 'text', text: `Clause ${index + 1}: the parties agree to the stated terms and conditions herein.`, marks: [] }] },
        });
    }

    return { documentId: 'reflow-interop', body: { blocks }, sections: [{ id: 'section-1', blocks: [] }] };
}

function createFakeDocument() {
    const doc = {
        defaultView: globalThis,
        createElement(tagName) {
            return String(tagName).toUpperCase() === 'CANVAS'
                ? new FakeCanvasElement(doc)
                : new FakeElement(doc, tagName);
        },
    };
    return doc;
}

class FakeElement {
    constructor(ownerDocument, tagName) {
        this.ownerDocument = ownerDocument;
        this.tagName = String(tagName).toUpperCase();
        this.children = [];
        this.attributes = new Map();
        this.style = {};
        this.parentNode = null;
        this.textContent = '';
        this.className = '';
    }

    appendChild(child) { child.parentNode = this; this.children.push(child); return child; }
    append(...children) { for (const child of children) { this.appendChild(child); } }
    removeChild(child) { this.children = this.children.filter(item => item !== child); child.parentNode = null; return child; }
    insertBefore(child, reference) {
        const index = reference ? this.children.indexOf(reference) : -1;
        if (index < 0) { return this.appendChild(child); }
        child.parentNode = this; this.children.splice(index, 0, child); return child;
    }
    replaceChildren(...children) {
        for (const child of this.children) { child.parentNode = null; }
        this.children = [];
        for (const child of children) { this.appendChild(child); }
    }
    querySelector() { return null; }
    setAttribute(name, value) { this.attributes.set(String(name), String(value)); }
    getAttribute(name) { return this.attributes.has(String(name)) ? this.attributes.get(String(name)) : null; }
    removeAttribute(name) { this.attributes.delete(String(name)); }
    addEventListener() {}
    removeEventListener() {}
    focus() { this.focused = true; }
    getBoundingClientRect() { return { x: 0, y: 0, top: 0, left: 0, width: 0, height: 0, right: 0, bottom: 0 }; }
}

class FakeCanvasElement extends FakeElement {
    constructor(ownerDocument) {
        super(ownerDocument, 'CANVAS');
        this.width = 0;
        this.height = 0;
        this._context = new FakeCanvasContext();
    }

    getContext() { return this._context; }
    toDataURL() { return 'data:image/png;base64,FAKE'; }
}

class FakeCanvasContext {
    constructor() {
        this.fillStyle = '#000000';
        this.strokeStyle = '#000000';
        this.font = '';
        this.lineWidth = 1;
        this.textBaseline = 'alphabetic';
        this.globalAlpha = 1;
    }

    setTransform() {} clearRect() {} fillRect() {} strokeRect() {} fillText() {}
    measureText(text) { return { width: String(text || '').length * 7 }; }
    save() {} restore() {} beginPath() {} closePath() {} moveTo() {} lineTo() {}
    rect() {} arc() {} stroke() {} fill() {} clip() {} setLineDash() {}
    translate() {} rotate() {} scale() {}
    quadraticCurveTo() {} bezierCurveTo() {} drawImage() {}
    createLinearGradient() { return { addColorStop() {} }; }
}
