import assert from 'node:assert/strict';
import test from 'node:test';
import { canCreateRestrictedSuggestion, canEditRestrictedSelection } from '../restricted-editing.mjs';
import { createCanvasCommentOverlay } from '../comment-overlay.mjs';
import { applyReviewDecision, applyReviewDecisionAll, buildRevisionMarkers, createCanvasRevisionOverlay, mergeLineSegments } from '../revision-render.mjs';
import { applyDeletionRevision, applyFormattingRevision } from '../track-changes.mjs';

test('revision render emits insertion deletion and formatting markers with review modes', () => {
    const model = createModel();
    const render = createRender();

    const all = buildRevisionMarkers(model, render, { reviewMode: 'allMarkup' });
    const simple = buildRevisionMarkers(model, render, { reviewMode: 'simpleMarkup' });
    const final = buildRevisionMarkers(model, render, { reviewMode: 'noMarkup' });
    const original = buildRevisionMarkers(model, render, { reviewMode: 'original' });

    assert.deepEqual(all.map(marker => marker.type), ['insertion', 'deletion', 'formatting']);
    assert.equal(simple.every(marker => marker.rect.width <= 4), true);
    assert.equal(final.length, 0);
    assert.deepEqual(original.map(marker => marker.type), ['deletion', 'formatting']);
});

test('accept and reject one revision update model content and pending action', () => {
    const rejectedInsertion = applyReviewDecision(createModel(), 'rev-insert', 'rejected');
    const acceptedDeletion = applyReviewDecision(createModel(), 'rev-delete', 'accepted');

    assert.equal(rejectedInsertion.changed, true);
    assert.equal(blockText(rejectedInsertion.model, 'p1').includes('New'), false);
    assert.equal(rejectedInsertion.model.revisions.find(revision => revision.id === 'rev-insert').action, 'rejected');

    assert.equal(acceptedDeletion.changed, true);
    assert.equal(blockText(acceptedDeletion.model, 'p1').includes('Old'), false);
    assert.equal(acceptedDeletion.model.revisions.find(revision => revision.id === 'rev-delete').action, 'accepted');
});

test('reviewing all revisions renders no markers, even when stale revision anchors remain', () => {
    const reviewed = applyReviewDecisionAll(createModel(), 'rejected', {});

    assert.equal(reviewed.changed, true);
    assert.equal(reviewed.model.revisions.every(revision => String(revision.action).toLowerCase() !== 'pending'), true);
    // A marker must only ever represent a PENDING revision. The display list can still carry revisionAnchor
    // commands for the just-reviewed revisions until the next relayout, so building markers against them must
    // not resurrect a marker for a revision that is no longer pending (Phase17 reject-all marker bug).
    const markers = buildRevisionMarkers(reviewed.model, createRender(), { reviewMode: 'allMarkup' });
    assert.equal(markers.length, 0, `expected no markers after reviewing all revisions, got ${markers.length}`);
});

test('track deletion keeps cross-block text visible with deletion revisions', () => {
    const model = createPlainModel();
    const result = applyDeletionRevision(model, {
        anchor: { blockId: 'a', offset: 2 },
        focus: { blockId: 'b', offset: 3 },
    }, { author: { id: 'u1', displayName: 'Author' } });

    assert.equal(result.changed, true);
    assert.equal(result.revisions.length, 2);
    assert.equal(model.body.blocks[0].content.runs.some(run => hasRevision(run, 'Deletion')), true);
    assert.equal(model.body.blocks[1].content.runs.some(run => hasRevision(run, 'Deletion')), true);
});

test('formatting tracked change creates formatting revision on selected range', () => {
    const model = createPlainModel();
    const result = applyFormattingRevision(model, {
        anchor: { blockId: 'a', offset: 1 },
        focus: { blockId: 'a', offset: 4 },
    }, 'bold');

    assert.equal(result.changed, true);
    assert.equal(model.revisions[0].type, 'Formatting');
    assert.equal(model.body.blocks[0].content.runs.some(run => hasRevision(run, 'Formatting')), true);
});

test('restricted editing allows only configured editable regions in protected documents', () => {
    const model = {
        isProtected: true,
        restrictedMarkers: [{
            id: 'region-1',
            startBlockId: 'a',
            startOffset: 2,
            endBlockId: 'a',
            endOffset: 6,
        }],
    };

    assert.equal(canEditRestrictedSelection(model, {
        anchor: { blockId: 'a', offset: 3 },
        focus: { blockId: 'a', offset: 5 },
    }).allowed, true);
    assert.equal(canEditRestrictedSelection(model, {
        anchor: { blockId: 'a', offset: 0 },
        focus: { blockId: 'a', offset: 5 },
    }).allowed, false);
});

