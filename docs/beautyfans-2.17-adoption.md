# BeautyFans 2.16.0 → 2.17.0 — seznam shimů k odstranění

> Spotřebitelská poznámka k **Tempo.Blazor 2.17.0** (plán `bcf58df8`, Fáze 9).
> Agent Tempo **needituje** repo BeautyFans (`/home/pavel/AI_DATA/BeautyFans`).
> Inventura: [beautyfans-upstream-2.17-inventory.md](beautyfans-upstream-2.17-inventory.md).
> Schválené API: decision `BF-2.17-UPSTREAM-API` (Approved). Kde se text Fáze 9 liší
> od decision (např. `RefreshSrc`, `ScrollToTimeMode`, `ActionsAlignment`, `UnreadCount`),
> platí decision.

BeautyFans dnes spotřebovává nupkg **2.16.0**. Po upgrade na **2.17.0** lze většinu
obchvatů smazat. Některé shimy **zůstanou** — buď proto, že příčina je na straně
BeautyFans (CSS / top-layer hit-test / host API, které Tempo neschválilo), nebo
proto, že 2.17 je neneslo (carry-forward).

Handoff N1, N2 a N8 jsou ve 2.17.0 **uzavřené v Tempu**. Navazující úklid v BeautyFans
(včetně `docs/plan7/tempo-handoff.md` a `DEC-TEMPO-2.16.0` → `DEC-TEMPO-2.17.0`)
patří Ownerovi BeautyFans.

---

## 1. Co smazat po upgrade (Tempo 2.17 nahrazuje)

Každý řádek: **shim** → **náhrada v 2.17** → **ověření v BeautyFans**.

