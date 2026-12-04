export const REVIEW_DISPLAY_MODES = Object.freeze({
    allMarkup: 'allMarkup',
    simpleMarkup: 'simpleMarkup',
    noMarkup: 'noMarkup',
    original: 'original',
});

export function normalizeReviewDisplayMode(value) {
    const normalized = String(value || '').replace(/[\s_-]/g, '').toLowerCase();
    if (normalized === 'nomarkup' || normalized === 'final') {
        return REVIEW_DISPLAY_MODES.noMarkup;
    }

    if (normalized === 'original') {
        return REVIEW_DISPLAY_MODES.original;
    }

    if (normalized === 'simplemarkup' || normalized === 'simple') {
        return REVIEW_DISPLAY_MODES.simpleMarkup;
    }

    return REVIEW_DISPLAY_MODES.allMarkup;
}

export function createCanvasRevisionOverlay(options = {}) {
    const doc = options.document || globalThis.document;
    if (!doc || typeof doc.createElement !== 'function') {
        throw new Error('Canvas revision overlay requires a DOM-like document.');
    }

    const root = doc.createElement('div');
    root.className = 'tm-document-canvas-revision-overlay';
    root.setAttribute('data-testid', 'document-canvas-revision-overlay');
    root.setAttribute('aria-hidden', 'true');
    Object.assign(root.style, {
        position: 'absolute',
        inset: '0',
        pointerEvents: 'none',
        zIndex: '33',
    });

    let reviewMode = REVIEW_DISPLAY_MODES.allMarkup;
    let selectedRevisionId = '';
    let markers = [];
    let canvasStack = null;

    function mount(stack) {
        canvasStack = stack || null;
        const parent = canvasStack?.root || stack;
        if (parent?.appendChild && root.parentNode !== parent) {
            parent.appendChild(root);
        }

        return api;
    }

    function update(model, render, options = {}) {
        reviewMode = normalizeReviewDisplayMode(options.reviewMode || reviewMode);
        selectedRevisionId = String(options.selectedRevisionId || selectedRevisionId || '');
        markers = buildRevisionMarkers(model, render, { reviewMode, selectedRevisionId })
            .map(marker => withPagePlacement(marker, canvasStack));
        reconcileRevisionElements(doc, root, markers);
        root.setAttribute('data-canvas-revision-marker-count', String(markers.length));
        root.setAttribute('data-canvas-revision-count', String(revisionCountOf(markers)));
        root.setAttribute('data-canvas-review-display-mode', reviewMode);
        root.setAttribute('data-canvas-revision-selected-id', selectedRevisionId);
        return snapshot();
    }

    function select(revisionId) {
        selectedRevisionId = String(revisionId || '');
        for (const child of Array.from(root.children || [])) {
            const active = child.getAttribute?.('data-revision-id') === selectedRevisionId;
            const type = child.getAttribute?.('data-canvas-revision-type') || 'insertion';
            child.className = classNameForRevision(type, active, child.getAttribute?.('data-canvas-revision-simple') === 'true');
            child.setAttribute?.('data-canvas-revision-selected', String(active));
        }

        root.setAttribute('data-canvas-revision-selected-id', selectedRevisionId);
        return markerForRevision(selectedRevisionId);
    }

    function markerForRevision(revisionId) {
        const id = String(revisionId || '');
        return markers.find(marker => marker.revisionId === id) || null;
    }

    function destroy() {
        if (root.parentNode) {
            root.parentNode.removeChild(root);
        }

        markers = [];
        canvasStack = null;
    }

    function snapshot() {
        return {
            markerCount: markers.length,
            // A revision that wraps is ONE revision and several markers: the count of distinct ids is what a reader (and a test) means by "how many revisions".
            revisionCount: revisionCountOf(markers),
            reviewMode,
            selectedRevisionId,
            markers: markers.map(marker => ({ ...marker })),
        };
    }

    const api = {
        root,
        mount,
        update,
        select,
        markerForRevision,
        snapshot,
        destroy,
    };

    return api;
}

