# BeautyFans dluh 2.17 — přeměřená inventura a schválené API

> Plán `bcf58df8-f2ef-46e0-b094-08df534d0c9c` („Tempo.Blazor 2.17: upstream opravy, které odstraní obchvaty v BeautyFans“),
> Fáze 1. BeautyFans spotřebovává vydaný nupkg **Tempo.Blazor 2.16.0** (ne working tree).
> Tento dokument je výstup Fáze 1: **přeměření** každé položky proti **Tempo main**
> (HEAD `a601678a1` = `v2.16.0-5-ga601678a1`, pět CI commitů Report Serveru po tagu `v2.16.0`)
> a proti zdrojům BeautyFans (`/home/pavel/AI_DATA/BeautyFans`, jen ke čtení).
> **FINAL API je decision `BF-2.17-UPSTREAM-API` (Approved).** Kde se pozdější text fáze liší, platí decision.

## Metoda a limity

- Tempo cesty v tabulce jsou měřeny proti **main HEAD `a601678a1`**. Každý `soubor:řádek` je
  **skutečně otevřený** v pracovním stromě. Od tagu `v2.16.0` přibylo jen 5 commitů Report Serveru;
  jádro dialogů, overlayů, chipů, avataru, scheduleru a CSS tokenů se proti 2.16.0 neliší.
- BeautyFans cesty jsou měřeny proti aktuálnímu stromu `src/BeautyFans.Web.Client` (ne worktree
  ani `artifacts/`). Handoff: `docs/plan7/tempo-handoff.md` (N1–N8).
- Sloupce: **položka**, **kód handoffu**, **Tempo soubor:řádek**, **BeautyFans shim soubor:řádek**,
  **stav**, **cílová fáze**.
- Stav: **otevřená** = v Tempu 2.16 / HEAD stále chybí a BeautyFans shim pořád platí;
  **už opravená** = v 2.16.0 nupkg vyřešené (N3–N7); **jen dokumentace** = žádný produktový
  kód v Tempu, jen testovací helper / komentář spotřebitele.
- Semver: většina změn je aditivní (minor 2.17.0). Každá změna výchozího chování, DOM nebo CSS
  musí jít do CHANGELOG „Breaking / Migration“ s ukázkou před/po. Breaking alternativy z návrhu
  Fáze 1 jsou **zamítnuté** (viz FINAL API).

## Souhrn

| Stav | Položky |
|---|---|
| otevřená | N1 AriaDescribedBy / DialogAttributes / AriaLabelledBy, N2 OnFocusRestored + `OnDeactivated` pořadí (Fáze 3), chip hit, avatar onerror, ikony, dropdown/sidebar tokeny, validation hex, dashboard min-block-size (fine pointer), scheduler avatary + ScrollToTime + toolbar 390, alert actions, toast TestId, notification unread overwrite (Fáze 7) |
| už opravená | N3 TmButton, N4 TmContextMenu AsChild, N5 `.tm-btn:disabled` pointer-events, N6 TmSidebar aria-label, N7 Agenda native button + EventTemplate; **Tempo demo green (ne red repro):** overlay-click + Tab na `/modal-dialog`, TmDialog Escape → `OnResult(false)`, TmMultiSelect v TmModal na `/overlay` (`:popover-open`), TmContextMenuItem Enter WASM |
| jen dokumentace | `tests/BeautyFans.E2E/support/tempo.ts` (`toastMessage`, `tempoDialog`) |

Červené repro (Skip do cílové fáze) vs. green guardy (běží):

- bUnit `TmDialogAriaDescribedByTests` → Fáze 2 (N1) — **red** `AriaDescribedBy_*` / `DialogAttributes_*` (Skip); **green** `UnmatchedDataTestId_*` / `Dialog_WithoutDescription_*`
- E2E `ModalFocusAfterOverlayClickE2ETests` → Fáze 3 fixture/guard (**green** na HEAD, viz Red evidence)
- E2E `MultiSelectInModalE2ETests` → `/overlay` `overlay-modal-multiselect` (**green** na HEAD)
- E2E `ContextMenuItemEnterWasmE2ETests` → `/feedback` keyboard open + menu-scoped item (**green** na HEAD)

## Tabulka položek

### Fáze 2 — TmDialog / TmModal ARIA parita a atributy na kořeni dialogu (N1)

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze | Plan vs decision |
|---|---|---|---|---|---|---|
| `TmDialog` nemá `AriaDescribedBy`; `TmModal` ho má a posílá ho na `TmFocusScope` | N1 | `TmDialog.razor` — žádný param (FocusScope jen `AriaLabelledBy="@_titleId"` `:38`); `TmModal.razor:39` `AriaDescribedBy="@EffectiveAriaDescribedBy"`, param `:289` | `StudioDialog.razor:13` `aria-describedby="@DescribedBy"`, param `:43` | otevřená | 2 | Decision §1: `TmDialog.AriaDescribedBy` verbatim na scope, žádný auto-describe `Message`. Breaking auto-id zamítnuto. |
| Unmatched `AdditionalAttributes` padají na overlay (`popover=manual`), ne na `role=dialog` (ten je na `TmFocusScope` až po promote) | N1 | `TmDialog.razor:27`, `TmModal.razor:25`, CaptureUnmatched `TmDialog.razor:218` / `TmModal.razor:240` | `dom.js` `labelDialog` `:422` (+ komentář `:416-420`: label overlay + focus-scope + `[role=dialog]`, retry po promote) | otevřená | 2 | Decision §3: unmatched **zůstávají na overlay** (žádný routing `aria-*`). `DialogAttributes` splat na scope; reserved keys drop **and a warning is logged**. Breaking přesun AdditionalAttributes zamítnut. **§13 amendment (Fáze 10):** `TmDialog` gains `InitialFocusTargetId` / `InitialFocusSelector` / `RestoreFocus` / `DialogRole` with the TmModal names. `role`/`aria-modal` remain after promote, not on the first render (backlog). |
| Host nemůže přepsat `aria-labelledby` (natvrdo `_titleId`) | N1 / `labelDialog` | `TmDialog.razor:38`, `TmModal.razor:38` | `dom.js:416-422`; `StudioDialog.razor:13` `aria-labelledby="@DialogTitleId"` | otevřená | 2 | Decision §2: `AriaLabelledBy` na TmDialog **i TmModal**; null/whitespace = generované `_titleId`. TmModal scroll-region label drží `_titleId`. Breaking „vyžadovat host label“ zamítnuto. |

