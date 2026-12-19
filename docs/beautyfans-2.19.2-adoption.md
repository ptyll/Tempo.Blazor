# BeautyFans 2.19.1 → 2.19.2 — seznam shimů k odstranění

> Spotřebitelská poznámka k **Tempo.Blazor 2.19.2** (plán `4a211c3f`, Fáze 3).
> Agent Tempo **needituje** repo BeautyFans (`/home/pavel/AI_DATA/BeautyFans`).
> Inventura: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md)
> (sekce `BF-2.19.2-UPSTREAM-API`).
> Schválené API: decision `BF-2.19.2-UPSTREAM-API` (Approved, tvary 1c / 2 / 3a / 4a / 5a / 6).
> Kde se pozdější text fáze liší od decision (`OnFocusRestored` u nikdy
> neaktivovaného scope), platí decision.
> Analog 2.19.1: [beautyfans-2.19.1-adoption.md](beautyfans-2.19.1-adoption.md).

BeautyFans dnes spotřebovává nupkg **2.19.1**. Upgrade na **2.19.2** je patch
(**žádné nové veřejné C# API**). Po bumpu lze smazat overlay shimy z tabulky §1.
`SubscribeModal` s `RestoreFocus=false` **zůstane** s vlastní obnovou — §2.

**Decision 5a (závazné):** Tempo **nevyvolá** `OnDeactivated` / `OnFocusRestored`,
když trap nikdy nebyl aktivní. Restore v promote okně je tichý. 5b (zvednout
callback) je zamítnuté. Host, který čekal na `OnFocusRestored` jako jediný
signál obnovy, na pre-activation close **nedostane** callback — proto
`RestoreFocus=false` hosté nesmí smazat celý `focusIfFocusLost`.

---

## 1. Co smazat po upgrade (Tempo 2.19.2 nahrazuje)

Každý řádek: **shim (BeautyFans)** → **náhrada v 2.19.2** → **ověření**.

| Shim (BeautyFans) | Náhrada 2.19.2 | Ověřovací test |
|---|---|---|
| `dom.js` `focusIfFocusLost(id, preventScroll = false)` volaný z `TipModal.razor.cs` (`pendingCloseFocusId`, `closeFocusHandled`, `OnAfterRenderAsync` close větev) | `tm-focus-trap.js` `deactivate(id, element, restoreTarget)` na pre-activation cestě (`FOCUS-TRAP-PREACTIVATION-RESTORE`). `RestoreFocus` default `true` + `RestoreFocusTargetId` snapshot stačí. | Node `tm-focus-trap.preactivation-restore.test.mjs`. Tempo E2E `ModalPreactivationRestoreServerE2ETests.EscapeDuringPromote_RestoresFocusToOpener_1440` (+ CloseButton / Overlay / Programmatic). BF `TipModalTests` pre-activation close **bez** `focusIfFocusLost`; `UC-FAN-007.spec.ts:231` Server `--repeat-each=10 --retries=0` |
| totéž v `UnlockModal.razor` | totéž, dokud `RestoreFocus` zůstane `true` (host `RestoreFocus=false` veto z Feed/CreatorProfile jde do §2) | `UnlockModalTests` pre-activation close bez `focusIfFocusLost` |
| `pendingCloseFocusId` / `closeFocusHandled` v `TipModal` / `UnlockModal` (když `restoreFocusOnClose`) | smazat snapshot i jednorázový guard; Tempo restoruje opener / `RestoreFocusTargetId` | bUnit `GatedVoidJsHandler("promote")` i `"deactivate"`: **žádné** `focusIfFocusLost`; aktivovaný close dál nativně |
| `WebArchitectureTests.DomJsFocusIfFocusLostIsWhitelistedNonGenericCloseHelper` | **obrátit** na „export neexistuje“, **až** zmizí i volání v `SubscribeModal` (§2). Do té doby whitelist **nechat** nebo zúžit na jediného volajícího | po smazání exportu: `DomJsFocusIfFocusLostIsRemovedOnceTempoFixesPreactivationRestore` (nový deletion gate, analog `TrapRootFocusGuardIsRemovedOnceTempoFixesTrapRootTabWrap`) |

```razor
<!-- Before — Tempo 2.19.1 pre-activation close nechal fokus na <body>.
     Host snapshot + focusIfFocusLost. -->
<TmModal Show="@Show" RestoreFocusTargetId="@capturedReturnFocusId" OnClose="CloseAsync">
    …
</TmModal>
@code {
    private string? pendingCloseFocusId;
    private bool closeFocusHandled;
    // OnClose: pendingCloseFocusId = capturedReturnFocusId
    // OnAfterRenderAsync (!Show): focusIfFocusLost(pendingCloseFocusId)
}

<!-- After — nativní restore. RestoreFocus zůstává true. -->
<TmModal Show="@Show" RestoreFocusTargetId="@capturedReturnFocusId" OnClose="CloseAsync">
    …
</TmModal>
```

```js
// Before — dom.js (DEC-TEMPO-2.19.1 review R2 výjimka)
export function focusIfFocusLost(id, preventScroll = false) { /* … */ }

// After — smazat export, jakmile §2 SubscribeModal přestane volat.
// Tempo isFocusLost: null / body / documentElement / disconnected / inside root.
```

`MessageUnlockModal` tento shim **nemá** (2.19.1 trap-root wrap stačil) — nic nemazat.

---

## 2. `SubscribeModal` — `RestoreFocus=false` (vlastní obnova zůstane)

`SubscribeModal.razor` drží `RestoreFocus="false"` + `RestoreFocusTargetId="@ReturnFocusId"`
a v zavřeném `OnAfterRenderAsync` jednou volá `focusIfFocusLost(snapshot, preventScroll: true)`.
To je **host-owned restore** pro Unlock→Subscribe handoff i pro preventScroll, ne jen
obchvat pre-activation díry.

**5a:** `OnFocusRestored` se na pre-activation close **nezvedne**. Přesun obnovy
do `OnFocusRestored` pokryje jen aktivovaný trap. Pre-activation close s
`RestoreFocus=false` by bez host helperu znovu nechal fokus na `<body>`
(layered hand-off jen když zbývá jiný modal trap).

| Varianta | Kdy | `focusIfFocusLost` |
|---|---|---|
| **(doporučeno)** nechat `RestoreFocus=false` a host restore | handoff / `preventScroll` / `CreatorProfilePageTests.UnlockToSubscribeHandoffKeepsPostReturnFocusWithoutCompetingRefocus` musí zůstat | **ponechat** (nebo ekvivalent `focusById` jen při ztrátě). Export v `dom.js` proto **zatím nesmazat celý** |
| přepnout na `RestoreFocus=true` | pokud host už nepotřebuje veto ani preventScroll | pak smazat snapshot i export, až nebude žádný volající |

Dokud platí první řádek, `WebArchitectureTests.DomJsFocusIfFocusLostIsWhitelistedNonGenericCloseHelper`
**neotáčet** na „export neexistuje“ — jen zúžit whitelist na `SubscribeModal`.

`UnlockModal` / `TipModal` s host `RestoreFocus=false` (Feed/CreatorProfile focusing
`post-{id}-title`) jdou stejnou větví: Tempo opener restore je vetovaný, host
snapshot musí zůstat.

---

## 3. Co musí zůstat / aktualizovat na straně BeautyFans

| Položka | Proč |
|---|---|
| `ownedPopovers` / `dialogContains` | Tempo nested overlay **zůstává descendant** (beze změny 2.19.2). |
| `SubscribeModal` `RestoreFocus=false` + closed-render restore | §2; 5a callback tichý. |
| `DEC-TEMPO-2.19.1` sekce „Known upstream defects (2.19.1)“ | Po upgrade **nahradit** rozhodnutím `DEC-TEMPO-2.19.2` (Tempo agent BF **nepíše**). Defect pre-activation restore je v 2.19.2 uzavřený. |
| `docs/plan7/tempo-handoff.md` sekce „Známý upstream defekt v 2.19.1“ | Přesunout do „opraveno v Tempo 2.19.2“ + odkaz na tuhle poznámku. |
| `WebArchitectureTests.TrapRootFocusGuardIsRemovedOnceTempoFixesTrapRootTabWrap` | Gate 2.19.1 — pořád platí. |

§3 z [beautyfans-2.19.1-adoption.md](beautyfans-2.19.1-adoption.md) (scroll-region
`aria-labelledby`, Busy 2c) **platí dál**.

---

## 4. Checklist Ownera BeautyFans (mimo tento plán)

1. Po vydání nupkgu 2.19.2 (fáze 5 Tempa, tag `v2.19.2`) bump
   `Directory.Packages.props` `Tempo.Blazor*` **2.19.1 → 2.19.2**.
2. Smazat řádky z tabulky §1 (`focusIfFocusLost` v `TipModal` / `UnlockModal`
   při `RestoreFocus=true`, `pendingCloseFocusId` / `closeFocusHandled` tamtéž).
3. Ověřit §2: `SubscribeModal` dál host-owned restore, nebo přepnout na
   `RestoreFocus=true` a teprve pak smazat export.
4. Upravit bUnit `GatedVoidJsHandler("promote"/"deactivate")` v
   `TipModalTests` / `UnlockModalTests` / `SubscribeModalTests` a
   `CreatorProfilePageTests.UnlockToSubscribeHandoffKeepsPostReturnFocusWithoutCompetingRefocus`
   (žádné konkurenční refocus).
5. Napsat `DEC-TEMPO-2.19.2` (supersede Known-upstream v `DEC-TEMPO-2.19.1`) a
   aktualizovat `docs/plan7/tempo-handoff.md`.
6. BF E2E: `UC-FAN-007.spec.ts:231` Server `--repeat-each=10 --retries=0`
   (pre-activation close vrací fokus na opener, ne na `<body>`).
7. Předání z Tempa jde `backlog_create` v aplikaci BeautyFans
   (`d65f02f1-5938-4e54-becd-deb3ec305f29`) až ve **fázi 5** (po nuget.org).

---

## 5. Odkazy

- Inventura 2.19.2: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md)
  (`BF-2.19.2-UPSTREAM-API`)
- Overlay kontrakt: [overlays.md](overlays.md), [focus-scope-migration.md](focus-scope-migration.md)
- CHANGELOG 2.19.2: [CHANGELOG.md](../CHANGELOG.md)
- Tempo commity: `27939918` (repro + decision), `a1d922e2` (implementace)
- Analog 2.19.1: [beautyfans-2.19.1-adoption.md](beautyfans-2.19.1-adoption.md)
- Decisions: `FOCUS-TRAP-PREACTIVATION-RESTORE`, `BF-2.19.2-UPSTREAM-API` (5a tiché callbacky),
  `OVERLAY-BUSY-CONTRACT` (2c beze změny — un-busy dál nerestoruje)
- Tempo commity: `27939918` (F1 repro), `a1d922e2` (F2 restore)
