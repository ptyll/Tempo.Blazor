// tm-accordion.js: the DOM order of the TmAccordion items (asked only by a host that reads Index / the key snapshot).
// Hand-rolled element stubs over a flat "document": position is the index in `page`, compareDocumentPosition
// answers like the browser (FOLLOWING = 4 when the other node comes after, PRECEDING = 2 before).
import { describe, test } from 'node:test';
import assert from 'node:assert/strict';
import { domOrder } from '../tm-accordion.js';

function page(...names) {
    const nodes = names.map(name => ({
        name,
        isConnected: true,
        compareDocumentPosition(other) {
            return names.indexOf(other.name) > names.indexOf(name) ? 4 : 2;
        },
    }));
    return nodes;
}

describe('tm-accordion domOrder', () => {
    test('items already in document order keep their indexes', () => {
        const [a, b, c] = page('a', 'b', 'c');
        assert.deepEqual(domOrder([a, b, c]), [0, 1, 2]);
    });

    test('a pure re-order: the registry holds a, b, c while the document shows c, b, a', () => {
        const [c, b, a] = page('c', 'b', 'a');
        assert.deepEqual(domOrder([a, b, c]), [2, 1, 0]);
    });

    test('an item inserted in front of its neighbours sorts first', () => {
        const [x, a, c] = page('x', 'a', 'c');
        // registry order: a, c, x (the new item registers at the end)
        assert.deepEqual(domOrder([a, c, x]), [2, 0, 1]);
    });

    test('a null or disconnected element sorts after every live one and keeps its relative place', () => {
        const [a, b] = page('a', 'b');
        const gone1 = { name: 'g1', isConnected: false, compareDocumentPosition: () => 1 };
        const gone2 = { name: 'g2', isConnected: false, compareDocumentPosition: () => 1 };
        assert.deepEqual(domOrder([gone1, b, null, a, gone2]), [3, 1, 0, 2, 4]);
    });

    test('a single element and an empty list are returned as they are', () => {
        const [a] = page('a');
        assert.deepEqual(domOrder([a]), [0]);
        assert.deepEqual(domOrder([]), []);
    });

    test('a non-array argument yields an empty permutation instead of throwing', () => {
        assert.deepEqual(domOrder(null), []);
        assert.deepEqual(domOrder(undefined), []);
    });

    test('the result is always a permutation of the input indexes', () => {
        const nodes = page('a', 'b', 'c', 'd', 'e');
        const shuffled = [nodes[3], nodes[0], nodes[4], nodes[2], nodes[1]];
        const result = domOrder(shuffled);
        assert.deepEqual([...result].sort((x, y) => x - y), [0, 1, 2, 3, 4]);
        assert.deepEqual(result.map(i => shuffled[i].name), ['a', 'b', 'c', 'd', 'e']);
    });

    test('more than ten items: the indexes are real numbers, ordered by position, not by their text', () => {
        const names = Array.from({ length: 12 }, (_, i) => 'n' + i);
        const nodes = page(...names);
        const reversed = [...nodes].reverse(); // the registry holds n11 ... n0, the document n0 ... n11
        const result = domOrder(reversed);
        assert.ok(result.every(Number.isInteger));
        assert.deepEqual(result, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0]);
        assert.deepEqual([...result].sort((x, y) => x - y), Array.from({ length: 12 }, (_, i) => i));
        assert.deepEqual(domOrder(nodes), Array.from({ length: 12 }, (_, i) => i));
    });
});
