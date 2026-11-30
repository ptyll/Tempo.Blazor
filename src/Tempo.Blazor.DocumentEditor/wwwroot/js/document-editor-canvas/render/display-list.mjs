import { layoutCanvasDocument } from '../layout/pagination.mjs';
import { normalizeMarkType } from '../layout/canvas-text-style.mjs';
import { buildPageFrameCommands } from './page-frame.mjs';
import { CANVAS_RENDER_LAYERS, layerForDisplayCommand } from './layers.mjs';
import { imageDisplayCommands } from '../objects/image-render.mjs';
import { buildHeaderFooterLayout, createHeaderFooterSignature } from '../layout/header-footer-layout.mjs';
import { buildNotesLayout } from '../layout/notes-layout.mjs';
import { normalizeMathRun, mathToAccessibleText } from '../math/math-model.mjs';
import { layoutMathRun } from '../math/math-layout.mjs';
import { contentControlDisplayText, normalizeContentControl, validateContentControl } from '../controls/sdt-model.mjs';
import { buildContentControlRenderState, normalizeContentControlRenderMode } from '../controls/sdt-render.mjs';
import { resolveSigningRoleColor } from '../controls/signing-field-model.mjs';
import { hashJson } from './signature-hash.mjs';
import { normalizeReflowOptions } from '../layout/reflow.mjs';

// Phase 24 (plan 146c7e1b, decision DE-DISPLAY-LIST-INCREMENTAL): the display list is assembled and CACHED PER PAGE.
//
// A keystroke used to copy every command of the document (`withSequence`), re-sort them all and walk them again for the summary
// counters, although the layout cache (Phase 3) and the per-fragment command cache (Phase 4) already made the layout and the paragraph
// commands O(changed blocks). Now every page owns its command array:
//   - `sequence` is PAGE-LOCAL (0, 1, 2 ... in paint order within the page). It was only ever consumed as the sort key inside one page
//     (the global sort is page-first), so the order is unchanged but a page no longer depends on how many commands the pages before it hold;
//   - a page is described by a list of TOKENS - the frame, each body fragment entry (compared by identity, then by a lazy value signature),
//     the list labels / line numbers / notes / header-footer of the page (value signatures) - and a page whose tokens did not change is
//     reused as is: no command is copied, sorted or counted for it;
//   - the cache context (theme, content-control render mode, signing roles, debug overlay, metrics service) invalidates every page at once.
// Without `options.pageCache` the same code runs against a throwaway cache, so the output is identical either way.
let uniqueTokenCounter = 0;
const metricsIdentities = new WeakMap();

export function createDisplayListPageCache() {
    return { context: null, pages: new Map() };
}

// The commands of ONE page, in paint order. A display list built by buildDisplayList carries them as a per-page index (no scan of the
// whole document); any other shape of display list falls back to a filter, so callers can use this on every list.
export function commandsForPage(displayList, pageIndex) {
    const index = Number(pageIndex) || 0;
    const byPage = displayList?.pageCommands;
    if (byPage instanceof Map) {
        return byPage.get(index) || [];
    }

    return (Array.isArray(displayList?.commands) ? displayList.commands : []).filter(command => (Number(command?.pageIndex) || 0) === index);
}