export function buildRevisionMarkers(model, render, options = {}) {
    const reviewMode = normalizeReviewDisplayMode(options.reviewMode);
    if (reviewMode === REVIEW_DISPLAY_MODES.noMarkup) {
        return [];
    }

    const selectedRevisionId = String(options.selectedRevisionId || '');
    const revisions = revisionsOf(model)
        .filter(revision => revision.action === 'pending');
    const commands = commandsOf(render);
    const markers = [];
    const used = new Set();

    // One revision is ONE OR MORE rectangles: a changed range that wraps onto the next line (or runs on to the next page) is a revisionAnchor
    // per text run, and every line of it is underlined - never only the first one. Runs that touch on the same line are one rectangle, so the
    // underline of "bold" + "er" is a single stroke that starts where the first run starts and ends where the last one ends.
    const anchorsByRevision = new Map();
    for (const command of commands.filter(command => command.type === 'revisionAnchor')) {
        const revisionId = String(command.revisionId || '');
        if (!revisionId) {
            continue;
        }

        if (!anchorsByRevision.has(revisionId)) {
            anchorsByRevision.set(revisionId, []);
        }

        anchorsByRevision.get(revisionId).push(command);
    }

    for (const [revisionId, anchors] of anchorsByRevision) {
        const revision = revisions.find(item => item.id === revisionId) || null;
        // A marker must only ever represent a PENDING revision. A revisionAnchor command can still linger for a
        // revision that was just accepted/rejected (e.g. accept-all / reject-all) until the next relayout —
        // rendering a marker for it would leave a stale marker that never clears (Phase17 reject-all bug).
        if (!revision) {
            continue;
        }

        if (reviewMode === REVIEW_DISPLAY_MODES.original && revision.type === 'insertion') {
            continue;
        }

        used.add(revisionId);
        for (const segment of mergeLineSegments(anchors.map(anchor => ({
            pageIndex: Number(anchor.pageIndex || 0) || 0,
            blockId: String(anchor.blockId || revision?.range?.blockId || ''),
            lineIndex: Number.isInteger(anchor.lineIndex) ? anchor.lineIndex : null,
            rect: rectFromCommand(anchor),
        })))) {
            markers.push(createRevisionMarker({
                id: `${revisionId}-${markers.length}`,
                revisionId,
                blockId: segment.blockId,
                pageIndex: segment.pageIndex,
                lineIndex: segment.lineIndex ?? null,
                rect: segment.rect,
                type: revision?.type || revisionTypeFromCommand(anchors[0]),
                selected: revisionId === selectedRevisionId,
                simple: reviewMode === REVIEW_DISPLAY_MODES.simpleMarkup,
                source: 'inline-mark',
            }));
        }
    }

    for (const revision of revisions) {
        if (used.has(revision.id)) {
            continue;
        }

        if (reviewMode === REVIEW_DISPLAY_MODES.original && revision.type === 'insertion') {
            continue;
        }

        const segments = rectsForRevisionRange(revision, commands);
        for (const range of segments) {
            markers.push(createRevisionMarker({
                id: `${revision.id}-${markers.length}`,
                revisionId: revision.id,
                blockId: revision.range.blockId,
                pageIndex: range.pageIndex,
                rect: range.rect,
                type: revision.type,
                selected: revision.id === selectedRevisionId,
                simple: reviewMode === REVIEW_DISPLAY_MODES.simpleMarkup,
                source: 'revision-range',
            }));
        }
    }

    const order = new Map(revisions.map((revision, index) => [revision.id, index]));
    return markers.sort((left, right) =>
        (order.get(left.revisionId) ?? 0) - (order.get(right.revisionId) ?? 0)
        || left.revisionId.localeCompare(right.revisionId));
}

export function applyReviewDecision(model, revisionId, action) {
    const normalizedAction = String(action || '').toLowerCase() === 'rejected' ? 'rejected' : 'accepted';
    const working = clone(model || {});
    const revisions = revisionsOf(working);
    const revision = revisions.find(item => item.id === String(revisionId || ''));
    if (!revision || revision.action !== 'pending') {
        return { changed: false, model: working, revision: null };
    }

    if ((revision.type === 'insertion' && normalizedAction === 'rejected')
        || (revision.type === 'deletion' && normalizedAction === 'accepted')) {
        removeRevisionContent(working, revision.id);
    } else {
        removeRevisionMarks(working, revision.id);
    }

    const stored = rawRevisions(working).find(item => String(item?.id || item?.Id || '') === revision.id);
    if (stored) {
        if ('Action' in stored) {
            stored.Action = titleCase(normalizedAction);
        } else {
            stored.action = normalizedAction;
        }
    }

    working.version = Math.max(0, Number(working.version || working.Version || 0) || 0) + 1;
    return { changed: true, model: working, revision: { ...revision, action: normalizedAction } };
}

export function applyReviewDecisionAll(model, action, filter = {}) {
    let working = clone(model || {});
    const targetIds = revisionsOf(working)
        .filter(revision => revision.action === 'pending')
        .filter(revision => matchesFilter(revision, filter))
        .map(revision => revision.id);
    let changed = false;
    for (const revisionId of targetIds) {
        const result = applyReviewDecision(working, revisionId, action);
        working = result.model;
        changed = changed || result.changed;
    }

    return { changed, model: working, revisionIds: targetIds };
}

