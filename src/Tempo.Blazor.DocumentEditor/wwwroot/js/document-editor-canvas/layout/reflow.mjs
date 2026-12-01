// Redesign 146c7e1b, phase 31 (decision DE-PHONE-READING-REFLOW): the reading reflow of a phone.
//
// A phone used to show the A4 page scaled to the column (about 0.4, text at 5 - 6 px). The reflow lays the SAME model out at the width of the column
// instead: one text column, type in CSS pixels 1:1, no sideways scrolling. It is a presentation of the layout - the model, its page settings and
// everything that paginates for real (export, print, the page thumbnails, "Page N" of a find result) keep the paged A4 layout; those surfaces ask the
// engine for a paged render (`getPagedRender`), never for the galley.
//
// The layout input is a `reflow` option of `layoutCanvasDocument` (and `buildDisplayList`, which forwards it):
//   width        the logical page width = the width of the column in layout units (the column in CSS px divided by the text scale);
//   gutter       the left / right margin of the text column;
//   chunkHeight  the height of one galley page. A canvas has a hard backing-store size, so the galley is a column of seamless pages of this
//                height (no gap, no frame, zero vertical margins), not one page without end; a line never straddles a seam and a block that does not fit
//                at a seam (a tall image, a table row) starts the next chunk;
//   topInset / bottomInset  the room above the first and under the last line (the vertical margins are zero so a seam is invisible).
// The rules the layout applies under it (see pagination.mjs): every section takes the reflow page settings and a single column, line numbers are off, a
// floating image or drawing is laid out inline and never wider than the column, a table keeps its own proportional column fit inside the column
// (the existing `resolveTableWidth` / `resolveColumnWidths` already clamp it - no inner scroll, the cells wrap), page breaks only end the chunk, headers,
// footers, the page frame guides and the footnote area are not drawn - the notes come back as a closing block of the galley and a popover on the marker (phase 41,
// layout/reflow-notes.mjs, decision DE-REFLOW-NOTES-BLOCK).

import { normalizeWrapModeName } from '../../document-editor/objects/wrap-modes.mjs';
import { createCanvasRunStyle } from './canvas-text-style.mjs';
import { buildReflowNotes, noteInkOnPaper, normalizeReflowNotesLabels, reflowNotesSignature, styleNoteReferences } from './reflow-notes.mjs';

export const REFLOW_DEFAULTS = Object.freeze({
    gutter: 20,
    chunkHeight: 3000,
    topInset: 16,
    bottomInset: 24,
    // The room under the last line is at least this (the zoom pill floats over the bottom end of the document); the engine raises it to the pill's real size.
    minWidth: 160,
    maxWidth: 1200,
    // The body text of a phone reads at no less than this many CSS px (the common 16 px floor of a mobile reading view); a document whose own body is smaller
    // (11 pt = 14.67 px) starts at the scale that reaches it, never above `maxReadingScale`. A document at 16 px or more starts at exactly 1.
    minBodyPx: 16,
    maxReadingScale: 1.25,
});

/**
 * The text scale the reading reflow starts at: 1, or the scale that brings the BODY text (the Normal style of the document) up to `minBodyPx`, at most
 * `maxReadingScale`. Rounded UP to 1/100 so the pill shows a plain percent and the body really reaches the floor. The reader's own pinch / buttons replace it.
 */
export function readingTextScale(model, options = {}) {
    const minBodyPx = Number(options.minBodyPx) > 0 ? Number(options.minBodyPx) : REFLOW_DEFAULTS.minBodyPx;
    const maxScale = Number(options.maxReadingScale) >= 1 ? Number(options.maxReadingScale) : REFLOW_DEFAULTS.maxReadingScale;
    let bodyPx = 0;
    try {
        bodyPx = Number(createCanvasRunStyle(model || {}, { type: 'paragraph' }, {}).fontSize) || 0;
    } catch {
        bodyPx = 0;
    }

    if (!(bodyPx > 0) || bodyPx >= minBodyPx) {
        return 1;
    }

    return Math.ceil(Math.min(maxScale, minBodyPx / bodyPx) * 100 - 1e-9) / 100;
}

