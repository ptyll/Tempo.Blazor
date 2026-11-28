import test from 'node:test';
import assert from 'node:assert/strict';
import { createRulerTracking } from '../ruler-tracking.mjs';

// Phase 15 (the performance nits of the phase-14 review): the sticky ruler re-aligns to the page when the host scrolls sideways. A scroll fires many events per
// frame, so the alignment is batched into ONE requestAnimationFrame, reads every rect before it writes anything, and --tm-document-ruler-block-size is
// published only by the ResizeObserver (the ruler's height changes only when its box does) and only when the number changed.

function createEnvironment() {
    const log = [];
    const frames = [];
    const rects = {
        page: { left: 80, top: 200, width: 400, height: 560 },
        shell: { left: 30, top: 100, width: 500, height: 40 },
        engine: { left: 0, top: 150, width: 500, height: 900 },
    };
    const rectNode = (name, extra = {}) => ({
        ...extra,
        getBoundingClientRect() { log.push(`read:${name}`); return { ...rects[name], right: rects[name].left + rects[name].width, bottom: rects[name].top + rects[name].height }; },
    });
    const props = new Map();
    const card = { style: {} };
    Object.defineProperty(card.style, 'marginInlineStart', { get: () => card._margin ?? '', set: value => { log.push(`write:margin:${value}`); card._margin = value; } });
    const track = { style: { width: '400px' } };
    const shell = rectNode('shell', {
        hidden: false,
        style: {
            getPropertyValue: name => props.get(name) ?? '',
            setProperty: (name, value) => { log.push(`write:${name}:${value}`); props.set(name, value); },
        },
        querySelector: selector => (selector === '.tm-document-canvas-ruler' ? card : selector === '.tm-document-canvas-ruler__track' ? track : null),
    });
    const editorProps = new Map();
    const editor = {
        style: {
            setProperty: (name, value) => { log.push(`publish:${name}:${value}`); editorProps.set(name, value); },
            removeProperty: name => { log.push(`unpublish:${name}`); editorProps.delete(name); },
        },
    };
    shell.closest = selector => (selector === '.tm-document-editor' ? editor : null);
    const page = rectNode('page', { getAttribute: name => (name === 'data-page-index' ? '0' : null) });
    const engineRoot = rectNode('engine');
    const scrollListeners = new Set();
    const scroller = {
        addEventListener: (type, handler) => type === 'scroll' && scrollListeners.add(handler),
        removeEventListener: (type, handler) => type === 'scroll' && scrollListeners.delete(handler),
    };
    let resizeCallback = null;
    let observerDisconnected = false;
    const view = {
        requestAnimationFrame: callback => { frames.push(callback); return frames.length; },
        cancelAnimationFrame: id => { frames[id - 1] = null; },
        ResizeObserver: class { constructor(callback) { resizeCallback = callback; } observe() {} disconnect() { observerDisconnected = true; } },
    };
    return {
        log, frames, rects, props, editorProps, shell, page, engineRoot, scroller, view, card,
        scroll: () => scrollListeners.forEach(handler => handler({})),
        resize: () => resizeCallback([]),
        runFrame: () => { const callbacks = frames.splice(0); callbacks.forEach(callback => callback?.()); },
        listenerCount: () => scrollListeners.size,
        observerDisconnected: () => observerDisconnected,
    };
}

function createTracking(environment, extra = {}) {
    return createRulerTracking({
        view: environment.view,
        scroller: environment.scroller,
        root: environment.shell,
        observe: [{}, environment.shell],
        getPage: () => environment.page,
        getEngineRoot: () => environment.engineRoot,
        ...extra,
    });
}

test('a burst of scroll events schedules ONE animation frame, and the frame aligns the ruler once', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.log.length = 0;

    environment.scroll();
    environment.scroll();
    environment.scroll();

    assert.equal(environment.frames.length, 1, 'three scroll events, one frame');
    assert.deepEqual(environment.log, [], 'nothing is measured or written inside the event handler');

    environment.runFrame();
    assert.equal(environment.log.filter(entry => entry.startsWith('write:margin')).length, 1);
    tracking.dispose();
});