| Shim (BeautyFans) | Náhrada 2.17 | Ověřovací test v BeautyFans |
|---|---|---|
| `StudioDialog.razor` `aria-describedby` / `aria-labelledby` / `data-testid` na panelu | `TmDialog`/`TmModal` `AriaDescribedBy`, `AriaLabelledBy`, `DialogAttributes` | otevřený dialog: `getByRole('dialog')` má `aria-describedby` na existující prvek; `data-testid` na `role=dialog` jen přes `DialogAttributes` |
| `dom.js` `labelDialog` | totéž | po promote je label na `TmFocusScope`, ne na overlay |
| `dom.js` `installDialogTabGuard` | Tempo trap (`tm-focus-trap.js`) — Tab po overlay click drží | Tab po kliku `(8,8)` zůstane v panelu (`/modal-dialog` analog) |
| `dom.js` `installDialogEscape` (kromě `aria-busy`) | pending Escape v `noteReturnTarget` + `CloseOnEscape` | Escape zavře i v okně před `role=dialog`; 2.19 `ShowChanged(false)` před `OnClose` / `OnResult(false)` — host může `@bind-Show` |
| `dom.js` `focusByIdAfterTrap` / `focusByIdIntoViewAfterTrap` / `focusSelectorAfterTrap` | `OnFocusRestored` na `TmDialog` **i** `TmModal` | callback po close, až po restore; nepadá, pokud trap nikdy neaktivoval |
| `dom.js` `focusByIdAfterTrap` pro nested `RestoreFocus=false` / cíl odmontovaný při close | dodáno Fáze 10: nested hand-off do podkladové modal vrstvy + pozdní `RestoreFocusTargetId` (settle ~2 framy / 100 ms) | zavření vrstvy s `RestoreFocus=false` nad `TmModal` vrátí fokus do zbylého trapu; cíl, který se objevil po unmount, vyhraje nad openerem |
| `StudioDialog` focus knoby (`InitialFocusId`, `RestoreFocus`) | `TmDialog` `InitialFocusTargetId` / `InitialFocusSelector` / `RestoreFocus` / `DialogRole` (Fáze 10, amendment `BF-2.17-UPSTREAM-API` §13 — stejné názvy a sémantika jako `TmModal`) | default DOM byte-identická (markup snapshot test); každý parametr předán na `TmFocusScope` |
| `dom.js` `isolateBackground` / `releaseBackground` | Tempo inert walk | Tab neuteče do `.studio-shell` |
| `Calendar.razor.css` `.tm-chip__remove::after` | `TmChip.RemoveHitArea="true"` | 44 px hit, vizuální chip neroste |
| `StudioAvatar.razor` `@onerror` | `TmAvatar` (`OnImageError` / `ImageErrorFallback=true`) | vadné `Src` → iniciály; změna `Src` resetuje error (žádné `RefreshSrc`) |
| `RegisterStudioIcons` + `AppIcons` (`coins`, `credit-card`, `image-off`, `video-off`, `clapperboard`, `shield-alert`, `user-x`) | `IconNames.Coins` / `CreditCard` / … | `<TmIcon Name="coins" />` bez `IconRegistry.Register`; host `Register` stejného jména **přepíše** vestavěné |
| `theme.css` `.tm-validation-summary` hex override | tokeny `--tm-color-danger-*` (dark už je nese) | axe contrast EN studio dark; smazat retarget |
| `StudioLayout.razor.css` active wash | `--tm-sidebar-item-active-bg` / `--tm-sidebar-item-active-color` | rail plum bez `::deep .tm-sidebar-nav-item-active` na fill |
| `ConnectAccounts.razor.css` `align-items: center` na `.tm-alert__actions` | nativní `_alert.css` (`align-items: center; flex-wrap: wrap`) | **žádný** `ActionsAlignment` parametr |
| `AuthoritativeNotificationBell` unread = okno 50 | bugfix: badge = `GetUnreadCountAsync` (žádný parametr `UnreadCount`) | badge > 50 při 80 unread; po mark-all se count znovu zeptá |
| `scrollSchedulerToTime` (`dom.js:913`) | `ScrollToTimeAsync` + `RescrollOnEventsLoaded` (user-scroll guard Fáze 12) | po async `LoadEventsAsync` se scroller posune **jednou** na klíč `(view, range)`; scroll uživatele během pending load **vyhraje** a re-apply se přeskočí |
| `PostGroupReview.razor.css` `.tm-scheduler-resource-header-avatar{display:none}` | `ShowResourceAvatars="false"` | hlavička bez avatara, jméno zůstane |
| `Calendar.razor.css` compact title ellipsis @ 390 | nativní compact toolbar wrap | title `white-space: normal`; nav/Today/view v `.tm-scheduler-toolbar-compact-controls` |
| `tempo.ts` `toastMessage` (duplicitní text) | `ToastOptions.TestId` → `page.getByTestId(testId + "-message")` | strict mode `getByText` už není potřeba, pokud host nastaví `TestId` |
| — (žádný BF shim; Tempo vlastní axe nálezy Fáze 11) | `TmMultiColumnComboBox` / `TmEntityPicker` / `TmTagPicker` ARIA naming + dark tokeny | **dopad na BF:** default DOM se mění (nové `aria-label` / `id`+`for` / `aria-controls` / `role=option` / `aria-multiselectable`); markup snapshot testy a selektory nad těmito vstupy zkontrolovat; dark override `--tm-bg-subtle` / `--tm-bg-hover` v BF CSS smazat (Tempo čte definované tokeny) |

N3–N7 (TmButton, `AsChild`, disabled pointer-events, sidebar aria-label, Agenda native button + `EventTemplate`) byly hotové už ve **2.16.0** — znovu neotevírat.

---

## 2. Migrace — ukázky kódu

Decision `BF-2.17-UPSTREAM-API` vyhrává. Žádné `RefreshSrc`, `ScrollToTimeMode`,
`TmAlert.ActionsAlignment`, `TmDialog.ShowChanged`, `UnreadCount` parametr.

### 2.1 StudioDialog → TmDialog / TmModal (N1)

Před (panel ručně, `labelDialog` po promote):

```razor
<div class="sad" data-bf-escape-close="true">
    <div class="sad__panel" role="dialog" aria-modal="true"
         aria-labelledby="@DialogTitleId" aria-describedby="@DescribedBy"
         data-testid="@TestId">
        …
    </div>
</div>
```

Po:

```razor
<TmDialog Show="@Show"
          Title="@Title"
          AriaDescribedBy="@DescribedBy"
          AriaLabelledBy="@DialogTitleId"
          DialogAttributes="@(new Dictionary<string, object> { ["data-testid"] = TestId! })"
          OnResult="OnClose"
          OnFocusRestored="OnFocusRestored">
    @ChildContent
</TmDialog>
```

