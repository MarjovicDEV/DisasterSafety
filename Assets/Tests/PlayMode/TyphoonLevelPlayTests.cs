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