### Fáze 3 — Focus trap, Escape, overlay click, obnova fokusu (N2)

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze | Plan vs decision |
|---|---|---|---|---|---|---|
| Tab po kliku na overlay nesmí utéct z panelu | N2 | `TmFocusScope.razor` + `tm-focus-trap.js` (inert walk); overlay click `TmModal.razor` / `TmDialog.razor` (`@onclick` na overlay, container `pointer-events: none`) | `installDialogTabGuard` `dom.js:801`; `ownedPopovers` `:339`; `installDialogMoveTracking` `:377` | už opravená v Tempo demo (`Modal_TabAfterOverlayClick_StaysInPanel` green na `open-static-modal`, `CloseOnOverlayClick=false`); BeautyFans shim stále instalován | 3 | Plan chtěl red E2E; HEAD Tempo demo Tab drží. |
| Escape zavře TmDialog i TmModal | N2 | **Příčina je trap, ne overlay.js.** Document listener v `tm-focus-trap.js`; pending Escape se armí ve stejném JS volání jako mount note (`noteReturnTarget(id, handler)`) když `NoteOpenerOnMount` + `CloseOnEscape`. Platí pro každého gated ownera (TmDialog, TmModal, TmDrawer, TmLightbox, TmCommandPalette, TmKeyboardShortcutsHelp). Host musí shodit `Show` — TmDialog nemá `ShowChanged`. | `installDialogEscape` `dom.js:748`; komentář `ReferenceGallery.razor:214-215` | Fáze 3: pending Escape + sticky fixture WASM/Server, pre-activation window | 3 | Plan text „overlay.js spolkne Escape u TmDialog“ je **chybný**. Decision nemění Escape kontrakt. |
| Overlay click při `CloseOnOverlayClick=true` v E2E nezavírá SubscribeModal | extra (SUMMARY.md bod 2) | bUnit **zavírá**; CSS `_modal.css` container `pointer-events: none`. Tempo demo `/modal-dialog` `open-basic-modal` + `open-xl-overlay-modal` click (8,8) **zavírá**; sheet backdrop (195,20) **zavírá**. Fullscreen presentation nemá dimmed backdrop. | BeautyFans E2E `artifacts/plan17/e2e-full/SUMMARY.md:26,95` — SubscribeModal v jejich CSS/top-layer | **XLarge/sheet green in Tempo → SubscribeModal cause is BeautyFans CSS** | 3 | Defaults neměnit (decision). |
| TmDialog Escape před `ScopeActive` / host neresetuje `Show` | extra | **Fáze 3 fix:** `noteReturnTarget(id, dotNetRef)` na mount note (`TmFocusScope.NoteOpenerAsync` když `CloseOnEscape`) — pending Escape ve stejném JS volání. Sticky fixture `/modal-dialog` `open-sticky-confirm` — Escape v okně overlay present AND `[data-tm-focus-trap-active]` absent **dorazí** `OnResult(false)` (WASM + Server; Server CDP latency). Pozdější pending outrankuje aktivní non-modal trap. | `ReferenceGallery.razor:214` | Fáze 3 opraveno (nebylo „už opravená“ před pending arm) | 3 | Žádný `ShowChanged` (decision). |
| Host callback po obnově fokusu | N2 / `focusByIdAfterTrap` | `TmFocusScope.OnDeactivated`. `DisposeAsync` restore (`_trap.DisposeAsync`) **před** `OnDeactivated`. `TmDialog`/`TmModal` exponují `OnFocusRestored`. | `focusByIdAfterTrap` `dom.js:407`, `focusByIdIntoViewAfterTrap` `:412`, `focusSelectorAfterTrap` `:567`; `isolateBackground` `:577` | Fáze 3: `OnFocusRestored` E2E modal+dialog WASM/Server | 3 | Decision §4: `OnFocusRestored` na TmDialog i TmModal, jednou po close po restore. Not raised when trap never activated. Breaking rename `OnDeactivated` zamítnut. Nested `RestoreFocus=false` → underlying layer a `RestoreFocusTargetId` po unmountu **implementováno ve Fázi 10** (§13): hand-off do zbývající horní modální vrstvy + bounded settle re-resolve. |
| Inert pozadí / tab wrap z `tabindex=-1` titulku | N2 | `tm-focus-trap.js` inert + Tab wrap (node testy v `tm-focus-trap.test.mjs`) | `isolateBackground`/`releaseBackground` `dom.js:577+`; `installDialogTabGuard` `:801` (Shift+Tab z `tabindex=-1`) | otevřená (BeautyFans pořád shimuje; Tempo trap existuje — Fáze 3 ověří mezery) | 3 | — |

