# TestMaster 2.18.0 → 2.19.0 — seznam obchvatů k odstranění

> Spotřebitelská poznámka k **Tempo.Blazor 2.19.0** (plán `48c82ec9`, Fáze 11).
> Agent Tempo **needituje** repo TestMaster (`/root/NetProjects/testmaster`,
> aplikace `b044aad1-dfe2-4be1-805a-277de83521ec`).
> Inventura: [testmaster-upstream-2.19-inventory.md](testmaster-upstream-2.19-inventory.md).
> Schválené API: decision `TM-2.19-UPSTREAM-API` (Approved 2026-12-13). Kde se pozdější
> text fáze liší od decision, platí decision.
> Analog BeautyFans: [beautyfans-2.19-adoption.md](beautyfans-2.19-adoption.md).
>
> Strom TestMasteru je z tohoto prostředí **nečitelný** (`EACCES`). Obchvaty, gaty
> a E2E se citují **názvy** z inventury / plánu `ca173165` — **bez vymyšlených
> čísel řádků**. Až bude strom čitelný, TestMaster doplní `soubor:řádek`.

TestMaster dnes spotřebovává nupkg **2.18.0**. Upgrade na **2.19.0** je na
nuget.org (HEAD Tempa `dddcc902` = tag `v2.19.0`). Po bumpu lze smazat obchvaty
z tabulky §1. Některé **zůstanou** — §3.

Upgrade v TestMasteru jde podle AGENTS.md sekce „Tempo.Blazor upgrade“:
inventura → bump → lokalizační overlay test → gaty → `TempoSelectors` →
`index.html` / `loadBootResource` → build/E2E kontrakt → visual → regrese.
Zdrojová inventura na straně TM: `docs/tempo-upgrade-1.1.13-to-2.16.0.md`.

Mapování na zbylé úkoly plánu TestMasteru `ca173165-a693-4b52-3cc4-08df51c6a25c`
(uzavře/předá **moderátor TestMasteru**, ne agent Tempo):