export function buildDisplayList(model, layout, options = {}) {
    const documentModel = model || {};
    // Phase 31 (DE-PHONE-READING-REFLOW): the screen of a phone lays the model out at the column width; headers, footers, footnotes and the page
    // guides are not drawn on the galley. A display list built WITHOUT it is the paged one (print, export, thumbnails).
    const reflow = normalizeReflowOptions(options.reflow);
    const hideGuides = options.hidePageGuides === true;
    const textLayout = layoutCanvasDocument(documentModel, {
        reflow,
        pageSettings: layout?.pageSettings,
        fontMetrics: options.fontMetrics,
        fontMetricsOptions: options.fontMetricsOptions,
        layoutCache: options.layoutCache,
        // Perf plan N11.2: progressive first layout — an optional page/time budget plus the resume
        // token from the previous partial pass. The display list is rebuilt per chunk over ALL pages
        // laid out so far (the command cache keeps unchanged fragments cheap).
        budget: options.layoutBudget || undefined,
        resume: options.layoutResume || undefined,
    });
    const pages = textLayout.pages.length > 0 ? textLayout.pages : (Array.isArray(layout?.pages) ? layout.pages : []);
    const signingRoles = Array.isArray(options.signingRoles) ? options.signingRoles : [];
    const contentControlRenderMode = normalizeContentControlRenderMode(options.contentControlRenderMode);
    // Without a supplied cache nothing could ever be reused: no context, no tokens, every page is assembled straight away.
    const useCache = !!options.pageCache && options.pageCache.pages instanceof Map;
    const pageCache = useCache ? options.pageCache : createDisplayListPageCache();
    if (useCache) {
        const context = displayCacheContext(options, contentControlRenderMode, signingRoles, reflow, hideGuides);
        if (pageCache.context !== context) {
            pageCache.pages.clear();
            pageCache.context = context;
        }
    }

    // Body: one entry per layout fragment, bucketed by the page of each COMMAND (a table spans pages).
    const commandCacheStats = { hits: 0, misses: 0 };
    const bodyByPage = new Map();
    const commandCache = options.commandCache instanceof WeakMap ? options.commandCache : new WeakMap();
    let bodyIndex = 0;
    for (const block of textLayout.blocks || []) {
        const entry = bodyBlockEntry(block, bodyIndex++, textLayout, options, contentControlRenderMode, commandCache, commandCacheStats);
        for (const pageIndex of entry.byPage.keys()) {
            pushTo(bodyByPage, pageIndex, entry);
        }
    }

    const labelsByPage = groupByPage(buildListLabelCommands(textLayout));
    const lineNumbersByPage = groupByPage(buildLineNumberCommands(textLayout));
    const notes = !reflow && Array.isArray(documentModel.notes) && documentModel.notes.length > 0
        ? buildNotesLayout(documentModel, textLayout, { fontMetrics: options.fontMetrics })
        : { regions: [], commands: [] };
    const notesByPage = groupByPage(notes.commands);

    // Header/footer only exist for pages of the text layout (never for a fallback `layout.pages` list).
    const headerFooterPages = new Map();
    for (const page of textLayout.pages) {
        headerFooterPages.set(Number(page.index) || 0, page);
    }
    const headerFooterSignature = useCache && !reflow && headerFooterPages.size > 0
        ? createHeaderFooterSignature(documentModel, Math.max(1, textLayout.pages.length))
        : null;
    const frameContext = useCache ? safeToken('B', [documentModel.pageBackground || documentModel.PageBackground || null, reflow ? reflow.signature : '']) : '';
    const totalPages = Math.max(1, textLayout.pages.length);

    const pageByIndex = new Map();
    for (const page of pages) {
        pageByIndex.set(Number(page.index) || 0, page);
    }

    const pageIndexes = new Set(pageByIndex.keys());
    for (const source of [bodyByPage, labelsByPage, lineNumbersByPage, notesByPage]) {
        for (const pageIndex of source.keys()) {
            pageIndexes.add(pageIndex);
        }
    }
    const orderedPageIndexes = Array.from(pageIndexes).sort((left, right) => left - right);

    const stats = { hits: 0, misses: 0, rebuiltPages: [] };
    const commands = [];
    const pageCommands = new Map();
    const headerFooterRegions = [];
    let textRunCount = 0;
    let mathEquationCount = 0;
    let contentControlCount = 0;
    let diagnosticCount = 0;

    for (const pageIndex of orderedPageIndexes) {
        const page = pageByIndex.get(pageIndex) || null;
        const headerFooterPage = headerFooterPages.get(pageIndex) || null;
        let tokens = null;
        if (useCache) {
            tokens = [];
            if (page) {
                tokens.push(safeToken('F', [page, frameContext]));
            }

            for (const entry of bodyByPage.get(pageIndex) || []) {
                tokens.push(entry);
            }

            if (labelsByPage.has(pageIndex)) {
                tokens.push(safeToken('L', labelsByPage.get(pageIndex)));
            }

            if (lineNumbersByPage.has(pageIndex)) {
                tokens.push(safeToken('N', lineNumbersByPage.get(pageIndex)));
            }

            if (headerFooterSignature && headerFooterPage) {
                tokens.push(`H:${headerFooterSignature(headerFooterPage)}`);
            }

            if (notesByPage.has(pageIndex)) {
                tokens.push(safeToken('O', notesByPage.get(pageIndex)));
            }

            if (options.debug === true && page) {
                tokens.push('D');
            }
        }

        let built = useCache ? pageCache.pages.get(pageIndex) : null;
        if (built && pageTokensEqual(built.tokens, tokens)) {
            built.tokens = tokens;
            stats.hits += 1;
        } else {
            built = assemblePage({
                pageIndex,
                page,
                headerFooterPage,
                tokens,
                bodyEntries: bodyByPage.get(pageIndex) || [],
                labels: labelsByPage.get(pageIndex) || [],
                lineNumbers: lineNumbersByPage.get(pageIndex) || [],
                notes: notesByPage.get(pageIndex) || [],
                documentModel,
                textLayout,
                totalPages,
                options,
                signingRoles,
                reflow,
                hideGuides,
            });
            if (useCache) {
                pageCache.pages.set(pageIndex, built);
            }
            stats.misses += 1;
            stats.rebuiltPages.push(pageIndex);
        }

        for (const command of built.commands) {
            commands.push(command);
        }

        pageCommands.set(pageIndex, built.commands);
        for (const region of built.headerFooterRegions) {
            headerFooterRegions.push(region);
        }

        textRunCount += built.counts.textRun;
        mathEquationCount += built.counts.mathEquation;
        contentControlCount += built.counts.contentControl;
        diagnosticCount += built.counts.diagnostic;
    }

    // Drop pages the document no longer has. A partial (progressive) pass has not seen the tail yet, so it prunes nothing.
    if (useCache && textLayout.layoutComplete !== false) {
        for (const key of Array.from(pageCache.pages.keys())) {
            if (!pageIndexes.has(key)) {
                pageCache.pages.delete(key);
            }
        }
    }

    return {
        schemaVersion: 1,
        layout: textLayout,
        pages,
        commands,
        pageCommands,
        pageCount: pages.length,
        textRunCount,
        mathEquationCount,
        contentControlCount,
        diagnosticCount,
        textRects: textLayout.textRects,
        lineNumbers: textLayout.lineNumbers,
        headerFooterRegions,
        noteRegions: notes.regions,
        measurementStats: textLayout.measurementStats,
        layoutCacheStats: textLayout.cacheStats || null,
        commandCacheStats,
        pageCacheStats: stats,
        // Perf plan N11.2: progressive layout state for the canvas stack / engine continuation loop.
        layoutComplete: textLayout.layoutComplete !== false,
        layoutResume: textLayout.resume || null,
        layoutProgress: textLayout.progress || null,
    };
}