### Fáze 4 — Popoverové vstupy uvnitř TmModal/TmDialog (N8)

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| `TmMultiSelect` popup je `TmOverlayPanel` `popover=manual`; vnořený pod TmModal nedosáhne `:popover-open` / fokus filtru | N8 | `TmMultiSelect.razor:133-153`. Tempo demo `/overlay` `overlay-modal-multiselect` uvnitř TmModal **dosáhne** `:popover-open`, filtr bere fokus, chip Alpha, popup **zůstává descendant** `.tm-modal-overlay` (E2E green). | BeautyFans create-modaly používají native `<fieldset>` + `TmCheckbox` (handoff `:257`); `ownedPopovers` `dom.js:339` | už opravená v Tempo demo; BeautyFans create-modaly pořád fieldset | 4 |
| Nested `showPopover()` pod `TmModal` `popover=manual` → `InvalidStateError` / žádné `:popover-open` | N8 | `tm-top-layer.js` `promote()`/`show()` catch `InvalidStateError`; DOM **se nereparentuje** (`The DOM stays in place`, `tm-top-layer.js:397`). Node: `promote shows a nested popover without reparenting it`, `promoteOpenPanel does not reparent a nested panel`. | BeautyFans fieldset host | už opravená v Tempo (promote catch + descendant topology) | 4 |
| Top-layer popup mimo `element.contains` → Tab/inert leak z modal trapu (`ownedPopovers`) | Fáze 3 leftover (d) | `tm-focus-trap.js` Tab/`focusWithin`/inert walk používají `contains()`. Tempo panel **zůstává child** modal tree, takže filter/list už je inside. Node guard: `a descendant overlay popover is inside the modal trap`. **Žádný** `data-tm-owner` / `ownedPopovers` (decision: no new public API without RED reparent). | `ownedPopovers` / `dialogContains` `dom.js:339-357` | Tempo green bez helperu; BeautyFans shim zůstává (jejich DOM reparent/fieldset) | 4 |
| `aria-busy` Escape guard na dialogu | Fáze 3 leftover (c) | `TmModal`/`TmDialog` **nikdy** nenesou `aria-busy`. Trap JS ho nečte. Není Tempo mezera — BeautyFans busy/verifying lock. | `installDialogEscape` `dom.js:761-762`; `shell.js:262` | nerealizovat v Tempo (žádný `aria-busy` na dialog rootu) | 4 |
| Další OverlayPanel vstupy v modalu (DatePicker, TimePicker, FilterableDropdown, EntityPicker, Dropdown, TagPicker, MultiColumnCombo, ContextMenu) | N8 matrix | DatePicker `/overlay` `overlay-datepicker`: flip, scroll track, Escape one-layer, Enter-open focus, 390 nested sheet — E2E green (390 spec waits for modal-sheet animations, not a fixed timeout). TimePicker Popup `overlay-modal-timepicker`, FilterableDropdown `overlay-modal-filterable`, EntityPicker `overlay-modal-entity` + Custom TmDialog MultiSelect `overlay-dialog-multiselect`: matrix E2E (Escape / Tab-inside-overlay / body click / dimmed `(8,8)` / commit) WASM; Server MultiSelect+DatePicker. Dual-close on dimmed click **was RED** — `overlay.js` `suppressNextOverlayClick`. Overlay panel `overlay-panel-modal` paints above + stays descendant. **Fáze 11 covered:** in-modal fixtures `overlay-modal-dropdown` / `overlay-modal-tagpicker` / `overlay-modal-multicolumn` / `overlay-modal-contextmenu` + plná gesta matice (WASM + InteractiveAuto), původní dvojité vnoření TmDialog → TmModal → MultiSelect (`overlay-open-nested-modal` / `overlay-nested-multiselect`), scoped axe na otevřeném stavu každého vstupu a dark pass (computed-style dark token + axe). `TmSelect` je native `<select>`, ne OverlayPanel. | BeautyFans native `<select>` replacement očekáván | Tempo OverlayPanel-in-modal green for the whole matrix | 4 |

### Fáze 5 — TmChip, TmAvatar, TmIcon

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Hit area `.tm-chip__remove` je velikost glyfu, ne 44 px | chip shim | `_chip.css`; `TmChip.RemoveHitArea` (default false) + `tm-chip--remove-hit` `::after` `var(--tm-touch-target)` | `Calendar.razor.css:39-55` `.tm-chip__remove::after` 44px overlay | **hotovo** (opt-in, ne always-44) | 5 |
| `TmAvatar` nemá `@onerror` / fallback na iniciály při vadném `Src` | avatar shim | `TmAvatar.OnImageError` + `ImageErrorFallback=true`; reset při změně `Src`; žádné `RefreshSrc` | `StudioAvatar.razor:5-14`, `HandleError` `:46`, reset při změně `Src` `:38-44` | **hotovo** | 5 |
| Chybějící Lucide jména v `IconNames` | ikony | `IconNames` + `GetBuiltInSvg`: `coins` / `credit-card` / `image-off` / `video-off` / `clapperboard` / `shield-alert` / `user-x`; `IconRegistry.Register` stejného jména přepisuje vestavěnou | `CommonServiceExtensions.RegisterStudioIcons` `:163-183`; `AppIcons.cs:9-18` | **hotovo** | 5 |

