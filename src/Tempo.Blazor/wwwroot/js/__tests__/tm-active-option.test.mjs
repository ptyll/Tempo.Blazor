// tm-active-option.js: the shared "bring the aria-activedescendant option into view" helper (TokenAutocomplete, TmCommandPalette).
// Hand-rolled DOM stubs: a listbox inside a scroller (inside a page that must never move).
import { describe, test, beforeEach, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import { scrollOptionIntoView } from '../tm-active-option.js';

function scroller({ top = 100, clientHeight = 200, scrollHeight = 600, scrollTop = 0, overflowY = 'auto', padTop = 0, padBottom = 0, tag = 'DIV', parent = null } = {}) {
    return {
        tagName: tag, parentElement: parent, overflowY, scrollPaddingTop: `${padTop}px`, scrollPaddingBottom: `${padBottom}px`,
        clientHeight, scrollHeight, scrollTop, clientTop: 0,
        getBoundingClientRect() { return { top, bottom: top + clientHeight }; },
    };
}

// the option sits at `offset` px inside the scroller's CONTENT: its viewport top follows the scroller's scrollTop
function option(parent, offset, height = 40) {
    return {
        tagName: 'LI', parentElement: parent,
        getBoundingClientRect() {
            const top = parent.getBoundingClientRect().top + offset - parent.scrollTop;
            return { top, bottom: top + height };
        },
    };
}

describe('tm-active-option', () => {
    let styles;
    beforeEach(() => {
        styles = new Map();
        globalThis.getComputedStyle = node => styles.get(node) ?? { overflowY: node.overflowY ?? 'visible', scrollPaddingTop: node.scrollPaddingTop ?? '0px', scrollPaddingBottom: node.scrollPaddingBottom ?? '0px' };
    });
    afterEach(() => { delete globalThis.getComputedStyle; });

    const rootWith = (...elements) => ({ getElementById: id => elements.find(e => e.id === id) ?? null });

    test('an option below the view scrolls its scroller until the option ends at the bottom edge', () => {
        const body = { tagName: 'BODY', parentElement: null, scrollTop: 0 };
        const box = scroller({ parent: body });
        const opt = option(box, 300); opt.id = 'o';
        assert.equal(scrollOptionIntoView('o', rootWith(opt)), true);
        assert.equal(box.scrollTop, 300 + 40 - 200, 'bottom of the option at the bottom of the 200px view');
    });

    test('an option above the view scrolls up to its top edge; a visible option moves nothing', () => {
        const box = scroller({ scrollTop: 250 });
        const above = option(box, 100); above.id = 'a';
        scrollOptionIntoView('a', rootWith(above));
        assert.equal(box.scrollTop, 100);

        const visible = option(box, 150); visible.id = 'v';
        scrollOptionIntoView('v', rootWith(visible));
        assert.equal(box.scrollTop, 100, 'already in view: unchanged');
    });

    test('the scroller\'s scroll-padding keeps the option clear of the edges', () => {
        const box = scroller({ padTop: 30, padBottom: 30 });
        const opt = option(box, 300); opt.id = 'o';
        scrollOptionIntoView('o', rootWith(opt));
        assert.equal(box.scrollTop, 300 + 40 - (200 - 30));
    });

    test('only the NEAREST scrollable ancestor moves: an outer scroller and the page stay put', () => {
        const body = { tagName: 'BODY', parentElement: null, scrollTop: 0 };
        const outer = scroller({ parent: body, scrollTop: 10 });
        const inner = scroller({ parent: outer, top: 120 });
        const opt = option(inner, 400); opt.id = 'o';
        scrollOptionIntoView('o', rootWith(opt));
        assert.ok(inner.scrollTop > 0);
        assert.equal(outer.scrollTop, 10);
        assert.equal(body.scrollTop, 0);
    });

    test('an ancestor that does not overflow is skipped; with no scroller at all nothing moves and nothing throws', () => {
        const body = { tagName: 'BODY', parentElement: null, scrollTop: 0 };
        const short = scroller({ parent: body, scrollHeight: 200 });
        const opt = option(short, 300); opt.id = 'o';
        assert.equal(scrollOptionIntoView('o', rootWith(opt)), false, 'the page is never scrolled');
        assert.equal(body.scrollTop, 0);
    });

    test('an unknown id, an empty id and no document report false and throw nothing', () => {
        const root = { getElementById: () => null };
        assert.equal(scrollOptionIntoView('nope', root), false);
        assert.equal(scrollOptionIntoView('', root), false);
        assert.equal(scrollOptionIntoView('x', null), false, 'no document in node: nothing to scroll');
    });
});
