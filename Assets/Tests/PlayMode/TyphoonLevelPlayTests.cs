using System;
using System.Collections;
using System.IO;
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
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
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
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f), "the Action Bar waits 1 second");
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
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(0.9f), "the Action Bar waits 1 second");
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
    }
}
