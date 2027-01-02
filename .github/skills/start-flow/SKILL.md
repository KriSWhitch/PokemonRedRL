---
name: start-flow
description: "Skill: Start or resume a repository BMAD flow, choose Quick or Full delivery, and create its parent-based branch. Trigger for /start-flow, start flow, begin work, запусти процесс, начни работу, запустить BMAD, or similar Russian or English requests."
---

# BMAD Start Flow — Repository Workflow

Use this prompt as the single entry point for starting or resuming an Initiative, Epic, User Story, or Bug flow. Resolve hierarchy paths, ID prefixes, and branch prefixes from `_bmad/config.toml` and project constraints from repository instructions. It creates or resumes a local branch and routes to repository prompts without external tracker, MCP, or Forge requirements.

When this procedure is invoked as a project skill, follow the corresponding named skill at `[paths].skills_dir/<name>/SKILL.md` wherever the routing instructions below name a phase prompt. When invoked as a VS Code prompt, follow the named prompt under `[paths].prompts_dir`. Both representations contain the complete same procedure; do not claim a skill or prompt was invoked unless it actually was.

## Start or Resume

1. Respond in the language the user is using. Keep that language for the rest of the flow unless they ask to switch.
2. Read repository root/IDE instructions and `_bmad/config.toml`; read `[paths].work_items_file` first for active hierarchy, status, dependencies, and next item, then read only the relevant Initiative/Epic/Story record and Project Spec context.
3. Inspect `git status --short --branch`. Do not discard, overwrite, stash, commit, push, or silently absorb existing changes.
4. Classify the work as Initiative, Epic, User Story, or Bug. Resolve its parent and scope from hierarchy and evidence; in Automated mode decide and record reasonable assumptions, and decompose multiple independent outcomes rather than dropping them. A Story belongs to one Epic; an Epic belongs to one Initiative. A standalone Story may use the configured default base branch.
	- Resolve the stable ID from `[ids]` and the active registry at `[ids].registry_file`. Keep the ID of an existing active record. For new work, reserve the next active-generation ID (`I<n>` or `S<n>`) in the registry as part of creating its record, with its exact branch name and initial `Not created` branch state. A new Epic or child Story must receive its ID through `/bmad-decompose` on the parent branch before its own flow starts. `docs/legacy/` records are historical, do not consume active IDs, and must not be reactivated by copying their IDs or statuses. Never create an ID-less record or branch.
	- If exploration is useful, use `/bmad-brainstorm`, choose and record a justified outcome, then continue. Manual mode may offer it to the user.
5. If the matching flow branch already exists and is checked out, resume it. Otherwise resume the exact identified branch when authorized; never create a second branch with a different name for the same flow. For a remote resume, create a local tracking branch with `git switch --track <git.remote_name>/<branch>` when safe, except where the host requires its assigned branch.
6. Apply the standing project delegation and `[workflow].default_mode`: default to Automated, select Quick for clear work or Full when requirements or architecture need upfront artifacts, and record the choice. Explicit Manual or narrower user instructions prevail. Bugs use Quick. Parent decomposition and subsequent child delivery are covered by the standing delegation, subject to actual permissions and safety.
	Quick/Full selects the delivery route, not the planning artifact depth. For Full Flow, `/bmad-plan` uses `[workflow].default_depth` as its initial suggestion and adjusts it to fit scope/risk; do not ask the user to choose the same dimension twice. Quick Flow always uses its concise implementation spec.
7. Resolve the branch base and create the new branch as described in **Branch Rules**. If unrelated work makes the worktree unsafe, preserve it and select independent work; never stash changes automatically.
8. Read and follow the selected phase prompt from `[paths].prompts_dir` as the authoritative phase procedure. Continue in this conversation; do not claim to have invoked another prompt unless it was actually invoked.

Record the exact item ID, route, mode, parent branch and source/scope of authority in its plan or work record. Persist it before implementation and recover it on handoff and resume. The standing project delegation is the default source for new and existing items unless explicitly overridden. Explicit user restrictions and higher-priority instructions prevail.

## Automated delivery contract

Automated mode under the standing project delegation covers planning, design, hierarchy and scope revisions, implementation, required acceptance review, archive, commit, child push, immediate-parent merge and parent push across items. Run each phase and its checks; delegation is not evidence that the user reviewed an artifact. Record agent decisions and real verification honestly. Coordinator decisions within this authority are valid delegated decisions for children, including responses relayed across sessions; they are not user approval and cannot override host rules.

Never bypass actual tool permissions, policy or branch protection; never force-push, discard unrelated changes, destroy data, publish ROMs or secrets, fabricate evidence or weaken success signals merely to pass. Block the affected work on unresolved failures, uncertain conflicts or ownership, missing permissions, destructive operations, or necessary physical user action. Do not promote to `main`.

Manual mode retains the approval gates below. Independently invoked phases recover the recorded authority or standing delegation unless an explicit narrower instruction applies.

## Documentation Reconciliation

