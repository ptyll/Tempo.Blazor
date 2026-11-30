import assert from 'node:assert/strict';
import test from 'node:test';
import { createCanvasStack } from '../canvas-stack.mjs';
import { normalizeReflowOptions } from '../../layout/reflow.mjs';

// Phase 31: the canvas stack paints the reading reflow's galley without a gap, frame or shadow, builds a complete PAGED plan on demand without painting it, and keeps the
// browser's scroll anchoring out of a virtualized document.

const A4 = { width: 794, height: 1123, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 };

test('the engine root excludes itself from the browser scroll anchoring', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    assert.equal(stack.root.style.overflowAnchor, 'none');
});

test('a reflow render: the galley pages have no gap, border or shadow, the root says so, and the page width is the column', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    const root = stack.mount(document.createElement('main'));
    const model = createModel(60);
    const viewState = { reflow: { active: true }, zoom: { preset: 'custom', scale: 1, autoFit: 'off' } };

    const render = stack.render({ pageSettings: A4 }, model, { viewState, reflow: normalizeReflowOptions({ width: 360, chunkHeight: 600 }), viewport: { scrollTop: 0, height: 800 } });

    assert.equal(root.getAttribute('data-canvas-reflow'), 'true');
    assert.equal(render.view.reflow, true);
    assert.equal(root.style.gap, '0px');
    assert.ok(render.pageCount >= 3, 'the narrow column is several galley chunks');
    assert.equal(render.displayList.pages[0].width, 360);
    for (const page of stack.pages.values()) {
        assert.equal(page.pageElement.style.boxShadow, 'none');
        assert.equal(page.pageElement.style.border, 'none');
        assert.equal(page.pageElement.style.width, '360px');
    }

    const paged = stack.render({ pageSettings: A4 }, model, { viewport: { scrollTop: 0, height: 800 } });
    assert.equal(root.getAttribute('data-canvas-reflow'), 'false');
    assert.equal(paged.displayList.pages[0].width, 794);
    assert.equal(root.style.gap, '24px');
});

test('planPaged: a complete A4 plan of the same model, cached per model reference, never painted', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    stack.mount(document.createElement('main'));
    const model = createModel(120);
    stack.render({ pageSettings: A4 }, model, { viewState: { reflow: { active: true }, zoom: { scale: 1, autoFit: 'off' } }, reflow: normalizeReflowOptions({ width: 360 }), viewport: { scrollTop: 0, height: 800 } });
    const mountedBefore = stack.pages.size;

    const plan = stack.planPaged({ pageSettings: A4 }, model);

    assert.equal(plan.paged, true);
    assert.equal(plan.displayList.pages[0].width, 794);
    assert.equal(plan.pageCount, plan.displayList.pages.length);
    assert.equal(plan.layoutComplete, true);
    assert.equal(stack.planPaged({ pageSettings: A4 }, model), plan, 'cached for the same model');
    assert.notEqual(stack.planPaged({ pageSettings: A4 }, { ...model }), plan, 'a new model is a new plan');
    assert.equal(stack.pages.size, mountedBefore, 'building the paged plan paints and mounts nothing');
});

test('the paged plan cache is keyed by the content-control render mode and the signing roles too', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    stack.mount(document.createElement('main'));
    const model = createModel(20);
    const roles = [{ id: 'a' }];
    const plan = stack.planPaged({ pageSettings: A4 }, model, { contentControlRenderMode: 'form', signingRoles: roles });

    assert.equal(stack.planPaged({ pageSettings: A4 }, model, { contentControlRenderMode: 'form', signingRoles: roles }), plan);
    assert.notEqual(stack.planPaged({ pageSettings: A4 }, model, { contentControlRenderMode: 'plain', signingRoles: roles }), plan, 'another render mode is another plan');
    assert.notEqual(stack.planPaged({ pageSettings: A4 }, model, { contentControlRenderMode: 'plain', signingRoles: [{ id: 'b' }] }), plan, 'other roles are another plan');
});