### Fáze 6 — Dotykové cíle a theming hooky

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| `.tm-dropdown-item { min-height: var(--tm-touch-target) }` jen `@media (pointer: coarse)` | dropdown | `_dropdown.css` base `min-height: var(--tm-dropdown-item-min-height)` (default `auto`); coarse `:75-77`; sheet vždy `:85-88` | `theme.css:521-524` (vždy, i fine pointer — overlay panel je mimo scoped CSS switcheru) | **hotovo** (token `auto`, ne always-44) | 6 |
| Validation summary natvrdo hex (`#fef2f2/#fecaca/#991b1b/#b91c1c`, dark `#fca5a5`) | extra + theme.css | `_validation-summary.css` čte `--tm-color-danger-subtle` / `-soft-border` / `-text` / `--tm-color-danger`; component-dark hex pryč | `theme.css:526-560` retarget na `--tm-color-danger-*` | **hotovo** (dark viditelně mění barvy) | 6 |
| `.tm-btn` `height: var(--tm-input-height-md)` přebije `min-block-size` touch tokenu; totéž `.tm-dashboard-switcher` | dashboard | `_button.css:14` **nezměněno**; `_dashboard.css` switcher/toolbar/empty `min-block-size: var(--tm-dashboard-control-min-height)` (default `auto`). Mobile/coarse dál `--tm-touch-target`. | `StudioDashboard.razor.css:47-52` `height: auto; min-block-size: var(--tm-touch-target)` | **hotovo** (aditivní token, ne globální `.tm-btn`) | 6 |
| Aktivní položka sidebaru maluje primary-subtle; host nemá tokeny na barvy active | sidebar | `_sidebar-nav.css` čte `--tm-sidebar-item-active-bg` / `--tm-sidebar-item-active-color` (default primary-subtle/primary) | `StudioLayout.razor.css:43-53` (`--bf-rail-active-bg/text`) | **hotovo** | 6 |
| `.tm-alert__actions` flex bez `align-items` | extra | `_alert.css` `align-items: center; flex-wrap: wrap` (CSS only, žádný `ActionsAlignment`) | `ConnectAccounts.razor.css:177-194` `align-items: center` (+ column wrap na telefonu) | **hotovo** | 6 |

### Fáze 7 — Toast, ContextMenu Enter WASM, NotificationBell

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| Toast kopíruje text do live regionu i `.tm-toast-message`; `ToastOptions` nemá `TestId` | tempo.ts | `ToastOptions.TestId` / `ToastPromiseOptions.TestId` → `.tm-toast` `data-testid` + `.tm-toast-message` `{TestId}-message`. Live region 2.16 beze změny. | `tests/BeautyFans.E2E/support/tempo.ts:8-18` `toastMessage` | **hotovo** (`TestId`); live region záměr 2.16 — helper je dokumentace selektoru | 7 |
| `TmContextMenuItem` je native `<button>` (`@onclick` only); Enter ve WASM u položky selhává (repro) | fáze 7 | `TmContextMenuItem.razor:10-15`. Tempo demo `/feedback` keyboard-open `context-menu-as-child-trigger` + Enter na menu-scoped „Edit“ **spustí** toast (E2E green). Původní „repro“ byl špatný test (klik na wrapper, nescopovaný menuitem). | — | už opravená v Tempo demo | 7 |
| `TmNotificationBell` badge = počet v načteném okně, ne globální unread | extra | **Bug, ne nový parametr:** `LoadNotificationsAsync` už nepřepisuje `_serviceUnreadCount`. Badge = `GetUnreadCountAsync`. Po mark-read / mark-all se count znovu dotáže. Seznam dál `Take = 50`. | `AuthoritativeNotificationBell.razor:12-16, 30-33` | **hotovo** | 7 |
| `tempoDialog` helper (role po promote) | tempo.ts | `TmFocusScope` `role` až po promote | `tempo.ts:25-37` | jen dokumentace | — |

### Fáze 8 — TmScheduler

| Položka | Kód handoffu | Tempo soubor:řádek | BeautyFans shim soubor:řádek | Stav | Cílová fáze |
|---|---|---|---|---|---|
| `ScrollToTime` se aplikuje jen při změně hodnoty po prvním renderu timegridu, ne po pozdějším načtení eventů | scheduler | `TmScheduler.razor:318`; `TmSchedulerTimeGrid.razor:386-389` (`ScrollToTime != _scrolledTo`); žádné `ScrollToTimeAsync` / `RescrollOnEventsLoaded` | `scrollSchedulerToTime` `dom.js:913-928` | **hotovo** (`ScrollToTimeAsync` + `RescrollOnEventsLoaded`, Fáze 8; user-scroll guard Fáze 12) | 8 |
| Resource header vždy maluje avatar (`.tm-scheduler-resource-header-avatar`); žádné `ShowResourceAvatars` | scheduler | `SchedulerResourceHeader.cs:27`; CSS `_scheduler-timegrid.css:91-93` | `PostGroupReview.razor.css:214-216` `display:none` | **hotovo** (`ShowResourceAvatars`, Fáze 8) | 8 |
| Toolbar / agenda na 390: compact title ellipsis, agenda event nowrap | scheduler | `_scheduler.css:170-178` (toolbar `flex-wrap: wrap` už je); compact title ellipsis `:261-264`; compact nav `:237-245` | `Calendar.razor.css:100-133` wrap title + agenda event + `.calendar-event` na `max-width: 30rem` | **hotovo** (compact toolbar 390 + title wrap, Fáze 8; agenda `EventTemplate` phrasing contract Fáze 12) | 8 |
| Agenda `EventTemplate` | N7 | `TmSchedulerAgendaView.razor:39-42, 104` **už je** | handoff N7: shim smazán v BeautyFans po 2.16 | už opravená | — |

### Už opravené v 2.16.0 (N3–N7) — neotevírat znovu

| Položka | Kód handoffu | Tempo | BeautyFans | Stav | Cíl |
|---|---|---|---|---|---|
| TmButton dvojí aktivace Enter/Space | N3 | žádný `HandleKeyDownAsync` na native button | `DEC-UI-NATIVE-BUTTON-OVERLAY` Active **jen kvůli N1** | už opravená | — |
| TmContextMenu nested-interactive / `AsChild` | N4 | `TmContextMenu.razor` `AsChild` | Creators list `AsChild` + host trigger | už opravená | — |
| `.tm-btn:disabled` pointer-events | N5 | `_button.css:64-73` PE none jen disabled anchory | — | už opravená | — |
| TmSidebar anglický aria-label | N6 | lokalizované `TmSidebar_ExpandMenu` / `CollapseMenu` | — | už opravená | — |
| Agenda rows pointer-only | N7 | native `<button class="tm-scheduler-agenda-event">` | shim smazán | už opravená | — |

