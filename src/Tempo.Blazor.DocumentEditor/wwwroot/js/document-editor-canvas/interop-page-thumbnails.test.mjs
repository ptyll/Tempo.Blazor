import assert from 'node:assert/strict';
import test from 'node:test';
import * as interop from './interop.mjs';

// Fáze 16: attachPageThumbnails / detachPageThumbnails (the page-navigator thumbnails). The scheduler itself is covered by
// view/__tests__/page-thumbnails.test.mjs; this file covers the interop contract: one session per navigator root (idempotent attach), the
// engine render listener, no data URL and the cleanup on detach and dispose.

function createNavigator(doc, pageCount) {
    const root = doc.createElement('aside');
    const slots = Array.from({ length: pageCount }, (_, index) => {
        const slot = doc.createElement('span');
        slot.setAttribute('data-page-index', String(index));
        slot.clientWidth = 100;
        slot.style = { setProperty() {}, removeProperty() {} };
        return slot;
    });
    root.querySelectorAll = selector => (selector.includes('thumbnail') ? slots : []);
    root.contains = () => false;
    return { root, slots };
}

test('attach is idempotent per navigator root and every attached root hears the engine renders until detached', () => {
    const { handle, doc } = mountEngine(createContractModel(200));
    const first = createNavigator(doc, 2);
    const second = createNavigator(doc, 2);

    assert.equal(interop.attachPageThumbnails(handle, first.root, null), true);
    assert.equal(interop.attachPageThumbnails(handle, first.root, null), true, 'a second attach of the same root replaces the session');
    assert.equal(interop.attachPageThumbnails(handle, second.root, JSON.stringify({ debounceMs: 50 })), true);
    assert.equal(interop.attachPageThumbnails(handle, null, null), false, 'no root, no session');

    // Both roots are alive (no IntersectionObserver in node: every slot counts as visible and is queued).
    assert.deepEqual(JSON.parse(interop.getPageThumbnailStatsJson(handle, first.root)).slots, 2);
    assert.deepEqual(JSON.parse(interop.getPageThumbnailStatsJson(handle, second.root)).slots, 2);

    interop.detachPageThumbnails(handle, first.root);
    assert.deepEqual(JSON.parse(interop.getPageThumbnailStatsJson(handle, first.root)), {}, 'the detached root has no session');
    assert.equal(JSON.parse(interop.getPageThumbnailStatsJson(handle, second.root)).slots, 2, 'the other root keeps its own');

    interop.detachPageThumbnails(handle, first.root);
    interop.detachPageThumbnails(handle);
    assert.deepEqual(JSON.parse(interop.getPageThumbnailStatsJson(handle, second.root)), {});
    interop.dispose(handle);
});

test('dispose detaches the thumbnail sessions and a detach after dispose is a no-op', () => {
    const { handle, doc } = mountEngine(createContractModel(40));
    const navigator = createNavigator(doc, 1);
    interop.attachPageThumbnails(handle, navigator.root, null);
    interop.dispose(handle);
    assert.doesNotThrow(() => interop.detachPageThumbnails(handle, navigator.root));
    assert.doesNotThrow(() => interop.detachPageThumbnails(handle));
});

test('thumbnails paint from the live display list and repaint only the page an edit changed', async () => {
    const { handle, doc } = mountEngine(createContractModel(200));
    const metrics = JSON.parse(interop.getPageMetricsJson(handle));
    assert.ok(metrics.totalPages >= 3, 'the model paginates to several pages');
    const navigator = createNavigator(doc, 3);
    interop.attachPageThumbnails(handle, navigator.root, JSON.stringify({ debounceMs: 5, maxWaitMs: 20 }));

    await waitFor(() => navigator.slots.every(slot => slot.getAttribute('data-thumbnail-state') === 'painted'));
    assert.deepEqual(navigator.slots.map(slot => slot.getAttribute('data-thumbnail-revision')), ['1', '1', '1']);
    assert.equal(navigator.slots[0].children.length, 1, 'one JS-owned canvas per slot');
    const canvas = navigator.slots[0].children[0];
    assert.ok(canvas.width > 0 && canvas.width <= 320, 'a small backing store');

    // Edit the FIRST block only: page 1 changes (its heading), later pages keep their content.
    const model = JSON.parse(interop.getModelJson(handle));
    model.body.blocks[0].content.runs[0].text = 'Service agreement - revised heading';
    interop.setModel(handle, JSON.stringify(model));
    await waitFor(() => navigator.slots[0].getAttribute('data-thumbnail-revision') === '2');
    assert.equal(navigator.slots[0].children[0], canvas, 'the canvas is repainted in place');
    assert.equal(navigator.slots[2].getAttribute('data-thumbnail-revision'), '1', 'page 3 was not repainted');

    interop.detachPageThumbnails(handle, navigator.root);
    assert.equal(navigator.slots[0].children.length, 0);
    assert.equal(navigator.slots[0].getAttribute('data-thumbnail-state'), null);
    interop.dispose(handle);
});

async function waitFor(predicate, timeoutMs = 3000) {
    const start = Date.now();
    while (!predicate()) {
        if (Date.now() - start > timeoutMs) {
            assert.fail('condition not reached in time');
        }

        await new Promise(resolve => setTimeout(resolve, 10));
    }
}

// ── fake DOM + engine harness ────────────────────────────────────────────────────────────────────

function mountEngine(model) {
    const doc = createFakeDocument();
    const host = doc.createElement('div');
    const mountElement = doc.createElement('div');
    const handle = interop.mount(host, mountElement, JSON.stringify(model), JSON.stringify({}), null);
    return { handle, doc, host };
}

function createContractModel(paragraphCount) {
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

    return { documentId: 'signing-export-interop', body: { blocks }, sections: [{ id: 'section-1', blocks: [] }] };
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

    getContext(type) { assert.equal(type, '2d'); return this._context; }

    toDataURL(type, _quality) {
        const mime = type || 'image/png';
        // Encode the backing size so tests can assert that scale changes the resolution.
        return `data:${mime};base64,FAKE-${this.width}x${this.height}`;
    }
}

class FakeCanvasContext {
    constructor() {
        this.calls = [];
        this.fillStyle = '#000000';
        this.strokeStyle = '#000000';
        this.font = '';
        this.lineWidth = 1;
        this.textBaseline = 'alphabetic';
        this.globalAlpha = 1;
    }

    setTransform(...args) { this.calls.push({ name: 'setTransform', args }); }
    clearRect(...args) { this.calls.push({ name: 'clearRect', args }); }
    fillRect(...args) { this.calls.push({ name: 'fillRect', args }); }
    strokeRect(...args) { this.calls.push({ name: 'strokeRect', args }); }
    fillText(...args) { this.calls.push({ name: 'fillText', args }); }
    measureText(text) { return { width: String(text || '').length * 7 }; }
    save() {} restore() {} beginPath() {} closePath() {} moveTo() {} lineTo() {}
    rect() {} arc() {} stroke() {} fill() {} clip() {} setLineDash() {}
    translate() {} rotate() {} scale() {}
    quadraticCurveTo() {} bezierCurveTo() {} drawImage() {}
    createLinearGradient() { return { addColorStop() {} }; }
}
