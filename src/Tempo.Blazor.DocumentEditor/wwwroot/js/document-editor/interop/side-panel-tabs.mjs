// The text tabs of the desktop inspector sit on ONE row that scrolls sideways when the inspector is too narrow for four labels (Properties,
// Comments, Revisions, Versions). Two jobs live here, both because CSS cannot do them:
//   * a tab activated from CODE (a review-summary button, find, Ctrl+Shift+...) must end up inside the scroller, not hidden past its edge;
//   * the row publishes `data-overflow-start` / `data-overflow-end` so the stylesheet can fade the edge that still hides tabs.
// The Blazor side calls syncTabScroller after every render of the tab bar, so an ActiveTab change from any source lands here.

const TAB_SELECTOR = '[role="tab"][aria-selected="true"]';
const EDGE_MARGIN = 8;
const attached = new WeakMap();

/** The scrollLeft that brings a tab (start / end measured from the scroller's content origin) inside the scroller, moving it as little as possible. */
export function scrollLeftForTab({ scrollLeft, clientWidth, tabStart, tabEnd }) {
    if (tabEnd - tabStart + 2 * EDGE_MARGIN >= clientWidth) {
        return Math.max(0, tabStart - EDGE_MARGIN);
    }

    if (tabStart - EDGE_MARGIN < scrollLeft) {
        return Math.max(0, tabStart - EDGE_MARGIN);
    }

    if (tabEnd + EDGE_MARGIN > scrollLeft + clientWidth) {
        return tabEnd - clientWidth + EDGE_MARGIN;
    }

    return scrollLeft;
}

/**
 * How far a scroller has moved from its INLINE START, whatever the direction. A right-to-left scroller starts at its right edge and reports
 * `scrollLeft` as 0 at rest and NEGATIVE values as it moves left - the standard model of every engine the editor supports (Chromium 85+, Firefox,
 * Safari); the legacy Blink / WebKit models that reported positive values are NOT supported, so the magnitude is taken here, nothing more.
 * Reading the raw value made a scrolled RTL row look "at the start" and hid the cue for the side that still held tabs.
 */
export function inlineScrollOffset(scrollLeft, rtl = false) {
    return rtl ? Math.abs(scrollLeft) : scrollLeft;
}

/** The `scrollLeft` that puts a scroller `offset` from its inline start (the inverse of {@link inlineScrollOffset}). */
export function scrollLeftForOffset(offset, rtl = false) {
    return rtl ? -offset : offset;
}

/**
 * Which sides of a scroller still hide content. `start` / `end` are LOGICAL (inline start / inline end): in a right-to-left row `start` is the right
 * edge, and the stylesheet mirrors its fade with `:dir(rtl)`.
 */
export function overflowState({ scrollLeft, clientWidth, scrollWidth, rtl = false }) {
    const offset = inlineScrollOffset(scrollLeft, rtl);
    return {
        start: offset > 1,
        end: offset + clientWidth < scrollWidth - 1,
    };
}

// The direction of a row is read from the computed style ONCE per render / resize and kept: a scroll event fires every frame and must not force a style read.
const directions = new WeakMap();

function readDirection(list) {
    const view = list.ownerDocument?.defaultView;
    const direction = view?.getComputedStyle?.(list)?.direction ?? list.dir ?? '';
    const rtl = String(direction).toLowerCase() === 'rtl';
    directions.set(list, rtl);
    return rtl;
}

function isRtl(list, refresh = false) {
    return refresh || !directions.has(list) ? readDirection(list) : directions.get(list);
}

/**
 * Whether the row must drop the count badges out of its layout (`data-tabs-overflow`). The badges go ONLY when the row really overflows with them
 * shown, and come back only when the row has grown to the width it measured at that moment: hiding the badges removes the overflow, so a rule that
 * re-measured the hidden state would flip them back and forth. `previous` is the state kept by the caller ({ compact, fullWidth }).
 */
export function nextTabsCompact(previous, { clientWidth, scrollWidth }) {
    if (!previous?.compact) {
        return scrollWidth > clientWidth + 1
            ? { compact: true, fullWidth: scrollWidth }
            : { compact: false, fullWidth: 0 };
    }

    return clientWidth >= previous.fullWidth
        ? { compact: false, fullWidth: 0 }
        : previous;
}

const compactStates = new WeakMap();

function publishOverflow(list, refreshDirection = false) {
    const compact = nextTabsCompact(compactStates.get(list), list);
    compactStates.set(list, compact);
    list.setAttribute('data-tabs-overflow', compact.compact);
    const rtl = isRtl(list, refreshDirection);
    // The stylesheet keys the mirrored fade on this attribute (and on :dir(rtl) as well, for a row the script has not reached yet).
    list.setAttribute('data-tabs-dir', rtl ? 'rtl' : 'ltr');
    const state = overflowState({ scrollLeft: list.scrollLeft, clientWidth: list.clientWidth, scrollWidth: list.scrollWidth, rtl });
    list.setAttribute('data-overflow-start', state.start);
    list.setAttribute('data-overflow-end', state.end);
}

/** Scrolls the active tab of the row into view (horizontally, inside the row only) and refreshes the overflow cue. */
export function syncTabScroller(list) {
    if (!list) {
        return;
    }

    const tab = list.querySelector(TAB_SELECTOR);
    if (tab) {
        // Everything is measured from the inline START (the left edge in LTR, the right edge in RTL), so one rule serves both directions.
        const rtl = isRtl(list, true);
        const listRect = list.getBoundingClientRect();
        const tabRect = tab.getBoundingClientRect();
        const offset = inlineScrollOffset(list.scrollLeft, rtl);
        const tabStart = (rtl ? listRect.right - tabRect.right : tabRect.left - listRect.left) + offset;
        const next = scrollLeftForTab({
            scrollLeft: offset,
            clientWidth: list.clientWidth,
            tabStart,
            tabEnd: tabStart + tabRect.width,
        });
        if (next !== offset) {
            list.scrollLeft = scrollLeftForOffset(next, rtl);
        }
    }

    publishOverflow(list, true);
}

export function attachTabScroller(list) {
    if (!list || attached.has(list)) {
        return;
    }

    const onScroll = () => publishOverflow(list);
    const onResize = () => publishOverflow(list, true);
    list.addEventListener('scroll', onScroll, { passive: true });
    // The inspector can be resized (or a label localized longer) without a scroll: the cue follows the width too.
    const observer = typeof ResizeObserver === 'function' ? new ResizeObserver(onResize) : null;
    observer?.observe(list);
    attached.set(list, { onScroll, observer });
}

export function detachTabScroller(list) {
    const entry = list && attached.get(list);
    if (!entry) {
        return;
    }

    list.removeEventListener('scroll', entry.onScroll);
    entry.observer?.disconnect();
    attached.delete(list);
    compactStates.delete(list);
    directions.delete(list);
}
