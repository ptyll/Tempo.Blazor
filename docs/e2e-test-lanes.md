# E2E Test Lanes

The Playwright E2E suite (`tests/Tempo.Blazor.E2E`, ~1450 tests, several hours
wall clock) is split into two lanes so pull requests get fast feedback while
exhaustive coverage keeps its own full lane. The full lane is intended to run
nightly — today no scheduled workflow exists, so it runs manually via
`scripts/run-e2e-full.ps1` until one is added (see DEC-TEMPO-RELEASE-GATE).

## Smoke lane (PR gate, < 20 minutes)

- **What runs:** every test marked `[TestCategory("Smoke")]`. The core of the
  lane is `SmokeLaneE2ETests` (boot probes across the major demo surfaces with
  unhandled-exception capture, including edge cases such as an unknown route),
  `DocumentEditorCanvasHistorySaveE2ETests` (document-editor history,
  dirty state, save, autosave, and reload persistence), and
  `DocumentEditorPdfExportE2ETests` (the PDF gate: toolbar export must produce
  a text-layer PDF with editor-parity pagination and open in TmPdfViewer).
- **How to run:** `scripts/run-e2e-smoke.ps1`
  (or `dotnet test tests/Tempo.Blazor.E2E/Tempo.Blazor.E2E.csproj --filter TestCategory=Smoke`).
- **Growing the lane:** add `[TestCategory("Smoke")]` at class or method level.
  Only add tests that are deterministic (no `WaitForTimeoutAsync`-based
  synchronization) and keep the total lane under 20 minutes including host
  startup.

## Full lane (nightly — intended cadence, currently manual)

