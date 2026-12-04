// Node unit tests for spreadsheet-interop.js (CSP-safe replacement of the former eval interop).
// Run: npm run test:spreadsheet
import assert from 'node:assert/strict';
import { afterEach, mock, test } from 'node:test';

const MODULE = new URL('../spreadsheet-interop.js', import.meta.url);

const saved = {};
function install(globals) {
  for (const [k, v] of Object.entries(globals)) {
    saved[k] = Object.getOwnPropertyDescriptor(globalThis, k);
    Object.defineProperty(globalThis, k, { value: v, configurable: true, writable: true });
  }
}
afterEach(() => {
  for (const [k, d] of Object.entries(saved)) {
    if (d) Object.defineProperty(globalThis, k, d); else delete globalThis[k];
    delete saved[k];
  }
});

test('clickElementById clicks the element and reports it', async () => {
  const { clickElementById } = await import(MODULE);
  let clicks = 0;
  install({ document: { getElementById: id => (id === 'file-1' ? { click: () => clicks++ } : null) } });
  assert.equal(clickElementById('file-1'), true);
  assert.equal(clicks, 1);
});

test('clickElementById answers false for a missing element, an empty id and a non-string', async () => {
  const { clickElementById } = await import(MODULE);
  install({ document: { getElementById: () => null } });
  assert.equal(clickElementById('nope'), false);
  assert.equal(clickElementById(''), false);
  assert.equal(clickElementById(null), false);
});

test('downloadBase64 builds a Blob from the bytes, clicks an anchor and revokes the URL only after 40 s', async () => {
  const { downloadBase64 } = await import(MODULE);
  mock.timers.enable({ apis: ['setTimeout'] });
  try {
    const events = [];
    let blob;
    const anchor = { style: {}, click: () => events.push(['click', anchor.href, anchor.download]) };
    install({
      document: {
        createElement: tag => { assert.equal(tag, 'a'); return anchor; },
        body: { appendChild: a => events.push(['append', a === anchor]), removeChild: a => events.push(['remove', a === anchor]) },
      },
      URL: {
        createObjectURL: b => { blob = b; return 'blob:fake'; },
        revokeObjectURL: u => events.push(['revoke', u]),
      },
    });
    downloadBase64("a'b.xlsx", Buffer.from([1, 2, 3, 255]).toString('base64'), 'application/x-test');
    assert.deepEqual(events, [['append', true], ['click', 'blob:fake', "a'b.xlsx"], ['remove', true]]);
    assert.equal(blob.size, 4);
    assert.equal(blob.type, 'application/x-test');
    assert.deepEqual([...new Uint8Array(await blob.arrayBuffer())], [1, 2, 3, 255]);

    // A slow or queued download (Blazor Server, a download manager) still needs the URL: no revoke early.
    mock.timers.tick(39_999);
    assert.equal(events.some(e => e[0] === 'revoke'), false);
    mock.timers.tick(1);
    assert.deepEqual(events.at(-1), ['revoke', 'blob:fake']);
  } finally {
    mock.timers.reset();
  }
});

test('downloadBase64 falls back to a generic name and type', async () => {
  const { downloadBase64 } = await import(MODULE);
  let blob;
  const anchor = { style: {}, click() {} };
  install({
    document: { createElement: () => anchor, body: { appendChild() {}, removeChild() {} } },
    URL: { createObjectURL: b => { blob = b; return 'blob:x'; }, revokeObjectURL() {} },
  });
  downloadBase64('', '');
  assert.equal(anchor.download, 'download');
  assert.equal(blob.type, 'application/octet-stream');
  assert.equal(blob.size, 0);
});
