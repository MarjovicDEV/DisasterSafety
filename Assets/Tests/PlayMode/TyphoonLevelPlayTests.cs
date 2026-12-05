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
