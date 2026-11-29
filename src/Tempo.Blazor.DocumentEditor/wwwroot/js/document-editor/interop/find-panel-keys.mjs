// The two things the find panel needs from the browser that CSS and Blazor cannot do:
//
//   1. F3 / Shift+F3 step to the next / previous result. The browser answers F3 with its OWN find bar, and a Blazor handler cannot cancel the default of one
//      key only (`@onkeydown:preventDefault` is decided at render time, for every key) - so the key is cancelled here and the step is handed to the component.
//      NOTE: the handler also calls stopPropagation - the editor shell listens for keys on its root, and one press must be one step. A host that listens
//      for F3 ABOVE the panel therefore never sees it while the focus is inside the panel (a held key is cancelled but steps once: `event.repeat`).
//   3. `scroll-padding-block-end` on that scroller = the height of the sticky Replace footer, so a result the keyboard focus scrolls into view stops above
//      the footer instead of under it (the browser counts a card under a sticky element as "visible"; `scroll-margin` on the card does not change that test,
//      only where a scroll that happens ends - the padding of the scrollport does).
//   2. `data-short-frame` on the panel root: true while the scroller the panel sits in is shorter than 16rem. A sticky Replace footer in such a frame would
//      take over most of the visible panel, so the stylesheet lets it scroll with the content there (a container query cannot answer this: the scroller
//      is OUTSIDE the panel and its height is not the panel's).

const attached = new WeakMap();

/** 16rem at the default 16px root: below this a sticky footer would cover most of the panel (the demo's bounded frame at a 1000 px screen leaves ~300 px and keeps it sticky). */
export const SHORT_FRAME_PX = 256;

/** Whether a scroller of this height (px) is a short frame. An unmeasured (0 / NaN) height is not short. */
export function isShortFrame(clientHeight) {
    const height = Number(clientHeight);
    return Number.isFinite(height) && height > 0 && height < SHORT_FRAME_PX;
}

/** 1 for F3, -1 for Shift+F3, 0 for everything else (a modified F3 belongs to the browser or the OS). */
export function findStepDirection(event) {
    if (!event || event.key !== 'F3' || event.ctrlKey || event.altKey || event.metaKey) {
        return 0;
    }

    return event.shiftKey ? -1 : 1;
}

function defaultFindScroller(root) {
    const view = root?.ownerDocument?.defaultView;
    let node = root?.parentElement || null;
    while (node && view) {
        const overflow = view.getComputedStyle(node).overflowY;
        if (overflow === 'auto' || overflow === 'scroll') {
            return node;
        }

        node = node.parentElement;
    }

    return null;
}

/**
 * Listens for F3 / Shift+F3 on the panel root and publishes `data-short-frame`. `dotNetRef.OnFindStepKeyAsync(direction)` is the component's step. One
 * session per root: attaching again replaces the previous one. `env` is a test seam (`findScroller`, `createResizeObserver`).
 */
export function attachFindKeys(root, dotNetRef, env = {}) {
    if (!root || typeof root.addEventListener !== 'function' || !dotNetRef) {
        return;
    }

    detachFindKeys(root);
    const handler = event => {
        const direction = findStepDirection(event);
        if (direction === 0) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        if (event.repeat) {
            return;
        }

        // The component may be gone by the time the answer arrives: the key was still ours to cancel, so a failed call is not an error.
        Promise.resolve(dotNetRef.invokeMethodAsync('OnFindStepKeyAsync', direction)).catch(() => {});
    };
    root.addEventListener('keydown', handler);

    const session = { handler, observer: null, scroller: null };
    const findScroller = env.findScroller || defaultFindScroller;
    const createObserver = env.createResizeObserver || (typeof ResizeObserver === 'function' ? callback => new ResizeObserver(callback) : null);
    const scroller = findScroller(root);
    if (scroller && createObserver && typeof root.setAttribute === 'function') {
        const footer = root.querySelector?.('.tm-document-find-panel__footer') || null;
        const publish = () => {
            const short = isShortFrame(scroller.clientHeight);
            root.setAttribute('data-short-frame', short ? 'true' : 'false');
            // A sticky footer covers the end of the scroller; a static one (short frame) scrolls with the content and covers nothing.
            if (scroller.style) {
                scroller.style.scrollPaddingBlockEnd = !short && footer && footer.offsetHeight > 0 ? `${footer.offsetHeight}px` : '';
            }
        };
        publish();
        session.scroller = scroller;
        session.observer = createObserver(publish);
        session.observer.observe(scroller);
        if (footer) {
            session.observer.observe(footer);
        }
    }

    attached.set(root, session);
}

/** Removes the listener and the frame observer of a root; a root that was never attached is a no-op. */
export function detachFindKeys(root) {
    if (!root) {
        return;
    }

    const session = attached.get(root);
    if (session) {
        root.removeEventListener('keydown', session.handler);
        if (session.observer) {
            session.observer.disconnect();
            root.removeAttribute?.('data-short-frame');
            if (session.scroller?.style) {
                session.scroller.style.scrollPaddingBlockEnd = '';
            }
        }

        attached.delete(root);
    }
}
