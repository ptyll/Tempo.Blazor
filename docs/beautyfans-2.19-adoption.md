# BeautyFans 2.17.0 → 2.19.0 — seznam shimů k odstranění

> Spotřebitelská poznámka k **Tempo.Blazor 2.19.0** (plán `48c82ec9`, Fáze 10).
> Agent Tempo **needituje** repo BeautyFans (`/home/pavel/AI_DATA/BeautyFans`).
> Inventura: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md).
> Schválené API: decision `BF-2.19-UPSTREAM-API` (Approved 2026-12-13). Kde se pozdější
> text fáze liší od decision, platí decision.
> Analog 2.17: [beautyfans-2.17-adoption.md](beautyfans-2.17-adoption.md).

BeautyFans dnes spotřebovává nupkg **2.17.0**. Upgrade na **2.19.0** skáče přes 2.18.0 —
§0 jsou migrační poznámky **2.18.0**, které BF ještě neaplikoval. Po 2.19.0 lze smazat
overlay shimy z tabulky §1. Některé shimy **zůstanou** — §3.

---

## 0. Migrační poznámky 2.18.0 (BF je na 2.17.0)

Tyto změny už jsou ve vydaném 2.18.0. BeautyFans je musí vzít při skoku 2.17 → 2.19.

### 0.1 `CellTemplate` obalen `span.tm-cell-template`

- **Before:** host `CellTemplate` root byl přímé dítě `td`.
- **After:** výstup je v `span.tm-cell-template` (`display: contents`), který zastaví
  keydown/keyup, aby Space/Enter na host checkboxu/buttonu neaktivovaly řádek.
- Selektory `td > …` přepište na `td > .tm-cell-template > …` nebo descendant.

```html
<!-- Before -->
<td><!-- host CellTemplate root --></td>

<!-- After -->
<td><span class="tm-cell-template"><!-- host CellTemplate root --></span></td>
```

### 0.2 Lokalizované texty upload chyb (`OnError`)

`TmAttachmentManager` už do řádku **nepíše** `ex.Message`. Řádek nese
`TmAttachmentManager_UploadFailed`; výjimka jde do `OnError`. Host, který četl
text řádku, musí použít `OnError`.

```razor
<TmAttachmentManager OnError="OnAttachmentError" />
```

### 0.3 České „Vytvořit „{0}““ (host override)

`TmFilterableDropdown_CreateNew`, `TmTagPicker_CreateNew`, `TmEntityPicker_CreateNew`,
`TmMultiColumnComboBox_CreateNew` (cs) čtou `Vytvořit „{0}“` (typografické uvozovky).
Host override se stejným textem **smažte**.

### 0.4 `TmDataTable` `Page` / `ReloadAsync`

Aditivní řízené stránkování: `Page` / `PageChanged` (`@bind-Page`), veřejné
`GoToPageAsync`, `ReloadAsync()` (stejná stránka, na rozdíl od `ResetPageAsync()`
na stranu 1). `Page` pod 1 hází `ArgumentOutOfRangeException`. `null` = pager jako
v 2.17. Po host-side delete/importu volejte `ReloadAsync()`.

```razor
<TmDataTable TItem="Employee" @bind-Page="_page" DataProvider="_provider">
    …
</TmDataTable>
```

Další 2.18 (BF nemá shimy, ale selektory/CSS můžou narazit): `data-attachment-id` +
pojmenované Download/Delete; prázdný `.tm-comment-actions` se nerenderuje;
`data-tm-no-touch-drag` na ovládacím prvku v Kanban kartě.

---

## 1. Co smazat po upgrade (Tempo 2.19 nahrazuje)

Každý řádek: **shim (BeautyFans soubor:řádek)** → **náhrada v 2.19** → **ověření**.

