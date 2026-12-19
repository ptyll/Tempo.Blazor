# BeautyFans dluh 2.19 — přeměřená inventura a návrh API

> Plán `48c82ec9-ebd5-47fd-5928-08df5760cece` („Tempo.Blazor 2.19: upstream opravy, které odstraní obchvaty v BeautyFans“),
> Fáze 1. BeautyFans spotřebovává vydaný nupkg **Tempo.Blazor 2.18.0**.
> Tento dokument je výstup Fáze 1: **přeměření** každé položky proti **tagu `v2.18.0`**
> (HEAD `6a18e630a1fb19c3bc326bec546a96892ab8be75`) a proti zdrojům BeautyFans
> (`/home/pavel/AI_DATA/BeautyFans`, jen ke čtení).
> **Produktová API se v této fázi neimplementují.** Decision `BF-2.19-UPSTREAM-API`
> **schváleno 2026-12-13** Pavlem (gate `after-review-approval`; zapsáno jako implemented).
> Analog 2.17: kde se pozdější text fáze liší, platí decision.

## Metoda a limity

- Tempo cesty v tabulce jsou měřeny proti **tagu `v2.18.0` / HEAD `6a18e630`**. Každý
  `soubor:řádek` je **skutečně otevřený** v pracovním stromě.
- BeautyFans cesty jsou měřeny proti aktuálnímu stromu `src/BeautyFans.Web.Client`
  a `src/BeautyFans.Web` (ne worktree ani `artifacts/`).
- Sloupce: **položka**, **kód**, **Tempo soubor:řádek**, **BeautyFans shim soubor:řádek**,
  **stav**, **cílová fáze**. Všechny tabulky mají sloupec **BeautyFans shim soubor:řádek**
  (`"—"` kde žádný shim není).
- Stav (Fáze 5–8 **pouze** tyto tři hodnoty; kvalifikátor v závorce je povolený):
  **otevřená** = v Tempu 2.18 stále chybí a BeautyFans shim / dluh pořád platí;
  **už opravená** = CSS/DOM na HEAD už nese požadovaný token/ARIA/ellipsis s měřením
  nebo citací selektoru; **jen dokumentace** = žádná produktová změna, jen docs/fixture.
  Slovo „pravděpodobně opravená“ se v tomto dokumentu **nepoužívá**.
- Semver: cíl **2.19.0** z **2.18.0**. Většina změn je aditivní. Změna výchozího
  chování, DOM nebo CSS musí jít do CHANGELOG „Breaking / Migration“ s ukázkou
  před/po. Decision `BF-2.19-UPSTREAM-API` **schváleno 2026-12-13**.

## Souhrn

| Stav | Položky |
|---|---|
| otevřená | Busy na TmDialog/TmModal/TmDrawer + `aria-busy`; first-render ARIA (`TmFocusScope.Role` null když `!Active`); Tab trap na elementu (ne document capture); `RestoreFocusTargetId` jedno id (žádné IDREFS); TmDrawer bez `RestoreFocus`; TmTagPicker `AllowCreate` input uvnitř listboxu, create row bez `role=option`; ImmediateByDefault (typ `TmInputOptions` neexistuje); TmSelect 390 overflow; RichEditorFull `hiliteColor` bez CSS; Notion handle 22×22; `--tm-opacity-disabled` zbytek v core CSS; AI viz bez `[dir=rtl]` |
| už opravená | Danger solid dark (`[data-theme="dark"] .tm-btn-danger` inverse ink: rest **6.45:1**, hover **9.41:1**); TmTimeline timestamp (`--tm-text-tertiary`); TmDropdown trigger ink (`--tm-text-primary`); TmAgentLanes ellipsis + `title`; TmPromptLibrary `__use` `aria-disabled` |
| jen dokumentace | nested popover `ownedPopovers` (Tempo promote **nereparentuje**, trap `contains()`); Agenda Debug diagnostika |
| vráceno do backlogu | TG-027 `TmDomDesigner` — **(B)** `ac0f3496` zůstává v backlogu jako New, mimo 2.19 (**schváleno 2026-12-13**) |

Červené repro (Skip do cílové fáze; **neimplementují** produktové API):

- node `tm-focus-trap.tab-document-capture.test.mjs` → Fáze 3 (`a6f4fa41`) — Tab na `document` při fokusu na `body` dnes **neobalí**. **Jediný RED** Tab-trap (E2E `DialogTabEscapeE2ETests` smazán: `body.focus()` no-op; blur / `tabindex=-1` panel + Tab na self-hosted WASM **prošel** — nelze udržet červený).
- bUnit `TmDialogBusyTests` / `TmModalBusyTests` / `TmDrawerBusyTests` → Fáze 2 (`51eac52c`) — reflexe `Busy` + behaviourální těla přes `AddAttribute("Busy")` (lambda `d => d.Busy` by se na 2.18 nesestavila)
- bUnit `TmFocusScopeFirstRenderAriaTests` → Fáze 2 (`605972e5`) — overlay-level `role=dialog` na prvním renderu **bez** promote; zelený guard: holý `TmFocusScope Active=false` **bez** role
- bUnit `TmTagPickerAllowCreateAriaTests` → Fáze 5 (`5e00e4e6`) — combobox mimo listbox, create `role=option`
- E2E `TagPickerAllowCreateAxeE2ETests` → Fáze 5 — `[Ignore]`, `/pickers` (`AllowCreate`; overlay matrix **nemá** AllowCreate)

## Tabulka položek

