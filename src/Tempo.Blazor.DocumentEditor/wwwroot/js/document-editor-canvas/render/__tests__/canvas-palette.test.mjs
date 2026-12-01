import assert from 'node:assert/strict';
import test from 'node:test';
import {
    CANVAS_PALETTE_ENTRIES,
    CANVAS_PALETTE_KEYS,
    canvasPaletteFallback,
    canvasPaletteToken,
    canvasPaletteVar,
    createCanvasPalette,
    createCssColorResolver,
    resolveCanvasPalette,
} from '../canvas-palette.mjs';

// Redesign plan 146c7e1b, phase 15: the colours of the canvas chrome are design tokens. The palette module names the tokens, resolves them for the canvas
// painters (a <canvas> cannot read a var()), caches them and re-resolves when the theme flips.

test('the palette names every colour the engine paints, each with a --tm-document-canvas-* token and a literal fallback', () => {
    assert.deepEqual([...CANVAS_PALETTE_KEYS].sort(), [
        'caret', 'compositionUnderline', 'headerFooterDim', 'headerFooterFrame', 'headerFooterLabelFill', 'headerFooterLabelInk',
        'noteInk', 'objectHandleFill', 'objectHandleStroke', 'objectSelectionStroke',
        'selectionFill', 'squiggleSpelling', 'tableRangeFill', 'tableRangeStroke', 'tableResizeStroke',
    ]);
    for (const key of CANVAS_PALETTE_KEYS) {
        assert.match(canvasPaletteToken(key), /^--tm-document-canvas-[a-z-]+$/, key);
        assert.ok(canvasPaletteFallback(key).length > 0, key);
    }
});

test('canvasPaletteVar is a var() with the fallback, so a DOM overlay stays visible without the stylesheet', () => {
    assert.equal(canvasPaletteVar('selectionFill'), 'var(--tm-document-canvas-selection-fill, rgba(37, 99, 235, 0.28))');
    assert.equal(canvasPaletteVar('caret'), 'var(--tm-document-canvas-caret, #1d4ed8)');
    assert.throws(() => canvasPaletteVar('nope'), /Unknown canvas palette key/);
});

test('resolveCanvasPalette degrades every missing, blank or unresolvable token to its fallback', () => {
    const palette = resolveCanvasPalette(() => '');
    for (const key of CANVAS_PALETTE_KEYS) {
        assert.equal(palette[key], canvasPaletteFallback(key));
    }

    const throwing = resolveCanvasPalette(() => { throw new Error('detached'); });
    assert.equal(throwing.caret, canvasPaletteFallback('caret'));

    const refused = resolveCanvasPalette(() => 'color-mix(in srgb, red 50%, blue)', () => null);
    assert.equal(refused.selectionFill, canvasPaletteFallback('selectionFill'), 'a colour the browser refuses is the fallback, not the raw token text');
});

test('resolveCanvasPalette reads the value of each token and lets the resolver normalise it', () => {
    const values = {
        '--tm-document-canvas-selection-fill': '  color-mix(in srgb, #123456 28%, transparent) ',
        '--tm-document-canvas-caret': 'CanvasText',
    };
    const palette = resolveCanvasPalette(token => values[token], css => `resolved(${css})`);
    assert.equal(palette.selectionFill, 'resolved(color-mix(in srgb, #123456 28%, transparent))');
    assert.equal(palette.caret, 'resolved(CanvasText)');
    assert.equal(palette.tableRangeFill, canvasPaletteFallback('tableRangeFill'), 'an undeclared token is the fallback');
});

// ── a fake browser: <html>, a theme-aware computed style, a MutationObserver registry and two media queries ──