| Shim (BeautyFans) | Náhrada 2.19 | Ověřovací test |
|---|---|---|
| `dom.js` `installDialogTabWrap` (`:486–511`); install `App.razor:20–28` | Tab trap na `document` capture (`tm-focus-trap.js`) | Tab s fokusem na `body` / mimo scope se obalí do panelu. Node `tm-focus-trap.tab-document-capture.test.mjs` |
| `dom.js` `installDialogEscape` větev `aria-busy` (`:533–548`) | `Busy` na TmDialog / TmModal / TmDrawer (F2). Escape claim v JS na kořeni pasti, nikdy `invokeMethodAsync` | Escape / overlay / × / swipe no-op při `Busy`; `aria-busy="true"` na `.tm-focus-scope`. bUnit `TmDialogBusyTests` / `TmModalBusyTests` / `TmDrawerBusyTests` |
| `StudioDialog.razor` busy logika (`:62` `Busy`; `:19` `CloseOnEscape="@(!Busy && CloseOnEscape)"`; `:42` host × `Disabled="@Busy"`; `:120` `["aria-busy"]=Busy`; `:18` `ShowCloseButton="false"`) | `<TmDialog Busy="_saving" />` / `<TmModal Busy="_saving" />`. StudioDialog **zůstává tenký layout wrapper** (`.sad` chrome), ne busy lock | vestavěné × disabled; default footer Cancel disabled / OK loading; `DialogAttributes["aria-busy"]` dropnut s warningem |
| `StudioDialog` drawery na `TmModal` (`.sad--drawer`, `:6–10`, `:76`) | `TmDrawer` + `RestoreFocus="false"` (F3 parita) | zavření draweru s `RestoreFocus=false` nad modal vrstvou předá fokus zbylému trapu; host umístí fokus v `OnFocusRestored` |
| `refocusUntilSettled` `dom.js:263` (~2 s); volající Creators/Index `:362`, IdentityKillSwitchPanel `:255`, Payments.razor.cs `:936/:954`, CreatorHeader komentář `:190` | `RestoreFocusTargetId` je HTML **IDREFS** (F3). Bounded late window ~2 rAF / 100 ms — **ne** 2 s | `RestoreFocusTargetId="primary fallback"`; první živé id vyhraje. Caveat: extrémně pozdní řádek (>100 ms) helper může zůstat (§3) |
| `StudioDialog` `ReturnFocusId` split (`:105–113`, `:172–173`) — první id do Tempa, zbytek helper | celý seznam do `RestoreFocusTargetId` | jedno volání, žádný split v hostu |
| `tempo.ts` `tempoDialog()` | `page.getByRole('dialog')` (first-render ARIA, F2). Role je na prvním paintu / SSR, ne až po promote | E2E čeká `getByRole('dialog')` hned po `Show=true`; `toBeVisible()` pořád platí |
| Selektory TmTagPicker s `AllowCreate` (F5) | combobox **mimo** inner listbox; panel `role=dialog`; create row `role=option` last | viz §2.3; overlay-matrix TagPicker **bez** AllowCreate se nemění |

```razor
<!-- Before — StudioDialog busy lock -->
<TmModal Show="@Show"
         CloseOnEscape="@(!Busy && CloseOnEscape)"
         ShowCloseButton="false"
         DialogAttributes="@(new Dictionary<string, object> { ["aria-busy"] = Busy })">
    <button type="button" disabled="@Busy" @onclick="Close">×</button>
</TmModal>

<!-- After — Busy owns the lock; StudioDialog stays a layout wrapper -->
<TmModal Show="@Show" Busy="@Busy" OnClose="HandleClose">
    …
</TmModal>
```

```razor
<!-- Before — drawer hosted as TmModal + .sad--drawer -->
<TmModal Class="sad--drawer" RestoreFocus="false" … />

<!-- After -->
<TmDrawer IsOpen="@IsOpen" RestoreFocus="false"
          RestoreFocusTargetId="row-7 fallback"
          OnFocusRestored="PlaceFocus" />
```

```razor
<!-- Before — one id into Tempo, rest via refocusUntilSettled -->
<TmDialog RestoreFocusTargetId="@ids[0]" />
<!-- JS: refocusUntilSettled(ids) ~2 s -->

<!-- After — IDREFS, bounded ~100 ms -->
<TmDialog RestoreFocusTargetId="primary fallback" />
```