## Inventura BeautyFans shimů (ověřeno, že stále platí)

Všechny níže citované funkce/soubory v BeautyFans **stále existují** na uvedených řádcích:

| Shim | Soubor:řádek | Po 2.17 |
|---|---|---|
| `StudioDialog` | `Components/Studio/StudioDialog.razor` (panel `:13`, `DescribedBy` `:43`) | Fáze 2+3 — nahradit TmDialog/TmModal |
| `ownedPopovers` | `wwwroot/js/dom.js:339` | Fáze 4 measured: Tempo does not reparent — shim stays BeautyFans-only |
| `installDialogMoveTracking` | `dom.js:377` | Fáze 3 |
| `focusByIdAfterTrap` / `focusByIdIntoViewAfterTrap` / `focusSelectorAfterTrap` | `dom.js:407`, `:412`, `:567` | Fáze 3 (`OnFocusRestored`) |
| `labelDialog` | `dom.js:422` | Fáze 2 (`AriaLabelledBy` + `DialogAttributes`) |
| `isolateBackground` | `dom.js:577` | Fáze 3 (Tempo inert walk) |
| `installDialogEscape` | `dom.js:748` | Fáze 3 |
| `installDialogTabGuard` | `dom.js:801` | Fáze 3 |
| `scrollSchedulerToTime` | `dom.js:913` | Fáze 8 |
| `.tm-chip__remove::after` | `Components/Pages/Studio/Calendar.razor.css:39-55` | Fáze 5 |
| toolbar/agenda 390 | `Calendar.razor.css:100-133` | Fáze 8 |
| `StudioAvatar` `@onerror` | `Components/Shared/StudioAvatar.razor:5-14, 46` | Fáze 5 |
| `RegisterStudioIcons` + `AppIcons` | `Extensions/CommonServiceExtensions.cs:163-183`, `AppIcons.cs:9-18` | Fáze 5 |
| `.tm-dropdown-item` min-height | `wwwroot/css/theme.css:524` | Fáze 6 |
| `.tm-validation-summary` barvy | `theme.css:526-560` | Fáze 6 |
| `.tm-btn` / `.tm-dashboard-switcher` height | `Components/Pages/StudioDashboard.razor.css:47-52` | Fáze 6 |
| aktivní sidebar | `Layouts/StudioLayout.razor.css:43-53` | Fáze 6 |
| scheduler avatary hide | `Components/Studio/PostGroupReview.razor.css:214-216` | Fáze 8 |
| `.tm-alert__actions` | `Components/Pages/Studio/ConnectAccounts.razor.css:177-194` | Fáze 6 |
| `AuthoritativeNotificationBell` | `Components/AuthoritativeNotificationBell.razor:12-16` | Fáze 7 |
| `toastMessage` / `tempoDialog` | `tests/BeautyFans.E2E/support/tempo.ts:8, 25` | Fáze 7 (`TestId`); `tempoDialog` docs-only |

## Extra nálezy — verdikt

| Nález | Verdikt | Kam |
|---|---|---|
| TmModal `CloseOnOverlayClick=true` nezavírá SubscribeModal (SUMMARY.md) | **XLarge/sheet green in Tempo → SubscribeModal cause is BeautyFans CSS.** Tempo demo `open-xl-overlay-modal` click (8,8) and sheet backdrop (195,20) close. Fullscreen presentation has no dimmed backdrop. | Fáze 3 (BeautyFans shim); Tempo demo green |
| TmDialog Escape dokud `Show=true` (`ReferenceGallery.razor:214`) | **Příčina je trap, ne overlay.js.** Fáze 3: pending Escape v `noteReturnTarget(id, handler)` na mount note, sticky confirm Escape v okně overlay present AND trap-active absent **dorazí** `OnResult(false)` (WASM + Server). | Fáze 3; Tempo demo green |
| Validation summary hex | **POTVRZENO** `_validation-summary.css` | Fáze 6 |
| TmAlert Actions bez `align-items` | **POTVRZENO** `_alert.css:43-47` | Fáze 6 |
| TmNotificationBell bez override unread | **POTVRZENO jako bug, ne parametr — opraveno ve Fázi 7:** badge drží `GetUnreadCountAsync` | Fáze 7 |

Nic z extra nálezů nepadá do backlogu — všechny sedí do fází 3, 6, 7.

## FINAL API (`BF-2.17-UPSTREAM-API`, Approved 2026-12-06)

Architect decision vyhrává nad pozdějším textem fáze. Vše aditivní (minor 2.17.0) pokud není řečeno jinak. **Breaking alternativy z návrhu Fáze 1 jsou zamítnuté.**

### 1. `TmDialog.AriaDescribedBy` (`string?`)

- Verbatim na `TmFocusScope` (`role=dialog` po promote). Null/whitespace = žádný atribut (byte-identical 2.16).
- **Žádný auto-describe `Message`.** Breaking auto-id zamítnuto.

### 2. `AriaLabelledBy` (`string?`) na TmDialog **i TmModal**

- Null/whitespace = generované `_titleId`. Neprázdné nahradí `aria-labelledby` na scope.
- TmModal scroll-region label drží `_titleId`. Breaking „vyžadovat host label“ zamítnuto.

### 3. `DialogAttributes` (`IReadOnlyDictionary<string, object>?`) na TmDialog i TmModal

- Splat na `TmFocusScope` (`role=dialog`). Reserved keys drop **and a warning is logged**: `role`, `aria-modal`, `aria-labelledby`, `aria-describedby`, `tabindex`.
- **Unmatched `AdditionalAttributes` zůstávají na overlay.** Žádný routing `aria-*` z overlaye na scope.
- Breaking přesun `AdditionalAttributes` na scope **zamítnut**.
- **Gaps vs original Fáze 2 plan (decision §13 amendment, Pavel 2026-12-06 Q1 = A):** `TmDialog` **gains** `InitialFocusTargetId`, `InitialFocusSelector`, `RestoreFocus` and `DialogRole` with the TmModal names (Fáze 10). `role` / `aria-modal` stay a focus gate (after promote), not first-render ARIA (still backlog).