function fakeBrowser(initial = {}) {
    const tokens = { ...initial };
    const observers = [];
    const mediaLists = new Map();
    const documentElement = { id: 'html', parentElement: null };
    const body = { id: 'body', parentElement: documentElement };
    const shell = { id: 'shell', parentElement: body };
    const root = { id: 'root', parentElement: shell, closest: selector => (selector.includes('[data-theme]') ? shell : null) };
    const frames = [];
    const doc = { documentElement, body, defaultView: null };
    class FakeObserver {
        constructor(callback) {
            this.callback = callback;
            this.targets = [];
            this.disconnected = false;
            observers.push(this);
        }

        observe(target, init) {
            this.targets.push({ target, init });
        }

        disconnect() {
            this.disconnected = true;
        }
    }

    const browserFlush = () => { const queued = frames.splice(0); queued.forEach(callback => callback?.()); };
    const matchMedia = query => {
        if (!mediaLists.has(query)) {
            const handlers = new Set();
            mediaLists.set(query, {
                handlers,
                addEventListener: (type, handler) => handlers.add(handler),
                removeEventListener: (type, handler) => handlers.delete(handler),
            });
        }

        return mediaLists.get(query);
    };

    return {
        tokens,
        observers,
        mediaLists,
        doc,
        chain: [root, shell, body, documentElement],
        options: {
            document: doc,
            getRoot: () => root,
            getComputedStyle: () => ({ getPropertyValue: token => tokens[token] ?? '' }),
            MutationObserver: FakeObserver,
            matchMedia,
            resolveColor: null,
            requestAnimationFrame: callback => { frames.push(callback); return frames.length; },
            cancelAnimationFrame: id => { frames[id - 1] = null; },
        },
        frames,
        shell,
        // a signal only SCHEDULES a refresh; the frame runs it
        mutate: () => { observers.filter(observer => !observer.disconnected).forEach(observer => observer.callback([])); browserFlush(); },
        fireMedia: query => { mediaLists.get(query).handlers.forEach(handler => handler({})); browserFlush(); },
        flush: () => browserFlush(),
    };
}

test('the cache serves one resolved palette until it is refreshed, and the first get does not call onChange', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#111111' });
    const changes = [];
    const palette = createCanvasPalette({ ...browser.options, onChange: value => changes.push(value) });
    palette.attach();

    const first = palette.get();
    assert.equal(first.caret, '#111111');
    assert.equal(palette.get(), first, 'the same object: nothing is resolved twice');
    assert.equal(changes.length, 0);
});

test('a theme flip re-resolves the palette and calls onChange once with the new colours', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-selection-fill': 'rgba(37, 99, 235, 0.28)' });
    const changes = [];
    const palette = createCanvasPalette({ ...browser.options, onChange: value => changes.push(value) });
    palette.attach();
    palette.get();

    browser.tokens['--tm-document-canvas-selection-fill'] = 'rgba(96, 165, 250, 0.36)';
    browser.mutate();

    assert.equal(changes.length, 1);
    assert.equal(changes[0].selectionFill, 'rgba(96, 165, 250, 0.36)');
    assert.equal(palette.get().selectionFill, 'rgba(96, 165, 250, 0.36)');
});

test('a mutation that changes no colour (an unrelated class toggle) repaints nothing', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#222222' });
    let changes = 0;
    const palette = createCanvasPalette({ ...browser.options, onChange: () => { changes += 1; } });
    palette.attach();
    palette.get();

    browser.mutate();
    browser.mutate();

    assert.equal(changes, 0);
});

test('the watchers: ONE observer over the root and each of its ancestors (class, data-theme, data-tm-theme; the inline style of <html> / <body>), no subtree, and the two media queries', () => {
    const browser = fakeBrowser();
    const palette = createCanvasPalette({ ...browser.options });
    palette.attach();

    assert.equal(browser.observers.length, 1);
    const targets = browser.observers[0].targets;
    assert.deepEqual(targets.map(item => item.target), browser.chain, 'the root, a shell wrapper that carries data-theme, <body> and <html>');
    for (const item of targets) {
        assert.ok(!item.init.subtree, 'a class that toggles deep inside the page is not our business');
        const watchesStyle = item.target === browser.doc.documentElement || item.target === browser.doc.body || item.target === browser.shell;
        assert.deepEqual([...item.init.attributeFilter].sort(), watchesStyle ? ['class', 'data-theme', 'data-tm-theme', 'style'] : ['class', 'data-theme', 'data-tm-theme'],
            'the inline style is watched on <html>, <body> and the theme root (where a host overrides the colour tokens); the engine writes its own custom properties into the style of the nodes in between');
    }

    assert.deepEqual([...browser.mediaLists.keys()].sort(), ['(forced-colors: active)', '(prefers-color-scheme: dark)']);
});