### Fáze 2 — Overlay a11y I: Busy + ARIA v prvním renderu (`51eac52c`, `605972e5`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Žádný parametr `Busy` na TmDialog / TmModal / TmDrawer | `51eac52c` | `TmDialog.razor` overlay `:23`, Escape `:681` → `OnCancelClick`; overlay click `:492`; sheet dismiss `:574` → `OnCancelClick`; footer OK/Cancel `:100–124` (vestavěné × **není**). `TmModal.razor` overlay `:22` `@onclick="HandleOverlayClick"`; × `:85–97`; Escape `:606–611`; overlay click `:598–603`; sheet dismiss `:574` → `HandleOverlayClick`; default footer Cancel/OK `:116–135`. `TmDrawer.razor` overlay `:44`; × `:71–78`; Escape `:495–503`; overlay click `:510–514`; swipe `:438` `HandleSheetDismissedAsync` → `Close`; handle `OnDismiss="Close"` `:58` | `StudioDialog.razor:62` `Busy`; `:19` `CloseOnEscape="@(!Busy && CloseOnEscape)"`; `:42` host × `Disabled="@Busy"`; `:120` `["aria-busy"]=Busy`; `:18` `ShowCloseButton="false"` (vestavěné × nejde disable) | otevřená | 2 |
| `DialogRootAttributes.ReservedNames` **neobsahuje** `aria-busy` — host ho dnes splatne přes `DialogAttributes` | `51eac52c` | `DialogRootAttributes.cs:20–32` | `StudioDialog.razor:116–126` | otevřená (host stamp funguje; Tempo Busy ho má přebít) | 2 |
| TmDrawer `aria-busy` musí jít **až po** AdditionalAttributes splat | `51eac52c` | `TmDrawer.razor:302–307` `RootAttributes` splat AdditionalAttributes; **neprochází** `DialogRootAttributes.Filter` — Busy vyhraje last-write, **žádný warning** | — | otevřená | 2 |
| Trap JS **nečte** `aria-busy`; Escape je document-level bez busy veta | leftover 2.17 + Busy | `tm-focus-trap.js` Escape `:410`; Tab na **elementu** `:371` | `installDialogEscape` `dom.js:533–548` (window capture, jen vlastní `aria-busy="true"`); `App.razor:20–28` | otevřená jako **host shim** do doby, než Tempo `Busy` existuje. **Nepřidávat** Escape lock do trapu kvůli host `aria-busy`, dokud Tempo `aria-busy` nestampuje samo. Hosty už drží `CloseOnEscape=false` při Busy. Po stampování F2 `escHandler` **až po** `modalOwnsEscape`/`ownsEscape`: `aria-busy==='true'` na **kořeni pasti** → `preventDefault` + `tmEscapeHandled=true`; **nikdy** `invokeMethodAsync`. `CloseOnEscape=false` → `escHandler` null, nic se neclaimuje. Inner `role=status aria-busy` nesmí polykat Escape. | 2 |
| First-render ARIA: `TmFocusScope.Role` / `AriaModal` / `TabIndex` jsou `null` když `!Active` | `605972e5` | `TmFocusScope.razor:150–156`; markup `:15–28`. TmDialog/TmModal `Active="@(_gate?.ScopeActive == true)"` `:34`. TmDrawer modal stejně `:27`; **inline** drawer `Active` hned (`Drawer_HasRoleDialog` green bez promote). TmLightbox `:19`, TmCommandPalette `:34`, TmKeyboardShortcutsHelp `:28` také gateují `Active` na `ScopeActive` — **opt-in** `ExposeSemanticsWhileGated` (F2). | `tempo.ts` `tempoDialog()` čeká `toBeVisible()`, ne roli ve chvíli kliku | otevřená u gated overlayů (dialog/modal/modal drawer + lightbox/palette/shortcuts). Holý inactive scope **zůstane bez role** (`Inactive_DropsTheDialogSemantics`). | 2 |

### Fáze 3 — Tab trap document capture + RestoreFocus (`a6f4fa41`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Tab handler na **elementu**, ne document capture. Tab při fokusu mimo scope (body) handler nevidí. | `a6f4fa41` | `tm-focus-trap.js:337–371` `element.addEventListener('keydown', tabHandler)`. Escape **je** document-level `:104`, `:410`. Node stub `addEventListener` ignoruje capture flag. | `installDialogTabWrap` `dom.js:486–511` (document capture); komentář `:480–484`; `App.razor:20–28` | otevřená. Kanonický RED = node test. E2E `DialogTabEscapeE2ETests` **smazán** (viz Skip tabulka). | 3 |
| `RestoreFocusTargetId` je **jedno** id; restore `getElementById(id)` bez split IDREFS | multi-id | `TmDialog.razor:272`; `TmModal` stejné jméno; `TmDrawer.razor:208`; restore `tm-focus-trap.js:867–873`; late restore microtask + ≤2 rAF / 100 ms `:888–891` | `StudioDialog.razor:105–113` první z `SplitIds` do Tempa; zbytek `refocusUntilSettled` `:149–167`; `dom.js:263` (~2 s) | otevřená | 3 |
| TmDrawer **nemá** `RestoreFocus` (jen `RestoreFocusTarget` / `RestoreFocusTargetId`). Scope default `RestoreFocus=true` se nedá vypnout. TmDrawer také **nemá** `InitialFocusTargetId` / `AriaDescribedBy` / `OnFocusRestored`. | drawer restore | `TmDrawer.razor:26–39` (žádný `RestoreFocus=`); `TmFocusScope.razor:95` default true; TmDialog `:306` / TmModal `:283` param mají | `StudioDialog.razor:6–10` drawery **zůstávají na TmModal**, protože TmDrawer nemá `RestoreFocus=false` | otevřená; **parita rozhodnuta** (F3): `RestoreFocus` + `InitialFocusTargetId` + `AriaDescribedBy` + `OnFocusRestored` | 3 |
| `refocusUntilSettled` volající | multi-id | — | Creators/Index `:362`; IdentityKillSwitchPanel `:255`; Payments.razor.cs `:936/:954`; CreatorHeader komentář `:190` (volání ne, jen id+testid) | otevřená (host helper; caveat vs Tempo bounded window ~100 ms) | 3 |

### Fáze 4 — Nested popover, Agenda Debug (`e471b558`, `dbb36a67`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Nested OverlayPanel v modalu: promote **nereparentuje**; trap `contains()` | `e471b558` | `tm-focus-trap.js` `contains()`; `/overlay` `overlay-nested-filter` + `overlay-dialog-submenu`; node two-layer Escape/pointer/`suppressNextOverlayClick`; `OverlayNestedTwoLevelsInModalE2ETests` | `ownedPopovers` v `dialogTabStops` `dom.js:515` | **hotovo** fixture + tests (GREEN, žádné `ownedPopovers` API) | 4 |
| Agenda Debug diagnostika | `dbb36a67` | `TmSchedulerAgendaView` `EventTemplate` + DEBUG `AgendaEventTemplateProbe` / `ILogger` warning once per instance | — | **hotovo** (DEBUG only, ne API) | 4 |

