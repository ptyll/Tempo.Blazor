// TmTagPicker AllowCreate search: Enter must never submit a host form. A wrong chord match either
// swallows a key the user needs (a static @onkeydown:preventDefault would also swallow Tab) or lets
// the first Enter submit the form (the delayed render-time preventDefault flag only arms the *next*
// keydown). Both are contract bugs, so the matching is pinned.
//
// The guard is PER ELEMENT (a WeakMap): two pickers on one page must not disarm each other.
import test from 'node:test';
import assert from 'node:assert/strict';

import {
  attachEnterGuard,
  detachEnterGuard,
  isEnterGuardAttached,
} from '../tm-tag-picker-search.js';

function fakeElement() {
  const listeners = [];
  return {
    listeners,
    addEventListener(type, handler, capture) {
      listeners.push({ type, handler, capture });
    },
    removeEventListener(type, handler) {
      const index = listeners.findIndex((entry) => entry.handler === handler);
      if (index >= 0) listeners.splice(index, 1);
    },
    fire(event) {
      for (const entry of [...listeners]) entry.handler(event);
    },
  };
}

function key(init) {
  return {
    ctrlKey: false,
    metaKey: false,
    altKey: false,
    shiftKey: false,
    isComposing: false,
    keyCode: 0,
    key: '',
    code: '',
    defaultPrevented: false,
    preventDefault() {
      this.defaultPrevented = true;
    },
    ...init,
  };
}

test('Enter is cancelled so a host form never submits', () => {
  const element = fakeElement();
  assert.equal(attachEnterGuard(element), true);
  assert.equal(isEnterGuardAttached(element), true);

  const event = key({ key: 'Enter', code: 'Enter' });
  element.fire(event);

  assert.equal(event.defaultPrevented, true);
  detachEnterGuard(element);
  assert.equal(isEnterGuardAttached(element), false);
});

test('every other key keeps its default (Tab, arrows, typing, Escape)', () => {
  const element = fakeElement();
  attachEnterGuard(element);

  for (const event of [
    key({ key: 'Tab', code: 'Tab' }),
    key({ key: 'ArrowDown', code: 'ArrowDown' }),
    key({ key: 'ArrowUp', code: 'ArrowUp' }),
    key({ key: 'Escape', code: 'Escape' }),
    key({ key: 'a', code: 'KeyA' }),
    key({ key: ' ', code: 'Space' }),
  ]) {
    element.fire(event);
    assert.equal(event.defaultPrevented, false, `${event.key} must keep its default`);
  }

  detachEnterGuard(element);
});

test('an IME composition Enter is left alone so the composition can finish', () => {
  const element = fakeElement();
  attachEnterGuard(element);

  const composing = key({ key: 'Enter', isComposing: true });
  element.fire(composing);
  assert.equal(composing.defaultPrevented, false);

  const legacy = key({ key: 'Enter', keyCode: 229 });
  element.fire(legacy);
  assert.equal(legacy.defaultPrevented, false);

  detachEnterGuard(element);
});

test('the listener is attached in the capture phase and never stops propagation', () => {
  const element = fakeElement();
  attachEnterGuard(element);

  assert.equal(element.listeners.length, 1);
  assert.equal(element.listeners[0].capture, true);

  const event = key({
    key: 'Enter',
    stopPropagation() { throw new Error('must not stop propagation'); },
  });
  element.fire(event);
  assert.equal(event.defaultPrevented, true);

  detachEnterGuard(element);
});

test('attaching twice to the same element keeps exactly one listener', () => {
  const element = fakeElement();

  attachEnterGuard(element);
  attachEnterGuard(element);

  assert.equal(element.listeners.length, 1, 'a re-render must not stack listeners');
  detachEnterGuard(element);
  assert.equal(element.listeners.length, 0);
});

test('two search fields keep independent guards: detaching one leaves the other armed', () => {
  const first = fakeElement();
  const second = fakeElement();

  attachEnterGuard(first);
  attachEnterGuard(second);

  assert.equal(isEnterGuardAttached(first), true);
  assert.equal(isEnterGuardAttached(second), true);

  detachEnterGuard(first);
  assert.equal(isEnterGuardAttached(first), false, 'the disposed picker releases its own input');
  assert.equal(first.listeners.length, 0);

  assert.equal(isEnterGuardAttached(second), true, 'the other picker must stay guarded');
  assert.equal(second.listeners.length, 1);

  const event = key({ key: 'Enter' });
  second.fire(event);
  assert.equal(event.defaultPrevented, true);

  detachEnterGuard(second);
  assert.equal(second.listeners.length, 0);
});

test('a null element is a no-op, and detaching an unguarded element is safe', () => {
  assert.equal(attachEnterGuard(null), false);
  assert.equal(isEnterGuardAttached(null), false);
  const element = fakeElement();
  assert.equal(detachEnterGuard(element), false);
  assert.equal(detachEnterGuard(null), false);
  assert.equal(attachEnterGuard(element), true);
  assert.equal(detachEnterGuard(element), true);
});
