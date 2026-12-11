# Architektonická rozhodnutí (ADR)

Záznamy architektonických rozhodnutí (Architecture Decision Records) pro Tempo.Blazor
Report Server. Formát: kontext → rozhodnutí → důsledky → zamítnuté alternativy.

| # | Rozhodnutí | Status | Datum |
|---|---|---|---|
| [0001](0001-databaze-mssql.md) | Databáze — Microsoft SQL Server (dev i prod) | Přijato | 2026-07-17 |
| [0002](0002-oidc-keycloak.md) | Autentizace a autorizace — Keycloak přes standardní OIDC | Přijato | 2026-07-17 |
| [0003](0003-document-library-query-scope.md) | Explicitní rozsah dotazu do knihovny dokumentů (DOCLIB-QUERY-SCOPE) | Přijato | 2026-10-23 |
| [0004](0004-toolbar-file-button.md) | Tlačítko pro výběr souboru v toolbaru (TOOLBAR-FILE-BUTTON) | Přijato | 2026-10-23 |
| [0005](0005-editor-shell-tablet-presentation.md) | Prezentace panelů editorového rámce na tabletu (EDITOR-SHELL-TABLET-PRESENTATION) | Přijato | 2026-10-24 |
| [0006](0006-top-layer-pin.md) | Veřejné API „pin on top“ pro stavové UI hostitele (TOP-LAYER-PIN) | Přijato | 2026-11-15 |
| [0007](0007-time-selector.md) | Zadávání času na dotyku: `TmTimeSelector` + `TmTimePicker.Presentation` (TIME-SELECTOR) | Přijato | 2026-11-20 |
| [0008](0008-input-options-immediate.md) | Commit textových vstupů při `input`: `TmInputOptions.ImmediateByDefault` (INPUT-OPTIONS-IMMEDIATE) | Implementováno (2.19.0) | 2026-11-22 |
