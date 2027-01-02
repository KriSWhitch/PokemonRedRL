# Epic E1: Vision Perception and Pipeline

**ID:** E1
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Give the policy reliable visual input without game-memory features or hand-authored Pokemon recognition. RAM progress evaluation belongs to the environment, not this perception path. The user approved this course correction on2026-10-30; completed S7/S9 records remain historical evidence.

## Success Signals

- The S1 `PrintWindow` approach captures frames for the intended per-agent workload; S9 records latency, dropped-frame rate, and tested concurrency instead of extrapolating the 3-window spike.
- S9 capture/preprocessing is reusable; the new actor receives images and permitted own history, not the old14-value memory vector. S11 owns the revised temporal representation; S9 is not reopened.
- Optional S12 novelty is finite and bounded; repeats/revisits follow its declared signature policy. It is not a semantic World/Menu/Battle detector, progress oracle or a prerequisite for S11.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S1 | [Validate frame capture](../stories/archive/S1-frame-capture-spike.md) | Compare emulator screenshot and OS capture paths. | `PrintWindow` performance and limitations are measured and documented. |
| S7 | [Design vision-memory representation](../stories/archive/S7-design-vision-representation.md) | Define how visual frames and the 14-value memory vector feed the policy. | ADR records F=2, tensor shapes, normalization, fusion, `Vision.Enabled`, and the A/B protocol. |
| S9 | Vision project and frame pipeline | Create `PokemonRedRL.Vision` with `IFrameProvider` and `IVisionPreprocessorService`; capture and preprocess frames per agent using the run/window association. | `PrintWindow` frames correlate through the ControlPanel run manifest; output tensors meet the S7 contract; latency/drop metrics and target concurrency are recorded; scoped DI lifetime, tensor disposal, and soak checks pass. |
| S12 | Optional bounded visual novelty | Provide learner-independent generic novelty without game-specific object/menu templates or RAM. | Bounded versioned credits, repeats/revisits, lifecycle and disabled no-capture checks pass. No guarantee that UI changes cannot earn a first bonus; this is optional exploration evidence, not story progress. |

## Branch and Delivery

Create each story branch from `epic/e1-vision-perception`. Use Quick Flow when the behavior is clear and no upfront architecture package is needed; use Full Flow when requirements or architecture must be agreed before code. The task plan is created for the story flow under `docs/stories/`.