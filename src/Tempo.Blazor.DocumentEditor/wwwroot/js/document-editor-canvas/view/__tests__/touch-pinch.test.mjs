import test from 'node:test';
import assert from 'node:assert/strict';
import { attachCanvasPinch } from '../touch-pinch.mjs';

function createHarness({ coarse = true } = {}) {
    const frames = [];
    const commands = [];
    const attached = [];
    const gesture = {
        attachPinch(element, options) {
            const handle = { element, options, detached: false, detach() { handle.detached = true; } };
            attached.push(handle);
            return handle;
        },
    };
    const attributes = new Map();
    const element = { id: 'doc-scroller', scrollTop: 40, attributes, setAttribute: (name, value) => attributes.set(name, value), removeAttribute: name => attributes.delete(name), addEventListener() {}, removeEventListener() {} };
    const view = { requestAnimationFrame: callback => { frames.push(callback); return frames.length; }, cancelAnimationFrame() {}, matchMedia: () => ({ matches: coarse }) };
    return { frames, commands, attached, gesture, element, view, flush() { while (frames.length) frames.shift()(); } };
}

test('attaches the shared pinch to the scroll viewport for touch only and leaves touch-action to the CSS', async () => {
    const h = createHarness();
    const detach = await attachCanvasPinch({ element: h.element, view: h.view, execCommand: (...args) => h.commands.push(args), loadGesture: async () => h.gesture });

    assert.equal(h.attached.length, 1);
    assert.equal(h.attached[0].element, h.element);
    assert.deepEqual(h.attached[0].options.pointerTypes, ['touch']);
    assert.equal(h.attached[0].options.touchAction, null, 'CSS owns touch-action: pan-x pan-y');
    assert.equal(h.attached[0].options.wheel, false, 'ctrl+wheel stays the engine\'s own handler');
    assert.equal(h.element.attributes.get('data-canvas-pinch'), 'true', 'a marker for tests and diagnostics');
    detach();
    assert.equal(h.attached[0].detached, true);
    assert.equal(h.element.attributes.has('data-canvas-pinch'), false);
});

test('a pinch is dispatched as incremental pinchZoom factors, coalesced to one command per frame', async () => {
    const h = createHarness();
    await attachCanvasPinch({ element: h.element, view: h.view, execCommand: (...args) => h.commands.push(args), loadGesture: async () => h.gesture });
    const { onStart, onChange, onEnd } = h.attached[0].options;

    onStart({ centerX: 10, centerY: 10 });
    onChange({ scale: 1.1 });
    onChange({ scale: 1.2 });
    assert.equal(h.commands.length, 0, 'nothing is dispatched between frames');
    h.flush();
    assert.equal(h.commands.length, 1);
    assert.equal(h.commands[0][0], 'pinchZoom');
    assert.ok(Math.abs(h.commands[0][1].pinchScale - 1.2) < 1e-9, 'the first frame carries the whole factor so far');
    onChange({ scale: 1.5 });
    h.flush();
    assert.ok(Math.abs(h.commands[1][1].pinchScale - 1.5 / 1.2) < 1e-9, 'the next frame carries only the increment');
    onEnd({ scale: 1.5 });
    assert.equal(h.commands.length, 2, 'an end with nothing pending dispatches nothing more');
});

test('the end of a pinch flushes what a frame has not yet carried, and a degenerate scale is ignored', async () => {
    const h = createHarness();
    await attachCanvasPinch({ element: h.element, view: h.view, execCommand: (...args) => h.commands.push(args), loadGesture: async () => h.gesture });
    const { onStart, onChange, onEnd } = h.attached[0].options;
    onStart({});
    onChange({ scale: 0 });
    onChange({ scale: Number.NaN });
    onChange({ scale: 0.8 });
    onEnd({ scale: 0.8 });
    assert.equal(h.commands.length, 1);
    assert.ok(Math.abs(h.commands[0][1].pinchScale - 0.8) < 1e-9);
});

test('an unavailable helper module attaches nothing and the detach is still safe', async () => {
    const h = createHarness();
    const detach = await attachCanvasPinch({ element: h.element, view: h.view, execCommand() {}, loadGesture: async () => { throw new Error('404'); } });
    assert.equal(typeof detach, 'function');
    detach();
    detach();
    assert.equal(h.attached.length, 0);
});