test('revision overlay keeps DOM order and element identity when y swaps', () => {
    const document = createFakeDocument();
    const overlay = createCanvasRevisionOverlay({ document });
    const model = {
        revisions: [
            { id: 'rev-a', type: 'Insertion', action: 'Pending', range: { blockId: 'p1', startOffset: 0, endOffset: 3 } },
            { id: 'rev-b', type: 'Insertion', action: 'Pending', range: { blockId: 'p1', startOffset: 3, endOffset: 6 } },
        ],
    };
    const renderAt = (aY, bY) => ({
        displayList: {
            commands: [
                { type: 'revisionAnchor', revisionId: 'rev-a', blockId: 'p1', pageIndex: 0, x: 10, y: aY, width: 20, height: 18 },
                { type: 'revisionAnchor', revisionId: 'rev-b', blockId: 'p1', pageIndex: 0, x: 10, y: bY, width: 20, height: 18 },
            ],
        },
    });

    overlay.update(model, renderAt(563, 1122));
    const first = [...overlay.root.children];
    overlay.update(model, renderAt(1122, 812));
    const second = [...overlay.root.children];

    assert.deepEqual(
        first.map(el => el.getAttribute('data-revision-id')),
        ['rev-a', 'rev-b'],
        'markers must follow revisionsOf(model) order, not rect.y');
    assert.deepEqual(
        second.map(el => el.getAttribute('data-revision-id')),
        ['rev-a', 'rev-b'],
        'a y swap must not reorder the DOM (Accept would hit the neighbour)');
    assert.equal(second[0], first[0], 'rev-a element instance must survive the re-render (===)');
    assert.equal(second[1], first[1], 'rev-b element instance must survive the re-render (===)');
});

// Phase 25: at a fitted scale (0.388 on a phone) a marker is the anchor command's page-unit box times the scale plus the page offset - on the text line, not at the
// page top. The anchors here are hand-written in the shape the display list emits (display-list.test.mjs pins that shape: x, y, width, height, start, end).
test('revision and comment markers sit on their text line at a fitted scale of 0.388, from display-list-shaped anchors (placement from the canvas stack)', () => {
    const document = createFakeDocument();
    const stack = { root: new FakeElement('DIV'), getPagePlacements: () => new Map([['0', { offsetX: 12, offsetY: 1139, scale: 0.388 }]]) };
    const revisions = createCanvasRevisionOverlay({ document }).mount(stack);
    const comments = createCanvasCommentOverlay({ document }).mount(stack);
    const model = {
        revisions: [{ id: 'rev-a', type: 'Insertion', action: 'Pending', range: { blockId: 'p1', startOffset: 0, endOffset: 3 } }],
        comments: [{ id: 'c-a', anchor: { blockId: 'p1', startOffset: 0, endOffset: 3 }, entries: [] }],
    };
    const render = { displayList: { commands: [
        { type: 'revisionAnchor', revisionId: 'rev-a', blockId: 'p1', pageIndex: 0, x: 100, y: 300, width: 40, height: 19, start: 0, end: 3 },
        { type: 'commentAnchor', commentId: 'c-a', blockId: 'p1', pageIndex: 0, x: 100, y: 300, width: 40, height: 19, start: 0, end: 3 },
    ] } };

    revisions.update(model, render);
    comments.update(model, render);

    const expectedTop = 300 * 0.388 + 1139;
    const revisionStyle = revisions.root.children[0].style;
    const commentStyle = comments.root.children[0].style;
    for (const style of [revisionStyle, commentStyle]) {
        assert.ok(Math.abs(parseFloat(style.top) - expectedTop) <= 2, `top ${style.top} is within 2 px of ${expectedTop}`);
        assert.ok(Math.abs(parseFloat(style.left) - (100 * 0.388 + 12)) <= 2);
        assert.ok(Math.abs(parseFloat(style.height) - 19 * 0.388) <= 2);
    }
});

test('restricted editing blocks suggestion provider changes outside editable regions', () => {
    const model = {
        isProtected: true,
        restrictedMarkers: [{
            id: 'region-1',
            startBlockId: 'a',
            startOffset: 2,
            endBlockId: 'a',
            endOffset: 6,
        }],
    };

    const allowed = canCreateRestrictedSuggestion(model, {
        range: { blockId: 'a', startOffset: 3, endOffset: 5 },
        operations: [{ target: { blockId: 'a', offset: 3, length: 2 } }],
    });
    const blocked = canCreateRestrictedSuggestion(model, {
        range: { blockId: 'a', startOffset: 0, endOffset: 5 },
        operations: [{ target: { blockId: 'a', offset: 0, length: 5 } }],
    });

    assert.equal(allowed.allowed, true);
    assert.equal(allowed.markerId, 'region-1');
    assert.equal(blocked.allowed, false);
    assert.equal(blocked.reason, 'outsideEditableRegion');
});