### Fáze 5 — Vstupy: TagPicker DOM, TmSelect 390, ImmediateByDefault (`5e00e4e6`, `3959d2ef`, `83bd9915`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| TmTagPicker AllowCreate: OverlayPanel `Role=dialog`, search combobox **mimo** inner listbox, create row `role=option` last; `!AllowCreate` DOM beze změny | `5e00e4e6` | `TmTagPicker.razor` AllowCreate dialog + `.tm-tag-picker-search[role=combobox]` mimo `[role=listbox]#…-listbox`; create `id=…-opt-create`. Demo `/pickers` AllowCreate. Overlay matrix `overlay-modal-tagpicker` **bez** AllowCreate. | hosty `AllowCreate=true`, **žádný** DOM shim | **hotovo** (varianta a) | 5 |
| TmSelect 390 overflow | `3959d2ef` | `_input.css` `.tm-select` `overflow: hidden; text-overflow: ellipsis; white-space: nowrap`; native `title` = selected label. Demo `/forms` `select-long-value-card`. | — | **hotovo** | 5 |
| `TmInputOptions.ImmediateByDefault` | `83bd9915` / ADR-0008 | ADR-0008 **Implementováno** (2.19.0); `TmInputOptions` + Provider `IsFixed=false` + resolver; TextInput `bool? Immediate`; TextArea `bool` + `ImmediateMode`. | — (EmusCz `oprisk-save-shortcut.js`; BF tento shim nemá) | **hotovo** | 5 |

### Fáze 6 — Kontrast a disabled idiom (`238d6353`, `80d500d9`, `c97e7de1`, `ff7bb517`, `65a2fe43`, `40204770`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Danger solid dark | `238d6353` | `_button.css:127–129` `[data-theme="dark"] .tm-btn-danger { color: var(--tm-text-inverse); }` (`tokens-dark.css:76` inverse `#0f172a`; `:129` fill `#f87171`; `:130` hover `#fca5a5`). Rest fill `#f87171` + ink `#0f172a` = **6.45:1**. Hover fill `#fca5a5` + ink `#0f172a` = **9.41:1**. Staré white ink na rest/hover = **2.77:1 / 1.90:1**. Focus-visible mění jen `box-shadow` (`_button.css:221–223` `--tm-focus-ring-danger`) — ink/fill stejné. Disabled: `--tm-opacity-disabled` 0.5 (`tokens.css:516`, `_button.css:64–68`) nemění poměr ink/fill; WCAG 1.4.3 výjimka pro disabled. | `theme.css:213–219` host override (studio dark `#b42318` + white) — **host theme**, ne Tempo dluh | **už opravená** (měření rest 6.45:1 / hover 9.41:1; žádný failing selector na HEAD) | 6 |
| RichEditorFull „highlight 1.38:1“ | `80d500d9` | `_rich-editor-full.css` **nemá** yellow/`mark`/`hiliteColor` pravidlo. Mention chip `:228–243` je primary-100/700 (ne yellow). Toolbar glyph `.tm-rte-highlight-glyph` heat-ink `#1f2937` on heat-1 `#fde68a` = **11.79:1**. `TmRichEditorSimple.razor:441` `hiliteColor`. `HighlightedIndex` na Full je mention/token index, ne CSS highlight. | — | **hotovo** (toolbar glyph); `execCommand hiliteColor` content zůstává mimo tento plán | 6 |
| TmTimeline timestamp | `c97e7de1` | `_timeline.css:50–53` `color: var(--tm-text-tertiary)` | — | **už opravená** (token AA tertiary) | 6 |
| TmDropdown Icon contrast | `ff7bb517` | `_dropdown.css:8–10` `.tm-dropdown-trigger { color: var(--tm-text-primary); }` | — | **už opravená** | 6 |
| `--tm-opacity-disabled` | `65a2fe43` | `tokens.css:516` `0.5`; `_button.css:64–68` disabled. Zbytek = completeness core CSS. | — | token **už opravená**; zbytek completeness **otevřená** | 6 |
| TmPromptLibrary `__use` aria-disabled | `40204770` | `TmPromptLibrary.razor:202`; `_ai-prompt-library.css:335` | — | **už opravená** | 6 |

### Fáze 7 — Editory a AI (`79932d63`, `ac0f3496`, `2e70247b`, `e81a0891`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| DE equation/symbol palettes | `79932d63` | toolbar `document-toolbar-equation` / `document-toolbar-symbol` (`TmDocumentEditorToolbar.razor:733`, `:756`); E2E `DocumentEditorRedesignPhase5CaptureE2ETests` | — | palety **už opravená**; TG-032 zbytek **otevřená** (nejasný) | 7 |
| TmNotionPage handle 390 | `2e70247b` | `TmNotionBlockHandle.razor.css:40–69` `__btn` / `__drag` **22×22px** | — | otevřená | 7 |
| TmAgentLanes label | `e81a0891` | `_ai-agent-lanes.css:389–394` ellipsis; `TmAgentLanes.razor:266` `title="@BlockTitle"` | — | **už opravená** | 7 |
| TG-027 DOM designer | `ac0f3496` | **žádný** `TmDomDesigner` / `DomDesigner` / `TmDom`. Nejbližší: `TmWireframeDesignerCanvas` / `TmWireframeEditor`. Demo mocky používají `/wireframe-editor`. | — | **jen dokumentace** — doporučení B: `ac0f3496` zůstává v backlogu jako New, mimo 2.19 (**schváleno 2026-12-13**). Fáze 1 neimplementuje demo+kit. | backlog |

### Fáze 8 — RTL AI viz (`87f9c27e`)

| Položka | Kód | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| AI viz RTL | `87f9c27e` | drawer/data-table mají `[dir="rtl"]` (`_drawer.css:42–46`, `_data-table.css:1890+`); AI viz **nemá** | — | otevřená | 8 |

## BeautyFans shimy (řádkově)

