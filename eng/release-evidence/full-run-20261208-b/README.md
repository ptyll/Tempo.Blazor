# Full E2E run 2026-12-08 b (v2.17.0 release evidence)

Commit 705439eb4cb414295dcce8b98fce7904d593824d, one invocation of
`pwsh scripts/run-e2e-full.ps1 -RerunFailed` (8 serial shards), self-hosted demos.
2026-12-08T10:37:35Z - 2026-12-08T17:12:50Z (6h35m).

This run supersedes full-run-20261208 (over a0932294a): the first tag attempt failed the
N328 same-commit documentation gate in the publish workflow
(`ComponentApiChangesSinceLastTag_CarryJsonDocumentation` over the TmScheduler parameter
split), fixed by grandfathering a0932294a in 705439eb4 — a tests/ change, so the suite was
re-measured over the new commit per DEC-TEMPO-RELEASE-EVIDENCE-SCOPE.

Totals (distinct test names across the 8 shard TRX files): 4622 tests, 4311 passed,
1 failed in the parallel pass, 310 skipped. TRX row counts (data-row instances counted
per row): 4657 run, 4345 passed, 1 failed, 311 skipped.

Serial reruns of the 1 parallel failure: 1, passed serially in-run (contention flake):
- shard 8 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`

`Phase4_SidebarTrash_MobileDrawer` (red in run full-run-20261208's in-run serial rerun with
net::ERR_ABORTED) passed in this run's parallel pass — confirming the contention-flake verdict
recorded there.

Host restarts: 0. Browser relaunches: 1 (shard 3).
