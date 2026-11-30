// The jobs of a floating panel's BODY that CSS and Blazor cannot do (redesign 146c7e1b, phase 40):
//   * the initial focus `FirstControl` (decision DE-FLOATING-PANEL-INITIAL-FOCUS): Blazor cannot query the DOM of a RenderFragment it does not own,
//     so the panel asks the module for the first enabled, visible form control of its body;
//   * whether the last input was the keyboard (`lastInputWasKeyboard`): the popover of a form field opens whenever the caret enters a field, so a reader who walks the fields
//     with Tab must keep the keyboard in the canvas - the host publishes the modality as data-last-input (document-editor-canvas/input/focus-modality.mjs);
//   * the scroll cue (the page layout panel, the tallest one): the body publishes `data-scroll-start` / `data-scroll-end` so the stylesheet can fade the
//     edge that still hides content - the block-axis sibling of side-panel-tabs.mjs, which does the same for the inline axis of the inspector tabs.

// Form controls only. A button, a link or the header's close button is never "the first control": the panel's X must not take the focus of a form.
// A file input is not an editor to type into (focusing it only paints a ring on a browse button).
export const FIRST_CONTROL_SELECTOR = 'input:not([type="hidden"]):not([type="file"]):not([disabled]), select:not([disabled]), textarea:not([disabled]), [contenteditable="true"]';

const SUBPIXEL = 1;
const attached = new WeakMap();

/**
 * Whether the last input of the editor the panel belongs to was the keyboard (Tab / arrows through the fields). The lookup is scoped to the closest editor root (a page can hold
 * several editors); outside one it falls back to a canvas host only. False when nothing was seen (a script moved the selection).
 */
export function lastInputWasKeyboard(body) {
    const root = body?.closest?.('.tm-document-editor');
    const host = root
        ? root.querySelector?.('[data-last-input]')
        : body?.ownerDocument?.querySelector?.('.tm-document-canvas-engine-host[data-last-input]');
    return host?.getAttribute?.('data-last-input') === 'keyboard';
}

/** Whether the editor the panel belongs to resolved the PHONE layout (data-layout on its root). */
export function editorIsPhone(body) {
    return body?.closest?.('.tm-document-editor')?.getAttribute?.('data-layout') === 'mobile';
}

/**
 * FirstControlUnlessKeyboard asks this before it moves the focus: leave it alone after the keyboard (Tab / arrows walk the fields) and on a phone layout (a focused field opens the soft
 * keyboard, whose viewport resize used to close the popover again). The phone answer comes from the editor's layout, not from the sheet: a panel in the Auto layout opens as a
 * popover first and only flips to a sheet once the layout probe has measured.
 */
export function leavesTheFocusAlone(body) {
    return lastInputWasKeyboard(body) || editorIsPhone(body);
}

/** Which edges of a scrolling body still hide content (block axis: start = above, end = below). */
export function blockOverflowState({ scrollTop, clientHeight, scrollHeight }) {
    return {
        start: scrollTop > SUBPIXEL,
        end: scrollTop + clientHeight < scrollHeight - SUBPIXEL,
    };
}

function isUsable(control) {
    if (!control || control.disabled === true || control.hidden === true) {
        return false;
    }

    // A control with no layout box (display:none ancestor, a collapsed section) cannot take focus.
    const rects = typeof control.getClientRects === 'function' ? control.getClientRects() : [{}];
    return rects.length > 0;
}

/** Focuses the first enabled, visible form control inside `body`. Returns whether a control took the focus. */
export function focusFirstControl(body) {
    if (!body || typeof body.querySelectorAll !== 'function') {
        return false;
    }

    for (const control of body.querySelectorAll(FIRST_CONTROL_SELECTOR)) {
        if (isUsable(control)) {
            control.focus({ preventScroll: true });
            return true;
        }
    }

    return false;
}

function publish(body) {
    const state = blockOverflowState(body);
    body.setAttribute('data-scroll-start', state.start);
    body.setAttribute('data-scroll-end', state.end);
}

/** Starts publishing the overflow edges of `body` (idempotent). */
export function attachScrollCue(body) {
    if (!body || attached.has(body)) {
        return;
    }

    const onScroll = () => publish(body);
    body.addEventListener('scroll', onScroll, { passive: true });
    // The body can grow or shrink without a scroll (a localized label, a value that wraps, the window height): the cue follows the size of the body
    // AND of its children (the body is height-capped, so its own box does not change when its content does) - and a child added later joins the watch.
    let resizeObserver = null;
    let mutationObserver = null;
    if (typeof ResizeObserver === 'function') {
        resizeObserver = new ResizeObserver(onScroll);
        resizeObserver.observe(body);
        for (const child of Array.from(body.children ?? [])) {
            resizeObserver.observe(child);
        }

        if (typeof MutationObserver === 'function') {
            mutationObserver = new MutationObserver(records => {
                for (const record of records) {
                    for (const node of Array.from(record.addedNodes ?? [])) {
                        // an element only: a text node cannot be observed
                        if (node && (node.nodeType === undefined || node.nodeType === 1)) {
                            resizeObserver.observe(node);
                        }
                    }
                }

                onScroll();
            });
            mutationObserver.observe(body, { childList: true });
        }
    }

    attached.set(body, { onScroll, resizeObserver, mutationObserver });
    publish(body);
}

/** Stops the cue and removes its markers (idempotent). */
export function detachScrollCue(body) {
    const entry = body && attached.get(body);
    if (!entry) {
        return;
    }

    body.removeEventListener('scroll', entry.onScroll);
    entry.resizeObserver?.disconnect();
    entry.mutationObserver?.disconnect();
    body.removeAttribute('data-scroll-start');
    body.removeAttribute('data-scroll-end');
    attached.delete(body);
}
