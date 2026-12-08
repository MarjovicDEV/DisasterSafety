using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Plays the Typhoon Levels in the real scenes. A Typhoon "during" Level never shakes: the Rain, Wind and
    /// Dark Sky fade in, the warning is said, the Student is surprised, and the Action Bar slides up. Pause
    /// stops the layers and the rain and wind loops. Saves go to a temp folder.
    /// </summary>
    public class TyphoonLevelPlayTests
    {
        static readonly LevelId NormalOne = new LevelId(Episode.Typhoon, Difficulty.Normal, 1);

        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ds-typhoon-tests-" + Guid.NewGuid().ToString("N"));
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
            WaitFor(() => c.feedbackPanel.IsVisible, "the Feedback panel", 15f);

        static IEnumerator ActionBarShown(LevelController c) =>
            WaitFor(() => c.actionBar.IsVisible && !c.Student.IsWalking, "the Action Bar", 15f);

        static GrownUpActor Teacher(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Teacher);

        static GrownUpActor Mom(LevelController c) =>
            Array.Find(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(true),
                who => who.kind == GrownUpKind.Mom && who.gameObject.activeInHierarchy);

        static bool Shown(PoseActor who) => who != null && who.body.gameObject.activeSelf;

        [Test]
        public void TyphoonScenarios_LoadFromTheirOwnEpisodeFolder_AsPlayableLevels()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(NormalOne), Is.True);
            Assert.That(library.TryGet(NormalOne, out var scenario), Is.True);
            Assert.That(scenario.StartsTyphoonEffect, Is.True);
            Assert.That(scenario.StartsFireEffect, Is.False);
            Assert.That(scenario.Shakes, Is.False);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal1_LayersFadeInBeforeTheWarningAndTheActionBar_WithoutShaking()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("classroom_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Typhoon Normal 1 starts the Typhoon effect");
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(typhoon.layers.HasLayers, Is.True, "Normal 1 names Rain, Wind and Dark Sky");
            Assert.That(typhoon.layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");

            var teacher = Teacher(c);
            Assert.That(teacher, Is.Not.Null);
            yield return WaitFor(() => teacher.bubble.gameObject.activeSelf, "the Teacher's warning", 6f);
            Assert.That(teacher.bubble.Line, Is.EqualTo(UIStrings.WarningClassesSuspended));
            Assert.That(typhoon.layers.opacity.alpha, Is.EqualTo(1f), "the layers are in before the warning");
            Assert.That(c.actionBar.IsVisible, Is.False, "the warning comes before the Action Bar");
            Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the rain and wind loops play");
            Assert.That(AudioManager.HeavyRainPlaying, Is.True, "Normal 1's Rain is heavy");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a typhoon never shakes the scene");
            Assert.That(AudioManager.FireBellRinging, Is.False);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal1_PauseStopsTheLayersAndLoops_AndResumeContinuesThem()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            yield return ActionBarShown(c);
            var layers = c.ActiveSetting.ActiveTyphoon.layers;

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False, "Pause stops the loops");
            var frozen = layers.Elapsed;
            yield return Wait(0.5f);
            Assert.That(layers.Elapsed, Is.EqualTo(frozen), "Pause stops the layers");

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "Resume continues the loops");
            yield return Wait(0.3f);
            Assert.That(layers.Elapsed, Is.GreaterThan(frozen), "Resume continues the layers");
        }

        [UnityTest]
        public IEnumerator TyphoonNormal1_SafeChoice_StaysWithTheTeacherUntilMomComes_Boy() => PlaySafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal1_SafeChoice_StaysWithTheTeacherUntilMomComes_Girl() => PlaySafe(StudentKind.Girl);

        IEnumerator PlaySafe(StudentKind kind)
        {
            yield return StartLevel(NormalOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Normal 1 cast");
            Assert.That(Shown(mom), Is.False, "Mom is not in the classroom yet");

            Tap(c, "stay_teacher");
            yield return WaitFor(() => c.Student.CurrentSprite.name.Contains("_sit_"), "the Student sits at the desk", 10f);
            yield return WaitFor(() => Shown(mom) && mom.IsWalking, "Mom walks in", 10f);
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_umbrella_"), "Mom walks in holding her umbrella");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(103f));
            Assert.That(mom.X, Is.EqualTo(79f));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the storm goes on outside");
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal1_UnsafeChoices_StopInsideTheRoom_AndTryAgainResetsTheCast()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            yield return ActionBarShown(c);
            var teacher = Teacher(c);
            var mom = Mom(c);
            var startX = c.Student.X;
            Assert.That(startX, Is.EqualTo(146f));

            foreach (var (action, stopX) in new[] { ("walk_home", 114f), ("wait_gate", 92f) })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops inside the room");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(startX), action);
                Assert.That(teacher.AtStart, Is.True, action);
                Assert.That(Shown(mom), Is.False, action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        static readonly LevelId EasyOne = new LevelId(Episode.Typhoon, Difficulty.Easy, 1);
        static readonly LevelId EasyThree = new LevelId(Episode.Typhoon, Difficulty.Easy, 3);

        static LevelProp Prop(LevelController c, string key)
        {
            var prop = Array.Find(c.ActiveSetting.ActiveProps, p => p != null && p.key == key);
            Assert.That(prop, Is.Not.Null, c.Level + " has no prop " + key);
            return prop;
        }

        static bool PropVisible(LevelController c, string key) => Prop(c, key).gameObject.activeInHierarchy;

        static GrownUpActor LevelMom(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Mom);

        // A Safe Act-out ends with "All ready!" where it stopped, then the Feedback, then the Level completes.
        IEnumerator SafeEndingCompletes(LevelController c, float endX)
        {
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(endX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [Test]
        public void TyphoonEasy1And3_ArePlayable_AndStartStill()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            foreach (var level in new[] { EasyOne, EasyThree })
            {
                Assert.That(library.Playable.IsPlayable(level), Is.True, level.Key);
                Assert.That(library.TryGet(level, out var scenario), Is.True, level.Key);
                Assert.That(scenario.StartsTyphoonEffect, Is.False, level.Key + " is a \"before\" Level");
                Assert.That(scenario.Shakes, Is.False, level.Key);
            }
        }

        // Design T3: a "before" Level shows its Dark Sky from the first frame, starts still, and shows the
        // Action Bar after 1 second. Easy 1 and Easy 3 have no Rain and no Wind, so no loop plays.
        [UnityTest]
        public IEnumerator TyphoonEasy1_StartsStill_WithDarkSkyAndSignalNo1_ThenTheActionBarAfterOneSecond() =>
            StartsStill(EasyOne);

        [UnityTest]
        public IEnumerator TyphoonEasy3_StartsStill_WithDarkSky_ThenTheActionBarAfterOneSecond() => StartsStill(EasyThree);

        IEnumerator StartsStill(LevelId level)
        {
            yield return StartLevel(level);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, level.Key + " shows the Typhoon layers");
            Assert.That(typhoon.layers.HasLayers, Is.True, "Dark Sky shows in the window");
            Assert.That(typhoon.layers.window.gameObject.activeInHierarchy, Is.True, "the grey window view shows");
            Assert.That(typhoon.layers.opacity.alpha, Is.EqualTo(1f), "Dark Sky shows from the first frame, with no fade-in");
            Assert.That(PropVisible(c, "typhoon_tv_signal_1"), Is.True, "the TV reads SIGNAL NO. 1");
            Assert.That(c.actionBar.IsVisible, Is.False);

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning before the Action Bar");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            // One second of game time, which is shorter in real time when the run passes -playSpeed.
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a typhoon never shakes the scene");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False, "no Rain and no Wind");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(2), "an Easy Level shows two Choices");
        }

        [UnityTest]
        public IEnumerator TyphoonEasy1_SafeChoice_TellsMom_WhoTurnsTheRadioOn_Boy() => PlayEasyOneSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonEasy1_SafeChoice_TellsMom_WhoTurnsTheRadioOn_Girl() => PlayEasyOneSafe(StudentKind.Girl);

        IEnumerator PlayEasyOneSafe(StudentKind kind)
        {
            yield return StartLevel(EasyOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Easy 1 cast");
            Assert.That(PropVisible(c, "typhoon_radio"), Is.True);
            Assert.That(PropVisible(c, "typhoon_radio_on"), Is.False, "the radio starts off");

            Tap(c, "tell_news");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutTellMomTyphoon, "Mom, a typhoon!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_call_"));
            yield return WaitFor(() => mom.CurrentSprite.name.StartsWith("mom_happy_"), "Mom is happy", 10f);
            yield return WaitFor(() => mom.Pose == GrownUpPose.Reach, "Mom reaches to the radio", 10f);
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_reach_"));
            Assert.That(mom.FacingLeft, Is.False, "the radio is on Mom's right");
            yield return WaitFor(() => PropVisible(c, "typhoon_radio_on"), "Mom turns the radio on", 10f);
            yield return SafeEndingCompletes(c, 158f);
        }

        // Cartoons: the Student walks to the TV and reaches toward it, on clear floor in front of the door.
        [UnityTest]
        public IEnumerator TyphoonEasy1_Cartoons_StopsBeforeTheTv_AndTryAgainResetsTheTvRadioAndMom()
        {
            yield return StartLevel(EasyOne);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            Assert.That(c.Student.X, Is.EqualTo(144f));

            Tap(c, "cartoons");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWait, "Hmm, wait...", 10f);
            Assert.That(c.Student.X, Is.EqualTo(109f), "the Student stops on clear floor before the TV");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);

            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(c.Student.X, Is.EqualTo(144f));
            foreach (var key in new[] { "typhoon_tv_signal_1", "typhoon_radio", "typhoon_radio_on" })
                Assert.That(Prop(c, key).AtStart, Is.True, key);
            Assert.That(PropVisible(c, "typhoon_tv_signal_1"), Is.True);
            Assert.That(PropVisible(c, "typhoon_radio_on"), Is.False);
            Assert.That(mom.AtStart, Is.True);
            Assert.That(c.ActiveSetting.ActiveTyphoon.layers.opacity.alpha, Is.EqualTo(1f), "Dark Sky stays");
        }

        [UnityTest]
        public IEnumerator TyphoonEasy3_SafeChoice_PacksTheFlashlight_AndTheBagCloses_Boy() => PlayEasyThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonEasy3_SafeChoice_PacksTheFlashlight_AndTheBagCloses_Girl() => PlayEasyThreeSafe(StudentKind.Girl);

        IEnumerator PlayEasyThreeSafe(StudentKind kind)
        {
            yield return StartLevel(EasyThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Easy 3 cast");
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Reach), "Mom is packing the Go Bag");
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_reach_"));
            Assert.That(mom.FacingLeft, Is.True, "the Go Bag is on Mom's left");
            Assert.That(PropVisible(c, "typhoon_flashlight"), Is.True, "the flashlight lies on the floor");
            Assert.That(PropVisible(c, "typhoon_bag_open"), Is.True, "the Go Bag is open");
            Assert.That(PropVisible(c, "typhoon_bag_closed"), Is.False);

            Tap(c, "flashlight_bag");
            yield return WaitFor(() => Prop(c, "typhoon_flashlight").transform.IsChildOf(c.Student.transform),
                "the Student picks up the flashlight", 10f);
            yield return WaitFor(() => PropVisible(c, "typhoon_bag_closed"), "the bag closes", 15f);
            Assert.That(PropVisible(c, "typhoon_bag_open"), Is.False);
            Assert.That(PropVisible(c, "typhoon_flashlight"), Is.False, "the flashlight is in the bag");
            yield return WaitFor(() => mom.Pose == GrownUpPose.Idle, "Mom stops packing", 10f);
            yield return SafeEndingCompletes(c, 233f);
        }

        [UnityTest]
        public IEnumerator TyphoonEasy3_PlayWithTheFlashlight_StopsInTheFlashlightPose_Boy() => PlayEasyThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonEasy3_PlayWithTheFlashlight_StopsInTheFlashlightPose_Girl() => PlayEasyThreeUnsafe(StudentKind.Girl);

        IEnumerator PlayEasyThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(EasyThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            Assert.That(c.Student.X, Is.EqualTo(141f));

            Tap(c, "play_flashlight");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWait, "Hmm, wait...", 10f);
            var prefix = kind == StudentKind.Boy ? "boy_flashlight_" : "girl_flashlight_";
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix), "the stop plays the flashlight pose");
            Assert.That(c.Student.X, Is.EqualTo(161f), "the Student stops on clear floor");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);

            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(c.Student.X, Is.EqualTo(141f));
            foreach (var key in new[] { "typhoon_flashlight", "typhoon_bag_open", "typhoon_bag_closed", "typhoon_tv_signal_1" })
                Assert.That(Prop(c, key).AtStart, Is.True, key);
            Assert.That(PropVisible(c, "typhoon_flashlight"), Is.True, "the flashlight is back on the floor");
            Assert.That(PropVisible(c, "typhoon_bag_open"), Is.True, "the Go Bag is open again");
            Assert.That(PropVisible(c, "typhoon_bag_closed"), Is.False);
            Assert.That(mom.AtStart, Is.True);
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Reach), "Mom is packing again");
        }

        // Try Again after the stop puts everything back, so the Safe Choice still packs the bag.
        [UnityTest]
        public IEnumerator TyphoonEasy3_TryAgainAfterTheStop_ThenTheSafeChoice_StillPacksTheBag()
        {
            yield return StartLevel(EasyThree);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "play_flashlight");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "flashlight_bag");
            yield return WaitFor(() => PropVisible(c, "typhoon_bag_closed"), "the bag closes", 15f);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        static readonly LevelId EasyTwo = new LevelId(Episode.Typhoon, Difficulty.Easy, 2);
        static readonly LevelId FireYard = new LevelId(Episode.Fire, Difficulty.Hard, 4);

        static GrownUpActor LevelDad(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Dad);

        // The frame of an actor in art pixels, with y growing down from the top of the art, as the leaf band is given.
        static Rect ArtFrame(PoseActor who, float width, float height) =>
            new Rect(who.X - width / 2f, 230f - who.Y - height, width, height);

        static Rect StudentFrame(LevelController c) => ArtFrame(c.Student, 32f, 50f);

        static Rect GrownUpFrame(GrownUpActor who) => ArtFrame(who, 36f, 62f);

        // A prop's place in art pixels (top-left origin): props sit bottom-left in a 1920 x 1080 cast, 4 units a pixel.
        static Rect PropArtFrame(LevelProp prop)
        {
            var r = (RectTransform)prop.transform;
            var size = r.sizeDelta / 4f;
            return new Rect(r.anchoredPosition.x / 4f, (1080f - r.anchoredPosition.y) / 4f - size.y, size.x, size.y);
        }

        static float Gap(Rect a, Rect b)
        {
            var dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
            var dy = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        [Test]
        public void TyphoonEasy2_IsPlayable_AndStartsStill()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(EasyTwo), Is.True);
            Assert.That(library.TryGet(EasyTwo, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("yard"));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "Easy 2 is a \"before\" Level");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design E2 and T3: the yard shows Dark Sky and light Wind from the first frame. The trees and the clothes
        // sway, small leaves blow across the top band, and the wind loop plays quietly. Dad kneels by the drum.
        [UnityTest]
        public IEnumerator TyphoonEasy2_StartsStill_WithDarkSkyAndLightWind_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(EasyTwo);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null, "no Fire in Easy 2");
            Assert.That(c.Student.X, Is.EqualTo(180f));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Easy 2 shows the Typhoon layers");
            Assert.That(typhoon.Wind, Is.True, "light Wind");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.None));
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.EqualTo(1f), "the layers show from the first frame, with no fade-in");
            Assert.That(layers.darkSky.gameObject.activeInHierarchy, Is.True, "Dark Sky over the yard");
            Assert.That(layers.sway.Length, Is.EqualTo(2), "the trees and the clothes on the line");
            foreach (var sway in layers.sway)
                Assert.That(sway.image.gameObject.activeInHierarchy, Is.True, sway.image.name);
            Assert.That(layers.leaves.Length, Is.GreaterThan(0));
            foreach (var key in new[] { "typhoon_yard_pail", "typhoon_yard_ball", "typhoon_yard_chair", "typhoon_yard_rope" })
                Assert.That(PropVisible(c, key), Is.True, key);
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(), p => p.key == "yard_siga"),
                Is.False, "the Fire Hard 4 siga is hidden");
            Assert.That(c.Student.sleeveFlame == null || !c.Student.sleeveFlame.gameObject.activeInHierarchy, Is.True,
                "the Fire Hard 4 sleeve flame never shows on the Student in Easy 2");
            var dad = LevelDad(c);
            Assert.That(dad, Is.Not.Null, "Dad is in the Easy 2 cast");
            Assert.That(dad.Pose, Is.EqualTo(GrownUpPose.Kneel), "Dad ties things down");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_kneel_"));

            var swayStart = Array.ConvertAll(layers.sway, sway => sway.image.sprite);
            var swayPlaces = Array.ConvertAll(layers.sway, sway => ((RectTransform)sway.image.transform).anchoredPosition);
            var swayed = new bool[layers.sway.Length];
            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                for (var i = 0; i < swayed.Length; i++) swayed[i] |= layers.sway[i].image.sprite != swayStart[i];
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning before the Action Bar");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            // One second of game time, which is shorter in real time when the run passes -playSpeed.
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(swayed, Is.All.True, "the trees and the clothes sway");
            for (var i = 0; i < swayed.Length; i++)
                Assert.That(((RectTransform)layers.sway[i].image.transform).anchoredPosition, Is.EqualTo(swayPlaces[i]),
                    "a swaying thing stays in its place");
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True);
            Assert.That(AudioManager.WindLoopPlaying, Is.True, "the wind loop plays");
            Assert.That(AudioManager.WeatherQuiet, Is.True, "quietly, in a \"before\" Level");
            Assert.That(AudioManager.RainLoopPlaying, Is.False, "no Rain");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(2), "an Easy Level shows two Choices");
        }

        // Design T3: small leaves blow across the top band only, never within 40 art pixels of a person. The check
        // runs through the whole Safe Act-out, while the Student and Dad walk across the yard.
        [UnityTest]
        public IEnumerator TyphoonEasy2_LeavesStayInTheTopBand_AtLeast40PixelsFromTheStudentAndDad()
        {
            yield return StartLevel(EasyTwo);
            var c = Level();
            var layers = c.ActiveSetting.ActiveTyphoon.layers;
            var dad = LevelDad(c);
            // The open sky right of the Caption, clear of it and the Pause button at both sizes (moved on 2026-12-05).
            var band = new Rect(368f, 66f, 72f, 12f);
            var leafPlaces = new System.Collections.Generic.HashSet<Vector2>();

            void Check()
            {
                foreach (var leaf in layers.LeafArtRects())
                {
                    leafPlaces.Add(leaf.position);
                    Assert.That(leaf.xMin >= band.xMin && leaf.xMax <= band.xMax && leaf.yMin >= band.yMin
                                && leaf.yMax <= band.yMax, Is.True, "leaf " + leaf + " stays in the band " + band);
                    Assert.That(Gap(leaf, StudentFrame(c)), Is.GreaterThanOrEqualTo(40f), "leaf near the Student");
                    Assert.That(Gap(leaf, GrownUpFrame(dad)), Is.GreaterThanOrEqualTo(40f), "leaf near Dad");
                }
            }

            for (var t = 0f; !c.actionBar.IsVisible && t < 6f; t += Time.unscaledDeltaTime)
            {
                Check();
                yield return null;
            }
            Tap(c, "bring_inside");
            for (var t = 0f; !c.feedbackPanel.IsVisible && t < 20f; t += Time.unscaledDeltaTime)
            {
                Check();
                yield return null;
            }
            Assert.That(c.feedbackPanel.IsVisible, Is.True);
            Assert.That(leafPlaces.Count, Is.GreaterThan(10), "the leaves blow across the band");
        }

        [UnityTest]
        public IEnumerator TyphoonEasy2_SafeChoice_CarriesThePailIn_AndDadCarriesTheChair_Boy() => PlayEasyTwoSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonEasy2_SafeChoice_CarriesThePailIn_AndDadCarriesTheChair_Girl() => PlayEasyTwoSafe(StudentKind.Girl);

        IEnumerator PlayEasyTwoSafe(StudentKind kind)
        {
            yield return StartLevel(EasyTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = LevelDad(c);
            var pail = Prop(c, "typhoon_yard_pail");
            var chair = Prop(c, "typhoon_yard_chair");
            var pailParent = pail.transform.parent;

            Tap(c, "bring_inside");
            yield return WaitFor(() => pail.transform.IsChildOf(c.Student.transform), "the Student picks up the pail", 10f);
            var carryPrefix = kind == StudentKind.Boy ? "boy_carry_" : "girl_carry_";
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(carryPrefix), "the Student carries the pail", 10f);
            Assert.That(c.Student.FacingLeft, Is.True, "the house is to the left");
            yield return WaitFor(() => pail.transform.parent == pailParent, "the Student sets the pail down", 15f);
            Assert.That(c.Student.X, Is.EqualTo(42f));
            Assert.That(PropVisible(c, "typhoon_yard_pail"), Is.True, "the pail is down by the house");
            Assert.That(PropArtFrame(pail).Overlaps(StudentFrame(c)), Is.False, "the pail stays in view beside the Student");

            yield return WaitFor(() => dad.Pose == GrownUpPose.Carry, "Dad lifts the chair", 15f);
            Assert.That(PropVisible(c, "typhoon_yard_chair"), Is.False, "the chair is in Dad's arms");
            var carried = false;
            while (dad.Pose == GrownUpPose.Carry)
            {
                carried = true;
                Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_carry_"));
                Assert.That(dad.FacingLeft, Is.True, "Dad carries the chair toward the house");
                Assert.That(GrownUpFrame(dad).Overlaps(StudentFrame(c)), Is.False, "the chair is held clear of the Student");
                yield return null;
            }
            Assert.That(carried, Is.True);
            Assert.That(dad.X, Is.EqualTo(112f), "Dad stops by the house");
            Assert.That(PropVisible(c, "typhoon_yard_chair"), Is.True, "Dad sets the chair down");
            Assert.That(chair.AtStart, Is.False);
            Assert.That(PropArtFrame(chair).Overlaps(StudentFrame(c)), Is.False, "the chair is set down clear of the Student");
            Assert.That(PropArtFrame(pail).Overlaps(PropArtFrame(chair)), Is.False, "the pail and the chair stand apart");
            yield return SafeEndingCompletes(c, 42f);
        }

        // Keep playing stops beside the ball on clear grass. Try Again returns the Student, the props and Dad.
        [UnityTest]
        public IEnumerator TyphoonEasy2_PlayWithTheBall_StopsBesideTheBall_AndTryAgainResetsTheYard_Boy() =>
            PlayEasyTwoUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonEasy2_PlayWithTheBall_StopsBesideTheBall_AndTryAgainResetsTheYard_Girl() =>
            PlayEasyTwoUnsafe(StudentKind.Girl);

        IEnumerator PlayEasyTwoUnsafe(StudentKind kind)
        {
            yield return StartLevel(EasyTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = LevelDad(c);

            Tap(c, "play_ball");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWait, "Hmm, wait...", 10f);
            Assert.That(c.Student.X, Is.EqualTo(260f), "the Student stops beside the ball");
            Assert.That(PropVisible(c, "typhoon_yard_ball"), Is.True, "the ball stays on the grass");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.False);

            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(c.Student.X, Is.EqualTo(180f));
            foreach (var key in new[] { "typhoon_yard_pail", "typhoon_yard_ball", "typhoon_yard_chair", "typhoon_yard_rope" })
            {
                Assert.That(Prop(c, key).AtStart, Is.True, key);
                Assert.That(PropVisible(c, key), Is.True, key);
            }
            Assert.That(dad.AtStart, Is.True);
            Assert.That(dad.Pose, Is.EqualTo(GrownUpPose.Kneel));
            Assert.That(AudioManager.WindLoopPlaying, Is.True, "the light Wind goes on");
        }

        // Try Again after the stop puts the yard back, so the Safe Choice still carries the pail and the chair in.
        [UnityTest]
        public IEnumerator TyphoonEasy2_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(EasyTwo);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "play_ball");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "bring_inside");
            yield return SafeEndingCompletes(c, 42f);
            Assert.That(LevelDad(c).X, Is.EqualTo(112f));
        }

        // Fire Hard 4 shares the yard: it shows none of the Typhoon cast, and Easy 2 none of the Fire cast.
        [UnityTest]
        public IEnumerator FireHard4_InTheYard_ShowsNoTyphoonCast()
        {
            yield return StartLevel(FireYard);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"));
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Not.Null);
            Assert.That(c.Student.X, Is.EqualTo(181f));
            Assert.That(c.Student.sleeveFlame.gameObject.activeInHierarchy, Is.True, "Fire Hard 4 keeps its sleeve flame");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(), p => p.key.StartsWith("typhoon_")),
                Is.False, "no Typhoon prop shows");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(), who => who.kind == GrownUpKind.Dad),
                Is.False, "Dad is not in Fire Hard 4");
            Assert.That(AudioManager.WindLoopPlaying, Is.False);
        }

        static readonly LevelId NormalFive = new LevelId(Episode.Typhoon, Difficulty.Normal, 5);

        // Normal 5's places, in art pixels (ArtSource/README-rollout.md, Typhoon Batches 2, 3 and 6). The Tanod walks
        // behind the window glass (x 304 to 364), from behind the wall on its left to the middle of the window.
        const float WindowLeft = 304f, WindowRight = 364f, TanodAtWindow = 334f;

        static GrownUpActor Tanod(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Tanod);

        // The Tanod's 36 x 62 frame, centred on his feet. Behind the wall he is wholly outside the glass.
        static bool BehindTheWall(GrownUpActor tanod) =>
            tanod.X + 18f <= WindowLeft || tanod.X - 18f >= WindowRight;

        [Test]
        public void TyphoonNormal5_IsPlayable_AndStartsTheTyphoonEffect()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(NormalFive), Is.True);
            Assert.That(library.TryGet(NormalFive, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("home"));
            Assert.That(scenario.StartsTyphoonEffect, Is.True, "Normal 5 is a \"during\" Level");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design N5 and T3: heavy Rain, Wind and Dark Sky fade in, then the Tanod walks into the window from behind
        // the wall and calls through the megaphone in a speech bubble, then the Student is surprised.
        [UnityTest]
        public IEnumerator TyphoonNormal5_TheTanodWalksIntoTheWindow_AndCallsThroughTheMegaphone_AfterTheLayersFadeIn()
        {
            yield return StartLevel(NormalFive);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Normal 5 starts the Typhoon effect");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.layers.window.gameObject.activeInHierarchy, Is.True, "the storm shows in the window");
            Assert.That(typhoon.layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(c.Student.X, Is.EqualTo(177f));

            var tanod = Tanod(c);
            Assert.That(tanod, Is.Not.Null, "the Barangay Tanod is in the Normal 5 cast");
            Assert.That(typhoon.warner, Is.SameAs(tanod), "the Tanod says the warning");
            Assert.That(BehindTheWall(tanod), Is.True, "the Tanod starts behind the wall, out of the window");

            var walked = false;
            for (var t = 0f; t < 10f && !tanod.bubble.gameObject.activeSelf; t += Time.unscaledDeltaTime)
            {
                if (tanod.IsWalking)
                {
                    walked = true;
                    Assert.That(typhoon.layers.opacity.alpha, Is.EqualTo(1f), "the Tanod walks in after the layers fade in");
                    Assert.That(tanod.CurrentSprite.name, Does.StartWith("tanod_walk_"));
                    Assert.That(tanod.FacingLeft, Is.False, "the Tanod walks right, past the window");
                }
                Assert.That(c.actionBar.IsVisible, Is.False);
                yield return null;
            }
            Assert.That(walked, Is.True, "the Tanod walks past the window");
            Assert.That(tanod.bubble.gameObject.activeSelf, Is.True, "the megaphone warning shows");
            Assert.That(tanod.bubble.Line, Is.EqualTo(UIStrings.WarningTanodCreek));
            Assert.That(tanod.X, Is.EqualTo(TanodAtWindow), "the Tanod calls from the middle of the window");
            Assert.That(tanod.Pose, Is.EqualTo(GrownUpPose.Megaphone));
            Assert.That(tanod.CurrentSprite.name, Does.StartWith("tanod_megaphone_"));
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True, "heavy rain and wind play");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(3), "a Normal Level shows three Choices");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a typhoon never shakes the scene");
            Assert.That(tanod.AtStart, Is.True, "the Tanod stays at the window with the megaphone");
        }

        [UnityTest]
        public IEnumerator TyphoonNormal5_SafeChoice_TellsMom_AndBringsTheGoBagToTheDoor_Boy() => PlayNormalFiveSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal5_SafeChoice_TellsMom_AndBringsTheGoBagToTheDoor_Girl() => PlayNormalFiveSafe(StudentKind.Girl);

        IEnumerator PlayNormalFiveSafe(StudentKind kind)
        {
            yield return StartLevel(NormalFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var tanod = Tanod(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Normal 5 cast");
            var bag = Prop(c, "typhoon_go_bag");
            var bagParent = bag.transform.parent;
            Assert.That(PropVisible(c, "typhoon_go_bag"), Is.True);
            Assert.That(PropVisible(c, "typhoon_toy"), Is.True);

            Tap(c, "tell_tanod");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutTellMomTanod, "Mom, the Tanod!", 10f);
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_call_"));
            Assert.That(c.Student.FacingLeft, Is.True, "Mom is on the Student's left");
            Assert.That(BehindTheWall(tanod), Is.True, "the Tanod has walked on past the window");
            yield return WaitFor(() => bag.transform.IsChildOf(c.Student.transform), "the Student picks up the Go Bag", 10f);
            var carryPrefix = kind == StudentKind.Boy ? "boy_carry_" : "girl_carry_";
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(carryPrefix), "the Student carries the Go Bag", 10f);
            Assert.That(c.Student.FacingLeft, Is.True, "the door is to the left");
            yield return WaitFor(() => bag.transform.parent == bagParent, "the Student sets the Go Bag down by Mom", 15f);
            Assert.That(PropVisible(c, "typhoon_go_bag"), Is.True, "the Go Bag is down by the door");
            Assert.That(PropArtFrame(bag).Overlaps(StudentFrame(c)), Is.False, "the Go Bag stays in view beside the Student");

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(98f));
            Assert.That(mom.X, Is.EqualTo(72f), "Mom waits at the door");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the storm goes on outside");
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Keep playing sits down by the toy, and Go out to see the Tanod stops on clear floor before the sofa, under
        // the closed window. Try Again puts the Student, the Go Bag, the toy, Mom and the Tanod back.
        [UnityTest]
        public IEnumerator TyphoonNormal5_UnsafeChoices_StopOnClearFloor_AndTryAgainResetsTheCast_Boy() =>
            PlayNormalFiveUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal5_UnsafeChoices_StopOnClearFloor_AndTryAgainResetsTheCast_Girl() =>
            PlayNormalFiveUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalFiveUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var tanod = Tanod(c);
            var sitPrefix = kind == StudentKind.Boy ? "boy_sit_" : "girl_sit_";

            foreach (var (action, stopX) in new[] { ("keep_playing", 286f), ("see_tanod", 329f) })
            {
                Tap(c, action);
                // The hidden bubble keeps its last line after Try Again, so wait for it to show again.
                yield return WaitFor(() => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                if (action == "keep_playing")
                    Assert.That(c.Student.CurrentSprite.name, Does.StartWith(sitPrefix), "the Student sits with the toy");
                else
                    Assert.That(c.Student.FacingLeft, Is.False, "the Student looks toward the window");
                Assert.That(tanod.X, Is.EqualTo(TanodAtWindow), "the Tanod is still at the window");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(177f), action);
                foreach (var key in new[] { "typhoon_go_bag", "typhoon_toy" })
                {
                    Assert.That(Prop(c, key).AtStart, Is.True, action + ": " + key);
                    Assert.That(PropVisible(c, key), Is.True, action + ": " + key);
                }
                Assert.That(mom.AtStart, Is.True, action);
                Assert.That(tanod.AtStart, Is.True, action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        // Try Again after a stop puts everything back, so the Safe Choice still brings the Go Bag to Mom.
        [UnityTest]
        public IEnumerator TyphoonNormal5_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(NormalFive);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "keep_playing");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "tell_tanod");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.X, Is.EqualTo(98f));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        static readonly LevelId NormalTwo = new LevelId(Episode.Typhoon, Difficulty.Normal, 2);
        static readonly LevelId NormalFour = new LevelId(Episode.Typhoon, Difficulty.Normal, 4);

        // The right edge of the closed living room door, in art pixels (the door spans x 16 to 72). No Unsafe stop in
        // Normal 2 or Normal 4 reaches it.
        const float DoorRight = 72f;

        // Normal 2's props: the TV showing SIGNAL NO. 2, the school bag in the Student's hand and the same bag on the
        // floor by the table, the module booklet on the table and its copy drawn in front of the seated Student, and the
        // table front that hides the Student's legs. Try Again puts each back as it started.
        static readonly string[] NormalTwoProps =
        {
            "typhoon_tv_signal_2", "typhoon_school_bag", "typhoon_school_bag_floor", "typhoon_module",
            "typhoon_module_front", "typhoon_table_front",
        };

        static readonly string[] NormalTwoShownAtStart = { "typhoon_tv_signal_2", "typhoon_school_bag", "typhoon_module" };

        static void AssertNormalTwoAtStart(LevelController c, string when)
        {
            foreach (var key in NormalTwoProps)
            {
                Assert.That(Prop(c, key).AtStart, Is.True, when + ": " + key);
                Assert.That(PropVisible(c, key), Is.EqualTo(Array.IndexOf(NormalTwoShownAtStart, key) >= 0), when + ": " + key);
            }
            Assert.That(Prop(c, "typhoon_school_bag").transform.IsChildOf(c.Student.transform), Is.True,
                when + ": the school bag is back in the Student's hand");
        }

        [TestCase(2)]
        [TestCase(4)]
        public void TyphoonNormal2And4_ArePlayable_InTheHome_AndStartTheTyphoonEffect(int number)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, number);
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(level), Is.True);
            Assert.That(library.TryGet(level, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("home"));
            Assert.That(scenario.StartsTyphoonEffect, Is.True, level.Key + " is a \"during\" Level");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design N2, T3 and T4: heavy Rain, Wind and Dark Sky fade in at the window, then the TV says the warning in a
        // speech bubble, then the Student is surprised, then the Action Bar slides up. The Student starts in uniform
        // with the school bag in hand.
        [UnityTest]
        public IEnumerator TyphoonNormal2_TheTvSaysTheWarning_AfterTheLayersFadeIn_AndBeforeTheSurprisedPose()
        {
            yield return StartLevel(NormalTwo);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Normal 2 starts the Typhoon effect");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.layers.window.gameObject.activeInHierarchy, Is.True, "the storm shows in the window");
            Assert.That(typhoon.layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(c.Student.X, Is.EqualTo(144f));
            Assert.That(PropVisible(c, "typhoon_tv_signal_2"), Is.True, "the TV shows SIGNAL NO. 2");
            Assert.That(PropVisible(c, "typhoon_school_bag"), Is.True, "the Student holds the school bag");
            Assert.That(Prop(c, "typhoon_school_bag").transform.IsChildOf(c.Student.transform), Is.True);
            Assert.That(LevelMom(c), Is.Null, "nobody else is in the room");
            Assert.That(typhoon.warner, Is.Null, "no Grown-up says the warning");
            var bubble = typhoon.WarningBubble;
            Assert.That(bubble, Is.Not.Null, "the TV has a speech bubble");

            var blips = AudioManager.BlipsPlayed;
            for (var t = 0f; t < 10f && !bubble.gameObject.activeSelf; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.CurrentSprite.name, Does.Not.Contain("surprised"), "not surprised before the warning");
                Assert.That(c.actionBar.IsVisible, Is.False);
                yield return null;
            }
            Assert.That(bubble.gameObject.activeSelf, Is.True, "the TV warning shows");
            Assert.That(typhoon.layers.opacity.alpha, Is.EqualTo(1f), "the warning comes after the layers fade in");
            Assert.That(bubble.Line, Is.EqualTo(UIStrings.WarningClassesSuspended));
            Assert.That(AudioManager.BlipsPlayed, Is.EqualTo(blips + 1), "the warning plays one voice blip");
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "the warning is the only line");
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True, "heavy rain and wind play");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(3), "a Normal Level shows three Choices");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a typhoon never shakes the scene");
        }

        [UnityTest]
        public IEnumerator TyphoonNormal2_SafeChoice_PutsTheBagDown_SitsAtTheTable_AndWritesInTheModule_ThenStandsHappy_Boy() =>
            PlayNormalTwoSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal2_SafeChoice_PutsTheBagDown_SitsAtTheTable_AndWritesInTheModule_ThenStandsHappy_Girl() =>
            PlayNormalTwoSafe(StudentKind.Girl);

        IEnumerator PlayNormalTwoSafe(StudentKind kind)
        {
            yield return StartLevel(NormalTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            AssertNormalTwoAtStart(c, "start");
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";

            Tap(c, "do_module");
            yield return WaitFor(() => PropVisible(c, "typhoon_school_bag_floor"), "the Student puts the bag down", 10f);
            Assert.That(PropVisible(c, "typhoon_school_bag"), Is.False, "the bag is out of the Student's hand");
            Assert.That(c.Student.X, Is.EqualTo(180f), "the bag goes down by the table");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "crouch_"), "the Student crouches to set it down");

            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "sit_"), "the Student sits at the table", 10f);
            Assert.That(PropVisible(c, "typhoon_table_front"), Is.True, "the table hides the Student's legs");
            Assert.That(c.Student.X, Is.EqualTo(235f));
            Assert.That(c.Student.Y, Is.EqualTo(230f - 201f), "behind the table");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "pack_"), "the Student writes in the module", 10f);
            Assert.That(PropVisible(c, "typhoon_module_front"), Is.True, "the module lies in front of the Student");
            Assert.That(PropVisible(c, "typhoon_module"), Is.False);

            // Done writing, the Student stands up, steps out from behind the table and plays happy.
            yield return WaitFor(() => c.Student.Pose == StudentPose.Happy, "the Student stands up and plays happy", 10f);
            Assert.That(PropVisible(c, "typhoon_table_front"), Is.False, "the Student is out from behind the table");
            Assert.That(PropVisible(c, "typhoon_module"), Is.True, "the module lies on the table again");
            Assert.That(PropVisible(c, "typhoon_module_front"), Is.False);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(c.Student.X, Is.EqualTo(282f), "beside the table");
            Assert.That(c.Student.Y, Is.EqualTo(0f), "standing on the floor");
            Assert.That(PropArtFrame(Prop(c, "typhoon_school_bag_floor")).Overlaps(StudentFrame(c)), Is.False,
                "the bag stays in view on the floor");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the storm goes on outside");
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Walk to school carries the bag in both arms toward the door; Go out to play walks toward the door with the bag
        // still in hand. Both stop on clear floor inside the room, at clearly different points, short of the closed
        // door. Try Again puts the Student, the bag, the module and the table front back.
        [UnityTest]
        public IEnumerator TyphoonNormal2_UnsafeChoices_StopBeforeTheClosedDoor_AndTryAgainResetsTheCast_Boy() =>
            PlayNormalTwoUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal2_UnsafeChoices_StopBeforeTheClosedDoor_AndTryAgainResetsTheCast_Girl() =>
            PlayNormalTwoUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalTwoUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);

            foreach (var (action, stopX, stride) in new[] { ("walk_school", 95f, StudentPose.Carry), ("play_rain", 126f, StudentPose.Walk) })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.IsWalking, action + ": the Student walks", 5f);
                Assert.That(c.Student.Pose, Is.EqualTo(stride), action + ": the stride");
                // The hidden bubble keeps its last line after Try Again, so wait for it to show again.
                yield return WaitFor(() => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                Assert.That(c.Student.Y, Is.EqualTo(0f), action);
                Assert.That(c.Student.FacingLeft, Is.True, action + ": the Student faces the door");
                Assert.That(StudentFrame(c).xMin, Is.GreaterThan(DoorRight), action + " stops before the door");
                Assert.That(PropVisible(c, "typhoon_school_bag"), Is.True, action + ": the bag stays in hand");
                Assert.That(PropVisible(c, "typhoon_school_bag_floor"), Is.False, action + ": no bag on the floor");
                Assert.That(PropVisible(c, "typhoon_table_front"), Is.False, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(144f), action);
                AssertNormalTwoAtStart(c, action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        // Try Again after a stop puts the bag back in hand, so the Safe Choice still sets it down and sits to write.
        [UnityTest]
        public IEnumerator TyphoonNormal2_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(NormalTwo);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "play_rain");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "do_module");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.X, Is.EqualTo(282f));
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(PropVisible(c, "typhoon_school_bag_floor"), Is.True);
            Assert.That(PropVisible(c, "typhoon_school_bag"), Is.False);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Normal 2's TV, bag and module show only in Normal 2: Normal 5 shares the home and shows none of them.
        [UnityTest]
        public IEnumerator TyphoonNormal5_InTheHome_ShowsNoNormal2Prop()
        {
            yield return StartLevel(NormalFive);
            var c = Level();
            foreach (var prop in c.ActiveSetting.GetComponentsInChildren<LevelProp>())
                Assert.That(Array.IndexOf(NormalTwoProps, prop.key), Is.LessThan(0), prop.key + " shows in Normal 5");
            Assert.That(c.ActiveSetting.ActiveTyphoon.WarningBubble, Is.SameAs(Tanod(c).bubble));
        }

        static Transform WindowMangoes(TyphoonLayers layers) =>
            Array.Find(layers.GetComponentsInChildren<Transform>(true), t => t.name == "Window Mangoes");

        // Design N4, T3 and the spec: no warning bubble plays, and the Caption tells the situation. Through the window the
        // mangoes lie still on the grass; only the tree and the clothes on the line sway, and nothing flies. Mom sits
        // by the sofa, and the door stays closed.
        [UnityTest]
        public IEnumerator TyphoonNormal4_HasNoWarning_TheMangoesLieStill_AndOnlyTheTreeAndTheClothesSway()
        {
            yield return StartLevel(NormalFour);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Normal 4 starts the Typhoon effect");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.WarningBubble, Is.Null, "Normal 4 has no warning bubble");
            Assert.That(string.IsNullOrEmpty(typhoon.warning), Is.True);
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(layers.window.gameObject.activeInHierarchy, Is.True, "the storm and the swaying tree in the window");
            Assert.That(layers.sway.Length, Is.EqualTo(1), "only the clothes on the line sway beside the tree");
            Assert.That(layers.sway[0].image.gameObject.activeInHierarchy, Is.True);
            Assert.That(layers.leaves.Length, Is.EqualTo(0), "no leaves blow past the window");
            var mangoes = WindowMangoes(layers);
            Assert.That(mangoes, Is.Not.Null, "the mangoes lie on the grass outside the window");
            Assert.That(mangoes.gameObject.activeInHierarchy, Is.True);
            Assert.That(c.Student.X, Is.EqualTo(165f));
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Normal 4 cast");
            Assert.That(mom.X, Is.EqualTo(319f));
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit), "Mom sits by the sofa");

            var mangoSprite = mangoes.GetComponent<UnityEngine.UI.Image>().sprite;
            var mangoPlace = ((RectTransform)mangoes).anchoredPosition;
            var windowStart = layers.window.sprite;
            var clothesStart = layers.sway[0].image.sprite;
            var clothesPlace = ((RectTransform)layers.sway[0].image.transform).anchoredPosition;
            bool treeSwayed = false, clothesSwayed = false, surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning bubble");
                Assert.That(mom.bubble == null || !mom.bubble.gameObject.activeSelf, Is.True, "Mom says no warning");
                Assert.That(mangoes.GetComponent<UnityEngine.UI.Image>().sprite, Is.SameAs(mangoSprite), "the mangoes lie still");
                Assert.That(((RectTransform)mangoes).anchoredPosition, Is.EqualTo(mangoPlace), "no mango falls through the air");
                Assert.That(((RectTransform)layers.sway[0].image.transform).anchoredPosition, Is.EqualTo(clothesPlace),
                    "the clothes sway in their place");
                treeSwayed |= layers.window.sprite != windowStart;
                clothesSwayed |= layers.sway[0].image.sprite != clothesStart;
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(treeSwayed, Is.True, "the tree sways");
            Assert.That(clothesSwayed, Is.True, "the clothes sway");
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(3));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal4_SafeChoice_WalksAwayFromTheDoor_AndSitsBesideMom_ThenStandsHappy_Boy() => PlayNormalFourSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal4_SafeChoice_WalksAwayFromTheDoor_AndSitsBesideMom_ThenStandsHappy_Girl() => PlayNormalFourSafe(StudentKind.Girl);

        IEnumerator PlayNormalFourSafe(StudentKind kind)
        {
            yield return StartLevel(NormalFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";

            Tap(c, "stay_inside");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks", 5f);
            Assert.That(c.Student.FacingLeft, Is.False, "away from the door, toward Mom");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "sit_"), "the Student sits beside Mom", 10f);
            Assert.That(c.Student.X, Is.EqualTo(292f));
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "beside Mom");
            // Then the Student stands up beside Mom and plays happy.
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy), "the Student stands and plays happy");
            Assert.That(c.Student.X, Is.EqualTo(292f));
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "still beside Mom");
            Assert.That(mom.AtStart, Is.True, "Mom stays sitting by the sofa");
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Pick up the mangoes stops on clear floor; Bring in the clothes stops 30 pixels nearer the closed door and reaches
        // toward the knob without touching it. Try Again puts the Student and Mom back.
        [UnityTest]
        public IEnumerator TyphoonNormal4_UnsafeChoices_StopBeforeTheClosedDoor_AndTryAgainResetsTheCast_Boy() =>
            PlayNormalFourUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal4_UnsafeChoices_StopBeforeTheClosedDoor_AndTryAgainResetsTheCast_Girl() =>
            PlayNormalFourUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalFourUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);

            foreach (var (action, stopX) in new[] { ("pick_mangoes", 120f), ("bring_clothes", 90f) })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                Assert.That(c.Student.FacingLeft, Is.True, action + ": the Student faces the door");
                Assert.That(StudentFrame(c).xMin, Is.GreaterThan(DoorRight), action + " stops before the door");
                if (action == "bring_clothes")
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Reach), "reaches toward the knob");
                Assert.That(mom.AtStart, Is.True, action + ": Mom stays by the sofa");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(165f), action);
                Assert.That(mom.AtStart, Is.True, action);
                Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit), action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        // Try Again after a stop puts everything back, so the Safe Choice still ends happy beside Mom.
        [UnityTest]
        public IEnumerator TyphoonNormal4_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(NormalFour);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "bring_clothes");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "stay_inside");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.X, Is.EqualTo(292f));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        static readonly LevelId NormalThree = new LevelId(Episode.Typhoon, Difficulty.Normal, 3);
        const string BedroomDoorOpen = "typhoon_bedroom_door_open";
        const string BedroomDoorClosed = "typhoon_bedroom_door_closed";

        // The bedroom window with its rattle frame, in art pixels from the upper left (ArtSource/README-rollout.md,
        // Typhoon Batch 2, window registration: the 72 x 92 rattle frame at (48,54)).
        static readonly Rect BedroomWindow = new Rect(48f, 54f, 72f, 92f);

        static bool AnyWindowOpen(LevelController c) =>
            Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(), p => p.key.Contains("window_open"));

        static void AssertNormalThreeAtStart(LevelController c, GrownUpActor mom, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(290f), when + ": the Student's start");
            Assert.That(c.Student.Y, Is.EqualTo(0f), when);
            Assert.That(PropVisible(c, BedroomDoorOpen), Is.False, when + ": the bedroom door is closed");
            Assert.That(PropVisible(c, BedroomDoorClosed), Is.True, when + ": the closed bedroom door shows");
            Assert.That(Shown(mom), Is.False, when + ": Mom is not in the doorway yet");
            Assert.That(AnyWindowOpen(c), Is.False, when + ": the window stays closed");
        }

        [Test]
        public void TyphoonNormal3_IsPlayable_InTheBedroom_AndStartsTheTyphoonEffect()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(NormalThree), Is.True);
            Assert.That(library.TryGet(NormalThree, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("bedroom"));
            Assert.That(scenario.StartsTyphoonEffect, Is.True);
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design N3, T3 and the spec: heavy Rain, Wind and Dark Sky show in the bedroom window, which rattles on its
        // own frames in its place. No warning bubble plays: the Caption tells the situation. The door and the window
        // stay closed, Mom is not in the room yet, and nothing flies.
        [UnityTest]
        public IEnumerator TyphoonNormal3_HasNoWarning_AndTheClosedWindowRattlesInTheWind()
        {
            yield return StartLevel(NormalThree);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("bedroom_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Normal 3 starts the Typhoon effect");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.WarningBubble, Is.Null, "Normal 3 has no warning bubble");
            Assert.That(string.IsNullOrEmpty(typhoon.warning), Is.True);
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(layers.window.gameObject.activeInHierarchy, Is.True, "the storm in the window");
            Assert.That(layers.window.sprite.name, Does.StartWith("bedroom_window_storm_"));
            Assert.That(layers.sway.Length, Is.EqualTo(1), "the window rattles");
            var rattle = layers.sway[0].image;
            Assert.That(rattle.gameObject.activeInHierarchy, Is.True);
            Assert.That(rattle.sprite.name, Does.StartWith("bedroom_window_rattle_"));
            Assert.That(layers.leaves.Length, Is.EqualTo(0), "no leaves blow past the window");
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Normal 3 cast");
            AssertNormalThreeAtStart(c, mom, "start");

            var rattleStart = rattle.sprite;
            var rattlePlace = rattle.rectTransform.anchoredPosition;
            bool rattled = false, surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning bubble");
                Assert.That(rattle.rectTransform.anchoredPosition, Is.EqualTo(rattlePlace), "the window rattles in its place");
                Assert.That(AnyWindowOpen(c), Is.False, "the window stays closed");
                rattled |= rattle.sprite != rattleStart;
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            Assert.That(rattled, Is.True, "the window rattles");
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(3));
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, "nothing shakes");
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonNormal3_SafeChoice_WalksToTheDoor_WhichOpens_AndGoesOutWithMom_Boy() =>
            PlayNormalThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal3_SafeChoice_WalksToTheDoor_WhichOpens_AndGoesOutWithMom_Girl() =>
            PlayNormalThreeSafe(StudentKind.Girl);

        IEnumerator PlayNormalThreeSafe(StudentKind kind)
        {
            yield return StartLevel(NormalThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);

            Tap(c, "living_room");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks", 5f);
            Assert.That(c.Student.FacingLeft, Is.False, "away from the window, toward the door");
            yield return WaitFor(() => PropVisible(c, BedroomDoorOpen), "the bedroom door opens", 10f);
            Assert.That(c.Student.X, Is.EqualTo(320f), "the Student is at the door when it opens");
            Assert.That(PropVisible(c, BedroomDoorClosed), Is.False, "the closed door gives way to the open one");
            yield return WaitFor(() => Shown(mom), "Mom waits in the doorway", 5f);
            Assert.That(mom.X, Is.EqualTo(363f));
            Assert.That(mom.Y, Is.EqualTo(230f - 211f), "Mom stands in the doorway");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(c.Student.X, Is.EqualTo(349f), "the Student goes out with Mom");
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "beside Mom");
            Assert.That(mom.X, Is.EqualTo(363f), "Mom waits in the doorway");
            Assert.That(AnyWindowOpen(c), Is.False, "the window stays closed");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the storm goes on outside");
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Watch the storm stops at the bed's end; Open the window walks nearer and reaches up toward the latch, well short
        // of the window. Both stop on clear floor with the window closed. Try Again closes the door and puts the Student
        // and Mom back.
        [UnityTest]
        public IEnumerator TyphoonNormal3_UnsafeChoices_StopShortOfTheClosedWindow_AndTryAgainResetsTheCast_Boy() =>
            PlayNormalThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonNormal3_UnsafeChoices_StopShortOfTheClosedWindow_AndTryAgainResetsTheCast_Girl() =>
            PlayNormalThreeUnsafe(StudentKind.Girl);

        IEnumerator PlayNormalThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(NormalThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);

            foreach (var (action, stopX, stopPose) in new[]
            {
                ("watch_window", 225f, StudentPose.Wait), ("open_window", 143f, StudentPose.ReachUp),
            })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.IsWalking, action + ": the Student walks", 5f);
                Assert.That(c.Student.FacingLeft, Is.True, action + ": toward the window");
                yield return WaitFor(() => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                Assert.That(c.Student.Y, Is.EqualTo(0f), action);
                Assert.That(c.Student.Pose, Is.EqualTo(stopPose), action);
                Assert.That(StudentFrame(c).xMin, Is.GreaterThan(BedroomWindow.xMax), action + " stops well short of the window");
                Assert.That(Gap(StudentFrame(c), BedroomWindow), Is.GreaterThan(0f), action);
                Assert.That(AnyWindowOpen(c), Is.False, action + ": the window stays closed");
                Assert.That(PropVisible(c, BedroomDoorOpen), Is.False, action + ": the door stays closed");
                Assert.That(PropVisible(c, BedroomDoorClosed), Is.True, action);
                Assert.That(Shown(mom), Is.False, action);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                AssertNormalThreeAtStart(c, mom, action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        // Try Again after a stop puts everything back, so the Safe Choice still opens the door and ends beside Mom.
        [UnityTest]
        public IEnumerator TyphoonNormal3_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(NormalThree);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "open_window");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "living_room");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 20f);
            Assert.That(c.Student.X, Is.EqualTo(349f));
            Assert.That(PropVisible(c, BedroomDoorOpen), Is.True);
            Assert.That(Shown(Mom(c)), Is.True);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Earthquake Normal 1 and Fire Hard 1 share the bedroom and show none of the Normal 3 cast.
        [UnityTest]
        public IEnumerator EarthquakeNormal1AndFireHard1_InTheBedroom_ShowNoTyphoonCast()
        {
            foreach (var level in new[]
            {
                new LevelId(Episode.Earthquake, Difficulty.Normal, 1), new LevelId(Episode.Fire, Difficulty.Hard, 1),
            })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("bedroom_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
                foreach (var prop in c.ActiveSetting.GetComponentsInChildren<LevelProp>())
                    Assert.That(prop.key, Does.Not.StartWith("typhoon_"), level.Key);
                Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(), l => l.gameObject.activeInHierarchy),
                    Is.False, level.Key + " shows no storm in the window");
            }
        }

        static readonly LevelId HardOne = new LevelId(Episode.Typhoon, Difficulty.Hard, 1);

        // Hard 1's places on the storm street, in art pixels (ArtSource/README-rollout.md, Typhoon Batch 7, Hard 1).
        // Actors stand on their own rows: the Student on row 232, Mom on 226 and the Tanod on 218.
        const float HardOneStudentX = 210f, HardOneMomX = 246f, HardOneTanodX = 407f;
        const float HardOneStudentY = 230f - 232f, HardOneMomY = 230f - 226f, HardOneTanodY = 230f - 218f;

        static void AssertHardOneAtStart(LevelController c, GrownUpActor mom, GrownUpActor tanod, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(HardOneStudentX), when + ": the Student's start");
            Assert.That(c.Student.Y, Is.EqualTo(HardOneStudentY), when);
            Assert.That(mom.X, Is.EqualTo(HardOneMomX), when + ": Mom at her start");
            Assert.That(mom.Y, Is.EqualTo(HardOneMomY), when);
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_walk_gobag_"), when + ": Mom has the Go Bag");
            Assert.That(tanod.X, Is.EqualTo(HardOneTanodX), when + ": the Tanod at his start");
            Assert.That(tanod.Y, Is.EqualTo(HardOneTanodY), when);
            Assert.That(tanod.Pose, Is.EqualTo(GrownUpPose.Megaphone), when + ": the Tanod holds the megaphone");
        }

        [Test]
        public void TyphoonHard1_IsPlayable_OnTheStormStreet_AndStartsStill()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(HardOne), Is.True);
            Assert.That(library.TryGet(HardOne, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("street_storm"));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "Hard 1 is a \"before\" Level");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design H1 and T3: light Rain and Dark Sky from the first frame. Hard 1 starts still: no fade-in, no warning
        // bubble and no surprised pose, and the Action Bar shows after 1 second. The Caption tells what the Tanod says;
        // he stands in the megaphone pose with no bubble. Mom holds the Go Bag. Nothing shakes.
        [UnityTest]
        public IEnumerator TyphoonHard1_StartsStill_WithLightRainAndDarkSky_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardOne);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_storm_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null, "no Fire on the storm street");
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Hard 1 shows the Typhoon layers");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Light), "light Rain");
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.EqualTo(1f), "the layers show from the first frame, with no fade-in");
            Assert.That(layers.rain.gameObject.activeInHierarchy, Is.True, "the light Rain covers the street");
            Assert.That(layers.darkSky.gameObject.activeInHierarchy, Is.True, "Dark Sky over the street");
            Assert.That(layers.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_street_storm"));
            Assert.That(layers.LeafArtRects(), Is.Empty, "nothing blows through the air");
            var mom = Mom(c);
            var tanod = Tanod(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Hard 1 cast");
            Assert.That(tanod, Is.Not.Null, "the Tanod is in the Hard 1 cast");
            AssertHardOneAtStart(c, mom, tanod, "start");

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning before the Action Bar");
                Assert.That(tanod.bubble == null || !tanod.bubble.gameObject.activeSelf, Is.True, "the Tanod has no bubble");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            // One second of game time, which is shorter in real time when the run passes -playSpeed.
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, "nothing shakes");
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the light rain loop plays");
            Assert.That(AudioManager.HeavyRainPlaying, Is.False, "light, not heavy, Rain");
            Assert.That(AudioManager.WeatherQuiet, Is.True, "quietly, in a \"before\" Level");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
        }

        [UnityTest]
        public IEnumerator TyphoonHard1_SafeChoice_WalksWithMomBehindTheTanodToTheRouteSign_Boy() =>
            PlayHardOneSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard1_SafeChoice_WalksWithMomBehindTheTanodToTheRouteSign_Girl() =>
            PlayHardOneSafe(StudentKind.Girl);

        // Design H1: the Tanod leads on toward the evacuation route sign (at x 379, pointing right), and the Student
        // walks with Mom behind him. They finish at x 380, 404 and 442 (Typhoon Batch 7) and the Student says "All ready!".
        IEnumerator PlayHardOneSafe(StudentKind kind)
        {
            yield return StartLevel(HardOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);
            var tanod = Tanod(c);

            Tap(c, "evac_route");
            yield return WaitFor(() => tanod.X > HardOneTanodX, "the Tanod leads the way", 5f);
            Assert.That(tanod.FacingLeft, Is.False, "toward the route sign");
            yield return WaitFor(() => c.Student.IsWalking && mom.X > HardOneMomX, "the Student walks with Mom", 8f);
            Assert.That(c.Student.FacingLeft, Is.False, "toward the route sign");
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_walk_gobag_"), "Mom carries the Go Bag");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 20f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(c.Student.X, Is.EqualTo(380f), "the Student reaches the route sign");
            Assert.That(c.Student.Y, Is.EqualTo(HardOneStudentY));
            Assert.That(mom.X, Is.EqualTo(404f), "Mom walks beside the Student");
            Assert.That(tanod.X, Is.EqualTo(442f), "the Tanod leads ahead");
            Assert.That(c.Student.X, Is.LessThan(mom.X), "behind Mom and the Tanod");
            Assert.That(mom.X, Is.LessThan(tanod.X));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Each Unsafe Choice stops on clear pavement: the toy stop and the stay stop back toward the house at x 87 and
        // 57, and Run ahead at x 320, past Mom and before the Tanod.
        // Mom and the Tanod stay put, and Try Again puts everyone back.
        [UnityTest]
        public IEnumerator TyphoonHard1_UnsafeChoices_StopOnClearGround_AndTryAgainResetsTheCast_Boy() =>
            PlayHardOneUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard1_UnsafeChoices_StopOnClearGround_AndTryAgainResetsTheCast_Girl() =>
            PlayHardOneUnsafe(StudentKind.Girl);

        IEnumerator PlayHardOneUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardOne, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = Mom(c);
            var tanod = Tanod(c);
            var stops = new System.Collections.Generic.List<float>();

            foreach (var (action, stopX) in new[] { ("back_for_toy", 87f), ("run_ahead", 320f), ("stay_home", 57f) })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.IsWalking, action + ": the Student walks", 5f);
                Assert.That(c.Student.FacingLeft, Is.EqualTo(action != "run_ahead"), action + ": only Run ahead goes toward the route sign");
                yield return WaitFor(() => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 10f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear ground");
                Assert.That(c.Student.Y, Is.EqualTo(HardOneStudentY), action + " stays on the pavement");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Wait), action);
                Assert.That(mom.X, Is.EqualTo(HardOneMomX), action + ": Mom stays");
                Assert.That(tanod.X, Is.EqualTo(HardOneTanodX), action + ": the Tanod stays");
                stops.Add(c.Student.X);
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                AssertHardOneAtStart(c, mom, tanod, action);
                Assert.That(AudioManager.RainLoopPlaying, Is.True, "the rain goes on");
            }
            Assert.That(stops, Is.Unique, "each Unsafe Choice stops at its own place");
        }

        // Try Again after a stop puts everyone back, so the Safe Choice still reaches the route sign.
        [UnityTest]
        public IEnumerator TyphoonHard1_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(HardOne);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "run_ahead");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Tap(c, "evac_route");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 25f);
            Assert.That(c.Student.X, Is.EqualTo(380f));
            Assert.That(Mom(c).X, Is.EqualTo(404f));
            Assert.That(Tanod(c).X, Is.EqualTo(442f));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Fire Hard 6 still plays on the Fire street, which keeps its vendor and shows none of the storm.
        [UnityTest]
        public IEnumerator FireHard6_StaysOnTheFireStreet_WithNoTyphoonCast()
        {
            var level = new LevelId(Episode.Fire, Difficulty.Hard, 6);
            yield return StartLevel(level);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_v2"), level.Key);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Not.Null, "Fire Hard 6 still starts the Fire effect");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true), l => l != null), Is.False,
                "the Fire street has no Typhoon layers");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(true), g => g.kind == GrownUpKind.Tanod),
                Is.False, "no Tanod on the Fire street");
        }

        static readonly LevelId HardTwo = new LevelId(Episode.Typhoon, Difficulty.Hard, 2);

        // Hard 2's places on the coast, in art pixels (ArtSource/README-rollout.md, Typhoon Batch 8, Act-outs). Feet
        // stand on their own rows: the Student starts on row 238 by the radio at Lola's house and Dad on row 236.
        const float HardTwoStudentX = 216f, HardTwoDadX = 252f;
        const float HardTwoStudentY = 230f - 238f, HardTwoDadY = 230f - 236f;
        // The Safe ending at the Evacuation Center sign: the Student at (364,175) and Dad at (390,159).
        const float HardTwoSignX = 364f, HardTwoSignY = 230f - 175f, HardTwoDadSignX = 390f, HardTwoDadSignY = 230f - 159f;
        // The ticket's limit: no wave comes within 40 art pixels of a person.
        const float WaveClearance = 40f;

        static GrownUpActor Dad(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Dad);

        // The art rectangle, in art pixels from the upper left, of an image placed in the 1920 x 1080 cast.
        static Rect ArtRectOf(RectTransform r) =>
            new Rect(r.anchoredPosition.x / 4f, 270f - r.anchoredPosition.y / 4f - r.sizeDelta.y / 4f,
                r.sizeDelta.x / 4f, r.sizeDelta.y / 4f);

        static TyphoonSway CoastWaves(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveTyphoon.layers.sway, s => s.frames[0].name == "coast_waves_0");

        // The whole wave rectangle stays at least 40 art pixels from the Student's 32 x 50 frame and Dad's 36 x 62.
        static void AssertClearOfTheWaves(LevelController c, string when)
        {
            var waves = ArtRectOf(CoastWaves(c).image.rectTransform);
            Assert.That(Gap(waves, StudentFrame(c)), Is.GreaterThanOrEqualTo(WaveClearance), when + ": the Student");
            Assert.That(Gap(waves, GrownUpFrame(Dad(c))), Is.GreaterThanOrEqualTo(WaveClearance), when + ": Dad");
        }

        // Plays one frame at a time until the condition holds, checking the wave clearance on every frame.
        static IEnumerator WaitClearOfTheWaves(LevelController c, Func<bool> condition, string what, float timeout)
        {
            for (var t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime)
            {
                AssertClearOfTheWaves(c, what);
                yield return null;
            }
            Assert.That(condition(), Is.True, "timed out waiting for " + what);
            AssertClearOfTheWaves(c, what);
        }

        static void AssertHardTwoAtStart(LevelController c, GrownUpActor dad, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(HardTwoStudentX), when + ": the Student's start by the radio");
            Assert.That(c.Student.Y, Is.EqualTo(HardTwoStudentY), when);
            Assert.That(dad.X, Is.EqualTo(HardTwoDadX), when + ": Dad at his start");
            Assert.That(dad.Y, Is.EqualTo(HardTwoDadY), when);
            Assert.That(dad.Pose, Is.EqualTo(GrownUpPose.Idle), when + ": Dad stands still");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_idle_"), when + ": Dad's still frame, feet together");
            AssertClearOfTheWaves(c, when);
        }

        [Test]
        public void TyphoonHard2_IsPlayable_OnTheCoast()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(HardTwo), Is.True);
            Assert.That(library.TryGet(HardTwo, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("coast"));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "Hard 2 is a \"before\" Level");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design H2 and T3: light Rain, Wind and Dark Sky from the first frame. The light Rain and the overcast sky are
        // painted into bg_coast (Typhoon Batch 8), so the coast draws no Rain or Dark Sky layer over them; the Wind
        // moves the waves (180 ms), the palm (200 ms) and the leaves in their band. Hard 2 starts still: no fade-in, no
        // warning bubble (the Caption tells what the radio says) and no surprised pose, and the Action Bar shows after
        // 1 second. The radio plays on Lola's doorstep, the shells lie at the foot of the steps, and nothing shakes.
        [UnityTest]
        public IEnumerator TyphoonHard2_StartsStill_WithRainWindAndDarkSky_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardTwo);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("coast_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null, "no Fire on the coast");
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the coast never shakes");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(true),
                i => i.sprite != null && i.sprite.name == "bg_coast"), Is.True, "the Storm Surge coast, not the beach");
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Hard 2 shows the Typhoon layers");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Light), "light Rain");
            Assert.That(typhoon.Wind, Is.True, "Wind");
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.EqualTo(1f), "the layers show from the first frame, with no fade-in");
            Assert.That(layers.rain, Is.Null, "the light Rain is painted into bg_coast");
            Assert.That(layers.darkSky, Is.Null, "the overcast sky is painted into bg_coast");
            var waves = CoastWaves(c);
            Assert.That(waves, Is.Not.Null, "the waves loop behind the sea wall");
            Assert.That(waves.image.gameObject.activeInHierarchy, Is.True);
            Assert.That(waves.frames.Length, Is.EqualTo(4));
            Assert.That(waves.frameSeconds, Is.EqualTo(0.18f), "the waves change every 180 ms");
            Assert.That(ArtRectOf(waves.image.rectTransform), Is.EqualTo(new Rect(0f, 85f, 205f, 39f)), "the waves at (0,85)");
            var palm = Array.Find(layers.sway, s => s.frames[0].name == "coast_palm_sway_0");
            Assert.That(palm, Is.Not.Null, "the palm sways in the Wind");
            Assert.That(palm.image.gameObject.activeInHierarchy, Is.True);
            Assert.That(palm.frameSeconds, Is.EqualTo(0.2f), "the palm changes every 200 ms");
            Assert.That(ArtRectOf(palm.image.rectTransform), Is.EqualTo(new Rect(119f, 36f, 77f, 49f)), "the palm at (119,36)");
            Assert.That(PropVisible(c, "coast_radio_on"), Is.True, "the radio plays on Lola's doorstep");
            Assert.That(ArtRectOf(Prop(c, "coast_radio_on").image.rectTransform), Is.EqualTo(new Rect(209f, 150f, 28f, 30f)));
            Assert.That(PropVisible(c, "coast_shells"), Is.True, "the shells lie on the sand at the foot of the steps");
            Assert.That(ArtRectOf(Prop(c, "coast_shells").image.rectTransform), Is.EqualTo(new Rect(125f, 137f, 19f, 7f)));
            var dad = Dad(c);
            Assert.That(dad, Is.Not.Null, "Dad is in the Hard 2 cast");
            AssertHardTwoAtStart(c, dad, "start");

            var surprised = false;
            var leaves = 0;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning before the Action Bar");
                foreach (var leaf in layers.LeafArtRects())
                {
                    leaves++;
                    Assert.That(leaf.xMin >= 12f && leaf.xMax <= 116f && leaf.yMin >= 55f && leaf.yMax <= 58f, Is.True,
                        "a leaf stays within x 12 to 115 and y 55 to 57: " + leaf);
                }
                yield return null;
            }
            Assert.That(leaves, Is.GreaterThan(0), "leaves blow in the Wind");
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            // One second of game time, which is shorter in real time when the run passes -playSpeed.
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "a \"before\" Level starts still");
            Assert.That(AudioManager.RainLoopPlaying, Is.True, "the light rain loop plays");
            Assert.That(AudioManager.HeavyRainPlaying, Is.False, "light, not heavy, Rain");
            Assert.That(AudioManager.WindLoopPlaying, Is.True, "the wind loop plays");
            Assert.That(AudioManager.WeatherQuiet, Is.True, "quietly, in a \"before\" Level");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
        }

        [UnityTest]
        public IEnumerator TyphoonHard2_SafeChoice_WalksWithDadUpThePathToTheEvacuationCenterSign_Boy() =>
            PlayHardTwoSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard2_SafeChoice_WalksWithDadUpThePathToTheEvacuationCenterSign_Girl() =>
            PlayHardTwoSafe(StudentKind.Girl);

        // Design H2: the Student turns onto the uphill path and climbs with Dad, away from the sea, to the Evacuation
        // Center sign: (262,236), (320,203) and (364,175), with Dad at (281,222), (342,190) and (390,159) (Typhoon
        // Batch 8). There the Student faces right and says "All ready!", the Reaction centred at (320,124).
        IEnumerator PlayHardTwoSafe(StudentKind kind)
        {
            yield return StartLevel(HardTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = Dad(c);

            Tap(c, "evac_center");
            yield return WaitClearOfTheWaves(c, () => c.Student.IsWalking && dad.X > HardTwoDadX, "the Student walks with Dad", 8f);
            Assert.That(c.Student.FacingLeft, Is.False, "toward the path, away from the sea");
            yield return WaitClearOfTheWaves(c, () => c.Student.Y > HardTwoStudentY + 20f, "the climb up the path", 15f);
            Assert.That(dad.X, Is.GreaterThan(c.Student.X), "Dad walks beside the Student");
            yield return WaitClearOfTheWaves(c, () => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 25f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(c.Student.FacingLeft, Is.False);
            Assert.That(c.Student.X, Is.EqualTo(HardTwoSignX), "the Student reaches the Evacuation Center sign");
            Assert.That(c.Student.Y, Is.EqualTo(HardTwoSignY));
            Assert.That(dad.X, Is.EqualTo(HardTwoDadSignX), "Dad beside the Student");
            Assert.That(dad.Y, Is.EqualTo(HardTwoDadSignY));
            // The 67 x 26 Reaction centred at (320,124) clears the sign at (365,68) to (442,92).
            var reaction = (RectTransform)c.Student.bubble.transform;
            var centre = new Vector2(c.Student.X + reaction.anchoredPosition.x / 4f,
                230f - c.Student.Y - 50f - reaction.anchoredPosition.y / 4f - reaction.sizeDelta.y / 8f);
            Assert.That(reaction.sizeDelta, Is.EqualTo(new Vector2(268f, 104f)), "the 67 x 26 Reaction");
            Assert.That(centre, Is.EqualTo(new Vector2(320f, 124f)), "the Reaction centred at (320,124)");
            Assert.That(Gap(new Rect(centre.x - 33.5f, centre.y - 13f, 67f, 26f), new Rect(365f, 68f, 77f, 24f)),
                Is.GreaterThan(0f), "the Reaction clears the sign");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Each Unsafe Choice walks toward the sea and stops on the road, well back from the sea wall and above the
        // steps: the watch stop at (91,235), the swim stop at the top of the steps (157,222) and the shells stop at
        // (123,222), crouched, 34 px apart from it. Dad stays by the radio, and Try Again puts everyone back.
        [UnityTest]
        public IEnumerator TyphoonHard2_UnsafeChoices_StopOnTheRoad_AndTryAgainResetsTheCast_Boy() =>
            PlayHardTwoUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard2_UnsafeChoices_StopOnTheRoad_AndTryAgainResetsTheCast_Girl() =>
            PlayHardTwoUnsafe(StudentKind.Girl);

        IEnumerator PlayHardTwoUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardTwo, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = Dad(c);
            var stops = new System.Collections.Generic.List<Vector2>();

            foreach (var (action, stopX, stopRow, pose) in new[]
            {
                ("watch_waves", 91f, 235f, StudentPose.Wait),
                ("swim", 157f, 222f, StudentPose.Wait),
                ("shells", 123f, 222f, StudentPose.Crouch),
            })
            {
                Tap(c, action);
                yield return WaitClearOfTheWaves(c, () => c.Student.IsWalking, action + ": the Student walks", 5f);
                Assert.That(c.Student.FacingLeft, Is.True, action + ": toward the sea");
                yield return WaitClearOfTheWaves(c,
                    () => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 12f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on the road");
                Assert.That(c.Student.Y, Is.EqualTo(230f - stopRow), action + " stays on the road side, above the steps");
                Assert.That(c.Student.Pose, Is.EqualTo(pose), action);
                Assert.That(dad.X, Is.EqualTo(HardTwoDadX), action + ": Dad stays by the radio");
                Assert.That(dad.Y, Is.EqualTo(HardTwoDadY), action);
                // The Reaction shows above the Student on the road.
                Assert.That(((RectTransform)c.Student.bubble.transform).anchoredPosition, Is.EqualTo(new Vector2(0f, 8f)), action);
                stops.Add(new Vector2(c.Student.X, c.Student.Y));
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                AssertHardTwoAtStart(c, dad, action);
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
            Assert.That(stops, Is.Unique, "each Unsafe Choice stops at its own place");
            Assert.That(Vector2.Distance(stops[1], stops[2]), Is.EqualTo(34f), "the swim and shells stops stay 34 px apart");
        }

        // Try Again after a stop puts everyone back, so the Safe Choice still reaches the sign.
        [UnityTest]
        public IEnumerator TyphoonHard2_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(HardTwo);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "swim");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertHardTwoAtStart(c, Dad(c), "after Try Again");
            Tap(c, "evac_center");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 25f);
            Assert.That(c.Student.X, Is.EqualTo(HardTwoSignX));
            Assert.That(Dad(c).X, Is.EqualTo(HardTwoDadSignX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Earthquake Normal 5 still plays on the beach, with its water line and none of the storm.
        [UnityTest]
        public IEnumerator EarthquakeNormal5_StaysOnTheBeach_WithNoTyphoonCast()
        {
            var level = new LevelId(Episode.Earthquake, Difficulty.Normal, 5);
            yield return StartLevel(level);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("beach_v2"), level.Key);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
            Assert.That(c.Student.X, Is.EqualTo(260f), "the beach start");
            Assert.That(c.ActiveSetting.ActOutFor("watch"), Is.Not.Null);
            Assert.That(c.ActiveSetting.ActOutFor("evac_center"), Is.Null, "no coast Act-outs on the beach");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(true), l => l != null), Is.False,
                "the beach has no Typhoon layers");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(true), g => g != null), Is.False,
                "no Dad on the beach");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(true),
                i => i.sprite != null && i.sprite.name.StartsWith("coast_")), Is.False, "no coast art on the beach");
        }

        static readonly LevelId HardThree = new LevelId(Episode.Typhoon, Difficulty.Hard, 3);
        static readonly LevelId HardFour = new LevelId(Episode.Typhoon, Difficulty.Hard, 4);

        // The closed living room door spans art x 18 to 69 in bg_home and bg_home_night; the wall starts at x 70.
        const float HardHomeDoorRight = 70f;
        // Hard 3's places at night (Typhoon Batch 9): the Student starts on the walk line at (176,230), and Mom sits at
        // (123,225). The Safe ending sits beside Mom at (151,230), with the flashlight resting at (155,224).
        const float HardThreeStartX = 176f, HardThreeMomX = 123f, HardThreeMomY = 230f - 225f, HardThreeSitX = 151f;
        // Hard 4's places in the living room: the Student starts at (166,230), Mom sits on the sofa at (314,220), the
        // radio plays on the table at (199,151), and the Safe ending sits by the radio at (282,230).
        const float HardFourStartX = 166f, HardFourMomX = 314f, HardFourMomY = 230f - 220f, HardFourSitX = 282f;
        const float HardFourRadioX = 254f;
        // What the radio says in Hard 4's Safe Act-out (UIStrings.WarningRadioStayInside, TY-37, TY-35).
        const string RadioLine = "Stay inside.";

        // The Student's walk grips for the held flashlight (Typhoon Batch 4): the hand in each walk frame, art pixels
        // from the frame's upper left. The flashlight's grip (3,4) sits on the hand, mirrored with the walk.
        static readonly Vector2[] BoyWalkHands = { new Vector2(9f, 32f), new Vector2(14f, 31f), new Vector2(19f, 32f), new Vector2(14f, 31f) };
        static readonly Vector2[] GirlWalkHands = { new Vector2(9f, 35f), new Vector2(14f, 34f), new Vector2(19f, 35f), new Vector2(14f, 34f) };

        // The centre of the Student's Reaction in art pixels from the upper left of the art.
        static Vector2 ReactionCentre(LevelController c)
        {
            var reaction = (RectTransform)c.Student.bubble.transform;
            return new Vector2(c.Student.X + reaction.anchoredPosition.x / 4f,
                230f - c.Student.Y - 50f - reaction.anchoredPosition.y / 4f - reaction.sizeDelta.y / 8f);
        }

        static void AssertHardReaction(LevelController c, Vector2 centre, string when)
        {
            Assert.That(((RectTransform)c.Student.bubble.transform).sizeDelta, Is.EqualTo(new Vector2(268f, 104f)),
                when + ": the 67 x 26 Reaction");
            Assert.That(ReactionCentre(c), Is.EqualTo(centre), when + ": the Reaction centre");
        }

        static bool LitCandleShows(LevelController c) =>
            Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && i.sprite.name.StartsWith("home_night_candle_") && i.sprite.name != "home_night_candle_unlit");

        // ADR 0005: the candle stays unlit on the shelf, and nobody holds it or the matches.
        static void AssertCandleAndMatchesStay(LevelController c, string when)
        {
            foreach (var key in new[] { "typhoon_night_candle_unlit", "typhoon_night_matches" })
            {
                var prop = Prop(c, key);
                Assert.That(prop.AtStart, Is.True, when + ": " + key + " stays on the shelf");
                Assert.That(prop.gameObject.activeInHierarchy, Is.True, when + ": " + key + " shows");
                Assert.That(prop.transform.IsChildOf(c.Student.transform), Is.False, when + ": nobody holds " + key);
            }
            Assert.That(Prop(c, "typhoon_night_candle_unlit").image.sprite.name, Is.EqualTo("home_night_candle_unlit"),
                when + ": the candle is unlit");
            Assert.That(LitCandleShows(c), Is.False, when + ": no flame shows");
        }

        static IEnumerator WaitWithTheCandleStill(LevelController c, Func<bool> condition, string what, float timeout)
        {
            for (var t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime)
            {
                AssertCandleAndMatchesStay(c, what);
                yield return null;
            }
            Assert.That(condition(), Is.True, "timed out waiting for " + what);
            AssertCandleAndMatchesStay(c, what);
        }

        static void AssertHardThreeAtStart(LevelController c, GrownUpActor mom, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(HardThreeStartX), when + ": the Student's start");
            Assert.That(c.Student.Y, Is.EqualTo(0f), when + ": on the walk line");
            Assert.That(mom.X, Is.EqualTo(HardThreeMomX), when + ": Mom sits at her place");
            Assert.That(mom.Y, Is.EqualTo(HardThreeMomY), when);
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit), when + ": Mom sits");
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_sit_"), when + ": Mom's sitting frame");
            Assert.That(Prop(c, "typhoon_night_flashlight").AtStart, Is.True, when + ": the flashlight is on the shelf");
            Assert.That(PropVisible(c, "typhoon_night_flashlight_resting"), Is.False, when + ": no flashlight on the floor");
            AssertCandleAndMatchesStay(c, when);
        }

        [Test]
        public void TyphoonHard3And4_ArePlayable_AsDuringLevelsAtHome()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            foreach (var (level, setting) in new[] { (HardThree, "home_night"), (HardFour, "home") })
            {
                Assert.That(library.Playable.IsPlayable(level), Is.True, level.Key);
                Assert.That(library.TryGet(level, out var scenario), Is.True, level.Key);
                Assert.That(scenario.setting, Is.EqualTo(setting), level.Key);
                Assert.That(scenario.StartsTyphoonEffect, Is.True, level.Key + " is a \"during\" Level");
                Assert.That(scenario.Shakes, Is.False, level.Key);
            }
        }

        // Design H3 and T3: the power is out at night. Heavy Rain and Wind fade in at the window of the living room at
        // night, with no warning bubble (the Caption tells the situation), the Student is surprised, and the Action Bar
        // shows. Mom sits on the floor; the shelf holds the flashlight, the unlit candle and the closed matchbox.
        [UnityTest]
        public IEnumerator TyphoonHard3_StartsWithTheStorm_AtNight_WithNoWarning_ThenTheActionBar()
        {
            yield return StartLevel(HardThree);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_night_v2"));
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && i.sprite.name == "bg_home_night"), Is.True, "the living room at night");
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Hard 3 starts the Typhoon effect");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.WarningBubble, Is.Null, "Hard 3 has no warning bubble");
            Assert.That(string.IsNullOrEmpty(typhoon.warning), Is.True);
            Assert.That(typhoon.calmAfterActionBar, Is.False, "the calm step is Hard 4's only");
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(layers.window.gameObject.activeInHierarchy, Is.True, "the storm in the night window");
            Assert.That(layers.windowFrames[0].name, Is.EqualTo("home_night_window_storm_0"));
            Assert.That(ArtRectOf(layers.window.rectTransform), Is.EqualTo(new Rect(304f, 72f, 60f, 65f)));
            Assert.That(layers.leaves.Length, Is.EqualTo(0), "nothing blows through the air");
            foreach (var (key, rect) in new[]
            {
                ("typhoon_night_shelf", new Rect(262f, 170f, 45f, 9f)),
                ("typhoon_night_flashlight", new Rect(264f, 162f, 12f, 8f)),
                ("typhoon_night_candle_unlit", new Rect(281f, 156f, 12f, 15f)),
                ("typhoon_night_matches", new Rect(296f, 164f, 10f, 6f)),
            })
            {
                Assert.That(PropVisible(c, key), Is.True, key);
                Assert.That(ArtRectOf(Prop(c, key).image.rectTransform), Is.EqualTo(rect), key);
            }
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the Hard 3 cast");
            Assert.That(Mom(c), Is.SameAs(mom), "Fire Easy 2's standing Mom stays hidden");
            AssertHardThreeAtStart(c, mom, "start");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning bubble");
                Assert.That(mom.bubble == null || !mom.bubble.gameObject.activeSelf, Is.True, "Mom says no warning");
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                AssertCandleAndMatchesStay(c, "the storm fades in");
                yield return null;
            }
            yield return ActionBarShown(c);
            Assert.That(surprised, Is.True, "the Student is surprised before the Action Bar");
            Assert.That(layers.opacity.alpha, Is.EqualTo(1f));
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm loops play");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_idle_"), "the Student stands still, not mid-stride");
        }

        [UnityTest]
        public IEnumerator TyphoonHard3_SafeChoice_TurnsOnTheFlashlight_AndSitsBesideMom_Boy() => PlayHardThreeSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard3_SafeChoice_TurnsOnTheFlashlight_AndSitsBesideMom_Girl() => PlayHardThreeSafe(StudentKind.Girl);

        // Design H3 (Typhoon Batch 9): the Student walks to the shelf (254,222), reaches up for the flashlight at
        // (260,213), steps down to (267,230) and turns it on (the flashlight pose with its beam), carries it to Mom on
        // the walk grips through (201,230) and sits beside her at (151,230), with the flashlight resting at (155,224).
        // Only the flashlight leaves the shelf, and the candle and the matches stay on it, unlit.
        IEnumerator PlayHardThreeSafe(StudentKind kind)
        {
            yield return StartLevel(HardThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var flashlight = Prop(c, "typhoon_night_flashlight");
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";
            var hands = kind == StudentKind.Boy ? BoyWalkHands : GirlWalkHands;

            Tap(c, "flashlight_on");
            yield return WaitWithTheCandleStill(c, () => c.Student.IsWalking, "the Student walks to the shelf", 5f);
            Assert.That(c.Student.FacingLeft, Is.False, "toward the shelf");
            yield return WaitWithTheCandleStill(c, () => c.Student.CurrentSprite.name.StartsWith(prefix + "home_reachup_"),
                "the Student reaches up to the shelf", 10f);
            Assert.That(c.Student.X, Is.EqualTo(260f));
            Assert.That(c.Student.Y, Is.EqualTo(230f - 213f), "the pickup point by the shelf");
            yield return WaitWithTheCandleStill(c, () => flashlight.transform.IsChildOf(c.Student.transform),
                "the Student picks up the flashlight", 5f);
            yield return WaitWithTheCandleStill(c, () => c.Student.Pose == StudentPose.Flashlight, "the flashlight turns on", 5f);
            Assert.That(c.Student.X, Is.EqualTo(267f));
            Assert.That(c.Student.Y, Is.EqualTo(0f));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "flashlight_"), "the beam is on");
            Assert.That(flashlight.gameObject.activeInHierarchy, Is.False, "the lit flashlight is in the pose");

            yield return WaitWithTheCandleStill(c, () => c.Student.IsWalking && c.Student.FacingLeft, "the walk to Mom", 5f);
            var gripsChecked = 0;
            while (c.Student.IsWalking)
            {
                AssertCandleAndMatchesStay(c, "the walk to Mom");
                var sprite = c.Student.CurrentSprite.name;
                if (sprite.StartsWith(prefix + "walk_"))
                {
                    Assert.That(flashlight.gameObject.activeInHierarchy, Is.True, "the Student carries the flashlight");
                    var hand = hands[int.Parse(sprite.Substring(sprite.Length - 1))];
                    Assert.That(((RectTransform)flashlight.transform).anchoredPosition,
                        Is.EqualTo(new Vector2(hand.x - 3f, 46f - hand.y) * 4f), "the flashlight sits on the walk grip of " + sprite);
                    gripsChecked++;
                }
                yield return null;
            }
            Assert.That(gripsChecked, Is.GreaterThan(0), "the walk grips were checked");

            yield return WaitWithTheCandleStill(c, () => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(HardThreeSitX), "the Student sits beside Mom");
            Assert.That(c.Student.Y, Is.EqualTo(0f));
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "sit_"));
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "beside Mom");
            Assert.That(mom.AtStart, Is.True, "Mom stays sitting");
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit));
            Assert.That(flashlight.gameObject.activeInHierarchy, Is.False, "the flashlight left the shelf");
            Assert.That(PropVisible(c, "typhoon_night_flashlight_resting"), Is.True, "the flashlight rests beside the Student");
            Assert.That(ArtRectOf(Prop(c, "typhoon_night_flashlight_resting").image.rectTransform),
                Is.EqualTo(new Rect(155f, 224f, 12f, 8f)));
            AssertHardReaction(c, new Vector2(HardThreeSitX, 151f), "beside Mom");
            AssertCandleAndMatchesStay(c, "the Safe ending");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonHard3_UnsafeChoices_StopOnClearFloor_AndTryAgainResetsTheCast_Boy() =>
            PlayHardThreeUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard3_UnsafeChoices_StopOnClearFloor_AndTryAgainResetsTheCast_Girl() =>
            PlayHardThreeUnsafe(StudentKind.Girl);

        // Light a candle stops at (235,230), left of every shelf item (the upright frame ends at x 250), with the
        // Reaction moved to (213,151) so the shelf stays in view; nobody touches the candle or the matches. Check the
        // lights stops at (93,230) before the closed door. Play games plays the phone pose where the Student stands.
        IEnumerator PlayHardThreeUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardThree, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var shelf = new Rect(262f, 156f, 45f, 23f);

            foreach (var (action, stopX, pose, reactionX) in new[]
            {
                ("light_candle", 235f, StudentPose.Wait, 213f),
                ("check_lights", 93f, StudentPose.Wait, 93f),
                ("phone_games", HardThreeStartX, StudentPose.Phone, HardThreeStartX),
            })
            {
                Tap(c, action);
                yield return WaitWithTheCandleStill(c,
                    () => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    "Hmm, wait...", 12f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                Assert.That(c.Student.Y, Is.EqualTo(0f), action);
                Assert.That(c.Student.Pose, Is.EqualTo(pose), action);
                Assert.That(StudentFrame(c).xMax, Is.LessThanOrEqualTo(251f), action + ": left of every shelf item");
                Assert.That(Gap(StudentFrame(c), shelf), Is.GreaterThan(10f), action + ": the shelf stays out of reach");
                Assert.That(StudentFrame(c).xMin, Is.GreaterThan(HardHomeDoorRight), action + ": the door stays closed and clear");
                if (action == "check_lights")
                    Assert.That(c.Student.FacingLeft, Is.True, "toward the door");
                if (action == "phone_games")
                    Assert.That(c.Student.CurrentSprite.name, Does.Contain("_phone_"), "the phone pose");
                AssertHardReaction(c, new Vector2(reactionX, 151f), action);
                Assert.That(mom.AtStart, Is.True, action + ": Mom stays sitting");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                AssertHardThreeAtStart(c, mom, action);
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle), action + ": the Student stands again");
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the storm goes on");
            }
        }

        [UnityTest]
        public IEnumerator TyphoonHard3_TryAgainAfterTheStop_ThenTheSafeChoice_StillCompletes()
        {
            yield return StartLevel(HardThree);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "light_candle");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertHardThreeAtStart(c, LevelMom(c), "after Try Again");
            Tap(c, "flashlight_on");
            yield return WaitWithTheCandleStill(c, () => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 25f);
            Assert.That(c.Student.X, Is.EqualTo(HardThreeSitX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Fire Easy 2 still plays in the living room at night as before: Mom standing by the lit candle, and none of
        // the storm, the shelf or Hard 3's Mom.
        [UnityTest]
        public IEnumerator FireEasy2_StaysInTheNightHome_WithNoTyphoonCast()
        {
            var level = new LevelId(Episode.Fire, Difficulty.Easy, 2);
            yield return StartLevel(level);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_night_v2"), level.Key);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null, level.Key);
            Assert.That(c.Student.X, Is.EqualTo(147f), "Fire Easy 2's start");
            Assert.That(c.Student.Y, Is.EqualTo(-7f));
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null);
            Assert.That(mom.X, Is.EqualTo(264f), "Mom stands by the table");
            Assert.That(mom.Pose, Is.Not.EqualTo(GrownUpPose.Sit));
            Assert.That(PropVisible(c, "candle"), Is.True, "the lit candle by the curtain");
            Assert.That(LitCandleShows(c), Is.True);
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(), l => l != null), Is.False,
                "no storm in the window");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && (i.sprite.name == "home_night_shelf" || i.sprite.name == "home_night_candle_unlit"
                                          || i.sprite.name == "home_night_matches")), Is.False, "no Hard 3 shelf");
            Assert.That(c.ActiveSetting.ActOutFor("tell_mom"), Is.Not.Null);
            Assert.That(c.ActiveSetting.ActOutFor("play_candle"), Is.Not.Null);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Hard 4, the eye of the storm.

        static SpeechBubble RadioBubble(LevelController c) =>
            Array.Find(c.ActiveSetting.GetComponentsInChildren<SpeechBubble>(true), b => b.name == "Radio Bubble");

        static UnityEngine.UI.Image WindowBike(TyphoonLayers layers) =>
            Array.Find(layers.GetComponentsInChildren<UnityEngine.UI.Image>(true), i => i.name == "Window Bike");

        static void AssertHardFourAtStart(LevelController c, GrownUpActor mom, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(HardFourStartX), when + ": the Student's start");
            Assert.That(c.Student.Y, Is.EqualTo(0f), when);
            Assert.That(mom.X, Is.EqualTo(HardFourMomX), when + ": Mom sits on the sofa");
            Assert.That(mom.Y, Is.EqualTo(HardFourMomY), when);
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit), when);
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_sit_"), when);
            Assert.That(Prop(c, "typhoon_radio_on").AtStart, Is.True, when + ": the radio plays on the table");
        }

        // In the calm the storm glass has faded out over the calm glass with the bike, and the loops are silent.
        static void AssertCalm(LevelController c, string when)
        {
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Calm), when + ": the calm");
            Assert.That(typhoon.layers.Storm, Is.EqualTo(0f), when + ": the storm glass is gone");
            Assert.That(typhoon.layers.window.color.a, Is.EqualTo(0f), when);
            Assert.That(typhoon.layers.calmWindow.gameObject.activeInHierarchy, Is.True, when + ": the calm glass");
            Assert.That(WindowBike(typhoon.layers).gameObject.activeInHierarchy, Is.True, when + ": the bike in the yard");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False, when + ": the loops are silent");
        }

        static IEnumerator CalmShown(LevelController c) =>
            WaitFor(() => c.ActiveSetting.ActiveTyphoon.Calm.Phase == StormCalmPhase.Calm, "the calm", 10f);

        // Design H4 and T3: heavy Rain, Wind and Dark Sky fade in at the window with no warning bubble, the Student is
        // surprised and the Action Bar shows. Mom sits on the sofa, and the radio plays on the table.
        [UnityTest]
        public IEnumerator TyphoonHard4_StartsWithTheStorm_WithNoWarning_ThenTheActionBar()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null);
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(typhoon.Wind, Is.True);
            Assert.That(typhoon.WarningBubble, Is.Null, "no warning bubble at the start");
            Assert.That(string.IsNullOrEmpty(typhoon.warning), Is.True);
            Assert.That(typhoon.calmAfterActionBar, Is.True);
            var layers = typhoon.layers;
            Assert.That(layers.opacity.alpha, Is.LessThan(1f), "the layers fade in");
            Assert.That(layers.windowFrames[0].name, Is.EqualTo("home_window_storm_0"));
            Assert.That(ArtRectOf(layers.window.rectTransform), Is.EqualTo(new Rect(304f, 72f, 60f, 65f)));
            Assert.That(layers.calmWindow.sprite.name, Is.EqualTo("home_window_calm"));
            Assert.That(ArtRectOf(layers.calmWindow.rectTransform), Is.EqualTo(new Rect(304f, 72f, 60f, 65f)));
            Assert.That(WindowBike(layers).sprite.name, Is.EqualTo("home_window_bike"));
            Assert.That(layers.leaves.Length, Is.EqualTo(0), "nothing blows through the air");
            Assert.That(PropVisible(c, "typhoon_radio_on"), Is.True);
            Assert.That(ArtRectOf(Prop(c, "typhoon_radio_on").image.rectTransform), Is.EqualTo(new Rect(199f, 151f, 28f, 30f)));
            Assert.That(RadioBubble(c), Is.Not.Null, "the radio has its own bubble");
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null);
            AssertHardFourAtStart(c, mom, "start");

            var surprised = false;
            for (var t = 0f; t < 10f && !c.actionBar.IsVisible; t += Time.unscaledDeltaTime)
            {
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no warning bubble");
                Assert.That(RadioBubble(c).gameObject.activeSelf, Is.False, "the radio says nothing yet");
                Assert.That(typhoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Storm), "the full storm before the Choices");
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                yield return null;
            }
            yield return ActionBarShown(c);
            Assert.That(surprised, Is.True);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a typhoon never shakes the home");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_idle_"), "the Student stands still, not mid-stride");
        }

        // The calm step (design H4): after the Action Bar shows, the Rain, the Wind and their loops fade out over 1.5
        // seconds, the storm glass blends to the calm glass with the bike, and the Dark Sky lightens.
        [UnityTest]
        public IEnumerator TyphoonHard4_TheCalmFadesTheStormOut_AfterTheActionBar()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            yield return ActionBarShown(c);
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon.Calm.Phase, Is.Not.EqualTo(StormCalmPhase.Storm), "the calm begins with the Action Bar");
            var last = 1f;
            var between = false;
            while (typhoon.Calm.Phase != StormCalmPhase.Calm)
            {
                var storm = typhoon.layers.Storm;
                Assert.That(storm, Is.LessThanOrEqualTo(last), "the storm only fades out");
                Assert.That(typhoon.layers.window.color.a, Is.EqualTo(storm).Within(1e-4f), "the storm glass fades with it");
                if (storm > 0.05f && storm < 0.95f)
                {
                    between = true;
                    Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "the loops fade with the layers");
                    Assert.That(AudioManager.WeatherLevel, Is.EqualTo(storm).Within(1e-4f), "the loops' volume follows the storm");
                }
                last = storm;
                yield return null;
            }
            Assert.That(between, Is.True, "the calm fades in over several frames");
            AssertCalm(c, "after the fade");
            Assert.That(c.actionBar.IsVisible, Is.True, "the Learner chooses in the calm");
            Assert.That(AudioManager.HeavyRainPlaying, Is.False, "the music is no longer ducked under the rain");
        }

        [UnityTest]
        public IEnumerator TyphoonHard4_SafeChoice_ListensToTheRadio_AndTheStormReturns_Boy() => PlayHardFourSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard4_SafeChoice_ListensToTheRadio_AndTheStormReturns_Girl() => PlayHardFourSafe(StudentKind.Girl);

        // Design H4 (Typhoon Batch 9): the Student walks to Mom by the radio (254,230), the radio says "Stay inside.", the
        // Rain and Wind fade back in with their loops, and the Student sits and listens at (282,230), beside Mom. The
        // Reaction is centred at (265,151), clear of the radio and Mom.
        IEnumerator PlayHardFourSafe(StudentKind kind)
        {
            yield return StartLevel(HardFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return CalmShown(c);
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            var mom = LevelMom(c);
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";

            Tap(c, "listen_radio");
            yield return WaitFor(() => c.Student.IsWalking, "the Student walks", 5f);
            Assert.That(c.Student.FacingLeft, Is.False, "away from the door, toward Mom and the radio");
            yield return WaitFor(() => RadioBubble(c).gameObject.activeSelf, "the radio speaks", 10f);
            Assert.That(RadioBubble(c).Line, Is.EqualTo(RadioLine));
            Assert.That(c.Student.X, Is.EqualTo(HardFourRadioX), "the Student listens by the radio");
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "one speaker at a time");
            Assert.That(typhoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Calm), "still calm while the radio speaks");
            yield return WaitFor(() => typhoon.Calm.Phase == StormCalmPhase.Returning, "the storm returns", 10f);
            Assert.That(RadioBubble(c).gameObject.activeSelf, Is.False, "the storm returns after the radio's line");
            yield return WaitFor(() => c.Student.CurrentSprite.name.StartsWith(prefix + "sit_"), "the Student sits", 10f);
            Assert.That(c.Student.X, Is.EqualTo(HardFourSitX));
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "beside Mom");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit), "the Student listens, sitting");
            AssertHardReaction(c, new Vector2(265f, 151f), "by the radio");
            Assert.That(mom.AtStart, Is.True, "Mom stays on the sofa");
            yield return FeedbackShown(c);
            Assert.That(typhoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Storm), "the storm is back");
            Assert.That(typhoon.layers.Storm, Is.EqualTo(1f));
            Assert.That(typhoon.layers.window.color.a, Is.EqualTo(1f), "the storm glass is back");
            Assert.That(AudioManager.HeavyRainPlaying && AudioManager.WindLoopPlaying, Is.True, "the loops are back");
            Assert.That(AudioManager.WeatherLevel, Is.EqualTo(1f));
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonHard4_UnsafeChoices_StopInTheCalm_AndTryAgainReturnsToTheCalm_Boy() =>
            PlayHardFourUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard4_UnsafeChoices_StopInTheCalm_AndTryAgainReturnsToTheCalm_Girl() =>
            PlayHardFourUnsafe(StudentKind.Girl);

        // Every Unsafe Act-out plays in the calm and stops on clear floor before the closed door: the run-start to play
        // stops at (119,230), the bike at (87,230), both facing the door, and the friend at (146,230), facing the window.
        // Try Again returns the scene to the calm, not to the storm, because the Action Bar is already showing.
        IEnumerator PlayHardFourUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardFour, kind);
            var c = Level();
            yield return ActionBarShown(c);
            yield return CalmShown(c);
            var mom = LevelMom(c);

            foreach (var (action, stopX, facingLeft) in new[]
            {
                ("go_play", 119f, true), ("get_bike", 87f, true), ("visit_friend", 146f, false),
            })
            {
                Tap(c, action);
                yield return WaitFor(() => c.Student.IsWalking, action + ": the Student moves", 5f);
                Assert.That(c.Student.FacingLeft, Is.True, action + ": toward the door");
                for (var t = 0f; t < 12f && !c.Student.bubble.gameObject.activeSelf; t += Time.unscaledDeltaTime)
                {
                    AssertCalm(c, action + " in the calm");
                    Assert.That(StudentFrame(c).xMin, Is.GreaterThan(HardHomeDoorRight), action + " never reaches the door");
                    yield return null;
                }
                Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ReactionWait), action);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on clear floor");
                Assert.That(c.Student.Y, Is.EqualTo(0f), action);
                Assert.That(c.Student.FacingLeft, Is.EqualTo(facingLeft), action + (facingLeft ? ": faces the door" : ": faces the window"));
                Assert.That(RadioBubble(c).gameObject.activeSelf, Is.False, action + ": the radio says nothing");
                AssertHardReaction(c, new Vector2(stopX, 151f), action);
                AssertCalm(c, action + " at the stop");
                Assert.That(mom.AtStart, Is.True, action + ": Mom stays on the sofa");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                AssertHardFourAtStart(c, mom, action);
                AssertCalm(c, action + " after Try Again");
            }
        }

        [UnityTest]
        public IEnumerator TyphoonHard4_TryAgainAfterTheStop_ThenTheSafeChoice_StillBringsTheStormBack()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            yield return ActionBarShown(c);
            yield return CalmShown(c);
            Tap(c, "get_bike");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertCalm(c, "after Try Again");
            Tap(c, "listen_radio");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 25f);
            Assert.That(c.Student.X, Is.EqualTo(HardFourSitX));
            yield return FeedbackShown(c);
            Assert.That(c.ActiveSetting.ActiveTyphoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Storm));
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Pause during the calm stops the fade and the layer clock, and Resume continues the fade; in the full calm,
        // Resume keeps the loops silent.
        [UnityTest]
        public IEnumerator TyphoonHard4_PauseDuringTheCalm_StopsAndResumesTheFade()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            yield return ActionBarShown(c);
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            var layers = typhoon.layers;
            yield return WaitFor(() => typhoon.Calm.Phase == StormCalmPhase.Calming && layers.Storm < 0.8f, "the calm fading in", 5f);

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            var storm = layers.Storm;
            var frozen = layers.Elapsed;
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False, "Pause stops the loops");
            yield return Wait(0.6f);
            Assert.That(layers.Storm, Is.EqualTo(storm), "Pause stops the fade");
            Assert.That(layers.Elapsed, Is.EqualTo(frozen), "Pause stops the layers");

            c.resumeButton.onClick.Invoke();
            if (storm > 0f)
                Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "Resume continues the fading loops");
            yield return CalmShown(c);
            AssertCalm(c, "after Resume");

            c.pauseButton.onClick.Invoke();
            yield return Wait(0.3f);
            c.resumeButton.onClick.Invoke();
            AssertCalm(c, "Pause and Resume in the full calm");
        }

        // Pause during the return of the storm stops the fade-in, the layers and the loops; Resume continues all three.
        [UnityTest]
        public IEnumerator TyphoonHard4_PauseDuringTheReturn_StopsAndResumesTheStorm()
        {
            yield return StartLevel(HardFour);
            var c = Level();
            yield return ActionBarShown(c);
            yield return CalmShown(c);
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            var layers = typhoon.layers;
            Tap(c, "listen_radio");
            yield return WaitFor(() => typhoon.Calm.Phase == StormCalmPhase.Returning && layers.Storm > 0.1f,
                "the storm coming back", 15f);

            c.pauseButton.onClick.Invoke();
            var storm = layers.Storm;
            var frozen = layers.Elapsed;
            Assert.That(storm, Is.LessThan(1f), "paused while the storm fades back in");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False, "Pause stops the loops");
            yield return Wait(0.6f);
            Assert.That(layers.Storm, Is.EqualTo(storm), "Pause stops the return");
            Assert.That(layers.Elapsed, Is.EqualTo(frozen), "Pause stops the layers");
            Assert.That(typhoon.Calm.Phase, Is.EqualTo(StormCalmPhase.Returning));

            c.resumeButton.onClick.Invoke();
            Assert.That(AudioManager.RainLoopPlaying && AudioManager.WindLoopPlaying, Is.True, "Resume continues the loops");
            yield return Wait(0.3f);
            Assert.That(layers.Storm, Is.GreaterThan(storm), "Resume continues the return");
            yield return WaitFor(() => typhoon.Calm.Phase == StormCalmPhase.Storm, "the full storm", 5f);
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Hard 5, waiting at the Evacuation Center for the Tanod's all-clear.

        static readonly LevelId HardFive = new LevelId(Episode.Typhoon, Difficulty.Hard, 5);
        static readonly LevelId EarthquakeHardSeven = new LevelId(Episode.Earthquake, Difficulty.Hard, 7);

        // Hard 5's places in the evacuation area (Typhoon Batch 10): the Student starts on the mat at (185,236), Mom sits
        // at (132,236), and the Safe ending sits beside her at (164,236). The Tanod walks in from (442,218) via (366,218)
        // to (231,218) by the mat. The leaving family walks from (279,148) to (370,148), top left of its 22 x 31 frames.
        const float HardFiveStartX = 185f, HardFiveY = 230f - 236f, HardFiveMomX = 132f, HardFiveSitX = 164f;
        const float HardFiveTanodFromX = 442f, HardFiveTanodViaX = 366f, HardFiveTanodX = 231f, HardFiveTanodY = 230f - 218f;
        static readonly Rect FamilyStart = new Rect(279f, 148f, 22f, 31f);
        const float FamilyEndX = 370f;
        // The court paint inside its white lines (bg_evacuation_area): x 25 to 416, from row 166 down.
        const float CourtLeft = 25f, CourtRight = 416f, CourtTop = 166f;
        const string TanodAllClear = "It is safe to go home now.";

        static GrownUpActor HardFiveTanod(LevelController c) =>
            Array.Find(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(true),
                g => g.kind == GrownUpKind.Tanod && g.gameObject.activeInHierarchy);

        static LevelProp Family(LevelController c) => Prop(c, "typhoon_leaving_family");

        // The feet of a person inside the court paint, and the whole frame between its side lines.
        static void AssertOnTheCourt(Rect frame, string who, string when)
        {
            Assert.That(frame.xMin, Is.GreaterThanOrEqualTo(CourtLeft), when + ": " + who + " stays inside the left line");
            Assert.That(frame.xMax, Is.LessThanOrEqualTo(CourtRight), when + ": " + who + " stays inside the right line");
            Assert.That(frame.yMax, Is.GreaterThanOrEqualTo(CourtTop), when + ": " + who + "'s feet stay on the court");
        }

        // Every frame of Hard 5: still air (no Rain, no Wind, no leaves, no loops), the Student and the family on the
        // court, the family on its row walking right, and no prop but the family moving, so nothing passes near a person.
        static void AssertHardFiveFrame(LevelController c, bool tanodMayShow, string when)
        {
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon.layers.darkSky.gameObject.activeInHierarchy, Is.True, when + ": the Dark Sky");
            Assert.That(typhoon.layers.rain == null || !typhoon.layers.rain.gameObject.activeInHierarchy, Is.True, when + ": no Rain");
            Assert.That(Array.TrueForAll(typhoon.layers.leaves ?? Array.Empty<UnityEngine.UI.Image>(),
                l => l == null || !l.gameObject.activeInHierarchy), Is.True, when + ": no leaves in the still air");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.WeatherQuiet, Is.False,
                when + ": no rain or wind loop");
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, when + ": nothing shakes");
            AssertOnTheCourt(StudentFrame(c), "the Student", when);
            var family = PropArtFrame(Family(c));
            Assert.That(family.y, Is.EqualTo(FamilyStart.y), when + ": the family keeps its row");
            Assert.That(family.x, Is.InRange(FamilyStart.x, FamilyEndX), when + ": the family walks from 279 to 370");
            AssertOnTheCourt(family, "the family", when);
            foreach (var prop in c.ActiveSetting.ActiveProps)
                if (prop != null && prop.key != "typhoon_leaving_family")
                    Assert.That(prop.AtStart, Is.True, when + ": " + prop.key + " stays still");
            var tanod = HardFiveTanod(c);
            if (!tanodMayShow) Assert.That(Shown(tanod), Is.False, when + ": the Tanod stays out of sight");
            Assert.That(LevelMom(c).AtStart, Is.True, when + ": Mom stays sitting on the mat");
        }

        static IEnumerator WaitInHardFive(LevelController c, Func<bool> condition, string what, float timeout, bool tanodMayShow = false)
        {
            for (var t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime)
            {
                AssertHardFiveFrame(c, tanodMayShow, what);
                yield return null;
            }
            Assert.That(condition(), Is.True, "timed out waiting for " + what);
            AssertHardFiveFrame(c, tanodMayShow, what);
        }

        static void AssertHardFiveAtStart(LevelController c, string when)
        {
            Assert.That(c.Student.X, Is.EqualTo(HardFiveStartX), when + ": the Student's start on the mat");
            Assert.That(c.Student.Y, Is.EqualTo(HardFiveY), when);
            var mom = LevelMom(c);
            Assert.That(mom.X, Is.EqualTo(HardFiveMomX), when + ": Mom sits on the mat");
            Assert.That(mom.Y, Is.EqualTo(HardFiveY), when);
            Assert.That(mom.Pose, Is.EqualTo(GrownUpPose.Sit), when);
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_sit_"), when);
            var tanod = HardFiveTanod(c);
            Assert.That(tanod, Is.Not.Null, when + ": the Tanod is in the Hard 5 cast");
            // Out of sight he has no place on the court; the Safe Act-out stages him at (442,218) before his walk.
            Assert.That(Shown(tanod), Is.False, when + ": the Tanod is out of sight");
            Assert.That(tanod.startX + " " + tanod.startY, Is.EqualTo(HardFiveTanodFromX + " " + HardFiveTanodY), when + ": his start");
            Assert.That(tanod.bubble.gameObject.activeSelf, Is.False, when + ": no all-clear yet");
        }

        [Test]
        public void TyphoonHard5_IsPlayable_AsAnAfterLevelInTheEvacuationArea()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(HardFive), Is.True);
            Assert.That(library.TryGet(HardFive, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("evacuation_area"));
            Assert.That(scenario.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "an \"after\" Level starts still");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design H5 and T3: the rain has stopped. The Dark Sky shows still from the first frame with no Rain, no Wind, no
        // leaves and no loop, nothing shakes, and the Action Bar shows after 1 second. Mom sits on the mat, the Tanod is
        // out of sight, and the leaving family walks right across the back of the court.
        [UnityTest]
        public IEnumerator TyphoonHard5_StartsStill_WithTheDarkSkyAndNoLoops_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardFive);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("evacuation_area_v2"));
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, "Hard 5 shows the Typhoon layers");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.None));
            Assert.That(typhoon.Wind, Is.False);
            Assert.That(typhoon.layers.opacity.alpha, Is.EqualTo(1f), "the Dark Sky shows from the first frame");
            Assert.That(typhoon.layers.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_evacuation_area"));
            Assert.That(ArtRectOf(typhoon.layers.darkSky.rectTransform), Is.EqualTo(new Rect(0f, 0f, 480f, 270f)), "the mask at (0,0)");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.WeatherQuiet, Is.False,
                "StartStill with no Rain and no Wind plays no loop");
            AssertHardFiveAtStart(c, "start");
            // The family walks from the cast's first frame, so a few loading frames may already have moved it a step.
            var familyNow = PropArtFrame(Family(c));
            Assert.That(familyNow.y, Is.EqualTo(FamilyStart.y), "the family walks on row 148");
            Assert.That(familyNow.x, Is.InRange(FamilyStart.x, FamilyStart.x + 8f), "the family starts at (279,148)");
            Assert.That(familyNow.size, Is.EqualTo(FamilyStart.size));
            Assert.That(Family(c).image.sprite.name, Does.StartWith("evacuation_area_leaving_"));
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && (i.sprite.name.StartsWith("evacuation_area_radio")
                                          || i.sprite.name.StartsWith("evacuation_area_neighbours"))), Is.False,
                "no Earthquake Hard 7 radio or chatting neighbours");
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False);

            var surprised = false;
            var lastFamilyX = FamilyStart.x;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no line before the Action Bar");
                AssertHardFiveFrame(c, false, "the start");
                var familyX = PropArtFrame(Family(c)).x;
                Assert.That(familyX, Is.GreaterThanOrEqualTo(lastFamilyX), "the family walks right, toward the open side");
                lastFamilyX = familyX;
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "an \"after\" Level starts still");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
            yield return WaitInHardFive(c, () => PropArtFrame(Family(c)).x == FamilyEndX, "the family reaches (370,148)", 15f);
            yield return Wait(0.5f);
            Assert.That(PropArtFrame(Family(c)).x, Is.EqualTo(FamilyEndX), "the family stops inside the court");
            Assert.That(Family(c).image.sprite.name, Is.EqualTo("evacuation_area_leaving_0"), "and stands on its first frame");
        }

        [UnityTest]
        public IEnumerator TyphoonHard5_SafeChoice_SitsBesideMom_ThenTheTanodGivesTheAllClear_Boy() => PlayHardFiveSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard5_SafeChoice_SitsBesideMom_ThenTheTanodGivesTheAllClear_Girl() => PlayHardFiveSafe(StudentKind.Girl);

        // Design H5 (Typhoon Batch 10): the Student walks to (164,236) and sits beside Mom. Only then does the Tanod walk
        // in from (442,218) via (366,218) to (231,218) by the mat. He holds the megaphone pose and says the all-clear in
        // his own bubble with the voice blip, while the Student's bubble stays hidden. Then "I'm safe!".
        IEnumerator PlayHardFiveSafe(StudentKind kind)
        {
            yield return StartLevel(HardFive, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var mom = LevelMom(c);
            var tanod = HardFiveTanod(c);
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";

            Tap(c, "wait_tanod");
            yield return WaitInHardFive(c, () => c.Student.Pose == StudentPose.Sit, "the Student sits beside Mom", 10f);
            Assert.That(c.Student.X, Is.EqualTo(HardFiveSitX), "the sitting place by Mom");
            Assert.That(c.Student.Y, Is.EqualTo(HardFiveY));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "sit_"));
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "beside Mom");
            Assert.That(Shown(tanod), Is.False, "the Tanod comes only after the Student sits");

            yield return WaitInHardFive(c, () => Shown(tanod), "the Tanod walks in", 5f, tanodMayShow: true);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit), "the Student stays sitting");
            var passedVia = false;
            var lastX = tanod.X;
            while (!(tanod.bubble.gameObject.activeSelf))
            {
                AssertHardFiveFrame(c, true, "the Tanod's walk");
                Assert.That(tanod.X, Is.LessThanOrEqualTo(lastX), "he walks left toward the mat");
                Assert.That(tanod.Y, Is.EqualTo(HardFiveTanodY), "on his row");
                passedVia |= Mathf.Approximately(tanod.X, HardFiveTanodViaX);
                lastX = tanod.X;
                yield return null;
            }
            Assert.That(passedVia || lastX < HardFiveTanodViaX, Is.True, "he passes (366,218)");
            Assert.That(tanod.X, Is.EqualTo(HardFiveTanodX), "he stops by the mat");
            Assert.That(tanod.Y, Is.EqualTo(HardFiveTanodY));
            Assert.That(tanod.Pose, Is.EqualTo(GrownUpPose.Megaphone), "the megaphone pose");
            Assert.That(tanod.CurrentSprite.name, Does.StartWith("tanod_megaphone_"));
            Assert.That(tanod.bubble.Line, Is.EqualTo(TanodAllClear));
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "one speaker at a time");
            Assert.That(Gap(GrownUpFrame(tanod), StudentFrame(c)), Is.GreaterThan(30f), "he stops clear of the Student");
            AssertTanodBubbleClear(c, tanod);

            yield return WaitInHardFive(c, () => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 10f, tanodMayShow: true);
            Assert.That(tanod.bubble.gameObject.activeSelf, Is.False, "the all-clear has ended");
            Assert.That(c.Student.X, Is.EqualTo(HardFiveSitX));
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit));
            AssertHardReaction(c, HardFiveSafeReaction, "beside Mom");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // The Safe Reaction is centred at (164,177), below the tents and above Mom's and the Student's heads.
        static readonly Vector2 HardFiveSafeReaction = new Vector2(164f, 177f);

        // The Tanod's bubble: 130 x 26 art pixels, its top centre at (148,163), left of the Tanod. It stays clear of the
        // Caption (down to row 115 at 2400 x 1080), the Hint (x 212 to 268, rows 119 to 139), the tents and the people.
        static readonly Rect TanodBubble = new Rect(83f, 163f, 130f, 26f);

        static void AssertTanodBubbleClear(LevelController c, GrownUpActor tanod)
        {
            // The bubble hangs from its top centre, anchored to the upper left of the cast.
            var r = (RectTransform)tanod.bubble.transform;
            var bubble = new Rect(r.anchoredPosition.x / 4f - r.sizeDelta.x / 8f, -r.anchoredPosition.y / 4f,
                r.sizeDelta.x / 4f, r.sizeDelta.y / 4f);
            Assert.That(bubble, Is.EqualTo(TanodBubble), "the Tanod's bubble");
            Assert.That(bubble.yMin, Is.GreaterThan(139f), "below the Hint and the Caption at 2400 x 1080");
            Assert.That(bubble.xMax, Is.LessThanOrEqualTo(GrownUpFrame(tanod).xMin), "beside the Tanod, not over him");
        }

        [UnityTest]
        public IEnumerator TyphoonHard5_UnsafeChoices_StopOnTheCourt_AndTryAgainResetsEveryone_Boy() =>
            PlayHardFiveUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard5_UnsafeChoices_StopOnTheCourt_AndTryAgainResetsEveryone_Girl() =>
            PlayHardFiveUnsafe(StudentKind.Girl);

        // Follow the neighbors walks toward the open side after them and stops at (388,229), short of the court edge. Run
        // out to play run-starts toward the open side and stops at (75,226). Look for your friend walks toward the gap
        // between the tents and stops at (190,175), left of the Hint at 2400 x 1080. Nobody leaves the court, the Tanod never shows, and Try Again puts everyone back.
        IEnumerator PlayHardFiveUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardFive, kind);
            var c = Level();
            yield return ActionBarShown(c);

            foreach (var (action, stopX, stopY, reaction) in HardFiveStops)
            {
                Tap(c, action);
                var ran = false;
                yield return WaitInHardFive(c, () =>
                {
                    ran |= action == "run_play" && c.Student.IsWalking;
                    return c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait;
                }, "Hmm, wait...", 15f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops on the court");
                Assert.That(c.Student.Y, Is.EqualTo(230f - stopY), action);
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Wait), action);
                AssertOnTheCourt(StudentFrame(c), "the Student", action);
                AssertHardReaction(c, reaction, action);
                if (action == "run_play") Assert.That(ran, Is.True, "the run-start");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                var familyBack = false;
                yield return WaitInHardFive(c, () =>
                {
                    familyBack |= PropArtFrame(Family(c)).x == FamilyStart.x;
                    return c.actionBar.IsVisible && !c.Student.IsWalking;
                }, action + ": Try Again", 15f);
                AssertHardFiveAtStart(c, action + ", after Try Again");
                Assert.That(familyBack, Is.True, action + ": the family goes back to its start");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle), action + ": the Student stands again");
            }
        }

        static readonly (string action, float x, float y, Vector2 reaction)[] HardFiveStops =
        {
            ("follow_neighbors", 388f, 229f, new Vector2(337f, 194f)),
            ("run_play", 75f, 226f, new Vector2(83f, 147f)),
            ("find_friend", 190f, 175f, new Vector2(241f, 156f)),
        };

        [UnityTest]
        public IEnumerator TyphoonHard5_TryAgainAfterTheStop_ThenTheSafeChoice_StillGivesTheAllClear()
        {
            yield return StartLevel(HardFive);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "follow_neighbors");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertHardFiveAtStart(c, "after Try Again");
            var tanod = HardFiveTanod(c);
            var said = false;
            Tap(c, "wait_tanod");
            yield return WaitInHardFive(c, () =>
            {
                said |= tanod.bubble.gameObject.activeSelf && tanod.bubble.Line == TanodAllClear;
                return c.Student.bubble.Line == UIStrings.ReactionSafe;
            }, "I'm safe!", 25f, tanodMayShow: true);
            Assert.That(said, Is.True, "the Tanod gives the all-clear");
            Assert.That(c.Student.X, Is.EqualTo(HardFiveSitX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Ticket 16: after the family has walked off, Try Again puts it straight back at its start, with no glide through
        // the places between. Its first new place is its start, give or take the first steps of its next walk.
        [UnityTest]
        public IEnumerator TyphoonHard5_TryAgain_PutsTheFamilyStraightBackAtItsStart()
        {
            yield return StartLevel(HardFive);
            var c = Level();
            yield return ActionBarShown(c);
            yield return WaitInHardFive(c, () => PropArtFrame(Family(c)).x == FamilyEndX, "the family reaches (370,148)", 15f);
            Tap(c, "run_play");
            yield return FeedbackShown(c);
            Assert.That(PropArtFrame(Family(c)).x, Is.EqualTo(FamilyEndX), "the family waits at the end of its walk");

            c.tryAgainButton.onClick.Invoke();
            yield return WaitInHardFive(c, () => PropArtFrame(Family(c)).x != FamilyEndX, "the family leaves its end", 5f);
            Assert.That(PropArtFrame(Family(c)).x, Is.InRange(FamilyStart.x, FamilyStart.x + 8f),
                "the family is back at its start, with no place between");
            yield return ActionBarShown(c);
            AssertHardFiveAtStart(c, "after Try Again");
            yield return WaitInHardFive(c, () => PropArtFrame(Family(c)).x == FamilyEndX, "the family walks off again", 15f);
        }

        // Earthquake Hard 7 still plays in the evacuation area as before: its start, Mom on the mat with the radio, the
        // chatting neighbours, and none of the Dark Sky, the Tanod or the leaving family.
        [UnityTest]
        public IEnumerator EarthquakeHard7_StaysInTheEvacuationArea_WithNoTyphoonCast()
        {
            yield return StartLevel(EarthquakeHardSeven);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("evacuation_area_v2"));
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.Student.X, Is.EqualTo(228f), "Earthquake Hard 7's start");
            Assert.That(c.Student.Y, Is.EqualTo(0f));
            var mom = LevelMom(c);
            Assert.That(mom, Is.Not.Null);
            Assert.That(mom.X + " " + mom.Y + " " + mom.Pose, Is.EqualTo("118 -6 Sit"));
            Assert.That(PropVisible(c, "radio"), Is.True, "the radio on the mat");
            Assert.That(PropVisible(c, "radio_on"), Is.False);
            var images = c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>();
            Assert.That(Array.Exists(images, i => i.sprite != null && i.sprite.name.StartsWith("evacuation_area_neighbours")),
                Is.True, "the chatting neighbours");
            Assert.That(Array.Exists(images, i => i.sprite != null && (i.sprite.name.StartsWith("typhoon_")
                || i.sprite.name.StartsWith("evacuation_area_leaving") || i.sprite.name.StartsWith("tanod_"))), Is.False,
                "no Dark Sky, family or Tanod");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<TyphoonLayers>(), l => l != null), Is.False);
            foreach (var key in new[] { "go_home", "radio", "rumor", "phone_all_day" })
                Assert.That(c.ActiveSetting.ActOutFor(key), Is.Not.Null, key);
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4));
        }

        // ------------------------------------------------------------------------------------------------------------
        // Hard 6 and Hard 7, the storm damage after the typhoon ("after" Levels in still air).

        static readonly LevelId HardSix = new LevelId(Episode.Typhoon, Difficulty.Hard, 6);
        static readonly LevelId HardSeven = new LevelId(Episode.Typhoon, Difficulty.Hard, 7);

        // The Caption, the Hint and Pause at 2400 x 1080 on these bottom-anchored Settings, in art pixels from the upper left
        // (measured on the Typhoon Hard 1 shot at the start commit): the Caption covers rows down to 115, the Hint x 212 to
        // 268 on rows 119 to 139, and Pause x 445 to 472 on rows 61 to 88. At 1920 x 1080 they sit higher in the art.
        const float CaptionBottom = 115f;
        static readonly Rect HintArea = new Rect(212f, 119f, 56f, 20f);
        static readonly Rect PauseArea = new Rect(445f, 61f, 27f, 27f);

        // The Student's 67 x 26 Reaction in art pixels.
        static Rect ReactionRect(LevelController c)
        {
            var centre = ReactionCentre(c);
            return new Rect(centre.x - 33.5f, centre.y - 13f, 67f, 26f);
        }

        // A bubble or Reaction stays clear of the Caption, the Hint and Pause at 2400 x 1080, of the people and of the
        // things the Level is about.
        static void AssertBubbleClear(Rect bubble, string when, IEnumerable<(string name, Rect rect)> clearOf)
        {
            Assert.That(bubble.yMin, Is.GreaterThan(CaptionBottom), when + ": below the Caption");
            Assert.That(bubble.Overlaps(HintArea), Is.False, when + ": clear of the Hint");
            Assert.That(bubble.Overlaps(PauseArea), Is.False, when + ": clear of Pause");
            Assert.That(bubble.xMin, Is.GreaterThanOrEqualTo(0f), when + ": on screen");
            Assert.That(bubble.xMax, Is.LessThanOrEqualTo(480f), when + ": on screen");
            foreach (var (name, rect) in clearOf)
                Assert.That(Gap(bubble, rect), Is.GreaterThan(0f), when + ": clear of " + name);
        }

        // Still air: no Rain, no Wind, no Dark Sky, no leaves, no loop, and nothing shakes.
        static void AssertStillAir(LevelController c, string when)
        {
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            Assert.That(typhoon, Is.Not.Null, when + ": an \"after\" Typhoon Level");
            Assert.That(typhoon.Rain, Is.EqualTo(TyphoonRain.None), when + ": no Rain");
            Assert.That(typhoon.Wind, Is.False, when + ": no Wind");
            Assert.That(typhoon.layers == null || !typhoon.layers.HasLayers, Is.True, when + ": no Dark Sky, Rain or leaves");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && (i.sprite.name.StartsWith("typhoon_dark_sky") || i.sprite.name.StartsWith("typhoon_rain")
                                          || i.sprite.name.StartsWith("typhoon_leaf"))), Is.False, when + ": no storm layer shows");
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying || AudioManager.WeatherQuiet, Is.False,
                when + ": no rain or wind loop");
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, when + ": nothing shakes");
        }

        static void AssertPropsStill(LevelController c, string when)
        {
            foreach (var prop in c.ActiveSetting.ActiveProps)
            {
                Assert.That(prop.AtStart, Is.True, when + ": " + prop.key + " stays where it lies");
                Assert.That(prop.gameObject.activeInHierarchy, Is.True, when + ": " + prop.key + " shows");
            }
        }

        static IEnumerator WaitEachFrame(Action<string> check, Func<bool> condition, string what, float timeout)
        {
            for (var t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime)
            {
                check(what);
                yield return null;
            }
            Assert.That(condition(), Is.True, "timed out waiting for " + what);
            check(what);
        }

        static Transform CastNamed(LevelController c, string name)
        {
            var cast = Array.Find(c.ActiveSetting.GetComponentsInChildren<Transform>(true), t => t.name == name);
            Assert.That(cast, Is.Not.Null, c.ActiveSetting.key + " has the " + name);
            return cast;
        }

        // ---- Hard 6, the fallen wire on the storm street (Typhoon Batch 7). ----

        // The Student walks on row 232. Dad stands at (72,224) and the Tanod at (435,219). The props by their top-left.
        const float HardSixStartX = 128f, HardSixY = 230f - 232f, HardSixCallX = 99f;
        const float HardSixDadX = 72f, HardSixDadY = 230f - 224f;
        static readonly Rect Wire = new Rect(289f, 63f, 85f, 163f);
        static readonly Rect Branch = new Rect(300f, 202f, 42f, 19f);
        static readonly Rect Puddle = new Rect(214f, 222f, 32f, 8f);
        static readonly Rect Stick = new Rect(142f, 225f, 20f, 8f);
        // The ticket's limit: nothing hazardous within 40 art pixels of a person.
        const float HazardClearance = 40f;

        static GrownUpActor HardSixTanod(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Tanod);

        static (string, Rect)[] HardSixHazards => new[] { ("the wire", Wire), ("the branch", Branch), ("the puddle", Puddle) };

        // Every frame of Hard 6: still air, the props where they lie, the Student at least 40 art pixels from the wire,
        // the branch and the puddle, Dad on his spot and the Tanod standing still.
        static void AssertHardSixFrame(LevelController c, string when)
        {
            AssertStillAir(c, when);
            AssertPropsStill(c, when);
            foreach (var (name, rect) in HardSixHazards)
                Assert.That(Gap(StudentFrame(c), rect), Is.GreaterThanOrEqualTo(HazardClearance), when + ": the Student and " + name);
            var dad = LevelDad(c);
            Assert.That(dad.X + " " + dad.Y, Is.EqualTo(HardSixDadX + " " + HardSixDadY), when + ": Dad stays on his spot");
            Assert.That(dad.IsWalking, Is.False, when + ": Dad does not walk");
            Assert.That(HardSixTanod(c).AtStart, Is.True, when + ": the Tanod stands still");
            Assert.That(c.Student.Y, Is.EqualTo(HardSixY), when + ": the Student keeps to row 232");
        }

        static IEnumerator WaitInHardSix(LevelController c, Func<bool> condition, string what, float timeout) =>
            WaitEachFrame(w => AssertHardSixFrame(c, w), condition, what, timeout);

        static void AssertHardSixAtStart(LevelController c, string when)
        {
            Assert.That(c.Student.X + " " + c.Student.Y, Is.EqualTo(HardSixStartX + " " + HardSixY), when + ": the Student's start");
            var dad = LevelDad(c);
            Assert.That(dad.AtStart, Is.True, when + ": Dad at his start");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_idle_"), when);
            Assert.That(HardSixTanod(c).AtStart, Is.True, when + ": the Tanod at his start");
            Assert.That(PropArtFrame(Prop(c, "typhoon_street_wire")), Is.EqualTo(Wire), when + ": the wire");
            Assert.That(PropArtFrame(Prop(c, "typhoon_street_branch")), Is.EqualTo(Branch), when + ": the branch");
            Assert.That(PropArtFrame(Prop(c, "typhoon_street_puddle")), Is.EqualTo(Puddle), when + ": the puddle");
            Assert.That(PropArtFrame(Prop(c, "typhoon_street_stick")), Is.EqualTo(Stick), when + ": the stick");
            AssertPropsStill(c, when);
        }

        [Test]
        public void TyphoonHard6_IsPlayable_AsAnAfterLevelOnTheStormStreet()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(HardSix), Is.True);
            Assert.That(library.TryGet(HardSix, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("street_storm"));
            Assert.That(scenario.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "an \"after\" Level starts still");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design H6 and T3: an "after" Level. Still air from the first frame (no Rain, no Wind, no Dark Sky, no leaves, no
        // loop), nothing shakes, and the Action Bar shows after 1 second. The wire lies on the road with the branch on it,
        // the puddle ripples in place, and Dad and the Tanod stand on their spots. None of Hard 1's cast shows.
        [UnityTest]
        public IEnumerator TyphoonHard6_StartsStill_WithNoLoops_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardSix);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("street_storm_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            AssertStillAir(c, "start");
            AssertHardSixAtStart(c, "start");
            Assert.That(CastNamed(c, "Typhoon Hard 6 Cast").gameObject.activeInHierarchy, Is.True);
            Assert.That(CastNamed(c, "Typhoon Hard 1 Cast").gameObject.activeInHierarchy, Is.False, "no Hard 1 cast");
            Assert.That(LevelMom(c), Is.Null, "no Mom with the Go Bag");
            Assert.That(Prop(c, "typhoon_street_puddle").GetComponent<SpriteAnimator>().frames.Select(f => f.name),
                Is.EqualTo(new[] { "street_storm_puddle_0", "street_storm_puddle_1" }), "the puddle ripples in place");
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False);

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no line before the Action Bar");
                AssertHardSixFrame(c, "the start");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "an \"after\" Level starts still");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
        }

        [UnityTest]
        public IEnumerator TyphoonHard6_SafeChoice_StepsBack_TellsDad_AndDadCalls911_Boy() => PlayHardSixSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard6_SafeChoice_StepsBack_TellsDad_AndDadCalls911_Girl() => PlayHardSixSafe(StudentKind.Girl);

        // The Reaction and the Student's bubble in Hard 6: 67 x 26 art pixels centred at (Student x,147), above the head and
        // clear of Dad's head (row 162) when the Student stands by him at x 99.
        const float HardSixReactionY = 147f;

        // Design H6 (TY-44, TY-65): the Student steps back from the wire to (123,232), walks to Dad at (99,232) and calls
        // "Dad, a wire!". Only then does Dad play his phone pose, the 911 call, long enough to read as a call for help. He
        // says nothing. Then "I'm safe!".
        IEnumerator PlayHardSixSafe(StudentKind kind)
        {
            yield return StartLevel(HardSix, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = LevelDad(c);
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";
            Tap(c, "tell_dad_wire");

            var lastX = c.Student.X;
            yield return WaitInHardSix(c, () =>
            {
                Assert.That(c.Student.X, Is.LessThanOrEqualTo(lastX), "the Student moves only away from the wire");
                lastX = c.Student.X;
                return c.Student.bubble.gameObject.activeSelf;
            }, "Dad, a wire!", 10f);
            Assert.That(c.Student.bubble.Line, Is.EqualTo(UIStrings.ActOutDadWire));
            Assert.That(c.Student.X, Is.EqualTo(HardSixCallX), "by Dad");
            Assert.That(c.Student.FacingLeft, Is.True, "facing Dad");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "call_"));
            Assert.That(dad.Pose, Is.Not.EqualTo(GrownUpPose.Phone), "Dad calls only after the Student tells him");
            AssertBubbleClear(ReactionRect(c), "Dad, a wire!", new[] { ("Dad", GrownUpFrame(dad)), ("the wire", Wire) });

            yield return WaitInHardSix(c, () => dad.Pose == GrownUpPose.Phone, "Dad's phone", 5f);
            var calling = Time.unscaledTime;
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_phone_"), "the 911 call");
            Assert.That(dad.bubble == null || !dad.bubble.gameObject.activeSelf, Is.True, "Dad says nothing");
            yield return WaitInHardSix(c, () => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionSafe,
                "I'm safe!", 10f);
            Assert.That(Time.unscaledTime - calling, Is.GreaterThanOrEqualTo(1.4f / TestPlaySpeed.Value), "the call reads as a call");
            Assert.That(dad.Pose, Is.EqualTo(GrownUpPose.Phone), "Dad is still on the phone");
            Assert.That(c.Student.X, Is.EqualTo(HardSixCallX));
            AssertHardReaction(c, new Vector2(HardSixCallX, HardSixReactionY), "by Dad");
            AssertBubbleClear(ReactionRect(c), "I'm safe!", new[] { ("Dad", GrownUpFrame(dad)), ("the wire", Wire) });
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonHard6_UnsafeChoices_StopShortOfTheWireBranchAndPuddle_AndTryAgainResetsEveryone_Boy() =>
            PlayHardSixUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard6_UnsafeChoices_StopShortOfTheWireBranchAndPuddle_AndTryAgainResetsEveryone_Girl() =>
            PlayHardSixUnsafe(StudentKind.Girl);

        static readonly (string action, float x, StudentPose pose)[] HardSixStops =
        {
            ("poke_stick", 139f, StudentPose.Crouch),
            ("move_branch", 158f, StudentPose.Wait),
            ("puddle", 154f, StudentPose.Wait),
        };

        // Poke it with a stick walks toward the stick and crouches at (139,232), never picking it up. Move the branch stops
        // at (158,232), far from the branch. Walk through the puddle stops at (154,232), before its edge. Every frame keeps
        // the Student 40 art pixels from the wire, the branch and the puddle, nothing moves the props, and Try Again puts the
        // Student, Dad, the Tanod and every prop back.
        IEnumerator PlayHardSixUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardSix, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var prefix = kind == StudentKind.Boy ? "boy_" : "girl_";

            foreach (var (action, stopX, pose) in HardSixStops)
            {
                Tap(c, action);
                yield return WaitInHardSix(c, () => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait,
                    action + ": Hmm, wait...", 15f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops short");
                Assert.That(c.Student.Pose, Is.EqualTo(pose), action);
                if (pose == StudentPose.Crouch)
                    Assert.That(c.Student.CurrentSprite.name, Does.StartWith(prefix + "crouch_"), action + ": crouches by the stick");
                AssertHardReaction(c, new Vector2(stopX, HardSixReactionY), action);
                AssertBubbleClear(ReactionRect(c), action, new[]
                {
                    ("Dad", GrownUpFrame(LevelDad(c))), ("the Tanod", GrownUpFrame(HardSixTanod(c))), ("the wire", Wire), ("the branch", Branch),
                });
                Assert.That(Gap(StudentFrame(c), Puddle), Is.GreaterThanOrEqualTo(HazardClearance), action + ": before the puddle's edge");
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return WaitInHardSix(c, () => c.actionBar.IsVisible && !c.Student.IsWalking, action + ": Try Again", 15f);
                AssertHardSixAtStart(c, action + ", after Try Again");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle), action + ": the Student stands again");
            }
        }

        [UnityTest]
        public IEnumerator TyphoonHard6_TryAgainAfterTheStop_ThenTheSafeChoice_StillCalls911()
        {
            yield return StartLevel(HardSix);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "poke_stick");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertHardSixAtStart(c, "after Try Again");
            var dad = LevelDad(c);
            var told = false;
            var called = false;
            Tap(c, "tell_dad_wire");
            yield return WaitInHardSix(c, () =>
            {
                told |= c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ActOutDadWire;
                called |= told && dad.Pose == GrownUpPose.Phone;
                return c.Student.bubble.Line == UIStrings.ReactionSafe;
            }, "I'm safe!", 25f);
            Assert.That(told && called, Is.True, "the Student tells Dad, then Dad calls");
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Typhoon Hard 1 still plays on the storm street as before, with none of Hard 6's wire, puddle, stick or Dad.
        [UnityTest]
        public IEnumerator TyphoonHard1_StaysOnTheStormStreet_WithNoHard6Cast()
        {
            yield return StartLevel(HardOne);
            var c = Level();
            Assert.That(CastNamed(c, "Typhoon Hard 6 Cast").gameObject.activeInHierarchy, Is.False);
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(), p => p.key.StartsWith("typhoon_street_")),
                Is.False, "no Hard 6 prop shows");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(), who => who.kind == GrownUpKind.Dad),
                Is.False, "Dad is not in Hard 1");
            AssertHardOneAtStart(c, Mom(c), Tanod(c), "start");
            Assert.That(c.ActiveSetting.ActiveTyphoon.layers.rain.gameObject.activeInHierarchy, Is.True, "Hard 1 keeps its Rain");
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Select(ch => ch.action),
                Is.EquivalentTo(new[] { "evac_route", "back_for_toy", "run_ahead", "stay_home" }));
        }

        // ---- Hard 7, the broken shed in the yard (Typhoon Batch 10). ----

        // The Student walks on row 230. Mom stands at (94,225); Dad starts at (191,208), walks through (249,208) to
        // (309,208) and kneels by the shed. The props by their top-left.
        const float HardSevenStartX = 154f, HardSevenMomX = 94f, HardSevenMomY = 230f - 225f, HardSevenWithMomX = 123f;
        const float HardSevenDadX = 191f, HardSevenDadViaX = 249f, HardSevenDadCheckX = 309f, HardSevenDadY = 230f - 208f;
        static readonly Rect Shed = new Rect(321f, 125f, 76f, 65f);
        static readonly Rect RoofSheet = new Rect(281f, 213f, 43f, 15f);
        static readonly Rect Glass = new Rect(303f, 231f, 23f, 8f);
        static readonly Rect Broom = new Rect(0f, 170f, 17f, 37f);

        static (string, Rect)[] HardSevenHazards => new[] { ("the shed", Shed), ("the roof sheet", RoofSheet), ("the glass", Glass) };

        // Every frame of Hard 7: still air, the props where they lie, the Student at least 40 art pixels from the shed, the
        // roof sheet and the glass, Mom on her spot, and Dad on his row above the sheet and the glass.
        static void AssertHardSevenFrame(LevelController c, string when)
        {
            AssertStillAir(c, when);
            AssertPropsStill(c, when);
            foreach (var (name, rect) in HardSevenHazards)
                Assert.That(Gap(StudentFrame(c), rect), Is.GreaterThanOrEqualTo(HazardClearance), when + ": the Student and " + name);
            Assert.That(c.Student.Y, Is.EqualTo(0f), when + ": the Student keeps to row 230");
            Assert.That(LevelMom(c).AtStart, Is.True, when + ": Mom stays by the house");
            var dad = LevelDad(c);
            Assert.That(dad.Y, Is.EqualTo(HardSevenDadY), when + ": Dad keeps to row 208");
            Assert.That(dad.X, Is.InRange(HardSevenDadX, HardSevenDadCheckX), when + ": Dad between his start and the shed");
            Assert.That(Gap(GrownUpFrame(dad), RoofSheet), Is.GreaterThan(0f), when + ": Dad passes above the roof sheet");
            Assert.That(Gap(GrownUpFrame(dad), Glass), Is.GreaterThan(0f), when + ": and above the glass");
        }

        static IEnumerator WaitInHardSeven(LevelController c, Func<bool> condition, string what, float timeout) =>
            WaitEachFrame(w => AssertHardSevenFrame(c, w), condition, what, timeout);

        static void AssertHardSevenAtStart(LevelController c, string when)
        {
            Assert.That(c.Student.X + " " + c.Student.Y, Is.EqualTo(HardSevenStartX + " 0"), when + ": the Student's start");
            var mom = LevelMom(c);
            Assert.That(mom.AtStart, Is.True, when + ": Mom at her start");
            Assert.That(mom.X + " " + mom.Y, Is.EqualTo(HardSevenMomX + " " + HardSevenMomY), when);
            var dad = LevelDad(c);
            Assert.That(dad.AtStart, Is.True, when + ": Dad at his start");
            Assert.That(dad.X + " " + dad.Y, Is.EqualTo(HardSevenDadX + " " + HardSevenDadY), when);
            Assert.That(PropArtFrame(Prop(c, "typhoon_yard_shed")), Is.EqualTo(Shed), when + ": the shed");
            Assert.That(PropArtFrame(Prop(c, "typhoon_yard_roof_sheet")), Is.EqualTo(RoofSheet), when + ": the roof sheet");
            Assert.That(PropArtFrame(Prop(c, "typhoon_yard_glass")), Is.EqualTo(Glass), when + ": the glass");
            Assert.That(PropArtFrame(Prop(c, "typhoon_yard_broom")), Is.EqualTo(Broom), when + ": the broom");
            AssertPropsStill(c, when);
        }

        [Test]
        public void TyphoonHard7_IsPlayable_AsAnAfterLevelInTheYard()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(HardSeven), Is.True);
            Assert.That(library.TryGet(HardSeven, out var scenario), Is.True);
            Assert.That(scenario.setting, Is.EqualTo("yard"));
            Assert.That(scenario.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(scenario.StartsTyphoonEffect, Is.False, "an \"after\" Level starts still");
            Assert.That(scenario.Shakes, Is.False);
        }

        // Design H7 and T3: still air from the first frame, nothing shakes, and the Action Bar shows after 1 second. None of
        // Fire Hard 4's siga or sleeve flame and none of Easy 2's cast shows.
        [UnityTest]
        public IEnumerator TyphoonHard7_StartsStill_WithNoLoops_ThenTheActionBarAfterOneSecond()
        {
            yield return StartLevel(HardSeven);
            var started = Time.unscaledTime;
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null, "no Fire in Hard 7");
            AssertStillAir(c, "start");
            AssertHardSevenAtStart(c, "start");
            Assert.That(CastNamed(c, "Typhoon Hard 7 Cast").gameObject.activeInHierarchy, Is.True);
            Assert.That(CastNamed(c, "Typhoon Easy 2 Cast").gameObject.activeInHierarchy, Is.False, "no Easy 2 cast");
            Assert.That(CastNamed(c, "Fire Hard 4 Cast").gameObject.activeInHierarchy, Is.False, "no Fire Hard 4 cast");
            Assert.That(c.Student.sleeveFlame.gameObject.activeInHierarchy, Is.False, "no sleeve flame");
            Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False);

            var surprised = false;
            while (!c.actionBar.IsVisible && Time.unscaledTime - started < 6f)
            {
                surprised |= c.Student.CurrentSprite.name.Contains("surprised");
                Assert.That(c.Student.bubble.gameObject.activeSelf, Is.False, "no line before the Action Bar");
                AssertHardSevenFrame(c, "the start");
                yield return null;
            }
            Assert.That(c.actionBar.IsVisible, Is.True, "the Action Bar shows");
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f / TestPlaySpeed.Value), "the Action Bar waits 1 second");
            Assert.That(surprised, Is.False, "an \"after\" Level starts still");
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4), "a Hard Level shows four Choices");
        }

        [UnityTest]
        public IEnumerator TyphoonHard7_SafeChoice_StaysWithMom_WhileDadChecksTheShed_Boy() => PlayHardSevenSafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard7_SafeChoice_StaysWithMom_WhileDadChecksTheShed_Girl() => PlayHardSevenSafe(StudentKind.Girl);

        // The Reaction by Mom: centred at (123,147), above Mom's head (row 163) and below the Caption.
        static readonly Vector2 HardSevenSafeReaction = new Vector2(123f, 147f);

        // Design H7 (TY-57, TY-59): the Student walks to Mom at (123,230) and stands with her. Then Dad walks from (191,208)
        // through (249,208) to (309,208) and kneels to check the shed, his path above the roof sheet and the glass. Then
        // "I'm safe!".
        IEnumerator PlayHardSevenSafe(StudentKind kind)
        {
            yield return StartLevel(HardSeven, kind);
            var c = Level();
            yield return ActionBarShown(c);
            var dad = LevelDad(c);
            var mom = LevelMom(c);
            Tap(c, "stay_mom");

            // Each frame while the Student still walks to Mom, Dad stays where he started.
            var dadLeftEarly = false;
            yield return WaitInHardSeven(c, () =>
            {
                var withMom = c.Student.X == HardSevenWithMomX && !c.Student.IsWalking;
                if (!withMom && (dad.X != HardSevenDadX || dad.Y != HardSevenDadY)) dadLeftEarly = true;
                return withMom;
            }, "the Student reaches Mom", 10f);
            Assert.That(dadLeftEarly, Is.False, "Dad goes only once the Student is with Mom");
            Assert.That(Gap(StudentFrame(c), GrownUpFrame(mom)), Is.LessThanOrEqualTo(4f), "with Mom");

            var lastX = dad.X;
            var passedVia = false;
            yield return WaitInHardSeven(c, () =>
            {
                Assert.That(dad.X, Is.GreaterThanOrEqualTo(lastX), "Dad walks toward the shed");
                passedVia |= Mathf.Approximately(dad.X, HardSevenDadViaX);
                lastX = dad.X;
                Assert.That(c.Student.X, Is.EqualTo(HardSevenWithMomX), "the Student stays with Mom");
                return dad.Pose == GrownUpPose.Kneel;
            }, "Dad kneels by the shed", 15f);
            Assert.That(passedVia || lastX > HardSevenDadViaX, Is.True, "Dad passes (249,208)");
            Assert.That(dad.X + " " + dad.Y, Is.EqualTo(HardSevenDadCheckX + " " + HardSevenDadY), "Dad checks the shed");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_kneel_"));

            yield return WaitInHardSeven(c, () => c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionSafe,
                "I'm safe!", 10f);
            Assert.That(c.Student.X, Is.EqualTo(HardSevenWithMomX));
            AssertHardReaction(c, HardSevenSafeReaction, "with Mom");
            AssertBubbleClear(ReactionRect(c), "with Mom", new[] { ("Mom", GrownUpFrame(mom)), ("Dad", GrownUpFrame(dad)), ("the shed", Shed) });
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator TyphoonHard7_UnsafeChoices_StopShortOfTheShedSheetAndGlass_AndTryAgainResetsEveryone_Boy() =>
            PlayHardSevenUnsafe(StudentKind.Boy);

        [UnityTest]
        public IEnumerator TyphoonHard7_UnsafeChoices_StopShortOfTheShedSheetAndGlass_AndTryAgainResetsEveryone_Girl() =>
            PlayHardSevenUnsafe(StudentKind.Girl);

        // Pick up the roof sheet stops at (222,230) and Go into the broken shed at (225,230); their Reaction sits right of
        // Dad at (245,156), below the Hint. Sweep up the glass walks toward the broom and stops at (62,230), with the
        // Reaction above Mom's head at (62,147).
        static readonly (string action, float x, Vector2 reaction)[] HardSevenStops =
        {
            ("roof_sheet", 222f, new Vector2(245f, 156f)),
            ("enter_shed", 225f, new Vector2(245f, 156f)),
            ("sweep_glass", 62f, new Vector2(62f, 147f)),
        };

        IEnumerator PlayHardSevenUnsafe(StudentKind kind)
        {
            yield return StartLevel(HardSeven, kind);
            var c = Level();
            yield return ActionBarShown(c);

            foreach (var (action, stopX, reaction) in HardSevenStops)
            {
                Tap(c, action);
                yield return WaitInHardSeven(c, () =>
                {
                    Assert.That(LevelDad(c).AtStart, Is.True, action + ": Dad stays");
                    return c.Student.bubble.gameObject.activeSelf && c.Student.bubble.Line == UIStrings.ReactionWait;
                }, action + ": Hmm, wait...", 15f);
                Assert.That(c.Student.X, Is.EqualTo(stopX), action + " stops short");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Wait), action);
                AssertHardReaction(c, reaction, action);
                AssertBubbleClear(ReactionRect(c), action, new[]
                {
                    ("Mom", GrownUpFrame(LevelMom(c))), ("Dad", GrownUpFrame(LevelDad(c))), ("the Student", StudentFrame(c)),
                    ("the shed", Shed), ("the roof sheet", RoofSheet), ("the glass", Glass), ("the broom", Broom),
                });
                yield return FeedbackShown(c);
                Assert.That(c.Attempt.LastChoiceSafe, Is.False, action);

                c.tryAgainButton.onClick.Invoke();
                yield return WaitInHardSeven(c, () => c.actionBar.IsVisible && !c.Student.IsWalking, action + ": Try Again", 15f);
                AssertHardSevenAtStart(c, action + ", after Try Again");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle), action + ": the Student stands again");
            }
        }

        [UnityTest]
        public IEnumerator TyphoonHard7_TryAgainAfterTheStop_ThenTheSafeChoice_StillLetsDadCheck()
        {
            yield return StartLevel(HardSeven);
            var c = Level();
            yield return ActionBarShown(c);
            Tap(c, "enter_shed");
            yield return FeedbackShown(c);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            AssertHardSevenAtStart(c, "after Try Again");
            var dad = LevelDad(c);
            var knelt = false;
            Tap(c, "stay_mom");
            yield return WaitInHardSeven(c, () =>
            {
                knelt |= dad.Pose == GrownUpPose.Kneel && dad.X == HardSevenDadCheckX;
                return c.Student.bubble.Line == UIStrings.ReactionSafe;
            }, "I'm safe!", 25f);
            Assert.That(knelt, Is.True, "Dad checks the shed");
            Assert.That(c.Student.X, Is.EqualTo(HardSevenWithMomX));
            yield return FeedbackShown(c);
            Assert.That(c.Attempt.LastChoiceSafe, Is.True);
        }

        // Typhoon Easy 2 and Fire Hard 4 still play in the yard as before, with none of Hard 7's shed, sheet, glass or broom.
        [UnityTest]
        public IEnumerator TyphoonEasy2_StaysInTheYard_WithNoHard7Cast()
        {
            yield return StartLevel(EasyTwo);
            var c = Level();
            Assert.That(CastNamed(c, "Typhoon Hard 7 Cast").gameObject.activeInHierarchy, Is.False);
            var easyTwoProps = new[] { "typhoon_yard_rope", "typhoon_yard_ball", "typhoon_yard_chair", "typhoon_yard_pail" };
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(),
                p => p.key.StartsWith("typhoon_yard_") && !easyTwoProps.Contains(p.key)), Is.False, "no Hard 7 prop shows");
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(), who => who.kind == GrownUpKind.Mom),
                Is.False, "Mom is not in Easy 2");
            Assert.That(c.Student.X, Is.EqualTo(180f));
            Assert.That(LevelDad(c).X + " " + LevelDad(c).Pose, Is.EqualTo("403 Kneel"), "Dad kneels by the drum");
            Assert.That(c.ActiveSetting.ActiveTyphoon.layers.darkSky.gameObject.activeInHierarchy, Is.True, "Easy 2 keeps its Dark Sky");
            yield return ActionBarShown(c);
        }

        [UnityTest]
        public IEnumerator FireHard4_InTheYard_ShowsNoHard7Cast()
        {
            yield return StartLevel(FireYard);
            var c = Level();
            Assert.That(CastNamed(c, "Typhoon Hard 7 Cast").gameObject.activeInHierarchy, Is.False);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>(),
                i => i.sprite != null && i.sprite.name.StartsWith("yard_shed")), Is.False, "no broken shed");
            Assert.That(c.Student.X, Is.EqualTo(181f));
        }

        [UnityTest]
        public IEnumerator TyphoonLoops_StopWhenTheLearnerLeavesForAnEarthquakeLevel_WhichStillShakes()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            yield return ActionBarShown(c);
            Assert.That(AudioManager.RainLoopPlaying, Is.True);

            var earthquake = new LevelId(Episode.Earthquake, Difficulty.Easy, 1);
            yield return StartLevel(earthquake);
            c = Level();
            Assert.That(AudioManager.RainLoopPlaying || AudioManager.WindLoopPlaying, Is.False);
            Assert.That(c.ActiveSetting.ActiveTyphoon, Is.Null);
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.True, "Earthquake Easy 1 still shakes");
        }

        static MainMenuController Menu() => UnityEngine.Object.FindAnyObjectByType<MainMenuController>();

        static AudioSource MusicSource() =>
            Array.Find(UnityEngine.Object.FindAnyObjectByType<AudioManager>().GetComponents<AudioSource>(),
                source => source.clip != null && source.clip == AudioManager.CurrentMusic);

        static bool MenuMusicSelected() =>
            AudioManager.CurrentMusic?.name == "Somewhere Sunny" ||
            AudioManager.CurrentMusic?.name == "Easy Lemon (60 second)";

        [UnityTest]
        public IEnumerator TyphoonMusic_PlaysSetAByDifficulty_AndTheMenuMusicComesBack()
        {
            yield return StartLevel(NormalOne);
            yield return WaitFor(() => AudioManager.CurrentMusic?.name == "Happy Alley", "Set A gameplay music for Typhoon Normal");
            Assert.That(MusicSource().loop, Is.True);
            AudioManager.PlayCompletionMusic(Episode.Typhoon);
            yield return WaitFor(() => AudioManager.CurrentMusic?.name == "Ukulele Short Theme", "the Set A completion cue");
            Assert.That(MusicSource().loop, Is.False, "the completion cue plays once");

            // Level Completed's Levels button.
            var levelScene = SceneManager.GetActiveScene();
            GameScenes.ToLevelSelect(Episode.Typhoon, Difficulty.Normal);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == GameScenes.MainMenu
                && SceneManager.GetActiveScene().handle != levelScene.handle
                && Menu() != null && Menu().levelPanel.IsVisible, "Typhoon Normal Level selection");
            yield return WaitFor(MenuMusicSelected, "menu music after Typhoon Normal 1");
            Assert.That(Menu().world.Current, Is.EqualTo(MenuBackground.RainyWindows), "Typhoon Normal Level selection");
            Menu().levelBack.onClick.Invoke();
            yield return Wait(0.5f);
            Assert.That(Menu().world.Current, Is.EqualTo(MenuBackground.BarangayHall), "Typhoon Difficulty selection");

            // Easy and Hard have no Scenario yet, so an empty scene named Level stands in for the Level scene:
            // the music follows the active scene's name and GameServices.CurrentLevel.
            var menuScene = SceneManager.GetActiveScene();
            foreach (var (difficulty, track) in new[] { (Difficulty.Easy, "Cherry Blossom"), (Difficulty.Hard, "Prelude and Action") })
            {
                GameServices.CurrentLevel = new LevelId(Episode.Typhoon, difficulty, 1);
                var level = SceneManager.CreateScene(GameScenes.Level);
                SceneManager.SetActiveScene(level);
                yield return WaitFor(() => AudioManager.CurrentMusic?.name == track, "Set A gameplay music for Typhoon " + difficulty);
                Assert.That(MusicSource().loop, Is.True);
                SceneManager.SetActiveScene(menuScene);
                yield return SceneManager.UnloadSceneAsync(level);
                yield return WaitFor(MenuMusicSelected, "menu music after Typhoon " + difficulty);
            }
        }

        // Starts every Level of one Typhoon Difficulty for the boy and then the girl, and waits for the
        // Action Bar. Any logged error fails the test.
        IEnumerator EveryLevelReachesTheActionBar(Difficulty difficulty)
        {
            foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
            {
                for (var n = 1; n <= Curriculum.LevelCount(difficulty); n++)
                {
                    var id = new LevelId(Episode.Typhoon, difficulty, n);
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
        public IEnumerator TyphoonEasy_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Easy);

        [UnityTest]
        public IEnumerator TyphoonNormal_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Normal);

        [UnityTest]
        public IEnumerator TyphoonHard_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Hard);
    }
}
