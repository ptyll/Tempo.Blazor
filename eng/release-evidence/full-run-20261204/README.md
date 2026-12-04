# Full E2E run 2026-12-04 (v2.16.0 release evidence)

Commit 47c93d47e0407e190e3519749518f64caa773a9d, 8 serial shards of
`scripts/run-e2e-full.ps1 -OnlyShard n -NoBuild -RerunFailed`, self-hosted demos.
2026-12-03T19:22:33Z - 2026-12-04T01:53:03Z (6h30m).

Totals: 4448 tests, 4132 passed, 2 failed in the parallel pass, 314 skipped.
Serial reruns: 2, both passed (contention flakes):
- shard 3 `Wireframe_MoreMenu_ScrolledPanel_KeepsItsOffset_AndRunsNoPlacementPasses`
- shard 4 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`

Host restarts: 0. Browser relaunches: 1 (shard 3).
