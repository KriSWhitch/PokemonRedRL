# S16: Headless mGBA in Docker

**Status:** Done; acceptance review Pass with Notes
**ID:** S16
**Depth:** Standard
**Flow:** Full
**Mode:** Automated
**Authority:** Standing project delegation and coordinator assignment to select and
deliver the registered S16 follow-on; agent decisions are not human review.
**Initiative:** I1, follow-on outside its core completion scope
**Parent Epic:** E3
**Parent Branch:** `epic/e3-emulator-integration-runtime`
**Branch:** `kriswhitch-s16-headless-mgba-docker`
**Created:** 2026-12-30

The app manages branch names and applies its configured prefix. Its isolated
S16 branch starts at parent commit `9b18e38aef08fd1758fe29aa46711584b37ac7f3`;
the registry's original `story/s16-headless-mgba-docker` did not exist locally
or on origin. The actual branch replaces that uncreated name in the registry.

## Why

The current Compose deployment still requires mGBA on the host. Evaluate a
reproducible, GUI-free Linux emulator and its TCP integration without equating
connectivity to working visual training.

## Capabilities

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Provide a Linux headless mGBA build with the existing bridge. | Build from an identified upstream source revision with Qt and SDL disabled; show scripting and a bounded real bridge exchange on that binary. |
| CAP-2 | Connect the Agent transport to a containerized emulator. | Exercise the actual managed transport and bridge over container networking, including a correlated request and explicit failure behavior; do not start training. |
| CAP-3 | Evaluate full-stack Compose startup. | Demonstrate a safe reproducible deployment configuration and document exactly which startup, frame, learning and evidence functions work or remain unsupported. |
| CAP-4 | Protect user state and existing sessions. | Tests use isolated ports, containers and copies, prove input hashes unchanged, and clean up only resources created for the test. |

## Constraints

- Preserve original ROMs, States and saves, existing emulator sessions and
  Redis data; never launch RL training during this work.
- Pin the actual native source and document build inputs; do not claim upstream
  identity, reproducibility or supported behavior without evidence.
- Retain bounded protocol and fail-closed progress evidence; a ping is not
  proof of action, progress or transition semantics.
- Keep S16 independent of ControlPanel and `tools/s23-native`, and do not
  overwrite unfinished S24, S29, S31 or other concurrent changes.
- Preserve existing Compose usage unless an intentional change is documented;
  no public unrestricted emulator port or automatic training is introduced.
- Review mGBA and dependency license obligations before distribution.

## Non-goals

P/Invoke (S17), desktop embedding, S29 runtime qualification, production
progress rewards, running a learner, distributing ROMs or a native binary, and
claiming Linux visual-learning support without a verified frame path.

## Implementation and verification

1. Compare pinned upstream headless scripting, socket behavior and source
   dependencies with the actual bridge; choose and document architecture before
   implementation.
2. Build the isolated Linux runtime and add only necessary configuration and
   protocol-compatible integration; preserve the default deployment. Provide
   an explicit bounded Agent probe that exits before Redis or any learner starts
   so the actual executable can verify the TCP/evidence path without training.
3. Run focused build/transport/failure tests, including actual managed client
   over a Docker network, bounded real emulator checks on copies, original
   hashes, container cleanup, Compose validation and the solution build.
4. Record full-stack limitations and verification evidence, regenerate the
   configured map for file changes, and complete independent acceptance review
   before archive, commit and immediate-parent delivery.

## Verification

| Requirement and risk | Scenario and boundary | Oracle and setup |
|---|---|---|
| CAP-1, high: wrong build or missing script engine | Build with identified source and dependencies; inspect CMake settings and exercise the real binary. | Qt/SDL disabled, Lua enabled, source revision recorded; a working-copy ROM produces a bridge response. |
| CAP-2, high: incompatible transport or dead socket | Use actual Core client from another container/network namespace; cover success, unavailable listener and malformed/correlated input. | Expected bounded responses or explicit failure; no retries of uncertain actions; no learner started. |
| CAP-3, high: false full-stack claim | Validate Compose configuration and evaluate visual prerequisites separately from TCP. | Clearly distinguish configured services, actual startup, and unsupported Linux visual learning; no training or existing Redis volumes used. |
| CAP-4, high: original data or existing process modified | Use isolated test project, ports, network and copied ROM; hash original inputs before and after. | Hashes unchanged, only test-owned resources removed, no original saves or States mounted writable. |
| Regression, high: bridge or Windows behavior changes | Run existing transport tests and solution build. | Existing behavior remains passing; shared bridge is not forked or edited for network binding. |

These are planned checks, not results. A real ROM, Docker Linux engine and .NET
SDK are prerequisites; unavailable prerequisites block their respective gates.

