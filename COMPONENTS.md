# Tempo.Blazor - Dokumentace komponent

Kompletní přehled všech komponent knihovny Tempo.Blazor, jejich parametrů, příkladů použití a validace formulářů.

Sdílený základ redesignu (tokeny, rozvržení, bottom sheet, překryvy, editor shell, přetečení toolbaru, pointer drag, plurály a relativní čas) mapuje [docs/redesign-foundation.md](docs/redesign-foundation.md); každá smlouva má vlastní dokument, tato stránka je jen odkazuje.

---

## Obsah

1. [Tlačítka (Buttons)](#tlačítka) — TmButton, TmSplitButton, TmCopyButton
2. [Textové vstupy (Inputs)](#textové-vstupy) — TmTextInput, TmTextArea, TmNumberInput, TmSearchInput, TmEntityPicker, TmUserPicker, TmExpressionEditor, TmPasswordStrengthIndicator, TmOtpInput
3. [Výběrové komponenty (Select, Dropdown)](#výběrové-komponenty) — TmSelect, TmMultiSelect, TmDropdown, TmFilterableDropdown
4. [Přepínače a checkboxy](#přepínače-a-checkboxy) — TmCheckbox, TmToggle, TmRadioGroup, TmRadio
5. [Datové zobrazení (Data Display)](#datové-zobrazení) — TmBadge, TmCard, TmAccordion, TmChip, TmChipGroup, TmChangeDiff, TmEmptyState, TmStatCard, TmKanbanBoard, TmMultiViewList
6. [Zpětná vazba (Feedback)](#zpětná-vazba) — TmAlert, TmModal, TmDialog, TmTooltip, TmSpinner, TmPopover, TmToastContainer, TmNotificationBell, TmProgressBar, TmSkeleton
7. [Overlay](#overlay) — TmOverlayPanel
8. [Navigace](#navigace) — TmTabs, TmTabPanel, TmContextMenu, TmNavigationGuard, TmScrollSpyNav
9. [Ikony a avatary](#ikony-a-avatary) — TmIcon, TmAvatar, TmAvatarGroup
10. [Pickery (datum, čas)](#pickery) — TmDatePicker, TmDateRangePicker, TmDateTimePicker, TmDateTimeRangePicker, TmTimePicker, TmTimeSelector, TmTimeInput, TmTimeRangePicker, TmCalendarView
11. [Formuláře a validace](#formuláře-a-validace) — TmFormField, TmValidatedField, TmValidationSummary, TmFormValidationMessage, TmInlineEdit, TmFormSection, TmFormRow, TmDynamicFormRenderer
12. [DataTable](#datatable) — TmDataTable, TmDataTableColumn, TmPagination, TmColumnPicker, TmViewManager, TmFilterBuilder, TmFilterChip, TmBulkActionBar
13. [Spreadsheet](#spreadsheet) — TmSpreadsheet
14. [Layout](#layout) — TmDrawer, TmSidebar, TmTopBar, TmBreadcrumbs, TmCommandPalette, TmSection, TmKeyboardShortcutsHelp
15. [Soubory a přílohy](#soubory-a-přílohy) — TmFileDropZone, TmAttachmentManager, TmPdfViewer, TmPdfAnnotator
16. [Galerie](#galerie) — TmImageGallery, TmLightbox
17. [Import/Export](#importexport) — TmExportOptions, TmImportWizard, TmImportPreview
18. [Grafy](#grafy) — TmChart, TmStockChart, TmSparkline, TmGauge
19. [Tagy](#tagy) — TmTagPicker
20. [Timeline](#timeline) — TmTimeline
21. [Toolbar](#toolbar) — TmToolbar, TmToolbarButton, TmToolbarDivider, TmFormActionBar
22. [TreeView](#treeview) — TmTreeView
23. [Scheduler](#scheduler) — TmScheduler, TmGantt, TmGanttPortfolio, TmGanttWorkloadView
24. [Dashboard](#dashboard) — TmDashboard
25. [Workflow](#workflow) — TmStepper, TmWorkflowDesignerCanvas, TmWorkflowPropertiesPanel, TmWorkflowToolbox, TmWorkflowMinimap
26. [Activity](#activity-komentáře-přílohy-rich-editor) — TmActivityLog, TmActivityComments, TmActivityAttachments, TmActivityTimeline, TmRichEditorFull, TmRichEditorSimple, TokenAutocomplete
27. [AI Tools](#ai-tools) — TmAIPrompt
28. [Podpisové komponenty](#podpisové-komponenty) — TmDocumentPageViewer, TmSigningFieldOverlay, TmSignatureCapture, TmConditionBuilder, TmFormulaBuilder, TmRecipientRoleEditor, TmSigningFieldEditorPanel, TmPdfTemplateDesigner, signing steps, TmSigningFormRunner, TmSigningCompletionPanel, TmSubmissionStatusTimeline, TmShareLinkPanel, TmPdfSignatureVerification, TmAuditTrailViewer
29. [Chat](#chat) — TmChat, TmChatBubble, TmTypedChat
30. [Validace formulářů - kompletní příklady](#validace-formulářů---kompletní-příklady)
31. [Knihovna dokumentů](#knihovna-dokumentů-document-library) — ITempoDocumentLibraryProvider, TmDocumentOpenDialog, ITempoDocumentChangeNotifier, NotionEditor insert-existing, MCP
32. [Reporting](#reporting) — TmReportViewer, TmReportParameterPanel, TmReportExplorer, TmReportDesigner
33. [Modeling](#modeling) — TmModelingEditor a panely balíčku Tempo.Blazor.Modeling
34. [Přehled enumů](#přehled-enumů)
35. [Design Token System](#design-token-system)
35. [Diagram Editor](#diagram-editor)
36. [Email Templates](#email-templates) — TmEmailTemplateEditor, TmEmailTemplatePreview, TmEmailTemplateToolbox, TmEmailTemplateCanvas, TmEmailPropertyPanel, TmEmailImportDialog, TmEmailExportDialog, TmEmailValidationPanel, TmEmailItemDialog, TmEmailTableCellDialog, TmEmailObjectFields a podobory
37. [Notion Editor](#notion-editor) — TmNotionEditor, shell, komentáře, databázové pohledy

---

## Tlačítka

### TmButton

Univerzální tlačítko s variantami, velikostmi a ikonami.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Type` | `ButtonType` | `Button` | HTML typ: `Button`, `Submit`, `Reset` |
| `Variant` | `ButtonVariant` | `Primary` | Vizuální styl: `Primary`, `Secondary`, `Ghost`, `Danger`, `Outline`, `Link`, `Default` |
| `Size` | `ButtonSize` | `Md` | Velikost: `Xs`, `Sm`, `Md`, `Lg` |
| `Icon` | `string?` | `null` | Název ikony (z `IconNames`) |
| `IconRight` | `bool` | `false` | Ikona vpravo od textu |
| `IsLoading` | `bool` | `false` | Zobrazí spinner a zakáže tlačítko |
| `LoadingText` | `string?` | `null` | Text zobrazený místo obsahu při `IsLoading=true` |
| `Disabled` | `bool` | `false` | Zakáže tlačítko |
| `Block` | `bool` | `false` | Roztáhne na celou šířku |
| `TabIndex` | `int` | `0` | Tab pořadí |
| `AriaLabel` | `string?` | `null` | ARIA popis |
| `OnClick` | `EventCallback` | — | Handler kliknutí |
| `ChildContent` | `RenderFragment?` | `null` | Obsah tlačítka |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-btn` | Root třída tlačítka |
| `tm-btn-primary` / `tm-btn-secondary` / `tm-btn-ghost` / `tm-btn-danger` / `tm-btn-outline` / `tm-btn-link` / `tm-btn-default` | Varianta |
| `tm-link-button` | Samostatné tlačítko vypadající jako odkaz — BEZ `tm-btn`. Nese vlastní reset (`border: none`, `background: none`, `font-size: inherit`), který `tm-btn-link` mít nesmí: varianta `tm-btn` si drží svůj 1px box a písmo velikostní třídy. |
| `tm-btn-xs` / `tm-btn-sm` / `tm-btn-md` / `tm-btn-lg` | Velikost |
| `tm-btn-block` | Celá šířka |

#### Příklady

```razor
@* Základní tlačítko *@
<TmButton OnClick="HandleClick">Uložit</TmButton>

@* Všechny varianty *@
<TmButton Variant="ButtonVariant.Primary" OnClick="Save">Primární</TmButton>
<TmButton Variant="ButtonVariant.Secondary" OnClick="Cancel">Sekundární</TmButton>
<TmButton Variant="ButtonVariant.Ghost" OnClick="Cancel">Ghost</TmButton>
<TmButton Variant="ButtonVariant.Danger" OnClick="Delete">Smazat</TmButton>
<TmButton Variant="ButtonVariant.Outline" OnClick="Edit">Outline</TmButton>
<TmButton Variant="ButtonVariant.Link" OnClick="Navigate">Odkaz</TmButton>

@* Velikosti *@
<TmButton Size="ButtonSize.Xs">Extra malé</TmButton>
<TmButton Size="ButtonSize.Sm">Malé</TmButton>
<TmButton Size="ButtonSize.Md">Střední</TmButton>
<TmButton Size="ButtonSize.Lg">Velké</TmButton>

@* S ikonou *@
<TmButton Icon="@IconNames.Plus" OnClick="Add">Přidat</TmButton>
<TmButton Icon="@IconNames.Trash" IconRight="true" Variant="ButtonVariant.Danger">Smazat</TmButton>

@* Loading stav *@
<TmButton IsLoading="_isSaving" OnClick="Save">Uložit</TmButton>

@* Loading stav s vlastním textem *@
<TmButton IsLoading="_isSaving" LoadingText="Ukládám..." OnClick="Save">Uložit</TmButton>

@* Zakázané *@
<TmButton Disabled="true">Nelze kliknout</TmButton>

@* Block (celá šířka) *@
<TmButton Block="true" Variant="ButtonVariant.Primary">Celá šířka</TmButton>

@* Submit ve formuláři *@
<EditForm Model="_model" OnValidSubmit="Submit">
    <TmButton Type="ButtonType.Submit" Variant="ButtonVariant.Primary">Odeslat</TmButton>
    <TmButton Type="ButtonType.Reset" Variant="ButtonVariant.Ghost">Reset</TmButton>
</EditForm>

@* Ikona bez textu (icon-only) *@
<TmButton Icon="@IconNames.Edit" AriaLabel="Upravit" Variant="ButtonVariant.Ghost" />
```

### TmSplitButton

Tlačítko s rozbalovací nabídkou akcí.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-split-button` | Root |
| `tm-split-button--primary` / `--secondary` / `--danger` | Varianta |
| `tm-split-button--xs` / `--sm` / `--lg` | Velikost |
| `tm-split-button--disabled` | Zakázáno |
| `tm-split-button__primary` / `__toggle` / `__dropdown` | Části |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Text` | `string` | — | Text primárního tlačítka (povinný) |
| `OnClick` | `EventCallback` | — | Klik na primární tlačítko |
| `Variant` | `ButtonVariant` | `Primary` | Vizuální styl |
| `Size` | `ButtonSize?` | `null` | Velikost |
| `Disabled` | `bool` | `false` | Zakázáno |
| `IsLoading` | `bool` | `false` | Loading stav |
| `ChildContent` | `RenderFragment` | — | Položky dropdown menu |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmSplitButton Text="Uložit" OnClick="Save">
    <TmDropdownItem OnSelect="SaveAndClose">Uložit a zavřít</TmDropdownItem>
    <TmDropdownItem OnSelect="SaveAsNew">Uložit jako nový</TmDropdownItem>
    <TmDropdownItem OnSelect="SaveAsDraft">Uložit jako koncept</TmDropdownItem>
</TmSplitButton>

<TmSplitButton Text="Export" Variant="ButtonVariant.Secondary" OnClick="ExportDefault">
    <TmDropdownItem OnSelect="ExportCsv">Export CSV</TmDropdownItem>
    <TmDropdownItem OnSelect="ExportExcel">Export Excel</TmDropdownItem>
    <TmDropdownItem OnSelect="ExportPdf">Export PDF</TmDropdownItem>
</TmSplitButton>
```

### TmCopyButton

Tlačítko pro kopírování textu do schránky.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-copy-button` | Root |
| `tm-copy-button--copied` | Stav po zkopírování |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Text` | `string` | **povinný** | Text ke kopírování |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže tlačítko |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmCopyButton Text="https://example.com/api/token/abc123" />
<TmCopyButton Text="@_generatedCode" Class="ml-2" />
```

---

## Textové vstupy

### TmTextInput

Jednořádkový textový vstup s podporou ikon, validace a pomocného textu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-input-wrapper` | Root obal |
| `tm-input-container` | Kontejner inputu s ikonami |
| `tm-input` | Samotný `<input>` element |
| `tm-input-label` | Label |
| `tm-input-left-icon` / `tm-input-right-icon` | Ikony |
| `tm-input-help-text` | Pomocný text |
| `tm-input-error-message` | Chybová zpráva |
| `tm-input-disabled` / `tm-input-readonly` | Stavy |
| `tm-input-error` / `tm-input-valid` | Validační stavy |
| `tm-input-with-left-icon` / `tm-input-with-validation-icon` | Modifikátory layoutu |
| `tm-input-validation-icon` / `tm-input-validation-success` / `tm-input-validation-error` | Validační ikony |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | Aktuální hodnota |
| `ValueChanged` | `EventCallback<string>` | — | Událost změny hodnoty |
| `Label` | `string?` | `null` | Popisek nad vstupem |
| `Placeholder` | `string?` | `null` | Placeholder text |
| `Error` | `string?` | `null` | Chybová zpráva (červený styl) |
| `HelpText` | `string?` | `null` | Pomocný text pod vstupem |
| `LeftIcon` | `string?` | `null` | Ikona vlevo |
| `RightIcon` | `string?` | `null` | Ikona vpravo |
| `Type` | `string` | `"text"` | HTML typ: `text`, `email`, `password`, `url`, `tel` |
| `Id` | `string` | auto | HTML id |
| `Disabled` | `bool` | `false` | Zakázaný vstup |
| `ReadOnly` | `bool` | `false` | Pouze ke čtení |
| `Required` | `bool` | `false` | Povinné pole (hvězdička) |
| `TabIndex` | `int` | `0` | Tab pořadí |
| `AutoFocus` | `bool` | `false` | Automatický focus při renderování |
| `ShowValidationIcons` | `bool` | `false` | Zobrazit ikony validace (✓/✗) |
| `IsValid` | `bool?` | `null` | Stav validace: `true` = zelená, `false` = červená, `null` = neutrální |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AutoComplete` | `string?` | `null` | HTML autocomplete atribut: `on`, `off`, `email`, `name`, `username`, `new-password`, `current-password`, ... |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy (např. `autocorrect`, `spellcheck`, `inputmode`) |
| `OnKeyDown` | `EventCallback<KeyboardEventArgs>` | — | Stisk klávesy |
| `OnKeyUp` | `EventCallback<KeyboardEventArgs>` | — | Uvolnění klávesy |
| `OnKeyPress` | `EventCallback<KeyboardEventArgs>` | — | Stisk znaku |
| `OnFocus` | `EventCallback<FocusEventArgs>` | — | Získání focusu |
| `OnBlur` | `EventCallback<FocusEventArgs>` | — | Ztráta focusu |

#### Příklady

```razor
@* Základní *@
<TmTextInput @bind-Value="_name" Label="Jméno" Placeholder="Zadejte jméno" />

@* S ikonami *@
<TmTextInput @bind-Value="_email" Label="Email" Type="email"
    LeftIcon="@IconNames.Mail" Placeholder="user@example.com" />

<TmTextInput @bind-Value="_search" Placeholder="Hledat..."
    LeftIcon="@IconNames.Search" RightIcon="@IconNames.X" />

@* S pomocným textem *@
<TmTextInput @bind-Value="_username" Label="Uživatelské jméno"
    HelpText="Minimálně 3 znaky, bez speciálních znaků" />

@* S chybou *@
<TmTextInput @bind-Value="_email" Label="Email"
    Error="@(_email.Length == 0 ? "Email je povinný" : null)" />

@* S validačními ikonami *@
<TmTextInput @bind-Value="_username" Label="Uživatel"
    ShowValidationIcons="true"
    IsValid="@(_username.Length >= 3 ? true : _username.Length == 0 ? null : false)"
    Error="@(_username.Length > 0 && _username.Length < 3 ? "Min. 3 znaky" : null)" />

@* Povinné, zakázané, readonly *@
<TmTextInput @bind-Value="_name" Label="Jméno" Required="true" />
<TmTextInput @bind-Value="_id" Label="ID" Disabled="true" />
<TmTextInput @bind-Value="_code" Label="Kód" ReadOnly="true" />

@* Password *@
<TmTextInput @bind-Value="_password" Label="Heslo" Type="password" />

@* S klávesovými událostmi *@
<TmTextInput @bind-Value="_search" Placeholder="Hledat (Enter)"
    OnKeyDown="@(e => { if (e.Key == "Enter") Search(); })" />

@* Autofocus *@
<TmTextInput @bind-Value="_first" Label="První pole" AutoFocus="true" />

@* S AutoComplete (automatické doplňování) *@
<TmTextInput @bind-Value="_email" Label="Email" Type="email" AutoComplete="email" />
<TmTextInput @bind-Value="_password" Label="Heslo" Type="password" AutoComplete="new-password" />
<TmTextInput @bind-Value="_username" Label="Uživatelské jméno" AutoComplete="username" />
<TmTextInput @bind-Value="_firstName" Label="Jméno" AutoComplete="given-name" />
<TmTextInput @bind-Value="_lastName" Label="Příjmení" AutoComplete="family-name" />
<TmTextInput @bind-Value="_phone" Label="Telefon" Type="tel" AutoComplete="tel" />

@* S AdditionalAttributes (další HTML atributy) *@
<TmTextInput @bind-Value="_search" Label="Hledat"
    AdditionalAttributes="@(new() { ["autocorrect"] = "off", ["spellcheck"] = "false" })" />

@* Kombinace AutoComplete a AdditionalAttributes *@
<TmTextInput @bind-Value="_username" Label="Uživatelské jméno"
    AutoComplete="username"
    AdditionalAttributes="@(new() { ["autocorrect"] = "off", ["autocapitalize"] = "none" })" />
```

### TmTextArea

Víceřádkové textové pole.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-input-wrapper` | Root obal |
| `tm-textarea` | Samotný `<textarea>` element |
| `tm-input-label` | Label |
| `tm-input-error-message` | Chybová zpráva |
| `tm-input-disabled` / `tm-input-error` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | Aktuální hodnota |
| `ValueChanged` | `EventCallback<string>` | — | Událost změny |
| `Label` | `string?` | `null` | Popisek |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Error` | `string?` | `null` | Chybová zpráva |
| `Rows` | `int` | `3` | Počet viditelných řádků |
| `MaxLength` | `int?` | `null` | Maximální počet znaků |
| `Disabled` | `bool` | `false` | Zakázáno |
| `TabIndex` | `int` | `0` | Tab pořadí |
| `Id` | `string` | auto | HTML id |
| `Immediate` | `bool` | `false` | Když `true`, vyvolá `ValueChanged` při každém stisku klávesy místo při blur |
| `AutoComplete` | `string?` | `null` | HTML autocomplete atribut: `on`, `off` |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
@* Základní *@
<TmTextArea @bind-Value="_description" Label="Popis" Placeholder="Zadejte popis..." />

@* Více řádků *@
<TmTextArea @bind-Value="_notes" Label="Poznámky" Rows="6" />

@* S limitem znaků *@
<TmTextArea @bind-Value="_bio" Label="Bio" MaxLength="500"
    HelpText="@($"{_bio.Length}/500 znaků")" />

@* S chybou *@
<TmTextArea @bind-Value="_comment" Label="Komentář"
    Error="@(_comment.Length == 0 ? "Komentář je povinný" : null)" />

@* Okamžitá aktualizace při psaní (Immediate) *@
<TmTextArea @bind-Value="_search" Label="Hledat" Immediate="true"
    Placeholder="Výsledky se filtrují při psaní..." />
```

### TmNumberInput

Číselný vstup s tlačítky +/- a podporou min/max.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-input-wrapper` | Root obal |
| `tm-number-input` | Kontejner |
| `tm-number-input__input` | Input element |
| `tm-number-input__increment` / `__decrement` | +/- tlačítka |
| `tm-number-input__prefix` / `__suffix` | Prefix/suffix |
| `tm-number-input--disabled` / `--error` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `int?` | `null` | Aktuální hodnota |
| `ValueChanged` | `EventCallback<int?>` | — | Událost změny |
| `Min` | `int?` | `null` | Minimální hodnota |
| `Max` | `int?` | `null` | Maximální hodnota |
| `Step` | `int` | `1` | Krok inkrementace |
| `Label` | `string?` | `null` | Popisek; renderuje se s `for` mířícím na vstup |
| `Id` | `string` | generované | `id` vstupu; odvozují se od něj i `id` chybové (`{Id}-error`) a nápovědné (`{Id}-help`) hlášky |
| `Required` | `bool` | `false` | Hvězdička na popisku (`tm-input-label-required`) + `required` a `aria-required` na vstupu |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Error` | `string?` | `null` | Chybová zpráva |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Disabled` | `bool` | `false` | Zakázáno |
| `ShowButtons` | `bool` | `true` | Zobrazit +/- tlačítka |
| `Prefix` | `string?` | `null` | Prefix (např. "$") |
| `Suffix` | `string?` | `null` | Suffix (např. "Kč") |
| `AutoComplete` | `string?` | `null` | HTML autocomplete atribut: `on`, `off` |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
@* Základní *@
<TmNumberInput @bind-Value="_quantity" Label="Množství" />

@* S rozsahem *@
<TmNumberInput @bind-Value="_age" Label="Věk" Min="0" Max="120" />

@* S krokem *@
<TmNumberInput @bind-Value="_price" Label="Cena" Step="100" Min="0" Max="10000" />

@* S prefixem/suffixem *@
<TmNumberInput @bind-Value="_amount" Label="Částka" Prefix="$" />
<TmNumberInput @bind-Value="_days" Label="Počet dnů" Suffix="dnů" />

@* Bez tlačítek *@
<TmNumberInput @bind-Value="_code" Label="Kód" ShowButtons="false" Placeholder="Zadejte kód" />

@* S validací *@
<TmNumberInput @bind-Value="_count" Label="Počet"
    Error="@(_count is null ? "Povinné pole" : _count < 1 ? "Min. 1" : null)" />
```

### TmSearchInput

Vyhledávací vstup s debounce.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-input-wrapper` | Root obal |
| `tm-input-container` / `tm-input` | Input |
| `tm-input-left-icon` / `tm-search-clear` | Ikony |
| `tm-input-disabled` / `tm-input-search` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | Aktuální hledaný text |
| `ValueChanged` | `EventCallback<string>` | — | Událost změny (po debounce) |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Disabled` | `bool` | `false` | Zakázáno |
| `DebounceMs` | `int` | `300` | Zpoždění v ms |
| `AutoComplete` | `string?` | `"off"` | HTML autocomplete atribut (výchozí `off` pro search) |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmSearchInput @bind-Value="_searchText" Placeholder="Hledat..." DebounceMs="500" />

<TmSearchInput @bind-Value="_filter" Placeholder="Filtrovat záznamy..." Disabled="_isLoading" />
```

### TmEntityPicker\<TItem, TValue\>

Picker pro výběr entity s asynchronním vyhledáváním.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-entity-picker` | Root |
| `tm-entity-picker--disabled` | Zakázáno |
| `tm-entity-picker__input-wrapper` / `__input` / `__search-icon` | Input |
| `tm-entity-picker__dropdown` / `__option` / `__no-results` / `__loading` | Dropdown |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `TValue` | — | Vybraná hodnota |
| `ValueChanged` | `EventCallback<TValue>` | — | Událost změny |
| `SearchProvider` | `Func<string, Task<IEnumerable<TItem>>>` | **povinný** | Asynchronní vyhledávání |
| `ValueSelector` | `Func<TItem, TValue>` | **povinný** | Extrakce hodnoty |
| `DisplaySelector` | `Func<TItem, string>` | **povinný** | Extrakce textu |
| `Label` | `string?` | `null` | Popisek |
| `Placeholder` | `string?` | `null` | Placeholder |
| `MinSearchLength` | `int` | `2` | Min. znaků pro spuštění hledání |
| `Debounce` | `int` | `300` | Debounce v ms |
| `Error` | `string?` | `null` | Chybová zpráva |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Výběr zákazníka *@
<TmEntityPicker TItem="Customer" TValue="int"
    @bind-Value="_customerId"
    SearchProvider="SearchCustomers"
    ValueSelector="@(c => c.Id)"
    DisplaySelector="@(c => $"{c.Name} ({c.Email})")"
    Label="Zákazník"
    Placeholder="Hledejte zákazníka..."
    MinSearchLength="2" />

@code {
    private async Task<IEnumerable<Customer>> SearchCustomers(string query)
        => await CustomerService.SearchAsync(query);
}

@* Výběr produktu *@
<TmEntityPicker TItem="Product" TValue="string"
    @bind-Value="_productCode"
    SearchProvider="SearchProducts"
    ValueSelector="@(p => p.Code)"
    DisplaySelector="@(p => p.Name)"
    Label="Produkt"
    Error="@(_productCode is null ? "Vyberte produkt" : null)" />
```

### TmUserPicker\<TUser\>

Generický picker uživatelů/entit s debounced zrušitelným vyhledáváním, výběrem přes pointerdown (registruje se dřív než blur zavře nabídku) a klávesnicovou navigací. Bez závislosti na LDAP/AD — volající dodává vlastní `SearchProvider`/`ResolveProvider`.

**Klíčové pravidlo:** `SearchProvider`/`ResolveProvider` vrací `TmPickerFetchState` (`Ok` / `Empty` / `Transient`). Komponenta tyto tři stavy renderuje ODLIŠNĚ — transientní chyba (síť, timeout) se nikdy nezamění s tichým „žádné výsledky". Komponenta sama neprovádí retry smyčku; to je odpovědnost volajícího uvnitř provideru.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-user-picker` | Root |
| `tm-user-picker--disabled` | Zakázáno |
| `tm-user-picker__selected` / `__selected-display` / `__selected-login` | Vybraná hodnota |
| `tm-user-picker__clear` | Tlačítko zrušení výběru |
| `tm-user-picker__search` / `__input` | Vyhledávací pole |
| `tm-user-picker__results` / `__result-item` / `__result-item--active` | Dropdown výsledků |
| `tm-user-picker__results--floating` | Nabídka mimo tok (`FloatingMenu`), pozicovaná skriptem proti vstupu |
| `tm-user-picker__loading` / `__no-results` | Stavy `Ok` (prázdno) / načítání |
| `tm-user-picker__transient` / `__retry` | Stav `Transient` s tlačítkem opakování |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string?` | `null` | Identifikátor vybrané hodnoty (login) |
| `ValueChanged` | `EventCallback<string?>` | — | Změna výběru (`null` při zrušení) |
| `SearchProvider` | `Func<string, CancellationToken, Task<TmPickerSearchResult<TUser>>>` | **povinný** | Debounced vyhledávání |
| `ResolveProvider` | `Func<string, CancellationToken, Task<TmPickerResolveResult<TUser>>>` | **povinný** | Dotažení entity podle `Value` |
| `ValueSelector` | `Func<TUser, string>` | **povinný** | Extrakce identifikátoru |
| `DisplaySelector` | `Func<TUser, string>` | **povinný** | Extrakce zobrazovaného textu |
| `AvatarNameSelector` | `Func<TUser, string>?` | `null` | Jméno pro iniciály avataru (fallback `DisplaySelector`) |
| `AvatarSrcSelector` | `Func<TUser, string?>?` | `null` | URL obrázku avataru |
| `MinChars` | `int` | `3` | Min. znaků pro spuštění hledání |
| `DebounceMs` | `int` | `300` | Debounce v ms |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Label` | `string?` | `null` | Popisek; renderuje se s `for` mířícím na vyhledávací pole (a bez něj, když je hodnota vybraná a pole na obrazovce není) |
| `Id` | `string` | generované | `id` vyhledávacího pole; odvozují se od něj i `id` seznamu (`{Id}-results`) a položek (`{Id}-option-{i}`) |
| `Required` | `bool` | `false` | Hvězdička na popisku (`tm-input-label-required`) + `required` a `aria-required` na vstupu |
| `FloatingMenu` | `bool` | `false` | Vytáhne nabídku výsledků z toku (`position: fixed`) a nechá ji skriptem ukotvit k poli, takže ji předek s `overflow: auto` (tělo modálu, rolující sloupec formuláře) neořízne ani neodroluje. Nabídka se překlopí nad pole, když se pod ním nevejde. Není to DOM portal — uvnitř předka s `transform`/`filter`/`contain` (např. `.tm-modal`, který se animuje transformací) je nabídka omezená tímto boxem, ne viewportem; proto se volné místo měří proti němu |
| `Placeholder` | `string?` | `null` | Placeholder |
| `LoadingText` | `string` | `"Loading..."` | Text během načítání |
| `NoResultsText` | `string` | `"No results found"` | Text pro stav `Empty` |
| `TransientErrorText` | `string` | `"Something went wrong. Please try again."` | Text pro stav `Transient` |
| `RetryText` | `string` | `"Retry"` | Text tlačítka opakování |
| `ClearLabel` | `string` | `"Clear selection"` | Přístupný popisek tlačítka zrušení |
| `ItemTemplate` | `RenderFragment<TUser>?` | `null` | Vlastní vykreslení položky výsledku |
| `EmptyTemplate` | `RenderFragment?` | `null` | Vlastní vykreslení stavu `Empty` |
| `TransientErrorTemplate` | `RenderFragment<Func<Task>>?` | `null` | Vlastní vykreslení stavu `Transient` (dostane retry callback) |
| `SelectedTemplate` | `RenderFragment<TUser>?` | `null` | Vlastní vykreslení vybrané hodnoty |

#### Příklady

```razor
<TmUserPicker TUser="UserDto"
    @bind-Value="_ownerLogin"
    SearchProvider="SearchUsersAsync"
    ResolveProvider="ResolveUserAsync"
    ValueSelector="@(u => u.Login)"
    DisplaySelector="@(u => u.DisplayName)"
    Label="Vlastník"
    Placeholder="Hledat osobu..." />

@code {
    private string? _ownerLogin;

    private async Task<TmPickerSearchResult<UserDto>> SearchUsersAsync(string query, CancellationToken ct)
    {
        try
        {
            var users = await UserService.SearchAsync(query, ct);
            return new TmPickerSearchResult<UserDto>(users, users.Count == 0 ? TmPickerFetchState.Empty : TmPickerFetchState.Ok);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return new TmPickerSearchResult<UserDto>([], TmPickerFetchState.Transient);
        }
    }

    private async Task<TmPickerResolveResult<UserDto>> ResolveUserAsync(string login, CancellationToken ct)
    {
        var user = await UserService.GetByLoginAsync(login, ct);
        return new TmPickerResolveResult<UserDto>(user, TmPickerFetchState.Ok);
    }
}
```

### TmExpressionEditor

Editor výrazů s proměnnými (pro dynamické šablony, podmínky apod.).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-expression-editor` | Root |
| `tm-expression-editor--error` | Chybový stav |
| `tm-expression-editor__label` / `__body` / `__textarea` / `__error` | Části |
| `tm-expression-editor__panel` / `__panel-title` | Panel proměnných |
| `tm-expression-editor__var` / `__var-name` / `__var-type` / `__var-desc` | Proměnná |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | Aktuální výraz |
| `ValueChanged` | `EventCallback<string>` | — | Událost změny |
| `Variables` | `IReadOnlyList<ExpressionVariable>` | `[]` | Dostupné proměnné |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Label` | `string?` | `null` | Popisek |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Error` | `string?` | `null` | Chybová zpráva |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmExpressionEditor @bind-Value="_template" Label="Šablona emailu"
    Variables="@(new List<ExpressionVariable>
    {
        new() { Name = "customer.name", Description = "Jméno zákazníka", Type = "string" },
        new() { Name = "order.total", Description = "Celková částka", Type = "number" },
        new() { Name = "order.date", Description = "Datum objednávky", Type = "date" },
    })"
    Placeholder="Zadejte šablonu s proměnnými..." />
```

### TmPasswordStrengthIndicator

Vizuální indikátor síly hesla.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-password-strength` | Root |
| `tm-password-strength-bar` / `-fill` | Progress bar |
| `tm-password-strength-info` / `-text` / `-hint` | Text |
| `tm-strength-0` až `tm-strength-5` | Úrovně síly |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Password` | `string` | `""` | Heslo k vyhodnocení |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTextInput @bind-Value="_password" Label="Heslo" Type="password" />
<TmPasswordStrengthIndicator Password="@_password" />
```

---

### TmOtpInput

Segmentovaný vstup pro ověřovací kódy (OTP/one-time code). Rendruje `Length` (4–10) buněk
s vlastním labelem každé buňky, distribucí vloženého textu (paste/autofill), režimem
`Masked` pro PIN a stavy `Invalid`/`Verified`. Veškerá DOM logika (filtrování znaků,
auto-advance, navigace šipkami) žije v modulu `tm-otp-input.js`. Dokumentace:
[docs/otp-input.md](docs/otp-input.md).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-otp-input` | Root (`role="group"`, lokalizovaný `aria-label`) |
| `tm-otp-input__cell` | Jednotlivá buňka `<input>` |
| `tm-otp-input__separator` | Aria-hidden separátor mezi skupinami (`GroupSize`) |
| `tm-otp-input__error` | Chybová zpráva (`Invalid` + `ErrorText`) |
| `tm-otp-input__status` | Ověřený stav (check ikona + text) |
| `tm-otp-input--disabled` / `--readonly` / `--invalid` / `--verified` | Modifikátory rootu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` / `ValueChanged` | `string` / `EventCallback<string>` | `""` | Kompletní kód (konkatenace buněk) |
| `Length` | `int` | `6` | Počet buněk (4–10) |
| `Kind` | `OtpInputKind` | `Numeric` | `Numeric` (číslice, `inputmode="numeric"`) nebo `Alphanumeric` (A–Z 0–9, auto-uppercase) |
| `GroupSize` | `int` | `0` | Separátor každých N buněk (0 = bez) |
| `Masked` | `bool` | `false` | Buňky jako `type="password"` (PIN) |
| `Disabled` / `ReadOnly` | `bool` | `false` | Blokace editace |
| `Invalid` / `ErrorText` | `bool` / `string?` | `false`/`null` | Chybový stav (shake, `aria-invalid`, live region) |
| `Verified` / `VerifiedText` | `bool` / `string?` | `false`/`null` | Ověřený stav (readonly buňky + status) |
| `AutoFocus` | `bool` | `false` | Focus do první buňky po renderu |
| `OnComplete` | `EventCallback<string>` | — | Přechod nekompletní → kompletní (při každém dokončení) |
| `Id` / `Class` / `AriaLabel` / `AriaLabelledBy` / `AriaDescribedBy` / `AdditionalAttributes` | — | — | Standardní |

#### Veřejné metody

| Metoda | Popis |
|--------|-------|
| `FocusAsync()` | Focus do první prázdné buňky |
| `ClearAsync()` | Vyčistí všechny buňky (znovu vyzbrojí `OnComplete`) |
| `ShowErrorAsync()` | Zopakuje shake a re-announcne chybu (stejný text) |

#### Příklady

```razor
@* Číselný 6místný kód s ověřením *@
<TmOtpInput @bind-Value="_code" Length="6" OnComplete="VerifyAsync"
            Invalid="_invalid" ErrorText="Nesprávný kód" Verified="_verified" />

@* Alfanumerický záložní kód se seskupením *@
<TmOtpInput @bind-Value="_backupCode" Length="8" Kind="OtpInputKind.Alphanumeric" GroupSize="4" />

@* Maskovaný PIN *@
<TmOtpInput @bind-Value="_pin" Length="4" Masked="true" />
```

---

## Výběrové komponenty

### TmSelect\<TValue\>

Rozbalovací výběr z možností.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-select-wrapper` | Root obal |
| `tm-select-container` | Kontejner |
| `tm-select` | `<select>` element |
| `tm-select-arrow` | Šipka |
| `tm-select-label` / `tm-select-help-text` / `tm-select-error-message` | Texty |
| `tm-select-disabled` / `tm-select-error` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `TValue?` | `null` | Vybraná hodnota |
| `ValueChanged` | `EventCallback<TValue?>` | — | Událost změny výběru |
| `Label` | `string?` | `null` | Popisek |
| `Placeholder` | `string?` | `null` | Placeholder text |
| `Error` | `string?` | `null` | Chybová zpráva |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Id` | `string` | auto | HTML id |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Options` | `IReadOnlyList<SelectOption<TValue>>?` | `null` | Seznam možností |
| `ChildContent` | `RenderFragment?` | `null` | Ruční `<option>` elementy |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* S Options parametrem *@
<TmSelect TValue="string" @bind-Value="_department" Label="Oddělení"
    Placeholder="Vyberte oddělení"
    Options="_departmentOptions" />

@code {
    private string? _department;
    private readonly List<SelectOption<string>> _departmentOptions =
    [
        SelectOption<string>.From("dev", "Vývoj"),
        SelectOption<string>.From("qa", "Testování"),
        SelectOption<string>.From("pm", "Projektový management"),
        SelectOption<string>.From("hr", "HR"),
    ];
}

@* S ručními option elementy *@
<TmSelect TValue="int" @bind-Value="_priority" Label="Priorita">
    <option value="1">Nízká</option>
    <option value="2">Střední</option>
    <option value="3">Vysoká</option>
    <option value="4">Kritická</option>
</TmSelect>

@* S ikonou v options *@
<TmSelect TValue="string" @bind-Value="_status" Label="Stav"
    Options="@(new List<SelectOption<string>>
    {
        new() { Value = "active", Label = "Aktivní", Icon = IconNames.Check },
        new() { Value = "inactive", Label = "Neaktivní", Icon = IconNames.X },
        new() { Value = "pending", Label = "Čekající", Icon = IconNames.Clock },
    })" />

@* S validací *@
<TmSelect TValue="string" @bind-Value="_category" Label="Kategorie" Required="true"
    Error="@(_category is null ? "Vyberte kategorii" : null)" />
```

### TmMultiSelect\<TItem, TValue\>

Pokročilý výběr více položek s vyhledáváním, chipsy, groupingem a server-side daty.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-multiselect` | Root |
| `tm-multiselect--disabled` / `--error` / `--open` | Stavy |
| `tm-multiselect__selections` / `__chip` / `__chip-remove` / `__count` | Vybrané položky |
| `tm-multiselect__delimiter-text` / `__placeholder` | Text |
| `tm-multiselect__clear` / `__arrow` | Ovládání |
| `tm-multiselect__popup` / `__header` / `__filter` / `__filter-input` | Popup/filtr |
| `tm-multiselect__options` / `__option` | Seznam možností |
| `tm-multiselect__option--selected` / `--focused` / `--disabled` | Stav položky |
| `tm-multiselect__option-checkbox` / `--checked` | Checkbox mód |
| `tm-multiselect__group` / `__group-header` | Grouping |
| `tm-multiselect__select-all` / `__select-all-btn` | Vybrat vše |
| `tm-multiselect__empty` / `__loading` / `__error` | Stavy obsahu |
| `tm-multiselect__footer` / `__actions` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Values` | `IReadOnlyList<TValue>` | `[]` | Vybrané hodnoty |
| `ValuesChanged` | `EventCallback<IReadOnlyList<TValue>>` | — | Událost změny |
| `Items` | `IEnumerable<TItem>` | `[]` | Statické položky |
| `DataProvider` | `IDropdownDataProvider<TItem>?` | `null` | Server-side data provider |
| `DisplayField` | `Func<TItem, string>` | **povinný** | Extrakce textu z položky |
| `ValueField` | `Func<TItem, TValue>` | **povinný** | Extrakce hodnoty z položky |
| `IdField` | `Func<TItem, string>?` | `null` | Extrakce klíče |
| `GroupField` | `Func<TItem, string?>?` | `null` | Extrakce skupiny |
| `Mode` | `MultiSelectMode` | `Chip` | Režim zobrazení: `Chip`, `Delimiter`, `CheckBox` |
| `Delimiter` | `string` | `", "` | Oddělovač v Delimiter režimu |
| `Label` | `string?` | `null` | Popisek |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Error` | `string?` | `null` | Chybová zpráva |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Id` | `string` | auto | HTML id |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Required` | `bool` | `false` | Povinné pole |
| `AllowFiltering` | `bool` | `true` | Povolit vyhledávání |
| `FilterPlaceholder` | `string?` | `null` | Placeholder filtru |
| `Debounce` | `int` | `300` | Debounce v ms |
| `MaxSelectionCount` | `int` | `0` | Max. počet vybraných (0 = neomezeno) |
| `ShowSelectAll` | `bool` | `false` | Zobrazit "Vybrat vše" |
| `HideSelectedItems` | `bool` | `false` | Skrýt vybrané z dropdownu |
| `ShowClearButton` | `bool` | `true` | Zobrazit tlačítko vymazání |
| `ShowCheckBox` | `bool` | `false` | Zobrazit zaškrtávací políčka |
| `ItemTemplate` | `RenderFragment<TItem>?` | `null` | Template pro položky v dropdownu |
| `ValueTemplate` | `RenderFragment<TItem>?` | `null` | Template pro vybraný chip |
| `NoRecordsTemplate` | `RenderFragment?` | `null` | Template pro prázdný výsledek |
| `HeaderTemplate` | `RenderFragment?` | `null` | Hlavička dropdownu |
| `FooterTemplate` | `RenderFragment?` | `null` | Patička dropdownu |
| `LoadingMessage` | `string?` | `null` | Zpráva při načítání |
| `EmptyMessage` | `string?` | `null` | Zpráva při žádných výsledcích |
| `OnOpen` | `EventCallback` | — | Otevření dropdownu |
| `OnClose` | `EventCallback` | — | Zavření dropdownu |
| `OnFiltering` | `EventCallback<string>` | — | Změna filtrovacího textu |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Základní s chipy *@
<TmMultiSelect TItem="TagItem" TValue="int"
    @bind-Values="_selectedTags"
    Items="_tags"
    DisplayField="@(t => t.Name)"
    ValueField="@(t => t.Id)"
    Label="Štítky"
    Placeholder="Vyberte štítky" />

@* Delimiter mód *@
<TmMultiSelect TItem="string" TValue="string"
    @bind-Values="_selectedSkills"
    Items="_skills"
    DisplayField="@(s => s)"
    ValueField="@(s => s)"
    Mode="MultiSelectMode.Delimiter"
    Delimiter="; "
    Label="Dovednosti" />

@* CheckBox mód *@
<TmMultiSelect TItem="Permission" TValue="string"
    @bind-Values="_selectedPermissions"
    Items="_permissions"
    DisplayField="@(p => p.Name)"
    ValueField="@(p => p.Code)"
    Mode="MultiSelectMode.CheckBox"
    ShowCheckBox="true"
    ShowSelectAll="true"
    Label="Oprávnění" />

@* S groupingem *@
<TmMultiSelect TItem="Employee" TValue="int"
    @bind-Values="_selectedEmployees"
    Items="_employees"
    DisplayField="@(e => e.Name)"
    ValueField="@(e => e.Id)"
    GroupField="@(e => e.Department)"
    Label="Zaměstnanci" />

@* S custom šablonami *@
<TmMultiSelect TItem="User" TValue="int"
    @bind-Values="_selectedUsers"
    Items="_users"
    DisplayField="@(u => u.FullName)"
    ValueField="@(u => u.Id)"
    Label="Uživatelé">
    <ItemTemplate Context="user">
        <div class="flex items-center gap-2">
            <TmAvatar Name="@user.FullName" Size="AvatarSize.Xs" />
            <div>
                <div>@user.FullName</div>
                <div class="text-xs text-gray-500">@user.Email</div>
            </div>
        </div>
    </ItemTemplate>
    <ValueTemplate Context="user">
        <TmAvatar Name="@user.FullName" Size="AvatarSize.Xs" />
        <span>@user.FullName</span>
    </ValueTemplate>
</TmMultiSelect>

@* S limitem výběru *@
<TmMultiSelect TItem="string" TValue="string"
    @bind-Values="_selectedColors"
    Items="@(new[] { "Červená", "Modrá", "Zelená", "Žlutá", "Fialová" })"
    DisplayField="@(c => c)"
    ValueField="@(c => c)"
    MaxSelectionCount="3"
    Label="Barvy (max 3)" />

@* Server-side data *@
<TmMultiSelect TItem="Product" TValue="int"
    @bind-Values="_selectedProducts"
    DataProvider="_productDataProvider"
    DisplayField="@(p => p.Name)"
    ValueField="@(p => p.Id)"
    IdField="@(p => p.Id.ToString())"
    FilterPlaceholder="Hledat produkty..."
    Label="Produkty" />

@* S validací *@
<TmMultiSelect TItem="string" TValue="string"
    @bind-Values="_selectedItems"
    Items="_items"
    DisplayField="@(i => i)"
    ValueField="@(i => i)"
    Required="true"
    Error="@(_selectedItems.Count == 0 ? "Vyberte alespoň jednu položku" : null)"
    Label="Položky" />
```

### TmDropdown

Rozbalovací menu s položkami.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dropdown-wrapper` | Root |
| `tm-dropdown-trigger` | Trigger element |
| `tm-dropdown-menu` | Rozbalovací menu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Text` | `string?` | `null` | Text trigger tlačítka |
| `Icon` | `string?` | `null` | Ikona trigger tlačítka |
| `OnSelect` | `EventCallback<string>` | — | Událost výběru (hodnota TmDropdownItem) |
| `ChildContent` | `RenderFragment` | — | TmDropdownItem děti |
| `Disabled` | `bool` | `false` | Zakáže dropdown |
| `Placement` | `OverlayPlacement` | `Bottom` | Preferovaná strana triggeru pro menu (`Top`, `Bottom`, `Left`, `Right`) — bez místa překlopí |
| `Align` | `OverlayAlign` | `Start` | Zarovnání menu vůči triggeru na příčné ose (`Start`, `Center`, `End`) |
| `Offset` | `int` | `4` | Mezera (px) mezi triggerem a menu |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

Menu je `TmOverlayPanel` — `popover="manual"` ho drží v top layer prohlížeče, takže ho neořeže
`overflow`/`transform` předka (tělo modálu, scrollující sloupec) a při scrollu/resize se
pozicuje znovu. Viz [TmOverlayPanel](#tmoverlaypanel).

#### Příklady

```razor
<TmDropdown Text="Akce" Icon="@IconNames.MoreVertical">
    <TmDropdownItem Value="edit" Icon="@IconNames.Edit">Upravit</TmDropdownItem>
    <TmDropdownItem Value="copy" Icon="@IconNames.Copy">Kopírovat</TmDropdownItem>
    <TmDropdownItem Value="delete" Icon="@IconNames.Trash">Smazat</TmDropdownItem>
</TmDropdown>

@code {
    private void HandleSelect(string value) { /* "edit", "copy", "delete" */ }
}
```

### TmDropdownItem

Položka v TmDropdown.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dropdown-item` | Root |
| `tm-dropdown-item-danger` | Nebezpečná akce |
| `tm-dropdown-sep` | Oddělovač |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string?` | `null` | Hodnota položky |
| `Icon` | `string?` | `null` | Ikona |
| `ChildContent` | `RenderFragment` | — | Text položky |
| `Disabled` | `bool` | `false` | Zakáže položku |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmFilterableDropdown\<TItem, TValue\>

Dropdown s vyhledáváním a server-side daty.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-filterable-dropdown` | Root |
| `tm-filterable-dropdown-trigger` / `-value` / `-placeholder` / `-clear` | Trigger |
| `tm-filterable-dropdown-menu` / `-filter` / `-filter-input` | Menu/filtr |
| `tm-filterable-dropdown-item` / `-item-selected` | Položky |
| `tm-filterable-dropdown-empty` / `-loading` / `-error` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IEnumerable<TItem>?` | `null` | Statické položky |
| `DataProvider` | `IDropdownDataProvider<TItem>?` | `null` | Server-side provider |
| `Value` | `TValue` | — | Vybraná hodnota |
| `ValueChanged` | `EventCallback<TValue>` | — | Událost změny |
| `DisplayField` | `Func<TItem, string>` | **povinný** | Extrakce textu |
| `IdField` | `Func<TItem, TValue>` | **povinný** | Extrakce hodnoty |
| `Placeholder` | `string?` | `null` | Placeholder |
| `FilterPlaceholder` | `string?` | `null` | Placeholder filtru |
| `EmptyMessage` | `string?` | `null` | Zpráva při žádných výsledcích |
| `LoadingMessage` | `string?` | `null` | Zpráva při načítání |
| `ErrorMessage` | `string?` | `null` | Chybová zpráva |
| `ShowClearButton` | `bool` | `true` | Zobrazit tlačítko vymazání |
| `ItemTemplate` | `RenderFragment<TItem>?` | `null` | Custom šablona položky |
| `Disabled` | `bool` | `false` | Zakáže dropdown |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Statické položky *@
<TmFilterableDropdown TItem="City" TValue="int"
    @bind-Value="_cityId"
    Items="_cities"
    DisplayField="@(c => c.Name)"
    IdField="@(c => c.Id)"
    Placeholder="Vyberte město"
    FilterPlaceholder="Hledat město..." />

@* Server-side *@
<TmFilterableDropdown TItem="Customer" TValue="int"
    @bind-Value="_customerId"
    DataProvider="_customerProvider"
    DisplayField="@(c => c.FullName)"
    IdField="@(c => c.Id)"
    Placeholder="Vyberte zákazníka">
    <ItemTemplate Context="c">
        <div class="flex items-center gap-2">
            <TmAvatar Name="@c.FullName" Size="AvatarSize.Xs" />
            <span>@c.FullName</span>
        </div>
    </ItemTemplate>
</TmFilterableDropdown>
```

---

## Přepínače a checkboxy

### TmCheckbox

Zaškrtávací políčko.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-checkbox-wrapper` | Root |
| `tm-checkbox-label` / `tm-checkbox-input` / `tm-checkbox-custom` | Části |
| `tm-checkbox-check` / `tm-checkbox-indeterminate` | Ikony stavu |
| `tm-checkbox-text` / `tm-checkbox-help` | Texty |
| `tm-checkbox-disabled` | Zakázáno |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `bool` | `false` | Zaškrtnutý stav |
| `ValueChanged` | `EventCallback<bool>` | — | Událost změny |
| `Label` | `string?` | `null` | Text vedle checkboxu |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Indeterminate` | `bool` | `false` | Neurčitý stav (pomlčka) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Základní *@
<TmCheckbox @bind-Value="_agreed" Label="Souhlasím s podmínkami" />

@* S pomocným textem *@
<TmCheckbox @bind-Value="_newsletter" Label="Odebírat novinky"
    HelpText="Budeme vám posílat aktualizace jednou týdně" />

@* Indeterminate (select all) *@
<TmCheckbox Value="@_allSelected" Indeterminate="@_someSelected"
    ValueChanged="ToggleAll" Label="Vybrat vše" />

@* Zakázaný *@
<TmCheckbox Value="true" Disabled="true" Label="Aktivní (nelze změnit)" />

@* Více checkboxů *@
<TmCheckbox @bind-Value="_optionA" Label="Možnost A" />
<TmCheckbox @bind-Value="_optionB" Label="Možnost B" />
<TmCheckbox @bind-Value="_optionC" Label="Možnost C" />
```

### TmToggle

Přepínací spínač (switch).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-toggle-wrapper` | Root |
| `tm-toggle-label` / `tm-toggle-input` / `tm-toggle-track` / `tm-toggle-slider` | Části |
| `tm-toggle-label-text` | Text |
| `tm-toggle-checked` / `tm-toggle-disabled` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `bool` | `false` | Zapnuto/vypnuto |
| `ValueChanged` | `EventCallback<bool>` | — | Událost změny |
| `Label` | `string?` | `null` | Viditelný popisek vedle spínače; zároveň jeho přístupné jméno (`aria-label` na `<input>`), pokud ho nepřebije `AriaLabel` |
| `AriaLabel` | `string?` | `null` | Přístupné jméno **bez viditelného textu** — jde na `<input>`, ne na obal, a má přednost před `Label` |
| `AriaLabelledBy` | `string?` | `null` | `aria-labelledby` na `<input>` — pro případ, kdy popisek je jinde na stránce |
| `Id` | `string?` | `null` | `id` vnitřního `<input>`, aby na něj mohl ukázat vlastní `<label for="…">` |
| `Required` | `bool` | `false` | Hvězdička na viditelném popisku + `aria-required="true"` na `<input>`. **Nativní `required` záměrně NEemituje** — na checkboxu znamená „musí být zaškrtnuto", což by odmítlo odeslat formulář se spínačem legitimně vypnutým. Hodnotu validuj ve formuláři. (`TmCheckbox` je opačný případ a nativní `required` emituje.) |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy — splatují se na **obalový `div`**, takže `aria-label` zadaný tudy spínač nepojmenuje; použij `AriaLabel` |

#### Příklady

```razor
<TmToggle @bind-Value="_darkMode" Label="Tmavý režim" />
<TmToggle @bind-Value="_notifications" Label="Povolit notifikace" />
<TmToggle @bind-Value="_twoFactor" Label="Dvoufaktorové ověření" Disabled="_isLocked" />

@* Popisek vlastní stránky, spínač musí zůstat v data-testid elementu sám: *@
<span id="channel-email-label">E-mail</span>
<TmToggle @bind-Value="_email" AriaLabelledBy="channel-email-label" data-testid="channel-email-toggle" />

@* Nebo bez viditelného textu vůbec: *@
<TmToggle @bind-Value="_compact" AriaLabel="Kompaktní zobrazení" />
```

### TmRadioGroup\<T\>

Skupina přepínacích tlačítek (radio buttons).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-radio-group` | Root |
| `tm-radio-group-horizontal` / `tm-radio-group-vertical` | Layout |
| `tm-radio-group-label` / `tm-radio-group-options` | Části |
| `tm-radio-group-help` / `tm-radio-group-error` / `tm-radio-group-error-msg` | Texty |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Name` | `string` | auto | Sdílené jméno skupiny |
| `Label` | `string?` | `null` | Popisek nad skupinou |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Error` | `string?` | `null` | Chybová zpráva |
| `Value` | `T?` | `null` | Aktuálně vybraná hodnota |
| `ValueChanged` | `EventCallback<T?>` | — | Událost změny |
| `Options` | `List<RadioOption<T>>` | `[]` | Seznam možností (`RadioOption.Lang` = BCP 47 na textu volby) |
| `Disabled` | `bool` | `false` | Zakáže celou skupinu |
| `Layout` | `RadioLayout` | `Vertical` | Rozložení: `Vertical`, `Horizontal` |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
@* Vertikální *@
<TmRadioGroup TValue="string" @bind-Value="_priority" Label="Priorita"
    Options="@(new List<RadioOption<string>>
    {
        new("Nízká", "low"),
        new("Střední", "medium"),
        new("Vysoká", "high"),
        new("Kritická", "critical"),
    })" />

@* Horizontální *@
<TmRadioGroup TValue="int" @bind-Value="_rating" Label="Hodnocení"
    Layout="RadioLayout.Horizontal"
    Options="@(new List<RadioOption<int>>
    {
        new("1 hvězda", 1),
        new("2 hvězdy", 2),
        new("3 hvězdy", 3),
        new("4 hvězdy", 4),
        new("5 hvězd", 5),
    })" />

@* S disabled položkou *@
<TmRadioGroup TValue="string" @bind-Value="_plan" Label="Tarif"
    Options="@(new List<RadioOption<string>>
    {
        new("Zdarma", "free"),
        new("Pro", "pro"),
        new("Enterprise", "enterprise") { IsDisabled = true },
    })" />

@* S validací *@
<TmRadioGroup TValue="string" @bind-Value="_gender" Label="Pohlaví"
    Error="@(_gender is null ? "Vyberte pohlaví" : null)"
    Options="@(new List<RadioOption<string>>
    {
        new("Muž", "male"),
        new("Žena", "female"),
        new("Jiné", "other"),
    })" />
```

### TmRadio

Jednotlivý radio button (interní, používá se v TmRadioGroup).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-radio-option` | Root |
| `tm-radio-custom` / `tm-radio-input` / `tm-radio-text` | Části |
| `tm-radio-checked` / `tm-radio-disabled` | Stavy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `object?` | `null` | Hodnota |
| `Name` | `string` | — | Sdílené jméno skupiny |
| `Label` | `string?` | `null` | Text |
| `Lang` | `string?` | `null` | BCP 47 na `.tm-radio-text` jen když je neprázdné |
| `IsChecked` | `bool` | `false` | Zaškrtnutý stav |
| `Disabled` | `bool` | `false` | Zakázáno |
| `OnSelect` | `EventCallback<object?>` | — | Událost výběru |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

---

## Datové zobrazení

### TmBadge

Štítek/odznáček pro zobrazení statusu nebo počtu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-badge` | Root |
| `tm-badge-primary` / `-success` / `-danger` / `-warning` / `-info` / `-default` | Varianta |
| `tm-badge-sm` / `tm-badge-md` | Velikost |
| `tm-badge-filled` / `tm-badge-outlined` / `tm-badge-subtle` | Styl |
| `tm-badge-pill` | Zaoblený tvar |
| `tm-badge-dot` | Tečka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Variant` | `BadgeVariant` | `Default` | Barva: `Default`, `Primary`, `Success`, `Danger`, `Warning`, `Info` |
| `Size` | `BadgeSize` | `Md` | Velikost: `Sm`, `Md` |
| `BadgeStyle` | `BadgeStyle` | `Filled` | Styl: `Filled`, `Outline`, `Subtle` |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Icon` | `string?` | `null` | Ikona |
| `Pill` | `bool` | `false` | Zaoblený tvar |
| `Dot` | `bool` | `false` | Malá tečka před textem |
| `ChildContent` | `RenderFragment?` | `null` | Obsah |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Varianty *@
<TmBadge Variant="BadgeVariant.Default">Výchozí</TmBadge>
<TmBadge Variant="BadgeVariant.Primary">Primární</TmBadge>
<TmBadge Variant="BadgeVariant.Success">Úspěch</TmBadge>
<TmBadge Variant="BadgeVariant.Danger">Chyba</TmBadge>
<TmBadge Variant="BadgeVariant.Warning">Varování</TmBadge>
<TmBadge Variant="BadgeVariant.Info">Informace</TmBadge>

@* Styly *@
<TmBadge Variant="BadgeVariant.Success" BadgeStyle="BadgeStyle.Filled">Filled</TmBadge>
<TmBadge Variant="BadgeVariant.Success" BadgeStyle="BadgeStyle.Outline">Outline</TmBadge>
<TmBadge Variant="BadgeVariant.Success" BadgeStyle="BadgeStyle.Subtle">Subtle</TmBadge>

@* S ikonou *@
<TmBadge Variant="BadgeVariant.Success" Icon="@IconNames.Check">Aktivní</TmBadge>

@* Pill tvar *@
<TmBadge Variant="BadgeVariant.Primary" Pill="true">42</TmBadge>

@* Dot indikátor *@
<TmBadge Variant="BadgeVariant.Success" Dot="true">Online</TmBadge>
<TmBadge Variant="BadgeVariant.Danger" Dot="true">Offline</TmBadge>
```

### TmCard

Karta pro seskupení obsahu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-card` | Root |
| `tm-card-default` / `tm-card-elevated` / `tm-card-outlined` | Varianta |
| `tm-card-header` / `tm-card-header-icon` / `tm-card-header-title` | Hlavička |
| `tm-card-content` | Obsah |
| `tm-card-footer` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Variant` | `CardVariant` | `Default` | Styl: `Default`, `Elevated`, `Outlined` |
| `Header` | `string?` | `null` | Text záhlaví |
| `HeaderIcon` | `string?` | `null` | Ikona v záhlaví |
| `ChildContent` | `RenderFragment?` | `null` | Obsah karty |
| `Footer` | `string?` | `null` | Text patičky |
| `FooterContent` | `RenderFragment?` | `null` | RenderFragment patičky (má přednost) |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
@* Základní *@
<TmCard Header="Přehled">
    <p>Obsah karty</p>
</TmCard>

@* S ikonou a patičkou *@
<TmCard Header="Uživatelé" HeaderIcon="@IconNames.Users" Footer="Celkem: 42">
    <p>Seznam uživatelů...</p>
</TmCard>

@* Elevated *@
<TmCard Variant="CardVariant.Elevated" Header="Statistiky">
    <TmStatCard Title="Objednávky" Value="1,234" />
</TmCard>

@* Outlined *@
<TmCard Variant="CardVariant.Outlined" Header="Nastavení">
    <TmToggle @bind-Value="_darkMode" Label="Tmavý režim" />
</TmCard>

@* S custom patičkou *@
<TmCard Header="Formulář">
    <TmTextInput @bind-Value="_name" Label="Jméno" />
    <FooterContent>
        <div class="flex justify-end gap-2">
            <TmButton Variant="ButtonVariant.Ghost">Zrušit</TmButton>
            <TmButton Variant="ButtonVariant.Primary">Uložit</TmButton>
        </div>
    </FooterContent>
</TmCard>
```

### TmAccordion + TmAccordionItem

Akordeon pro sbalitelné sekce.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-accordion` | Root |
| `tm-accordion-item` | Položka |
| `tm-accordion-item--expanded` / `--disabled` | Stavy |
| `tm-accordion-item__header` / `__header-text` | Hlavička |
| `tm-accordion-item__icon` / `__title` / `__subtitle` / `__chevron` | Části hlavičky |
| `tm-accordion-item__body` | Obsah |

#### Parametry TmAccordion

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Multiple` | `bool` | `false` | Povolit více otevřených sekcí |
| `ExpandedKeys` | `IReadOnlyCollection<string>?` | `null` | Skupinové řízení stavu podle klíčů položek (`@bind-ExpandedKeys`); non-null hodnota vlastní stav všech položek s `Key` |
| `ExpandedKeysChanged` | `EventCallback<IReadOnlyCollection<string>>` | — | Jednou za klik emituje nový immutable snapshot klíčů (pořadí = pořadí v DOM, i pro později podmíněně vloženou položku; čistá změna pořadí zachovaných `@key` položek se projeví při dalším renderu akordeonu) |
| `OnItemToggled` | `EventCallback<AccordionItemToggleEventArgs>` | — | Notifikace každé uživatelské změny (`Key`, `Expanded`, `Index` = index v DOM, počítaný PŘED voláním host callbacku — odebrání položky v callbacku nedává `-1`), včetně implicitního zavření sourozence v single režimu |
| `ChildContent` | `RenderFragment?` | `null` | TmAccordionItem děti |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Parametry TmAccordionItem

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string` | **povinný** | Nadpis |
| `Subtitle` | `string?` | `null` | Podtitulek pod nadpisem |
| `Icon` | `string?` | `null` | Ikona v hlavičce |
| `IsExpanded` | `bool` | `false` | Rozbalený stav (parametr se uvnitř komponenty nikdy nepřiřazuje) |
| `IsExpandedChanged` | `EventCallback<bool>` | — | Callback uživatelského přepnutí (`@bind-IsExpanded`) |
| `Key` | `string?` | `null` | Stabilní identita položky pro skupinové řízení / URL sync (ordinální porovnání, case-sensitive; duplicitní klíče sdílí jeden stav) |
| `Disabled` | `bool` | `false` | Zakázaná položka (callbacky nevolá) |
| `AssociateIds` | `bool` | `false` | Opt-in APG vazby: stabilní `id` hlavičky a těla, `aria-controls` na tlačítku (jen dokud je tělo v DOM) a `aria-labelledby` na `role="region"`; bez parametru je DOM beze změny |
| `ChildContent` | `RenderFragment?` | `null` | Obsah |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Controlled vs. uncontrolled

- **Uncontrolled** (bez `IsExpandedChanged` a bez skupinového řízení): `IsExpanded` seeduje interní stav při prvním renderu a znovu jen když se hodnota parametru skutečně změní — re-render rodiče uživatelem otevřenou položku nezavře. Deklarativní přepnutí hodnoty hostem funguje dál.
- **Controlled** (`@bind-IsExpanded`): klik jen vyvolá `IsExpandedChanged(!aktuální)`; host, který hodnotu neaktualizuje, tím přepnutí odmítne.
- **Skupinové řízení** (`ExpandedKeys` non-null na `TmAccordion`): vlastní stav všech položek s `Key` — jejich `IsExpanded`/`IsExpandedChanged` se ignoruje; položky bez `Key` zůstávají ve vlastním režimu. Klíče se porovnávají ordinálně (case-sensitive) a duplicitní `Key` sdílí jeden stav. V single režimu nese snapshot max. 1 klíč VYRENDEROVANÉ položky; seed s více klíči ponechá první položku v pořadí DOM. Klíč, který nemá odpovídající položku, snapshot přežije (na konci) — limit „max 1 klíč" se vztahuje jen na klíče vyrendrovaných položek.
- Hledáte `InitiallyExpanded`? Není potřeba — uncontrolled `IsExpanded` je seed.

#### Příklady

```razor
@* Základní (jen jeden otevřený) *@
<TmAccordion>
    <TmAccordionItem Title="Co je Tempo.Blazor?">
        Knihovna UI komponent pro Blazor.
    </TmAccordionItem>
    <TmAccordionItem Title="Jak nainstalovat?">
        Přidejte NuGet balíček Tempo.Blazor.
    </TmAccordionItem>
    <TmAccordionItem Title="Je zdarma?">
        Ano, pro interní použití.
    </TmAccordionItem>
</TmAccordion>

@* Více otevřených *@
<TmAccordion Multiple="true">
    <TmAccordionItem Title="Osobní údaje" Subtitle="Krok 1" Icon="user">
        <TmTextInput @bind-Value="_name" Label="Jméno" />
    </TmAccordionItem>
    <TmAccordionItem Title="Kontakt" Disabled="true">
        <TmTextInput @bind-Value="_email" Label="Email" />
    </TmAccordionItem>
</TmAccordion>

@* Obousměrné rozbalení jedné položky *@
<TmAccordion>
    <TmAccordionItem Title="Detail" @bind-IsExpanded="_detailOpen">
        ...
    </TmAccordionItem>
</TmAccordion>

@* URL sync celé skupiny (?expanded=install,dark-mode) *@
@page "/faq"
@inject NavigationManager Nav

<TmAccordion ExpandedKeys="_expanded" ExpandedKeysChanged="OnExpandedChanged">
    <TmAccordionItem Key="install" Title="Instalace">...</TmAccordionItem>
    <TmAccordionItem Key="dark-mode" Title="Dark mode">...</TmAccordionItem>
</TmAccordion>

@code {
    [SupplyParameterFromQuery(Name = "expanded")] public string? ExpandedQuery { get; set; }
    private IReadOnlyCollection<string> _expanded = Array.Empty<string>();

    protected override void OnParametersSet() =>
        _expanded = string.IsNullOrWhiteSpace(ExpandedQuery)
            ? Array.Empty<string>()
            : ExpandedQuery.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void OnExpandedChanged(IReadOnlyCollection<string> keys)
    {
        _expanded = keys;
        var csv = keys.Count == 0 ? null : string.Join(',', keys);
        Nav.NavigateTo(Nav.GetUriWithQueryParameter("expanded", csv), replace: true);
    }
}
```

### TmChip

Chip/tag element s variantami.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-chip` | Root |
| `tm-chip--filled` / `--outlined` / `--soft` | Varianta |
| `tm-chip--sm` / `--md` | Velikost |
| `tm-chip--selected` / `--clickable` | Stavy |
| `tm-chip--pressed` | Přepínací varianta (nativní `<button aria-pressed>`) |
| `tm-chip--remove-hit` | Opt-in 44px hit overlay na `.tm-chip__remove` (`RemoveHitArea`) |
| `tm-chip__shell` | Obal pro pressed + removable (odebrání zůstává sourozenec) |
| `tm-chip__icon` / `__label` / `__remove` | Části |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Label` | `string` | **povinný** | Text chipu |
| `Color` | `string?` | `null` | Barva (CSS) |
| `Variant` | `ChipVariant` | `Soft` | Styl: `Soft`, `Filled`, `Outlined` |
| `Size` | `ChipSize` | `Md` | Velikost: `Sm`, `Md` |
| `Icon` | `string?` | `null` | Ikona |
| `Removable` | `bool` | `false` | Zobrazit X pro odebrání |
| `RemoveHitArea` | `bool` | `false` | Opt-in 44px hit overlay (`var(--tm-touch-target)`) na tlačítku odebrání. Default nechává glyf. Žádná automatická `(pointer: coarse)` varianta. Pressed toggle vyhrává vlastní plochu (`z-index: 1`); clickable span kotví overlay na `inset-inline-start: 0` tlačítka odebrání. Skupina s hit-area chipem zvětší gap. Disabled skryje `::after`. |
| `OnRemove` | `EventCallback` | — | Událost odebrání |
| `Clickable` | `bool` | `false` | Klikatelný |
| `OnClick` | `EventCallback` | — | Událost kliknutí |
| `Selected` | `bool` | `false` | Vybraný stav |
| `Pressed` | `bool?` | `null` | Přepínací varianta: `null` = dnešní `<span>`, jinak nativní `<button aria-pressed>` |
| `PressedChanged` | `EventCallback<bool>` | — | Zvedne překlopenou hodnotu (`@bind-Pressed`) |
| `ChildContent` | `RenderFragment?` | `null` | Obsah za labelem (počet), součást přístupného názvu |
| `Disabled` | `bool` | `false` | Zakáže chip |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmChip Label="Blazor" Color="#512BD4" />
<TmChip Label="C#" Variant="ChipVariant.Filled" Icon="@IconNames.Code" />
<TmChip Label="Nový" Variant="ChipVariant.Outlined" Removable="true" OnRemove="RemoveTag" />
<TmChip Label="Touch" Removable="true" RemoveHitArea="true" OnRemove="RemoveTag" />
<TmChip Label="Filtr" Clickable="true" Selected="_isSelected" OnClick="ToggleFilter" />
@* Přepínač (Fáze 15b): nativní button s aria-pressed, počet v přístupném názvu *@
<TmChip Label="Chyby" Pressed="@_errors" PressedChanged="@v => _errors = v">
    <span>@_errorCount</span>
</TmChip>
```

### TmChipGroup

Kontejner pro skupinu chipů.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-chip-group` | Root |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ChildContent` | `RenderFragment` | — | TmChip děti |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže skupinu chipů |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmChipGroup>
    @foreach (var tag in _tags)
    {
        <TmChip Label="@tag" Removable="true" OnRemove="() => RemoveTag(tag)" />
    }
</TmChipGroup>
```

### TmChangeDiff

Zobrazení změn (staré/nové hodnoty).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-change-diff` | Root |
| `tm-change-diff-row` / `-property` / `-values` | Řádek |
| `tm-change-diff-old` / `-arrow` / `-new` | Stará/nová hodnota |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Changes` | `IEnumerable<TmChangeInfo>` | `[]` | Seznam změn |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmChangeDiff Changes="@(new[]
{
    new TmChangeInfo("Jméno", "Jan", "Jan Novák"),
    new TmChangeInfo("Email", "jan@old.cz", "jan@new.cz"),
    new TmChangeInfo("Oddělení", null, "Vývoj"),
})" />
```

### TmEmptyState

Prázdný stav se zprávou a volitelnou akcí.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-empty-state` | Root |
| `tm-empty-state-icon` / `-title` / `-description` | Části |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis |
| `Description` | `string?` | `null` | Popis |
| `Icon` | `string?` | `null` | Ikona |
| `ActionText` | `string?` | `null` | Text akčního tlačítka |
| `OnAction` | `EventCallback` | — | Událost kliknutí na akci |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmEmptyState Title="Žádné záznamy"
    Description="Zatím nemáte žádné záznamy. Vytvořte první."
    Icon="@IconNames.Inbox"
    ActionText="Vytvořit záznam"
    OnAction="CreateNew" />

<TmEmptyState Title="Žádné výsledky"
    Description="Pro tento filtr nebyly nalezeny žádné výsledky."
    Icon="@IconNames.Search" />
```

### TmStatCard

Karta se statistikou (KPI).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-stat-card` | Root |
| `tm-stat-value` / `tm-stat-label` / `tm-stat-subvalue` | Části |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis/popisek |
| `Label` | `string?` | `null` | Alias pro Title |
| `Value` | `string?` | `null` | Hlavní hodnota |
| `SubValue` | `string?` | `null` | Vedlejší hodnota (trend) |
| `SubValueColor` | `string?` | `null` | Barva trendu. **Jen spolu se `SubValue`** — bez něj se prvek s barvou vůbec nevykreslí, takže komponenta dvojici odmítne výjimkou `InvalidOperationException` (2.8.16) místo aby barvu tiše zahodila |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmStatCard Title="Celkové tržby" Value="1 234 567 Kč"
    SubValue="+12.5%" SubValueColor="green" />

<TmStatCard Title="Aktivní uživatelé" Value="42"
    SubValue="-3 oproti včera" SubValueColor="red" />

<TmStatCard Label="Průměrný čas" Value="4.2 min" />
```

### TmKanbanBoard\<TItem\>

Kanban board s drag & drop a ne-drag přesunem karty (WCAG 2.5.7). Karta je fokusovatelná (jeden roving
tab stop na sloupec/buňku), nese tlačítko „Přesunout…“ (24×24, na dotyku `--tm-touch-target`) a menu
s cíli všech sloupců × swimlanes (i sbalených) plus Nahoru/Dolů; klávesa `M` / `Alt+Šipka dolů` otevře
totéž menu z fokusované karty. Výsledek je stejný kontrakt jako drop (`OnItemMoved` / `OnItemReordered`)
a oznámí se v jedné polite live region (`TmKanban_CardMoved`); fokus zůstane na přesunuté kartě, nebo
na cílové sbalené zóně.

Sloupce i swimlanes lze sbalit a **sbalená zóna zůstává drop targetem**: sbalený sloupec je úzký pruh
(token `--tm-kanban-collapsed-width`), který při dropu kartu appenduje na konec sloupce, a sbalená
swimlane vykreslí `__swimlane-slots` s jedním droppable slotem pro každý sloupec. Board sám nikdy
nemění hostitelský seznam — jen hlásí `KanbanMoveEvent` a hostitel data přeuspořádá (pro persistenci
pořadí je spolehlivější `TargetBeforeItem` než `TargetIndex`).

Kompletní kontrakt — chování sbalených zón, `data-testid`, a11y, tokeny, demo a wireframe role —
popisuje [docs/kanban-board.md](docs/kanban-board.md).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-kanban` | Root (`--swimlanes` varianta, `--dragging` po dobu gesta, `tm-kanban-disabled` při `Disabled`) |
| `tm-kanban__column` / `__header` / `__header-color` / `__header-title` | Sloupec a jeho hlavička |
| `tm-kanban__column--collapsed` | Sbalený sloupec = úzký pruh (svislý titulek, počet, WIP badge); nemaže `board-column-{id}` element |
| `tm-kanban__column-toggle` | Nativní `<button>` pro sbalení/rozbalení sloupce (vždy mimo `ColumnHeaderTemplate`) |
| `tm-kanban__column--drop-target` | Cílová zóna během dragu (sbalený pruh i zúžená buňka); nikdy na `Disabled` boardu |
| `tm-kanban__column--over-limit` | Překročení WIP limitu (přežije i sbalení) |
| `tm-kanban__count` / `__wip-limit` | Počítadla |
| `tm-kanban__cards` / `tm-kanban__cards--virtual` / `__card` / `__empty` | Tělo sloupce s kartami (`--virtual` = scroll kontejner pro `<Virtualize>`), karta a prázdný stav |
| `tm-kanban__drop-indicator` | Vodorovná linka pozice vložení — jen v rozbaleném sloupci |
| `tm-kanban__column-headers` | Sticky řádek hlaviček ve swimlane layoutu (sdílí inset s lane řádky) |
| `tm-kanban__column--header-only` / `__column--lane-cell` | Hlavičková buňka a buňka `(sloupec, lane)` |
| `tm-kanban__swimlane` / `--collapsed` / `__swimlane-header` / `__swimlane-toggle` / `__swimlane-color` / `__swimlane-title` / `__swimlane-count` / `__swimlane-body` | Swimlane |
| `tm-kanban__swimlane-slots` | Tělo SBALENÉ swimlane: pruh se sloty pro drop |
| `tm-kanban__lane-slot` / `--collapsed` / `--drop-target` | Drop slot sbalené lane pro jeden sloupec (pod sbaleným sloupcem úzký, během dragu zvýrazněný; nese `title`/`aria-label` s cílem `{sloupec} / {lane}` a `__slot-color` pruh barvy sloupce) |
| `tm-kanban__slot-color` | Barevná značka sloupce ve slotu sbalené lane (svislá čárka, pod sbaleným sloupcem vodorovný proužek) — viditelná i v klidu (TG-005) |
| `tm-kanban__card--touch-dragging` | Karta zvednutá TOUCH dragem (dlouhý stisk 400 ms přes sdílený pointer-drag.js; stín + z-index, pohyb inline transformem, Blazor během gesta nerenderuje) |
| `tm-kanban__cell--touch-target` | Rozbalená zóna (sloupec/lane buňka) pod prstem během touch dragu |
| `tm-kanban__touch-indicator` | Vodorovná linka pozice vložení touch dragu (pozicuje ji modul, jen v zóně s kartami) |
| `tm-kanban__card--movable` / `__card-content` / `__card-actions` | Karta s ne-drag akcí (rezervovaný roh, fencovaný obsah) |
| `tm-kanban__card-move` / `__card-move-trigger` | Trigger menu „Přesunout…“ |

#### CSS proměnné

| Proměnná | Výchozí | Popis |
|----------|---------|-------|
| `--tm-kanban-column-width` | `280px` | Šířka sloupce — čte ji klasický sloupec, lane buňka i slot sbalené lane, takže se jejich šířky nemohou rozejít |
| `--tm-kanban-collapsed-width` | `48px` | Šířka pruhu sbaleného sloupce (hlavička ve swimlane layoutu i zúžená buňka/lane slot) |
| `--tm-kanban-collapsed-header-height` | `10rem` | Výška svislého titulku sbaleného sloupce ve sticky řádku hlaviček (řádek se roztáhne) |
| `--tm-kanban-lane-slot-height` | `var(--tm-space-8)` | Klidová výška drop slotu sbalené swimlane |
| `--tm-kanban-lane-padding` | `var(--tm-space-2, 0.5rem)` | Padding těla lane / slotů |
| `--tm-kanban-lane-inset` | `calc(var(--tm-kanban-lane-padding) + var(--tm-border-width))` | Levý inset řádku hlaviček — stejný jako inset lane buněk, aby hlavička neseděla o pár px vedle své buňky |
| `--tm-kanban-virtual-max-height` | `520px` | Maximální výška scroll kontejneru `<Virtualize>` (`VirtualizeCards`) |

Barevné tóny sloupců (TG-005): doporučená paleta `--tm-kanban-column-backlog` / `-todo` / `-doing` /
`-review` / `-done` žije v `tokens.css` a na tmavých kořenech se zvedá na 400-tóny (stejná konvence
jako `--tm-chart-series-*`); každá hodnota drží netextový kontrast 3:1 na hlavičkovém panelu v obou
tématech. `KanbanColumn.Color` ji přijímá jako `var(--tm-kanban-column-todo)` — raw hex funguje dál,
ale téma nezmodifikujete.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Columns` | `IReadOnlyList<KanbanColumn>?` | **povinný** | Definice sloupců (`Id`, `Title`, `Color`, `MaxItems` = WIP limit) |
| `Items` | `IReadOnlyList<TItem>?` | **povinný** | Všechny karty boardu |
| `ColumnSelector` | `Func<TItem, string>?` | **povinný** | Sloupec, do kterého karta patří |
| `CardTemplate` | `RenderFragment<TItem>?` | **povinný** | Šablona karty |
| `OnItemMoved` | `EventCallback<KanbanMoveEvent<TItem>>` | — | Přesun do jiného sloupce/lane (nebo append v rámci buňky); nese `TargetIndex` / `TargetBeforeItem` a `From/ToSwimlane` |
| `OnItemReordered` | `EventCallback<KanbanMoveEvent<TItem>>` | — | Změna pořadí v rámci stejné buňky; bez handleru je same-cell drop no-op |
| `OnCardClick` | `EventCallback<TItem>` | — | Aktivace karty (klik, Enter, Space) |
| `SwimlaneSelector` | `Func<TItem, string?>?` | `null` | Seskupení do horizontálních swimlanes; `null` = karta do poslední lane „No value“; bez selectoru se swimlane layout nepoužívá |
| `Swimlanes` | `IReadOnlyList<KanbanSwimlane>?` | `null` | Explicitní lane (pořadí + titulky); bez nich se odvodí z `SwimlaneSelector` podle prvního výskytu |
| `SwimlaneHeaderTemplate` | `RenderFragment<KanbanSwimlane>?` | `null` | Vlastní hlavička swimlane |
| `SwimlanesCollapsible` | `bool` | `true` | Toggle sbalení swimlane v její hlavičce |
| `ColumnsCollapsible` | `bool` | `false` | Toggle sbalení sloupce v každé hlavičce (klasický i swimlane layout). Sbalený sloupec = úzký pruh s titulkem, počtem a WIP badge, bez karet, ale stále drop target (append). Vypnuto = dnešní markup beze změny |
| `CollapsedColumns` | `IReadOnlyCollection<string>?` | `null` | Hostitelský stav sbalených sloupců; `null` = interní stav. Při zapnuté množině toggle jen raise `CollapsedColumnsChanged` |
| `CollapsedColumnsChanged` | `EventCallback<IReadOnlyCollection<string>>` | — | Kompletní nová množina pro `@bind-CollapsedColumns`; nekontrolovaný board si ji aplikuje sám |
| `CollapsedLanes` | `IReadOnlyCollection<string>?` | `null` | Hostitelský stav sbalených swimlanes; lane „No value“ se adresuje konstantou `TmKanbanBoard<TItem>.NoSwimlaneId` |
| `CollapsedLanesChanged` | `EventCallback<IReadOnlyCollection<string>>` | — | Kompletní nová množina pro `@bind-CollapsedLanes` („No value“ lane jako `NoSwimlaneId`) |
| `ColumnHeaderTemplate` | `RenderFragment<KanbanColumn>?` | `null` | Vlastní obsah hlavičky sloupce — nahradí jen obsah, nikdy toggle |
| `EmptyColumnTemplate` | `RenderFragment?` | `null` | Obsah prázdné buňky místo lokalizovaného „No items“ |
| `VirtualizeCards` | `bool` | `false` | Opt-in virtualizace karet ve sloupci (scroll kontejner + `<Virtualize>`) |
| `CardItemSize` | `double` | `88` | Odhadovaná výška řádku karty pro `<Virtualize>` |
| `ShowMoveMenu` | `bool` | `true` | Ne-drag akce „Přesunout…“ na každé kartě; `false` vrátí markup před 2.11 (jen drag + klik, žádný tab stop) |
| `CardLabelSelector` | `Func<TItem, string>?` | `null` | Název karty pro trigger, titulek sheetu, položku „(current)“ a oznámení. Doporučeno nastavit: fallback je `ToString()`, jen když ho typ přepisuje (record), jinak lokalizované „karta {n}“ podle pozice |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže drag & drop, skryje ne-drag akci a nezvýrazní cíle. Sbalování zůstává funkční (čistě view stav) |
| `DataTestId` / `TestIdPrefix` | `string?` | `null` | Root `data-testid`, resp. prefix všech vnitřních `data-testid` (děděno z `TmComponentBase`) |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Modely a eventy

| Typ | Členy |
|-----|-------|
| `KanbanColumn` | `Id`, `Title`, `Color`, `MaxItems` (WIP limit) |
| `KanbanSwimlane` | `Id`, `Title`, `Color` |
| `KanbanMoveEvent<TItem>` | `Item`, `FromColumn`, `ToColumn`, `TargetIndex` (`null` = append / bez pozice), `TargetBeforeItem`, `FromSwimlane`, `ToSwimlane` (`null` = lane „No value“) |
| `TmKanbanBoard<TItem>.NoSwimlaneId` | Veřejná konstanta pro adresování lane „No value“ v `CollapsedLanes`; v `KanbanMoveEvent` se dál mapuje na `null` |

#### Příklady

```razor
<TmKanbanBoard TItem="TaskItem"
    Columns="@(new List<KanbanColumn>
    {
        new("todo", "K vyřízení", Color: "#3b82f6"),
        new("in-progress", "Rozpracované", Color: "#f59e0b", MaxItems: 5),
        new("review", "Ke schválení", Color: "#8b5cf6"),
        new("done", "Hotovo", Color: "#22c55e"),
    })"
    Items="_tasks"
    ColumnSelector="@(t => t.Status)"
    OnItemMoved="HandleMoved"
    OnCardClick="OpenTask">
    <CardTemplate Context="task">
        <div>
            <strong>@task.Title</strong>
            <p class="text-sm text-gray-500">@task.Assignee</p>
            <TmBadge Variant="BadgeVariant.Info" Size="BadgeSize.Sm">@task.Priority</TmBadge>
        </div>
    </CardTemplate>
</TmKanbanBoard>
```

Sbalitelné sloupce s hostitelským stavem a dropem do sbalené zóny:

```razor
<TmKanbanBoard TItem="TaskItem"
    Columns="_columns"
    Items="_tasks"
    ColumnSelector="@(t => t.Status)"
    ColumnsCollapsible="true"
    @bind-CollapsedColumns="_collapsedColumns"
    SwimlaneSelector="@(t => string.IsNullOrEmpty(t.Assignee) ? null : t.Assignee)"
    @bind-CollapsedLanes="_collapsedLanes"
    CardLabelSelector="@(t => t.Title)"
    OnItemMoved="HandleMoved"
    OnItemReordered="HandleMoved">
    <CardTemplate Context="task">@task.Title</CardTemplate>
</TmKanbanBoard>

@code {
    private IReadOnlyCollection<string> _collapsedColumns = ["done"];
    // Lane "No value" se adresuje sentinelem, ne null:
    private IReadOnlyCollection<string> _collapsedLanes = [TmKanbanBoard<TaskItem>.NoSwimlaneId];
}
```

### TmMultiViewList\<TItem\>

Seznam s přepínáním zobrazení (tabulka/karty/seznam) a filtry.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-multi-view-list` | Root |
| `tm-mvl-toolbar` / `-toolbar-left` / `-toolbar-right` | Toolbar |
| `tm-mvl-switcher` / `tm-mvl-switch-table` / `-card` / `-list` / `--active` | Přepínač režimů |
| `tm-mvl-table` / `tm-mvl-row` | Režim tabulky |
| `tm-mvl-card-grid` / `tm-mvl-card` / `-card-avatar` / `-card-body` / `-card-title` | Režim karet |
| `tm-mvl-list` / `tm-mvl-list-item` / `-list-avatar` / `-list-content` / `-list-title` | Režim seznamu |
| `tm-mvl-status` | Status badge |
| `tm-mvl-group-section` / `-group-header` / `-group-toggle` / `-group-label` / `-group-count` | Grouping |
| `tm-mvl-external-filters` | Externí filtry |
| `tm-mvl-virtual-scroll` | Virtualizace |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IEnumerable<TItem>?` | `null` | In-memory data |
| `DataProvider` | `IDataTableDataProvider<TItem>?` | `null` | Server-side provider |
| `ViewContext` | `string` | **povinný** | Unikátní ID view kontextu |
| `ViewMode` | `ViewMode` | `Table` | Aktuální režim: `Table`, `Card`, `List` |
| `ViewModeChanged` | `EventCallback<ViewMode>` | — | Změna režimu |
| `ShowViewSwitcher` | `bool` | `true` | Přepínač zobrazení |
| `ShowSearch` | `bool` | `true` | Vyhledávání |
| `ShowPagination` | `bool` | `true` | Stránkování |
| `DefaultPageSize` | `int` | `25` | Výchozí stránka |
| `PaginationInfoPlacement` | `DataTablePaginationInfoPlacement` | `Summary` | Kde se vypíše rozsah položek: `Summary` (souhrn seznamu), `Pagination` (uvnitř lišty stránkování), `None`. Mini-pagery skupin se netýká |
| `TitleField` | `Func<TItem, string>?` | `null` | Hlavní text |
| `SubTitleField` | `Func<TItem, string>?` | `null` | Podtitulek |
| `AvatarUrlField` | `Func<TItem, string>?` | `null` | URL avataru |
| `StatusLabelField` | `Func<TItem, string>?` | `null` | Text statusu |
| `StatusColorField` | `Func<TItem, string>?` | `null` | Barva statusu |
| `DateField` | `Func<TItem, DateTime?>?` | `null` | Datum |
| `IdField` | `Func<TItem, string>?` | `null` | ID položky |
| `CardTemplate` | `RenderFragment<TItem>?` | `null` | Šablona karty |
| `ListItemTemplate` | `RenderFragment<TItem>?` | `null` | Šablona seznamu |
| `TableRowTemplate` | `RenderFragment<TItem>?` | `null` | Šablona řádku tabulky |
| `OnItemClick` | `EventCallback<TItem>` | — | Klik na položku |
| `EmptyTitle` | `string?` | `null` | Prázdný stav |
| `ScrollMode` | `DataTableScrollMode` | `Pagination` | Scrollovací režim |
| `Appearance` | `DataTableAppearance` | `Card` | `Card` = karta, `Plain` = plochá plocha. Brána povrchu, ne ostatních voleb |
| `ViewSwitcherLabels` | `ViewSwitcherLabels` | `IconsOnly` | `IconsAndText` přidá k ikoně lokalizovaný název |
| `AvatarFallback` | `AvatarFallback` | `None` | `Initials` vykreslí iniciály, když položka nemá URL avataru |
| `ShowItemCount` | `bool` | `false` | Počet položek v toolbaru |
| `Responsive` | `bool` | `false` | Responzivní chování tabulky a seznamu |
| `TableCellLayout` | `TableCellLayout` | `Inline` | `Stacked` dá podtitulek pod titulek ve stejné buňce |
| `CardActivation` | `CardActivation` | `Button` | `StretchedLink` vyžaduje `ItemHref` |
| `ItemHref` | `Func<TItem, string?>?` | `null` | URL pro natažený odkaz karty |
| `MaxCardColumns` | `int?` | `null` | Strop sloupců mřížky karet |
| `StatusVariantField` | `Func<TItem, BadgeVariant>?` | `null` | Varianta status badge; bez něj `Default` |
| `GroupHeaderTemplate` | `RenderFragment<DataGroup<TItem>>?` | `null` | Nahradí vestavěné záhlaví skupiny |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

> Volby na vyžádání (výchozí hodnoty, `Appearance` jako brána povrchu, klávesy mřížky, mobilní sheety, rozsah exportu, náhled výsledků) popisuje [docs/data-table-redesign.md](docs/data-table-redesign.md).

#### Příklady

```razor
<TmMultiViewList TItem="Contact" Items="_contacts" ViewContext="contacts-list"
    TitleField="@(c => c.FullName)"
    SubTitleField="@(c => c.Email)"
    StatusLabelField="@(c => c.IsActive ? "Aktivní" : "Neaktivní")"
    StatusColorField="@(c => c.IsActive ? "green" : "gray")"
    DateField="@(c => c.CreatedAt)"
    OnItemClick="OpenContact">
    <CardTemplate Context="contact">
        <div class="p-4">
            <TmAvatar Name="@contact.FullName" Size="AvatarSize.Md" />
            <h4>@contact.FullName</h4>
            <p>@contact.Email</p>
        </div>
    </CardTemplate>
</TmMultiViewList>
```

---

## Zpětná vazba

### TmAlert

Notifikační zpráva s různými úrovněmi závažnosti.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-alert` | Root |
| `tm-alert--info` / `--success` / `--warning` / `--error` | Severity |
| `tm-alert--filled` / `--outlined` / `--soft` | Varianta |
| `tm-alert__icon` / `__body` / `__title` / `__description` | Části |
| `tm-alert__actions` / `__dismiss` | Akce (actions wrap + `align-items: center`; žádný parametr `ActionsAlignment`) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Severity` | `AlertSeverity` | `Info` | Úroveň: `Info`, `Success`, `Warning`, `Error` |
| `Variant` | `AlertVariant` | `Soft` | Styl: `Soft`, `Filled`, `Outlined` |
| `Title` | `string?` | `null` | Nadpis |
| `ChildContent` | `RenderFragment?` | `null` | Popis |
| `Dismissable` | `bool` | `false` | Zavírací tlačítko |
| `OnDismiss` | `EventCallback` | — | Událost zavření |
| `Icon` | `string?` | `null` | Vlastní ikona |
| `Actions` | `RenderFragment?` | `null` | Akční tlačítka (slot wrapuje a vertikálně centruje; CSS only) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Všechny severity *@
<TmAlert Severity="AlertSeverity.Info" Title="Informace">
    Nová verze je k dispozici.
</TmAlert>

<TmAlert Severity="AlertSeverity.Success" Title="Úspěch">
    Záznam byl úspěšně uložen.
</TmAlert>

<TmAlert Severity="AlertSeverity.Warning" Title="Varování">
    Platnost licence vyprší za 7 dní.
</TmAlert>

<TmAlert Severity="AlertSeverity.Error" Title="Chyba">
    Nepodařilo se uložit záznam.
</TmAlert>

@* Varianty *@
<TmAlert Severity="AlertSeverity.Info" Variant="AlertVariant.Soft">Soft</TmAlert>
<TmAlert Severity="AlertSeverity.Info" Variant="AlertVariant.Filled">Filled</TmAlert>
<TmAlert Severity="AlertSeverity.Info" Variant="AlertVariant.Outlined">Outlined</TmAlert>

@* Zavíratelný *@
<TmAlert Severity="AlertSeverity.Warning" Dismissable="true" OnDismiss="() => _showAlert = false">
    Toto upozornění můžete zavřít.
</TmAlert>

@* S akcemi *@
<TmAlert Severity="AlertSeverity.Error" Title="Chyba připojení">
    <ChildContent>Nelze se připojit k serveru.</ChildContent>
    <Actions>
        <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Outline" OnClick="Retry">
            Zkusit znovu
        </TmButton>
    </Actions>
</TmAlert>
```

### TmModal

Modální okno.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-modal` | Root (overlay) |
| `tm-modal--sm` / `--md` / `--lg` / `--xl` / `--fullscreen` | Velikost |
| `tm-modal--top` / `--bottom` / `--center` | Pozice |
| `tm-modal--animated` / `--visible` | Stavy |
| `tm-modal-overlay` / `tm-modal-container` | Obal |
| `tm-modal-header` / `tm-modal-header-content` / `tm-modal-header-icon` | Hlavička |
| `tm-modal-header-actions` | Slot pro host akce v hlavičce (mezi obsahem a close tlačítkem) |
| `tm-modal-title` / `tm-modal-subtitle` / `tm-modal-close` | Části hlavičky |
| `tm-modal-body` | Tělo |
| `tm-modal-footer` / `tm-modal-btn-ok` / `tm-modal-btn-cancel` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Zobrazit modal |
| `Busy` | `bool` | `false` | Zámek overlay (2.19.0): Escape / overlay / swipe / × no-op, Cancel disabled, OK loading, `aria-busy="true"` na kořeni `TmFocusScope` (i gated). Host pořád shodí `Show`; Tempo neoznamuje |
| `Title` | `string` | `""` | Nadpis |
| `Subtitle` | `string?` | `null` | Podnadpis |
| `Icon` | `string?` | `null` | Ikona v záhlaví |
| `ChildContent` | `RenderFragment?` | `null` | Obsah těla |
| `Footer` | `RenderFragment?` | `null` | Vlastní patička |
| `Size` | `ModalSize` | `Medium` | Velikost: `Small`, `Medium`, `Large`, `XLarge`, `Fullscreen` |
| `Position` | `ModalPosition` | `Center` | Pozice: `Center`, `Top`, `Bottom` |
| `Animated` | `bool` | `true` | Animace otevření |
| `ShowCloseButton` | `bool` | `true` | Zobrazit X tlačítko |
| `HeaderActions` | `RenderFragment?` | `null` | Akce v hlavičce mezi obsahem a close (např. textové „Zavřít" s `ShowCloseButton="false"`); uvnitř focus scope |
| `ShowFooter` | `bool` | `true` | Zobrazit patičku |
| `ShowDefaultFooterButtons` | `bool` | `false` | Zobrazit výchozí tlačítka OK/Cancel |
| `ShowOkButton` | `bool` | `true` | Zobrazit OK |
| `ShowCancelButton` | `bool` | `true` | Zobrazit Cancel |
| `OkButtonText` | `string` | `"OK"` | Text OK tlačítka |
| `CancelButtonText` | `string` | `"Cancel"` | Text Cancel tlačítka |
| `OkButtonVariant` | `ButtonVariant` | `Primary` | Varianta OK tlačítka |
| `OkButtonDisabled` | `bool` | `false` | Zakázat OK tlačítko |
| `CloseOnOverlayClick` | `bool` | `true` | Zavřít klikem na overlay |
| `CloseOnEscape` | `bool` | `true` | Zavřít klávesou Escape. Pending listener se armí už na mount note (`noteReturnTarget(id, handler)`), takže Escape před `ScopeActive` není ztracený |
| `OnClose` | `EventCallback` | — | Událost zavření |
| `OnOk` | `EventCallback` | — | Událost OK |
| `OnOpen` | `EventCallback` | — | Událost otevření |
| `OnFocusRestored` | `EventCallback` | — | Jednou po close, až po deaktivaci trapu a obnově fokusu. Nevyvolá se, pokud trap nikdy nebyl aktivní |
| `Class` | `string?` | `null` | Další CSS třídy na **overlay** (`.tm-modal-overlay`); třída na kořen dialogu přes `DialogAttributes["class"]` |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy na **overlay** (`.tm-modal-overlay`), ne na `role=dialog` |
| `AriaLabelledBy` | `string?` | `null` | Id prvku, který pojmenovává modal (`aria-labelledby` na `TmFocusScope`). Null/whitespace = vygenerované id titulku; scroll-region dál používá `_titleId` |
| `AriaDescribedBy` | `string?` | `null` | Id prvku, který modal popisuje. Spojí se s id subtitle (host id první) |
| `DialogAttributes` | `IReadOnlyDictionary<string, object>?` | `null` | Atributy na kořeni `TmFocusScope` (`role=dialog` po promote). Reserved klíče (`role`, `aria-modal`, `tabindex`, `aria-labelledby`, `aria-describedby`, `aria-busy`, …) se zahodí a zaloguje se varování; `class` se připojí; `id`/`data-testid` přepíší. Host `aria-busy` patří do `Busy` |

#### Příklady

```razor
@* Základní *@
<TmButton OnClick="() => _showModal = true">Otevřít modal</TmButton>

<TmModal Show="_showModal" Title="Nový záznam" OnClose="() => _showModal = false">
    <TmTextInput @bind-Value="_name" Label="Název" />
    <Footer>
        <TmButton Variant="ButtonVariant.Ghost" OnClick="() => _showModal = false">Zrušit</TmButton>
        <TmButton Variant="ButtonVariant.Primary" OnClick="Save">Uložit</TmButton>
    </Footer>
</TmModal>

@* Různé velikosti *@
<TmModal Show="_show" Title="Malý" Size="ModalSize.Small" OnClose="Close">
    <p>Malý modal</p>
</TmModal>

<TmModal Show="_show" Title="Velký" Size="ModalSize.Large" OnClose="Close">
    <p>Velký modal</p>
</TmModal>

<TmModal Show="_show" Title="Fullscreen" Size="ModalSize.Fullscreen" OnClose="Close">
    <p>Fullscreen modal</p>
</TmModal>

@* S výchozími tlačítky *@
<TmModal Show="_show" Title="Potvrzení"
    ShowDefaultFooterButtons="true"
    OkButtonText="Potvrdit"
    CancelButtonText="Zrušit"
    OkButtonVariant="ButtonVariant.Danger"
    OnOk="Confirm"
    OnClose="() => _show = false">
    <p>Opravdu chcete smazat tento záznam?</p>
</TmModal>

@* Modal nahoře, bez overlay kliknutí *@
<TmModal Show="_show" Title="Upozornění" Position="ModalPosition.Top"
    CloseOnOverlayClick="false" CloseOnEscape="false"
    OnClose="Close">
    <p>Důležité upozornění...</p>
</TmModal>
```

### TmDialog

Zjednodušený dialog (alert, confirm, prompt).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dialog` | Root (uvnitř modal-container) |
| `tm-dialog--info` / `--success` / `--warning` / `--error` / `--dangerous` | Varianta |
| `tm-dialog-content` / `-icon` / `-title` / `-message` | Obsah |
| `tm-dialog-input` / `-input-wrapper` | Prompt vstup |
| `tm-dialog-footer` / `-btn-ok` / `-btn-cancel` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Zobrazit dialog |
| `Busy` | `bool` | `false` | Zámek overlay (2.19.0): Escape / overlay / swipe no-op, Cancel disabled, OK loading, `aria-busy="true"` na kořeni `TmFocusScope` (i gated). Host pořád shodí `Show`; Tempo neoznamuje |
| `Type` | `DialogType` | `Alert` | Typ: `Alert`, `Confirm`, `Prompt`, `Custom` |
| `Variant` | `DialogVariant` | `Info` | Barva: `Info`, `Success`, `Warning`, `Error` |
| `Title` | `string` | `""` | Nadpis |
| `Message` | `string` | `""` | Zpráva |
| `DefaultValue` | `string?` | `null` | Výchozí hodnota pro Prompt |
| `PromptPlaceholder` | `string` | `"Enter value..."` | Placeholder pro Prompt |
| `IsDangerous` | `bool` | `false` | Nebezpečná akce (červené OK) |
| `OkButtonText` | `string` | `"OK"` | Text OK |
| `CancelButtonText` | `string` | `"Cancel"` | Text Cancel |
| `ChildContent` | `RenderFragment?` | `null` | Custom obsah |
| `FooterContent` | `RenderFragment?` | `null` | Custom patička |
| `CloseOnEscape` | `bool` | `true` | Zavřít Escape. Pending listener se armí na mount note, takže Escape před `ScopeActive` není ztracený |
| `OnResult` | `EventCallback<bool?>` | — | Výsledek Alert/Confirm |
| `OnPromptResult` | `EventCallback<string?>` | — | Výsledek Prompt |
| `OnFocusRestored` | `EventCallback` | — | Jednou po close, až po deaktivaci trapu a obnově fokusu. Nevyvolá se, pokud trap nikdy nebyl aktivní |
| `InitialFocusTargetId` | `string?` | `null` | Id prvku, který dostane fokus při otevření. Null = interní volba podle typu (Prompt → vstup, Confirm → Cancel, Alert → OK). Stejné jméno a sémantika jako u `TmModal` (2.17.0, §13) |
| `InitialFocusSelector` | `string?` | `null` | CSS selektor cíle počátečního fokusu uvnitř scope; při neshodě fallback na `InitialFocusTargetId` a pak na první fokusovatelný prvek (2.17.0, §13) |
| `RestoreFocus` | `bool` | `true` | `false` → `data-restore-focus="false"`; zavření vnořeného dialogu vrátí fokus do zbývající horní modální vrstvy (2.17.0, §13) |
| `DialogRole` | `string?` | `null` | Role dialogu; null = `IsDangerous ? "alertdialog" : "dialog"`, neprázdná hodnota přebije (2.17.0, §13) |
| `RestoreFocusTargetId` | `string?` | `null` | Id cíle obnovy fokusu mimo dialog. Cíl odpojený v okamžiku zavření se dohledá ještě jednou v ohraničeném okně po odmontování |
| `Class` | `string?` | `null` | Další CSS třídy na **overlay** (`.tm-modal-overlay`); třída na kořen dialogu přes `DialogAttributes["class"]` |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy na **overlay** (`.tm-modal-overlay`), ne na `role=dialog` |
| `AriaLabelledBy` | `string?` | `null` | Id prvku, který pojmenovává dialog (`aria-labelledby` na `TmFocusScope`). Null/whitespace = vygenerované id titulku |
| `AriaDescribedBy` | `string?` | `null` | Id prvku, který dialog popisuje — verbatim na scope. `Message` se nikdy auto-nepopisuje |
| `DialogAttributes` | `IReadOnlyDictionary<string, object>?` | `null` | Atributy na kořeni `TmFocusScope` (`role=dialog` po promote). Reserved klíče (`role`, `aria-modal`, `tabindex`, `aria-labelledby`, `aria-describedby`, `aria-busy`, …) se zahodí a zaloguje se varování; `class` se připojí; `id`/`data-testid` přepíší. Host `aria-busy` patří do `Busy` |

#### Příklady

```razor
@* Alert *@
<TmDialog Show="_showAlert" Type="DialogType.Alert"
    Variant="DialogVariant.Info"
    Title="Informace"
    Message="Operace proběhla úspěšně."
    OnResult="r => _showAlert = false" />

@* Confirm *@
<TmDialog Show="_showConfirm" Type="DialogType.Confirm"
    Variant="DialogVariant.Warning"
    Title="Smazat záznam?"
    Message="Tato akce je nevratná."
    IsDangerous="true"
    OkButtonText="Smazat"
    OnResult="HandleDeleteConfirm" />

@code {
    private void HandleDeleteConfirm(bool? result)
    {
        _showConfirm = false;
        if (result == true) DeleteRecord();
    }
}

@* Prompt *@
<TmDialog Show="_showPrompt" Type="DialogType.Prompt"
    Title="Přejmenovat"
    Message="Zadejte nový název:"
    DefaultValue="@_currentName"
    PromptPlaceholder="Název..."
    OnPromptResult="HandleRename" />

@code {
    private void HandleRename(string? newName)
    {
        _showPrompt = false;
        if (newName is not null) _currentName = newName;
    }
}

@* Custom *@
<TmDialog Show="_showCustom" Type="DialogType.Custom" Title="Vlastní dialog">
    <ChildContent>
        <TmTextInput @bind-Value="_field1" Label="Pole 1" />
        <TmSelect TValue="string" @bind-Value="_field2" Label="Pole 2"
            Options="_options" />
    </ChildContent>
    <FooterContent>
        <TmButton Variant="ButtonVariant.Primary" OnClick="SaveCustom">Uložit</TmButton>
    </FooterContent>
</TmDialog>
```

### TmTooltip

Tooltip při najetí myší.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-tooltip` | Root |
| `tm-tooltip--top` / `--bottom` / `--left` / `--right` | Pozice |
| `tm-tooltip__trigger` / `__content` | Části |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Text` | `string` | **povinný** | Text tooltipu |
| `Position` | `TooltipPosition` | `Top` | Pozice: `Top`, `Bottom`, `Left`, `Right` |
| `Delay` | `int` | `200` | Zpoždění zobrazení (ms) |
| `MaxWidth` | `string` | `"200px"` | Max. šířka |
| `ChildContent` | `RenderFragment?` | `null` | Trigger element |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTooltip Text="Uložit změny">
    <TmButton Icon="@IconNames.Save" />
</TmTooltip>

<TmTooltip Text="Detailní popis akce" Position="TooltipPosition.Bottom" MaxWidth="300px">
    <TmButton>Akce</TmButton>
</TmTooltip>

<TmTooltip Text="Smazat záznam" Position="TooltipPosition.Left">
    <TmButton Icon="@IconNames.Trash" Variant="ButtonVariant.Danger" />
</TmTooltip>
```

### TmSpinner

Indikátor načítání.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-spinner` | Root |
| `tm-spinner-xs` / `-sm` / `-md` / `-lg` | Velikost |
| `tm-spinner-current` / `-primary` / `-white` | Barva |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Size` | `SpinnerSize` | `Sm` | Velikost: `Xs`, `Sm`, `Md`, `Lg` |
| `Color` | `SpinnerColor` | `Current` | Barva: `Current`, `Primary`, `White` |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmSpinner />
<TmSpinner Size="SpinnerSize.Lg" Color="SpinnerColor.Primary" />

@if (_isLoading)
{
    <TmSpinner Size="SpinnerSize.Md" />
}
```

### TmPopover

Vyskakovací panel s libovolným obsahem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-popover` | Root |
| `tm-popover--top` / `--bottom` / `--left` / `--right` | Pozice |
| `tm-popover__trigger` | Trigger element |
| `tm-popover__body` | Tělo |
| `tm-popover__arrow` | Šipka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `TriggerContent` | `RenderFragment` | **povinný** | Trigger element |
| `ChildContent` | `RenderFragment` | — | Obsah popoveru |
| `Position` | `PopoverPosition` | `Bottom` | Pozice: `Top`, `Bottom`, `Left`, `Right` |
| `IsOpen` | `bool?` | `null` | Řízená viditelnost |
| `IsOpenChanged` | `EventCallback<bool>` | — | Změna viditelnosti |
| `ShowArrow` | `bool` | `true` | Zobrazit šipku |
| `CloseOnClickOutside` | `bool` | `true` | Zavřít klikem mimo |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Automatický (hover/click) *@
<TmPopover Position="PopoverPosition.Bottom">
    <TriggerContent>
        <TmButton Variant="ButtonVariant.Outline">Nastavení</TmButton>
    </TriggerContent>
    <ChildContent>
        <div class="p-4 w-64">
            <TmToggle @bind-Value="_darkMode" Label="Tmavý režim" />
            <TmToggle @bind-Value="_notifications" Label="Notifikace" />
        </div>
    </ChildContent>
</TmPopover>

@* Řízený *@
<TmPopover @bind-IsOpen="_showPopover" Position="PopoverPosition.Right">
    <TriggerContent>
        <TmButton OnClick="() => _showPopover = !_showPopover">Info</TmButton>
    </TriggerContent>
    <ChildContent>
        <p>Detailní informace...</p>
    </ChildContent>
</TmPopover>
```

### TmToastContainer

Kontejner pro toast notifikace (umístěte jednou v layoutu).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-toast-container` | Root |
| `tm-toast-container--top-left` / `--top-right` / `--bottom-left` / `--bottom-right` | Pozice |
| `tm-toast` | Jednotlivý toast |
| `tm-toast--info` / `--success` / `--warning` / `--error` | Severity |
| `tm-toast-body` / `-icon` / `-content` / `-title` / `-message` | Části |
| `tm-toast-dismiss` / `tm-toast-progress` / `tm-toast-progress-bar` | Ovládání |

`ToastOptions.TestId` / `ToastPromiseOptions.TestId` (`string?`) namaluje `data-testid` na kořen `.tm-toast` a `{TestId}-message` na `.tm-toast-message`. Persistentní live regiony (`data-toast-live`) se netagují — text je tam duplicitní záměrně, v Playwright používejte `getByTestId`, ne `getByText`. Kontejner nedědí `TmComponentBase`.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Position` | `ToastPosition` | `TopRight` | Pozice: `TopRight`, `TopLeft`, `BottomRight`, `BottomLeft` |
| `MaxVisible` | `int` | `5` | Max. počet viditelných toastů |

#### Příklady

```razor
@* V MainLayout.razor *@
<TmToastContainer Position="ToastPosition.TopRight" MaxVisible="5" />

@* Vyvolání toastu přes službu *@
@inject IToastService ToastService

<TmButton OnClick="@(() => ToastService.ShowSuccess("Záznam uložen"))">Uložit</TmButton>
<TmButton OnClick="@(() => ToastService.ShowError("Chyba při ukládání"))">Chyba</TmButton>
<TmButton OnClick="@(() => ToastService.ShowWarning("Upozornění"))">Varování</TmButton>
<TmButton OnClick="@(() => ToastService.ShowInfo("Informace"))">Info</TmButton>
```

### TmNotificationBell

Ikona zvonečku s počtem notifikací a rozbalovacím seznamem. Badge čte globální `ITmNotificationService.GetUnreadCountAsync`, ne počet unread v 50-položkovém okně dropdownu. Po označení jedné / všech se count znovu dotáže služby. Žádný parametr `UnreadCount`.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-notification-bell` | Kořenový kontejner |
| `tm-notification-bell-button` | Tlačítko zvonečku |
| `tm-notification-badge` | Badge s počtem nepřečtených |
| `tm-notification-dropdown` | Rozbalovací panel |
| `tm-notification-header` | Hlavička panelu |
| `tm-notification-title` | Nadpis v hlavičce |
| `tm-notification-mark-all-read` | Tlačítko „označit vše jako přečtené" |
| `tm-notification-list` | Seznam notifikací |
| `tm-notification-item` | Položka notifikace |
| `tm-notification-unread` | Modifikátor — nepřečtená notifikace |
| `tm-notification-item-content` | Obsah položky |
| `tm-notification-item-title` | Nadpis položky |
| `tm-notification-item-message` | Text zprávy |
| `tm-notification-item-time` | Čas notifikace |
| `tm-notification-unread-dot` | Tečka u nepřečtené |
| `tm-notification-empty` | Prázdný stav |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `CurrentUserId` | `string` | `"demo"` | Recipient id pro `ITmNotificationService` |
| `OnDropdownOpenChanged` | `EventCallback<bool>` | — | Otevření / zavření panelu |
| `MobilePresentation` | `PanelPresentation` | `Popover` | `Auto` = bottom sheet na mobilu |
| `SheetTitle` | `string?` | `null` | Titulek sheetu (jinak lokalizovaný default) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmNotificationBell CurrentUserId="@_currentUserId" />
```

### TmProgressBar

Progress bar s variantami a segmenty.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-progress-bar` | Kořenový kontejner |
| `tm-progress-bar--sm` | Malá velikost |
| `tm-progress-bar--md` | Střední velikost |
| `tm-progress-bar--lg` | Velká velikost |
| `tm-progress-bar--striped` | Pruhovaný styl |
| `tm-progress-bar--animated` | Animovaný styl |
| `tm-progress-bar--indeterminate` | Neurčitý stav |
| `tm-progress-bar--success` | Varianta success |
| `tm-progress-bar--warning` | Varianta warning |
| `tm-progress-bar--error` | Varianta error |
| `tm-progress-bar--gradient` | Varianta gradient |
| `tm-progress-bar__track` | Pozadí (track) |
| `tm-progress-bar__fill` | Vyplněná část |
| `tm-progress-bar__fill--indeterminate` | Animace neurčitého stavu |
| `tm-progress-bar__segment` | Segment (u vícenásobného) |
| `tm-progress-bar__label` | Textový label s procentem |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `double` | `0` | Aktuální hodnota |
| `Max` | `double` | `100` | Maximální hodnota |
| `Size` | `ProgressBarSize` | `Md` | Velikost: `Sm`, `Md`, `Lg` |
| `Variant` | `ProgressBarVariant` | `Default` | Varianta: `Default`, `Success`, `Warning`, `Error`, `Gradient` |
| `ShowLabel` | `bool` | `false` | Zobrazit procenta |
| `LabelFormat` | `string?` | `null` | Formát labelu |
| `Striped` | `bool` | `false` | Pruhovaný |
| `Animated` | `bool` | `false` | Animovaný |
| `Indeterminate` | `bool` | `false` | Neurčitý stav |
| `Segments` | `List<ProgressSegment>?` | `null` | Segmenty pro vícenásobný progress |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmProgressBar Value="75" ShowLabel="true" />
<TmProgressBar Value="30" Variant="ProgressBarVariant.Warning" Striped="true" />
<TmProgressBar Value="90" Variant="ProgressBarVariant.Success" Animated="true" />
<TmProgressBar Indeterminate="true" />

@* Segmentovaný *@
<TmProgressBar Segments="@(new List<ProgressSegment>
{
    new(60, "#22c55e", "Hotovo"),
    new(20, "#f59e0b", "Rozpracované"),
    new(10, "#ef4444", "Chyby"),
})" />
```

### TmSkeleton

Placeholder načítání (skeleton loader).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-skeleton` | Základní skeleton třída |
| `tm-skeleton-circle` | Kruhový tvar |
| `tm-skeleton-rect` | Obdélníkový tvar |
| `tm-skeleton-text` | Textový řádek |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Variant` | `SkeletonVariant` | `Text` | Tvar: `Text`, `Circle`, `Rect` |
| `Width` | `string?` | `null` | Šířka |
| `Height` | `string?` | `null` | Výška |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Skeleton pro text *@
<TmSkeleton Variant="SkeletonVariant.Text" Width="200px" />
<TmSkeleton Variant="SkeletonVariant.Text" Width="150px" />

@* Skeleton pro avatar *@
<TmSkeleton Variant="SkeletonVariant.Circle" Width="40px" Height="40px" />

@* Skeleton pro obrázek *@
<TmSkeleton Variant="SkeletonVariant.Rect" Width="100%" Height="200px" />
```

---

## Overlay

### TmOverlayPanel

Kotvená plovoucí plocha — sdílené primitivum, na kterém stojí plovoucí plochy knihovny:
TmPopover, TmDropdown, TmFilterableDropdown, TmContextMenu, TmSplitButton, TmDatePicker,
TmDateRangePicker, TmDateTimePicker, TmMultiSelect, TmTagPicker, TmEntityPicker,
TmNotificationBell, TmColorPicker, TmMultiColumnComboBox a popupy TmQueryInput. Je to veřejné
API, ale primárně slouží jako společný základ — pro běžné potřeby sáhněte po konkrétní
komponentě, TmOverlayPanel použijte pro vlastní plovoucí plochu, kterou nic z výše uvedeného
nekryje.

Panel se renderuje s `popover="manual"` a otevírá přes HTML Popover API — skončí v top layer
prohlížeče, tedy nad každým z-index stacking kontextem a mimo ořez `overflow`/`transform`
předků (tělo modálu, scrollující sloupec). `overlay.js` ho pozicuje vůči `Anchor`: volí stranu
(`Placement`), příčné zarovnání (`Align`), u okraje viewportu překlopí na opačnou stranu
(`Flip`, jen když je přísně lepší) a dosune ji do viditelné plochy (`Shift`), sleduje scroll
(window i vnitřní kontejnery) a resize. Vyřešenou stranu nese atribut `data-tm-placement`
(čte ho např. šipka TmPopover). Když kotva odscrolluje celá mimo viewport, panel se schová
(`visibility: hidden`) a po návratu kotvy zase ukáže. Zavírá na Escape — jedno gesto zavře jen
nejvrchnější panel (keydown se consumuje a patřičný keyup polkne, takže hostující TmModal či
TmDialog pod ním zůstane) a fokus se vrátí na kotvu — proto kotvu pokládejte na fokusovatelný
prvek (trigger), ne na wrapper. Pointerdown mimo panel i kotvu zavře taky; fokus vrátí na kotvu
jen tehdy, když cíl kliknutí sám fokus vzít neumí — klik do jiného pole si fokus nechá.
Programové zavření (`IsOpen` → `false`, `CloseAsync`) `OnDismissed`
nevyvolává. Kde Popover API chybí, spadne na `position: fixed` s výpočtem containing blocku —
na panelu je pak `data-tm-overlay-fallback`. Obsah se renderuje jen dokud je panel otevřený.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-overlay-panel` | Panel (element v top layer) |
| `tm-overlay-panel--open` | Otevřený stav — přidává overlay.js |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Id` | `string` | generované | Id panelu — nastavte, když na něj má kotva odkazovat (např. `aria-controls`) |
| `Anchor` | `ElementReference` | — | Prvek, vůči kterému se panel pozicuje; bez něj overlay.js použije předchozí sourozenecký element panelu (typické rozložení trigger→panel) |
| `Placement` | `OverlayPlacement` | `Bottom` | Preferovaná strana kotvy (`Top`, `Bottom`, `Left`, `Right`) |
| `Align` | `OverlayAlign` | `Start` | Zarovnání na příčné ose (`Start`, `Center`, `End`) |
| `Offset` | `int` | `4` | Mezera (px) mezi kotvou a panelem na vyřešené straně |
| `ViewportMargin` | `int` | `8` | Minimální odstup (px) od okrajů viewportu |
| `Flip` | `bool` | `true` | Překlopit na opačnou stranu, když preferovaná nemá místo |
| `Shift` | `bool` | `true` | Dosunout panel po příčné ose, aby zůstal ve viewportu |
| `MatchAnchorWidth` | `bool` | `false` | Roztáhnout panel na šířku kotvy (dropdown/select menu) |
| `ConstrainHeight` | `bool` | `false` | Omezit výšku na volné místo na vyřešené straně (respektuje menší CSS `max-height`) a nechat rolovat |
| `CloseOnEscape` | `bool` | `true` | Zavřít na Escape za otevřeného panelu; fokus se vrátí na kotvu |
| `CloseOnOutsidePointerDown` | `bool` | `true` | Zavřít pointerdownem mimo panel i kotvu |
| `IsOpen` | `bool?` | `null` | Řízený stav; `null` = panel si drží vlastní interní stav |
| `IsOpenChanged` | `EventCallback<bool>` | — | Změna stavu (two-way bind) |
| `OnDismissed` | `EventCallback<string>` | — | Zavření uživatelským gestem — `"escape"` nebo `"outside"`; programové zavření ho nevolá |
| `Role` | `string?` | `null` | ARIA role panelu — typicky `menu`, `listbox`, `dialog` nebo `tooltip` |
| `ChildContent` | `RenderFragment?` | `null` | Obsah panelu — renderuje se jen za otevřeného |
| `Class` | `string?` | `null` | Další CSS třídy — komponenty sem předávají vlastní třídu panelu |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy na elementu panelu |

#### Příklady

```razor
<button @ref="_trigger" @onclick="() => _open = !_open">Detail</button>

<TmOverlayPanel Anchor="_trigger"
                IsOpen="_open"
                IsOpenChanged="v => _open = v"
                Placement="OverlayPlacement.Bottom"
                Align="OverlayAlign.Start"
                Role="dialog">
    <p>Panel plave nad modály, overflow kontejnery a transformovanými předky.</p>
</TmOverlayPanel>

@code {
    private ElementReference _trigger;
    private bool _open;
}
```

---

## Navigace

### TmTabs + TmTabPanel

Záložky s obsahem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-tabs` | Kořenový kontejner |
| `tm-tabs--line` | Varianta s čárou |
| `tm-tabs--pill` | Pill varianta |
| `tm-tabs--enclosed` | Enclosed varianta |
| `tm-tabs--wrap` | Wrap overflow (více řádků) |
| `tm-tabs--sticky` | Sticky hlavička (`--tm-tabs-sticky-top`, výchozí `0`) |
| `tm-tabs__header` | Hlavička se záložkami |
| `tm-tab` | Jednotlivá záložka |
| `tm-tab--active` | Aktivní záložka |
| `tm-tab--disabled` | Zakázaná záložka |
| `tm-tab__icon` | Ikona záložky |
| `tm-tab__label` | Text záložky |
| `tm-tab__badge` | Badge v záložce |
| `tm-tabs__panel` | Panel s obsahem záložky |

#### CSS tokeny TmTabs

| Token | Výchozí | Popis |
|-------|---------|-------|
| `--tm-tabs-sticky-top` | `0` | Offset sticky hlavičky (`StickyHeader`), např. `56px` pro podjetí fixní app baru; deklarován na `:root`, takže host přebije override na `:root` nebo na wrapperu |
| `--tm-tabs-scroll-cover` | `var(--tm-bg-surface)` | Barva krycích přechodů okrajových stínů scrollovacího režimu (a pozadí sticky pruhu); Pill ji přepisuje na `var(--tm-bg-muted)`, host s pruhem na jiném pozadí ji přepíše na to pozadí |
| `--tm-tabs-edge-shadow-size` | `var(--tm-space-4)` | Šířka pásu okrajové stíny (gradient i `background-size`) |
| `--tm-tabs-sticky-z-index` | `5` | z-index sticky pruhu; deklarován na `:root`, stylesheet čte bez fallbacku |
| `--tm-tabs-edge-shadow-color` | `var(--tm-border-color)` | Barva okrajového stínu; deklarována na `:root`, stylesheet čte bez fallbacku. Krycí vrstvy malují plný `--tm-tabs-scroll-cover` pás `--tm-tabs-edge-shadow-size` a teprve pak fade |

#### Parametry TmTabs

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ActiveTabId` | `string` | **povinný** | ID aktivní záložky |
| `ActiveTabIdChanged` | `EventCallback<string>` | — | Událost změny |
| `Variant` | `TabVariant` | `Line` | Styl: `Line`, `Pill`, `Enclosed` |
| `Wrap` | `bool` | `false` | Zalamování na více řádků (kompatibilita; totéž co `Overflow="TabsOverflow.Wrap"`) |
| `Overflow` | `TabsOverflow` | `Scroll` | Chování při přetečení: `Scroll` (horizontální scroll s okrajovými stíny) nebo `Wrap` |
| `StickyHeader` | `bool` | `false` | Přilepení hlavičky na horní okraj scroll kontejneru (offset tokenem `--tm-tabs-sticky-top`) |
| `IdPrefix` | `string?` | `null` | Prefix generovaných DOM id (`{prefix}-tab-{id}` / `{prefix}-tabpanel-{id}`); bez něj globální schéma |
| `KeepInactivePanels` | `bool` | `false` | Vykreslit všechny panely, neaktivní s `hidden` (zůstane stav); jinak jen aktivní panel |
| `AriaLabel` | `string?` | `null` | Přístupové jméno tablistu |
| `HeaderLeading` / `HeaderTrailing` | `RenderFragment?` | `null` | Sloty vedle pruhu záložek |
| `ChildContent` | `RenderFragment?` | `null` | TmTabPanel děti |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Parametry TmTabPanel

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Id` | `string` | **povinný** | Unikátní ID záložky |
| `Title` | `string` | **povinný** | Název záložky |
| `Icon` | `string?` | `null` | Ikona |
| `Badge` | `string?` | `null` | Badge text |
| `Disabled` | `bool` | `false` | Zakázáno |
| `ChildContent` | `RenderFragment` | — | Obsah záložky |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Line varianta *@
<TmTabs @bind-ActiveTabId="_activeTab">
    <TmTabPanel Id="general" Title="Obecné">
        <p>Obecné nastavení</p>
    </TmTabPanel>
    <TmTabPanel Id="security" Title="Zabezpečení" Icon="@IconNames.Shield">
        <p>Nastavení zabezpečení</p>
    </TmTabPanel>
    <TmTabPanel Id="notifications" Title="Notifikace" Badge="3">
        <p>Notifikace</p>
    </TmTabPanel>
    <TmTabPanel Id="advanced" Title="Pokročilé" Disabled="true">
        <p>Pokročilé nastavení</p>
    </TmTabPanel>
</TmTabs>

@* Pill varianta *@
<TmTabs @bind-ActiveTabId="_tab" Variant="TabVariant.Pill">
    <TmTabPanel Id="all" Title="Vše">...</TmTabPanel>
    <TmTabPanel Id="active" Title="Aktivní">...</TmTabPanel>
    <TmTabPanel Id="archived" Title="Archivované">...</TmTabPanel>
</TmTabs>

@* Enclosed varianta *@
<TmTabs @bind-ActiveTabId="_tab" Variant="TabVariant.Enclosed">
    <TmTabPanel Id="code" Title="Kód">...</TmTabPanel>
    <TmTabPanel Id="preview" Title="Náhled">...</TmTabPanel>
</TmTabs>
```

### TmContextMenu + TmContextMenuItem

Kontextové menu. `TmContextMenuItem` je native `<button role="menuitem">` — Enter/Space doručí prohlížeč (žádné `@onkeydown`). N319: menu se zavře **před** `OnClick`. WASM Enter na položce je green (`ContextMenuItemEnterWasmE2ETests` na `/feedback`).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-context-menu-wrapper` | Obalovací kontejner |
| `tm-context-menu__trigger` | Trigger element |
| `tm-context-menu` | Samotné menu |
| `tm-context-menu__divider` | Oddělovač |
| `tm-context-menu__item` | Položka menu |
| `tm-context-menu__item--danger` | Nebezpečná položka (červená) |
| `tm-context-menu__item--disabled` | Zakázaná položka |
| `tm-context-menu__item-icon` | Ikona položky |
| `tm-context-menu__item-label` | Text položky |

#### Parametry TmContextMenu

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Trigger` | `RenderFragment` | — | Element, na kterém se otevírá |
| `ChildContent` | `RenderFragment` | — | TmContextMenuItem děti |
| `TriggerTabIndex` | `int?` | `0` | `tabindex` triggeru; `-1` ho vyjme z tab pořadí, když trigger leží uvnitř jiného fokusovatelného prvku (kanban karta) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Parametry TmContextMenuItem

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Label` | `string?` | `null` | Text položky |
| `Icon` | `string?` | `null` | Ikona |
| `Disabled` | `bool` | `false` | Zakázáno |
| `IsDivider` | `bool` | `false` | Oddělovač |
| `IsDangerous` | `bool` | `false` | Nebezpečná akce (červená) |
| `OnClick` | `EventCallback` | — | Událost kliknutí |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmContextMenu>
    <Trigger>
        <div class="p-4 border">Klikněte pravým tlačítkem</div>
    </Trigger>
    <ChildContent>
        <TmContextMenuItem Label="Kopírovat" Icon="@IconNames.Copy" OnClick="Copy" />
        <TmContextMenuItem Label="Vložit" Icon="@IconNames.Clipboard" OnClick="Paste" />
        <TmContextMenuItem IsDivider="true" />
        <TmContextMenuItem Label="Smazat" Icon="@IconNames.Trash" IsDangerous="true" OnClick="Delete" />
    </ChildContent>
</TmContextMenu>
```

### TmNavigationGuard

Ochrana proti ztrátě neuložených změn. Registruje `NavigationManager.RegisterLocationChangingHandler` pro interní navigaci routeru (při rozpracovaných změnách zobrazí potvrzovací `TmDialog`) a volitelně i prohlížečový `beforeunload` prompt pro zavření/refresh záložky. Komponenta pouze hlídá navigaci — nespravuje zámky ani pracovní kopie.

#### CSS třídy

Žádné vlastní — vzhled potvrzovacího dialogu deleguje na `TmDialog` (`tm-dialog`, `tm-dialog-btn-ok`, `tm-dialog-btn-cancel`, …).

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `IsDirty` | `bool` | `false` | Existují neuložené změny? Ignorováno, pokud je nastaven `IsDirtyCallback` |
| `IsDirtyCallback` | `Func<bool>?` | `null` | Alternativa k `IsDirty` — vyhodnocena při každé kontrole navigace |
| `Enabled` | `bool` | `true` | Když `false`, ochrana nikdy neblokuje navigaci ani beforeunload |
| `ConfirmTitle` | `string` | `"Unsaved changes"` | Titulek potvrzovacího dialogu |
| `ConfirmMessage` | `string` | `"You have unsaved changes. If you leave now, they will be lost."` | Text potvrzovacího dialogu |
| `ConfirmLeaveText` | `string` | `"Leave"` | Text tlačítka pro odchod (zahození změn) |
| `CancelText` | `string` | `"Stay"` | Text tlačítka pro zůstání na stránce |
| `BeforeUnloadPrompt` | `bool` | `true` | Registruje i prohlížečový `beforeunload` prompt |
| `OnConfirmLeave` | `EventCallback` | — | Vyvoláno po potvrzení odchodu, těsně před opětovným vydáním navigace |
| `OnCancel` | `EventCallback` | — | Vyvoláno po zrušení odchodu |

Veřejná metoda `Suppress()` obejde ochranu pro bezprostředně následující navigaci — hostitel ji zavolá před programovou navigací po úspěšném uložení, aby se ochrana znovu nezeptala na práci, která byla právě persistována.

#### Příklady

```razor
<TmNavigationGuard @ref="_guard" IsDirty="@_isDirty"
    OnConfirmLeave="@(() => _isDirty = false)" />

<EditForm Model="@_model" OnValidSubmit="SaveAndCloseAsync">
    <TmTextInput @bind-Value="_model.Name"
        ValueChanged="@(v => { _model.Name = v; _isDirty = true; })" />
    <TmButton Type="ButtonType.Submit">Uložit</TmButton>
</EditForm>

@code {
    private TmNavigationGuard? _guard;
    private bool _isDirty;

    private async Task SaveAndCloseAsync()
    {
        await DocumentService.SaveAsync(_model);
        _isDirty = false;
        _guard?.Suppress();
        Navigation.NavigateTo("/documents");
    }
}
```

### TmScrollSpyNav

Sekční in-page navigace s volitelným scroll-spy sledováním aktivní sekce. Položky jsou záměrně minimální (jen `Id`+`Label`) — pro odznaky/stavy použij `ItemTemplate`. Klik vždy plynule scrolluje na odpovídající element podle `id`; `EnableScrollSpy` navíc udržuje aktivní položku synchronizovanou při ručním scrollování.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-scroll-spy-nav` | Kořenový `<nav>` |
| `tm-scroll-spy-nav--siderail` / `--breadcrumb` | Varianta layoutu |
| `tm-scroll-spy-nav__title` | Nadpis (jen SideRail) |
| `tm-scroll-spy-nav__list` | Seznam položek |
| `tm-scroll-spy-nav__item` | Obal položky |
| `tm-scroll-spy-nav__link` | Tlačítko položky (nativní `<button>`, klávesnicově dostupné) |
| `tm-scroll-spy-nav__link--active` | Aktivní položka |
| `tm-scroll-spy-nav__label` | Výchozí text položky (když není `ItemTemplate`) |

Aktivní položka má vždy `aria-current="true"` i `data-active="true"` (ostatní explicitně `"false"`). Dokud klik nebo scroll-spy neurčí jinou, je aktivní první viditelná položka. Stránka, která nechce žádnou aktuální sekci, drží `ActiveId` ve vlastním stavu — hodnota, která není `id` žádné položky, nechá `"false"` všem.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IReadOnlyList<ScrollSpyNavItem>` | `[]` | Sekce k zobrazení; jen `IsVisible == true`, seřazeno podle `Order` |
| `ItemTemplate` | `RenderFragment<ScrollSpyNavItem>?` | `null` | Vlastní vykreslení položky místo výchozího labelu |
| `ActiveId` | `string?` | `null` | Aktivní sekce (`@bind-ActiveId`) |
| `ActiveIdChanged` | `EventCallback<string>` | — | Změna aktivní sekce (klik i scroll-spy) |
| `OnNavigate` | `EventCallback<string>` | — | Explicitní výběr kliknutím |
| `EnableScrollSpy` | `bool` | `false` | Zapne pasivní scroll listener sledující aktivní sekci |
| `ScrollOffset` | `int` | `120` | Práh (px) od horního okraje pro scroll-spy |
| `ScrollContainerSelector` | `string?` | `null` | CSS selektor prvku, který sekcemi skutečně roluje. `null` poslouchá na `window` — což platí jen když roluje samotná stránka; shell s obsahem v `overflow-y: auto` sloupci na window scroll event nikdy nevyvolá a scroll-spy tiše nefunguje. S kontejnerem se `ScrollOffset` měří od jeho horního okraje, ne od okraje viewportu. Selektor, který nic nenajde, spadne zpět na `window` |
| `Variant` | `ScrollSpyNavVariant` | `SideRail` | `SideRail` (svislý, sticky) nebo `Breadcrumb` (vodorovný pruh) |
| `Title` | `string?` | `null` | Nadpis panelu (jen SideRail) |
| `Class` | `string?` | `null` | Další CSS třídy |

`ScrollSpyNavItem` je `record(string Id, string Label, bool IsVisible = true, int Order = 0)`.

#### Příklady

```razor
<div style="display:flex; gap:2rem; align-items:flex-start;">
    <TmScrollSpyNav Items="@_sections" @bind-ActiveId="_activeSection"
        EnableScrollSpy="true" Title="Na této stránce" />

    <div style="flex:1;">
        <section id="overview">...</section>
        <section id="pricing">...</section>
        <section id="faq">...</section>
    </div>
</div>

@code {
    private string? _activeSection;
    private readonly IReadOnlyList<ScrollSpyNavItem> _sections =
    [
        new("overview", "Přehled", Order: 0),
        new("pricing", "Ceník", Order: 1),
        new("faq", "Časté dotazy", Order: 2),
    ];
}
```

---

## Ikony a avatary

### TmIcon

SVG ikona z vestavěné knihovny.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-icon` | Základní třída ikony |
| `tm-icon-xs` | Extra malá velikost |
| `tm-icon-sm` | Malá velikost |
| `tm-icon-md` | Střední velikost |
| `tm-icon-lg` | Velká velikost |
| `tm-icon-xl` | Extra velká velikost |
| `tm-icon-primary` | Primární barva |
| `tm-icon-danger` | Červená barva |
| `tm-icon-success` | Zelená barva |
| `tm-icon-warning` | Žlutá barva |
| `tm-icon-muted` | Tlumená barva |
| `tm-icon-current` | Barva z rodičovského elementu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Name` | `string` | **povinný** | Název ikony (`IconNames.*`) |
| `Size` | `IconSize` | `Md` | Velikost: `Xs`, `Sm`, `Md`, `Lg`, `Xl` |
| `Color` | `IconColor` | `Current` | Barva: `Current`, `Primary`, `Danger`, `Success`, `Warning`, `Muted` |
| `StrokeWidth` | `double` | `2` | Tloušťka čáry |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmIcon Name="@IconNames.Check" />
<TmIcon Name="@IconNames.X" Color="IconColor.Danger" />
<TmIcon Name="@IconNames.AlertTriangle" Color="IconColor.Warning" Size="IconSize.Lg" />
<TmIcon Name="@IconNames.Info" Color="IconColor.Primary" Size="IconSize.Xl" StrokeWidth="1.5" />
<TmIcon Name="@IconNames.Coins" />
<TmIcon Name="@IconNames.CreditCard" />
<TmIcon Name="@IconNames.ImageOff" />
<TmIcon Name="@IconNames.VideoOff" />
<TmIcon Name="@IconNames.Clapperboard" />
<TmIcon Name="@IconNames.ShieldAlert" />
<TmIcon Name="@IconNames.UserX" />
```

Only a direct `IconRegistry.Register` of a built-in name overrides the Lucide geometry (so a host such as BeautyFans `RegisterStudioIcons` survives a Tempo upgrade that added the same name). An `IIconProvider` that claims a built-in name does **not** override it — providers stay a fallback after built-ins.

### TmAvatar

Avatar uživatele (obrázek nebo iniciály).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-avatar` | Základní třída avataru |
| `tm-avatar-xs` | Extra malá velikost |
| `tm-avatar-sm` | Malá velikost |
| `tm-avatar-md` | Střední velikost |
| `tm-avatar-lg` | Velká velikost |
| `tm-avatar-xl` | Extra velká velikost |
| `tm-avatar-2xl` | Dvojnásobně velká velikost |
| `tm-avatar-circle` | Kulatý tvar |
| `tm-avatar-square` | Čtvercový tvar |
| `tm-avatar-image` | Obrázek uvnitř avataru |
| `tm-avatar-fallback` | Fallback s iniciálami |
| `tm-avatar-fallback--icon` | Fallback s dekorativní ikonou uživatele (rozbité `Src` bez `Name`; s neprázdným `Alt` nese `role="img"` + `aria-label`) |
| `tm-avatar-{color}` | Dynamická barva pozadí (gray, blue, green, red, purple) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Src` | `string?` | `null` | URL obrázku |
| `OnImageError` | `EventCallback<string>` | — | Vadné `Src` (argument = URL). Čistý Blazor `@onerror`; při prerenderu se nechytí. |
| `ImageErrorFallback` | `bool` | `true` | Schovat img a ukázat stejné iniciály jako bez `Src`. S neprázdným `Alt` má fallback `role="img"` + `aria-label` (no-Src DOM beze změny). Bez `Name` (nebo jen whitespace) se místo iniciál vykreslí dekorativní ikona `IconNames.User` (`tm-avatar-fallback--icon`), se jménem v `Alt`. Stale `@onerror` z předchozího `Src` se ignoruje. `false` nechá rozbitý img. Změna `Src` (ordinal) resetuje error stav — žádné `RefreshSrc`. |
| `Alt` | `string?` | `null` | Alt text (na error path i `aria-label` fallbacku) |
| `Name` | `string?` | `null` | Jméno (pro generování iniciál) |
| `Size` | `AvatarSize` | `Md` | Velikost: `Xs`, `Sm`, `Md`, `Lg`, `Xl`, `Xxl` |
| `Shape` | `AvatarShape` | `Circle` | Tvar: `Circle`, `Square` |
| `Color` | `AvatarColor` | `Gray` | Barva pozadí |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* S obrázkem *@
<TmAvatar Src="/img/user.jpg" Alt="Jan Novák" />

@* Vadné Src: skryje img a ukáže iniciály (opt-out ImageErrorFallback=false) *@
<TmAvatar Src="/missing.png" Name="Jan Novák" OnImageError="OnAvatarError" />

@* S iniciálami *@
<TmAvatar Name="Jan Novák" Color="AvatarColor.Blue" />
<TmAvatar Name="Marie Svobodová" Color="AvatarColor.Purple" Size="AvatarSize.Lg" />

@* Čtvercový *@
<TmAvatar Name="Firma s.r.o." Shape="AvatarShape.Square" Color="AvatarColor.Green" />

@* Velikosti *@
<TmAvatar Name="JN" Size="AvatarSize.Xs" />
<TmAvatar Name="JN" Size="AvatarSize.Sm" />
<TmAvatar Name="JN" Size="AvatarSize.Md" />
<TmAvatar Name="JN" Size="AvatarSize.Lg" />
<TmAvatar Name="JN" Size="AvatarSize.Xl" />
<TmAvatar Name="JN" Size="AvatarSize.Xxl" />
```

### TmAvatarGroup

Skupina avatarů s limitem a počítadlem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-avatar-group` | Kořenový kontejner skupiny |
| `tm-avatar-group-xs` … `tm-avatar-group-2xl` | Velikostní varianty skupiny |
| `tm-avatar-overflow` | Přetečený avatar (+N) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Max` | `int?` | `null` | Max. viditelných avatarů |
| `TotalCount` | `int` | `0` | Celkový počet (pro "+N") |
| `Size` | `AvatarSize` | `Md` | Velikost avatarů |
| `ChildContent` | `RenderFragment` | — | TmAvatar děti |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmAvatarGroup Max="3" TotalCount="8" Size="AvatarSize.Sm">
    <TmAvatar Name="Jan Novák" Color="AvatarColor.Blue" />
    <TmAvatar Name="Marie Svobodová" Color="AvatarColor.Purple" />
    <TmAvatar Name="Petr Dvořák" Color="AvatarColor.Green" />
    <TmAvatar Name="Eva Černá" Color="AvatarColor.Red" />
</TmAvatarGroup>
```

---

## Pickery

### TmDatePicker

Výběr data s kalendářem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-date-picker` | Kořenový kontejner |
| `tm-picker-label` | Popisek |
| `tm-date-picker-input-row` | Řádek s inputem |
| `tm-date-picker-trigger` | Trigger tlačítko |
| `tm-picker-placeholder` | Placeholder text |
| `tm-date-picker-icon` | Ikona kalendáře |
| `tm-picker-clear` | Tlačítko pro vymazání |
| `tm-picker-clear-slot` | Rezervovaný slot pro × (na `(pointer: coarse)` 44 px) |
| `tm-date-picker-typed` | Opt-in psané datum (`AllowTypedDate`) |
| `tm-date-picker-popup` | Vyskakovací kalendář |
| `tm-date-picker-footer` | Patička kalendáře |
| `tm-date-today-btn` | Tlačítko „Dnes" |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `DateOnly?` | `null` | Vybrané datum |
| `ValueChanged` | `EventCallback<DateOnly?>` | — | Událost změny |
| `MinDate` | `DateOnly?` | `null` | Minimální datum |
| `MaxDate` | `DateOnly?` | `null` | Maximální datum |
| `DateFormat` | `string` | `"dd.MM.yyyy"` | Formát zobrazení |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Required` | `bool` | `false` | Povinné |
| `Label` | `string?` | `null` | Popisek |
| `LabelTrailing` | `RenderFragment?` | `null` | Slot na konci řádku popisku |
| `ReadOnly` | `bool` | `false` | Fokusovatelný trigger, neotevře se, bez clear a bez ikony kalendáře, zámek hlásí `aria-disabled="true"` + `aria-haspopup="false"` (bez `aria-expanded`; `aria-readonly` na buttonu ARIA nepodporuje), read-only plocha jako ostatní vstupy (`--tm-bg-surface-secondary`), bez disabled barev |
| `AriaDescribedBy` | `string?` | `null` | Extra id spojená s kaskádou TmFormField |
| `AllowTypedDate` | `bool` | `false` | Psané datum v CurrentCulture; chybný vstup = neplatný stav, Value se nemění |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Základní *@
<TmDatePicker @bind-Value="_date" Label="Datum narození" />

@* S rozsahem *@
<TmDatePicker @bind-Value="_startDate" Label="Od"
    MinDate="@(DateOnly.FromDateTime(DateTime.Today))"
    MaxDate="@(DateOnly.FromDateTime(DateTime.Today.AddYears(1)))" />

@* Vlastní formát *@
<TmDatePicker @bind-Value="_date" Label="Datum" DateFormat="yyyy-MM-dd" />

@* Povinné *@
<TmDatePicker @bind-Value="_deadline" Label="Termín" Required="true"
    Placeholder="Vyberte termín" />

@* Rozsah dat (dva pickery) *@
<div class="flex gap-4">
    <TmDatePicker @bind-Value="_from" Label="Od" MaxDate="_to" />
    <TmDatePicker @bind-Value="_to" Label="Do" MinDate="_from" />
</div>
```

### TmDateRangePicker

Výběr rozsahu dat s presety.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-date-range-picker` | Kořenový kontejner |
| `tm-picker-label` | Popisek |
| `tm-date-range-input-row` | Řádek s inputem |
| `tm-date-range-trigger` | Trigger tlačítko |
| `tm-picker-placeholder` | Placeholder text |
| `tm-date-picker-icon` | Ikona kalendáře |
| `tm-picker-clear` | Tlačítko pro vymazání |
| `tm-date-range-popup` | Vyskakovací panel |
| `tm-date-range-presets` | Předvolby rozsahů |
| `tm-date-range-preset-btn` | Tlačítko předvolby |
| `tm-date-range-calendars` | Kontejner kalendářů |
| `tm-date-range-footer` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `(DateTime? Start, DateTime? End)` | — | Vybraný rozsah |
| `ValueChanged` | `EventCallback<(DateTime?, DateTime?)>` | — | Událost změny |
| `MinDate` | `DateTime?` | `null` | Min. datum |
| `MaxDate` | `DateTime?` | `null` | Max. datum |
| `DateFormat` | `string` | `"dd.MM.yyyy"` | Formát |
| `Presets` | `IEnumerable<DateRangePreset>?` | `null` | Předdefinované rozsahy |
| `ShowPresets` | `bool` | `true` | Zobrazit presety |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Label` | `string?` | `null` | Popisek |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmDateRangePicker @bind-Value="_dateRange" Label="Období"
    ShowPresets="true" />

@* S vlastními presety *@
<TmDateRangePicker @bind-Value="_range" Label="Období"
    Presets="@(new[]
    {
        new DateRangePreset("Dnes", DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today)),
        new DateRangePreset("Poslední týden", DateOnly.FromDateTime(DateTime.Today.AddDays(-7)), DateOnly.FromDateTime(DateTime.Today)),
        new DateRangePreset("Poslední měsíc", DateOnly.FromDateTime(DateTime.Today.AddMonths(-1)), DateOnly.FromDateTime(DateTime.Today)),
    })" />
```

### TmDateTimePicker

Výběr data a času.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-datetime-picker` | Kořenový kontejner |
| `tm-datetime-picker--invalid` | Nevalidní stav |
| `tm-datetime-picker--readonly` | Pouze pro čtení (bez disabled barev) |
| `tm-picker-label` | Popisek |
| `tm-datetime-picker-body` | Tělo komponenty |
| `tm-datetime-date-section` | Sekce s datem |
| `tm-date-picker-input-row` | Řádek s inputem data |
| `tm-date-picker-trigger` | Trigger tlačítko |
| `tm-date-picker-typed` | Opt-in psané datum (`AllowTypedDate`) |
| `tm-picker-clear-slot` | Rezervovaný slot pro × (na `(pointer: coarse)` 44 px) |
| `tm-date-picker-popup` | Vyskakovací kalendář |
| `tm-datetime-time-section` | Sekce s časem |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `DateTime?` | `null` | Vybraný datum a čas |
| `ValueChanged` | `EventCallback<DateTime?>` | — | Událost změny |
| `MinValue` | `DateTime?` | `null` | Minimum |
| `MaxValue` | `DateTime?` | `null` | Maximum |
| `DateFormat` | `string` | `"dd.MM.yyyy"` | Formát data |
| `ShowSeconds` | `bool` | `false` | Zobrazit sekundy |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Required` | `bool` | `false` | Povinné |
| `HideClear` | `bool` | `false` | Skrýt vymazání |
| `ReadOnly` | `bool` | `false` | Fokusovatelný trigger, neotevře se, bez clear a bez ikony kalendáře, zámek hlásí `aria-disabled="true"` + `aria-haspopup="false"` (bez `aria-expanded`; `aria-readonly` na buttonu ARIA nepodporuje), read-only plocha jako ostatní vstupy (`--tm-bg-surface-secondary`), bez disabled barev |
| `AriaDescribedBy` | `string?` | `null` | Extra id spojená s kaskádou TmFormField |
| `LabelTrailing` | `RenderFragment?` | `null` | Slot na konci řádku popisku |
| `AllowTypedDate` | `bool` | `false` | Psané datum v CurrentCulture; chybný vstup = neplatný stav, Value se nemění |
| `DefaultTime` | `DateTimePickerDefaultTime` | `Midnight` | Čas při prvním výběru dne na prázdném pickeru (`Now` z `TimeProvider`) |
| `Label` | `string?` | `null` | Popisek |
| `TimeLabel` | `string?` | `null` | Volitelný popisek nad časovým (HH:mm) sub-polem; `null` = bez popisku |
| `TriggerId` | `string?` | `null` | Volitelné explicitní id triggeru data, aby ho mohla cílit `<label for>` nadřazené komponenty |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmDateTimePicker @bind-Value="_scheduledAt" Label="Naplánováno na"
    Required="true" Placeholder="Vyberte datum a čas" />

<TmDateTimePicker @bind-Value="_eventStart" Label="Začátek události"
    ShowSeconds="true" MinValue="DateTime.Now" />
```

### TmDateTimeRangePicker

Výběr rozsahu datum + čas.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-datetime-range-picker` | Kořenový kontejner |
| `tm-datetime-range--invalid` | Nevalidní stav |
| `tm-picker-label` | Popisek |
| `tm-datetime-range-body` | Tělo komponenty |
| `tm-datetime-range-section` | Sekce s datem a časem |
| `tm-datetime-range-start` | Sekce „Od" |
| `tm-datetime-range-label` | Label sekce |
| `tm-datetime-range-sep` | Oddělovač |
| `tm-datetime-range-end` | Sekce „Do" |
| `tm-picker-clear` | Tlačítko pro vymazání |
| `tm-field-error` | Chybová zpráva |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `(DateTime? Start, DateTime? End)` | — | Vybraný rozsah |
| `ValueChanged` | `EventCallback<(DateTime?, DateTime?)>` | — | Událost změny |
| `MinValue` | `DateTime?` | `null` | Minimum |
| `MaxValue` | `DateTime?` | `null` | Maximum |
| `Presets` | `IEnumerable<DateRangePreset>?` | `null` | Presety |
| `ShowSeconds` | `bool` | `false` | Zobrazit sekundy |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Label` | `string?` | `null` | Popisek |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmDateTimeRangePicker @bind-Value="_meetingRange" Label="Schůzka"
    ShowSeconds="false" />
```

### TmTimePicker

Výběr času s dropdownem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-time-picker` | Kořenový kontejner |
| `tm-time-picker--invalid` | Nevalidní stav |
| `tm-time-picker--readonly` | Read-only stav — zamčený trigger (jen telefon; na desktopu se trigger nerenderuje) nese read-only plochu (`--tm-bg-surface-secondary`) a `cursor: default` |
| `tm-picker-label` | Popisek |
| `tm-time-picker-body` | Tělo komponenty |
| `tm-picker-clear` | Tlačítko pro vymazání |
| `tm-picker-placeholder` | Placeholder text |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `TimeSpan?` | `null` | Vybraný čas |
| `ValueChanged` | `EventCallback<TimeSpan?>` | — | Událost změny |
| `MinTime` | `TimeSpan?` | `null` | Minimální čas |
| `MaxTime` | `TimeSpan?` | `null` | Maximální čas |
| `ShowSeconds` | `bool` | `false` | Zobrazit sekundy |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Disabled` | `bool` | `false` | Zakázáno |
| `ReadOnly` | `bool` | `false` | Segmenty jsou `readonly` a nesou hodnotu i zámek (`aria-readonly`); tam, kde se segmenty renderují, se trigger vůbec nerenderuje (žádné mrtvé tlačítko). Na telefonu (Auto) trigger zůstává jako nosič hodnoty — bez otvírací ikony, fokusovatelný, neotevře se, zámek hlásí `aria-disabled="true"` + `aria-haspopup="false"` (bez `aria-expanded`/`aria-controls`; `aria-readonly` na buttonu ARIA nepodporuje), `AriaDescribedBy` na něj dosáhne, read-only plocha jako ostatní vstupy (`--tm-bg-surface-secondary`), bez disabled barev |
| `Required` | `bool` | `false` | Povinné |
| `Label` | `string?` | `null` | Popisek |
| `TriggerId` | `string?` | `null` | Volitelné explicitní id clock triggeru, aby ho mohla cílit `<label for>` nadřazené komponenty, když Auto na mobilu skryje segmenty |
| `AriaLabelledBy` | `string?` | `null` | Id, která pojmenují group / overlay / trigger a přebijí `Label` |
| `AriaDescribedBy` | `string?` | `null` | Extra id pro `aria-describedby` segmentů / spinbuttonů i triggeru. Trigger navíc připojuje kaskádu obalujícího `TmFormField` (chyba, pak nápověda) přes `TmDescribedBy.Join` — na telefonu (Auto) je trigger jediný fokusovatelný nosič hodnoty, takže čte nápovědu/chybu pole. Spojená hodnota se NEdává do vnořeného inputu/selektoru (ty kaskádu konzumují samy), takže se id nikdy nezdvojí |
| `EnableSwipe` | `bool` | `false` | Předá `TmTimeSelector.EnableSwipe` v Popup/Auto (opt-in swipe; Segments ignoruje) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTimePicker @bind-Value="_startTime" Label="Začátek" Required="true" />

<TmTimePicker @bind-Value="_endTime" Label="Konec"
    MinTime="@(new TimeSpan(8, 0, 0))"
    MaxTime="@(new TimeSpan(18, 0, 0))" />
```


### TmTimeSelector

Inline APG spinbutton výběr času: hodiny/minuty/(sekundy) s +/−, volitelným AM/PM, mřížkou hodin/minut, hostovanými předvolbami a JS modulem (klávesy, typeahead, auto-repeat, fit, opt-in swipe). Smlouva: [docs/time-selector.md](docs/time-selector.md), [ADR-0007](docs/adr/0007-time-selector.md). Demo `/time-input`.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-time-selector` | Kořenová skupina |
| `tm-time-selector--disabled` | Zakázaný stav |
| `tm-time-selector--readonly` | Pouze pro čtení |
| `tm-time-selector--invalid` | Nevalidní stav |
| `tm-time-selector__spin` | Spinbutton (při `EnableSwipe` nese `touch-action: none`) |
| `tm-time-selector__step` | Tlačítko +/− |

#### Parametry (Fáze 8)

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `EnableSwipe` | `bool` | `false` | Opt-in svislý swipe na spinbuttonu (24 px = 1 krok, swipe nahoru = +). Default `false` nemění DOM/CSS/chování |
| `AllowTyping` | `bool` | `true` | Typeahead a „Zadat z klávesnice“ na Mobile/Tablet regular; ve fit `square` se nikdy nenabízí |

#### Příklady

```razor
<TmTimeSelector @bind-Value="_time" HourCycle="TimeHourCycle.H23" EnableSwipe="true" />
```
### TmTimeInput

Nízkoúrovňový vstup pro čas (hodiny:minuty[:sekundy]). Hodnota mimo `MinTime`/`MaxTime` zůstane na obrazovce a je `aria-invalid` — nikdy se tiše nezahodí. `HourCycle=Auto` následuje kulturu (`en-US` 12h s AM/PM, `cs`/`sk`/`fr` 24h). Na `(pointer: coarse)` mají segmenty podlahu `--tm-touch-target` (44 px).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-time-input-wrap` | Obal (segmenty + chybová zpráva) |
| `tm-time-input` | Kontejner segmentů |
| `tm-time-input--disabled` | Zakázaný stav |
| `tm-time-input--invalid` | Nevalidní stav (mimo rozsah / host `Invalid`) |
| `tm-time-input--readonly` | Pouze pro čtení |
| `tm-time-input--empty` | Prázdný placeholder (`EmptyAsPlaceholder`) |
| `tm-time-input__error` | Chybová zpráva pod segmenty |
| `tm-time-input__period` | AM/PM přepínač (12h) |
| `tm-time-seg` | Segment času |
| `tm-time-seg--hours` | Segment hodin |
| `tm-time-seg--minutes` | Segment minut |
| `tm-time-seg--seconds` | Segment sekund |
| `tm-time-sep` | Oddělovač (dvojtečka) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `TimeOnly?` | `null` | Hodnota |
| `ValueChanged` | `EventCallback<TimeOnly?>` | — | Událost změny (včetně hodnoty mimo min/max) |
| `ValueExpression` | `Expression<Func<TimeOnly?>>?` | `null` | Vazba na `EditContext.NotifyFieldChanged` (`@bind-Value`) |
| `ShowSeconds` | `bool` | `false` | Zobrazit sekundy |
| `Disabled` | `bool` | `false` | Zakázáno |
| `ReadOnly` | `bool` | `false` | Pouze pro čtení (nikdy se nepřiřazuje uvnitř komponenty) |
| `EmptyAsPlaceholder` | `bool` | `false` | Prázdné segmenty místo 00:00; TmDateTimePicker zapíná |
| `MinTime` | `TimeOnly?` | `null` | Inclusive minimum — mimo rozsah se nezahodí |
| `MaxTime` | `TimeOnly?` | `null` | Inclusive maximum — mimo rozsah se nezahodí |
| `InputId` | `string?` | `null` | Volitelné id aplikované na segment hodin, aby ho mohla cílit nadřazená `<label for>` |
| `Id` | `string?` | `null` | Prefix chybového elementu (`{Id}-error`) |
| `Invalid` | `bool` | `false` | `aria-invalid` na segmentech (vlastník pickeru / TmFormField) |
| `ErrorText` | `string?` | `null` | Hostovská chybová zpráva (přebije lokalizovanou min/max) |
| `AriaDescribedBy` | `string?` | `null` | Extra `aria-describedby` na každém segmentu |
| `HourCycle` | `TimeHourCycle` | `Auto` | 12h / 24h; `Auto` z kultury |
| `Culture` | `CultureInfo?` | `null` | Kultura pro `HourCycle.Auto` a formát chyby |

#### Příklady

```razor
<TmTimeInput @bind-Value="_time" ShowSeconds="true" />

<TmTimeInput @bind-Value="_time"
             MinTime="@(new TimeOnly(8, 0))"
             MaxTime="@(new TimeOnly(17, 0))"
             HourCycle="TimeHourCycle.H12" />
```

### TmTimeRangePicker

Výběr časového rozsahu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-time-range-picker` | Kořenový kontejner |
| `tm-time-range--invalid` | Nevalidní stav |
| `tm-picker-label` | Popisek |
| `tm-time-range-body` | Tělo komponenty |
| `tm-time-range-section` | Sekce rozsahu |
| `tm-time-range-from` | Sekce „Od" |
| `tm-time-range-label` | Label sekce |
| `tm-time-range-sep` | Oddělovač |
| `tm-time-range-to` | Sekce „Do" |
| `tm-time-range-swap-btn` | Tlačítko pro prohození |
| `tm-field-error` | Chybová zpráva |
| `tm-time-range-duration` | Zobrazení trvání |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `(TimeSpan? Start, TimeSpan? End)` | — | Rozsah |
| `ValueChanged` | `EventCallback<(TimeSpan?, TimeSpan?)>` | — | Událost změny |
| `ShowDuration` | `bool` | `false` | Zobrazit trvání |
| `ShowSwapButton` | `bool` | `false` | Tlačítko pro prohození |
| `ShowSeconds` | `bool` | `false` | Zobrazit sekundy |
| `Label` | `string?` | `null` | Popisek |
| `Disabled` | `bool` | `false` | Zakázáno |
| `EnableSwipe` | `bool` | `false` | Předá `TmTimePicker.EnableSwipe` oběma koncům v Popup/Auto; Segments ignoruje |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTimeRangePicker @bind-Value="_workHours" Label="Pracovní doba"
    ShowDuration="true" ShowSwapButton="true" />
```

### TmCalendarView

Měsíční kalendářní pohled s událostmi.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-calendar-view` | Kořenový kontejner |
| `tm-calendar` | Kalendář |
| `tm-cal-nav` | Navigace (měsíc/rok) |
| `tm-cal-nav-btn` | Navigační tlačítko |
| `tm-cal-prev` | Předchozí měsíc |
| `tm-cal-next` | Následující měsíc |
| `tm-cal-title` | Nadpis měsíce/roku |
| `tm-cal-grid` | Mřížka dnů |
| `tm-cal-header-cell` | Hlavička dne v týdnu |
| `tm-calendar-view__day-cell` | Buňka dne |
| `tm-cal-day` | Den |
| `tm-cal-day--other-month` | Den z jiného měsíce |
| `tm-cal-day--today` | Dnešní den |
| `tm-cal-day--selected` | Vybraný den |
| `tm-cal-day--disabled` | Zakázaný den |
| `tm-calendar-view__highlighted` | Zvýrazněný den |
| `tm-calendar-view__event` | Událost v kalendáři |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `SelectedDate` | `DateTime?` | `null` | Vybrané datum |
| `OnDateClick` | `EventCallback<DateTime>` | — | Klik na datum |
| `Events` | `IEnumerable<ICalendarEvent>?` | `null` | Události |
| `OnEventClick` | `EventCallback<ICalendarEvent>` | — | Klik na událost |
| `MinDate` | `DateTime?` | `null` | Min. datum |
| `MaxDate` | `DateTime?` | `null` | Max. datum |
| `HighlightedDates` | `IEnumerable<DateTime>?` | `null` | Zvýrazněné dny |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmCalendarView SelectedDate="DateTime.Today"
    OnDateClick="HandleDateClick"
    Events="_calendarEvents"
    OnEventClick="OpenEvent" />
```

---

## Formuláře a validace

### TmFormField

Obalový komponent formulářového pole s label, chybou a helpem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-form-field` | Kořenový kontejner |
| `tm-form-field--error` | Stav s chybou |
| `tm-form-field-label` | Popisek pole |
| `tm-form-field-required` | Hvězdička u povinného pole |
| `tm-form-field-control` | Obal pro vstupní element |
| `tm-form-field-help` | Nápověda pod polem |
| `tm-form-field-error` | Chybová zpráva |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Label` | `string?` | `null` | Popisek |
| `Required` | `bool` | `false` | Zobrazit hvězdičku |
| `HelpText` | `string?` | `null` | Pomocný text |
| `ErrorMessage` | `string?` | `null` | Chybová zpráva |
| `ChildContent` | `RenderFragment?` | `null` | Vstupní prvek |
| `For` | `string?` | `null` | Hodnota for atributu labelu |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže pole |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFormField Label="Email" Required="true" ErrorMessage="@_emailError" HelpText="Zadejte firemní email">
    <TmTextInput @bind-Value="_email" Type="email" />
</TmFormField>

<TmFormField Label="Poznámka">
    <TmTextArea @bind-Value="_note" Rows="4" />
</TmFormField>
```

### TmValidatedField

Textový vstup s automatickou integrací do EditContext pro validaci. Podporuje stejné parametry jako TmTextInput — parametry `Error`, `IsValid` a `ShowValidationIcons` se řídí automaticky z EditContext.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-validated-field` | Kořenový kontejner |
| `tm-input-label` | Popisek pole |
| `tm-input-label-required` | Hvězdička u povinného pole |
| `tm-input-help-text` | Nápověda pod polem |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Label` | `string?` | `null` | Popisek |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Type` | `string` | `"text"` | HTML typ vstupu |
| `Required` | `bool` | `false` | Povinné pole — hvězdička u popisku a od 2.9.0 i propis na vnitřní `<input>` jako `required` + `aria-required` (dřív se propsalo jen do hvězdičky) |
| `HelpText` | `string?` | `null` | Pomocný text |
| `Id` | `string` | auto | HTML id |
| `LeftIcon` | `string?` | `null` | Ikona vlevo |
| `RightIcon` | `string?` | `null` | Ikona vpravo |
| `Disabled` | `bool` | `false` | Zakázaný vstup |
| `ReadOnly` | `bool` | `false` | Pouze ke čtení |
| `TabIndex` | `int` | `0` | Tab pořadí |
| `AutoFocus` | `bool` | `false` | Automatický focus |
| `Class` | `string?` | `null` | Další CSS třídy |
| `OnKeyDown` | `EventCallback<KeyboardEventArgs>` | — | Stisk klávesy |
| `OnKeyUp` | `EventCallback<KeyboardEventArgs>` | — | Uvolnění klávesy |
| `OnKeyPress` | `EventCallback<KeyboardEventArgs>` | — | Stisk znaku |
| `OnFocus` | `EventCallback<FocusEventArgs>` | — | Získání focusu |
| `OnBlur` | `EventCallback<FocusEventArgs>` | — | Ztráta focusu |
| `Value` | `string` | `""` | Aktuální hodnota |
| `ValueChanged` | `EventCallback<string>` | — | Událost změny |
| `ValueExpression` | `Expression<Func<string>>?` | `null` | Výraz pro identifikaci pole (automaticky z @bind) |
| `AutoComplete` | `string?` | `null` | HTML autocomplete atribut: `on`, `off`, `email`, `name`, `username`, `new-password`, ... |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy předané do vnitřního inputu |

> **Automaticky z EditContext** (nelze nastavit ručně): `Error`, `IsValid`, `ShowValidationIcons`

`IsValid` znamená „pole prošlo validací bez chyb" — zelený rámeček a ikona se ukážou až po reálném
validačním průchodu `EditContextu` (`OnValidationRequested` / `OnValidationStateChanged`), ve kterém
pole nemá žádné zprávy; pole, do kterého se jen psalo, se za validní neprohlásí. Do 2.9.0 stačilo,
že pole obsahovalo text, takže se za validní tvářilo i pole, které nikdo nevalidoval. Bez
`EditContextu` (mimo `EditForm`) zůstává pole neutrální pořád — není co validovat.

#### Příklady

```razor
@* Základní *@
<EditForm Model="_model">
    <FluentValidationValidator />

    <TmValidatedField Label="Jméno" Required="true"
        @bind-Value="_model.FirstName" Placeholder="Zadejte jméno" />

    <TmValidatedField Label="Email" Required="true" Type="email"
        @bind-Value="_model.Email" Placeholder="user@example.com"
        LeftIcon="@IconNames.Mail" />
</EditForm>

@* S ikonami a klávesovými událostmi *@
<TmValidatedField Label="Telefon" @bind-Value="_model.Phone"
    LeftIcon="@IconNames.Phone" Placeholder="+420..."
    OnBlur="ValidatePhone" />

@* Disabled / ReadOnly *@
<TmValidatedField Label="Kód" @bind-Value="_model.Code" ReadOnly="true" />
<TmValidatedField Label="ID" @bind-Value="_model.Id" Disabled="true" />

@* AutoFocus na první pole *@
<TmValidatedField Label="Jméno" @bind-Value="_model.Name"
    AutoFocus="true" Required="true" />

@* S custom třídou *@
<TmValidatedField Label="Poznámka" @bind-Value="_model.Note"
    Class="my-custom-input" HelpText="Nepovinné pole" />

@* S AutoComplete (doporučeno pro formuláře) *@
<EditForm Model="_model">
    <FluentValidationValidator />
    
    <TmValidatedField Label="Jméno" @bind-Value="_model.FirstName"
        AutoComplete="given-name" Required="true" />
    <TmValidatedField Label="Příjmení" @bind-Value="_model.LastName"
        AutoComplete="family-name" Required="true" />
    <TmValidatedField Label="Email" @bind-Value="_model.Email" Type="email"
        AutoComplete="email" Required="true" />
    <TmValidatedField Label="Telefon" @bind-Value="_model.Phone" Type="tel"
        AutoComplete="tel" />
    <TmValidatedField Label="Heslo" @bind-Value="_model.Password" Type="password"
        AutoComplete="new-password" Required="true" />
</EditForm>

@* S AdditionalAttributes *@
<TmValidatedField Label="Uživatelské jméno" @bind-Value="_model.Username"
    AutoComplete="username"
    AdditionalAttributes="@(new() { ["autocorrect"] = "off", ["autocapitalize"] = "none" })" />
```

### TmValidationSummary

Souhrn všech validačních chyb formuláře.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-validation-summary` | Kořenový kontejner |
| `tm-validation-summary-header` | Hlavička |
| `tm-validation-summary-icon` | Ikona varování |
| `tm-validation-summary-title` | Nadpis |
| `tm-validation-summary-body` | Tělo |
| `tm-validation-summary-list` | Seznam chyb |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis chyb |
| `ShowErrorsList` | `bool` | `true` | Zobrazit seznam chyb |
| `Class` | `string?` | `null` | Další CSS třídy |
| `ManualMode` | `bool` | `false` | Ruční řízení viditelnosti |
| `Show` | `bool` | `false` | Viditelnost (jen v ManualMode) |
| `GroupBy` | `Func<string, string>?` | `null` | Seskupení podle textu zprávy (2.12) |
| `OnMessageClick` | `EventCallback<string>` | — | Klik na zprávu (2.12) |
| `ItemTemplate` | `RenderFragment<string>?` | `null` | Šablona zprávy (2.12) |
| `GroupItemsBy` | `Func<ValidationSummaryItem, string>?` | `null` | Seskupení podle pole (2.13); mix s GroupBy → ArgumentException |
| `OnItemClick` | `EventCallback<ValidationSummaryItem>` | — | Klik s identitou pole (2.13); mix s OnMessageClick → ArgumentException |
| `ItemTemplateWithField` | `RenderFragment<ValidationSummaryItem>?` | `null` | Šablona s polem (2.13); mix s ItemTemplate → ArgumentException |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<EditForm Model="_model" OnValidSubmit="Submit">
    <FluentValidationValidator />
    <TmValidationSummary Title="Opravte následující chyby:" />
    @* ... pole formuláře ... *@
</EditForm>

@* Ruční režim *@
<TmValidationSummary ManualMode="true" Show="_hasErrors" Title="Chyby" />
```

### TmFormValidationMessage

Validační zpráva pro konkrétní pole.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-form-validation-message` | Kořenový kontejner |
| `tm-form-validation-message-item` | Položka zprávy |
| `tm-form-validation-message-icon` | Ikona |
| `tm-form-validation-message-text` | Text zprávy |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `For` | `Expression<Func<object>>` | **povinný** | Výraz identifikující pole |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTextInput @bind-Value="_model.Name" Label="Jméno" />
<TmFormValidationMessage For="() => _model.Name" />
```

### TmInlineEdit

Inline editace textu (kliknutím se aktivuje editační režim).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-inline-edit` | Kořenový kontejner |
| `tm-inline-edit--disabled` | Zakázaný stav |
| `tm-inline-edit-input` | Editační input |
| `tm-inline-edit-input--error` | Input s chybou |
| `tm-inline-edit-error` | Chybová zpráva |
| `tm-inline-edit-display` | Zobrazovací režim |
| `tm-inline-edit-display--placeholder` | Placeholder v zobrazovacím režimu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | Aktuální hodnota |
| `OnSave` | `EventCallback<string>` | — | Událost uložení |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Validate` | `Func<string, string?>?` | `null` | Validační funkce (vrací chybu nebo null) |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Základní *@
<TmInlineEdit Value="@_title" OnSave="v => _title = v" />

@* S validací *@
<TmInlineEdit Value="@_name" OnSave="SaveName"
    Validate="@(v => string.IsNullOrWhiteSpace(v) ? "Název nesmí být prázdný" : null)" />

@* S placeholderem *@
<TmInlineEdit Value="@_description" OnSave="SaveDesc"
    Placeholder="Klikněte pro zadání popisu" />
```

### TmFormSection

Sekce formuláře s nadpisem a možností sbalení.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-form-section` | Kořenový kontejner |
| `tm-form-section-header` | Hlavička sekce |
| `tm-form-section-header--collapsible` | Hlavička sbalitelné sekce |
| `tm-form-section-title` | Nadpis sekce |
| `tm-form-section-toggle` | Tlačítko pro sbalení/rozbalení |
| `tm-form-section-desc` | Popis sekce |
| `tm-form-section-body` | Tělo sekce |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis sekce |
| `Description` | `string?` | `null` | Popis sekce |
| `ChildContent` | `RenderFragment` | — | Obsah sekce |
| `Collapsible` | `bool` | `false` | Lze sbalit |
| `CollapsedByDefault` | `bool` | `false` | Ve výchozím stavu sbaleno |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFormSection Title="Osobní údaje" Description="Základní informace o uživateli">
    <TmFormRow>
        <TmTextInput @bind-Value="_model.FirstName" Label="Jméno" />
        <TmTextInput @bind-Value="_model.LastName" Label="Příjmení" />
    </TmFormRow>
</TmFormSection>

<TmFormSection Title="Pokročilé nastavení" Collapsible="true" CollapsedByDefault="true">
    <TmTextArea @bind-Value="_model.Notes" Label="Poznámky" />
</TmFormSection>
```

### TmFormRow

Řádek formuláře s automatickým rozvržením sloupců.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-form-row` | Kořenový kontejner |
| `tm-form-row--cols-{N}` | Počet sloupců (dynamicky, např. `tm-form-row--cols-2`) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ChildContent` | `RenderFragment` | — | Pole v řádku |
| `Columns` | `int` | `2` | Počet sloupců |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFormRow>
    <TmTextInput @bind-Value="_model.FirstName" Label="Jméno" />
    <TmTextInput @bind-Value="_model.LastName" Label="Příjmení" />
</TmFormRow>

<TmFormRow Columns="3">
    <TmTextInput @bind-Value="_model.City" Label="Město" />
    <TmTextInput @bind-Value="_model.Street" Label="Ulice" />
    <TmTextInput @bind-Value="_model.Zip" Label="PSČ" />
</TmFormRow>
```

### TmDynamicFormRenderer

Dynamický renderer formuláře z definic polí (metadata-driven).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dynamic-form` | Kořenový kontejner |
| `tm-dynamic-form--2col` | Dvousloupcový layout |
| `tm-dynamic-form--3col` | Třísloupcový layout |
| `tm-dynamic-form__field` | Formulářové pole |
| `tm-input-label` | Popisek pole |
| `tm-dynamic-form__required` | Hvězdička u povinného pole |
| `tm-dynamic-form__input` | Textový input |
| `tm-dynamic-form__textarea` | Textarea |
| `tm-dynamic-form__checkbox-label` | Label checkboxu |
| `tm-dynamic-form__checkbox` | Checkbox |
| `tm-dynamic-form__select` | Select |
| `tm-dynamic-form__help` | Nápověda |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Values` | `Dictionary<string, object?>` | — | Hodnoty polí |
| `ValuesChanged` | `EventCallback<Dictionary<string, object?>>` | — | Změna hodnot |
| `ReadOnly` | `bool` | `false` | Pouze ke čtení |
| `Columns` | `int` | `1` | Počet sloupců |
| `OnFieldChanged` | `EventCallback<(string FieldKey, object? Value)>` | — | Změna konkrétního pole |
| `Disabled` | `bool` | `false` | Zakáže formulář |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Pole jsou definována dynamicky (např. z API/DB) *@
<TmDynamicFormRenderer
    Values="_formValues"
    ValuesChanged="v => _formValues = v"
    Columns="2"
    OnFieldChanged="HandleFieldChange" />

@code {
    private Dictionary<string, object?> _formValues = new()
    {
        ["name"] = "Jan",
        ["email"] = "jan@example.com",
        ["age"] = 30,
    };

    // Definice polí se předávají přes DynamicFieldDefinition
    // (typicky z backendu nebo konfigurace)
}
```

---

## DataTable

Nové opt-in režimy a výchozí hodnoty popisuje [průvodce redesignem datové tabulky](docs/data-table-redesign.md).

### TmDataTable\<TItem\>

Kompletní datová tabulka s řazením, filtrováním, stránkováním, groupingem a virtualizací.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-data-table-wrapper` | Kořenový obal |
| `tm-data-table` | Element `<table>` |
| `tm-data-table-toolbar` | Toolbar nad tabulkou |
| `tm-data-table-toolbar-left` | Levá strana toolbaru |
| `tm-data-table-toolbar-right` | Pravá strana toolbaru |
| `tm-data-table-external-filters` | Oblast externích filtrů |
| `tm-data-table-selection-bar` | Lišta výběru řádků |
| `tm-data-table-group-zone` | Zóna pro přetahování sloupců (grouping) |
| `tm-data-table-group-zone--dragover` | Stav přetahování nad zónou |
| `tm-data-table-group-placeholder` | Placeholder v zóně |
| `tm-data-table-group-chip` | Chip seskupeného sloupce |
| `tm-data-table-group-chip-remove` | Odebrání chipu |
| `tm-data-table-group-actions` | Akce groupingu |
| `tm-data-table-group-expand-all` | Rozbalit vše |
| `tm-data-table-group-collapse-all` | Sbalit vše |
| `tm-col-check` | Sloupcový checkbox |
| `tm-col-sortable` | Seřaditelný sloupec |
| `tm-col-groupable` | Seskupitelný sloupec |
| `tm-col-sorted-asc` | Řazení vzestupně |
| `tm-col-sorted-desc` | Řazení sestupně |
| `tm-sort-icon` | Ikona řazení. Barvu bere z `--tm-sort-indicator-idle`, ve stavu `tm-sort-asc`/`tm-sort-desc` z `--tm-sort-indicator-active`; ŽÁDNÁ `opacity` — vnořené průhlednosti se násobí a výsledná barva by pak nebyla nikde napsaná. |
| `tm-filter-row` | Řádek filtrů |
| `tm-col-filter` | Filtr sloupce |
| `tm-col-filter-input` | Input filtru |
| `tm-col-filter-input-wrap` | Obal inputu filtru |
| `tm-col-filter-select` | Select filtru |
| `tm-col-filter-clear` | Vymazání filtru |
| `tm-row-selected` | Vybraný řádek |
| `tm-data-table-mobile-only` | Ovládací prvek jen pro úzký kontejner (< 640px) — mobilní „Řazení“ a „Filtry“ u `MobileLayout=Cards`; v širokém kontejneru skrytý |
| `tm-pagination-container` | Kontejner stránkování |

> **TmDataTableColumn** je bezhlavový deskriptorový komponent — nerendruje žádné vlastní HTML/CSS.

#### Klíčové parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IEnumerable<TItem>?` | `null` | In-memory data |
| `DataProvider` | `IDataTableDataProvider<TItem>?` | `null` | Server-side data provider |
| `ChildContent` | `RenderFragment` | — | Definice sloupců |
| `IsLoading` | `bool` | `false` | Stav načítání |
| `Selectable` | `bool` | `false` | Checkboxy pro výběr řádků |
| `ShowSearch` | `bool` | `true` | Vyhledávání |
| `ShowColumnPicker` | `bool` | `true` | Výběr sloupců |
| `ShowPagination` | `bool` | `true` | Stránkování. `false` u klientské tabulky (`Items`) znamená **nekrájet** — vykreslí se všechny předané položky, protože pager je jediný prvek, kterým se dá dosáhnout na stránky 2..N. Serverového stránkování přes `DataProvider` se to netýká |
| `DefaultPageSize` | `int` | `25` | Počáteční velikost stránky; přečte se jednou při inicializaci a `PageSize` ji přebíjí |
| `PageSize` | `int?` | `null` | **Řízená** velikost stránky. Vyhrává nad `DefaultPageSize` (včetně prvního dotazu `DataProvider`) a změna po mountu tabulku přestránkuje na místě, bez remountu. Změna vždy vrací na stránku 1 |
| `PageSizeChanged` | `EventCallback<int>` | — | Umožňuje `@bind-PageSize`. Vystřelí při změně z vestavěného výběru, z `ChangePageSizeAsync`, z aplikovaného pohledu i když `DataProvider` odpoví jinou velikostí, než o kterou tabulka požádala |
| `DefaultSortColumn` | `string?` | `null` | Klíč sloupce (`PropertyName`, jinak `Title`), podle kterého je tabulka seřazená hned po prvním renderu — tedy dřív, než uživatel na cokoli klikne |
| `DefaultSortDirection` | `DataTableSortDirection` | `Ascending` | Směr výchozího řazení; bez `DefaultSortColumn` se ignoruje |
| `PageSizeOptions` | `IReadOnlyList<int>` | `[5,10,25,50,100]` | Možnosti velikosti stránky |
| `PaginationAttributes` | `Dictionary<string, object>?` | `null` | Atributy splatnuté na kořen vestavěné `TmPagination` |
| `PaginationInfoTemplate` | `RenderFragment<DataTablePaginationInfo>?` | `null` | Nahradí vestavěný text „zobrazeno X–Y z Z" vlastním (platí pro placement `Summary`) |
| `PaginationInfoPlacement` | `DataTablePaginationInfoPlacement` | `Summary` | Kde se vypíše rozsah položek: `Summary` (souhrn tabulky vlevo), `Pagination` (uvnitř lišty stránkování), `None` |
| `ShowResultSummary` | `bool?` | `null` | Zda se řádek „zobrazeno X–Y z Z" vykreslí, když ho netiskne pager. `null` = dosavadní chování (počet existuje jen v patičce stránkování, podle `PaginationInfoPlacement`); `true` vykreslí souhrn (`data-testid="pagination-summary"`, respektuje `PaginationInfoTemplate`) i bez pageru — u `ShowPagination="false"`, groupingu, jediné stránky nebo nepaginovaného `ScrollMode` hlásí plný rozsah `1–TotalCount`, protože bez krájecího pageru je to rozsah, který čtenář vidí; `false` potlačí souhrn všude, včetně slotu `Summary` v patičce |
| `ScrollMode` | `DataTableScrollMode` | `Pagination` | `Pagination` / `Virtualized` |
| `ShowGrouping` | `bool` | `false` | Povolit grouping |
| `OnRowClick` | `EventCallback<TItem>` | — | Klik na řádek |
| `OnSelectionChanged` | `EventCallback<IReadOnlyList<TItem>>` | — | Změna výběru |
| `ViewContext` | `string` | **povinný** | Unikátní ID pro ukládání view |
| `Appearance` | `DataTableAppearance` | `Plain` | `Plain` = dnešní plocha, `Card` přidá `tm-data-table-wrapper--card-surface`. Brána povrchu — ostatní volby ji nepřepínají |
| `MobileLayout` | `DataTableMobileLayout` | `None` | `Scroll` (vodorovný posuv, `MobilePinned`) nebo `Cards` (řádky jako karty, `CardRole`). Pod 640px kontejneru karta uvolní inline šířku sloupce (`Width`/`MinWidth`) a seznam karet nemá vnější rámeček; mobilní „Řazení“/„Filtry“ se v širokém kontejneru nezobrazují |
| `KeyboardNavigation` | `DataTableKeyboardNavigation` | `Rows` | `Grid` = jeden roving tabindex, šipky mezi buňkami |
| `ColumnMenuMode` | `ColumnMenuMode` | `None` | `Menu` nahradí pin tlačítko kebabem v záhlaví sloupce |
| `EditActionsMode` | `EditActionsMode` | `Icons` | `Text` nebo `Footer` pro Uložit/Zrušit; mobilní karty vždy `Text` |
| `AllowExportSelected` | `bool` | `false` | S `Selectable` přidá do exportu rozsah Všechny/Vybrané řádky |
| `ShowFilterSummary` | `bool` | `false` | Lokalizovaný počet aktivních filtrů a vymazání |
| `ShowFilterResultPreview` | `bool` | `false` | Počet záznamů odpovídajících filtru, včetně rozepsaného |
| `ShowActiveViewName` | `bool` | `false` | Přepínač pohledů ukáže název aktivního pohledu |
| `AllowSetDefault` | `bool` | `false` | Akce „Nastavit jako výchozí" (vyžaduje `ViewProvider`) |
| `GroupHeaderTemplate` | `RenderFragment<DataGroup<TItem>>?` | `null` | Nahradí vestavěné záhlaví skupiny |
| `RowClass` | `Func<TItem, string?>?` | `null` | CSS třída(y) přidané řádku položky — cesta ke stylování aktuálního / zvýrazněného / stavového řádku (`class` je v `RowAttributes` rezervovaný a zahazuje se). Sloučí se s třídami, které řádek už nese (`tm-row-selected`, třídy editace), nikdy je nenahrazuje; více tříd se odděluje mezerou, `null`/prázdné nic nepřidá. Platí pro běžné, virtualizované, seskupené i právě editované řádky a čte se při každém renderu. Třída je jen vizuální — „aktuální“ řádek doplňte o `aria-current` přes `RowAttributes` |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |
| `TestIdPrefix` | `string?` | `null` | Prefix pro `data-testid` tabulky; **propaguje se i do vestavěné `TmPagination`** |
| `DataTestId` | `string?` | `null` | Přebije `data-testid` kořenového prvku |

Patička stránkování nese `data-testid="pagination-container"` a text s počtem záznamů
`data-testid="pagination-summary"`; ovládací prvky přidává vestavěná `TmPagination`
(`pagination-prev`, `pagination-next`, `pagination-page-{n}`, `pagination-page-size`) — viz
[TmPagination](#tmpagination). Dvě tabulky na jedné stránce rozliš přes `TestIdPrefix`.

**Metody** (přes `@ref`):

| Metoda | Popis |
|--------|-------|
| `ChangePageSizeAsync(int size)` | Změní velikost stránky **na mountované tabulce** a vrátí ji na stránku 1 — bez remountu, takže scroll, fokus, výběr, řazení i rozbalené řádky zůstanou. Imperativní protějšek `PageSize` pro stránku, která má vlastní ovládání velikosti a nechce si držet stav. `size ≤ 0` hodí `ArgumentOutOfRangeException`. V server-side režimu jde nová velikost do nejbližšího dotazu `IDataTableDataProvider` |
| `ResetPageAsync()` | Vrátí tabulku na první stránku a přenačte. **Volej po každém vlastním hledání/filtrování stránky** — tabulka si stránku sama neresetuje, jen ji klampuje dolů na novou poslední, takže bez toho uživatel po hledání zůstane na stránce 3. Záměrně to není automatické při změně `Items`: tabulka, která se periodicky přenačítá, by uživatele trhala zpět na první stránku při každém obnovení |

**Velikost stránky za běhu** (od 2.8.12): dokud existovalo jen `DefaultPageSize`, četlo se jednou při
inicializaci a nic veřejného ho pak nešlo změnit — stránka s vlastním ovládáním velikosti musela tabulku
remountovat přes `@key`, čímž zahodila i scroll, fokus a rozbalené řádky. Použij buď `@bind-PageSize`
(řízeně), nebo `ChangePageSizeAsync` přes `@ref` (imperativně). Když `PageSize` nastavíš, ale
`PageSizeChanged` nepřipojíš, vestavěný výběr velikosti se při nejbližším renderu rodiče **srovná zpět na
`PageSize`** — hodnota hosta je autoritativní a tiché rozejití obou čísel je horší než viditelný návrat.
Velikost, kterou si vynutí `IDataTableDataProvider` ve své odpovědi, tenhle návrat **nespouští** (jinak by
každý render rodiče stál jeden dotaz navíc), jen se ohlásí přes `PageSizeChanged`.

Řadicí hlavička je **dostupná z klávesnice**: je fokusovatelná (`tabindex="0"`) a reaguje na `Enter`
i `Mezerník`, se `Shift` pro multi-sort — stejně jako `Shift`+klik. Neřaditelné hlavičky fokusovatelné
nejsou. Do 2.8.8 šlo řadit jen myší (WCAG 2.1.1).

Rozsah položek vypisuje **právě jedno** místo, které vybírá `PaginationInfoPlacement`: buď souhrn
tabulky (`pagination-summary`, výchozí — jen ten respektuje `PaginationInfoTemplate`), nebo vlastní
popisek lišty stránkování (`pagination-info`), nebo žádné. V DOM tedy vždy existuje jen `data-testid`
zvoleného místa. Do 2.8.8 se renderovala obě naráz a počet záznamů byl v patičce dvakrát vedle sebe.
Když pager neběží vůbec (`ShowPagination="false"`, grouping, jediná stránka, nepaginovaný
`ScrollMode`), nesdělí počet nikdo — od 2.9.0 to řeší `ShowResultSummary="true"`, které vykreslí
tentýž `pagination-summary` řádek samostatně; v DOM je i tak nejvýše jednou. Dvě rohové kombinace:
s `PaginationInfoPlacement="None"` a vykresleným pagerem `ShowResultSummary="true"` nevypíše nic
(větev `else if` bez pageru se nikdy nespustí), a s `placement="Pagination"` `ShowResultSummary="false"`
nepotlačí vlastní `ShowInfo` slot pageru — to je samostatný přepínač řízený jen umístěním.

#### TmDataTableColumn\<TItem\>

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Key` | `string` | **povinný** | Unikátní klíč |
| `Title` | `string` | — | Nadpis sloupce |
| `Field` | `Func<TItem, object?>?` | `null` | Accessor pro řazení/filtrování |
| `CellTemplate` | `RenderFragment<TItem>?` | `null` | Vlastní šablona buňky |
| `Sortable` | `bool` | `false` | Povoleno řazení |
| `Groupable` | `bool` | `false` | Povoleno groupování |
| `Hideable` | `bool` | `false` | Povolit skrytí |
| `Width` | `string?` | `null` | Šířka sloupce |
| `Align` | `ColumnAlign` | `Left` | Zarovnání: `Left`, `Center`, `Right`. Platí pro buňky **i pro hlavičku sloupce** — do 2.8.8 ho přebíjelo základní `text-align: left` tabulky, takže hlavička zůstávala vlevo |

#### Příklady

```razor
@* Základní tabulka *@
<TmDataTable TItem="Employee" Items="_employees" ViewContext="employees-list">
    <TmDataTableColumn TItem="Employee" Key="name" Title="Jméno"
        Field="@(e => e.Name)" Sortable="true" />
    <TmDataTableColumn TItem="Employee" Key="email" Title="Email"
        Field="@(e => e.Email)" Sortable="true" />
    <TmDataTableColumn TItem="Employee" Key="department" Title="Oddělení"
        Field="@(e => e.Department)" Sortable="true" Groupable="true" />
    <TmDataTableColumn TItem="Employee" Key="actions" Title="Akce" Width="100px">
        <CellTemplate Context="emp">
            <TmButton Size="ButtonSize.Xs" Variant="ButtonVariant.Ghost"
                Icon="@IconNames.Edit" OnClick="() => Edit(emp)" />
            <TmButton Size="ButtonSize.Xs" Variant="ButtonVariant.Ghost"
                Icon="@IconNames.Trash" OnClick="() => Delete(emp)" />
        </CellTemplate>
    </TmDataTableColumn>
</TmDataTable>

@* Se selekcí a hromadnými akcemi *@
<TmDataTable TItem="Order" Items="_orders" ViewContext="orders"
    Selectable="true" OnSelectionChanged="HandleSelection">
    <SelectionActions>
        <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Danger"
            OnClick="DeleteSelected">Smazat vybrané</TmButton>
        <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Secondary"
            OnClick="ExportSelected">Export</TmButton>
    </SelectionActions>
    <TmDataTableColumn TItem="Order" Key="id" Title="#" Field="@(o => o.Id)" Sortable="true" />
    <TmDataTableColumn TItem="Order" Key="customer" Title="Zákazník" Field="@(o => o.Customer)" />
    <TmDataTableColumn TItem="Order" Key="total" Title="Celkem" Field="@(o => o.Total)" Align="ColumnAlign.Right">
        <CellTemplate Context="order">
            @order.Total.ToString("N2") Kč
        </CellTemplate>
    </TmDataTableColumn>
</TmDataTable>

@* Virtualizovaná tabulka *@
<TmDataTable TItem="LogEntry" Items="_logs" ViewContext="logs"
    ScrollMode="DataTableScrollMode.Virtualized"
    VirtualScrollHeight="600px"
    ShowPagination="false">
    <TmDataTableColumn TItem="LogEntry" Key="time" Title="Čas" Field="@(l => l.Timestamp)" Sortable="true" />
    <TmDataTableColumn TItem="LogEntry" Key="level" Title="Úroveň" Field="@(l => l.Level)" />
    <TmDataTableColumn TItem="LogEntry" Key="message" Title="Zpráva" Field="@(l => l.Message)" />
</TmDataTable>
```

### TmPagination

Stránkování (samostatná komponenta).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-pagination` | Kořenový kontejner |
| `tm-pagination-info` | Info o záznamu (např. „1–10 z 50") |
| `tm-pagination-controls` | Ovládací prvky |
| `tm-pagination-btn` | Tlačítko stránkování |
| `tm-pagination-prev` | Předchozí stránka |
| `tm-pagination-next` | Následující stránka |
| `tm-pagination-ellipsis` | Tři tečky |
| `tm-page-btn` | Tlačítko čísla stránky |
| `tm-page-btn-active` | Aktivní stránka |
| `tm-pagination-size` | Kontejner velikosti stránky |
| `tm-pagination-size-label` | Label velikosti |
| `tm-pagination-page-size` | Select velikosti stránky |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `CurrentPage` | `int` | `1` | Aktuální stránka |
| `TotalPages` | `int` | `1` | Celkem stránek |
| `TotalCount` | `int` | `0` | Celkem záznamů |
| `PageSize` | `int` | `25` | Velikost stránky |
| `PageSizeOptions` | `int[]` | `[5,10,25,50,100]` | Možnosti velikosti |
| `OnPageChange` | `EventCallback<int>` | — | Změna stránky |
| `OnPageSizeChange` | `EventCallback<int>` | — | Změna velikosti |
| `Disabled` | `bool` | `false` | Zakáže stránkování |
| `ShowInfo` | `bool` | `true` | Vypisovat vlastní text „X–Y z Z". Nastav na `false`, když rozsah už uvádí hostitel vedle lišty (tak to dělá `TmDataTable` se svým souhrnem), ať se počet netiskne dvakrát |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |
| `TestIdPrefix` | `string?` | `null` | Předřadí prefix všem `data-testid` uvnitř komponenty |
| `DataTestId` | `string?` | `null` | Přebije `data-testid` kořenového prvku (částí se netýká) |

#### Testovací úchyty (`data-testid`)

Selektuj na ně, ne na CSS třídy — třídy se mění při refaktoru stylů.

| `data-testid` | Prvek |
|---------------|-------|
| `pagination` | Kořenový kontejner |
| `pagination-info` | Text s rozsahem záznamů (jen když `ShowInfo` je `true`) |
| `pagination-prev` | Předchozí stránka |
| `pagination-next` | Následující stránka |
| `pagination-page-{n}` | Tlačítko konkrétní stránky |
| `pagination-page-size` | Select velikosti stránky |

S `TestIdPrefix="users"` se všechna id jmenují `users-pagination-…`. Aktivní stránka navíc nese
`aria-current="page"`.

#### Příklady

```razor
<TmPagination CurrentPage="_page" TotalPages="_totalPages"
    TotalCount="_total" PageSize="25"
    OnPageChange="p => _page = p"
    OnPageSizeChange="HandlePageSizeChange" />
```

### TmColumnPicker

Výběr viditelných sloupců tabulky.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-column-picker` | Kořenový kontejner |
| `tm-column-picker-toggle` | Tlačítko otevření panelu |
| `tm-column-picker-panel` | Panel se sloupci |
| `tm-column-picker-items` | Seznam sloupců |
| `tm-column-picker-item` | Položka sloupce |
| `tm-column-picker-footer` | Patička panelu |
| `tm-column-picker-reset` | Tlačítko resetu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Columns` | `IReadOnlyList<ColumnVisibilityItem>` | `[]` | Seznam sloupců |
| `OnToggleColumn` | `EventCallback<string>` | — | Přepnout viditelnost |
| `OnReset` | `EventCallback` | — | Obnovit výchozí |
| `Disabled` | `bool` | `false` | Zakáže picker |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmColumnPicker Columns="_columnItems"
    OnToggleColumn="ToggleColumn"
    OnReset="ResetColumns" />
```

### TmViewManager

Správa uložených pohledů (filtry, řazení, sloupce).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-view-manager` | Kořenový kontejner |
| `tm-view-manager-toggle` | Tlačítko otevření panelu |
| `tm-view-manager-panel` | Panel s pohledy |
| `tm-view-section` | Sekce pohledů |
| `tm-view-section-header` | Hlavička sekce |
| `tm-view-list` | Seznam pohledů |
| `tm-view-item` | Položka pohledu |
| `tm-view-item--active` | Aktivní pohled |
| `tm-view-item-name` | Název pohledu |
| `tm-view-item-badge` | Badge pohledu |
| `tm-view-edit-btn` | Tlačítko editace |
| `tm-view-delete-btn` | Tlačítko smazání |
| `tm-view-manager-footer` | Patička panelu |
| `tm-view-modal-overlay` | Overlay modálu |
| `tm-view-modal` | Modální okno |
| `tm-view-modal-header` | Hlavička modálu |
| `tm-view-modal-body` | Tělo modálu |
| `tm-view-modal-footer` | Patička modálu |
| `tm-view-columns-list` | Seznam sloupců v modálu |
| `tm-view-column-item` | Položka sloupce |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Provider` | `IViewProvider` | — | Poskytovatel pohledů |
| `ViewContext` | `string` | — | Unikátní klíč kontextu |
| `OnViewApplied` | `EventCallback<SavedView>` | — | Aplikování pohledu |
| `GetCurrentView` | `Func<ViewDefinition>?` | `null` | Získat aktuální stav |
| `GetCurrentFilters` | `Func<List<ActiveFilter>>?` | `null` | Získat aktuální filtry |
| `OnCreateView` | `EventCallback<ViewDefinition>` | — | Vytvoření pohledu |
| `AvailableColumns` | `IReadOnlyList<ColumnInfo>?` | `null` | Dostupné sloupce |
| `FilterDefinitions` | `IReadOnlyList<FilterDefinition>?` | `null` | Definice filtrů |
| `CanCreateTenantViews` | `bool` | `false` | Sdílené pohledy |
| `CurrentUserId` | `string?` | `null` | Aktuální uživatel |
| `CurrentTenantId` | `string?` | `null` | Aktuální tenant |
| `Disabled` | `bool` | `false` | Zakáže správce pohledů |
| `ShowActiveViewName` | `bool` | `false` | Přepínač ukáže název aktivního pohledu |
| `AllowSetDefault` | `bool` | `false` | Akce „Nastavit jako výchozí"; vyžaduje `OnSetDefault` |
| `OnSetDefault` | `EventCallback<DataTableView>` | — | Uloží výchozí pohled přes `IDataTableViewProvider.SetDefaultViewAsync` |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmViewManager Provider="_viewProvider" ViewContext="orders-table"
    OnViewApplied="ApplyView"
    GetCurrentView="GetCurrentViewState"
    FilterDefinitions="_filterDefs"
    CanCreateTenantViews="true"
    CurrentUserId="@_userId" />
```

### TmFilterBuilder

Vizuální builder filtrů s aktivními filter chipy.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-filter-builder` | Kořenový kontejner |
| `tm-filter-chips` | Kontejner aktivních chipů |
| `tm-filter-clear-all` | Tlačítko „vymazat vše" |
| `tm-filter-builder-add` | Tlačítko přidání filtru |
| `tm-filter-field-picker` | Výběr pole |
| `tm-filter-field-option` | Položka pole |
| `tm-filter-cancel` | Tlačítko zrušení |
| `tm-filter-editor` | Editor filtru |
| `tm-filter-editor-field` | Pole editoru |
| `tm-filter-operator-select` | Select operátoru |
| `tm-filter-select` | Select pole |
| `tm-filter-value-input` | Input hodnoty |
| `tm-filter-apply` | Tlačítko aplikace |
| `tm-filter-result-preview` | Náhled počtu odpovídajících záznamů (`aria-live="polite"`) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `FilterDefinitions` | `IReadOnlyList<FilterDefinition>` | `[]` | Dostupné pole pro filtrování |
| `ActiveFilters` | `IReadOnlyList<ActiveFilter>` | `[]` | Aktuální filtry |
| `OnFiltersChanged` | `EventCallback<IReadOnlyList<ActiveFilter>>` | — | Změna filtrů |
| `ShowClearAll` | `bool` | `true` | Zobrazit "Smazat vše" |
| `Presentation` | `FilterBuilderPresentation` | `Inline` | `Inline` = na místě, `Popover` = panel, `Auto` = popover, pod 640 px bottom sheet |
| `ShowResultPreview` | `bool` | `false` | Zobrazí živý počet záznamů odpovídajících filtrům včetně rozpracovaného filtru v editoru; region se renderuje jen spolu s `ResultCountProvider` |
| `ResultCountProvider` | `Func<IReadOnlyList<ActiveFilter>, CancellationToken, Task<int?>>?` | `null` | Vrátí počet záznamů odpovídajících zadaným filtrům, nebo `null` když je neznámý. Volá se s debounce 300 ms, dokud je `ShowResultPreview` true |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže builder filtrů |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFilterBuilder
    FilterDefinitions="@(new List<FilterDefinition>
    {
        new() { FieldName = "name", FieldLabel = "Jméno", FieldType = FilterFieldType.Text },
        new() { FieldName = "age", FieldLabel = "Věk", FieldType = FilterFieldType.Number },
        new() { FieldName = "created", FieldLabel = "Vytvořeno", FieldType = FilterFieldType.Date },
        new() { FieldName = "status", FieldLabel = "Stav", FieldType = FilterFieldType.Select,
            Options = new List<SelectOption<string>>
            {
                SelectOption<string>.From("active", "Aktivní"),
                SelectOption<string>.From("inactive", "Neaktivní"),
            }},
        new() { FieldName = "isVip", FieldLabel = "VIP", FieldType = FilterFieldType.Boolean },
    })"
    ActiveFilters="_activeFilters"
    OnFiltersChanged="HandleFiltersChanged" />

@code {
    private IReadOnlyList<ActiveFilter> _activeFilters = [];

    private void HandleFiltersChanged(IReadOnlyList<ActiveFilter> filters)
    {
        _activeFilters = filters;
        // Reload data se filtry
    }
}
```

### TmFilterChip

Chip zobrazující aktivní filtr s možností editace a odebrání.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-filter-chip` | Kořenový kontejner |
| `tm-filter-chip-label` | Label chipu |
| `tm-filter-chip-field` | Název pole |
| `tm-filter-chip-value` | Hodnota filtru |
| `tm-filter-chip-remove` | Tlačítko odebrání |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `OnRemove` | `EventCallback<ActiveFilter>` | — | Odebrání filtru |
| `OnEdit` | `EventCallback<ActiveFilter>` | — | Editace filtru |
| `Disabled` | `bool` | `false` | Zakáže chip |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmBulkActionBar

Panel hromadných akcí pro vybrané řádky.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-bulk-action-bar` | Kořenový kontejner |
| `tm-bulk-action-bar__info` | Informační sekce |
| `tm-bulk-action-bar__count` | Počet vybraných |
| `tm-bulk-action-bar__text` | Text „vybráno" |
| `tm-bulk-action-bar__actions` | Kontejner akcí |
| `tm-bulk-action-bar__clear` | Tlačítko zrušení výběru |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `SelectedCount` | `int` | `0` | Počet vybraných |
| `OnClearSelection` | `EventCallback` | — | Zrušit výběr |
| `ChildContent` | `RenderFragment` | — | Akční tlačítka |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže akce |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmBulkActionBar SelectedCount="_selected.Count" OnClearSelection="ClearSelection">
    <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Danger" OnClick="DeleteSelected">
        Smazat (@_selected.Count)
    </TmButton>
    <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Secondary" OnClick="ExportSelected">
        Export
    </TmButton>
</TmBulkActionBar>
```

---

## Spreadsheet

Balíček `Tempo.Blazor.Spreadsheet` — Excel-like grid s canvas rendererem: ribbon s pojmenovanými
skupinami, volitelná dokumentová hlavička, formula bar, mřížka, záložky listů a status bar. Všech 14
dialogů jede na jádrovém `TmModal` (na telefonu sheet / fullscreen panel). Vizuální a DOM kontrakt
(ribbon `data-tm-tab` / `data-tm-group` / `data-command-id`, responzivní chrome podle šířky
KONTEJNERU, hustota, gesta, 320 px dialogy, Notion embed) je v
[docs/spreadsheet.md](docs/spreadsheet.md) a [docs/spreadsheet-dialogs.md](docs/spreadsheet-dialogs.md).

Rozhodnutí redesignu (plán 8959eebe): **G2** telefon = prohlížení + základní editace, **G6** dialogy
na `TmModal`, **SP1** `Density` je jen render, **SP2–SP4** žádné záložky Rozložení/Revize/Vzorce,
hlavička opt-in, ✓/✗ ve formula baru.

### TmSpreadsheet

Excel-like spreadsheet komponenta s editací buněk, formulemi, stylováním, multi-sheet workbooky, freeze
panes, merge cells, auto-fill a XLSX import/export.

#### CSS třídy

Klíčové blokové třídy (BEM, `--tm-*` tokeny; úplný seznam viz `docs/spreadsheet.md`):

| Třída | Popis |
|-------|-------|
| `tm-spreadsheet` | Kořenový kontejner (nese komponentové tokeny `--tm-spreadsheet-*`, `data-layout`) |
| `tm-spreadsheet--workspace` | `Mode=Full`: pracovní plocha `--tm-bg-workspace` + chrome jako karty |
| `tm-spreadsheet--chrome-flat` | `Mode=Embedded` (Notion blok, modal): plochý chrome bez karet |
| `tm-spreadsheet--layout-desktop` / `--layout-tablet` / `--layout-mobile` | Rozlišený režim (šířka KONTEJNERU, `LayoutMode`) |
| `tm-spreadsheet__layout` | Vnitřní wrapper, živý prvek core `TmLayoutObserver` a named inline-size query container (`tm-spreadsheet`) |
| `tm-spreadsheet__header` | Volitelná dokumentová hlavička (`ShowHeader`) |
| `tm-spreadsheet__mobile-header` | Kompaktní hlavička telefonu (titulek + undo/redo + host sloty) |
| `tm-spreadsheet-toolbar` | Ribbon / kompaktní řady (taby: `__tabs`, `__tab`, `__tab--active`; skupiny: `__group`, `__group-label`; příkazy: `__button`, `__button--large`, `__button--small`) |
| `tm-spreadsheet-formula-bar` | Formula bar (`__fx`, `__ref`, `__ref-toggle`, `__ref-list`, `__display`, `__input`, `__confirm`, `__cancel`, `__hint`) |
| `tm-spreadsheet-canvas-grid` | Canvas grid (`__canvas`, `__canvas--headers`, `__canvas--selection`, `__size`, `__touch-handles`, `__editor`, `__cell-proxy`) |
| `tm-spreadsheet-sheet-tabs` | Záložky listů (`__nav`, `__scroll-button`, `__add`; `tm-spreadsheet-sheet-tab`, `--active`, `__label`, `__close`, `__input`) |
| `tm-spreadsheet-statusbar` | Status bar (`__aggregations`, `__agg`, `__agg-label`, `__agg-value`) — na telefonu se nevykresluje |
| `tm-spreadsheet-context-menu` | Kontextové menu buňky (`--sheet` = telefonní `TmDrawer` sheet) |
| `tm-spreadsheet-alert` | `TmSpreadsheetValidationAlert` (`--warning`, `--information`, `__badge`, `__message`, `__actions`) |
| `tm-spreadsheet-popup-backdrop`, `tm-spreadsheet-corner`, `tm-spreadsheet-row-resizer`, `tm-spreadsheet-col-resizer`, `tm-spreadsheet-autofill-handle` | Pomocné plochy canvasu |

Dialog roots (`tm-spreadsheet-sort`, `tm-spreadsheet-custom-filter`, `tm-spreadsheet-dedup`,
`tm-spreadsheet-pastespecial`, `tm-spreadsheet-t2c`, `tm-spreadsheet-hyperlink`,
`tm-spreadsheet-name-manager`, `tm-spreadsheet-fcd`, `tm-spreadsheet-dvd`) jsou zdokumentované v
`docs/spreadsheet-dialogs.md`.

#### Komponentové tokeny

Všechny jsou deklarované na `.tm-spreadsheet` a odvozené z core sémantických tokenů, takže je respektuje light, dark i indigo téma. Canvas je čte přes `buildPalette` (`spreadsheet-canvas.js`); host může kterýkoli přepsat na `.tm-spreadsheet`.

| Token | Význam |
|-------|--------|
| `--tm-spreadsheet-header-bg` / `-header-text` | Výchozí pozadí a písmo hlaviček řádků/sloupců |
| `--tm-spreadsheet-header-active-bg` / `-header-active-text` | Zvýraznění hlavičky aktivního řádku/sloupce (v dark režimu neprůhledné, `theme-spreadsheet-dark.css`) |
| `--tm-spreadsheet-header-font` | Font hlaviček (UI sans, ne mono); s hustotou se škáluje v `drawHeaders` |
| `--tm-spreadsheet-gridline` | Barva mřížky |
| `--tm-spreadsheet-selection-border` / `-selection-fill` / `-selection-fill-alpha` | Rámeček výběru a jeho výplň (barva + síla) |
| `--tm-spreadsheet-ref-0..5` | Barvy odkazů ve režimu bodování formule (kategorická paleta) |
| `--tm-spreadsheet-mobile-min-height` | Podlaha telefonního layoutu (`32rem`); host ji může snížit (Notion modal) |
| `--tm-spreadsheet-grid-min-height` | Podlaha MŘÍŽKY (`9rem`), když je host nižší než fixní chrome — mřížka se nesroluje na 0 |
| `--tm-spreadsheet-find-width`, `--tm-spreadsheet-menu-*` | Šířka Find & Replace panelu a rozměry ribbonových menu (`TmOverlayPanel`) |

#### `data-testid` kontrakt

Komponenta dědí z core `TmComponentBase`:

| Vstup | Efekt |
|-------|-------|
| `DataTestId` | `data-testid` na KOŘENI `.tm-spreadsheet` (host může přepsat i přes `AdditionalAttributes`) |
| `TestIdPrefix` | prefixuje vnitřní id: `tm-spreadsheet-header`, `tm-spreadsheet-header-open`, `tm-spreadsheet-header-download`, `tm-spreadsheet-mobile-header` → `{prefix}-…` |

Bez `DataTestId` kořen `data-testid` nenese (žádná změna stávajícího DOM); dva spreadsheetu na jedné
stránce odlišíš `TestIdPrefix`. Pokryto `TmSpreadsheetTestIdTests`.

#### Klíčové parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Data` | `byte[]?` | `null` | XLSX data pro načtení |
| `InitialWorkbook` | `SpreadsheetWorkbook?` | `null` | Výchozí workbook (alternativa k XLSX) |
| `Height` | `string?` | `"600px"` | Výška kontejneru; v mobilním layoutu `100%` (SP3) s podlahou a `100dvh` stropem |
| `Width` | `string?` | `"100%"` | Šířka kontejneru |
| `RowsCount` | `int` | `200` | Počet řádků |
| `ColumnsCount` | `int` | `50` | Počet sloupců |
| `RowHeight` | `double` | `20` | Výška řádku v px (model; `Density` ji jen renderuje) |
| `ColumnWidth` | `double` | `64` | Šířka sloupce v px |
| `Density` | `SpreadsheetDensity` | `Auto` | Hustota mřížky: `Auto` = `Comfortable` na dotyku (`pointer: coarse`) a `Compact` jinde; `Comfortable` kreslí řádky 1,5×, písmo 1,25× a větší guttery (jen render — `RowHeight` ani XLSX výšky se nemění) |
| `Mode` | `SpreadsheetMode` | `Full` | `Full` = ribbon + formula bar + workspace chrome, `Embedded` = plochý grid jen pro čtení |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Režim chrome; `Auto` měří šířku vlastního kontejneru (`TmLayoutObserver`), forcovaná hodnota pinuje desktop/tablet/mobile |
| `ShowHeader` | `bool` | `false` | Volitelná dokumentová hlavička (titulek, host sloty, Open/Download, toggle mřížky) |
| `Title` | `string?` | `null` | Titulek dokumentové hlavičky |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Levá / pravá host slot; sem patří app-shell chrome z referencí (přepínač dokumentu, Sdílet…) |
| `ShowFileTab` | `bool` | `true` | Kompatibilní záložka `File` v ribbonu; s `ShowHeader` se nevykresluje (file akce vlastní hlavička) |
| `CustomTools` / `OnCustomToolClick` | `List<SpreadsheetCustomTool>?` / `EventCallback<SpreadsheetCustomTool>` | `null` / — | Vlastní příkazy v ribbonu (`Tab`, `Order`, `data-tool-id`); s hlavičkou jdou `Tab="File"` nástroje do `HeaderActions` |
| `Class` | `string?` | `null` | Další CSS třídy na kořeni |
| `OnChange` | `EventCallback<SpreadsheetChangeEventArgs>` | — | Změna hodnoty buňky |
| `OnSelect` | `EventCallback<SpreadsheetSelectEventArgs>` | — | Změna výběru |
| `OnCellEdit` | `EventCallback<SpreadsheetCellEditEventArgs>` | — | Editace buňky |
| `OnOpen` | `EventCallback<SpreadsheetOpenEventArgs>` | — | Otevření souboru (vykreslí built-in Open) |
| `OnDownload` | `EventCallback<SpreadsheetDownloadEventArgs>` | — | Stažení souboru (vykreslí built-in Download) |

#### Programmatic API

| Metoda | Popis |
|--------|-------|
| `SetCellValue(string cellRef, object? value)` | Nastaví hodnotu buňky |
| `GetCellValue(string cellRef)` | Vrátí hodnotu buňky |
| `GetActiveSheet()` | Vrátí aktivní list |
| `ExportToExcelAsync()` | Exportuje workbook jako XLSX |
| `ImportFromExcelAsync(byte[] data)` | Importuje XLSX data |
| `FocusGridAsync()` | Nastaví focus na grid |

#### Příklady

```razor
@* Základní použití *@
<TmSpreadsheet />

@* Dokumentová hlavička + host sloty (file akce vlastní hlavička, záložka File mizí) *@
<TmSpreadsheet ShowHeader="true" Title="Projekt Aurora"
               OnOpen="ImportXlsxAsync" OnDownload="ExportXlsxAsync"
               Density="SpreadsheetDensity.Comfortable">
    <HeaderStart>
        <span class="doc-switcher">Rozpočet ▾</span>
    </HeaderStart>
    <HeaderActions>
        <TmButton Variant="ButtonVariant.Outline" Size="ButtonSize.Sm">Sdílet</TmButton>
    </HeaderActions>
</TmSpreadsheet>

@* Režim pinovaný hostem (zná svoji plochu) *@
<TmSpreadsheet LayoutMode="TmLayoutMode.Tablet" Mode="SpreadsheetMode.Embedded" Height="320px" />

@* S vlastními rozměry a XLSX daty *@
<TmSpreadsheet Data="@excelBytes"
               RowsCount="100"
               ColumnsCount="20"
               Height="700px"
               OnChange="HandleChange" />

@* Programmatické nastavení hodnot *@
@code {
    private TmSpreadsheet _sheet = null!;

    private void Setup()
    {
        var s = _sheet.Workbook.ActiveSheet;
        s.SetCellValue(0, 0, "Product");
        s.SetCellValue(0, 1, "Q1");
        s.SetCellValue(1, 0, "Laptops");
        s.SetCellValue(1, 1, 15000);
        s.SetCellValue(1, 2, "=B2*1.1"); // formule
    }
}
```

### TmSpreadsheetCanvasGrid

Canvas renderer mřížky. Hosté ho použijí sami jen tehdy, když si staví vlastní chrome; `TmSpreadsheet`
ho skládá za ně (a předává mu `SuppressFocusRestore` podle toho, zda vlastní plocha vlastní focus).

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Sheet` | `SpreadsheetSheet?` | `null` | Vykreslovaný list |
| `RootDomId` | `string` | `null` | `id` kořene (cíl návratu focusu) |
| `RowHeight` / `ColumnWidth` | `double` | `20` / `64` | Modelové rozměry v px |
| `Density` | `SpreadsheetDensity` | `Auto` | Render škála (guttery, písmo, hit areas) |
| `Zoom` / `OnZoomChanged` / `OnZoomStep` / `OnZoomResetRequested` | `double` / `EventCallback…` | `1` / — | Zoom a jeho změny |
| `IsReadonly` | `bool` | `false` | Jen prohlížení (Notion blok): žádná editace ani cell menu |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Režim overlayů (cell menu jako sheet na telefonu) |
| `SuppressFocusRestore` | `bool` | `false` | `true` = hostova plocha (vlastní menu / dialog) vlastní focus a grid ho nevrací; explicitní navigace (`NavigateToCellAsync`) má přednost |
| `RenderContextMenu` / `OnContextMenuRequested` | `bool` / `EventCallback<SpreadsheetContextMenuRequest>` | `true` / — | `false` = menu kreslí host (kotva = buňka) |
| `ActiveCellChanged`, `CellValueCommitted`, `CellValuesCommittedBatch`, `OnCellEdit` | `EventCallback…` | — | Aktivní buňka / potvrzení hodnoty / dávka / začátek editace |
| `On*Requested` (`OnCopyRequested`, `OnPasteRequested`, `OnUndoRequested`, `OnRedoRequested`, `OnFillRequested`, `OnHideRowsRequested`, …) | `EventCallback…` | — | Příkazy gridu; `TmSpreadsheet` je mapuje na svoje commandy |
| `ExternalFormulaSessionActive` / `ExternalFormulaOriginCellRef` / `ExternalFormulaEditValue` | `bool` / `string?` / `string?` | — | Bodování formule z formula baru |
| `FilterButtonClicked` / `ValidationDropButtonClicked` | `EventCallback<…>` | — | AutoFilter funnel a dropdown datové validace |

JS API (`window.tmSpreadsheetCanvas`): `getCellCenter(root, row, col)` a `getGridGutters(root)` vracejí
živou geometrii (density guttery); `_internals` exponuje čisté helpery pro `npm run test:spreadsheet`.

### TmSpreadsheetToolbar

Ribbon a kompaktní řady. Řídí se modelem `SpreadsheetToolbarLayout.Rows(layout, showFileCommands)`.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ActiveTab` / `ActiveTabChanged` | `string` / `EventCallback<string>` | `"Home"` | Aktivní záložka (`Home`, `Insert`, `Data`, `View`, `File`); komponenta parametr nikdy nepřiřazuje, klik/klávesa raise `ActiveTabChanged` |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Desktop = taby + skupiny, tablet = 2 kompaktní řady, mobile = 1 řada + akce v "More" |
| `ShowFileTab` | `bool` | `true` | Kompatibilní `File` záložka |
| `CustomTools` / `OnCustomToolClick` | `List<SpreadsheetCustomTool>?` / `EventCallback<SpreadsheetCustomTool>` | `null` | Vlastní nástroje (`data-tool-id`) |

Kontrakt: `data-tm-tab`, `data-tm-group` (frozen množina), `data-command-id`,
`data-toolbar-row` / `data-toolbar-layout`. Umístění skupiny (bar / "More") je layout detail — hosté
nikdy nesahají na pozicní selektory.

### TmSpreadsheetFormulaBar

Formula bar s trvalým `fx`, ✓/✗ v editaci a jmenným boxem s našeptávačem named ranges.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ActiveCellRef` | `string?` | `null` | Reference aktivní buňky v jmenném boxu |
| `DisplayValue` | `string?` | `null` | Zobrazená/editující hodnota |
| `IsEditing` | `bool` | `false` | Editace → `__confirm` / `__cancel` |
| `NamedRanges` | `IReadOnlyList<…>?` | `null` | Našeptávané named ranges (workbook + aktivní list) |
| `OnNavigateToRef` | `EventCallback<string>` | — | Volba v seznamu / odeslání reference (`Sheet2!B2`) |
| `OnEditStarted`, `OnValueCommitted`, `OnEditCancelled`, `OnValueChanged`, `OnTabPressed` | `EventCallback…` | — | Editační protokol (Enter/Escape/Tab, bodování formule) |
| `OnCommitNavigationRequested` / `OnTransferToInlineEditorRequested` | `EventCallback<(int,int)>` / `EventCallback` | — | Enter se posunem výběru / předání editace do inline editoru mřížky |

### TmSpreadsheetSheetTabs

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Sheets` | `List<SpreadsheetSheet>` | — | Listy (povinné) |
| `ActiveIndex` | `int` | `0` | Aktivní index |
| `ShowTabCloseButtons` | `bool` | `true` | Per-tab ×; smazání zůstává v kontextovém menu |
| `IsReadonly` | `bool` | `false` | Notion embed: bez rename/delete/add |
| `IsFormulaPointMode` / `OnSheetSelectedForFormula` | `bool` / `EventCallback<int>` | — | Přepnutí listu v bodování formule |
| `RenderContextMenu` / `OnContextMenuRequested` | `bool` / `EventCallback<SpreadsheetContextMenuRequest>` | `true` / — | `false` = menu kreslí host |
| `OnActiveSheetChanged`, `OnAddSheetRequested`, `OnDeleteSheetRequested`, `OnRenameSheetRequested` | `EventCallback…` | — | Akce záložek |

### TmSpreadsheetStatusBar

Agregace výběru (Součet / Počet / Průměr) a zoom. Na telefonu se nevykresluje — zoom i agregace se
přesouvají do "More" v `TmMobileActionBar` (`TmActionItem.Group == "zoom"` / `"summary"`).

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Aggregation` | `SpreadsheetAggregationResult` | — | Agregace výběru (povinné) |
| `Zoom` / `OnZoomChanged` | `double` / `EventCallback<double>` | `1` | Zoom slider +/− a reset na 100 % |

### TmSpreadsheetInsertImageDialog

Dialog pro vložení obrázku (URL + alt text) na jádrovém `TmModal` (telefon: fullscreen panel).
Nahradil inline markup, který dřív žil přímo v `TmSpreadsheet.razor`.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ImageUrl` | `string` | `""` | URL obrázku (dvoucestně přes `OnApply`) |
| `OnApply` / `OnCancel` | `EventCallback<string>` / `EventCallback` | — | Potvrzení s URL / zrušení |
| `RestoreFocusTargetId` | `string` | `""` | Id prvku, na který se vrací focus (grid) |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Režim prezentace (fullscreen panel na telefonu) |

### TmSpreadsheetValidationAlert

Severity-driven validační alert (`alertdialog`) na jádrovém `TmModal`: focus trap, `aria-describedby`,
Escape a návrat focusu na grid. `Stop` blokuje hodnotu (jediná acknowledge akce, klik na backdrop nic
nedělá), `Warning` / `Information` se ptají, zda hodnotu ponechat. Vlastní `Title` / `Message` z pravidla
má přednost před lokalizovaným defaultem severity.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Severity` | `SpreadsheetValidationErrorStyle` | `Stop` | `Stop` / `Warning` / `Information` |
| `Title` / `Message` | `string?` | `null` | Text alertu; null = lokalizovaný default severity |
| `PrimaryText` / `CancelText` | `string?` | `null` | Lokalizované defaulty podle severity |
| `ShowCancel` | `bool?` | `null` | Null = podle severity (Stop nemá cancel) |
| `RestoreFocus` / `RestoreFocusTargetId` | `bool` / `string?` | `true` / `null` | Návrat focusu (host posílá id gridu) |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Sheet na úzkém režimu |
| `OnPrimary` / `OnCancel` | `EventCallback` | — | Potvrzení / zrušení |

### Ostatní dialogy balíčku

`TmSpreadsheetSortDialog`, `TmSpreadsheetCustomFilterDialog`, `TmSpreadsheetRemoveDuplicatesDialog`,
`TmSpreadsheetSpecialPasteDialog`, `TmSpreadsheetTextToColumnsDialog`, `TmSpreadsheetHyperlinkDialog`,
`TmSpreadsheetNameManagerDialog`, `TmSpreadsheetNamedRangeEditDialog`,
`TmSpreadsheetDataValidationDialog`, `TmSpreadsheetFormatCellsDialog`,
`TmSpreadsheetFindReplaceDialog` (nemodální panel), `TmSpreadsheetFilterDropdown`,
`TmSpreadsheetContextMenu`. Všechny jsou na jádrovém `TmModal` (G6), drží focus a vracejí ho do gridu;
obsah a DOM kontrakt (třídy `__btn--ok`, `__btn--cancel`, test ids) popisuje
[docs/spreadsheet-dialogs.md](docs/spreadsheet-dialogs.md).

---

## Layout

### TmDrawer

Vysouvací panel (drawer).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-drawer__overlay` | Overlay pozadí |
| `tm-drawer` | Kontejner draweru |
| `tm-drawer--left` | Otevření zleva |
| `tm-drawer--right` | Otevření zprava |
| `tm-drawer__panel` | Panel draweru |
| `tm-drawer__header` | Hlavička |
| `tm-drawer__title` | Nadpis |
| `tm-drawer__close` | Tlačítko zavření |
| `tm-drawer__body` | Tělo obsahu |
| `tm-drawer__footer` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `IsOpen` | `bool` | `false` | Otevřeno |
| `Busy` | `bool` | `false` | Zámek overlay (2.19.0): Escape / overlay / swipe / × no-op, `aria-busy="true"` na kořeni po splat `AdditionalAttributes` (last-write, bez varování). Host pořád shodí `IsOpen`; Tempo neoznamuje |
| `IsOpenChanged` | `EventCallback<bool>` | — | Změna stavu |
| `Position` | `DrawerPosition` | `Right` | Pozice: `Right`, `Left` |
| `Width` | `string` | `"400px"` | Šířka |
| `Title` | `string?` | `null` | Nadpis |
| `ShowOverlay` | `bool` | `true` | Zobrazit overlay |
| `CloseOnOverlayClick` | `bool` | `true` | Zavřít klikem na overlay |
| `CloseOnEscape` | `bool` | `true` | Zavřít Escape |
| `ShowCloseButton` | `bool` | `true` | Zobrazit X |
| `HeaderContent` | `RenderFragment?` | `null` | Custom hlavička |
| `ChildContent` | `RenderFragment` | — | Obsah |
| `FooterContent` | `RenderFragment?` | `null` | Patička |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmButton OnClick="() => _showDrawer = true">Otevřít detail</TmButton>

<TmDrawer @bind-IsOpen="_showDrawer" Title="Detail záznamu" Width="500px">
    <ChildContent>
        <TmTextInput @bind-Value="_model.Name" Label="Název" />
        <TmTextArea @bind-Value="_model.Description" Label="Popis" />
    </ChildContent>
    <FooterContent>
        <TmButton Variant="ButtonVariant.Primary" OnClick="Save">Uložit</TmButton>
        <TmButton Variant="ButtonVariant.Ghost" OnClick="() => _showDrawer = false">Zavřít</TmButton>
    </FooterContent>
</TmDrawer>

@* Drawer zleva *@
<TmDrawer @bind-IsOpen="_showNav" Position="DrawerPosition.Left" Title="Navigace"
    Width="300px" ShowOverlay="true">
    <TmSidebar Items="_navItems" />
</TmDrawer>
```

---

### TmDockManager

VS Code–like dockable layout manager. Rozděluje obrazovku do zón (Top, Left, Center, Right, Bottom) a podporuje plovoucí panely.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dock-manager` | Kořenový kontejner |
| `tm-dock-grid` | Hlavní grid layout |
| `tm-dock-middle` | Střední řádek (Left + Center + Right) |
| `tm-dock-area` | Zóna (top, left, center, right, bottom) |
| `tm-dock-pane` | Jednotlivý panel |
| `tm-dock-pane-header` | Hlavička panelu (draggable) |
| `tm-dock-pane-body` | Tělo obsahu |
| `tm-dock-tab-group` | Skupina záložek |
| `tm-dock-tab-strip` | Pruh záložek |
| `tm-dock-tab` | Záložka |
| `tm-dock-tab--active` | Aktivní záložka |
| `tm-dock-tab-content` | Obsah aktivní záložky |
| `tm-dock-drop-overlay` | Overlay při drag & drop |
| `tm-dock-zone` | Zóna pro drop (top, left, center, right, bottom) |
| `tm-dock-floating` | Plovoucí panel |
| `tm-dock-floating-header` | Hlavička plovoucího panelu |
| `tm-dock-floating-body` | Tělo plovoucího panelu |
| `tm-dock-floating-action` | Tlačítko v plovoucím panelu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ChildContent` | `RenderFragment?` | `null` | Deklarativní `TmDockPane` potomci |
| `Items` | `List<DockPane>?` | `null` | Data-bound panely (místo `ChildContent`) |
| `PaneTemplate` | `RenderFragment<DockPane>?` | `null` | Template pro data-bound panely |
| `OnPaneClose` | `EventCallback<DockPane>` | — | Zavření panelu |
| `OnPaneFloat` | `EventCallback<DockPane>` | — | Panel přešel do plovoucího módu |
| `OnPaneDock` | `EventCallback<DockPane>` | — | Panel byl ukotven zpět |
| `OnLayoutChanged` | `EventCallback<DockLayout>` | — | Jakákoliv změna layoutu |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### TmDockPane parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Id` | `string` | auto | Unikátní identifikátor |
| `Title` | `string` | `""` | Nadpis |
| `Icon` | `string?` | `null` | Ikona |
| `Position` | `DockPosition` | `Center` | Zóna: `Top`, `Left`, `Center`, `Right`, `Bottom`, `Floating` |
| `Width` | `double?` | `null` | Šířka v px |
| `Height` | `double?` | `null` | Výška v px |
| `CanFloat` | `bool` | `true` | Lze plovat |
| `CanClose` | `bool` | `true` | Lze zavřít |
| `IsActive` | `bool` | `false` | Aktivní záložka |
| `IsVisible` | `bool` | `true` | Viditelný |
| `Order` | `int` | `0` | Pořadí |
| `FloatX` | `double` | `100` | X pozice plovoucího panelu |
| `FloatY` | `double` | `100` | Y pozice plovoucího panelu |
| `ChildContent` | `RenderFragment?` | `null` | Obsah |

#### Příklady použití

```razor
<!-- Základní docking -->
<TmDockManager>
    <TmDockPane Id="explorer" Title="Explorer" Icon="folder"
                Position="DockPosition.Left" Width="200">
        <p>Explorer content</p>
    </TmDockPane>
    <TmDockPane Id="editor" Title="Editor" Icon="file-edit"
                Position="DockPosition.Center" IsActive="true">
        <p>Editor content</p>
    </TmDockPane>
    <TmDockPane Id="properties" Title="Properties" Icon="settings"
                Position="DockPosition.Right" Width="220">
        <p>Properties content</p>
    </TmDockPane>
</TmDockManager>

<!-- Data-bound panely -->
<TmDockManager Items="_panes" PaneTemplate="PaneTemplate" />

@code {
    private List<DockPane> _panes = new()
    {
        new() { Id = "p1", Title = "Pane 1", Position = DockPosition.Center },
        new() { Id = "p2", Title = "Pane 2", Position = DockPosition.Center }
    };

    private RenderFragment<DockPane> PaneTemplate => pane =>
    @<div>@pane.Title content</div>;
}
```

---

### TmSidebar

Boční navigace s vnořenými položkami a sbalením.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-sidebar` | Kořenový kontejner |
| `tm-sidebar-collapsed` | Sbalený stav |
| `tm-sidebar-expanded` | Rozbalený stav |
| `tm-sidebar-header` | Hlavička |
| `tm-sidebar-toggle` | Tlačítko sbalení/rozbalení |
| `tm-sidebar-nav` | Navigace |
| `tm-sidebar-nav-list` | Seznam položek |
| `tm-sidebar-nav-item` | Položka navigace |
| `tm-sidebar-nav-item-active` | Aktivní položka (wash `--tm-sidebar-item-active-bg` / `--tm-sidebar-item-active-color`) |
| `tm-sidebar-nav-link` | Odkaz položky |
| `tm-sidebar-nav-label` | Label položky |
| `tm-sidebar-badge` | Badge |
| `tm-sidebar-nav-children` | Vnořené položky |
| `tm-sidebar-nav-link-child` | Odkaz vnořené položky |
| `tm-sidebar-footer` | Patička |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IReadOnlyList<ISidebarNavItem>` | `[]` | Navigační položky |
| `Collapsed` | `bool` | `false` | Sbalený režim |
| `OnToggle` | `EventCallback<bool>` | — | Přepnutí sbalení |
| `Header` | `RenderFragment?` | `null` | Hlavička |
| `Footer` | `RenderFragment?` | `null` | Patička |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmSidebar Items="@(new List<SidebarNavItem>
{
    new() { Id = "dashboard", Label = "Dashboard", Icon = IconNames.Home, Href = "/" },
    new() { Id = "users", Label = "Uživatelé", Icon = IconNames.Users, Href = "/users", BadgeCount = 5 },
    new() { Id = "settings", Label = "Nastavení", Icon = IconNames.Settings, Children = new List<SidebarNavItem>
    {
        new() { Id = "general", Label = "Obecné", Href = "/settings/general" },
        new() { Id = "security", Label = "Zabezpečení", Href = "/settings/security" },
    }},
})"
Collapsed="_sidebarCollapsed"
OnToggle="v => _sidebarCollapsed = v">
    <Header>
        <h3>Moje Aplikace</h3>
    </Header>
    <Footer>
        <TmAvatar Name="@_userName" Size="AvatarSize.Sm" />
    </Footer>
</TmSidebar>
```

### TmTopBar

Horní lišta aplikace.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-topbar` | Kořenový kontejner |
| `tm-topbar-brand` | Oblast brandu/loga |
| `tm-topbar-brand-title` | Název aplikace |
| `tm-topbar-center` | Střední sekce |
| `tm-topbar-actions` | Akce vpravo |
| `tm-topbar-search-trigger` | Trigger hledání |
| `tm-topbar-search-hint` | Nápověda hledání |
| `tm-topbar-user` | Uživatelská sekce |
| `tm-topbar-user-button` | Tlačítko uživatele |
| `tm-topbar-user-name` | Jméno uživatele |
| `tm-topbar-user-menu` | Menu uživatele |
| `tm-topbar-user-menu-item` | Položka menu |
| `tm-topbar-user-menu-logout` | Odhlášení |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `BrandTitle` | `string?` | `null` | Název aplikace |
| `BrandContent` | `RenderFragment?` | `null` | Custom branding |
| `CenterContent` | `RenderFragment?` | `null` | Střední obsah |
| `ActionsContent` | `RenderFragment?` | `null` | Pravá strana (akce) |
| `User` | `IUserInfo?` | `null` | Info o uživateli |
| `OnCommandPalette` | `EventCallback` | — | Otevřít command palette |
| `OnLogout` | `EventCallback` | — | Odhlášení |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTopBar BrandTitle="Moje Aplikace" User="_currentUser"
    OnCommandPalette="OpenCommandPalette" OnLogout="Logout">
    <CenterContent>
        <TmSearchInput @bind-Value="_globalSearch" Placeholder="Hledat..." />
    </CenterContent>
    <ActionsContent>
        <TmNotificationBell Notifications="_notifications" />
    </ActionsContent>
</TmTopBar>
```

### TmBreadcrumbs

Drobečková navigace.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-breadcrumbs` | Kořenový kontejner |
| `tm-breadcrumb-list` | Seznam drobečků |
| `tm-breadcrumb-item` | Položka drobečku |
| `tm-breadcrumb-current` | Aktuální stránka |
| `tm-breadcrumb-link` | Odkaz drobečku |
| `tm-breadcrumb-text` | Text drobečku |
| `tm-breadcrumb-separator` | Oddělovač |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IReadOnlyList<BreadcrumbItem>` | `[]` | Položky |
| `Separator` | `string` | `"/"` | Oddělovač |
| `OnItemClick` | `EventCallback<BreadcrumbItem>` | — | Klik na položku |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmBreadcrumbs Items="@(new[]
{
    new BreadcrumbItem { Label = "Domů", Href = "/", Icon = IconNames.Home },
    new BreadcrumbItem { Label = "Uživatelé", Href = "/users" },
    new BreadcrumbItem { Label = "Jan Novák" },
})" />
```

### TmCommandPalette

Command palette (Ctrl+K) pro rychlý přístup k akcím.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-command-palette-overlay` | Overlay pozadí |
| `tm-command-palette` | Kontejner palette |
| `tm-command-palette-header` | Hlavička s inputem |
| `tm-command-palette-input` | Input hledání |
| `tm-command-palette-close` | Tlačítko zavření |
| `tm-command-palette-list` | Seznam příkazů |
| `tm-command-palette-item` | Položka příkazu |
| `tm-command-palette-title` | Nadpis položky |
| `tm-command-palette-description` | Popis položky |
| `tm-command-palette-shortcut` | Klávesová zkratka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `IsOpen` | `bool` | `false` | Otevřeno |
| `IsOpenChanged` | `EventCallback<bool>` | — | Změna stavu |
| `Actions` | `IEnumerable<ICommandPaletteAction>` | `[]` | Dostupné akce |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmCommandPalette @bind-IsOpen="_showPalette" Actions="_actions" />

@code {
    // Otevřít Ctrl+K
    private void OpenPalette() => _showPalette = true;
}
```

### TmSection

Sekce stránky s nadpisem, ikonou a možností sbalení.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-section` | Kořenový kontejner |
| `tm-section--collapsible` | Sbalitelná sekce |
| `tm-section--collapsed` | Sbalený stav |
| `tm-section-header` | Hlavička |
| `tm-section-header-icon` | Ikona v hlavičce |
| `tm-section-title` | Nadpis |
| `tm-section-actions` | Akce v hlavičce |
| `tm-section-chevron` | Šipka sbalení/rozbalení |
| `tm-section-content` | Obsah sekce |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis |
| `Icon` | `string?` | `null` | Ikona |
| `ChildContent` | `RenderFragment` | — | Obsah |
| `HeaderActions` | `RenderFragment?` | `null` | Akce v hlavičce |
| `Collapsible` | `bool` | `false` | Lze sbalit |
| `Collapsed` | `bool` | `false` | Sbaleno |
| `CollapsedChanged` | `EventCallback<bool>` | — | Změna sbalení |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmSection Title="Přehled" Icon="@IconNames.BarChart">
    <HeaderActions>
        <TmButton Size="ButtonSize.Sm" Variant="ButtonVariant.Ghost" Icon="@IconNames.RefreshCw"
            OnClick="Refresh">Obnovit</TmButton>
    </HeaderActions>
    <ChildContent>
        <TmStatCard Title="Tržby" Value="1.2M Kč" />
    </ChildContent>
</TmSection>

<TmSection Title="Detaily" Collapsible="true" @bind-Collapsed="_detailsCollapsed">
    <p>Skrytý obsah...</p>
</TmSection>
```

### TmKeyboardShortcutsHelp

Dialog s přehledem klávesových zkratek.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-keyboard-shortcuts-overlay` | Overlay pozadí |
| `tm-keyboard-shortcuts-modal` | Modální okno |
| `tm-keyboard-shortcuts-header` | Hlavička |
| `tm-keyboard-shortcuts-title` | Nadpis |
| `tm-keyboard-shortcuts-close` | Tlačítko zavření |
| `tm-keyboard-shortcuts-content` | Obsah |
| `tm-keyboard-shortcuts-category` | Kategorie zkratek |
| `tm-keyboard-shortcuts-category-title` | Nadpis kategorie |
| `tm-keyboard-shortcuts-list` | Seznam zkratek |
| `tm-keyboard-shortcuts-item` | Položka zkratky |
| `tm-keyboard-shortcuts-key` | Klávesa |
| `tm-keyboard-shortcuts-description` | Popis zkratky |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Categories` | `IEnumerable<TmShortcutCategory>` | `[]` | Kategorie zkratek |
| `IsVisible` | `bool` | `false` | Viditelnost |
| `OnClose` | `EventCallback` | — | Zavření |
| `Title` | `string` | `"Klávesové zkratky"` | Nadpis |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmKeyboardShortcutsHelp IsVisible="_showShortcuts" OnClose="() => _showShortcuts = false"
    Categories="@(new[]
    {
        new TmShortcutCategory("Navigace", new[]
        {
            new TmKeyboardShortcut("Ctrl+K", "Command palette"),
            new TmKeyboardShortcut("Ctrl+/", "Klávesové zkratky"),
        }),
        new TmShortcutCategory("Editace", new[]
        {
            new TmKeyboardShortcut("Ctrl+S", "Uložit"),
            new TmKeyboardShortcut("Ctrl+Z", "Zpět"),
        }),
    })" />
```

---

## Soubory a přílohy

### TmFileDropZone

Drag & drop zóna pro nahrávání souborů.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-file-drop-zone` | Kořenový kontejner |
| `tm-file-drop-zone--disabled` | Zakázaný stav |
| `tm-file-drop-zone__area` | Oblast pro přetažení |
| `tm-file-drop-zone__area--drag-over` | Stav přetahování |
| `tm-file-drop-zone__content` | Obsah zóny |
| `tm-file-drop-zone__icon` | Ikona |
| `tm-file-drop-zone__hint` | Nápověda |
| `tm-file-drop-zone__or` | Text „nebo" |
| `tm-file-drop-zone__browse` | Tlačítko procházení |
| `tm-file-drop-zone__input` | Skrytý file input |
| `tm-file-drop-zone__file-list` | Seznam nahraných souborů |
| `tm-file-drop-zone__file-item` | Položka souboru |
| `tm-file-drop-zone__file-info` | Info o souboru |
| `tm-file-drop-zone__file-icon` | Ikona souboru |
| `tm-file-drop-zone__file-details` | Detaily souboru |
| `tm-file-drop-zone__file-name` | Název souboru |
| `tm-file-drop-zone__file-size` | Velikost souboru |
| `tm-file-drop-zone__file-remove` | Tlačítko odebrání |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `OnFilesSelected` | `EventCallback<IReadOnlyList<IBrowserFile>>` | — | Vybrané soubory |
| `Multiple` | `bool` | `true` | Povolit více souborů |
| `Accept` | `string?` | `null` | Povolené typy (MIME) |
| `Disabled` | `bool` | `false` | Zakázáno |
| `ChildContent` | `RenderFragment?` | `null` | Obsah zóny |
| `MaxFileCount` | `int` | `10` | Max. počet souborů |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFileDropZone OnFilesSelected="HandleFiles" Accept="image/*" Multiple="true" MaxFileCount="5">
    <p>Přetáhněte soubory sem nebo klikněte pro výběr</p>
</TmFileDropZone>

<TmFileDropZone OnFilesSelected="HandleCsv" Accept=".csv,.xlsx" Multiple="false">
    <TmIcon Name="@IconNames.Upload" Size="IconSize.Lg" />
    <p>Nahrajte CSV nebo Excel soubor</p>
</TmFileDropZone>
```

### TmAttachmentManager

Správa příloh entity (nahrávání, seznam, mazání).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-attachment-manager` | Kořenový kontejner |
| `tm-attachment-list` | Seznam příloh |
| `tm-attachment-item` | Položka přílohy |
| `tm-attachment-icon` | Ikona přílohy |
| `tm-attachment-info` | Info o příloze |
| `tm-attachment-name` | Název přílohy |
| `tm-attachment-meta` | Metadata (velikost, datum) |
| `tm-attachment-actions` | Akce |
| `tm-attachment-download` | Tlačítko stažení |
| `tm-attachment-delete` | Tlačítko smazání |
| `tm-attachment-upload-progress` | Progress nahrávání |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Provider` | `IFileAttachmentProvider` | — | Poskytovatel příloh |
| `EntityId` | `string` | — | ID entity |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Class` | `string?` | `null` | Další CSS třídy |
| `OnDeleted` | `EventCallback<string>` | — | Smazání přílohy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmAttachmentManager Provider="_attachmentProvider" EntityId="@_orderId"
    OnDeleted="HandleAttachmentDeleted" />
```

### TmPdfViewer

PDF prohlížeč postavený na PDF.js v5 (balíček `Tempo.Blazor.PdfViewer`). Podporuje navigaci stránkami, zoom presety a fit režimy, rotaci, miniatury, full-text vyhledávání, textovou vrstvu, responzivní layout (desktop/tablet/mobil z vlastního kontejneru) a plnohodnotný kontinuální scroll. Kompletní smlouva: [docs/pdf-viewer.md](docs/pdf-viewer.md).

#### Rozložení (layout modes)

| Režim | Chování |
|-------|---------|
| Desktop (≥1024) | Ukotvený chrome: toolbar, volitelná hlavička, miniatury, panel komentářů |
| Tablet (640–1023) | Miniatury sbalené („Stránky“ je znovu otevře), popisky pod ikonami, komentáře jako `TmSidePanel` (zavřený) |
| Mobil (<640) | Komprimo­vaný toolbar + „Více“ menu, `TmMobileActionBar` (Stránky \| Hledat \| Komentáře), sheet-y, `ZoomMode=Auto` → fit-width |

`LayoutMode` (default `Auto`) nebo forcing `TmLayoutContext` předka režim pinne.

#### Skupiny toolbaru (`data-tm-group`)

`navigation` · `zoom` · `rotate` (oba směry, F11) · `view` · `panels` · `search` · `comments` · `export` — anotátor navíc vkládá vlastní skupinu `history` (undo/redo, F15) před pilulky nástrojů. Hosté se klíčí na `data-tm-group`, ne na poziční selektory. Složitější skladba přes sloty `ToolbarStart` / `ToolbarEnd`.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Url` | `string?` | `null` | URL PDF dokumentu |
| `Page` / `PageChanged` | `int` / `EventCallback<int>` | `1` | Aktuální stránka (two-way; v Continuous sleduje scroll) |
| `Scale` / `ScaleChanged` | `double` / `EventCallback<double>` | `1.0` | Zoom (two-way) |
| `ViewMode` / `ViewModeChanged` | `PdfViewMode` / `EventCallback<PdfViewMode>` | `SinglePage` | Režim zobrazení (two-way) |
| `ZoomMode` / `ZoomModeChanged` | `PdfZoomMode` / `EventCallback<PdfZoomMode>` | `Auto` | `Auto` (fit-width na mobilu), `Custom`, `FitWidth`, `FitPage`; tlačítka/presety/pinch přepnou na `Custom` |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Responzivní layout (pin režimu) |
| `ToolbarLabels` | `ToolbarLabels` | `Icons` | `Icons`, `Auto`, `IconsWithText` |
| `ShowToolbar` | `bool` | `true` | Zobrazit toolbar |
| `ShowThumbnails` | `bool` | `false` | Zobrazit sidebar s miniaturami |
| `ShowSearch` | `bool` | `false` | Zobrazit vyhledávání |
| `ShowTextLayer` | `bool` | `false` | Zobrazit textovou vrstvu |
| `ShowViewModeToggle` | `bool` | `false` | Zobrazit přepínač režimu |
| `ShowMobileActionBar` | `bool` | `true` | Mobilní akční lišta (Stránky \| Hledat \| Komentáře) |
| `AllowRotation` | `bool` | `false` | Povolit rotaci (oba směry; `RotateCounterClockwiseAsync()` přibyl ve F11) |
| `AllowDownload` | `bool` | `true` | Stahování (primární akce) |
| `ShowOpenLink` | `bool` | `true` | Odkaz „Otevřít v nové kartě“ |
| `SearchPresentation` | `PdfSearchPresentation` | `Floating` | Prezentace hledání na desktopu/tabletu: `Floating` (karta ukotvená nad tělem, Escape vrací fokus) nebo `Inline` (proudová lišta); mobil vždy in-flow lišta (F11) |
| `ShowFileSize` | `bool` | `true` | Připojit formátovanou velikost souboru k titulku hlavičky (s `ShowHeader`) (F11) |
| `FileSize` | `long?` | `null` | Velikost souboru od hostitele; přebíjí PDF.js report (`getDownloadInfo`) (F11) |
| `ShowHeader` | `bool` | `false` | Hlavička dokumentu nad toolbarem (přesune tam Otevřít/Stáhnout) |
| `Title` / `Subtitle` | `string?` | `null` | Text hlavičky; titulek defaultně „Stránky: N“ |
| `ThumbnailsCollapsed` / `…Changed` | `bool` / `EventCallback<bool>` | `false` | Sbalené miniatury (two-way) |
| `Height` | `string?` | `"600px"` | Výška prohlížeče |
| `Class` | `string?` | `null` | Další CSS třídy |
| `EnableAnnotations` | `bool` | `false` | Anotační vrstva a panel komentářů (markery per stránka v obou režimech; FZE-13) |
| `AnnotationProvider` | `IPdfAnnotationProvider?` | `null` | Perzistence anotací (default in-memory) |
| `DocumentId` | `string?` | `null` | ID dokumentu pro providera (fallback `Url`) |
| `CurrentUser` | `DocumentCommentUser?` | `null` | Autor anotací |
| `ShowResolvedAnnotations` | `bool` | `false` | Zobrazit vyřešená vlákna |
| `Annotations` / `AnnotationsChanged` | `IReadOnlyList<DocumentCommentThread>?` | `null` | Seed vlákna bez providera |
| `OnTextSelected` | `EventCallback<PdfTextSelection>` | — | Výběr textu (s `EnableTextSelectionEvents`) |
| `EnableTextSelectionEvents` | `bool` | `false` | Události výběru bez anotační vrstvy |
| `OverlayContent` | `RenderFragment?` | `null` | Overlay zarovnaný s canvasem (jen SinglePage) |
| `PageOverlayContent` | `RenderFragment<PdfPageOverlayContext>?` | `null` | Templated overlay per stránku (kontext: `PageNumber`, `IsCurrentPage`, `Width`, `Height`, `Rotation`); každá připojená stránka v Continuous, aktuální v SinglePage (FZE-13) |
| `OnDocumentLoaded` | `EventCallback<int>` | — | Počet stránek po načtení |
| `ToolbarStart` / `ToolbarEnd` | `RenderFragment?` | `null` | Sloty pro hostské skupiny v toolbaru |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Sloty hlavičky |
| `SelectionCtaContent` | `RenderFragment?` | `null` | Obsah sticky CTA řádku výběru (mimo scroll plochu) |

#### Příklady

```razor
<!-- Základní použití -->
<TmPdfViewer Url="https://example.com/doc.pdf" />

<!-- Responzivní prohlížeč s hlavičkou a fit režimy -->
<TmPdfViewer Url="@pdfUrl"
             ToolbarLabels="ToolbarLabels.Auto"
             ShowThumbnails="true"
             ShowSearch="true"
             ShowTextLayer="true"
             ShowViewModeToggle="true"
             AllowRotation="true"
             ShowHeader="true"
             Title="Smlouva"
             Height="600px" />

<!-- Fit šířce na všech šířkách (opt-out z defaultu Auto) -->
<TmPdfViewer Url="@pdfUrl" ZoomMode="PdfZoomMode.FitWidth" />

<!-- Kontinuální scroll -->
<TmPdfViewer Url="@pdfUrl" ShowViewModeToggle="true" ViewMode="PdfViewMode.Continuous" />
```

### TmPdfAnnotator

Anotátor postavený na `TmPdfViewer` + `TmEditorShell`. Jeden toolbar: pilulky nástrojů (Browse / Highlight / Comment / Stamp / Draw) se barva a přepínač panelu slučují do toolbaru vloženého prohlížeče přes `ToolbarStart`/`ToolbarEnd`; skupina exportu žije v hlavičce. Pass-through parametry prohází do prohlížeče — od F14 včetně `ViewMode`/`ViewModeChanged` a `ShowViewModeToggle` (v Continuous se vrstva i interakce renderují per stránku přes sloty `PageOverlayContent`; `TmRedactionLayer` si viewer pinuje na SinglePage explicitně sám). Runtime výběr barvy (FZE-12): `AllowColorPicker` mění barevný štítek ve spouštěč `TmColorPalette` popoveru (na mobilu bottom sheet), `ColorPalette` přepíná nabízené barvy a `ColorNames` pojmenovávají vzorníky; zobrazovaná barva je vybraná barva nebo per-author/role fallback (klik na už zaškrtnutý fallback nic nevyvolá, reset je na barvu autora disabled). `AnnotationColor` je two-way: výběr vyvolá barvu, reset vyvolá `null`. Undo/redo (FZE-15): `AllowUndo` (default `true`) vede command stack (`PdfAnnotationHistory`), pair se kreslí jako vlastní skupina `data-tm-group="history"` před pilulky na každé ploše, zkratky `Ctrl+Z` / `Ctrl+Shift+Z`|`Ctrl+Y` běží na jednom JS keydown listeneru, `UndoAsync()`/`RedoAsync()` + `CanUndo`/`CanRedo` jsou veřejné, `OnHistoryChanged` ohlašuje každý přechod a skrytá live region ohlašuje výsledek („Undo: {akce}“) i konflikt. Na mobilu G2: prohlížení + lehké úpravy (pouze Browse a Přidat komentář, panel jako bottom sheet). Detail: [docs/pdf-viewer.md](docs/pdf-viewer.md).

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Url` | `string?` | `null` | URL PDF dokumentu |
| `DocumentId` | `string?` | `null` | ID dokumentu pro providera (fallback `Url`) |
| `Height` | `string?` | `"600px"` | Výška anotátoru (viewer se vejde dovnitř) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AnnotationProvider` | `IPdfAnnotationProvider?` | `null` | Perzistence anotací (default in-memory) |
| `CurrentUser` | `DocumentCommentUser?` | `null` | Autor anotací |
| `Users` | `IReadOnlyList<DocumentCommentUser>?` | `null` | Uživatelé pro role-based barvy |
| `AuthorColors` / `RoleColors` | `IReadOnlyDictionary<string, string>?` | `null` | Barvy anotací podle autora / role |
| `AnnotationColor` / `AnnotationColorChanged` | `string?` / `EventCallback<string?>` | `null` | Explicitní barva nových anotací (two-way: výběr vyvolá barvu, reset `null`) |
| `AllowColorPicker` | `bool` | `true` | Runtime výběr barvy (FZE-12); `false` ponechá statický štítek |
| `ColorPalette` | `IReadOnlyList<string>?` | `null` | Barvy výběru (default paleta helperu) |
| `ColorNames` | `IReadOnlyDictionary<string, string>?` | `null` | Názvy barev pro vzorníky (default lokalizované) |
| `Mode` / `ModeChanged` | `PdfAnnotatorMode` / `EventCallback<PdfAnnotatorMode>` | `Browse` | Aktivní nástroj (two-way) |
| `StampOptions` | `IReadOnlyList<string>?` | `null` | Texty razítek (default lokalizované) |
| `ShowResolved` / `ShowResolvedChanged` | `bool` / `EventCallback<bool>` | `false` | Filtr vyřešených (two-way) |
| `ShowPanel` / `ShowPanelChanged` | `bool` / `EventCallback<bool>` | `true` | Panel vláken (two-way; ✕ funguje i bez bindingu) |
| `ShowViewerToolbar` | `bool` | `true` | Kompatibilita: `false` skryje chrome vieweru a vykreslí kompaktní řadu nástrojů |
| `ShowOpenLink` | `bool` | `true` | Odkaz „Otevřít“ |
| `ShowThumbnails` | `bool` | `false` | Pass-through: miniatury |
| `ShowSearch` | `bool` | `false` | Pass-through: hledání |
| `SearchPresentation` | `PdfSearchPresentation` | `Floating` | Pass-through: prezentace hledání (F11) |
| `AllowRotation` | `bool` | `false` | Pass-through: rotace |
| `ThumbnailsCollapsed` / `…Changed` | `bool` / `EventCallback<bool>` | `false` | Pass-through: sbalené miniatury (two-way) |
| `ZoomMode` / `ZoomModeChanged` | `PdfZoomMode` | `Auto` | Pass-through: zoom režim (two-way) |
| `ViewMode` / `ViewModeChanged` | `PdfViewMode` / `EventCallback<PdfViewMode>` | `SinglePage` | Pass-through: režim zobrazení (two-way; F14 zrušil pin na SinglePage) |
| `ShowViewModeToggle` | `bool` | `false` | Pass-through: přepínač režimu v merged toolbaru (F14) |
| `AllowUndo` | `bool` | `true` | Undo/redo anotací nad command stackem; `false` skryje skupinu history i zkratky a mutace obchází stack (F15) |
| `OnHistoryChanged` | `EventCallback` | — | Ohlášeno po každém přechodu stacku (exekuce/undo/redo/přeskočení/vyprázdnění) (F15) |
| `ShowHeader` | `bool` | `false` | Hlavička s exportní skupinou |
| `Title` / `Subtitle` | `string?` | `null` | Text hlavičky |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Sloty hlavičky |
| `AllowExport` | `bool` | `true` | Export a tisk |
| `ExportFileName` | `string?` | `null` | Název exportovaného PDF (default „*-annotated“) |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Responzivní layout (mobil = G2) |
| `ToolbarLabels` | `ToolbarLabels` | `Icons` | Popisky nástrojů (na tabletu pod ikonami) |

#### Příklady

```razor
<!-- Základní anotátor s hlavičkou a exportem -->
<TmPdfAnnotator Url="@pdfUrl"
                ShowHeader="true"
                Title="Smlouva k anotaci"
                AllowExport="true"
                AnnotationProvider="@provider" />

<!-- Vynucený desktop layout na telefonu (plná sada nástrojů) -->
<TmPdfAnnotator Url="@pdfUrl" LayoutMode="TmLayoutMode.Desktop" />
```

---

## Galerie

### TmImageGallery

Galerie obrázků s lightboxem.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-image-gallery` | Kořenový kontejner |
| `tm-gallery-grid` | Mřížka obrázků |
| `tm-gallery-item` | Položka obrázku |
| `tm-gallery-item-img` | Obrázek |
| `tm-gallery-item-title` | Popisek obrázku |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Images` | `IReadOnlyList<GalleryImage>?` | `null` | Statické obrázky |
| `DataProvider` | `IGalleryDataProvider?` | `null` | Server-side provider |
| `IsLoading` | `bool` | `false` | Načítání |
| `EmptyTitle` | `string?` | `null` | Text prázdného stavu |
| `OnImageClick` | `EventCallback<GalleryImage>` | — | Klik na obrázek |
| `UrlResolver` | `Func<string, string>?` | `null` | Resolver URL |
| `CanDelete` | `bool` | `false` | Povolit mazání |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmImageGallery Images="_images" CanDelete="true"
    OnImageClick="OpenImage" />
```

### TmLightbox

Lightbox pro zobrazení obrázku s navigací.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-lightbox` | Kořenový kontejner |
| `tm-lightbox-backdrop` | Pozadí |
| `tm-lightbox-content` | Obsah |
| `tm-lightbox-close` | Tlačítko zavření |
| `tm-lightbox-prev` | Předchozí obrázek |
| `tm-lightbox-image-wrap` | Obal obrázku |
| `tm-lightbox-loading` | Stav načítání |
| `tm-lightbox-img` | Obrázek |
| `tm-lightbox-next` | Následující obrázek |
| `tm-lightbox-footer` | Patička |
| `tm-lightbox-counter` | Počítadlo |
| `tm-lightbox-delete` | Tlačítko smazání |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `IsOpen` | `bool` | `false` | Otevřeno |
| `ImageUrl` | `string` | — | URL obrázku |
| `ImageAlt` | `string?` | `null` | Alt text |
| `IsFirst` | `bool` | `false` | První obrázek |
| `IsLast` | `bool` | `false` | Poslední obrázek |
| `CurrentIndex` | `int` | `0` | Aktuální index |
| `TotalCount` | `int` | `0` | Celkový počet |
| `CanDelete` | `bool` | `false` | Povolit smazání |
| `OnClose` | `EventCallback` | — | Zavření |
| `OnPrev` | `EventCallback` | — | Předchozí |
| `OnNext` | `EventCallback` | — | Další |
| `OnDelete` | `EventCallback` | — | Smazat |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmLightbox IsOpen="_lightboxOpen" ImageUrl="@_currentImageUrl"
    CurrentIndex="_index" TotalCount="_images.Count"
    IsFirst="@(_index == 0)" IsLast="@(_index == _images.Count - 1)"
    CanDelete="true"
    OnClose="() => _lightboxOpen = false"
    OnPrev="PrevImage" OnNext="NextImage" OnDelete="DeleteImage" />
```

---

## Import/Export

### TmExportOptions

Dialog pro výběr formátu a rozsahu exportu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-export-options` | Kořenový kontejner |
| `tm-export-options-title` | Nadpis |
| `tm-export-options-section` | Sekce |
| `tm-export-options-entities` | Výběr entit |
| `tm-export-options-format` | Výběr formátu |
| `tm-export-options-actions` | Akční tlačítka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Formats` | `IReadOnlyList<ExportFormat>` | `[]` | Dostupné formáty |
| `EntityTypes` | `IReadOnlyList<string>` | `[]` | Typy entit k exportu |
| `OnExport` | `EventCallback<ExportRequest>` | — | Spuštění exportu |
| `Title` | `string?` | `null` | Nadpis |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Disabled` | `bool` | `false` | Zakáže export |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmExportOptions
    Formats="@(new[] { new ExportFormat("csv", "CSV"), new ExportFormat("xlsx", "Excel") })"
    EntityTypes="@(new[] { "orders", "customers" })"
    OnExport="HandleExport" Title="Export dat" />
```

### TmImportWizard + TmImportWizardStep

Průvodce importem dat s kroky.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-import-wizard` | Kořenový kontejner |
| `tm-import-wizard-header` | Hlavička s kroky |
| `tm-import-wizard-content` | Obsah aktuálního kroku |
| `tm-import-wizard-actions` | Akční tlačítka |
| `tm-import-wizard-actions-right` | Pravá strana akcí |

#### Parametry TmImportWizard

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ChildContent` | `RenderFragment` | — | Kroky (TmImportWizardStep) |
| `ActiveStep` | `int` | `0` | Aktuální krok |
| `ActiveStepChanged` | `EventCallback<int>` | — | Změna kroku |
| `OnComplete` | `EventCallback` | — | Dokončení |
| `OnCancel` | `EventCallback` | — | Zrušení |
| `CompleteText` | `string` | `"Complete"` | Text tlačítka dokončení |
| `NextText` | `string` | `"Next"` | Text Další |
| `BackText` | `string` | `"Back"` | Text Zpět |
| `CancelText` | `string` | `"Cancel"` | Text Zrušit |
| `ShowStepIndicator` | `bool` | `true` | Zobrazit indikátor kroků |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Parametry TmImportWizardStep

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Description` | `string?` | `null` | Popis kroku |
| `Icon` | `string?` | `null` | Ikona |
| `ChildContent` | `RenderFragment` | — | Obsah kroku |

#### Příklady

```razor
<TmImportWizard @bind-ActiveStep="_step" OnComplete="FinishImport" OnCancel="CancelImport">
    <TmImportWizardStep Description="Nahrání souboru" Icon="@IconNames.Upload">
        <TmFileDropZone OnFilesSelected="HandleFile" Accept=".csv" Multiple="false" />
    </TmImportWizardStep>
    <TmImportWizardStep Description="Mapování sloupců" Icon="@IconNames.Columns">
        <p>Mapování polí...</p>
    </TmImportWizardStep>
    <TmImportWizardStep Description="Náhled a potvrzení" Icon="@IconNames.Check">
        <TmImportPreview Title="Náhled importu" OnConfirm="ConfirmImport">
            <p>Bude importováno @_rowCount záznamů.</p>
        </TmImportPreview>
    </TmImportWizardStep>
</TmImportWizard>
```

### TmImportPreview

Náhled importu s potvrzením.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-import-preview` | Kořenový kontejner |
| `tm-import-preview-header` | Hlavička |
| `tm-import-preview-title` | Nadpis |
| `tm-import-preview-description` | Popis |
| `tm-import-preview-content` | Obsah náhledu |
| `tm-import-preview-actions` | Akční tlačítka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis |
| `Description` | `string?` | `null` | Popis |
| `ChildContent` | `RenderFragment` | — | Obsah náhledu |
| `OnConfirm` | `EventCallback` | — | Potvrzení |
| `OnCancel` | `EventCallback` | — | Zrušení |
| `ConfirmText` | `string` | `"Confirm"` | Text potvrzení |
| `CancelText` | `string` | `"Cancel"` | Text zrušení |
| `IsLoading` | `bool` | `false` | Načítání |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

---

## Grafy

### TmChart

SVG graf s různými typy.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-chart` | Kořenový kontejner |
| `tm-chart--animated` | Animovaný graf |
| `tm-chart__empty` | Prázdný stav |
| `tm-chart__legend` | Legenda |
| `tm-chart__legend-item` | Položka legendy |
| `tm-chart__legend-color` | Barva v legendě |
| `tm-chart__legend-label` | Label legendy |
| `tm-chart__grid-line` | Čára mřížky |
| `tm-chart__axis-label` | Popisek osy |
| `tm-chart__value` | Hodnota |
| `tm-chart__label` | Label datového bodu |
| `tm-chart__line` | Čára (line chart) |
| `tm-chart__point` | Bod (line chart) |
| `tm-chart__bar` | Sloupec (bar chart) |
| `tm-chart__slice` | Výseč (pie chart) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Type` | `ChartType` | **povinný** | Typ: `Bar`, `Line`, `Pie`, `Donut`, `HorizontalBar` |
| `Data` | `ChartData` | **povinný** | Data grafu |
| `Width` | `string?` | `null` | Šířka |
| `Height` | `string?` | `null` | Výška |
| `ShowLegend` | `bool` | `true` | Zobrazit legendu |
| `ShowGrid` | `bool` | `true` | Zobrazit mřížku |
| `ShowValues` | `bool` | `false` | Zobrazit hodnoty |
| `Animated` | `bool` | `true` | Animace |
| `OnSegmentClick` | `EventCallback<ChartSegmentClickEventArgs>` | — | Klik na segment |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
@* Sloupcový *@
<TmChart Type="ChartType.Bar"
    Data="@(new ChartData
    {
        Labels = new[] { "Leden", "Únor", "Březen", "Duben" },
        Datasets = new[]
        {
            new ChartDataset { Label = "Tržby", Values = new[] { 100.0, 200.0, 150.0, 300.0 }, Color = "#3b82f6" },
            new ChartDataset { Label = "Náklady", Values = new[] { 80.0, 120.0, 90.0, 180.0 }, Color = "#ef4444" },
        }
    })" ShowValues="true" />

@* Koláčový *@
<TmChart Type="ChartType.Pie"
    Data="@(new ChartData
    {
        Labels = new[] { "Chrome", "Firefox", "Safari", "Edge" },
        Datasets = new[]
        {
            new ChartDataset { Label = "Podíl", Values = new[] { 65.0, 15.0, 12.0, 8.0 },
                Color = "#3b82f6", BackgroundColor = "#93c5fd" }
        }
    })" />

@* Liniový *@
<TmChart Type="ChartType.Line" Height="300px"
    Data="@_lineData" ShowGrid="true" Animated="true" />

@* Donut *@
<TmChart Type="ChartType.Donut" Data="@_donutData" ShowLegend="true" />

@* Horizontální *@
<TmChart Type="ChartType.HorizontalBar" Data="@_hBarData" />
```

---

### TmStockChart

Akciový graf s candlestick, OHLC a line režimem. Čistě SVG, bez JS závislostí.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Data` | `IReadOnlyList<StockChartDataPoint>` | `[]` | Data bodů (Open, High, Low, Close, Volume) |
| `Type` | `StockChartType` | `Candlestick` | Typ: `Candlestick`, `OHLC`, `Line` |
| `ShowVolume` | `bool` | `true` | Zobrazit sloupce objemu |
| `ShowGrid` | `bool` | `true` | Zobrazit mřížku |
| `Animated` | `bool` | `false` | Animace |
| `Width` | `string?` | `null` | Šířka |
| `Height` | `string?` | `400px` | Výška |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Modely

```csharp
public enum StockChartType { Candlestick, OHLC, Line }

public sealed record StockChartDataPoint
{
    public DateTime Date { get; init; }
    public double Open { get; init; }
    public double High { get; init; }
    public double Low { get; init; }
    public double Close { get; init; }
    public double? Volume { get; init; }
}
```

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-stock-chart` | Kořenový kontejner |
| `tm-stock-chart--animated` | Animovaný |
| `tm-stock-chart__empty` | Prázdný stav |
| `tm-stock-chart__grid-line` | Mřížka |
| `tm-stock-chart__axis-label` | Popisek osy |
| `tm-stock-chart__body` | Tělo candlesticku |
| `tm-stock-chart__wick` | Knot candlesticku |
| `tm-stock-chart__ohlc` | OHLC čáry |
| `tm-stock-chart__line` | Line graf |
| `tm-stock-chart__point` | Body line grafu |
| `tm-stock-chart__volume` | Sloupec objemu |

#### Příklady

```razor
<TmStockChart Data="_stockData"
              Type="StockChartType.Candlestick"
              ShowVolume="true"
              Animated="true"
              Height="400px" />
```

---

### TmSparkline

Mini graf bez os a legendy — ideální pro inline zobrazení trendu v tabulkách nebo kartách.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Data` | `double[]` | `[]` | Hodnoty |
| `Type` | `SparklineType` | `Line` | Typ: `Line`, `Bar`, `Area`, `Pie` |
| `Height` | `string?` | `40px` | Výška |
| `Width` | `string?` | `100%` | Šířka |
| `Class` | `string?` | `null` | Další CSS třídy |

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-sparkline` | Kořenový kontejner |
| `tm-sparkline__line` | Čára (line) |
| `tm-sparkline__bar` | Sloupec (bar) |
| `tm-sparkline__area` | Plocha (area) |
| `tm-sparkline__slice` | Výseč (pie) |

#### Příklady

```razor
<TmSparkline Data="[12, 25, 18, 32, 24]" Type="SparklineType.Line" Height="40px" Width="120px" />
<TmSparkline Data="[12, 25, 18, 32, 24]" Type="SparklineType.Bar" Height="40px" />
<TmSparkline Data="[12, 25, 18, 32, 24]" Type="SparklineType.Area" Height="40px" />
```

---

### TmGauge

Měřidlo — arc, circular a linear varianty. Podporuje barevné rozsahy a animace.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Type` | `GaugeType` | `Arc` | Typ: `Arc`, `Circular`, `Linear` |
| `Value` | `double` | `0` | Aktuální hodnota |
| `Min` | `double` | `0` | Minimum |
| `Max` | `double` | `100` | Maximum |
| `Ranges` | `IReadOnlyList<GaugeRange>` | `[]` | Barevné rozsahy |
| `ShowValue` | `bool` | `true` | Zobrazit hodnotu |
| `LabelFormat` | `string?` | `null` | Formát hodnoty (např. `{0}%`) |
| `Animated` | `bool` | `false` | Animace |
| `Width` | `string?` | `200px` | Šířka |
| `Height` | `string?` | `160px` | Výška |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Modely

```csharp
public enum GaugeType { Arc, Circular, Linear }

public sealed record GaugeRange
{
    public double From { get; init; }
    public double To { get; init; }
    public string Color { get; init; } = string.Empty;
}
```

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-gauge` | Kořenový kontejner |
| `tm-gauge--animated` | Animovaný |
| `tm-gauge__track` | Pozadí měřidla |
| `tm-gauge__fill` | Vyplněná část |
| `tm-gauge__range` | Barevný rozsah |
| `tm-gauge__pointer` | Ukazatel (arc) |
| `tm-gauge__value` | Zobrazená hodnota |

#### Příklady

```razor
<TmGauge Type="GaugeType.Arc" Value="65" Min="0" Max="100"
         ShowValue="true" LabelFormat="{0}%" Animated="true" />

<TmGauge Type="GaugeType.Linear" Value="45" Min="0" Max="100"
         Ranges="_ranges" ShowValue="true" Width="250px" Height="80px" />
```

---

## Tagy

### TmTagPicker

Picker pro výběr/vytváření tagů.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-tag-picker` | Kořenový kontejner |
| `tm-tag-picker-disabled` | Disabled stav |
| `tm-tag-chip` | Chip vybraného tagu |
| `tm-tag-chip-remove` | Tlačítko odebrání tagu |
| `tm-tag-picker-trigger` | Trigger pro otevření dropdownu |
| `tm-tag-picker-dropdown` | Dropdown se seznamem |
| `tm-tag-picker-search` | Input hledání |
| `tm-tag-option` | Položka tagu v dropdownu |
| `tm-tag-dot` | Barevná tečka tagu |
| `tm-tag-create-option` | Možnost vytvoření nového tagu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `AllTags` | `IReadOnlyList<TagItem>` | `[]` | Všechny dostupné tagy |
| `SelectedTags` | `IEnumerable<string>` | `[]` | Vybrané tagy |
| `OnTagsChanged` | `EventCallback<IEnumerable<string>>` | — | Změna výběru |
| `AllowCreate` | `bool` | `false` | Povolit vytvoření nových tagů. Enter na search nikdy neodesílá host form; při shodě Enter vybere první option, bez highlightu Enter vytvoří. |
| `Disabled` | `bool` | `false` | Zakáže picker (skryje tlačítka odebrání a trigger) |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTagPicker AllTags="_allTags" SelectedTags="_selectedTags"
    OnTagsChanged="HandleTagsChanged" AllowCreate="true" />

@* Disabled stav *@
<TmTagPicker AllTags="_allTags" SelectedTags="_selectedTags" Disabled="true" />
```

---

## Timeline

### TmTimeline

Vertikální časová osa.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-timeline` | Kořenový kontejner |
| `tm-timeline-empty` | Prázdný stav |
| `tm-timeline-entry` | Položka na časové ose |
| `tm-timeline-entry-internal` | Interní záznam |
| `tm-timeline-header` | Hlavička záznamu |
| `tm-timeline-author` | Autor |
| `tm-timeline-timestamp` | Časové razítko |
| `tm-timeline-internal-badge` | Badge interního záznamu |
| `tm-timeline-content` | Obsah záznamu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Entries` | `IEnumerable<ITimelineEntry>` | `[]` | Záznamy |
| `ShowInternal` | `bool` | `false` | Zobrazit interní záznamy |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTimeline Entries="_timelineEntries" ShowInternal="false" />
```

---

## Toolbar

### TmToolbar

Panel nástrojů s tlačítky. Má roli toolbar s roving tabindexem (jeden tab stop, šipky vlevo/vpravo, Home/End). `Overflow=Menu` přesune tlačítka, která se nevejdou, do nabídky Více (nejdřív `Secondary`, `OverflowOnly` vždy); popisky řídí `Labels`. Viz [docs/toolbar.md](docs/toolbar.md).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-toolbar` | Kořenový kontejner (container `tm-toolbar`) |
| `tm-toolbar--sticky` | Přilepený nahoře |
| `tm-toolbar-start` | Levá strana |
| `tm-toolbar-title` | Nadpis |
| `tm-toolbar-actions` | Akce vpravo |
| `tm-toolbar-more` | Tlačítko Více (overflow) |
| `tm-toolbar-more__panel` / `__menu` / `__item` / `__label` | Nabídka Více |
| `tm-toolbar-item--collapsed` | Tlačítko, které se nevešlo (mimo tok, neviditelné, inert) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Title` | `string?` | `null` | Nadpis |
| `ChildContent` | `RenderFragment` | — | Obsah (tlačítka) |
| `Actions` | `RenderFragment?` | `null` | Akce vpravo |
| `Sticky` | `bool` | `false` | Přilepený nahoře |
| `Overflow` | `ToolbarOverflow` | `None` | `None` / `Menu` — přetečení do nabídky Více |
| `Labels` | `ToolbarLabels` | `Auto` | `Auto` / `Icons` / `IconsWithText` — viditelné popisky |
| `OverflowLabel` | `string?` | `null` | Název a tooltip tlačítka Více |
| `AriaLabel` | `string?` | `null` | Přístupný název lišty |
| `OverflowPresentation` | `PanelPresentation` | `Auto` | Prezentace nabídky Více na telefonu |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmToolbarButton

Tlačítko v toolbaru.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-toolbar-btn` | Základní třída tlačítka |
| `tm-toolbar-btn-text` | Text tlačítka |
| `tm-toolbar-btn--{variant}` | Varianta (dynamicky: `ghost`, `primary`, `secondary`, `danger`) |
| `tm-toolbar-btn--label-below` / `--icon-only` / `--labels-auto` | Popisek pod ikonou / jen ikona / popisek mizí podle šířky lišty |

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Text` | `string?` | `null` | Text |
| `Icon` | `string?` | `null` | Ikona |
| `Tooltip` | `string?` | `null` | Tooltip |
| `OnClick` | `EventCallback` | — | Klik |
| `Disabled` | `bool` | `false` | Zakázáno |
| `Variant` | `ButtonVariant` | `Ghost` | Varianta |
| `Priority` | `ToolbarButtonPriority` | `Primary` | `Primary` / `Secondary` / `OverflowOnly` — pořadí odchodu do Více (ne pořadí vykreslení) |
| `LabelPosition` | `ToolbarLabelPosition` | `Inline` | `Inline` / `Below` / `Hidden` — poloha popisku |
| `Class` | `string?` | `null` | CSS |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmToolbarDivider

Oddělovač v toolbaru (bez parametrů).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-toolbar-divider` | Oddělovací čára |

#### Příklady

```razor
<TmToolbar Title="Editace dokumentu" Sticky="true">
    <TmToolbarButton Icon="@IconNames.Save" Tooltip="Uložit" OnClick="Save" />
    <TmToolbarButton Icon="@IconNames.Undo" Tooltip="Zpět" OnClick="Undo" />
    <TmToolbarButton Icon="@IconNames.Redo" Tooltip="Vpřed" OnClick="Redo" />
    <TmToolbarDivider />
    <TmToolbarButton Icon="@IconNames.Bold" Tooltip="Tučné" OnClick="ToggleBold" />
    <TmToolbarButton Icon="@IconNames.Italic" Tooltip="Kurzíva" OnClick="ToggleItalic" />
    <Actions>
        <TmButton Variant="ButtonVariant.Primary" OnClick="Publish">Publikovat</TmButton>
    </Actions>
</TmToolbar>
```

### TmFormActionBar

Sticky/plovoucí panel akcí pro dlouhé formuláře. Vlevo obsah (`ChildContent`) + stav (`Status`), vpravo akce rozdělené na `DangerActions` / `SecondaryActions` / `PrimaryActions`. `ShowOnScroll` je funkční — reálný pasivní scroll listener (`TmFormActionBar.razor.js`), ne rezervovaný no-op hook.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-form-action-bar` | Kořenový kontejner (`role="group"`) |
| `tm-form-action-bar--static` / `--sticky-top` / `--floating-bottom` / `--floating-bottom-md` | Varianta pozice (`--floating-bottom-md` plovoucí až od 768 px, pod ním statická v toku dokumentu) |
| `tm-form-action-bar--show-on-scroll` | Skryto, dokud scroll nepřekročí práh |
| `tm-form-action-bar--visible` | Přidáno JS listenerem po překročení prahu |
| `tm-form-action-bar__inner` | Vnitřní řádek (max-width, centrováno) |
| `tm-form-action-bar__start` | Levá strana (obsah + stav) |
| `tm-form-action-bar__status` | Wrapper slotu `Status` |
| `tm-form-action-bar__end` | Pravá strana (akce) |
| `tm-form-action-bar__danger` / `__secondary` / `__primary` | Wrappery jednotlivých slotů akcí |
| `tm-form-action-bar__live-region` | Skrytá `aria-live="polite"` oblast pro `LiveMessage` |

#### CSS proměnné

| Proměnná | Výchozí | Popis |
|----------|---------|-------|
| `--tm-form-action-bar-inset-inline-start` | `0` | Odsazení plovoucí lišty zleva. Shell s pevnou boční navigací jí tudy předá její šířku (`--tm-form-action-bar-inset-inline-start: 18.5rem`), místo aby přebíjel `left` z aplikačního CSS — takový override musí přebít i `[b-*]` atribut izolovaného CSS a při pouhé remíze specificity prohraje |
| `--tm-form-action-bar-inset-inline-end` | `0` | Totéž zprava |
| `--tm-form-action-bar-reserve-block-size` | `calc(var(--tm-input-height-md) + 4 * var(--tm-space-2) + 2px + env(safe-area-inset-bottom, 0px))` | Rezerva místa pod plovoucí lištou — `position: fixed` do toku dokumentu nepřispívá, takže hostitel stránce přidá `padding-block-end: var(--tm-form-action-bar-reserve-block-size)`, jinak lišta překryje konec formuláře. Hodnotu publikuje knihovna odvozenou z tokenů samotné lišty; pod 768 px se sama přepočítá na dvouřádkovou výšku a u `FloatingBottomFromMd` se pod tou hranicí přes `:root:has(…)` vynuluje — pod breakpointem není co rezervovat |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Position` | `FormActionBarPosition` | `Static` | `Static`, `StickyTop`, `FloatingBottom` nebo `FloatingBottomFromMd` — responzivní režim: pod hranicí `md` (768 px) statický v toku dokumentu, od `md` plovoucí fixnutý ke spodku viewportu. Media query žije ve scoped stylu komponenty (host by ji musel přebíjet přes `[b-*]` scope atribut) a rezerva `--tm-form-action-bar-reserve-block-size` se pod breakpointem sama vypíná |
| `ShowOnScroll` | `bool` | `false` | Funkční odhalení po scrollu přes práh (reálný listener) |
| `PrimaryActions` | `RenderFragment?` | `null` | Primární akce (např. Uložit), zcela vpravo |
| `SecondaryActions` | `RenderFragment?` | `null` | Sekundární akce (např. Zrušit) |
| `DangerActions` | `RenderFragment?` | `null` | Nebezpečné akce (např. Smazat), nejvíce vlevo v clusteru akcí |
| `Status` | `RenderFragment?` | `null` | Stav uložení/validace vedle levého obsahu |
| `ChildContent` | `RenderFragment?` | `null` | Levý/start obsah (titulek apod.) |
| `AriaLabel` | `string?` | `null` | Přístupný popisek toolbaru |
| `LiveMessage` | `string?` | `null` | Volitelný polite status text pro asistivní technologie |
| `Class` | `string?` | `null` | Další CSS třídy |
| `TestId` | `string` | `"tm-form-action-bar"` | `data-testid` kořenového elementu |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmFormActionBar Position="FormActionBarPosition.StickyTop" AriaLabel="Akce formuláře" LiveMessage="@_statusAnnouncement">
    <span>@_documentTitle</span>
    <Status>
        @(_isDirty ? "Neuložené změny" : "Uloženo")
    </Status>
    <DangerActions>
        <TmButton Variant="ButtonVariant.Danger" OnClick="DeleteAsync">Smazat</TmButton>
    </DangerActions>
    <SecondaryActions>
        <TmButton Variant="ButtonVariant.Ghost" OnClick="CancelAsync">Zrušit</TmButton>
    </SecondaryActions>
    <PrimaryActions>
        <TmButton Variant="ButtonVariant.Primary" IsLoading="@_isSaving" OnClick="SaveAsync">Uložit</TmButton>
    </PrimaryActions>
</TmFormActionBar>

@* Plovoucí spodní panel, viditelný až po scrollu *@
<TmFormActionBar Position="FormActionBarPosition.FloatingBottom" ShowOnScroll="true">
    <PrimaryActions>
        <TmButton Variant="ButtonVariant.Primary" OnClick="SaveAsync">Uložit změny</TmButton>
    </PrimaryActions>
</TmFormActionBar>

@* Responsivní: pod 768 px statický v toku dokumentu, od 768 px plovoucí dole *@
<TmFormActionBar Position="FormActionBarPosition.FloatingBottomFromMd" AriaLabel="Akce stránky">
    <SecondaryActions>
        <TmButton Variant="ButtonVariant.Secondary" OnClick="CancelAsync">Zrušit</TmButton>
    </SecondaryActions>
    <PrimaryActions>
        <TmButton Variant="ButtonVariant.Primary" OnClick="SaveAsync">Uložit</TmButton>
    </PrimaryActions>
</TmFormActionBar>
@* Pod plovoucí lištou nech stránce místo — pod `md` token sám čte 0:
   .my-form-page { padding-block-end: var(--tm-form-action-bar-reserve-block-size); } *@
```

---

## TreeView

### TmTreeView\<TKey\>

Stromové zobrazení s vnořenými uzly.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-tree-view` | Kořenový kontejner |
| `tm-tree-node` | Uzel stromu |
| `tm-tree-expand` | Tlačítko rozbalení/sbalení |
| `tm-tree-node-label` | Label uzlu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Nodes` | `IEnumerable<TreeNode<TKey>>` | `[]` | Kořenové uzly |
| `OnNodeSelect` | `EventCallback<TreeNode<TKey>>` | — | Výběr uzlu |
| `OnNodeExpand` | `EventCallback<TreeNode<TKey>>` | — | Rozbalení uzlu |
| `Disabled` | `bool` | `false` | Zakáže interakce |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmTreeView TKey="int" Nodes="_treeNodes"
    OnNodeSelect="HandleNodeSelect"
    OnNodeExpand="HandleNodeExpand" />
```

---

## Scheduler

### TmScheduler

Kalendář s pohledy Month, Week, Day, Timeline a Agenda. Rozsah, který se načítá, je stejný rozsah, který se vykreslí a který nese titulek: Timeline je jeden den, Agenda `AgendaDays` dní (výchozí 30) a posouvá se o stejný počet. Vizuální kontrakt, toolbar a dotyk jsou v [docs/scheduler.md](docs/scheduler.md).

Pohledy `TmSchedulerDayView`, `TmSchedulerWeekView`, `TmSchedulerMonthView`, `TmSchedulerAgendaView` a `TmSchedulerTimelineView` renderuje `TmScheduler` sám; hostitel je samostatně nepoužívá.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-scheduler` | Kořen (`data-layout` = `desktop` / `tablet` / `mobile`) |
| `tm-scheduler-layout` | Obal `TmLayoutObserver` |
| `tm-scheduler-body` | Tělo; na desktopu `role="tabpanel"` |
| `tm-scheduler-frame` | Tělo vedle dokovaného panelu (jen se `SidePanel` nebo detailem) |
| `tm-scheduler-event-surface` | Sdílená tónovaná karta události (časované události a all-day při `AllDayEventStyle.Tinted`) |
| `tm-scheduler-event-surface--selected` | Vybraná karta (`SelectedEvent`) |
| `tm-scheduler-month-more` | Tlačítko „+N more“ (plurál `TmScheduler_More`) |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Events` | `IReadOnlyList<TmScheduleEvent>?` | `null` | Události na klientu |
| `DataProvider` | `IScheduleDataProvider?` | `null` | Serverový provider; má přednost před `Events` |
| `WorkItemSource` | `ITmWorkItemProvider?` | `null` | Sdílený zdroj s Ganttem; použije se, když není `DataProvider` |
| `View` / `ViewChanged` | `TmScheduleViewType` | `Month` | Aktivní pohled |
| `Views` | `IReadOnlyList<TmScheduleViewType>?` | `null` | Pohledy v přepínači; `null` nabízí všechny |
| `CurrentDate` / `CurrentDateChanged` | `DateTime` | dnes v zobrazené zóně | Den, který určuje viditelný rozsah |
| `SelectedDate` / `SelectedDateChanged` | `DateTime?` | `null` | Vybraný den |
| `SelectedEvent` / `SelectedEventChanged` | `TmScheduleEvent?` | `null` | Vybraná událost (`aria-current`, třída `--selected`) |
| `OnEventClick` | `EventCallback<TmScheduleEvent>` | — | Klik na událost |
| `OnSlotClick` | `EventCallback<(DateTime Start, DateTime End)>` | — | Klik na prázdný slot |
| `OnEventChanged` | `EventCallback<TmScheduleEvent>` | — | Událost po přesunu nebo změně délky |
| `OnSlotContextMenu` | `EventCallback<SchedulerSlotContext>` | — | Kontextové menu slotu |
| `OnEventContextMenu` | `EventCallback<SchedulerEventContext>` | — | Kontextové menu události |
| `OnMoreClick` | `EventCallback<DateTime>` | — | „+N more“; bez delegáta otevře ten den, ale jen s `@bind-View` i `@bind-CurrentDate` |
| `OnAddClick` | `EventCallback` | — | Tlačítko Nová událost; renderuje se jen s delegátem |
| `Resources` | `IReadOnlyList<TmScheduleResource>?` | `null` | Zdroje (místnosti, osoby) |
| `ShowResourceFilter` | `bool` | `false` | Filtr zdrojů v toolbaru (`data-tm-group="filter"`) |
| `SelectedResourceIds` / `SelectedResourceIdsChanged` | `IReadOnlyList<string>` | `[]` | Prázdný seznam (i seznam bez známého id) nefiltruje nic |
| `SidePanel` | `RenderFragment?` | `null` | Obsah bočního panelu; tělo dodává hostitel |
| `EventDetailTemplate` | `RenderFragment<TmScheduleEvent>?` | `null` | Detail události ve stejném panelu |
| `SidePanelTitle` | `string?` | `null` | Titul dokovaného panelu bez detailu |
| `SidePanelOpen` / `SidePanelOpenChanged` | `bool` | `false` | Otevření panelu |
| `FirstDayOfWeek` | `int` | `1` | 0 = neděle … 6 = sobota; mimo rozsah se přetočí |
| `WeekDays` | `TmSchedulerWeekDays` | `FullWeek` | `WorkWeek` skryje víkend |
| `MonthWeeks` | `TmSchedulerMonthWeeks` | `Six` | `Auto` zahodí prázdný poslední týden |
| `AgendaDays` | `int` | `30` | Délka Agendy (minimum 1) |
| `WorkDayStart` / `WorkDayEnd` | `TimeOnly` | `08:00` / `17:00` | Pracovní doba |
| `SlotDuration` | `int` | `30` | Délka slotu v minutách |
| `ShowFullDay` | `bool` | `true` | `false` kreslí jen pracovní hodiny |
| `HighlightOffHours` | `bool` | `false` | Tón mimo pracovní dobu |
| `HighlightWeekends` | `bool` | `false` | Označí sobotu a neděli |
| `ScrollToTime` | `TimeSpan?` | `null` | Po prvním renderu odscrolluje na tento čas |
| `ShowNowIndicator` | `bool` | `true` | Čára aktuálního času |
| `AllDayEventStyle` | `TmAllDayEventStyle` | `Solid` | `Tinted` použije sdílenou kartu |
| `MaxVisibleEvents` | `int` | `3` | Událostí v buňce měsíce před „+N“ |
| `CompactMaxVisibleEvents` | `int` | `1` | Totéž na mobilním layoutu |
| `ShowAdjacentMonthEvents` | `bool` | `true` | Události v buňkách sousedního měsíce |
| `HideTimeGrid` | `bool` | `false` | Skryje hodinovou mřížku (zůstanou hlavičky a all-day) |
| `LayoutMode` | `TmLayoutMode` | `Auto` | `Auto` měří vlastní kontejner; vynucená hodnota přeskočí měření |
| `MobileActionBar` | `TmSchedulerMobileActionBar` | `None` | `Auto` vykreslí lištu jen na mobilu |
| `ShowTouchHint` | `bool` | `false` | Nápověda dotyku; viditelná jen na hrubém ukazateli |
| `ShowEventResource` | `bool` | `false` | Název zdroje pod titulem časované události |
| `ResourceHeaderTemplate` | `RenderFragment<TmScheduleResource>?` | `null` | Vlastní hlavička zdroje |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Slot před navigací / za přepínačem pohledů |
| `ShowHeader` | `bool` | `true` | `false` skryje toolbar |
| `AllowPrint` | `bool` | `true` | Tisk v menu More |
| `ReadOnly` | `bool` | `false` | Bez přesunu a změny délky |
| `TimeZoneId` | `string?` | `null` | IANA nebo Windows id; bez něj `ITmUserTimeZone` |
| `EventTemplate` | `RenderFragment<TmScheduleEvent>?` | `null` | Obsah karty ve všech pohledech; obal a úchyty zůstávají |
| `Class` | `string?` | `null` | Další CSS třídy |

`PrintAsync()` otevře tiskový dialog až po vykreslení desktopového layoutu. `ResolveTimeZone()` vrátí efektivní zónu.

#### Příklady

```razor
<TmScheduler @bind-View="_view"
             @bind-CurrentDate="_currentDate"
             Events="_events"
             FirstDayOfWeek="1"
             WorkDayStart="new TimeOnly(8, 0)"
             WorkDayEnd="new TimeOnly(18, 0)"
             SlotDuration="30"
             OnEventClick="OpenEvent"
             OnSlotClick="CreateEvent"
             OnEventChanged="SaveMovedEvent">
    <EventTemplate Context="evt">
        <span class="tm-scheduler-event-content">@evt.Title</span>
    </EventTemplate>
</TmScheduler>
```

Složení bočního panelu, filtr zdrojů, mobilní lišta a zúžený rozsah jsou v [docs/scheduler.md](docs/scheduler.md).

#### Timeline, přesun a změna délky

- Myš a pero přesouvají událost přes HTML5 drag-and-drop; prst drží 400 ms a pak táhne (`pointer-drag.js`).
- Změna délky kreslí dva úchyty (`.tm-scheduler-event-resize-handle`): časová mřížka horní a dolní, Timeline levý a pravý. Klávesnice (Alt+Shift+šipka) mění jen konec. Na hrubém ukazateli se 44px úchyt ukáže na vybrané nebo fokusované události; kompaktní vybraná událost skryje počáteční úchyt. Minimální délka je jeden slot.
- `draggable="true"` dostane jen událost, která není `ReadOnly` a nemá `IsReadOnly`.
- Klávesnicová alternativa (WCAG 2.5.7) je Alt+šipka; Alt+Shift mění konec. Běžná šipka zůstává roving klávesou mřížky.
- `OnSlotContextMenu` nese `SchedulerSlotContext`: `Start` a `End` rozsahu slotu, `ClientX` a `ClientY` pro umístění menu a `ResourceId`, když je pohled seskupený podle zdroje.
- `OnEventContextMenu` nese `SchedulerEventContext`: kliknutou `Event` (`TmScheduleEvent`) a `ClientX` s `ClientY`. Rozsah ani `ResourceId` v něm nejsou — bere se z události.

```razor
<TmScheduler View="TmScheduleViewType.Timeline"
             Events="_events"
             Resources="_resources"
             OnEventChanged="HandleEventChanged"
             OnSlotContextMenu="HandleSlotContextMenu"
             OnEventContextMenu="HandleEventContextMenu" />
```

### TmGantt

Ganttův diagram: strom úkolů vedle zoomovatelné časové osy, závislosti, baseline, workload,
filtrování, import/export, historie a reporty. Redesign (fáze 1–8) rozdělil monolit na interní
části (`TmGanttToolbar`, `TmGanttTree`, `TmGanttTimeline`, `TmGanttSidebar`, …), přestyloval
chrome pomocí výhradně `--tm-*` tokenů (tmavý režim a témata přes tokeny), přesunul dialogy na
jádrové `TmModal` a nechal graf měřit **vlastní kontejner**. Plná smlouva je v
[docs/gantt.md](docs/gantt.md); dotyk popisuje [docs/touch-interaction.md](docs/touch-interaction.md).

Hostitel používá jen `TmGantt`; interní části (`TmGanttToolbar`, `TmGanttTree`, `TmGanttTimeline`,
`TmGanttSidebar`, `TmGanttStatusChip`, `TmGanttPanelTabs`, `TmGanttViewSettings`, `TmGanttFilterBar`,
`TmGanttMobileOverlays`) jsou `public` jen proto, že Razor neumí interní komponenty — nikdy je
neskládejte. `TmGanttPortfolio` (karty projektů s mini-Ganttem) a `TmGanttWorkloadView` (týdenní
vytížení osob) jsou samostatné veřejné komponenty rodiny.

#### Layout (vlastní kontejner)

`LayoutMode` (`TmLayoutMode`, výchozí `Auto`) nahradilo `ContainerWidth` (breaking): graf měří sám
svůj kontejner přes `TmLayoutObserver` a sdílené breakpointy — mobilní < 640 px, tablet
640–1023 px, desktop od 1024 px. Kořen nese `data-layout` a třídu `tm-gantt--desktop|tablet|mobile`;
`ResolvedLayoutChanged` oznámí změnu rozpoznaného režimu (nikdy ne pro počáteční hodnotu).

| Layout | Prezentace |
|--------|------------|
| Desktop ≥ 1024 px | Jedna wrapující řada `TmToolbar`, dokované panely, celý zoom slider |
| Tablet 640–1023 px | Toolbar ve dvou řadách (příkaz, který se nevejde, odchází do „More“), užší strom, 44px cíle, `TaskPanelMode=Auto` ukazuje panel úkolu jako postranní sheet |
| Mobil < 640 px | Read-mostly (níže) |

`ContainerWidth` zůstává jako `[Obsolete]` alias: nadále přepisuje měření Fit to screen a při
`LayoutMode=Auto` se klasifikuje jako měření (900 → tablet).

#### Mobil je read-mostly (rozhodnutí G2)

Kontejner klasifikovaný jako mobil je **čtecí plocha**: prohlížení, změna **Stavu** a **Procent**
a přidání úkolu. Chrom tvoří kompaktní lišta (segment Day | Week | Month na celou šířku + čipy
„Sort by date | Fit to screen | Filter“ s tečkou aktivního filtru), spodní `TmMobileActionBar`
(Add task | Expand all | Collapse all | More) a „More“ sheet (Zoom, Task panel, History, Reports,
View settings). Každý pravý povrch je celovýškový spodní sheet: detail úkolu je jen pro čtení kromě
stavu a procent (sticky Cancel | Save, slot `TaskBreadcrumb`), přidání úkolu je minimální sheet,
filtr je dialog jako sheet, historie je read-only a reporty jsou karty pouze ke spuštění.
**Nabízí se jen na tabletu a desktopu:** export, import, mapování sloupců, reorder (drag, Move
up / down, Alt+šipka) a tažení závislostí. Hostitel, který chce plný chrom na malé obrazovce,
pinuje `LayoutMode="TmLayoutMode.Tablet"`.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-layout` / `tm-layout--no-container` | Obal `TmLayoutObserver` (overlaye jsou sourozenci `.tm-gantt`, nikdy potomci — kořen grafu je CSS size kontejner a uzavírá by fixně pozicované potomky do sebe) |
| `tm-gantt` | Kořen grafu (`data-layout`, `data-density`, karta na workspace) |
| `tm-gantt__header` / `__title` / `__subtitle` / `__header-start` / `__header-actions` | Hlavička (renderuje se, jen když je alespoň jeden slot vyplněný a `ShowHeader`) |
| `tm-gantt__toolbar` / `tm-gantt__toolbar-bar` / `--two-rows` | Toolbar (šest skupin `data-tm-group`: `create`, `structure`, `time`, `panels`, `data`, `settings`) |
| `tm-gantt__segment` / `__segment-btn` / `--active` | Segment Day \| Week \| Month (`aria-pressed`) |
| `tm-gantt__tree` / `tm-gantt__tree-grid` / `tm-gantt__tree-row` | ARIA treegrid (roving tabindex) |
| `tm-gantt__timeline` / `__bar` / `__today-marker` / `__today-label` | Časová osa, bary, solidní linka „Today“ s popiskem |
| `tm-gantt__status-badge` / `__status-icon` | Status čip (glyf + lokalizovaný text, `--tm-status-*` tokeny) |
| `tm-gantt__filter-chips` | Čipy aktivních filtrů pod toolbarem |
| `tm-gantt__mobile-toolbar` / `tm-gantt__mobile-chips` | Kompaktní chrom mobilního kontejneru |
| `tm-gantt__context-menu` / `__context-menu-item` | Kontextové menu (sourozenec `.tm-gantt`; na mobilu omezené menu Status / Procenta / Přidat) |
| `tm-gantt-task-panel__*`, `tm-gantt-portfolio__*`, `tm-gantt__workload*`, `tm-gantt__history-*` | Panel úkolu, portfolio, workload, historie (každá komponenta má vlastní scoped `.razor.css`) |

Dialogy exportu, importu a mapování jsou jádrové `TmModal`: třída dialogu
(`tm-gantt__export-dialog`, …) je na kořeni overlaye; selektory jsou page-scoped, ne pod `.tm-gantt`.

#### Vybrané parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` / `DependencyItems` | `IReadOnlyList<TmWorkItem>` / `IReadOnlyList<GanttDependency>` | `[]` | Data grafu; `WorkItemSource` je sdílený provider |
| `View` / `ViewChanged` | `GanttView` | `Week` | `Day`, `Week`, `Month` (graf), `Workload`, `List`, `Calendar`, `Board`, `Dashboard`, `People` |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Vlastní kontejner; vynucená hodnota pro testy / prezentaci |
| `ResolvedLayoutChanged` | `EventCallback<TmLayoutMode>` | — | Změna rozpoznaného layoutu (nikdy pro počáteční hodnotu) |
| `TaskPanelMode` | `GanttTaskPanelMode` | `Inline` | `Inline` sloupec, `Overlay` `TmSidePanel` sheet s taby Detail \| Attachments \| Comments \| History, `Auto` podle kontejneru |
| `ShowTaskPanel` / `ShowTaskPanelChanged` | `bool` | `false` | Panel úkolu; dvousměrný, komponenta ho nepřiřazuje |
| `FilterPanelMode` | `GanttFilterPanelMode` | `Inline` | `Inline` pás pod toolbarem, `Dialog` modál (na mobilu bottom sheet), `Auto` podle kontejneru |
| `Filters` / `OnFiltersChanged` | `IReadOnlyList<GanttFilter>` | `[]` | Aktivní filtry (čipy pod toolbarem) |
| `ShowQuickSearch` | `bool` | `false` | „Search tasks…“ box, který zapíše Title/Contains do `Filters` |
| `SidebarMode` | `GanttSidebarMode` | `Rail` | Sloupec ikon vlevo nebo `Tabs` pás (ARIA tablist) nad grafem |
| `ShowSidebar` | `bool` | `true` | Skryje rail i taby |
| `ToolbarLabels` | `ToolbarLabels` | `Icons` | `Icons` jen ikony, `IconsWithText` s popisky, `Auto` podle šířky |
| `ShowHeader` | `bool` | `true` | `false` skryje hlavičku i s plnými sloty |
| `Title` / `Subtitle` | `string?` | `null` | Text hlavičky |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Slot za titulkem / akce na konci hlavičky |
| `TaskBreadcrumb` | `RenderFragment?` | `null` | Drobečky v hlavičce panelu úkolu i mobilního sheetu |
| `WorkloadPlacement` | `GanttWorkloadPlacement` | `View` | `View` alternativní pohled, `Docked` panel pod časovou osou se sdíleným posuvem |
| `WorkloadDisplayMode` | `WorkloadDisplayMode` | `Hours` | Hodiny nebo procenta |
| `HistoryDrawerPlacement` | `GanttHistoryDrawerPlacement` | `Component` | `Component` uvnitř grafu, `Viewport` celá výška okna (původní chování) |
| `ZoomPreset` | `GanttZoomPreset` | `Weeks` | `Hours` … `Years`; mobilní kontejner pinuje `Days` |
| `Columns` / `OnColumnsChanged` | `IReadOnlyList<GanttColumnDefinition>` | DefaultColumns | Viditelné sloupce (menu sloupců v toolbaru) |
| `AllowDependencyCreation` | `bool` | `false` | Úchyty závislostí (ne na mobilu) |
| `AllowBulkSelect` | `bool` | `false` | Checkboxy hromadných operací (`OnBulkUpdate`) |
| `ShowCriticalPath` / `ShowOverdueHighlight` | `bool` | `false` | Kritická cesta, zvýraznění po termínu |
| `Baselines` / `ActiveBaselineId` / `OnBaselineSaved` | — | — | Baseline a jejich ukládání |
| `History` / `OnTimeTravelRequested` / `OnRollbackRequested` | — | — | Auditní data; rollback se nejdřív ptá |
| `Reports` + `OnReportRun` / `OnReportEdit` / `OnReportDelete` / `OnReportDuplicate` / `OnNewReportRequested` | — | — | Reporty; „New report“ jen s delegátem |
| `OnExportRequested` / `OnImportCompleted` / `OnImportError` | — | — | Výstup exportních a importních dialogů |
| `ViewSettings` / `OnViewSettingsChanged` | `GanttViewSettings` | nová | Hustota řádků (`GanttViewDensity.Touch` = 44 px), avatary, Today marker, téma (`Auto` sleduje `ThemeService`), WBS v titulku |
| `WorkingSchedule` / `ResourceCalendars` / `AutoSchedule` | — | — | Pracovní doba, kalendáře zdrojů, kaskádování |
| `RealtimeConnection` | `IGanttRealtimeConnection?` | `null` | SignalR aktualizace |
| `ActiveTimerTaskId` + `OnTimerStarted` / `OnTimerStopped` | — | — | Časovač úkolu |
| `Class` | `string?` | `null` | Další CSS třídy (na `.tm-gantt`) |

Kompletní povrch parametrů včetně děděných je v JSON dokumentaci (`tempo-blazor-all.json`).

#### Klávesnice a dotyk

- Treegrid má jeden roving tab stop: ↑ ↓ Home End posun, → rozbalí a vstoupí, ← sbalí a vystoupí
  na rodiče, Enter otevře panel úkolu; bar je `role="button"` (Enter / Space otevře, Esc / ← se
  vrátí na řádek).
- **Alt+↑ / Alt+↓** přesune řádek (`OnTaskReordered`) — nedragová alternativa (WCAG 2.5.7) vedle
  položek „Move up / Move down“ v kontextovém menu a v panelu úkolu.
- Dotyk: 500 ms dlouhý stisk otevře kontextové menu u prstu; tažení závislostí funguje myší, perem
  i prstem; pan časové osy je **jen myš** (prst a pero skrolují nativně). Vše jsou relace jádrového
  `pointer-drag.js`, které zavede `gantt.js` (`_content/Tempo.Blazor/js/` musí být servírováno
  celé; CSP hash musí obsahovat i `pointer-drag.js` a `pointer-gesture.js`).

#### Příklady

```razor
@* Graf měří vlastní kontejner: tablet dostane dvouřadý toolbar a sheet panelu úkolu,
   mobilní kontejner je read-mostly. LayoutMode pinujte jen pro testy. *@
<TmGantt Items="_tasks"
         DependencyItems="_deps"
         @bind-View="_view"
         SelectedTask="_selected"
         OnTaskSelected="t => _selected = t"
         OnTaskUpdated="SaveTask"
         OnDependencyAdded="AddDep"
         TaskPanelMode="GanttTaskPanelMode.Auto"
         FilterPanelMode="GanttFilterPanelMode.Auto"
         ShowQuickSearch="true"
         WorkloadPlacement="GanttWorkloadPlacement.Docked"
         Title="Projekt Aurora"
         OnExportRequested="ExportGantt"
         OnImportCompleted="ImportDone">
    <HeaderActions><TmButton Variant="ButtonVariant.Primary">Sdílet</TmButton></HeaderActions>
</TmGantt>
```

Detailní smlouva (hlavička, toolbar, pohledy, panel úkolu, dialogy, dotyk, testovací poznámky):
[docs/gantt.md](docs/gantt.md).

---

## Dashboard

### TmDashboard

Konfigurovatelný dashboard s widgety (drag & drop, resize). Podporuje více dashboardů, jejich vytváření, mazání a nastavování výchozího.

#### Funkce

- **Více dashboardů** — Přepínání mezi více dashboardy přes dropdown menu
- **Vytváření dashboardů** — Dialog pro vytvoření nového dashboardu
- **Mazání dashboardů** — Mazání s potvrzovacím dialogem (nelze smazat výchozí dashboard)
- **Výchozí dashboard** — Nastavení výchozího dashboardu pro uživatele
- **Editace názvu** — Přejmenování dashboardu v editačním režimu
- **Drag & Drop** — Přesun widgetů myší, dotykem i perem (sdílený helper `pointer-drag.js`, F5)
- **Resize** — Změna velikosti widgetů
- **Klávesnicové přesouvání** — Úchyt je tlačítko: Enter/Space zvedne a položí, šipky posunou o buňku, Shift+šipky změní velikost, Escape vrátí (F4)
- **Přeuspořádání bez dragu** — Kompaktní editační režim na tabletu/mobilu: tlačítka Move up / Move down (F4)
- **Redesign chrome (F2/F3/F7)** — Parametry `Appearance`, `Title`, `Subtitle`, `HeaderStart`, `HeaderActions`, `ShowHeader`, `ShowWidgetIcons`, `ShowWidgetDescriptions`, `WidgetHeaderActions`; responzivní hlavička, dotykové cíle ≥ 44 px, dialogy jako bottom sheet na mobilu. Detailní dokumentace: [docs/dashboard.md](dashboard.md).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-dashboard` | Kořenový kontejner |
| `tm-dashboard--edit` | Editační režim |
| `tm-dashboard-toolbar` | Toolbar |
| `tm-dashboard-toolbar-left` | Levá strana toolbaru |
| `tm-dashboard-toolbar-right` | Pravá strana toolbaru |
| `tm-dashboard-title` | Název dashboardu |
| `tm-dashboard-title-wrapper` | Obal názvu |
| `tm-dashboard-name-edit` | Editace názvu |
| `tm-dashboard-name-input` | Input názvu |
| `tm-dashboard-edit-badge` | Badge editačního režimu |
| `tm-dashboard-views` | Pohledy |
| `tm-dashboard-menu` | Menu pohledů |
| `tm-dashboard-menu-header` | Hlavička menu |
| `tm-dashboard-menu-item` | Položka menu |
| `tm-dashboard-menu-item--active` | Aktivní položka |
| `tm-dashboard-menu-default` | Viditelný popis výchozího dashboardu (★ + text) |
| `tm-dashboard-menu-default-hint` | Doplňující hint, proč výchozí nelze smazat |
| `tm-dashboard-switcher` | Přepínač dashboardů (select-like tlačítko) |
| `tm-dashboard-menu-action` | Akce položky (hvězdička, koš) |
| `tm-dashboard-menu-divider` | Oddělovač v menu |
| `tm-dashboard-grid-container` | Kontejner mřížky |
| `tm-dashboard-grid` | Mřížka widgetů |
| `tm-dashboard-grid-bg` | Pozadí mřížky |
| `tm-dashboard-grid-col` | Sloupec mřížky |
| `tm-widget` | Widget |
| `tm-widget--collapsed` | Sbalený widget |
| `tm-widget--minimized` | Minimalizovaný widget |
| `tm-widget--dragging` | Přetahovaný widget (stav z dashboard.js) |
| `tm-widget--grabbed` | Widget zvednutý klávesnicí |
| `tm-widget--highlight` | Čerstvě přidaný widget (krátké zvýraznění) |
| `tm-widget--wide` | Widget širší než polovina gridu |
| `tm-widget-header` | Hlavička widgetu |
| `tm-widget-header-left` | Levá strana hlavičky |
| `tm-widget-drag-handle` | Úchyt pro přetahování |
| `tm-widget-title` | Název widgetu |
| `tm-widget-header-actions` | Akce widgetu |
| `tm-widget-btn` | Tlačítko widgetu |
| `tm-widget-btn--danger` | Nebezpečné tlačítko |
| `tm-widget-content` | Obsah widgetu |
| `tm-widget-resize-handle` | Úchyt pro změnu velikosti |
| `tm-widget-resize-se/sw/ne/nw/e/w/s/n` | Směrové úchyty resize |
| `tm-widget-drop-preview` | Náhled přetažení |
| `tm-dashboard-empty` | Prázdný stav |
| `tm-dashboard-empty-icon` | Ikona prázdného stavu |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `DashboardId` | `string?` | `null` | ID dashboardu |
| `UserId` | `string?` | `null` | ID uživatele |
| `Class` | `string?` | `null` | Další CSS třídy |
| `Appearance` | `DashboardAppearance` | `Plain` | `Plain` = plocha na pozadí workspace, `Card` = ohraničující karta (`.tm-dashboard--framed`) |
| `Title` | `string?` | `null` | Text nadpisu (přepíše název dashboardu) |
| `Subtitle` | `string?` | `null` | Druhý řádek pod nadpisem |
| `HeaderStart` | `RenderFragment?` | `null` | Obsah hostitele na začátku hlavičky |
| `HeaderActions` | `RenderFragment?` | `null` | Akce hostitele na konci hlavičky (před tlačítkem Edit, jen view režim) |
| `ShowHeader` | `bool` | `true` | Zobrazit toolbar v view režimu (edit režim ho vždy zobrazí) |
| `ShowTitle` | `bool` | `true` | Zobrazit název |
| `ShowWidgetIcons` | `bool` | `true` | Ikona kategorie v hlavičce widgetu |
| `ShowWidgetDescriptions` | `bool` | `false` | Popis widgetu pod titulkem |
| `WidgetHeaderActions` | `RenderFragment<WidgetInstance>?` | `null` | Slot hostitele v hlavičce každého widgetu |
| `AllowEdit` | `bool` | `true` | Povolit úpravy |
| `CloseOnSelect` | `bool` | `true` | Zavřít selektor po výběru widgetu (`false` = přidávat více za sebou) |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Vynucený rozvržení režim (Auto měří šířku) |
| `InitialMode` | `TmLayoutMode` | `Desktop` | Režim před prvním měřením |
| `ResolvedLayoutChanged` | `EventCallback<TmLayoutMode>` | — | Změna vyřešeného rozvržení (nekombinovat s two-way `LayoutMode`) |
| `OnDashboardChanged` | `EventCallback<DashboardConfig>` | — | Změna aktuálního dashboardu |
| `WidgetTemplate` | `RenderFragment<WidgetInstance>?` | `null` | Šablona widgetu |

#### Lokalizační klíče

| Klíč | Výchozí text | Popis |
|------|--------------|-------|
| `TmDashboard_CreateNewDashboard` | "Create New Dashboard" | Tlačítko vytvoření |
| `TmDashboard_DashboardName` | "Dashboard Name" | Label pro název |
| `TmDashboard_DeleteDashboard` | "Delete Dashboard" | Titulek dialogu mazání |
| `TmDashboard_DeleteDashboardConfirm` | "Are you sure..." | Potvrzení mazání ({0} = název) |
| `TmDashboard_MyDashboards` | "My Dashboards" | Hlavička menu |
| `TmDashboard_SetAsDefault` | "Set as default" | Tooltip hvězdičky |
| `TmDashboard_Delete` | "Delete dashboard" | Tooltip koše |
| `TmDashboard_EditMode` | "Edit Mode" | Badge v toolbaru |
| `TmDashboard_AddWidget` | "Add Widget" | Tlačítko přidání widgetu |
| `TmDashboard_SaveChanges` | "Save Changes" | Tlačítko uložení |
| `TmDashboard_CancelEdit` | "Cancel" | Tlačítko zrušení |
| `TmDashboard_Dashboards` | "Dashboards" | Dropdown menu |
| `TmDashboard_Edit` | "Edit" | Tlačítko editace |
| `TmDashboard_NoWidgets` | "No widgets yet" | Prázdný stav |
| `TmDashboard_AddWidgets` | "Add Widgets" | Tlačítko přidání |
| `TmDashboard_DefaultDashboard` | "Default dashboard" | Tooltip hvězdičky |

#### Příklady

```razor
<TmDashboard DashboardId="main" UserId="@_userId" AllowEdit="true"
    OnDashboardChanged="SaveLayout">
    <WidgetTemplate Context="widget">
        @switch (widget.WidgetId)
        {
            case "sales-chart":
                <TmChart Type="ChartType.Line" Data="@_salesData" />
                break;
            case "recent-orders":
                <TmDataTable TItem="Order" Items="_recentOrders" ViewContext="widget-orders">
                    <TmDataTableColumn TItem="Order" Key="id" Title="#" Field="@(o => o.Id)" />
                    <TmDataTableColumn TItem="Order" Key="total" Title="Celkem" Field="@(o => o.Total)" />
                </TmDataTable>
                break;
            case "stats":
                <TmStatCard Title="Tržby" Value="@_totalRevenue" />
                break;
        }
    </WidgetTemplate>
</TmDashboard>
```

---

## Workflow

### TmStepper

Krokovací komponenta (wizard).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-stepper` | Kořenový kontejner |
| `tm-stepper--vertical` | Vertikální orientace |
| `tm-stepper--horizontal` | Horizontální orientace |
| `tm-stepper--small` | Malá velikost |
| `tm-stepper--medium` | Střední velikost |
| `tm-stepper--large` | Velká velikost |
| `tm-stepper-item` | Položka kroku |
| `tm-stepper-item--last` | Poslední krok |
| `tm-stepper-connector` | Konektor mezi kroky |
| `tm-stepper-connector-line` | Čára konektoru |
| `tm-stepper-connector-line--completed` | Dokončená čára |
| `tm-stepper-connector-line--pending` | Čekající čára |
| `tm-stepper-step` | Krok |
| `tm-stepper-step--completed` | Dokončený krok |
| `tm-stepper-step--active` | Aktivní krok |
| `tm-stepper-step--pending` | Čekající krok |
| `tm-stepper-step--clickable` | Klikatelný krok |
| `tm-stepper-indicator` | Indikátor kroku |
| `tm-stepper-number` | Číslo kroku |
| `tm-stepper-content` | Obsah kroku |
| `tm-stepper-label` | Label kroku |
| `tm-stepper-description` | Popis kroku |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Steps` | `IReadOnlyList<StepItem>` | `[]` | Kroky |
| `ActiveStep` | `int` | `0` | Aktuální krok |
| `OnStepClick` | `EventCallback<int>` | — | Klik na krok |
| `Orientation` | `StepperOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `Size` | `StepperSize` | `Medium` | `Small`, `Medium`, `Large` |
| `ShowCheckIcon` | `bool` | `true` | Ikona dokončení |
| `ShowConnectors` | `bool` | `true` | Spojovací čáry |
| `ShowDescriptions` | `bool` | `true` | Popisy kroků |
| `AllowStepClick` | `bool` | `false` | Klikání na kroky |
| `ActiveIcon` | `string?` | `null` | Ikona aktivního kroku |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmStepper Steps="_steps" ActiveStep="_currentStep"
    Orientation="StepperOrientation.Horizontal"
    AllowStepClick="true" OnStepClick="GoToStep">
</TmStepper>

<TmStepper Steps="@(new List<StepItem>
{
    new() { Title = "Osobní údaje", Description = "Jméno, email" },
    new() { Title = "Adresa", Description = "Fakturační adresa" },
    new() { Title = "Platba", Description = "Způsob platby" },
    new() { Title = "Souhrn", Description = "Kontrola objednávky" },
})"
ActiveStep="2" Orientation="StepperOrientation.Vertical" Size="StepperSize.Small" />
```

### TmWorkflowDesignerCanvas

Vizuální editor workflow stavového automatu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-wf-designer` | Kořenový kontejner |
| `tm-wf-canvas` | Canvas pro kreslení |
| `tm-wf-canvas--readonly` | Režim pouze ke čtení |
| `tm-wf-state` | Stav workflow |
| `tm-wf-state--initial` | Počáteční stav |
| `tm-wf-state--intermediate` | Mezistavový stav |
| `tm-wf-state--final` | Koncový stav |
| `tm-wf-state--selected` | Vybraný stav |
| `tm-wf-state__label` | Label stavu |
| `tm-wf-port` | Port pro přechody |
| `tm-wf-transition` | Přechod |
| `tm-wf-transition--selected` | Vybraný přechod |
| `tm-wf-transition__label` | Label přechodu |
| `tm-wf-context-menu` | Kontextové menu |
| `tm-wf-context-menu__item` | Položka kontextového menu |
| `tm-wf-context-menu__divider` | Oddělovač |
| `tm-wf-context-menu__item--danger` | Nebezpečná položka |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `DefinitionChanged` | `EventCallback<WorkflowDefinition>` | — | Změna definice |
| `ShowGrid` | `bool` | `true` | Zobrazit mřížku |
| `GridSize` | `int` | `20` | Velikost mřížky |
| `ReadOnly` | `bool` | `false` | Pouze ke čtení |
| `OnStateSelected` | `EventCallback<string>` | — | Výběr stavu |
| `OnTransitionSelected` | `EventCallback<string>` | — | Výběr přechodu |
| `SelectedStateId` | `string?` | `null` | Vybraný stav |
| `SelectedTransitionId` | `string?` | `null` | Vybraný přechod |
| `Class` | `string?` | `null` | Další CSS třídy |
| `OnZoomLevelChanged` | `EventCallback<double>` | — | Změna zoomu |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmWorkflowDesignerCanvas
    DefinitionChanged="HandleDefinitionChange"
    OnStateSelected="SelectState"
    OnTransitionSelected="SelectTransition"
    ShowGrid="true" GridSize="20" />
```

### TmWorkflowPropertiesPanel

Panel vlastností vybraného stavu/přechodu.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-wf-properties` | Kořenový kontejner |
| `tm-wf-properties__header` | Hlavička |
| `tm-wf-properties__body` | Tělo panelu |
| `tm-wf-properties__field` | Pole |
| `tm-wf-properties__label` | Label pole |
| `tm-wf-properties__input` | Input pole |
| `tm-wf-type-group` | Skupina typů |
| `tm-wf-type-option` | Volba typu |
| `tm-wf-color-swatches` | Paleta barev |
| `tm-wf-color-swatch` | Vzorek barvy |
| `tm-wf-color-swatch--selected` | Vybraná barva |
| `tm-wf-properties__from-to` | Sekce od-do |
| `tm-wf-properties__arrow` | Šipka |
| `tm-wf-properties__footer` | Patička |
| `tm-wf-properties__save` | Tlačítko uložení |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `SelectedState` | `WorkflowState?` | `null` | Vybraný stav |
| `SelectedTransition` | `WorkflowTransition?` | `null` | Vybraný přechod |
| `States` | `IReadOnlyList<WorkflowState>` | `[]` | Všechny stavy |
| `OnStateChanged` | `EventCallback<WorkflowState>` | — | Změna stavu |
| `OnTransitionChanged` | `EventCallback<WorkflowTransition>` | — | Změna přechodu |
| `ReadOnly` | `bool` | `false` | Pouze ke čtení |

### TmWorkflowToolbox

Toolbox pro workflow designer.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-wf-toolbox` | Kořenový kontejner |
| `tm-wf-toolbox__title` | Nadpis |
| `tm-wf-toolbox__section` | Sekce |
| `tm-wf-toolbox__section-title` | Nadpis sekce |
| `tm-wf-toolbox__btn` | Tlačítko |
| `tm-wf-toolbox__btn-icon` | Ikona tlačítka |
| `tm-wf-toolbox__btn-icon--initial` | Ikona počátečního stavu |
| `tm-wf-toolbox__btn-icon--intermediate` | Ikona mezistavového stavu |
| `tm-wf-toolbox__btn-icon--final` | Ikona koncového stavu |
| `tm-wf-toolbox__divider` | Oddělovač |
| `tm-wf-toolbox__btn--danger` | Nebezpečné tlačítko |
| `tm-wf-zoom-controls` | Ovládání zoomu |
| `tm-wf-zoom-btn` | Tlačítko zoomu |
| `tm-wf-zoom-level` | Zobrazení úrovně zoomu |

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `OnAddState` | `EventCallback` | — | Přidat stav |
| `OnDeleteSelected` | `EventCallback` | — | Smazat vybrané |
| `HasSelection` | `bool` | `false` | Má výběr |
| `ZoomLevel` | `double` | `1.0` | Úroveň zoomu |
| `OnZoomChanged` | `EventCallback<double>` | — | Změna zoomu |
| `OnFitToView` | `EventCallback` | — | Přizpůsobit pohled |

### TmWorkflowMinimap

Minimapa workflow.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-wf-minimap` | Kořenový kontejner |
| `tm-wf-minimap__transition` | Přechod v minimapě |
| `tm-wf-minimap__state` | Stav v minimapě |
| `tm-wf-minimap__viewport` | Viewport obdélník |

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Definition` | `WorkflowDefinition` | — | Definice workflow |
| `ViewBoxX` | `double` | `0` | X pohledu |
| `ViewBoxY` | `double` | `0` | Y pohledu |
| `ViewBoxW` | `double` | `0` | Šířka pohledu |
| `ViewBoxH` | `double` | `0` | Výška pohledu |
| `OnNavigate` | `EventCallback<(double X, double Y)>` | — | Navigace |

---

## Activity (komentáře, přílohy, rich editor)

### TmActivityLog

Kompletní panel aktivity entity (timeline + komentáře + přílohy).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-activity-log` | Kořenový kontejner |
| `tm-activity-tabs` | Záložky aktivity |
| `tm-activity-tab` | Záložka |
| `tm-activity-tab-active` | Aktivní záložka |
| `tm-tab-badge` | Badge v záložce |
| `tm-activity-content` | Obsah záložky |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `EntityId` | `string` | — | ID entity |
| `TimelineEntries` | `IEnumerable<ITimelineEntry>?` | `null` | Timeline |
| `Comments` | `IReadOnlyList<TmCommentEntry>` | `[]` | Komentáře |
| `Attachments` | `IReadOnlyList<IFileAttachment>?` | `null` | Přílohy |
| `AttachmentProvider` | `IFileAttachmentProvider?` | `null` | Provider příloh |
| `ShowTimeline` | `bool` | `true` | Zobrazit timeline |
| `ShowComments` | `bool` | `true` | Zobrazit komentáře |
| `ShowAttachments` | `bool` | `true` | Zobrazit přílohy |
| `OnCommentAdded` | `EventCallback<string>` | — | Přidání komentáře (HTML). Předává se do `TmActivityComments`; při novém komentáři až po `OnCommentSubmitted` |
| `OnCommentSubmitted` | `EventCallback<TmCommentSubmission>` | — | Nový komentář: HTML + příznak interního režimu. Log nic nefiltruje |
| `CommentSubmitHandler` | `Func<TmCommentSubmission, Task<bool>>?` | `null` | Předá se do `TmActivityComments`; když je nastavený, nahrazuje tam `OnCommentSubmitted` + `OnCommentAdded` — `false` nechá draft otevřený |
| `CommentEditHandler` | `Func<TmCommentEdit, Task<bool>>?` | `null` | Předá se do `TmActivityComments`; když je nastavený, nahrazuje tam `OnCommentEdited` — `false` nechá inline editor otevřený |
| `OnCommentDeleted` | `EventCallback<string>` | — | Smazání komentáře |
| `CommentActions` | `RenderFragment<TmCommentEntry>?` | `null` | Vlastní akce za Edit/Delete; předá se beze změny |
| `SupportsMentions` | `bool` | `false` | Našeptávač zmínek na záložce komentářů; bez `MentionProvider` zůstane vypnutý |
| `MentionProvider` | `ITmPeopleProvider?` | `null` | Zdroj lidí pro `@` |
| `ShowInternalToggle` | `bool` | `false` | Přepínač Interní v composeru. Log interní komentář neskryje |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

#### Příklady

```razor
<TmActivityLog EntityId="@_orderId"
    TimelineEntries="_timeline"
    Comments="_comments"
    Attachments="_attachments"
    AttachmentProvider="_attachmentProvider"
    OnCommentAdded="AddComment"
    OnCommentDeleted="DeleteComment" />
```

### TmActivityComments

Komentáře s přidáváním, editací a mazáním.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-comments` | Kořenový kontejner |
| `tm-comments-empty` | Prázdný stav |
| `tm-comment-list` | Seznam komentářů |
| `tm-comment-item` | Položka komentáře (`data-comment-id`, `data-internal`) |
| `tm-comment-item--internal` | Interní komentář (podbarvení + levý pruh) |
| `tm-comment-avatar` | Avatar autora |
| `tm-comment-body` | Tělo komentáře |
| `tm-comment-meta` | Metadata |
| `tm-comment-author` | Autor |
| `tm-comment-time` | Čas |
| `tm-comment-edited` | Indikátor editace |
| `tm-comment-internal-label` | Štítek interního komentáře (`IconNames.Lock` + lokalizovaný text; jen při `IsInternal`) |
| `tm-comment-badge` | Spotřebitelský štítek v `.tm-comment-meta` (`TmBadge`, `data-badge-tone`) |
| `tm-comment-content` | Obsah komentáře |
| `tm-comment-actions` | Akce (edit/delete a volitelně `CommentActions`; prázdný řádek se nevykreslí) |
| `tm-comment-actions__custom` | Obal spotřebitelského `CommentActions` (není fokusovatelný, bez kláves) |
| `tm-comment-edit-btn` | Tlačítko editace |
| `tm-comment-delete-btn` | Tlačítko smazání |
| `tm-comment-editor` | Editor komentáře |
| `tm-comment-editor--internal` | Composer v interním režimu (stejné tokeny jako interní komentář) |
| `tm-comment-internal-toggle` | Přepínač Interní v patičce composeru (jen při `ShowInternalToggle`; ne v inline editaci) |
| `tm-comment-internal-toggle-hint` | Skrytý popis přepínače (`aria-describedby`; id je per instance) |
| `tm-comment-editor-actions` | Akce editoru |
| `tm-comment-submit-btn` | Tlačítko odeslání |
| `tm-comment-cancel-btn` | Tlačítko zrušení |
| `tm-comments-add-btn` | Tlačítko přidání komentáře |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Comments` | `IReadOnlyList<TmCommentEntry>` | `[]` | Komentáře |
| `OnCommentAdded` | `EventCallback<string>` | — | Přidání (HTML). Zůstává; při novém komentáři se volá až po `OnCommentSubmitted` |
| `OnCommentSubmitted` | `EventCallback<TmCommentSubmission>` | — | Nový komentář: HTML + `IsInternal`. Pořadí: tento callback, pak `OnCommentAdded`. Editace ho nevolá |
| `OnCommentDeleted` | `EventCallback<string>` | — | Smazání |
| `OnCommentEdited` | `EventCallback<(string Id, string NewText)>` | — | Editace |
| `CommentSubmitHandler` | `Func<TmCommentSubmission, Task<bool>>?` | `null` | 2.10.0: save handler nového komentáře. Když je nastavený, nahrazuje `OnCommentSubmitted` + `OnCommentAdded`: `true` editor zavře, `false` nechá draft otevřený s textem a přepínačem (důvod selhání hlásí konzument, komponenta oznámí neuložení přes aria-live). Handler běží v událostním kontextu komponenty — chce-li konzument na selhání zobrazit vlastní UI, musí si sám zavolat `StateHasChanged` |
| `CommentEditHandler` | `Func<TmCommentEdit, Task<bool>>?` | `null` | 2.10.0: save handler inline editace (`TmCommentEdit`: `CommentId` + `Html`). Když je nastavený, nahrazuje `OnCommentEdited`: `false` nechá inline editor otevřený s upraveným textem |
| `ShowAddButton` | `bool` | `true` | Zobrazit přidávání |
| `SupportsMentions` | `bool` | `false` | Našeptávač zmínek v composeru i inline editaci; bez `MentionProvider` zůstane vypnutý |
| `MentionProvider` | `ITmPeopleProvider?` | `null` | Zdroj lidí pro `@` |
| `ShowInternalToggle` | `bool` | `false` | Přepínač Interní v composeru; po odeslání/zrušení se vrací na vypnuto |
| `CommentActions` | `RenderFragment<TmCommentEntry>?` | `null` | Vlastní akce za Edit/Delete (tlačítko i dialog dodá konzument); skryté při inline editaci daného komentáře |
| `Disabled` | `bool` | `false` | Zakáže přidávání komentářů |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmActivityAttachments

Přílohy entity s nahráváním.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-attachments` | Kořenový kontejner |
| `tm-attach-error` | Chybová zpráva |
| `tm-attach-progress` | Progress nahrávání |
| `tm-attach-progress-bar` | Progress bar |
| `tm-attach-progress-label` | Label progressu |
| `tm-attach-empty` | Prázdný stav |
| `tm-attach-list` | Seznam příloh |
| `tm-attach-item` | Položka přílohy |
| `tm-attach-icon` | Ikona přílohy |
| `tm-attach-icon-image` | Ikona obrázku |
| `tm-attach-icon-video` | Ikona videa |
| `tm-attach-icon-pdf` | Ikona PDF |
| `tm-attach-icon-word` | Ikona Word |
| `tm-attach-icon-excel` | Ikona Excel |
| `tm-attach-icon-archive` | Ikona archivu |
| `tm-attach-icon-file` | Ikona obecného souboru |
| `tm-attach-info` | Info o příloze |
| `tm-attach-name` | Název |
| `tm-attach-size` | Velikost |
| `tm-attach-uploader` | Nahrávající uživatel |
| `tm-attach-actions` | Akce |
| `tm-attach-download-link` | Odkaz ke stažení |
| `tm-attach-delete-btn` | Tlačítko smazání |
| `tm-attach-upload-zone` | Zóna pro nahrávání |
| `tm-attach-upload-label` | Label nahrávání |
| `tm-attach-browse-link` | Odkaz pro procházení |
| `tm-attach-file-input` | File input |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `EntityId` | `string` | — | ID entity |
| `Provider` | `IFileAttachmentProvider` | — | Provider |
| `Attachments` | `IReadOnlyList<IFileAttachment>` | `[]` | Přílohy |
| `AllowUpload` | `bool` | `true` | Povolit nahrávání |
| `MaxFileSizeBytes` | `long` | — | Max. velikost |
| `AcceptedFileTypes` | `string?` | `null` | Povolené typy |
| `Disabled` | `bool` | `false` | Zakáže nahrávání |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmActivityTimeline

Timeline záznamů aktivity.

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-timeline` | Kořenový kontejner |
| `tm-timeline-loading` | Stav načítání |
| `tm-timeline-empty` | Prázdný stav |
| `tm-timeline-list` | Seznam záznamů |
| `tm-timeline-item` | Položka záznamu |
| `tm-timeline-{entryType}` | Dynamická třída dle typu (comment, status-change, …) |
| `tm-timeline-connector` | Konektor mezi záznamy |
| `tm-timeline-avatar` | Avatar |
| `tm-timeline-body` | Tělo záznamu |
| `tm-timeline-meta` | Metadata |
| `tm-timeline-author` | Autor |
| `tm-timeline-time` | Čas |
| `tm-timeline-content` | Obsah |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Entries` | `IEnumerable<ITimelineEntry>` | `[]` | Záznamy |
| `Class` | `string?` | `null` | Další CSS třídy |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy |

### TmRichEditorFull

Plnohodnotný rich text editor (WYSIWYG).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-rich-editor-full` | Kořenový kontejner |
| `tm-rte-disabled` | Zakázaný stav |
| `tm-rte-editor-content-wrapper` | Obal obsahu |
| `tm-rte-editor-content` | Editovatelný obsah |
| `tm-rte-placeholder` | Placeholder |
| `tm-rte-footer` | Patička |
| `tm-rte-word-count` | Počet slov |
| `tm-rte-char-count` | Počet znaků |
| `tm-rte-char-count-over` | Překročený limit znaků |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | HTML obsah |
| `ValueChanged` | `EventCallback<string>` | — | Změna obsahu |
| `Placeholder` | `string?` | `null` | Placeholder |
| `Height` | `string` | `"300px"` | Výška |
| `MaxLength` | `int?` | `null` | Max. znaků |
| `ShowWordCount` | `bool` | `false` | Počítadlo slov |
| `SupportsMentions` | `bool` | `false` | @zmínky |
| `MentionProvider` | `IMentionDataProvider?` | `null` | Provider zmínek |
| `SupportsTokens` | `bool` | `false` | Podpora tokenů/proměnných (trigger `{{`) |
| `TokenProvider` | `ITokenDataProvider?` | `null` | Provider tokenů |
| `TokenTrigger` | `string` | `"{{"` | Trigger string pro tokeny |
| `OnTokenCreateRequested` | `EventCallback<string?>` | — | Vytvoření nového tokenu |
| `OnTokenInserted` | `EventCallback<IToken>` | — | Token vložen do editoru |
| `SupportsImages` | `bool` | `false` | Obrázky |
| `SupportsTables` | `bool` | `false` | Tabulky |
| `SupportsCodeBlocks` | `bool` | `false` | Bloky kódu |
| `SupportsBlockquotes` | `bool` | `false` | Citace |
| `IsDisabled` | `bool` | `false` | Zakázáno |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Veřejné metody

| Metoda | Popis |
|--------|-------|
| `InsertTokenAsync(string key, string? displayName)` | Programově vloží token chip do editoru |
| `Clear()` | Vymaže obsah editoru |
| `GetHtml()` | Vrátí aktuální HTML obsah |

#### Příklady

```razor
<TmRichEditorFull @bind-Value="_content" Height="400px"
    SupportsMentions="true" MentionProvider="SearchUsers"
    SupportsTokens="true" TokenProvider="_tokenProvider"
    OnTokenCreateRequested="HandleCreateToken"
    SupportsImages="true" SupportsTables="true"
    SupportsCodeBlocks="true" ShowWordCount="true"
    Placeholder="Napište článek..." />
```

#### Token systém — použití

Token systém umožňuje vkládání proměnných/placeholderů do editoru:

1. **Trigger `{{`** — uživatel napíše `{{` a zobrazí se dropdown s dostupnými tokeny
2. **Toolbar tlačítko `{x}`** — kliknutí na tlačítko v toolbaru zobrazí dropdown
3. **Filtrování** — pokračující psaní po `{{` filtruje výsledky
4. **Vytvoření nového** — volba "Vytvořit nový..." na konci dropdownu (pokud `SupportsCreation = true`)
5. **Výsledný HTML** — `<span class="tm-token" data-token-key="user.email" contenteditable="false">{{User Email}}</span>`

```csharp
// Implementace ITokenDataProvider
public class AppTokenProvider : ITokenDataProvider
{
    public bool SupportsCreation => true;

    public Task<IEnumerable<IToken>> SearchTokensAsync(string query, CancellationToken ct = default)
    {
        // Vrátit tokeny z DB nebo konfigurace
    }
}
```

### TmRichEditorSimple

Jednoduchý rich text editor (pro komentáře).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-rich-editor-simple` | Kořenový kontejner |
| `tm-rte-focused` | Stav fokusu |
| `tm-rte-disabled` | Zakázaný stav |
| `tm-rte-editor-content-wrapper` | Obal obsahu |
| `tm-rte-editor-content` | Editovatelný obsah |
| `tm-rte-placeholder` | Placeholder |
| `tm-rte-footer` | Patička |
| `tm-rte-char-count` | Počet znaků |
| `tm-rte-char-count-over` | Překročený limit znaků |

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Value` | `string` | `""` | HTML obsah |
| `ValueChanged` | `EventCallback<string>` | — | Změna |
| `Placeholder` | `string?` | `null` | Placeholder |
| `MaxLength` | `int?` | `null` | Max. znaků |
| `SupportsMentions` | `bool` | `false` | @zmínky; otevřený listbox je `role=combobox` s `aria-controls` `{editorId}-mentions` |
| `MentionProvider` | `IMentionDataProvider?` | `null` | Provider zmínek |
| `SupportsTokens` | `bool` | `false` | Podpora tokenů/proměnných |
| `TokenProvider` | `ITokenDataProvider?` | `null` | Provider tokenů |
| `TokenTrigger` | `string` | `"{{"` | Trigger string pro tokeny |
| `OnTokenCreateRequested` | `EventCallback<string?>` | — | Vytvoření nového tokenu |
| `OnTokenInserted` | `EventCallback<IToken>` | — | Token vložen do editoru |
| `IsDisabled` | `bool` | `false` | Zakázáno |
| `OnSubmit` | `EventCallback` | — | Odeslání (Ctrl+Enter) |
| `Class` | `string?` | `null` | Další CSS třídy |

#### Příklady

```razor
<TmRichEditorSimple @bind-Value="_comment"
    Placeholder="Napište komentář..."
    SupportsMentions="true" MentionProvider="SearchUsers"
    SupportsTokens="true" TokenProvider="_tokenProvider"
    OnSubmit="SubmitComment" />
```

### TokenAutocomplete (interní)

Dropdown komponenta pro výběr tokenu/proměnné. Používá se interně v TmRichEditorFull a TmRichEditorSimple.

**Automatické grupování podle Category:** Pokud alespoň jeden token má vyplněnou vlastnost `Category`, tokeny se automaticky seskupí do sekcí se sticky section headers. Pokud žádný token nemá `Category`, zobrazí se flat list s category badge u každého tokenu (zpětná kompatibilita).

#### CSS třídy

| Třída | Popis |
|-------|-------|
| `tm-rte-token-dropdown` | Kořenový dropdown kontejner |
| `tm-rte-token-section-header` | Hlavička sekce kategorie (uppercase, sticky, muted bg) |
| `tm-rte-token-item` | Položka tokenu |
| `tm-rte-token-highlighted` | Zvýrazněná položka |
| `tm-rte-token-key` | Klíč tokenu (monospace) |
| `tm-rte-token-description` | Popis tokenu |
| `tm-rte-token-category` | Badge kategorie (pouze v flat režimu bez grupování) |
| `tm-rte-token-empty` | Prázdný stav |
| `tm-rte-token-separator` | Oddělovač |
| `tm-rte-token-create` | Položka "Vytvořit nový" |
| `tm-rte-token-create-icon` | Ikona + u vytvoření |
| `tm-token` | Token chip v editoru (amber/warning barvy) |

### Abstrakce (Tempo.Blazor.Abstractions)

#### IToken

```csharp
public interface IToken
{
    string Key { get; }
    string DisplayName { get; }
    string? Description { get; }
    string? Category { get; }
}
```

#### ITokenDataProvider

```csharp
public interface ITokenDataProvider
{
    Task<IEnumerable<IToken>> SearchTokensAsync(string query, CancellationToken ct = default);
    bool SupportsCreation { get; }
}
```

---

## AI Tools

### TmAIPrompt

Chat-style AI prompt komponenta s rychlými akčními příkazy, zobrazením výstupu, kopírováním a hodnocením uživatelem. Komponenta je čistě prezentační — veškerou AI logiku (volání API, streaming, atd.) řeší konzumentská aplikace přes callbacky.

#### Parametry

| Parametr | Typ | Popis |
|----------|-----|-------|
| `Commands` | `IReadOnlyList<AIPromptCommand>` | Seznam rychlých akčních příkazů zobrazených nad vstupem |
| `Output` | `AIPromptOutput?` | Aktuální výstup / odpověď k zobrazení |
| `Placeholder` | `string?` | Placeholder text pro textarea vstup |
| `Disabled` | `bool` | Zda je vstup zakázán |
| `Class` | `string?` | Dodatečné CSS třídy pro kořenový element |
| `OnPromptSubmit` | `EventCallback<string>` | Vyvoláno při odeslání promptu (Enter nebo tlačítko) |
| `OnCommandClick` | `EventCallback<AIPromptCommand>` | Vyvoláno při kliknutí na příkazový button |
| `OnOutputCopy` | `EventCallback<AIPromptOutput>` | Vyvoláno při kliknutí na kopírovat |
| `OnOutputRate` | `EventCallback<(AIPromptOutput, bool?)>` | Vyvoláno při hodnocení (true = pozitivní, false = negativní) |

#### Modely

**AIPromptCommand**
```csharp
public sealed record AIPromptCommand
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Icon { get; init; }
    public string? Description { get; init; }
    public bool IsDisabled { get; init; }
}
```

**AIPromptOutput**
```csharp
public sealed record AIPromptOutput
{
    public string Id { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public AIPromptOutputFormat Format { get; init; } = AIPromptOutputFormat.Text;
    public bool IsLoading { get; init; }
    public bool? Rating { get; init; }
    public string? Title { get; init; }
}

public enum AIPromptOutputFormat { Text, Markdown, Code }
```

#### Příklady použití

```razor
<!-- Základní použití s příkazy -->
<TmAIPrompt Commands="_commands"
            Output="_output"
            OnPromptSubmit="HandleSubmit"
            OnCommandClick="HandleCommand"
            OnOutputRate="HandleRate" />

@code {
    private List<AIPromptCommand> _commands = new()
    {
        new("summarize", "Summarize", "list", "Summarize content"),
        new("translate", "Translate", "language", "Translate text"),
    };

    private AIPromptOutput? _output;

    private async Task HandleSubmit(string prompt)
    {
        _output = new AIPromptOutput(Guid.NewGuid().ToString(), "", isLoading: true, title: prompt);
        // volání AI backendu...
        _output = new AIPromptOutput(Guid.NewGuid().ToString(), "AI response", title: prompt);
    }

    private void HandleRate((AIPromptOutput Output, bool? Rating) args)
    {
        _output = args.Output with { Rating = args.Rating };
    }
}
```

#### Vlastnosti

- **Rychlé příkazy** — horizontální řada pill tlačítek nad vstupem
- **Enter pro odeslání** — Shift+Enter pro nový řádek
- **Formáty výstupu** — Text, Markdown, Code
- **Loading stav** — spinner s lokalizovaným textem
- **Kopírování** — přes `navigator.cliplet` JS interop
- **Hodnocení** — thumbs up / thumbs down s vizuální zpětnou vazbou
- **Plně lokalizováno** — všechny texty přes `ITmLocalizer`
- **Dark mode** — plná podpora přes CSS custom properties

---

## Podpisové komponenty

Komponenty pro tvorbu DocuSeal-like podpisového workflow: návrh PDF šablony, editace polí, role příjemců, podpisový běh, sdílení odkazu, verifikace PDF a auditní stopa. Všechny komponenty jsou lokalizované přes `ITmLocalizer` a používají tokeny `--tm-*`.

### Přehled komponent

| Komponenta | Účel | Provider-agnostic |
|------------|------|-------------------|
| `TmDocumentPageViewer` | Zobrazení jedné stránky dokumentu s overlay slotem, volitelným toolbarem a zoomem. | Ano |
| `TmSigningFieldOverlay` | Interaktivní pole nad dokumentem, výběr, stav validace a resize handles. | Ano |
| `TmSignatureCapture` | Podpis kreslením, psaným textem nebo uploadem. Vyžaduje JS soubor níže. | Ano |
| `TmConditionBuilder` | Pravidla viditelnosti/povinnosti polí. | Ano |
| `TmFormulaBuilder` | Editor výpočtových výrazů pro signing pole. | Ano |
| `TmRecipientRoleEditor` | Role příjemců, pořadí, volitelné role a invitation rules. | Ano |
| `TmSigningFieldEditorPanel` | Detailní editor vybraného podpisového pole. | Ano |
| `TmPdfTemplateDesigner` | Návrh PDF šablon se stránkováním, zoomem, kreslením, výběrem, resize a kontextovým menu. | Ano |
| `TmSigningTextStep`, `TmSigningNumberStep`, `TmSigningDateStep`, `TmSigningChoiceStep`, `TmSigningAttachmentStep`, `TmSigningPhoneStep`, `TmSigningExternalStep` | Krokové editory jednotlivých typů polí. | Ano |
| `TmSigningFormRunner` | End-user podpisový průchod dokumentem s autosave, validací a mobile panelem. | Ano |
| `TmSigningCompletionPanel` | Dokončovací obrazovka po podpisu nebo čekání na další příjemce. | Ano |
| `TmSubmissionStatusTimeline` | Timeline lifecycle eventů submissionu. | Ano |
| `TmShareLinkPanel` | Veřejný signing link, copy buttony, QR kód, embed code a enable toggle. | Ano |
| `TmPdfSignatureVerification` | Provider-agnostic vykreslení stavů ověření PDF a podpisů. | Ano |
| `TmAuditTrailViewer` | Auditní dokumenty, checksumy, identita signerů, síťové údaje a audit PDF. | Ano |

### Základní příklad šablony

```razor
<TmPdfTemplateDesigner Documents="_pages"
                       Fields="_fields"
                       FieldsChanged="fields => _fields = fields"
                       SubmitterRoles="_roles"
                       ViewMode="DocumentPageViewMode.SinglePage"
                       Scale="1.0" />

@code {
    private IReadOnlyList<SigningDocumentPage> _pages =
    [
        new()
        {
            AttachmentUuid = "nda",
            PageIndex = 0,
            Width = 612,
            Height = 792,
            Label = "Page 1",
            ImageUrl = "/documents/nda-page-1.png"
        }
    ];

    private IReadOnlyList<SigningField> _fields = [];

    private readonly IReadOnlyList<SigningSubmitterRole> _roles =
    [
        new() { Uuid = "signer", Name = "Signer" }
    ];
}
```

Souřadnice polí zůstávají normalizované vůči stránce (`0..1`). Zoom a režim zobrazení mění jen vizuální měřítko, takže uložené `X`, `Y`, `Width` a `Height` se při přiblížení nebo oddálení nepřepočítávají.

### Komentáře nad dokumentem

`TmDocumentPageViewer` může volitelně vykreslit komentářovou vrstvu nad stránkou. Ve výchozím stavu je vypnutá, takže viewer bez comments parametrů se chová stejně jako dřív. Zapnutí se dělá přes `CommentsEnabled`; režim `DocumentCommentMode.Comment` dovolí kliknutím vytvořit bodový komentář a tažením plošný komentář.

```razor
<TmDocumentPageViewer Page="_page"
                      ShowToolbar="true"
                      CommentsEnabled="true"
                      CommentMode="_commentMode"
                      CommentModeChanged="mode => _commentMode = mode"
                      CommentThreads="_threads"
                      SelectedCommentThreadId="_selectedThreadId"
                      SelectedCommentThreadIdChanged="id => _selectedThreadId = id"
                      CurrentUserId="_currentUserId"
                      MentionUsers="_mentionUsers"
                      OnCommentThreadCreateRequested="CreateThreadAsync"
                      OnCommentReplyRequested="AddReplyAsync"
                      OnCommentResolveRequested="ResolveThreadAsync"
                      OnCommentReopenRequested="ReopenThreadAsync" />
```

Komentáře jsou provider-agnostic modely v `Tempo.Blazor.Abstractions`. Komponenta pouze emituje požadavky (`DocumentCommentThreadCreateRequest`, `DocumentCommentReplyRequest`, `DocumentCommentThreadStatusRequest`, edit/delete/reaction payloady); hostitelská aplikace rozhoduje o uložení, notifikacích, oprávněních a synchronizaci více uživatelů. Pro vlastní vzhled lze nahradit markery přes `CommentMarkerTemplate` a celý pravý panel přes `CommentThreadPanelTemplate`.

Kotvy mohou být bodové, oblastní nebo celostránkové. Bodový komentář používá `DocumentCommentAnchor.Point(pageNumber, x, y)`, oblastní komentář používá `DocumentCommentAnchor.Area(pageNumber, x, y, width, height)` a širokou poznámku k celé stránce reprezentuje `DocumentCommentAnchor.Page(pageNumber)`. Souřadnice jsou normalizované vůči stránce, tedy `0..1`, stejně jako podpisová pole.

Composer podporuje klikací i klávesové mentiony přes `@`, ukládá stabilní `UserId` do payloadu a při mention změně emituje `OnCommentMentionedUsersChanged`. Emoji reakce jsou vykreslené jako seskupené hodnoty s počtem uživatelů; klik na reakci nebo výběr z malého pickeru emituje `OnCommentReactionToggled`. Prázdné reakce hostitelská aplikace obvykle odstraní ze svého stavu.

### Podpisový průchod

```razor
<TmSigningFormRunner Pages="_pages"
                     Fields="_fields"
                     Values="_values"
                     ValuesChanged="values => _values = values"
                     Culture="_signingCulture"
                     FallbackCulture="en-US"
                     SupportedCultures="_supportedCultures"
                     ShowLanguageSelector="true"
                     OnLocalizationSnapshotChanged="snapshot => _auditSnapshot = snapshot"
                     OnComplete="CompleteSigningAsync" />

@code {
    private string? _signingCulture = "cs-CZ";
    private readonly IReadOnlyList<string> _supportedCultures = ["cs-CZ", "en-US"];
    private SigningSubmissionLocalizationSnapshot? _auditSnapshot;

    private IReadOnlyDictionary<string, object?> _values =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    private Task CompleteSigningAsync(IReadOnlyDictionary<string, object?> values)
    {
        // Persist values in the API/application layer.
        return Task.CompletedTask;
    }
}
```

### Vícejazyčná podpisová vrstva

Texty polí se ukládají vedle stabilních identifikátorů. UI popisek se překládá podle `Culture`, ale uložené hodnoty, option `Uuid`, field `Uuid`, formule a podmínky zůstávají stabilní a jazykově nezávislé.

```csharp
var field = new SigningField
{
    Uuid = "signer-name",
    Name = "Signer name",
    Labels = new SigningLocalizedText
    {
        Default = "Jméno podepisujícího",
        Translations =
        {
            ["en-US"] = "Signer name",
            ["cs-CZ"] = "Jméno podepisujícího"
        }
    },
    Placeholders = new SigningLocalizedText
    {
        Default = "Jan Novák",
        Translations = { ["en-US"] = "Alex Johnson" }
    }
};
```

Options mají překládaný label, ale submit/autosave hodnota má zůstat stabilní:

```csharp
field.Options =
[
    new SigningFieldOption
    {
        Uuid = "delivery-email",
        Value = "email",
        Labels = new SigningLocalizedText
        {
            Default = "E-mail",
            Translations = { ["en-US"] = "Email" }
        }
    }
];
```

PDF obsah se automaticky nepřekládá. Překládá se pouze podpisová vrstva, editor, validace, options a pomocné UI texty. Pokud má dokument existovat ve více jazycích, použijte buď více PDF šablon, nebo explicitně evidujte jazyk původního PDF a jazyk podpisové vrstvy.

`TmSigningFormRunner` při změně jazyka vyvolá `OnLocalizationSnapshotChanged`. Snapshot doporučujeme uložit do auditu spolu s `Culture`, `FallbackCulture`, vyřešenými labely, options a informací, zda byl PDF obsah přeložen. Díky tomu později doložíte, co podepisující v konkrétním jazyce viděl.

Legacy vlastnosti `Name`, `Title`, `Description`, `Option.Value` a `Validation.Message` zůstávají fallbackem. Migrace tedy může být postupná: nejprve ponechat stávající texty a následně doplňovat `SigningLocalizedText`.

Formule a podmínky nikdy nestavte na přeložených popiscích. Používejte stabilní `FieldUuid`, `Option.Uuid` a tokeny typu `{{field-uuid}}`; změna jazyka pak nesmí změnit význam pravidla ani uložené hodnoty.

### Dokončení, sdílení a audit

```razor
<TmSigningCompletionPanel DownloadUrl="@_signedPdfUrl"
                          OnSendCopy="SendCopyAsync" />

<TmShareLinkPanel Link="@_publicSigningUrl"
                  EmbedCode="@_embedCode"
                  Enabled="@_shareEnabled"
                  EnabledChanged="enabled => _shareEnabled = enabled" />

<TmSubmissionStatusTimeline Events="_statusEvents" />

<TmPdfSignatureVerification Result="_verification"
                            OnVerifyRequested="VerifyPdfAsync" />

<TmAuditTrailViewer Trail="_auditTrail" />
```

### DTO/modely

Signing modely jsou v `Tempo.Blazor.Abstractions`, aby je mohlo referencovat API bez závislosti na Blazoru:

- `SigningDocumentPage`, `SigningField`, `SigningFieldArea`, `SigningFieldOption`, `SigningFieldValidation`, `SigningFieldPreferences`
- `SigningSubmitterRole`, `SigningAttachment`
- `SigningConditionAction`, `SigningConditionOperation`, `SigningFieldCondition`
- `SigningStepItem`, `SigningStepOverlayItem`, `SigningStepPlan`, `SigningStepPlanner`
- `SigningFormulaHelper`, `SigningFormulaResult`
- `SigningSubmissionStatusEvent`, `SigningSubmissionStatusEventType`
- `SigningPdfVerificationResult`, `SigningPdfVerificationStatus`, `SigningPdfSignatureInfo`
- `SigningAuditTrail`, `SigningAuditTrailDocument`, `SigningAuditTrailSigner`, `SigningAuditTrailEvent`
- `DocumentCommentThread`, `DocumentComment`, `DocumentCommentAnchor`, `DocumentCommentUser`, `DocumentCommentMention`, `DocumentCommentReaction`

### Required JS soubory

`TmSignatureCapture` používá canvas/file interop a vyžaduje:

```html
<script src="_content/Tempo.Blazor/js/signature-capture.js"></script>
```

`TmPdfTemplateDesigner`, `TmSigningFormRunner`, `TmDocumentPageViewer`, produktové panely a signing step komponenty jsou provider-agnostic. Kroky runneru jsou `TmTextInput`, `TmTextArea`, `TmSelect`, `TmCheckbox`, `TmRadioGroup`, `TmFileDropZone`; **výjimka je datum** — nativní `<input type="date">`. Mobilní panel runneru je `TmDrawer` bottom sheet (pásma 640 / 1024). Runner vždy zapíná `EnablePinchZoom`. `DefaultSignatureMode` (`Auto` = Draw na hrubém ukazateli) rozhoduje jen když šablona režim neřekne. Aktivní kroky (telefon / příloha / externí) se dokončí až po potvrzení hostitelem — externí jen na hostem zapsané `true`. Přílohu čte host uvnitř callbacku (limit SignalR). Designer měří vlastní kontejner (`LayoutMode`, prahy 768 / 1200). Inspektor vždy ukazuje geometrii; samostatný panel má `ShowGeometry` default false. Barva role 6 je `#a16207` (light) / `#facc15` (dark). Plný kontrakt: [docs/signing.md](docs/signing.md).

`TmPdfTemplateDesigner` načítá `pdf-template-designer.js` a `pdf-template-designer-pointer.js` (a přes něj `pointer-drag.js`). `TmSigningFormRunner` načítá `signing-runner.js` (`pointer-gesture.js`). `TmRecipientRoleEditor`, `TmConditionBuilder` a `TmFormulaBuilder` sdílejí `signing-editor.js` — `formula-builder.js` neexistuje. Signing ES moduly nepotřebují `<script>`. CSP: 4 Signing moduly + `pointer-drag.js`, `pointer-gesture.js`, `signature-capture.js` (žádný `eval`). `_content/Tempo.Blazor/js/` musí být servírován. Hostitelská aplikace typicky jen načte CSS:

```html
<link href="_content/Tempo.Blazor/css/tempo-blazor.css" rel="stylesheet" />
```

### TmDocumentEditor — rozložení, hlavička, panely a režimy plochy

Chrome editoru (ribbon, plovoucí panely, dialogy, inspektor, stavový řádek) je přestavěno nad jádrovými primitivy; plátno (canvas engine) se nemění. Závazný popis je v [docs/document-editor-developer-guide.md](docs/document-editor-developer-guide.md), tablet / telefon v [docs/document-editor-tablet-mobile.md](docs/document-editor-tablet-mobile.md).

| Téma | Kontrakt |
|------|----------|
| `LayoutMode` (`TmLayoutMode`, výchozí `Auto`) | Editor se rozloží podle SVÉHO kontejneru (640 / 1024 px), ne viewportu; `Desktop` / `Tablet` / `Mobile` rozložení připnou. Výsledek je `data-layout` na `.tm-document-editor` a regiony `[data-region="nav|doc|inspector"]`. |
| Hlavička a sloty | `ShowHeader`, `Title`, `Subtitle`; editor nemá „Zpět“ ani „Sdílet“ — `HeaderStart` / `HeaderActions` jsou sloty hostitele (na telefonu za kebabem). |
| Ribbon | Jeden řádek ikon na jádrovém `TmToolbar` s prioritním overflow; `data-command`, `data-testid` a `data-priority` (`primary` / `secondary` / `overflowonly`) jsou stabilní kontrakt, hostitelé nikdy nesahají do DOM skupin. |
| Inspektor | Desktop: ukotvený, textové záložky; objekt (obrázek / tabulka) a Najít a nahradit jsou jeho kontext. Tablet: jeden boční sheet nad dokumentem. Telefon: spodní sheety. `TmDocumentRevisionPanel.PreviewResolver` dodává text revize z dokumentu. |
| Režimy plochy | Náhled tisku (`openPrintPreview`) a porovnání (`TmDocumentDiffViewer`, `DiffViewMode.SideBySide` / `Unified`, `Compact` pro telefon) nahrazují plochu dokumentu; canvas zůstává jeden. |
| Telefon (rozhodnutí G2) | Čtení a lehké úpravy: bez Math / Layout / References, bez porovnání se zdroji a správy stylů; akční lišta jádra `TmMobileActionBar` (Komentáře, Náhled tisku, Uložit, Více). |

### Most TmDocumentEditor → Signing

`TmDocumentEditor` (canvas engine, `RenderEngine="CanvasEnginePreview"`) umí sloužit jako autor podpisových
šablon: smlouvu napíšete v editoru a její stránky / pole rovnou předáte do `TmPdfTemplateDesigner`
a `TmSigningFormRunner`. Most je čistě v Abstractions modelech (`SigningField`, `SigningFieldArea`,
`SigningDocumentPage`, `SigningSubmitterRole`) — žádná nová UI komponenta.

| API na `TmDocumentEditor` | Popis |
|---|---|
| `Task<IReadOnlyList<DocumentPageImage>> ExportPageImagesAsync(DocumentPageImageExportOptions?)` | Vyrenderuje každou stránku dokumentu do bitmapu (PNG/JPEG data URL). `Scale` 1–3 (výchozí 2). Funguje i pro virtualizované stránky. Vyžaduje canvas engine. |
| `Task<IReadOnlyList<SigningField>> GetSigningFieldsAsync(string attachmentUuid)` | Vrátí inline podpisová pole s **areas odvozenými z layoutu** (pole v těle = 1 area, v hlavičce/patičce = 1 per stránka). `attachmentUuid` se zapíše do každé area. |
| `Task InsertSigningFieldAsync(SigningField field)` | Vloží podpisové pole na aktuální caret (tělo i hlavička/patička). |
| `Task EnterHeaderFooterAsync(string type)` | Přepne caret do hlavičky/patičky (`"header"`/`"footer"`) — následný insert vytvoří pole opakované na každé stránce. |
| `[Parameter] IReadOnlyList<SigningSubmitterRole> SigningRoles` | Role podepisujících — barví inline pole a aktivuje toolbar skupinu „Podpisová pole". |
| `[Parameter] EventCallback<IReadOnlyList<SigningField>> SigningFieldsChanged` | Vyvoláno po vložení/úpravě/odebrání pole. |

`DocumentPageImage.ToSigningDocumentPages(attachmentUuid, labelFactory?)` a `IEnumerable<DocumentSigningFieldDescriptor>.ToSigningFields(attachmentUuid)` převedou výstup do signing modelů.

**Toolbar:** se nastavenými `SigningRoles` přibude na Insert tabu skupina „Podpisová pole" s tlačítkem pro
vložení podpisu (jinak skupina nevznikne). **Properties popover:** při výběru pole se zobrazí editace
labelu / required / role + odznak „opakuje se na každé stránce" pro pole v hlavičce/patičce.

Pole se přelévá s textem jako atomický inline box; **areas se nikdy neukládají, vždy se derivují z layoutu**
(jedno pole v patičce = jedna hodnota „orazítkovaná" na každou stránku — `SigningStepPlanner` to řeší jako
jeden krok). Export do DOCX/HTML/ODT/Markdown pole degraduje na placeholder `⟦Pole: {label} ({role})⟧`.
Demo: `/signing-from-editor` (Demo.SharedUI).

```razor
<TmDocumentEditor @ref="_editor" DocumentId="contract" Provider="@_provider"
                  SigningRoles="@_roles" SigningFieldsChanged="OnFieldsChanged" />

@* po úpravách dokumentu: *@
var pages  = (await _editor.ExportPageImagesAsync()).ToSigningDocumentPages("export", n => $"Strana {n}");
var fields = await _editor.GetSigningFieldsAsync("export");
@* pages + fields → TmSigningFormRunner / TmPdfTemplateDesigner *@
```

### PDF export (`IDocumentPdfExportProvider` + `TempoDocumentPdfRenderer`)

Editor exportuje do PDF přes provider boundary `IDocumentPdfExportProvider` (Abstractions).
Od v2.4 nese `DocumentPdfExportRequest` navíc **`LayoutSnapshotJson`** (string?, aditivní):
canvas layout snapshot (schema v1) zachycený interopem `getLayoutSnapshotJson` v okamžiku
exportu — page-indexovaný seznam print primitiv (`text` / `rect` / `line` / `image` / `path`),
přesně těch, které editor vykreslil. Starší provideři pole ignorují a fungují beze změn.

Produkční renderer **`Tempo.Blazor.DocumentFormats.Pdf.TempoDocumentPdfRenderer`** snapshot
překládá 1:1 do Skia PDF backendu (`Tempo.Reporting.Engine`): výstupem je vektorové PDF
s prohledávatelnou textovou vrstvou, embedovanými a subsetovanými fonty, obrázky, tabulkami
a hlavičkami/patičkami — **lámání řádků i stránek je identické s editorem (WYSIWYG parita
konstrukcí)**. Bez snapshotu vyhazuje `ArgumentException` (kontrakt); fallback bez parity je
věcí hostitele.

| API | Popis |
|---|---|
| `DocumentPdfExportRequest.LayoutSnapshotJson` | Canvas layout snapshot (schema v1); `null` = starý kontrakt. |
| `TmDocumentCanvasEngineHost.RequestLayoutSnapshotJsonAsync()` | Vrátí snapshot živého display listu (null před mountem). |
| `CanvasExportBridge.ExportPdfAsync(..., layoutSnapshotProvider, ct)` | Overload — připojí snapshot do requestu (starý overload zachován). |
| `TempoDocumentPdfRenderer.Render(DocumentPdfExportRequest)` | Snapshot → vektorové PDF (bytes). |
| `TempoDocumentPdfRenderer.TranslateLayoutSnapshot(json)` | Snapshot → `ReportSnapshot` (testovatelný mezikrok parity). |
| `TempoDocumentPdfRendererOptions` | `Fonts` (`ReportPdfFontFace` — family/weight/style/bytes pro deterministický embedding), `DefaultFontFamily`. |

```csharp
// server-side provider (viz DemoDocumentPdfExportProvider v Demo.Api):
public sealed class MyPdfExportProvider : IDocumentPdfExportProvider
{
    private readonly TempoDocumentPdfRenderer _renderer = new();

    public Task<DocumentPdfExportResult> ExportPdfAsync(DocumentPdfExportRequest request, CancellationToken ct = default)
        => Task.FromResult(new DocumentPdfExportResult
        {
            Content = _renderer.Render(request),   // request.LayoutSnapshotJson dodá TmDocumentEditor sám
            FileName = $"{request.DocumentId}.pdf"
        });
}
```

Omezení v1: matematické rovnice se tisknou jako linearizovaný text na správné pozici
(vizuální math layout zatím jen na canvasu); watermarky, tab leadery a tvary se překládají
na nejbližší print primitivum. Demo: export v `/document-editor`, prohlížení exportu
`/pdf-viewer?url=…/api/document-editor/{id}/export/pdf/last`.

### Redline export porovnání (`DocumentRedlineBuilder` + `DocumentRedlineDocxExporter`)

Dialog porovnání (`TmDocumentCompareDialog`) nabídne u výsledku se změnami tlačítko
**„Exportovat redline (DOCX)"** (`OnExportRedline` — nový aditivní parametr; bez napojení
se tlačítko nerenderuje). Editor výsledek převede builderem na běžný dokument se
sledovanými změnami a odešle ho přes `IDocumentFormatProvider` — výstupem je DOCX
s reálnými `w:ins`/`w:del` (autor + datum), který Word i zpětný import čtou jako revize.

| API | Popis |
|---|---|
| `DocumentRedlineBuilder.Build(DocumentCompareResult, DocumentRedlineOptions?)` | Diff → dokument s revizemi: word-level segmenty jako insertion/deletion runy, přidané/odebrané bloky celoblokové (odebrané vpletené zpět na původní pozici), formátovací změny jako Formatting revize. Deterministické při fixním `Timestamp`. (Abstractions — běží i ve WASM.) |
| `DocumentRedlineDocxExporter.ExportAsync(result, options?, ct)` | Builder + standardní DOCX exportér → bytes s w:ins/w:del. (DocumentFormats, server.) |
| `TmDocumentCompareDialog.OnExportRedline` | `EventCallback<DocumentCompareResult>` — zobrazí exportní tlačítko a předá výsledek hostu. |

**Vodoznak v PDF:** `DocumentWatermarkOptions` (PageBackground.Watermark — text/obrázek,
diagonála, opacita, barva) se tiskne na každou stránku exportu shodně s canvasem: print
snapshot překládá `watermarkText` na rotovaný text vycentrovaný na střed stránky s alfou
kombinovanou z barvy × opacity (bez roztažení glyfů) a `watermarkImage` přes `imageUrl`.
**Forenzní varianta:** `DocumentPdfExportOptions.ForensicWatermark`
(`DocumentPdfForensicWatermarkOptions` — jméno + čas + IP, opacita, rotace) orazítkuje
každou stránku diagonálním údajem `jméno • čas UTC • IP`; editor má aditivní parametr
`TmDocumentEditor.PdfForensicWatermark` (jméno defaultuje z `Author`) a host má IP + čas
doplnit na serveru (viz POST export endpoint v Demo.Api — klient je nemůže podvrhnout).
Renderer vystavuje `TempoDocumentPdfRenderer.BuildReportSnapshot(request)` pro inspekci
přesně toho, co se vykreslí.

### Headless dokumentový runtime (`TempoDocumentService`, server-side)

Balíček `Tempo.Blazor.DocumentFormats` umí dokument vyrenderovat **bez prohlížeče** — stejný
JS layoutový řetěz, kterým kreslí canvas editor, běží na serveru v pooled Jint enginech
(embedded bundle, drift-gate proti `.mjs` zdrojům) a text měří z předpočítaných Skia advance
tabulek ze STEJNÝCH font bytes, které PDF embeduje (WYSIWYG parita konstrukcí).

| API | Popis |
|---|---|
| `ITempoDocumentService.RenderPdfAsync(request, ct)` | Fasáda: assembly (tokenValues → IF/ELSE, REPEAT, výpočty) → headless layout → vektorové PDF. Vrací `TempoDocumentPdfResult` (PDF, pageCount, layout snapshot JSON, forenzní timestamp). |
| `ITempoDocumentService.RenderPageImagesAsync(request, dpi, ct)` | Per-page PNG náhledy přes Skia raster (96 dpi = CSS pixely; 192 = 2×) — vizuální zpětná vazba pro agenty a preview tooling. |
| `TempoDocumentRenderRequest` | `Document` (šablona/dokument), `TokenValues?` (null = bez assembly), `Options` (page setup, review mode, watermark + forensic), `Fonts` (povinné pro WYSIWYG), `FileName`. |
| `ITempoDocumentLayoutService.GenerateLayoutSnapshotJson(document, pageSetup?, fonts, reviewMode)` | Nižší vrstva: layout snapshot schema v1 (kontrakt `DocumentPdfExportRequest.LayoutSnapshotJson`). Fail-closed: neznámý font/glyf → `TempoDocumentLayoutException` s diagnostikou. |
| `TempoFontAdvanceTableExtractor` | Skia advance tabulky z `ReportPdfFontFace` bytes (thread-safe lazy cache per face). |
| `AddTempoDocumentServices()` / `AddTempoDocumentLayout()` | DI registrace fasády resp. samotného layoutu (idempotentní singletony; fasáda respektuje registrovaný `TimeProvider` — deterministické `TODAY()/DATEADD` i forenzní razítko). |

```csharp
services.AddTempoDocumentServices();

var result = await documentService.RenderPdfAsync(new TempoDocumentRenderRequest
{
    Document = template,                       // šablona s IF/REPEAT/výpočty
    TokenValues = tokens,                      // dataset (scalars + Rows pro REPEAT)
    Fonts = fonts,                             // stejné ReportPdfFontFace, které PDF embeduje
    Options = new() { ForensicWatermark = new() { UserName = user, IpAddress = ip } },
});
var previews = await documentService.RenderPageImagesAsync(request, dpi: 192);
```

Demo: `POST /api/document-editor/assembly/render` (Demo.Api) — dataset → PDF nebo PNG
náhledy čistě server-side; snapshot-less exporty dokumentů jedou stejnou cestou
(`DemoDocumentPdfExportProvider`).

### Kolaborace ve větším nasazení (`IDocumentCollaborationBackplane`)

Pro multi-server nasazení fan-outuje backplane operační dávky a kurzory mezi instancemi:

| API | Popis |
|---|---|
| `IDocumentCollaborationBackplane` | `PublishAsync(message)` + `SubscribeAsync(documentId, handler)`; zpráva = `DocumentCollaborationBackplaneMessage` (documentId, sourceInstanceId pro potlačení echa, batch/cursor payload). |
| `InMemoryDocumentCollaborationBackplane` | In-process implementace (testy, single-process multi-instance). |
| `RedisDocumentCollaborationBackplane` (Tempo.Blazor.Collaboration) | Redis pub/sub, kanál `tm:doc-collab:{documentId}`; `ConnectAsync("localhost:6379")` nebo nad existujícím `IConnectionMultiplexer`. |
| `BackplaneDocumentCollaborationProvider` | Nadstavba `InMemoryDocumentCollaborationProvider`: broadcast publikuje do backplane, remote dávky/kurzory ingestuje pod lokální sekvencí. Konzistence napříč replikami = pořadí `DocumentOperationConflictResolver` dle logických timestampů, ne serverové sekvence. |

Konfliktní rezoluce nově pokrývá i formátovací a objektové operace: rozsahy inline marků se
transformují proti souběžným insert/delete (posun/oříznutí/zahození), `MoveDrawingObject`
a `UpdateBlock` řeší last-write-wins per objekt/blok, rozhodnutí o revizích
(Accept/Reject) first-decision-wins. Vlastnosti ověřeny property testy (permutační
invariance + konvergence po aplikaci) a zátěžovým testem: 20 souběžných editorů,
1000 operací přes 2 instance → identický dokument na obou replikách. In-memory provider
je nyní thread-safe (souběžné broadcasty dřív korumpovaly interní slovníky).

### Document assembly (`DocumentAssemblyService` — podmínky, opakování, výpočty)

Šablony umí podmíněné bloky, opakující se sekce a výpočtové tokeny; vše jede na existujících
modelech (block-scope content control + `Metadata`, `TokenRun`), takže **DOCX round-trip
je bezeztrátový** (SDT JSON payload) a canvas je zobrazuje existujícím chrome (alias
„IF …" / „REPEAT …" v design módu = vizuální označení).

| API | Popis |
|---|---|
| `DocumentAssemblyMetadata.CreateConditionalBlock(branch, expression, groupId)` | Vytvoří větev IF/ELSEIF/ELSE řetězce (`branch` = "if"/"elseif"/"else"; řetězec spojuje `groupId`; po sobě jdoucí bloky). |
| `DocumentAssemblyMetadata.CreateRepeatingSection(bindTokenKey)` | Opakující se sekce nad kolekcí (`DocumentTokenValue.Rows` — list slovníků sloupec→hodnota). |
| `TokenRun.Expression` | Výpočtový token — místo lookupu podle `Key` se vyhodnotí výraz. |
| `DocumentAssemblyExpression.Evaluate(expr, ctx)` | Čistý evaluátor: aritmetika, porovnání, `&&`/`||`/`!`, `SUM(rows,'col')`, `COUNT(rows)`, `CURRENCY(x,'cs-CZ','CZK')`, `FORMAT(x,'N2')`, `DATEADD(date,days)`, `TODAY()`/`NOW()` (hodiny injektované přes `DocumentAssemblyContext.Now`). Culture-invariant, `FormatException` na chybný výraz. |
| `DocumentAssemblyService.Assemble(template, values, options?)` | Sestaví dokument: vyhodnotí podmíněné řetězce (vítězná větev se rozbalí, wrappery zmizí), expanduje opakování (sloupce řádku stíní tokeny), nahradí tokeny/výrazy textem. Neplatný výraz **fail-closed** (větev se nezobrazí). |
| `DocumentTemplatePreviewService` | Náhled šablony nyní pouští plné assembly — toolbar toggle „Náhled šablony" (View tab) tedy ukazuje sestavený výsledek s testovacími daty. |

```csharp
var doc = ...; // šablona s DocumentAssemblyMetadata bloky + TokenRun.Expression
var values = new Dictionary<string, DocumentTokenValue>
{
    ["contract.amount"] = new() { Key = "contract.amount", Value = "25000" },
    ["items"] = new() { Key = "items", Rows = [ new() { ["name"] = "Licence", ["price"] = "20000" } ] },
};
var assembled = new DocumentAssemblyService().Assemble(doc, values);
```

Demo: `/canvas-engine-host?documentId=assembly-contract-demo&showToolbar=true&assemblyData=a|b`
(dvě testovací sady dat → dva různé správné výstupy).

**Redline v PDF:** dokument s revizemi otevřený v editoru se v AllMarkup režimu exportuje
do PDF s redline stylingem — vložení modře podtržené, smazání červeně přeškrtnuté,
u levého okraje change bar a u pravého okraje poznámka `+/−/± autor` (print snapshot
překládá revision anchory; viz `layout-snapshot-export.mjs`). Typický tok: redline DOCX
→ import do editoru → Export PDF.

### Proofing out-of-the-box (`ITempoProofingProvider` + LanguageTool)

Slovníkový proofing runtime (červené podtržení + oprava z kontextového menu) nově umí brát
data z asynchronního provideru — hotová referenční integrace LanguageTool je v balíčku
**Tempo.Blazor.Proofing.LanguageTool** (čeština funguje out-of-the-box, LT ji má v sobě).

| API | Popis |
|---|---|
| `ITempoProofingProvider` (Abstractions) | `CheckAsync(DocumentProofingCheckRequest) → DocumentProofingCheckResult` — text + jazyk dovnitř, `DocumentProofingIssue[]` (slovo, offset/length, návrhy, rule/kategorie) ven. |
| `DocumentProofingService.BuildOptions(result, baseOptions?)` | Materializuje nálezy do word-list `DocumentProofingOptions` (merge nad host base options, dedup case-insensitive). |
| `TmDocumentEditor.ProofingProvider` | Nový aditivní parametr. Editor extrahuje plain text (`DocumentTextDiffHelper.ExtractPlainText`), checkne po loadu a po editech (`ProofingCheckDebounce`, default 1,2 s, proti živému canvas modelu) a pushne word listy do enginu za běhu (`setOptions` → okamžitá re-analýza). Chyby provideru = **fail-open**. |
| `LanguageToolProofingProvider` | LT v2 protokol (`POST {base}/v2/check`, form-encoded); `LanguageToolProofingOptions` (BaseAddress s fallbackem na `HttpClient.BaseAddress` → `http://localhost:8010`, `Language` vč. `CreateCzech()`, DisabledRules/Categories, client-side `CustomDictionary` + `AddToDictionary`). |

Self-host compose + rozšíření českého slovníku: `docs/proofing-languagetool.md`. Demo:
`/canvas-engine-host?documentId=phase-7-proofing-czech&proofing=languagetool` (demo API hostí
LT-kompatibilní endpoint `/languagetool/v2/check` s malým českým slovníkem, takže referenční
provider běží end-to-end i bez kontejneru); `proofing=languagetool-down` = fail-open ukázka.

### Role a externí komentáře (`DocumentEditorRole` + paleta účastníků)

Hrubé booleany `DocumentEditorPermissions` doplňuje role matice (aditivně — přímá konfigurace
booleanů dál funguje):

| API | Popis |
|---|---|
| `DocumentEditorRole` | Viewer / Commenter / SuggestOnly / Editor / Owner. |
| `DocumentEditorPermissions.ForRole(role)` | Materializuje roli do boolean matice; `Role` a `RequiresTrackedEditing` se zaznamenají. |
| `RequiresTrackedEditing` (SuggestOnly) | Návrhář smí psát, ale **každý edit je vynuceně tracked change**: editor drží track changes zapnuté, toggle je zamčený a `CanReviewSuggestions=false` blokuje accept/reject vlastních návrhů. |
| Vynucení u vstupu | `canEdit:false` (Viewer/Commenter) zamyká hidden input přímo v canvas enginu — psaní nejde obejít mimo C# gaty (dřív to hlídal jen `ReadOnly` parametr). |
| `DocumentCommentParticipants.FromComments(comments)` | Odvodí účastníky (pořadí prvního výskytu) se stabilním indexem do 8barevné palety (`--tm-comment-participant-0..7`, přebarvitelné theme); `IsExternal` z `DocumentCommentEntry.IsExternalAuthor`. |
| Panel komentářů | Legenda „Účastníci" (chip + jméno + badge KLIENT pro externí), vlákna barevně odlišená levým okrajem per autor, externí příspěvky s badge `TmDocumentEditor_CommentClientBadge` (cs „KLIENT"). |

Demo: `/canvas-engine-host?documentId=phase-8-canvas-role-comments&role=commenter&persona=client`
(role=viewer|commenter|suggestonly|editor|owner; persona=client přepne autora na externího
klienta — jeho komentáře demo provider označuje jako externí).

### DOCX fidelity a právní formáty (korpus třetích stran + číslování řádků)

Regresní korpus DOCX balíčků stavěných **raw OpenXml** (Word-style smlouva, LibreOffice-style
memo, české soudní podání s `w:lnNumType` a hlavičkou „č.l.") pinuje import fidelity i
round-trip stabilitu — `docs/docx-fidelity-corpus.md`. Korpus odhalil a fáze opravila reálnou
odchylku: **import zahazoval přímé formátování odstavce (`w:pPr`)** — `w:jc` (vč. `both` =
do bloku), `w:spacing` i `w:ind` nyní `DocumentDocxImporter.ReadParagraphFormatting` mapuje do
`DocumentBlock.ParagraphProperties` (zrcadlo exportérova `AppendParagraphFormatting`).

Číslování řádků pro podání: `DocumentLineNumbering` (StartAt/Increment/DistanceFromText/Restart
Continuous|Page|Section) se renderuje v levém okraji (`layout/line-numbering.mjs`,
`data-canvas-line-number-count`), DOCX round-trip přes `w:lnNumType`. Demo: soudní podání
`/canvas-engine-host?documentId=phase-9-canvas-legal-filing` (č.l. marginálie v hlavičce,
justifikované body I./II., čísla řádků per stránka).

### Redakce a bezpečnost dokumentu (`InlineMarkType.Redaction` + audit)

Redakce = **skutečné odstranění obsahu při exportu**, nikdy jen vizuální překrytí:

| API | Popis |
|---|---|
| `InlineMarkType.Redaction` | Redakční mark na runu: v editoru černý pruh (černé pozadí + černé glyfy), obsah v živém modelu zůstává (autor může mark odebrat). |
| `DocumentRedactionService.Apply(document)` | Exportní kopie s redigovaným textem nahrazeným znaky █ (tělo, tabulky, content controls, hlavičky/patičky); `HasRedactions` detekce. Zdrojový dokument se nemutuje. |
| Exportní brána | `TmDocumentEditor.PrepareDocumentForExport` — každý dokument opouštějící editor přes export bridge (DOCX/formáty/PDF) projde redakcí. Print snapshot navíc ničí redigované znaky u zdroje (`collectRedactedRunIds` → `options.redactedRunIds` v `layout-snapshot-export.mjs`), takže ani textová vrstva WYSIWYG PDF originál neobsahuje. |
| `DocumentEditorAuditFailureMode.Blocking` | Compliance režim: audit, který se nepodaří persistovat u ÚSPĚŠNÉ operace, shodí její workflow typovanou `DocumentEditorAuditException` (load ukáže chybu, save hlásí neúspěch — nikdy tichý průchod bez audit trail). Failure-audity jsou vždy best-effort (běží v catch blocích); default `NonBlocking` chování beze změn. |

Demo: `/canvas-engine-host?documentId=phase-10-canvas-redaction` (redigované číslo účtu).

### Provider kontrakty TmDocumentEditor (přehled)

Všechny integrační body editoru jsou volitelné parametry; bez nich editor běží v in-memory režimu.

| Parametr / kontrakt | Účel |
|---|---|
| `Provider` (`IDocumentEditorProvider`) | Autoritativní load/save/verze/komentáře (`LoadAsync`, `SaveAsync`, `GetVersionsAsync`, `GetCommentsAsync`, `CreateCommentAsync`…). Referenční `InMemoryDocumentEditorProvider`. |
| `CollaborationProvider` (`IDocumentCollaborationProvider`) | Realtime relay operačních dávek a kurzorů (Join/Broadcast/Poll); `SignalRDocumentCollaborationProvider`, multi-server přes `IDocumentCollaborationBackplane` (`BackplaneDocumentCollaborationProvider`, Redis v Tempo.Blazor.Collaboration). |
| `SuggestionProvider` (`IDocumentSuggestionProvider`) | Ukládání a review návrhů; v canvas režimu jsou návrhy nativně engine revize (track changes). |
| `ComparisonProvider` (`IDocumentComparisonProvider`) | Porovnání dokumentů (base→compare = old→new); lokální fallback `DocumentComparisonService` (`UseLocalComparisonFallback`). |
| `TokenProvider` (`ITokenDataProvider`) / `TokenValueProvider` (`IDocumentTokenValueProvider`) | Autocomplete tokenů a hodnoty pro náhled šablony / assembly (`DocumentTokenValue` vč. `Rows` pro opakování). |
| `ActivityProvider` (`ITmActivityProvider`) | Audit trail editoru (`DocumentEditorAuditEvent` → `TmActivityEntry`); `AuditFailureMode` NonBlocking (default) / Blocking (compliance, viz výše). |
| `PdfExportProvider` (`IDocumentPdfExportProvider`) | WYSIWYG PDF export (`DocumentPdfExportRequest.LayoutSnapshotJson` + `TempoDocumentPdfRenderer`); `PdfForensicWatermark` doplňuje forenzní razítko. |
| `FormatProvider` (`IDocumentFormatProvider`) | Import/export DOCX/ODT/HTML/MD (`DocumentDocx*`, redline export z porovnání). |
| `OfflineStore` (`IDocumentOfflineStore`) + `SyncProvider` (`IDocumentSyncProvider`) | Offline drafty (IndexedDB reference `IndexedDbDocumentOfflineStore`) a jejich synchronizace; `OfflineMode`, `PreferLocalDraft`. |
| `ProofingProvider` (`ITempoProofingProvider`) | Async spell/grammar check (LanguageTool reference v Tempo.Blazor.Proofing.LanguageTool); materializace do word-list `ProofingOptions`, fail-open. |
| `Permissions` (`DocumentEditorPermissions`) | Boolean capability matice + role (`DocumentEditorRole`, `ForRole`); SuggestOnly = vynucené tracked edits. |
| `SigningRoles` (`SigningSubmitterRole[]`) | Role podpisových polí pro signing bridge (barvy/uuid v canvas chrome). |
| `ImageProvider` / `ImageUrlResolver` (`IDocumentImageProvider`, `IDocumentImageUrlResolver`) | Upload obrázků z clipboardu a resolvování asset URL. |
| `MentionProvider` (`ITmPeopleProvider`) | Zmínky v komentářích. |

### Document MCP tools (`Tempo.Blazor.Mcp`, agentí editace dokumentů)

Balíček `Tempo.Blazor.Mcp` vystavuje kompletní sadu MCP toolů pro agentí práci s dokumenty
(`TempoDocumentEditorMcp.ToolTypes`, ~28 toolů): introspekce (`document_editor_describe_document`,
`document_template_describe`), sémantické textové edity s plain-text adresací
(`insert_text`/`replace_text`/`delete_text`/`format_range`/`set_heading`/`set_paragraph_properties`),
blokové operace (`insert_block`/`delete_block`/`move_block`/`update_block`/`set_table_cell_text`),
autoring (`create`/`import`/`export` — markdown/HTML/DOCX/ODT), šablony a assembly
(`insert_token`, `wrap_conditional`, `insert_repeating_section`, `document_assemble_render`),
vizuální zpětná vazba (`document_render_preview` PNG / `document_render_pdf` přes headless
runtime s konfigurovatelným font katalogem `AddTempoDocumentEditorMcpRendering`), diff/redline
(`diff_versions`, `export_redline` s reálnými w:ins/w:del) a opt-in live co-editing bridge
(`AddTempoDocumentEditorMcpCollaboration` — agentí edity se objevují živě v otevřených
editorech). Sémantické tooly kompilují do kanonických operací aplikovaných stejnou
konvergenčně testovanou cestou jako `document_editor_apply_operations`. Kompletní katalog s
adresací a concurrency kontraktem: `docs/document-mcp-tools.md` (hlídané drift guardem
`DocumentMcpToolsDocumentationDriftTests`).

## Chat

### TmChat

Komponenta pro chatovací konverzaci — zobrazení zpráv (příchozí, odchozí, systémové), indikátor psaní, textový vstup a přílohy, vlákna, reakce, draft-guard a živý region. Je plně šablonovatelná: `MessageTemplate`, `ComposerTemplate`, `TypingTemplate`, `JumpToNewTemplate` a sloty (`BannerContent`, `HeaderContent`, `EmptyContent`, `ComposerAddon`, `ComposerFooter`) umožňují hostovi převzít libovolnou část UI; bublinu pro vlastní druh zprávy postavte z komponenty `TmChatBubble` (viz níže „Vlastní chaty“). Komponenta zůstává **negenerická** — host mapuje svá DTO na `ChatMessage` (Kind/Metadata/Payload), ne přes `TmChat<TItem>`.

Kořen je CSS size container (`container-type: inline-size`, `container-name: tm-chat`, vnitřní šířka `auto 360px`) — responzivní pravidla se řeší podle šířky chatu samotného, takže **nepojmenované** `@container` pravidlo v hostově markupu se řeší vůči chatu. Opt-out přes `Class="tm-chat--no-container"`. Layout knoby: `--tm-chat-min-height`, `--tm-chat-composer-offset`, `--tm-chat-safe-area-bottom` a rodina `--tm-chat-bubble-*`; knoby knihovna nikdy nedeklaruje, takže přepsání na wrapperu nebo `:root` kaskáduje.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `CurrentUser` | `ChatUser` | `new()` | Aktuální uživatel — odlišuje odchozí zprávy, reakce, editaci a mazání |
| `Messages` | `IReadOnlyList<ChatMessage>` | `[]` | Zprávy ke zobrazení (kořenový seznam + vlákna přes `ThreadRootId`) |
| `TypingUsers` | `IReadOnlyList<ChatUser>` | `[]` | Uživatelé, kteří právě píší — mění jen text indikátoru, nikdy se neoznamuje |
| `TypingLabel` | `Func<IReadOnlyList<ChatUser>, string>?` | `null` | Nahradí lokalizovaný text indikátoru psaní vlastní větou |
| `TypingTemplate` | `RenderFragment<IReadOnlyList<ChatUser>>?` | `null` | Nahradí celý indikátor psaní; **nesmí obsahovat live region** (komponenta má právě jeden vlastní a psaní se nikdy neoznamuje) |
| `TypingAriaHidden` | `bool` | `false` | `aria-hidden="true"` na wrapperu vestavěného indikátoru (pro hosty, kteří psaní ohlašují sami) |
| `TypingTimeout` | `TimeSpan?` | `null` | Auto-schování indikátoru po zaniknutí signálu; měřeno přes injektovaný `TimeProvider` |
| `Placeholder` | `string?` | `null` | Placeholder vstupního pole (zároveň výchozí accessible name composeru) |
| `Disabled` | `bool` | `false` | Zakáže composer (a tím i odesílání) |
| `Class` | `string?` | `null` | Dodatečné CSS třídy kořene (např. `tm-chat--no-container`) |
| `OnSendMessage` | `EventCallback<string>` | — | Odeslání zprávy (jen text; zachováno kvůli zpětné kompatibilitě) |
| `OnSend` | `EventCallback<ChatSendRequest>` | — | Odeslání s kontextem (thread/reply) |
| `OnAttachmentClick` | `EventCallback<ChatAttachment>` | — | Klik na přílohu |
| `OnEditMessage` | `EventCallback<ChatMessageEdit>` | — | Potvrzená editace vlastní zprávy; při výjimce handleru zůstává text v editoru |
| `OnDeleteMessage` | `EventCallback<string>` | — | Smazání vlastní zprávy |
| `OnToggleReaction` | `EventCallback<ChatReactionToggle>` | — | Přepnutí reakce |
| `OnReply` | `EventCallback<ChatMessage>` | — | Otevření vlákna zprávy |
| `OnMessageRead` | `EventCallback<string>` | — | První zviditelnění příchozí zprávy (read receipts) |
| `ActiveThreadRootId` / `ActiveThreadRootIdChanged` | `string?` / `EventCallback<string?>` | `null` | Otevřený panel vlákna; two-way binding |
| `EnableThreads` | `bool` | `true` | Skupinovat odpovědi do panelu vlákna |
| `EnableReactions` | `bool` | `true` | Zobrazit reakce a emoji picker |
| `AllowEditDelete` | `bool` | `true` | Umožnit editaci/mazání vlastních zpráv |
| `ShowReadReceipts` | `bool` | `true` | Zobrazit read receipts u vlastních zpráv |
| `AutoReadReceipts` | `bool` | `true` | Vyvolávat `OnMessageRead` automaticky při renderu |
| `ReactionEmojis` | `IReadOnlyList<string>` | `👍 ❤️ 😂 🎉 😮 😢` | Emotikony nabízené pickerem |
| `OnDraftChanged` | `EventCallback<TmChatDraftState>` | — | Změna draftu v jakémkoli slotu (composer, reply input, editace); deduplikováno hodnotovou rovností |
| `MessageTemplate` | `RenderFragment<ChatMessageContext>?` | `null` | Nahradí řádek zprávy; dostává `ChatMessageContext` (Message, IsOwn, InThread, Index, IsFirstInGroup, `PayloadAs<T>()`, `GetMetadata<T>()`, `DefaultContent`) |
| `UseTemplateFor` | `Func<ChatMessage, bool>?` | `null` | Omezí `MessageTemplate` jen na zprávy, kde predikát platí (typicky `m => m.Kind == "ai-draft"`) |
| `ComposerTemplate` | `RenderFragment<ChatComposerContext>?` | `null` | Nahradí celý composer; kontext drží `Text`, `SetTextAsync`, `SendAsync`, `AttachAsync`, `CanSend`, `IsSubmitting`, `FocusAsync`, `InputId` |
| `ComposerAddon` | `RenderFragment?` | `null` | Obsah NAD vestavěným inputem (poznámka, hint) |
| `ComposerFooter` | `RenderFragment?` | `null` | Obsah POD vestavěným inputem (počet znaků, sekundární akce) |
| `ComposerDescribedBy` | `string?` | `null` | Id prvků popisujících composer input (`aria-describedby`) |
| `BannerContent` | `RenderFragment?` | `null` | Banner NAD seznamem zpráv (connection bar); renderuje se bez wrapperu a **bez** live regionu — vlastní `role="status"` si host vkládá do slotu |
| `HeaderContent` | `RenderFragment?` | `null` | Hlavička na samém vršku; otevřený panel vlákna ji překrývá |
| `EmptyContent` | `RenderFragment?` | `null` | Nahradí vestavěný prázdný stav |
| `ShowComposer` | `bool` | `true` | Renderovat composer vůbec (read-only varianta; panel vlákna zvlášť vypíná `EnableThreads=false`, `AllowEditDelete=false`) |
| `ShowAvatars` | `bool` | `true` | Zobrazit avatary ve vestavěných řádcích |
| `EnterToSend` | `bool` | `true` | Enter odesílá (Shift+Enter nový řádek, IME kompozice nikdy neodesílá — řeší `chat.js`) |
| `RefocusAfterSend` | `bool` | `true` | Po úspěšném odeslání vrátit focus do composeru; po výjimce handleru text zůstává a focus se nevrací |
| `FillParent` | `bool` | `false` | Chat jako flex potomek host layoutu (`tm-chat--fill`; knoba `--tm-chat-min-height` čtená s nulovým fallbackem) |
| `AutoScroll` | `ChatAutoScroll` | `WhenAtBottom` | Kdy komponenta scrolluje sama: `Never` (původní chování), `WhenAtBottom` (jen když je uživatel dole), `Always` |
| `OnLoadOlder` | `EventCallback` | — | Dojetí na horní hranu — host prependne starší stránku; bez zapojení se affordance negeneruje |
| `HasMoreBefore` | `bool` | `false` | Existuje starší historie (hostův kurzor) |
| `IsLoadingOlder` | `bool` | `false` | Host právě načítá starší stránku (affordance disabled) |
| `ShowJumpToNewButton` | `bool` | `true` | Plovoucí tlačítko „nové zprávy“ při čtení nad spodkem; negeneruje se s `AutoScroll=Never` |
| `JumpToNewTemplate` | `RenderFragment<int>?` | `null` | Obsah tlačítka (dostává počet nepřečtených); samotné `button` zůstává vestavěné |
| `MessageAnnouncement` | `Func<ChatMessage, string?>?` | `null` | Text oznámení jedné nové zprávy dodává host; `null`/prázdný výstup = žádné oznámení (výchozí tichý chat) |
| `BatchAnnouncement` | `Func<IReadOnlyList<ChatMessage>, string?>?` | `null` | Souhrn pro dávku ve stejném throttle okně |
| `AnnouncementThrottle` | `TimeSpan` | `00:00:01` | Trailing throttle okno živého regionu (0 = bez throttlingu) |
| `AnnounceOwnMessages` | `bool` | `false` | Oznamovat i vlastní zprávy |
| `MessagesAriaLabel` | `string?` | lokalizováno | Accessible name kontejneru zpráv (`role=region`, `tabindex=0`); na stránce s více chaty musí být **unikátní na stránku** |
| `ComposerAriaLabel` | `string?` | placeholder | Accessible name vestavěného textarea |

#### Modely

**ChatMessage** — čistý datový záznam; host si na něj mapuje své DTO (viz níže). Kromě renderovacích polí nese hostem ovládaný kontrakt šablon: `Kind`, `Metadata`, `Payload`.

```csharp
public sealed record ChatMessage
{
    public string Id { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public ChatUser? Author { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public ChatMessageType Type { get; init; } = ChatMessageType.Incoming;
    public IReadOnlyList<ChatAttachment> Attachments { get; init; } = [];
    public bool IsRead { get; init; }
    public bool IsSending { get; init; }
    public bool IsError { get; init; }
    public string? ErrorMessage { get; init; }
    // K6: vlákna, editace/mazání, reakce, receipts
    public string? ReplyToId { get; init; }
    public string? ThreadRootId { get; init; }
    public int ReplyCount { get; init; }
    public IReadOnlyList<ChatReaction> Reactions { get; init; } = [];
    public IReadOnlyList<ChatReadReceipt> ReadBy { get; init; } = [];
    public DateTimeOffset? EditedAt { get; init; }
    public bool IsDeleted { get; init; }
    // Vlastní šablony: hostem ovládaný kontrakt (vše aditivní)
    public string? Kind { get; init; }
    public IReadOnlyDictionary<string, object?> Metadata { get; init; } = …; // výchozí prázdný read-only slovník
    [JsonIgnore] public object? Payload { get; init; }
}

public enum ChatMessageType { Incoming, Outgoing, System }
```

**ChatUser**
```csharp
public sealed record ChatUser
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Avatar { get; init; }
    public bool IsOnline { get; init; }
    public string? Status { get; init; }
}
```

**ChatAttachment**
```csharp
public sealed record ChatAttachment
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public string? ContentType { get; init; }
    public long? Size { get; init; }
}
```

#### Vlastní chaty (šablony a sloty)

Slotů a šablon má `TmChat` devět + predikát `UseTemplateFor`; každá funguje samostatně a všechno ostatní zůstává vestavěné. Markup vložený přes RenderFragment nese **CSS scope hosta**, ne `TmChat.razor.css` — proto vlastní bubliny stavte z komponenty `TmChatBubble` a stylujte je přes knoby `--tm-chat-bubble-*` (detaily v [docs/chat-custom-templates.md](docs/chat-custom-templates.md)).

| Slot / šablona | Typ | Co přebírá |
|----------------|-----|------------|
| `MessageTemplate` + `UseTemplateFor` | `RenderFragment<ChatMessageContext>` | Řádek zprávy (wrapper s `data-message-id`/`data-kind` zůstává); `context.DefaultContent` propustí vestavěný vzhled |
| `ComposerTemplate` | `RenderFragment<ChatComposerContext>` | Celý composer — vstup přes `composer.Text` + `SetTextAsync`, odeslání `SendAsync`, vlastní input registrujte `AttachAsync` |
| `TypingTemplate` | `RenderFragment<IReadOnlyList<ChatUser>>` | Celý indikátor psaní; bez live regionu |
| `JumpToNewTemplate` | `RenderFragment<int>` | Obsah tlačítka „nové zprávy“ (počet jako parametr) |
| `BannerContent` | `RenderFragment` | Pásek nad seznamem zpráv (connection bar) |
| `HeaderContent` | `RenderFragment` | Hlavička konverzace nad bannerem |
| `EmptyContent` | `RenderFragment` | Prázdný stav |
| `ComposerAddon` / `ComposerFooter` | `RenderFragment` | Obsah nad / pod vestavěným inputem |
| `TmChatBubble` sloty | `Badge`, `Meta`, `Note`, `Actions`, tělo | Bublina pro vlastní druh zprávy; `Locked` tělo nikdy negeneruje |

Mapování hostova DTO na `ChatMessage` (TmChat tři pole nikdy neinterpretuje — jen je nese do šablony):

```csharp
// Hostovsky mapper — jediné místo, kde se hostův model překládá na ChatMessage.
private static ChatMessage ToChat(InboxMessageDto dto, ChatUser author) =>
    new(dto.Id, dto.PreviewText, author, ToMessageType(dto.Direction), dto.CreatedAt)
    {
        Kind = dto.State switch
        {
            InboxState.AiDraft  => "ai-draft",
            InboxState.Queued   => "queued",
            InboxState.Locked   => "locked",
            _ => null,                       // obyčejná zpráva → vestavěný vzhled
        },
        Metadata = new Dictionary<string, object?>
        {
            ["reason"] = dto.DraftReason,    // čte se context.GetMetadata<string>("reason", "…")
            ["scheduledFor"] = dto.ScheduledFor,
        },
        Payload = dto,                       // typované zpětné čtení: context.PayloadAs<InboxMessageDto>()
    };
```

```razor
<TmChat Messages="@_chat" CurrentUser="@_me" UseTemplateFor="@(m => m.Kind is not null)">
    <MessageTemplate Context="context">
        @switch (context.Message.Kind)
        {
            case "ai-draft":
                <TmChatBubble Variant="ChatBubbleVariant.Pending" StatusLabel="AI draft"
                              ActorLabel="@context.Message.Author?.Name" Timestamp="context.Message.Timestamp">
                    <Badge>@(context.GetMetadata<string>("reason", "AI suggestion"))</Badge>
                    <ChildContent>@context.Message.Text</ChildContent>
                    <Actions>
                        <button class="tm-btn" @onclick="@(() => Approve(context))">Approve</button>
                    </Actions>
                </TmChatBubble>
                break;
            case "locked":
                @* Locked tělo negeneruje — cena jde do Badge, unlock do Actions *@
                <TmChatBubble Variant="ChatBubbleVariant.Locked" Badge="@Price(context)">
                    <Actions><button class="tm-btn" @onclick="@(() => Unlock(context))">Unlock</button></Actions>
                </TmChatBubble>
                break;
            default:
                @context.DefaultContent
                break;
        }
    </MessageTemplate>
</TmChat>
```

#### Veřejné metody a vlastnosti

| Člen | Signatura | Popis |
|------|-----------|-------|
| `AnnounceAsync` | `Task AnnounceAsync(string text)` | Ohlášení hostí akce skrz jediný live region a throttle („Draft approved“) |
| `FocusMessageAsync` | `ValueTask<bool> FocusMessageAsync(string? id)` | Focus + scroll na zprávu podle `data-message-id`; vrací, zda se zpráva našla |
| `FocusComposerAsync` | `ValueTask FocusComposerAsync()` | Focus do composeru (vlastního přes `AttachAsync` nebo vestavěného) |
| `ScrollToBottomAsync` | `ValueTask ScrollToBottomAsync()` | Scroll dolů; funguje i s `AutoScroll=Never`, schovává jump tlačítko |
| `ScrollToMessageAsync` | `ValueTask<bool> ScrollToMessageAsync(string? id)` | Scroll na kotvu zprávy; vrací, zda se kotva našla |
| `DiscardDraftAsync` | `Task DiscardDraftAsync()` | Smaže všechny draft sloty (composer, reply input, editace) |
| `HasUnsavedDraft` | `bool` | Probíhá neuložený draft v jakémkoli slotu (poll před reloadem) |
| `IsAtBottom` | `bool` | Je seznam dole (poslední hlášení scrolleru) |

#### Příklady použití

```razor
<!-- Základní konverzace -->
<TmChat Messages="_messages"
        CurrentUser="_currentUser"
        OnSend="HandleSend"
        TypingUsers="_typingUsers" />

@code {
    private ChatUser _currentUser = new("u1", "Alice", isOnline: true);
    private List<ChatMessage> _messages = new()
    {
        new("m1", "Ahoj, jak se máš?", new ChatUser("u2", "Bob"), ChatMessageType.Incoming),
        new("m2", "Skvěle, děkuji!", _currentUser, ChatMessageType.Outgoing),
    };
    private List<ChatUser> _typingUsers = new() { new ChatUser("u2", "Bob") };

    private Task HandleSend(ChatSendRequest request)
    {
        _messages.Add(new(Guid.NewGuid().ToString(), request.Text, _currentUser, ChatMessageType.Outgoing));
        return Task.CompletedTask;
    }
}
```

#### Vlastnosti

- **Tři typy zpráv** — `Incoming` (levá strana), `Outgoing` (pravá strana), `System` (centrovaná, šedá)
- **Avatary** — zobrazení přes `TmAvatar`, zelená tečka pro online stav; vypnutí `ShowAvatars=false`
- **Vlákna** — `OnReply` otevírá překrývající se panel; `ActiveThreadRootId` two-way
- **Reakce** — emoji picker, vlastní emotikony přes `ReactionEmojis`
- **Read receipts** — `OnMessageRead` + `ReadBy`; auto režim přes `AutoReadReceipts`
- **Draft guard** — `OnDraftChanged` + `HasUnsavedDraft`/`DiscardDraftAsync` (vzor `ITmDraftGuard`)
- **Scroll** — `chat.js` scroller: lepení ke spodku jen když je uživatel dole (`AutoScroll=WhenAtBottom`), zachování pozice při prependu starší historie, jump-to-new tlačítko, `ScrollToMessageAsync`
- **Přístupnost** — jediný polite live region s trailing throttlem; texty oznámení dodává host (`MessageAnnouncement`/`AnnounceAsync`), psaní se nikdy neoznamuje; kontejner zpráv je pojmenovaný `role=region` s `tabindex=0`
- **Composer** — Enter odesílá, Shift+Enter nový řádek, IME guard v `chat.js` (net8 bezpečně), refokus po odeslání
- **Layout** — chat je size container; sticky composer < 640 px, 44px cíle na coarse pointeru, `FillParent` pro flex hostitele
- **Plně lokalizováno** — všechny texty přes `ITmLocalizer`
- **Dark mode** — plná podpora přes CSS custom properties

Detailní kontrakt vlastních šablon: [docs/chat-custom-templates.md](docs/chat-custom-templates.md).

### TmChatBubble

Prezentační bublina pro hostem stavěné řádky — stylingová protiváha `TmChat.MessageTemplate` (markup ve šabloně nese CSS scope hosta, takže scoped třídy `TmChat.razor.css` na něj neplatí; bublina má vlastní stylesheet, zrcadlený i v globálním fallbacku `wwwroot/css/components/_chat.css`). Nenese žádnou doménovou copy — všechny texty (badge, cena, důvod zamítnutí, stav) přicházejí od hosta. Kořen nese `data-variant="{variant}"`; barvy, radius i max šířku řídí knoby `--tm-chat-bubble-*` (knihovna žádné defaulty nedeklaruje — fallbacky jsou sémantické tokeny, takže dark mode funguje bez override).

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Variant` | `ChatBubbleVariant` | `Incoming` | Vizuální varianta: `Incoming`, `Outgoing`, `System`, `Pill`, `Pending` (přerušovaný rámeček), `Queued`, `Discarded` (tělo jako `<del>`), `Locked` (tělo nikdy) |
| `ActorLabel` | `string?` | `null` | Jméno autora na začátku meta řádku; `null` negeneruje label |
| `Timestamp` | `DateTimeOffset?` | `null` | Čas zprávy — `<time>` s UTC ISO-8601 atributem a lokálním `HH:mm` textem (oddělený dekorativní střední tečkou) |
| `StatusLabel` | `string?` | `null` | Vizuálně skrytý (`tm-sr-only`) stav na začátku bubliny; pro `Pending`/`Queued`/`Discarded`/`Locked` musí host dodat viditelný `Badge` nebo `StatusLabel` |
| `ShowVariantIcon` | `bool` | `true` | Dekorativní (`aria-hidden`) ikona varianty v badge oblasti — `lock` pro `Locked`, `clock` pro `Queued`; na ostatních variantách bez efektu |
| `Badge` | `RenderFragment?` | `null` | Badge nad tělem (důvod, cena, stavový chip); renderuje se pro každou variantu, i `Locked` |
| `Meta` | `RenderFragment?` | `null` | Doplňkový obsah uvnitř meta řádku (za autorem a časem — „edited“, countdown, receipt); meta řádek se generuje, když je nastaven kterýkoli z `ActorLabel`/`Timestamp`/`Meta` |
| `Note` | `RenderFragment?` | `null` | Poznámka pod tělem (důvod zamítnutí, scheduling hint); renderuje se pro každou variantu, i `Locked` |
| `Actions` | `RenderFragment?` | `null` | Řádek akcí dole bubliny (Approve/Unlock/…); tlačítka i jejich události vlastní host |
| `ChildContent` | `RenderFragment?` | `null` | Tělo bubliny; `Locked` ho NIKDY negeneruje (obsah neteče do DOM), `Discarded` ho renderuje jako sémantický `<del>` |
| `Class` | `string?` | `null` | Dodatečné CSS třídy na kořeni `tm-chat-bubble` |

Další atributy (`id`, `data-*`, `aria-*`) se splatují na kořen přes `AdditionalAttributes`.

### TmTypedChat<TItem>

Generická varianta chatu jako **samostatná komponenta nad negenerickým `TmChat`** (FZE-15, ADR: jádro zůstává negenerické, generická varianta = kompozice). Host drží vlastní doménovou sekvenci (`Items`) a přes `MessageSelector` mapuje každou položku na `ChatMessage` — pokud selector nenastaví vlastní `Payload`, stane se položka payloadem zprávy, takže i obyčejná `TmChat` šablona ji přečte přes `PayloadAs<TItem>()`. Mapování běží v `OnParametersSet` **jednou na novou referenci položky** (cache podle reference — `ReferenceEqualityComparer`, pro hodnotové typy i pro `null` položku se mapuje vždy; smazané položky se z cache evictují), takže `@key` řádky přežijí re-render a instance komponent v šablonách se zachovají. Cache šetří jen mapovací práci — selector nesmí záviset na ničem jiném než na položce a výměna položky nebo selectoru vynutí re-map dotčených řádků; porovnání je `Equals`, takže čerstvý delegát téže instanční metody (Razor ho pro metodu group staví při každém renderu) re-map nezaplatí. `ItemTemplate` dostává typované `ChatItemContext<TItem>` (položka čtená z payloadu exact-type + plné `ChatMessageContext` se zkratkami `IsOwn`, `InThread`, `Index`, `IsFirstInGroup`, `DefaultContent`). **Všechny ostatní parametry `TmChat` se přeposílají splatem** (`OnSend`, `ComposerTemplate`, `AutoAttachComposerInput`, `RenderWindowSize`, …) — bez IntelliSense; `Messages`/`MessageTemplate`/`UseTemplateFor` jsou ve vlastnictví wrapperu a jejich předání splatem vyhodí `ArgumentException` s jasnou zprávou. Wrapper navíc kontroluje typ každé přeposlané hodnoty proti pojmenovanému parametru `TmChat` a z `OnParametersSet` vyhodí popisnou `ArgumentException`, když ji tam nelze předat (místo aby chat při renderu spadl na `InvalidCastException`). Zpráva bez položky v payloadu (selector si nastavil vlastní) renderuje vestavěný řádek — s predikátem i bez něj. Veřejné metody delegují na vnitřní chat (`Chat`, `ScrollToBottomAsync`, `ScrollToItemAsync(TItem)`, `ScrollToMessageAsync`, `FocusItemAsync(TItem)`, `AnnounceAsync`, `FocusComposerAsync`, `HasUnsavedDraft`, `DiscardDraftAsync`) a před prvním renderem jsou no-op; draft guard registruje vnitřní `TmChat`, wrapper nemá vlastní JS ani `IAsyncDisposable`. **Past s EventCallback:** atributu bez cílového typu Razor nemá jak odvodit `EventCallback<T>`, takže holá metoda group (`OnSend="HandleSend"`) se zkompiluje jako ŘETĚZEC se jménem handleru — `TmTypedChat` to zastaví popisnou `ArgumentException`, která pojmenuje atribut, očekávaný typ i tvar zápisu; event handlery přeposílejte explicitně: `OnSend="@(EventCallback.Factory.Create<ChatSendRequest>(this, HandleSend))"` (hodnoty, jejichž typ odpovídá, projdou beze změny). `ScrollToItemAsync`/`FocusItemAsync` řeší id nejdřív ze selector cache, takže selector hosta pro už zmapovanou položku neběží znovu.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Items` | `IReadOnlyList<TItem>` | `[]` (EditorRequired) | Doménová sekvence hosta; pořadí Items = pořadí mapovaných zpráv |
| `MessageSelector` | `Func<TItem, ChatMessage>` | — (EditorRequired) | Mapování položky na zprávu; jednou na novou referenci, payload = položka když je null |
| `ItemTemplate` | `RenderFragment<ChatItemContext<TItem>>?` | `null` | Typovaná šablona řádku; `null` = vestavěné řádky pro všechny položky |
| `UseTemplateFor` | `Func<TItem, bool>?` | `null` | Typovaný predikát se stejnou precedencí jako `TmChat.UseTemplateFor` (null = šablona pro vše) |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Splat přeposlaný na vnitřní `TmChat`; konflikt `Messages`/`MessageTemplate`/`UseTemplateFor` → `ArgumentException` |

```razor
<TmTypedChat Items="_ticketEvents" MessageSelector="MapTicketEvent"
             OnSend="@(EventCallback.Factory.Create<ChatSendRequest>(this, HandleSend))">
    <ItemTemplate Context="ctx">
        <TmChatBubble Variant="ChatBubbleVariant.Pending" ActorLabel="@ctx.Item!.Actor">
            <ChildContent><span>@ctx.Item.Message</span></ChildContent>
        </TmChatBubble>
    </ItemTemplate>
</TmTypedChat>
```

---

## Validace formulářů - kompletní příklady

### 1. FluentValidation - reaktivní validace na každé změně pole

Toto je doporučený přístup. Validace se spouští automaticky při každé změně pole díky napojení na `EditContext.OnFieldChanged`.

#### Registrace v Program.cs

```csharp
// Program.cs
builder.Services.AddTempoFluentValidation(typeof(PersonFormValidator).Assembly);
```

#### Model

```csharp
// Models/ContactFormModel.cs
public class ContactFormModel
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Department { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool AgreeToTerms { get; set; }
    public string Priority { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
}
```

#### Validátor

```csharp
// Validators/ContactFormValidator.cs
using FluentValidation;

public class ContactFormValidator : AbstractValidator<ContactFormModel>
{
    public ContactFormValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Jméno je povinné.")
            .MaximumLength(50).WithMessage("Jméno může mít max. 50 znaků.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Příjmení je povinné.")
            .MaximumLength(50).WithMessage("Příjmení může mít max. 50 znaků.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email je povinný.")
            .EmailAddress().WithMessage("Neplatná emailová adresa.");

        RuleFor(x => x.Phone)
            .Matches(@"^\+?\d{9,15}$")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("Neplatné telefonní číslo.");

        RuleFor(x => x.Age)
            .InclusiveBetween(18, 65)
            .WithMessage("Věk musí být mezi 18 a 65.");

        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Oddělení je povinné.");

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .WithMessage("Poznámky mohou mít max. 500 znaků.");

        RuleFor(x => x.StartDate)
            .NotNull().WithMessage("Datum zahájení je povinné.");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .When(x => x.EndDate.HasValue && x.StartDate.HasValue)
            .WithMessage("Datum ukončení musí být po datu zahájení.");

        RuleFor(x => x.AgreeToTerms)
            .Equal(true).WithMessage("Musíte souhlasit s podmínkami.");

        RuleFor(x => x.Priority)
            .NotEmpty().WithMessage("Vyberte prioritu.");

        RuleFor(x => x.Tags)
            .Must(t => t.Count >= 1).WithMessage("Vyberte alespoň jeden štítek.");
    }
}
```

#### Kompletní formulář se všemi input komponentami

```razor
@page "/contact-form"
@using FluentValidation

<h2>Kontaktní formulář</h2>

<EditForm Model="_model" OnValidSubmit="HandleValidSubmit" OnInvalidSubmit="HandleInvalidSubmit">
    <FluentValidationValidator />

    @* Souhrn chyb nahoře *@
    <TmValidationSummary Title="Formulář obsahuje chyby:" />

    @* ===== SEKCE 1: Osobní údaje ===== *@
    <TmFormSection Title="Osobní údaje">

        @* TmValidatedField - textový vstup s automatickou validací *@
        <TmFormRow>
            <TmValidatedField Label="Jméno" Required="true"
                @bind-Value="_model.FirstName"
                Placeholder="Zadejte jméno" />

            <TmValidatedField Label="Příjmení" Required="true"
                @bind-Value="_model.LastName"
                Placeholder="Zadejte příjmení" />
        </TmFormRow>

        @* TmTextInput s ruční validační zprávou *@
        <TmFormRow>
            <div>
                <TmTextInput @bind-Value="_model.Email" Label="Email" Required="true"
                    Type="email" LeftIcon="@IconNames.Mail"
                    Placeholder="user@example.com" />
                <TmFormValidationMessage For="() => _model.Email" />
            </div>

            <div>
                <TmTextInput @bind-Value="_model.Phone" Label="Telefon"
                    LeftIcon="@IconNames.Phone"
                    Placeholder="+420 123 456 789" />
                <TmFormValidationMessage For="() => _model.Phone" />
            </div>
        </TmFormRow>

        @* TmNumberInput *@
        <TmFormRow>
            <TmFormField Label="Věk" Required="true" ErrorMessage="@GetError("Age")">
                <TmNumberInput @bind-Value="_model.Age" Min="0" Max="120" Suffix="let" />
            </TmFormField>
        </TmFormRow>

    </TmFormSection>

    @* ===== SEKCE 2: Pracovní údaje ===== *@
    <TmFormSection Title="Pracovní údaje">

        @* TmSelect *@
        <TmFormRow>
            <div>
                <TmSelect TValue="string" @bind-Value="_model.Department"
                    Label="Oddělení" Required="true" Placeholder="Vyberte oddělení"
                    Options="_departmentOptions" />
                <TmFormValidationMessage For="() => _model.Department" />
            </div>

            @* TmRadioGroup *@
            <div>
                <TmRadioGroup TValue="string" @bind-Value="_model.Priority"
                    Label="Priorita" Layout="RadioLayout.Horizontal"
                    Options="@(new List<RadioOption<string>>
                    {
                        new("Nízká", "low"),
                        new("Střední", "medium"),
                        new("Vysoká", "high"),
                    })" />
                <TmFormValidationMessage For="() => _model.Priority" />
            </div>
        </TmFormRow>

        @* TmDatePicker *@
        <TmFormRow>
            <div>
                <TmDatePicker @bind-Value="_model.StartDate"
                    Label="Datum zahájení" Required="true" />
                <TmFormValidationMessage For="() => _model.StartDate" />
            </div>

            <div>
                <TmDatePicker @bind-Value="_model.EndDate"
                    Label="Datum ukončení" MinDate="_model.StartDate" />
                <TmFormValidationMessage For="() => _model.EndDate" />
            </div>
        </TmFormRow>

        @* TmMultiSelect *@
        <div>
            <TmMultiSelect TItem="string" TValue="string"
                @bind-Values="_model.Tags"
                Items="@(new[] { "C#", "Blazor", "SQL", "DevOps", "UI/UX", "PM" })"
                DisplayField="@(t => t)" ValueField="@(t => t)"
                Label="Štítky" Required="true"
                Placeholder="Vyberte dovednosti"
                ShowSelectAll="true" />
            <TmFormValidationMessage For="() => _model.Tags" />
        </div>

    </TmFormSection>

    @* ===== SEKCE 3: Doplňující údaje ===== *@
    <TmFormSection Title="Doplňující údaje">

        @* TmTextArea *@
        <div>
            <TmTextArea @bind-Value="_model.Notes" Label="Poznámky"
                Rows="4" MaxLength="500"
                Placeholder="Volitelné poznámky..." />
            <TmFormValidationMessage For="() => _model.Notes" />
        </div>

        @* TmCheckbox *@
        <div>
            <TmCheckbox @bind-Value="_model.AgreeToTerms"
                Label="Souhlasím s obchodními podmínkami" />
            <TmFormValidationMessage For="() => _model.AgreeToTerms" />
        </div>

    </TmFormSection>

    @* Odeslání *@
    <div class="flex items-center gap-3 mt-6 pt-6 border-t border-slate-200">
        <TmButton Type="ButtonType.Submit" Variant="ButtonVariant.Primary"
            IsLoading="_isSubmitting">
            Odeslat formulář
        </TmButton>
        <TmButton Type="ButtonType.Button" Variant="ButtonVariant.Ghost"
            OnClick="ResetForm">
            Resetovat
        </TmButton>
    </div>

</EditForm>

@if (_submitSuccess)
{
    <TmAlert Severity="AlertSeverity.Success" Title="Odesláno!" Dismissable="true"
        OnDismiss="() => _submitSuccess = false">
        Formulář byl úspěšně odeslán.
    </TmAlert>
}

@code {
    private ContactFormModel _model = new();
    private bool _isSubmitting;
    private bool _submitSuccess;
    private EditContext? _editContext;

    private readonly List<SelectOption<string>> _departmentOptions =
    [
        SelectOption<string>.From("dev", "Vývoj"),
        SelectOption<string>.From("qa", "Testování"),
        SelectOption<string>.From("pm", "Projektový management"),
        SelectOption<string>.From("hr", "HR"),
        SelectOption<string>.From("sales", "Obchod"),
    ];

    private async Task HandleValidSubmit()
    {
        _isSubmitting = true;
        await Task.Delay(1000); // simulace API
        _submitSuccess = true;
        _isSubmitting = false;
    }

    private void HandleInvalidSubmit()
    {
        // Chyby se zobrazí automaticky přes TmValidationSummary a TmFormValidationMessage
    }

    private void ResetForm()
    {
        _model = new();
        _submitSuccess = false;
    }

    // Helper pro zobrazení chyby konkrétního pole (pro TmFormField)
    private string? GetError(string fieldName)
    {
        if (_editContext is null) return null;
        var field = _editContext.Field(fieldName);
        var messages = _editContext.GetValidationMessages(field);
        return messages.FirstOrDefault();
    }
}
```

### 2. Manuální real-time validace (bez EditForm)

Pro scénáře kde nepotřebujete EditForm a chcete plnou kontrolu nad validací.

```razor
@page "/manual-validation"

<h2>Registrace - manuální validace</h2>

@* TmTextInput s IsValid a ShowValidationIcons *@
<TmTextInput @bind-Value="_username" Label="Uživatelské jméno" Required="true"
    ShowValidationIcons="true"
    IsValid="@GetUsernameValidity()"
    Error="@GetUsernameError()"
    HelpText="3-20 znaků, pouze písmena a čísla"
    OnBlur="ValidateUsername" />

<TmTextInput @bind-Value="_email" Label="Email" Required="true" Type="email"
    LeftIcon="@IconNames.Mail"
    ShowValidationIcons="true"
    IsValid="@GetEmailValidity()"
    Error="@GetEmailError()" />

<TmTextInput @bind-Value="_password" Label="Heslo" Required="true" Type="password"
    ShowValidationIcons="true"
    IsValid="@GetPasswordValidity()"
    Error="@GetPasswordError()"
    HelpText="Min. 8 znaků, velké a malé písmeno, číslo" />

<TmTextInput @bind-Value="_passwordConfirm" Label="Potvrzení hesla" Required="true" Type="password"
    ShowValidationIcons="true"
    IsValid="@(_passwordConfirm.Length > 0 ? _passwordConfirm == _password : null)"
    Error="@(_passwordConfirm.Length > 0 && _passwordConfirm != _password ? "Hesla se neshodují" : null)" />

<TmNumberInput @bind-Value="_age" Label="Věk" Required="true" Min="18" Max="120"
    Error="@(_age.HasValue && (_age < 18 || _age > 120) ? "Věk musí být 18-120" : null)" />

<TmSelect TValue="string" @bind-Value="_country" Label="Země" Required="true"
    Placeholder="Vyberte zemi"
    Error="@(_formSubmitted && _country is null ? "Vyberte zemi" : null)"
    Options="_countryOptions" />

<TmCheckbox @bind-Value="_agreeTerms" Label="Souhlasím s podmínkami" />
@if (_formSubmitted && !_agreeTerms)
{
    <span class="text-red-500 text-sm">Musíte souhlasit s podmínkami</span>
}

<TmToggle @bind-Value="_newsletter" Label="Odebírat newsletter" />

<TmButton Variant="ButtonVariant.Primary" OnClick="SubmitManual"
    Disabled="@(!IsFormValid())">
    Registrovat
</TmButton>

@code {
    private string _username = "";
    private string _email = "";
    private string _password = "";
    private string _passwordConfirm = "";
    private int? _age;
    private string? _country;
    private bool _agreeTerms;
    private bool _newsletter;
    private bool _formSubmitted;

    private bool? GetUsernameValidity() =>
        _username.Length == 0 ? null :
        _username.Length >= 3 && _username.Length <= 20 &&
        System.Text.RegularExpressions.Regex.IsMatch(_username, @"^[a-zA-Z0-9]+$");

    private string? GetUsernameError() =>
        _username.Length == 0 ? null :
        _username.Length < 3 ? "Min. 3 znaky" :
        _username.Length > 20 ? "Max. 20 znaků" :
        !System.Text.RegularExpressions.Regex.IsMatch(_username, @"^[a-zA-Z0-9]+$")
            ? "Pouze písmena a čísla" : null;

    private bool? GetEmailValidity() =>
        _email.Length == 0 ? null : _email.Contains("@") && _email.Contains(".");

    private string? GetEmailError() =>
        _email.Length == 0 ? null :
        !_email.Contains("@") || !_email.Contains(".") ? "Neplatný email" : null;

    private bool? GetPasswordValidity()
    {
        if (_password.Length == 0) return null;
        return _password.Length >= 8 &&
            _password.Any(char.IsUpper) &&
            _password.Any(char.IsLower) &&
            _password.Any(char.IsDigit);
    }

    private string? GetPasswordError()
    {
        if (_password.Length == 0) return null;
        if (_password.Length < 8) return "Min. 8 znaků";
        if (!_password.Any(char.IsUpper)) return "Chybí velké písmeno";
        if (!_password.Any(char.IsLower)) return "Chybí malé písmeno";
        if (!_password.Any(char.IsDigit)) return "Chybí číslo";
        return null;
    }

    private bool IsFormValid() =>
        GetUsernameValidity() == true &&
        GetEmailValidity() == true &&
        GetPasswordValidity() == true &&
        _passwordConfirm == _password &&
        _age is >= 18 and <= 120 &&
        _country is not null &&
        _agreeTerms;

    private void ValidateUsername(FocusEventArgs e)
    {
        // Validace při opuštění pole (onblur)
        StateHasChanged();
    }

    private void SubmitManual()
    {
        _formSubmitted = true;
        if (!IsFormValid()) return;
        // ... odeslat data
    }

    private readonly List<SelectOption<string>> _countryOptions =
    [
        SelectOption<string>.From("cz", "Česká republika"),
        SelectOption<string>.From("sk", "Slovensko"),
        SelectOption<string>.From("de", "Německo"),
    ];
}
```

### 3. Programatická FluentValidation (bez komponenty)

```csharp
// Programatické napojení FluentValidation
var editContext = new EditContext(model);
editContext.AddFluentValidation(serviceProvider);
// Nyní validace reaguje na OnFieldChanged a OnValidationRequested automaticky
```

#### Chyby ze serveru (externí vrstva) a `ClearExternalFailureOnFieldChange`

`FluentValidationSubscription.SetExternalFailures(...)` vloží do stejného message store i chyby, které nevznikly lokální validací (typicky odpověď serveru 422). Přežívají každé lokální přepočtení, dokud je nenahradíte dalším `SetExternalFailures` nebo `Clear()`.

Volitelné `FluentValidationOptions.ClearExternalFailureOnFieldChange` (opt-in, výchozí `false`) odstraní externí chybu pole ve chvíli, kdy uživatel pole upraví, takže pod novou hodnotou nezůstane zastaralá serverová zpráva:

```csharp
// Model s kolekcí: Items[i].Email – několik položek sdílí stejný název pole "Email"
var editContext = new EditContext(model);
var subscription = editContext.AddFluentValidation(serviceProvider, new FluentValidationOptions
{
    ClearExternalFailureOnFieldChange = true,
    // "Items[3].Email" → pole Email konkrétní položky (objekt + název pole)
    FieldMapper = failure => ParseItemIndex(failure.PropertyName) is { } i
        ? new FieldIdentifier(model.Items[i], "Email")
        : null,   // null = výchozí mapování (editContext.Field(PropertyName))
});

subscription.SetExternalFailures(serverFailures);   // 422 → chyby pod Items[3].Email a Items[5].Email
// uživatel upraví Items[3].Email → zmizí jen externí chyba této položky,
// stejné pole jiné položky (Items[5].Email) si zprávu drží
```

- Porovnává se **namapovaný** `FieldIdentifier` (po `FieldMapper`), ne holý název vlastnosti — cesta `Items[3].Email` namapovaná na `new FieldIdentifier(model.Items[3], "Email")` se smaže úpravou `Items[3].Email`, zatímco stejné pole jiné položky zůstane.
- Výchozí mapování klíčuje na `EditContext.Model`, takže vnořené vlastnosti a `ModelProvider` s jiným modelem než `EditContext.Model` potřebují `FieldMapper`, který vrací identifikátor vnořeného objektu (jinak se `FieldIdentifier` chyby nikdy neshoduje s upraveným polem a chyba se nesmaže).
- Mazání proběhne před lokální (member / full-model) validací a platí i při `OnFieldChanged = FieldChangedValidation.None`.
- Další `SetExternalFailures` vrstvu nahradí, takže chyba upraveného pole se vrátí, pokud ji server znovu vrátí.
- Serverová odpověď, která dorazí **po** editaci, chybu vrátí (nahrazuje vrstvu, neví, že pole už uživatel změnil); rozpracované odpovědi, které se už nehodí, si host zahazuje sám (např. zrušením požadavku nebo ignorováním zastaralé odpovědi).
- Výchozí `false` zachovává dosavadní chování (externí chyby žijí do výměny nebo `Clear()`).

---

## Přehled enumů

### ButtonType
`Button` | `Submit` | `Reset`

### ButtonVariant
`Primary` | `Secondary` | `Ghost` | `Danger` | `Outline` | `Link` | `Default`

### ButtonSize
`Xs` | `Sm` | `Md` | `Lg`

### AlertSeverity
`Info` | `Success` | `Warning` | `Error`

### AlertVariant
`Soft` | `Filled` | `Outlined`

### BadgeVariant
`Default` | `Primary` | `Success` | `Danger` | `Warning` | `Info`

### BadgeSize / BadgeStyle
`Sm` | `Md` — `Filled` | `Outline` | `Subtle`

### ModalSize
`Small` | `Medium` | `Large` | `XLarge` | `Fullscreen`

### ModalPosition
`Center` | `Top` | `Bottom`

### DialogType
`Alert` | `Confirm` | `Prompt` | `Custom`

### DialogVariant
`Info` | `Success` | `Warning` | `Error`

### SpinnerSize
`Xs` | `Sm` | `Md` | `Lg`

### SpinnerColor
`Current` | `Primary` | `White`

### IconSize
`Xs` | `Sm` | `Md` | `Lg` | `Xl`

### IconColor
`Current` | `Primary` | `Danger` | `Success` | `Warning` | `Muted`

---

## Design Token System

Tempo.Blazor používá CSS Custom Properties (CSS variables) pro konzistentní design napříč všemi komponentami.

### Základní struktura

```css
:root {
  /* Colors */
  --tm-color-primary: #3b82f6;
  --tm-color-success: #22c55e;
  --tm-color-warning: #f59e0b;
  --tm-color-danger: #ef4444;
  
  /* Spacing */
  --tm-space-1: 0.25rem;
  --tm-space-2: 0.5rem;
  --tm-space-3: 0.75rem;
  --tm-space-4: 1rem;
  
  /* Typography */
  --tm-font-sans: 'Inter', system-ui, sans-serif;
  --tm-font-size-sm: 0.875rem;
  --tm-font-size-md: 1rem;
  
  /* Border Radius */
  --tm-radius-sm: 0.25rem;
  --tm-radius-md: 0.375rem;
  
  /* Shadows */
  --tm-shadow-sm: 0 1px 2px 0 rgb(0 0 0 / 0.05);
  --tm-shadow-md: 0 4px 6px -1px rgb(0 0 0 / 0.1);
}
```

### Barevné tokeny

| Token | Popis | Výchozí |
|-------|-------|---------|
| `--tm-color-primary` | Primární barva | `#3b82f6` |
| `--tm-color-success` | Úspěch | `#22c55e` |
| `--tm-color-warning` | Varování | `#f59e0b` |
| `--tm-color-danger` | Nebezpečí | `#ef4444` |
| `--tm-bg-surface` | Pozadí komponenty | `#ffffff` |
| `--tm-bg-surface-secondary` | Sekundární pozadí | `#f8fafc` |
| `--tm-border-color` | Barva ohraničení | `#e2e8f0` |
| `--tm-text-primary` | Primární text | `#0f172a` |
| `--tm-text-secondary` | Sekundární text | `#475569` |

### Spacing tokeny

| Token | Hodnota |
|-------|---------|
| `--tm-space-1` | 0.25rem (4px) |
| `--tm-space-2` | 0.5rem (8px) |
| `--tm-space-3` | 0.75rem (12px) |
| `--tm-space-4` | 1rem (16px) |
| `--tm-space-5` | 1.25rem (20px) |
| `--tm-space-6` | 1.5rem (24px) |
| `--tm-space-8` | 2rem (32px) |
| `--tm-space-10` | 2.5rem (40px) |

### Přizpůsobení v aplikaci

```css
/* V index.html nebo app.css */
:root {
  --tm-color-primary: #your-brand-color;
  --tm-font-sans: 'Your Font', sans-serif;
  --tm-radius-md: 8px;
}
```

### Dark mode

Tempo.Blazor podporuje automatický dark mode pomocí `data-theme` atributu:

```html
<html data-theme="dark">
```

Nebo dynamicky přes `ThemeService`:

```razor
@inject ThemeService ThemeService

<button @onclick="ThemeService.Toggle">Toggle Theme</button>
```

Dark mode tokeny jsou definovány v `tokens-dark.css` a automaticky se aplikují při `data-theme="dark"`.

### AvatarSize
`Xs` | `Sm` | `Md` | `Lg` | `Xl` | `Xxl`

### AvatarShape
`Circle` | `Square`

### AvatarColor
`Gray` | `Red` | `Orange` | `Green` | `Blue` | `Purple` | `Pink`

### TabVariant
`Line` | `Pill` | `Enclosed`

### CardVariant
`Default` | `Elevated` | `Outlined`

### TooltipPosition / PopoverPosition
`Top` | `Bottom` | `Left` | `Right`

### MultiSelectMode
`Chip` | `Delimiter` | `CheckBox`

### RadioLayout
`Vertical` | `Horizontal`

### DataTableScrollMode
`Pagination` | `Virtualized`

### ColumnAlign
`Left` | `Center` | `Right`

### DrawerPosition
`Right` | `Left`

### ChartType
`Bar` | `Line` | `Pie` | `Donut` | `HorizontalBar`

### ProgressBarVariant
`Default` | `Success` | `Warning` | `Error` | `Gradient`

### SkeletonVariant
`Text` | `Circle` | `Rect`

### StepperOrientation
`Horizontal` | `Vertical`

### FilterFieldType
`Text` | `Number` | `Date` | `DateTime` | `Boolean` | `Select` | `MultiSelect`

### FilterOperator
`Contains` | `NotContains` | `Equals` | `NotEquals` | `GreaterThan` | `LessThan` | `GreaterOrEqual` | `LessOrEqual` | `Between` | `IsEmpty` | `IsNotEmpty` | `In` | `NotIn`

---

## Diagram Editor

### TmDiagramEditor

Hlavní editor pro tvorbu diagramů. Podporuje více stránek, vrstvy, undo/redo, auto-layout a import/export.

Editor je postaven na jádru `TmEditorShell` (redesign DiagramEditoru, plán 94d441f2): hlavička
(záložky stránek, název dokumentu, pojmenované přepínače panelů, menu „⋯“ s mřížkou/přichytáváním),
jedna příkazová řada na `TmToolbar` (`Overflow=Menu`, přetečení „More“), ukotvený toolbox vlevo,
inspektor vpravo a stavová lišta (zoom + přepínač Read-only). Detaily kontraktů viz
[docs/diagram-editor.md](docs/diagram-editor.md).

Nástroj **Edge/Spojnice** umí kreslit i volné čáry kdekoli na plátně:

- **Tažením** na prázdném plátně vznikne jednoduchá jednosegmentová hrana s plovoucími konci.
- **Klikem** (bez tažení) na prázdné plátno se zahájí kreslení *polyčáry* — další kliky přidávají body polyline, dvojklik / Enter čáru ukončí v aktuální pozici kurzoru (jako plovoucí konec), klik na port / uzel / hranu čáru ukončí s navázáním. **Escape** nebo pravé tlačítko rozpracovanou polyčáru zahodí.

#### Toolbar kontrakt (stabilní veřejné API)

Vnoření hostitelé (např. Modeling preview) se opírají o kontrakt, nikdy o poziční CSS selektory
interního DOM toolbaru:

- `ToolbarPreset` — `Full` (výchozí, všechny skupiny) nebo `Viewer` (jen `zoom`, `view`, `search`,
  `export`; bez přepínače read-only).
- `ToolbarGroups` — volitelné flagy (`DiagramToolbarGroups`), `null` = podle presetu.
- `data-tm-group` — každá skupina nese stabilní atribut z frozen sady `history | clipboard | tools
  | format | insert | arrange | search | panels | zoom | view | canvas-size | layout | export |
  templates | import | readonly`. Kde přesně skupina renderuje (hlavička / řada toolbaru / stavová
  lišta / menu More) je layout detail — hodnoty atributů a sada skupin jsou kontrakt.
- `HeaderStart` / `HeaderActions` — sloty pro akce hostitele v první (hlavičkové) řadě.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `DiagramDocument?` | `null` | Aktivní dokument |
| `DocumentChanged` | `EventCallback<DiagramDocument>` | — | Vyvoláno po každé mutaci |
| `ReadOnly` | `bool` | `false` | Pouze pro čtení (nikdy se nepřiřazuje uvnitř komponenty) |
| `IsReadOnly` | `bool` (get) | — | Efektivní stav `ReadOnly \|\| _userReadOnly`; vnitřní přepínač Read-only mění jen uživatelskou část |
| `ToolbarPreset` | `DiagramToolbarPreset` | `Full` | Sada skupin toolbaru (`Full` / `Viewer`) |
| `ToolbarGroups` | `DiagramToolbarGroups?` | `null` | Explicitní flagy skupin (přepíše preset) |
| `HeaderStart` / `HeaderActions` | `RenderFragment?` | `null` | Sloty pro akce hostitele v hlavičce |
| `InspectorLayout` | `DiagramInspectorLayout` | `Tabs` | Inspektor: `Tabs` (Vlastnosti \| Vrstvy) nebo `Stacked` (opt-in sloupcové posloupnost) |
| `MinimapPlacement` | `DiagramMinimapPlacement` | `Auto` | Minimapa: `Auto` (karta na desktopu, overlay od tabletu), `Panel`, `Overlay` |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Režim rozvržení (auto / desktop / tablet / mobile) |
| `LayoutBreakpoints` | `TmLayoutBreakpoints?` | `null` | Vlastní prahy kontejneru (default 768/1200) |
| `ShowStatusBar` | `bool` | `true` | Stavová lišta pod plátnem (zoom, read-only) |
| `ShowTitle` | `bool` | `true` | Editovatelný název dokumentu v hlavičce |
| `ShowToolbox` | `bool` | `true` | Zobrazit panel nástrojů |
| `ShowPropertiesPanel` | `bool` | `true` | Zobrazit panel vlastností |
| `ShowLayersPanel` | `bool` | `true` | Zobrazit panel vrstev |
| `ShowMinimap` | `bool` | `true` | Zobrazit minimapu |
| `ShowToolbar` | `bool` | `true` | Zobrazit toolbar / akční lištu |
| `ShowGrid` | `bool` | `true` | Zobrazit mřížku |
| `GridSize` | `int` | `8` | Velikost buňky mřížky |
| `ShowPageView` | `bool` | `true` | Zobrazit okraje stránky |
| `OnSelectedIdsChanged` | `EventCallback<string[]>` | — | Změna výběru |
| `ExportHttpClientName` | `string` | `""` | Pojmenovaný HttpClient pro export SVG/PNG/PDF |
| `ShowPageTabs` | `bool` | `true` | Fáze 9: `false` schová řadu záložek stránek ve všech layoutech (jednostránkový náhled nemá co přepínat). |
| `FitToViewAsync(mode)` | metoda (`DiagramFitMode`) | — | Fáze 9: veřejný zoom-to-fit (`Page` = obě osy, `Width` = jen šířka kontejneru); zrcadlí `TmDiagramCanvas.FitToView(mode)`. |
| `FitOnDocumentLoad` | `DiagramFitMode?` | `null` | Fáze 9: jeden fit po prvním renderu NOVÉ identity dokumentu; `Width` je fit mobilního náhledu na první načtení. |
| `ShowMobileZoomOverlay` | `bool?` | `null` | Fáze 9: plovoucí pilulka − \| % \| + \| fit; `null` drží dosavadní pravidlo (mobilní layout + toolbar + Zoom skupina), `true` ji ukáže i bez chrome. |
| `MinimapInitiallyCollapsed` | `bool` | `false` | Fáze 9: nasadí kartu/overlay minimapy jednou sbalenou (Modeling tablet dialog); mobilní pravidlo X1 se nemění. |
| `PreferredStencilIds` | `IReadOnlyList<string>?` | `null` | Fáze 15: id šablon připíchnuté jako PRVNÍ knihovna toolboxu (`data-library-id="notation-palette"`, `data-pinned="true"`); ostatní knihovny startují sbalené, hledání je rozbalí všude. Neznámá id se ignorují. |
| `PreferredStencilsLabel` | `string?` | `null` | Fáze 15: popis připíchnuté knihovny (Modeling předává zobrazované jméno notace); ignoruje se bez `PreferredStencilIds`. |
| `Class` | `string?` | `null` | Volitelná CSS třída |

**`TmDiagramStencilIcon` (Fáze 15):** veřejná miniatura šablony (`StencilId`, `Size`, `Class`) se
stejnou text-trimming pipeline jako dlaždice toolboxu — pro hostitele, kteří prezentují šablony
mimo toolbox (Modeling paleta a legenda). Vždy `aria-hidden="true"`; neznámé id renderuje
generický fallback (`data-fallback="true"`).

```razor
<TmDiagramStencilIcon StencilId="bpmn2.task.user" Size="1rem" />
```

#### Responzivní rozsah (G2)

- **Desktop (≥ 1200):** plná editace i kompletní chrome (hlavička, příkazová řada, ukotvené panely,
  stavová lišta, karta minimapy).
- **Tablet (768–1199):** stejné ukotvené panely přes `TmEditorShell`, dotykové gesta, 44px úchyty
  pro prst, plovoucí minimapa, dlouhé podržení = kontextové menu. Plná editace zůstává.
- **Mobil (< 768):** prohlížení + lehké úpravy — canvas a nemodální spodní sheet (peek/half/full)
  s paletou *Shapes* a inspektorem *Vlastnosti \| Vrstvy*, akční lišta (Select/Pan/Vlastnosti,
  export v „More“), plovoucí zoom pilulka a minimapa, tap-insert z palety, undo/redo, mazání,
  viditelnost/zámek/aktivní vrstva. **Resize/rotate, kreslení hran, zarovnání/rozdělení, layout a
  import jsou až od tabletu.** Přepínače úchytů: `TmDiagramCanvas.ShowTransformHandles` /
  `ShowConnectArrows`.

### TmDiagramCanvas

SVG plátno diagramu. Používá **jednotnou 4-pane architekturu** inspirovanou draw.io / mxGraph:

- `.tm-diagram-bg-pane` — pozadí stránky, mřížka, group bounds (model-level).
- `.tm-diagram-scene-pane` — scéna s uzly a hranami v globálním Z-orderu (interleaving podle `ZIndex`). Uzly obsahují nativní SVG tvar (`<rect>`, `<ellipse>`, `<polygon>`) pro jednoduché stencily a `<foreignObject>` s HTML obsahem pro komplexní stencily.
- `.tm-diagram-overlay-pane` — výběrové obrysy (`<rect>`) a drop-target highlighty.
- `.tm-diagram-decorator-pane` — resize/rotate handles a connect arrows.

Zoom a pan jsou řízeny výhradně přes SVG `viewBox` — žádný duplicitní CSS transform, žádný drift mezi souřadnými systémy.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `DiagramDocument?` | `null` | Zobrazovaný dokument |
| `ReadOnly` | `bool` | `false` | Pouze pro čtení |
| `ShowGrid` | `bool` | `true` | Zobrazit mřížku |
| `GridSize` | `int` | `8` | Velikost buňky mřížky |
| `ShowPageView` | `bool` | `true` | Zobrazit okraje stránky |
| `Zoom` | `double` | `1.0` | Aktuální přiblížení (dvousměrně přes `ZoomChanged`) |
| `ShowTransformHandles` | `bool` | `true` | Resize/rotate úchyty výběru (mobil je skrývá — G2) |
| `ShowConnectArrows` | `bool` | `true` | Šipky pro kreslení hran na portech (mobil je skrývá — G2) |
| `Class` | `string?` | `null` | Volitelná CSS třída |

### TmDiagramSqlImportDialog

Dialog pro import SQL DDL a generování ER diagramu.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Viditelnost dialogu |
| `OnClose` | `EventCallback` | — | Zavření dialogu |
| `OnImport` | `EventCallback<SqlImportResult>` | — | Import výsledku |

#### Použití

```razor
<TmDiagramSqlImportDialog Show="@_showDialog"
                          OnClose="() => _showDialog = false"
                          OnImport="HandleSqlImport" />
```

### TmDiagramCsvImportDialog

Dialog pro import CSV dat a generování diagramů (organizační struktura, flowchart, timeline).

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Viditelnost dialogu |
| `OnClose` | `EventCallback` | — | Zavření dialogu |
| `OnImport` | `EventCallback<CsvImportResult>` | — | Import výsledku |

#### Použití

```razor
<TmDiagramCsvImportDialog Show="@_showDialog"
                          OnClose="() => _showDialog = false"
                          OnImport="HandleCsvImport" />
```

---

## Knihovna dokumentů (Document Library)

Sdílená vrstva pro procházení, otevírání a vkládání dokumentů vytvořených editory wireframů,
diagramů a tabulek. Umožňuje znovupoužít existující dokument jako blok jinde (např. v NotionEditoru)
a poskytuje stejnou abstrakci nástrojům MCP (`Tempo.Blazor.Mcp`).

### ITempoDocumentLibraryProvider

Generický poskytovatel **metadat** a organizace dokumentů (z `Tempo.Blazor.Abstractions`,
namespace `Tempo.Blazor.DocumentLibrary`). Pracuje pouze s metadaty — vlastní obsah dokumentu se
načítá/ukládá přes kind-specifické providery (`IWireframeDocumentProvider` atd.).

| Člen | Typ | Popis |
|------|-----|-------|
| `Capabilities` | `DocumentLibraryCapabilities` | Které management operace provider podporuje (flagy). |
| `GetFolderTreeAsync` | `Task<DocumentLibraryFolder>` | Strom složek pro daný `kind` (ploché úložiště vrátí kořen bez potomků). |
| `BrowseAsync` | `Task<DocumentLibraryPage>` | Jedna stránka záznamů odpovídající `DocumentLibraryQuery`. |
| `GetEntryAsync` | `Task<DocumentLibraryEntry?>` | Metadata jednoho dokumentu (vč. `PreviewSvg` a `ModifiedAt`) nebo `null`, pokud už neexistuje. |
| `CreateFolderAsync` | `Task<DocumentLibraryFolder>` | Vytvoří složku (vyžaduje `CreateFolder`). |
| `RenameDocumentAsync` / `RenameFolderAsync` | `Task` | Přejmenování (vyžaduje `Rename`). |
| `DeleteDocumentsAsync` / `DeleteFolderAsync` | `Task` | Smazání (vyžaduje `Delete`). |

`DocumentLibraryCapabilities` (Flags): `None`, `CreateFolder`, `Rename`, `Delete`, `Search`, `All`.
Read-only úložiště vrací `None` a dialog nabídne jen procházení/otevření.

`TempoDocumentKind`: `Wireframe`, `Diagram`, `Spreadsheet` (serializuje se jako camelCase string
pro čitelnost AI/MCP).

> Mazání dokumentu neodstraní odkazy na něj jinde (např. bloky v NotionEditoru) — takové odkazy
> degradují do stavu „nenalezeno".

### TmDocumentOpenDialog

Dialog „Otevřít dokument" ve stylu Wordu nad `ITempoDocumentLibraryProvider`: strom složek,
drobečková navigace, prohledávatelný seznam/mřížka dokumentů, volitelná správa složek/dokumentů
a volba **odkaz vs. kopie**. Po potvrzení vyvolá `DocumentOpenResult`.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Provider` | `ITempoDocumentLibraryProvider` | **povinný** | Procházená knihovna. |
| `Kind` | `TempoDocumentKind` | `Wireframe` | Druh dokumentů k zobrazení. |
| `Open` | `bool` | `false` | Zda je dialog zobrazen. |
| `OpenChanged` | `EventCallback<bool>` | — | Otevření/zavření dialogu (dvousměrná vazba). |
| `ShowModeToggle` | `bool` | `true` | Nabídnout volbu odkaz/kopie. |
| `DefaultMode` | `DocumentOpenMode` | `Link` | Výchozí režim vložení (`Link` nebo `Copy`). |
| `OnSelected` | `EventCallback<DocumentOpenResult>` | — | Vyvoláno s vybraným dokumentem po potvrzení. |
| `OnCancelled` | `EventCallback` | — | Vyvoláno při zrušení. |
| `PageSize` | `int` | `50` | Velikost stránky při procházení. |
| `SearchDebounceMs` | `int` | `300` | Debounce vyhledávání v ms (0 v testech). |
| `ShowRecent` | `bool` | `false` | Opt-in uzel „Nedávné“ ve stromu (řazení podle `ModifiedAt` přes `BrowseAsync`, bez změny provideru). |
| `LayoutMode` | `TmLayoutMode` | `Auto` | `Auto` měří šířku těla dialogu (< 640 px = celoobrazovkový panel s drill-down složkami); `Desktop`/`Tablet`/`Mobile` rozložení vynutí (testy). |

`DocumentOpenResult`: `DocumentId` (Guid), `Kind` (`TempoDocumentKind`), `Mode`
(`DocumentOpenMode`), `Name` (string?).

`DocumentOpenMode`:

- **`Link`** — odkaz na původní dokument; konzument zůstává v synchronizaci s pozdějšími úpravami.
- **`Copy`** — vloží nezávislou kopii; konzument není pozdějšími úpravami originálu dotčen.

**Rozložení (wireframe plán ce19aa8c, fáze 8–9).** Desktop/tablet: modální okno XLarge, sbalitelný WAI-ARIA strom (`.tm-dod-tree-node`, roving tabindex), drobečková navigace, řazení, vždy viditelné (případně zakázané) Rename/Delete a volba Link/Copy jako radio karty. Pod 640 px těla dialogu je z dialogu **celoobrazovkový panel**: bez stromu, složky jsou řádky `button.tm-dod-folder-row` s tlačítkem zpět, dokumenty dvouřádkové s náhledem `PreviewSvg` a menu „⋯“, akce New folder/Rename/Delete jsou `TmMobileActionBar` v patičce vedle Open, dvojklik/dvojtap jen vybírá, tlačítko `.tm-dod-cancel` zde není (zavírá hlavička). Veřejné API, `DocumentOpenResult` i `ITempoDocumentLibraryProvider` jsou beze změny.

### TmWireframePagesPanel

Seznam stránek wireframu (číslovaný, klik přepíná, menu „⋯“ na řádku: Rename, Duplicate, Move up/down, Delete; F2 přejmenuje, Alt+↑/↓ změní pořadí, tažení je jen bonus). Používá ho `TmWireframeEditor` v záložce **Pages** při `PageNavigation="WireframePageNavigation.Panel"` (výchozí `Tabs` ponechá horizontální záložky). Parametry: `Document`, `DocumentChanged`, `ActivePageChanged`, `ReadOnly`, `ShowTitle`, `Class`. Kontrakt editoru (rozvržení desktop/tablet/mobil, stabilní skupiny `data-tm-group`, `WireframeElement.Name`, předvolby zařízení, dotyk a ne-drag alternativy): [docs/wireframe-editor.md](docs/wireframe-editor.md).
#### Použití

```razor
<TmDocumentOpenDialog Provider="@LibraryProvider"
                      Kind="TempoDocumentKind.Wireframe"
                      @bind-Open="_openDialogVisible"
                      OnSelected="HandleSelectedAsync" />
```

### Vkládání existujících dokumentů v NotionEditoru

Bloky `TmNotionWireframeBlock`, `TmNotionDiagramBlock` a `TmNotionSpreadsheetBlock` umí kromě
tvorby nového dokumentu vložit i **existující** dokument z knihovny. Když je editoru předán
`DocumentLibraryProvider`, prázdný blok nabídne akci „Vložit existující…", která otevře
`TmDocumentOpenDialog`. Podle zvoleného režimu blok buď **odkáže** na původní dokument (a živě se
obnovuje při jeho změnách), nebo vloží jeho **hlubokou kopii**.

`TmNotionEditor` / `NotionEditorContext` přijímá:

| Parametr | Typ | Popis |
|----------|-----|-------|
| `DocumentLibraryProvider` | `ITempoDocumentLibraryProvider?` | Knihovna pro vkládání existujících dokumentů (bez ní se akce „Vložit existující" nezobrazí). |
| `DocumentChangeNotifier` | `ITempoDocumentChangeNotifier?` | Volitelné živé obnovení odkazovaných bloků. |

Odkazovaný blok zobrazuje serverový SVG náhled a obnoví ho, když přijde změna pro jeho dokument.
Pokud byl odkazovaný dokument smazán, blok degraduje do stavu „nenalezeno" s možností odstranění.

### ITempoDocumentChangeNotifier — živé obnovení

Klientská abstrakce (z `Tempo.Blazor.Abstractions`) pro odběr změn konkrétních dokumentů bez
pollingu. Otevřený editor nebo vložený blok se přihlásí k odběru těch dokumentů, které zobrazuje,
a obnoví se, když `Changed` nastane pro některý z nich.

| Člen | Popis |
|------|-------|
| `event Func<TempoDocumentChange, CancellationToken, Task>? Changed` | Vyvoláno při změně odebíraného dokumentu. |
| `SubscribeAsync(kind, documentId, ct)` | Začne přijímat změny daného dokumentu. |
| `UnsubscribeAsync(kind, documentId, ct)` | Přestane přijímat změny. |

`TempoDocumentChange` nese `Kind`, `DocumentId`, `ChangeType` (`Saved`/`Deleted`/…), `ModifiedAt`
a volitelný `Origin` (např. `"mcp"`), aby odběratel mohl ignorovat ozvěny vlastních zápisů.

`Tempo.Blazor.Collaboration` poskytuje `SignalRTempoDocumentChangeNotifier` (klientská strana přes
SignalR hub) a publikaci na straně serveru přes `ITempoDocumentChangePublisher`. Pro testy a
single-process scénáře je k dispozici `InProcessTempoDocumentChangeBus`.

> Změny publikuje **úložiště** po úspěšném uložení, nikoli MCP nástroje — tím se zabrání dvojímu
> obnovení.

### MCP nástroje pro wireframe

Balíček `Tempo.Blazor.Mcp` vystavuje wireframe knihovnu jako nástroje Model Context Protocolu, aby
LLM mohl navrhovat a číst wireframy (procházení komponent, dávkové operace, validace, implementační
brief). Hostuje se přes `AddTempoWireframeMcpTools()` + `AddMcpServer().WithToolsFromAssembly(…)`.
Detaily, kontrakt výsledků a optimistický concurrency model viz `src/Tempo.Blazor.Mcp/README.md`.

---

## Reporting

Reporting komponenty jsou v samostatném balíčku `Tempo.Blazor.Reporting`. Používají definice z
`Tempo.Reporting.Abstractions` a lokální nebo vzdálený zdroj implementující `IReportSource`.

> **Report Server (BE server).** Níže popsané `Tm*` komponenty (`TmReportViewer`,
> `TmReportParameterPanel`, `TmReportExplorer`, `TmReportDesigner`) jsou knihovní komponenty
> pro embedding. Samostatný **Tempo Report Server** (katalog, render API, API klíče, plánování
> e-mailem, oprávnění, audit) a jeho aplikační stránky (`ReportsPage`, `ReportDesignerPage`,
> `DataSourcesPage`, `SchedulesPage`, `PermissionsPage`, `RevisionsPage`, `ApiKeysPage`) +
> diagnostický `RenderModeMarker` jsou popsané v [docs/report-server.md](docs/report-server.md).
> Krok-za-krokem workflow (report → nahrání přes API → PDF → API klíč → plán e-mailem) je v
> [docs/report-server-tutorial.md](docs/report-server-tutorial.md).

### Instalace

```csharp
using Tempo.Blazor.Reporting.Configuration;

builder.Services.AddTempoBlazorReporting();
```

```html
<link href="_content/Tempo.Blazor.Reporting/css/tempo-blazor-reporting.css" rel="stylesheet" />
```

### TmReportViewer

Canvasový report viewer s pagingem, zoomem, přepínatelným panelem parametrů, refresh akcí, printem
a exportem do PDF/CSV/XLSX. Umí běžet nad lokálním `EmbeddedReportSource` i vzdáleným
`RemoteReportSource`.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ReportSource` | `IReportSource?` | `null` | Zdroj metadat, snapshotu a exportů. |
| `ParameterValues` | `IReadOnlyDictionary<string, ReportParameterValue>?` | `null` | Počáteční hodnoty parametrů. |
| `AutoLoad` | `bool` | `true` | Automaticky renderovat po načtení metadat. |
| `ShowParameterPanel` | `bool` | `true` | Zobrazit panel parametrů po načtení. |
| `ShowParameterPanelToggle` | `bool` | `true` | Zobrazit toolbar tlačítko pro parametry. |
| `Height` | `string?` | `"720px"` | CSS výška vieweru. |
| `CultureName` | `string` | `"en-US"` | Kultura předaná do render pipeline. |
| `TenantId` | `string` | `""` | Tenant/scope pro zdroj reportu. |
| `UserId` | `string` | `""` | Uživatel pro audit/data provider. |
| `Class` | `string?` | `null` | Další CSS třídy. |
| `SnapshotChanged` | `EventCallback<ReportSnapshot>` | — | Vyvoláno po renderu snapshotu. |
| `PdfExported` / `CsvExported` / `XlsxExported` | `EventCallback<ReportViewerExportResult>` | — | Vyvoláno po exportu. |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy root elementu. |

#### Použití

```razor
@using Tempo.Blazor.Reporting.Components
@using Tempo.Blazor.Reporting.Models
@using Tempo.Blazor.Reporting.Services

<TmReportViewer ReportSource="_source"
                TenantId="northwind"
                UserId="demo-user"
                CultureName="en-US"
                PdfExported="HandlePdfExported" />
```

### TmReportParameterPanel

Samostatný panel parametrů pro string/number/date/boolean/list hodnoty. Používá metadata
`ReportViewerParameterMetadata`, podporuje single-select i multi-select a kontroluje povinné
hodnoty před odesláním.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Parameters` | `IReadOnlyList<ReportViewerParameterMetadata>` | `[]` | Parametry k vykreslení. |
| `Values` | `IReadOnlyDictionary<string, ReportParameterValue>?` | `null` | Aktuální hodnoty. |
| `OnParameterChanged` | `EventCallback<ReportParameterChangedEventArgs>` | — | Změna jedné hodnoty. |
| `OnSubmit` | `EventCallback<ReportParameterSubmitEventArgs>` | — | Potvrzení hodnot. |
| `Disabled` | `bool` | `false` | Zakáže ovládací prvky. |
| `Class` | `string?` | `null` | Další CSS třídy. |

```razor
<TmReportParameterPanel Parameters="_metadata.Parameters"
                        Values="_values"
                        OnParameterChanged="HandleChanged"
                        OnSubmit="RunReportAsync" />
```

### TmReportExplorer

Katalog reportů se stromem složek, vyhledáváním, přepínáním grid/list režimu, otevřením reportu a
volitelnou správou složek/přesunem reportů.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `RootFolder` | `ReportExplorerFolder?` | `null` | Kořen stromu složek. |
| `Reports` | `IReadOnlyList<ReportExplorerReportItem>` | `[]` | Reporty v katalogu. |
| `CurrentFolderPath` / `CurrentFolderPathChanged` | `string` / `EventCallback<string>` | `"/"` | Vybraná složka. |
| `SearchText` / `SearchTextChanged` | `string` / `EventCallback<string>` | `""` | Vyhledávací dotaz. |
| `ViewMode` / `ViewModeChanged` | `ReportExplorerViewMode` / `EventCallback<ReportExplorerViewMode>` | `Grid` | Grid/list režim. |
| `AllowFolderManagement` | `bool` | `false` | Zobrazit vytvoření složky a přesun reportu. |
| `ReportOpened` | `EventCallback<ReportExplorerReportItem>` | — | Otevření reportu. |
| `CreateFolderRequested` | `EventCallback<ReportExplorerCreateFolderRequest>` | — | Požadavek na složku. |
| `ReportMoveRequested` | `EventCallback<ReportExplorerMoveReportRequest>` | — | Požadavek na přesun. |
| `Class` | `string?` | `null` | Další CSS třídy. |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy. |

```razor
<TmReportExplorer RootFolder="_root"
                  Reports="_reports"
                  @bind-CurrentFolderPath="_folder"
                  ReportOpened="OpenReportAsync"
                  AllowFolderManagement="true" />
```

### TmReportDesigner

Lehký designer definice reportu. Nabízí page setup, band canvas, výběr elementů, základní palette
(`textBox`, `image`, `shape`, `table`, `chart`), field list, expression editor, validaci, preview a
události pro save draft/publish.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Definition` / `DefinitionChanged` | `ReportDefinition` / `EventCallback<ReportDefinition>` | starter definice | Editovaná definice. |
| `Saved` | `EventCallback<ReportDesignerSaveEventArgs>` | — | Save draft/publish událost. |
| `Class` | `string?` | `null` | Další CSS třídy. |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Další HTML atributy root elementu. |

```razor
<TmReportDesigner Definition="_definition"
                  DefinitionChanged="definition => _definition = definition"
                  Saved="PersistRevisionAsync" />
```

### Související balíčky

- `Tempo.Reporting.Abstractions` — definice reportu, JSON serializer, validace, data provider
  kontrakty a `docs/report-definition.schema.json`.
- `Tempo.Reporting.Engine` — processing, layout, snapshoty, PDF/PNG rendering a CSV/XLSX export.
- `Tempo.Blazor.Reporting` — Blazor komponenty, embedded/remote report source a klientské assety.

---

## Modeling

Balíček `Tempo.Blazor.Modeling` převádí sémantický model (profily BPMN, UML, ArchiMate, ERD) na diagram a
přehrává ho. Kompletní kontrakt — rozvržení dle MO1/G2, parametry, stabilní DOM a CSP-safe modul — je v
[docs/modeling-editor.md](docs/modeling-editor.md); demo stránka je `/modeling-editor` (scénáře
`?scenario=drag-readonly|error|performance-large|bpmn2-*|uml25-*|step-attributes` a deep linky
`?provider=|notation=|viewpoint=|editing=1`). Od 2.11.0 balíček model i **autorsky** mění (change set v2,
writer capabilities `Content|Structure|Layout`, property schema + lookupy, `TmModelingViewer`, MCP parita);
recept pro hostitele (writer s optimistickou konkurencí, schéma, chyby, MCP) je
[docs/modeling-hosting-guide.md](docs/modeling-hosting-guide.md).

Související headless balíček **`Tempo.Blazor.Modeling.BpmnXml`** (2.11.0; žádná UI závislost, jen
`Tempo.Blazor.Abstractions`) převádí BPMN 2.0 XML ⇄ `ModelingModelDto` deterministicky a s reportem
ztrát: bezpečný import (DTD prohibit, limity velikosti/hloubky/počtu), BPMNDI views + headless
`BpmnAutoLayout`, export do schéma-validního XML (`Standard`/`WithHostExtensions` profily, host
extension namespace `https://tempo.blazor/schemas/bpmn-extensions`), Camunda/Signavio/Bizagi tool
pluginy a MCP nástroje `modeling_import_bpmn`/`modeling_export_bpmn`. Uživatelská příručka:
[docs/modeling-bpmn-xml.md](docs/modeling-bpmn-xml.md).

### TmModelingEditor

Pracovní plocha editoru: hlavička (titulek + stavový badge, volitelný select Poskytovatel, Notace/Pohled),
strom modelu, náhled diagramu se sbalitelným panelem Nálezů, inspektor se záložkami **Properties | Relations | Source**,
stavový řádek. Rozvržení řeší z **vlastního kontejneru** (768/1200): desktop ≥1200 renderuje přes jádrový
`TmEditorShell`, tablet 768–1199 je Overlay (drawer/sheet, nejvýše jeden otevřený, oba zavřené po načtení),
mobil <768 je G2 prohlížení + lehké úpravy (tab strip Preview | Tree | Inspector | Issues, status card,
akční lišta, bez dragu). Dialog „Otevřít v editoru" je jádrový `TmModal` + `TmFocusScope`.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `ProviderKey` | `string?` | `null` | Klíč poskytovatele sémantického modelu. |
| `ShowProviderSelector` | `bool` | `false` | Zobrazit labelovaný select Poskytovatel v hlavičce (MO3); jinak zůstává chip hostiteli. |
| `ProviderKeyChanged` / `OnProviderChanged` | `EventCallback<string?>` | — | Partner `@bind-ProviderKey`; výběr přenačte model. |
| `ProviderDisplayName` | `Func<string, string>?` | `null` | Resolver zobrazovaného jména pro select i chip. |
| `NotationKey` / `ViewpointKey` | `string?` | `null` | Předávají se poskytovateli/generátoru; změny hlásí `OnNotationChanged` / `OnViewpointChanged`. |
| `OnDiagramGenerated` / `OnOpenInEditor` | `EventCallback<DiagramDocument>` | — | Po generování / otevření v plném editoru. |
| `AllowNodeDrop` | `bool` | `true` | Znovupoužití prvku ze stromu do náhledu (drag i ne-drag alternativa); `false` odebere obojí. |
| `TreeGrouping` | `ModelingTreeGrouping` | `Auto` | Fáze 12: `Auto` renderuje hierarchii `ParentId`, jakmile má alespoň jeden prvek rodiče; jinak ploché skupiny `SemanticType`. |
| `AllowModelEditing` | `bool` | `false` | Fáze 14: zapne editaci inspektoru — aktivní jen s registered `IModelingModelWriter` nebo `OnModelChanged`. |
| `SaveMode` | `ModelingSaveMode` | `Manual` | Fáze 14: `Manual` agreguje sadu změn do `SaveModelChangesAsync()`; `Immediate` volá writer po každém commitu pole. |
| `OnModelChanged` | `EventCallback<ModelingModelChangedEventArgs>` | — | Po každém commitu pole (sada změn + aktuální model); samostatně udělá z hostitele vlastníka persistence. |
| `OnSaveCompleted` | `EventCallback` | — | Po dokončeném uložení (úspěch, konflikt i selhání). |
| `ShowPreviewLegend` | `bool` | `true` | Fáze 15: karta notanční legendy nad plátnem náhledu (desktop/tablet) a „Legenda“ v mobilním „⋯“; `false` vrací vzhled před Fází 15. |
| `OnNodeDropped` | `EventCallback<ModelingNodeDroppedEventArgs>` | — | Po dropu i po ne-drag insertu (stejný kontrakt). |
| `LayoutMode` / `InitialMode` / `LayoutBreakpoints` | — | `Auto` / `Desktop` / `(768, 1200)` | Řízení rozvržení z vlastního kontejneru. |
| `Height` | `string?` | `null` | Bloková výška editoru (CSS délka); `null` drží kontrakt `min(768px, 100vh - 32px)`. |
| `PersistKey` | `string?` | `null` | Klíč localStorage pro šířky panelů shellu (výchozí `{TestIdPrefix}-modeling-editor`). |
| `ModelLoaderOverride` | delegát | `null` | Loader pro hostitele/testy bez registrace provideru. |
| `Class` | `string?` | `null` | Doplňková CSS třída. |

```razor
<TmModelingEditor ProviderKey="_providerKey"
                  ShowProviderSelector="true"
                  ProviderKeyChanged="HandleProviderChanged"
                  ProviderDisplayName="ResolveDisplayName"
                  OnDiagramGenerated="HandleGenerated" />
```

### TmModelingViewer

Chrome-less read-only prezentace modelu pro portály, dokumentaci a diffy — bez stromu, inspektoru, dialogu
i writeru. Plátno kreslí `TmDiagramEditor` v režimu Viewer, overlaye (diff/heatmapa) ale aplikuje na
**vlastní kopii** dokumentu jen přes veřejný model (`Data["viewerState"]`, `["viewerBadge"]`,
`["viewerTitle"]`, `DiagramEdge.Title`), takže nesahá do interních tříd editoru. Textová alternativa je
seznam tlačítek v BFS pořadí (roving tabindex, skupina „Removed" jmenovaná z `BaselineModel`), každý
overlay má textový ekvivalent, `ExportSvgAsync(theme)` vyřeší tokeny do konkrétních barev a tisk řeší
`@media print` blok. Diff overlay umí spočítat i bez Blazoru: `ModelingModelDiff.Compute(baseline, current)`
v Abstractions (používá ho i MCP).

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Model` | `ModelingModelDto` | — (required) | Sémantický model k vykreslení. |
| `ViewId` | `string?` | `null` | Pohled; `null` = výchozí pohled / mřížka bez pohledu. |
| `FitMode` / `Zoom` | `ModelingViewerFitMode` / `double?` | `Width` / `null` | `Width` (jen šířka kontejneru) nebo `Page` (celá stránka); `Zoom = null` = fit. |
| `HighlightElementIds` | `IReadOnlyCollection<string>?` | `null` | Zvýrazněné prvky i vazby. |
| `SelectedElementId` / `SelectedElementIdChanged` | `string?` / `EventCallback<string?>` | `null` | Dvoucestný výběr; `OnElementClick` hlásí prvek i vazbu. |
| `DiffOverlay` / `Heatmap` | `ModelingDiffOverlayDto?` / `ModelingHeatmapDto?` | `null` | Diff (added/removed/changed/layout + změněné vazby) a heatmapa 0..1 s textovým čtením. |
| `ShowLegend` / `ShowElementList` | `bool` | `true` | Notační legenda a textová alternativa (vypnutelná). |
| `ElementListContent` | `RenderFragment<ModelingViewerElementContext>?` | `null` | Nahradí OBSAH řádku, ne řádek/tlačítko (klávesy a ARIA zůstávají vlastnictvím komponenty). |
| `Height` / `LayoutMode` / `Class` / `AriaLabel` | — | `480px` / `Auto` / `null` / `null` | Výška, rozvržení z vlastního kontejneru a popisné atributy. |
| `ShowZoomControls` / `ShowElementListInPrint` | `bool` | `true` / `false` | Ovládání zoomu a opt-in textové alternativy v tisku. |

```razor
<TmModelingViewer Model="_model"
                  ViewId="process-view"
                  DiffOverlay="ModelingModelDiff.Compute(_baseline, _model)"
                  Heatmap="_risk" />
```

### Podpůrné panely

| Komponenta | Účel | Klíčové parametry |
|------------|------|-------------------|
| `TmModelingDiagramPreview` | Náhled vygenerovaného diagramu (read-only `TmDiagramEditor`, preset Viewer) s Primárním „Otevřít v editoru". | `Document`/`DocumentChanged`, `ShowHeader`, `ShowSummary`, `ShowEditActions`, `ShowEmbeddedEditorChrome`, `ShowZoomOverlay` (Fáze 9: pilulka zoomu + fit-to-width první načtení), `ShowLegend`/`LegendEntries`/`LegendDefaultExpanded` (Fáze 15), `OpenInEditorTriggerId`, `AllowNodeDrop`, `OnNodeDropped`; metody `InsertAtViewportCenterAsync(element)` (střed viewportu) a `RefreshViewportAsync()`. |
| `TmModelingDiagramLegend` | Fáze 15: sbalitelná karta notanční legendy (`modeling-preview-legend`) — jen tvary, které dokument skutečně používá, seskupené na Elementy a Relace; data z `ModelingNotationCatalog` (kultura-nezávislá memo, popisky přes `ITmLocalizer`). | `Entries`, `DefaultExpanded`, `Collapsible`. |
| `TmModelingModelTree` | APG strom prvků — ploché skupiny `SemanticType` nebo hierarchie `ParentId` (`Grouping`, Fáze 12). | `SelectedElement`, dvousměrné `FilterText`/`CollapsedGroups`, `Grouping`, `CollapsedElementIds` (Fáze 12), `AllowNodeDrop`, `OnInsertIntoPreview`, `ShowTitle`. |
| `TmModelingInspector` | Inspektor vybraného prvku/vazby — read-only (MO2), s opt-inem (`AllowModelEditing` + writer/`OnModelChanged`, Fáze 14) editovatelný název, popis a skalární vlastnosti s undo/redo a kontraktem zápisu `IModelingModelWriter`. | `Element`, `Relationship`, `Elements`, `ReadOnly`, `Saving`, `OnElementEdited`, `OnRelationshipEdited`, `OnUndoRequested`, `OnRedoRequested`, `HeaderActions`. |
| `TmModelingRelatedElementsPanel` | Fáze 13: záložka „Relations" — odchozí/příchozí vztahy prvku (typ + protějšek s ikonou) nebo zdroj/cíl vybrané vztahu jako navigovatelné řádky. | `Element`, `Relationship`, `Elements`, `Relationships`, `OnElementSelected`, `OnRelationshipSelected`. |
| `TmModelingSourcePanel` | Záložka „Source": metadata, svěžest, „Load model". | `Metadata`, `IsLoading`, `OnLoadRequested`. |
| `TmModelingIssuePanel` | Nálezy se závažností a doporučenou opravou; sbalitelný dock; Fáze 11 přidává volitelný filtr (čipy závažností s počty, textové hledání po zprávě/kategorii/zdroji) a řazení (`Input`/`Severity`/`Source`). | `Issues`, `OnIssueSelected`, dvousměrné `Collapsed`, `ShowToggle`, `ShowFilterBar`, `SeverityFilter`, `FilterText`, `SortMode`, `Elements`, `Relationships`, `ContentVersion`. |
| `TmModelingViewSelector` | Labelovaný výběr Notace/Pohledu v hlavičce. | `NotationKey`, `ViewpointKey`, `OnNotationChanged`, `OnViewpointChanged`. |

Ne-drag alternativa (WCAG 2.5.7): každý řádek stromu má sourozenecké tlačítko „+"
(`modeling-tree-insert-{elementId}`) a treeitem inzeruje `Insert` / `Ctrl+Enter` přes
`aria-keyshortcuts`; geometrii vlastní hostitel přes `InsertAtViewportCenterAsync` (střed viewportu,
fallback střed stránky) se stejnou smlouvou `OnNodeDropped` jako drop.

## Email Templates

Editor e-mailových šablon žije ve **třech balíčcích** (rozhodnutí D11/D17 plánu 2.10.0), ne v jádru:

| Balíček | Co obsahuje |
|---|---|
| `Tempo.Blazor.EmailTemplates.Abstractions` | model dokumentu, DTO, `IEmailPreviewRenderer`, `IEmailTemplateStore`, `IEmailSender`, ukládací kontrakt, `TemplateSecurityOptions`, URL/barvy/CSS politika, JSON lokalizace. Žádné Blazor, žádný Scriban/Mjml.Net/AngleSharp. |
| `Tempo.Blazor.EmailTemplates` | UI editoru (komponenty níže), náhled, dialogy import/export/validace, CSS a tři ES moduly. **Bez** enginu, takže funguje ve WebAssembly. |
| `Tempo.Blazor.EmailTemplates.Engine` | sandboxovaný Scriban, Mjml.Net, AngleSharp sanitizer, render pipeline a `LocalEmailPreviewRenderer`. Referencuje se jen v procesu, který skutečně renderuje. |

Hostitelský kontrakt (registrace, náhled na serveru, ukládání, dirty guard, `ReadOnly`, `ItemEditingMode`,
rozvržení, lokalizace, audit, limity) je v [docs/email-templates/HOSTING.md](docs/email-templates/HOSTING.md),
šablonovací jazyk v [docs/email-templates/TEMPLATE_SYNTAX.md](docs/email-templates/TEMPLATE_SYNTAX.md) a
migrace 2.9 → 2.10 v [docs/email-templates/MIGRATION-2.9-to-2.10.md](docs/email-templates/MIGRATION-2.9-to-2.10.md).

### TmEmailTemplateEditor

Hlavní komponenta: renderuje se přes jádrový `TmEditorShell` (desktop ≥ 1200 px a tablet 768–1199 px drží
paletu i inspektor, pod 768 px jde jedno z panelů do spodního sheetu nebo do tablistu). WYSIWYG plátno
maluje e-mail, ne seznam bloků; ukládání hlásí hostitel.

#### Parametry

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` / `DocumentChanged` | `EmailTemplateDocument?` | `null` | Dvoucestné pole dokumentu. Nová **instance** resetuje baseline, dirty stav, konflikt a undo historii; mutace stejné instance je editace. |
| `OnSave` | `Func<EmailSaveRequest, Task<EmailSaveResult>>?` | `null` | Hostitel hlásí výsledek uložení. `Saved()` vyčistí dirty, `Failed(message)` ho nechá a zobrazí zprávu, `Conflict(message)` navíc pozastaví auto-save. `null` = editor neumí uložit (Save se nerenderuje). |
| `AutoSave` | `AutoSaveOptions?` | `null` | Debounced auto-save (`Enabled`, `Interval`). Používá stejný `OnSave` s `Trigger = AutoSave`. |
| `IsDirtyChanged` | `EventCallback<bool>` | — | Změna dirty stavu pro hostitele (podklad pro `TmNavigationGuard`). |
| `ReadOnly` | `bool` | `false` | Zablokuje všechny editační cesty (paleta, plátno, inspektor, import, undo/redo, zkratky); náhled, validace i export zůstávají. `SaveAsync()` vrátí `Failed` bez volání hostitele. |
| `ItemEditingMode` | `EmailItemEditingMode` | `Inline` | `Inline` = pole položek v inspektoru; `Dialog` = kompaktní seznam a dialog nad **kopií** (jeden undo krok, Cancel/Escape beze změny). |
| `Variables` | `IReadOnlyList<TemplateVariableInfo>` | prázdné | Katalog proměnných hostitele (`Path`, `Kind`, `Description`, `Group`) — picker podle něj zobrazuje popis a skupiny. |
| `LayoutMode` | `TmLayoutMode` | `Auto` | `Auto` měří kontejner, `Desktop`/`Tablet`/`Mobile` vynutí rozvržení (E2E a screenshoty). |
| `InitialMode` | `TmLayoutMode` | `Desktop` | Rozvržení pro první render, než existuje měření. |
| `Breakpoints` | `TmLayoutBreakpoints?` | `null` | Hranice kontejneru (výchozí 768 / 1200). |
| `ResolvedLayoutChanged` | `EventCallback<TmLayoutMode>` | — | Vyřešené rozvržení. |
| `MobilePanelPresentation` | `MobilePanelPresentation` | `Sheet` | Pod 768 px: `Sheet` (spodní panel Bloky / Vlastnosti) nebo `Tabs` (tablist Bloky / Plátno / Vlastnosti). |
| `ActiveMobilePanel` / `ActiveMobilePanelChanged` | `EditorShellPanel` | `None` | Která mobilní plocha je otevřená (dvoucestné). |
| `ToolboxCollapsed` / `ToolboxCollapsedChanged` | `bool` | `false` | Paleta jako ikonová lišta. |
| `ShowSaveButton` / `ShowSaveStatus` | `bool` | `true` | Save tlačítko / badge stavu uložení. |
| `FooterActions` | `RenderFragment?` | `null` | Akce hostitele ve stavovém řádku. |
| `ToolbarStart` / `ToolbarEnd` | `RenderFragment?` | `null` | Slot hostitele v liště; na telefonu jde `ToolbarStart` do hlavičky a `ToolbarEnd` do „⋮“ menu. |
| `ImportOptions` | `EmailImportOptions?` | `null` | Limity importu (výchozí 5 MB, 200 sekcí, 2000 bloků, hloubka 8). |
| `ImageUpload` | `ImageUploadOptions?` | `null` | `Accept`, `MaxBytes` pro vybíraný obrázek. |
| `OnImageUpload` | `Func<IBrowserFile, Task<string>>?` | `null` | Nahraje obrázek a vrátí URL. |
| `CanvasImageLoading` | `CanvasImageLoading` | `Load` | `Load` = plátno stahuje obrázky, `Placeholder` = jen zástupný rámec. |
| `TimeProvider` | `TimeProvider` | `System` | Hodiny pro relativní časy badge (testy). |

#### Veřejné metody a stabilní háčky

`SaveAsync()` vrací `Task<EmailSaveResult>` a je určené pro `TmNavigationGuard.OnSaveAndLeave`. `Suppress()` na
guardu obejde jedno navazující přesměrování. Selektoruj podle atributů, nikdy podle pozice:
`[data-tm-email-editor]`, `[data-tm-group="history|review|file|help"]`, `[data-tm-save]`,
`[data-tm-save-badge]` (`data-tm-save-state`), `[data-tm-save-alert]`, `[data-tm-save-retry]`,
`[data-tm-readonly-badge]`, `[data-tm-mjml-btn]` (tlačítko „Export“).

```razor
<TmEmailTemplateEditor @ref="_editor" @bind-Document="_document"
                       OnSave="SaveAsync"
                       AutoSave="new AutoSaveOptions { Enabled = true, Interval = TimeSpan.FromSeconds(3) }"
                       Variables="_variables"
                       ItemEditingMode="EmailItemEditingMode.Dialog"
                       IsDirtyChanged="dirty => _dirty = dirty" />

<TmNavigationGuard IsDirty="_dirty"
                   OnSaveAndLeave="@(async () => _editor is not null && (await _editor.SaveAsync()).IsSaved)" />
```

### TmEmailTemplatePreview

Náhled dokumentu přes vyměnitelný `IEmailPreviewRenderer` (ve WASM typicky HTTP volání na server), se
sandboxovaným iframe, přepínačem zařízení a HTML/text pohledem. Chybějící registrace rendereru zobrazí
`Unavailable` s výzvou k opakování — nikdy prázdný iframe.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `EmailTemplateDocument` | `new()` | Povinný dokument k náhledu. |
| `VariablesJson` / `VariablesJsonChanged` | `string?` | `null` | Ukázková data; `null` = generují se z šablony. Externí změna se adoptuje, lokální editace se drží. |
| `InitialDevice` | `EmailPreviewDevice` | `Desktop` | Počáteční zařízení (`Desktop`, `Tablet`, `Mobile`); uživatel může přepnout. |
| `ShowSampleDataEditor` | `bool` | `true` | Tlačítko „Upravit data“. |
| `ShowViewToggle` | `bool` | `true` | Přepínač HTML / prostý text. |
| `CultureName` | `string?` | `null` | Kultura renderu; `null` = jazyk dokumentu, jinak invariant. |
| `FooterActions` | `RenderFragment?` | `null` | Akce hostitele v liště náhledu (náhled sám nic neodesílá). |
| `TimeProvider` | `TimeProvider` | `System` | Hodiny pro debounce (testy). |

### TmEmailTemplateToolbox

Paleta bloků a sekcí: dlaždice s ikonou a popiskem, hledání (funguje i v `ReadOnly`, dlaždice jsou inertní),
collapse na ikonovou lištu.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Collapsed` / `CollapsedChanged` | `bool` | `false` | Sbalená paleta. |
| `ShowCollapseToggle` | `bool` | `true` | Vlastní tlačítko sbalení (vypne hostitel, který chrome vlastní). |
| `ReadOnly` | `bool` | `false` | Dlaždice jsou inertní. |
| `OnAddBlock` / `OnAddSection` / `OnDragBlockStart` | callbacky | — | Vložení bloku, vložení sekce, začátek drag & drop. |

### TmEmailTemplateCanvas a TmEmailCanvasBlock

WYSIWYG plátno. Blok nese `[data-tm-block-id]` (wrapper) a `[data-tm-block-body][data-tm-block-kind]`
(obsah), vybraný blok má `aria-current="true"` a roving tabindex; vnořený blok je `[data-tm-nested-block]`
a není cílem výběru. Akční lišta je na `(pointer: coarse)` v toku, na desktopu plave nad blokem.

| Parametr (`TmEmailTemplateCanvas`) | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `EmailTemplateDocument` | `new()` | Vykreslovaný dokument. |
| `SelectedId` / `SelectedIdChanged` | `string?` | `null` | Vybraný blok (`null` = kořen plátna). |
| `ReadOnly` | `bool` | `false` | Bez výběru, drag & drop i akční lišty. |
| `CanvasImageLoading` | `CanvasImageLoading` | `Load` | Načítat obrázky, nebo malovat zástupný rámec. |
| `DragActive` | `bool` | `false` | Zvýraznit cíle dropu během drag & drop. |
| `OnDocumentChanged` / `OnDropInColumn` / `OnBlockDragStart` | callbacky | — | Změny dokumentu, drop do sloupce, začátek dragu. |

### TmEmailPropertyPanel

Inspektor vlastností: záložky Obsah / Styl, typované editory (barva, délka, Choice), lokalizované popisky
polí (od 2.10.0 místo `Humanize` názvu vlastnosti) a `ItemEditingMode`.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `EmailTemplateDocument` | `new()` | Dokument, jehož blok se edituje. |
| `SelectedId` | `string?` | `null` | Vybraný blok. |
| `ReadOnly` | `bool` | `false` | Všechna pole jsou neaktivní. |
| `ItemEditingMode` | `EmailItemEditingMode` | `Inline` | Inline pole, nebo seznam + dialog. |
| `Variables` | `IReadOnlyList<TemplateVariableInfo>` | prázdné | Katalog proměnných pro picker. |
| `OnChanged` / `OnDelete` / `OnDuplicate` / `OnImageUpload` / `ImageUpload` | callbacky / `ImageUploadOptions?` | — | Změna, smazání, duplikace, nahrání obrázku. |

### TmEmailImportDialog / TmEmailExportDialog

Modální dialogy postavené na jádrovém `TmModal` (patička Zrušit/Importovat, Zavřít/Stáhnout, `TmCodeEditor`
místo holého `<textarea>`). Režim se řídí **oběma** osami: příponou souboru i obsahem vloženého textu.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Otevřený dialog. |
| `ImportOptions` (`TmEmailImportDialog`) | `EmailImportOptions?` | `null` | Limity importu; měří se před parsováním. |
| `Document` (`TmEmailExportDialog`) | `EmailTemplateDocument` | `new()` | Exportovaný dokument (MJML / JSON / HTML). |
| `LayoutMode` | `TmLayoutMode` | `Auto` | Rozvržení, které editor už vyřešil (na telefonu jádrový sheet). |
| `OnClose` / `OnImport` | callbacky | — | Zavření, import dokumentu. |

### TmEmailValidationPanel

Nálezy validace jako `<button>` (klávesnicově ovladatelné) s počty podle závažnosti, popisem a skokem na
místo. `LayoutSeverity.Info` je od 2.10.0 třetí závažnost (první pravidlo: dlouhý preheader > 100 znaků).

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Document` | `EmailTemplateDocument` | `new()` | Validovaný dokument. |
| `ImportOptions` | `EmailImportOptions?` | `null` | Limity, vůči kterým se validuje. |
| `OnNavigate` | `EventCallback<string>` | — | Skok na cestu uzlu (`"sections/0/blocks/2"`). |

### TmEmailItemDialog / TmEmailTableCellDialog

Dialogový režim editace položky (seznam, tabulka, klíč–hodnota, HTML atributy) a dialog buňky tabulky.
Oba pracují nad **kopií**: Save aplikuje kopii jako jeden undo krok, Cancel/Escape/klik mimo nechá dokument
beze změny a fokus se vrací na tlačítko, které dialog otevřelo.

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `Show` | `bool` | `false` | Otevřený dialog. |
| `Title` / `ChildContent` (`TmEmailItemDialog`) | `string?` / `RenderFragment?` | `null` | Titulek a tělo dialogu. |
| `PreviewContent` (`TmEmailItemDialog`) | `RenderFragment?` | `null` | Náhled položky nad formulářem. |
| `Block` (`TmEmailTableCellDialog`) | `EmailTableBlock` | `new()` | Editovaná tabulka. |
| `RowIndex` / `CellIndex` | `int` | `0` | Editovaná buňka. |
| `Errors` (`TmEmailItemDialog`) | `IReadOnlyList<string>` | prázdné | Chyby validace zobrazené v dialogu. |
| `ReadOnly` | `bool` | `false` | Pole jsou neaktivní. |
| `OnSave` / `OnCancel` | callbacky | — | Potvrzení / zrušení. |

### TmEmailObjectFields a podobory

`TmEmailObjectFields` vykresluje formulář vlastností objektu z reflexe (`Target`, `State`, `Placement`,
`Primary`, `Exclude`, `Variables`, `ReadOnly`, `OnChanged`) a používá typované podobory:
`TmEmailListEditor`, `TmEmailTableEditor`, `TmEmailClassesEditor`, `TmEmailKeyValueEditor`,
`TmEmailHtmlAttributesEditor`, `TmEmailItemList`, `TmEmailVariablePicker`. Každé pole nese
`[data-tm-prop="<PropertyName>"]`, `[data-tm-field-kind]` a `[data-tm-field-placement]` — na ty se odkazují
hostitelské testy (popisky jsou lokalizované, ne odvozené z názvu vlastnosti).

### Přehled enumů balíčku

| Enum | Hodnoty | Význam |
|------|---------|--------|
| `EmailPreviewDevice` | `Desktop`, `Tablet`, `Mobile` | Zařízení náhledu. |
| `EmailItemEditingMode` | `Inline`, `Dialog` | Editace položek seznamu/tabulky. |
| `CanvasImageLoading` | `Load`, `Placeholder` | Načítání obrázků na plátně. |
| `EmailSaveTrigger` | `Manual`, `Shortcut`, `AutoSave`, `Programmatic` | Co vyvolalo uložení. |
| `EmailSaveStatus` | `Saved`, `Failed`, `Conflict` | Výsledek uložení hlášený hostitelem. |
| `EmailPreviewStatus` | `Rendered`, `RenderFailed`, `Unavailable` | Odkud náhled přišel. |
| `LayoutSeverity` | `Warning = 0`, `Error = 1`, `Info = 2` | Závažnost nálezu (Info je nové v 2.10.0). |
| `TemplateEscapeMode` | `Html`, `None` | Escapování výstupu výrazů (HTML/MJML tělo vs. subject/preheader/text). |

---

## Notion Editor

Balíček `Tempo.Blazor.NotionEditor`. Smlouva (pásma, překryvy, zmrazené `data-testid`, tokeny,
JS a CSP) je v [docs/notion-editor.md](docs/notion-editor.md); tento oddíl je přehled parametrů.

### Instalace

```csharp
builder.Services.AddTempoBlazor();
```

```html
<link href="_content/Tempo.Blazor/css/tempo-blazor.css" rel="stylesheet" />
<link href="_content/Tempo.Blazor.NotionEditor/css/tempo-blazor-notion-editor.css" rel="stylesheet" />
<script src="_content/Tempo.Blazor.NotionEditor/js/notion-editor.js"></script>
```

Host musí obsluhovat i `_content/Tempo.Blazor/js/` — resize sloupce a timeline importují jádrový
`pointer-drag.js`. CSP hash uvádí `pointer-drag.js` vedle `notion-editor.js`,
`notion-db-column-resize.js` a `notion-db-timeline.js`.

### TmNotionEditor

| Parametr | Typ | Výchozí | Popis |
|----------|-----|---------|-------|
| `LayoutMode` | `TmLayoutMode` | `Auto` | Desktop ≥ 1024, tablet 640–1023, mobil < 640 kontejneru editoru. První snímek je Desktop. |
| `Chrome` | `NotionEditorChrome` | `Full` | `Minimal` je veřejná read-only stránka; `None` je jen stránka. |
| `InspectorContent` | `RenderFragment?` | `null` | Pravý slot hostitele. `null` nevykreslí pravý region. |
| `ShellPanelPresentation` | `NotionShellPanelPresentation` | `Overlay` | Tasks / Blog / Analytics / Audit: `Overlay` drží stránku namountovanou, `Main` ji nahradí. Otevřený je nejvýš jeden. |
| `CommentPresentation` | `NotionCommentPresentation` | `Auto` | Komentář bloku a textu: popover na desktopu, `TmModal` na dotyk a úzký kontejner. `Popover` drží bublinu na každé šířce. |
| `PageCommentsPresentation` | `NotionPageCommentsPresentation` | `Inline` | `Dialog` otevře komentáře stránky v `TmModal` místo spodního panelu. |
| `ShowSidebar` | `bool` | `true` | `false` a prázdný `InspectorContent` nevykreslí levý/pravý region ani mobilní lištu. |
| `DocumentLibraryProvider` | `ITempoDocumentLibraryProvider?` | `null` | Bez něj se akce „Vložit existující“ nezobrazí. |

Mobil drží čtení a lehké úpravy (přidat blok, komentář, My tasks, buňka). Tažení sloupce, resize
a tažení pruhu timeline se na hrubém ukazateli ani v mobilním pásmu nenabízí — pořadí mění panel
Properties, šířku Alt+šipka, pruh Alt+šipka / Alt+Shift+šipka. Plné chrome v úzkém boxu vynutí
`LayoutMode="TmLayoutMode.Tablet"`.

Dialogy, menu a bubliny jedou na jádrovém `TmModal` / `TmOverlayPanel` / `TmSidePanel`. Balíček
nemá vlastní backdrop ani z-index pásmo.

### Databáze

`TmNotionDatabaseBlock`: `ShowSearch` (výchozí `false`) filtruje už načtené záznamy a varuje, když
existují další stránky; `TmNotionEditor` ho pro hostovaný blok předává jako `true`. `IsPage`
(výchozí `false`) zapíná mobilní lištu akcí. Skupiny toolbaru: `data-tm-group`
`views | tools | primary`. Timeline je `.tm-dbtl`, tabulka zůstává `.tm-dbt`.

### Tokeny

Paleta: `--tm-notion-option-{color}-wash` / `-ink` / `-swatch` a
`--tm-notion-option-text-{color}-ink` / `-wash`. Aliasy `--tm-notion-color-*`,
`--tm-notion-bg-{color}`, `--tm-notion-text-{color}` a `--tm-notion-border-width` jsou pryč
(2.10.0). Lokalizační klíče Notion jsou v jádrových `TmResources*.json`.

### Přehled enumů balíčku

| Enum | Hodnoty | Význam |
|------|---------|--------|
| `NotionEditorChrome` | `Full`, `Minimal`, `None` | Kolik chromu editor vykreslí. |
| `NotionShellPanelPresentation` | `Overlay`, `Main` | Panel vedle stránky, nebo místo ní. |
| `NotionCommentPresentation` | `Auto`, `Popover`, `Dialog` | Bublina vs. `TmModal` pro komentář bloku a textu. |
| `NotionPageCommentsPresentation` | `Inline`, `Dialog` | Spodní panel vs. dialog komentářů stránky. |

---

*Dokumentace komponent byla aktualizována o Diagram Editor, Knihovnu dokumentů (Document Library + TmDocumentOpenDialog + MCP), Email Templates 2.10.0, Modeling a Notion Editor 2.10.0.*