| Shim | Soubor:řádek | Co obchází | Tempo mezera | Verifikační test |
|---|---|---|---|---|
| `installDialogTabWrap` | `dom.js:486–511`; install `App.razor:20–28` | Tab wrap capture na `document` | trap Tab na panelu `:371` | `tm-focus-trap.tab-document-capture.test.mjs` (Fáze 3) |
| `installDialogEscape` | `dom.js:533–548` (ne staré `:761`) | Busy veto: `aria-busy="true"` na **dialogu** (ne inner `role=status`) | Tempo nestampuje `aria-busy`; trap Escape nelockuje | `TmDialogBusyTests` / `TmModalBusyTests` / `TmDrawerBusyTests` (Fáze 2). E2E `DialogBusyE2ETests` **neexistuje** — bUnit je kanonický repro. |
| `refocusUntilSettled` | `dom.js:263` | fronta id, settle ~2 s | `getElementById` jedno id `:867–873`; Tempo late window ~100 ms | Fáze 3 RestoreFocusTargetId IDREFS testy (ještě nejsou; F1 jen inventura) |
| `StudioDialog.Busy` | `StudioDialog.razor:62,19,42,120` | CloseOnEscape, host × Disabled, `aria-busy` přes DialogAttributes | žádný `Busy`; vestavěné TmModal × nejde disable (host proto `ShowCloseButton=false`) | `TmModalBusyTests.Busy_DisablesBuiltInClose` |
| `StudioDialog` drawery na TmModal | `:6–10, :76` | `RestoreFocus=false` + nested hand-off | TmDrawer nemá `RestoreFocus` | Fáze 3 TmDrawer.RestoreFocus |
| `ReturnFocusId` split | `:105–113, :172–173` | IDREFS → Tempo `[0]`, zbytek helper | jedno id | Fáze 3 IDREFS |
| `ownedPopovers` | `dom.js:515` uvnitř tab wrap | Tab skrz reparented popover | Tempo nereparentuje — **bez RED žádné API** | — (fixture-only) |

## Návrh API pro Pavla (`BF-2.19-UPSTREAM-API`)

**Schváleno 2026-12-13** Pavlem jako implemented (§1–§6, TG-027 B, `TmAgentLanes.LabelLines`).
Každá položka má **aditivní** i **breaking** variantu; zamítnutá je pojmenovaná.

Kód rozhodnutí sjednotit na `INPUT-OPTIONS-IMMEDIATE` (ADR-0008), ne nový název.

### 1. `Busy` na TmDialog, TmModal i TmDrawer

**Aditivní (doporučeno):** `[Parameter] public bool Busy { get; set; }` default `false`. XML docs. Host dál vlastní `Show`/`IsOpen`. `ShowChanged` je samostatná aditivní notifikace ve 2.19 (`MODAL-SHOWCHANGED`) — jen dismissal `false`, Tempo `Show` nikdy nepřiřazuje.

Kontrakt **OVERLAY-BUSY-CONTRACT** (součást `BF-2.19-UPSTREAM-API`; nikde jinde neexistuje — inlinovat sem):

- `Busy=true` stampne `aria-busy="true"` na **TmFocusScope** root. Stamp **zatímco je overlay gated** (první paint, nezávisle na `Active` / `ScopeActive`). `Busy=false` atribut **vynechá** (ne `"false"`) — omit, konzistence s `AriaBooleanStateAttributeGuardTests`.
- `aria-busy` **neohlašuje nic**. Host si dodá vlastní `role=status` / `aria-live` region **uvnitř** dialogu (Tempo ho **nerenderuje**). Inner `role=status aria-busy` **nesmí** polykat Escape (trap čte `aria-busy` jen na kořeni pasti). Docs příklad:

  ```html
  <div role="status" aria-live="polite">Saving…</div>
  ```
- `aria-busy` do `DialogRootAttributes.ReservedNames`. `DialogAttributes["aria-busy"]` se **vždy** dropne s warningem. TmDrawer **neprochází** `DialogRootAttributes.Filter` (`TmDrawer.razor:302–307`): Busy vyhraje, protože se zapíše **až po** AdditionalAttributes splat; **žádný warning**.
- Fokus při `false→true`: pokud `document.activeElement` je uvnitř scope a je / stane se disabled, fokus jde na kořen `TmFocusScope` (`tabindex=-1`). Pokud je overlay ještě gated, přesun až na aktivaci. Při `true→false` se fokus **nevrací**.
- Jeden C# choke point na komponentu; první řádek `if (Busy) { snap-back; return; }`:
  - **TmModal:** nový `RequestCloseAsync(reason)` — všechny cesty (`HandleOverlayClick`, `HandleEscape`, vestavěné ×, default footer Cancel, swipe `HandleSheetDismissedAsync`). F2 zapisuje, zda `RequestCloseAsync(reason=swipe)` uplatňuje `CloseOnOverlayClick` (dnes `HandleSheetDismissedAsync` → `HandleOverlayClick`).
  - **TmDialog:** `OnCancelClick` — z `HandleEscape`, `HandleOverlayClick`, `HandleSheetDismissedAsync`. TmDialog vestavěné × nemá.
  - **TmDrawer:** `Close` — z `HandleEscape`, `HandleOverlayClick`, `HandleSheetDismissedAsync`, `TmSheetHandle OnDismiss`. **Choke point `HandleEscape` (`TmDrawer.razor:495–503`):** dnes `OnEscape.HasDelegate ? OnEscape.InvokeAsync() : Close()` — OnEscape **obejde** Busy v `Close`. F2: `HandleEscape` kontroluje `Busy` **první** (před OnEscape delegací); `OnEscape` se při Busy **nikdy** nevolá.
- Footer: TmDialog OK `IsLoading`, Cancel `Disabled`; TmModal default footer totéž. Host custom footer Tempo **neřeší**. Vestavěné × TmModal/TmDrawer `disabled`.
- Snap-back při vetu: TmModal/TmDialog sheet **re-assertuje otevřenou resting pozici** přes sheet modul; TmDrawer **re-assertuje `_snapIndex`**. F2: **jedna** bUnit/node aserce na overlay.
- Hosty můžou dál poslat `CloseOnEscape=false`; Busy to zaručí i bez toho.
- JS (`tm-focus-trap.js` `escHandler`, **až po** `modalOwnsEscape` / `ownsEscape`): `if (element.getAttribute('aria-busy')==='true'){ e.preventDefault(); e.tmEscapeHandled=true; return; }` — **nikdy** `invokeMethodAsync`. Jen kořen pasti. `CloseOnEscape=false` → `escHandler` null, nic se neclaimuje.

