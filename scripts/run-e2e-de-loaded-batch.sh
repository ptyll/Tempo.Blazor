#!/usr/bin/env bash
#
# Loaded DocumentEditor E2E batch (Linux). Same contract as run-e2e-de-loaded-batch.ps1.
#
# Runs the 12 stable DocumentEditor E2E classes N rounds under artificial CPU load (busy-loop processes pinned
# with taskset, the dotnet test pinned to the same cores) and reports how many rounds in a row were green.
# See docs/e2e-test-lanes.md ("Loaded DocumentEditor batch").
#
# Usage:
#   scripts/run-e2e-de-loaded-batch.sh [-r ROUNDS] [-b BUSY] [-c CORES] [-t TARGET] [-B] [-k] [-m MINUTES] [-f FILTER]
#     -r ROUNDS  number of rounds (default 10)
#     -b BUSY    busy-loop processes (default 20)
#     -c CORES   taskset core list for the loop AND the test (default 8-23, or 0-(n-1) on a machine with < 24 cores)
#     -t TARGET  consecutive green rounds that count as acceptance (default 10)
#     -B         build the E2E project first (default: --no-build, the tree must be built already)
#     -k         keep going after a red round (default: stop at the first red round)
#     -m MINUTES wall-clock budget: no new round starts once this many minutes have passed (default: unlimited)
#     -f FILTER  replace the 12-class filter (vstest syntax)
#
# Output: artifacts/e2e-loaded/<timestamp>/round-<n>.trx + round-<n>.log + summary.json + summary.txt
# Exit code: 0 when the consecutive green streak reached TARGET, 1 otherwise.
set -uo pipefail

ROUNDS=10; BUSY=20; TARGET=10; BUILD=0; KEEP=0; FILTER=""; MAXMIN=0
CORES_AVAILABLE="$(nproc)"
if [ "$CORES_AVAILABLE" -ge 24 ]; then CORES="8-23"; else CORES="0-$((CORES_AVAILABLE - 1))"; fi

while getopts "r:b:c:t:f:m:Bk" opt; do
  case "$opt" in
    r) ROUNDS="$OPTARG" ;; b) BUSY="$OPTARG" ;; c) CORES="$OPTARG" ;; t) TARGET="$OPTARG" ;;
    f) FILTER="$OPTARG" ;; m) MAXMIN="$OPTARG" ;; B) BUILD=1 ;; k) KEEP=1 ;;
    *) sed -n '2,21p' "$0"; exit 2 ;;
  esac
done

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$REPO_ROOT/tests/Tempo.Blazor.E2E/Tempo.Blazor.E2E.csproj"

DE_CLASSES=(
  DocumentEditorRibbonE2ETests DocumentEditorRedesignPhase2E2ETests DocumentEditorPhase5ReviewE2ETests
  DocumentEditorCanvasContentControlsE2ETests DocumentEditorCanvasCommandRegistryE2ETests DocumentEditorModalityE2ETests
  DocumentEditorTokenMenuE2ETests DocumentEditorCanvasTableE2ETests DocumentEditorOverlayBoxesE2ETests
  DocumentEditorRedesignPhase6E2ETests DocumentEditorRedesignPhase7E2ETests DocumentEditorRedesignPhase9E2ETests
)
if [ -z "$FILTER" ]; then
  for c in "${DE_CLASSES[@]}"; do FILTER="${FILTER:+$FILTER|}ClassName~$c"; done
fi

# The demo hosts inherit the process culture; several specs assert English text (docs/e2e-test-lanes.md, "Environment").
# (.NET builds the culture from the variable itself; the glibc locale need not be generated, but bash then prints a setlocale warning per process,
# so LC_ALL is exported only when the locale exists.)
{
  export LANG=en_US.UTF-8
  if locale -a 2>/dev/null | grep -qix 'en_US.utf-\?8'; then export LC_ALL=en_US.UTF-8; else unset LC_ALL LC_MESSAGES LC_CTYPE; fi
} 2>/dev/null
# Playwright 1.51 does not know newer Ubuntu releases; the override is a no-op where the host is supported.
if [ -z "${PLAYWRIGHT_HOST_PLATFORM_OVERRIDE:-}" ] && [ -r /etc/os-release ]; then
  . /etc/os-release
  case "${ID:-}-${VERSION_ID:-}" in ubuntu-2[5-9].*|ubuntu-[3-9][0-9].*) export PLAYWRIGHT_HOST_PLATFORM_OVERRIDE=ubuntu24.04-x64 ;; esac