## Risks and open questions

- The visual learner explicitly rejects Linux; a TCP connection cannot establish
  a full visual-training stack.
- S24 and S29 modify shared documentation concurrently; reconcile only this
  story's additions and block on unresolved ownership or merge conflicts.

## Verification results (2026-12-30)

- The source is upstream mGBA commit
  `c65e8a3d4666b0ea68a01578232452f31b185332`; the image checks the fetched
  commit and builds with Qt/SDL disabled, Lua 5.4 enabled and LTO disabled.
  Debian base digest is
  `sha256:8fc23199a66929a35c183c2592c022cd5a99f07fd512fc0e1b9cee4b7329fe2c`.
  The dated Debian snapshot is signed; expiration checking is disabled for
  that fixed historical snapshot, not package signature verification. The
  built image contains complete build and runtime package inventories.
- The tested Compose image ID was
  `sha256:541540d704389d0f43f624dd430f970f027f28ba9417a61c867b254a962b0983`;
  its headless executable SHA-256 was
  `79e6e5ec87487d78506b04565a7eb5c320ee0147c1b045ad9eb82c9ccb7fe553`.
  The bridge SHA-256 was
  `4ea66e5b43e1a2a62a567434dac4d7353082038103adcfcc370b8e08d24f0fba`.
  This identifies that build, not a byte-for-byte reproducibility proof.
  Relevant versions were CMake 3.25.1-1, GCC 12.2.0-3, Lua
  5.4.4-3+deb12u1, LuaSocket 3.1.0-1+b1 and socat 1.7.4.4-2.
- Isolated `docker compose ... up -d --no-deps mgba` reached healthy status
  with no published port. The actual Linux Agent image
  `sha256:7a51ee3e914b6236e778c235024fa793198827c12f61d30ee2094a8822b84cb6`
  ran `--emulator-probe true` on the Compose network and returned
  `Unsupported: unsupported_build`; an isolated unavailable endpoint exited
  with an explicit connection failure. No Redis or learner was started.
- Three opt-in live headless tests passed, including the actual Agent process,
  Core evidence client and correlated invalid-action rejection. The existing
  transport tests passed 93/93 with Lua 5.4.7; startup tests passed 5/5.
  The solution build passed with existing warnings, including the known
  MessagePack advisory.
- A later combined transport/startup run had 97 passes and one failure in
  `DisposalCancelsOwnerAndWaiterWithoutAnotherWrite`; its isolated rerun and
  a repeat of the combined suite passed (98/98). The initial quiet output did
  not retain a failure trace, so the intermittent cause is undetermined.
- Changed Markdown links passed the repository checker; four unavailable
  ignored `runs/` artifact links were skipped by that checker.
- Missing ROM, mismatched working ROM and a second owner were rejected;
  clean restart reused the working volume and graceful shutdown exited 0.
  The original ROM and read-only input copy retained SHA-256
  `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`.
  Test-owned working files were preserved before their isolated containers,
  networks and test volumes were removed; the existing Redis was not touched.
- The full Agent/Redis/emulator training stack was deliberately not started.
  Linux visual learning, visual frame transport, production progress evidence,
  State restore and persistence beyond the tested restart are not established.
- Distribution is not authorized. Upstream mGBA carries MPL-2.0; Debian
  identifies LuaSocket as Expat and socat as GPL-2-or-later with an OpenSSL
  exception. Full dependency/source notice and distribution-obligation review,
  including bundled lunajson, remains necessary before distributing an image.

## Agent decision

Full Flow with Standard plan depth is selected for native/container/API risk.
The architecture uses the existing bridge without edits and a private
container-network TCP forwarder.

## Independent acceptance review (2026-12-30)

Quinn reviewed the plan, diff, contracts, resource lifecycle, documentation
and evidence. Verdict: **Pass with Notes**, with no blocker or high finding.
The independent review rebuilt the solution and cached image, checked Compose
configuration and documentation links, verified the failed probe exit, ran
the transport/startup filter (84 passed, two opt-in tests skipped), and ran
the previously failing disposal test five times successfully. The earlier
live tests and 98/98 Lua-enabled repeat remain separately recorded above.
The review's missing map inventory entry was corrected.

The full training stack remains unverified by design, as training was
prohibited; this is not a claim of full-stack readiness. The unexplained
intermittent disposal-test failure is not claimed fixed: its trace was not
retained and six isolated reruns plus the combined repeat passed. Under the
Automated delegation, investigation of that existing transport test is
deferred unless it recurs with actionable evidence; it is outside this
container change. Distribution and Linux visual-learning limitations remain.
Archive, commit and immediate-parent delivery are separate gates.
