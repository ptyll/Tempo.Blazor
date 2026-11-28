import test from 'node:test';
import assert from 'node:assert/strict';
import { PRESENCE_INK_CANDIDATES, parseCssColor, presenceInkFor } from '../presence-overlay.mjs';

// Phase 14 fix round: the label of a collaborator is painted in the colour of the user, which is runtime data; its ink is chosen by contrast so the name stays
// readable on a pale cyan as well as on a deep blue, from the two ink TOKENS (never a literal) resolved in the current theme.

const resolveLightTheme = css => ({
    'var(--tm-color-text)': [17, 24, 39],
    'var(--tm-color-primary-contrast)': [255, 255, 255],
})[css] || parseCssColor(css);

test('a pale user colour gets the dark ink, a deep one the light ink', () => {
    assert.equal(presenceInkFor('rgb(6, 182, 212)', resolveLightTheme), PRESENCE_INK_CANDIDATES[0], 'white on cyan 500 is 2.4:1, the text ink is far better');
    assert.equal(presenceInkFor('#1d4ed8', resolveLightTheme), PRESENCE_INK_CANDIDATES[1], 'white on blue 700 is well above 4.5:1');
    assert.equal(presenceInkFor('rgb(250, 204, 21)', resolveLightTheme), PRESENCE_INK_CANDIDATES[0]);
});

test('the choice follows the theme: in a dark theme the text ink is light, so the contrast ink wins only where it contrasts more', () => {
    const resolveDarkTheme = css => ({
        'var(--tm-color-text)': [243, 244, 246],
        'var(--tm-color-primary-contrast)': [17, 24, 39],
    })[css] || parseCssColor(css);

    assert.equal(presenceInkFor('rgb(6, 182, 212)', resolveDarkTheme), PRESENCE_INK_CANDIDATES[1], 'the dark contrast ink on cyan');
    assert.equal(presenceInkFor('#1d4ed8', resolveDarkTheme), PRESENCE_INK_CANDIDATES[0], 'the light text ink on a deep blue');
});

test('a colour that cannot be resolved falls back to the contrast token of the primary colour', () => {
    assert.equal(presenceInkFor('var(--unknown)', () => null), PRESENCE_INK_CANDIDATES[1]);
});

test('parseCssColor reads hex, rgb(a) and hsl', () => {
    assert.deepEqual(parseCssColor('#fff'), [255, 255, 255]);
    assert.deepEqual(parseCssColor('#1d4ed8'), [29, 78, 216]);
    assert.deepEqual(parseCssColor('rgba(10, 20, 30, 0.5)'), [10, 20, 30]);
    assert.deepEqual(parseCssColor('hsl(0, 100%, 50%)'), [255, 0, 0]);
    assert.equal(parseCssColor('var(--x)'), null);
});

// Phase 15 (perf nit of the phase-14 review): presence runs inside every render and the ink of a user is a function of the user's colour and the THEME only,
// so it is computed once per colour (three getComputedStyle reads) and the cache is dropped when the theme changes.

test('the ink cache resolves a colour once and serves it from the cache until it is cleared', async () => {
    const { createPresenceInkCache } = await import('../presence-overlay.mjs');
    let resolves = 0;
    const resolve = css => { resolves += 1; return ({ 'var(--tm-color-text)': [17, 24, 39], 'var(--tm-color-primary-contrast)': [255, 255, 255] })[css] || parseCssColor(css); };
    const cache = createPresenceInkCache(resolve);

    assert.equal(cache.get('rgb(6, 182, 212)'), PRESENCE_INK_CANDIDATES[0]);
    const afterFirst = resolves;
    assert.ok(afterFirst > 0);
    assert.equal(cache.get('rgb(6, 182, 212)'), PRESENCE_INK_CANDIDATES[0]);
    assert.equal(resolves, afterFirst, 'the second ask is a cache hit: no resolve at all');

    assert.equal(cache.get('#1d4ed8'), PRESENCE_INK_CANDIDATES[1]);
    assert.ok(resolves > afterFirst, 'another colour is another computation');
});

test('clearing the ink cache (a theme change) recomputes against the new theme', async () => {
    const { createPresenceInkCache } = await import('../presence-overlay.mjs');
    let dark = false;
    const resolve = css => ({
        'var(--tm-color-text)': dark ? [243, 244, 246] : [17, 24, 39],
        'var(--tm-color-primary-contrast)': dark ? [17, 24, 39] : [255, 255, 255],
    })[css] || parseCssColor(css);
    const cache = createPresenceInkCache(resolve);

    assert.equal(cache.get('#1d4ed8'), PRESENCE_INK_CANDIDATES[1], 'light theme: the light contrast ink on a deep blue');
    dark = true;
    assert.equal(cache.get('#1d4ed8'), PRESENCE_INK_CANDIDATES[1], 'still cached - the cache does not watch the theme by itself');
    cache.clear();
    assert.equal(cache.get('#1d4ed8'), PRESENCE_INK_CANDIDATES[0], 'after the clear the dark theme picks the light text ink');
});

test('the presence overlay re-measures the ink of every cursor on refreshTheme (the ink follows the theme with no new cursor payload)', async () => {
    const { createCanvasPresenceOverlay } = await import('../presence-overlay.mjs');
    const { createSelectionTestLayout } = await import('../../selection/__tests__/selection-test-helpers.mjs');
    let dark = false;
    let measured = 0;
    const doc = {
        body: {},
        defaultView: {
            getComputedStyle: probe => {
                measured += 1;
                const css = probe.style.color;
                const rgb = css === 'var(--tm-color-text)'
                    ? (dark ? [243, 244, 246] : [17, 24, 39])
                    : css === 'var(--tm-color-primary-contrast)'
                        ? (dark ? [17, 24, 39] : [255, 255, 255])
                        : parseCssColor(css);
                return { color: `rgb(${rgb.join(', ')})` };
            },
        },
        createElement: () => {
            const properties = new Map();
            const node = {
                children: [],
                className: '',
                dataset: {},
                parentNode: null,
                style: { cssText: '', color: '', getPropertyValue: name => properties.get(name) ?? '', setProperty: (name, value) => properties.set(name, value) },
                setAttribute() {},
                appendChild(child) { child.parentNode = node; node.children.push(child); },
                remove() {},
                querySelector: () => null,
            };
            return node;
        },
    };
    const page = { getAttribute: () => '1', offsetLeft: 0, offsetTop: 0 };
    const overlay = createCanvasPresenceOverlay({ document: doc });
    overlay.root.parentNode = { querySelector: () => page };
    const { layout } = createSelectionTestLayout();

    overlay.update([{ sessionId: 's1', blockId: 'paragraph-1', offset: 3, color: '#1d4ed8' }], { selectionLayout: layout });
    const cursor = overlay.root.children[0];
    assert.equal(cursor.style.getPropertyValue('--tm-document-canvas-presence-ink'), PRESENCE_INK_CANDIDATES[1], 'light theme: the light contrast ink on a deep blue');

    dark = true;
    const measuredBefore = measured;
    overlay.refreshTheme();
    assert.equal(cursor.style.getPropertyValue('--tm-document-canvas-presence-ink'), PRESENCE_INK_CANDIDATES[0], 'dark theme: the light text ink');
    assert.ok(measured > measuredBefore, 'the cache was dropped: the ink was measured again');

    const measuredAfterRefresh = measured;
    overlay.refreshTheme();
    overlay.refreshTheme();
    assert.ok(measured - measuredAfterRefresh <= 6, 'each refresh measures a colour at most once (three reads), never per cursor render');
});
