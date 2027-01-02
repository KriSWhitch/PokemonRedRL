# Legacy records and evidence

This tree preserves the pre-reset planning generation, historical implementation context, accepted and superseded decisions, archived work, and prior qualification artifacts. It is retained for evidence and learning; it is **not** the active backlog, a source of current status, or approval of the proposed Rust architecture.

## Contents

- The root-level project documents and `initiatives/`, `epics/`, `stories/`, and `adr/` mirror the previous planning generation. Their original IDs and lifecycle decisions are historical.
- [`proposal-i2/`](proposal-i2/README.md) preserves the superseded first Rust migration proposal and its E6–E15 Epic map.
- [`_bmad-output/`](_bmad-output/) contains prior full-depth specs, brainstorms, and evidence artifacts.
- [`WORK_ITEMS.md`](WORK_ITEMS.md) is the final registry from the previous generation. [`proposal-i2/WORK_ITEMS.md`](proposal-i2/WORK_ITEMS.md) preserves the first Rust proposal's registry state.

The current source of truth is [`../WORK_ITEMS.md`](../WORK_ITEMS.md), with active planning under `../initiatives/` and `../epics/`. Historical IDs can repeat in the active generation; qualify an old item by its `docs/legacy/` path and never reactivate it by copying its status.

The C#/.NET source remains in its existing root-level locations as the legacy implementation until the new target passes its cutover gates. Source code and protected game/runtime data were not moved into this documentation archive.
