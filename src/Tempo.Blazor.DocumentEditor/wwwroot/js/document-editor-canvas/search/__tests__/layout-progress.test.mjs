import assert from 'node:assert/strict';
import test from 'node:test';
import { createLayoutProgressWatcher } from '../layout-progress.mjs';

// A manual clock: timers run only when the test advances it, so "debounced" and "only when the layout changed" are asserted without wall-clock waits.
function createClock() {
    let now = 0;
    let nextId = 1;
    const timers = new Map();
    return {
        setTimer(callback, delay) { const id = nextId++; timers.set(id, { callback, at: now + delay }); return id; },
        clearTimer(id) { timers.delete(id); },
        advance(ms) {
            now += ms;
            for (const [id, timer] of [...timers]) {
                if (timer.at <= now) { timers.delete(id); timer.callback(); }
            }
        },
        pending: () => timers.size,
    };
}

function setup(initial) {
    const clock = createClock();
    const state = { pageCount: 1, laidPages: 1, complete: false, version: 1, ...initial };
    const notifications = [];
    const watcher = createLayoutProgressWatcher({
        read: () => ({ ...state }),
        notify: payload => notifications.push(payload),
        debounceMs: 300,
        setTimer: clock.setTimer,
        clearTimer: clock.clearTimer,
    });
    return { clock, state, notifications, watcher };
}

test('a render that changed nothing about the layout notifies nobody and starts no timer', () => {
    const { clock, notifications, watcher } = setup();
    watcher.onRender();
    watcher.onRender();
    clock.advance(1000);
    assert.equal(notifications.length, 0);
    assert.equal(clock.pending(), 0, 'a render that did not change the layout schedules nothing');
});

test('a layout that advanced notifies ONCE, 300 ms after the last change (a burst of renders is one notification)', () => {
    const { clock, state, notifications, watcher } = setup();
    for (let laid = 2; laid <= 6; laid += 1) {
        state.pageCount = laid;
        state.laidPages = laid;
        watcher.onRender();
        clock.advance(100);
    }
    assert.equal(notifications.length, 0, 'still inside the debounce window of the last change');
    clock.advance(300);
    assert.equal(notifications.length, 1);
    assert.deepEqual(notifications[0], { pageCount: 6, layoutComplete: false });
});

test('the page count, the progressive layout, the completion and an edit (model version) each count as a layout change', () => {
    const { clock, state, notifications, watcher } = setup();
    state.pageCount = 2; watcher.onRender(); clock.advance(300);
    state.laidPages = 3; watcher.onRender(); clock.advance(300);
    state.complete = true; watcher.onRender(); clock.advance(300);
    state.version = 2; watcher.onRender(); clock.advance(300);
    assert.equal(notifications.length, 4);
    assert.equal(notifications.at(-1).layoutComplete, true);
});

test('a change that settles back to the notified state sends nothing', () => {
    const { clock, state, notifications, watcher } = setup();
    state.version = 2; watcher.onRender();
    state.version = 1; watcher.onRender();
    clock.advance(300);
    assert.equal(notifications.length, 0);
});

test('dispose cancels the pending notification and ignores later renders', () => {
    const { clock, state, notifications, watcher } = setup();
    state.version = 2;
    watcher.onRender();
    watcher.dispose();
    clock.advance(1000);
    state.version = 3;
    watcher.onRender();
    clock.advance(1000);
    assert.equal(notifications.length, 0);
    assert.equal(clock.pending(), 0);
});

test('a throwing notify never breaks the render that triggered it', () => {
    const clock = createClock();
    const state = { pageCount: 1, laidPages: 1, complete: false, version: 1 };
    const watcher = createLayoutProgressWatcher({
        read: () => ({ ...state }), notify: () => { throw new Error('disposed'); },
        debounceMs: 300, setTimer: clock.setTimer, clearTimer: clock.clearTimer,
    });
    state.version = 2;
    assert.doesNotThrow(() => { watcher.onRender(); clock.advance(300); });
});
