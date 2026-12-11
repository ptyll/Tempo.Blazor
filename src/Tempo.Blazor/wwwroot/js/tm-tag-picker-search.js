// Cancels the browser's form-submit default for Enter inside TmTagPicker's AllowCreate search field.
//
// WHY a module instead of `@onkeydown:preventDefault`: that directive is a RENDER-TIME boolean, so a
// static `true` would also swallow Tab, and a delayed flag (the previous DateStrip-style hack) only
// arms on the *next* keydown — the first Enter in a host <form> still submits. A named helper that
// preventDefaults Enter only is the pattern the repo already uses for chord-scoped defaults
// (tm-email-save-shortcut.js, chat.js composer). Blazor's `@onkeydown` still runs (this listener
// never stops propagation) so ArrowDown/Up/Enter keep driving the combobox.
//
// The listener is attached in the CAPTURE phase on the search input so it runs before the browser
// decides to submit the enclosing form. IME composition (isComposing / keyCode 229) is left alone
// so a composing Enter can finish, matching the composer Enter guard.
//
// One listener per ELEMENT (a WeakMap keyed by the input), not one global slot: two pickers can be
// on one page, and disposing one of them must not disarm the other. attach is idempotent.

const attached = new WeakMap();

function isSubmitEnter(event) {
    if (!event || event.key !== 'Enter') return false;
    if (event.isComposing || event.keyCode === 229) return false;
    return true;
}

function onKeyDown(event) {
    if (isSubmitEnter(event) && typeof event.preventDefault === 'function') {
        event.preventDefault();
    }
}

/**
 * Attaches the Enter-only `preventDefault` to a search input. Idempotent for the same element: a
 * re-render must not stack listeners.
 * @param {Element|null|undefined} element The search input.
 * @returns {boolean} True when the element is guarded.
 */
export function attachEnterGuard(element) {
    if (!element || typeof element.addEventListener !== 'function') {
        return false;
    }

    if (attached.has(element)) {
        return true;
    }

    element.addEventListener('keydown', onKeyDown, true);
    attached.set(element, onKeyDown);
    return true;
}

/**
 * Removes THIS element's listener (picker close / disposal). Safe to call when nothing is attached,
 * and it never touches another picker's guard.
 * @param {Element|null|undefined} element The search input the listener was attached to.
 * @returns {boolean} True when a listener was removed.
 */
export function detachEnterGuard(element) {
    if (!element) {
        return false;
    }

    const handler = attached.get(element);
    if (!handler) {
        return false;
    }

    element.removeEventListener('keydown', handler, true);
    attached.delete(element);
    return true;
}

/**
 * Test hook: whether this element is currently guarded.
 * @param {Element|null|undefined} element The search input.
 * @returns {boolean} True when a listener is attached to the element.
 */
export function isEnterGuardAttached(element) {
    return !!element && attached.has(element);
}
