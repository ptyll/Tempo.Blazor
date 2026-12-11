# Waiver — publishing v2.18.0 without a second full E2E run over the released commit (DEC-TEMPO-RELEASE-GATE, second clause)

**Decision:** owner `ptyll`, 2026-12-11. `v2.18.0` is published WITHOUT a second owner-verified green full-suite E2E run over the released commit. Scope: ONLY the tag `v2.18.0`.

## What was measured, and on what

| | |
|---|---|
| Full run | `eng/release-evidence/e2e-full-run.json` recorded on `a894f56ea` (`a894f56ea8ae110f8ee587460e9a73906c610af5`), artifacts `eng/release-evidence/full-run-20261210`, committed as `5a879b18e`: 4622 total, 4307 passed, 5 failed in the parallel pass, 310 skipped, serial residual 5 / failed 0 (contention flakes, green serially), 0 host restarts. Wall clock 6h48m. Verified by `ptyll` on 2026-12-11. |

## What changed after the measured commit

- `5a879b18e` — the evidence record itself (JSON + `full-run-20261210/` summaries). Does not compile into packages.
- `ee25ca3ab` — regenerated two root JSON documentation bundles (`tempo-blazor-all.json`, `tempo-blazor-emailtemplates.json`) to record `Microsoft.Extensions.Validation` 10.0.16 on EmailTemplates. These bundles do not compile into packages.

No source, test, or package-project change landed after `a894f56ea`.

## What was NOT measured

No second full-suite run covers the released commit (HEAD after the evidence commit and the root JSON documentation-bundle regeneration). The owner decides that those two commits cannot change the E2E outcome.

## Scope

- ONLY the tag `v2.18.0`: both publish workflows skip the "Verify the release evidence" step iff `github.ref == 'refs/tags/v2.18.0'` AND this file exists.
- The evidence gate stays fully active for every other version, tag, branch and workflow_dispatch; the v2.11.0, v2.11.1, v2.12.0, v2.13.0 and v2.14.0 waivers are unchanged.
- Removing this file re-arms the gate for v2.18.0. The next release needs a fresh recorded full run.
