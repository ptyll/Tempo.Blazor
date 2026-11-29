// Phase 19 (fix round): the two-finger pinch of the canvas on a touch screen.
//
// ONE pinch implementation exists in the library - the shared core `pointer-gesture.js` (`attachPinch`); this module only wires it to the engine's own zoom
// command and never measures a finger itself (see docs/touch-interaction.md). The pinch is bound to the document scroll viewport for TOUCH pointers; the
// browser's own two-finger page zoom is blocked by the CSS (`touch-action: pan-x pan-y` on the viewport, one finger still scrolls) and by a non-passive
// touchmove guard. The helper reports the CUMULATIVE scale of the gesture; the engine's `pinchZoom` command multiplies the CURRENT zoom by the factor it is
// given, so the module sends the INCREMENT since the last frame, coalesced to one command per animation frame (a pinch emits a pointer move per finger
// per frame, and every command repaints). Any reader zoom switches the automatic fit off until "Automatic zoom" brings it back.

// The core helper next to the packaged static assets: _content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/view/ -> _content/Tempo.Blazor/js/.
const GESTURE_MODULE = '../../../../Tempo.Blazor/js/pointer-gesture.js';

async function loadGestureModule() {
    return import(new URL(GESTURE_MODULE, import.meta.url).href);
}

/**
 * @param {object} options
 * @param {Element} options.element the document scroll viewport
 * @param {Window} [options.view] the window (requestAnimationFrame)
 * @param {(commandId: string, argument: object) => unknown} options.execCommand the engine's command entry
 * @param {() => Promise<object>} [options.loadGesture] injectable loader of the core helper (tests)
 * @returns {Promise<() => void>} a detach, safe to call twice; a missing helper attaches nothing
 */
export async function attachCanvasPinch({ element, view = globalThis, execCommand, loadGesture = loadGestureModule }) {
    let gesture;
    try {
        gesture = await loadGesture();
    } catch {
        // Without the shared helper the canvas keeps its wheel / button zoom; no second pinch is written here.
        return () => {};
    }

    if (!element || typeof gesture?.attachPinch !== 'function') {
        return () => {};
    }

    const frame = view?.requestAnimationFrame?.bind(view) || globalThis.requestAnimationFrame?.bind(globalThis) || (callback => setTimeout(callback, 16));
    const cancelFrame = view?.cancelAnimationFrame?.bind(view) || globalThis.cancelAnimationFrame?.bind(globalThis) || clearTimeout;
    let carried = 1;      // the cumulative scale already sent to the engine
    let latest = 1;       // the cumulative scale the helper reported last
    let frameHandle = null;

    const flush = () => {
        frameHandle = null;
        if (!(latest > 0) || !Number.isFinite(latest) || latest === carried) {
            return;
        }

        const factor = latest / carried;
        carried = latest;
        execCommand('pinchZoom', {
            pinchScale: factor,
            scrollAnchor: { viewportTop: Number(element.scrollTop || 0) || 0 },
        });
    };

    // iOS Safari still runs the native two-finger page zoom with touch-action set: a non-passive guard blocks it while two fingers are down.
    const guard = event => {
        if ((event?.touches?.length || 0) >= 2) {
            event.preventDefault?.();
        }
    };
    element.addEventListener?.('touchmove', guard, { passive: false });
    // A marker for hosts' tests and diagnostics: the pinch is bound to this viewport.
    element.setAttribute?.('data-canvas-pinch', 'true');

    const pinch = gesture.attachPinch(element, {
        pointerTypes: ['touch'],
        wheel: false,            // ctrl+wheel (a trackpad pinch) is the engine's own handler
        touchAction: null,       // the CSS owns touch-action: pan-x pan-y
        captureSinglePointer: false,
        onStart() {
            carried = 1;
            latest = 1;
        },
        onChange({ scale }) {
            if (!(scale > 0) || !Number.isFinite(scale)) {
                return;
            }

            latest = scale;
            if (frameHandle === null) {
                frameHandle = frame(flush);
            }
        },
        onEnd({ scale }) {
            if (scale > 0 && Number.isFinite(scale)) {
                latest = scale;
            }

            if (frameHandle !== null) {
                cancelFrame(frameHandle);
                frameHandle = null;
            }

            flush();
        },
        onCancel() {
            if (frameHandle !== null) {
                cancelFrame(frameHandle);
                frameHandle = null;
            }
        },
    });

    return () => {
        if (frameHandle !== null) {
            cancelFrame(frameHandle);
            frameHandle = null;
        }

        element.removeEventListener?.('touchmove', guard);
        element.removeAttribute?.('data-canvas-pinch');
        pinch?.detach?.();
    };
}
