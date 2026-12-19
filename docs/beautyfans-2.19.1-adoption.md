# BeautyFans 2.19.0 → 2.19.1 — seznam shimů k odstranění

> Spotřebitelská poznámka k **Tempo.Blazor 2.19.1** (plán `3d804d82`, Fáze 4).
> Agent Tempo **needituje** repo BeautyFans (`/home/pavel/AI_DATA/BeautyFans`).
> Inventura: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md)
> (sekce `BF-2.19.1-UPSTREAM-API`).
> Schválené API: decision `BF-2.19.1-UPSTREAM-API` (Approved). Kde se pozdější
> text fáze liší od decision (Busy `true→false` restore, nové public API),
> platí decision.
> Analog 2.19.0: [beautyfans-2.19-adoption.md](beautyfans-2.19-adoption.md).

BeautyFans dnes spotřebovává nupkg **2.19.0**. Upgrade na **2.19.1** je patch
(**žádné nové veřejné ani JS-modul API**). Po bumpu lze smazat overlay shimy
z tabulky §1. Některé shimy **zůstanou** — §3.

**Decision 2c (závazné):** Tempo **nevrací** fokus po `Busy` `true→false`.
`parkBusyFocus` dál parkuje na kořeni pasti; un-busy ho tam nechá. Chromium
únik Shift+Tab z kořene řeší trap-root wrap (1), ne `releaseBusyFocus`.
Host, který na un-busy sám přesouval fokus (`TrapRootFocusGuard` →
`focusEnabledControlIfOnTrapRoot` + `PreferredId`), ten přesun **nepotřebuje**
pro únik Tab — může ho smazat. Pokud by host chtěl PreferredId restore jako
vlastní UX, nesmí zůstat pod názvem `TrapRootFocusGuard` /
`focusEnabledControlIfOnTrapRoot` (architektonický test
`TrapRootFocusGuardIsRemovedOnceTempoFixesTrapRootTabWrap` selže, jakmile
`Directory.Packages.props` pinne Tempo `> 2.19.0` a soubor ještě existuje).

---

## 1. Co smazat po upgrade (Tempo 2.19.1 nahrazuje)

Každý řádek: **shim (BeautyFans)** → **náhrada v 2.19.1** → **ověření**.

| Shim (BeautyFans) | Náhrada 2.19.1 | Ověřovací test |
|---|---|---|
| `Components/Shared/TrapRootFocusGuard.razor` (`Busy`, `Open`, `PreferredId`; skrytý `<span>` anchor) | `tm-focus-trap.js` `tabHandler`: `active === element` → `claimTab` + first/last (`FOCUS-TRAP-ROOT-TAB-WRAP`). Un-busy **neobnovuje** fokus (`OVERLAY-BUSY-CONTRACT` 2c). | Node `tm-focus-trap.trap-root-tab.test.mjs`. E2E Tempo `DialogBusyE2ETests.UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab`. BF E2E `UC-SUB-006`, `UC-PAY-009`, `UC-FAN-007`, `E2E-UC-MCP-006-TrapRootGuard`, `UC-PLT-006-tempo-219`: po Busy→idle Tab/Shift+Tab zůstane v overlayi, ne na `<body>` |
| Použití guardu v `StudioDialog` (modal + drawer) | Smazat `<TrapRootFocusGuard … />`. `StudioDialog` zůstává tenký layout wrapper | `StudioDialog` bUnit bez JS `focusEnabledControlIfOnTrapRoot` |
| `TipModal`, `UnlockModal`, `MessageUnlockModal`, `SubscribeModal` | totéž | `TipModalTests` / `UnlockModalTests` / host Busy→idle: **žádné** `focusEnabledControlIfOnTrapRoot`; Tab z kořene pasti obalí nativně |
| `ApiKeys`, `Creators/Index`, `OnboardingChecklist` | totéž | Shift+Tab po Busy→idle uvnitř dialogu |
| `Fan/Account/CustomRequests` (3), `Fan/Account/Subscriptions`, `CustomRequestForm` | totéž | `UC-FAN-007` / pay+revision+rate dialogy |
| `FanvueDm` (2) + `FanvueDmAddFanDialog` | totéž | dismiss / opt-out / add-fan |
| `IdentityKillSwitchPanel` | totéž | kill-switch confirm |
| `CustomRequestSpecPanel` (2), `CustomRequestDetailDrawer` (3) | totéž | spec edit / changes / accept / decline / deliver |
| `ReviewDrawer`, `WeekPlan` (editor + reject/changes/re-request + bulk), `Curation` (confirm + compare), `Creators/Media` (bulk delete + rescore) | totéž | drawer/modal Busy hosty bez guardu |
| `dom.js` `focusEnabledControlIfOnTrapRoot` | smazat export. Tempo wrapuje Tab z kořene; scroller `[data-tm-scroll-region]` už může být pojmenovaný region (§2) — skip v helperu odpadá s helperem | `WebArchitectureTests.FocusEnabledControlIfOnTrapRootHasSingleCaller` **smazat** (žádný volající). `FocusEnabledControlIfOnTrapRootSkipsScrollRegion` **smazat** |
| `WebArchitectureTests.TrapRootFocusGuardPreferredIdsResolveToComponentIds` | smazat (žádný `PreferredId`) | — |
| `TrapRootFocusGuardTests` / `TrapRootFocusGuardHostTests` a host testy, které **assertují** volání `focusEnabledControlIfOnTrapRoot` | smazat nebo přepsat na „guard soubor neexistuje / modul neexportuje“ | `TrapRootFocusGuardIsRemovedOnceTempoFixesTrapRootTabWrap` **nechat** — po bumpu `> 2.19.0` musí soubor i export zmizet, jinak suite spadne |

