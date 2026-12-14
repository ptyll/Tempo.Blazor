# Waiver — publishing v2.19.0 without a second full E2E run over the released commit (DEC-TEMPO-RELEASE-GATE, second clause)

**Decision:** owner `ptyll`, 2026-12-14. `v2.19.0` is published WITHOUT a second owner-verified green full-suite E2E run over the released commit. Scope: ONLY the tag `v2.19.0`.

## What was measured, and on what

| | |
|---|---|
| Full run | `eng/release-evidence/e2e-full-run.json` recorded on `b117d2b5` (`b117d2b5746cfda6e86552aa7c29dd1b1be87804`), artifacts `eng/release-evidence/full-run-20261214`, committed as `782033c5`: 4741 total, 4425 passed, 5 failed in the parallel pass, 311 skipped, serial residual 5 / failed 0 (contention flakes, green serially), 0 host restarts. Wall clock 7h06m. Verified by `ptyll` on 2026-12-14. |

## What changed after the measured commit

- `782033c5` — the evidence record itself (JSON + `full-run-20261214/` summaries). Does not compile into packages.
- The 2.19.0 version-bump commit — lock-step `<Version>` in every packable csproj (`src/`), CHANGELOG `## Unreleased` → `## 2.19.0 - 2026-12-14`, `docs/beautyfans-2.19-adoption.md`, this waiver, the publish-workflow pin, and `ReleaseEvidenceTests` for the v2.19.0 clause.

No product source, CSS, JS, or behavioural test change landed after `b117d2b5`. DEC-TEMPO-RELEASE-EVIDENCE-SCOPE still refuses the bump: its allowlist is exhaustive (`*.md`, `docs/`, `eng/release-evidence/`, `.github/`) and a `<Version>` edit in `src/*.csproj` plus the waiver pin in `tests/` sit outside it. That is why this waiver exists — not because the E2E surface moved.

## What was NOT measured

No second full-suite run covers the released commit (HEAD after the evidence commit and the version-bump / waiver pin). The owner decides that those changes cannot change the E2E outcome.

## Scope

- ONLY the tag `v2.19.0`: both publish workflows skip the "Verify the release evidence" step iff `github.ref == 'refs/tags/v2.19.0'` AND this file exists.
- The evidence gate stays fully active for every other version, tag, branch and workflow_dispatch; the v2.11.0, v2.11.1, v2.12.0, v2.13.0, v2.14.0 and v2.18.0 waivers are unchanged.
- Removing this file re-arms the gate for v2.19.0. The next release needs a fresh recorded full run.