test('the frame reads every rect before it writes anything', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.log.length = 0;

    environment.scroll();
    environment.runFrame();

    const lastRead = environment.log.map(entry => entry.startsWith('read:')).lastIndexOf(true);
    const firstWrite = environment.log.findIndex(entry => entry.startsWith('write:') || entry.startsWith('publish:'));
    assert.ok(lastRead >= 0 && firstWrite >= 0, 'both reads and writes happened');
    assert.ok(lastRead < firstWrite, `all reads (last at ${lastRead}) precede all writes (first at ${firstWrite}): ${environment.log.join(' | ')}`);
    tracking.dispose();
});

test('scrolling never publishes the block size (a scroll does not change the height of the ruler)', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.log.length = 0;

    environment.scroll();
    environment.runFrame();

    assert.equal(environment.log.some(entry => entry.startsWith('publish:')), false);
    tracking.dispose();
});

test('the ResizeObserver publishes the block size, once, and only when the number changed', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.log.length = 0;

    environment.resize();
    assert.deepEqual(environment.log.filter(entry => entry.startsWith('publish:')), ['publish:--tm-document-ruler-block-size:40px']);

    environment.log.length = 0;
    environment.resize();
    assert.equal(environment.log.some(entry => entry.startsWith('publish:')), false, 'the same height is not published again');

    environment.rects.shell.height = 64;
    environment.resize();
    assert.deepEqual(environment.log.filter(entry => entry.startsWith('publish:')), ['publish:--tm-document-ruler-block-size:64px']);
    tracking.dispose();
});

test('a hidden ruler (the phone, the print preview) publishes 0', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.shell.hidden = true;
    environment.log.length = 0;

    environment.resize();

    assert.deepEqual(environment.log.filter(entry => entry.startsWith('publish:')), ['publish:--tm-document-ruler-block-size:0px']);
    tracking.dispose();
});

test('the alignment writes only what changed: the same page position writes nothing on the next frame', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.scroll();
    environment.runFrame();
    environment.log.length = 0;

    environment.scroll();
    environment.runFrame();
    assert.equal(environment.log.some(entry => entry.startsWith('write:')), false);

    environment.rects.page.left = 60;
    environment.scroll();
    environment.runFrame();
    assert.deepEqual(environment.log.filter(entry => entry.startsWith('write:margin')), ['write:margin:30px']);
    tracking.dispose();
});

test('alignNow (after a layout) aligns synchronously, and cancels the frame a scroll queued', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.scroll();
    environment.log.length = 0;

    tracking.alignNow();
    assert.equal(environment.log.filter(entry => entry.startsWith('write:margin')).length, 1);
    environment.runFrame();
    assert.equal(environment.log.filter(entry => entry.startsWith('write:margin')).length, 1, 'the queued frame had nothing left to do');
    tracking.dispose();
});

test('dispose removes the scroll listener, cancels a queued frame, disconnects the observer and unpublishes the block size', () => {
    const environment = createEnvironment();
    const tracking = createTracking(environment);
    environment.resize();
    environment.scroll();

    tracking.dispose();

    assert.equal(environment.listenerCount(), 0);
    assert.equal(environment.observerDisconnected(), true);
    assert.equal(environment.editorProps.has('--tm-document-ruler-block-size'), false);
    environment.log.length = 0;
    environment.runFrame();
    assert.deepEqual(environment.log, [], 'the cancelled frame does not run');
});

test('without a ResizeObserver the block size is published once at attach and after an alignNow', () => {
    const environment = createEnvironment();
    environment.view.ResizeObserver = undefined;
    const tracking = createTracking(environment);
    assert.equal(environment.editorProps.get('--tm-document-ruler-block-size'), '40px');

    environment.rects.shell.height = 52;
    tracking.alignNow();
    assert.equal(environment.editorProps.get('--tm-document-ruler-block-size'), '52px');
    tracking.dispose();
});