- `AriaDescribedBy` jde **verbatim** na `TmFocusScope`. Tempo **neauto-id** `Message`.
- Unmatched `AdditionalAttributes` zůstávají na overlay. Test id na `role=dialog` **jen** přes `DialogAttributes`.
- Reserved keys v `DialogAttributes` se zahodí (warning): `role`, `aria-modal`, `tabindex`,
  `aria-labelledby`, `aria-describedby`, `data-restore-target`, `data-restore-focus`,
  `data-initial-focus`, `data-initial-focus-selector`, `data-tm-focus-trap-active`.
  `id` a `data-testid` přepíší; `class` se připojí.
- `DEC-UI-NATIVE-BUTTON-OVERLAY` (Active kvůli N1): po přechodu na TmDialog s nativními
  patičkovými `TmButton` ho **supersede** — N3 je ve 2.16.

TmDialog **má** `ShowChanged` od 2.19 (Fáze 8b, `MODAL-SHOWCHANGED`): dismissal-only
notifikace (`false` před `OnResult(false)` / `OnPromptResult(null)`). Tempo **nikdy**
nepřiřazuje `Show` a **nikdy** nevolá `ShowChanged(true)`. Host bez `@bind-Show` musí
stále shodit `Show = false` v `OnResult`/`OnClose`.

**Focus parametry TmDialog JSOU ve 2.17** (Fáze 10, amendment `BF-2.17-UPSTREAM-API` §13 —
stejné názvy a sémantika jako u `TmModal`): `InitialFocusTargetId` (`string?`, null drží
interní výchozí focus per `DialogType`), `InitialFocusSelector` (`string?`, při missu
fallback na `InitialFocusTargetId` a pak interní default), `RestoreFocus` (`bool`,
default `true`; `false` → `data-restore-focus="false"`) a `DialogRole` (`string?`, null
drží `IsDangerous ? "alertdialog" : "dialog"`). Při defaultu je DOM byte-identická s 2.16.
Díky tomu lze `StudioDialog` shell z velké části smazat — hostům stačí:

```razor
<TmDialog Show="@Show" Title="@Title"
          InitialFocusTargetId="@InitialFocusId"
          RestoreFocus="@RestoreFocus"
          OnResult="OnClose" OnFocusRestored="OnFocusRestored">
    @ChildContent
</TmDialog>
```

Z hostitelského shellu zůstává jen `Busy` (Tempo ho nenese — backlog, viz §3) a případné
`Drawer`/`Layered` knoby.

### 2.2 Focus restore (N2)

Před: `focusByIdAfterTrap(id)` / `focusSelectorAfterTrap(sel)` po unmountu.

Po:

```razor
<!-- Obvykle stačí vestavěné volby: RestoreFocusTargetId (s pozdním dohledáním po odmontování)
     nebo RestoreFocus="false" s nested hand-offem. -->
<TmModal Show="@Show" OnClose="HandleClose" RestoreFocusTargetId="row-42-actions">
    …
</TmModal>

<!-- OnFocusRestored jen pro host-specifické vedlejší efekty: -->
<TmModal Show="@Show" OnClose="HandleClose" OnFocusRestored="HandleFocusRestored">
    …
</TmModal>
```

```csharp
private Task HandleFocusRestored() =>
    JS.InvokeVoidAsync("bfFocusById", returnTargetId).AsTask(); // host helper
```

`OnFocusRestored` se volá **jednou** po close, **po** JS restore. Pokud trap
nepromoval (`ScopeActive` false), callback **nepadá**.

**Nested a pozdní restore jsou ve 2.17** (Fáze 10): vrstva zavřená s `RestoreFocus=false`
nad modal vrstvou předá fokus zbylému top modal trapu (poslední fokusovaný prvek → první
tab stop → root) — jen když je zavíraná vrstva sama modal; ne-modal vrstva staré chování
(nic) drží. Cíl `RestoreFocusTargetId`, který je v okamžiku `deactivate` odpojený nebo
ještě nevykreslený (řádek re-renderovaný až po zavření), se znovu vyřeší **jednou** uvnitř
omezeného settle okna (mikrotask + ~2 animační framy, max ~100 ms) a vyhraje nad openerem.
`focusByIdAfterTrap` / `focusByIdIntoViewAfterTrap` pro tyto scénáře **lze smazat**.

### 2.3 Nested overlay v modalu (N8)