// One page's commands in paint order: frame, body fragments, list labels, line numbers, header/footer, notes, diagnostic overlay.
// `sequence` is page-local. Every command is COPIED (the fragment entries are shared with the block cache, which hands the same objects to
// later builds), so the copy owns its sequence and the signing-field role colour.
function assemblePage(input) {
    const { pageIndex, page, headerFooterPage, options } = input;
    const out = [];
    const add = command => {
        out.push(withSequence(command, out.length));
    };

    if (page) {
        for (const command of buildPageFrameCommands(page, options.theme || {}, input.documentModel, { reflow: input.reflow, hideGuides: input.hideGuides })) {
            add(command);
        }
    }

    for (const entry of input.bodyEntries) {
        for (const command of entry.byPage.get(pageIndex) || []) {
            add(command);
        }
    }

    for (const command of input.labels) {
        add(command);
    }

    for (const command of input.lineNumbers) {
        add(command);
    }

    let headerFooterRegions = [];
    if (!input.reflow && headerFooterPage && Array.isArray(input.documentModel.headersFooters) && input.documentModel.headersFooters.length > 0) {
        const headerFooter = buildHeaderFooterLayout(input.documentModel, { pages: [headerFooterPage] }, {
            fontMetrics: options.fontMetrics,
            totalPages: input.totalPages,
        });
        headerFooterRegions = headerFooter.regions;
        for (const command of headerFooter.commands) {
            // The empty region outlines are guides too (the header / footer TEXT stays).
            if (input.hideGuides === true && command.type === 'headerFooterFrame') {
                continue;
            }

            add(command);
        }
    }

    for (const command of input.notes) {
        add(command);
    }

    if (options.debug === true && page) {
        add({
            id: `page-${page.index || 0}-diagnostic`,
            type: 'diagnosticOverlay',
            layer: CANVAS_RENDER_LAYERS.diagnostics,
            pageIndex: Number(page.index) || 0,
            x: page.body.x,
            y: page.body.y,
            width: page.body.width,
            height: page.body.height,
            stroke: '#0ea5e9',
            lineWidth: 1,
            dash: [3, 3],
        });
    }

    // Perf plan N6.4: one pass computes the summary counters AND resolves signing-field role colours
    // (body + header/footer). Colour resolution intentionally runs even with no configured roles: the
    // hash-palette fallback colours fields per submitter, which the signing E2E relies on.
    const counts = { textRun: 0, mathEquation: 0, contentControl: 0, diagnostic: 0 };
    for (const command of out) {
        if (command.type === 'signingField') {
            command.roleColor = resolveSigningRoleColor(command.submitterUuid, input.signingRoles, command.fieldUuid);
        } else if (command.type === 'textRun') {
            counts.textRun += 1;
        } else if (command.type === 'mathEquation') {
            counts.mathEquation += 1;
        } else if (command.type === 'formControl') {
            counts.contentControl += 1;
        }

        if (command.layer === CANVAS_RENDER_LAYERS.diagnostics) {
            counts.diagnostic += 1;
        }
    }

    return { tokens: input.tokens, commands: out, headerFooterRegions, counts };
}