// Phase 33: the underline of a (format) revision is exactly the range of the changed runs - start and end, across a line wrap.
const formatModel = (range = { blockId: 'p1', startOffset: 6, endOffset: 16 }) => ({
    revisions: [{ id: 'rev-f', type: 'Formatting', action: 'Pending', range }],
    body: { blocks: [] },
});
const anchor = (x, y, width, extra = {}) => ({ type: 'revisionAnchor', revisionId: 'rev-f', blockId: 'p1', pageIndex: 0, x, y, width, height: 18, ...extra });

test('a format revision that wraps onto a second line is underlined on BOTH lines, each exactly over its runs', () => {
    const render = { displayList: { commands: [anchor(300, 100, 120), anchor(72, 124, 64)] } };

    const markers = buildRevisionMarkers(formatModel(), render, { reviewMode: 'allMarkup' });

    assert.deepEqual(markers.map(marker => [marker.rect.x, marker.rect.y, marker.rect.width]), [[300, 100, 120], [72, 124, 64]]);
    assert.equal(markers[0].rect.x + markers[0].rect.width, 420, 'the first stroke ends where the last changed run of the line ends');
});

test('the runs of one line that touch are ONE stroke from the start of the first to the end of the last', () => {
    const render = { displayList: { commands: [anchor(100, 50, 30), anchor(130, 50, 22), anchor(152.4, 50, 18)] } };

    const markers = buildRevisionMarkers(formatModel(), render, { reviewMode: 'allMarkup' });

    assert.equal(markers.length, 1);
    assert.deepEqual([markers[0].rect.x, markers[0].rect.width], [100, 70.4]);
});

test('a run separated from the next one by unchanged text keeps its own stroke - the gap is not underlined', () => {
    const render = { displayList: { commands: [anchor(100, 50, 30), anchor(160, 50, 20)] } };

    const markers = buildRevisionMarkers(formatModel(), render, { reviewMode: 'allMarkup' });

    assert.deepEqual(markers.map(marker => [marker.rect.x, marker.rect.width]), [[100, 30], [160, 20]]);
});

test('a one-character run is not inflated beyond its own width', () => {
    const markers = buildRevisionMarkers(formatModel(), { displayList: { commands: [anchor(100, 50, 5)] } }, { reviewMode: 'allMarkup' });

    assert.equal(markers[0].rect.width, 5, 'a floor of 8 px would underline the neighbouring character');
});

test('the overlay keeps one element per segment, with stable identity across relayouts, and drops the ones that went away', () => {
    const doc = createFakeDocument();
    const overlay = createCanvasRevisionOverlay({ document: doc });
    const model = formatModel();

    overlay.update(model, { displayList: { commands: [anchor(300, 100, 120), anchor(72, 124, 64)] } });
    const [first, second] = [...overlay.root.children];
    assert.equal(overlay.root.children.length, 2);
    assert.deepEqual([first, second].map(el => el.getAttribute('data-revision-segment')), ['0', '1']);
    assert.equal(second.style.left, '72px');

    overlay.update(model, { displayList: { commands: [anchor(310, 100, 110), anchor(72, 124, 80)] } });
    assert.deepEqual([...overlay.root.children], [first, second], 'the elements are reused');
    assert.equal(second.style.width, '80px');

    overlay.update(model, { displayList: { commands: [anchor(300, 100, 120)] } });
    assert.deepEqual([...overlay.root.children], [first], 'the segment that is no longer there is removed');
});

test('without anchors the underline is cut at the range edge, per line - not the whole run, not one box over both lines', () => {
    const commands = [
        { type: 'textRun', blockId: 'p1', pageIndex: 0, x: 10, y: 20, width: 60, height: 18, start: 0, end: 6 },
        { type: 'textRun', blockId: 'p1', pageIndex: 0, x: 70, y: 20, width: 50, height: 18, start: 6, end: 11 },
        { type: 'textRun', blockId: 'p1', pageIndex: 0, x: 10, y: 44, width: 40, height: 18, start: 11, end: 15 },
    ];

    const markers = buildRevisionMarkers(formatModel({ blockId: 'p1', startOffset: 3, endOffset: 13 }), { displayList: { commands } }, { reviewMode: 'allMarkup' });

    assert.deepEqual(markers.map(marker => [marker.rect.x, marker.rect.y, marker.rect.width]), [[40, 20, 80], [10, 44, 20]]);
});