Tempo **nereparentuje** `TmOverlayPanel` (`promote()` jen `showPopover()`). Trap
vlastní fokus přes `element.contains`. Dual-close na dimmed click je opravený
(`suppressNextOverlayClick`).

Create-modaly s native `<fieldset>` + `TmCheckbox` / `<select>` / `<input type=date>`
(UC-MCP-006, UC-DIS-013, UC-DIS-015) **můžou** přejít na `TmMultiSelect` / `TmSelect`
/ `TmDatePicker` uvnitř `TmModal` — to je hostitelská volba, ne chybějící Tempo API.
`ownedPopovers` **nemažte**, dokud BeautyFans reparentuje vlastní popup (viz §3).

### 2.4 TmChip 44 px hit

Před (`Calendar.razor.css`):

```css
.calendar-page ::deep .tm-chip__remove::after {
    content: "";
    position: absolute;
    left: 50%; top: 50%;
    inline-size: var(--tm-touch-target);
    block-size: var(--tm-touch-target);
    transform: translate(-50%, -50%);
}
```

Po:

```razor
<TmChip Label="@filter" Removable="true" RemoveHitArea="true" OnRemove="RemoveFilter" />
```

Default `RemoveHitArea` je **false** (glyph). Pressed+removable dává modifier i na
`.tm-chip__shell`. Žádný always-44, žádný `--tm-chip-remove-hit-size`.

### 2.5 TmAvatar image error

Před (`StudioAvatar.razor`): vlastní `<img @onerror>` + fallback `<TmAvatar Name>`.

Po:

```razor
<TmAvatar Name="@Name" Src="@Src" Alt="@EffectiveAlt" Size="@Size"
          ImageErrorFallback="true"
          OnImageError="OnAvatarError" />
```

- Default `ImageErrorFallback=true` **mění** 2.16 (broken-image glyph) → iniciály.
- Opt-out: `ImageErrorFallback="false"`.
- **Žádné `RefreshSrc`.** Nové `Src` v `OnParametersSet` resetuje error.
- Prerender `@onerror` Tempo nechytí.

### 2.6 Ikony

Před: `IconRegistry.Register("coins", …)` v `RegisterStudioIcons`.

Po: vestavěné `IconNames.Coins` (`"coins"`), `CreditCard`, `ImageOff`, `VideoOff`,
`Clapperboard`, `ShieldAlert`, `UserX`. `Register` stejného jména **přepíše** vestavěné
(aby stávající `RegisterStudioIcons` po upgrade nespadl na geometrii). `IIconProvider`
vestavěné **nepřepíše**. Po ověření `TmIcon` smažte `RegisterStudioIcons` + `AppIcons`,
nebo nechte `Register`, pokud chcete vlastní path.

### 2.7 Tokeny (dropdown, sidebar, dashboard, validation, alert)

**Validation summary** — smazat `theme.css:526-560`. Dark 2.17 čte `--tm-color-danger-*`.
Host, který matchoval staré `#fca5a5` / `rgba(220,38,38,.15)`, retargetuje tokeny.

**Sidebar active:**

```css
.studio-sidebar {
    --tm-sidebar-item-active-bg: var(--bf-rail-active-bg);
    --tm-sidebar-item-active-color: var(--bf-rail-active-text);
}
```

Smažte `::deep .tm-sidebar-nav-item-active > .tm-sidebar-nav-link { background/color }`.

**Dropdown always-44 na fine pointer** — Tempo default `--tm-dropdown-item-min-height: auto`
(coarse a sheet dál 44). Always-44 je **breaking** a **není** default. Buď:

```css
:root { --tm-dropdown-item-min-height: var(--tm-touch-target); }
```

nebo nechte `theme.css` `.tm-dropdown-item { min-height: var(--tm-touch-target); }` —
to je **host preference**, ne mezera Tempa.

**Dashboard výška** — globální `.tm-btn { height }` se **nemění**. Token
`--tm-dashboard-control-min-height` (default `auto`) na switcher/toolbar/empty.
Místo

```css
.sda ::deep .tm-btn,
.sda ::deep .tm-dashboard-switcher { height: auto; min-block-size: var(--tm-touch-target); }
```

stačí na kořeni dashboardu:

```css
.sda { --tm-dashboard-control-min-height: var(--tm-touch-target); }
```

Fine-pointer computed block size (38 px) je záměr. Host, který chce 44 **vždy**
(i mimo switcher), nechá height override — to není Tempo gap.

