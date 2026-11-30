// Brings the option a listbox names through aria-activedescendant into the view of its scroller, without moving a row that is already visible
// ("nearest") and without ever scrolling the page: their focus stays in an input, so the browser never scrolls the option itself, and
// element.scrollIntoView would also drag every scrollable ancestor up to the document along. Shared by TokenAutocomplete and TmCommandPalette.

/**
 * The nearest ancestor that actually scrolls vertically; the document's own scroller never counts.
 * @param {Element} element
 * @returns {Element|null}
 */
function nearestScroller(element) {
    const view = typeof getComputedStyle === 'function' ? getComputedStyle : null;
    if (!view) return null;
    for (let node = element.parentElement; node; node = node.parentElement) {
        if (node.tagName === 'BODY' || node.tagName === 'HTML') return null;
        const overflowY = view(node).overflowY;
        if ((overflowY === 'auto' || overflowY === 'scroll' || overflowY === 'overlay') && node.scrollHeight > node.clientHeight) {
            return node;
        }
    }
    return null;
}

/**
 * @param {string} id the id of the option
 * @param {Document|ShadowRoot|null} [root] where to look the id up; the document by default
 * @returns {boolean} whether the option was found and a scroller was moved (or already showed it)
 */
export function scrollOptionIntoView(id, root) {
    const scope = root ?? (typeof document !== 'undefined' ? document : null);
    if (!scope || !id) return false;
    const element = scope.getElementById ? scope.getElementById(id) : null;
    if (!element) return false;
    const scroller = nearestScroller(element);
    if (!scroller) return false;

    const style = getComputedStyle(scroller);
    const padTop = parseFloat(style.scrollPaddingTop) || 0;
    const padBottom = parseFloat(style.scrollPaddingBottom) || 0;
    const box = element.getBoundingClientRect();
    const view = scroller.getBoundingClientRect();
    const top = view.top + (scroller.clientTop || 0) + padTop;
    const bottom = view.top + (scroller.clientTop || 0) + scroller.clientHeight - padBottom;

    if (box.top < top) {
        scroller.scrollTop -= top - box.top;
    } else if (box.bottom > bottom) {
        // an option taller than the view shows its top
        scroller.scrollTop += Math.min(box.bottom - bottom, box.top - top);
    }
    return true;
}