// Phase 33 review fixes.
test('every revision segment and comment marker is out of the tab order (a focusable button inside an aria-hidden root is an a11y defect)', () => {
    const doc = createFakeDocument();
    const revisions = createCanvasRevisionOverlay({ document: doc });
    revisions.update(formatModel(), { displayList: { commands: [anchor(300, 100, 120), anchor(72, 124, 64)] } });
    assert.equal(revisions.root.children.length, 2);
    for (const child of revisions.root.children) {
        assert.equal(child.getAttribute('tabindex'), '-1');
    }

    const comments = createCanvasCommentOverlay({ document: doc });
    comments.update({ comments: [{ id: 'c1', anchor: { blockId: 'p1', startOffset: 0, endOffset: 3 } }] }, { displayList: { commands: [{ type: 'commentAnchor', commentId: 'c1', blockId: 'p1', pageIndex: 0, x: 10, y: 10, width: 20, height: 18 }] } });
    assert.equal(comments.root.children.length, 1);
    assert.equal(comments.root.children[0].getAttribute('tabindex'), '-1');
});

test('the overlay reports revisionCount (distinct ids) next to the marker count: a wrapped revision is ONE revision and two markers', () => {
    const overlay = createCanvasRevisionOverlay({ document: createFakeDocument() });
    const snapshot = overlay.update(formatModel(), { displayList: { commands: [anchor(300, 100, 120), anchor(72, 124, 64)] } });

    assert.equal(snapshot.markerCount, 2);
    assert.equal(snapshot.revisionCount, 1);
    assert.equal(overlay.root.getAttribute('data-canvas-revision-marker-count'), '2');
    assert.equal(overlay.root.getAttribute('data-canvas-revision-count'), '1');
});

test('mergeLineSegments does not depend on the order of its input: a shuffled wrapped revision merges the same', () => {
    const segments = [
        { pageIndex: 0, blockId: 'p1', rect: { x: 130, y: 50, width: 22, height: 18 } },
        { pageIndex: 0, blockId: 'p1', rect: { x: 72, y: 74, width: 64, height: 18 } },
        { pageIndex: 0, blockId: 'p1', rect: { x: 152.4, y: 50, width: 18, height: 18 } },
        { pageIndex: 0, blockId: 'p1', rect: { x: 100, y: 50, width: 30, height: 18 } },
        { pageIndex: 1, blockId: 'p1', rect: { x: 10, y: 20, width: 40, height: 18 } },
    ];
    const expected = mergeLineSegments(segments).map(line => [line.pageIndex, line.rect.x, line.rect.y, line.rect.width]);

    assert.deepEqual(expected, [[0, 100, 50, 70.4], [0, 72, 74, 64], [1, 10, 20, 40]]);
    for (let round = 0; round < 20; round++) {
        const shuffled = [...segments].sort(() => Math.random() - 0.5);
        assert.deepEqual(mergeLineSegments(shuffled).map(line => [line.pageIndex, line.rect.x, line.rect.y, line.rect.width]), expected);
    }
});

test('runs of different font heights on ONE line (same lineIndex, different tops) are one stroke; two lines never merge', () => {
    const runs = [
        { pageIndex: 0, blockId: 'p1', lineIndex: 0, rect: { x: 100, y: 52, width: 30, height: 14 } },
        { pageIndex: 0, blockId: 'p1', lineIndex: 0, rect: { x: 130, y: 46, width: 40, height: 26 } },
        { pageIndex: 0, blockId: 'p1', lineIndex: 1, rect: { x: 120, y: 74, width: 30, height: 14 } },
    ];

    const lines = mergeLineSegments(runs);

    assert.equal(lines.length, 2);
    assert.deepEqual([lines[0].rect.x, lines[0].rect.width, lines[0].rect.y, lines[0].rect.height], [100, 70, 46, 26], 'the stroke spans both runs and the taller one');
    assert.equal(lines[1].lineIndex, 1);
});

test('the display list anchors carry lineIndex, and the markers group by it', () => {
    const commands = [
        anchor(100, 52, 30, { lineIndex: 0 }),
        anchor(130, 46, 40, { lineIndex: 0 }),
        anchor(100, 74, 30, { lineIndex: 1 }),
    ];

    const markers = buildRevisionMarkers(formatModel(), { displayList: { commands } }, { reviewMode: 'allMarkup' });

    assert.equal(markers.length, 2);
    assert.deepEqual([markers[0].rect.x, markers[0].rect.width], [100, 70]);
});