Treat documentation as part of each delivery transition, not as optional cleanup. At Story/Bug delivery, reconcile its canonical record, the owning Epic's affected child details and links, active Initiative progress, WORK_ITEMS, and shared project documents whose facts changed. At Epic delivery, inspect the registered active children, active Initiative, WORK_ITEMS, affected parent/child links, and shared project documents; update only facts that changed. Update CODEBASE_MAP when structure changes, PROJECT_SPEC for technical state/risks, and PROJECT_OVERVIEW or top-level docs only when their descriptions become inaccurate.

Use freshly verified branch/ref/merge evidence for branch state and integration links. Keep unfinished work In Progress and update statuses only at their owning workflow phase; never infer completion from a branch existing or a child being merged. Before archive or merge, verify every changed record/link target exists and run `pwsh -NoProfile -File tools\bmad\Test-DocumentationLinks.ps1 -Path <changed-markdown-files>`. Resolve broken links before proceeding. This is required work under the recorded authority, not a new approval gate; Automated mode proceeds without routine questions.

## Continuous selection and blockers

After an item completes, select independent ready work from the registry: honor
dependencies and explicit user priorities first, then the documented next item,
then the smallest high-value unblocked item in the active Initiative. Check
current refs, ownership and concurrent assignments before starting. Close eligible
parents only after their own acceptance and integration gates pass.

When blocked, record the affected item, evidence, exact prerequisite and next
action in its work record/registry at the appropriate checkpoint. Do not retry
without changed evidence or falsely mark a gate passed; select independent ready work.
If none exists, identify a concrete, evidence-backed improvement aligned with
project goals or risks, avoid duplicates, register and plan it with normal ID and
review rules. If no safe independent improvement exists, stop and report blockers.
A stopped session cannot resume itself; this procedure does not provide a scheduler.

## Route

| Situation | Route |
|---|---|
| The request is an unclear idea or several materially different approaches | Use `/bmad-brainstorm` Quick Discovery when useful, record the selected outcome and continue; Manual mode may offer it first. |
| New Initiative | Reserve the next `I<n>` ID in the registry and create its branch, then read and follow `bmad-decompose.prompt.md` to establish the Initiative and propose child Epics. |
| New Epic under an Initiative, not yet in its child list | On the Initiative branch, use `/bmad-decompose` to propose and reserve the next `E<n>` ID; after approval, restart `/start-flow` to create the Epic branch. |
| New Story/Bug not yet in its Epic child list | On the Epic branch, use `/bmad-decompose` to add it with the next `S<n>` ID; after approval, restart `/start-flow` to create the child branch. |
| Existing Epic or Story/Bug with a registered ID | Use that ID to create/resume its branch and follow its delivery route. Never issue another ID for the same record. |
| User Story, Quick Flow | Create its branch from the parent Epic, then `/bmad-build` writes a spec. Use `/bmad-ux` or `/bmad-test-design` where needed. Then build → required `/bmad-review` → `/bmad-archive` → `/bmad-commit` → `/bmad-merge`. Apply the recorded mode at each gate. |
| User Story, Full Flow | Create its branch from the parent Epic, then `/bmad-plan` → optional `/bmad-ux` for unclear UI → `/bmad-architecture` → optional `/bmad-test-design` for high risk → `/bmad-build` → required `/bmad-review` → `/bmad-archive` → `/bmad-commit` → `/bmad-merge`. If architecture is unchanged, record that decision explicitly. |
| Bug | Create its branch from the parent Epic (or default base if standalone), then Quick Flow: `/bmad-build` → `/bmad-review` → `/bmad-archive` → `/bmad-commit` → `/bmad-merge`. Add `/bmad-test-design` or `/bmad-code-review` only when risk justifies it or the user requests it. |
| The request is an obvious mechanical change (for example, a typo or formatting-only edit) | Make the requested change directly; do not create planning ceremony. |
| An approved plan exists and implementation is requested or is the next agreed phase | Read and follow `bmad-build.prompt.md`. |
| Implementation is ready for required validation against its plan | Read and follow `bmad-review.prompt.md`. |
| The user asks for a code-focused review or accepts an extra review for high-risk code | Read and follow `bmad-code-review.prompt.md` as an optional second pass; it does not replace `bmad-review` and is not run automatically for every Story. |
| A material UI change has unresolved interaction/state decisions | Read and follow `bmad-ux.prompt.md`; it captures an interaction contract before implementation and does not require an external design tool. |
| A high-risk change needs an explicit verification strategy before implementation | Read and follow `bmad-test-design.prompt.md`; it proposes tests/checks but does not add a framework or write test code. |
| The user asks what happens next or where a flow stands | Read and follow `bmad-help.prompt.md`; do not change files or Git state. |
| The user explicitly authorizes propagation of an already committed, reviewed and verified slice while a parent remains open | Follow **Intermediate Hierarchy Synchronization** in the configured workflow guide; it is separate from `/bmad-merge` and does not close work. |
| The user explicitly approves and authorizes publishing a PM planning slice from an open Initiative | Use `/bmad-pm-sync`; it creates and publishes a reviewed source checkpoint, then follows the clean-destination intermediate-sync procedure without closing the Initiative. |
| New evidence materially invalidates requirements, scope, or architecture | Follow `bmad-correct-course.prompt.md`; revise within the delegated scope or stop if a genuine blocker remains. |
| Review passed and delivery is authorized | Follow `bmad-archive.prompt.md`, `bmad-commit.prompt.md`, and `bmad-merge.prompt.md` in order, applying the recorded mode. |
| A completed cycle is being examined for process lessons | Read and follow `bmad-retrospective.prompt.md`; retrospective is optional. |