// A page is reusable when every token is equal: strings by value; a body entry by identity (the layout cache returns the SAME fragment for an
// unchanged block) or, when the fragment was re-laid-out, by the value signature of its commands (computed lazily, memoized on the entry).
function pageTokensEqual(left, right) {
    if (left.length !== right.length) {
        return false;
    }

    for (let index = 0; index < left.length; index += 1) {
        const a = left[index];
        const b = right[index];
        if (a === b) {
            continue;
        }

        if (typeof a === 'object' && typeof b === 'object' && a !== null && b !== null) {
            const signature = entrySignature(a);
            if (signature !== null && signature === entrySignature(b)) {
                continue;
            }
        }

        return false;
    }

    return true;
}

function entrySignature(entry) {
    if (entry.signature === undefined) {
        entry.signature = hashJson(entry.commands);
    }

    return entry.signature;
}

// Everything that changes every page at once. A value that cannot be serialized disables the reuse (a unique context per build).
function displayCacheContext(options, contentControlRenderMode, signingRoles, reflow = null, hideGuides = false) {
    const metrics = options.fontMetrics;
    let metricsId = 'none';
    if (metrics && (typeof metrics === 'object' || typeof metrics === 'function')) {
        if (!metricsIdentities.has(metrics)) {
            metricsIdentities.set(metrics, ++uniqueTokenCounter);
        }
        metricsId = String(metricsIdentities.get(metrics));
    }

    return safeToken('C', [
        options.theme || null,
        contentControlRenderMode,
        signingRoles,
        options.debug === true,
        metricsId,
        options.fontMetricsOptions || null,
        reflow ? reflow.signature : '',
        hideGuides,
    ]);
}

function pushTo(map, key, value) {
    const list = map.get(key);
    if (list) {
        list.push(value);
    } else {
        map.set(key, [value]);
    }
}

function groupByPage(commands) {
    const byPage = new Map();
    for (const command of commands) {
        pushTo(byPage, Number(command.pageIndex) || 0, command);
    }

    return byPage;
}

function safeToken(prefix, value) {
    const hash = hashJson(value);
    return hash === null ? `${prefix}!${++uniqueTokenCounter}` : `${prefix}:${hash}`;
}

function buildListLabelCommands(textLayout) {
    return (textLayout.listLabels || []).map(label => ({
        id: label.id,
        type: 'listLabel',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(label.pageIndex) || 0,
        blockId: label.blockId || '',
        runId: label.id,
        text: label.text,
        x: label.x,
        y: label.y,
        baseline: label.baseline,
        width: label.width,
        height: label.height,
        style: label.style,
    }));
}

function buildLineNumberCommands(textLayout) {
    return (textLayout.lineNumbers || []).map((lineNumber, index) => ({
        id: lineNumber.id || `line-number-${index}`,
        type: 'lineNumber',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(lineNumber.pageIndex || 0) || 0,
        blockId: lineNumber.blockId || '',
        sectionId: lineNumber.sectionId || '',
        text: lineNumber.text || '',
        x: lineNumber.x,
        y: lineNumber.y,
        baseline: lineNumber.baseline,
        width: lineNumber.width,
        height: lineNumber.height,
        style: lineNumber.style || {},
        columnIndex: Number(lineNumber.columnIndex || 0) || 0,
    }));
}

