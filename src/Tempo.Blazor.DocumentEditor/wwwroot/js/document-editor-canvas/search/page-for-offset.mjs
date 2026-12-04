import { extractTextRects, rectOverlapsRange } from '../render/text-rects.mjs';

// Redesign 146c7e1b, phase 17 (DE-2.3): the page a find result sits on. The results list of the find panel prints "Page N" on every card, and the
// number must be the page "go to result" scrolls to - so it is read from the SAME rectangles (`extractTextRects`: the display list's text runs with
// their block id, [start, end) offsets and page index) with the SAME overlap rule (`rectOverlapsRange`, shared with `firstRectForMatch` in entry.mjs),
// never from a second layout model.
//
// The answer is the 1-based page NUMBER of the FIRST run that overlaps the match (the one go-to-result scrolls to). A block that is not laid out (an
// unknown id, or a page the progressive first layout has not reached yet) is `null` - the panel then prints no page rather than a guess. A block that
// is repeated on every page (a header or a footer) is on the first page it appears on, which is also where go-to-result lands.

/**
 * Builds a resolver over one render: the rectangles are indexed by block id ONCE, so a result set of thousands costs one pass plus a short scan per
 * result (a block has a handful of lines), not a scan of the whole display list per result.
 * @param {object} render The engine render (`{ displayList }`) - the same object `extractTextRects` reads.
 */
export function createPageResolver(render) {
    const byBlock = new Map();
    for (const rect of extractTextRects(render || {})) {
        if (!rect.blockId) {
            continue;
        }

        const list = byBlock.get(rect.blockId);
        if (list) {
            list.push(rect);
        } else {
            byBlock.set(rect.blockId, [rect]);
        }
    }

    return {
        /**
         * The 1-based page number of the match `[offset, offset + length)` of `blockId`, or `null` when the block has no laid-out text.
         * `length` defaults to one character.
         */
        resolve(blockId, offset, length = 1) {
            const id = String(blockId || '');
            const start = Number(offset);
            if (!id || !Number.isFinite(start) || start < 0) {
                return null;
            }

            const rects = byBlock.get(id);
            if (!rects || rects.length === 0) {
                return null;
            }

            // The layout's own rectangles (the fallback of extractTextRects) carry NO offsets: they only say which pages the block is on. One page is an
            // answer; several pages cannot place an offset, and the first page would be a guess - null.
            if (!rects.some(rect => rect.end > rect.start)) {
                const pages = new Set(rects.map(rect => rect.pageIndex));
                return pages.size === 1 ? rects[0].pageIndex + 1 : null;
            }

            const span = Math.max(Number(length) || 0, 1);
            const hit = rects.find(rect => rectOverlapsRange(rect, id, start, start + span));
            if (hit) {
                return hit.pageIndex + 1;
            }

            // No run overlaps the match (it sits in a gap between runs, or past the end of the block): the line before it, else the first one.
            let best = rects[0];
            for (const rect of rects) {
                if (rect.start <= start && (best.start > start || rect.start > best.start)) {
                    best = rect;
                }
            }

            return best.pageIndex + 1;
        },
    };
}

/** One-shot form of {@link createPageResolver}: the 1-based page number of the match, or `null`. */
export function resolvePageForOffset(render, blockId, offset, length = 1) {
    return createPageResolver(render).resolve(blockId, offset, length);
}

/**
 * Resolves a batch of `{ blockId, offset, length }` requests in order (one index for the whole batch); a malformed request is `null`.
 * @returns {Array<number|null>}
 */
export function resolvePagesForRequests(render, requests) {
    const resolver = createPageResolver(render);
    return (Array.isArray(requests) ? requests : []).map(request =>
        request && typeof request === 'object' ? resolver.resolve(request.blockId, request.offset, request.length) : null);
}
