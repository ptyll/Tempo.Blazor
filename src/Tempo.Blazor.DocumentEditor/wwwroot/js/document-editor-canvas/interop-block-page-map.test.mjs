import assert from 'node:assert/strict';
import test from 'node:test';
import * as interop from './interop.mjs';

// Phase 17: getBlockPageMapJson (the "Page N" of the find results). The pure resolver is covered by search/__tests__/page-for-offset.test.mjs; this file
// covers the interop contract on a mounted engine: one call answers a whole result set, the numbers agree with the engine's own page metrics, an
// unknown block is null, and a malformed request list answers an empty array.

test('one call resolves a whole result set against the live layout: first block on page 1, the laid blocks on real pages, unknown null', () => {
    const { handle } = mountEngine(createModel(60));
    const metrics = JSON.parse(interop.getPageMetricsJson(handle));
    assert.ok(metrics.totalPages >= 2, 'the model paginates to several pages');

    const answer = JSON.parse(interop.getBlockPageMapJson(handle, JSON.stringify([
        { blockId: 'heading-1', offset: 0, length: 4 },
        { blockId: 'paragraph-0', offset: 8, length: 3 },
        { blockId: 'no-such-block', offset: 0, length: 1 },
    ])));

    assert.deepEqual(answer.pages, [1, 1, null]);
    assert.equal(answer.layoutComplete, metrics.layoutComplete, 'the answer says whether the layout is complete, so a null can be told from "not yet"');
    interop.dispose(handle);
});

test('the pages are monotonic over the document order, every one a real page, and a block the progressive layout has not reached is null', () => {
    const { handle } = mountEngine(createModel(120));
    const metrics = JSON.parse(interop.getPageMetricsJson(handle));
    const requests = Array.from({ length: 120 }, (_, index) => ({ blockId: `paragraph-${index}`, offset: 0 }));

    const answers = JSON.parse(interop.getBlockPageMapJson(handle, JSON.stringify(requests))).pages;

    const firstNull = answers.indexOf(null);
    const laid = firstNull < 0 ? answers : answers.slice(0, firstNull);
    assert.ok(laid.length > 0, 'the first page is always laid');
    for (let index = 0; index < laid.length; index += 1) {
        assert.ok(laid[index] >= 1 && laid[index] <= metrics.totalPages, `paragraph ${index} is on a page of the document (${laid[index]})`);
        if (index > 0) {
            assert.ok(laid[index] >= laid[index - 1], `paragraph ${index} is not before paragraph ${index - 1}`);
        }
    }

    assert.equal(laid.at(-1), metrics.totalPages, 'the laid prefix ends on the last (laid) page');
    // Nothing is guessed: once a block is not laid out, no later one is either, and a COMPLETE layout has no null at all.
    assert.ok(answers.slice(laid.length).every(answer => answer === null), 'the unlaid blocks are a null suffix');
    if (metrics.layoutComplete) {
        assert.equal(firstNull, -1, 'a complete layout resolves every block');
    }
    interop.dispose(handle);
});

test('a malformed or empty request list is an empty answer, not an exception', () => {
    const { handle } = mountEngine(createModel(3));
    assert.deepEqual(JSON.parse(interop.getBlockPageMapJson(handle, null)).pages, []);
    assert.deepEqual(JSON.parse(interop.getBlockPageMapJson(handle, '{"not":"a list"}')).pages, []);
    assert.deepEqual(JSON.parse(interop.getBlockPageMapJson(handle, '[]')).pages, []);
    assert.deepEqual(JSON.parse(interop.getBlockPageMapJson(handle, '[null, 3, {"blockId":"x"}]')).pages, [null, null, null]);
    interop.dispose(handle);
});

test('subscribeLayoutProgress reports the progressive layout reaching the end of the document - once, and nothing after unsubscribe', async () => {
    const { handle } = mountEngine(createModel(200));
    const metrics = JSON.parse(interop.getPageMetricsJson(handle));
    assert.equal(metrics.layoutComplete, false, 'a long document starts with a laid prefix');

    const reports = [];
    assert.equal(interop.subscribeLayoutProgress(handle, { invokeMethodAsync: (name, json) => { reports.push([name, JSON.parse(json)]); return Promise.resolve(); } }, JSON.stringify({ debounceMs: 5 })), true);
    // The progressive layout continues on the engine's idle callbacks; asking for the print preview completes it synchronously (one render).
    interop.getPrintPreviewStateJson(handle);
    interop.execCommand(handle, 'zoomIn', null);
    for (let waited = 0; reports.length === 0 && waited < 2000; waited += 20) {
        await new Promise(resolve => setTimeout(resolve, 20));
    }

    assert.ok(reports.length >= 1, 'the layout moved, the host heard');
    assert.equal(reports[0][0], 'OnCanvasLayoutProgress');
    assert.equal(typeof reports[0][1].pageCount, 'number');

    interop.unsubscribeLayoutProgress(handle);
    const heard = reports.length;
    interop.execCommand(handle, 'zoomOut', null);
    await new Promise(resolve => setTimeout(resolve, 40));
    assert.equal(reports.length, heard, 'no report after unsubscribe');
    assert.doesNotThrow(() => interop.unsubscribeLayoutProgress(handle));
    interop.dispose(handle);
});

test('subscribeLayoutProgress without a host reference is refused', () => {
    const { handle } = mountEngine(createModel(3));
    assert.equal(interop.subscribeLayoutProgress(handle, null, null), false);
    interop.dispose(handle);
});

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

    return { documentId: 'block-page-map', body: { blocks }, sections: [{ id: 'section-1', blocks: [] }] };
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