function revisionCountOf(markers) {
    return new Set(markers.map(marker => marker.revisionId)).size;
}

function reconcileRevisionElements(doc, root, markers) {
    // An element is keyed by its revision AND the ordinal of its segment, so a revision that wraps onto a second line keeps both elements
    // (and their identity across relayouts) instead of collapsing to the first one.
    const existing = new Map();
    for (const child of Array.from(root.children || [])) {
        const id = child.getAttribute?.('data-revision-id');
        if (id) existing.set(`${id}#${child.getAttribute?.('data-revision-segment') || '0'}`, child);
    }

    const next = [];
    const seen = new Set();
    const ordinals = new Map();
    for (const marker of markers) {
        const ordinal = ordinals.get(marker.revisionId) || 0;
        ordinals.set(marker.revisionId, ordinal + 1);
        const key = `${marker.revisionId}#${ordinal}`;
        seen.add(key);
        let element = existing.get(key);
        if (!element) {
            element = createRevisionElement(doc, { ...marker, segment: ordinal });
        } else {
            applyRevisionElement(element, { ...marker, segment: ordinal });
        }
        next.push(element);
    }

    for (const [key, element] of existing) {
        if (!seen.has(key) && element.parentNode === root) {
            root.removeChild(element);
        }
    }

    let reference = root.firstChild || null;
    for (const element of next) {
        if (element === reference) {
            reference = element.nextSibling || null;
            continue;
        }
        if (typeof root.insertBefore === 'function') {
            root.insertBefore(element, reference);
        } else if (element.parentNode !== root) {
            root.appendChild(element);
        }
    }
}

function createRevisionElement(doc, marker) {
    const element = doc.createElement('button');
    element.type = 'button';
    // The root is aria-hidden and the keyboard path to a revision is the panel / the review commands: a focusable button here would be a hidden tab stop.
    element.setAttribute('tabindex', '-1');
    applyRevisionElement(element, marker);
    return element;
}

function applyRevisionElement(element, marker) {
    element.className = classNameForRevision(marker.type, marker.selected, marker.simple);
    element.setAttribute('data-testid', 'document-canvas-revision-marker');
    element.setAttribute('data-revision-id', marker.revisionId);
    element.setAttribute('data-revision-segment', String(marker.segment || 0));
    element.setAttribute('data-block-id', marker.blockId);
    element.setAttribute('data-page-index', String(marker.pageIndex));
    element.setAttribute('data-canvas-revision-type', marker.type);
    element.setAttribute('data-canvas-revision-selected', String(marker.selected));
    element.setAttribute('data-canvas-revision-simple', String(marker.simple === true));
    Object.assign(element.style, {
        position: 'absolute',
        left: `${marker.rect.x * marker.scale + marker.pageOffsetX}px`,
        top: `${marker.rect.y * marker.scale + marker.pageOffsetY}px`,
        width: `${marker.rect.width * marker.scale}px`,
        height: `${marker.rect.height * marker.scale}px`,
        pointerEvents: 'auto',
    });
}

function withPagePlacement(marker, canvasStack) {
    // Prefer the canvas-stack's shared placement snapshot — see comment-overlay.mjs: per-marker
    // offsetLeft/offsetTop reads force reflows on the per-keystroke render path.
    const placement = canvasStack?.getPagePlacements?.()?.get?.(String(marker.pageIndex));
    if (placement) {
        return {
            ...marker,
            pageOffsetX: placement.offsetX,
            pageOffsetY: placement.offsetY,
            scale: placement.scale,
        };
    }

    const page = canvasStack?.pages?.get?.(String(marker.pageIndex));
    const pageElement = page?.pageElement || null;
    const scale = Math.max(0.01, Number(pageElement?.getAttribute?.('data-canvas-page-zoom-scale') || 1) || 1);
    return {
        ...marker,
        pageOffsetX: Number(pageElement?.offsetLeft || 0) || 0,
        pageOffsetY: Number(pageElement?.offsetTop || 0) || 0,
        scale,
    };
}

function classNameForRevision(type, selected = false, simple = false) {
    const normalized = String(type || 'insertion').toLowerCase();
    return [
        'tm-document-canvas-revision-overlay__marker',
        `tm-document-canvas-revision-overlay__marker--${normalized}`,
        selected ? 'tm-document-canvas-revision-overlay__marker--selected' : '',
        simple ? 'tm-document-canvas-revision-overlay__marker--simple' : '',
    ].filter(Boolean).join(' ');
}

