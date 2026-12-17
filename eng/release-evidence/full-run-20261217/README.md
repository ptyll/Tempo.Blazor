# Full E2E run 2026-12-17 (v2.19.1 release evidence)

Measured over working tree **2.19.1** (`<Version>` bump + `CHANGELOG` date
`## 2.19.1 - 2026-12-17` applied before the build; binaries are 2.19.1).
HEAD at measurement start was `e9491efd1f445c9de9f5549a011906f0b693bcf0`
(Fáze 4). The bump itself was **not yet committed** — see sequencing below.

One invocation of `pwsh scripts/run-e2e-full.ps1 -NoBuild -RerunFailed`
(8 serial shards), Playwright self-hosted demos (API 5100 / WASM 7106+5010 /
Server 7107 / Auto 7108). `PLAYWRIGHT_HOST_PLATFORM_OVERRIDE=ubuntu24.04-x64`,
`TM_E2E_REQUIRE_FIREFOX=true`, `TM_E2E_TRACE_ON_FAILURE=false`.
2026-12-17T16:11:31+01:00 – 2026-12-17T23:29:52+01:00 (**7h18m / 438.3 min**).
Report `TestResults/e2e-full-2.19.1`. Lane exit 0.

This run supersedes the 2.19.0 record (`b117d2b57` / `full-run-20261214`).
The overlay a11y patch + version bump are `src/` changes, so the suite was
re-measured per DEC-TEMPO-RELEASE-EVIDENCE-SCOPE.

## Counting basis (same convention as `full-run-20261214`)

Totals (distinct test names across the 8 shard TRX files, unique `testName`
per shard then summed): **4751** tests, **4436** passed, **5** failed in the
parallel pass, **310** skipped.

TRX row counts (data-row instances counted per row, `summary.md`): **4785**
run, **4469** passed, **5** failed, **311** skipped.

| Shard | Classes | Rows | Passed | Failed | Skipped | Wall |
|------:|--------:|-----:|-------:|-------:|--------:|------|
| 1 | 129 | 729 | 685 | 1 | 43 | 1.5011 h |
| 2 | 128 | 578 | 557 | 1 | 20 | 49.6 min |
| 3 | 130 | 546 | 522 | 0 | 24 | 44.6 min |
| 4 | 130 | 571 | 548 | 0 | 23 | 44.9 min |
| 5 | 130 | 593 | 543 | 0 | 50 | 48.5 min |
| 6 | 130 | 565 | 550 | 0 | 15 | 55.9 min |
| 7 | 130 | 606 | 541 | 1 | 64 | 51.1 min |
| 8 | 130 | 597 | 523 | 2 | 72 | 50.8 min |
| **sum** | **1037** | **4785** | **4469** | **5** | **311** | |

Serial reruns of the 5 parallel failures (`-RerunFailed` in-lane): 5, all
green serially (contention flake). Isolated second serial pass (one FQN at a
time, `--no-build`): 5/5 green. Combined 5-filter rerun had 1 red
(`TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`, top-gap −163 px) —
same flake under residual contention, green when truly serial.

- shard 1 `ShadowFocus_FollowsThePrimaryScaleStep_InBothThemes` — Chromium
  serialised the two-layer ring as `rgba(..., 0.984) 0px 0px 0px 3.93px`
  instead of `rgb(37, 99, 235) 0px 0px 0px 4px`
- shard 2 `PdfAnnotator_Continuous_HighlightOnPage2`
- shard 7 `TmContextMenu_AsChild_PopoverAnchorsToTheHostTrigger`
- shard 8 `MigratedTriggerFocus_PaintsTheTwoLayerRing` — same two-layer rgba
  serialisation (`0px 0px 0px 3.93px` vs asserted `4px`)
- shard 8 `Wireframe_MoreMenu_ScrolledPanel_KeepsItsOffset_AndRunsNoPlacementPasses`

Host restarts: **0** (`host-restarts.jsonl` was not appended this run; the
pre-existing file is dated 2026-12-01). Browser relaunches: **1**
(`ForceRelaunchBrowserAsync_CompletesWithAFakeLauncher_InUnderFiveSeconds`,
the suite's own relaunch probe — same as 2.19.0).

Axe / Busy / HeaderContent (from shard TRX, all Passed):
`Phase9AxeSweepE2ETests.AffectedPages_Axe_…` (`/modal-dialog`, `/overlay`,
1440+390, light+dark, LTR+RTL); `DialogBusyE2ETests` axe + screenshots
1440/390 light+dark; `BusyDialog_UnBusy_KeepsFocusOnTrapRoot_AndWrapsTab` on
WASM/Server/Auto; `NamedOverflowDrawer*E2ETests` HeaderContent drawer 1440 +
sheet 390 on WASM/Server/Auto.

## Sequencer (moderator — do not squash)

DEC-TEMPO-RELEASE-EVIDENCE-SCOPE: `e2e-full-run.json` `commit` must be an
ancestor of HEAD whose diff to HEAD stays on `*.md` / `docs/` /
`eng/release-evidence/` / `.github/`. A version bump in `src/*.csproj` after
the evidence commit is the 2.19.0 waiver pattern.

1. Commit **only** the 29 packable `src/**/*.csproj` `<Version>2.19.1</Version>`
   plus `CHANGELOG.md` heading `## 2.19.1 - 2026-12-17`.
2. Rewrite `eng/release-evidence/e2e-full-run.json` `commit` to **that bump
   hash** (the JSON currently names HEAD-at-measure `e9491efd1…` so
   `verify-release-evidence.sh` can pass on the unbumped HEAD; after step 1
   it would refuse `src/*.csproj` until this rewrite).
3. Commit **only** `eng/release-evidence/e2e-full-run.json` and
   `eng/release-evidence/full-run-20261217/**`.

Do **not** stage `__screenshots__`, `screenshots/`, or `diagrams.db-*`.