**Alert actions:** 2.17 má `align-items: center; flex-wrap: wrap`. Smažte
`ConnectAccounts` center override. **Phone `flex-direction: column`** na
`max-width: 29.9375rem` je host layout — Tempo `ActionsAlignment` **neexistuje**,
column wrap **nechte**.

### 2.8 Toast TestId

Před: `page.locator('.tm-toast-message')` kvůli duplicitě live regionu.

Po (host nastaví `TestId` při `Show`):

```csharp
Toasts.Show(new ToastOptions { Message = text, TestId = "studio-toast" });
```

```ts
await expect(page.getByTestId('studio-toast-message')).toHaveText(/uloženo/i);
```

Live region (`[data-toast-live]`) **zůstává** (F10-OVERLAY-TOAST-RERAISE).
`getByText` / `getByRole('status')` matchují dvakrát — to je záměr, ne bug.
Helper `toastMessage()` na `.tm-toast-message` může zůstat, dokud všechny `Show`
nedostanou `TestId`. `tempoDialog()` (role po promote) je **dokumentace selektoru**,
ne produktová mezera — `role`/`aria-modal` pořád až po promote.

### 2.9 Notification bell

Žádný parametr `UnreadCount`. `LoadNotificationsAsync` už nepřepisuje
`GetUnreadCountAsync`. Seznam dál `Take = 50`.

`AuthoritativeNotificationBell` nese **i** hub connection (SignalR tečka, live
region). To Tempo `TmNotificationBell` nemá — wrapper **nechte**, smažte jen
lokální count override, jakmile ověříte badge na `TmNotificationBell`.

### 2.10 Scheduler

Před: `scrollSchedulerToTime(hostTestId, totalMinutes)` po loadu.

Po:

```razor
<TmScheduler @ref="scheduler"
             ScrollToTime="@scrollTo"
             RescrollOnEventsLoaded="true"
             ShowResourceAvatars="false" />
```

```csharp
await scheduler.ScrollToTimeAsync();            // znovu ScrollToTime
await scheduler.ScrollToTimeAsync(new TimeSpan(9, 0, 0)); // jednorázově, parametr nemění
```

- **Žádný** `ScrollToTimeMode` enum.
- `RescrollOnEventsLoaded` default **false** (2.16 once-per-grid). `true` = jednou
  po prvním dokončeném `LoadEventsAsync` na klíč `(View, rangeStart, rangeEnd)`.
- **User-scroll guard (Fáze 12).** Scroll, který uživatel udělá **během** pending
  `LoadEventsAsync`, vyhraje: re-apply se přeskočí a klíč se považuje za obsloužený
  (nic ho neopakuje). Čerstvý klíč nejdřív resetuje marker (`resetUserScroll`), takže
  starý scroll nemůže blokovat nový klíč. Explicitní `ScrollToTimeAsync` platí vždy.
- Month/Agenda / no grid / JS disconnected = no-op. `TimelineScale=Days` scrolluje
  na sloupec dne, čas dne ignoruje.
- Compact toolbar 390: title už není v `.tm-scheduler-toolbar-nav`. Host CSS, které
  cílí title uvnitř nav, přepište na `.tm-scheduler-toolbar-title`.
- Agenda `EventTemplate` je od **2.16** (N7) — znovu neotevírat. Řádek je native
  `<button>` → template jen phrasing content.
- `Calendar.razor.css` wrap `.tm-scheduler-agenda-event` / `.calendar-event` na 390
  je **host content** (vlastní markup v template) — nenechte si ho splést s title wrap.

### 2.11 ARIA naming v overlay vstupech (Fáze 11, decision `OVERLAY-INPUTS-ARIA-NAMING`)

Žádný BeautyFans shim se nemáže — jde o Tempo vlastní axe nálezy (in-modal axe lane).
**Dopad na upgrade:** default DOM se mění, takže BF markup snapshot testy a selektory
nad těmito vstupy zkontrolovat:

- **`TmMultiColumnComboBox`** — trigger `role=combobox` dostává `aria-label`
  (`AriaLabel` → `Placeholder` → lokalizovaný fallback, nový opt-in parametr `AriaLabel`)
  a `aria-controls` na panel (jen když je otevřený). Header wash a row hover čtou
  definované dark tokeny (`--tm-bg-surface-secondary` / `--tm-color-surface-hover`) —
  BF override čtou `--tm-bg-subtle` / `--tm-bg-hover` (nedefinované aliasy) smažte.