```razor
<!-- Before — host un-busy restore (Tempo 2.19.0 Chromium Shift+Tab leak) -->
<TmDialog Show="@Show" Busy="@Busy">
    <TrapRootFocusGuard Busy="@Busy" Open="@Show" PreferredId="@InitialFocusId" />
    …
</TmDialog>

<!-- After — native trap-root wrap. Busy true→false leaves focus on
     .tm-focus-scope; Tab / Shift+Tab stay inside. No PreferredId restore. -->
<TmDialog Show="@Show" Busy="@Busy">
    …
</TmDialog>
```

```js
// Before — dom.js
export function focusEnabledControlIfOnTrapRoot(anchor, preferredId) { /* … */ }

// After — delete the export. Tempo tabHandler:
//   if (active === element) { claimTab(e); (e.shiftKey ? last : first).focus(); return; }
```

`PaymentExportDialog`, `FansExportDialog`, `StudioRefundDialog`, `PaymentBlockDialogs`,
`ReconciliationIssueDrawer`, `Fans/Detail`, `Studio/Subscriptions` guard **dědily** ze
`StudioDialog` — po smazání v `StudioDialog` zmizí i tam.

---

## 2. Custom-header drawery — pojmenovat přetékající body (bez `AriaLabel`)

2.19.0 `TmDrawer` s `HeaderContent` nechal přetékající `.tm-drawer__body` jako tab stop
**bez** `role` / názvu. 2.19.1 (`DRAWER-SCROLL-REGION-NAME`, option 3a) předá do
`syncScrollRegion` název, který host už dal dialogu. **Žádný nový parametr.**

Precedence: unmatched host `aria-labelledby` (trimmed, verbatim — víc id zůstane seznam)
> unmatched host `aria-label` > `AriaLabel`. `AriaLabel` **není** cesta pro HeaderContent:
razítkuje kořen pasti a přebije živý labelledby (BF test
`StudioDialogDrawerUsesLabelledByAndPassesNullFooterThrough` musí zůstat zelený).

| Drawer (BeautyFans) | Id titulku | Jak pojmenovat region |
|---|---|---|
| `StudioDialog` drawer `PaymentDetailDrawer` | `pd-title` (`TitleTestId`) | nechat `aria-labelledby="pd-title"` na scope; **nepřidávat** `AriaLabel` |
| `StudioDialog` drawer `ReconciliationIssueDrawer` | `rcd-title` | totéž |
| `CustomRequestDetailDrawer` | `cr7-drawer-title` | `AdditionalAttributes["aria-labelledby"] = "cr7-drawer-title"` (už je) |
| `FanvueDmSettingsDrawer` | `fvdm-settings-title` | totéž |
| `MediaDetailDrawer` | `media-detail-title` | totéž |

```razor
<!-- Keep — host labelledby names both the dialog and, since 2.19.1,
     the overflowing .tm-drawer__body (role=region). -->
<TmDrawer IsOpen="true" aria-labelledby="pd-title">
    <HeaderContent>
        <h2 id="pd-title" data-testid="pd-title">Payment detail</h2>
    </HeaderContent>
    @longBody
</TmDrawer>

<!-- Wrong — AriaLabel stamps the focus-scope root and overrides labelledby. -->
<TmDrawer IsOpen="true" AriaLabel="Payment detail" aria-labelledby="pd-title">
    …
</TmDrawer>
```

