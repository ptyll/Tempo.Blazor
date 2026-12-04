# `document-editor/` JS modules

The canvas editor (`../document-editor-canvas/`) is the ONLY renderer of `TmDocumentEditor`.
This directory holds the small set of shared, DOM-free modules the canvas engine imports, plus the
`interop/` ES modules the Razor components load through `IJSObjectReference`.

The legacy DOM WYSIWYG chain that used to live here (`render/`, `runtime/`, the render host, the
history / input / objects / core modules that only that chain used, and the monolith extraction notes
that described it) was deleted in plan 146c7e1b phase 28 (decision `DE-LEGACY-WYSIWYG-JS-REMOVED`).
`../document-editor-canvas/__tests__/no-legacy-surface-imports.test.mjs` keeps it deleted: `render/` and
`runtime/` must not exist, no module may import `core-engine/render-host.mjs`, and no module in this
directory may exist that nothing loads (every non-test `.mjs` must be reachable from a non-test canvas module or from a module a
Razor / `.cs` file loads; a module only its own test imports is an orphan).

## What stays

| Folder | Used by | Content |
|--------|---------|---------|
| `interop/` | Razor / `.cs` (`IJSObjectReference`) | `browser-globals`, `field-popover-guard`, `find-panel-keys`, `menu-keys`, `region-cycle`, `side-panel-tabs` (+ `__tests__/`) |
| `layout/` | canvas pagination, headless bundle | paragraph engine, line breaker, font metrics and advances, grapheme / bidi, text exclusions, caret intervals (+ `__tests__/`) |
| `core/` | canvas collaboration / layout | `helpers`, `indexes`, `inline-runs`, `marks`, `run-finders`, `normalize-target`, `text-helpers`, `text-transform`, `value-readers`, `export-types` |
| `core-engine/` | canvas collaboration, proofing, hit testing | `operations` (OT transform), `collab-client`, `caret`, `hit-test`, `selection-overlay`, `word-list-checker` (+ `__tests__/`) |
| `objects/` | canvas image / textbox layout | wrap modes, geometry, anchored drawing layout / position / collector |
| `history/` | `operation-types` only | the operation type constants |

## Build and tests

```bash
npm run build:document-editor         # headless layout bundle (src/Tempo.Blazor.DocumentFormats/HeadlessLayout/)
npm run check:document-editor-bundle  # drift gate: the committed bundle must equal a fresh esbuild
npm run test:document-editor          # node --test over this directory, document-editor-canvas/ and scripts/
```

The headless bundle is built from `document-editor-canvas/headless-layout-entry.mjs`; deleting an
unreachable module never changes it (the phase 28 deletion left its hash identical).
