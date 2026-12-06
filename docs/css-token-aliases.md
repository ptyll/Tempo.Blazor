# CSS token aliases

Canonical names for the redesign tokens, and the aliases that analyses kept inventing for tokens
that already exist. Source: `output/imagegen/tempo-reimagined/analysis/00-cross-cutting.md` §7.3.

**Do not add an ad-hoc alias to the core.** A name in the left column is not a token; use the
right column. `scripts/audit-css-strict.mjs` reports a `var(--tm-*)` whose token is defined
nowhere, fallback or not, so a new alias fails CI instead of rendering its fallback forever.

| Alias used in analyses | Canonical token |
|---|---|
| `--tm-primary` | `--tm-color-primary` |
| `--tm-border` | `--tm-border-color` |
| `--tm-border-subtle` | `--tm-color-border-subtle` |
| `--tm-bg-subtle` | `--tm-bg-surface-secondary` |
| `--tm-bg-hover` | `--tm-color-surface-hover` |
| `--tm-surface-2` | `--tm-bg-surface-secondary` |
| `--tm-text-on-primary` | `--tm-color-on-primary` |
| `--tm-color-white` (as text on a primary fill) | `--tm-color-on-primary` |
| `--tm-color-primary-focus` | `--tm-focus-ring` |
| `--tm-radius` | `--tm-radius-md` |
| `--tm-text` | `--tm-text-primary` |
| `--tm-text-2` | `--tm-text-secondary` |
| `--tm-accent` | `--tm-color-primary` |
| `--tm-danger` | `--tm-color-danger` |
| `--tm-hover` | `--tm-color-surface-hover` |
| `--tm-bg-2` | `--tm-bg-surface-secondary` |
| `--tm-color-primary-100`, `--tm-color-primary-soft`, `--tm-accent-subtle` | `--tm-color-primary-subtle` |
| `--tm-color-primary-700`, `--tm-accent-hover` | `--tm-color-primary-hover` |
| `--tm-on-primary` | `--tm-color-on-primary` |
| `--tm-text-color` | `--tm-text-primary` |
| `--tm-bg-1`, `--tm-surface` | `--tm-bg-surface` |
| `--tm-surface-elevated` | `--tm-color-surface-elevated` |
| `--tm-hover-bg` | `--tm-color-surface-hover` |
| `--tm-green` | `--tm-color-success` |
| `--tm-red` | `--tm-color-danger` |
| `--tm-yellow`, `--tm-warning` | `--tm-color-warning` |
| `--tm-border-strong` | `--tm-border-color-strong` |
| `--tm-color-border` | `--tm-border-color` |

## Tokens added for the redesign

Declared in `tokens.css` and re-declared in `tokens-dark.css` — EXCEPT the paper tokens
(`--tm-paper*`), which are theme-invariant literal light values declared only in `tokens.css`
(no `var()` alias, no dark re-declaration; see the table). A token that exists only on
`:root` substitutes its `var()` where it is declared, so a dark theme switched on a parent
element would inherit the light value — which is why every alias-valued one of these is named
again in the dark file.

