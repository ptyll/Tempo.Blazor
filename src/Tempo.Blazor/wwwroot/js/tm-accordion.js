// The DOM order of the TmAccordion items, asked by the component only when its host reads it (OnItemToggled.Index,
// the ExpandedKeys snapshot, the single-mode "first expanded key wins" rule). Blazor reports the order of the items
// it parameterises during a render of the accordion, which misses a pure re-order of retained keyed items and an
// item next to a neighbour the diff skips; the browser always knows.

const DOCUMENT_POSITION_FOLLOWING = 4;

/**
 * The indexes of `elements` in document order. An element that is missing or no longer connected sorts after
 * every live one and keeps its relative place (the sort is stable), so the caller can still place it.
 * @param {Array<Element|null|undefined>} elements the roots of the items, in the order the component holds them
 * @returns {number[]} a permutation of 0..elements.length-1
 */
export function domOrder(elements) {
    const list = Array.isArray(elements) ? elements : [];
    const live = e => !!e && e.isConnected !== false;
    return list
        .map((element, index) => ({ element, index }))
        .sort((a, b) => {
            const aLive = live(a.element);
            const bLive = live(b.element);
            if (aLive !== bLive) return aLive ? -1 : 1;
            if (!aLive) return a.index - b.index;
            if (a.element === b.element) return a.index - b.index;
            const position = a.element.compareDocumentPosition(b.element);
            return (position & DOCUMENT_POSITION_FOLLOWING) ? -1 : 1;
        })
        .map(entry => entry.index);
}
