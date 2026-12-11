using System;
using System.Collections;
using System.IO;
using System.Linq;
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

        // Flood Easy 1 and Normal 5 in the home (Flood Batch 2): the school bag and its workbook on the floor, Rain in
        // the window and no Floodwater.
        static readonly LevelId EasyOne = new LevelId(Episode.Flood, Difficulty.Easy, 1);
        static readonly LevelId NormalFive = new LevelId(Episode.Flood, Difficulty.Normal, 5);
        const float EasyStartX = 92f, LeaveBagX = 285f, ShelfX = 162f;
        const float NormalFiveStartX = 188f, BesideMomX = 341f, RiverbankX = 76f, BridgeX = 108f;

        static GrownUpActor Mom(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Mom);

        static LevelProp Prop(LevelController c, string key)
        {
            var prop = Array.Find(c.ActiveSetting.ActiveProps, p => p != null && p.key == key);
            Assert.That(prop, Is.Not.Null, c.Level + " has no prop " + key);
            return prop;
        }

        // The bag and the workbook lie on the floor, where they started.
        static void AssertBagOnTheFloor(LevelController c, string when)
        {
            foreach (var key in new[] { "flood_school_bag", "flood_workbook" })
            {
                Assert.That(Prop(c, key).AtStart, Is.True, when + ": " + key + " on the floor");
                Assert.That(Prop(c, key).gameObject.activeInHierarchy, Is.True, when + ": " + key + " shows");
            }
        }

        // The bag and the workbook are on the high shelf: back in the Setting, above where they started, and showing.
        static void AssertBagOnTheShelf(LevelController c, string when)
        {
            foreach (var key in new[] { "flood_school_bag", "flood_workbook" })
            {
                var prop = Prop(c, key);
                Assert.That(prop.AtStart, Is.False, when + ": " + key + " moved");
                Assert.That(prop.transform.parent.GetComponentInParent<StudentActor>(), Is.Null, when + ": " + key + " is out of the hands");
                Assert.That(prop.gameObject.activeInHierarchy, Is.True, when + ": the " + key + " stays visible");
            }
            // The shelf at art row 163 puts the bag's foot at UI y 1080 - 164 * 4.
            Assert.That(((RectTransform)Prop(c, "flood_school_bag").transform).anchoredPosition,
                Is.EqualTo(new Vector2(166f * 4f, 1080f - 164f * 4f)), when);
        }

        [Test]
        public void FloodEasy1AndNormal5_ArePlayable_WithTheirPhases()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.TryGet(EasyOne, out var easy), Is.True);
            Assert.That(easy.choices.Length, Is.EqualTo(2), "an Easy Level shows two Choices");
            Assert.That(easy.StartsFloodEffect || easy.StartsTyphoonEffect || easy.Shakes, Is.False, "Easy 1 is a \"before\" Level");
            Assert.That(library.TryGet(NormalFive, out var normal), Is.True);
            Assert.That(normal.choices.Length, Is.EqualTo(3), "a Normal Level shows three Choices");
            Assert.That(normal.StartsFloodEffect, Is.True, "Normal 5 is a \"during\" Level");
        }

        [UnityTest]
        public IEnumerator FloodEasy1_StartsStill_WithRainInTheWindow_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(EasyOne);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Easy 1 shows the Flood layers");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f), "the Rain shows from the first frame, with no fade-in");
            Assert.That(flood.sky.window.gameObject.activeInHierarchy, Is.True, "Rain in the window");
            Assert.That(flood.water, Is.Null, "no Floodwater");
            Assert.That(c.Student.X, Is.EqualTo(EasyStartX));
            AssertBagOnTheFloor(c, "start");
            Assert.That(Mom(c).CurrentSprite.name, Does.StartWith("mom_reach"), "Mom puts a box up");

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no line before the Action Bar");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "nothing shakes");
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the light rain loop plays");
            Assert.That(AudioManager.HeavyRainPlaying, Is.False, "light, not heavy, Rain");
            Assert.That(AudioManager.WeatherQuiet, Is.True, "quietly, in a \"before\" Level");
        }

        [UnityTest]
        public IEnumerator FloodEasy1_SafeChoice_PutsTheBagUpHigh_AndMomCheers_Boy() => PlayEasyOneSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodEasy1_SafeChoice_PutsTheBagUpHigh_AndMomCheers_Girl() => PlayEasyOneSafe(StudentKind.Girl);

        IEnumerator PlayEasyOneSafe(StudentKind kind)
        {
            yield return StartLevel(EasyOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayEasyOneSafeChoice(c);
        }

        IEnumerator PlayEasyOneSafeChoice(LevelController c)
        {
            Tap(c, "bag_up");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("_carry_"), "the Student carries the bag", 10f);
            Assert.That(Prop(c, "flood_school_bag").transform.parent.GetComponentInParent<StudentActor>(), Is.Not.Null,
                "the bag is in the Student's hands");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("reachup"), "the Student reaches up", 10f);
            Assert.That(c.Student.X, Is.EqualTo(ShelfX));
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 10f);
            AssertBagOnTheShelf(c, "Easy 1 ending");
            Assert.That(Mom(c).CurrentSprite.name, Does.StartWith("mom_happy"), "Mom cheers");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FloodEasy1_LeaveItOnTheFloor_StopsTowardTheSofa_AndTryAgainResetsTheCast()
        {
            yield return StartLevel(EasyOne);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;

            Tap(c, "bag_floor");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);
            Assert.That(c.Student.X, Is.EqualTo(LeaveBagX), "stops toward the sofa");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_wait_"));
            Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait));
            AssertBagOnTheFloor(c, "the stop");

            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((EasyStartX, startY)));
            Assert.That(Mom(c).AtStart, Is.True, "Mom is back at the cabinet");
            AssertBagOnTheFloor(c, "Try Again");
            yield return PlayEasyOneSafeChoice(c);
        }

        [UnityTest]
        public IEnumerator FloodNormal5_TheRainFadesIn_WithNoFloodwater_ThenTheStudentIsSurprised()
        {
            yield return StartLevel(NormalFive);
            var c = Level();
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Normal 5 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(flood.water, Is.Null, "no Floodwater indoors");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the Rain fades in");
            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning: the Caption tells the situation");
                yield return null;
            }
            yield return ActionBarShown(c);
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a flood never shakes the scene");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying, Is.False, "Flood has no Wind");
            Assert.That(c.Student.X, Is.EqualTo(NormalFiveStartX));
            AssertBagOnTheFloor(c, "at the Action Bar");
        }

        [UnityTest]
        public IEnumerator FloodNormal5_SafeChoice_PutsTheBagUp_AndSitsBesideMom_Boy() => PlayNormalFiveSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal5_SafeChoice_PutsTheBagUp_AndSitsBesideMom_Girl() => PlayNormalFiveSafe(StudentKind.Girl);

        IEnumerator PlayNormalFiveSafe(StudentKind kind)
        {
            yield return StartLevel(NormalFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayNormalFiveSafeChoice(c);
        }

        IEnumerator PlayNormalFiveSafeChoice(LevelController c)
        {
            Tap(c, "stay_home");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("reachup"), "the bag goes up", 15f);
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("_sit_"), "the Student sits beside Mom", 15f);
            AssertBagOnTheShelf(c, "Normal 5 sitting");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 10f);
            Assert.That(c.Student.X, Is.EqualTo(BesideMomX));
            Assert.That(Mom(c).AtStart, Is.True, "Mom stays by the sofa");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FloodNormal5_UnsafeChoices_StopBeforeTheClosedDoor_AndTryAgainResetsTheCast()
        {
            yield return StartLevel(NormalFive);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;

            foreach (var (action, stopX) in new[] { ("go_riverbank", RiverbankX), ("go_bridge", BridgeX) })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops inside the room");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces the door");
                Assert.That(c.Student.CurrentSprite.name, Does.Contain("_wait_"), action);
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((NormalFiveStartX, startY)), action);
                Assert.That(Mom(c).AtStart, Is.True, action);
                AssertBagOnTheFloor(c, action + " Try Again");
                Assert.That(c.ActiveSetting.ActiveFlood.sky.opacity.alpha, Is.EqualTo(1f), action + ": the Rain stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            yield return PlayNormalFiveSafeChoice(c);
        }

        // Flood Hard 1 in the home (design H1, Flood Batch 2): a "before" Level. The TV shows the Red Rainfall Warning,
        // heavy Rain falls over the high water outside, and Mom with the Go Bag and Dad wait by the front door.
        static readonly LevelId HardOne = new LevelId(Episode.Flood, Difficulty.Hard, 1);
        const float HardOneStartX = 246f, ByTheDoorX = 83f, SofaX = 324f, ToyX = 389f, PhoneX = 432f;
        const float MomByTheDoorX = 61f, DadByTheDoorX = 36f;

        [Test]
        public void FloodHard1_IsPlayable_AsABeforeLevel_WithFourChoices()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.TryGet(HardOne, out var hard), Is.True);
            Assert.That(hard.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
            Assert.That(hard.StartsFloodEffect || hard.StartsTyphoonEffect || hard.Shakes, Is.False, "Hard 1 is a \"before\" Level");
        }

        [UnityTest]
        public IEnumerator FloodHard1_StartsStill_WithTheTvWarningAndTheHighWater_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardOne);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Hard 1 shows the Flood layers");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f), "the Rain shows from the first frame, with no fade-in");
            Assert.That(flood.sky.window.sprite.name, Does.StartWith("home_window_flood_high"), "the high water in the window");
            Assert.That(flood.water, Is.Null, "no Floodwater indoors");
            var tv = Array.Find(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && i.sprite.name == "home_tv_rainfall_red");
            Assert.That(tv, Is.Not.Null, "the TV shows the Red Rainfall Warning from the first frame");
            Assert.That(c.caption.anchoredPosition.x, Is.EqualTo(112f), "the Caption clears the TV");
            Assert.That(((RectTransform)c.hintButton.transform).anchoredPosition.x, Is.EqualTo(112f), "the Hint follows it");
            Assert.That(c.Student.X, Is.EqualTo(HardOneStartX));
            Assert.That(Mom(c).X, Is.EqualTo(MomByTheDoorX));
            Assert.That(Mom(c).CurrentSprite.name, Does.StartWith("mom_walk_gobag"), "Mom has the Go Bag");
            Assert.That(Dad(c).X, Is.EqualTo(DadByTheDoorX));

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning bubble: the Caption tells what the TV says");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "nothing shakes");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying, Is.False, "Flood has no Wind");
        }

        [UnityTest]
        public IEnumerator FloodHard1_SafeChoice_LeavesWithMomDadAndTheGoBag_Boy() => PlayHardOneSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard1_SafeChoice_LeavesWithMomDadAndTheGoBag_Girl() => PlayHardOneSafe(StudentKind.Girl);

        IEnumerator PlayHardOneSafe(StudentKind kind)
        {
            yield return StartLevel(HardOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardOneSafeChoice(c);
        }

        IEnumerator PlayHardOneSafeChoice(LevelController c)
        {
            Tap(c, "leave_now");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(ByTheDoorX), "the Student stands with Mom and Dad by the door");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That(Mom(c).AtStart && Dad(c).AtStart, Is.True, "Mom and Dad wait by the door");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FloodHard1_UnsafeChoices_StopAwayFromTheDoor_AndTryAgainResetsTheCast_Boy() => PlayHardOneUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard1_UnsafeChoices_StopAwayFromTheDoor_AndTryAgainResetsTheCast_Girl() => PlayHardOneUnsafe(StudentKind.Girl);

        IEnumerator PlayHardOneUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;

            foreach (var (action, stopX, pose) in new[]
                     { ("wait_for_water", SofaX, "_sit_"), ("back_for_toy", ToyX, "_crouch_"), ("finish_game", PhoneX, "_phone_") })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on dry floor");
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action);
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(PropVisible(c, "flood_phone"), Is.EqualTo(action != "finish_game"), action + ": the phone on the floor");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((HardOneStartX, startY)), action);
                Assert.That(Mom(c).AtStart, Is.True, action + ": Mom is back by the door");
                Assert.That(Dad(c).AtStart, Is.True, action + ": Dad is back by the door");
                Assert.That(PropVisible(c, "flood_phone"), Is.True, action + ": the phone is back on the floor");
                Assert.That(c.ActiveSetting.ActiveFlood.sky.opacity.alpha, Is.EqualTo(1f), action + ": the Rain stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            yield return PlayHardOneSafeChoice(c);
        }

        [UnityTest]
        public IEnumerator FloodEasy1_KeepsItsCaptionAndHintCentred()
        {
            yield return StartLevel(EasyOne);
            var c = Level();
            Assert.That(c.caption.anchoredPosition.x, Is.EqualTo(0f));
            Assert.That(((RectTransform)c.hintButton.transform).anchoredPosition.x, Is.EqualTo(0f));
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

        // Flood Normal 4 (design N4) in the schoolyard: heavy Rain, the Dark Sky and the moving Floodwater on the road past
        // the gate fade in, then the Teacher says the Orange warning (TY-14, F4), then the Student is surprised and the
        // Action Bar slides up. Flood Batch 3's places (ArtSource/README-rollout.md, normal-4) as the centre x of the feet.
        static readonly LevelId NormalFour = new LevelId(Episode.Flood, Difficulty.Normal, 4);
        const float N4StartX = 273f, N4DoorwayX = 231f, N4CrossX = 151f, N4WadeX = 173f, N4TeacherX = 211f;

        static GrownUpActor Teacher(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Teacher);

        [UnityTest]
        public IEnumerator FloodNormal4_LayersFadeIn_ThenTheTeachersWarning_ThenTheSurprisedPose_ThenTheActionBar()
        {
            var blips = AudioManager.BlipsPlayed;
            yield return StartLevel(NormalFour);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("schoolyard_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Normal 4 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.water.moving.gameObject.activeInHierarchy, Is.True, "the moving water shows on the road");
            Assert.That(flood.sky.darkSky.gameObject.activeInHierarchy, Is.True, "the Dark Sky shows");
            Assert.That(flood.water.opacity.alpha, Is.LessThan(1f), "the Floodwater fades in");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the Rain and the Dark Sky fade in");
            Assert.That(c.Student.FacingLeft, Is.True, "the Student faces the gate");
            var teacher = Teacher(c);
            Assert.That(teacher, Is.Not.Null, "the Teacher is in the Normal 4 cast");
            Assert.That(teacher.X, Is.EqualTo(N4TeacherX));

            yield return WaitFor(() => teacher.bubble.gameObject.activeSelf, "the Teacher's warning", 8f);
            Assert.That(teacher.bubble.Line, Is.EqualTo(UIStrings.WarningTeacherOrange));
            // The layer clocks count the Level's game time since the start, so they show how long the fade-in took.
            Assert.That(FloodLayers.FadeSeconds, Is.EqualTo(1.5f).Within(0.25f), "the layers fade in over about 1.5 s");
            Assert.That(flood.sky.Elapsed, Is.GreaterThanOrEqualTo(FloodLayers.FadeSeconds), "the fade-in ends before the warning");
            Assert.That(flood.water.Elapsed, Is.GreaterThanOrEqualTo(FloodLayers.FadeSeconds), "the fade-in ends before the warning");
            Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f), "the Rain and the Dark Sky are in before the warning");
            Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f), "the Floodwater is in before the warning");
            Assert.That(AudioManager.BlipsPlayed, Is.GreaterThan(blips), "the warning plays the voice blip");
            Assert.That(c.Student.CurrentSprite.name, Does.Not.Contain("surprised"), "the warning comes before the surprised pose");
            Assert.That(c.actionBar.IsVisible, Is.False, "the warning comes before the Action Bar");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a flood never shakes the scene");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False);
        }

        [UnityTest]
        public IEnumerator FloodNormal4_RipplesStopOnPause_AndContinueOnResume()
        {
            yield return StartLevel(NormalFour);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                seen.Add(water.MovingFrame);
                yield return null;
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "the ripple lines run with the current");
            Assert.That(water.moving.sprite.name, Is.EqualTo("flood_schoolyard_" + water.MovingFrame));

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = water.Elapsed;
            var sprite = water.moving.sprite;
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.EqualTo(elapsed), "Pause stops the moving water");
            Assert.That(water.moving.sprite, Is.SameAs(sprite), "Pause holds the ripple frame");
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "Pause stops the loop");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "Resume continues the loop");
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.GreaterThan(elapsed), "Resume continues the moving water");
            // Four frames make a 0.72 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => water.moving.sprite != sprite, "the ripples run again", 2f);
        }

        [UnityTest]
        public IEnumerator FloodNormal4_SafeChoice_WaitsWithTheTeacherUnderTheRoof_Boy() => PlayNormalFourSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal4_SafeChoice_WaitsWithTheTeacherUnderTheRoof_Girl() => PlayNormalFourSafe(StudentKind.Girl);

        IEnumerator PlayNormalFourSafe(StudentKind kind)
        {
            yield return StartLevel(NormalFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayNormalFourSafeChoice(c);
        }

        IEnumerator PlayNormalFourSafeChoice(LevelController c)
        {
            Tap(c, "wait_teacher");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("_wait_") && c.Student.X == N4DoorwayX,
                "the Student waits under the roof", 15f);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That(c.Student.X, Is.EqualTo(N4DoorwayX), "the Student stands with the Teacher at the doorway");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That(Teacher(c).AtStart, Is.True, "the Teacher stays at the doorway");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Normal 4 is completed");
        }

        [UnityTest]
        public IEnumerator FloodNormal4_UnsafeChoices_StopBeforeTheWater_AndTryAgainReturnsTheStudentAndTheTeacher_Boy() =>
            PlayNormalFourUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal4_UnsafeChoices_StopBeforeTheWater_AndTryAgainReturnsTheStudentAndTheTeacher_Girl() =>
            PlayNormalFourUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalFourUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;
            Assert.That(c.Student.X, Is.EqualTo(N4StartX));

            foreach (var (action, stopX, pose) in new[] { ("cross_water", N4CrossX, "_wait_"), ("shoes_off", N4WadeX, "_crouch_") })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on the dry forecourt");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces the water");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(Teacher(c).AtStart, Is.True, action + ": the Teacher stays at the doorway");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(N4StartX), action);
                Assert.That(c.Student.Y, Is.EqualTo(startY), action);
                Assert.That(c.Student.FacingLeft, Is.True, action + ": back at the start, facing the gate");
                Assert.That(Teacher(c).AtStart, Is.True, action + ": the Teacher is at her start");
                var water = c.ActiveSetting.ActiveFlood.water;
                Assert.That(water.opacity.alpha, Is.EqualTo(1f), action + ": the water stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            yield return PlayNormalFourSafeChoice(c);
        }

        [UnityTest]
        public IEnumerator EarthquakeAndFireSchoolyardLevels_ShowNoFloodCast()
        {
            foreach (var level in new[]
            {
                new LevelId(Episode.Earthquake, Difficulty.Normal, 4), new LevelId(Episode.Earthquake, Difficulty.Hard, 2),
                new LevelId(Episode.Fire, Difficulty.Normal, 3),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("schoolyard_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                Assert.That(c.Student.FacingLeft, Is.False, level.Key + " starts facing right");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Floodwater");
            }
        }

        // Flood Hard 2 (design H2) on the storm street: heavy Rain, the Dark Sky and the moving Floodwater on the low road,
        // with the flooded bridge, fade in; the Student is surprised, then the Action Bar slides up. No one says a warning.
        // Flood Batch 3's places (ArtSource/README-rollout.md, hard-2) as the centre x of the feet.
        static readonly LevelId HardTwo = new LevelId(Episode.Flood, Difficulty.Hard, 2);
        const float H2StartX = 209f, H2EndX = 377f, H2CrossX = 175f, H2BridgeX = 123f, H2BarefootX = 152f;
        const float H2DadStartX = 237f, H2DadEndX = 407f;

        [UnityTest]
        public IEnumerator FloodHard2_LayersFadeIn_ThenTheSurprisedPose_ThenTheActionBar()
        {
            yield return StartLevel(HardTwo);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_storm_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Hard 2 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.warner, Is.Null, "no one says a warning");
            Assert.That(flood.water.moving.gameObject.activeInHierarchy, Is.True, "the moving water shows on the low road");
            Assert.That(flood.sky.darkSky.gameObject.activeInHierarchy, Is.True, "the Dark Sky shows");
            Assert.That(flood.water.opacity.alpha, Is.LessThan(1f), "the Floodwater fades in");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the Rain and the Dark Sky fade in");
            Assert.That(c.Student.FacingLeft, Is.False, "the Student faces right");
            Assert.That(c.Student.X, Is.EqualTo(H2StartX));
            var dad = Dad(c);
            Assert.That(dad, Is.Not.Null, "Dad is in the Hard 2 cast");
            Assert.That(dad.AtStart, Is.True);
            Assert.That(dad.X, Is.EqualTo(H2DadStartX));

            var surprised = false;
            var surprisedAfterFade = true;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                if (c.Student.CurrentSprite.name.Contains("surprised"))
                {
                    surprised = true;
                    surprisedAfterFade &= flood.water.opacity.alpha >= 1f && flood.sky.opacity.alpha >= 1f;
                }
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            Assert.That(surprisedAfterFade, Is.True, "the layers are in before the surprised pose");
            yield return ActionBarShown(c);
            // The storm street never shakes, so it has no shaker.
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, "a flood never shakes the scene");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False);
        }

        [UnityTest]
        public IEnumerator FloodHard2_RipplesStopOnPause_AndContinueOnResume()
        {
            yield return StartLevel(HardTwo);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                seen.Add(water.MovingFrame);
                yield return null;
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "the ripple lines run with the current");
            Assert.That(water.moving.sprite.name, Is.EqualTo("flood_street_storm_" + water.MovingFrame));

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = water.Elapsed;
            var sprite = water.moving.sprite;
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.EqualTo(elapsed), "Pause stops the moving water");
            Assert.That(water.moving.sprite, Is.SameAs(sprite), "Pause holds the ripple frame");
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "Pause stops the loop");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "Resume continues the loop");
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.GreaterThan(elapsed), "Resume continues the moving water");
            // Four frames make a 0.72 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => water.moving.sprite != sprite, "the ripples run again", 2f);
        }

        [UnityTest]
        public IEnumerator FloodHard2_SafeChoice_TakesTheHighRoadWithDad_Boy() => PlayHardTwoSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard2_SafeChoice_TakesTheHighRoadWithDad_Girl() => PlayHardTwoSafe(StudentKind.Girl);

        IEnumerator PlayHardTwoSafe(StudentKind kind)
        {
            yield return StartLevel(HardTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardTwoSafeChoice(c);
        }

        IEnumerator PlayHardTwoSafeChoice(LevelController c)
        {
            Tap(c, "high_road");
            var dad = Dad(c);
            yield return WaitFor(() => dad.IsWalking, "Dad walks with the Student", 10f);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That(c.Student.X, Is.EqualTo(H2EndX), "the Student stands on the high road by the route sign");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That(dad.IsWalking, Is.False);
            Assert.That(dad.X, Is.EqualTo(H2DadEndX), "Dad stands beside the Student");
            Assert.That(dad.Pose, Is.EqualTo(GrownUpPose.Idle), "dad_idle at the ending");
            Assert.That(dad.FacingLeft, Is.False, "Dad faces right");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 2 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard2_UnsafeChoices_StopOnThePavement_AndTryAgainReturnsTheStudentAndDad_Boy() =>
            PlayHardTwoUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard2_UnsafeChoices_StopOnThePavement_AndTryAgainReturnsTheStudentAndDad_Girl() =>
            PlayHardTwoUnsafe(StudentKind.Girl);

        IEnumerator PlayHardTwoUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var startY = c.Student.Y;
            Assert.That(c.Student.X, Is.EqualTo(H2StartX));

            foreach (var (action, stopX, pose) in new[]
            {
                ("cross_water", H2CrossX, "_wait_"), ("flooded_bridge", H2BridgeX, "_reach_"), ("wade_barefoot", H2BarefootX, "_crouch_"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on the near pavement");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces the water");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(Dad(c).AtStart, Is.True, action + ": Dad waits at his start");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(H2StartX), action);
                Assert.That(c.Student.Y, Is.EqualTo(startY), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                Assert.That(Dad(c).AtStart, Is.True, action + ": Dad is at his start");
                var water = c.ActiveSetting.ActiveFlood.water;
                Assert.That(water.opacity.alpha, Is.EqualTo(1f), action + ": the water stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            yield return PlayHardTwoSafeChoice(c);
        }

        // Flood Hard 3 (design H3) on the creek: the rain has stopped, so no Rain and no Dark Sky. The creek's moving water
        // runs at its full extent from the first frame, the Student is surprised, then the Action Bar slides up. No one
        // says a warning, and nothing shakes. Flood Batch 4's places (ArtSource/README-rollout.md) as the centre x of the
        // feet, and the height above the floor line at row 230.
        static readonly LevelId HardThree = new LevelId(Episode.Flood, Difficulty.Hard, 3);
        const float H3StartX = 177f, H3StartY = 230f - 227f, H3EndX = 332f, H3EndY = 230f - 188f;
        const float H3SwimX = 109f, H3FishX = 144f, H3StonesX = 84f, H3MomX = 352f, H3MomY = 230f - 180f;

        [UnityTest]
        public IEnumerator FloodHard3_TheCreekRunsFromTheStart_ThenTheSurprisedPose_ThenTheActionBar()
        {
            yield return StartLevel(HardThree);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("creek_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Hard 3 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.warner, Is.Null, "no one says a warning");
            Assert.That(flood.sky, Is.Null, "the rain has stopped: no Rain and no Dark Sky");
            Assert.That(flood.water.moving.gameObject.activeInHierarchy, Is.True, "the creek water shows");
            Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f), "the creek runs at its full extent from the first frame");
            Assert.That(c.Student.FacingLeft, Is.False, "the Student faces right");
            Assert.That(c.Student.X, Is.EqualTo(H3StartX));
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Hard 3 cast");
            Assert.That(mom.AtStart, Is.True);
            Assert.That((mom.X, mom.FacingLeft), Is.EqualTo((H3MomX, true)), "Mom waits on the path, facing left");
            Assert.That(PropVisible(c, "creek_stones"), Is.True, "the stones lie on the bank");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f));
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the creek never shakes");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False,
                "no rain loop: the rain has stopped");
            Assert.That(mom.bubble == null || string.IsNullOrEmpty(mom.bubble.Line), Is.True, "no warning bubble");
        }

        [UnityTest]
        public IEnumerator FloodHard3_RipplesStopOnPause_AndContinueOnResume()
        {
            yield return StartLevel(HardThree);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                seen.Add(water.MovingFrame);
                yield return null;
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "the ripple lines run with the current");
            Assert.That(water.moving.sprite.name, Is.EqualTo("creek_water_" + water.MovingFrame));

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = water.Elapsed;
            var sprite = water.moving.sprite;
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.EqualTo(elapsed), "Pause stops the creek");
            Assert.That(water.moving.sprite, Is.SameAs(sprite), "Pause holds the ripple frame");

            c.resumeButton.onClick.Invoke();
            // Four frames make a 0.72 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => water.moving.sprite != sprite, "the ripples run again", 2f);
            Assert.That(water.Elapsed, Is.GreaterThan(elapsed), "Resume continues the creek");
            Assert.That(water.opacity.alpha, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator FloodHard3_SafeChoice_WalksHomeToMom_Boy() => PlayHardThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard3_SafeChoice_WalksHomeToMom_Girl() => PlayHardThreeSafe(StudentKind.Girl);

        IEnumerator PlayHardThreeSafe(StudentKind kind)
        {
            yield return StartLevel(HardThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardThreeSafeChoice(c);
        }

        IEnumerator PlayHardThreeSafeChoice(LevelController c)
        {
            Tap(c, "walk_home");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks up the path", 10f);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H3EndX, H3EndY)), "the Student stands beside Mom on the path");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            var mom = Mom(c);
            Assert.That(mom.AtStart, Is.True, "Mom waits where she stood");
            Assert.That((mom.X, mom.Y, mom.FacingLeft), Is.EqualTo((H3MomX, H3MomY, true)));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 3 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard3_UnsafeChoices_StopOnDryGround_AndTryAgainReturnsTheStudentAndMom_Boy() =>
            PlayHardThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard3_UnsafeChoices_StopOnDryGround_AndTryAgainReturnsTheStudentAndMom_Girl() =>
            PlayHardThreeUnsafe(StudentKind.Girl);

        IEnumerator PlayHardThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H3StartX, H3StartY)));

            foreach (var (action, stopX, stopY, pose) in new[]
            {
                ("swim_creek", H3SwimX, 230f - 222f, "_wait_"), ("fish_edge", H3FishX, 230f - 217f, "_crouch_"),
                ("throw_stones", H3StonesX, 230f - 232f, "_reach_"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops on dry ground, well back from the bank");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces the creek");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(Mom(c).AtStart, Is.True, action + ": Mom waits at her start");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H3StartX, H3StartY)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                var mom = Mom(c);
                Assert.That(mom.AtStart, Is.True, action + ": Mom is at her start");
                Assert.That((mom.X, mom.Y, mom.FacingLeft), Is.EqualTo((H3MomX, H3MomY, true)), action);
                Assert.That(c.ActiveSetting.ActiveFlood.water.opacity.alpha, Is.EqualTo(1f), action + ": the creek still runs");
            }
            yield return PlayHardThreeSafeChoice(c);
        }

        // Flood Hard 4 (design H4) at the evacuation area: the Student's feet got wet on the way. There is no Rain, no Dark
        // Sky and no Floodwater, so with no layer to fade in the Student is surprised and the Action Bar slides up. Flood
        // Batch 6's places (ArtSource/README-rollout.md) as the centre x of the feet, and the height above the floor line.
        static readonly LevelId HardFour = new LevelId(Episode.Flood, Difficulty.Hard, 4);
        const float H4StartX = 224f, H4StartY = 230f - 232f, H4WashX = 278f, H4WashY = 230f - 231f;
        const float H4CallX = 145f, H4CallY = 230f - 235f, H4MomX = 118f, H4MomY = 230f - 236f;
        const float H4ShirtX = 235f, H4ShirtY = 230f - 232f, H4PlayX = 357f, H4PlayY = 230f - 232f;
        const float H4DryX = 205f, H4DryY = 230f - 237f;

        static void AssertHardFourCastAtStart(LevelController c, string when)
        {
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, when + ": Mom is in the Hard 4 cast");
            Assert.That(mom.AtStart, Is.True, when + ": Mom is at her start");
            Assert.That((mom.X, mom.Y, mom.FacingLeft), Is.EqualTo((H4MomX, H4MomY, false)), when + ": Mom sits on the mat, facing right");
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_sit"), when + ": Mom sits");
            Assert.That(PropVisible(c, "evacuation_area_basin"), Is.True, when + ": the basin");
            Assert.That(PropVisible(c, "evacuation_area_dipper"), Is.True, when + ": the stored dipper");
            Assert.That(Prop(c, "evacuation_area_dipper").AtStart, Is.True, when + ": the dipper is in its place");
        }

        [UnityTest]
        public IEnumerator FloodHard4_NoLayerFadesIn_ThenTheSurprisedPose_ThenTheActionBar()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("evacuation_area_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Hard 4 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.sky, Is.Null, "no Rain and no Dark Sky");
            Assert.That(flood.water, Is.Null, "no Floodwater");
            Assert.That(flood.warner, Is.Null, "no one says a warning");
            foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                Assert.That(layers.gameObject.activeInHierarchy, Is.False, "no Floodwater shows");
            foreach (var layers in c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true))
                Assert.That(layers.gameObject.activeInHierarchy, Is.False, "no Rain or Dark Sky shows");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H4StartX, H4StartY)));
            Assert.That(c.Student.FacingLeft, Is.False, "the Student faces right");
            AssertHardFourCastAtStart(c, "the start");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the evacuation area never shakes");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False,
                "no rain loop");
            Assert.That(Mom(c).bubble == null || string.IsNullOrEmpty(Mom(c).bubble.Line), Is.True, "no warning bubble");
        }

        [UnityTest]
        public IEnumerator FloodHard4_SafeChoice_WashesWithCleanWater_AndTellsMom_Boy() => PlayHardFourSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard4_SafeChoice_WashesWithCleanWater_AndTellsMom_Girl() => PlayHardFourSafe(StudentKind.Girl);

        IEnumerator PlayHardFourSafe(StudentKind kind)
        {
            yield return StartLevel(HardFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardFourSafeChoice(c, kind);
        }

        IEnumerator PlayHardFourSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            Tap(c, "wash_feet");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks to the basin", 10f);
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "wash_"), "the wash", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H4WashX, H4WashY)), "the Student washes beside the basin");
            Assert.That(c.Student.FacingLeft, Is.False, "the wash faces the basin");
            Assert.That(PropVisible(c, "evacuation_area_dipper"), Is.False, "the Student holds the dipper");
            var frames = new System.Collections.Generic.HashSet<string>();
            var changes = 0;
            var last = c.Student.CurrentSprite.name;
            while (c.Student.CurrentSprite.name.StartsWith(prefix + "wash_"))
            {
                var name = c.Student.CurrentSprite.name;
                frames.Add(name);
                if (name != last) changes++;
                last = name;
                Assert.That(PropVisible(c, "evacuation_area_dipper"), Is.False, "the dipper stays in the Student's hand");
                yield return null;
            }
            Assert.That(frames, Is.EquivalentTo(new[] { prefix + "wash_0", prefix + "wash_1" }), "both wash frames play");
            Assert.That(changes, Is.GreaterThanOrEqualTo(2), "the wash frames alternate");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutMomFeetWet, UIStrings.ActOutMomFeetWet, 15f);
            Assert.That(PropVisible(c, "evacuation_area_dipper"), Is.True, "the dipper is back in its place");
            Assert.That(Prop(c, "evacuation_area_dipper").AtStart, Is.True);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H4CallX, H4CallY)), "the Student tells Mom beside her");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_call_"));
            Assert.That(c.Student.FacingLeft, Is.True, "the call faces Mom");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H4CallX, H4CallY)), "the ending beside Mom");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            AssertHardFourCastAtStart(c, "the ending");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 4 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard4_UnsafeChoices_Stop_AndTryAgainReturnsTheStudentMomAndTheDipper_Boy() =>
            PlayHardFourUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard4_UnsafeChoices_Stop_AndTryAgainReturnsTheStudentMomAndTheDipper_Girl() =>
            PlayHardFourUnsafe(StudentKind.Girl);

        IEnumerator PlayHardFourUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardFour, kind);
            var c = Level();
            yield return ActionBarShown(c);

            foreach (var (action, stopX, stopY, pose) in new[]
            {
                ("wipe_shirt", H4ShirtX, H4ShirtY, "_crouch_"), ("keep_playing", H4PlayX, H4PlayY, "_wait_"),
                ("let_dry", H4DryX, H4DryY, "_sit_"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops at its Batch 6 place");
                Assert.That(c.Student.FacingLeft, Is.False, action + " faces right");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                AssertHardFourCastAtStart(c, action);
                // No Unsafe Act-out moves the dipper, so hide it here as the wash does: Try Again must bring it back.
                Prop(c, "evacuation_area_dipper").Hide();
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H4StartX, H4StartY)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                AssertHardFourCastAtStart(c, action + ", Try Again");
            }
            yield return PlayHardFourSafeChoice(c, kind);
        }

        // Earthquake Hard 7 and Typhoon Hard 5 play in the evacuation area as before, with no Flood cast.
        [UnityTest]
        public IEnumerator EarthquakeAndTyphoonEvacuationAreaLevels_ShowNoFloodCast()
        {
            foreach (var (level, x) in new[]
            {
                (new LevelId(Episode.Earthquake, Difficulty.Hard, 7), 228f), (new LevelId(Episode.Typhoon, Difficulty.Hard, 5), 185f),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("evacuation_area_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                Assert.That(c.Student.X, Is.EqualTo(x), level.Key);
                Assert.That(c.Student.FacingLeft, Is.False, level.Key + " starts facing right");
                var floodCast = c.ActiveSetting.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Flood Hard 4 Cast");
                Assert.That(floodCast, Is.Not.Null, "evacuation_area has the Flood Hard 4 cast");
                Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Flood cast");
                Assert.That(Array.Exists(c.ActiveSetting.ActiveProps, p => p != null && p.key.StartsWith("evacuation_area_basin")),
                    Is.False, level.Key + " has no basin");
                yield return ActionBarShown(c);
            }
        }

        // Flood Hard 5 (design H5, wet bread) and Hard 6 (design H6, power after the flood) in home_after: "after" Levels.
        // There is no Rain, no Dark Sky and no Floodwater, and no Flood effect: the mud shows from the first frame, nothing
        // fades in, nobody is surprised, and the Action Bar slides up after 1 second. Flood Batch 6's places
        // (ArtSource/README-rollout.md), as the centre x of the feet and the height above the floor line; the Switch stop is
        // at x 193 (user, 2026-12-10).
        static readonly LevelId HardFive = new LevelId(Episode.Flood, Difficulty.Hard, 5);
        static readonly LevelId HardSix = new LevelId(Episode.Flood, Difficulty.Hard, 6);
        const float H5StartX = 354f, H5StartY = 230f - 233f, H5CrouchX = 374f, H5CrouchY = 230f - 232f;
        const float H5ReachX = 302f, H5ReachY = 230f - 232f, H5EndX = 305f, H5EndY = 230f - 232f;
        const float H5EatX = 377f, H5EatY = 230f - 233f, H5WipeX = 364f, H5WipeY = 230f - 232f;
        const float H5CatX = 115f, H5CatY = 230f - 235f, H5MomX = 280f, H5MomY = 230f - 230f;
        const float H6StartX = 236f, H6StartY = 230f - 233f, H6SitX = 338f, H6SitY = 230f - 223f;
        const float H6EndX = 340f, H6EndY = 230f - 227f, H6MomX = 314f, H6MomY = 230f - 220f;
        const float H6TvX = 136f, H6TvY = 230f - 229f, H6FanX = 125f, H6FanY = 230f - 236f;
        const float H6SwitchX = 193f, H6SwitchY = 230f - 231f;

        // A PropPlace place: the bottom-left corner in UI units of a prop h art pixels tall with its top left at (x,y).
        static Vector2 ArtPlace(float x, float y, float h) => new Vector2(x * 4f, 1080f - y * 4f - h * 4f);

        static readonly Vector2 BreadAtStart = ArtPlace(380f, 221f, 13f);
        static readonly Vector2 BreadHandedOver = ArtPlace(302f - 24f, 232f - 32f, 13f);
        static readonly Vector2 BreadMomHolds = ArtPlace(286f, 204f, 13f);
        static readonly Vector2 BreadEatStop = ArtPlace(377f - 2f, 233f - 32f, 13f);
        static readonly Vector2 BreadWipeLift = ArtPlace(364f + 5f, 232f - 12f, 13f);

        static Vector2 Place(LevelProp prop) => ((RectTransform)prop.transform).anchoredPosition;

        static void AssertMomAtStart(LevelController c, float x, float y, string sprite, string when)
        {
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, when + ": Mom is in the cast");
            Assert.That(mom.AtStart, Is.True, when + ": Mom is at her start");
            Assert.That((mom.X, mom.Y, mom.FacingLeft), Is.EqualTo((x, y, false)), when + ": Mom faces right at her place");
            Assert.That(mom.CurrentSprite.name, Does.StartWith(sprite), when);
        }

        // The TV painted into the room is the only TV: no TV picture shows, so it stays off.
        static void AssertTvOff(LevelController c, string when)
        {
            foreach (var image in c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (image.sprite != null && image.sprite.name.StartsWith("home_tv"))
                    Assert.That(image.gameObject.activeInHierarchy, Is.False, when + ": the TV stays off");
        }

        static void AssertHardSixPowerOff(LevelController c, string when)
        {
            AssertTvOff(c, when);
            foreach (var key in new[] { "home_switch_box", "home_outlet_low", "home_fan_off" })
            {
                Assert.That(PropVisible(c, key), Is.True, when + ": " + key);
                Assert.That(Prop(c, key).AtStart, Is.True, when + ": " + key + " is untouched");
            }
            Assert.That(Prop(c, "home_fan_off").image.sprite.name, Is.EqualTo("home_fan_0"), when + ": the fan is still");
        }

        [UnityTest]
        public IEnumerator FloodHard5And6_StartStill_WithTheMud_ThenTheActionBarAfterOneSecond()
        {
            foreach (var (level, x, y, momX, momY, momSprite) in new[]
            {
                (HardFive, H5StartX, H5StartY, H5MomX, H5MomY, "mom_idle"), (HardSix, H6StartX, H6StartY, H6MomX, H6MomY, "mom_sit"),
            })
            {
                yield return StartLevel(level);
                var started = Time.unscaledTime;
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("home_after_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key + " starts no Flood effect");
                Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
                Assert.That(c.ActiveSetting.ActiveFire, Is.Null, level.Key);
                Assert.That(c.ActiveSetting.shaker, Is.Null, "home_after never shakes");
                Assert.That(PropVisible(c, "home_after_mud"), Is.True, level.Key + ": the mud shows from the first frame");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + ": no Floodwater shows");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + ": no Rain or Dark Sky shows");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((x, y)), level.Key);
                Assert.That(c.Student.FacingLeft, Is.False, level.Key + ": the Student faces right");
                AssertMomAtStart(c, momX, momY, momSprite, level.Key + " start");
                AssertTvOff(c, level.Key + " start");

                var surprised = false;
                for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
                {
                    surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                    yield return null;
                }
                Assert.That(surprised, Is.False, level.Key + ": an \"after\" Level starts still");
                // As in Typhoon: the Action Bar waits 1 second (0.9 at the test play speed), and comes within 3.
                Assert.That(Time.unscaledTime - started, Is.InRange(0.9f / TestPlaySpeed.Value, 3f),
                    level.Key + ": the Action Bar after 1 second");
                yield return ActionBarShown(c);
                Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False,
                    level.Key + ": no rain loop");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((x, y)), level.Key + ": the Student stays at the start");
            }
        }

        [UnityTest]
        public IEnumerator FloodHard5_SafeChoice_GivesTheWetBreadToMom_Boy() => PlayHardFiveSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard5_SafeChoice_GivesTheWetBreadToMom_Girl() => PlayHardFiveSafe(StudentKind.Girl);

        IEnumerator PlayHardFiveSafe(StudentKind kind)
        {
            yield return StartLevel(HardFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardFiveSafeChoice(c, kind);
        }

        IEnumerator PlayHardFiveSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            var bread = Prop(c, "home_after_bread");
            Assert.That(bread.AtStart, Is.True, "the bread is on the floor");
            Tap(c, "give_bread");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "crouch_"), "the crouch by the bread", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H5CrouchX, H5CrouchY)), "the Student crouches by the bread");
            yield return WaitFor(() => bread.transform.IsChildOf(c.Student.transform), "the Student picks up the bread", 10f);
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "carry_") && c.Student.X < H5CrouchX,
                "the carry to Mom", 10f);
            Assert.That(c.Student.FacingLeft, Is.True, "the carry faces Mom");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutMomBreadWet, UIStrings.ActOutMomBreadWet, 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H5ReachX, H5ReachY)), "the Student hands the bread to Mom");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "reach_"));
            Assert.That(c.Student.FacingLeft, Is.True, "the reach faces Mom");
            Assert.That(bread.transform.IsChildOf(c.Student.transform), Is.False, "the bread is handed over");
            Assert.That(Place(bread), Is.EqualTo(BreadHandedOver), "the bread at the handoff");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H5EndX, H5EndY)), "the ending beside Mom");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That(Place(bread), Is.EqualTo(BreadMomHolds), "Mom holds the bread");
            Assert.That(bread.gameObject.activeInHierarchy, Is.True);
            AssertMomAtStart(c, H5MomX, H5MomY, "mom_idle", "the ending");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 5 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard5_UnsafeChoices_Stop_AndTryAgainReturnsTheStudentMomAndTheBread_Boy() =>
            PlayHardFiveUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard5_UnsafeChoices_Stop_AndTryAgainReturnsTheStudentMomAndTheBread_Girl() =>
            PlayHardFiveUnsafe(StudentKind.Girl);

        IEnumerator PlayHardFiveUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var bread = Prop(c, "home_after_bread");

            foreach (var (action, stopX, stopY, pose, left) in new[]
            {
                ("eat_bread", H5EatX, H5EatY, "_carry_", false), ("wipe_bread", H5WipeX, H5WipeY, "_crouch_", false),
                ("feed_cat", H5CatX, H5CatY, "_carry_", true),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops at its Batch 6 place");
                Assert.That(c.Student.FacingLeft, Is.EqualTo(left), action + " facing");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                AssertMomAtStart(c, H5MomX, H5MomY, "mom_idle", action);
                Assert.That(bread.gameObject.activeInHierarchy, Is.True, action + ": the bread stays in view");
                Assert.That(bread.AtStart, Is.False, action + ": the bread was picked up");
                if (action == "eat_bread")
                    Assert.That(Place(bread), Is.EqualTo(BreadEatStop), "Eat stops with the bread in hand, not eaten");
                if (action == "wipe_bread")
                    Assert.That(Place(bread), Is.EqualTo(BreadWipeLift), "Wipe stops before wiping");
                if (action == "feed_cat")
                    Assert.That(bread.transform.IsChildOf(c.Student.transform), Is.True, "the bread is still in hand");
                // No Unsafe Act-out moves Mom, so move her here: Try Again must bring her back.
                Mom(c).PlaceAt(H5MomX + 20f, H5MomY);
                Mom(c).Face(true);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H5StartX, H5StartY)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                AssertMomAtStart(c, H5MomX, H5MomY, "mom_idle", action + ", Try Again");
                yield return WaitFor(() => bread.AtStart, action + ": the bread back on the floor", 5f);
                Assert.That(Place(bread), Is.EqualTo(BreadAtStart), action + ", Try Again");
                Assert.That(bread.transform.IsChildOf(c.Student.transform), Is.False, action + ", Try Again");
            }
            yield return PlayHardFiveSafeChoice(c, kind);
        }

        [UnityTest]
        public IEnumerator FloodHard6_SafeChoice_WaitsWithMomForTheElectrician_Boy() => PlayHardSixSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard6_SafeChoice_WaitsWithMomForTheElectrician_Girl() => PlayHardSixSafe(StudentKind.Girl);

        IEnumerator PlayHardSixSafe(StudentKind kind)
        {
            yield return StartLevel(HardSix, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardSixSafeChoice(c, kind);
        }

        IEnumerator PlayHardSixSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            Tap(c, "wait_electrician");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "sit_"), "sitting beside Mom", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H6SitX, H6SitY)), "the Student sits beside Mom");
            AssertHardSixPowerOff(c, "the wait");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H6EndX, H6EndY)), "the ending beside Mom");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            AssertMomAtStart(c, H6MomX, H6MomY, "mom_sit", "the ending");
            AssertHardSixPowerOff(c, "the ending");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 6 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard6_UnsafeChoices_StopShort_AndTryAgainReturnsTheStudentAndMom_Boy() =>
            PlayHardSixUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard6_UnsafeChoices_StopShort_AndTryAgainReturnsTheStudentAndMom_Girl() =>
            PlayHardSixUnsafe(StudentKind.Girl);

        IEnumerator PlayHardSixUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardSix, kind);
            var c = Level();
            yield return ActionBarShown(c);

            foreach (var (action, stopX, stopY, pose) in new[]
            {
                ("tv_on", H6TvX, H6TvY, "_reach_"), ("plug_fan", H6FanX, H6FanY, "_reach_"),
                ("flip_switch", H6SwitchX, H6SwitchY, "_reachup_"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops short");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces left");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                AssertMomAtStart(c, H6MomX, H6MomY, "mom_sit", action);
                AssertHardSixPowerOff(c, action);
                // No Unsafe Act-out moves the fan, so hide it here: Try Again must bring it back.
                Prop(c, "home_fan_off").Hide();
                // No Unsafe Act-out moves Mom either: move her and stand her up, so Try Again must return her.
                Mom(c).PlaceAt(H6MomX - 20f, H6MomY);
                Mom(c).Play(GrownUpPose.Idle);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H6StartX, H6StartY)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                AssertMomAtStart(c, H6MomX, H6MomY, "mom_sit", action + ", Try Again");
                yield return WaitFor(() => Prop(c, "home_fan_off").AtStart, action + ": the fan back in its place", 5f);
                AssertHardSixPowerOff(c, action + ", Try Again");
            }
            yield return PlayHardSixSafeChoice(c, kind);
        }

        // Earthquake Hard 5 and Hard 6 play in home_after as before, with no Flood cast: no mud, no bread, no cat and no
        // Flood Mom. No Typhoon Level uses home_after.
        [UnityTest]
        public IEnumerator EarthquakeHomeAfterLevels_ShowNoFloodCast()
        {
            foreach (var level in new[] { new LevelId(Episode.Earthquake, Difficulty.Hard, 5), new LevelId(Episode.Earthquake, Difficulty.Hard, 6) })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("home_after_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                Assert.That(c.Student.X, Is.EqualTo(286f), level.Key);
                foreach (var name in new[] { "Flood Hard 5 Cast", "Flood Hard 5 Front", "Flood Hard 6 Cast" })
                {
                    var cast = c.ActiveSetting.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
                    Assert.That(cast, Is.Not.Null, "home_after has " + name);
                    Assert.That(cast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no " + name);
                }
                Assert.That(Array.Exists(c.ActiveSetting.ActiveProps, p => p != null
                    && (p.key.StartsWith("home_after_mud") || p.key.StartsWith("home_after_bread") || p.key == "street_cat")),
                    Is.False, level.Key + " has no mud, bread or cat");
                yield return ActionBarShown(c);
            }
        }

        // Typhoon Hard 1 and Hard 6 play on the same street as before, with no Flood cast.
        [UnityTest]
        public IEnumerator TyphoonStreetStormLevels_ShowNoFloodCast()
        {
            foreach (var (level, x) in new[]
            {
                (new LevelId(Episode.Typhoon, Difficulty.Hard, 1), 210f), (new LevelId(Episode.Typhoon, Difficulty.Hard, 6), 128f),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("street_storm_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Not.Null, level.Key);
                Assert.That(c.Student.X, Is.EqualTo(x), level.Key);
                Assert.That(c.Student.FacingLeft, Is.False, level.Key + " starts facing right");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Floodwater");
                var floodCast = c.ActiveSetting.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Flood Hard 2 Cast");
                Assert.That(floodCast, Is.Not.Null, "street_storm has the Flood Hard 2 cast");
                Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Flood cast");
                yield return ActionBarShown(c);
            }
        }

        // Flood Normal 1 (design N1) in the yard: heavy Rain, the Dark Sky and the still Floodwater with the floating ball fade
        // in, then the Student is surprised and the Action Bar slides up. Nobody speaks before the Choices. Flood Batch 3's
        // places (ArtSource/README-rollout.md, normal-1) as the centre x of the feet; the Student's feet are on row 231 and
        // Mom's on row 226.
        static readonly LevelId NormalOne = new LevelId(Episode.Flood, Difficulty.Normal, 1);
        const float N1StartX = 135f, N1CallX = 117f, N1WadeX = 186f, N1SplashX = 163f, N1Y = 230f - 231f;
        const float N1MomStartX = -18f, N1MomEndX = 89f, N1MomY = 230f - 226f;

        static SpriteAnimator Ball(LevelController c)
        {
            var ball = c.ActiveSetting.ActiveFlood.water.GetComponentsInChildren<SpriteAnimator>(true).SingleOrDefault();
            Assert.That(ball, Is.Not.Null, "the ball floats on the still Floodwater");
            return ball;
        }

        [UnityTest]
        public IEnumerator FloodNormal1_LayersFadeIn_ThenTheSurprisedPose_ThenTheActionBar()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Normal 1 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.water.still.gameObject.activeInHierarchy, Is.True, "the still Floodwater shows");
            Assert.That(Ball(c).gameObject.activeInHierarchy, Is.True, "the ball shows on the water");
            Assert.That(flood.sky.darkSky.gameObject.activeInHierarchy, Is.True, "the Dark Sky shows");
            Assert.That(flood.water.opacity.alpha, Is.LessThan(1f), "the Floodwater and the ball fade in");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the Rain and the Dark Sky fade in");
            Assert.That((c.Student.X, c.Student.Y, c.Student.FacingLeft), Is.EqualTo((N1StartX, N1Y, false)),
                "the Student starts at (135,231) facing right");
            Assert.That((Mom(c).X, Mom(c).Y), Is.EqualTo((N1MomStartX, N1MomY)), "Mom waits off-screen left");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                if (c.Student.CurrentSprite.name.Contains("surprised"))
                {
                    if (!surprised)
                    {
                        Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f), "the Floodwater is in before the surprised pose");
                        Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f), "the Rain is in before the surprised pose");
                        Assert.That(flood.water.Elapsed, Is.GreaterThanOrEqualTo(FloodLayers.FadeSeconds));
                    }
                    surprised = true;
                }
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning: the Caption tells the situation");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(FloodLayers.FadeSeconds, Is.EqualTo(1.5f).Within(0.25f), "the layers fade in over about 1.5 s");
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the yard never shakes");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False);
            Assert.That(flood.water.still.sprite.name, Does.StartWith("flood_yard_"));
        }

        [UnityTest]
        public IEnumerator FloodNormal1_StillWaterAndBallStopOnPause_AndContinueOnResume()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var ball = Ball(c).GetComponent<UnityEngine.UI.Image>();
            var seen = new System.Collections.Generic.HashSet<int>();
            var balls = new System.Collections.Generic.HashSet<string>();
            for (var t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                seen.Add(water.StillFrame);
                balls.Add(ball.sprite.name);
                yield return null;
            }
            Assert.That(seen.Count, Is.EqualTo(2), "the still water shows both sheen frames");
            Assert.That(balls, Is.EquivalentTo(new[] { "flood_ball_0", "flood_ball_1" }), "the ball bobs on its two frames");
            Assert.That(water.still.sprite.name, Is.EqualTo("flood_yard_" + water.StillFrame));

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = water.Elapsed;
            var sprite = water.still.sprite;
            var ballSprite = ball.sprite;
            yield return Wait(0.9f);
            Assert.That(water.Elapsed, Is.EqualTo(elapsed), "Pause stops the still water");
            Assert.That(water.still.sprite, Is.SameAs(sprite), "Pause holds the sheen frame");
            Assert.That(ball.sprite, Is.SameAs(ballSprite), "Pause holds the ball's frame");
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "Pause stops the loop");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "Resume continues the loop");
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.GreaterThan(elapsed), "Resume continues the still water");
            // Two frames make a 0.8 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => water.still.sprite != sprite, "the sheen runs again", 2f);
            yield return WaitFor(() => ball.sprite != ballSprite, "the ball bobs again", 2f);
        }

        [UnityTest]
        public IEnumerator FloodNormal1_SafeChoice_CallsMom_WhoWalksIn_Boy() => PlayNormalOneSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal1_SafeChoice_CallsMom_WhoWalksIn_Girl() => PlayNormalOneSafe(StudentKind.Girl);

        IEnumerator PlayNormalOneSafe(StudentKind kind)
        {
            yield return StartLevel(NormalOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);
            Tap(c, "leave_ball");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutMomMyBall && c.Student.bubble.gameObject.activeSelf,
                "Mom, my ball!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_call_"), "the line is said in the call");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N1CallX, N1Y)), "the Student turned away from the water");
            Assert.That(c.Student.FacingLeft, Is.True, "the call faces left, toward Mom");
            Assert.That(mom.X, Is.EqualTo(N1MomStartX), "Mom comes only after the call");

            yield return WaitFor(() => mom.IsWalking, "Mom walks in", 10f);
            Assert.That(mom.FacingLeft, Is.False, "Mom walks in facing right");
            yield return WaitFor(() => mom.X == N1MomEndX && !mom.IsWalking, "Mom joins the Student", 15f);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N1CallX, N1Y)), "the ending beside Mom");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That((mom.X, mom.Y, mom.FacingLeft), Is.EqualTo((N1MomEndX, N1MomY, false)), "Mom stands at (89,226) facing right");
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_idle"));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Normal 1 is completed");
        }

        [UnityTest]
        public IEnumerator FloodNormal1_UnsafeChoices_StopOnTheGrass_AndTryAgainReturnsTheStudentAndMom_Boy() =>
            PlayNormalOneUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal1_UnsafeChoices_StopOnTheGrass_AndTryAgainReturnsTheStudentAndMom_Girl() =>
            PlayNormalOneUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalOneUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var ball = Ball(c);
            var ballPlace = ((RectTransform)ball.transform).anchoredPosition;

            foreach (var (action, stopX, pose) in new[] { ("wade_ball", N1WadeX, "_reach_"), ("splash_water", N1SplashX, "_wait_") })
            {
                Tap(c, action);
                // Splash starts with a run (a fast walk, as there is no Run pose); Wade walks. The speed is averaged over
                // 0.15 s of game time so frame timing does not count.
                var fastest = 0f;
                float windowDistance = 0f, windowSeconds = 0f, lastX = c.Student.X;
                while (!c.feedbackPanel.IsVisible)
                {
                    windowDistance += Mathf.Abs(c.Student.X - lastX);
                    windowSeconds += Time.deltaTime;
                    lastX = c.Student.X;
                    if (windowSeconds >= 0.15f)
                    {
                        fastest = Mathf.Max(fastest, windowDistance / windowSeconds);
                        windowDistance = windowSeconds = 0f;
                    }
                    yield return null;
                }
                if (action == "splash_water")
                    Assert.That(fastest, Is.GreaterThan(PoseActor.WalkSpeed + 10f), "Splash starts with a run, faster than a walk");
                else
                    Assert.That(fastest, Is.LessThanOrEqualTo(PoseActor.WalkSpeed + 5f), "Wade walks");
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain(pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, N1Y)), action + " stops on the grass");
                Assert.That(c.Student.FacingLeft, Is.False, action + " faces the water");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(Mom(c).AtStart, Is.True, action + ": Mom stays off-screen");

                // No Unsafe Act-out moves Mom, so move her here: Try Again must bring her back.
                Mom(c).PlaceAt(60f, N1MomY);
                Mom(c).Play(GrownUpPose.Happy);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N1StartX, N1Y)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                Assert.That(Mom(c).AtStart, Is.True, action + ": Mom is back off-screen");
                Assert.That(water.opacity.alpha, Is.EqualTo(1f), action + ": the Floodwater stays");
                Assert.That(water.still.gameObject.activeInHierarchy, Is.True, action + ": the still water stays");
                Assert.That(ball.gameObject.activeInHierarchy, Is.True, action + ": the ball stays on the water");
                Assert.That(((RectTransform)ball.transform).anchoredPosition, Is.EqualTo(ballPlace), action + ": the ball stays put");
                Assert.That(c.ActiveSetting.ActiveFlood.sky.opacity.alpha, Is.EqualTo(1f), action + ": the Rain stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            yield return PlayNormalOneSafeAfterRetry(c);
        }

        IEnumerator PlayNormalOneSafeAfterRetry(LevelController c)
        {
            Tap(c, "leave_ball");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 25f);
            Assert.That((Mom(c).X, Mom(c).Y), Is.EqualTo((N1MomEndX, N1MomY)));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Fire Hard 4, Typhoon Easy 2 and Typhoon Hard 7 share the yard and never show the Flood Normal 1 cast.
        [UnityTest]
        public IEnumerator FireAndTyphoonYardLevels_ShowNoFloodCast()
        {
            foreach (var level in new[]
            {
                new LevelId(Episode.Fire, Difficulty.Hard, 4), new LevelId(Episode.Typhoon, Difficulty.Easy, 2),
                new LevelId(Episode.Typhoon, Difficulty.Hard, 7),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Floodwater");
                var floodCast = c.ActiveSetting.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Flood Normal 1 Cast");
                Assert.That(floodCast, Is.Not.Null, "the yard has the Flood Normal 1 cast");
                Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Flood cast");
                Assert.That(c.ActiveSetting.ActiveGrownUps.Any(g => g != null && g.transform.IsChildOf(floodCast)), Is.False,
                    level.Key + " has no Flood Mom");
                yield return ActionBarShown(c);
            }
        }

        // Flood Normal 3 (design N3) in the kitchen: heavy Rain fades in in the kitchen window only, then the Student is
        // surprised and the Action Bar slides up. Nobody speaks before the Choices, and nobody is shown drinking. Flood
        // Batch 2's places (ArtSource/README-rollout.md, normal-3) as the centre x of the feet and the height 230 minus the
        // foot row; the rain-drum stop is at (128,221) (user, 2026-12-10).
        static readonly LevelId NormalThree = new LevelId(Episode.Flood, Difficulty.Normal, 3);
        const float N3StartX = 243f, N3StartY = 230f - 232f, N3JugX = 455f, N3ReachY = 230f - 209f, N3EndY = 230f - 211f;
        const float N3DrumX = 128f, N3DrumY = 230f - 221f, N3TapX = 187f, N3TapY = 230f - 216f;

        [UnityTest]
        public IEnumerator FloodNormal3_WindowRainFadesIn_ThenTheSurprisedPose_ThenTheActionBar()
        {
            yield return StartLevel(NormalThree);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("kitchen_v2"));
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "Flood Normal 3 starts the Flood effect");
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(flood.water, Is.Null, "no Floodwater in the kitchen");
            Assert.That(flood.sky.window.gameObject.activeInHierarchy, Is.True, "the Rain shows in the kitchen window");
            Assert.That(flood.sky.rain, Is.Null, "no Rain over the room");
            Assert.That(flood.sky.opacity.alpha, Is.LessThan(1f), "the window Rain fades in");
            Assert.That((c.Student.X, c.Student.Y, c.Student.FacingLeft), Is.EqualTo((N3StartX, N3StartY, false)),
                "the Student starts at (243,232) facing right");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                if (c.Student.CurrentSprite.name.Contains("surprised"))
                {
                    if (!surprised)
                    {
                        Assert.That(flood.sky.opacity.alpha, Is.EqualTo(1f), "the window Rain is in before the surprised pose");
                        Assert.That(flood.sky.Elapsed, Is.GreaterThanOrEqualTo(TyphoonLayers.FadeSeconds));
                    }
                    surprised = true;
                }
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning: the Caption tells the situation");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, "the kitchen never shakes");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "the heavy rain loop plays");
            Assert.That(AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False);
            Assert.That(flood.sky.window.sprite.name, Does.StartWith("kitchen_window_rain_"));
        }

        [UnityTest]
        public IEnumerator FloodNormal3_WindowRainStopsOnPause_AndContinuesOnResume()
        {
            yield return StartLevel(NormalThree);
            var c = Level();
            yield return ActionBarShown(c);
            var sky = c.ActiveSetting.ActiveFlood.sky;
            var seen = new System.Collections.Generic.HashSet<string>();
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                seen.Add(sky.window.sprite.name);
                yield return null;
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "the window Rain runs on its frames");

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = sky.Elapsed;
            var sprite = sky.window.sprite;
            yield return Wait(0.6f);
            Assert.That(sky.Elapsed, Is.EqualTo(elapsed), "Pause stops the window Rain");
            Assert.That(sky.window.sprite, Is.SameAs(sprite), "Pause holds the window frame");
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "Pause stops the loop");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "Resume continues the loop");
            yield return Wait(0.6f);
            Assert.That(sky.Elapsed, Is.GreaterThan(elapsed), "Resume continues the window Rain");
            // Four frames make a 0.72 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => sky.window.sprite != sprite, "the window Rain runs again", 2f);
        }

        [UnityTest]
        public IEnumerator FloodNormal3_SafeChoice_ReachesTowardTheJug_ThenIsHappy_Boy() => PlayNormalThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal3_SafeChoice_ReachesTowardTheJug_ThenIsHappy_Girl() => PlayNormalThreeSafe(StudentKind.Girl);

        IEnumerator PlayNormalThreeSafe(StudentKind kind)
        {
            yield return StartLevel(NormalThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var jug = Prop(c, "flood_kitchen_jug");
            var cup = Prop(c, "flood_kitchen_cup");
            Tap(c, "drink_boiled");
            yield return WaitFor(() => c.Student.IsWalking, "the walk to the counter", 5f);
            Assert.That(c.Student.FacingLeft, Is.False, "the Student walks right, to the counter");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("_reach_"), "the reach toward the jug", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N3JugX, N3ReachY)), "the reach at (455,209)");
            Assert.That(c.Student.FacingLeft, Is.True, "the reach faces the jug and the cup");
            Assert.That(jug.AtStart && cup.AtStart, Is.True, "nobody picks up the jug or the cup");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe && c.Student.bubble.gameObject.activeSelf,
                "I'm safe!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N3JugX, N3EndY)), "the ending at (455,211)");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That(jug.AtStart && cup.AtStart, Is.True, "the jug and the cup stay on the counter");
            Assert.That(jug.gameObject.activeInHierarchy && cup.gameObject.activeInHierarchy, Is.True);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Normal 3 is completed");
        }

        [UnityTest]
        public IEnumerator FloodNormal3_UnsafeChoices_StopShortOfTheDrumAndTheTap_AndTryAgainResets_Boy() =>
            PlayNormalThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodNormal3_UnsafeChoices_StopShortOfTheDrumAndTheTap_AndTryAgainResets_Girl() =>
            PlayNormalThreeUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var sky = c.ActiveSetting.ActiveFlood.sky;
            var jug = Prop(c, "flood_kitchen_jug");
            var cup = Prop(c, "flood_kitchen_cup");
            var jugPlace = ((RectTransform)jug.transform).anchoredPosition;
            var cupPlace = ((RectTransform)cup.transform).anchoredPosition;

            foreach (var (action, stopX, stopY, heading) in new[]
            {
                ("drink_drum", N3DrumX, N3DrumY, UIStrings.UnsafeHeading), ("drink_tap", N3TapX, N3TapY, "Pick boiled water"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackHeading.text, Is.EqualTo(heading), action + " heading");
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.Contain("_reach_"), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops short");
                Assert.That(c.Student.FacingLeft, Is.True, action + " faces left");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(jug.AtStart && cup.AtStart, Is.True, action + ": the jug and the cup stay on the counter");

                // No Unsafe Act-out moves the jug or the cup, so move them here, with the Student: Try Again must bring
                // all three back.
                c.Student.PlaceAt(300f, 0f);
                c.Student.Face(true);
                jug.Place(jugPlace + new Vector2(40f, 0f));
                cup.Place(cupPlace + new Vector2(40f, 0f));
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((N3StartX, N3StartY)), action);
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                Assert.That(((RectTransform)jug.transform).anchoredPosition, Is.EqualTo(jugPlace), action + ": the jug is back");
                Assert.That(((RectTransform)cup.transform).anchoredPosition, Is.EqualTo(cupPlace), action + ": the cup is back");
                Assert.That(jug.gameObject.activeInHierarchy && cup.gameObject.activeInHierarchy, Is.True, action);
                Assert.That(sky.opacity.alpha, Is.EqualTo(1f), action + ": the window Rain stays");
                Assert.That(AudioManager.HeavyRainPlaying, Is.True, action + ": the rain goes on");
            }
            Tap(c, "drink_boiled");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 25f);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Fire Easy 3 and Fire Normal 4 share the kitchen and never show the Flood Normal 3 cast.
        [UnityTest]
        public IEnumerator FireKitchenLevels_ShowNoFloodCast()
        {
            foreach (var level in new[] { new LevelId(Episode.Fire, Difficulty.Easy, 3), new LevelId(Episode.Fire, Difficulty.Normal, 4) })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("kitchen_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
                var floodCast = c.ActiveSetting.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Flood Normal 3 Cast");
                Assert.That(floodCast, Is.Not.Null, "the kitchen has the Flood Normal 3 cast");
                Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Flood cast");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + " shows no window Rain");
                Assert.That(c.ActiveSetting.ActiveProps.Any(p => p != null && p.transform.IsChildOf(floodCast)), Is.False,
                    level.Key + " has no Flood prop");
                yield return ActionBarShown(c);
                Assert.That(AudioManager.RainLoopPlaying, Is.False, level.Key + " plays no rain loop");
            }
        }

        // Flood Hard 7 (design H7) on the street (bg_street): after the flood, the leftover still Floodwater and the mud are
        // on the road from the first frame, with no Rain and no Dark Sky. Flood Batch 6's hard-7 places as the centre x of
        // the feet and the height above the floor line; the mud and water stops moved to row 240 (user, 2026-12-11).
        static readonly LevelId HardSeven = new LevelId(Episode.Flood, Difficulty.Hard, 7);
        const float H7StartX = 212f, H7StartY = 230f - 233f, H7TowardX = 183f, H7TowardY = 230f - 213f;
        const float H7DoorX = 177f, H7DoorY = 230f - 188f, H7MomX = 201f, H7MomY = 230f - 183f;
        const float H7SeeX = 244f, H7SeeY = 230f - 233f, H7MudX = 300f, H7MudY = 230f - 240f, H7WaterX = 313f, H7WaterY = 230f - 240f;

        static void AssertHardSevenCastAtStart(LevelController c, string when)
        {
            AssertMomAtStart(c, H7MomX, H7MomY, "mom_idle", when);
            Assert.That(PropVisible(c, "street_mud"), Is.True, when + ": the mud");
            Assert.That(Prop(c, "street_mud").AtStart, Is.True, when + ": the mud is in its place");
            var water = c.ActiveSetting.ActiveFlood.water;
            Assert.That(water.still.gameObject.activeInHierarchy, Is.True, when + ": the leftover water");
            Assert.That(water.opacity.alpha, Is.EqualTo(1f), when + ": the leftover water at full");
        }

        [UnityTest]
        public IEnumerator FloodHard7_StartsStill_WithTheLeftoverWaterAndTheMud_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardSeven);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_v2"));
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the street never shakes");
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            var flood = c.ActiveSetting.ActiveFlood;
            Assert.That(flood, Is.Not.Null, "the leftover water is in the Flood effect");
            Assert.That(flood.sky, Is.Null, "no Rain and no Dark Sky");
            Assert.That(flood.water.still.sprite.name, Does.StartWith("flood_street_leftover_"));
            AssertHardSevenCastAtStart(c, "the first frame");
            Assert.That(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true), Is.Empty, "no Rain or Dark Sky layers");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H7StartX, H7StartY)));
            Assert.That(c.Student.FacingLeft, Is.False, "the Student faces right");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(flood.water.opacity.alpha, Is.EqualTo(1f), "the water never fades in");
                yield return null;
            }
            Assert.That(surprised, Is.False, "an \"after\" Level starts still");
            // As in Typhoon: the Action Bar waits 1 second (0.9 at the test play speed), and comes within 3.
            Assert.That(Time.unscaledTime - started, Is.InRange(0.9f / TestPlaySpeed.Value, 3f), "the Action Bar after 1 second");
            yield return ActionBarShown(c);
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False,
                "no rain loop");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H7StartX, H7StartY)), "the Student stays at the start");
            AssertHardSevenCastAtStart(c, "the Action Bar");
        }

        [UnityTest]
        public IEnumerator FloodHard7_LeftoverWaterStopsOnPause_AndContinuesOnResume()
        {
            yield return StartLevel(HardSeven);
            var c = Level();
            yield return ActionBarShown(c);
            var water = c.ActiveSetting.ActiveFlood.water;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (var t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                seen.Add(water.StillFrame);
                yield return null;
            }
            Assert.That(seen.Count, Is.EqualTo(2), "the leftover water shows both frames");
            Assert.That(water.still.sprite.name, Is.EqualTo("flood_street_leftover_" + water.StillFrame));

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var elapsed = water.Elapsed;
            var sprite = water.still.sprite;
            yield return Wait(0.9f);
            Assert.That(water.Elapsed, Is.EqualTo(elapsed), "Pause stops the leftover water");
            Assert.That(water.still.sprite, Is.SameAs(sprite), "Pause holds the frame");

            c.resumeButton.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.That(water.Elapsed, Is.GreaterThan(elapsed), "Resume continues the leftover water");
            // Two frames make a 0.8 s cycle, so a fixed wait can land on the paused frame again: wait for a change.
            yield return WaitFor(() => water.still.sprite != sprite, "the leftover water runs again", 2f);
            Assert.That(water.opacity.alpha, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator FloodHard7_SafeChoice_WalksRoundTheCart_AndJoinsMomAtTheDoor_Boy() => PlayHardSevenSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard7_SafeChoice_WalksRoundTheCart_AndJoinsMomAtTheDoor_Girl() => PlayHardSevenSafe(StudentKind.Girl);

        IEnumerator PlayHardSevenSafe(StudentKind kind)
        {
            yield return StartLevel(HardSeven, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayHardSevenSafeChoice(c, kind);
        }

        IEnumerator PlayHardSevenSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            Tap(c, "stay_home_mom");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks toward home", 10f);
            // The walk passes the cart on its left: once past the near pavement (row 213), the Student stays at x 183 or less.
            var maxXUp = float.MinValue;
            for (var t = 0f; t < 20f && c.Student.bubble.Line != UIStrings.ReactionSafe; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.X, Is.LessThanOrEqualTo(H7StartX + 0.01f), "the walk home never goes right");
                if (c.Student.Y > H7TowardY + 0.01f) maxXUp = Mathf.Max(maxXUp, c.Student.X);
                AssertMomAtStart(c, H7MomX, H7MomY, "mom_idle", "the walk home");
                yield return null;
            }
            Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionSafe), "I'm safe!");
            Assert.That(maxXUp, Is.InRange(H7DoorX, H7TowardX + 0.01f), "past row 213 the Student walks left of the cart");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H7DoorX, H7DoorY)), "the Student stands with Mom at the door");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            AssertHardSevenCastAtStart(c, "the ending");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Hard 7 is completed");
        }

        [UnityTest]
        public IEnumerator FloodHard7_UnsafeChoices_StopOnThePavement_AndTryAgainReturnsTheStudentAndMom_Boy() =>
            PlayHardSevenUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodHard7_UnsafeChoices_StopOnThePavement_AndTryAgainReturnsTheStudentAndMom_Girl() =>
            PlayHardSevenUnsafe(StudentKind.Girl);

        IEnumerator PlayHardSevenUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardSeven, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H7StartX, H7StartY)));

            foreach (var (action, stopX, stopY, pose) in new[]
            {
                ("see_flooded", H7SeeX, H7SeeY, "wait_"), ("play_mud", H7MudX, H7MudY, "crouch_"),
                ("pick_things", H7WaterX, H7WaterY, "reach_"),
            })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.feedbackText.text, Is.EqualTo(c.Attempt.Scenario.choices[c.Attempt.LastChoice].feedback), action);
                Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + pose), action + " stop pose");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((stopX, stopY)), action + " stops on the pavement");
                Assert.That(c.Student.FacingLeft, Is.False, action + " faces right");
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                AssertHardSevenCastAtStart(c, action);

                // Move Mom so the reset can be seen: Try Again puts her back at the door.
                var mom = Mom(c);
                mom.PlaceAt(mom.X - 30f, mom.Y);
                Assert.That(mom.AtStart, Is.False);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((H7StartX, H7StartY)), action + ": back at the start");
                Assert.That(c.Student.FacingLeft, Is.False, action + ": back at the start, facing right");
                AssertHardSevenCastAtStart(c, action + " after Try Again");
            }
            yield return PlayHardSevenSafeChoice(c, kind);
        }

        // Fire Hard 6 shares the street and never shows the Flood Hard 7 cast: no leftover water, no mud and no Flood Mom.
        [UnityTest]
        public IEnumerator FireStreetLevel_ShowsNoFloodCast()
        {
            var level = new LevelId(Episode.Fire, Difficulty.Hard, 6);
            yield return StartLevel(level);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_v2"), level.Key);
            Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Not.Null, "Fire Hard 6 still starts the Fire effect");
            var floodCast = c.ActiveSetting.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Flood Hard 7 Cast");
            Assert.That(floodCast, Is.Not.Null, "the street has the Flood Hard 7 cast");
            Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Flood cast");
            foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + " shows no Floodwater");
            Assert.That(c.ActiveSetting.ActiveProps.Any(p => p != null && p.transform.IsChildOf(floodCast)), Is.False,
                level.Key + " has no Flood prop");
            Assert.That(c.ActiveSetting.ActiveGrownUps.Any(g => g != null && g.kind == GrownUpKind.Mom), Is.False,
                level.Key + " shows no Mom");
            Assert.That(c.Student.gameObject.activeInHierarchy, Is.True, "the Student shows in Fire Hard 6");
            yield return ActionBarShown(c);
            Assert.That(floodCast.gameObject.activeInHierarchy, Is.False, level.Key + " still shows no Flood cast");
        }

        // Flood Easy 2 (design E2, "before") on the street (bg_street): the wrapper by the canal. No Rain, no Dark Sky and no
        // Floodwater. Flood Batch 5's easy-2 places as the centre x of the feet and the height above the floor line; the
        // Student starts idle with the wrapper held (user, 2026-12-11).
        static readonly LevelId EasyTwo = new LevelId(Episode.Flood, Difficulty.Easy, 2);
        const float E2StartX = 203f, E2StartY = 230f - 233f, E2ReachX = 299f, E2ReachY = 230f - 232f;
        const float E2CanalX = 151f, E2CanalY = 230f - 216f;

        // Flood Easy 3 (design E3, "after") in the yard: rainwater in a can and a tire. The stand and ending are at
        // (228,232), clear of the tipped can's spill (user, 2026-12-11). Dad stays at (291,232).
        static readonly LevelId EasyThree = new LevelId(Episode.Flood, Difficulty.Easy, 3);
        const float E3StartX = 142f, E3StartY = 230f - 233f, E3CrouchX = 187f, E3Y = 230f - 232f;
        const float E3StandX = 228f, E3WaitX = 235f, E3DadX = 291f, E3DadY = 230f - 232f;

        // The wrapper's top left in the Student's body, in art pixels from the 32 x 50 frame's upper left, before mirroring.
        static Vector2 WrapperOffset(LevelProp wrapper)
        {
            var at = ((RectTransform)wrapper.transform).anchoredPosition / 4f;
            return new Vector2(at.x, 50f - (at.y + 6f));
        }

        static bool InHand(LevelController c, LevelProp wrapper) =>
            wrapper.transform.parent == c.Student.Hands && wrapper.gameObject.activeInHierarchy;

        // The wrapper in the hand of the frame showing now: Batch 5's offsets for the boy, plus 3 on y for the girl (the
        // idle offset is the user's, 2026-12-11).
        static void AssertWrapperOnTheHand(LevelController c, StudentKind kind, string when)
        {
            var wrapper = Prop(c, "street_wrapper");
            Assert.That(InHand(c, wrapper), Is.True, when + ": the wrapper is in the Student's hand");
            var sprite = c.Student.CurrentSprite.name;
            var frame = sprite[sprite.Length - 1] - '0';
            var pose = sprite.Substring(sprite.IndexOf('_') + 1, sprite.LastIndexOf('_') - sprite.IndexOf('_') - 1);
            var boy = pose == "idle" ? new Vector2(23f, 31f)
                : pose == "walk" ? new[] { new Vector2(8f, 32f), new Vector2(13f, 31f), new Vector2(18f, 32f), new Vector2(13f, 31f) }[frame]
                : pose == "reach" ? new Vector2(25f + frame, 22f - frame)
                : pose == "crouch" ? new Vector2(23f, 42f + frame)
                : new Vector2(float.NaN, float.NaN);
            // The girl's hand is 3 rows lower, except in the crouch frames, where it is on the boy's row.
            var expected = kind == StudentKind.Girl && pose != "crouch" ? boy + new Vector2(0f, 3f) : boy;
            Assert.That(WrapperOffset(wrapper), Is.EqualTo(expected), when + ": the wrapper on the hand in " + sprite);
        }

        static void AssertEasyThreeAtStart(LevelController c, string when)
        {
            Assert.That(PropVisible(c, "yard_can_water"), Is.True, when + ": the can is full");
            Assert.That(PropVisible(c, "yard_can_tipped"), Is.False, when + ": the can is upright");
            Assert.That(PropVisible(c, "yard_tire_water"), Is.True, when + ": the tire is full");
            Assert.That(PropVisible(c, "yard_tire_tipped"), Is.False, when + ": the tire lies flat");
            foreach (var key in new[] { "yard_can_water", "yard_tire_water" })
                Assert.That(Prop(c, key).AtStart, Is.True, when + ": " + key + " as it started");
            var dad = Dad(c);
            Assert.That(dad, Is.Not.Null, when + ": Dad is in the cast");
            Assert.That(dad.AtStart, Is.True, when + ": Dad at his start");
            Assert.That((dad.X, dad.Y, dad.FacingLeft), Is.EqualTo((E3DadX, E3DadY, false)), when + ": Dad faces right at (291,232)");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_idle_"), when + ": Dad stands");
        }

        [UnityTest]
        public IEnumerator FloodEasy2And3_StartStill_ThenTheActionBarAfterOneSecond()
        {
            foreach (var (level, setting, x, y) in new[]
            {
                (EasyTwo, "street_v2", E2StartX, E2StartY), (EasyThree, "yard_v2", E3StartX, E3StartY),
            })
            {
                yield return StartLevel(level);
                var started = Time.unscaledTime;
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo(setting), level.Key);
                Assert.That(c.ActiveSetting.ActiveFlood, Is.Null, level.Key + " starts no Flood effect");
                Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
                Assert.That(c.ActiveSetting.ActiveFire, Is.Null, level.Key);
                Assert.That(c.ActiveSetting.shaker, Is.Null, setting + " never shakes");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<FloodLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + ": no Floodwater shows");
                foreach (var layers in c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true))
                    Assert.That(layers.gameObject.activeInHierarchy, Is.False, level.Key + ": no Rain or Dark Sky shows");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((x, y)), level.Key);
                Assert.That(c.Student.FacingLeft, Is.False, level.Key + ": the Student faces right");
                if (level.Equals(EasyTwo))
                {
                    Assert.That(PropVisible(c, "street_canal_grate") && PropVisible(c, "street_trash_bin"), Is.True);
                    Assert.That(PropVisible(c, "street_wrapper_slot"), Is.False, "the slot is empty");
                    AssertWrapperOnTheHand(c, StudentKind.Boy, level.Key + " start");
                }
                else AssertEasyThreeAtStart(c, level.Key + " start");

                var surprised = false;
                var walked = false;
                for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
                {
                    surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                    walked |= c.Student.CurrentSprite.name.Contains("_walk_");
                    yield return null;
                }
                Assert.That(surprised, Is.False, level.Key + ": it starts still");
                Assert.That(walked, Is.False, level.Key + ": the Student does not walk on the spot");
                // As in Typhoon: the Action Bar waits 1 second (0.9 at the test play speed), and comes within 3.
                Assert.That(Time.unscaledTime - started, Is.InRange(0.9f / TestPlaySpeed.Value, 3f),
                    level.Key + ": the Action Bar after 1 second");
                yield return ActionBarShown(c);
                Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.FireBellRinging, Is.False,
                    level.Key + ": no rain loop");
                Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((x, y)), level.Key + ": the Student stays at the start");
            }
        }

        [UnityTest]
        public IEnumerator FloodEasy2_SafeChoice_PutsTheWrapperInTheBin_Boy() => PlayEasyTwoSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodEasy2_SafeChoice_PutsTheWrapperInTheBin_Girl() => PlayEasyTwoSafe(StudentKind.Girl);

        IEnumerator PlayEasyTwoSafe(StudentKind kind)
        {
            yield return StartLevel(EasyTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayEasyTwoSafeChoice(c, kind);
        }

        IEnumerator PlayEasyTwoSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            var wrapper = Prop(c, "street_wrapper");
            var slot = Prop(c, "street_wrapper_slot");
            AssertWrapperOnTheHand(c, kind, "before the Choice");
            Tap(c, "trash_bin");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "walk_"), "the walk to the bin", 10f);
            var walkFrames = 0;
            for (var t = 0f; t < 15f && !c.Student.CurrentSprite.name.StartsWith(prefix + "reach_"); t += Time.unscaledDeltaTime)
            {
                if (c.Student.CurrentSprite.name.StartsWith(prefix + "walk_"))
                {
                    AssertWrapperOnTheHand(c, kind, "the walk");
                    Assert.That(c.Student.FacingLeft, Is.False, "the walk to the bin faces right");
                    walkFrames++;
                }
                yield return null;
            }
            Assert.That(walkFrames, Is.GreaterThan(0), "the wrapper was carried on the walk");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "reach_"), "the reach over the slot");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E2ReachX, E2ReachY)), "the reach at (299,232)");
            Assert.That(c.Student.FacingLeft, Is.False);
            AssertWrapperOnTheHand(c, kind, "the reach");

            yield return WaitFor(() => slot.gameObject.activeInHierarchy, "the wrapper in the slot", 5f);
            Assert.That(wrapper.gameObject.activeInHierarchy, Is.False, "the wrapper left the hand");
            Assert.That(slot.image.fillAmount, Is.EqualTo(2f / 6f).Within(1e-4f), "only the top two rows show");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E2ReachX, E2ReachY)), "the ending at the bin");
            Assert.That(wrapper.gameObject.activeInHierarchy || slot.gameObject.activeInHierarchy, Is.False,
                "the wrapper is in the bin, out of sight");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Easy 2 is completed");
        }

        [UnityTest]
        public IEnumerator FloodEasy2_CanalStop_CrouchesOnThePavement_WithTheWrapperInHand_AndTryAgainResets_Boy() =>
            PlayEasyTwoUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodEasy2_CanalStop_CrouchesOnThePavement_WithTheWrapperInHand_AndTryAgainResets_Girl() =>
            PlayEasyTwoUnsafe(StudentKind.Girl);

        IEnumerator PlayEasyTwoUnsafe(StudentKind kind)
        {
            yield return StartLevel(EasyTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            var wrapper = Prop(c, "street_wrapper");
            var slot = Prop(c, "street_wrapper_slot");

            Tap(c, "throw_canal");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);
            Assert.That(c.feedbackText.text, Is.EqualTo("A wrapper can block the canal. Put it in the trash bin."));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "crouch_"), "the canal stop crouches");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E2CanalX, E2CanalY)), "the canal stop at (151,216), on the pavement");
            Assert.That(c.Student.FacingLeft, Is.True, "faces the canal");
            Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait));
            AssertWrapperOnTheHand(c, kind, "the canal stop");
            Assert.That(slot.gameObject.activeInHierarchy, Is.False, "nothing goes into the bin or the canal");
            Assert.That(Prop(c, "street_canal_grate").AtStart, Is.True);

            // Change the wrapper so the reset can be seen: Try Again puts it back in the Student's hand.
            wrapper.Hide();
            slot.Show();
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            yield return WaitFor(() => wrapper.AtStart && slot.AtStart, "the wrapper back in the hand", 5f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E2StartX, E2StartY)), "back at the start");
            Assert.That(c.Student.FacingLeft, Is.False, "back at the start, facing right");
            Assert.That(slot.gameObject.activeInHierarchy, Is.False, "the slot is empty again");
            AssertWrapperOnTheHand(c, kind, "after Try Again");
            yield return PlayEasyTwoSafeChoice(c, kind);
        }

        [UnityTest]
        public IEnumerator FloodEasy3_SafeChoice_TipsTheCan_AndDadTipsTheTire_Boy() => PlayEasyThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodEasy3_SafeChoice_TipsTheCan_AndDadTipsTheTire_Girl() => PlayEasyThreeSafe(StudentKind.Girl);

        IEnumerator PlayEasyThreeSafe(StudentKind kind)
        {
            yield return StartLevel(EasyThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return PlayEasyThreeSafeChoice(c, kind);
        }

        IEnumerator PlayEasyThreeSafeChoice(LevelController c, StudentKind kind)
        {
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";
            AssertEasyThreeAtStart(c, "before the Choice");
            Tap(c, "tip_water");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "crouch_"), "the crouch by the can", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E3CrouchX, E3Y)), "the crouch beside the can at (187,232)");
            Assert.That(c.Student.FacingLeft, Is.False);
            yield return WaitFor(() => PropVisible(c, "yard_can_tipped"), "the can tips", 5f);
            Assert.That(PropVisible(c, "yard_can_water"), Is.False, "the full can is gone");
            Assert.That(PropVisible(c, "yard_tire_water"), Is.True, "the tire is still full");

            var dad = Dad(c);
            yield return WaitFor(() => dad.CurrentSprite.name.StartsWith("dad_kneel_"), "Dad kneels", 15f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E3StandX, E3Y)), "the Student stands at (228,232)");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "idle_"), "the Student stands while Dad kneels");
            Assert.That((dad.X, dad.Y, dad.FacingLeft), Is.EqualTo((E3DadX, E3DadY, false)), "Dad kneels in place, facing right");
            yield return WaitFor(() => PropVisible(c, "yard_tire_tipped"), "the tire turns on its edge", 5f);
            Assert.That(PropVisible(c, "yard_tire_water"), Is.False);
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_kneel_"), "Dad is kneeling as the tire turns");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "happy_"));
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E3StandX, E3Y)), "the ending at (228,232)");
            Assert.That(c.Student.FacingLeft, Is.False, "the ending faces right");
            Assert.That(PropVisible(c, "yard_can_tipped") && PropVisible(c, "yard_tire_tipped"), Is.True, "both drained");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True, "Easy 3 is completed");
        }

        [UnityTest]
        public IEnumerator FloodEasy3_LeaveItStop_WaitsPastTheFullCan_AndTryAgainResets_Boy() => PlayEasyThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FloodEasy3_LeaveItStop_WaitsPastTheFullCan_AndTryAgainResets_Girl() => PlayEasyThreeUnsafe(StudentKind.Girl);

        IEnumerator PlayEasyThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(EasyThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var prefix = kind == StudentKind.Girl ? "girl_" : "boy_";

            Tap(c, "leave_water");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);
            Assert.That(c.feedbackText.text, Is.EqualTo("Mosquitoes breed in still water. Tip out the rainwater."));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "wait_"), "the Leave it stop waits");
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E3WaitX, E3Y)), "past the full can at (235,232)");
            Assert.That(c.Student.FacingLeft, Is.False);
            Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait));
            AssertEasyThreeAtStart(c, "the Leave it stop");

            // Change the can, the tire and Dad so the reset can be seen: Try Again puts them all back.
            Prop(c, "yard_can_water").Hide();
            Prop(c, "yard_can_tipped").Show();
            Prop(c, "yard_tire_water").Hide();
            Prop(c, "yard_tire_tipped").Show();
            var dad = Dad(c);
            dad.Play(GrownUpPose.Kneel);
            dad.PlaceAt(dad.X - 20f, dad.Y);
            Assert.That(dad.AtStart, Is.False);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            yield return WaitFor(() => Prop(c, "yard_can_water").AtStart && Prop(c, "yard_can_tipped").AtStart
                                       && Prop(c, "yard_tire_water").AtStart && Prop(c, "yard_tire_tipped").AtStart,
                "the can and the tire full again", 5f);
            Assert.That((c.Student.X, c.Student.Y), Is.EqualTo((E3StartX, E3StartY)), "back at the start");
            Assert.That(c.Student.FacingLeft, Is.False, "back at the start, facing right");
            AssertEasyThreeAtStart(c, "after Try Again");
            yield return PlayEasyThreeSafeChoice(c, kind);
        }

        // Every other street and yard Level never shows a Flood Easy cast: no grate, no bin, no wrapper in the Student's
        // hand, no can, no tire and no Flood Easy 3 Dad.
        [UnityTest]
        public IEnumerator OtherStreetAndYardLevels_ShowNoFloodEasyCast()
        {
            foreach (var level in new[]
            {
                new LevelId(Episode.Fire, Difficulty.Hard, 6), new LevelId(Episode.Flood, Difficulty.Hard, 7),
                new LevelId(Episode.Fire, Difficulty.Hard, 4), new LevelId(Episode.Typhoon, Difficulty.Easy, 2),
                new LevelId(Episode.Typhoon, Difficulty.Hard, 7), new LevelId(Episode.Flood, Difficulty.Normal, 1),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                var street = c.ActiveSetting.key == "street_v2";
                Assert.That(street || c.ActiveSetting.key == "yard_v2", Is.True, level.Key);
                var names = street ? new[] { "Flood Easy 2 Cast", "street_wrapper" } : new[] { "Flood Easy 3 Cast", "Flood Easy 3 Front" };
                foreach (var name in names)
                {
                    var thing = c.ActiveSetting.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
                    Assert.That(thing, Is.Not.Null, c.ActiveSetting.key + " has " + name);
                    Assert.That(thing.gameObject.activeInHierarchy, Is.False, level.Key + " shows no " + name);
                }
                Assert.That(c.ActiveSetting.ActiveProps.Any(p => p != null && (street ? p.key.StartsWith("street_wrapper") : p.key.StartsWith("yard_can") || p.key.StartsWith("yard_tire"))),
                    Is.False, level.Key + " has no Flood Easy prop");
                Assert.That(c.Student.gameObject.activeInHierarchy, Is.True, "the Student shows in " + level.Key);
                yield return ActionBarShown(c);
                foreach (var name in names)
                    Assert.That(c.ActiveSetting.GetComponentsInChildren<Transform>(true).First(t => t.name == name).gameObject.activeInHierarchy,
                        Is.False, level.Key + " still shows no " + name);
            }
        }

        // Starts every Level of one Flood Difficulty for the boy and then the girl, and waits for the
        // Action Bar. Any logged error fails the test.
        IEnumerator EveryLevelReachesTheActionBar(Difficulty difficulty)
        {
            foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
            {
                for (var n = 1; n <= Curriculum.LevelCount(difficulty); n++)
                {
                    var id = new LevelId(Episode.Flood, difficulty, n);
                    yield return StartLevel(id, kind);
                    var c = Level();
                    yield return ActionBarShown(c);
                    Assert.That(c.Attempt.Phase, Is.EqualTo(AttemptPhase.Choosing), id + " " + kind);
                    Assert.That(c.Student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"),
                        id + " shows the chosen Student");
                }
            }
        }

        [UnityTest]
        public IEnumerator FloodEasy_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Easy);

        [UnityTest]
        public IEnumerator FloodNormal_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Normal);

        [UnityTest]
        public IEnumerator FloodHard_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Hard);
    }
}
