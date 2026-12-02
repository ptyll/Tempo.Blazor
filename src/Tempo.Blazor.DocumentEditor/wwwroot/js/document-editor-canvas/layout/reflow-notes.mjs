// Redesign 146c7e1b, phase 41 (decision DE-REFLOW-NOTES-BLOCK, an extension of DE-PHONE-READING-REFLOW): footnotes and endnotes in the reading reflow.
//
// The paged page prints a footnote under the text of its page. The galley has no page to put it under, so the reflow used to draw the reference marker and
// nothing else - the reader of a phone never saw the note. The notes now come back in two ways:
//   1. a closing "Footnotes" / "Endnotes" block at the END of the galley: one numbered paragraph per note block (the marker, the text, a back link), laid out
//      by the very same paragraph pipeline as the body (so it wraps, breaks across the seams of the galley and ends under its last line like any text);
//   2. a tap (or Ctrl+Enter with the caret on the marker) on a reference marker opens the note in a popover / sheet of the host (see TmDocumentNotePopover).
//
// The closing block is a PROJECTION of the layout input, exactly like the floating drawings of reflow.mjs: the model is never touched, the block is memoized
// by the notes collection, and its blocks carry a reserved id prefix so the rest of the engine can tell them apart (they are painted but they are not text the
// reader can put a caret into: the selection layout drops them and keeps only the hit targets below).
//
// Headers and footers are NOT repeated in the galley and are not drawn once either (the same decision, DE-REFLOW-NOTES-BLOCK): a header is a per-page device and
// the galley has no pages; the paged view (Fit page) still shows them.

import { createCanvasRunDisplayText, createCanvasRunText, normalizeMarkType } from './canvas-text-style.mjs';

export const REFLOW_NOTES_PREFIX = 'reflow-notes:';
const FOOTNOTE = 0;
const ENDNOTE = 1;
// A synthetic block sorts after every block of the document (the section sorts its blocks by `order`).
const NOTES_ORDER_BASE = 1e12;
// The arrow of the back link. A plain (breakable) space on purpose: a no-break space would let the tokenizer fuse the marker, the text and the arrow into ONE
// unbreakable segment that belongs to the first run, and the back link would have no box of its own to tap.
const BACK_LINK_TEXT = ' \u21a9';
// How far outside the (minimum) box of a marker / back link a tap still counts, in CSS px (the marker of a note is a superscript of about 10 px).
export const NOTE_TAP_SLOP = 12;
// Every target counts as at least this many CSS px per axis (a finger is not a pixel).
export const NOTE_TAP_MIN_BOX = 24;

export const REFLOW_NOTES_DEFAULT_LABELS = Object.freeze({
    footnotes: 'Footnotes',
    endnotes: 'Endnotes',
    referenceFootnote: 'Footnote {0}',
    referenceEndnote: 'Endnote {0}',
    // The hint a screen reader gives for a reference marker while the reading reflow is on (the keys that open its note).
    referenceHint: 'Press Ctrl+Enter, Shift+F10 or the context-menu key to read the note',
});

/** Whether a block id belongs to the closing notes block of the galley. */
export function isReflowNotesBlockId(blockId) {
    return typeof blockId === 'string' && blockId.startsWith(REFLOW_NOTES_PREFIX);
}

/** The labels of the notes block (headings, and the accessible names of a reference): every value falls back to the English default. */
export function normalizeReflowNotesLabels(input) {
    const source = input && typeof input === 'object' ? input : {};
    const pick = key => {
        const value = typeof source[key] === 'string' ? source[key].trim() : '';
        return value || REFLOW_NOTES_DEFAULT_LABELS[key];
    };

    return Object.freeze({
        footnotes: pick('footnotes'),
        endnotes: pick('endnotes'),
        referenceFootnote: pick('referenceFootnote'),
        referenceEndnote: pick('referenceEndnote'),
        referenceHint: pick('referenceHint'),
    });
}

/** The part of the labels that changes the LAYOUT (a heading is text on the canvas); joins the reflow signature. */
export function reflowNotesSignature(labels) {
    return labels ? `${labels.footnotes}\u0001${labels.endnotes}` : '';
}