- **What runs:** the entire suite **except** `TestCategory=Performance` (wall-clock budget specs, see
  [Performance lane](#performance-lane)), split by test class into serial shards.
- **Acceptance:** zero *deterministic* failures. Tests that go red only under
  parallel shard contention are re-run serially (`-Filter` with their fully
  qualified names); a failure that passes the serial residual counts as
  contention flakiness and must be recorded (test + mechanism), not silently
  accepted. Anything red in serial is a real defect.
- **How to run:** `scripts/run-e2e-full.ps1` - one unattended command (build once, run the shards, write the
  report). Failure traces are disabled by default on this lane (`TM_E2E_TRACE_ON_FAILURE=false`) because a full
  run can produce ~800 MB of traces; export the variable as `true` before the run to override.

  | Parameter | Meaning |
  |---|---|
  | `-Shards <n>` (default 8) | number of class shards, balanced by test count (LPT split, deterministic - the same sources give the same shards) |
  | `-OnlyShard 3,5` | run only these shards (repeat a red one without paying for the rest) |
  | `-Filter "<vstest>"` | extra filter ANDed with the shard's class selection (`TestCategory=WASM`, ...) |
  | `-RerunFailed` | re-run every failed test once, serially in a fresh process, by its EXACT name (`FullyQualifiedName=<class>.<method>`, resolved from the TRX `UnitTest`/`TestMethod`), and classify it: `contention-flake` only if the rerun ran >= 1 test and none failed; `deterministic (red serially)` otherwise; `deterministic (killed by watchdog)` when the rerun was killed by the script's own watchdog; `unclassified (rerun matched 0 tests)` when nothing ran |
  | `-IncludePerformance` | also run the `Performance` category (normally `run-e2e-perf.ps1` only) |
  | `-ShardTimeoutMinutes <n>` (default 240) | outer wall-clock budget per shard; on expiry the script captures the testhost's managed stacks, kills the shard tree and marks the shard `KilledBy: budget` |
  | `-InactivityTimeoutMinutes <n>` (default 30) | no-progress watchdog: the normal-verbosity console log appends a line per finished test, so this much total silence means no test completed - the script captures the stacks, kills the tree and marks the shard `KilledBy: inactivity` |
  | `-NoBuild` / `-ReportDir` | skip the up-front build / choose the report folder |

  **Shards and host reaping.** The demo hosts bind fixed ports (API 5100, WASM 7106 + 5010, Server 7107,
  InteractiveAuto 7108), so shards run one after another, never concurrently. Between shards
  (`Clear-E2EOrphanedHosts` in `scripts/e2e-lane-common.ps1`) every process that still listens on one of those
  ports, and every `dotnet` wrapper / host dll of the demo projects, is killed with its process tree - a host that
  crashed or was left behind by a killed test process cannot be adopted half-dead by the next shard. A shard that
  crashes therefore costs only that shard (its classes), not the rest of a multi-hour run. The reaping is skipped
  under `TM_E2E_SELF_HOST=false` (then the operator owns the hosts).

  **Report** (`TestResults/e2e-full-<timestamp>/`): `shard-<n>.trx` per shard, `summary.json` (totals, per-shard
  results with `KilledBy` (`inactivity`/`budget`/'' - why a shard went down without results), every failure with its
  message and serial-rerun verdict, `hostRestarts`, `browserRelaunches`) and `summary.md` (the same as a table, with
  an **Aborted** and a **Killed by** column). The exit
  code is non-zero for any failure that is not proven a contention flake, and for a shard that produced no results at
  all, and for an **aborted shard**. `hostRestarts` must be 0 for evidence runs (see *Host resurrections* below).

  **Aborted shards.** A shard is *aborted* when its `dotnet test` exited non-zero although no test failed (the test
  process crashed or was killed, so tests simply never ran) or when the TRX `ResultSummary` outcome is
  `Aborted`/`Error`. `Read-E2ETrx` returns the `ResultSummary` outcome and the `NotExecuted` count; `summary.md` has an
  **Aborted** column, `summary.json` lists `AbortedShards` and `Totals.ShardsAborted`, and `ShardsAborted > 0` fails the
  run. A shard with 0 tests (its filter matched nothing, e.g. `-Filter` excludes all its classes) is an *empty* shard -
  neither aborted nor "without results".

  **`Clear-E2EOrphanedHosts`** is Windows-only (`Get-NetTCPConnection`, `Win32_Process`, `taskkill`) and it **kills dev
  demo processes too**: it matches the demo ports and `dotnet`/`Tempo.Blazor.Demo*` command lines, so a `dotnet watch`
  you started by hand is reaped as well. `-NoReap` is a dry run (it only reports what would be killed).

## Performance lane

`scripts/run-e2e-perf.ps1` runs `TestCategory=Performance` serially in ONE process: the Modeling M26 budgets
(LCP, large model load/generate, tree filter, scroll jank, notation switch - `ModelingPerformanceM26E2ETests` - and the
500-issue filter budget `ModelingIssueFilterPhase11E2ETests.FiveHundredIssues_FilterNarrowsWithinBudget`, moved here
in 2.12.0 after it went red serially under the full lane on two commits with no product change), the
Spreadsheet budget specs (`BenchmarkPage_Phase11ReadinessMetricsPass` - only its wall-clock budgets - and the other `BenchmarkPage_*` budget specs; its deterministic counter contract is `BenchmarkPage_Phase11StructuralCountersHold`, which runs in the normal lanes) and the Email editor's 50+ block keystroke bound
(`EmailEditorCanvasWysiwygF9AE2ETests.Typing_in_the_inspector_repaints_only_the_edited_block`).

These are wall-clock budgets (Web Vitals, frame time, per-keystroke latency) and they only hold on an **idle machine** -
under the full lane the same build measured 6.4 s LCP where an idle run measures ~1 s. They are therefore excluded from
the full lane (`TestCategory!=Performance`) instead of being loosened: a budget that is relaxed until it passes under
load stops guarding anything. Run the perf lane on its own (no build, no other lane in parallel); the report lands in
`TestResults/e2e-perf-<timestamp>/` (`perf.trx` + `summary.json`). To put a spec on this lane add
`[TestCategory("Performance")]`; do that only for assertions on elapsed time or throughput. Functional specs that merely *open* a benchmark page
(`BenchmarkPage_RunsCanvasBenchmark`, `BenchmarkPage_ExposesPasteLatency*`) assert that the page runs and exposes a
metric, not a budget, so they stay in the full lane without the `Performance` category.

**Decision DEC-TEMPO-PERF-LANE-BUDGETS.** Wall-clock budgets are kept at their product value and moved to a dedicated serial lane rather than loosened for the shared full lane. Every perf spec logs its measured number (`[perf] ...` line) so the lane produces evidence even when green, and a red run is judged from the logged breakdown (FCP/navigation timings, render-blocking CDN resources of the demo) rather than by raising the threshold.

**The bUnit counterpart.** `Tempo.Blazor.Tests` has the same problem in miniature: two facts assert a stopwatch budget
(a 200 000-task BPMN import under 10 s, a 200-node / 500-edge agent-graph layout under 50 ms) while twelve xUnit threads
share the machine, so a red run measured the queue (13 s and 56 ms in the loaded FZE-15 runs, ~2 s and 20–30 ms alone).
They now live in the `WallClockBudgets` collection (`tests/Tempo.Blazor.Tests/WallClockBudgets.cs`,
`[CollectionDefinition(Name, DisableParallelization = true)]`), which xUnit runs exclusively: the product budgets keep
their values and the measurement no longer includes the other suites. Add a class there only when its assertions read
elapsed time or throughput. The same attribute is the tool for a whole-demo-page suite whose `WaitForAssertion` is
starved by the parallel render load — `HeavyDemoPageRenders` is that collection.

## WASM / Server / InteractiveAuto lanes

The suite also tags **which host** a spec runs against, because the same page can behave differently on each of the
three demo hosts:

- `[TestCategory("WASM")]` — the WebAssembly demo (`:7106`), the default.
- `[TestCategory("Server")]` — the Blazor Server demo (`:7107`), i.e. a real circuit: keyboard and focus state travel
  over SignalR, DOM updates arrive asynchronously and a rejected focus move tears the circuit down.
- `[TestCategory("InteractiveAuto")]` — the InteractiveAuto demo (`:7108`): the page prerenders, becomes interactive on
  the Server circuit and is then handed to WebAssembly, so the DOM is re-created mid-session.

A spec that is not lane-specific should not exist in three copies. The pattern is one **lane-agnostic base** holding the
behaviour and one **~10-line subclass per lane** overriding `BaseUrl` (the WASM subclass keeps the historical class name);
`SortableListE2EBase` + `SortableListE2ETests`/`SortableListServerE2ETests`/`SortableListInteractiveAutoE2ETests` is the
reference. Run one lane with
`dotnet test tests/Tempo.Blazor.E2E --filter "FullyQualifiedName~<Spec>ServerE2ETests"` (and `…InteractiveAutoE2ETests`);
the hosts are self-hosted by `PlaywrightTestBase` unless `TM_E2E_SELF_HOST=false`.

These specs run on all three lanes today: `SortableList`, `ContextUsage`, `DataDisplayKpi`, `FacetFilter`, `UsageMeter`,
`SegmentedControl`, `TraceWaterfall` (`/data-display`), `TraceWaterfallPage` (`/trace-waterfall`), `AnalyticsKit`
(`/analytics-kit`), `TmChartIndexTooltip` (`/charts`), `AiAgents` and `AiAgentVisualizations`. Screenshots stay in
`TestResults/` and are written once per lane (the lanes never run in parallel: `[assembly: DoNotParallelize]`, and the
demo hosts bind fixed ports).

**What a lane actually catches.** Two classes of defect only reproduce away from WASM, so a new interaction spec belongs
on all three lanes instead of WASM only:

- **Circuit-latency races.** A fixed `WaitForTimeoutAsync` after a key press can be enough on WASM (same renderer tick)
  and too short across a SignalR round trip. Wait on the *observable state* (`WaitForFunctionAsync`/
  `Expect(...).ToHaveCountAsync`) rather than sleeping.
- **DOM-identity loss (proved on the InteractiveAuto lane).** When a render REPLACES the element under the pointer, the
  browser never delivers that element's `mouseout`/`mouseleave`, so hover state sticks. `TmChart`'s index overlay hid this
  for months because the crosshair and the hover-zone group shared render-tree sequence number `0`, and even a first fix
  let a per-series dot land on the zones group's number at the sixth series. Rule for a conditional overlay: give the
  persistent part and the appearing part **distinct, FIXED bands**, and give every loop body **one** sequence number that
  is reused on every iteration — a number that moves with the loop index is a band that grows into the next one. Assert
  node identity in the browser spec (`elementHandle.EvaluateAsync("el => el.isConnected")`); a bUnit render rebuilds its
  DOM per render, so a component test can only assert the bands in the component's own render tree
  (`RenderTreeFrame.Sequence`, as `TmChartIndexTooltipTests` does) plus the markup contract (the zones and their rects
  are still there and `mouseout` clears the card).

**Converted bases (plan 7ba95ed6, Fáze 15).** These bases no longer wait on a guessed interval before a render-driven
assertion; each one waits on the state its very next line reads (`Expect(...).ToHaveAttributeAsync` / `ToHaveCountAsync` /
`ToHaveTextAsync` / `ToBeCheckedAsync` / `ToBeFocusedAsync` / `Not.ToHaveCountAsync`, a `WaitForFunctionAsync` on the
reported value, or `WaitForLayoutToSettleAsync` for geometry and screenshots):

| Base | Former fixed delays |
|------|---------------------|
| `SortableListE2EBase` | 15 (one per-step pointer input pause stays, see below) |
| `ContextUsageE2EBase` | 7 |
| `UsageMeterE2EBase` | 8 |
| `SegmentedControlE2EBase` | 3 |
| `TraceWaterfallE2EBase` | 13 |
| `TraceWaterfallPageE2EBase` | 13 (one negative-window pause stays, see below) |
| `AnalyticsKitE2EBase` | 14 |
| `DataDisplayKpiE2EBase` | 3 (the screenshot settle now waits for fonts, finished colour transitions and a stable box) |
| `FacetFilterE2EBase` | converted earlier (phase 11) and is the reference |

Two narrow exceptions are intentional and carry a comment at the call site:

- **A window that is the behaviour under test.** `TraceWaterfallPageE2EBase`'s keyboard walk keeps one short pause after
  `ArrowLeft`, because the assertion is "the focus must NOT move" — a negative claim needs a window in which the move
  would have shown up.
- **Per-step pointer input.** `SortableListE2EBase`'s drag keeps a 30 ms pause between its eight `Mouse.MoveAsync` steps:
  each move has to reach the module as its own pointer event so it can be hit-tested. It is input, not a wait for a
  render.

Screenshot helpers take the selector of the section they frame and settle on it (fonts loaded, no CSS transition running,
identical boxes across three frames) instead of pausing; a theme switch additionally waits for the demo shell's own
`data-theme`/`dark` signature and the finished `transition-colors` fade, so a computed colour is never read mid-repaint.

## Regression screenshots

**Regression-screenshot convention:** a `before`/`after` PNG pair may enter the
repository ONLY as the output of a named test calling `TakeScreenshotAsync`
(see `PlaywrightTestBase.TakeScreenshotAsync`), never copied in by hand. The
test that produces the pair must be cited next to the files
(`__screenshots__/<set-name>/README.md` or the test's XML comment) — a pair
with no test that reproduces it is deleted (N146, 2026-09-22: the
`regression-2.9.0` set was byte-identical between "versions" and wired into
nothing — it implied a verification that never ran).

**Updating committed baselines (plan 643bba06, phase 9).** The editor-redesign screenshot sets
(`__screenshots__/wireframe/phase2…phase7`, `document-library/{redesign,scope,mobile}`, the e-mail `f8/f9/f10-*` PNGs) are
captured into the git-ignored `TestResults` folder by default and rewritten in the repository only on purpose:

```powershell
$env:TM_E2E_UPDATE_BASELINE = '1'
dotnet test tests/Tempo.Blazor.E2E --filter "FullyQualifiedName~WireframePhase7MobileE2ETests"
git status --short   # only the targeted sets may change; `git checkout -- <path>` everything else
```

Every set directory carries a `README.md` naming the producing test. Review a rewritten PNG against the design reference
(`output/imagegen/tempo-reimagined/<package>/…`, git-ignored) before committing it. A full E2E run also rewrites tracked
screenshots of unrelated suites (non-deterministic anti-aliasing / data dates): revert those instead of committing them.

## Node module lane

JS engine unit tests run separately and are cheap enough for every commit:

- `npm run test:document-editor` — all `*.test.mjs` under
  `src/Tempo.Blazor.DocumentEditor/wwwroot/js/document-editor` and
  `.../document-editor-canvas`. File enumeration is done by
  `scripts/run-node-tests.mjs` (explicit filesystem walk, no shell/Node glob
  expansion), so a stale glob can never silently skip tests again — the runner
  fails when a root is missing or matches no files.
- `npm run test:reporting-modules` — reporting JS modules via the same runner.
- `npm run test:overlay` — every `*.test.mjs` under `src/Tempo.Blazor/wwwroot/js` (overlay
  placement, pointer-drag, pointer-gesture, workflow/scheduler/dashboard pointer).
- `npm run test:diagram-editor` — `src/Tempo.Blazor.DiagramEditor/wwwroot/js` (touch session
  stack over the real core helpers, plus the engine tests that load `diagram-editor.js` in a
  `node:vm` context).
- `npm run test:wireframe` — `src/Tempo.Blazor.Wireframe/wwwroot/js` (`wireframe-designer.js` loaded in a
  `node:vm` context: export paint baking) plus `wireframe-gestures.mjs`.
- `npm run test:spreadsheet` — `src/Tempo.Blazor.Spreadsheet/wwwroot/js` (`spreadsheet-canvas.js` loaded in
  a `node:vm` context through `window.tmSpreadsheetCanvas._internals`: the token palette, the SP1 density
  scales, the header-highlight ranges/strips and the alpha helper).
- `npm run test:email-templates` — `tm-email-save-shortcut.js` (Ctrl/⌘+S guard).
- `npm run test:pdf-viewer` — `pdf-viewer-size.mjs` and `pdf-viewer-render.mjs` (RenderTask bookkeeping).

- `npm run test:core-modules` — tm-animated-number.js + TmSegmentedControl.razor.js + TmChart.razor.js + tm-tag-picker-search.js (explicit file list; the animated-number file also runs in `test:overlay`).

CI: `.github/workflows/js-node-tests.yml` runs every lane (plus the document-editor bundle freshness check) on every push and pull request.

## Loaded DocumentEditor batch

The document-editor specs share a few wall-clock-sensitive paths (overlay first render, ribbon measurement, popover placement) that only
go red when the machine is busy. `scripts/run-e2e-de-loaded-batch.ps1` (Windows/Linux, pwsh) and `scripts/run-e2e-de-loaded-batch.sh` (Linux, bash)
turn the setup that used to live in a remaining-task note into one reproducible command (decision `E2E-LOADED-BATCH-HARNESS`):

- **What runs:** twelve classes - `DocumentEditorRibbon`, `DocumentEditorRedesignPhase2/6/7/9`, `DocumentEditorPhase5Review`,
  `DocumentEditorCanvasContentControls`, `DocumentEditorCanvasCommandRegistry`, `DocumentEditorModality`, `DocumentEditorTokenMenu`,
  `DocumentEditorCanvasTable`, `DocumentEditorOverlayBoxes` (`*E2ETests`; ~97 specs, 25-40 min per round) - through `dotnet test --no-build`.
  Build first (`dotnet build tests/Tempo.Blazor.E2E`) or pass `-Build` / `-B`.
- **The load:** `-BusyProcesses` (default 20) busy-loop processes pinned to `-Cores` (default `8-23` on a machine with >= 24 cores, else all cores) with
  `taskset` (Windows: `ProcessorAffinity`), and the `dotnet test` pinned to the SAME cores, with `LANG=en_US.UTF-8` exported (the demo
  hosts inherit the culture; .NET builds it from the variable alone, so the glibc locale need not be generated). `LC_ALL=en_US.UTF-8` is exported only when
  `locale -a` lists that locale - otherwise `LC_ALL` / `LC_MESSAGES` / `LC_CTYPE` are unset, so an ambient value cannot win over `LANG` (and bash does not warn
  per process). Leftover demo hosts on the fixed ports (found with `lsof`, else `ss`, else `fuser`; one warning when none is installed) are reaped before every round
  (TERM, 1 s, KILL); the load is stopped after every round, and a signal (INT -> exit 130, TERM -> exit 143) ends the round in flight, stops the load and reaps the hosts.
  The test run starts through `setsid`, so `dotnet test`, the testhost, the demo hosts and every Playwright browser share ONE process group (and a terminal Ctrl+C no
  longer reaches them by itself). The group id is the pid of the launched job (a background job of a non-interactive shell is never a group leader, so `setsid` execs in
  place) and is recorded when the round starts, never looked up afterwards: the INT/TERM trap, the end of every round and the final cleanup send TERM and then KILL to
  that group, so no browser is orphaned (`pgrep -f ms-playwright` is empty afterwards). The `.ps1` does the same on Linux (`setsid` + a group kill, `Stop-TestTree`, also from
  `finally`). On Windows it can only run `taskkill /T` from the launcher pid, which walks the tree while `dotnet test` is alive (Ctrl+C, a terminating error); once the
  launcher has exited its children are re-parented and no tree is left to find, so a browser leaked by a round that ended on its own is not killed by this script -
  `Clear-Hosts` reaps only the demo hosts on the fixed ports.
- **The report:** `-Rounds` (default 10) rounds; `artifacts/e2e-loaded/<timestamp>/round-<n>.trx` + `round-<n>.log` (the `.ps1` also `round-<n>.err.log`) + `summary.json` + `summary.txt`
  (git-ignored). A round is green only when `dotnet test` exits 0, the TRX has 0 failed and at least 1 passed (a filter that matches nothing is not green).
  The run stops at the first red round (`-KeepGoing` / `-k` continues) and reports the rounds run, green/red counts, the **consecutive green streak at the end**
  and the best streak; the exit code is 0 only when the streak reached `-Target` (default 10).
- **Acceptance:** the DE batch is "stable under load" after 10 consecutive green rounds on the same commit. Record the load average next to the result
  (the summary prints it); a red round is triaged like any full-lane failure - rerun the failing spec alone first.

Linux: `scripts/run-e2e-de-loaded-batch.sh -r 10` (options `-b -c -t -B -k -m -f`); Windows or pwsh: `scripts/run-e2e-de-loaded-batch.ps1 -Rounds 10`.
`-m` / `-MaxMinutes` is a wall-clock budget: no new round starts once it is used up, the finished rounds are reported.

**Recorded run (2026-12-01, 32-core machine, cores 8-23, 20 busy loops, load average ~28):** 3 rounds, 3 green (97/97 each, 40-41 min per round), streak 3 of the
10 asked for - the remaining 7 rounds are an unattended ~5 h run for an idle night (`scripts/run-e2e-de-loaded-batch.sh -r 10`). Before that run the lane had 69/69
smoke, 21/21 Firefox-and-sort-button specs with `TM_E2E_REQUIRE_FIREFOX=true`, and `scripts/run-e2e-full.ps1 -OnlyShard 1 -NoBuild` starts and reports on Linux
(`Clear-E2EOrphanedHosts` is Windows-only there and only warns, so reap stale hosts on 5100/7106/5010/7107/7108 yourself between shards).

## Baseline policy

A lane is considered **baselined** when it is green three consecutive runs on
the same commit. Phases that change components must keep the smoke lane green
(PR gate); full-lane regressions are triaged after each full run — classify each failure
as pre-existing (tracked in the triage list) or a regression introduced by the
change under test before merging.

## Environment for the full lane

A verified full-suite run needs a specific machine environment or a subset of
failures will be environment noise (class E) rather than product signal.
Recorded 2026-09-26 while investigating 12 deterministically red tests on a
machine whose defaults differed from the machine that recorded
`full-run-20260924`:

- **`LANG=en_US.UTF-8 LC_ALL=en_US.UTF-8`** — the self-hosted demo apps
  inherit the process culture, and several full-lane tests (F9, F12, F13,
  F14) assert against localized text that differs under a non-English
  system locale (e.g. `cs_CZ.UTF-8`). Export both before the run; do not rely
  on the shell's ambient locale.
- **Font substitution pinned to DejaVu** — headless Chromium's PDF/text
  export path can pick a different font than the one the browser itself
  renders with when a system font package (e.g. `ttf-mscorefonts`, which
  substitutes Arial) is installed. `BrowserAndServerExports_AgreeOnPaginationAndTextLayer_AndOpenInTmPdfViewer`
  compares the two and goes red on font mismatch. Point `FONTCONFIG_FILE` at
  a fontconfig file that only resolves the DejaVu family before running the
  full lane, so both paths agree.
- **`TM_E2E_TRACE_ON_FAILURE=false`** for the acceptance measurement itself
  (see above) — traces are for triage runs, not the recorded evidence.

Three tests remained red even with the above (`Overlay_Hides_WhenAnchorScrollsFullyOutOfViewport`,
`EB4_InlineToolbar_BottomEdge_CaptureBaseline`, `PhaseE7_CanvasConnectorEndpointClipboardAndAllDrawingTypesPersistWithScreenshotEvidence`):
their fixed post-scroll wait windows raced the browser's default smooth-scroll
animation rather than an environment difference; the tests themselves now
pass `behavior: 'instant'` to their `scrollTo`/`scrollIntoView` calls (see the
`test(e2e): make scroll-dependent overlay, EB4 and E7 tests deterministic`
commit) so this is not a required environment step, just recorded here for
context on why those three were part of the same investigation.

### Firefox legs (phase 32 of the document-editor redesign plan)

Seven specs launch their OWN Playwright + Firefox pair (`Overlay_Firefox_OpensAsPopover_AndDismisses`, `TmFilterableDropdown_Firefox_*`, the two Notion
`*_Firefox_InsideTmModal_IsTopmost` legs and the three `TmDataTableSortButton*_Firefox` specs), because `PlaywrightTestBase` runs Chromium only. Firefox is an
optional Playwright download, so a machine without it used to FAIL them for an environment reason. They now go through
`FirefoxAvailability.LaunchOrSkipAsync`:

- Firefox missing, default: the leg is **Inconclusive (skipped) with the install command** (`pwsh <E2E bin folder>/playwright.ps1 install firefox`, the
  path built from the test's own output folder) - the PR/smoke lanes stay usable on a machine without it. A Firefox that is installed but fails to start is
  still a failure.
- `TM_E2E_REQUIRE_FIREFOX=true` (also `1`/`yes`): a missing Firefox **fails** the leg. `scripts/run-e2e-full.ps1` sets it unless `-AllowMissingFirefox` is
  passed, so a green full lane really ran the Firefox legs; with the switch, the skipped count of `summary.md` carries them.

**Installing Firefox without sudo (verified 2026-12-01, Ubuntu 26.04).** `pwsh tests/Tempo.Blazor.E2E/bin/Debug/net10.0/playwright.ps1 install firefox`
refuses an Ubuntu release Playwright 1.51 does not know ("does not support firefox on ubuntu26.04-x64"). Point the driver at the closest supported
platform for BOTH the install and the test run - no system package is needed:

```bash
export PLAYWRIGHT_HOST_PLATFORM_OVERRIDE=ubuntu24.04-x64
pwsh tests/Tempo.Blazor.E2E/bin/Debug/net10.0/playwright.ps1 install firefox   # ~90 MB into ~/.cache/ms-playwright/firefox-1475
TM_E2E_REQUIRE_FIREFOX=true dotnet test tests/Tempo.Blazor.E2E --no-build --filter "Name~Firefox|ClassName~TmDataTableSortButtonE2ETests|ClassName~TmDataTableSortButtonVisualE2ETests"
```

The loaded-batch scripts export the override themselves on such a host.

**Page-tab drag in Firefox (verified 2026-12-01, phase 48).** `DiagramEditor_Firefox_PageTabDrag_Reorders` (`DiagramEditorPageTabsE2ETests`) and
`WireframeEditor_Firefox_PageTabDrag_Reorders` (`WireframePageTabsFirefoxE2ETests`, new in phase 48; the third demo editor keeps `PageNavigation=Tabs`) both run
GREEN on Playwright Firefox with `TM_E2E_REQUIRE_FIREFOX=true`: the HTML5 drag of a `draggable` page tab onto another one reorders them. Alt+Arrow stays the
keyboard alternative (WCAG 2.5.7), not a Firefox workaround.

### Timing-masked races (recorded 2026-09-27)

Four more tests (`Phase15_CanvasImages_RenderSelectResizeMoveAndPersist`,
`Phase17_CommentsRevisionsAndRestrictedEditing_RenderAndReviewFromCanvas`,
`PasteSpecial_Transpose_SwapsRowToColumn`,
`WrapWithSlots_KeepsTheSlotsOnTheFirstRow_InPillAndEnclosed`) were red in every
serial residual yet green whenever they were observed closely. Two things hide
this class of failure, so neither may be used to call a test "fixed":

- **Failure traces slow the run enough to close the race.** The same four went
  7/7 green with `TM_E2E_TRACE_ON_FAILURE=true` and red with `false`. Reproduce
  and accept with traces OFF; use traces only once a failure is reproduced.
- **CPU contention does the same.** A concurrent build or test run on the
  machine (load average well above the core count) turned them green again.
  Record the load next to any acceptance run.

One of the four was not a test problem at all: `PasteSpecial_Transpose_SwapsRowToColumn`
exposed a real `TmSpreadsheet` defect. The canvas engine queued Shift+Arrow selection changes for .NET
through a debounced command log while Ctrl+C reached .NET at once, so the internal clipboard held the
previous selection. Fixed in `spreadsheet-canvas.js` (key commands deliver the state queued up to their
key press first — see the 2.9.0 CHANGELOG entry), guarded by the deterministic
`PasteSpecial_CopyInTheSameTaskAsTheSelectionChange_CopiesTheExtendedRange`,
`PasteSpecial_SelectionChangedAfterTheCopy_DoesNotLeakIntoTheCopiedRange` and
`Delete_InTheSameTaskAsTheSelectionChange_ClearsTheExtendedRange`. Do not read its old red as flakiness.

What the three test-side ones raced, for anyone writing a similar test:

- **`WaitForFunctionAsync` does not await its predicate.** An `async` predicate
  returns a Promise, which is truthy, so the wait resolves on its first poll
  whatever the page says (`async () => false` returns after ~10 ms;
  `() => false` times out). Load anything the predicate needs (e.g. the canvas
  interop module into `window.__tmDocumentCanvasInteropModule`) with an awaited
  `EvaluateAsync` first, then poll with a synchronous predicate.
- **The demo host keeps moving after `data-blazor-ready`.** It loads Tailwind
  from the Play CDN and Inter from Google Fonts at runtime (both need network
  access); the freshly generated classes start ~40 `transition-all` CSS
  transitions that shift the page for ~250 ms. Geometry assertions must wait
  for fonts loaded, no running `CSSTransition`, and a box signature that is
  stable across frames — not for a fixed delay.
- **`scroll-behavior: smooth` on `<html>`** (demo `app.css`) turns every
  `scrollIntoView`/`scrollTo` without `behavior: 'instant'` into an animation;
  coordinates read a frame or two later are mid-scroll.
- **Debounced UI state**: the document editor's revision rail is refreshed
  200 ms after the last model change and then scrolls the selection into view;
  click review actions only once the rail lists the engine's pending revisions
  and has stopped moving.

### Click points under a comment / revision marker, and a card on the rotate handle (recorded 2026-12-01)

Four document-editor canvas specs were red on every tree since the redesign phases 25/26 and were carried as "pre-existing". Three share one cause that is
NOT a product defect: the comment and revision markers are `<button>`s laid over the run they mark, and a plain click on one SELECTS THE THREAD (the press itself
still places the caret; the following `click` then selects the revision / comment and moves the selection to it). The demo contract and history documents now
carry markers over the lines the specs clicked, so `UxB1_HomeKey_MovesToLineStart`, `UxB1_End_StaysOnWrappedLine` and
`AutoFit_At1600WithTheDemoSidebar_*` ended with the caret at offset 0 and the Revisions inspector open. The specs now choose a click point whose
`document.elementFromPoint` is not inside `[data-comment-id], [data-revision-id]` (and skip a block whose line is marked end to end). Rule: **a spec that clicks
into text of a seeded document first asks what is under the point.**

The fourth, `PhaseE7_CanvasInsertedShapesPointerKeyboardAndDeleteInteractionsHaveScreenshotEvidence`, was a real product defect: the floating object card
placed ABOVE a selected shape lay on its rotate handle (the card's bottom edge was 8 px over the top edge, the handle floats 24 px over it), so a pointer
rotation was impossible while the card was up. `buildMiniToolbarPayload` now clears the handle (`ROTATE_HANDLE_CLEARANCE` x zoom + the gap, and the handle turns with the object: under it at 180 degrees,
up and to the right at 45) and counts that clearance in the room-above and room-below tests.

Phase 48 generalises that to ANY rotation and to the side placements: the pure `rotatedObjectCardClearance(rect, rotation)` (`objects/object-card-clearance.mjs`,
node-tested at 0 / 45 / 90 / 135 / 180 / 270 degrees) returns the bounding box of the four rotated corners united with the rotate handle's target (the handle sits at
`centre + (height / 2 + 24) x (sin, -cos)`), and `buildMiniToolbarPayload` keeps the card off that whole box: above ends over it, below starts under it, a side card
stands beyond its left / right edge (the handle is on the right at 90 degrees, on the left at 270). The E2E spec is `DocumentEditorRedesignPhase48E2ETests`
(`ObjectCard_ClearsTheRotateHandleAndTheTurnedPicture_AtAnyRotation`, 0 / 45 / 90 / 270 degrees on the contract demo's inline picture, placement `above`; two passes in a 330 px viewport with no room above or below - a START-aligned picture asserts `side` and, at 90 degrees, a card right of the handle, an END-aligned one asserts `side` and, at 270, a card left of it; the picture is aligned first because the document region is only ~780 px wide; captures in
`__screenshots__/document-editor-redesign/phase-48/` with `TM_WRITE_BASELINES=1`).

`Bounded_FittedPage_VirtualizesInCssPixels_AtTheTabletAndThePhone` assumed the phone's fitted page; the phone's default is the reading reflow since phase 31, so it
passes `phoneReading=fitpage` (a new query switch of the `/canvas-engine-host` demo page, like `pageFit` and `pageThumbnails`).

### "Execution context was destroyed" without a navigation (recorded 2026-10-24)

`DiagramTabletTouchE2ETests.Tablet_ReadOnly_TapEdge_SelectsForInspection` failed on the first attempt in most isolated runs
(5/6 and 8/8 in two probe series; `--expose-gc` was ruled out as the trigger) with "Execution context was destroyed, most likely
because of a navigation", and carried a retry wrapper for it. **No navigation ever happened**: CDP `Page.frameRequestedNavigation`,
`frameStartedNavigating`, `frameNavigated`, `Runtime.executionContextsCleared`, `Target.targetInfoChanged`, lifecycle events,
`beforeunload`/`pagehide`, `location.*` hooks and the History/Navigation API all stayed silent, the tab kept its
`performance.timeOrigin`, and the page-side code (including the 40 ms timer) ran to the end. The `pw:protocol` log shows the real
answer: `Runtime.callFunctionOn` returned `{"code":-32000,"message":"Promise was collected"}`. The helper used one `async`
`EvaluateAsync` that awaited a page timer between `pointerdown` and `pointerup`; Chromium answers "Promise was collected" for the awaited
promise while the WASM demo host is busy, and Playwright 1.51 rewrites **every** non-JS protocol error of an evaluate into
"Execution context was destroyed, most likely because of a navigation" (`crExecutionContext.js`).

Rule: **do not await a page-side timer/promise inside one `EvaluateAsync`.** Dispatch the events from separate synchronous
evaluates (the round trip is the press duration) or poll with `WaitForFunctionAsync` and a synchronous predicate. When this
message shows up, run with `DEBUG=pw:protocol` before suspecting the app or adding a retry.

**Document-editor canvas specs (same root cause, fixed).** Seven `DocumentEditorCanvas*E2ETests` classes (Autocorrect, Fields,
InlineFormat, MathEquations, SearchOutlineToc, ShapesDrawings, UxFix) carried "retry on Execution context was destroyed"
wrappers (`IsExecutionContextReset`, `EvaluateWithContextRetryAsync`, ...). Every one wrapped an `async` evaluate that did
`await import('…/interop.mjs')` (or awaited a page timer / animation frames) and every retried failure carried a `Promise was collected`
answer with no frame navigation, so none guarded a real navigation. They are removed together with `ContextLossRetryPolicyTests` (it
only unit-tested the UxFix policy helpers, which no longer exist; no other user remained). The specs now read the engine through
`CanvasInteropBridge` (loads the module once with a synchronous `WaitForFunction` predicate, parks it on `window.__tmCanvasInterop`,
all later evaluates are synchronous) and wait for paint with `CanvasInteropBridge.WaitForFramesAsync` instead of `Task.Delay`.
What stays from the old UxFix policy is the guard: `FrameNavigated` is counted after the page is ready and a real mid-test
navigation fails the test. The two retained `catch (TimeoutException)` + reload loops in `OpenDocumentAsync`/`OpenPhaseE8DocumentAsync`
are the cold-boot kind (a `GotoAsync` timeout), not context-loss retries. `CanvasEvaluateGuardTests` (browser-free) fails when a
canvas spec matches the "Execution context was destroyed" text again or awaits a promise / `import()` inside an evaluate; ten
canvas classes that still do the latter are listed in its frozen `NotYetConverted` set, which may only shrink.
Verified: the seven converted classes (29 tests) pass; `InMemoryDocumentEditorProvider.SeedCanvasSearchOutlineTocDocument` now keeps an already saved document, because the demo re-runs the seeder on in-app navigation and silently replaced the edits the SearchOutlineToc specs had just saved.

## Boot readiness and cold-boot recovery

The central boot gate (`GotoAppReadyAsync` / `ReloadAppReadyAsync` / `NavigateAppReadyAsync`) waits on **states** (`DOMContentLoaded`, the app shell, then the
`data-blazor-ready` attribute the demo layout sets once an interactive runtime has rendered) - never on a sleep. A cold
WASM boot under full-lane CPU load can exceed any fixed window without anything being broken, so the budgets are
configurable:

- `TM_E2E_READY_TIMEOUT_MS` sets the `data-blazor-ready` cap (default **120000**, the former hard-coded value was
  60 s); the `DOMContentLoaded` wait follows it and the shell / text fallback waits scale with it (30 s / 90 s at the
  default). An unusable value (non-numeric, <= 0, > 30 min) is ignored. Boots slower than 15 s are logged
  (`[e2e] slow boot`) so a creeping regression is visible.
- **One controlled reload.** `PlaywrightTestBase.GotoAppReadyAsync(page, url)` navigates, waits for readiness and, when
  that wait *times out*, reloads the same page exactly once (the app and its cached framework assets are up by then; only
  the first boot was slow) and waits again. A second timeout - or any non-timeout failure - propagates. This is the
  **only** place that recovery lives: specs and per-feature harnesses (`EmailTemplateE2ETestBase.OpenAsync`, the
  Email F8/F9/F10 helpers, Wireframe, Audit log, charts, ...) call it instead of keeping a local `try/catch
  (TimeoutException) { ReloadAsync }` copy; `ReadinessInfrastructureTests.NoSpecKeepsALocalColdBootRecoveryCopy`
  fails a test (it does not break the build) as soon as a spec reintroduces a copy. The guard flags a file that still
  names `WaitForAppReadyAsync` (now private, so such a file no longer compiles in a spec) and has `catch (TimeoutException|PlaywrightException|Exception ...) { ... ReloadAsync }` or a
  `catch (<those types> ...) when (... attempt ...)` retry loop. The logic itself (`ReadinessTimeouts` in
  `ReadinessTimeouts.cs`, `ColdBootRecovery` in `ColdBootRecovery.cs`) is browser-free and unit tested in
  `ReadinessInfrastructureTests`.
- **First attempt includes the navigation.** `GotoAppReadyAsync` runs `GotoAsync` *inside* the first attempt, so a
  navigation that itself times out on a slow cold boot gets the same single recovery (a reload, or a fresh navigation
  when the page never left `about:blank`).
- **One deadline per attempt.** The boot gate measures one `ReadyMs` deadline per attempt; each sub-wait
  (DOMContentLoaded, shell selector, text fallback, `data-blazor-ready`) gets only the time that is left (at least 1 ms),
  so the pre-gates can never add up to more than `TM_E2E_READY_TIMEOUT_MS`.
- **Rule: contexts and navigations go through the base.** A spec creates its browser context ONLY with
  `PlaywrightTestBase.CreateContextAsync` (`(bool hasTouch)`, `(width, height, hasTouch, isMobile)` or the general
  `(BrowserNewContextOptions options, bool trace = true)`; the options are cloned and get the suite defaults
  `en-US`, `IgnoreHTTPSErrors`, `AcceptDownloads` and a 1280x720 viewport) and navigates ONLY with `GotoAppReadyAsync`
  (a page) or `ReloadAppReadyAsync` (a reload of the current page). Both give the failure trace, the bounded,
  relaunching context creation, the cleanup registration and the one controlled cold-boot reload; a hand-written
  `Browser.NewContextAsync` + `GotoAsync` + a bare `data-blazor-ready` wait has none of them (the 2026-11-20
  `Scheduler_Touch_SwipeFromEventCentre_Scrolls_AndDoesNotResize (768)` run lost 120 s to exactly that).
  **Exceptions** (permanent, with a reason in `KnownOffenders`): the Firefox legs that launch their own Playwright + Firefox
  (`FilterableDropdown`, `NotionOverlayInModal`, `OverlayPanel`, `TmDataTableSortButton`, `TmDataTableSortButtonVisual`)
  and the `ReportingF*` specs that start their own `dotnet` host. Performance specs pass `trace: false` so tracing
  does not skew the budget they measure.
- **Central helpers (phase 1a).** Besides `GotoAppReadyAsync` / `ReloadAppReadyAsync(page, waitUntil = Load)`:
  - `NavigateAppReadyAsync(page, trigger)` runs a trigger that loads a NEW document (a culture switch, a `forceLoad`
    link) and gates on the NEW document (the old one is ALWAYS marked first, so the gate can never pass on it) with the
    same one controlled reload. A trigger that does not replace the document fails loudly ("did not load a new document");
    client-side routing is not its job. `SwitchLanguageAsync` uses it.
  - `OpenAppPageAsync(url, options?, beforeNavigate?, waitUntil = Load, trace = true)` = `CreateContextAsync(options)` +
    `beforeNavigate(context)` (init scripts, routes, cookies, permissions) + one page + `GotoAppReadyAsync`; `page.Context`
    is the context. Every per-spec option (viewport, locale, touch/isMobile, color scheme, reduced motion, forced colors,
    device scale factor, accept downloads, permissions, timezone) is passed through unchanged.
  - `GotoWithoutBootRecoveryAsync(page, url, reason)` is for the specs whose SUBJECT is the boot (a boot measurement, a boot
    stalled on purpose): no gate, no reload, the reason is written to the test output. Such a spec creates its context with
    `CreateContextAsync(options, trace: false)` so the tracing overhead does not skew the timing.
  - **Kits are handed the test, not a browser.** A static per-feature kit (`DataTableE2EKit`, `DataTableSpecs`,
    `MultiViewListSpecs`, the `SigningRedesignPhaseNSpecs`, the `*Smoke` classes) receives the `PlaywrightTestBase` and calls
    `test.OpenAppPageAsync(...)` / `test.CreateContextAsync(...)` / `test.GotoAppReadyAsync(...)` (the base URL is
    `test.AppBaseUrl`); it never takes an `IBrowser` + `baseUrl` + `registerContext` + a readiness delegate, and never keeps
    its own `data-blazor-ready` gate (rule R3).
  - `WaitForAppReadyAsync` and `RegisterContext` are **private** (the `[Obsolete]` migration warnings are gone; CS0618 = 0).
    Specs never call them. The shared Chromium instance (`Browser`) is `private static`; specs go through
    `CreateContextAsync` / `OpenAppPageAsync`.
  - `WaitForPredicateAsync(page, expression, timeoutMs?)` / `WaitForPredicateAsync(page, expression, arg, timeoutMs?)`
    polls through `EvaluateAsync`, so an `async` page predicate is actually awaited (Playwright's
    `WaitForFunctionAsync` treats a Promise object as already-truthy) and a `PageWaitForFunctionOptions`
    timeout cannot be bound as `arg` (the two-argument overload). Guard: R8 in
    `ReadinessInfrastructureTests` (async predicate or options-as-arg = 0).
- **Ratchet.** `ReadinessInfrastructureTests.NoSpecOpensItsOwnContextOrBootsPastTheCentralRecovery_RatchetedByKnownOffenders`
  scans every `*.cs` of the E2E project (comments stripped; the `PlaywrightTestBase.cs` / `PlaywrightTestBase.<Part>.cs` partials and the guard itself excluded) for
  `.NewContextAsync(`, `.GotoAsync(...); await WaitForAppReadyAsync(` (and the `ReloadAsync` twin),
  `WaitForFunctionAsync("...data-blazor-ready` and `RegisterContext(`. A sixth rule, R6, is NOT ratcheted: `AddInitScriptAsync("() => ...` (an
  arrow-function init script) must have zero hits - Playwright .NET evaluates the string as a script, so an arrow function is
  only an uncalled expression and the script silently does nothing. `KnownOffenders` holds **only the permanent exceptions**
  (Firefox legs, `ReportingF*` with their own host) with a reason. The test fails for a NEW file, for a count that GROWS and for a count that
  DROPS without the entry being lowered (delete the entry at zero), so converted code cannot regress and the list only
  shrinks.
- **Cold-boot recovery proof.** `BootRecoveryE2ETests` cuts EVERY `_framework/*.wasm` request while the first document
  is active (the runtime's `enableDownloadRetry` absorbs a single abort, so one cut proves nothing) and asserts that
  `GotoAppReadyAsync` recovers with exactly one reload (two main-frame navigations). It fails when the recovery in
  `GotoAppReadyAsync` is removed.
- **Delayed entrance animations.** `WaitForLayoutToSettleAsync` only sees CSS transitions; a spec that must hover or
  click an element that plays a delayed animation (chart points) calls `WaitForAnimationsToFinishAsync(page, scopeSelector)`
  first (finite running/pending animations of the scope's subtree, 10 s budget, asserted).
## Practical notes for running locally

- All four hosts are auto-started by `PlaywrightTestBase.EnsureDemoHostsAsync`
  (Demo API on `https://localhost:5100`, Demo WASM on `https://localhost:7106`,
  Demo Server on `https://localhost:7107`, InteractiveAuto on
  `https://localhost:7108`). Set `TM_E2E_SELF_HOST=false` to run against
  externally managed hosts instead.
  Kill stale listeners on those ports before a clean run — a stale host whose
  `bin/obj` was rebuilt serves broken static assets and every test times out on
  its first locator.
- **A WASM host on any other port works out of the box.** The Development demo
  API allows any http(s) origin on a loopback host (`localhost`, `127.0.0.1`,
  `[::1]`) regardless of port — the CORS list (`DemoCorsPolicy`,
  `Cors:AllowedOrigins`) is purely additive, it only extends the hard defaults
  and never replaces them, and is never needed for a lane. An API run as a
  non-Development environment answers ONLY the hard defaults plus configured
  origins, so such a deployment must set `Cors__AllowedOrigins__N` for every
  extra host port.
- **No trusted developer certificate is needed for any lane.** Browsers load
  every host with `IgnoreHTTPSErrors`. The Blazor Server and InteractiveAuto
  hosts additionally make SERVER-side `HttpClient` calls to the demo API (the
  shared-layout notification bell on `/feedback` fires during prerender, as do
  the data providers on their pages), so both hosts register a Development-only
  primary handler that accepts untrusted certificates on loopback API addresses
  only (Development) (`DemoApiHttpHandler`); without it an untrusted dev cert
  turns every such page into a prerender 500. Outside Development the default
  validation applies.
- **smtp4dev (the delivery lanes) is shared, started on demand and GUARDABLE.**
  The e-mail delivery specs (the Notifications digest test, the email-template
  E11_8 send flow) go through one harness, `Smtp4DevHelper` (repo root of the
  E2E project): it probes `http://localhost:5000`, and when the instance is
  down it TRIES to start one (docker everywhere, the local
  `C:\Work\smtp4dev-master\Rnwood.Smtp4dev` project on Windows) and waits up to
  120 s for the first run to build. The guard `EnsureOrAssertAsync` decides the
  outcome: **without** the env var a missing instance is
  `Assert.Inconclusive` (a developer machine without smtp4dev is not a product
  defect); **with `TM_E2E_REQUIRE_SMTP4DEV=1` it is `Assert.Fail`** — a
  release-evidence run must never silently skip the delivery proof, so set the
  variable for those runs (and start/verify smtp4dev first). The probe in
  `EmailTemplateE2ETestBase.Smtp4DevAvailableAsync` carries a 5 s
  `CancellationTokenSource` so a half-hung instance cannot eat the test
  timeout.
- Delete `tests/Tempo.Blazor.E2E/TestResults` between long runs to keep disk
  usage bounded.
- **Host resurrections are evidence, not noise (N209):** `PlaywrightTestBase`
  appends every demo-host resurrection to `TestResults/host-restarts.jsonl`
  (repo root) and counts them in `HostRestartLog.TotalHostRestarts`. Each
  record carries `test` — the name of the test whose run tripped the restart —
  so the JSONL answers "which test was in flight" without cross-referencing the
  TRX. When
  recording a release-evidence run, copy the JSONL into the run's artifacts
  dir and report the count in `eng/release-evidence/e2e-full-run.json` under
  `hostRestarts` — `eng/verify-release-evidence.sh` refuses any nonzero count
  and also refuses when `artifactsPath` does not exist where the gate runs,
  which is why release-run artifacts ship in the committed
  `eng/release-evidence/<run>/` tree rather than the gitignored `TestResults/`
  dir a fresh CI checkout cannot see.
- **Browser relaunches are evidence too (H4):** every resurrection of the shared
  Chromium — a dead browser relaunched by `EnsureBrowserAsync`, or the wedged-browser
  force relaunch — appends one line to `TestResults/browser-relaunches.jsonl`
  (with the reason and, when known, the in-flight test) and increments
  `HostRestartLog.TotalBrowserRelaunches`. `run-e2e-full.ps1` reports the run's
  delta in `summary.json`/`summary.md` as `BrowserRelaunches`, right next to
  `HostRestarts`: a run that had to resurrect the wedge-prone shared browser is
  visible without grepping the shard logs. A nonzero count is a lane-health
  signal (the relaunch itself is a deliberate recovery), not an automatic gate.
- **The evidence `total` (and `passed`/`failed`/`skipped`) counts distinct
  test names in the TRX** — data-row instances that share a test name count
  once — not the number of `testId` elements the file happens to carry
  (CF15a). `eng/verify-release-evidence.sh` documents the same convention in
  its header.
- **`hostRestarts: 0` is vacuous under `TM_E2E_SELF_HOST=false`:** with
  externally managed hosts a resurrection is recorded nowhere the suite can
  see — the counter only measures hosts the suite itself started. The claim
  then rests on the external host's own watch-log and on the absence of
  refused-connection errors in `full-run.log`.
- **`selfHost` declares which case applies (CF19d):** the evidence JSON carries
  `selfHost: true` when the suite started its own hosts (the JSONL counter is
  meaningful) and `selfHost: false` for externally managed hosts — where the
  verifier then requires `host-watch.log` inside `artifactsPath` instead of
  trusting a vacuous `hostRestarts: 0`. Missing or non-boolean values refuse.
