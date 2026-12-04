import assert from 'node:assert/strict';
import { test } from 'node:test';
import { rotatedObjectCardClearance } from './object-card-clearance.mjs';
import { ROTATE_HANDLE_CLEARANCE, ROTATE_HANDLE_OFFSET, ROTATE_HANDLE_REACH } from './object-handles.mjs';

// Object: x 100, y 200, 200 x 120 -> centre (200, 260). The handle is d = 60 + 24 = 84 from the centre on the object's own axis.
const rect = { x: 100, y: 200, width: 200, height: 120 };
const near = (actual, expected, message) => assert.ok(Math.abs(actual - expected) < 1e-9, `${message ?? ''} ${actual} != ${expected}`);
const D = 60 + ROTATE_HANDLE_OFFSET;

test('0 degrees: the box is the rect, the handle is straight over the top edge', () => {
    const { bounds, handle, clear } = rotatedObjectCardClearance(rect, 0);
    assert.deepEqual(bounds, { left: 100, top: 200, right: 300, bottom: 320 });
    near(handle.x, 200);
    near(handle.y, 260 - D);
    near(clear.top, 200 - ROTATE_HANDLE_CLEARANCE);
    assert.equal(clear.bottom, 320);
    assert.equal(clear.left, 100);
    assert.equal(clear.right, 300);
});

test('45 degrees: the corners rise (rotated box), the handle swings up and to the right', () => {
    const { bounds, handle, clear } = rotatedObjectCardClearance(rect, 45);
    const half = (200 + 120) / 2 * Math.SQRT1_2;
    near(bounds.left, 200 - half);
    near(bounds.right, 200 + half);
    near(bounds.top, 260 - half);
    near(bounds.bottom, 260 + half);
    near(handle.x, 200 + D * Math.SQRT1_2);
    near(handle.y, 260 - D * Math.SQRT1_2);
    assert.ok(bounds.top < 200, 'the raised corner is over the unrotated top edge');
    near(clear.top, Math.min(bounds.top, handle.y - ROTATE_HANDLE_REACH));
    near(clear.right, Math.max(bounds.right, handle.x + ROTATE_HANDLE_REACH));
});

test('90 degrees: the box is turned on its side and the handle is on the RIGHT, outside it', () => {
    const { bounds, handle, clear } = rotatedObjectCardClearance(rect, 90);
    near(bounds.left, 200 - 60);
    near(bounds.right, 200 + 60);
    near(bounds.top, 260 - 100);
    near(bounds.bottom, 260 + 100);
    near(handle.x, 200 + D);
    near(handle.y, 260);
    assert.ok(handle.x - ROTATE_HANDLE_REACH >= bounds.right, 'the handle target starts at or beyond the rotated edge');
    near(clear.right, handle.x + ROTATE_HANDLE_REACH);
    assert.equal(clear.left, bounds.left);
});

test('45 degrees, a SMALL object: the handle (and its turned square target) decides the top, not the box', () => {
    const small = { x: 100, y: 200, width: 20, height: 20 }; // centre (110, 210), d = 10 + 24 = 34
    const { bounds, handle, clear } = rotatedObjectCardClearance(small, 45);
    const reach = ROTATE_HANDLE_REACH * 2 * Math.SQRT1_2; // the turned square target: reach * (|sin| + |cos|)
    near(handle.y, 210 - 34 * Math.SQRT1_2);
    assert.ok(handle.y - reach < bounds.top, 'the handle target rises over the rotated box');
    near(clear.top, handle.y - reach);
    near(clear.right, handle.x + reach);
    assert.ok(reach > ROTATE_HANDLE_REACH, 'wider than the un-turned target');
});

test('135 degrees: the handle is down and to the right', () => {
    const { handle, clear, bounds } = rotatedObjectCardClearance(rect, 135);
    near(handle.x, 200 + D * Math.SQRT1_2);
    near(handle.y, 260 + D * Math.SQRT1_2);
    near(clear.bottom, Math.max(bounds.bottom, handle.y + ROTATE_HANDLE_REACH));
    assert.ok(clear.bottom > handle.y);
});

test('180 degrees: the handle is UNDER the object, nothing over the top edge', () => {
    const { bounds, handle, clear } = rotatedObjectCardClearance(rect, 180);
    near(handle.x, 200);
    near(handle.y, 260 + D);
    near(bounds.top, 200);
    near(clear.top, 200);
    near(clear.bottom, 320 + ROTATE_HANDLE_CLEARANCE);
});

test('270 degrees (and -90): the handle is on the LEFT', () => {
    for (const angle of [270, -90]) {
        const { bounds, handle, clear } = rotatedObjectCardClearance(rect, angle);
        near(handle.x, 200 - D);
        near(handle.y, 260, `y at ${angle}`);
        near(clear.left, handle.x - ROTATE_HANDLE_REACH);
        near(clear.right, bounds.right);
        assert.ok(clear.left < bounds.left);
    }
});

test('a missing rotation or an empty rect still gives a finite box', () => {
    const { clear } = rotatedObjectCardClearance({}, undefined);
    for (const value of Object.values(clear)) {
        assert.ok(Number.isFinite(value));
    }
});
