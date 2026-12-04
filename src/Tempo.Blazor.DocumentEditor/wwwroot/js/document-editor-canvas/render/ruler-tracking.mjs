import { applyRulerAlignment, measureRulerAlignment } from './ruler.mjs';

const BLOCK_SIZE_PROPERTY = '--tm-document-ruler-block-size';

/**
 * Keeps the sticky ruler on the page. The ruler sits in a slot OUTSIDE the host (so it can stick), where nothing ties it to the horizontal position of the
 * page: the column resizing and the host scrolling sideways move the page, and the ruler re-aligns to it by measurement.
 *
 * Performance contract (phase 15, the nits of the phase-14 review):
 *   - a scroll fires many events per frame: they schedule ONE requestAnimationFrame, nothing is measured inside the event handler;
 *   - a frame (and the ResizeObserver callback) READS every rect before it WRITES anything, and writes only what changed;
 *   - --tm-document-ruler-block-size (the height the sticky ruler covers at the top of the scroller) is published ONLY by the ResizeObserver - the ruler
 *     changes height only when its box does - and only when the number changed. Without a ResizeObserver it is published after an alignNow() instead.
 *
 * options: { view, scroller, root (the ruler shell), observe (elements the ResizeObserver watches), getPage, getEngineRoot }.
 */
export function createRulerTracking(options = {}) {
    const view = options.view || globalThis;
    const root = options.root;
    const scroller = options.scroller || null;
    const getPage = typeof options.getPage === 'function' ? options.getPage : () => null;
    const getEngineRoot = typeof options.getEngineRoot === 'function' ? options.getEngineRoot : () => null;
    const hasResizeObserver = typeof view.ResizeObserver === 'function';
    let frame = 0;
    let lastBlockSize = null;
    let observer = null;
    let disposed = false;

    const editor = () => root?.closest?.('.tm-document-editor') || null;

    // READS: the height of the ruler as the scroller sees it (0 while the shell is hidden).
    function measureBlockSize() {
        return root?.hidden ? 0 : Math.round((Number(root?.getBoundingClientRect?.().height) || 0) * 100) / 100;
    }

    // WRITES: the published height, when it changed.
    function publish(blockSize) {
        const target = editor();
        if (!target?.style?.setProperty || blockSize === lastBlockSize) {
            return;
        }

        lastBlockSize = blockSize;
        target.style.setProperty(BLOCK_SIZE_PROPERTY, `${blockSize}px`);
    }

    function cancelFrame() {
        if (frame) {
            view.cancelAnimationFrame?.(frame);
            frame = 0;
        }
    }

    function align({ withBlockSize }) {
        if (disposed) {
            return;
        }

        const alignment = measureRulerAlignment(root, getPage(), getEngineRoot());
        const blockSize = withBlockSize ? measureBlockSize() : null;
        applyRulerAlignment(root, alignment);
        if (blockSize !== null) {
            publish(blockSize);
        }
    }

    const onScroll = () => {
        if (frame || disposed) {
            return;
        }

        const schedule = view.requestAnimationFrame;
        if (typeof schedule !== 'function') {
            align({ withBlockSize: false });
            return;
        }

        frame = schedule.call(view, () => {
            frame = 0;
            align({ withBlockSize: false });
        });
    };

    scroller?.addEventListener?.('scroll', onScroll, { passive: true });
    if (hasResizeObserver) {
        observer = new view.ResizeObserver(() => align({ withBlockSize: true }));
        for (const element of options.observe || []) {
            if (element) {
                observer.observe(element);
            }
        }
    } else {
        publish(measureBlockSize());
    }

    return {
        /** Align now (after the ruler was re-laid out): synchronous, and the frame a scroll queued has nothing left to do. */
        alignNow() {
            cancelFrame();
            align({ withBlockSize: !hasResizeObserver });
        },
        dispose() {
            disposed = true;
            cancelFrame();
            scroller?.removeEventListener?.('scroll', onScroll);
            observer?.disconnect?.();
            observer = null;
            editor()?.style?.removeProperty?.(BLOCK_SIZE_PROPERTY);
            lastBlockSize = null;
        },
    };
}
