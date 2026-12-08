using System;
using System.Collections;
using System.IO;
using DisasterSafety.Core;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Plays the Flood Levels in the real scenes. A Flood "during" Level never shakes: the Rain, the Dark Sky and the
    /// Floodwater fade in, the Student is surprised, and the Action Bar slides up. Pause stops the layers and the rain
    /// loop. Saves go to a temp folder.
    /// </summary>
    public class FloodLevelPlayTests
    {
        static readonly LevelId NormalTwo = new LevelId(Episode.Flood, Difficulty.Normal, 2);

        // Flood Batch 1's Act-out points (ArtSource/README-rollout.md), as the centre x of the feet.
        const float StartX = 214f, UnplugX = 162f, WipeX = 140f, CallX = 402f, DadStartX = 530f, DadSwitchX = 144f;

        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ds-flood-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            GameServices.Reset();
            TestPlaySpeed.Apply();
        }

        [TearDown]
        public void TearDown()
        {
            TestPlaySpeed.Reset();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        // Waits this many seconds of game time. It counts real time, so it also ends while the game is paused.
        static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds / TestPlaySpeed.Value; t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator WaitFor(Func<bool> condition, string what, float timeout = 8f)
        {
            for (var t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime) yield return null;
            Assert.That(condition(), Is.True, "timed out waiting for " + what);
        }

        static LevelController Level() => UnityEngine.Object.FindAnyObjectByType<LevelController>();

        IEnumerator StartLevel(LevelId level, StudentKind kind = StudentKind.Boy)
        {
            GameServices.Initialize(dir);
            Assert.That(GameServices.Content.IsPlayable(level), Is.True, level.Key + " is a Playable Level");
            GameServices.Progress.SetDisplayName("Ana");
            GameServices.Progress.SetStudent(kind);
            GameServices.Progress.Open(level.Episode, level.Difficulty);
            GameServices.SaveProgress();
            GameScenes.PlayLevel(level);
            yield return WaitFor(() => Level()?.Level.Equals(level) == true && Level().ActiveSetting != null,
                level.Key + " to start");
        }

        static void Tap(LevelController c, string action)
        {
            var index = Array.FindIndex(c.Attempt.Scenario.choices, choice => choice.action == action);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), c.Level + " has no action " + action);
            c.actionBar.buttons[index].button.onClick.Invoke();
        }

        static IEnumerator FeedbackShown(LevelController c) =>
            WaitFor(() => c.feedbackPanel.IsVisible, "the Feedback panel", 20f);

        static IEnumerator ActionBarShown(LevelController c) =>
            WaitFor(() => c.actionBar.IsVisible && !c.Student.IsWalking, "the Action Bar", 15f);

        static GrownUpActor Dad(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Dad);

        static bool PropVisible(LevelController c, string key)
        {
            var prop = Array.Find(c.ActiveSetting.ActiveProps, p => p != null && p.key == key);
            Assert.That(prop, Is.Not.Null, c.Level + " has no prop " + key);
            return prop.gameObject.activeInHierarchy;
        }

        static void AssertFanRuns(LevelController c, bool runs, string when)
        {
            Assert.That(PropVisible(c, "home_fan"), Is.EqualTo(runs), when + ": the running fan");
            Assert.That(PropVisible(c, "home_fan_off"), Is.EqualTo(!runs), when + ": the stopped fan");
        }

        [Test]
        public void FloodScenarios_LoadFromTheirOwnEpisodeFolder_AsPlayableLevels()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(NormalTwo), Is.True);
            Assert.That(library.TryGet(NormalTwo, out var scenario), Is.True);
            Assert.That(scenario.StartsFloodEffect, Is.True);
            Assert.That(scenario.StartsTyphoonEffect || scenario.StartsFireEffect || scenario.Shakes, Is.False);
        }

        [UnityTest]
        public IEnumerator FloodNormal2_TheWaterSpreadsToStep3_BeforeTheActionBar_WithoutShaking()
        {
            yield return StartLevel(NormalTwo);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Normal 2 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.sky.window.gameObject.activeInHierarchy, Is.True, "the flooded yard shows in the window");
            Assert.That(flood.water.seep.gameObject.activeInHierarchy, Is.True, "the door seep shows");
            Assert.That(flood.water.opacity.alpha, Is.LessThan(1f), "the Floodwater fades in");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the window view fades in");

            var steps = new bool[FloodLayers.SeepSteps + 1];
            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                steps[flood.water.SeepStep] = true;
                if (c.Student.CurrentSprite.name.Contains("surprised"))
                {
                    surprised = true;
                    Assert.That(flood.water.SeepStep, Is.EqualTo(3), "the water has spread before the surprised pose");
                }
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning: the Caption tells the situation");
                yield return null;
            }
            yield return ActionBarShown(c);
            Assert.That(steps[1] && steps[2] && steps[3], Is.True, "the seep spreads through its three steps");
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f));
            Assert.That(flood.water.seep.sprite.name, Does.StartWith("home_flood_seep_3"));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a flood never shakes the scene");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False);
            AssertFanRuns(c, true, "at the Action Bar");
        }

        [UnityTest]
        public IEnumerator FloodNormal2_PauseStopsTheLayersAndLoop_AndResumeContinuesThem()
        {
            yield return StartLevel(NormalTwo);
            var c = Level();
            yield return ActionBarShown(c);
            var flood = c.ActiveSetting.ActiveFlood;

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "Pause stops the loop");
            var water = flood.water.Elapsed;
            var sky = flood.sky.Elapsed;
            yield return Wait(0.5f);
            Assert.That(flood.water.Elapsed, Is.EqualTo(water), "Pause stops the Floodwater");
            Assert.That(flood.sky.Elapsed, Is.EqualTo(sky), "Pause stops the Rain");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "Resume continues the loop");
            yield return Wait(0.3f);
            Assert.That(flood.water.Elapsed, Is.GreaterThan(water), "Resume continues the Floodwater");
            Assert.That(flood.sky.Elapsed, Is.GreaterThan(sky), "Resume continues the Rain");
        }

        [UnityTest]
        public IEnumerator FloodNormal2_SafeChoice_TellsDad_WhoTurnsOffTheMainSwitch_AndTheFanStops_Boy() => PlaySafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal2_SafeChoice_TellsDad_WhoTurnsOffTheMainSwitch_AndTheFanStops_Girl() => PlaySafe(StudentKind.Girl);

        IEnumerator PlaySafe(StudentKind kind)
        {
            yield return StartLevel(NormalTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlaySafeChoice(c);
        }

        IEnumerator PlaySafeChoice(LevelController c)
        {
            var dad = Dad(c);
            Assert.That(dad, Is.Not.Null, "Dad is in the Normal 2 cast");
            Assert.That(dad.X, Is.EqualTo(DadStartX), "Dad starts off-screen");

            Tap(c, "tell_dad_water");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutDadWater, "Dad, water!", 10f);
            Assert.That(c.Student.X, Is.EqualTo(CallX), "the Student steps back, away from the water");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_call_"));
            yield return WaitFor(() => dad.CurrentSprite.name.StartsWith("dad_switch"), "Dad turns off the main switch", 15f);
            Assert.That(dad.X, Is.EqualTo(DadSwitchX));
            AssertFanRuns(c, true, "until Dad's switch step ends");
            yield return WaitFor(() => PropVisible(c, "home_fan_off"), "the fan stops", 5f);
            AssertFanRuns(c, false, "after Dad's switch step");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That(c.Student.X, Is.EqualTo(CallX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FloodNormal2_UnsafeChoices_StopOnDryFloor_AndTryAgainResetsTheCast_Boy() => PlayUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal2_UnsafeChoices_StopOnDryFloor_AndTryAgainResetsTheCast_Girl() => PlayUnsafe(StudentKind.Girl);

        IEnumerator PlayUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;
            Assert.That(c.Student.X, Is.EqualTo(StartX));

            foreach (var (action, stopX, pose) in new[] { ("unplug_fan", UnplugX, "_reach_"), ("wipe_water", WipeX, "_crouch_") })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.CurrentSprite.name.Contains(pose), action + " plays " + pose, 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on dry floor");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces the water");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(StartX), action);
                Assert.That(c.Student.Y, Is.EqualTo(startY), action);
                Assert.That(Dad(c).AtStart, Is.True, action);
                AssertFanRuns(c, true, action + " Try Again");
                var water = c.ActiveSetting.ActiveFlood.water;
                Assert.That(water.SeepStep, Is.EqualTo(3), action + ": the water keeps its full extent");
                Assert.That(water.opacity.alpha, Is.EqualTo(1f), action);
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
        }

        [UnityTest]
        public IEnumerator FloodNormal2_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(NormalTwo);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "wipe_water");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            yield return PlaySafeChoice(c);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal2_InTheHome_ShowsNoFloodCast()
        {
            yield return StartLevel(new LevelId(Episode.Typhoon, Difficulty.Normal, 2));
            var c = Level();
            Assert.That(c.ActiveSetting.ActiveFlood, Is.Null);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Not.Null);
            foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                Assert.That(layers.gameObject.activeInHierarchy, Is.False, "no Floodwater in a Typhoon Level");
        }
    }
}