### 4. `OnFocusRestored` (`EventCallback`) na TmDialog i TmModal

- Jednou po close, **po** restore fokusu. Not raised when trap never activated.
- **PREREQ done:** `TmFocusScope.DisposeAsync` restores (`_trap.DisposeAsync`) **then** raises `OnDeactivated`. Breaking rename `OnDeactivated` zamítnut.
- Nested `RestoreFocus=false` → underlying layer, and `RestoreFocusTargetId` after the target unmounts, are **implemented in Fáze 10** (decision §13): a layered close with the veto hands focus to the remaining top modal trap (last-focused → first tab stop → root) — only when the closing trap is itself modal; a non-modal close with the veto focuses nothing — and a target missing at `deactivate` is re-resolved once inside a bounded settle window (~2 frames / 100 ms) and wins over the opener. Fáze 4 measured: Tempo does not reparent nested OverlayPanel (no `ownedPopovers` helper); `TmModal`/`TmDialog` never set `aria-busy` (BeautyFans Escape lock stays a host shim).
- **Fáze 3:** `ShowChanged`, JS trap overlay-pointer changes and SubscribeModal C# fix rejected/deferred — Tempo green, no separate decision codes.

### 5. `TmAvatar.OnImageError` / `ImageErrorFallback`

- `EventCallback<string> OnImageError` (failed URL). `bool ImageErrorFallback = true` (schovat img, iniciály).
- Změna `Src` resetuje error stav v `OnParametersSet`.
- **Žádné veřejné `RefreshSrc`.**

### 6. `TmChip.RemoveHitArea`

- `bool RemoveHitArea` default **false** (dnešní glyph). `true` = 44px hit.
- Breaking „vždy 44px“ zamítnuto.

### 7. `TmScheduler.ShowResourceAvatars` / `ScrollToTimeAsync` / `RescrollOnEventsLoaded`

- `bool ShowResourceAvatars = true`; `false` vynechá avatar.
- `Task ScrollToTimeAsync()` veřejně. `bool RescrollOnEventsLoaded = false`.
- Breaking default avatary off / always rescroll zamítnuto.

### 8. `ToastOptions.TestId` (`string?`)

- `data-testid` na viditelném `.tm-toast` kořeni **a** `{TestId}-message` na `.tm-toast-message` (ne na live regionu). Live region 2.16 zůstává.
- Breaking drop live regionu zamítnut. Playwright locator: `getByTestId(testId + "-message")`.

### 9. CSS hooky sidebaru a dropdownu

- `--tm-sidebar-item-active-bg` / `--tm-sidebar-item-active-color` (default dnešní primary-subtle/primary).
- Dropdown: min-height mimo `pointer: coarse` jen v sheetu (už je). Desktop always-44px (BeautyFans `theme.css:524`) = breaking, **nedělat default**.

### 10. Dashboard / button height vs touch token

- **Token `--tm-dashboard-control-min-height`.** Default = dnešní computed block size na **fine pointer**. Neměnit globální `.tm-btn { height }`.
- Breaking globální `height: auto; min-block-size: var(--tm-touch-target)` zamítnuto.

### 11. Notification bell

- **Bug fix, ne parametr.** `LoadNotificationsAsync` už nepřepisuje unread 50-item oknem; po mark-read / mark-all se znovu volá `GetUnreadCountAsync`.

### 12. Neměnit

- TmDialog `CloseOnOverlayClick` default `false`, TmModal default `true`.
- N3–N7 znovu neotevírat.
- Repo BeautyFans se z této fáze needituje.

### 13. Amendment — TmDialog focus parita (Pavel 2026-12-06, Q1 = A; Fáze 10)

- `TmDialog` gains the TmModal focus parameters with identical names and semantics, forwarded to
  `TmFocusScope`: `InitialFocusTargetId` (`string?`, null = today's per-`DialogType` internal initial
  focus), `InitialFocusSelector` (`string?`, null; falls back to `InitialFocusTargetId` then the
  internal default), `RestoreFocus` (`bool`, default `true`; `false` → `data-restore-focus="false"`),
  `DialogRole` (`string?`, null = today's `IsDangerous ? "alertdialog" : "dialog"`; non-empty
  overrides). All additive, defaults byte-identical to 2.16.
- Same phase (no new API): a nested `RestoreFocus=false` close hands focus to the remaining top
  modal trap when it would otherwise fall to `<body>`/a disconnected element, and a
  `RestoreFocusTargetId` missing at `deactivate` is re-resolved once after the unmount inside a
  bounded settle window (~2 frames / 100 ms, no unbounded polling) and wins over the opener.
- TmAvatar (no new API): a broken `Src` with an empty/whitespace `Name` renders a decorative user
  icon (`tm-avatar-fallback--icon`); a non-empty `Alt` names it (`role="img"` + `aria-label`).
- STILL NOT in 2.17 (backlog): role/aria-modal on the first render before promote, TmDialog/TmModal
  `Busy` (aria-busy + Escape/overlay veto). Rejected: `ShowChanged`/`@bind-Show`, default toast test
  hooks, `ScrollToTimeMode`.

## Demo a testy (odemčení v pozdějších fázích)