test('prefers-color-scheme and forced-colors changes re-resolve the palette', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#333333' });
    const changes = [];
    const palette = createCanvasPalette({ ...browser.options, onChange: value => changes.push(value.caret) });
    palette.attach();
    palette.get();

    browser.tokens['--tm-document-canvas-caret'] = 'CanvasText';
    browser.fireMedia('(forced-colors: active)');
    browser.tokens['--tm-document-canvas-caret'] = '#f3f4f6';
    browser.fireMedia('(prefers-color-scheme: dark)');

    assert.deepEqual(changes, ['CanvasText', '#f3f4f6']);
});

test('forced colors: the system colour keywords of the tokens are what the painters get', () => {
    const browser = fakeBrowser({
        '--tm-document-canvas-caret': 'CanvasText',
        '--tm-document-canvas-object-selection-stroke': 'Highlight',
        '--tm-document-canvas-object-handle-fill': 'Canvas',
    });
    const palette = createCanvasPalette({ ...browser.options, resolveColor: css => css }).get();

    assert.equal(palette.caret, 'CanvasText');
    assert.equal(palette.objectSelectionStroke, 'Highlight');
    assert.equal(palette.objectHandleFill, 'Canvas');
});

test('dispose stops every watcher, and a disposed palette never calls onChange again', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#444444' });
    let changes = 0;
    const palette = createCanvasPalette({ ...browser.options, onChange: () => { changes += 1; } });
    palette.attach();
    palette.get();

    palette.dispose();
    browser.tokens['--tm-document-canvas-caret'] = '#555555';
    browser.mutate();
    for (const list of browser.mediaLists.values()) {
        assert.equal(list.handlers.size, 0, 'the media listeners are removed');
    }

    assert.ok(browser.observers.every(observer => observer.disconnected));
    assert.equal(changes, 0);
});

test('attach is idempotent: a second attach adds no second set of watchers', () => {
    const browser = fakeBrowser();
    const palette = createCanvasPalette({ ...browser.options });
    palette.attach();
    palette.attach();
    assert.equal(browser.observers.length, 1);
});

test('a host without MutationObserver or matchMedia still resolves (it only never hears about a theme flip)', () => {
    const palette = createCanvasPalette({
        document: { documentElement: {}, body: {}, defaultView: {} },
        getRoot: () => ({}),
        getComputedStyle: () => ({ getPropertyValue: () => '' }),
        MutationObserver: null,
        matchMedia: null,
        resolveColor: null,
    });
    assert.doesNotThrow(() => palette.attach());
    assert.equal(palette.get().caret, canvasPaletteFallback('caret'));
});

test('the browser colour resolver asks a hidden probe with forced-color-adjust: none and returns null for a refused value', () => {
    const created = [];
    const parent = { appendChild(node) { node.parentNode = parent; } };
    const doc = {
        body: parent,
        defaultView: { getComputedStyle: node => ({ color: node.__computed }) },
        createElement: () => {
            const style = { cssText: '' };
            let color = '';
            Object.defineProperty(style, 'color', {
                get: () => color,
                set: value => { color = value === 'refused' ? '' : value; },
            });
            const node = { style, setAttribute() {}, parentNode: null, __computed: '' };
            created.push(node);
            return node;
        },
    };
    const resolve = createCssColorResolver(doc, () => parent);

    // the probe reports whatever the browser computed for the value it accepted
    const accepted = resolve('Highlight');
    created[0].__computed = 'rgb(0, 120, 215)';
    assert.equal(resolve('Highlight'), 'rgb(0, 120, 215)');
    assert.equal(accepted === null || typeof accepted === 'string', true);
    assert.equal(resolve('refused'), null);
    assert.equal(created.length, 1, 'one probe, reused');
    assert.match(created[0].style.cssText, /forced-color-adjust:\s*none/);
});