/** `Footnote 1` / `Endnote i` from a format that holds `{0}`. */
export function formatNoteReference(labels, noteType, marker) {
    const normalized = normalizeReflowNotesLabels(labels);
    const format = noteType === ENDNOTE || noteType === 'Endnote' ? normalized.referenceEndnote : normalized.referenceFootnote;
    return format.includes('{0}') ? format.replace('{0}', String(marker ?? '')) : `${format} ${marker ?? ''}`.trim();
}

/** The plain text of one note: its blocks joined by a line break (a field or a token reads as its display text). */
export function notePlainText(note) {
    const parts = [];
    for (const block of noteBlocks(note)) {
        const text = (Array.isArray(block?.content?.runs) ? block.content.runs : []).map(run => createCanvasRunDisplayText(run)).join('');
        if (text.trim() !== '') {
            parts.push(text);
        }
    }

    return parts.join('\n');
}

/**
 * The href a note emits: ASCII C0 controls and spaces (<= U+0020) stripped at BOTH ends, like the URL parser of a browser does, and nothing else - never Unicode whitespace (a no-break space,
 * a byte order mark and U+0085 stay, so they cannot hide a scheme from the allow-list). Not a string -> ''. The C# twin is `DocumentNoteInlineLinks.Normalize`; both read the vectors of
 * `tests/TestData/document-editor/note-href-vectors.json`.
 */
export function normalizeNoteHref(href) {
    if (typeof href !== 'string') {
        return '';
    }

    let start = 0;
    let end = href.length;
    while (start < end && href.charCodeAt(start) <= 0x20) {
        start += 1;
    }

    while (end > start && href.charCodeAt(end - 1) <= 0x20) {
        end -= 1;
    }

    return href.slice(start, end);
}

/**
 * Whether a hyperlink target may be followed from a note: http / https / mailto / tel, or a relative reference (a path, a query, a fragment). Anything else - `javascript:`, `data:`, `vbscript:`,
 * `file:`, a protocol-relative `//host`, a scheme with a space or a control character inside, a backslash, DEL - is refused (decision DE-REFLOW-NOTES-RICH-INLINE; the host's popover applies the
 * same allow-list, `DocumentNoteInlineLinks.IsSafeHref`, against the same vectors).
 */
