# TestMaster dluh 2.19 — přeměřená inventura a návrh API

> Plán `48c82ec9-ebd5-47fd-5928-08df5760cece` („Tempo.Blazor 2.19.0“),
> **Fáze 8a** (`76f88783-7f62-4f10-9fe5-c1e637420024` /
> `fze-8a-testmaster-inventura-otevench-vad-tempa-a-schvlen-api`).
> Zdroj: otevřené zbytky plánu TestMasteru `ca173165-a693-4b52-3cc4-08df51c6a25c`
> (upgrade Tempa 1.1.13 → 2.16/2.18) a jeho inventura
> `/root/NetProjects/testmaster/docs/tempo-upgrade-1.1.13-to-2.16.0.md`
> (§9 e, f, j; §16 #4 a #6; §26.2).
>
> Tento dokument je výstup Fáze 8a: **přeměření** každé položky proti **aktuálnímu
> `main`** (HEAD `ac83f8edf577071bb8d92cea8108a78814aa2b17`, post Fáze 1–8 tohoto
> plánu; tag `v2.18.0` byl `6a18e630`). **Produktová API se v této fázi
> neimplementují.** Decision `TM-2.19-UPSTREAM-API` se zapíše až po schválení
> Pavlem (gate `after-review-approval`). Implementace 8b–8d začne až po souhlasu.
> Položky se vydají v **2.19.0** spolu s Fází 9/10, i když je `depends-on` těchto
> fází nejmenuje.

## Metoda a limity

- Tempo cesty v tabulce jsou měřeny proti **pracovnímu stromu na HEAD `ac83f8ed`**.
  Každý `soubor:řádek` je **skutečně otevřený**.
- Strom TestMasteru `/root/NetProjects/testmaster` je z tohoto prostředí
  **nečitelný** (`EACCES`). Obchvaty a testy TestMasteru se citují z textu Fáze 8a
  / plánu `ca173165` (názvy souborů a testů, **bez vymyšlených čísel řádků**).
  Až bude strom čitelný, Fáze 11 doplní `soubor:řádek`.
- Sloupce: **položka**, **kód**, **Tempo soubor:řádek**, **TestMaster obchvat**,
  **stav**, **cílová fáze**.
- Stav (pouze tyto tři hodnoty; kvalifikátor v závorce je povolený):
  **otevřená** = v Tempu na `main` stále chybí a TestMaster obchvat / pin pořád platí;
  **už opravená** = chování na HEAD už nese požadovaný kontrakt s měřením;
  **jen dokumentace** = žádná produktová změna.
- Semver: cíl **2.19.0** z **2.18.0**. Aditivní změny jsou preferované. Změna
  výchozího chování, DOM nebo CSS musí jít do CHANGELOG „Breaking / Migration“
  s ukázkou před/po.

## Souhrn

| Stav | Položky |
|---|---|
| otevřená | `ShowChanged` na TmModal/TmDialog (**jen dismissal**, ne OK/Prompt submit); pozdní `InitialFocusSelector` (2 rAF jen když fokus nikdy nedopadl; 8b: 1000 ms + MutationObserver); TmOverlayPanel Auto bez scope první frame Desktop popover + host `Class` na sheetu se zahazuje (cíl: `.tm-overlay-panel-sheet__content`; 8b scope/reset popover chrome + visual/E2E Dashboard/Dropdown/UserMenu); TmDataTable výběr podle reference (`ItemKey`; smazaný `Items` řádek se ořeže **a** `OnSelectionChanged`); TmViewManager smaže výchozí pohled + generic error (8c: `DataTableViewOperationException` v `Tempo.Blazor.Models`); TmTagPicker trigger bez `aria-expanded`/`aria-haspopup`/`aria-controls` (controls jen když otevřeno; bez AllowCreate `Id=@ListboxId` na panelu) |
| už opravená | Overlay `Busy` (Fáze 2); Tab trap document capture (Fáze 3); TmTagPicker AllowCreate combobox mimo listbox (Fáze 5); TmTagPicker `_searchText` se maže v `SetOpen(false)` i při otevření v `ToggleOpen` — **pin overlay `IsOpenChanged(false)` je v 8a zelený**; dark series 1–8 ≥ 3:1 na `--tm-bg-surface` `#1e293b`; light `--tm-chart-series-3/4/7/8` 600-step ≥ 3:1 na `#ffffff` (**fixed in 8d**) |
| jen dokumentace | `TmViewManager.GetScopeLabel` vrací hardcoded `"Tenant"`/`"Personal"` a **nikdy se nevolá** (žádný render); `aria-haspopup="dialog"` u AllowCreate vs APG `"listbox"` — **flag pro Pavla**, 8c nemění tiše |

Červené repro (Skip do cílové fáze; **neimplementují** produktové API). Ověřeno
odemknutím lokálně — těla dnes padají:

| Test | Cíl | Proč je dnes RED |
|---|---|---|
| `TmModalShowChangedTests` / `TmDialogShowChangedTests` | 8b `02002345` | `GetProperty("ShowChanged")` je `null`; × / Escape / overlay / Cancel nevolá `ShowChanged(false)`; OK / Prompt submit **nesmí** volat |
| `tm-focus-trap.initial-focus-late-target.test.mjs` | 8b `02002345` | selektor bez match → first focusable; 2 rAF retry jen když `!landed()`; žádný MutationObserver / 1000 ms; pozdní uzel nedostane fokus |
| `OverlayPanelAutoNoPopoverOnPhoneTests` | 8b `02002345` | Auto + žádný Viewport mountne `.tm-overlay-panel` (InitialMode Desktop); sheet host `Class` není na `.tm-overlay-panel-sheet__content`; 8b navíc CSS scope/reset + E2E Dashboard/Dropdown/UserMenu sheets |
| `TmDataTableSelectionKeyTests` | 8c `f5c242b6` | `HashSet<TItem>` + `EqualityComparer<TItem>.Default` = reference u class DTO; reload nových instancí odškrtne; smazaný `Items` řádek zůstane v setu (ořez musí emitovat `OnSelectionChanged`) |
| `TmViewManagerDefaultViewDeleteTests` | 8c `f5c242b6` | výchozí pohled má `.tm-view-delete-btn`; provider výjimka se přeloží na generic `TmViewManager_DeleteError` (očekávaný text `"409: view in use"`; typ v `Tempo.Blazor.Models`) |
| `TmTagPickerTriggerAriaTests` | 8c `f5c242b6` | trigger `+` nese jen `aria-label`; `aria-controls` jen když otevřeno; bez AllowCreate otevřený trigger jmenuje panel s `Id=@ListboxId` |
| `TmChartSeriesSurfaceContrastTests` | 8d `a57342bf` | **fixed in 8d** — light series 3/4/7/8 = 600-step ≥ 3:1 na `--tm-bg-surface` `#ffffff` |

Zelený pin (už opravená, **bez Skip**): `TmTagPickerCloseResetsSearchTests` —
`SetOpen(false)` i `ToggleOpen` při otevření mažou `_searchText`; overlay
`IsOpenChanged.InvokeAsync(false)` a znovuotevření vrací prázdné hledání.

## Tabulka položek

### Fáze 8b — Overlaye a fokus (`02002345-15ee-488c-904d-180cdb27b471`)

| Položka | Kód | Tempo soubor:řádek | TestMaster obchvat | Stav | Cílová fáze |
|---|---|---|---|---|---|
| TmModal/TmDialog mají jen `Show` + `OnClose`/`OnResult`, **žádné** `ShowChanged`. Host nesmí `@bind-Show`. | `MODAL-SHOWCHANGED` | `TmModal.razor:150` `Show`; `:252` `OnClose`; `RequestCloseAsync` `:630–648` volá jen `OnClose` (Busy veto `:632`); OK `:651–658` jde mimo choke. `TmDialog.razor:142` `Show`; `:225` `OnResult`; `OnCancelClick` `:694–710` / `OnOkClick` `:677–691` `Show` neshazují. Reflexe: `GetProperty("ShowChanged") == null`. | `TempoParameterGateTests` zákaz `@bind-Show`; AGENTS.md „TmModal has no ShowChanged“ | už opravená | 8b |
| `InitialFocusSelector`, jehož cíl se objeví **po** aktivaci, nedostane fokus. 2 rAF retry běží jen když fokus nikdy nedopadl dovnitř. | `FOCUS-TRAP-LATE-INITIAL-TARGET` | `tm-focus-trap.js:576–592` `querySelector` jednou v `focusInitial`; retry `:614–623` `if (!landed())` max 2 rAF. `parkBusyFocus` `:140`. `__resetForTests` `:760`. Existující node testy pokrývají jen match-at-activate a retry při nedoručeném `focus()`. Žádný `queueMicrotask` v trapu (mrtvý v 8a repro — 8b smazat). | rename-suite dialog v `TestRepository` (pole po `GetSuiteAsync`); pin `TestRepositoryDialogFocusTests` jen po načtení | už opravená | 8b |
| TmOverlayPanel `MobilePresentation=Auto` bez viewport scope: první paint je `InitialMode` (default Desktop) = popover, probe pak nahradí sheetem (~80–90 ms flicker). | `OVERLAY-AUTO-NO-POPOVER-FLASH` | `TmOverlayPanel.razor:22–27` probe když Auto + žádný Viewport; `:353` `InitialMode=Desktop`; `:363–371` `IsSheetChanged` first-then-probe (**ponechat**). `OverlayLayout.cs:17–21` Auto + no viewport → `_probed` jinak `initial`. E2E `OverlayRound1FixE2ETests.cs:424` čeká na sheet po prvním popover framu. Pin `AnAutoPanelWithoutAScope_ReportsTheInitialModeFirst_ThenTheProbeResult` očekává `[true]` při `InitialMode=Mobile`. | `TempoSelectors.Dashboard.OpenMenu` + čekání v `Dashboard_ShouldCaptureMissingStates`; pin `Dashboard_ViewsMenu_OnPhone_OpensAsBottomSheet_StaysOpen_AndEscapeCloses`; docs §16 #4 (390×844, `TapAsync` na `button.tm-dashboard-switcher`) | už opravená | 8b |
| Host `Class` na sheetu se zahodí: sheet předá Draweru jen `tm-overlay-panel-sheet`. Popover skládá `tm-overlay-panel {Class}`. Cíl 8b: host `Class` na **sheet content** `.tm-overlay-panel-sheet__content`, ne na drawer root; popover chrome scope/reset, visual/E2E Dashboard+Dropdown+UserMenu. | `OVERLAY-SHEET-CLASS` | `TmOverlayPanel.razor:56` Drawer `Class="tm-overlay-panel-sheet"`; `:74–75` content `class="tm-overlay-panel-sheet__content"` **bez** host `Class`; `:97` popover `Class="@($"tm-overlay-panel {Class}")"`; `:111` totéž na holém rootu. `TmDrawer.razor:376–388` `RootClass` host `Class` přidá, ale panel ho sem nepředá. Konzumentské surface: `_dashboard.css:268`, `_user-menu.css:52`, `_dropdown.css:21`, `_tag-picker.css:54`, `_multiselect.css:155`, `_data-table.css:952`. | TestMaster hledá `tm-dashboard-menu` na otevřeném menu; na sheetu chybí | už opravená | 8b |

### Fáze 8c — Data a vstupy (`f5c242b6-e8d2-4de9-a78a-b85c18f43f15`)

| Položka | Kód | Tempo soubor:řádek | TestMaster obchvat | Stav | Cílová fáze |
|---|---|---|---|---|---|
| TmDataTable výběr: `HashSet<TItem>` + `EqualityComparer<TItem>.Default` (u class DTO = reference). Jen `OnSelectionChanged`, žádný `ItemKey` / řízený výběr. Reload nových instancí odškrtne řádek; mrtvé instance zůstanou v setu. | `DATATABLE-SELECTION-ITEM-KEY` | `TmDataTable.razor.cs:1038–1042` HashSet + `_selectedOrder`; `:1546` jen `OnSelectionChanged`; `:1587–1593` `IsAllSelected`/`IsPartiallySelected`/`IsSelected` = `Contains`; `:3089–3148` Add/Remove přes Default comparer. Count: bulk bar `TmDataTable.razor:205–208`, export `:122–127`. Komentář `:1038–1039` tvrdí „new instance of the same value still matches“ — to platí jen u value-type / `Equals` override, **ne** u běžných class DTO. Precedent klíče: `TmSortableList.razor.cs:72` `KeySelector`. | `SharedStepsList` vlastní checkbox sloupec + `HashSet<Guid>` | otevřená | 8c |
| TmViewManager smaže výchozí pohled: `CanDeleteView => CanEditView`, markup nemá gate na `IsDefault`. | `VIEWMANAGER-DEFAULT-VIEW-DELETE` | `TmViewManager.razor.cs:444`; markup `TmViewManager.razor:62–66` a `:111–115` (delete když `CanDeleteView`). `IsDefault` jen odznak `:46–49` / `:95–98` a skrytí Set-default `:52` / `:101`. | `TestRepositoryViewProvider.DeleteViewAsync` poznámka SG10 (mez `CanDeleteView`); pin `DeleteViewAsync_ApiConflict_PropagatesToCaller` | otevřená | 8c |
| Výjimka provideru při Delete/Save/SetDefault → vždy generic resource (`catch` bez `ex.Message`). | `VIEWMANAGER-DELETE-ERROR-TEXT` | Delete `TmViewManager.razor.cs:271–291` → `TmViewManager_DeleteError`; Save `:353–366` → `TmViewManager_SaveError`; SetDefault `:169–194` → `TmViewManager_SetDefaultFailed`. Resource en Delete: „Failed to delete view“. | server 409 s konkrétním textem; TestMaster ho dnes ztrácí | otevřená | 8c |
| `GetScopeLabel` vrací hardcoded `"Tenant"` / `"Personal"` a **nikdy se nevolá**. | `VIEWMANAGER-SCOPE-LABEL` | `TmViewManager.razor.cs:431–435`; jediné hit v `src/Tempo.Blazor`. Sekce v markupu používají `Loc["TmViewManager_PersonalViews"]` / `TmViewManager_TenantViews` (`TmViewManager.razor:36`, `:85`). | — | **jen dokumentace** (mrtvý kód; 8c nemění, pokud se nezačne renderovat) | — |
| TmTagPicker trigger `+` nemá `aria-expanded` / `aria-haspopup` / `aria-controls`. Bez AllowCreate `ListboxId` na panelu chybí (vygenerované OverlayPanel `Id`). | `TAGPICKER-TRIGGER-ARIA` | `TmTagPicker.razor:27–29` jen `aria-label`. AllowCreate combobox nese `aria-expanded` na **inputu** `:54–59`, ne na triggeru. Panel `Role="dialog"` (AllowCreate) jinak `listbox` `:48`. Inner listbox `id=@ListboxId` jen AllowCreate `:68–70`. `ListboxId` `:137`. OverlayPanel `Id` default `:162`. | `TestCaseTagPickerFocusE2ETests` pin starého chování (trigger bez ARIA) | otevřená | 8c |
| TmTagPicker `_searchText` se po zavření / znovuotevření maže. AllowCreate combobox je mimo listbox (Fáze 5). Overlay dismiss maže přes `SetOpen(false)`. | `TAGPICKER-CLOSE-RESETS-SEARCH` | `TmTagPicker.razor:228–249` `ToggleOpen` maže při otevření; `SetOpen(false)` maže při dismiss (Escape / outside / `IsOpenChanged(false)`). AllowCreate DOM `:52–72` (Fáze 5 `5e00e4e6`). Pin overlay: `TmTagPickerTests.cs:307–308` `NotifyDismissedAsync`; 8a pin volá `IsOpenChanged.InvokeAsync(false)`. | `TestCaseTagPickerFocusE2ETests` pin „Escape drží hledaný text“ — **chování Tempa už neodpovídá pinu** | **už opravená** (pin overlay close zelený) | — |

### Fáze 8d — Kontrast palety grafů (`a57342bf-ed40-4b0c-b11d-db1fb815d24b`)

Měřeno WCAG 2.1 relativní luminancí (stejný vzorec jako `ChartColorContrast.RelativeLuminance` /
`ThemeCss.Contrast`). Podklad light `--tm-bg-surface` = `--tm-color-white` `#ffffff`
(`tokens.css:179`). Dark `--tm-bg-surface` `#1e293b` (`tokens-dark.css:16`).
Light ink na výplni: `--tm-chart-funnel-label-inside-on-light` `#000000`
(`tokens.css:614`) — **ne** `#111827`.

| Položka | Kód | Tempo soubor:řádek | TestMaster obchvat | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Light `--tm-chart-series-3/4/7/8` pod 3:1 (WCAG 1.4.11) na bílém surface. | `CHART-SERIES-CONTRAST` | `tokens.css:566–571` 600-step `#059669` / `#d97706` / `#0891b2` / `#65a30d` (3,77 / 3,19 / 3,68 / 3,09). Series 1/2/5/6 drží 3,68 / 3,76 / 4,23 / 3,53. `LightSeriesValues_HoldTheSixHundredStepFills` pinuje nové hex. Light-island reset `tokens-dark.css:606–613`. DocumentEditor comments `_document-editor-comments.css:139–146`. | TestMaster výchozí paletu dnes nepoužívá (explicitní hex); po bumpu pin `ThemeTokenResolutionTests`. docs §16 #6, §22.4 | **už opravená** (fixed in 8d) | 8d |
| Dark series 1–8 na `--tm-bg-surface` `#1e293b` | (stejný kód) | `tokens-dark.css:228–235` 400-tóny: 5,75 / 5,29 / 7,61 / 8,76 / 5,38 / 5,52 / 8,09 / 9,70. Guard `DarkSeriesValues_HoldGraphicalContrast_OnTheDarkSurface` měří proti `--tm-bg-page` `#0f172a` (ještě přísnější). | — | **už opravená** (dark) | — |

## Návrh API (aditivní + zamítnutá breaking varianta)

Gate: **žádná implementace před Pavlovým souhlasem.** Decision `TM-2.19-UPSTREAM-API`
až po schválení. Stávající kontrakty (`Show` + `OnClose`/`OnResult`, Default comparer,
`MobilePresentation` default `Popover`, overlay `Busy` z Fáze 2) zůstanou.

### 1. `TmModal.ShowChanged` / `TmDialog.ShowChanged` — `EventCallback<bool>`

**Supersedes** (8b přepíše tyto „žádné ShowChanged“ věty; 8a je jen cituje):

- `docs/beautyfans-2.17-adoption.md:94` — TmDialog **nemá** `ShowChanged`; Escape/`OnResult(false)` `Show` neshodí — host musí `Show = false`.
- `docs/beautyfans-2.17-adoption.md:354` — `ShowChanged` / `@bind-Show` zamítnuto; host shazuje `Show=false` v `OnResult`/`OnClose`.
- `docs/beautyfans-upstream-2.19-inventory.md:130` — Busy aditivní, **žádný** `ShowChanged`; host dál shazuje `Show`/`IsOpen`.
- `docs/beautyfans-upstream-2.19-inventory.md:151` — breaking: `@bind-Show` / `ShowChanged` který overlay zavře sám.
- `docs/beautyfans-upstream-2.19-inventory.md:153` — zamítnuto pojmenovaně: `ShowChanged` / `@bind-Show`.
- `docs/overlays.md:66` — `TmDialog` still has no `ShowChanged`; the host must set `Show=false`.
- `CHANGELOG.md:451` — Overlay-click defaults stay dialog `false` / modal `true`. No `ShowChanged`.

**8b rewrite tohoto dokumentu** (dnešní text, který 8b musí nahradit — **ne** „OK/Prompt taky volají ShowChanged“):

> dříve (8a draft, **chyba**, 8b nesmí implementovat):
> `- Volá se ShowChanged(false) na každé cestě, která dnes notifikuje zavření:`
> `  Escape, overlay click, vestavěné ×, default-footer Cancel, swipe (modal),`
> `  a u TmDialog také OK / Cancel / Prompt submit (OnResult / OnPromptResult`
> `  cesty, které hostitelovi říkají „zavři“).`
> `- Pořadí: nejdřív ShowChanged(false), pak OnClose / OnResult / OnPromptResult`

**Aditivní (navrhované) — dismissal only:**

- Nový parametr `ShowChanged` na obou. Dvoucestná **notifikace** pro `@bind-Show`.
  Host dál **vlastní** `Show`; Tempo `Show` uvnitř **nikdy** nepřiřazuje.
  Self-closing overlay (Tempo samo nastaví `Show = false`) **zůstává zamítnuté**.
- `ShowChanged(false)` **jen dismissal**:
  - Escape
  - overlay click
  - vestavěné × (TmModal)
  - default-footer Cancel (TmModal `ShowDefaultFooterButtons`, `.tm-modal-btn-cancel`)
  - swipe (TmModal `HandleSheetDismissedAsync` / `RequestCloseAsync("swipe")`)
  - TmDialog Cancel (`.tm-dialog-btn-cancel` → `OnCancelClick` → `OnResult(false)` / `OnPromptResult(null)`)
- Pořadí: **nejdřív** `ShowChanged(false)`, **pak** `OnClose` / `OnResult(false)` /
  `OnPromptResult(null)`, aby `@bind-Show` stihl klesnout než host handler čte `Show`.
- **OK a Prompt submit `ShowChanged` nikdy nevolají** (`TmModal.OnOkClick` `:651–658`,
  `TmDialog.OnOkClick` `:677–691` → `OnResult(true)` / `OnPromptResult(value)`).
  Host, který po OK shodí `Show`, to dělá ve svém handleru — Tempo mu `ShowChanged(false)`
  neposílá (jinak by `@bind-Show` zavřel dialog ještě před dokončením OK práce).
- Programmatic host `Show=false` (parametr klesne bez dismissal cesty) **nic** neráží —
  žádné `ShowChanged`, žádné `OnClose`/`OnResult`.
- `Busy=true` (Fáze 2) vetuje **obojí** — žádné `ShowChanged`, žádné `OnClose`/`OnResult`.
- Bez navázaného `ShowChanged` (`.HasDelegate == false`) chování **byte-identické**
  s dneškem: jen `OnClose`/`OnResult`. `@bind-Show` začne kompilovat.
- `ShowChanged(true)` Tempo **nikdy** nevolá (otevření řídí host).

**Zamítnuté breaking:**

- Tempo samo nastaví `Show = false` (controlled-or-uncontrolled hybrid, který
  přepíše host param). Self-closing overlay.
- Odstranit `OnClose`/`OnResult` ve prospěch jediného bindu.
- `@bind-Show` jako povinný kontrakt (hosty s one-way `Show` + `OnClose` musí zůstat).
- Volat `ShowChanged(false)` z OK / Prompt submit.

TestMaster po 8b **upraví** `TempoParameterGateTests` (obecný `@bind-X` → `XChanged`
platí dál; výjimka „TmModal has no ShowChanged“ padá), nesmaže gate bez náhrady.

### 2. TmDataTable identita řádku

**Aditivní (navrhované):**

- `ItemKey` (`Func<TItem, object>?`, default `null`). Comparer:
  `EqualityComparer<object>.Default` na hodnotě klíče — **ne**
  `IEqualityComparer<TItem> ItemComparer` (zamítnuto: duplicitní kanál vedle
  `ItemKey`, host by mohl poslat comparer, který nesedí s export/bulk count).
  Precedent: `TmSortableList.KeySelector` (`TmSortableList.razor.cs:72`).
- Když je `ItemKey` nastavený:
  - výběr je množina **klíčů**; `IsSelected` / Add/Remove jdou přes klíč;
  - `_selectedOrder` se **nahradí pořadím klíčů**; export selected drží **stejné pravidlo řazení jako bez ItemKey** (řádky stále v aktuálním pohledu nejdřív v pořadí pohledu, zbytek v pořadí zaškrtnutí);
  - `OnSelectionChanged` emituje **nejnovější instanci** se shodným klíčem z aktuálního
    `Items` / `DataProvider` výsledku; off-page klíč, který v této stránce není,
    emituje **last-seen** instanci (ta, která byla zaškrtnuta / naposledy viděna);
  - `IsAllSelected` / `IsPartiallySelected` počítají **klíče zobrazených** řádků
    (`_displayedItems`), ne celý set (header checkbox stránky 2 nesmí být checked
    jen proto, že stránka 1 je vybraná).
- **Prune vs keep:**
  - **`Items` (client seznam):** klíč, který po změně `Items` v novém seznamu
    **chybí, se ořeže** — smazaný řádek nesmí zůstat v bulk baru / exportu.
    Ořez **volá `OnSelectionChanged`** se zbývajícími instancemi (ne tichý drop
    ze setu — host / bulk bar / export čtou poslední emit, viz skip
    `DeletedItemsRow_DropsOutOfTheSelection`). Host, který filtruje `Items`
    in-place a chce držet výběr mimo filtr, musí přejít na `DataProvider`.
  - **`DataProvider` (serverové stránkování):** klíče mimo aktuální stránku
    **zůstanou** (TestMaster `HashSet<Guid>` napříč stránkami). Host maže výběr
    stávajícím Deselect-all / `OnSelectionChanged` tokem.
- Změna `ItemKey` za běhu **přestaví** set (stejné instance, nový klíč; duplicitní
  nové klíče se slučují, chybějící klíče z předchozího selectoru padají).
- Bez `ItemKey` beze změny: `EqualityComparer<TItem>.Default`.
- Řízený `SelectedItems` / `SelectedItemsChanged` **nepřidávat** v 2.19 (větší
  surface, TestMaster ho nepotřebuje, pokud `ItemKey` stačí nahradit vlastní sloupec).

**Zamítnuté breaking:**

- `ItemComparer` (`IEqualityComparer<TItem>`).
- Změnit Default comparer (rozbije hosty, kteří spoléhají na referenci).
- Automaticky ořezat výběr na aktuální stránku u `DataProvider` (rozbije paging).
- Povinný `ItemKey`.
- Nechat smazaný `Items` řádek ve výběru (mrtvý count v bulk baru).

### 3. TmViewManager výchozí pohled a chyba provideru

**Aditivní (navrhované, default-behavior — CHANGELOG Breaking/Migration):**

- **Výchozí pohled: tlačítko Smazat se SKRYJE** (`CanDeleteView = CanEditView && !view.IsDefault`).
  Stejný vzor jako Set-default (`TmViewManager.razor:52` / `:101` už `!view.IsDefault`).
  Disabled-with-explanation **zamítnuto**: trash, který nikdy neprojde, je mrtvý
  ovládací prvek; hvězdička už default označuje; TestMaster SG10 mez `CanDeleteView`
  zmizí stejně. (Kdyby 8c chtělo vysvětlení, patří do tooltipu na odznaku, ne na
  disabled delete.)
- **`DataTableViewOperationException`** v `Tempo.Blazor.Models` (soubor
  `src/Tempo.Blazor.Abstractions/Models/DataTableViewOperationException.cs`
  vedle `DataTableView.cs`). C# namespace v Abstractions sleduje **doménu typu**,
  ne SDK default `Tempo.Blazor.Abstractions`: `DataTableView` i
  `IDataTableViewProvider` (`Tempo.Blazor.Interfaces`, `using Tempo.Blazor.Models`)
  už tento namespace hostitelům importují; `Tempo.Blazor.Interfaces` **žádné**
  výjimky nenesou. Precedent: `GanttCircularDependencyException` /
  `GanttImportAuthException` žijí vedle Gantt modelů
  (`Tempo.Blazor.Abstractions.Models`, protože Gantt typy ten namespace používají).
  `TempoDocumentConflictException` je analogicky vedle document-library kontraktu
  (`Tempo.Blazor.DocumentLibrary`), ne v holém `Tempo.Blazor.Abstractions`.
  UI (`TmViewManager`) výjimku chytá, provider ji hází — oba už Abstractions
  referencují; oddělovat exception do třetího namespace hostitele nic neušetří.

  ```csharp
  namespace Tempo.Blazor.Models;

  public sealed class DataTableViewOperationException : Exception
  {
      public string UserMessage { get; }
      public DataTableViewOperationException(string userMessage)
          : base(userMessage) => UserMessage = userMessage;
  }
  ```

- `UserMessage` se ukáže **verbatim** v panelu pro **Delete, Save i SetDefault**.
  Ostatní výjimky drží lokalizovaný generic klíč (`TmViewManager_DeleteError` /
  `_SaveError` / `_SetDefaultFailed`). **Žádný escape hatch** (`ex.Message` z
  libovolné výjimky) — provider, který chce text, **musí** hodit tento typ.
  Neutralní testovací zpráva: `"409: view in use"`.
- `GetScopeLabel`: **beze změny** (mrtvý kód, jen dokumentace). Smazat nebo
  lokalizovat až když se začne renderovat.

**Zamítnuté breaking:**

- Nový parametr `CanDeleteDefaultView` s default `true` (ponechá vadu jako default).
- Disabled delete s explanation (viz výše).
- Brát `ex.Message` z každé `Exception` (únik interních / lokalizovaných chyb).
- Povinný exception typ (opt-in; bez něj generic).

### 4. Pozdní `InitialFocusSelector`

**Aditivní, bez nového parametru (navrhované):**

- Konstanta **1000 ms** od `activate`. Žije **uvnitř trapu** (`tm-focus-trap.js`),
  ne v C# overlayi.
- Když je selector zadaný a při `activate` neresolvuje (nebo match není
  `isFocusable`), trap drží **omezené** čekání:
  - `MutationObserver` na trap elementu, options
    `{ childList: true, subtree: true, attributes: true }`
    (late field může přijít jako nový uzel **nebo** jako atribut
    `data-suite-name` na už existujícím inputu);
  - stávající 2 rAF retry pro hidden `focus()` no-op zůstává vedle toho.
- Přesun na pozdní cíl **jen** pokud fokus stále drží fallback (first focusable /
  trap root) — `still-on-fallback`. Uživatel, který mezitím kliknul do jiného
  pole, fokus **nesmí** ztratit.
- `InitialFocusTargetId` / `initialTarget` **vyhraje**: selector se v late wait
  **nespouští**, dokud explicitní cíl existuje (stávající „explicit beats
  selector“ na activate; late observer se pro selector vůbec neinstaluje).
- **Busy park:** dokud `parkBusyFocus` drží fokus na kořeni (`aria-busy="true"`),
  late wait **neběží** — park nesmí být ukraden pozdním polem. Po `true→false`
  se late wait **neobnovuje** (Busy kontrakt fokus nevrací).
- Observer + timer se uvolní při `deactivate` (žádný leak). Cleanup
  **idempotentní** (druhý `deactivate` / `__resetForTests` nesmí hodit).
- Selector match-at-activate beze změny.
- 8b node test **musí** podstrčit fake `MutationObserver` (vzor
  `tm-focus-trap.test.mjs:1361+`; scroller observer je `{ childList: true }`
  shallow — late-focus je `childList+subtree+attributes`).
- Smazat mrtvý `queueMicrotask` z 8a repro (`tm-focus-trap.initial-focus-late-target.test.mjs`
  dnes no-op větev). V `tm-focus-trap.js` `queueMicrotask` **není**.

**Zamítnuté:**

- Nový `InitialFocusWaitMs` (opt-in API, které TestMaster musí nastavit).
- Neomezený observer.
- Ukrást fokus uživateli, který mezitím kliknul.
- Late wait během Busy park.

### 5. TmOverlayPanel Auto bez scope + `Class` na sheetu

**Aditivní / default-behavior (navrhované; flicker = CHANGELOG, `Class` = aditivní DOM):**

- Auto + žádný Viewport + `LayoutMode=Auto`: **nemountovat** popover ani sheet, dokud
  probe nevrátí první měření. Probe (hidden fixed box, `TmOverlayPanel.razor:22–27`)
  se renderuje dál. Desktop počká jeden frame — přijatelné.
- **`IsSheetChanged` ponechat identické** s `TmOverlayPanel.razor:363–371` a pinem
  `TmOverlayPanelIsSheetChangedTests.AnAutoPanelWithoutAScope_ReportsTheInitialModeFirst_ThenTheProbeResult`
  (`InitialMode=Mobile` → první report `[true]`, i když vizuál ještě není namountovaný).
  První parameter-set hlásí `InitialMode`; probe potom změnu. **Není** breaking
  tohoto callbacku — breaking by bylo „první report až po měření“.
- **Fallback:** 200 ms od prvního Auto+no-scope painu. Když `ViewportProbe` import
  selže (`LazyJsModule.GetAsync()` null v `ViewportProbe.cs:49–52`) **nebo**
  `OnMeasured` nepřijde do 200 ms, resolve jako `InitialMode` (default Desktop)
  a **namountuj** tu prezentaci. Panel nesmí zůstat prázdný (menu bez obsahu).
- **Zatímco je panel unmounted** (čeká na probe / timeout):
  - `OnOpened` se **nevolá** (`_openedFired` / `_openedPending` jen po viditelném mountu);
  - overlay.js `open()` se **nevolá** (`TmOverlayPanel.razor:722–734` — až po
    existujícím panel elementu a `showPopover()`);
  - `TrapFocus` zůstává `_trapActive = false` (activate až po `open()`);
  - po mountu popoveru běží stávající cesta `open()` → `_trapActive`;
  - po mountu sheetu stávající cesta `:742–750` (`OnOpened` bez overlay.js).
- **Host `Class` na sheet content**, ne na drawer root:

  ```razor
  <div @ref="_sheetContentRef"
       class="tm-overlay-panel-sheet__content @Class"
  ```

  Dnes `:74–75` nese jen `tm-overlay-panel-sheet__content`; Drawer `:56` nese
  `Class="tm-overlay-panel-sheet"` **bez** host class. 8a skipped test, který
  assertoval drawer root / `TmDrawer.Class`, se **přepisuje** na
  `.tm-overlay-panel-sheet__content`. Popover beze změny skládá class na root.
- **Tempo popover chrome nesmí na sheet content zůstat.** Dnes host `Class`
  (`tm-dashboard-menu`, `tm-user-menu__panel`, `tm-tag-picker-dropdown`,
  `tm-dropdown-menu`, `tm-multiselect__popup`, `tm-view-manager-panel`, …)
  nese popover surface (border, radius, `box-shadow: var(--tm-shadow-popover)` /
  `var(--tm-shadow-lg)`, min-width, padding) proto, že na popoveru sedí na
  **tomtéž** uzlu jako `:where(.tm-overlay-panel)` reset
  (`_overlay-panel.css:21–37`). 8b class přesune na
  `.tm-overlay-panel-sheet__content` — bez CSS změny by sheet body dostalo
  druhý rámeček + stín uvnitř draweru. 8b **musí** jedno z:

  1. **Scope popover rules** na `.tm-overlay-panel.<class>` (N196 source-order
     reset už žije na `.tm-overlay-panel`; compound selector drží popover a
     sheet content nese jen layout, který sheet potřebuje — flex, overflow,
     gap). Příklad:

     ```css
     .tm-overlay-panel.tm-dashboard-menu { /* border / radius / shadow / min-width */ }
     .tm-overlay-panel-sheet__content.tm-dashboard-menu { /* sheet-only layout, no popover chrome */ }
     ```

  2. **Reset under the content node** — nechat stávající `.tm-dashboard-menu { … }`
     a pod `.tm-overlay-panel-sheet__content.tm-dashboard-menu` (a analogicky
     ostatní classy) vynulovat `border` / `box-shadow` / `border-radius` /
     `min-width` na `none`/`0`/`unset`, ať drawer chrome zůstane jediný.

  Varianta 1 je čistší (popover chrome se na sheet vůbec nenamaluje). Varianta 2
  je menší diff. Obě jsou OK, pokud sheet content **nemá** Tempo popover surface.
- **8b visual / E2E coverage (povinné, ne jen bUnit class assert):** aspoň
  Dashboard (`.tm-dashboard-menu`), Dropdown (`.tm-dropdown-menu`) a UserMenu
  (`.tm-user-menu__panel`) sheet. Existující
  `OverlayMobilePresentationE2ETests.Dropdown_At390_OpensAsBottomSheet_WithTitleAndDone`
  pokrývá Dropdown; 8b doplní Dashboard + UserMenu (nebo rozšíří tutéž třídu)
  a screenshot / vizuální assert, že content **nemá** popover `box-shadow` /
  extra border (drawer panel je jediný surface).
- Default `MobilePresentation=Popover` **beze změny**.

**Sheet-capable konzumenti host `Class`** (po 8b class přistane na content, selektory
hosta musí cílit content / descendant, ne `.tm-drawer`):

| Class | Volající |
|---|---|
| `tm-dashboard-menu` | `TmDashboard.razor:142` |
| `tm-user-menu__panel` | `TmUserMenu.razor:67` |
| `tm-view-manager-panel` | `TmViewManager.razor:24` |
| `tm-column-picker-panel` | `TmColumnPicker.razor:37` |
| `tm-data-table-cards-sheet` | `TmDataTable.razor:286` |
| `tm-data-table-col-menu-panel` | `TmDataTable.razor:482` |
| `tm-multiselect__popup` | `TmMultiSelect.razor:152` |
| `tm-facet-filter__panel` / `tm-facet-filter__sheet` | `TmFacetFilter.razor:92` / `:65` |
| `tm-filter-builder-panel` | `TmFilterBuilder.razor:62` |
| `tm-notification-bell__dropdown` | `TmNotificationBell.razor:43` |
| `tm-dropdown-menu` | `TmDropdown.razor:52` |
| `tm-tag-picker-dropdown` | `TmTagPicker.razor:51` |
| `tm-split-button__dropdown` | `TmSplitButton.razor:59` |
| `tm-mvl-group-dropdown` | `TmMultiViewList.razor:48` |
| `tm-popover__body` | `TmPopover.razor:45` |
| `tm-model-picker__panel` | `TmModelPicker.razor:112` |
| Date/Time pickery, DocumentEditor kebab/floating, PdfAnnotator color, Notion DB/menus, Diagram/Wireframe context sheets | stejný `Class=` kanál |

**Breaking/Migration (Class):** selektor `.tm-drawer.tm-dashboard-menu` (a analogicky
jiné host class na drawer rootu) **přestane matchovat**. Před: class neni nikde na
sheetu (dnešní vada) / po chybné 8a představě na drawer rootu. Po: class na
`.tm-overlay-panel-sheet__content`. Ukázka:

```css
/* před (nefunguje na sheetu; 8a draft omylem cílil drawer) */
.tm-drawer.tm-dashboard-menu { … }

/* po */
.tm-overlay-panel-sheet__content.tm-dashboard-menu { … }
```

**Zamítnuté breaking:**

- Změnit default `MobilePresentation` na `Auto` (rozbije caret menu / inline toolbar).
- Nový `SheetClass` (zbytečný druhý kanál).
- Ponechat first-frame popover a „rychleji měřit“ (TestMaster flicker §16 #4 zůstane).
- Změnit `IsSheetChanged` first-then-probe na „až po měření“ (breaking pin
  `AnAutoPanelWithoutAScope_ReportsTheInitialModeFirst_ThenTheProbeResult`).
- Dát host `Class` na drawer root (8a skipped test to omylem assertoval).

### 6. TmTagPicker trigger ARIA

**Aditivní DOM (navrhované; CHANGELOG, protože atributy na triggeru přibudou):**

- Trigger: `aria-haspopup` = `AllowCreate ? "dialog" : "listbox"` (sladit s Fází 5:
  panel je `Role=dialog` nebo `listbox`), `aria-expanded="@_isOpen"`,
  **`aria-controls` jen když otevřeno** (`_isOpen ? ListboxId : null` — stejný vzor
  jako DataTable col-menu `TmDataTable.razor:461`). Zavřený trigger **nema**
  `aria-controls` (cílový listbox v DOM není).
- **Bez AllowCreate musí `aria-controls` pojmenovat existující uzel.** Dnes
  `ListboxId` (`TmTagPicker.razor:137`) sedí jen na AllowCreate inner
  `.tm-tag-picker-listbox` (`:68–70`). Bez AllowCreate je listbox **samotný**
  `TmOverlayPanel` (`Role="listbox"` `:48`, `TagListAttributes` na panelu
  `:50`) a panel nese vygenerované `Id` (`TmOverlayPanel.razor:162`). 8c proto
  **bez AllowCreate** předá `Id="@ListboxId"` na `TmOverlayPanel` (popover root
  i sheet content wrapper — panel `Id` už na obou přistane, `:76` / `:110`).
  S AllowCreate inner listbox id **drží** a OverlayPanel **nesmí** totéž id
  vzít (dva uzly se stejným id). Skip
  `Trigger_WhenOpen_PointsAriaControlsAtTheListbox` to pinuje.
- **Flag pro Pavla (8c nemění tiše):** APG combobox pattern očekává
  `aria-haspopup="listbox"`. AllowCreate panel je `Role="dialog"` (Fáze 5, axe
  `aria-required-children` — search input nesmí být dítě listboxu), proto návrh
  dává `aria-haspopup="dialog"`. Rozhodnutí nechat / sjednotit na `"listbox"`
  patří Pavlovi v `TM-2.19-UPSTREAM-API`, ne implementaci 8c bez otázky.
- `_searchText` reset **už je hotový**. 8a pin:
  `FindComponent<TmOverlayPanel>().Instance.IsOpenChanged.InvokeAsync(false)`
  a znovuotevření → prázdné hledání (ne jen trigger toggle). Select / create
  řádek panel zavře stejným `SetOpen(false)` a maže search stejně.
- Zamítnuté: mazat search jen na Escape (ne na outside click) — HEAD maže obojí
  přes `SetOpen(false)`, což je správně.
- Zamítnuté: `aria-controls` vždy na stabilní id (zavřený trigger by odkazoval
  na neexistující uzel).

### 7. `--tm-chart-series-*` 3:1

**Navrhovaná light paleta** (dark 400-tóny beze změny). 600-step u 3/4/7/8.
Ink na výplni je `--tm-chart-funnel-label-inside-on-light` **`#000000`**
(`tokens.css:614`), ne `#111827`. 600-step vs černá drží ≥ 4,5:1; 700-step vs
černá padá na 3,83–4,21.

| Slot | Dnes (light vs `#ffffff`) | Návrh | vs `#ffffff` | vs ink `#000000` |
|---|---|---|---|---|
| 1 | `#3b82f6` 3,68 | beze změny | 3,68 | (stávající) |
| 2 | `#ef4444` 3,76 | beze změny | 3,76 | |
| 3 | `#10b981` **2,54** | `#059669` (emerald-600) | **3,77** | **5,57** |
| 4 | `#f59e0b` **2,15** | `#d97706` (amber-600) | **3,19** | **6,59** |
| 5 | `#8b5cf6` 4,23 | beze změny | 4,23 | |
| 6 | `#ec4899` 3,53 | beze změny | 3,53 | |
| 7 | `#06b6d4` **2,43** | `#0891b2` (cyan-600) | **3,68** | **5,70** |
| 8 | `#84cc16` **1,98** | `#65a30d` (lime-600) | **3,09** | **6,80** |

700-step vs `#000000` (zamítnuto — pod 4,5:1 na inku): emerald-700 `#047857` **3,83**;
amber-700 `#b45309` **4,18**; cyan-700 `#0e7490` **3,92**; lime-700 `#4d7c0f` **4,21**.

**Touch pointy 8d** (stejné hex musí zůstat v sync):

- `tokens.css:562–569` light fills
- `tokens.css:570–573` komentář u paired ink (dnes tvrdí lightest `#84cc16`
  10,6:1 a `#8b5cf6` 4,95:1 na černé — 8d přepíše, až 3/4/7/8 ztmavnou)
- `tokens.css:574–581` paired ink (zůstává `#000000` alias)
- `tokens-dark.css:606–613` light-island reset (nested light v dark regionu)
- `tempo-blazor.bundled.css` **oba light bloky** — `:root` (ř. 1) i
  `[data-theme="light"]` (ř. 8); dark blok ř. 7 se **nemění**. Bundle je
  tracked source, ne build artefact.
- `src/Tempo.Blazor.DocumentEditor/wwwroot/css/components/_document-editor-comments.css:139–146`
  participant barvy aliasují series 1–8

Hue pořadí (modrá, červená, zelená, jantar, fialová, růžová, cyan, limetka) zůstává.

**Měřené ΔE, ne CVD claim.** Machado 2009 simulace (sRGB → LMS → simulated LMS →
sRGB, CIE76 ΔE). Deuteranopie sloty 1/5 ΔE ≈ **3,8**; protanopie nejbližší
pár **6/7 ≈ 9,4** (4/8 ≈ **9,7**). (Vlastní běh stejné matice v 8a dal 1/5 ≈ 3,58
a 6/7 ≈ 22,6 — rozdíl je volba CVD matice; inventura bere **review čísla** a
tvrdí jen naměřené ΔE, ne „CVD-safe paleta“.)

Dark: žádná změna (už ≥ 5,29:1 na `#1e293b`).

CHANGELOG Breaking/Migration: vizuální změna light 3/4/7/8; host vrátí staré hex
overridem tokenů. `LightSeriesValues_KeepTheLegacySeriesFills` se v 8d přepíše.

**Zamítnuté:** sjednotit light na 700-step (rozbije 4,5:1 ink `#000000` na výplni);
měnit dark; prohlašovat paletu za CVD-safe.

## Už opravené Fázemi 1–8 (mimo 8b–8d, jen kontext)

Tyto TestMaster / BeautyFans položky **nejsou** otevřený dluh 8a. Neměnit v 8b–8d:

- Overlay `Busy` + `aria-busy` (Fáze 2) na TmDialog/TmModal/TmDrawer.
- Tab trap document capture (Fáze 3) — `tm-focus-trap.tab-document-capture.test.mjs`.
- TmTagPicker AllowCreate combobox mimo listbox (Fáze 5).
- Mention search stale guard, CellTemplate keys, kanban long-press, TmAttachmentManager
  #7–#12, empty `.tm-comment-actions`, cs quotes `*_CreateNew` (2.18.0, mimo tento plán).

## Guardy

- Nový node test `tm-focus-trap.initial-focus-late-target.test.mjs` →
  `ProvenanceComparisonTests.TheDenominatorIsTheWholeWwwroot` `PackExcludedFiles`
  49 → **50**.
- bUnit na `cs_CZ.UTF-8` (stávající `LocalizationTestBase`).
- Žádný commit/stash v této fázi.
- Decision `TM-2.19-UPSTREAM-API` **nezapisovat** (`upsert_decision`); remaining
  task eviduje odklad do Pavlova souhlasu.