Ověření: přetékající body `getByRole('region', { name: 'Payment detail' })`;
kořen dialogu má `aria-labelledby`, **ne** `aria-label`. Tempo E2E
`NamedOverflowDrawerE2ETests`; BF `StudioDialogDrawerUsesLabelledByAndPassesNullFooterThrough`.

---

## 3. Co musí zůstat / aktualizovat na straně BeautyFans

| Položka | Proč |
|---|---|
| `ownedPopovers` / `dialogContains` | Tempo nested overlay **zůstává descendant** (beze změny 2.19.1). |
| `StudioDialog` jako **layout** wrapper (`.sad` chrome) | Busy / trap-root wrap / scroll-region name jsou v Tempu. Shell může zůstat tenký. |
| `WebArchitectureTests.TrapRootFocusGuardIsRemovedOnceTempoFixesTrapRootTabWrap` | Gate: po pinu Tempo `> 2.19.0` soubor i `focusEnabledControlIfOnTrapRoot` **nesmí** existovat. |
| `DEC-TEMPO-2.19.0` sekce „Known upstream defects (2.19.0)“ | Po upgrade **nahradit** rozhodnutím `DEC-TEMPO-2.19.1` (Tempo agent BF **nepíše**). Defect 1 (trap-root Tab) a defect 2 (HeaderContent scroller) jsou v 2.19.1 uzavřené. |
| `docs/plan7/tempo-handoff.md` sekce „Upstream nález v 2.19.0“ | Přesunout do „opraveno v Tempo 2.19.1“ + odkaz na tuhle poznámku. |

§3 z [beautyfans-2.19-adoption.md](beautyfans-2.19-adoption.md) (Danger brand, always-44,
`refocusUntilSettled` po ~100 ms, TG-027, SubscribeModal overlay click) **platí dál**.

---

## 4. Checklist Ownera BeautyFans (mimo tento plán)

1. Po vydání nupkgu 2.19.1 (fáze 6 Tempa, tag `v2.19.1`) bump
   `Directory.Packages.props` `Tempo.Blazor*` **2.19.0 → 2.19.1**.
2. Smazat řádky z tabulky §1 (`TrapRootFocusGuard.razor`, všechna použití,
   `focusEnabledControlIfOnTrapRoot`, testy guardu kromě deletion gate).
3. Ověřit §2: custom-header drawery pořád jen `aria-labelledby` (žádný `AriaLabel`);
   přetékající body je `role=region` se stejným jménem.
4. Napsat `DEC-TEMPO-2.19.1` (supersede Known-upstream v `DEC-TEMPO-2.19.0`) a
   aktualizovat `docs/plan7/tempo-handoff.md`.
5. BF E2E: `UC-SUB-006`, `UC-PAY-009`, `UC-FAN-007`, `E2E-UC-MCP-006-TrapRootGuard`,
   `UC-PLT-006-tempo-219` — Tab/Shift+Tab po Busy→idle uvnitř overlaye.
6. Předání z Tempa jde `backlog_create` v aplikaci BeautyFans
   (`d65f02f1-5938-4e54-becd-deb3ec305f29`) až ve **fázi 6** (po nuget.org).

---

## 5. Odkazy

- Inventura 2.19.1: [beautyfans-upstream-2.19-inventory.md](beautyfans-upstream-2.19-inventory.md)
  (`BF-2.19.1-UPSTREAM-API`)
- Overlay kontrakt: [overlays.md](overlays.md), [focus-scope-migration.md](focus-scope-migration.md)
- CHANGELOG 2.19.1: [CHANGELOG.md](../CHANGELOG.md)
- Analog 2.19.0: [beautyfans-2.19-adoption.md](beautyfans-2.19-adoption.md)
- Patch 2.19.2 (pre-activation restore): [beautyfans-2.19.2-adoption.md](beautyfans-2.19.2-adoption.md)
- Decisions: `FOCUS-TRAP-ROOT-TAB-WRAP`, `OVERLAY-BUSY-CONTRACT` (2c beze změny restore),
  `DRAWER-SCROLL-REGION-NAME`, `BF-2.19.1-UPSTREAM-API`
- Tempo commity: `362094aa` (F1), `67460603` (F2 trap-root wrap), `0f3cc52f` (F3 region name)
