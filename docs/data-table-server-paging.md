# TmDataTable controlled and server paging (2.18)

Design note for TN25. The table already pages server-side through `DataProvider` (an
`IDataTableDataProvider<TItem>` is asked for `Page`/`PageSize`/sort/filters and answers with a
`PagedResult<TItem>`), and `PageSize`/`PageSizeChanged` controls the size. What a host with its own state
(a delete action, a URL-bound page, a selection that must survive paging) could not do was:

1. read which page the table is on, or set it, without remounting the table;
2. reload the data and STAY on the current page (`ResetPageAsync` only goes to page 1);
3. survive the result set shrinking underneath the table (delete the last row of the last page);
4. be sure a slow answer for an older page cannot replace a newer one (already guaranteed by the
   `_loadGeneration` guard — now pinned by tests together with the new surface).

## Surface (all additive; `null`/unset keeps 2.17 behaviour)

| Member | Meaning |
|---|---|
| `int? Page` | Controlled current page (1-based). First provider query asks for it; a later change navigates in place. Below 1 throws `ArgumentOutOfRangeException`. |
| `EventCallback<int> PageChanged` | Fires for a COMMITTED page change: pager, `GoToPageAsync`, a size/search/filter/sort reset to page 1, the clamp. Not for a page the host itself set, not for a superseded response. Enables `@bind-Page`. |
| `Task GoToPageAsync(int page)` | Imperative navigation (was a private pager handler). |
| `Task ReloadAsync()` | Re-query with the same page, size, sort, filters and search. Client side: re-applies `Items` (same list instance mutated in place). |

## Rules

- **Clamp.** A provider answer for a page past the end (`requested > TotalPages`, the provider echoed the
  requested page) moves the table to the last page and re-queries ONCE; an empty result set lives on page 1
  without a second query. The new page is reported through `PageChanged`. Client side the existing clamp now
  reports too (from `OnAfterRender`).
- **Late responses.** Every load carries a generation; only the newest applies and only the newest reports a
  page. A superseded answer never reaches `PageChanged`.
- **Host echo.** `@bind-Page`: the table reports page N, the host sets `Page = N`; the table sees that it is
  already on N and does not query again. The comparison is against the last HOST-supplied value, so a host
  that never rebinds is not dragged back by a clamp.
- **Page size / search change in the same render as `Page`** wins and returns to page 1 (that is what those
  changes mean); `PageChanged(1)` follows.
- **Selection** is owned by the host (rows may vanish on reload); the table does not prune it.
- **Accessibility / localization.** The pager already marks the current page `aria-current="page"` and its
  texts are localized; no new visible strings were needed. `Page` changes keep that marker exactly on the
  controlled page (pinned in `TmDataTablePageApiTests`).

## Not in scope

`TotalCount`/`Items` as a host-fed single page without a provider. A provider adapter is a few lines
(`GetDataAsync` → `PagedResult`) and keeps one code path; see the demo page `/data-table-paging`.
