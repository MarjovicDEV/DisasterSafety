# 14: Hard 6 Student start clear of the stick

**What to build:** In Typhoon Hard 6 (`street_storm`), the Student starts at x 147, on top of the stick (x 142 to 162, row 225). The stick stays hidden until the Student moves, so the Learner cannot see it when "Poke it with a stick" shows in the Action Bar. Move the Student's start entry or the stick so that both show at the start, and keep the stick far from the wire. These are the Batch 7 numbers from ticket 12 (finding 5 in its README).

**Blocked by:** 13.

**Status:** done on 2026-12-08: the Student starts at x 128. The researcher approved it.

Read the [Typhoon specification](../../../docs/specs/typhoon-episode.md), the [Typhoon design](../../../docs/design/typhoon-episode.md), [ADR 0005](../../../docs/adr/0005-typhoon-safety-rules.md), the [Typhoon research](../../../docs/research/typhoon-safety.md) and the [project rules](../../../AGENTS.md). Terms follow [CONTEXT.md](../../../CONTEXT.md). Work on `main` in `D:/GameDEV/DisasterSafety` with Unity 6000.6.9f1 and the Editor closed for batch runs; the batch commands with this folder are at the end of the specification (`AGENTS.md` still names the old `DisasterSafety-redesign` folder).

## Done when

- At the start of Hard 6 the stick shows in full, beside the Student, at 1920 x 1080 and 2400 x 1080, clear of the Caption, Hint and Pause.
- No Unsafe Act-out stop comes within reach of the wire, and nothing passes within 40 art pixels of a person.
- A test checks that the Student's start does not cover the stick, and it failed on an assertion before the fix.
- `BuildAllBatch`, the full EditMode and PlayMode suites and the screenshot batch pass. Only the Typhoon Hard 6 screenshots change; every other screenshot stays byte-identical.
- The researcher approves the new start before commit.
