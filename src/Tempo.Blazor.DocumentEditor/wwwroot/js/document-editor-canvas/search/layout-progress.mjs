// Phase 17 (DE-2.3): "the layout moved" for the page numbers of the find results. The engine lays a long document out progressively and an edit re-lays it
// out, so a result's page can appear or change AFTER the search ran. Instead of the host polling, the engine's render listener feeds this watcher: it
// compares an O(1) signature of the layout (page count, laid pages, completion, model version) with the last one it reported and, only when it differs,
// notifies once, `debounceMs` after the last change - a burst of progressive chunks is one notification.

function signatureOf(layout) {
    return `${layout.pageCount}|${layout.laidPages}|${layout.complete ? 1 : 0}|${layout.version}`;
}

/**
 * @param {object} options
 * @param {() => {pageCount:number, laidPages:number, complete:boolean, version:number}} options.read O(1) read of the layout state.
 * @param {(payload: {pageCount:number, layoutComplete:boolean}) => void} options.notify Called at most once per settled change.
 * @param {number} [options.debounceMs] Quiet time after the last change before the notification (default 300).
 * @param {Function} [options.setTimer] Timer seam (default `setTimeout`).
 * @param {Function} [options.clearTimer] Timer seam (default `clearTimeout`).
 */
export function createLayoutProgressWatcher({ read, notify, debounceMs = 300, setTimer = setTimeout, clearTimer = clearTimeout }) {
    let reported = signatureOf(read());
    let timer = null;
    let disposed = false;

    function settle() {
        timer = null;
        if (disposed) {
            return;
        }

        const layout = read();
        const signature = signatureOf(layout);
        if (signature === reported) {
            return;
        }

        reported = signature;
        try {
            notify({ pageCount: layout.pageCount, layoutComplete: layout.complete === true });
        } catch {
            // The host may be gone; a find panel must never break the editor's own render.
        }
    }

    return {
        /** Called at the end of every engine render; O(1). */
        onRender() {
            if (disposed) {
                return;
            }

            if (signatureOf(read()) === reported) {
                if (timer !== null) {
                    clearTimer(timer);
                    timer = null;
                }

                return;
            }

            if (timer !== null) {
                clearTimer(timer);
            }

            timer = setTimer(settle, debounceMs);
        },
        dispose() {
            disposed = true;
            if (timer !== null) {
                clearTimer(timer);
                timer = null;
            }
        },
    };
}
