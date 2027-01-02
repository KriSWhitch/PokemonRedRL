# S25: Copilot BMAD skills portability

**Status:** Committed
**ID:** S25
**Depth:** Standard
**Flow:** Full
**Initiative:** None
**Parent Epic:** Standalone
**Parent Branch:** `development`
**Branch:** `story/s25-copilot-bmad-skills`
**Created:** 2026-12-28

## Why

The repository's 17 BMAD procedures currently live in VS Code prompt files, while Copilot's other surfaces use skills. Retain the working prompts and create standalone project skills from their procedures, with explicit checks against drift and without losing VS Code commands or human approval gates.

## What

### Capabilities

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Make every existing workflow available as an independently usable project skill in Copilot app repository sessions. | All 17 names in the inventory have one `.github/skills/<name>/SKILL.md`, valid metadata and complete standalone procedures. Verify all 17 in this app session's project-skill catalog and actually load representative skills from this worktree. Future sessions must use a checkout containing these files; verify a fresh committed-branch session if available, otherwise report it unverified. |
| CAP-2 | Preserve existing VS Code prompt procedures and command names. | All 17 `.prompt.md` files retain their names, descriptions and full procedures; none is replaced by a wrapper or stripped of its content. Record the observed Local discovery and labeled collision without representing untested execution or other clients as verified. VS Code execution is not an S25 acceptance prerequisite. |
| CAP-3 | Make the seven existing personas discoverable as portable custom agents. | Seven `.github/agents/*.agent.md` files retain the corresponding persona's name, description, role, and operating constraints; references resolve and no duplicate old persona file remains. |
| CAP-4 | Keep project guidance consistent with both maintained procedure formats and actual platform support. | Instructions, BMAD config, workflow/migration documentation, affected references, registry, and regenerated codebase map accurately describe prompts, standalone skills, agents and the agreed synchronization process; all changed local links resolve. |
| CAP-5 | Preserve BMAD delivery and safety contracts across both representations. | Compare all 17 full procedure bodies, including allocation, parent-branch rules and separate approval gates, and verify that the repeatable check detects drift. Record representative non-destructive skill execution and its limitations; text parity and restricted-tool tests do not prove all Git-gate behavior under normal permissions. |
| CAP-6 | State portability as observed, not assumed. | A dated support matrix cites current official documentation for Copilot CLI, Copilot app, Copilot cloud agent and VS Code; it separates documented support, actual smoke results, and unavailable or unsupported operations. |

### Inventory

`start-flow`, `bmad-help`, `bmad-decompose`, `bmad-brainstorm`, `bmad-plan`, `bmad-correct-course`, `bmad-test-design`, `bmad-ux`, `bmad-architecture`, `bmad-build`, `bmad-review`, `bmad-code-review`, `bmad-archive`, `bmad-commit`, `bmad-merge`, `bmad-retrospective`, `cartograph`.

Personas: Amelia, John, Mary, Pat, Quinn, Sally and Winston. Their existing filename stems are retained when adding `.agent.md`, unless the approved architecture identifies a documented compatibility reason otherwise.

### Constraints

- Retain the existing prompt files and their complete procedures; do not replace them with thin wrappers or remove their content. Skills are independently usable project skills derived from those procedures, not prompts renamed or links telling Copilot to read prompts.
- Maintain both representations consistently. Use a documented repeatable comparison and a maintenance rule for reviewing paired updates; differences in client-specific invocation must not change shared behavior or approval gates.
- Existing user-facing workflow names, role intent, protected data, branch hierarchy, ID allocation and explicit human gates must survive migration; do not broaden permissions through skill metadata.
- Skills and agents use common documented metadata and relative references. Do not promise identical slash-command behavior or automatic invocation across harnesses.
- S25 is standalone, based on `development`; S21 and S22 remain unchanged. S23/S24 remain reserved as E3 follow-ons.
- The user delegated S25 planning and local lifecycle decisions; push remains separately unauthorized. Follow each BMAD gate and do not claim unverified results.

### Non-goals

- S10 research/data, emulator, ROM/save/state or unrelated I1 implementation changes.
- Installing external BMAD runtimes, tools, services or dependencies solely to make a portability claim.
- Reopening or renumbering historical work or changing the approved BMAD lifecycle.

### Success Signal

All 17 workflows and seven personas pass the traceability and reference checks, and representative supported-client discovery and non-destructive workflow checks produce recorded evidence without crossing approval gates.

## How

### Architecture notes