/**
 * Normalizes a reflow input to the object the layout reads, or null when the input is not an ACTIVE reflow (`null`, `false`, `{ active: false }`).
 * Every number is clamped: a column narrower than `minWidth` still lays out (a split view of a folded phone), a gutter never eats the column.
 */
export function normalizeReflowOptions(input) {
    if (input === null || input === undefined || input === false) {
        return null;
    }

    const source = typeof input === 'object' ? input : {};
    if (source.active === false) {
        return null;
    }

    const width = clampNumber(source.width, REFLOW_DEFAULTS.minWidth, REFLOW_DEFAULTS.maxWidth, 360);
    // The side margin of the text column follows the column (5 %, between 12 and 20 px): a 320 px phone keeps a readable line length.
    const gutter = Math.min(clampNumber(source.gutter, 0, 64, Math.max(12, Math.min(REFLOW_DEFAULTS.gutter, Math.round(width * 0.05)))), Math.floor((width - 80) / 2));
    const chunkHeight = clampNumber(source.chunkHeight, 200, 8000, REFLOW_DEFAULTS.chunkHeight);
    const topInset = clampNumber(source.topInset, 0, 120, REFLOW_DEFAULTS.topInset);
    const bottomInset = clampNumber(source.bottomInset, 0, 120, REFLOW_DEFAULTS.bottomInset);
    // The last chunk is at least this tall (a short document still fills the screen with paper instead of ending in an island on the workspace).
    const minTailHeight = clampNumber(source.minTailHeight, 0, chunkHeight, 0);
    // The headings of the closing notes block (phase 41): text on the canvas, so they are part of the layout signature.
    const notes = normalizeReflowNotesLabels(source.notes);
    // The ink of the note markers and back links (the canvas accent token, resolved by the engine): canvas text too, so part of the signature.
    const noteInk = typeof source.noteInk === 'string' ? source.noteInk.trim() : '';
    const normalized = { active: true, width, gutter: Math.max(0, gutter), chunkHeight, topInset, bottomInset, minTailHeight, notes, noteInk };
    normalized.signature = reflowSignature(normalized);
    return Object.freeze(normalized);
}

/** The text of the signature that joins the layout environment: a layout cached for one reflow geometry is never served for another or for a paged layout. */
export function reflowSignature(reflow) {
    if (!reflow) {
        return '';
    }

    return `reflow:${reflow.width}:${reflow.gutter}:${reflow.chunkHeight}:${reflow.topInset}:${reflow.bottomInset}:${reflow.minTailHeight || 0}:${reflowNotesSignature(reflow.notes)}:${reflow.noteInk || ''}`;
}

/** The page settings of a reflowed section: the column as the page, the gutter as the side margins, no vertical margin (the inset is applied to the first page by the layout). */
export function reflowPageSettings(pageSettings, reflow) {
    const source = pageSettings && typeof pageSettings === 'object' ? pageSettings : {};
    return {
        ...source,
        width: reflow.width,
        height: reflow.chunkHeight,
        marginTop: 0,
        marginBottom: 0,
        marginLeft: reflow.gutter,
        marginRight: reflow.gutter,
        headerDistanceFromTop: 0,
        footerDistanceFromBottom: 0,
        landscape: false,
    };
}

/** A section with the reflow page settings, one column and no line numbering. The input is never mutated (the model owns its sections). */
export function reflowSection(section, reflow) {
    if (!section) {
        return section;
    }

    const properties = section.properties || section.Properties || {};
    const { columns: _columns, Columns: _Columns, lineNumbering: _lineNumbering, LineNumbering: _LineNumbering, ...rest } = properties;
    return {
        ...section,
        pageSettings: reflowPageSettings(section.pageSettings, reflow),
        properties: rest,
    };
}

/**
 * Fits an image of `width` x `height` to `maxWidth`, keeping the aspect ratio (an image never grows). Returns the same pair when it already fits.
 */
export function fitImageToColumn(width, height, maxWidth) {
    const w = Math.max(1, Number(width) || 1);
    const h = Math.max(1, Number(height) || 1);
    const limit = Math.max(1, Number(maxWidth) || w);
    if (w <= limit) {
        return { width: w, height: h };
    }

    const ratio = limit / w;
    return { width: limit, height: Math.max(1, Math.round(h * ratio * 100) / 100) };
}

