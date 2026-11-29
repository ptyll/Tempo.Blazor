// Decision DE-LAYOUT-CACHE-THEME-KEYED: what of `model.theme` joins the layout cache signatures (the block layout cache in pagination.mjs and the
// per-page header/footer key in header-footer-layout.mjs - ONE policy).
//
// The policy is a DENY-list, so it fails safe: every theme key is hashed EXCEPT the frozen set of keys that only ever PAINT (page chrome colours,
// shadow, border, guides). A key nobody has classified - a future metric such as a line height, a heading scale, a language - is part of the
// signature by default, so the worst a new key can do is one cache miss, never a stale layout. A key joins PAINT_ONLY_THEME_KEYS only when it is
// proven to be read by render code alone (the source-scan and Proxy tests in __tests__/layout-theme-keys.test.mjs fail when a layout module reads one).
export const PAINT_ONLY_THEME_KEYS = Object.freeze([
    'pageBackgroundPaint',
    'bodyAreaPaint',
    'marginGuidePaint',
    'columnSeparatorPaint',
    'pageBorderPaint',
    'pageShadow',
    'pageBorder',
    'pageBackground',
    'workspaceBackground',
    'debug',
]);

const PAINT_ONLY = new Set(PAINT_ONLY_THEME_KEYS);

/**
 * The part of a theme that can move a line: the theme without its paint-only keys, or null for no theme. Own data properties are read through their
 * descriptors, so building the signature is not itself a "read" of any key (the Proxy guard in the tests counts only the reads the layout makes).
 */
export function layoutThemeProjection(theme) {
    if (theme === null || typeof theme !== 'object') {
        return theme ?? null;
    }

    const projection = {};
    for (const key of Reflect.ownKeys(theme)) {
        if (typeof key !== 'string' || PAINT_ONLY.has(key)) {
            continue;
        }

        const descriptor = Object.getOwnPropertyDescriptor(theme, key);
        if (descriptor && descriptor.enumerable) {
            projection[key] = descriptor.value;
        }
    }

    return projection;
}
