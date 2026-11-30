// Redesign 146c7e1b, phase 31 (decision DE-PHONE-READING-REFLOW): the reader's place in a reflowed document.
//
// A reflow lays the text out again when the column changes (a rotation, a resize, the text size, the way in and out of Fit page), and page + fraction
// (what the paged fit uses) means nothing across that change: another width puts the same paragraph on another page. The place is therefore the BLOCK at
// the top of the view and how far down that block the top edge is - a fraction of the block's whole height (a paragraph that continues on the next page
// is one extent), so a block that wraps to more lines still maps to about the same place in its text.
//
// Everything here is pure geometry over the layout the engine already has (`displayList.layout.blocks`, `displayList.pages`); the engine reads the DOM
// (the scroller, the root) and applies the result.

/** The CSS top of every page inside the engine root, from the page heights, the text scale, the gap between pages and the root's block padding. */
export function pageTopsOf(pages, scale = 1, gap = 0, padding = 0) {
    const tops = [];
    let cursor = Math.max(0, Number(padding) || 0);
    for (const page of Array.isArray(pages) ? pages : []) {
        tops.push(cursor);
        cursor += Math.max(0, Number(page?.height) || 0) * (Number(scale) || 1) + Math.max(0, Number(gap) || 0);
    }

    return tops;
}

// The fragments a reader can be "at": real boxes with a block id (the container of a table is its cells' business). Layout order.
function readableFragments(blocks) {
    return (Array.isArray(blocks) ? blocks : []).filter(block => block
        && block.blockId
        && block.type !== 'table'
        && Number(block.rect?.height) > 0);
}

function extentOf(fragments, blockId) {
    const own = fragments
        .filter(fragment => fragment.blockId === blockId)
        .sort((left, right) => (Number(left.pageIndex) || 0) - (Number(right.pageIndex) || 0) || (Number(left.rect.y) || 0) - (Number(right.rect.y) || 0));
    return { own, total: own.reduce((sum, fragment) => sum + Number(fragment.rect.height), 0) };
}

/**
 * The anchor of `offsetY` (CSS px below the top edge of the engine root): `{ blockId, fraction, leadPx }` or null when there is nothing to anchor to.
 * `leadPx` is the gap between the view edge and the block when the block starts BELOW it (the top of the document), so a restore at the top of the document
 * does not scroll the first line up under a sticky ribbon.
 */
export function captureBlockAnchor({ blocks, pages, scale = 1, gap = 0, padding = 0, offsetY = 0 }) {
    const fragments = readableFragments(blocks);
    if (fragments.length === 0) {
        return null;
    }

    const tops = pageTopsOf(pages, scale, gap, padding);
    const factor = Number(scale) || 1;
    const y = Number(offsetY) || 0;
    // The first fragment, in reading order, whose bottom is below the view edge.
    let found = null;
    for (const fragment of fragments) {
        const top = (tops[Number(fragment.pageIndex) || 0] ?? 0) + Number(fragment.rect.y) * factor;
        const bottom = top + Number(fragment.rect.height) * factor;
        if (bottom > y + 0.5) {
            found = { fragment, top };
            break;
        }
    }

    const fragment = found?.fragment || fragments[fragments.length - 1];
    const top = found ? found.top : ((tops[Number(fragment.pageIndex) || 0] ?? 0) + Number(fragment.rect.y) * factor);
    const { own, total } = extentOf(fragments, fragment.blockId);
    let before = 0;
    for (const item of own) {
        if (item === fragment) {
            break;
        }

        before += Number(item.rect.height);
    }

    const inside = found ? Math.max(0, Math.min(Number(fragment.rect.height), (y - top) / factor)) : Number(fragment.rect.height);
    return {
        blockId: fragment.blockId,
        fraction: total > 0 ? Math.max(0, Math.min(1, (before + inside) / total)) : 0,
        leadPx: found && top > y ? Math.round((top - y) * 100) / 100 : 0,
    };
}

/** Where (CSS px below the top edge of the engine root) the anchor is in a layout; null when the block is not laid out (yet). */
export function resolveBlockAnchor({ blocks, pages, scale = 1, gap = 0, padding = 0 }, anchor) {
    if (!anchor || !anchor.blockId) {
        return null;
    }

    const fragments = readableFragments(blocks);
    const { own, total } = extentOf(fragments, anchor.blockId);
    if (own.length === 0 || total <= 0) {
        return null;
    }

    const tops = pageTopsOf(pages, scale, gap, padding);
    const factor = Number(scale) || 1;
    let remaining = Math.max(0, Math.min(1, Number(anchor.fraction) || 0)) * total;
    for (const fragment of own) {
        const height = Number(fragment.rect.height);
        if (remaining <= height || fragment === own[own.length - 1]) {
            const y = (tops[Number(fragment.pageIndex) || 0] ?? 0) + (Number(fragment.rect.y) + Math.min(remaining, height)) * factor;
            return y - (Number(anchor.leadPx) || 0);
        }

        remaining -= height;
    }

    return null;
}

/** The 0-based page of the paged layout the block starts on (first fragment), or null. */
export function pageOfBlock(blocks, blockId) {
    let best = null;
    for (const block of Array.isArray(blocks) ? blocks : []) {
        if (block?.blockId === blockId) {
            const page = Number(block.pageIndex) || 0;
            best = best === null ? page : Math.min(best, page);
        }
    }

    return best;
}

/** The first readable block of a paged page (the anchor "go to page N" lands on in the reflow), or null for a page without text. */
export function firstBlockOfPage(blocks, pageIndex) {
    let best = null;
    for (const fragment of readableFragments(blocks)) {
        if ((Number(fragment.pageIndex) || 0) !== pageIndex) {
            continue;
        }

        if (best === null || Number(fragment.rect.y) < Number(best.rect.y)) {
            best = fragment;
        }
    }

    return best ? best.blockId : null;
}