export function isSafeNoteHref(href) {
    const value = normalizeNoteHref(href);
    if (!value || /[\u0000-\u0020\u007f\\]/.test(value) || value.startsWith('//')) {
        return false;
    }

    if (value.startsWith('/') || value.startsWith('#') || value.startsWith('?')) {
        return true;
    }

    const colon = value.indexOf(':');
    const firstDelimiter = value.search(/[/?#]/);
    if (colon < 0 || (firstDelimiter >= 0 && firstDelimiter < colon)) {
        return true;
    }

    return /^(https?|mailto|tel):/i.test(value);
}

function noteRunHref(run) {
    const link = (Array.isArray(run?.marks) ? run.marks : []).find(mark => normalizeMarkType(mark?.type) === 'link' || normalizeMarkType(mark?.type) === 'hyperlink');
    const href = link ? normalizeNoteHref(String(link?.link?.href ?? link?.href ?? link?.value ?? '')) : '';
    return href && isSafeNoteHref(href) ? href : '';
}

const MONOSPACE_FONT = /\b(mono|courier|consolas|menlo|monaco)/i;

function noteRunFormat(run) {
    const marks = Array.isArray(run?.marks) ? run.marks : [];
    const has = (...names) => marks.some(mark => names.includes(normalizeMarkType(mark?.type)));
    const family = marks.find(mark => normalizeMarkType(mark?.type) === 'fontfamily');
    return {
        bold: has('bold'),
        italic: has('italic'),
        underline: has('underline'),
        strike: has('strike', 'strikethrough'),
        script: has('superscript') ? 'superscript' : has('subscript') ? 'subscript' : null,
        code: has('code') || (family ? MONOSPACE_FONT.test(String(family.value ?? '')) : false),
        href: noteRunHref(run) || null,
    };
}

/**
 * The inline model of a note for the host's popover (decision DE-REFLOW-NOTES-RICH-INLINE): one entry per note block that holds text, `{ paragraphs: [{ runs: [{ text, bold, italic,
 * underline, strike, script, code, href }] }] }`. A field or a token reads as its display text, an empty run is dropped, neighbours with the same formatting merge, and a `href` is present
 * only when it passes `isSafeNoteHref` (the host renders the structure with components - it never receives markup).
 */
export function noteInlineModel(note) {
    const result = [];
    for (const block of noteBlocks(note)) {
        const runs = [];
        for (const run of Array.isArray(block?.content?.runs) ? block.content.runs : []) {
            const text = createCanvasRunDisplayText(run);
            if (text === '') {
                continue;
            }

            const format = noteRunFormat(run);
            const previous = runs[runs.length - 1];
            if (previous && Object.keys(format).every(key => previous[key] === format[key])) {
                previous.text += text;
            } else {
                runs.push({ text, ...format });
            }
        }

        if (runs.some(run => run.text.trim() !== '')) {
            result.push({ paragraphs: [{ runs }] });
        }
    }

    return result;
}

function noteBlocks(note) {
    return Array.isArray(note?.blocks) ? note.blocks : Array.isArray(note?.Blocks) ? note.Blocks : [];
}

function noteTypeOf(note) {
    const value = note?.type ?? note?.Type;
    if (typeof value === 'number') {
        return value === ENDNOTE ? ENDNOTE : FOOTNOTE;
    }

    return String(value || '').toLowerCase() === 'endnote' ? ENDNOTE : FOOTNOTE;
}

const noteIdOf = note => String(note?.id ?? note?.Id ?? '');
const noteMarkerOf = note => String(note?.marker ?? note?.Marker ?? '');

const EMPTY = Object.freeze({ blocks: Object.freeze([]), entries: Object.freeze([]), references: Object.freeze(new Map()), backRuns: Object.freeze(new Map()), linkRuns: Object.freeze(new Map()) });

// notes array -> (labels + section + ink + type size) -> result: the fast path. An edit of the BODY keeps the notes array by reference, so a keystroke never rebuilds the block.
const memo = new WeakMap();

// The slow path, per NOTE: an edit of one note (a new note object with new block objects) rebuilds that note's paragraphs only; every other note, and the headings, keep the very same
// block objects, so the layout cache and the content signatures of the rest stay warm. The key is a signature of the note (id, kind, marker, references, the IDENTITY of its blocks).
const paragraphCache = new Map();
const PARAGRAPH_CACHE_LIMIT = 2000;
const blockIdentity = new WeakMap();
let nextBlockIdentity = 1;

function identityOf(block) {
    if (!block || typeof block !== 'object') {
        return 0;
    }

    let id = blockIdentity.get(block);
    if (!id) {
        id = nextBlockIdentity++;
        blockIdentity.set(block, id);
    }

    return id;
}

function noteSignature(note) {
    const references = Array.isArray(note.referenceIds) ? note.referenceIds : Array.isArray(note.ReferenceIds) ? note.ReferenceIds : [];
    return [noteIdOf(note), noteTypeOf(note), noteMarkerOf(note), references.join(','), noteBlocks(note).map(identityOf).join(',')].join('\u0001');
}

/**
 * The closing notes block of `model` as layout input: `{ blocks, entries, references, backRuns }`.
 *   blocks      the synthetic paragraphs (headings + one paragraph per note block), ordered after the whole document, in the section `sectionId`;
 *   entries     `{ blockId, noteId, kind: 'heading' | 'note', noteType }` per block, for tests and the accessibility mirror;
 *   references  run id of a reference in the body -> note id (the `referenceIds` of the notes);
 *   backRuns    run id of a back link -> note id;
 *   linkRuns    run id of a hyperlink inside a note -> its (allow-listed) href.
 * `options.ink` is the CSS colour of the markers and the back links (already contrast-checked, see `noteInkOnPaper`); empty keeps the text colour.
 */
export function buildReflowNotes(model, labelsInput, sectionId = '', options = {}) {
    const notes = Array.isArray(model?.notes) ? model.notes : Array.isArray(model?.Notes) ? model.Notes : [];
    if (notes.length === 0) {
        return EMPTY;
    }

    const labels = normalizeReflowNotesLabels(labelsInput);
    const ink = typeof options?.ink === 'string' ? options.ink : '';
    const bodyPx = bodyFontPx(model);
    const key = `${reflowNotesSignature(labels)}\u0002${sectionId}\u0002${ink}\u0002${bodyPx}`;
    let byKey = memo.get(notes);
    if (!byKey) {
        byKey = new Map();
        memo.set(notes, byKey);
    }

    const cached = byKey.get(key);
    if (cached) {
        return cached;
    }

    const built = createNotes(notes, labels, String(sectionId || ''), ink, bodyPx);
    byKey.set(key, built);
    return built;
}

/** The body size of the document in CSS px (the theme's point size x 96 / 72, 11 pt when it names none). */
function bodyFontPx(model) {
    const points = Number(model?.theme?.bodyFontSize ?? model?.theme?.BodyFontSize);
    return Math.round((Number.isFinite(points) && points > 0 ? points : 11) * 96 / 72 * 100) / 100;
}

function createNotes(notes, labels, sectionId, ink, bodyPx) {
    const blocks = [];
    const entries = [];
    const references = new Map();
    const backRuns = new Map();
    const linkRuns = new Map();
    if (paragraphCache.size > PARAGRAPH_CACHE_LIMIT) {
        paragraphCache.clear();
    }

    for (const [type, heading, offset] of [[FOOTNOTE, labels.footnotes, 0], [ENDNOTE, labels.endnotes, 100000]]) {
        const group = notes.filter(note => noteIdOf(note) && noteTypeOf(note) === type);
        if (group.length === 0) {
            continue;
        }

        const kind = type === ENDNOTE ? 'endnotes' : 'footnotes';
        const headingKey = `heading\u0001${kind}\u0001${heading}\u0001${sectionId}\u0001${bodyPx}`;
        let headingBlock = paragraphCache.get(headingKey);
        if (!headingBlock) {
            // Typography (phase 41 review): a heading is a quiet step above the body (about 1.15 x, bold) with room above it - the paragraph pipeline has no borders, so there is no rule over the block.
            headingBlock = createBlock(`${REFLOW_NOTES_PREFIX}heading:${kind}`, sectionId, NOTES_ORDER_BASE + offset, [{
                id: `${REFLOW_NOTES_PREFIX}heading:${kind}:text`,
                type: 'text',
                text: heading,
                marks: [{ type: 'bold' }, { type: 'fontSize', value: Math.round(bodyPx * 1.15 * 100) / 100 }],
            }], { alignment: 'left', lineSpacing: 1.1, spacingBefore: type === FOOTNOTE ? 24 : 18, spacingAfter: 6 });
            paragraphCache.set(headingKey, headingBlock);
        }

        blocks.push(headingBlock);
        entries.push({ blockId: headingBlock.id, noteId: '', kind: 'heading', noteType: type });

        group.forEach((note, noteIndex) => {
            const noteId = noteIdOf(note);
            for (const referenceId of Array.isArray(note.referenceIds) ? note.referenceIds : Array.isArray(note.ReferenceIds) ? note.ReferenceIds : []) {
                references.set(String(referenceId), noteId);
            }

            const cacheKey = `note\u0001${sectionId}\u0001${ink}\u0001${offset + noteIndex}\u0001${noteSignature(note)}`;
            let built = paragraphCache.get(cacheKey);
            if (!built) {
                built = createNoteParagraphs(note, type, sectionId, ink, NOTES_ORDER_BASE + offset + 1 + noteIndex * 20);
                paragraphCache.set(cacheKey, built);
            }

            blocks.push(...built.blocks);
            entries.push(...built.entries);
            backRuns.set(built.backId, noteId);
            for (const [runId, href] of built.links) {
                linkRuns.set(runId, href);
            }
        });
    }

    return Object.freeze({
        blocks: Object.freeze(blocks),
        entries: Object.freeze(entries),
        references,
        backRuns,
        linkRuns,
    });
}

// One paragraph per note block: the marker (first), the text, the back link (last, after the last paragraph).
function createNoteParagraphs(note, type, sectionId, ink, order) {
    const noteId = noteIdOf(note);
    const sources = noteBlocks(note).filter(block => Array.isArray(block?.content?.runs));
    const paragraphs = sources.length > 0 ? sources : [null];
    const backId = `${REFLOW_NOTES_PREFIX}${noteId}:back`;
    const blocks = [];
    const entries = [];
    const links = new Map();
    paragraphs.forEach((source, index) => {
        const blockId = `${REFLOW_NOTES_PREFIX}${noteId}:${index}`;
        const runs = [];
        if (index === 0) {
            runs.push(inkRun(`${blockId}:marker`, `${noteMarkerOf(note)} `, ink));
        }

        for (const [runIndex, run] of (source?.content?.runs || []).entries()) {
            const isText = String(run?.type || '').toLowerCase() === 'text';
            const text = isText ? String(run?.text ?? '') : createCanvasRunText(run);
            if (text === '') {
                continue;
            }

            // The marks of the run travel into the paragraph pipeline (decision DE-REFLOW-NOTES-RICH-INLINE): bold, italic, underline, scripts, a hyperlink (underlined like in the body) and
            // the rest of the formatting. A hyperlink the allow-list refuses loses its link mark and reads as plain text.
            const runId = `${blockId}:${String(run?.id || runIndex)}`;
            const href = noteRunHref(run);
            const marks = (Array.isArray(run?.marks) ? run.marks : []).filter(mark => href || (normalizeMarkType(mark?.type) !== 'link' && normalizeMarkType(mark?.type) !== 'hyperlink'));
            if (href) {
                links.set(runId, href);
            }

            runs.push({ id: runId, type: 'text', text, marks });
        }

        if (index === paragraphs.length - 1) {
            runs.push(inkRun(backId, BACK_LINK_TEXT, ink));
        }

        blocks.push(createBlock(blockId, sectionId, order + index, runs, { alignment: 'left', lineSpacing: 1.1, spacingAfter: 6 }));
        entries.push({ blockId, noteId, kind: 'note', noteType: type });
    });

    return Object.freeze({ blocks: Object.freeze(blocks), entries: Object.freeze(entries), backId, links });
}

// A bold run in the ink of the notes (the marker and the back link read as links to the reader's eye).
function inkRun(id, text, ink) {
    return { id, type: 'text', text, marks: ink ? [{ type: 'bold' }, { type: 'textColor', value: ink }] : [{ type: 'bold' }] };
}

function createBlock(id, sectionId, order, runs, paragraphProperties) {
    return {
        id,
        sectionId,
        type: 'paragraph',
        order,
        paragraphProperties,
        content: { type: 'paragraph', runs },
    };
}

/**
 * Marks the reference markers of a block as superscripts (and bold) so the reader can see - and tap - them: the paged page prints the same marker as
 * plain text. Returns the SAME block when it holds no reference; descends into table cells. Pure, memoizable by the caller.
 */
export function styleNoteReferences(block, ink = '') {
    if (!block || typeof block !== 'object') {
        return block;
    }

    // Memoized by block reference (and ink): a keystroke elsewhere keeps the styled block (and with it the layout cache entry and the content signature of the block).
    // (A table is not memoized: the interactive table flow edits cell structure in place, a stale answer would hide a new marker.)
    if (!Array.isArray(block?.content?.runs)) {
        return styleBlock(block, ink);
    }

    const known = styledBlocks.get(block);
    if (known && known.ink === ink) {
        return known.styled;
    }

    const styled = styleBlock(block, ink);
    styledBlocks.set(block, { ink, styled });
    return styled;
}

const styledBlocks = new WeakMap();

function styleBlock(block, ink) {
    const runs = block?.content?.runs;
    if (Array.isArray(runs)) {
        let changed = false;
        const next = runs.map(run => {
            if (String(run?.type || '') !== 'noteReference' || !run?.noteReference) {
                return run;
            }

            const marks = Array.isArray(run.marks) ? run.marks : [];
            const has = name => marks.some(mark => String(mark?.type || '').toLowerCase() === name);
            const wanted = [
                ...(has('superscript') ? [] : [{ type: 'superscript' }]),
                ...(has('bold') ? [] : [{ type: 'bold' }]),
                // noBreakGlue: the line breaker keeps the marker, the characters before it and the characters after it on ONE line (see line-breaker.mjs, glue clusters)
                ...(has('nobreakglue') ? [] : [{ type: 'noBreakGlue' }]),
                ...(ink && !has('textcolor') ? [{ type: 'textColor', value: ink }] : []),
            ];
            if (wanted.length === 0) {
                return run;
            }

            changed = true;
            return { ...run, marks: [...marks, ...wanted] };
        });
        return changed ? { ...block, content: { ...block.content, runs: next } } : block;
    }

    const rows = block?.content?.table?.rows;
    if (!Array.isArray(rows)) {
        return block;
    }

    let rowsChanged = false;
    const nextRows = rows.map(row => {
        const cells = Array.isArray(row?.cells) ? row.cells : [];
        let cellsChanged = false;
        const nextCells = cells.map(cell => {
            const cellBlocks = Array.isArray(cell?.blocks) ? cell.blocks : [];
            const styled = cellBlocks.map(item => styleNoteReferences(item, ink));
            if (styled.some((item, index) => item !== cellBlocks[index])) {
                cellsChanged = true;
                return { ...cell, blocks: styled };
            }

            return cell;
        });
        if (cellsChanged) {
            rowsChanged = true;
            return { ...row, cells: nextCells };
        }

        return row;
    });
    return rowsChanged ? { ...block, content: { ...block.content, table: { ...block.content.table, rows: nextRows } } } : block;
}

// ── the ink of the markers ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

/** `{ r, g, b }` (0..255) of a CSS colour the engine can meet: #rgb / #rrggbb / #rrggbbaa, rgb() / rgba(), color(srgb ...) and oklch(). Null for anything else (a keyword, var()). */
export function parseCssColor(css) {
    const text = String(css ?? '').trim().toLowerCase();
    if (!text) {
        return null;
    }

    const clamp = value => Math.max(0, Math.min(255, Math.round(value)));
    let match = /^#([0-9a-f]{3,8})$/.exec(text);
    if (match) {
        const hex = match[1];
        if (hex.length === 3 || hex.length === 4) {
            return { r: parseInt(hex[0] + hex[0], 16), g: parseInt(hex[1] + hex[1], 16), b: parseInt(hex[2] + hex[2], 16) };
        }

        if (hex.length === 6 || hex.length === 8) {
            return { r: parseInt(hex.slice(0, 2), 16), g: parseInt(hex.slice(2, 4), 16), b: parseInt(hex.slice(4, 6), 16) };
        }

        return null;
    }

    match = /^rgba?\(\s*([\d.]+)(%?)[\s,]+([\d.]+)(%?)[\s,]+([\d.]+)(%?)/.exec(text);
    if (match) {
        const channel = (value, percent) => (percent ? Number(value) * 2.55 : Number(value));
        return { r: clamp(channel(match[1], match[2])), g: clamp(channel(match[3], match[4])), b: clamp(channel(match[5], match[6])) };
    }

    match = /^color\(\s*srgb\s+([\d.]+)\s+([\d.]+)\s+([\d.]+)/.exec(text);
    if (match) {
        return { r: clamp(Number(match[1]) * 255), g: clamp(Number(match[2]) * 255), b: clamp(Number(match[3]) * 255) };
    }

    match = /^oklch\(\s*([\d.]+)(%?)\s+([\d.]+)\s+([\d.]+)(?:deg)?/.exec(text);
    if (match) {
        const lightness = match[2] ? Number(match[1]) / 100 : Number(match[1]);
        const chroma = Number(match[3]);
        const hue = Number(match[4]) * Math.PI / 180;
        const a = chroma * Math.cos(hue);
        const b = chroma * Math.sin(hue);
        const l = (lightness + 0.3963377774 * a + 0.2158037573 * b) ** 3;
        const m = (lightness - 0.1055613458 * a - 0.0638541728 * b) ** 3;
        const s = (lightness - 0.0894841775 * a - 1.291485548 * b) ** 3;
        const linear = [4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s, -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s, -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s];
        const encode = value => 255 * (value <= 0.0031308 ? 12.92 * value : 1.055 * Math.max(0, value) ** (1 / 2.4) - 0.055);
        return { r: clamp(encode(linear[0])), g: clamp(encode(linear[1])), b: clamp(encode(linear[2])) };
    }

    return null;
}

/** WCAG relative luminance of `{ r, g, b }`. */
export function relativeLuminance(color) {
    const channel = value => {
        const unit = value / 255;
        return unit <= 0.03928 ? unit / 12.92 : ((unit + 0.055) / 1.055) ** 2.4;
    };
    return 0.2126 * channel(color.r) + 0.7152 * channel(color.g) + 0.0722 * channel(color.b);
}

/** WCAG contrast ratio of two colours (1 .. 21). */
export function contrastRatio(first, second) {
    const a = relativeLuminance(first);
    const b = relativeLuminance(second);
    return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
}

/**
 * The ink of the note markers and back links: `ink` (the canvas accent token, resolved by the engine) darkened - mixed toward black in 4 % steps - until it reads at `minRatio`
 * (4.5:1, WCAG AA text) against the paper. '' when the ink or the paper cannot be parsed: the markers keep the text colour, which always has the contrast.
 */
export function noteInkOnPaper(ink, paper = '#ffffff', minRatio = 4.5) {
    const color = parseCssColor(ink);
    const ground = parseCssColor(paper) || { r: 255, g: 255, b: 255 };
    if (!color) {
        return '';
    }

    let current = color;
    for (let step = 0; step <= 25 && contrastRatio(current, ground) < minRatio; step += 1) {
        const factor = Math.max(0, 1 - 0.04 * (step + 1));
        current = { r: Math.round(color.r * factor), g: Math.round(color.g * factor), b: Math.round(color.b * factor) };
    }

    return contrastRatio(current, ground) >= minRatio ? `rgb(${current.r}, ${current.g}, ${current.b})` : '';
}

/**
 * The tap targets of the galley: every reference marker of the body (`reference`) and every back link of the notes block (`back`), as page-space boxes, from the
 * text rectangles of the layout. `layout` is a text layout; `notes` is the `reflowNotes` meta the layout carries.
 */
export function buildNoteTargets(layout, notes) {
    const targets = [];
    if (!notes || (notes.references.size === 0 && notes.backRuns.size === 0 && !(notes.linkRuns?.size > 0))) {
        return targets;
    }

    for (const item of Array.isArray(layout?.textRects) ? layout.textRects : []) {
        const runId = String(item?.runId || '');
        if (!runId || !item.rect) {
            continue;
        }

        const reference = notes.references.get(runId);
        const back = reference === undefined ? notes.backRuns.get(runId) : undefined;
        const href = reference === undefined && back === undefined ? notes.linkRuns?.get(runId) : undefined;
        const noteId = reference ?? back ?? (href !== undefined ? '' : undefined);
        if (noteId === undefined) {
            continue;
        }

        targets.push({
            role: reference !== undefined ? 'reference' : back !== undefined ? 'back' : 'link',
            noteId,
            ...(href !== undefined ? { href } : {}),
            runId,
            blockId: String(item.blockId || ''),
            pageIndex: Number(item.pageIndex || 0) || 0,
            x: Number(item.rect.x) || 0,
            y: Number(item.rect.y) || 0,
            width: Number(item.rect.width) || 0,
            height: Number(item.rect.height) || 0,
        });
    }

    return targets;
}

/**
 * The target under a point of a page (layout units). The hit area is a TOUCH area, sized in CSS pixels whatever the text scale: every target counts as at least
 * `NOTE_TAP_MIN_BOX` (24) css px per axis around its centre, and a point within `NOTE_TAP_SLOP` (12) css px of that box still lands (`options.scale` converts the css px to layout units).
 * The slop never steals a tap: a point that is not on the marker itself but lies on the text of ANOTHER run (`options.textRects`, page-space rectangles with a `runId`) belongs to that text.
 * The target whose own rectangle holds the point wins, else the nearest centre. Null when there is none.
 */
export function findNoteTarget(targets, pageIndex, x, y, options = {}) {
    const scale = Math.max(0.01, Number(options?.scale) || 1);
    const markerSlop = NOTE_TAP_SLOP / scale;
    const minBox = NOTE_TAP_MIN_BOX / scale;
    const textRects = Array.isArray(options?.textRects) ? options.textRects : [];
    let best = null;
    let bestRank = Infinity;
    let bestDistance = Infinity;
    for (const target of Array.isArray(targets) ? targets : []) {
        if (Number(target.pageIndex) !== Number(pageIndex)) {
            continue;
        }

        // A hyperlink of the closing block is body text: it gets its own box grown to the 24 css px minimum and no slop (a finger next to it belongs to the text there). A marker keeps the slop.
        const slop = target.role === 'link' ? 0 : markerSlop;
        const own = x >= target.x && x <= target.x + target.width && y >= target.y && y <= target.y + target.height;
        const width = Math.max(target.width, minBox);
        const height = Math.max(target.height, minBox);
        const left = target.x + target.width / 2 - width / 2;
        const top = target.y + target.height / 2 - height / 2;
        const dx = Math.max(left - x, 0, x - (left + width));
        const dy = Math.max(top - y, 0, y - (top + height));
        if (!own && (dx > slop || dy > slop)) {
            continue;
        }

        if (!own && textRects.some(item => Number(item.pageIndex) === Number(pageIndex) && String(item.runId || '') !== target.runId && pointInRect(item, x, y))) {
            continue;
        }

        const rank = own ? 0 : 1;
        const distance = Math.hypot(x - (target.x + target.width / 2), y - (target.y + target.height / 2));
        if (rank < bestRank || (rank === bestRank && distance < bestDistance)) {
            best = target;
            bestRank = rank;
            bestDistance = distance;
        }
    }

    return best;
}

function pointInRect(rect, x, y) {
    const box = rect.rect || rect;
    return x >= box.x && x <= box.x + box.width && y >= box.y && y <= box.y + box.height;
}

/** Whether a point of a page lies inside the closing notes block (its paragraphs' rectangles, `blocks` = `{ pageIndex, x, y, width, height }`). */
export function pointInNotesBlock(blocks, pageIndex, x, y) {
    return (Array.isArray(blocks) ? blocks : []).some(block => Number(block.pageIndex) === Number(pageIndex) && pointInRect(block, x, y));
}

/** The offset just AFTER the reference run `runId` in `block` (the layout's offset space), or null when the block holds no such run. */
export function offsetAfterReference(block, runId) {
    let cursor = 0;
    for (const run of Array.isArray(block?.content?.runs) ? block.content.runs : []) {
        cursor += createCanvasRunText(run).length;
        if (String(run?.id || '') === String(runId)) {
            return cursor;
        }
    }

    return null;
}

/**
 * The note reference the caret has JUST PASSED: a collapsed caret at the end of a reference marker (or inside it). `block` is the model block of the caret. Null otherwise - a caret
 * BEFORE a marker is not "on" it (the key that opens a note must not fire for the word that follows). Offsets follow the layout's offset space (the display text of every run).
 */
export function noteReferenceAtOffset(block, offset) {
    const runs = Array.isArray(block?.content?.runs) ? block.content.runs : [];
    const caret = Number(offset) || 0;
    let cursor = 0;
    for (const run of runs) {
        const length = createCanvasRunText(run).length;
        if (String(run?.type || '') === 'noteReference' && run?.noteReference?.noteId && length > 0 && caret > cursor && caret <= cursor + length) {
            return { noteId: String(run.noteReference.noteId), runId: String(run.id || ''), blockId: String(block.id || '') };
        }

        cursor += length;
    }

    return null;
}
