# TmInputOptions — when text inputs commit

Host-wide (DI) and per-tree (`TmInputOptionsProvider`) defaults for whether a text input raises
`ValueChanged` on every `input` event or only on `change`/`blur`. Implemented in **2.19.0**
(decision `INPUT-OPTIONS-IMMEDIATE` / ADR-0008). The resolve order is:

1. the component's explicit parameter,
2. the cascaded `TmInputOptionsProvider` (`ImmediateByDefault`; `null` passes the outer cascade),
3. `IOptions<TmInputOptions>` from `AddTempoBlazor` / `Configure<TmInputOptions>`,
4. the component's own fallback.

`ImmediateByDefault` is `bool?` (default `null` = not set). Without options nothing changes.
`TmInputOptionsProvider` uses `IsFixed=false` so a runtime change re-renders consumers. Nested
`CascadingValue` always shadows; a provider with `ImmediateByDefault=null` passes the outer cascade.

Inject is **optional**: bUnit without `IOptions<TmInputOptions>` does not crash (`GetService`).

## Which inputs are governed

| Component | Governed? | Why |
|-----------|-----------|-----|
| **`TmTextArea`** | **Yes** | Already has `Immediate` (`bool`, default `false`): `ValueChanged` on change/blur, or on input when true. Keeps `bool Immediate`; additive `bool? ImmediateMode` is the explicit override (`true`/`false`). `Immediate="true"` always wins. Default / `Immediate="false"` does **not** block options (otherwise a global default could never turn TextArea on). Forced blur-commit under `ImmediateByDefault=true` is `ImmediateMode="false"` only. Fallback stays `false`. |
| **`TmTextInput`** | **Yes** | Additive `bool? Immediate`: `null` or `true` = today's every-keystroke behaviour; `false` = change/blur only. Options change it only when `ImmediateByDefault = false`. Fallback stays `true`. |
| **`TmNumberInput`** | **No** | Only `@onchange`. It does not distinguish input from change, so Immediate would invent a channel. |
| **`TmSearchInput`** | **No** | Own `DebounceMs` model on input, with change cancelling the pending timer. Immediate would collide with debounce. |
| **`TmDecimalInput`** | **No** | Distinguishes input (`_liveText`) from change (parse + culture format). Committing on every keystroke would break in-progress text (`"1,"`, `"1.2e"`) and culture-aware formatting. |
| Other inputs (`TmSelect`, `TmCheckbox`, `TmToggle`, `TmOtpInput`, pickers, …) | **No** | Each has its own commit model; ImmediateByDefault is about text `input` vs `change`. |

This list is closed for 2.19. Extending it is a separate decision.

## Host setup

```csharp
// Program.cs — no new AddTempoBlazor overload
builder.Services.AddTempoBlazor();
builder.Services.Configure<TmInputOptions>(o => o.ImmediateByDefault = true);
```

```razor
<TmInputOptionsProvider ImmediateByDefault="true">
    <TmTextArea @bind-Value="_notes" />
    @* Immediate="false" does NOT opt this field out — use ImmediateMode="false" *@
    <TmTextArea ImmediateMode="false" @bind-Value="_title" />
</TmInputOptionsProvider>
```

## Compatibility

Changing `TmTextArea.Immediate` from `bool` to `bool?` is Razor-assignment compatible (`Immediate="true"`)
but **breaks C# reads** (`if (ta.Immediate)`) and the binary signature. 2.19 keeps the `bool` and
ships additive `ImmediateMode`. See [ADR-0008](adr/0008-input-options-immediate.md).

## `TmTextArea` AllowExpand: edit in a fullscreen modal

`AllowExpand` (default `false`, markup byte-identical when off) adds an icon button at the top right of the field and the
Ctrl+Shift+F chord on the textarea; both open the SAME value in a fullscreen `TmModal` (`MobilePresentation.Fullscreen`,
`TrackVirtualKeyboard`, so the Done footer clears the on-screen keyboard).

- **Live, no commit or cancel.** The big textarea shares `Value` and raises `ValueChanged` on every `input` (independent of
  `Immediate`); `MaxLength` (with a `{n} / {max}` counter), `Error` (role, `aria-invalid`, `aria-describedby`), `Placeholder`,
  `Required` and `ReadOnly` (a read-only big field) follow the inline one. "Done", Escape and the modal's close button only
  return to the page. `Disabled` renders no button and ignores the chord.
- **Title.** `ExpandedTitle`, else `Label`, else the localized `TmTextArea_ExpandedTitleFallback`.
- **Controlled / uncontrolled (`Expanded` + `ExpandedChanged`).** Without `ExpandedChanged` the parameter seeds the state and only a
  real change of it re-applies (a parent re-render never undoes the user's toggle). With `@bind-Expanded` the parameter is the
  single source of truth: a click or a close only REQUESTS the change through the callback, and a host that ignores it keeps the
  state. The parameter is never assigned inside the component.
- **Caret and focus.** The ES module `js/tm-textarea-expand.js` (`getSelection` / `setSelection`, imported lazily through
  `IJSObjectReference`) carries the selection into the big textarea on open and back to the inline one on close (the modal's own
  focus restore is switched off - one restore owner). Fallback when the import fails (prerender, a CSP without the file):
  `ElementReference.FocusAsync()` without the caret, one logged warning, everything else keeps working.
- **CSP.** `_content/Tempo.Blazor/js/` must be served and a per-file CSP hash must list `tm-textarea-expand.js`.
- **Keyboard.** The button is a native `<button>`: Enter/Space are never emulated; the chord is `aria-keyshortcuts="Control+Shift+F"`.
  The chord is a listener of `tm-textarea-expand.js` (`attachShortcut` / `detachShortcut`): only Ctrl+Shift+F is swallowed
  (`preventDefault`) and reported to .NET, and the browser's not-yet-committed `change` is committed first (a non-immediate field
  raises `ValueChanged` with the typed text before it opens — the effective flag is `IsImmediate`, so a global
  `ImmediateByDefault` also skips that chord commit). The text the chord committed is not reported a second time by the blur `change` that
  follows (skipped exactly once, only for the identical text). A failed `attachShortcut` is retried once on the next render; the .NET
  `onkeydown` handler is rendered ONLY as the fallback after that second failure (the module failed to load), and never over a host-supplied `onkeydown` in the splatted attributes - in that fallback the chord is not
  available (the button still is). While the modal is open the inline error message drops its `role="alert"` (the modal's copy is
  the alert), so the message is announced once. Turning `Disabled` on or `AllowExpand` off while open closes the modal; a controlled
  host that still says `Expanded=true` is told once through `ExpandedChanged(false)`.
  Contract of the overlay: [overlays.md](overlays.md). Demo: `/forms` ("Expand to fullscreen" and "Commit on every keystroke"). Tests: `TmTextAreaExpandTests`,
  `TmInputOptionsImmediateTests`, `tm-textarea-expand.test.mjs` (`npm run test:core-modules`), `TextAreaExpandE2ETests`.
