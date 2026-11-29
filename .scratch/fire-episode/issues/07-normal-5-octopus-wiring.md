# 07: Normal 5 sparking octopus wiring

**What to build**

Fire Normal 5 plays in the `home` living room with small Flames and sparks at an overloaded outlet. The Student says "Whoa!" before the Action Bar (F5). The Choices are "Tell Dad and go outside" (Safe), "Pour water on it" and "Pull the plugs". In the Safe Choice, the Student steps back and says "Dad, sparks!" Mom takes the Student outside and calls 911 (FI-07, FI-12, FI-77). Trained Dad then uses a Class C-rated extinguisher in the background while the fire is small and contained and his exit is clear. Dad joins the family outside (FI-65, ADR 0004). The water Act-out stops before the outlet without a cup. The plugs Act-out stops before the Student reaches the outlet or cords.

**Approved Safe Feedback**

> You warned Dad and went outside with Mom. Mom called 911. Dad used an extinguisher made for electrical fires.

Sources are FI-07, FI-12, FI-65 and FI-77. The researcher approved this revision on 2026-11-29.

**Blocked by:** 03.

**Status** — The researcher approved the extinguisher art on 2026-11-29. The revised Scenario and Act-out passed BuildAllBatch, both test suites and the screenshot review. The user played Fire Normal 5 in the Unity Editor on 2026-11-29. Evidence is in `D:/GameDEV/fire-episode-scratch/07-normal-5-octopus-wiring/extinguisher-revision/`.

Read the [Fire specification](../../../docs/specs/fire-episode.md), the [Fire design](../../../docs/design/fire-episode.md), [ADR 0004](../../../docs/adr/0004-fire-safety-rules.md), the [Fire research](../../../docs/research/fire-safety.md) and the [project rules](../../../AGENTS.md). Terms follow [CONTEXT.md](../../../CONTEXT.md). Work on `main` in `D:/GameDEV/DisasterSafety` with Unity 6000.6.9f1 and the Editor closed for batch runs.

## Done when

- The Safe Choice completes the Level. Each Unsafe Choice stops on clear ground before the outlet and resets on Try Again.
- The Student is outside with Mom before Dad uses the extinguisher. Mom calls 911. Dad puts out the small Flames, closes the door as he leaves and joins the family outside (FI-23, FI-65, FI-77). The outlet remains an electrical hazard.
- Earthquake Levels in `home` keep their art and Act-outs.
- The user plays Fire Normal in the Unity Editor after this ticket.
- Tests were written first, and a red run failed on an assertion before the behaviour was built.
- Every new Setting, pose, Grown-up, prop and icon follows [ADR 0001](../../../docs/adr/0001-v2-art-and-no-bantay.md) and the v2 art bar. A preview sheet beside the pilot classroom and Student was rendered to scratch and approved by the researcher before import.
- Every Caption, Hint, Feedback, Choice label and Act-out line cites an FI finding where it states safety, and the researcher approved the wording before the Scenario files were committed.
- No Unsafe Act-out touches Smoke, Flames, heat or a drop, and nobody is shown burning or hurt.
- `BuildAllBatch`, the full EditMode and PlayMode suites and the screenshot batch pass. Affected Levels are checked at 1920 x 1080 and 2400 x 1080, clear of the Caption, Hint and Pause. Every Earthquake screenshot stays byte-identical. Evidence is stored in `D:/GameDEV/fire-episode-scratch/07-normal-5-octopus-wiring/`.
- `ProjectSettings/ProjectSettings.asset`, `.vscode/settings.json` and untracked screenshots stay out of commits. Commit only when the user asks, after asking how many commits. Each message is one sentence in basic English with no co-author line or other attribution.