**Breaking varianta (zamítnuto):** `Busy` default `true`, nebo `ShowChanged` který overlay **přiřadí** `Show=false` (Tempo `Show` nikdy nepřiřazuje), nebo JS-only veto bez C# choke pointu.

**Zamítnuto pojmenovaně:** trap Escape lock čistě z **host** `aria-busy` **před** Tempo Busy. `ShowChanged` / `@bind-Show` **superseded ve 2.19** — dismissal-only notifikace, host pořád vlastní `Show`.

Breaking/Migration (aditivní cesta, dokumentovat): host, který dnes splatuje `aria-busy` přes DialogAttributes, musí přejít na `Busy` (reserved name warning na TmDialog/TmModal; TmDrawer last-write bez warningu).

### 2. ImmediateByDefault = DI + CascadingValue (ADR-0008, kód `INPUT-OPTIONS-IMMEDIATE`)

**Aditivní (doporučeno):**

- `TmInputOptions` v `src/Tempo.Blazor/Services/TmInputOptions.cs`: `public bool? ImmediateByDefault { get; set; }` (`null` = fallback komponenty).
- **Žádný nový overload `AddTempoBlazor`.** Host volá `services.Configure<TmInputOptions>(...)`. Inject **optional** — bUnit bez `IOptions<TmInputOptions>` **nesmí spadnout**.
- `TmInputOptionsProvider` v `Components/Inputs` s parametrem `ImmediateByDefault`. **Rozhodnuto `IsFixed=false`**, aby runtime změna providera re-renderovala consumery. Odchylka od ADR-0008 §1 (`IsFixed="true"`): `IsFixed` **nezabraňuje** vnořenému override — vnitřní `CascadingValue` vždy stíní vnější. Provider s `ImmediateByDefault=null` **propustí** vnější kaskádu.
- Interní `TmInputOptionsResolver.IsImmediate`. Priorita: explicitní parametr → kaskáda → DI → fallback (TextArea `false`, TextInput `true`).
- `TmTextArea.Immediate` zůstává `bool`; aditivní `bool? ImmediateMode`. Quirk ADR-0008 §4: `Immediate="false"` **není** override globálního zapnutí; vynucené blur-commit je jen `ImmediateMode="false"`.
- `TmTextInput` aditivní `bool? Immediate` (`null`/`true` = dnešní input+change; `false` = jen change/blur).
- Jen TextArea + TextInput. TmNumberInput / TmSearchInput / TmDecimalInput **mimo scope**.