| Test | Skip/Ignore do | Demo |
|---|---|---|
| `TmDialogAriaDescribedByTests` `AriaDescribedBy_*` / `DialogAttributes_*` | Fáze 2 (Skip; **red**) | bUnit, promote-gate `tm-top-layer.js` + `tm-focus-trap.js` |
| `TmDialogAriaDescribedByTests` `UnmatchedDataTestId_*` / `Dialog_WithoutDescription_*` | běží (2.16 guard, **green**) | bUnit |
| `ModalFocusAfterOverlayClickE2ETests` | běží (**green** na HEAD — ne red repro) | `/modal-dialog` `open-static-modal` (Tab), `open-basic-modal` (overlay click), `open-sticky-confirm` (Escape → `OnResult(false)`) |
| `MultiSelectInModalE2ETests` | běží (**green** na HEAD — ne red repro) | `/overlay` `overlay-modal-multiselect` uvnitř TmModal |
| `ContextMenuItemEnterWasmE2ETests` | běží (**green** na HEAD — ne red repro) | `/feedback` `context-menu-as-child-trigger` keyboard-open, item scoped na `AriaRole.Menu` |

## Red evidence (Fáze 1, unskip → run once → restore Skip)

| Test | Outcome | Message |
|---|---|---|
| `AriaDescribedBy_LandsOnTheFocusScope` | **Failed** | Expected `scope.GetAttribute("aria-describedby")` to be `"lead"` because AriaDescribedBy is forwarded verbatim onto TmFocusScope (no auto-describe of Message), but found `<null>`. |
| `DialogAttributes_DropsReservedAriaDescribedBy_AndLandsDataXOnScope` | **Failed** | Expected `scope.GetAttribute("data-x")` to be `"scope-hook"` because unreserved DialogAttributes land on the TmFocusScope root, but found `<null>`. |
| `UnmatchedDataTestId_StaysOnTheOverlay` | Passed | — |
| `Dialog_WithoutDescription_RendersNoAriaDescribedBy_OnTheScope` | Passed | — |
| `Modal_TabAfterOverlayClick_StaysInPanel` | Passed (1.9–2.2 s) | Není red repro — Tempo trap po overlay click na `open-static-modal` drží. Položka → už opravená v Tempo demo. |
| `Modal_OverlayClick_ClosesWhenCloseOnOverlayClickTrue` | Passed | Není red repro — `open-basic-modal` click (8,8) zavře. BeautyFans SubscribeModal hit-test zůstává jejich. |
| `Dialog_Escape_FiresOnResultFalse_BeforeInitialFocus` | Passed | Není red repro — sticky confirm `OnResult(false)` dorazí. Příčina Escape = trap po `ScopeActive`, ne overlay.js. |
| `MultiSelect_InsideTmModal_PopupReachesPopoverOpen_AndFilterTakesFocus` | Passed | Není red repro — nested popup `:popover-open` + filter focus + chip Alpha. |
| `ContextMenuItem_Enter_FiresOnClick_InWasm` | Passed | Není red repro — keyboard-open + menu-scoped Enter spustí toast. |

Fáze 3 red-test note: `OnDeactivated` před `_trap.DisposeAsync` — opraveno ve Fázi 3 (`DisposeAsync` restore first; `OnFocusRestored` na TmDialog/TmModal).

Fáze 3 release-contract (knowingly red until Fáze 9 2.17.0 bump — **do not bump version here**):