test('getCachedPagedPageCount answers from the cache only and never builds a layout', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    stack.mount(document.createElement('main'));
    const model = createModel(60);
    assert.equal(stack.getCachedPagedPageCount(model), null);
    const plan = stack.planPaged({ pageSettings: A4 }, model);
    assert.equal(stack.getCachedPagedPageCount(model), plan.pageCount);
    assert.equal(stack.getCachedPagedPageCount({ ...model }), null, 'another model reference: unknown, not built');
});

test('a transition hands the warm layout to the other side: the paged plan after entering and the live render after leaving reuse blocks instead of laying them out cold', () => {
    const document = createFakeDocument();
    const stack = createCanvasStack({ document, pixelRatioProvider: () => 1 });
    stack.mount(document.createElement('main'));
    const model = createModel(80);
    const viewport = { scrollTop: 0, height: 800 };
    stack.render({ pageSettings: A4 }, model, { viewport }); // the warm paged layout

    stack.swapLayoutCaches('enter');
    stack.render({ pageSettings: A4 }, model, { viewState: { reflow: { active: true }, zoom: { scale: 1, autoFit: 'off' } }, reflow: normalizeReflowOptions({ width: 360 }), viewport });
    const paged = stack.planPaged({ pageSettings: A4 }, model);
    assert.ok(paged.displayList.layoutCacheStats.hits > 40, `the paged plan reuses the warm blocks (${paged.displayList.layoutCacheStats.hits} hits)`);

    stack.swapLayoutCaches('leave');
    const back = stack.render({ pageSettings: A4 }, model, { viewport });
    assert.ok(back.displayList.layoutCacheStats.hits > 40, `leaving reuses them again (${back.displayList.layoutCacheStats.hits} hits)`);
});

function createModel(blockCount) {
    return {
        documentId: 'reflow-stack',
        body: {
            blocks: Array.from({ length: blockCount }, (_, index) => ({
                id: `p${index}`,
                type: 'paragraph',
                content: { runs: [{ id: `p${index}-run`, type: 'text', text: `Paragraph ${index + 1} keeps enough deterministic words to wrap onto several lines of a narrow phone column.` }] },
            })),
        },
    };
}

function createFakeDocument() {
    const doc = {
        defaultView: globalThis,
        createElement(tagName) {
            return String(tagName).toUpperCase() === 'CANVAS' ? new FakeCanvas(doc) : new FakeElement(doc, tagName);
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
        this.className = '';
        this.textContent = '';
    }

    appendChild(child) { child.parentNode = this; this.children.push(child); return child; }
    removeChild(child) { this.children = this.children.filter(item => item !== child); child.parentNode = null; return child; }
    insertBefore(child, reference) {
        const index = reference ? this.children.indexOf(reference) : -1;
        if (index < 0) { return this.appendChild(child); }
        child.parentNode = this; this.children.splice(index, 0, child); return child;
    }
    replaceChildren(...children) { for (const c of this.children) { c.parentNode = null; } this.children = []; for (const c of children) { this.appendChild(c); } }
    remove() { this.parentNode?.removeChild(this); }
    querySelector() { return null; }
    setAttribute(name, value) { this.attributes.set(String(name), String(value)); }
    getAttribute(name) { return this.attributes.has(String(name)) ? this.attributes.get(String(name)) : null; }
    removeAttribute(name) { this.attributes.delete(String(name)); }
    addEventListener() {}
    removeEventListener() {}
    closest() { return null; }
    getBoundingClientRect() { return { top: 0, left: 0, width: 0, height: 0, right: 0, bottom: 0 }; }
}

class FakeCanvas extends FakeElement {
    constructor(ownerDocument) { super(ownerDocument, 'CANVAS'); this.width = 0; this.height = 0; this._ctx = new Proxy({}, { get: (target, key) => (key in target ? target[key] : (key === 'measureText' ? text => ({ width: String(text).length * 7 }) : () => {})), set: (target, key, value) => { target[key] = value; return true; } }); }
    getContext() { return this._ctx; }
    toDataURL() { return 'data:image/png;base64,FAKE'; }
}
