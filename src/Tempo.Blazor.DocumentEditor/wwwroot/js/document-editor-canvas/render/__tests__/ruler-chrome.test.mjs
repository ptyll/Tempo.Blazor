import test from 'node:test';
import assert from 'node:assert/strict';
import { alignRulerToPage, createCanvasRulerOverlay, syncBlockVisualization, updateRulerOverlay } from '../ruler.mjs';

// Phase 14 fix round: the ruler is a real scale (unit / margin custom properties), is aligned to the page by MEASUREMENT (the slot sits outside the host, the page
// moves with the host's horizontal scroll), keeps its pickers reachable by assistive technology, and the block visualisation follows the page scale.

class FakeNode {
    constructor(doc, tagName) {
        this.ownerDocument = doc;
        this.tagName = String(tagName).toUpperCase();
        this.children = [];
        this.attributes = new Map();
        this.className = '';
        this.parentNode = null;
        this.textContent = '';
        this.hidden = false;
        this.listeners = [];
        this.rect = { left: 0, top: 0, width: 0, height: 0 };
        const vars = new Map();
        this.vars = vars;
        this.style = { setProperty: (name, value) => vars.set(name, String(value)), getPropertyValue: name => vars.get(name) ?? '' };
    }

    appendChild(child) { child.parentNode = this; this.children.push(child); return child; }
    append(...nodes) { nodes.forEach(node => this.appendChild(node)); }
    remove() { if (this.parentNode) { this.parentNode.children = this.parentNode.children.filter(c => c !== this); this.parentNode = null; } }
    replaceChildren() { this.children = []; }
    setAttribute(name, value) { this.attributes.set(name, String(value)); }
    getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; }
    addEventListener(type, handler) { this.listeners.push({ type, handler }); }
    removeEventListener(type, handler) { this.listeners = this.listeners.filter(l => !(l.type === type && l.handler === handler)); }
    getBoundingClientRect() { return { ...this.rect, right: this.rect.left + this.rect.width, bottom: this.rect.top + this.rect.height }; }
    closest() { return null; }
    matches(selector) {
        const testId = /^\[data-testid="([^"]+)"\]$/.exec(selector);
        if (testId) return this.getAttribute('data-testid') === testId[1];
        if (selector.startsWith('.')) return this.className.split(/\s+/).includes(selector.slice(1));
        return false;
    }
    querySelector(selector) { return this.querySelectorAll(selector)[0] || null; }
    querySelectorAll(selector) {
        const found = [];
        const walk = node => { for (const child of node.children) { if (child.matches(selector)) found.push(child); walk(child); } };
        walk(this);
        return found;
    }
}

const createDoc = () => ({ createElement(tag) { return new FakeNode(this, tag); } });

const byTestId = (root, id) => root.querySelector(`[data-testid="${id}"]`);

test('the shell is not aria-hidden (its pickers are focusable controls), only the track is; the pickers carry localized labels and the dialog stays hidden', () => {
    const overlay = createCanvasRulerOverlay({ document: createDoc(), executeCommand: () => ({}), labels: { tabType: 'Tab stop type', tabLeader: 'Tab leader' } });

    assert.equal(overlay.root.getAttribute('aria-hidden'), null, 'a focusable picker inside an aria-hidden shell is an axe aria-hidden-focus violation');
    assert.equal(overlay.root.querySelector('.tm-document-canvas-ruler__track').getAttribute('aria-hidden'), 'true', 'the track (markers, tab stops) is decoration for assistive technology');
    const type = byTestId(overlay.root, 'document-canvas-ruler-tab-picker');
    const leader = byTestId(overlay.root, 'document-canvas-ruler-leader-picker');
    assert.equal(type.getAttribute('aria-label'), 'Tab stop type');
    assert.equal(type.getAttribute('title'), 'Tab stop type');
    assert.equal(leader.getAttribute('aria-label'), 'Tab leader');
    assert.equal(leader.getAttribute('title'), 'Tab leader');
});

test('the ruler is a real scale: unit, margin start and margin end follow the page scale', () => {
    const overlay = createCanvasRulerOverlay({ document: createDoc(), executeCommand: () => ({}) });
    const layout = { pages: [{ width: 800, body: { x: 96, width: 608 } }] };
    const model = { pageSettings: { marginLeft: 96, marginRight: 96 } };

    updateRulerOverlay(overlay.root, layout, model, { zoom: { scale: 0.5 } });
    const track = overlay.root.querySelector('.tm-document-canvas-ruler__track');

    assert.equal(track.style.getPropertyValue('--tm-ruler-unit'), `${Math.round((96 / 2.54) * 0.5 * 1000) / 1000}px`, 'one centimetre at the scale of the page');
    assert.equal(track.style.getPropertyValue('--tm-ruler-margin-start'), '48px');
    assert.equal(track.style.getPropertyValue('--tm-ruler-margin-end'), '48px');

    updateRulerOverlay(overlay.root, layout, model, { zoom: { scale: 1 }, rulerUnit: 'in' });
    assert.equal(track.style.getPropertyValue('--tm-ruler-unit'), '96px', 'an inch is 96 CSS pixels');
    assert.equal(track.style.getPropertyValue('--tm-ruler-margin-start'), '96px');
});