```ts
// Before
await tempoDialog(page);

// After — first paint already has role=dialog (or alertdialog)
await page.getByRole('dialog').waitFor();
```

```html
<!-- Before — AllowCreate: search inside listbox, create row without role=option -->
<div class="tm-tag-picker-dropdown" role="listbox" aria-multiselectable="true">
  <input class="tm-tag-picker-search" />
  <div class="tm-tag-create-option">Create “New”</div>
</div>

<!-- After — AllowCreate -->
<div class="tm-tag-picker-dropdown" role="dialog" aria-label="Available tags">
  <input class="tm-tag-picker-search" role="combobox" aria-controls="tm-tagpicker-1-listbox" />
  <div class="tm-tag-picker-listbox" role="listbox" id="tm-tagpicker-1-listbox"
       aria-label="Matching tags" aria-multiselectable="true">
    <div class="tm-tag-option" role="option" id="tm-tagpicker-1-opt-0">Bug</div>
    <div class="tm-tag-create-option" role="option" id="tm-tagpicker-1-opt-create">Create “New”</div>
  </div>
</div>
```

N3–N8 a 2.17 overlay ARIA / `OnFocusRestored` / chip hit / avatar error / IconNames
byly hotové už ve **2.17.0** — znovu neotevírat (viz [beautyfans-2.17-adoption.md](beautyfans-2.17-adoption.md) §1).

---

## 2. Breaking / Migration (dopad na BeautyFans)

Z [CHANGELOG.md](../CHANGELOG.md) `## 2.19.0`, jen to, co BF reálně potká.
Ukázky před/po jsou v CHANGELOG; tady je hostitelský dopad.

1. **ARIA v prvním renderu.** Otevřený overlay nese `role=dialog` (nebo `alertdialog`)
   už na prvním paintu / SSR, dřív než trap promote. `getByRole('dialog')` funguje
   hned. Selektory nebo axe, které předpokládaly žádnou roli do `ScopeActive`,
   přepište. Holý `TmFocusScope Active=false` **roli nedostane**.
2. **`aria-busy` v `DialogAttributes` přepsán `Busy`.** `DialogAttributes["aria-busy"]`
   je reserved (drop + warning na TmDialog/TmModal). TmDrawer last-write bez warningu.
   `Busy=false` atribut **vynechá** (nikdy `"false"`). Inner `role=status aria-busy`
   nesmí polykat Escape — trap čte jen kořen pasti.
3. **TmTagPicker DOM s `AllowCreate`.** Panel je `role=dialog`; search je combobox
   mimo inner listbox; create row je `role=option`. Bez `AllowCreate` panel zůstává
   `role=listbox`. Trigger nese `aria-haspopup` / `aria-expanded` / `aria-controls`
   (jen když je otevřený).
4. **Danger solid dark.** `[data-theme="dark"] .tm-btn-danger` inverse ink. BF
   `theme.css` studio override (`#b42318` + white) je **host theme**, ne Tempo dluh —
   nechat, pokud je to záměr značky.
5. **Disabled opacity.** Core disabled pravidla čtou `--tm-opacity-disabled` (0.5).
   Fokusovatelný `aria-disabled` stmívá **obsah** (`> *`), ne box (obrys zůstane).
6. **TmSelect zkrácení.** `.tm-select` `overflow: hidden; text-overflow: ellipsis;
   white-space: nowrap`. Native `title` = selected label (Options API); ChildContent
   only title vynechá. Host `SelectAttributes["title"]` vyhraje.
7. **`RestoreFocusTargetId` IDREFS.** Id s mezerou (`"row 7"`) je teď seznam `row` +
   `7`. Použijte `row-7` nebo explicitní seznam.
8. **Chart series 3/4/7/8** light 600-step (3:1 na white). Host, který scrapoval
   500-step hex, musí přijmout nové nebo overridnout `:root, [data-theme="light"]`.
