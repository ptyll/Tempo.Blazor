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
