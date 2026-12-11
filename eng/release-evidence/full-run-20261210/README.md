# Full E2E run 2026-12-10 (v2.18.0 release evidence)

Commit a894f56ea8ae110f8ee587460e9a73906c610af5, one invocation of
`pwsh scripts/run-e2e-full.ps1 -RerunFailed` (8 serial shards), self-hosted demos.
2026-12-10T17:40:31Z - 2026-12-11T00:28:07Z (6h48m).

This run supersedes the 2026-12-10 morning attempt over 3456faad6: that parallel pass
left F17 (`F17_ForeignApplication_RendersEmbeddedAndRemoteReportViewer`) deterministic
red because `Tempo.Blazor.EmailTemplates` treats NU1903 as error
(GHSA-rqwp-67g9-2w53 on `Microsoft.Extensions.Validation` 10.0.3). The pin to 10.0.16
and F17 host `NuGetAudit=false` landed in a894f56ea — a src/tests change, so the suite
was re-measured over the new commit per DEC-TEMPO-RELEASE-EVIDENCE-SCOPE.

Totals (distinct test names across the 8 shard TRX files): 4622 tests, 4307 passed,
5 failed in the parallel pass, 310 skipped. TRX row counts (data-row instances counted
per row): 4657 run, 4341 passed, 5 failed, 311 skipped.

Serial reruns of the 5 parallel failures: 5, passed serially in-run (contention flake):
- shard 5 `Phase6_PageBreakContextMenu_DeleteRestoresPaginationAndPersists`
- shard 6 `MigratedTriggerFocus_PaintsTheTwoLayerRing`
- shard 8 `Wireframe_MoreMenu_ScrolledPanel_KeepsItsOffset_AndRunsNoPlacementPasses`
- shard 8 `Keyboard_EnterAndSpace_OpenTheChooserOnce`
- shard 8 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`

Host restarts: 0. Browser relaunches: 1.