Accepted boundary: [ADR-0008](../../adr/ADR-0008-copilot-bmad-skills.md) retains complete VS Code prompt procedures and gives project skills independently usable corresponding procedures. A deterministic generation and comparison check connects each pair; custom agents own persona behavior; `_bmad/config.toml` and the registry remain project-specific authority. Clients discover and invoke artifacts according to their documented capabilities. The user delegated the plan and architecture approval decisions for S25.

Collision clarification, approved under the user's delegated authority: retain the existing command and skill names, but prefix generated skill descriptions with `Skill: ` so a client showing descriptions can distinguish the entries. Preserve prompt descriptions and both full bodies. This relies on selecting the labeled suggestion, not on an unverified claim about automatic resolution of a typed name; verify the actual Local UI and document limitations.

### User-directed course correction (2026-12-28)

The user no longer wants VS Code runtime testing and instead wants skills available for use in this Copilot app and future repository tasks. CAP-1 now requires actual app catalog and representative skill loading; CAP-2 retains the full prompts and names but no longer requires Local execution. CAP-5 keeps complete gate-text parity and bounded smoke evidence rather than claiming that restricted tests prove every Git path. This replaces the earlier Local-invocation gate, not the underlying prompt-preservation or approval-safety requirements. The accepted architecture and standalone ownership remain unchanged. A future session must start from a checkout containing the skill files; separate fresh-session verification is attempted after a local commit when feasible and reported separately. The revised plan was reapproved under the user's delegated authority before review.

Current official documentation, accessed 2026-12-28:

