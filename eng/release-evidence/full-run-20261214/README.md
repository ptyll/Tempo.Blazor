# Full E2E run 2026-12-14 (v2.19.0 release evidence)

Commit b117d2b5746cfda6e86552aa7c29dd1b1be87804, one invocation of
`pwsh scripts/run-e2e-full.ps1 -RerunFailed` (8 serial shards), self-hosted demos.
2026-12-13T18:19:15Z - 2026-12-14T01:24:59Z (7h06m / 425.7 min). Report
`TestResults/e2e-full-2.19-b117d2b`.

This run supersedes the 2026-12-13 pre-fix pass over `d1978cf6a`
(`eng/release-evidence/full-run-20261213`, **not** release evidence,
serialResidualFailed 7). The Fáze 9 overlay/animation/EmailTemplates fixes
landed in b117d2b57 — a src/tests change, so the suite was re-measured over
the new commit per DEC-TEMPO-RELEASE-EVIDENCE-SCOPE.

Totals (distinct test names across the 8 shard TRX files): 4741 tests, 4425 passed,
5 failed in the parallel pass, 311 skipped. TRX row counts (data-row instances counted
per row): 4770 run, 4454 passed, 5 failed, 311 skipped.

Serial reruns of the 5 parallel failures: 5, passed serially in-run (contention flake):
- shard 2 `MigratedTriggerFocus_PaintsTheTwoLayerRing`
- shard 7 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`
- shard 8 `AllSurfacesMirrorInRtl_AtPhoneLightAndDark`
- shard 8 `LtrGeometryStaysUnchanged`
- shard 8 `AllSurfacesMirrorInRtl_AtDesktopLightAndDark`

Host restarts: 0. Browser relaunches: 1.
