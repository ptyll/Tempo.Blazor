// CSP-safe helpers of the shared demo UI (plan 146c7e1b, phase 46).
//
// The demo pages used to run small `InvokeVoidAsync("eval", ...)` snippets. A Content-Security-Policy
// without `unsafe-eval` (the demo's ?csp=1 variant) refuses them, so each snippet is a named export
// here, imported through IJSObjectReference. Nothing in this file compiles a string. Same pattern as
// demo-app-ready.js and tmNotionEditor.clickElement.

/** Mirrors the chosen demo culture into a cookie so a Server host sees it on the next full request. */
export function setCultureCookie(culture) {
  document.cookie = `tm-demo-culture=${encodeURIComponent(culture)};path=/;max-age=31536000;samesite=lax`;
  // A Server round-trip is too late for the first paint of the next page; flip html.dir now.
  // ar-XA is the demo/test-only RTL fixture (.NET TextInfo.IsRightToLeft). Never persist "ar".
  try {
    const rtl = typeof culture === 'string' && /^ar(-|$)/i.test(culture);
    document.documentElement.dir = rtl ? 'rtl' : 'ltr';
  } catch (e) { /* document may be unavailable during prerender */ }
}

/** Focuses an element by id (no-op when it is not in the DOM). */
export function focusById(id) {
  const element = document.getElementById(id);
  if (element && typeof element.focus === 'function') {
    element.focus();
  }
}

/** Reads the selection range of the focused text control as "start – end" (a dash when there is none). */
export function readFocusedSelection() {
  const active = document.activeElement;
  return active && active.selectionStart != null
    ? active.selectionStart + ' – ' + active.selectionEnd
    : '–';
}

/**
 * Installs window.tmNotionDemo.<method>() helpers used by the Notion E2E suite: each POSTs the named
 * seed scenario to the demo API and reloads the page once the store is seeded.
 */
export function installNotionSeedMethods(apiBase, methods) {
  // Return the fetch promise. A fire-and-forget POST plus an immediate reload aborts the seed
  // (net::ERR_ABORTED) and the next panel opens against the pre-seed store - blog lists then render
  // "0 posts". The reload is scheduled only after the API has answered.
  const seed = scenario => fetch(`${apiBase}/api/notion/e2e/seed/${encodeURIComponent(scenario)}`, { method: 'POST' })
    .then(response => {
      if (!response.ok) {
        throw new Error(`Notion E2E seed '${scenario}' failed with ${response.status}`);
      }
      window.setTimeout(() => window.location.reload(), 0);
      return true;
    });
  window.tmNotionDemoApiBase = apiBase;
  window.tmNotionDemo = window.tmNotionDemo || {};
  for (const method of methods) {
    window.tmNotionDemo[method] = () => seed(method);
  }
}

/** Saves base64 content as a file download (blob URL, no data: URI, file name passed as data). */
export function downloadBase64(fileName, base64, contentType) {
  const binary = atob(base64 || '');
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  const url = URL.createObjectURL(new Blob([bytes], { type: contentType || 'application/octet-stream' }));
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName || 'download';
  anchor.style.display = 'none';
  document.body.appendChild(anchor);
  anchor.click();
  document.body.removeChild(anchor);
  // click() only queues the download; keep the blob URL alive for 40 s so a slow download is not cut.
  setTimeout(() => URL.revokeObjectURL(url), 40000);
}