/**
 * Trims the galley once the layout is COMPLETE: pages after the one the flow ended on are dropped when they hold nothing (a paragraph that ended at the
 * very bottom of a chunk leaves an empty probe page behind), and the last page ends `bottomInset` under the last line instead of at the chunk height.
 * `lastPageIndex` is the page the flow ended on, `endY` the flow cursor there. Pure over the page objects (mutated in place, they belong to this layout).
 */
export function trimReflowTail(pages, lastPageIndex, endY, reflow) {
    if (!Array.isArray(pages) || pages.length === 0 || !reflow) {
        return pages;
    }

    const lastIndex = Math.max(0, Math.min(pages.length - 1, Number(lastPageIndex) || 0));
    pages.length = lastIndex + 1;
    const page = pages[lastIndex];
    const height = Math.max(1, Math.min(page.height, Math.max(Math.ceil((Number(endY) || 0) + reflow.bottomInset), Number(reflow.minTailHeight) || 0)));
    page.height = height;
    if (page.body) {
        page.body = { ...page.body, height: Math.max(1, height - page.body.y) };
    }

    return pages;
}

/**
 * The block -> page map of a (paged) text layout: block id -> the 0-based index of the FIRST page the block has a fragment on. The reflow keeps this map
 * of the paged layout so "Page N of M" and "go to page" keep naming the original pages while the screen shows the galley.
 */
export function buildBlockPageMap(textLayout) {
    const map = new Map();
    for (const block of Array.isArray(textLayout?.blocks) ? textLayout.blocks : []) {
        const id = String(block?.blockId || '');
        if (!id) {
            continue;
        }

        const pageIndex = Number(block.pageIndex ?? 0) || 0;
        if (!map.has(id) || pageIndex < map.get(id)) {
            map.set(id, pageIndex);
        }
    }

    return map;
}

function clampNumber(value, min, max, fallback) {
    const parsed = Number(value);
    const base = Number.isFinite(parsed) ? parsed : fallback;
    return Math.max(min, Math.min(max, base));
}

// A floating drawing RUN inside a paragraph (a picture anchored in the text) goes through the paragraph engine's anchored-drawing pipeline, which has no
// notion of a reflow: the layout lays the model out through a PROJECTION whose floating drawing runs are inline and no wider than the column. The input
// model is never touched; a block without a floating drawing run is shared with it. Memoized per (model, reflow signature) so a resume token (which
// compares the model by reference) stays valid across the chunks of a progressive layout.
const projections = new WeakMap();
// projected model -> the closing notes block meta of its reflow (`reflowNotesOf`), for the layout result and the tap targets.
const notesOfProjection = new WeakMap();

/** The notes meta (`references`, `backRuns`, `entries`) of a model returned by `projectReflowModel`, or null when the reflow added no notes block. */
export function reflowNotesOf(projectedModel) {
    return projectedModel && typeof projectedModel === 'object' ? (notesOfProjection.get(projectedModel) || null) : null;
}