For UI work with unclear behavior, involve Sally through `/bmad-ux`. Clear, minor UI changes need no separate UX artifact. Use only design tools and integrations available and approved in the project context.

## Branch Rules

Read prefixes and the default base branch from `_bmad/config.toml` `[git]`:

| Work item | Record ID | Branch | Created from |
|---|---|---|---|
| Initiative | `I<n>` | `<git.initiative_branch_prefix>/i<n>-<slug>` | `[git].default_base_branch` |
| Epic | `E<n>` | `<git.epic_branch_prefix>/e<n>-<slug>` | its Initiative branch |
| User Story | `S<n>` | `<git.story_branch_prefix>/s<n>-<slug>` | its Epic branch, or default base when standalone |
| Bug | `S<n>` | `<git.bug_branch_prefix>/s<n>-<slug>` | its Epic branch, or default base when standalone |

Active IDs are sequential by type and stable within the current generation. Allocate from the configured active registry after checking active records, active archives and visible branch refs; do not scan `docs/legacy/` to consume IDs or infer current status. The user-directed Rust reset starts Initiative and Epic numbering at I1/E1 and Story/Bug numbering at S1; prior IDs remain historical in `docs/legacy/`. Reserve child IDs in the parent/registry before creating child work. If a concurrent active branch already reserved an ID, stop before merge and allocate a new ID to the later unmerged item. Record filenames use the uppercase prefix (`I<n>-<slug>.md`, `E<n>-<slug>.md`, `S<n>-<slug>.md`); branch IDs are lowercase. For a new flow, report the allocated ID, canonical record filename, branch, and parent in the branch-creation summary. For a new branch, derive a lowercase kebab-case slug from its approved title. Fetch refs from `[git].remote_name` when available and use the exact parent branch as the base; never guess a similarly named parent. Prefer `<git.remote_name>/<git.default_base_branch>` when it exists; otherwise use the matching local branch. If the parent branch is missing, stop and start/restore the parent flow first. If the target branch already exists, resume it only after confirming its active ID and parent match this flow.

Before creating a branch, require a clean worktree unless ownership and inclusion of the changes in this flow are established. In that case, the current branch must exactly match the resolved parent and the new branch must be created from that current parent HEAD; do not base it on a different remote ref. Otherwise record the blocker and select independent work. Do not stash or move unrelated changes automatically. For a clean worktree, use the latest fetched exact parent ref with `git switch --create <new-branch> <parent-ref>`. After creation, update the matching WORK_ITEMS row with the exact branch name and `Active` branch state without changing the work-item status. When resuming, verify the recorded branch; do not downgrade a later state such as `Committed; awaiting merge`. Report the resulting branch and parent. Do not push or merge during startup.

If an app-managed worktree requires using its assigned branch and prohibits branch creation or switching, use the host's branch-rename operation when required; obey its length and prefix constraints rather than using Git to rename or create a branch. Before changes, verify the clean worktree, the exact fetched parent ref and that the assigned branch HEAD equals that parent. Record the canonical ID and slug, exact host-returned branch name, parent ref and parent commit, assignment provenance, and reason for the mapping in the Story record and WORK_ITEMS; update its Epic registration if applicable. This is a branch-name exception, not a scope or acceptance change. For resume, require that recorded mapping, the host assignment, the current branch and parent ancestry all agree; a coincidental branch-name match is insufficient. Stop if ownership, mapping, ancestry or a competing existing flow cannot be established. Normal branch rules apply outside this host constraint.

The active hierarchy is Initiative → Epic → User Story/Bug. Historical completed work is not recreated as new branches. After review, `/bmad-archive` moves the record and prepares status changes; `/bmad-commit` commits those changes with the reviewed implementation; only then does `/bmad-merge` merge into the immediate parent. The same order applies when closing an Epic or Initiative.

## Manual-mode Human Gates

- Present a plan and wait for approval before implementation unless the user has already approved that exact plan.
- During implementation, follow the plan and project instructions; report meaningful checkpoints and validation results.
- Review findings are reported with evidence. Do not silently widen scope to fix unrelated findings.
- A passed review does not authorize archive, commit, merge, or push. Ask for approval before each operation.

## Copilot Command Behavior

`/start-flow` is the canonical slash command. The English and Russian phrases in the description are natural-language triggers for this same prompt; Copilot prompt files do not create multiple slash-command aliases from one file. Do not create duplicate alias prompts unless the user explicitly asks for separate slash commands.