- **`TmEntityPicker`** — label renderuje `for` na input `id`, input má `aria-controls`
  (jen otevřený), dropdown panel je pojmenovaný `Label` → `Placeholder` → lokalizovaný
  `TmEntityPicker_DropdownTitle`.
- **`TmTagPicker`** — řádky panelu mají `role=option` + `aria-selected="false"`, listbox
  deklaruje `aria-multiselectable="true"` a je pojmenovaný; "+" trigger má localized
  `aria-label`. **Známá mezera:** s `AllowCreate=true` zůstávají search input a create row
  uvnitř `role=listbox` (axe `aria-required-children`) — backlog Tempa, ne BF úkol.

---

## 3. Co musí zůstat (BeautyFans-side / neneseno v 2.17)

| Shim | Proč zůstává |
|---|---|
| `ownedPopovers` / `dialogContains` (`dom.js:339`) | Tempo nested overlay **zůstává descendant** modal tree. Helper je pro **reparentovaný** popup. Bez RED, kde Tempo panel opustí strom, žádné `data-tm-owner`. |
| `installDialogEscape` větev `aria-busy=true` | `TmModal`/`TmDialog` **nikdy** nenesou `aria-busy`. Busy/verifying lock je host (`StudioDialog.Busy`). Nepřidávat Escape lock do Tempa; `Busy` parametr je backlog Tempa `51eac52c-5f21-4639-8d8f-9e0f146e5216`. |
| `StudioDialog` jako shell — zůstává jen `Busy` (a případné `Drawer`/`Layered` knoby) | Focus parametry (`InitialFocusTargetId` / `InitialFocusSelector` / `RestoreFocus` / `DialogRole`) TmDialog **dodány ve 2.17** (Fáze 10, §13) — shell lze z velké části smazat. `Busy` (aria-busy + Escape veto) Tempo nenese — backlog Tempa `51eac52c-5f21-4639-8d8f-9e0f146e5216`. |
| `ShowChanged` / `@bind-Show` | **Superseded ve 2.19** (`MODAL-SHOWCHANGED`). Dismissal-only `ShowChanged(false)` před `OnResult`/`OnClose`. Tempo nikdy nepřiřazuje `Show`. |
| SubscribeModal overlay click nezavírá | Tempo demo overlay click **zelený**. Příčina: BeautyFans CSS / top-layer hit-test, ne chybějící C# handler. |
| `installDialogMoveTracking` | Host tracking vlastního shellu (`.sad`), ne Tempo API. |
| Create-modaly native `<fieldset>`/`<select>`/`<input type=date>` | Host volba. Tempo OverlayPanel-in-modal je green; přechod na Tm* je samostatný BF úkol. |
| `theme.css` always-44 `.tm-dropdown-item` | Tempo default `auto`. Always-44 = host preference. |
| `StudioDashboard` `height: auto` na **všech** `.tm-btn` (ne jen switcher) | Token kryje switcher/toolbar/empty. Globální `.tm-btn` height 2.17 nemění. |
| `ConnectAccounts` column wrap alert actions na telefonu | Tempo jen center+wrap. Žádný `ActionsAlignment`. |
| `AuthoritativeNotificationBell` hub chrome | Unread bug je opravený; SignalR tečka je BF. |
| `tempoDialog()` helper | Role pořád až po promote (ARIA v prvním renderu je backlog Tempa `605972e5-57bd-4363-9b00-6d71160ff9bf`). Helper je E2E selektor, ne shim produktu. |
| `Calendar` wrap vlastního `.calendar-event` na 390 | Host template, ne Tempo toolbar. |
| `PostGroupReview` `--tm-scheduler-timeline-resource-width` / `--tm-scheduler-timeline-day-width` | Host layout (7 sloupců do 1440). Tempo tokeny existují; hodnoty jsou BF. |
| TmContextMenuItem Enter WASM | Tempo demo green; původní repro byl špatný test (wrapper click, nescopovaný menuitem). Žádný product fix. |

Carry-forward z tohoto plánu (neřešit v BF upgrade, dokud Tempo neneslo):