test('alignRulerToPage puts the track on the left edge of the page (measured), whatever the page offset or the scroll of the host', () => {
    const doc = createDoc();
    const overlay = createCanvasRulerOverlay({ document: doc, executeCommand: () => ({}) });
    const layout = { pages: [{ width: 800, body: { x: 96, width: 608 } }] };
    updateRulerOverlay(overlay.root, layout, { pageSettings: { marginLeft: 96, marginRight: 96 } }, { zoom: { scale: 0.5 } });
    overlay.root.rect = { left: 30, top: 100, width: 500, height: 40 };
    const card = overlay.root.querySelector('.tm-document-canvas-ruler');
    const page = new FakeNode(doc, 'div');
    // The page is 400 px wide (800 x 0.5), centred in a stage that is 500 wide: its left edge is at 30 + 50.
    page.rect = { left: 80, top: 200, width: 400, height: 560 };

    alignRulerToPage(overlay.root, page);
    assert.equal(card.style.marginInlineStart, '50px');

    // The host scrolled 20 px to the right: the page moved, the ruler follows by measurement.
    page.rect = { left: 60, top: 200, width: 400, height: 560 };
    alignRulerToPage(overlay.root, page);
    assert.equal(card.style.marginInlineStart, '30px');

    // A narrower page (another section) of the same column keeps its own centre: the left edge of PAGE ONE is derived from the track width and the centre.
    page.rect = { left: 100, top: 200, width: 300, height: 560 };
    alignRulerToPage(overlay.root, page);
    assert.equal(card.style.marginInlineStart, '20px', 'centre 250 and a track of 400 give a page-one left edge of 50, i.e. 20 from the shell');
});

test('alignRulerToPage publishes how far the first page starts below the engine root, and does nothing without a page or a track', () => {
    const doc = createDoc();
    const overlay = createCanvasRulerOverlay({ document: doc, executeCommand: () => ({}) });
    const page = new FakeNode(doc, 'div');
    page.rect = { left: 0, top: 148, width: 400, height: 500 };
    const root = new FakeNode(doc, 'div');
    root.rect = { left: 0, top: 100, width: 400, height: 900 };

    alignRulerToPage(overlay.root, page, root);
    assert.equal(overlay.root.style.getPropertyValue('--tm-document-canvas-page-inset-block'), '48px');

    assert.doesNotThrow(() => alignRulerToPage(overlay.root, null, root));
    assert.doesNotThrow(() => alignRulerToPage({}, page, root));
});

function createStack(scale) {
    const doc = createDoc();
    const pageElement = new FakeNode(doc, 'div');
    pageElement.setAttribute('data-canvas-page-zoom-scale', String(scale));
    const stack = { pages: new Map([['0', { pageElement, layout: { index: 0 } }]]) };
    pageElement.ownerDocument = doc;
    return { stack, pageElement };
}

test('block boundaries and pilcrows follow the page scale (a fitted page is painted smaller than its layout units)', () => {
    const { stack, pageElement } = createStack(0.5);
    const layout = { blocks: [{ blockId: 'b1', pageIndex: 0, rect: { x: 100, y: 200, width: 400, height: 40 } }] };

    syncBlockVisualization(stack, layout, {}, { showBlocks: true, showNonPrintingCharacters: true });

    const overlay = pageElement.querySelector('[data-testid="document-canvas-block-visualization-layer"]');
    const boundary = overlay.querySelector('[data-testid="document-canvas-show-blocks-overlay"]');
    assert.deepEqual([boundary.style.left, boundary.style.top, boundary.style.width, boundary.style.height], ['50px', '100px', '200px', '20px']);
    const mark = overlay.querySelector('[data-testid="document-canvas-nonprinting-overlay"]');
    assert.equal(mark.style.left, `${(100 + 400 + 6) * 0.5}px`, 'the pilcrow offset scales with the page too');
    assert.equal(mark.style.top, '100px');
});

test('a boundary spans the block layout box (the union of the available intervals of its lines), not the text extent of the lines', () => {
    const { stack, pageElement } = createStack(1);
    const layout = {
        blocks: [{
            blockId: 'title', pageIndex: 0, rect: { x: 96, y: 120, width: 180, height: 40 },
            lines: [{ rect: { x: 96, y: 120, width: 180, height: 40 }, availableIntervals: [{ x: 96, width: 600 }] }],
        }],
    };

    syncBlockVisualization(stack, layout, {}, { showBlocks: true });

    const boundary = pageElement.querySelector('[data-testid="document-canvas-show-blocks-overlay"]');
    assert.equal(boundary.style.left, '96px');
    assert.equal(boundary.style.width, '600px', 'the title is as wide as the column, not as wide as its words');
});