| Remaining (TM plán) | Položka |
|---|---|
| `97be41e9` | `ShowChanged` / `@bind-Show` |
| `765b5950` (#4) | Overlay sheet `Class` + Auto flicker (docs §16 #4) |
| `e1a683fd` | `ItemKey`, výchozí pohled, TagPicker ARIA / search |
| `781bee65` | paleta `--tm-chart-series-*` (docs §16 #6, §22.4) |
| §9 e / f / j (bez vlastních id) | DataTable výběr; overlay/fokus; TagPicker |

---

## 0. Breaking / Migration 2.18.0 → 2.19.0 (dopad na TestMaster)

Tyto změny už jsou ve vydaném 2.19.0. TestMaster je musí vzít při skoku 2.18 → 2.19.
Ukázky před/po jsou i v [CHANGELOG.md](../CHANGELOG.md) `## 2.19.0`.

### 0.1 ARIA dialogu v prvním renderu

Otevřený overlay nese `role="dialog"` (nebo `alertdialog`) už na **prvním paintu /
SSR**, dřív než trap promote. `getByRole('dialog')` funguje hned. Holý
`TmFocusScope Active=false` **roli nedostane**.

E2E, které čekaly na roli až po promote, nebo `TempoSelectors.Dialog.*` stavěné
na „žádná role do `ScopeActive`“, přepište.

```html
<!-- Before — role až po promote / ScopeActive -->
<!-- After — první paint otevřeného overlaye už nese role=dialog -->
<div class="tm-focus-scope" role="dialog" aria-modal="true">…</div>
```

```ts
// After — first paint already has role=dialog (or alertdialog)
await page.getByRole('dialog').waitFor();
```

### 0.2 `Busy` vs `aria-busy` v `DialogAttributes`

`Busy` (default `false`) na `TmDialog` / `TmModal` / `TmDrawer`. Zatímco `true`:
Escape / overlay / swipe / vestavěné × no-op, Cancel disabled, OK loading,
`aria-busy="true"` na kořeni `TmFocusScope`. `Busy=false` atribut **vynechá**
(nikdy `"false"`). `DialogAttributes["aria-busy"]` je reserved (drop + warning
na Dialog/Modal). `TmDrawer.AdditionalAttributes["aria-busy"]` → `Busy`
(stejný reserved drop). Inner `role=status aria-busy` nesmí polykat Escape — trap
čte jen kořen pasti.

```razor
<!-- Before -->
<TmDialog DialogAttributes="@(new Dictionary<string, object> { ["aria-busy"] = _saving })"
          CloseOnEscape="@(!_saving)" />

<!-- After -->
<TmDialog Busy="_saving" />

<!-- Before — TmDrawer -->
<TmDrawer AdditionalAttributes="@(new Dictionary<string, object> { ["aria-busy"] = _saving })" />

<!-- After -->
<TmDrawer Busy="_saving" />
```

### 0.3 Tab trap na `document` capture

Tab s fokusem na `<body>` / mimo každý aktivní trap se obalí do **nejvyššího
modálního** trapu (`tm-focus-trap.js`). Host shim typu `installDialogTabWrap`
není potřeba.

```html
<!-- Before — Tab z body / mimo overlay utekl (nebo ho stáhl host shim) -->
<!-- After — document-capture wrap do topmost modal trapu -->
```

```ts
// Before — host shim / TempoSelectors Tab-wrap z <body> do dialogu
installDialogTabWrap(page);

// After — tm-focus-trap.js capture na document; shim smazat
await page.getByRole('dialog').waitFor();
await page.keyboard.press('Tab'); // stays in topmost modal trap
```

### 0.4 DOM `TmTagPicker` (AllowCreate combobox mimo listbox)

S `AllowCreate`: panel je `role="dialog"`; search je `role="combobox"` **mimo**
inner `[role=listbox]`; create row je `role="option"` last. Bez `AllowCreate`
panel zůstává `role="listbox"`. Trigger `+` (`.tm-tag-picker-trigger`) nese
`aria-haspopup` (`dialog` s AllowCreate, `listbox` bez), `aria-expanded` vždy,
`aria-controls` **jen když otevřeno** (inner listbox s AllowCreate, OverlayPanel
id bez). Reopening maže search (`SetOpen(false)` / `ToggleOpen`).

Selektory: `TempoSelectors.TagPicker.*`, E2E `TestCaseTagPickerFocusE2ETests`,
`AdvancedFilter_ByTag_ShouldFilterCases`. Overlay-matrix TagPicker **bez**
AllowCreate se nemění.

```html
<!-- Before — AllowCreate: search uvnitř listboxu, trigger bez popup ARIA -->
<button class="tm-tag-picker-trigger" type="button" aria-label="Add tag">+</button>
<div class="tm-tag-picker-dropdown" role="listbox" aria-multiselectable="true">
  <input class="tm-tag-picker-search" />
  <div class="tm-tag-option">Bug</div>
  <div class="tm-tag-create-option">Create “New”</div>
</div>

<!-- After — trigger (zavřený) -->
<button class="tm-tag-picker-trigger" type="button" aria-label="Add tag"
        aria-haspopup="dialog" aria-expanded="false">+</button>

<!-- After — trigger (otevřený, AllowCreate); aria-controls → inner listbox -->
<button class="tm-tag-picker-trigger" type="button" aria-label="Add tag"
        aria-haspopup="dialog" aria-expanded="true" aria-controls="tm-tagpicker-1-listbox">+</button>
<div class="tm-tag-picker-dropdown" role="dialog" aria-label="Available tags">
  <input class="tm-tag-picker-search" role="combobox" aria-controls="tm-tagpicker-1-listbox" />
  <div class="tm-tag-picker-listbox" role="listbox" id="tm-tagpicker-1-listbox"
       aria-label="Matching tags" aria-multiselectable="true">
    <div class="tm-tag-option" role="option" id="tm-tagpicker-1-opt-0">Bug</div>
    <div class="tm-tag-create-option" role="option" id="tm-tagpicker-1-opt-create">Create “New”</div>
  </div>
</div>

<!-- After — bez AllowCreate je panel sám id=…-listbox (aria-haspopup="listbox") -->
<button class="tm-tag-picker-trigger" type="button" aria-label="Add tag"
        aria-haspopup="listbox" aria-expanded="true" aria-controls="tm-tagpicker-1-listbox">+</button>
<div class="tm-tag-picker-dropdown" role="listbox" id="tm-tagpicker-1-listbox" aria-multiselectable="true">…</div>
```

`aria-haspopup="dialog"` u AllowCreate vs APG `"listbox"` je **schválené**
(2026-12-13, `TM-2.19-UPSTREAM-API`) — nesjednocovat na `listbox`.

### 0.5 Danger solid dark a `--tm-opacity-disabled`

Dark danger rest `#0f172a` na `#f87171` = **6.45:1** (už AA; žádná změna
`_button.css`). Core disabled pravidla stmívají přes
`opacity: var(--tm-opacity-disabled)` a `cursor: not-allowed`. Fokusovatelný
`aria-disabled` stmívá **obsah** (`> *`), ne box (obrys zůstane) — platí pro
**TmPromptLibrary Use** (+ `TmToolCallCard` retry), **ne** obecně. Vizuální
audit + `ThemeTokenResolutionTests`.

```css
/* Before — literální alpha */
.tm-…:disabled { opacity: 0.5; cursor: default; }

/* After */
.tm-…:disabled { opacity: var(--tm-opacity-disabled); cursor: not-allowed; }
```

### 0.6 Zkrácení `TmSelect`

`.tm-select` `overflow: hidden; text-overflow: ellipsis; white-space: nowrap`.
S `Options` je native `title` vybraný label (nebo placeholder). ChildContent
only title **vynechá** (nikdy raw value). Host `SelectAttributes["title"]`
vyhraje.

```html
<!-- Before -->
<select class="tm-select">…</select>

<!-- After — Options API -->
<select class="tm-select" title="A very long selected value that must ellipsize at 390">…</select>

<!-- After — ChildContent only (žádný title) -->
<select class="tm-select">…</select>
```

### 0.7 Paleta `--tm-chart-series-*` (light 3/4/7/8 → 600-step)

Light `--tm-chart-series-3/4/7/8` z 500-step `#10b981` / `#f59e0b` / `#06b6d4` /
`#84cc16` na 600-step `#059669` / `#d97706` / `#0891b2` / `#65a30d` (≥ 3:1 na
`--tm-bg-surface` `#ffffff`). Series 1/2/5/6 a dark 400-tóny se **nehýbou**.
TestMaster výchozí paletu dnes nepoužívá (explicitní hex) — po bumpu pin
`ThemeTokenResolutionTests` (docs §16 #6, §22.4).

```css
/* Before — 500-step fills failed 3:1 on white */
:root {
  --tm-chart-series-3: #10b981;
  --tm-chart-series-4: #f59e0b;
  --tm-chart-series-7: #06b6d4;
  --tm-chart-series-8: #84cc16;
}

/* After — 600-step */
:root {
  --tm-chart-series-3: #059669;
  --tm-chart-series-4: #d97706;
  --tm-chart-series-7: #0891b2;
  --tm-chart-series-8: #65a30d;
}
```

Override starých výplní musí cílit **oba** `:root` i `[data-theme="light"]`
(light-island v `tokens-dark.css` vyhraje nad `:root`).

### 0.8 `Class` na sheetu `TmOverlayPanel` + Auto první frame

Host `Class` na sheetu přistane na `.tm-overlay-panel-sheet__content`, **ne**
na drawer root. Popover chrome je scoped na `.tm-overlay-panel.<class>`, takže
sheet nezdědí border / radius / shadow / min-width. Auto bez viewportu
**nemountuje** `InitialMode` popover první frame — čeká na probe (nebo 200 ms
fallback). `IsSheetChanged` dál hlásí `InitialMode` first.

`aria-expanded` na triggeru může být `true` až **200 ms** před mountem panelu /
sheetu (Auto bez viewportu). `Dashboard_ShouldCaptureMissingStates` a
`TempoSelectors.Dashboard.OpenMenu` musí čekat na
`.tm-overlay-panel-sheet__content.tm-dashboard-menu` **samo**, ne na
`aria-expanded`.

Specificita compound `.tm-overlay-panel.<class>` je **(0,2,0)** — single-class
override hosta (0,1,0) **nevyhraje**; host musí zvednout specificitu.

Animace vstupu (popover / dropdown / context menu / split button / entity
picker) běží **jen na popoveru**. Sheet content **nemá** fade/scale — visual
baseline a animation waity na sheetu přesměrovat (nečekat fade/scale).

```html
<!-- Before — Class na sheetu nikde; Auto první paint mohl být desktop popover -->
<div class="tm-drawer tm-overlay-panel-sheet">
  <div class="tm-overlay-panel-sheet__content">…</div>
</div>

<!-- After -->
<div class="tm-drawer tm-overlay-panel-sheet">
  <div class="tm-overlay-panel-sheet__content tm-dashboard-menu">…</div>
</div>
```

```css
/* Before (nefunguje na sheetu) */
.tm-drawer.tm-dashboard-menu { … }

/* After — layout jen na content; popover chrome na compound popover (0,2,0) */
.tm-overlay-panel.tm-dashboard-menu { /* border / radius / shadow / min-width */ }
.tm-overlay-panel-sheet__content.tm-dashboard-menu { /* layout only, no popover chrome, no fade/scale */ }
```

Leftover-class asserty: compound `.tm-overlay-panel.<class>` (count 0 na sheetu).
Selektory: `TempoSelectors.Dashboard.OpenMenu` i
`Dashboard_ShouldCaptureMissingStates` čekají na
`.tm-overlay-panel-sheet__content.tm-dashboard-menu` samo (`aria-expanded`
může být true až 200 ms před mountem). Pin
`Dashboard_ViewsMenu_OnPhone_OpensAsBottomSheet_StaysOpen_AndEscapeCloses`.

### 0.9 Výchozí pohled `TmViewManager` bez Smazat

Delete je skrytý na výchozím pohledu (`CanDeleteView = CanEditView && !IsDefault`).
Žádná změna markupu, žádný opt-out. Nejdřív nastavte jiný pohled jako default.
`DataTableViewOperationException` (`Tempo.Blazor.Models`) nese `UserMessage`
verbatim; prázdný `UserMessage` / jiná výjimka drží generic
`TmViewManager_DeleteError` / `_SaveError` / `_SetDefaultFailed`.

```razor
<!-- Markup beze změny — výchozí pohled už nenese trash -->
<TmViewManager Provider="_views" ViewContext="employees" CurrentUserId="@userId" />
```

```csharp
// Before — každá výjimka → generic localized error
throw new InvalidOperationException("409: view in use");

// After — UserMessage do panelu verbatim
throw new DataTableViewOperationException("409: view in use");
```

Pin: `DeleteViewAsync_ApiConflict_PropagatesToCaller` (SG10 mez `CanDeleteView`
v `TestRepositoryViewProvider.DeleteViewAsync`).

### 0.10 Aditivní API (byte-identical při defaultu)

- `ShowChanged` na `TmModal` / `TmDialog` — viz §1 (dismissal-only).
- `TmDataTable.ItemKey` (`null` = 2.18 reference equality) — viz §1.
- `TmDrawer.RestoreFocus` (default `true`); `RestoreFocusTargetId` je HTML IDREFS.
- `TmInputOptions.ImmediateByDefault` (jen `TmTextInput` / `TmTextArea`).
- Pozdní `InitialFocusSelector`: 1000 ms + `MutationObserver`, jen když fokus
  ještě nesedí na cíli / uživatel ho neukradl; Busy park late wait nespouští.

---

## 1. Co smazat / upravit po upgrade (Tempo 2.19 nahrazuje)

Každý řádek: **obchvat TestMasteru (název)** → **náhrada v 2.19** → **ověření**.
Řádky souborů v TM stromu **nejsou** — EACCES.

| Obchvat (TestMaster) | Náhrada 2.19 | Ověřovací test |
|---|---|---|
| `TempoParameterGateTests` zákaz `@bind-Show`; AGENTS.md „TmModal has no ShowChanged“ | `ShowChanged` dismissal-only (`EventCallback<bool>`). Tempo **nikdy** nepřiřazuje `Show`, **nikdy** `ShowChanged(true)`. `ShowChanged(false)` jen × / overlay / Escape / Cancel / swipe, **před** `OnClose` / `OnResult(false)` / `OnPromptResult(null)`. OK a Prompt submit **nevolají**. `Busy` vetuje obojí. Gate pravidlo **upravit**, ne smazat bez náhrady — `@bind-X` → `XChanged` obecně platí dál | bUnit `TmModalShowChangedTests` / `TmDialogShowChangedTests`; TM gate kanár přepsat na „`@bind-Show` smí, pokud existuje `ShowChanged`; OK/Prompt nesmí shodit Show přes bind“ |
| rename-suite dialog v `TestRepository` (`InitialFocusSelector` na asynchronně načtené pole); pin `TestRepositoryDialogFocusTests` jen po načtení | pozdní `InitialFocusSelector` (1000 ms + MutationObserver na trap root, jen když fokus nesedí jinde). Busy park late wait **neběží** | node `tm-focus-trap.initial-focus-late-target.test.mjs`; **doplnit** TM E2E fokusu po pomalém `GetSuiteAsync` |
| `TempoSelectors.Dashboard.OpenMenu` + čekání v `Dashboard_ShouldCaptureMissingStates` (flicker popover → sheet; `tm-dashboard-menu` na sheetu chybělo) | host `Class` na `.tm-overlay-panel-sheet__content`; Auto bez viewportu nemountuje první-frame Desktop popover. `aria-expanded` může být true až 200 ms před mountem — čekat na `.tm-overlay-panel-sheet__content.tm-dashboard-menu` **samo** | pin `Dashboard_ViewsMenu_OnPhone_OpensAsBottomSheet_StaysOpen_AndEscapeCloses`; leftover-class assert `.tm-overlay-panel.tm-dashboard-menu` count 0 na sheetu |
| `SharedStepsList` vlastní checkbox sloupec + `HashSet<Guid>` výběr | `TmDataTable.ItemKey` (`Func<TItem, object>?`). **Shipped sémantika:** DataProvider **drží** off-page klíče s last-seen instancí; s `ItemKey` header uncheck odznačí **jen zobrazené** řádky; `IsAllSelected` / `IsPartiallySelected` počítají **jen zobrazené**. **Není** controlled `SelectedItems` / `SelectedItemsChanged` a **není** public clear/seed (`ClearSelection` je private) → `HashSet<Guid>` **ponechat**, pokud summary potřebuje clear/seed. Bez `ItemKey` 2.18 reference equality | bUnit `TmDataTableSelectionKeyTests`; TM SharedSteps selection + summary |
| `TestRepositoryViewProvider.DeleteViewAsync` poznámka SG10 (mez `CanDeleteView`) | Delete skrytý na default view; 409 text přes `DataTableViewOperationException.UserMessage` | pin `DeleteViewAsync_ApiConflict_PropagatesToCaller` upravit (očekávaný text `"409: view in use"`) |
| `TestCaseTagPickerFocusE2ETests` pin starého chování (Escape **drží** hledaný text; trigger bez ARIA) | search se maže v `SetOpen(false)` i při otevření v `ToggleOpen` (pin overlay `IsOpenChanged(false)` byl v 8a **zelený**); trigger ARIA viz §0.4 | `TestCaseTagPickerFocusE2ETests` přepsat na nové chování; `AdvancedFilter_ByTag_ShouldFilterCases`; bUnit `TmTagPickerTriggerAriaTests` / `TmTagPickerCloseResetsSearchTests` |
| `ThemeTokenResolutionTests` (TM výchozí paletu nepoužívá) | light series 3/4/7/8 = 600-step ≥ 3:1 na `#ffffff` | pin kontrastu `--tm-chart-series-*` ≥ 3:1 (light i dark surface) |

```razor
<!-- Before — host vlastní Show; gate zakazuje @bind-Show (žádné ShowChanged) -->
<TmModal Show="@_show" OnClose="HandleClose">
    …
</TmModal>
@code {
    bool _show;
    void HandleClose() => _show = false; // host must drop Show
}

<!-- After — dismissal-only ShowChanged(false) před OnClose; Tempo Show nikdy nepřiřazuje.
     OnClose je volitelné: buď ho vynechte, nebo ho nechte na post-close práci
     (logger, focus) — už NEnastavuje _show = false (@bind-Show to udělá). -->
<TmModal @bind-Show="_show">
    …
</TmModal>
@code {
    bool _show;
    // OK / Prompt submit ShowChanged NEvolají — host po OK shazuje Show ve svém handleru
}

<!-- After (alternativa) — OnClose zůstane, ale už neshazuje Show -->
<TmModal @bind-Show="_show" OnClose="HandleClose">
    …
</TmModal>
@code {
    bool _show;
    void HandleClose() { /* post-close work; NEnastavuje _show = false */ }
}
```

```razor
<!-- Before — SharedStepsList vlastní checkbox + HashSet<Guid> (reference DTO = mrtvé instance po reloadu) -->
<!-- After — ItemKey drží check napříč reload/page; vynechte ho = 2.18 reference equality -->
<TmDataTable TItem="SharedStep" Items="_steps" Selectable="true"
             ItemKey="s => s.Id" OnSelectionChanged="OnSelectionChanged">
    <TmDataTableColumn TItem="SharedStep" Title="Name" Field="s => s.Name" />
</TmDataTable>
```

```razor
<!-- Before — rename-suite: InitialFocusSelector na pole, které přijde až po GetSuiteAsync.
     ChildContent se renderuje jen pro DialogType.Custom. -->
<TmDialog Show="_open" Type="DialogType.Custom" InitialFocusSelector="#suite-name">
    @if (_suite is not null)
    {
        <TmTextInput Id="suite-name" @bind-Value="_suite.Name" />
    }
</TmDialog>

<!-- After — stejný selector; Tempo čeká až 1000 ms (MutationObserver), pokud fokus ještě nesedí jinde.
     ChildContent se renderuje jen pro DialogType.Custom. -->
<TmDialog Show="_open" Type="DialogType.Custom" InitialFocusSelector="#suite-name">
    @if (_suite is not null)
    {
        <TmTextInput Id="suite-name" @bind-Value="_suite.Name" />
    }
</TmDialog>
```

Už opravené Fázemi 2/3/5 (TM je na 2.18, takže je bere **tímto** bumpem, i když
nebyly 8a „otevřený dluh“):

| Položka 2.19 (F2/F3/F5) | Dopad na TestMaster |
|---|---|
| Overlay `Busy` + first-render ARIA | `DialogAttributes["aria-busy"]` drop; `TempoSelectors.Dialog.*` / čekání na `[role=dialog]` |
| Tab trap document capture | žádný host wrap; Tab z body zůstane v dialogu |
| TagPicker AllowCreate combobox mimo listbox | `TempoSelectors.TagPicker.*` — panel `role=dialog`, inner listbox |

---

## 2. Akceptační kritéria (na straně TestMasteru)

Bump a odstranění obchvatů **není** práce agenta Tempo. TestMaster po
`nuget.org` 2.19.0 (už slouží):

1. Bump `Tempo.Blazor` / `Tempo.Blazor.Abstractions` / `Tempo.Blazor.FluentValidation`
   **2.18.0 → 2.19.0** (lock-step).
2. `dotnet build` čistý (bez NU1605 / NU1608).
3. `dotnet build tests/TestMaster.Web.V2.Tests` **explicitně** (Web.V2 je mimo
   Debug slnx).
4. Web.V2.Tests + Shared.Tests zelené.
5. Gaty s aktualizovanými kanáry: `TempoSelectorGateTests`,
   `TempoParameterGateTests`, `ManualDialogBurnDownGateTests`.
6. E2E **jen sekvenčně** přes `scripts/test-e2e-sequential.sh --build`
   (preflight TD24 / TE2.7) — cílené kroky pro dotčené specy + `visual`,
   **nikdy** paralelní E2E běhy.
7. Aktualizace `docs/tempo-upgrade-1.1.13-to-2.16.0.md`:
   §9 e / f / j a §16 #4 / #6 → „opraveno v 2.19.0“ s commitem Tempa
   (`dddcc902` / tag `v2.19.0`), §26.2.
8. AGENTS.md: verze Tempa 2.19.0; odstraněná pravidla obchvatů (včetně
   „TmModal has no ShowChanged“ → nové wording dismissal-only bind).

### 2.1 Selektory v TestMaster E2E k aktualizaci

| Test / helper | Co změnit |
|---|---|
| `TempoSelectors.Dialog.*` | čekat `[role='dialog']` / `alertdialog` na prvním paintu, ne po promote |
| `TempoSelectors.TagPicker.*` | AllowCreate: panel `role=dialog`, search combobox mimo listbox, inner `#…-listbox`; trigger `aria-haspopup` / `aria-expanded` / `aria-controls` (controls jen open) |
| `TestCaseTagPickerFocusE2ETests` | Escape **maže** search; trigger má ARIA; pin starého chování smazat |
| `AdvancedFilter_ByTag_ShouldFilterCases` | stejný TagPicker DOM |
| `TempoSelectors.Dashboard.OpenMenu` | sheet class na `.tm-overlay-panel-sheet__content.tm-dashboard-menu`; čekat na **tento** uzel (ne na `aria-expanded` — může být true až 200 ms před mountem Auto bez viewportu); žádný first-frame popover |
| `Dashboard_ShouldCaptureMissingStates` | čekat na `.tm-overlay-panel-sheet__content.tm-dashboard-menu` samo; drop wait na flicker / `aria-expanded` |
| `Dashboard_ViewsMenu_OnPhone_OpensAsBottomSheet_StaysOpen_AndEscapeCloses` | pin nového Auto/sheet chování |
| `TestRepositoryDialogFocusTests` | late `InitialFocusSelector` po `GetSuiteAsync`; doplnit pomalý load E2E |
| `ThemeTokenResolutionTests` | pin `--tm-chart-series-*` ≥ 3:1 |

---

## 3. Co musí zůstat (TestMaster-side / neneseno v 2.19)

| Položka | Proč zůstává |
|---|---|
| `ProjectMentionProvider` cancel-and-replace | Tempo 2.18 už má stale-guard mention search. TM cancel-and-replace je **defense in depth**, ne obchvat chybějícího API. |
| `DialogA11y` helper / gaty | Jen pro **ručně psané** dialogy (ne TmDialog/TmModal). First-render ARIA Tempa je nenahrazuje. |
| `SharedStepsList` vlastní checkbox + `HashSet<Guid>` | **Ponechat, pokud summary potřebuje clear/seed.** DataProvider drží off-page klíče s last-seen instancí; s `ItemKey` header uncheck odznačí jen zobrazené; `IsAllSelected`/`IsPartiallySelected` počítají jen zobrazené. Není controlled `SelectedItems`/`SelectedItemsChanged` a `ClearSelection` je private. Jinak smazat checkbox sloupec a nechat `ItemKey` (§1). |
| `GetScopeLabel` `"Tenant"` / `"Personal"` | Mrtvý kód v Tempu, **nikdy se nerenderuje**. Žádná produktová změna 2.19. |
| `aria-haspopup="dialog"` u AllowCreate | Schváleno 2026-12-13. Nesjednocovat na APG `"listbox"`. |
| Nested overlay `ownedPopovers` / reparent | Tempo nested overlay **zůstává descendant** modal tree. Bez RED žádné `data-tm-owner`. |
| Default `MobilePresentation=Popover` | Beze změny (caret menu / inline toolbar). |

---

## 4. Checklist Ownera TestMasteru (mimo tento plán)

1. Bump `Tempo.Blazor*` **2.18.0 → 2.19.0** — nupkg **už je** na nuget.org
   (tag `v2.19.0`, commit `dddcc902`).
2. Aplikovat §0 (selektory / Busy / TagPicker DOM / sheet `Class` / ViewManager /
   paleta / Select / disabled).
3. Smazat nebo přepsat řádky z tabulky §1; nechat §3 (včetně podmíněného
   SharedSteps).
4. Projít AGENTS.md „Tempo.Blazor upgrade“ end-to-end (gaty, `TempoSelectors`,
   `index.html` / `loadBootResource`, sequential E2E).
5. Aktualizovat `docs/tempo-upgrade-1.1.13-to-2.16.0.md` (§9 e/f/j, §16 #4/#6,
   §26.2) a AGENTS.md verzi Tempa.
6. Remaining úkoly plánu `ca173165` (`97be41e9`, `765b5950`, `e1a683fd`,
   `781bee65`, §9 e/f/j) uzavře/předá **moderátor TestMasteru**.

---

## 5. Odkazy

- Inventura: [testmaster-upstream-2.19-inventory.md](testmaster-upstream-2.19-inventory.md)
- Overlay kontrakt: [overlays.md](overlays.md), [focus-scope-migration.md](focus-scope-migration.md)
- CHANGELOG 2.19.0: [CHANGELOG.md](../CHANGELOG.md)
- Analog BeautyFans: [beautyfans-2.19-adoption.md](beautyfans-2.19-adoption.md)
- Decision: `TM-2.19-UPSTREAM-API` (Approved 2026-12-13)
