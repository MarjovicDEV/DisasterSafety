# 16: Try Again puts moved props back without a glide

**What to build:** In Typhoon Hard 5, after the family prop has walked off, Try Again slides the family prop back 91 art pixels in 0.4 seconds on its still frame. A snap or a short fade would look calmer. `LevelProp.ResetToStart` moves every prop this way, so the change reaches every Level with a moving prop. Choose snap or fade with the user, then apply it in `LevelProp.ResetToStart`. Raised in ticket 11 ("Still open").

**Blocked by:** 13.

**Status:** done on 2026-12-08: props that slid or walked snap back; picked-up, shown and hidden props keep their fade.

Read the [Typhoon specification](../../../docs/specs/typhoon-episode.md), the [Typhoon design](../../../docs/design/typhoon-episode.md), [ADR 0005](../../../docs/adr/0005-typhoon-safety-rules.md), the [Typhoon research](../../../docs/research/typhoon-safety.md) and the [project rules](../../../AGENTS.md). Terms follow [CONTEXT.md](../../../CONTEXT.md). Work on `main` in `D:/GameDEV/DisasterSafety` with Unity 6000.6.9f1 and the Editor closed for batch runs; the batch commands with this folder are at the end of the specification (`AGENTS.md` still names the old `DisasterSafety-redesign` folder).

## Done when

- The user chose snap or fade, and Try Again puts each moved prop back that way in every Level.
- A PlayMode test checks that a moved prop is back at its start without passing through the positions between, and it failed on an assertion before the fix.
- `BuildAllBatch`, the full EditMode and PlayMode suites and the screenshot batch pass. Any screenshot that changes is listed and checked; the rest stay byte-identical.
