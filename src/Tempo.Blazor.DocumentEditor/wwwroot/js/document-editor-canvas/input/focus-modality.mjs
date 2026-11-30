// Focus modality of the canvas region (redesign 146c7e1b, phase 18).
//
// The engine's hidden textarea is a text field, so :focus-visible ALWAYS matches it and a :focus-within ring on the page painted after every mouse
// click into the document. The ring belongs to a focus that arrived from the keyboard (Tab into the region): this module tracks the modality of the
// last input at the document level (the Tab keydown happens on the PREVIOUS element, outside the host) and publishes it, at the moment the textarea
// receives the focus, as data-focus-visible="true" on the host. The marker is read once per focus - typing after a click never makes the ring appear.

const MODIFIER_KEYS = new Set(['Shift', 'Control', 'Alt', 'Meta', 'AltGraph', 'CapsLock', 'OS']);

export function attachFocusModality({ document: doc, host, input } = {}) {
    if (!doc || !host || !input || typeof doc.addEventListener !== 'function') {
        return { destroy() {} };
    }

    // null = no input seen yet (a script focused the page): not a keyboard focus.
    let modality = null;
    let destroyed = false;

    // Phase 40: the modality of the last input is also published on the host (data-last-input), written only when it CHANGES - typing is not a DOM write per key. A floating
    // panel that opens while the reader walks the fields with Tab reads it before it moves the focus (floating-panel.mjs, decision DE-FLOATING-PANEL-INITIAL-FOCUS).
    const setModality = next => {
        if (modality === next) {
            return;
        }

        modality = next;
        host.setAttribute('data-last-input', next);
    };

    const onKeyDown = event => {
        if (MODIFIER_KEYS.has(String(event?.key || ''))) {
            return;
        }

        setModality('keyboard');
    };
    const onPointerDown = event => {
        setModality('pointer');
        // A click into the page while the textarea already has the focus fires no focus event, so the marker of an earlier keyboard focus would stay: the
        // reader switched to the mouse, the ring goes.
        if (event?.target && typeof host.contains === 'function' && host.contains(event.target)) {
            host.removeAttribute('data-focus-visible');
        }
    };
    const onFocus = () => {
        if (modality === 'keyboard') {
            host.setAttribute('data-focus-visible', 'true');
        } else {
            host.removeAttribute('data-focus-visible');
        }
    };
    const onBlur = () => host.removeAttribute('data-focus-visible');

    doc.addEventListener('keydown', onKeyDown, true);
    doc.addEventListener('pointerdown', onPointerDown, true);
    input.addEventListener('focus', onFocus);
    input.addEventListener('blur', onBlur);

    return {
        destroy() {
            if (destroyed) {
                return;
            }

            destroyed = true;
            doc.removeEventListener('keydown', onKeyDown, true);
            doc.removeEventListener('pointerdown', onPointerDown, true);
            input.removeEventListener('focus', onFocus);
            input.removeEventListener('blur', onBlur);
            host.removeAttribute('data-focus-visible');
            host.removeAttribute('data-last-input');
        },
    };
}