| Token | Light | Purpose |
|---|---|---|
| `--tm-paper` | `#ffffff` (literal) | Theme-invariant paper. A printed/exported page stays white in EVERY theme; declared only in `tokens.css`, never re-declared in `tokens-dark.css` — absence under the dark selector is what guarantees it. |
| `--tm-paper-ink` | `#1f2937` (literal, gray-800) | Theme-invariant ink on paper. 14.7:1 on white. Same light-only declaration rule as `--tm-paper`. |
| `--tm-paper-ink-muted` | `#4b5563` (literal, gray-600) | Muted ink on paper (today's diagram node ink). 7.6:1 on white. Same light-only declaration rule. |
| `--tm-paper-border` | `#d1d5db` (literal, gray-300) | Page edge drawn around the paper. Same light-only declaration rule. |
| `--tm-paper-backdrop` | `#f3f4f6` (literal, gray-100) | Area outside the page. Same light-only declaration rule. A host override reaches the diagram canvas in LIGHT themes only (see `--tm-canvas-backdrop`). |
| `--tm-paper-marker-info` / `-success` / `-danger` / `-change` and the `-stroke` steps | wash hues `#06b6d4` / `#22c55e` / `#dc2626` / `#7c3aed`; lines `#0e7490` / `#15803d` / `#b91c1c` (all literal) | Hues of the document editor's comment and revision markers, which are translucent washes painted on the white page (phase 33, decision `DE-MARKER-WASH-PARITY`). The themed info/success/danger tokens brighten in dark and fade on white at the same alpha; these keep the light-theme intensity in every theme, and the `-stroke` steps (underline / strike at full strength) clear 3:1 on the paper. The editor re-exposes them as the `--tm-document-marker-*` knobs on `.tm-document-editor`; a host re-points THOSE (the `--tm-document-highlight-*` tokens are the search / compare / diff chrome only). A resolved comment uses `--tm-paper-ink-muted`. Same light-only declaration rule as `--tm-paper`. Measured on the default white page (a host that repoints `--tm-paper` must re-check the ratios). Guarded by `DocumentEditorMarkerWashParityTests`. |
| `--tm-canvas-backdrop` | `var(--tm-paper-backdrop)` (dark: `#09090b`) | The area OUTSIDE a drawing canvas's page — THEME-AWARE (light keeps the paper-backdrop gray; dark sinks to zinc-950 so the zinc-800 page floats on it at ≥1.2:1 — the workspace tone measured only ~1.19:1). The DiagramEditor resolves it through the `--tm-diagram-backdrop` alias on `.tm-diagram-canvas`. |
| `--tm-canvas-paper` | `var(--tm-paper)` (dark: `#27272a`) | The diagram page fill and the default stencil body fill — THEME-AWARE since TG-004: a drawing canvas is not a printed page, so the dark theme flips it to the `DiagramSvgPalette.Dark` steps. The DiagramEditor resolves it through `--tm-diagram-paper` on `.tm-diagram-canvas`. |
| `--tm-canvas-paper-ink` | `var(--tm-paper-ink)` (dark: `#e5e7eb`) | Outline ink of paper-painted shapes (BPMN outlines, edge defaults). Alias target of `--tm-diagram-node-stroke`. |
| `--tm-canvas-paper-ink-muted` | `var(--tm-paper-ink-muted)` (dark: `#a1a1aa`) | Muted canvas label ink. Alias target of `--tm-diagram-node-ink`. |
| `--tm-canvas-paper-border` | `var(--tm-paper-border)` (dark: `#3f3f46`) | Page edge and stencil table-cell borders. |
| `--tm-canvas-grid` / `--tm-canvas-grid-strong` | `#e5e7eb` / `#d1d5db` (dark: `#3f3f46` / `#52525b`) | Minor/major grid lines (`.tm-diagram-grid-line` / `--strong`). |
| `--stencil-fill` / `--stencil-stroke` / `--stencil-stroke-width` / `--stencil-text` / `--stencil-accent` | `var(--tm-canvas-paper)` / `var(--tm-canvas-paper-ink)` / `1.5px` / `var(--tm-canvas-paper-ink)` / `var(--tm-color-primary)` | TG-004: the five tokens the DiagramEditor stencil templates reference — the default paints of a stencil shape when neither the node's style nor the stencil layout sets one. Re-declared on the dark roots so a parent-scoped dark theme recomputes them. The unprefixed names are the catalogued LEGACY exception to the `--tm-` prefix rule (the stencil templates predate the prefix). **A scoped override of `--tm-canvas-paper` does NOT re-point them** — a custom property substitutes its `var()` where it is declared, so an override of the alias target in a descendant scope leaves the `--stencil-*` values frozen at their root-computed colours; re-declare the `--stencil-*` tokens in the SAME scope (the `@media print` blocks in `_diagram-editor.css` and `TmModelingViewer.razor.css` show the pattern). |
| `--tm-bg-workspace` | alias of `--tm-bg-page` | Canvas behind cards. Only the indigo theme overrides it; `--tm-bg-page` never moves. |
| `--tm-radius-card` | `--tm-radius-lg` | Cards. Equal to today's card radius, so consuming it changes nothing. |
| `--tm-radius-control` | `--tm-radius-md` | Buttons, inputs, chips. Equal to today's control radius. |
| `--tm-shadow-card` | `--tm-shadow-md` | Resting card elevation. |
| `--tm-shadow-popover` | `--tm-shadow-lg` | Popovers, menus, sheets. |
| `--tm-touch-target` | `2.75rem` (44px) | Minimum target size (WCAG 2.5.5). |
| `--tm-sidebar-item-active-bg` | `var(--tm-color-primary-subtle)` | Active TmSidebar wash. Re-declared on both dark roots. |
| `--tm-sidebar-item-active-color` | `var(--tm-color-primary)` | Active TmSidebar ink. Re-declared on both dark roots. |
| `--tm-dropdown-item-min-height` | `auto` | Base `.tm-dropdown-item` min-height. Coarse + sheet still apply `--tm-touch-target`. |
| `--tm-dashboard-control-min-height` | `auto` | `min-block-size` of the dashboard switcher / toolbar / empty buttons. Does not change global `.tm-btn`. |
| `--tm-focus-ring` | `0 0 0 2px var(--tm-bg-surface), 0 0 0 4px var(--tm-color-primary)` | A whole `box-shadow` value: a surface gap, then a primary ring. |
| `--tm-border-color-strong` | `--tm-color-gray-500` (dark: `--tm-color-gray-400`) | A separator that holds 3:1. gray-400 is 2.54:1 in light. |
| `--tm-status-{open,inprogress,done,closed}-{bg,fg}` | see `tokens.css` | Task status chips. The suffix is the lower-cased `TmWorkItemStatus`. Text on the fill holds 4.5:1. |
| `--tm-priority-{lowest,low,medium,high,highest}` | see `tokens.css` | Priority glyphs. The suffix is the lower-cased `TmWorkItemPriority`. Held to 3:1 against the page. |
| `--tm-scheduler-event-fg` | `--tm-color-white` | Text on an event whose fill is a consumer-supplied colour. |

## Indigo theme

`theme-indigo.css` is opt-in (decision G4). The blue scale stays the default. Set
`data-tm-theme="indigo"` on `<html>`, the same element that carries the `:root` aliases, so
every alias derived from the primary and gray scales recomputes. **Subtree theming is not
supported**: portaled overlays and sheets render outside the subtree and would keep the default
scale. Dark mode is the same element plus `data-theme="dark"` (or `.tm-dark`), and a dark region
nested inside the indigo root is covered by the descendant selectors. The theme overrides only
`--tm-bg-workspace`; the host paints that token itself.

The demo exposes the switch and persists the choice under `tm-demo-color-theme` in
`localStorage`.

A consumer override of a `var()`-valued token must target all three selectors a theme block uses —
`:root`, `[data-theme="dark"]` and `.tm-dark`. A custom property substitutes its `var()` where it is
declared, so an override that lives only on `:root` computes with the light value and a dark region
never sees it:

```css
:root, [data-theme="dark"], .tm-dark { --tm-focus-ring: var(--tm-shadow-focus); }
```

## Translucent fills

Write a translucent fill as `color-mix(in srgb, var(--tm-color-primary) 15%, transparent)`, not as
`rgba(var(--tm-color-primary-500-rgb), 0.15)`. The channel tokens exist for the cases a
`color-mix()` cannot express.

## Deprecated aliases

- `--tm-color-primary-light` — **deprecated since 2.12.0**, use `--tm-color-primary-subtle`
  (with `--tm-color-primary-subtle-hover` for the hover step). The deprecated alias resolves to
  `--tm-color-primary-300`, which as a tint behind text reaches only ~2.87:1 — a contrast trap,
  not a subtle background. The token itself stays declared (public since 2.11.0, both in
  `tokens.css` and `tokens-dark.css`) so existing consumers keep rendering; new code must not
  reach for it.

## What the strict audit enforces

`scripts/audit-css-strict.mjs` reports four kinds, and a component dark block is an error, not a
warning:

- `undefined-token` — a `var(--tm-*)` whose token is defined nowhere, fallback or not. Tokens set
  from script at runtime count as defined.
- `color-literal` — a hex, `rgb()`, `rgba()`, `hsl()`, `hsla()`, or the named colours `white` and
  `black` standing alone, outside the token and theme files. A custom-property definition matching
  `--tm-<name>-(palette|option|role|annotation|category)-<name>` is data and is exempt. Widening the
  detector to named colours surfaced debt the previous baseline could not see; that debt was frozen
  once, and the count may only shrink from there.
- `white-on-primary` — a rule whose body paints a primary fill and sets its colour to `#fff`,
  `#ffffff`, `white`, or `var(--tm-color-white)`. Judged per rule, so the two declarations may be
  on different lines.
- `component-dark` — a `[data-theme="dark"]` or `.tm-dark` block inside a component stylesheet.

A deprecated alias may live only in a package `*-variables.css`, and only with the phase that
removes it named next to it.