9. **Default saved view cannot be deleted.** `TmViewManager` schová Delete na
   výchozím pohledu. Nejdřív nastavte jiný jako default.
10. **Idle Notion / PDF / ribbon / Kanban DOM** a **overlay sheet `Class`** — sheet
    `Class` žije na `.tm-overlay-panel-sheet__content`, ne na drawer root. Viz
    CHANGELOG.

Aditivní (byte-identical při defaultu): `Busy=false`, `ShowChanged` (dismissal
`false` před `OnClose` / `OnResult(false)`; Tempo `Show` nikdy nepřiřazuje),
`TmDrawer.RestoreFocus=true`, `TmDataTable.ItemKey=null`,
`TmInputOptions.ImmediateByDefault`.

---

## 3. Co musí zůstat (BeautyFans-side / neneseno v 2.19)

| Shim | Proč zůstává |
|---|---|
| `ownedPopovers` / `dialogContains` (`dom.js:515` / `:339`) | Tempo nested overlay **zůstává descendant** modal tree (`promote()` jen `showPopover()`). Helper je pro **reparentovaný** popup. Bez RED, kde Tempo panel opustí strom, žádné `data-tm-owner`. Fixture + testy ve 2.19, žádné API. |
| `StudioDialog` jako **layout** wrapper (`.sad` chrome, layered/drawer class) | Busy / RestoreFocus / IDREFS / first-render ARIA jsou v Tempu. Shell může zůstat tenký kvůli BF CSS / top-layer. |
| `refocusUntilSettled` pro cíle **po** ~100 ms | Tempo late window je bounded (~2 rAF / 100 ms). Řádek, který se objeví později, Tempo znovu nevyřeší. |
| SubscribeModal overlay click nezavírá | Tempo demo overlay click **zelený**. Příčina: BeautyFans CSS / top-layer hit-test. |
| `installDialogMoveTracking` | Host tracking vlastního shellu (`.sad`), ne Tempo API. |
| `theme.css` always-44 `.tm-dropdown-item` | Tempo default `auto`. Always-44 = host preference. |
| `theme.css` Danger solid dark override | Host brand (`#b42318` + white); Tempo dark už je AA inverse. |
| Create-modaly native `<fieldset>` / `<select>` / `<input type=date>` | Host volba. |
| `tempoDialog()` helper jako convenience | Po F2 může tenčit na `getByRole('dialog')`; není produktový shim. |
| TG-027 `TmDomDesigner` | **Mimo 2.19** (backlog B, schváleno 2026-12-13). Nejbližší plátno je Wireframe. |

---

## 4. Checklist Ownera BeautyFans (mimo tento plán)

1. Bump `Directory.Packages.props` `Tempo.Blazor*` **2.17.0 → 2.19.0** (až bude nupkg
   na nuget.org — tag/publish dělá moderator Tempa, ne tento agent).
2. Aplikovat §0 (2.18 selektory / `OnError` / cs quotes / `ReloadAsync`).
3. Smazat řádky z tabulky §1; nechat §3.
4. Aktualizovat `docs/plan7/tempo-handoff.md` a `DEC-TEMPO-2.17.0` → `DEC-TEMPO-2.19.0`.
5. BF plán 18 má na upgrade poslední fázi s gate `after-external-pipeline`.

---

## 5. Odkazy

- Inventura: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md)
- Overlay kontrakt: [overlays.md](overlays.md), [focus-scope-migration.md](focus-scope-migration.md)
- CHANGELOG 2.19.0: [CHANGELOG.md](../CHANGELOG.md)
- Analog 2.17: [beautyfans-2.17-adoption.md](beautyfans-2.17-adoption.md)
- Patch 2.19.1 (trap-root Tab + HeaderContent scroll region): [beautyfans-2.19.1-adoption.md](beautyfans-2.19.1-adoption.md)
- Patch 2.19.2 (pre-activation restore): [beautyfans-2.19.2-adoption.md](beautyfans-2.19.2-adoption.md)