**Breaking varianta (zamítnuto):** `TmTextArea.Immediate` na `bool?` (C# čtení + binární signatura).

**Zamítnuto pojmenovaně:** jen DI; jen cascade; řídit Number/Search/Decimal; nový `AddTempoBlazor` overload.

### 3. `RestoreFocusTargetId` IDREFS vs `RestoreFocusTargetIds`

**Aditivní sémantická změna stringu (doporučeno, owner lean):** parametr zůstane `string? RestoreFocusTargetId`. Hodnota = HTML **IDREFS** (split ASCII whitespace). Per id: `getElementById` pak `[data-tm-id]`; přeskočit missing / disconnected / inside closing scope / not focusable; **první živý vyhraje**. `ElementReference RestoreFocusTarget` se zkouší **první**; jinak bounded late re-resolve (microtask + ~2 rAF / 100 ms) pak opener. Caveat vs BF `refocusUntilSettled` (~2 s) — Tempo window je kratší; host helper může zůstat pro extrémně pozdní řádky.

**Breaking varianta (zamítnuto):** nový `IReadOnlyList<string> RestoreFocusTargetIds`.

Breaking/Migration (IDREFS cesta): id s mezerou, které dnes znamená jeden neexistující id, začne znamenat seznam. Nepravděpodobné v hostech (BF už splituje). Dokumentovat.

### 4. `TmDrawer.RestoreFocus` default `true` — parita rozhodnuta, F3

**Aditivní (doporučeno):** stejné jméno a sémantika jako TmDialog/TmModal. `false` → `data-restore-focus="false"`, nested hand-off zbývající horní **modální** pasti. Umožní StudioDialog drawerům přejít na TmDrawer. **Inline (non-modal) drawer:** stejné `data-restore-focus` chování.

Ve F3 (parita, ne volitelné):

- `string? InitialFocusTargetId` → scope `data-initial-focus`
- `string? AriaDescribedBy` → scope `aria-describedby`
- `EventCallback OnFocusRestored` (jako TmModal/TmDialog, **vždy** po deactivate když trap aktivoval — i při `RestoreFocus=false`, aby host mohl umístit fokus)

**Breaking varianta (zamítnuto):** default `RestoreFocus=false` na TmDrawer (změna dnešního scope defaultu).

### 5. TmTagPicker varianta (a)

**Aditivní DOM (doporučeno, owner lean):**

- `AllowCreate` → OverlayPanel `Role="dialog"` + `aria-label=@Loc["TmTagPicker_DropdownTitle"]`. `!AllowCreate` → **ponechat** `Role="listbox"` (DOM beze změny).
- Combobox (`input.tm-tag-picker-search`, **mimo** listbox): `role=combobox`, `aria-expanded=true`, `aria-controls=<id>-listbox`, `aria-autocomplete=list`, `aria-activedescendant=<id fokusoované option nebo absent>`, `aria-label`.
- Vnitřní listbox `id=<id>-listbox`, `aria-multiselectable=true` (`TagListAttributes` se sem přesune), label. Options `id <id>-opt-<n>`; create row `id <id>-opt-create` **last** (mirror `TmMultiSelect.razor:256–272`).
- `Id` generované per instance (**žádný** nový `Id` parametr).
- Klávesnice mirror TmMultiSelect: ArrowDown/Up posouvají `aria-activedescendant` včetně create row last, Enter vybere/vytvoří, Escape zavře → fokus na trigger.
- Overlay matrix `/overlay overlay-modal-tagpicker` **nemá** AllowCreate — axe/E2E na `/pickers`.

Breaking/Migration: s `AllowCreate` `.tm-tag-picker-dropdown[role=listbox]` + `aria-multiselectable` se **přesunou** na vnitřní `[role=listbox]`; host CSS/E2E selektory musí následovat. Bez `AllowCreate` DOM **nezměněný**.

**Breaking varianta (zamítnuto):** search zůstat uvnitř listboxu a jen přidat `role=option` na input (poruší `aria-required-children`); nebo combobox+listbox APG plný owned pattern bez RED v hostu.

### 6. `ExposeSemanticsWhileGated` na TmFocusScope

**Aditivní hidden (doporučeno):** `[Parameter][EditorBrowsable(Never)] bool ExposeSemanticsWhileGated` na `TmFocusScope`. Role / `aria-modal` / labelledby / describedby když `Active || ExposeSemanticsWhileGated`. `tabindex=-1` a `data-tm-focus-trap-active` **jen Active**. Overlaye (TmDialog, TmModal, modal TmDrawer) ho zapnou. Holý inactive scope **bez** role (green `Inactive_DropsTheDialogSemantics`).

TmLightbox, TmCommandPalette, TmKeyboardShortcutsHelp **opt-in** `ExposeSemanticsWhileGated` (gateují `Active` na `ScopeActive` — stejný first-paint problém). F2 Skip testy: jeden first-render case na každý + aserce `aria-describedby` zatímco gated (`TmModal.AriaDescribedBy`).

**Breaking varianta (zamítnuto):** holý `TmFocusScope Active=false` začne nést `role=dialog` (rozbije green test a hosty, které inactive scope používají jako wrapper).

## TG-027 (pro Pavla)

V Tempo.Blazor **není** `TmDomDesigner`. Nejbližší plátno je `TmWireframeDesignerCanvas` + `TmWireframeEditor`. Demo mocky v BF používají `/wireframe-editor`.

**Doporučení (B) — schváleno 2026-12-13:** vrátit `ac0f3496` do backlogu (status New) a z 2.19 vyjmout. Fáze 1 neimplementuje demo+kit. Varianta A (2.19 demo+kit nad Wireframe jako stand-in) zamítnuta.

## Červené testy (Skip)

Skip text **jmenuje cílovou fázi**, aby F2/F3/F5 uměl un-skip.

| Test | Gate | Proč je dnes červený |
|---|---|---|
| `tm-focus-trap.tab-document-capture.test.mjs` | `test.skip` Fáze 3 | `document.dispatch(Tab)` při `activeElement=body` neobalí — listener je na elementu. **Jediný RED** Tab-trap. |
| `TmDialogBusyTests` / Modal / Drawer | `[Fact(Skip= Fáze 2)]` | `typeof(T).GetProperty("Busy")` je null; behaviourální těla `AddAttribute("Busy")` + assert `.tm-focus-scope aria-busy="true"`; Escape/overlay/×/swipe veto; F2 **jedna** snap-back aserce na overlay |
| `TmFocusScopeFirstRenderAriaTests` | Skip Fáze 2 overlay cases; **green** `BareInactiveScope_DropsTheDialogSemantics` | gated TmModal/TmDialog/modal TmDrawer bez promote: dnes `role` null. Holý `Active=false` **nesmí** růst roli. F2: Skip first-render TmLightbox / TmCommandPalette / TmKeyboardShortcutsHelp + gated `aria-describedby` (TmModal). |
| `TmTagPickerAllowCreateAriaTests` | Skip Fáze 5 | `AllowCreate`: panel `role=dialog`, combobox mimo listbox, create `role=option`; `!AllowCreate` listbox DOM beze změny |
| `TagPickerAllowCreateAxeE2ETests` | `[Ignore]` Fáze 5 | `aria-required-children` na AllowCreate; `/pickers` (matrix bez AllowCreate) |
| ~~`DialogTabEscapeE2ETests`~~ | **smazán** | Un-ignored vs self-hosted WASM: `body.focus()` no-op (prošel). Rewrite (blur / focus `tabindex=-1 .tm-dialog` + Tab/Shift+Tab) **také prošel** — focus dnes z dialogu **neodejde** v této sekvenci. Nelze udržet červený. Node test je kanonický RED. |

## Fáze 2+ (po schválení API)

- F2 `37d03908` Busy + first-render ARIA (`ExposeSemanticsWhileGated`)
- F3 `9811e2b2` Tab capture + RestoreFocus IDREFS / TmDrawer.RestoreFocus
- F4 `484fa177` nested fixture + Agenda Debug (**ne** TagPicker)
- F5 `21fa1b4f` TagPicker (a) + TmSelect 390 + ImmediateByDefault
- F6 `a2d2c7f0` contrast (Danger **už opravená** — ověřit regresi; hiliteColor, opacity zbytek, PromptLibrary **už opravená**)
- F7 `febb4081` editory/AI (Notion handle, TG-027 dle Pavla = backlog B, palety)
- F8 `919afd6a` RTL AI viz

## Decision `BF-2.19.1-UPSTREAM-API` (plan 3d804d82)

BeautyFans plan 18 still hits two 2.19.0 defects on HEAD. This section is the **chosen** 2.19.1 patch shape. **No new public or JS-module API in 2.19.1.** Fáze 1 shipped inventory + skipped red tests; Fáze 2 implemented (1)+(2c) (`67460603`); Fáze 3 implemented (3a) (`0f3cc52f`); Fáze 4 documents CHANGELOG / BF adoption / decisions. Consumer note: [beautyfans-2.19.1-adoption.md](beautyfans-2.19.1-adoption.md).

### (1) Trap-root Tab wrap — always wrap, no new API

`tabHandler` on 2.19.0 ignored Tab/Shift+Tab when `document.activeElement ===` the trap root (`.tm-focus-scope[tabindex=-1]`). `parkBusyFocus` parks there; `element.contains(self)` is true so document-capture (`FOCUS-TRAP-TAB-DOCUMENT-CAPTURE`) returns early. Chromium Shift+Tab from that root left to `<body>`. **Implemented** in Fáze 2 (`67460603`): the wrap below is live.

**Chosen wrap** in `tabHandler`, after the `isInnermost` guard, before the `-1` roving branch:

```js
if (active === element) {
    claimTab(e);
    (e.shiftKey ? last : first).focus();
    return;
}
```

Empty-list already parks on the root (`list.length === 0` → `claimTab` + `element.focus()`) and stays. Nested outer traps stay a no-op via `isInnermost`. Document-capture stays out-of-scope-only — teaching it to wrap from the root would double-wrap with the element handler.

**Rejected:** a new public/JS export; teaching `documentTabHandler` to wrap from the root; wrapping only while `aria-busy` (the root is a tab-cycle edge whenever focus sits on it, Busy or not).

Unlock `tm-focus-trap.trap-root-tab.test.mjs` Skip tests in Fáze 2.

### (2c) Busy true→false — keep `OVERLAY-BUSY-CONTRACT`, no `releaseBusyFocus`

`OVERLAY-BUSY-CONTRACT` already documents: false→true parks on the trap root; **true→false does not restore**. Option (c) keeps that contract. Trap-root wrap (1) already stops the Chromium leak; restoring on un-busy would be UX and would break hosts that rely on “true→false does not restore”.

**Rejected (2a):** always restore via a new JS `releaseBusyFocus` + C# true→false call. That is a new JS-module API, changes a documented 2.19.0 contract, and needs Breaking/Migration. Semver: 2.19.1 is a patch; silent restore is not additive.

**Rejected (2b):** opt-in `RestoreFocusOnUnbusy` (or similar) on `TmFocusScope`. That is a **new public API**, forbidden in 2.19.1.

Fáze 2 did **not** add `releaseBusyFocus`. Green pin: `AriaBusyFalseToTrue_ParksFocusAfterRender_AndUnBusyDoesNotRestore` asserts true→false calls **no restore interop**. Node + E2E: after `parkBusyFocus`, drop `aria-busy` with focus still on the root, Shift+Tab → claimed + last stop, Tab → first stop (`DialogBusyE2ETests.UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab`).

### (3a) Overlay scroll-region name — corrected rule, no new parameter

Forward the name the host already put on the dialog. No `ScrollRegionLabelledBy` / `ScrollRegionAriaLabel`.

**TmDrawer** (with `HeaderContent`): `LabelledBy` = host `AdditionalAttributes["aria-labelledby"]` as `string`, trimmed, null if blank — passed **verbatim** (may be multiple ids `"a b"`). If the host gives `aria-label` (no labelledby) via `AdditionalAttributes`, pass it as `syncScrollRegion` argument 3, else host `aria-label`, else `AriaLabel` (last fallback). Precedence: host `aria-labelledby` > host `aria-label` > `AriaLabel`. Same rule for `Modal=true`. Built-in `Title` without `HeaderContent` stays today's `_titleId`.

**TmModal / TmDialog — do NOT use `EffectiveAriaLabelledBy`.** That getter falls back to `_titleId` even when `Title` is empty, so an untitled overlay would name the overflowing body with a **dangling idref**. Correct rule:

```csharp
RegionLabelledBy = !IsNullOrWhiteSpace(AriaLabelledBy) ? AriaLabelledBy
                 : !IsNullOrEmpty(Title) ? _titleId
                 : null;
```

When both `Title` and `AriaLabelledBy` are set, the region uses the **host id**.

**Rejected:** `EffectiveAriaLabelledBy` as the region name (dangling `_titleId` when Title is empty; also would ignore the “host id wins over Title” rule). **Rejected:** `AriaLabel` *overriding* a host `aria-labelledby` / `aria-label` on the region — it is only the last fallback. **Rejected (3b):** new `ScrollRegionLabelledBy` / `ScrollRegionAriaLabel` parameters — new public API. **Rejected (3c):** JS fallback in `syncScrollRegion` (`closest .tm-focus-scope aria-labelledby`) — Drawer C# can already see the host attribute; a JS walk is a new module behaviour without a C# contract.

**Implemented** in Fáze 3 (`0f3cc52f`). Unlocked `OverlayScrollRegionWiringTests`; E2E `NamedOverflowDrawerE2ETests`.

---

## Decision `BF-2.19.2-UPSTREAM-API` (plan `4a211c3f`, Fáze 1)

> Měřeno proti **tagu `v2.19.1` / HEAD `7d647e7f2`**. Produktové API se v Fázi 1 **neimplementovalo**.
> Decision `BF-2.19.2-UPSTREAM-API` **schváleno** (reviewers: tvary 1c / 2 / 3a / 4a / 5a / 6). Cíl **2.19.2** z **2.19.1** (patch). **Žádné nové veřejné C# API.** 5b je zamítnutá alternativa (contract change; revisit v minoru). Fáze 1 shipped inventory + skipped red tests (`27939918`); Fáze 2 implemented restore (`a1d922e2`); Fáze 3 documents CHANGELOG / BF adoption / decisions. Consumer note: [beautyfans-2.19.2-adoption.md](beautyfans-2.19.2-adoption.md).

### Defekt

Gated overlay (`NoteOpenerOnMount` + `PromotedScopeGate`) zavřený **před** `activate()`:

1. C# `noteReturnTarget(id[, handler])` si zapamatuje opener a (při `CloseOnEscape`) armne pending Escape.
2. JS `deactivate(id)` (`tm-focus-trap.js:872–915`) vždy `openers.delete` + `dropPendingEscape`; `if (!trap) return` na ř. **881** — **žádný restore**.
3. C# `TmFocusScope.DisposeAsync` (`:355–385`) volá `OnDeactivated` jen když `wasActive`; `OnFocusRestored` na overlayích proto **nepadne**, když trap nikdy nebyl aktivní (`docs/overlays.md` 56–61).

BeautyFans workaround: `RestoreFocus=false` + host snapshot + `dom.js` `focusIfFocusLost`. Cíl 2.19.2: ten shim jde pryč.

### Cesty zavření v pre-activation okně

Všechny jdou přes `DisposeAsync` (Active **nikdy** nebylo true → větev `Active true→false` se neprovede):

| Cesta | Owner | JS / C# | Restore dnes |
|---|---|---|---|
| Escape (pending listener) | všechny gated | `armPendingEscape` → `HandleFocusTrapEscapeAsync` → `Show=false` → unmount | pending listener se dropne; opener **ne** |
| × / overlay click / Cancel | TmModal / TmDialog / TmDrawer | `RequestClose` / `OnClose` → `Show=false` | stejně |
| swipe (sheet) | TmModal / TmDrawer | `HandleSheetDismissedAsync` | stejně |
| programatické `Show=false` / `IsOpen=false` | host | parameter-set + unmount | stejně |
| dispose rodiče | renderer | `TmFocusScope.DisposeAsync` | stejně |

`FocusTrap.DeactivateAsync` (`:127–141`) a late-import callback (`:36`) volají `deactivate(_id)` **bez elementu**. Racing close v `NoteReturnTargetAsync` ř. 98 totéž — ten call **zůstává** no-restore (test 8 / nový skip (a)).

### Riziko ElementReference při dispose

Blazor rezolvuje `_bl_*` až při příjmu JS volání. Po close batchi, který overlay odmountoval, může `_element` přijít jako `null`. **S 1c už tahle otázka neblokuje** (mapa kořene žije vedle openerů; `true` = „použij mapped root“). Fáze 2 to stejně **ověří živě** na Serveru i WASM/Auto.

### Schválený tvar (1c / 2 / 3a / 4a / 5a / 6)

**(1c) Zdroj kořene.** Kořen se registruje volitelným 3. argumentem `noteReturnTarget(id, handler = null, element = null)` — **ne** nový export `noteScopeElement`. Lifetime mapy == openers; čistí se všude, kde běží `openers.delete(id)`.

Restore intent je **EXPLICITNÍ**: `deactivate(id, element = null, restoreTarget = null)`. `element` může být DOM element **nebo** `true` („použij mapped root“ — late-import callback, jehož `_element` už nemusí existovat). Mapa se konzultuje **jen když je 2. argument přítomen**. Holé `deactivate(id)` (racing cleanup `FocusTrap.cs` ~:98) **nikdy** nerestoruje a mapu smaže. `FocusTrap.DeactivateAsync` / `DisposeAsync` předají `_element` (nebo `true`, když je null).

**(2) RestoreFocusTarget.** 3. argument `deactivate`, jen když je nastavený. Precedence: explicit target > `data-restore-target` IDREFS > opener; každý přes `restorable()`. Postaví se pseudo-trap `{element: root, returnTarget: opener, restoreTarget}` a pošle se do existujícího `restoreFocus()`; **nikdy** se nepřidává do `traps`.

**(3a) Settle okno.** `deactivate` vrací promise z `scheduleLateRestore` **jen** na pre-activation cestě. C# `InvokeVoidAsync`, catch `JSDisconnectedException` / `TaskCanceledException`.

**(4a) Layered hand-off.** Factored helper z `restoreFocus` ~1095–1109, použitý oběma cestami (`focusIntoTrap` zbývajícího modal trapu při `RestoreFocus=false`).

**(5a) Callbacky zůstávají tiché.** `docs/overlays.md` 56–61: v Fázi 2/3 „a scope closed before activation still restores focus silently; only OnDeactivated/OnFocusRestored are not raised“. **5b zamítnuto** (contract change; revisit v minoru). Zelený pin: `TmFocusScope_NeverActivated_DoesNotRaiseOnDeactivated` + `TmModal_CloseBeforePromote` (`OnFocusRestored` = 0) + `TmModal_NeverActivated_DoesNotRaiseOnFocusRestored`.

**(6) Lost-focus.** Jeden predikát `isFocusLost(active, root)`: `null`, `body`, `documentElement`, disconnected, nebo inside root. Použitý v `focusIfLost`, `restoreFocus` i nové pre-activation cestě. Case (9): **nikdy** nenuť `body.focus()`.

**Vote jen s notou.** Pre-activation restore volá vote (noted → live `activeElement` → focus-history → last pointerdown, mimo root) **jen když nota existuje** (`openers.has` / `noted !== undefined`). To je WASM „poisoned note“ rescue: mount note může přistát až po autofocus (nota jmenuje umírající pole) a Escape už smazal `lastPointerDown` — history pořád jmenuje trigger. Bez noty `deactivate(id, root)` **nerestoruje** (history/pointer nesmí tahat fokus u racing cleanup, který nikdy nenotoval).

### Co se NEMĚNÍ

- Žádný nový `[Parameter]` na `TmFocusScope` / overlayích.
- `deactivate(id)` bez 2. argumentu = no restore (racing cleanup) a clear mapy.
- Cancelled open nesmí unikat opener do dalšího open stejného id (ř. 951).
- Aktivovaný close beze změny (kromě sdíleného `isFocusLost` včetně `documentElement`).

### Červené repro (Skip → Fáze 2)

- node `tm-focus-trap.preactivation-restore.test.mjs` — cases (1)–(7), (9) skip; (8) a (10) **green pin**; nové skip (a) holé `deactivate(id)` čistí mapu / (b) `deactivate(id, true)` restoruje / (c) `document.documentElement` = lost (i aktivovaný trap)
- bUnit `TmFocusScopePreactivationRestoreTests` — deactivate s elementem + gated TmModal/TmDialog/TmDrawer; zelený pin OnDeactivated=0 / OnFocusRestored=0 (5a)
- E2E `ModalPreactivationRestoreE2ETests` WASM/Server/Auto — `open-preactivation-restore-modal`, promote delay ~600 ms, Playwright `Keyboard.PressAsync("Escape")`, po restore `document.activeElement.matches(':focus-visible')`

**Implemented** in Fáze 2 (`a1d922e2`). Unlocked `tm-focus-trap.preactivation-restore.test.mjs`, `TmFocusScopePreactivationRestoreTests`, E2E `ModalPreactivationRestoreE2ETests` WASM/Server/Auto. Fáze 3 documents CHANGELOG `## 2.19.2 - Unreleased` and [beautyfans-2.19.2-adoption.md](beautyfans-2.19.2-adoption.md).
