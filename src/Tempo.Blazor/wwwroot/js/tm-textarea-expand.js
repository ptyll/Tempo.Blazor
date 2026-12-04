// TmTextArea AllowExpand: carries the caret between the inline textarea and the fullscreen one. Blazor cannot read or set a
// textarea's selection, so the component asks this module on open (getSelection of the inline field, setSelection on the big one)
// and on close (the other way round). Every export tolerates a missing/detached element: it answers null/false, never throws.

/**
 * @param {HTMLTextAreaElement|null|undefined} element
 * @returns {{start:number,end:number,value:string}|null} the selection range plus the live text (an edit the browser has not yet committed through `change`), or null when the element has none to report
 */
export function getSelection(element) {
    if (!element || typeof element.selectionStart !== 'number' || typeof element.selectionEnd !== 'number') return null;
    return { start: element.selectionStart, end: element.selectionEnd, value: typeof element.value === 'string' ? element.value : '' };
}

/**
 * Focuses the element and restores a selection, clamped to the current text so a value that shrank in between cannot throw.
 * A null range only focuses (the caret then sits where the browser puts it).
 * @param {HTMLTextAreaElement|null|undefined} element
 * @param {number|null} [start]
 * @param {number|null} [end]
 * @returns {boolean} whether the element was focused
 */
export function setSelection(element, start, end) {
    if (!element || typeof element.focus !== 'function') return false;
    try { element.focus({ preventScroll: true }); } catch { element.focus(); }
    if (typeof start === 'number' && typeof end === 'number' && typeof element.setSelectionRange === 'function') {
        const length = typeof element.value === 'string' ? element.value.length : Math.max(start, end);
        const s = Math.max(0, Math.min(start, length));
        const e = Math.max(s, Math.min(end, length));
        try { element.setSelectionRange(s, e); } catch { /* an element that cannot hold a selection keeps its caret */ }
    }
    return true;
}

const shortcuts = new WeakMap();

/**
 * Listens for Ctrl+Shift+F on the textarea and reports it to .NET. Only this chord is swallowed (preventDefault), so a browser or
 * extension binding of it cannot fire next to the expand; every other key is left alone and never costs a round trip.
 * Idempotent per element: attaching again replaces the .NET reference.
 * @param {HTMLElement|null|undefined} element
 * @param {{invokeMethodAsync: (name: string) => Promise<unknown>}} dotNetRef
 */
export function attachShortcut(element, dotNetRef) {
    if (!element || typeof element.addEventListener !== 'function') return;
    detachShortcut(element);
    const handler = event => {
        if (!event.ctrlKey || !event.shiftKey || event.altKey || event.metaKey) return;
        if (typeof event.key !== 'string' || event.key.toLowerCase() !== 'f') return;
        event.preventDefault();
        try {
            Promise.resolve(dotNetRef.invokeMethodAsync('OnExpandShortcut')).catch(() => { /* a closing circuit */ });
        } catch { /* a disposed reference */ }
    };
    shortcuts.set(element, handler);
    element.addEventListener('keydown', handler);
}

/** @param {HTMLElement|null|undefined} element */
export function detachShortcut(element) {
    if (!element) return;
    const handler = shortcuts.get(element);
    if (!handler) return;
    shortcuts.delete(element);
    element.removeEventListener('keydown', handler);
}
