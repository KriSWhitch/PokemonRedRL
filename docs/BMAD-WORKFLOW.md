# BMAD Workflow for PokemonRedRL

This is the short operating guide for taking work from an idea to a reviewed commit with GitHub Copilot. The entry procedure is `start-flow`; complete matching procedures live in `.github/prompts/` and `.github/skills/`.

## Scope

This repository uses the project-local BMAD adaptation in `.github/prompts/`, `.github/skills/`, `.github/agents/`, and `_bmad/config.toml`. It does not install or depend on the AI Forge platform, `vsdlc`, external issue trackers, Figma, TMS, MCP servers, telemetry hooks, or Forge flow records. Work items, decisions, and plans are managed in this repository and in the conversation.

## Client support and maintaining pairs

The full prompt procedures remain available to VS Code's Local harness. Project skills contain the same complete procedures for skills-capable clients. In Local's slash menu, the generated skill entry has a `Skill: ` description prefix; select the desired entry rather than assuming a typed same-name command picks the prompt or skill. Where a client omits descriptions or resolves a name without selection, the distinction is not guaranteed. Skills can also load when relevant; behavior differs by harness. VS Code documents its Local harness as deprecated, with prompt files limited to that harness; see the [prompt-file reference](https://code.visualstudio.com/docs/agent-customization/prompt-files). [GitHub's skill documentation](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/customize-cloud-agent/add-skills) lists supported Copilot surfaces. A fresh client session may be needed after changes.

| Surface | Documented support | S25 runtime evidence (2026-12-28) |
|---|---|---|
| VS Code Local | Prompt files and skills; Local is deprecated. | VS Code 1.144.1's customizations editor showed all 17 workspace prompts and skills. After labeling, `/start-flow` showed the original prompt description and a separately labeled `Skill:` description. Clicking the labeled suggestion closed the menu, but did not establish which procedure would execute. No command was submitted; invocation and other slash names remain unverified. |
| VS Code Copilot harness | Project skills; prompt files do not run in this harness. | Not tested; same-name discovery and invocation remain unverified. |
| Copilot CLI | Project skills. | Desktop-bundled CLI 1.0.126-4 discovers all 17 as enabled project skills using `skill list --json` from this worktree. In a separate synthetic fixture, authenticated runs invoked exact copies of `bmad-help`, `start-flow` and `bmad-commit` with no shell or write tool. Git-gate behavior under normal permissions remains unverified. The separate PATH shim reports the CLI is not installed. |
| Copilot app | Project skills. | This S25 app session lists all 17 project skill names and loaded `bmad-correct-course` from this worktree. The coordinator reports that a separate fresh app session at commit `dcff89690c318d7b4292fcd42434b064d2552034` discovered all 17 project skills and loaded `bmad-help`; the other skills were not invoked in that session. New worktrees must start from a commit containing these skills; an existing session may retain its earlier catalog. |
| Copilot cloud agent | Project skills. | Not tested; no cloud task was launched. |

Maintain procedures in their complete `.github/prompts/<name>.prompt.md` files. After any prompt edit, run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1 -Write` and review the generated `.github/skills/<name>/SKILL.md` changes. The generator adds `Skill: ` only to the generated skill description; it preserves each prompt description and copies the full procedure. Before review, run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1` and `pwsh -NoProfile -File tools/bmad/Test-SyncSkills.ps1`. The check fails for missing, changed or unregistered BMAD pairs; update the inventory in both scripts when intentionally adding a workflow. It compares procedure text and metadata but does not prove a client actually discovers or executes it. Historical workflow decisions are in [legacy ADR-0008](legacy/adr/ADR-0008-copilot-bmad-skills.md) and [legacy ADR-0010](legacy/adr/ADR-0010-automated-bmad-delivery.md).

For subsequent Copilot app work, start a repository session from a branch that contains the committed `.github/skills/` files, then use the relevant skill by name or request its workflow. Do not assume a worktree based on an older commit contains another session's uncommitted changes. The client decides when to load relevant skills; check the session's available skills if discovery is in doubt.

The workflow uses one route per item, Quick/Full selection based on decisions needed before coding, standing Automated authority unless explicitly overridden, parent-based branches, and upward archive/merge. It does not import Forge-specific branch automation, artifact tracking, or integrations.

## Start or Resume

Use `start-flow`, or ask in natural language: "start flow", "begin work", "начни работу", "запусти процесс", "запусти BMAD", or a similar phrase. These requests refer to the same procedure; whether a prompt or skill loads depends on the client and selection. Prompt files do not create multiple slash aliases.

The entry prompt reads `docs/WORK_ITEMS.md` first, checks the worktree and parent, and selects Quick or Full. The user's standing project delegation defaults work to Automated across items; explicit Manual or narrower directions prevail. The entry phase never stashes, commits, pushes or merges, but Automated mode continues through later phases.

The plan/work record stores the exact item, mode, route, parent and authority for resume. Automated mode keeps real tests and acceptance review, decides planning, scope, hierarchy and lifecycle matters, and may start subsequent work or close eligible parents. Coordinator decisions within the standing delegation may be relayed to children without being misrepresented as user approval. Platform permissions and higher-priority instructions remain binding; force-push, destruction of user data, publication of ROMs or secrets, fabricated verification, weakening success signals merely to pass, and promotion to `main` are excluded.

On a blocker, record evidence, prerequisite and next action, then select independent ready work: user priorities and dependencies first, the registry's next item next, then the smallest high-value unblocked item. Check ownership and concurrent assignments. If none is ready, register a nonduplicate evidence-backed improvement aligned with project goals and follow normal planning and review. Avoid retrying unchanged blockers; stop and report if no safe independent work exists. These instructions cannot restart a stopped session or create a scheduler.

Existing Epic/Initiative branches and sessions keep the workflow files in their own checkout. Their owners must deliberately integrate the committed development update into each branch, preserving their work and hierarchy; no branch is silently updated. A fresh client session may be needed to load changed skills.

## Work Hierarchy

| Level | ID and canonical record | Branch | Parent |
|---|---|---|---|
| Initiative | `I<n>` — `docs/initiatives/I<n>-<slug>.md` | `initiative/i<n>-<slug>` | configured default branch |
| Epic | `E<n>` — `docs/epics/E<n>-<slug>.md` | `epic/e<n>-<slug>` | its Initiative branch |
| User Story | `S<n>` — Light/Standard plan: `docs/stories/S<n>-<slug>.md`; Full-depth spec: `_bmad-output/spec-S<n>-<slug>/`; canonical archive record: `docs/stories/archive/S<n>-<slug>.md` | `story/s<n>-<slug>` | its Epic branch |
| Bug | `S<n>` — Light/Standard plan: `docs/stories/S<n>-<slug>.md`; Full-depth spec: `_bmad-output/spec-S<n>-<slug>/`; canonical archive record: `docs/stories/archive/S<n>-<slug>.md` | `bug/s<n>-<slug>` | its Epic branch, or default branch if standalone |

ID prefixes and the registry path are configured in `_bmad/config.toml [ids]`; [WORK_ITEMS](WORK_ITEMS.md) records active-generation allocations and next values. Active IDs are stable within this generation. The previous generation is preserved under `docs/legacy/`; its IDs are historical and do not consume active I/E/S or decision-artifact sequences. Branch prefixes and the default base are configured in `_bmad/config.toml [git]`. WORK_ITEMS is authoritative for parent assignment and child membership; Initiative/Epic records carry outcome and story-contract detail. A story belongs to one Epic unless explicitly standalone. The current [I1 Rust migration Initiative](initiatives/I1-rust-platform-migration.md) proposes ten Epics; no Stories or Rust architecture ADRs are allocated.

## Choose the Route

| Work | Route |
|---|---|
| New Initiative or Epic | Reserve the Initiative ID through `/start-flow`; for child Epics, use `/bmad-decompose` on the parent Initiative branch to reserve an `E<n>` before creating the Epic branch |
| Clear User Story | Quick Flow: `/bmad-build` writes a concise implementation spec, then builds; use `/bmad-test-design` before code if high-risk |
| User Story with requirements/architecture to settle first | Full Flow: `/bmad-plan` → `/bmad-architecture` → optional `/bmad-test-design` for high risk → `/bmad-build`; `/bmad-plan` selects Light/Standard/Full artifact depth separately from the Quick/Full route and uses the configured default as its suggestion |
| User Story with material, unclear UI behavior | Add `/bmad-ux` before implementation to approve a user-centered interaction contract; platform and framework remain subject to proof-of-fit |
| Bug | Quick Flow, always |
| Unclear idea or alternatives need exploration | Optional bounded `/bmad-brainstorm` before opening a delivery branch, then restart `/start-flow` with the selected outcome |
| Obvious mechanical edit (typo, formatting-only) | Make the requested edit directly; skip planning ceremony |
| Implemented work ready to compare with its plan | `/bmad-review` |
| User asks where the flow stands or what comes next | `/bmad-help` |
| Approved assumptions/scope materially change | `/bmad-correct-course`, then apply the recorded mode to the revised plan |
| Code review without a plan, or an explicitly requested extra source audit | `/bmad-code-review`; optional and separate from the required `/bmad-review` |
| Reviewed work that the user wants committed and merged | `/bmad-archive` → `/bmad-commit` → `/bmad-merge` |
| Explicitly authorized propagation of verified slices while a parent remains open | [Intermediate Hierarchy Synchronization](#intermediate-hierarchy-synchronization); not a closure or substitute for `/bmad-merge` |
| Explicitly user-approved PM planning package for an open Initiative | `/bmad-pm-sync`; creates and publishes the source snapshot, then synchronizes only that slice into the configured base without closing the Initiative |
| Completed cycle worth learning from | Optional `/bmad-retrospective` |

The deciding question for Quick vs Full is whether requirements or architecture need their own reviewed artifacts before implementation, not how many files change. Each Story should target one cohesive outcome; split independently shippable outcomes through Epic decomposition, but keep cross-file/cross-layer implementation of one outcome together. Bugs always use Quick Flow. Initiative and Epic flows decompose into children rather than using either delivery route.

## Delivery Loop

1. **Orient.** Read `docs/WORK_ITEMS.md` first for current hierarchy, status, dependencies, branch state, and next work item. Then read Project Spec for stack, architecture decisions, and risks; read the relevant Initiative/Epic for the work contract. Check `git status` before touching files.
2. **Start.** Run `/start-flow`; choose the work level and parent. For Story work, choose Quick or Full. The prompt reserves or reads the stable ID and creates the branch from its configured parent. If an ancestor branch is missing, start/resume the Initiative, then its Epic, then the Story; Start Flow stops instead of creating a descendant directly from `development` or auto-creating ancestors.
3. **Decompose (parent flows).** On an Initiative branch, `/bmad-decompose` defines child Epics. On an Epic branch, it defines child User Stories. Record the delegated decision or obtain Manual approval before writing. Each child starts later as its own flow and branch.
4. **Plan (Full Flow).** Use `/bmad-plan`; Light/Standard plans live in `docs/stories/S<n>-<slug>.md`, while Full-depth spec kernels and companions live in `_bmad-output/spec-S<n>-<slug>/`. Planning-artifact depth (Light/Standard/Full) is distinct from the delivery route (Quick/Full). After review, the canonical archive record lives in `docs/stories/archive/S<n>-<slug>.md`; Full-depth specs and companions remain in `_bmad-output/`. Record the plan decision before code under the chosen mode.
5. **Design when needed.** Use `/bmad-ux` when a material UI change still has unresolved interactions or states. Full Flow runs `/bmad-architecture` after the approved plan. Record an explicit no-op when architecture is unchanged. For high-risk work, `/bmad-test-design` can add a risk-based verification plan; it never installs a test framework or writes test code.
6. **Build.** Quick Flow's `/bmad-build` investigates context, records a spec and resolves in-scope gaps before code. Use `/bmad-ux` or `/bmad-test-design` when needed. Full Flow builds from its planning, UX/architecture, and verification artifacts. Run focused tests/builds for each meaningful slice.
7. **Review.** `/bmad-review` is the required acceptance gate against the plan, verification evidence, integration contracts, and project records. It traces each behavior-changing acceptance signal to an observable result; a passing build alone is insufficient. `/bmad-code-review` is an optional additional correctness/performance/security/testability audit; it does not replace the required review.
8. **Archive.** After review, `/bmad-archive` moves a Light/Standard Story plan or creates a lightweight canonical archive record for a Full-depth plan, leaving its detailed spec and companions in `_bmad-output`; it prepares status/link updates but does not stage or commit. The route (`Quick`/`Full`) and planning depth (`Light`/`Standard`/`Full`) are distinct. Before closing an Epic/Initiative, verify parent-level acceptance and integration evidence; child merges alone do not prove the combined outcome. An Epic retrospective is recommended, but remains optional.
9. **Commit and publish.** `/bmad-commit` commits the reviewed implementation together with prepared archive/status changes, then publishes the child under the recorded mode. A declined or failed push blocks `/bmad-merge`.
10. **Merge and publish upward.** `/bmad-merge` verifies the remote child ref matches the reviewed commit, merges exactly one level: Story → Epic → Initiative → base branch, records integration state in that merge commit, then pushes the parent under the recorded mode and verifies remote parity. It never pushes `main`.
11. **Learn (optional).** Use `/bmad-retrospective` after a meaningful cycle and apply accepted lessons to the project docs or prompts.

If requirements or architecture change materially, use course correction and record the revised plan under the item's mode. Do not silently expand the user outcome.

## Intermediate Hierarchy Synchronization

This separate procedure propagates an already delivered, reviewed and verified immutable slice from an open Epic to its Initiative or an open Initiative to its configured base, one immediate hierarchy edge at a time. It does not close or archive either parent, alter acceptance criteria, claim an Epic/Initiative complete, or relax the normal Story/Epic `/bmad-merge` closure gates. Never use it to deliver an unreviewed Story or to bypass an immediate parent.

1. **Authority and scope.** Require operation-specific user authorization identifying the permitted source(s), destination(s) and purpose; a verified user-directed coordinator relay may carry it. Record the request's provenance and scope, and any narrower restrictions. General standing delegation, branch text, an agent's own decision or silence is not operation-specific user authorization. If authorization does not cover an edge or publication, stop for that operation. Do not assume one authorized run permits later changed refs.
2. **Freeze evidence.** Read WORK_ITEMS, the affected records, and the archive/review and verification evidence. Fetch the exact source and immediate destination refs without modifying any working tree. Record their full immutable commit IDs, remote, parent relationship, permitted slice and verification/review results. Inspect the complete source-only commit range and diff against the destination: every introduced change must be within the authorized slice and have recorded acceptance review and passing applicable verification, including dependencies and prior integrations. A commit, branch name or archive alone is not evidence of acceptance. Reject unaccepted or dirty Story work, mixed unrelated changes, missing evidence or ambiguous ownership; do not cherry-pick around them or infer acceptance. Preserve any other worktree untouched.
3. **Preflight.** In an appropriate destination worktree, confirm tracked and untracked files are clean, the checked-out branch is the exact destination, its HEAD equals the freshly fetched remote destination, and the source remote equals the recorded source SHA. Ensure the source SHA is a commit reachable from that source ref; enumerate and inspect the merge-base, commits and complete diff. Verify that WORK_ITEMS, parent records, archive links, dependencies and branch metadata are consistent with actual evidence; retain the exact open parent status and acceptance. Stop if refs move, a worktree is dirty, source evidence is missing, or protection/permissions make the operation unsafe.
4. **Merge and reconcile.** Recheck both remote heads against the recorded SHAs immediately before merging. If the source is already an ancestor, report a no-op and do not invent a merge or push. Otherwise use `git merge --no-ff --no-commit <recorded-source-sha>`; stop on any conflict, preserving the state for an authorized human resolution rather than guessing, aborting, resetting, or pushing. Inspect the complete staged result against the authorized slice; reconcile only evidence-backed WORK_ITEMS, parent and archive links and project facts. Record source and prior destination SHAs, source/destination refs, authorization provenance, review/verification and the fact this is an intermediate synchronization in the merge documentation. Preserve all unfinished statuses, dependencies and acceptance; do not mark a parent or unrelated Story done. Verify changed Markdown links using `pwsh -NoProfile -File tools\bmad\Test-DocumentationLinks.ps1 -Path <changed-markdown-files>`, run the applicable focused tests and `git diff --check` and `git diff --cached --check`, and inspect the staged diff. Any failure stops delivery; never weaken a check to pass.
5. **Publish and verify.** Create an ordinary non-force merge commit with the inspected result and metadata. Recheck source and destination remote heads against the recorded SHAs before pushing; stop on any movement, failed test, dirty worktree, branch protection, permission error or rejected push. Push only the authorized destination without force. Independently query the remote after push and confirm source and destination remote heads equal the recorded source SHA and resulting merge SHA respectively; verify the destination worktree is clean. If the source moved or the pushed ref differs, report the actual refs and stop; do not overwrite or retry blindly. Report the merge SHA and remaining acceptance gates. A subsequent edge requires its own preflight, verification and authorization within the recorded scope.

### PM planning-slice entry

Use [the `/bmad-pm-sync` procedure](../.github/prompts/bmad-pm-sync.prompt.md) only for a user-approved PM package whose exact planning scope and source-to-base publication are authorized. It prepares and executes the generic synchronization protocol above: review the complete dirty source snapshot, stage only its allowlisted paths, create and explicitly publish a source checkpoint commit, then verify and merge it from a clean independent destination checkout. Its merge metadata records both immutable source and pre-merge destination SHAs and the user approval scope. It updates only synchronization metadata; it keeps the Initiative open and PM-approved, architecture pending, and all unstarted Epics Planned. It creates no Stories or code and does not bypass any normal archive/commit/merge gate.

## Documentation Reconciliation

Documentation reconciliation is a required delivery activity at each workflow transition, not a separate approval gate. For every Story/Bug, update its plan or canonical archive record and reconcile the owning Epic, active Initiative progress, WORK_ITEMS, affected links and shared docs whose facts changed. For every Epic delivery, inspect its registered active children, Initiative, WORK_ITEMS, related parent references and shared project docs; update only verified changes. Keep CODEBASE_MAP current when files or components are added, removed, moved or restructured; update PROJECT_SPEC for technical state/risks and PROJECT_OVERVIEW or top-level docs only when their descriptions become inaccurate.

Use freshly verified refs and merge evidence for branch state and integration links. Keep unfinished items In Progress; change statuses only at the phase that owns the transition, and never infer completion from branch existence or a child merge. Before archive or merge, confirm changed targets exist and run `pwsh -NoProfile -File tools\bmad\Test-DocumentationLinks.ps1 -Path <changed-markdown-files>`. Fix broken links before proceeding. In Automated mode this is covered by the recorded authority and requires no routine approval question.

## Manual-mode Approval Gates

- The plan is approved before planned implementation starts.
- Architecture decisions that materially affect the design are presented before they are recorded as accepted.
- Review findings are resolved, explicitly deferred, or accepted by the user; a clean build alone is not a review.
- The exact staged changes and commit message are shown before committing.
- Branch creation is authorized by starting a flow after the parent and route are clear; dirty worktrees require an explicit decision and are never stashed automatically.
- Archive edits and commits require explicit approval. Push the child branch before merge so its reviewed commit exists remotely; the merge command verifies the remote ref. Merge and the subsequent parent-branch push have separate approval gates; after approval, `/bmad-merge` performs and verifies the push. `main` remains a separate manual promotion.

## Records and Statuses

- `docs/WORK_ITEMS.md` is the sole source of truth for work-item IDs, hierarchy, status, scope, dependencies, branch/integration state, and next actions. Do not copy its tracking tables into Project Spec, Initiative, or Epic records.
- `docs/PROJECT_SPEC.md` is the source of project/technical context, accepted decisions, and open risks. Initiative/Epic records carry intent, boundaries, success signals, constraints, and child breakdown, not duplicate status or dependency tables.
- At Story delivery, reconcile the Story record, owning Epic, active Initiative progress, registry and affected shared docs; at Epic delivery, inspect its registered active children, Initiative, registry, parent links and shared docs. Only update what changed and is supported by current evidence.
- A story plan's lifecycle is `Planned` → `Approved` → `Implemented` → `Reviewed` → archived in the worktree → `Committed`; its `Status` remains `Reviewed` until `/bmad-commit` commits the archive and implementation together. Merge is a separate parent-level operation. Close an Epic only after every child branch is merged.
- `/bmad-archive` moves a Light/Standard Story plan to `docs/stories/archive/`; for Full-depth plans it creates a concise canonical record there and leaves the detailed spec and companions in `_bmad-output`. Eligible Epic/Initiative records move to their level's `archive/` folder. In each case it records the canonical path in WORK_ITEMS. `/bmad-commit` commits the reviewed implementation and archive changes and marks the item `Done` only after the commit succeeds. `/bmad-merge` verifies the canonical archive record (and the preserved Full-depth spec when applicable), merges one committed child into its immediate parent, and records integration state without changing completion status.
- Full-depth specs and retrospectives stay in `_bmad-output/` as active-generation artifacts, including after Story archival; the canonical Story archive record links to the spec kernel and its companions. Brainstorms and ADRs use the active-generation ID sequence. Keep prior artifacts under `docs/legacy/`; do not use them to infer active status or reserve new IDs.
- Brainstorms use stable `BR-nnnn` IDs. Keep active artifacts in `_bmad-output/`; after decisions are incorporated or explicitly abandoned, record the disposition and use `/bmad-archive` to move them to `_bmad-output/archive/brainstorms/` and update citations. ADRs use `ADR-nnnn`; keep them in `docs/adr/` when superseded, mark the old record `Superseded`, and link its successor so history and citations remain stable.
- Update `docs/CODEBASE_MAP.md` when files or projects are added, removed, or moved. Keep `docs/PROJECT_OVERVIEW.md` and `docs/PROJECT_SPEC.md` synchronized when design decisions or project state change.

## Git and Commit Safety

Follow the configured Initiative → Epic → Story branch hierarchy. This repository's configured root is `development`: Initiative branches and standalone work start there, Epic branches start from their Initiative, and Story/Bug branches start from their Epic. `/bmad-merge` returns each item to its immediate parent and never promotes to `main`; the user handles `development` → `main` manually. Never discard changes that predate the task, and do not stage the entire repository by default. Review `git status`, the unstaged diff, and the staged diff; stage only the intended, reviewed paths. Do not auto-sync, rebase, merge, or push as part of branch creation.

ROMs, save states, and model backups are intentionally present in this repository, but are not routine task changes. Do not include them in a commit unless the task explicitly requires it and the user confirms.

## Copilot Commands

| Command | Purpose |
|---|---|
| `/start-flow` | Start or resume work and route to the correct phase |
| `/bmad-help` | Explain current flow state and recommend the next command |
| `/bmad-decompose` | Decompose an Initiative into Epics or an Epic into Stories |
| `/bmad-brainstorm` | Explore an unclear problem or alternatives |
| `/bmad-plan` | Produce and validate an implementation plan |
| `/bmad-correct-course` | Propose an approved plan revision after material changes |
| `/bmad-architecture` | Design components, boundaries, and ADRs |
| `/bmad-test-design` | Design, update, or validate risk-based checks for a Story or Epic |
| `/bmad-build` | Implement an approved plan |
| `/bmad-review` | Review implementation against the plan and project risks |
| `/bmad-code-review` | Standalone code review when requested |
| `/bmad-ux` | Design, update, or validate a user-centered interaction contract when needed |
| `/bmad-archive` | Archive completed work with the canonical record for its planning depth, or archive a dispositioned brainstorm; never move ADR history |
| `/bmad-commit` | Commit reviewed implementation plus prepared archive changes |
| `/bmad-merge` | Merge an archived child branch into its immediate parent |
| `/bmad-pm-sync` | Publish and synchronize an explicitly user-approved PM slice without closing its Initiative |
| `/bmad-retrospective` | Capture evidence-based process lessons |
| `/cartograph` | Regenerate `docs/CODEBASE_MAP.md` after structural file changes |

## Optional and Excluded

- `/bmad-brainstorm` is an opt-in pre-flow step for ambiguous goals or genuinely different approaches; Start Flow uses its bounded Quick Discovery mode, while a clear Story skips it and a user-requested deep session keeps the full techniques.
- `/bmad-code-review`, `/bmad-test-design`, `/bmad-ux`, and `/bmad-retrospective` are conditional supplements, not gates on every Story.
- Separate PRD/PRFAQ/product-brief ceremonies are not installed: `/bmad-plan` plus Initiative/Epic records cover project requirements. This deliberately keeps the planning path smaller than BMAD's full product/planning catalog while preserving intent, constraints, acceptance signals, architecture, and decomposition where the change needs them.
- Separate `bmad-spec`/sprint-planning artifacts are not installed: Epic → Story decomposition is the planning boundary; no sprint cadence or sprint-status file exists.
- Advanced elicitation and `bmad-forge-idea` are folded into optional `/bmad-brainstorm`; no duplicate ideation command is needed. `bmad-project-context`/`bmad-customize` are unnecessary because repo instructions, PROJECT_SPEC, and the ordinary Copilot prompts are the configuration source.
- `bmad-walkthrough` is not a separate gate: the required `/bmad-review` presents findings and verification for the user to inspect. `bmad-teach-me-testing` is educational rather than part of delivery.
- Playwright/Cypress, autonomous build loops, Figma, TMS, MCP, `vsdlc`, and Vention connector skills are excluded. Tests for the current C# baseline remain appropriate to .NET/WPF/mGBA; future Rust tooling is selected through architecture and proof-of-fit gates.

See [BMAD-MIGRATION.md](BMAD-MIGRATION.md) for the transition from the old prompt names and [copilot-instructions.md](../.github/copilot-instructions.md) for repository conventions.