function revisionsOf(model) {
    return rawRevisions(model).map(revision => ({
        raw: revision,
        id: String(revision?.id || revision?.Id || ''),
        type: normalizeRevisionType(revision?.type || revision?.Type),
        action: normalizeRevisionAction(revision?.action || revision?.Action),
        authorId: String(revision?.author?.id || revision?.Author?.Id || ''),
        range: normalizeRange(revision?.range || revision?.Range),
    })).filter(revision => revision.id);
}

function rawRevisions(model) {
    return Array.isArray(model?.revisions) ? model.revisions : Array.isArray(model?.Revisions) ? model.Revisions : [];
}

function normalizeRange(range = {}) {
    return {
        blockId: String(range.blockId || range.BlockId || ''),
        startOffset: nullableNumber(range.startOffset ?? range.StartOffset) ?? 0,
        endOffset: nullableNumber(range.endOffset ?? range.EndOffset) ?? nullableNumber(range.startOffset ?? range.StartOffset) ?? 0,
    };
}

export function normalizeRevisionType(value) {
    const normalized = String(value || 'insertion').toLowerCase();
    if (normalized === 'deletion' || normalized === '1') {
        return 'deletion';
    }

    if (normalized === 'formatting' || normalized === '2') {
        return 'formatting';
    }

    return 'insertion';
}

function normalizeRevisionAction(value) {
    const normalized = String(value || 'pending').toLowerCase();
    if (normalized === 'accepted' || normalized === '1') {
        return 'accepted';
    }

    if (normalized === 'rejected' || normalized === '2') {
        return 'rejected';
    }

    return 'pending';
}

function rectsForRevisionRange(revision, commands) {
    const blockId = String(revision.range.blockId || '');
    if (!blockId) {
        return [];
    }

    const start = revision.range.startOffset;
    const end = Math.max(start + 1, revision.range.endOffset || start + 1);
    const textCommands = commands.filter(command =>
        (command.type === 'textRun' || command.type === 'field' || command.type === 'formControl')
        && String(command.blockId || '') === blockId
        && Number(command.end ?? 0) > start
        && Number(command.start ?? 0) < end);
    if (textCommands.length === 0) {
        const paragraph = commands.find(command => command.type === 'paragraphBox' && String(command.blockId || '') === blockId);
        return paragraph ? [{ pageIndex: Number(paragraph.pageIndex || 0) || 0, blockId, rect: rectFromCommand(paragraph) }] : [];
    }

    // The part of each run that lies inside [start, end): a run that straddles the range edge is cut at the edge (the changed characters, not the whole run).
    return mergeLineSegments(textCommands.map(command => ({
        pageIndex: Number(command.pageIndex || 0) || 0,
        blockId,
        lineIndex: Number.isInteger(command.lineIndex) ? command.lineIndex : null,
        rect: clipRectToRange(command, start, end),
    })));
}

function clipRectToRange(command, start, end) {
    const rect = rectFromCommand(command);
    const from = Number(command.start ?? 0);
    const to = Number(command.end ?? from);
    const length = to - from;
    if (!(length > 0) || (start <= from && end >= to) || command.type !== 'textRun') {
        return rect;
    }

    const first = Math.max(from, start);
    const last = Math.min(to, end);
    const x = rect.x + (rect.width * (first - from)) / length;
    const right = rect.x + (rect.width * (last - from)) / length;
    return { x, y: rect.y, width: Math.max(2, right - x), height: rect.height };
}

// Rectangles of one revision -> one per line. Two rectangles are on the same line when the display list says so (the same block and `lineIndex`: runs of
// different font sizes on one baseline have different tops) or, without that, when they are on the same page with tops within a pixel. Those of one line whose horizontal
// spans touch are one stroke. The input order does not matter: the rectangles are sorted by page, line and x first, so the merge is one pass.
const LINE_TOLERANCE = 1;
const TOUCH_TOLERANCE = 1.5;

