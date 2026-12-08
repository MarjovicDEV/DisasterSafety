# 15: Hard 7 roof sheet stop clear of Dad

**What to build:** In the Typhoon Hard 7 `roof_sheet` Unsafe stop ("Pick up the roof sheet"), the Student stops at x 184, in front of Dad, who stands at x 191 one row back, so the two overlap on screen (`typhoon-h7-sheet-stop-*` screenshots). Move the stop so the Student and Dad both read clearly, and keep the stop short of the roof sheet. These are the approved Batch 10 numbers from ticket 12.

**Blocked by:** 13.

**Status:** done on 2026-12-08: the roof sheet stop is at x 222. The researcher approved it.

Read the [Typhoon specification](../../../docs/specs/typhoon-episode.md), the [Typhoon design](../../../docs/design/typhoon-episode.md), [ADR 0005](../../../docs/adr/0005-typhoon-safety-rules.md), the [Typhoon research](../../../docs/research/typhoon-safety.md) and the [project rules](../../../AGENTS.md). Terms follow [CONTEXT.md](../../../CONTEXT.md). Work on `main` in `D:/GameDEV/DisasterSafety` with Unity 6000.6.9f1 and the Editor closed for batch runs; the batch commands with this folder are at the end of the specification (`AGENTS.md` still names the old `DisasterSafety-redesign` folder).

## Done when

- In the roof_sheet stop, the Student and Dad do not overlap at 1920 x 1080 and 2400 x 1080, and both stay clear of the Caption, Hint and Pause.
- The stop stays more than 40 art pixels from the roof sheet, the glass and the shed.
- A test checks the gap between the Student's stop and Dad, and it failed on an assertion before the fix.
- `BuildAllBatch`, the full EditMode and PlayMode suites and the screenshot batch pass. Only the Typhoon Hard 7 roof_sheet screenshots change; every other screenshot stays byte-identical.
- The researcher approves the new stop before commit.