// The display commands of ONE layout fragment, wrapped as a cache entry with its commands bucketed by page.
// Per-fragment cache (Phase 4): a paragraph/table fragment's commands are a pure function of the fragment object. The layout cache
// (Phase 3) returns the SAME fragment instance for unchanged blocks, so a keystroke re-assembles commands only for the edited block and
// reuses the rest. A standalone image block is NOT cached: its commands also depend on the document's object layouts (connector routes).
function bodyBlockEntry(block, bodyIndex, textLayout, options, contentControlRenderMode, commandCache, stats) {
    if (block.type === 'table') {
        const cachedTable = block.blockId ? reuseParagraphCommands(commandCache, block, 'table') : null;
        if (cachedTable) {
            return cachedTable;
        }

        const entry = createBodyEntry('table', buildTableBlockCommands(block, bodyIndex));
        if (block.blockId) {
            storeParagraphCommands(commandCache, block, 'table', entry);
        }

        return entry;
    }

    if (block.type === 'image') {
        return createBodyEntry('image', imageDisplayCommands(block, 0, {
            ...options,
            objectLayouts: textLayout.objectLayouts || [],
        }));
    }

    const cached = reuseParagraphCommands(commandCache, block, contentControlRenderMode);
    if (cached) {
        stats.hits += 1;
        return cached;
    }

    stats.misses += 1;
    const entry = createBodyEntry(contentControlRenderMode, buildParagraphBlockCommands(block, options, contentControlRenderMode));
    storeParagraphCommands(commandCache, block, contentControlRenderMode, entry);
    return entry;
}

function createBodyEntry(mode, commands) {
    const byPage = new Map();
    for (const command of commands) {
        pushTo(byPage, Number(command.pageIndex) || 0, command);
    }

    return { mode, commands, byPage, signature: undefined };
}

function buildTableBlockCommands(block, bodyIndex) {
    const commands = [];
    commands.push({
        id: `${block.blockId || `block-${bodyIndex}`}-table`,
        type: 'tableBox',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(block.pageIndex) || 0,
        blockId: block.blockId || '',
        x: block.rect.x,
        y: block.rect.y,
        width: block.rect.width,
        height: block.rect.height,
        stroke: '#cbd5e1',
        fill: 'rgba(241, 245, 249, 0.42)',
    });
    for (const cell of block.table?.cells || []) {
        commands.push({
            id: `${cell.tableId || block.blockId || 'table'}-${cell.cellId || `${cell.rowIndex}-${cell.columnIndex}`}-p${Number(cell.pageIndex ?? block.pageIndex) || 0}-cell${cell.isRepeatedHeader ? '-repeat' : ''}`,
            type: 'tableCell',
            layer: CANVAS_RENDER_LAYERS.content,
            pageIndex: Number(cell.pageIndex ?? block.pageIndex) || 0,
            blockId: block.blockId || '',
            tableId: cell.tableId || block.blockId || '',
            cellId: cell.cellId || '',
            rowIndex: Number(cell.rowIndex || 0) || 0,
            columnIndex: Number(cell.columnIndex || 0) || 0,
            x: cell.rect.x,
            y: cell.rect.y,
            width: cell.rect.width,
            height: cell.rect.height,
            stroke: cell.borderColor || '#94a3b8',
            fill: cell.backgroundColor || 'rgba(255, 255, 255, 0.96)',
            lineWidth: cell.isHeader ? 1.25 : 1,
            isRepeatedHeader: cell.isRepeatedHeader === true,
            isTotal: cell.isTotal === true,
            bandedRow: cell.bandedRow === true,
            bandedColumn: cell.bandedColumn === true,
        });
    }

    return commands;
}

function reuseParagraphCommands(cache, block, contentControlRenderMode) {
    if (!cache || !block || typeof block !== 'object') {
        return null;
    }

    const entry = cache.get(block);
    return entry && entry.mode === contentControlRenderMode ? entry : null;
}

function storeParagraphCommands(cache, block, contentControlRenderMode, entry) {
    if (cache && block && typeof block === 'object') {
        cache.set(block, entry);
    }
}

