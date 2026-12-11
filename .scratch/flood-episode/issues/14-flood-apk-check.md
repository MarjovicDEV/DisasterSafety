# 14: Flood Editor checks and APK

**What to build:** The user plays each Flood Difficulty in the Unity Editor once its last slice is done: Easy after 03 and 10, Normal after 01, 03, 04, 06 and 07, and Hard after 05, 08, 09, 11, 12 and 13. Then one Android APK with all fifteen Flood Levels and the Flood menus is built with `BuildAndroidBatch` and installed on the user's phone. The user plays Flood from Easy 1 to Hard 7 and listens to the Set B music and the rain loops on the phone.

**Blocked by:** 01 to 13.

**Status:** waiting for the phone check (2026-12-11). Done: the new EditMode walk test and the three PlayMode Action Bar tests (the red run was green, so a mutation check stands in for it), the code review, and a full check with BuildAllBatch, EditMode (936/936), PlayMode (385/385) and the screenshot batch. All 1428 screenshots are byte-identical, with no new shots. The APK is built: `Builds/DisasterSafety-pilot.apk`, 52,156,440 bytes, 938,844 more than the Fire 13 APK. The user installs it; one install checks Fire, Typhoon and Flood. Waiting: the user's Editor checks of Easy, Normal and Hard (`editor-checklist.md`) and the phone check (`phone-checklist.md`). The open points from tickets 01 to 13 were kept as they are, with no new ticket. Evidence is in `D:/GameDEV/flood-episode-scratch/14-flood-apk-check/`.

Read the [Flood specification](../../../docs/specs/flood-episode.md), the [Flood design](../../../docs/design/flood-episode.md), [ADR 0005](../../../docs/adr/0005-typhoon-safety-rules.md), the [Flood research](../../../docs/research/flood-safety.md), the [Typhoon research](../../../docs/research/typhoon-safety.md), the [Flood art batches](../art-batches.md) and the [project rules](../../../AGENTS.md). Terms follow [CONTEXT.md](../../../CONTEXT.md). Work on `main` in `D:/GameDEV/DisasterSafety` with Unity 6000.6.9f1 and the Editor closed for batch runs; the batch commands with this folder are at the end of the specification (`AGENTS.md` still names the old `DisasterSafety-redesign` folder).

## Done when

- The Easy, Normal and Hard Editor checks and the phone check are recorded in a new "Review" section of the Flood design, in the form of the Typhoon checks.
- The full EditMode and PlayMode suites pass, and the APK size is recorded.
- The user approves Flood on the phone, including that Floodwater reads as water and not as a stain, the readability of the Rain and Dark Sky Levels, and the volume of the rain loops under the music. Any fixes are written up as new tickets.
- Tests were written first, and a red run failed on an assertion before the behaviour was built.
- The ticket uses only Flood art that the user approved in its Setting and that was imported from `ArtSource/` under [ADR 0001](../../../docs/adr/0001-v2-art-and-no-bantay.md) and the v2 art bar (480 x 270 backgrounds, Student 32 x 50, Grown-ups about 36 x 62, 16 x 16 icons). A missing picture or sound is named in the evidence and asked of the user; it is not drawn here.
- Every Caption, Hint, Feedback, lesson, Choice label, warning and Act-out line cites an FL or TY finding where it states safety, and the user approved the wording before the Scenario files were committed.
- Nobody is drawn standing in water. Every actor stop is on dry ground at least 24 art pixels from the nearest water pixel. No Unsafe Act-out reaches the water's edge, a plug, the tap, the TV or the switch box, no hand touches one, and nobody is shown hurt.
- `BuildAllBatch`, the full EditMode and PlayMode suites and the screenshot batch pass. Affected Levels are checked at 1920 x 1080 and 2400 x 1080, with every Safe ending and Unsafe stop clear of the Caption, Hint and Pause. Every Earthquake, Fire and Typhoon screenshot stays byte-identical. Evidence is stored in `D:/GameDEV/flood-episode-scratch/14-flood-apk-check/`.
- `ProjectSettings/ProjectSettings.asset`, `.vscode/settings.json` and untracked screenshots stay out of commits. Commit only when the user asks, in 6 to 9 commits as `AGENTS.md` says. Each message is one sentence in basic English with no co-author line or other attribution.