test('every fallback equals the colour the engine painted before the tokens existed', () => {
    assert.equal(CANVAS_PALETTE_ENTRIES.selectionFill[1], 'rgba(37, 99, 235, 0.28)');
    assert.equal(CANVAS_PALETTE_ENTRIES.tableRangeFill[1], 'rgba(37, 99, 235, 0.16)');
    assert.equal(CANVAS_PALETTE_ENTRIES.objectHandleFill[1], '#ffffff');
    assert.equal(CANVAS_PALETTE_ENTRIES.squiggleSpelling[1], '#dc2626');
});

test('a burst of signals is ONE refresh in ONE animation frame', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#111111' });
    let signals = 0;
    const palette = createCanvasPalette({ ...browser.options, onThemeSignal: () => { signals += 1; } });
    palette.attach();
    palette.get();

    browser.observers[0].callback([]);
    browser.observers[0].callback([]);
    browser.observers[0].callback([]);
    assert.equal(browser.frames.length, 1, 'three signals, one frame');
    assert.equal(signals, 0, 'nothing is resolved inside the signal');

    browser.flush();
    assert.equal(signals, 1, 'one refresh for the whole burst');
});

test('onThemeSignal runs on EVERY refresh before the comparison, even when no palette colour changed (the presence ink depends on the text colours, not on the palette)', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#111111' });
    const order = [];
    const palette = createCanvasPalette({ ...browser.options, onThemeSignal: () => order.push('signal'), onChange: () => order.push('change') });
    palette.attach();
    palette.get();

    browser.mutate();
    assert.deepEqual(order, ['signal'], 'no colour changed: the signal fired, onChange did not');

    browser.tokens['--tm-document-canvas-caret'] = '#333333';
    browser.mutate();
    assert.deepEqual(order, ['signal', 'signal', 'change'], 'the signal comes first, then the change');
});

test('dispose removes the colour probe from the document and cancels a scheduled refresh', () => {
    const browser = fakeBrowser();
    let probeDisposed = 0;
    const resolveColor = css => css;
    resolveColor.dispose = () => { probeDisposed += 1; };
    const palette = createCanvasPalette({ ...browser.options, resolveColor });
    palette.attach();
    browser.observers[0].callback([]);
    assert.equal(browser.frames.length, 1);

    palette.dispose();

    assert.equal(probeDisposed, 1);
    browser.flush();
    assert.deepEqual(browser.frames, []);
});

test('refresh() is the synchronous door (the engine calls it after a mount or on a host request) and still compares', () => {
    const browser = fakeBrowser({ '--tm-document-canvas-caret': '#111111' });
    const changes = [];
    const palette = createCanvasPalette({ ...browser.options, onChange: value => changes.push(value.caret) });
    palette.attach();
    palette.get();
    browser.tokens['--tm-document-canvas-caret'] = '#444444';

    assert.equal(palette.refresh(), true);
    assert.deepEqual(changes, ['#444444']);
    assert.equal(palette.refresh(), false);
});

test('the colour resolver disposes its probe', () => {
    const removed = [];
    const parent = { appendChild(node) { node.parentNode = parent; } };
    const doc = {
        body: parent,
        defaultView: { getComputedStyle: () => ({ color: 'rgb(1, 2, 3)' }) },
        createElement: () => {
            const style = { cssText: '', color: '' };
            const node = { style, setAttribute() {}, parentNode: null, remove() { removed.push(node); node.parentNode = null; } };
            return node;
        },
    };
    const resolve = createCssColorResolver(doc, () => parent);
    resolve('Highlight');
    resolve.dispose();
    assert.equal(removed.length, 1);
    assert.doesNotThrow(() => resolve.dispose());
});
