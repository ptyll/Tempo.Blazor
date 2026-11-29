import assert from 'node:assert/strict';
import test from 'node:test';
import * as interop from './interop.mjs';

// Phase 18: the status bar reads its page and word counts from the annotation pull (getAnnotationsJson), which an engine
// change notification (a find command, any model change) triggers. The page count must be the PAGINATED count - the same
// number getPageMetricsJson reports - not the pre-pagination layout page count.

test('getAnnotationsJson reports the paginated page count (the same total as the page metrics), so a change notification cannot shrink the status bar', () => {
    const { handle } = mountEngine(createModel(120));
    const metrics = JSON.parse(interop.getPageMetricsJson(handle));
    assert.ok(metrics.totalPages >= 3, 'the model paginates to several pages');

    const annotations = JSON.parse(interop.getAnnotationsJson(handle));

    assert.equal(annotations.pageCount, metrics.totalPages);
    interop.dispose(handle);
});

test('getAnnotationsJson reports the word count of the model with the letter-or-digit definition of the C# counter', () => {
    const { handle } = mountEngine(createModel(3));
    // "Service agreement" (2) + 3 x "Clause N: the parties agree to the stated terms and conditions herein." (Clause, N, the, parties, agree, to, the,
    // stated, terms, and, conditions, herein = 12)
    const annotations = JSON.parse(interop.getAnnotationsJson(handle));

    assert.equal(annotations.wordCount, 2 + 3 * 12);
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
