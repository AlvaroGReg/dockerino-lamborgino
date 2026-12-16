# Guidance for documentation and development

## Documentation

- Write and maintain project documentation in English. Preserve commands, paths, identifiers, and quoted output verbatim unless a change is explicitly requested.
- Before changing product behavior or scope, consult [`README.md`](README.md) for the overview, [`decisions.md`](decisions.md) for decisions and rationale, and [`plan.md`](plan.md) for phase status, acceptance criteria, and open questions.
- Keep these documents complementary: use the README for the concise product overview, `decisions.md` for decision context and trade-offs, and `plan.md` for implementation sequencing. Link to existing detail rather than copying it into multiple files.
- Treat the product definition as evolving. Preserve the distinction between confirmed decisions, proposals, unresolved questions, implementation status, and historical evidence. Do not turn an assumption into a decision or claim a test, approval, or event occurred without supporting evidence.
- When documenting implementation status, check the relevant code and tests. Planned behavior is not implemented behavior.
- Keep documents that describe the same topic consistent, and update their cross-references when files or responsibilities change.
- Treat [`plan.md`](plan.md) as the source for the active release phase. Keep completed prior-release verification as historical evidence, separate from current release checks.

## Keep documentation in sync with tasks

- At the start of each task, identify the documentation affected by the requested change. Check the README, relevant specification, `plan.md`, test instructions, and code-level README or agent guidance as applicable.
- Update documentation in the same task as the implementation, tests, or configuration change—not as a later cleanup. If behavior, requirements, dependencies, version metadata, build/run commands, test coverage, release scope, or verification status changes, update every document that describes it.
- Keep each document within its source-of-truth role: specs define required behavior; `plan.md` records the active phase, implementation status, evidence, and remaining work; README files explain user-facing operation; `decisions.md` records rationale; test READMEs describe executable checks and their actual coverage.
- Record verification only after running the stated check. Include the tested revision, environment, command or scenario, result, and evidence location when available. Otherwise label it planned, unrun, or user-reported; do not imply it passed.
- Before finishing, compare related documentation for contradictions, stale version or phase references, outdated commands and test counts, incorrect implementation claims, and broken file or section links. Preserve historical evidence but label it historical, and do not leave old open items presented as active without confirming they still apply.
- If the task cannot update a relevant document, state which document remains out of sync and why in the handoff.

## Development references

- [`README.md`](README.md) describes the application and its build/run instructions.
- [`src/DockerinoLamborgino.Core/README.md`](src/DockerinoLamborgino.Core/README.md) documents the session registry's current behavior and constraints.

Follow the surrounding code and test conventions when implementing changes. Update the relevant development documentation when behavior or verified status changes; do not duplicate the full product specification in code-level READMEs.