test('select() keeps the simple-markup shape of a marker (a selection must not turn a dot back into a bar)', () => {
    const overlay = createCanvasRevisionOverlay({ document: createFakeDocument() });
    overlay.update(formatModel(), { displayList: { commands: [anchor(300, 100, 120)] } }, { reviewMode: 'simpleMarkup' });
    const element = overlay.root.children[0];
    assert.match(element.className, /--simple/);

    overlay.select('rev-f');

    assert.match(element.className, /--simple/);
    assert.match(element.className, /--selected/);
    overlay.select('');
    assert.match(element.className, /--simple/);
    assert.doesNotMatch(element.className, /--selected/);
});

function createModel() {
    return {
        revisions: [
            { id: 'rev-insert', type: 'Insertion', action: 'Pending', range: { blockId: 'p1', startOffset: 0, endOffset: 3 } },
            { id: 'rev-delete', type: 'Deletion', action: 'Pending', range: { blockId: 'p1', startOffset: 3, endOffset: 6 } },
            { id: 'rev-format', type: 'Formatting', action: 'Pending', range: { blockId: 'p1', startOffset: 6, endOffset: 10 } },
        ],
        body: {
            blocks: [{
                id: 'p1',
                type: 'paragraph',
                content: {
                    runs: [
                        { id: 'insert', type: 'text', text: 'New', marks: [{ type: 'revision', revisionId: 'rev-insert', value: 'Insertion' }] },
                        { id: 'delete', type: 'text', text: 'Old', marks: [{ type: 'revision', revisionId: 'rev-delete', value: 'Deletion' }] },
                        { id: 'format', type: 'text', text: 'Bold', marks: [{ type: 'bold' }, { type: 'revision', revisionId: 'rev-format', value: 'Formatting' }] },
                    ],
                },
            }],
        },
    };
}

function createPlainModel() {
    return {
        revisions: [],
        body: {
            blocks: [
                { id: 'a', type: 'paragraph', content: { runs: [{ id: 'a-run', type: 'text', text: 'Alpha', marks: [] }] } },
                { id: 'b', type: 'paragraph', content: { runs: [{ id: 'b-run', type: 'text', text: 'Beta', marks: [] }] } },
            ],
        },
    };
}

function createRender() {
    return {
        displayList: {
            commands: [
                { type: 'revisionAnchor', revisionId: 'rev-insert', blockId: 'p1', pageIndex: 0, x: 100, y: 100, width: 28, height: 18 },
                { type: 'revisionAnchor', revisionId: 'rev-delete', blockId: 'p1', pageIndex: 0, x: 128, y: 100, width: 24, height: 18 },
                { type: 'revisionAnchor', revisionId: 'rev-format', blockId: 'p1', pageIndex: 0, x: 152, y: 100, width: 36, height: 18 },
            ],
        },
    };
}

function blockText(model, blockId) {
    return model.body.blocks.find(block => block.id === blockId).content.runs.map(run => run.text || '').join('');
}

function hasRevision(run, value) {
    return run.marks.some(mark => mark.type === 'revision' && mark.value === value);
}

function createFakeDocument() {
    return {
        createElement(tagName) {
            return new FakeElement(String(tagName).toUpperCase());
        },
    };
}

class FakeElement {
    constructor(tagName) {
        this.tagName = tagName;
        this.children = [];
        this.attributes = new Map();
        this.style = {};
        this.parentNode = null;
        this.className = '';
        this.type = '';
    }

    get firstChild() {
        return this.children[0] || null;
    }

    get nextSibling() {
        if (!this.parentNode) return null;
        const siblings = this.parentNode.children;
        const index = siblings.indexOf(this);
        return index >= 0 ? (siblings[index + 1] || null) : null;
    }

    appendChild(child) {
        if (child.parentNode) child.parentNode.removeChild(child);
        child.parentNode = this;
        this.children.push(child);
        return child;
    }

    insertBefore(child, reference) {
        if (child.parentNode) child.parentNode.removeChild(child);
        child.parentNode = this;
        const index = reference ? this.children.indexOf(reference) : -1;
        if (index >= 0) this.children.splice(index, 0, child);
        else this.children.push(child);
        return child;
    }

    removeChild(child) {
        const index = this.children.indexOf(child);
        if (index >= 0) this.children.splice(index, 1);
        child.parentNode = null;
        return child;
    }

    replaceChildren(...children) {
        for (const child of [...this.children]) {
            this.removeChild(child);
        }
        for (const child of children) {
            this.appendChild(child);
        }
    }

    setAttribute(name, value) {
        this.attributes.set(String(name), String(value));
    }

    getAttribute(name) {
        return this.attributes.get(String(name)) ?? null;
    }
}
