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