export function projectReflowModel(model, reflow) {
    if (!model || typeof model !== 'object' || !reflow) {
        return model;
    }

    let bySignature = projections.get(model);
    if (!bySignature) {
        bySignature = new Map();
        projections.set(model, bySignature);
    }

    if (bySignature.has(reflow.signature)) {
        return bySignature.get(reflow.signature);
    }

    const columnWidth = Math.max(1, reflow.width - 2 * reflow.gutter);
    const hasNotes = (Array.isArray(model.notes) && model.notes.length > 0) || (Array.isArray(model.Notes) && model.Notes.length > 0);
    // The ink must read on the PAPER of the document (white unless the model names another page colour).
    const ink = hasNotes ? noteInkOnPaper(reflow.noteInk, model.pageBackground || model.PageBackground || '#ffffff') : '';
    let changed = false;
    const projectBlocks = blocks => {
        if (!Array.isArray(blocks)) {
            return blocks;
        }

        let blocksChanged = false;
        const next = blocks.map(block => {
            const projected = projectBlock(block, columnWidth);
            const styled = hasNotes ? styleNoteReferences(projected, ink) : projected;
            blocksChanged = blocksChanged || styled !== block;
            return styled;
        });
        changed = changed || blocksChanged;
        return blocksChanged ? next : blocks;
    };

    const body = model.body && typeof model.body === 'object' ? model.body : null;
    let nextBody = body ? { ...body, blocks: projectBlocks(body.blocks) } : null;
    let sections = Array.isArray(model.sections)
        ? model.sections.map(section => {
            const blocks = projectBlocks(section?.blocks);
            return blocks === section?.blocks ? section : { ...section, blocks };
        })
        : model.sections;

    // The closing notes block: appended to the last section that holds its own blocks (the layout reads a section's blocks before the body's), else to the body.
    let notes = null;
    if (hasNotes) {
        const target = notesTarget(sections);
        notes = buildReflowNotes(model, reflow.notes, target >= 0 ? String(sections[target]?.id ?? sections[target]?.Id ?? '') : String(sections?.[sections.length - 1]?.id ?? ''), { ink });
        if (notes.blocks.length > 0) {
            changed = true;
            if (target >= 0) {
                sections = sections.map((section, index) => index === target ? { ...section, blocks: [...section.blocks, ...notes.blocks] } : section);
            } else {
                nextBody = { ...(nextBody || {}), blocks: [...(Array.isArray(nextBody?.blocks) ? nextBody.blocks : []), ...notes.blocks] };
            }
        }
    }

    const projected = changed
        ? { ...model, ...(nextBody ? { body: nextBody } : {}), ...(Array.isArray(model.sections) ? { sections } : {}) }
        : model;
    if (notes && notes.blocks.length > 0) {
        notesOfProjection.set(projected, notes);
    }

    bySignature.set(reflow.signature, projected);
    return projected;
}

// The section the closing notes block joins: the one with the highest `order` among those that hold blocks of their own (-1: none, the body takes them).
function notesTarget(sections) {
    if (!Array.isArray(sections)) {
        return -1;
    }

    let best = -1;
    let bestOrder = -Infinity;
    sections.forEach((section, index) => {
        if (!Array.isArray(section?.blocks) || section.blocks.length === 0) {
            return;
        }

        const order = Number(section.order ?? section.Order);
        const value = Number.isFinite(order) ? order : index;
        if (value >= bestOrder) {
            best = index;
            bestOrder = value;
        }
    });
    return best;
}

function projectBlock(block, columnWidth) {
    const runs = block?.content?.runs;
    if (!Array.isArray(runs)) {
        return block;
    }

    let runsChanged = false;
    const nextRuns = runs.map(run => {
        const projected = projectDrawingRun(run, columnWidth);
        runsChanged = runsChanged || projected !== run;
        return projected;
    });
    return runsChanged ? { ...block, content: { ...block.content, runs: nextRuns } } : block;
}

function projectDrawingRun(run, columnWidth) {
    const drawing = run?.drawing;
    if (!drawing || typeof drawing !== 'object') {
        return run;
    }

    const layout = drawing.layout || drawing.Layout || {};
    const wrap = layout.wrap || layout.Wrap || {};
    const transform = layout.transform || layout.Transform || {};
    const wrapMode = normalizeWrapModeName(layout.wrapMode ?? layout.WrapMode ?? wrap.mode ?? wrap.Mode);
    const kind = String(layout.kind ?? layout.Kind ?? '').toLowerCase();
    const floating = !(wrapMode === 'Inline' || kind === 'inline' || kind === '0');
    const width = Number(transform.width ?? transform.Width ?? layout.width ?? layout.Width ?? drawing.size?.width ?? drawing.Size?.Width) || 0;
    const tooWide = width > columnWidth;
    if (!floating && !tooWide) {
        return run;
    }

    const height = Number(transform.height ?? transform.Height ?? layout.height ?? layout.Height ?? drawing.size?.height ?? drawing.Size?.Height) || 0;
    const fitted = width > 0 && height > 0 ? fitImageToColumn(width, height, columnWidth) : null;
    const nextTransform = fitted ? { ...transform, width: fitted.width, height: fitted.height } : transform;
    return {
        ...run,
        drawing: {
            ...drawing,
            layout: {
                ...layout,
                kind: 'Inline',
                wrapMode: 'Inline',
                wrap: { ...wrap, mode: 'Inline' },
                position: {},
                transform: nextTransform,
            },
        },
    };
}