// Builds the display commands for a single paragraph fragment. Pure with respect to the fragment:
// uses a local sequence counter (overwritten by the global pass in buildDisplayList) and a local
// command-id disambiguation map (run ids are unique per block, so this is identical to a shared map).
function buildParagraphBlockCommands(block, options, contentControlRenderMode) {
    const commands = [];
    let localSequence = 0;
    const seenTextCommandIds = new Map();

    commands.push({
        id: `${block.blockId || `block-${localSequence}`}-box-${block.pageIndex}`,
        type: 'paragraphBox',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(block.pageIndex) || 0,
        blockId: block.blockId || '',
        x: block.rect.x,
        y: block.rect.y,
        width: block.rect.width,
        height: block.rect.height,
        sequence: localSequence++,
    });

    for (const [lineIndex, line] of (block.lines || []).entries()) {
        for (const leader of line.tabLeaders || []) {
            commands.push({
                id: leader.id || `${block.blockId || 'block'}-tab-leader-${localSequence}`,
                type: 'tabLeader',
                layer: CANVAS_RENDER_LAYERS.content,
                pageIndex: Number(leader.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
                blockId: block.blockId || leader.blockId || '',
                leader: leader.leader || 'dots',
                alignment: leader.alignment || 'left',
                x: Number(leader.x || 0) || 0,
                y: Number(leader.y || 0) || 0,
                baseline: Number(leader.baseline || line.baseline || 0) || 0,
                width: Math.max(0, Number(leader.width || 0) || 0),
                height: Math.max(1, Number(leader.height || line.rect?.height || 1) || 1),
                style: leader.style || {},
                sequence: localSequence++,
            });
        }

        const lineSegments = positionedLineSegments(line);
        for (const segment of lineSegments) {
            // A signing-field run is an inline object too — it must be checked BEFORE the drawing
            // branch, which would otherwise claim it (`inlineObject === true && !!segment.object`,
            // with object falling back to a truthy `{}`) and emit a bogus imageObject command.
            if (isSigningFieldSegment(segment)) {
                commands.push(signingFieldCommandForSegment(segment, line, block, localSequence++));
                continue;
            }

            if (isDrawingSegment(segment)) {
                const rect = segment.objectRect || segment.rect || {};
                const imageCommands = imageDisplayCommands({
                    blockId: block.blockId || '',
                    runId: segment.runId || '',
                    objectId: segment.objectId || segment.object?.objectId || '',
                    role: 'drawingRun',
                    pageIndex: Number(segment.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
                    rect: {
                        x: Number(rect.x || 0) || 0,
                        y: Number(rect.y || 0) || 0,
                        width: Math.max(1, Number(rect.width || segment.object?.width || 1) || 1),
                        height: Math.max(1, Number(rect.height || segment.object?.height || 1) || 1),
                    },
                    object: segment.object || {},
                }, localSequence, options);
                commands.push(...imageCommands);
                localSequence += imageCommands.length;
                continue;
            }

            if (isMathSegment(segment)) {
                const command = mathCommandForSegment(segment, line, block, options, localSequence++);
                commands.push(command);
                for (const annotation of annotationCommandsForRun(command, segment)) {
                    commands.push({ ...annotation, sequence: localSequence++ });
                }
                continue;
            }

            if (isContentControlSegment(segment)) {
                const command = contentControlCommandForSegment(
                    segment,
                    line,
                    block,
                    seenTextCommandIds,
                    localSequence++,
                    contentControlRenderMode);
                commands.push(command);
                for (const annotation of annotationCommandsForRun(command, segment)) {
                    commands.push({ ...annotation, sequence: localSequence++ });
                }
                continue;
            }

            if (!segment.text && segment.type !== 'space') {
                continue;
            }

            const commandType = segment.kind === 'field' || segment.type === 'field' ? 'field' : 'textRun';
            const commandId = stableTextCommandId(segment, seenTextCommandIds);
            const command = {
                id: commandId,
                type: commandType,
                layer: CANVAS_RENDER_LAYERS.content,
                pageIndex: Number(segment.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
                blockId: block.blockId || '',
                runId: segment.runId || '',
                text: segment.text || '',
                x: segment.rect.x,
                y: segment.rect.y,
                baseline: line.baseline + (Number(segment.style?.baselineShift || 0) || 0),
                width: segment.rect.width,
                height: segment.rect.height,
                style: segment.style || {},
                marks: Array.isArray(segment.marks) ? segment.marks : [],
                hyphenated: segment.hyphenated === true,
                hyphenation: segment.hyphenation || null,
                start: Number(segment.start || 0) || 0,
                end: Number(segment.end || 0) || 0,
                // The line this run sits on (its index in the paragraph fragment): the review markers group the runs of ONE line by it, because runs of different
                // font sizes on one baseline have different tops.
                lineIndex,
                sequence: localSequence++,
            };
            commands.push(command);
            for (const annotation of annotationCommandsForRun(command, segment)) {
                commands.push({ ...annotation, sequence: localSequence++ });
            }
        }
    }

    return commands;
}

function isDrawingSegment(segment) {
    return String(segment?.kind || segment?.type || '').toLowerCase() === 'drawing'
        || (segment?.inlineObject === true && !!segment?.object);
}

function isMathSegment(segment) {
    return String(segment?.kind || segment?.type || '').toLowerCase() === 'math' || !!segment?.math;
}

function isSigningFieldSegment(segment) {
    return String(segment?.kind || '').toLowerCase() === 'signingfield' || !!segment?.signingField;
}

function signingFieldCommandForSegment(segment, line, block, sequence) {
    const field = segment.signingField || {};
    return {
        id: `${block.blockId || ''}-${String(segment.runId || field.uuid || 'signing')}-signing`,
        type: 'signingField',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(segment.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
        blockId: block.blockId || '',
        runId: segment.runId || '',
        fieldUuid: String(field.uuid || ''),
        fieldType: String(field.fieldType || 'text'),
        submitterUuid: String(field.submitterUuid || ''),
        required: field.required === true,
        label: String(field.label || ''),
        options: Array.isArray(field.options) ? field.options : [],
        signingField: field,
        roleColor: '',
        x: segment.rect.x,
        y: segment.rect.y,
        width: segment.rect.width,
        height: segment.rect.height,
        style: segment.style || {},
        sequence,
    };
}

function isContentControlSegment(segment) {
    return String(segment?.kind || segment?.type || '').replace(/[\s_-]/g, '').toLowerCase() === 'contentcontrol'
        || !!segment?.contentControl;
}

function contentControlCommandForSegment(segment, line, block, seenTextCommandIds, sequence, contentControlRenderMode) {
    const normalized = normalizeContentControl(segment?.contentControl?.control || segment?.contentControl || {}, {
        fallbackId: segment.runId || segment.id || 'sdt',
    });
    const validation = validateContentControl(normalized);
    const renderState = buildContentControlRenderState(normalized, { mode: contentControlRenderMode });
    const commandId = stableTextCommandId(segment, seenTextCommandIds);
    return {
        id: commandId,
        type: 'formControl',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(segment.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
        blockId: block.blockId || '',
        runId: segment.runId || '',
        controlId: normalized.controlId,
        controlKind: normalized.kind,
        text: segment.text || contentControlDisplayText(normalized),
        x: segment.rect.x,
        y: segment.rect.y,
        baseline: line.baseline + (Number(segment.style?.baselineShift || 0) || 0),
        width: Math.max(10, Number(segment.rect.width || 0) || 10),
        height: Math.max(14, Number(segment.rect.height || 0) || 14),
        style: segment.style || {},
        marks: Array.isArray(segment.marks) ? segment.marks : [],
        start: Number(segment.start || 0) || 0,
        end: Number(segment.end || 0) || 0,
        contentControl: normalized,
        renderState,
        renderMode: renderState.mode,
        designTag: renderState.tagLabel,
        isPlaceholder: normalized.isPlaceholder === true,
        isRequired: normalized.isRequired === true,
        isLocked: normalized.lockContent === true,
        validation,
        sequence,
    };
}

function mathCommandForSegment(segment, line, block, options, sequence) {
    const math = normalizeMathRun({
        id: segment.runId || segment.id || '',
        math: segment.math || {
            content: {
                elements: [{
                    type: 'run',
                    text: segment.text || '□',
                    style: 'normal',
                }],
            },
        },
    });
    const mathLayout = layoutMathRun(math, {
        style: segment.style || {},
        metrics: options.fontMetrics || null,
    });
    const fallbackWidth = Math.max(1, Number(segment.rect?.width || 0) || 1);
    const fallbackHeight = Math.max(1, Number(segment.rect?.height || 0) || 1);
    const height = Math.max(fallbackHeight, mathLayout.height);
    const width = Math.max(fallbackWidth, mathLayout.width);
    const segmentTop = Number(segment.rect?.y || 0) || 0;
    const top = segmentTop + Math.max(0, (height - mathLayout.height) / 2);
    const baseline = top + mathLayout.ascent;
    return {
        id: stableMathCommandId(segment),
        type: 'mathEquation',
        layer: CANVAS_RENDER_LAYERS.content,
        pageIndex: Number(segment.pageIndex ?? line.pageIndex ?? block.pageIndex) || 0,
        blockId: block.blockId || '',
        runId: segment.runId || '',
        mathId: math.mathId,
        displayMode: math.displayMode,
        text: math.altText || mathToAccessibleText(math),
        x: Number(segment.rect?.x || 0) || 0,
        y: top,
        baseline,
        width,
        height,
        style: segment.style || {},
        marks: Array.isArray(segment.marks) ? segment.marks : [],
        start: Number(segment.start || 0) || 0,
        end: Number(segment.end || 0) || 0,
        mathLayout,
        sequence,
    };
}

function stableMathCommandId(segment) {
    return `${String(segment.runId || segment.id || 'math')}-math`;
}

function stableTextCommandId(segment, seenTextCommandIds) {
    const base = String(segment.runId || segment.id || 'text');
    const count = seenTextCommandIds.get(base) || 0;
    seenTextCommandIds.set(base, count + 1);
    return count === 0 ? base : `${base}-${count + 1}`;
}

function annotationCommandsForRun(textCommand, run) {
    const commands = [];
    for (const mark of Array.isArray(run?.marks) ? run.marks : []) {
        const type = normalizeMarkType(mark?.type);
        if (type === 'commentanchor') {
            commands.push({
                id: `${textCommand.id}-comment`,
                type: 'commentAnchor',
                layer: CANVAS_RENDER_LAYERS.annotations,
                pageIndex: textCommand.pageIndex,
                blockId: textCommand.blockId,
                runId: textCommand.runId,
                x: textCommand.x,
                y: textCommand.y,
                width: textCommand.width,
                height: textCommand.height,
                start: textCommand.start,
                end: textCommand.end,
                lineIndex: textCommand.lineIndex,
                commentId: mark.commentAnchor?.commentId || '',
            });
        }

        if (type === 'revision') {
            commands.push({
                id: `${textCommand.id}-revision`,
                type: 'revisionAnchor',
                layer: CANVAS_RENDER_LAYERS.annotations,
                pageIndex: textCommand.pageIndex,
                blockId: textCommand.blockId,
                runId: textCommand.runId,
                x: textCommand.x,
                y: textCommand.y,
                width: textCommand.width,
                height: textCommand.height,
                start: textCommand.start,
                end: textCommand.end,
                lineIndex: textCommand.lineIndex,
                revisionId: mark.revisionId || '',
            });
        }
    }

    return commands;
}

function positionedLineSegments(line) {
    const segments = (line.segments || []).map(segment => ({
        ...segment,
        rect: { ...(segment.rect || {}) },
    }));
    const justify = line.justify || {};
    const range = (justify.ranges || [justify]).find(candidate => candidate && candidate.enabled) || null;
    const extra = Number(range?.extraSpacePerGap || 0) || 0;
    if (!range || extra <= 0) {
        return segments;
    }

    let shift = 0;
    return segments
        .sort((left, right) => (Number(left.rect?.x) || 0) - (Number(right.rect?.x) || 0))
        .map(segment => {
            segment.rect.x += shift;
            if (segment.type === 'space') {
                segment.rect.width += extra;
                shift += extra;
            }

            return segment;
        });
}

function withSequence(command, sequence) {
    const normalized = {
        ...command,
        sequence,
    };
    normalized.layer = normalized.layer || layerForDisplayCommand(normalized);
    return normalized;
}

function compareDisplayCommands(left, right) {
    const page = (Number(left.pageIndex) || 0) - (Number(right.pageIndex) || 0);
    if (page !== 0) {
        return page;
    }

    const sequence = (Number(left.sequence) || 0) - (Number(right.sequence) || 0);
    if (sequence !== 0) {
        return sequence;
    }

    return String(left.id || '').localeCompare(String(right.id || ''));
}
