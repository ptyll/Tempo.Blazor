// CSP-safe interop module of Tempo.Blazor.Spreadsheet (plan 146c7e1b, phase 46).
//
// TmSpreadsheet used to reach the browser through `IJSRuntime.InvokeVoidAsync("eval", ...)` for the
// two things Blazor cannot do alone: opening the native file chooser of the hidden XLSX <input> and
// saving the exported workbook. An evaluated string is refused by a Content-Security-Policy without
// `unsafe-eval`, so both are named exports of this ES module now, imported through
// IJSObjectReference (no <script> tag in the host). Nothing in this file compiles a string.
//
// Node tests: npm run test:spreadsheet (__tests__/spreadsheet-interop.test.mjs).

/**
 * Opens the native file chooser of a hidden <input type="file">. It has to run inside the click that
 * asked for it (transient user activation), which the awaited module call keeps within the window.
 * @param {string} id DOM id of the input.
 * @returns {boolean} whether an element with a click() was found.
 */
export function clickElementById(id) {
  const element = typeof id === 'string' && id ? document.getElementById(id) : null;
  if (element && typeof element.click === 'function') {
    element.click();
    return true;
  }
  return false;
}

/**
 * Saves bytes the host already holds as a file download: base64 -> Blob -> object URL -> anchor click.
 * The file name is passed as DATA (it used to be interpolated into evaluated source).
 * @param {string} fileName suggested file name.
 * @param {string} base64 the file content.
 * @param {string} [contentType] MIME type; defaults to application/octet-stream.
 */
export function downloadBase64(fileName, base64, contentType) {
  const binary = atob(base64 || '');
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  const blob = new Blob([bytes], { type: contentType || 'application/octet-stream' });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName || 'download';
  anchor.style.display = 'none';
  document.body.appendChild(anchor);
  anchor.click();
  document.body.removeChild(anchor);
  // click() only QUEUES the download: a download manager or a slow disk may read the blob URL well after
  // this turn, so revoking it at once can truncate or cancel the file. Release it after 40 s instead.
  setTimeout(() => URL.revokeObjectURL(url), 40000);
}