- `ownedPopovers` / reparentovaný popup (`data-tm-owner` zamítnuto bez RED) — helper zůstává.
- `installDialogEscape` větev `aria-busy=true` — Tempo `TmModal`/`TmDialog` nikdy
  nenese `aria-busy`; `Busy` parametr je backlog Tempa `51eac52c-5f21-4639-8d8f-9e0f146e5216`.
- Context menu Enter Space + Server + Auto + item otevírající TmDialog — jen pokud některá lane znovu zčervená.

Backlog Tempa po 2.17 (odkazy pro BF plánování):

- ARIA v prvním renderu (role/aria-modal před promote): `605972e5-57bd-4363-9b00-6d71160ff9bf`.
- `Busy` u TmDialog/TmModal: `51eac52c-5f21-4639-8d8f-9e0f146e5216`.
- Debug diagnostika EventTemplate (Agenda): `dbb36a67-2397-4758-9261-452d7dd259b3`.
- Popover v popoveru v modalu: `e471b558-db3d-4ade-8937-707071cfd985`.
- TmTagPicker `AllowCreate` — search/create row uvnitř `role=listbox`: `5e00e4e6-7c70-4af9-8e3a-2f951beaf1d8`.

---

## 4. Breaking / Migration (dopad na BeautyFans)

Z [CHANGELOG.md](../CHANGELOG.md) `## 2.17.0`:

1. **TmAvatar** — vadné `Src` defaultně schová `<img>` a ukáže iniciály. Opt-out `ImageErrorFallback="false"`.
2. **TmIcon** — `IconRegistry.Register("search", …)` teď přepíše vestavěné; `IIconProvider` ne.
3. **TmValidationSummary dark** — pryč `#fca5a5` / rgba overlay; čte `--tm-color-danger-*`.
4. **Compact scheduler toolbar DOM** — title mimo `[data-tm-group=navigation]`; nový wrapper `.tm-scheduler-toolbar-compact-controls`.

Aditivní (byte-identical při defaultu): `AriaDescribedBy` / `AriaLabelledBy` / `DialogAttributes`,
`OnFocusRestored`, `RemoveHitArea`, `ShowResourceAvatars=true`, `RescrollOnEventsLoaded=false`
(user-scroll guard Fáze 12 součástí), `TmDialog` focus parametry §13 (`InitialFocusTargetId` /
`InitialFocusSelector` / `RestoreFocus` / `DialogRole`), `ToastOptions.TestId`, CSS hooky s
defaultem dnešní computed hodnoty.

**Mění default DOM (ne API)** — zkontrolovat BF markup snapshot testy a selektory: ARIA naming
v `TmMultiColumnComboBox` / `TmEntityPicker` / `TmTagPicker` (nové `aria-label`, `id`+`for`,
`aria-controls`, `role=option`, `aria-multiselectable` — viz §2.11); dark tokeny
`--tm-bg-surface-secondary` / `--tm-color-surface-hover` místo nedefinovaných aliasů.

---

## 5. Checklist Ownera BeautyFans (mimo tento plán)

1. Bump `Directory.Packages.props` `Tempo.Blazor*` **2.16.0 → 2.17.0** (až bude nupkg na nuget.org — tag/publish dělá moderator Tempa, ne tento agent).
2. Smazat řádky z tabulky §1; nechat §3.
3. Aktualizovat `docs/plan7/tempo-handoff.md`: N1, N2, N8 **uzavřené ve 2.17.0**.
4. `DEC-TEMPO-2.16.0` → `DEC-TEMPO-2.17.0`.
5. Supersede `DEC-UI-NATIVE-BUTTON-OVERLAY`, pokud po migraci StudioDialog už není důvod.
6. Manual remaining BeautyFans plánu 17 (`96207bad`, `a1a3cd8e`, `566667cd`) uzavírá **Owner BeautyFans**, ne plán Tempo 2.17.

---

## 6. Odkazy

- Inventura: [beautyfans-upstream-2.17-inventory.md](beautyfans-upstream-2.17-inventory.md)
- Overlay kontrakt: [overlays.md](overlays.md), [focus-scope-migration.md](focus-scope-migration.md)
- Scheduler: [scheduler.md](scheduler.md)
- Toast testing: [toast.md](toast.md), [data-testid-convention.md](data-testid-convention.md)
- CHANGELOG 2.17.0: [CHANGELOG.md](../CHANGELOG.md)