| Test | Outcome on this tree | Why |
|---|---|---|
| `ReleaseContractTests.AnnouncedVersion_OnTheFeed_CarriesWhatThisTreeBuilds` | **Failed** (new this phase) | `tm-focus-trap.js` (and Fáze 3 C# / docs) differs from published 2.16.0; the announced version still names 2.16.0. |
| `ReleaseContractTests.AnnouncedVersion_IsEitherUntagged_OrItsTagNamesTheCommitBeingPacked` | **Failed already on HEAD** | Working tree is untagged commits after `v2.16.0`; the announced version still names 2.16.0. Pre-existing, not introduced by Fáze 3. |

Fáze 6 red-test note: dashboard fine-pointer computed block size (`_dashboard.css:108` `height: var(--tm-input-height-md)`); token `--tm-dashboard-control-min-height`.

Fáze 7 red-test note: bell unread overwrite v `LoadNotificationsAsync` (`Take = 50`) — **opraveno** (badge drží `GetUnreadCountAsync`; bUnit `Bell_OpenDropdown_DoesNotOverwriteGlobalUnreadCount_WithTheFiftyItemWindow`). Toast `TestId` na kartě + `{TestId}-message`. Context menu Enter WASM: guard green, žádný product fix.

## Fáze 11 — E2E pokrytí a RED evidence (2026-12-07)

Testovací fáze bez plánovaných produktových změn — ale nové lane zčervenaly a odhalily **čtyři skutečné
a11y vady** (pravidlo fáze: RED lane → repro → TDD fix → evidence). Screenshoty výhradně do gitignored
`TestResults/` (Pavel Q3 — žádné nové PNG baseliny).

### RED evidence (nové lane, produktový fix vždy s bUnit TDD)

| Lane | RED | Příčina | Fix |
|---|---|---|---|
| In-modal axe (otevřený popup, scoped `.tm-modal-overlay`, wcag2a/wc2aa) — každý vstup matice | `aria-input-field-name` na `.tm-multi-column-combo-box__trigger` | `TmMultiColumnComboBox` trigger (`role=combobox`) neměl accessible name (axe nepočítá name-from-content pro combobox) | Nový opt-in parametr `TmMultiColumnComboBox.AriaLabel` (fallback `Placeholder`); `aria-controls` na dropdown panel (jen když je otevřený — jinak visící IDREF) |
| Totéž, EntityPicker popup | `aria-input-field-name` na inputu i panelu; `aria-required-attr` na inputu | `TmEntityPicker` label bez `for`, input bez `id`, bez `aria-controls`; listbox panel bez názvu | Label `for` ↔ input `id`; `aria-controls` (jen otevřený); panel `Title` (nový klíč `TmEntityPicker_DropdownTitle`); bUnit `EntityPicker_Label_Names_The_Combobox_Input` atd. |
| Totéž, dark pass | `color-contrast` na `th` v dark | Scoped CSS četlo **nedefinované** aliasy `--tm-bg-subtle` / `--tm-bg-hover` (fallback vždy světlý) proti adaptivním text tokenům | `TmMultiColumnComboBox.razor.css` čte `--tm-bg-surface-secondary` / `--tm-color-surface-hover` (definované, adaptivní); bUnit `TmMultiColumnComboBoxCssTests` |
| Totéž, TagPicker popup | `aria-required-children` (listbox bez `role=option`) + `aria-input-field-name` (listbox bez jména) | `.tm-tag-option` bez role; panel bez názvu | `TmTagPicker`: `role="option"` + `aria-selected` na option, `aria-multiselectable="true"` + `Title` (nový klíč `TmTagPicker_DropdownTitle`) na panel |
| Kontextové menu v modalu (fixture) | `nested-interactive` na `.tm-context-menu__trigger` | Default trigger je emulační `role=button` div; vnořený nativní `TmButton` = host chyba (AsChild je N4 escape hatch) | Demo fixture `/overlay` používá plain content místo `TmButton` uvnitř default triggeru |
| Escape u dvojitého vnoření | test helper chyba (ne produkt) | `ExpectHostCountAsync(page, 0)` volal settle helper, který potřebuje ≥1 element | count==0 → `ExpectHostClosedAsync` (detached wait) |
| In-modal commit `TmMultiColumnComboBox` | demo fixture chyba (ne produkt) | Controlled komponenta bez `@bind-Value` — select nic nenastavil | Fixture `/overlay` dostala `@bind-Value` |

Zbývající známá mezera (nevznikla v této fázi, zapsána k dalšímu zvážení): `TmTagPicker` s
`AllowCreate=true` vkládá do `role=listbox` search input a create row — `aria-required-children`
vyžaduje buď přesunout je mimo listbox, nebo změnit roli panelu.

### Pokrytí zbývajících úkolů podle lane

| Remaining task | Pokrytí |
|---|---|
| `abc00a09` (Fáze 3 lanes) | `ModalFocusAfterOverlayClickInteractiveAutoE2ETests`, `ModalOnFocusRestoredInteractiveAutoE2ETests`; `FocusTrapActivation{Wasm,Server,InteractiveAuto}E2ETests` (vrstvený dialog nad modalem, drawer→dialog, RestoreFocusTargetId klávesou, Shift+Tab z `tabindex=-1` titulku); screenshoty 1440/390 světlý+tmavý do `TestResults/focus-trap-states`; scoped axe na otevřeném modalu |
| `e4bf8da9` (Auto lane matice) | `OverlayInModalMatrixInteractiveAutoE2ETests` (Escape pro každý vstup, plná gesta MultiSelect+DatePicker, commit nových fixturek, dvojité vnoření) |
| `59f1900d` (dark pass) | `OverlayInModalMatrix.DarkOpenPopupAsync/DarkOpenNestedPopupAsync` — `data-theme=dark` + computed-style dark token + scoped axe |
| `9e73fd76` (axe audit) | `AxeOpenPopupAsync`/`AxeOpenNestedPopupAsync` — wcag2a/wcag2aa scoped na `.tm-modal-overlay` pro každý vstup matice (po fixech čisté) |
| `b89a3394` (fixtures) | demo `/overlay` in-modal fixtures `overlay-modal-dropdown` / `overlay-modal-tagpicker` / `overlay-modal-multicolumn` / `overlay-modal-contextmenu` + plná gesta matice (WASM + Auto); dvojité vnoření TmDialog → TmModal → MultiSelect (`overlay-open-nested-modal` / `overlay-nested-multiselect`) |
| `18268e3a` (chip lanes) | `DataDisplayChipAvatarIconE2ETests`: 390 coarse (computed 44 px + elementFromPoint), dark, forced-colors (`::after` plně průhledné), focus-visible prstenec kolem glyfu; klikatelný chip demo (`chip-hit-clickable`) — tělo = OnClick, ±20 px u glyfu = OnRemove, overlay nekryje label |
| `01db2c1e` (ContrastAudit) | `ContrastAuditE2ETests.ValidationSummary_Title_List_And_ItemLink_HoldAa_In_BothThemes_And_Viewports` znovu spuštěn nad Fáze 6 tokeny — zelené |
| `586b1727` (axe Fáze 6) | `Phase6ThemingHookE2ETests.Faze6Surfaces_Axe_TargetSize_And_ColorContrast_{1440,390}_Light_And_Dark` — scoped `target-size` + `color-contrast` na dashboard switcher / dropdown / sidebar active / alert actions; computed-style asserty beze změny, bez PNG |
| `fb35062e` (context menu) | `ContextMenuItemEnter{Wasm,Server,InteractiveAuto}E2ETests` — Space + Enter na `/feedback`, položka otevírající TmDialog přes `/modal-dialog` row menu (dialog právě jednou, fokus v dialogu, po Escape RestoreFocusTargetId řádek). **Vše zelené — guards green, no fix**; decision `CONTEXTMENU-ITEM-ACTIVATION-SNAPSHOT` záměrně nezapsána |

### CHANGELOG

Produktové fixy této fáze jsou zapsané v [CHANGELOG.md](../CHANGELOG.md) pod
`### Fixed — combobox/listbox ARIA naming in overlay inputs (2.17.0, Fáze 11, decision OVERLAY-INPUTS-ARIA-NAMING)`.
Nejde o breaking změny, ale o aditivní změny výchozího DOM (nové ARIA atributy) —
markup snapshot testy a `aria-label` selectory přes tyto komponenty vyžadují aktualizaci.