fi

command -v taskset >/dev/null || { echo "taskset is required" >&2; exit 2; }
RUN_ID="$(date +%Y%m%d-%H%M%S)"
OUT="$REPO_ROOT/artifacts/e2e-loaded/$RUN_ID"
mkdir -p "$OUT"
SUMMARY="$OUT/summary.txt"
say() { echo "[e2e-loaded] $*" | tee -a "$SUMMARY"; }

BUSY_PIDS=()
start_load() {
  for _ in $(seq 1 "$BUSY"); do
    taskset -c "$CORES" bash -c 'while :; do :; done' &
    BUSY_PIDS+=("$!")
  done
}
stop_load() {
  for pid in "${BUSY_PIDS[@]:-}"; do [ -n "$pid" ] && kill "$pid" 2>/dev/null; done
  BUSY_PIDS=()
}
# PIDs listening on a TCP port: lsof, else ss, else fuser; one warning (not one per port) when none of them is installed.
PORT_TOOL=""
for tool in lsof ss fuser; do command -v "$tool" >/dev/null 2>&1 && { PORT_TOOL="$tool"; break; }; done
PORT_TOOL_WARNED=0
pids_on_port() {
  local port="$1"
  case "$PORT_TOOL" in
    lsof) lsof -ti "tcp:$port" -sTCP:LISTEN 2>/dev/null || true ;;
    ss) ss -H -ltnp "sport = :$port" 2>/dev/null | grep -o 'pid=[0-9]*' | cut -d= -f2 | sort -u || true ;;
    fuser) fuser -n tcp "$port" 2>/dev/null | tr -s ' ' '\n' | grep -E '^[0-9]+$' || true ;;
  esac
}
reap_hosts() {
  # A host left behind by a killed test process keeps its port; the next round would adopt it half-dead.
  [ "${TM_E2E_SELF_HOST:-}" = "false" ] && return 0
  if [ -z "$PORT_TOOL" ]; then
    if [ "$PORT_TOOL_WARNED" -eq 0 ]; then
      PORT_TOOL_WARNED=1
      say "warning: none of lsof, ss or fuser is installed - leftover demo hosts cannot be reaped between rounds"
    fi
    return 0
  fi
  local port pid
  for port in 5100 7106 5010 7107 7108; do
    for pid in $(pids_on_port "$port"); do
      say "reaping leftover listener on $port (pid $pid)"; kill "$pid" 2>/dev/null; sleep 1; kill -9 "$pid" 2>/dev/null || true
    done
  done
}
CHILD=""      # pid of the setsid launcher while a round is in flight
TEST_PGID=""  # the process group of that round, captured at launch
# The test run is started through setsid, so it leads its OWN process group (and session): dotnet test, the testhost, the demo hosts it
# spawns and every Playwright browser share that group. Killing the group is the only way to leave no orphaned browser behind; a plain
# `kill` of the dotnet pid ends the launcher and leaves the browsers running. It also means a terminal Ctrl+C no longer reaches the test
# by itself - the INT/TERM trap below forwards it to the group. A background job of this non-interactive shell is never a process group
# leader, so setsid execs in place instead of forking and the group id IS the pid of the job: it is recorded when the round starts and
# never looked up later (a lookup after the leader exited would find nothing, while its browsers still run).
kill_test_group() {
  [ -n "$TEST_PGID" ] || return 0
  kill "-$1" -- "-$TEST_PGID" 2>/dev/null
}
cleanup() {
  trap - EXIT INT TERM
  # A signal ends the round in flight too (it runs in the background so the trap fires at once, not after the test run).
  if [ -n "$TEST_PGID" ]; then
    kill_test_group TERM
    for _ in 1 2 3 4 5; do kill -0 -- "-$TEST_PGID" 2>/dev/null || break; sleep 1; done
    kill_test_group KILL
  fi
  stop_load
  reap_hosts
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

if [ "$BUILD" -eq 1 ]; then
  say "building $PROJECT"
  dotnet build "$PROJECT" --nologo -v q || { say "build failed"; exit 2; }
fi

say "run $RUN_ID: $ROUNDS round(s), $BUSY busy loops + test pinned to cores $CORES, load average at start: $(cut -d' ' -f1-3 /proc/loadavg)"
say "filter: $FILTER"

STREAK=0; BEST=0; GREEN=0; RED=0; RESULTS=(); T0=$(date +%s)
for round in $(seq 1 "$ROUNDS"); do
  if [ "$MAXMIN" -gt 0 ] && [ $(( $(date +%s) - T0 )) -ge $(( MAXMIN * 60 )) ]; then say "wall-clock budget of $MAXMIN min used up - not starting round $round"; break; fi
  reap_hosts
  start_load
  sleep 2
  START=$(date +%s)
  setsid taskset -c "$CORES" dotnet test "$PROJECT" --no-build --filter "$FILTER" \
    --logger "trx;LogFileName=round-$round.trx" --results-directory "$OUT" \
    --logger "console;verbosity=normal" > "$OUT/round-$round.log" 2>&1 &
  CHILD=$!
  TEST_PGID=$CHILD
  wait "$CHILD"
  CODE=$?
  # A finished run can still leave browsers / demo hosts behind (a crashed testhost): sweep its group before the next round.
  kill_test_group KILL
  CHILD=""; TEST_PGID=""
  LOAD="$(cut -d' ' -f1 /proc/loadavg)"
  stop_load
  ELAPSED=$(( $(date +%s) - START ))
  # TRX counters are authoritative: exit 0 with 0 executed (a filter that matched nothing) is not green.
  COUNTERS="$(grep -o '<Counters [^>]*>' "$OUT/round-$round.trx" 2>/dev/null | head -1)"
  EXECUTED="$(sed -n 's/.*executed="\([0-9]*\)".*/\1/p' <<<"$COUNTERS")"
  PASSED="$(sed -n 's/.*passed="\([0-9]*\)".*/\1/p' <<<"$COUNTERS")"
  FAILED="$(sed -n 's/.*[^a-zA-Z]failed="\([0-9]*\)".*/\1/p' <<<"$COUNTERS")"
  EXECUTED=${EXECUTED:-0}; PASSED=${PASSED:-0}; FAILED=${FAILED:-0}
  if [ "$CODE" -eq 0 ] && [ "$FAILED" -eq 0 ] && [ "$PASSED" -gt 0 ]; then
    VERDICT=green; GREEN=$((GREEN + 1)); STREAK=$((STREAK + 1)); [ "$STREAK" -gt "$BEST" ] && BEST=$STREAK
  else
    VERDICT=red; RED=$((RED + 1)); STREAK=0
    grep -E "^\s*(Failed|Nezdařilo se) " "$OUT/round-$round.log" | sort -u | sed 's/^/    /' | tee -a "$SUMMARY"
  fi
  RESULTS+=("{\"round\":$round,\"verdict\":\"$VERDICT\",\"exit\":$CODE,\"executed\":$EXECUTED,\"passed\":$PASSED,\"failed\":$FAILED,\"seconds\":$ELAPSED,\"loadAtEnd\":\"$LOAD\"}")
  say "round $round/$ROUNDS: $VERDICT (exit $CODE, passed $PASSED / executed $EXECUTED, failed $FAILED, ${ELAPSED}s, load $LOAD) - streak $STREAK"
  if [ "$VERDICT" = red ] && [ "$KEEP" -eq 0 ]; then say "stopping at the first red round (use -k to keep going)"; break; fi
done

DONE=${#RESULTS[@]}
{
  echo "{\"runId\":\"$RUN_ID\",\"roundsPlanned\":$ROUNDS,\"roundsRun\":$DONE,\"green\":$GREEN,\"red\":$RED,"
  echo " \"consecutiveGreenAtEnd\":$STREAK,\"bestStreak\":$BEST,\"target\":$TARGET,\"accepted\":$([ "$STREAK" -ge "$TARGET" ] && echo true || echo false),"
  echo " \"cores\":\"$CORES\",\"busyLoops\":$BUSY,\"results\":[$(IFS=,; echo "${RESULTS[*]:-}")]}"
} > "$OUT/summary.json"
say "rounds run $DONE, green $GREEN, red $RED, consecutive green at end $STREAK (best streak $BEST, target $TARGET)"
say "artifacts: $OUT"
[ "$STREAK" -ge "$TARGET" ]