- [GitHub: adding agent skills](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/customize-cloud-agent/add-skills) documents project `.github/skills`, required `SKILL.md` frontmatter, and support for cloud agent, code review, CLI, app and VS Code agent mode.
- [GitHub: custom agent configuration](https://docs.github.com/en/copilot/reference/custom-agents-configuration) documents common agent properties and environment-specific differences.
- [VS Code: prompt files](https://code.visualstudio.com/docs/agent-customization/prompt-files) limits prompt files to the Local harness and says that harness is deprecated for removal by February 2027; retained prompt commands are therefore a Local-harness path, not a universal Copilot entry point.
- [VS Code: agent skills](https://code.visualstudio.com/docs/agent-customization/agent-skills) and [custom agents](https://code.visualstudio.com/docs/agent-customization/custom-agents) document skills and `.agent.md` files while noting harness-dependent behavior.

These are documentation findings, not runtime verification. Recheck current versions and availability during implementation; a missing client or disabled capability must be reported rather than silently counted as a pass.

### Steps

- [x] 1. **Baseline and contracts.** Inventory the 17 prompts and seven personas, their frontmatter, linked files, routing, side effects, and approval gates. Capture a one-to-one traceability matrix and preserve the original prompts for comparison. Verify the starting counts and current official client documentation.
- [x] 2. **Architecture gate.** Record the accepted synchronization, retained-prompt and collision decisions in ADR-0008.
- [x] 3. **Create skills without replacing prompts.** Create 17 standalone skills and the approved parity check; retain complete prompt procedures.
- [x] 4. **Normalize personas and references.** Rename the seven persona files to `.agent.md`, update active references and verify their bodies against the baseline.
- [x] 5. **Refresh guidance and map.** Update project guidance, configuration and the codebase map; preserve unrelated generated assets and research data.
- [x] 6. **Verify and review.** Run the checks below and required `/bmad-review` against the revised approved plan; fix review findings before archive.

### Dependencies

- No new packages, external service, data-store, emulator protocol or runtime changes are planned.
- Client smoke checks need installed, enabled and authorized target clients. Record exact versions, harness, commands and operator prerequisites; unavailable clients are unverified, not passed.
- Repository file layout and BMAD configuration references change. ADR allocation is deferred to the separately approved architecture phase.

## Risks and verification design

| Requirement | Risk and priority | Scenario and boundary | Evidence and oracle |
|---|---|---|---|
| CAP-1, CAP-5 | High: a skill drops a prompt gate or the two maintained procedures drift. | Compare all 17 original prompts with their retained versions and paired standalone skills, including exceptional and failure paths; deliberately introduce a mismatch into an isolated fixture. | A 17-row traceability matrix accounts for each gate, side effect and handoff in both representations; the repeatable check detects the fixture mismatch. Unresolved substantive differences block review. |
| CAP-1, CAP-2 | High: app cannot discover project skills, or preserving them changes existing prompt commands. | Inspect the app session's skill catalog and load representative project skills; compare all prompt filenames, descriptions and full procedures with the baseline. | All 17 project skills appear in the app catalog and representative skills load from this worktree; all prompts remain intact. Record the observed Local collision separately and do not imply untested VS Code execution passed. |
| CAP-3 | Medium: renamed personas become undiscoverable or duplicate. | Validate all seven files and references; inspect discovery in available fresh client sessions. | Each persona appears once per checked supported surface and retains role-specific instructions. |
| CAP-4 | Medium: stale paths or inconsistent guidance cause routing failure. | Parse metadata and scan changed local Markdown links and references; compare file inventory with the regenerated map and inspect the paired-update instructions. | 17 standalone skills, 17 full-procedure prompts and seven agents are present, referenced files exist, and old persona paths do not remain in active guidance. Historical records are preserved rather than rewritten indiscriminately. |
| CAP-5 | High: a skill loses a destructive-action or publication boundary. | Compare each complete procedure and its approval/failure clauses; exercise representative read-only skills in a restricted fixture. | All procedure pairs match and drift tests fail closed; record actual fixture outcomes and explicitly distinguish untested normal-permission Git behavior. |
| CAP-6 | Medium: docs support or reading a prompt is mistaken for skill execution. | Record official source/date and client/harness/version separately from runtime smoke results; invoke representative skills as skills where supported. | Matrix marks each prompt and skill discovery/invocation result as observed, unavailable, unsupported or failed, with reproduction and operator prerequisites. No untested surface is reported as verified. |

The CLI listing below verifies discovery only; separate invocation evidence is recorded below. Where target clients or safe execution are unavailable, record the missing evidence rather than treating the work as acceptance-ready.

### Implementation and runtime evidence (2026-12-28)

- All 17 prompt/skill bodies match under `tools/bmad/Sync-Skills.ps1`. Its isolated fixture confirms detection of an altered skill, a missing skill, an unregistered BMAD skill and a missing prompt; the fixture is removed afterward.
- All seven renamed persona bodies match their originals. The 17 skills pass `gh skill publish .github --dry-run`, which reports only optional license and tag-protection warnings; `gh skill list --dir .github/skills` lists all 17. This is format and explicit-directory discovery evidence, not Copilot runtime invocation. In contrast, `gh skill list --agent github-copilot --scope project` returned an empty list in this worktree; the reason is not established.
- `dotnet build src/PokemonRedRL.sln` succeeded after dependency restore with existing MessagePack, package and nullable warnings. `git diff --check` passes. Four missing links in older S10 provenance notes were also present in the base revision.
- The desktop-bundled Copilot CLI 1.0.126-4 `skill list --json` discovers all 17 as enabled project skills from this worktree, without invoking a model. The PATH shim still reports no standalone CLI. `gh skill list --agent github-copilot --scope project` returned an empty list; its behavior differs from the actual CLI and its cause is not established.
- This Copilot app session's supplied project-skill catalog contains all 17 S25 names. Its `bmad-correct-course` skill was loaded from this worktree and used to revise and reapprove this plan. This establishes discovery and representative application in this session, not automatic invocation in every future task or discovery in a separate fresh session.
- The coordinator reports that a separate fresh Copilot app session checked out commit `dcff89690c318d7b4292fcd42434b064d2552034`, discovered all 17 skills as project skills, loaded `bmad-help` from that checkout's `.github/skills/bmad-help` and performed its read-only portion. The other skills were not invoked in that session; this evidence applies to the recorded commit, not automatically to every future checkout.
- Three authenticated, noninteractive CLI smoke requests loaded exact copies of `bmad-help`, `start-flow` and `bmad-commit` as project skills in a synthetic session-owned fixture. JSON events record each `skill` tool invocation. The start-flow run read synthetic records, reported Git unavailable and stopped; the commit run read records with no review or archive and reported those prerequisites unmet. Both attempted shell calls were rejected because the tool was unavailable. The start-flow fixture files compared identical before and after. The tests used a separate CLI home, `COPILOT_ALLOW_PROCESS_SPAWN=0`, disabled built-in MCPs, and exposed only `skill` and, where needed, `view`, with shell and write denied. Evidence streams are retained in the session's `s25-acceptance-fixture` files. These restrictions are not an OS sandbox, and the synthetic instructions also prohibit mutation; the observations do not prove Git-gate behavior under normal tool permissions.
- VS Code 1.144.1 bundles GitHub Copilot 0.72.0 even though the extension-list command omits built-in extensions. An isolated extension installation attempt confirmed it was already built in; the user's existing VS Code window belongs to a different checkout and was not changed.
- A Cartograph survey inspected nine top-level directories, the eight solution manifests and 336 existing indexed/new files. The map now names all 86 first-party source files checked and its 165 relative link targets exist. The survey does not establish a complete file-by-file description of bundled third-party assets.
- A supplemental Cartograph inventory subsequently recorded 129 previously unlisted existing tracked or in-scope untracked filenames by directory and shared purpose, including bundled third-party files. Ignored build/data artifacts and submodule contents remain outside that inventory.
- VS Code 1.144.1, Local harness: after the user opened and trusted this S25 worktree, Agent Customizations reported 17 workspace prompts, 17 workspace skills and seven workspace agents. Individual paths for both `start-flow` representations were confirmed. Entering `/start-flow` without submitting it showed two same-name suggestions with the same description and no visible type label. No model request or tool action was submitted; this observation does not establish which entry would run or verify the other slash commands.
- After generation with the `Skill: ` description prefix, the Local `/start-flow` suggestion list displayed one original prompt description and one `Skill:` description. All 17 workspace prompt paths and 17 skill paths were observed in the customizations editor, including filtered checks for the entries outside the initially visible list. The bundled Copilot CLI rediscovered all 17 labeled project skills as enabled. The synchronization regression first failed on the missing labels and then passed after the change; the solution build succeeded with pre-existing package warnings.
- Clicking the labeled skill suggestion closed the menu, but the observed draft did not establish which procedure would execute; no message was sent. The editor accessibility proxy did not expose the draft text for a reliable subsequent selection. Slash discovery for the other names and actual selection semantics remain unverified.
- The [VS Code sandbox documentation](https://code.visualstudio.com/docs/agents/run/agent-sandboxing#_local-harness-sessions-and-custom-terminal-tools) states that Local-harness terminal sandboxing supports macOS and Linux only. The current Windows Local session showed `Allow all`, and the enabled tools included file editing, execution and extensions; no effective isolation for this session was established. A fixture directory alone would not confine these tools. No model request was submitted.
- **Unverified:** actual VS Code invocation of either `/start-flow` suggestion and other slash commands, normal-permission guarded Git invocations, invocation of the other 16 skills in the fresh app session, and a cloud task. These are not claimed as passed; the user-directed course correction makes VS Code execution outside S25 acceptance.

### Earlier acceptance review: superseded

The following findings describe the previous, broader verification contract. The user-directed course correction above removes VS Code execution as an acceptance prerequisite; it does not convert an unperformed test into a pass. A new review against the revised contract follows implementation verification.

| Severity | Requirement | Finding and remaining action |
|---|---|---|
| High | CAP-2 | The Local `/start-flow` menu now visibly distinguishes the skill description, but actual selection and execution are unverified. Verify the slash command inventory and guarded invocations in a disposable fixture; unselected typed-name resolution and clients without descriptions remain unspecified. |
| High | CAP-5 | Read-only CLI skill runs stopped with unavailable Git or missing review/archive; neither demonstrates the required planning, build, architecture and Git-gate failure or denied-approval paths under effective permissions. Execute remaining scenarios without crossing gates. |
| Medium | CAP-3, CAP-6 | All seven named personas appear in VS Code's workspace customizations; all 17 skills appear in its workspace count and the bundled CLI's enabled project list. Three skills were invoked in the constrained CLI fixture; other clients' invocation remains unverified. Record real results separately for each available client. |
| Medium | CAP-4 | The map survey covers all S25 assets, the solution projects, 86 first-party source filenames and all 165 relative link targets, but a full file-by-file description of bundled third-party assets has not been established. Finish the remaining Cartograph cross-check before a passing review. |

Independent checks: the other 13 prompts match the baseline; the four changed prompts retain their procedures and contain only routing, persona-reference or metadata-escaping updates. All seven renamed persona bodies match the baseline, and active workflow guidance contains no old persona filenames. The synchronization check passes on all 17 pairs and its isolated regression fixture detects altered, missing and unregistered items. These checks do not substitute for the missing client and gate evidence.

### Revised acceptance review, first pass: blocked

| Severity | Requirement | Finding and action |
|---|---|---|
| High | CAP-4 | `.github/copilot-instructions.md` still calls the configured Project Spec the status source, contradicting the WORK_ITEMS authority in the same guidance. `docs/BMAD-WORKFLOW.md` also describes natural-language entry as invoking a prompt even for skills-capable clients. Correct both routing statements, then rerun review. |

### Revised acceptance review, final pass: pass with notes

The first-pass guidance inconsistencies were corrected and checked. All 17 project skills appear in this app session's catalog; `bmad-correct-course` and `bmad-review` loaded from this worktree and were applied to S25. The 17 full prompt/skill pairs pass synchronization and negative fixture cases, all seven persona files match their baseline bodies, and the 17 retained prompts were compared with the baseline. The solution build passed with existing package warnings. The map's 165 relative links resolve; its existing tracked/in-scope untracked filenames were checked by name. Four missing S10 provenance links in other records also occur in the baseline.

**Notes:** At review time a separate fresh app session had not yet been verified; the subsequent coordinator-reported result for commit `dcff89690c318d7b4292fcd42434b064d2552034` is recorded above. VS Code execution, cloud execution and normal-permission Git-gate scenarios were not tested and are not represented as passed. An app session's existing catalog can predate later edits; new sessions need a checkout containing the committed skill files. These remaining notes are deferred under the user's delegated authority, not converted into passing tests.

No emulator, persistence, network protocol or tensor lifecycle changed. The synchronization fixture cleans up its own temporary directory; generated skills remain repository files and require no runtime generator.

### Procedure traceability

The synchronization check verifies each full prompt body equals the corresponding skill body, including every input, output, failure path and gate. The matching skill heading is the start of each procedure. This proves text parity, not client discovery or execution.

| Retained prompt | Standalone skill |
|---|---|
| [start-flow](../../../../.github/prompts/start-flow.prompt.md) | [start-flow](../../../../.github/skills/start-flow/SKILL.md) |
| [bmad-help](../../../../.github/prompts/bmad-help.prompt.md) | [bmad-help](../../../../.github/skills/bmad-help/SKILL.md) |
| [bmad-decompose](../../../../.github/prompts/bmad-decompose.prompt.md) | [bmad-decompose](../../../../.github/skills/bmad-decompose/SKILL.md) |
| [bmad-brainstorm](../../../../.github/prompts/bmad-brainstorm.prompt.md) | [bmad-brainstorm](../../../../.github/skills/bmad-brainstorm/SKILL.md) |
| [bmad-plan](../../../../.github/prompts/bmad-plan.prompt.md) | [bmad-plan](../../../../.github/skills/bmad-plan/SKILL.md) |
| [bmad-correct-course](../../../../.github/prompts/bmad-correct-course.prompt.md) | [bmad-correct-course](../../../../.github/skills/bmad-correct-course/SKILL.md) |
| [bmad-test-design](../../../../.github/prompts/bmad-test-design.prompt.md) | [bmad-test-design](../../../../.github/skills/bmad-test-design/SKILL.md) |
| [bmad-ux](../../../../.github/prompts/bmad-ux.prompt.md) | [bmad-ux](../../../../.github/skills/bmad-ux/SKILL.md) |
| [bmad-architecture](../../../../.github/prompts/bmad-architecture.prompt.md) | [bmad-architecture](../../../../.github/skills/bmad-architecture/SKILL.md) |
| [bmad-build](../../../../.github/prompts/bmad-build.prompt.md) | [bmad-build](../../../../.github/skills/bmad-build/SKILL.md) |
| [bmad-review](../../../../.github/prompts/bmad-review.prompt.md) | [bmad-review](../../../../.github/skills/bmad-review/SKILL.md) |
| [bmad-code-review](../../../../.github/prompts/bmad-code-review.prompt.md) | [bmad-code-review](../../../../.github/skills/bmad-code-review/SKILL.md) |
| [bmad-archive](../../../../.github/prompts/bmad-archive.prompt.md) | [bmad-archive](../../../../.github/skills/bmad-archive/SKILL.md) |
| [bmad-commit](../../../../.github/prompts/bmad-commit.prompt.md) | [bmad-commit](../../../../.github/skills/bmad-commit/SKILL.md) |
| [bmad-merge](../../../../.github/prompts/bmad-merge.prompt.md) | [bmad-merge](../../../../.github/skills/bmad-merge/SKILL.md) |
| [bmad-retrospective](../../../../.github/prompts/bmad-retrospective.prompt.md) | [bmad-retrospective](../../../../.github/skills/bmad-retrospective/SKILL.md) |
| [cartograph](../../../../.github/prompts/cartograph.prompt.md) | [cartograph](../../../../.github/skills/cartograph/SKILL.md) |

## Verification checklist

- [x] Every revised CAP-1 through CAP-6 signal has evidence; fresh-session and other-client limitations are recorded.
- [x] Validate frontmatter, exact inventory, duplicate names, local references, retained prompt procedures and paired prompt/skill contract coverage.
- [x] Run the documented solution build; report pre-existing warnings separately.
- [x] Complete representative app and restricted CLI skill checks without destructive actions.
- [x] Refresh and cross-check the codebase map after structural changes: 165 relative links resolve and every existing tracked/in-scope untracked filename appears by name; ignored assets and submodule contents are excluded.
- [x] Required acceptance review was performed after implementation; archive, commit, push and merge retain their applicable authorization gates.