export function mergeLineSegments(segments) {
    const lines = [];
    const byKey = new Map();
    const loose = [];
    for (const segment of segments) {
        if (Number.isInteger(segment.lineIndex)) {
            const key = `${segment.pageIndex}|${segment.blockId}|${segment.lineIndex}`;
            if (!byKey.has(key)) {
                byKey.set(key, []);
            }

            byKey.get(key).push(segment);
        } else {
            loose.push(segment);
        }
    }

    for (const group of byKey.values()) {
        lines.push(...mergeRun(group));
    }

    // No line identity: cluster by page and top (sorted, so a cluster is a contiguous stretch), then merge each cluster.
    loose.sort((left, right) => left.pageIndex - right.pageIndex || left.rect.y - right.rect.y || left.rect.x - right.rect.x);
    let cluster = [];
    for (const segment of loose) {
        const first = cluster[0];
        if (first && (first.pageIndex !== segment.pageIndex || segment.rect.y - first.rect.y > LINE_TOLERANCE)) {
            lines.push(...mergeRun(cluster));
            cluster = [];
        }

        cluster.push(segment);
    }

    if (cluster.length > 0) {
        lines.push(...mergeRun(cluster));
    }

    return lines.sort((left, right) => left.pageIndex - right.pageIndex || left.rect.y - right.rect.y || left.rect.x - right.rect.x);
}

// One line's segments, left to right: a segment that touches the stroke so far extends it, any other starts a new stroke.
function mergeRun(group) {
    const ordered = [...group].sort((left, right) => left.rect.x - right.rect.x);
    const strokes = [];
    for (const segment of ordered) {
        const last = strokes[strokes.length - 1];
        if (last && segment.rect.x <= last.rect.x + last.rect.width + TOUCH_TOLERANCE) {
            const top = Math.min(last.rect.y, segment.rect.y);
            const bottom = Math.max(last.rect.y + last.rect.height, segment.rect.y + segment.rect.height);
            const right = Math.max(last.rect.x + last.rect.width, segment.rect.x + segment.rect.width);
            last.rect = { x: last.rect.x, y: top, width: right - last.rect.x, height: Math.max(last.rect.height, bottom - top) };
            continue;
        }

        strokes.push({ ...segment, rect: { ...segment.rect } });
    }

    return strokes;
}

function commandsOf(render) {
    return Array.isArray(render?.displayList?.commands)
        ? render.displayList.commands
        : Array.isArray(render?.commands)
            ? render.commands
            : [];
}

function rectFromCommand(command) {
    return {
        x: Number(command.x || 0) || 0,
        y: Number(command.y || 0) || 0,
        width: Math.max(2, Number(command.width || 0) || 2),
        height: Math.max(12, Number(command.height || 0) || 12),
    };
}

function createRevisionMarker(marker) {
    return {
        ...marker,
        rect: {
            x: marker.rect.x,
            y: marker.rect.y,
            // The width is the changed range itself: a floor above the run would underline the neighbouring character.
            width: marker.simple ? 4 : Math.max(2, marker.rect.width),
            height: Math.max(14, marker.rect.height),
        },
    };
}

function revisionTypeFromCommand(command) {
    return normalizeRevisionType(command.revisionType || command.type);
}

function removeRevisionContent(model, revisionId) {
    for (const block of blocksOf(model)) {
        const runs = Array.isArray(block?.content?.runs) ? block.content.runs : [];
        block.content.runs = runs.filter(run => !hasRevisionMark(run, revisionId));
        if (block.content.runs.length === 0) {
            block.content.runs.push({ id: stableId('empty'), type: 'text', text: '', marks: [] });
        }
    }
}

function removeRevisionMarks(model, revisionId) {
    for (const block of blocksOf(model)) {
        for (const run of Array.isArray(block?.content?.runs) ? block.content.runs : []) {
            if (Array.isArray(run.marks)) {
                run.marks = run.marks.filter(mark => !(normalizeMarkType(mark?.type) === 'revision' && String(mark?.revisionId || '') === revisionId));
            }
        }
    }
}

function hasRevisionMark(run, revisionId) {
    return Array.isArray(run?.marks) && run.marks.some(mark =>
        normalizeMarkType(mark?.type) === 'revision' && String(mark?.revisionId || '') === revisionId);
}

function blocksOf(model) {
    return Array.isArray(model?.body?.blocks) ? model.body.blocks : [];
}

function matchesFilter(revision, filter = {}) {
    const authorId = String(filter.authorId || filter.AuthorId || '');
    const type = filter.type ?? filter.Type;
    if (authorId && revision.authorId !== authorId) {
        return false;
    }

    return type == null || normalizeRevisionType(type) === revision.type;
}

function normalizeMarkType(type) {
    return String(type || '').replace(/[\s_-]/g, '').toLowerCase();
}

function nullableNumber(value) {
    return value == null || Number.isNaN(Number(value)) ? null : Number(value);
}

function titleCase(value) {
    return value.charAt(0).toUpperCase() + value.slice(1);
}

function stableId(prefix) {
    return `${prefix}-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`;
}

function clone(value) {
    if (typeof structuredClone === 'function') {
        return structuredClone(value);
    }

    return JSON.parse(JSON.stringify(value ?? null));
}
