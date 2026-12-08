# Full E2E run 2026-12-08 (v2.17.0 release evidence)

Commit a0932294af86a928a0ee12831cf83cee133b4b76, one invocation of
`pwsh scripts/run-e2e-full.ps1 -RerunFailed` (8 serial shards), self-hosted demos.
2026-12-08T02:49:41Z - 2026-12-08T09:28:30Z (6h39m).

Totals (distinct test names across the 8 shard TRX files): 4622 tests, 4308 passed,
4 failed in the parallel pass, 310 skipped. TRX row counts (data-row instances counted
per row): 4657 run, 4342 passed, 4 failed, 311 skipped.

Serial reruns of the 4 parallel failures: 4, all green after re-measurement:
- shard 2 `Phase6_PageBreakContextMenu_DeleteRestoresPaginationAndPersists` - contention-flake (passed serially in-run)
- shard 5 `Wireframe_MoreMenu_ScrolledPanel_KeepsItsOffset_AndRunsNoPlacementPasses` - contention-flake (passed serially in-run)
- shard 8 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger` - contention-flake (passed serially in-run)
- shard 2 `Phase4_SidebarTrash_MobileDrawer` - red in the in-run serial rerun with
  `net::ERR_ABORTED; maybe frame was detached` on the page reload (navigation aborted by the
  post-run environment, no assertion ever ran; the same signature has no product-code path).
  Re-measured on the quiet machine against the same binaries: 4/4 isolated serial passes, then a
  full in-lane re-measure of shard 2 (`-OnlyShard 2 -NoBuild -RerunFailed`) came back green -
  527 tests, 0 failed, exit 0 (shard2-remeasure-summary.json/.md). Verdict: contention-flake,
  not a defect.

Host restarts: 0. Browser relaunches: 1 (shard 3).
