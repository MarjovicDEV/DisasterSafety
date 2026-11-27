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
    /// Plays the Fire Levels in the real scenes. A Fire "during" Level never shakes: the Fire Bell rings,
    /// the Student is surprised, and the Action Bar slides up. Saves go to a temp folder.
    /// </summary>
    public class FireLevelPlayTests
    {
        static readonly LevelId NormalOne = new LevelId(Episode.Fire, Difficulty.Normal, 1);
        static readonly LevelId EarthquakeEasyOne = new LevelId(Episode.Earthquake, Difficulty.Easy, 1);

        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ds-fire-tests-" + Guid.NewGuid().ToString("N"));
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

        IEnumerator StartLevel(LevelId level)
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetDisplayName("Ana");
            GameServices.Progress.Open(level.Episode, level.Difficulty);
            GameServices.SaveProgress();
            GameScenes.PlayLevel(level);
            yield return WaitFor(() => Level()?.Level.Equals(level) == true && Level().ActiveSetting != null,
                level.Key + " to start");
        }

        static IEnumerator ReadyToChoose(LevelController c)
        {
            yield return WaitFor(() => c.Attempt != null && c.Attempt.Phase == AttemptPhase.Choosing, "the Choices");
            yield return Wait(0.4f);
        }

        static ActionButton ButtonFor(LevelController c, string action)
        {
            var index = Array.FindIndex(c.Attempt.Scenario.choices, choice => choice.action == action);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), c.Level + " has no action " + action);
            return c.actionBar.buttons[index];
        }

        static void Tap(LevelController c, string action) => ButtonFor(c, action).button.onClick.Invoke();

        static IEnumerator FeedbackShown(LevelController c) =>
            WaitFor(() => c.feedbackPanel.IsVisible, "the Feedback panel", 15f);

        static IEnumerator ActionBarShown(LevelController c) =>
            WaitFor(() => c.actionBar.IsVisible && !c.Student.IsWalking, "the Action Bar", 15f);

        static LevelProp Bag(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveProps, prop => prop != null && prop.key == "classroom_bag");

        static GrownUpActor Teacher(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Teacher);

        [Test]
        public void FireScenarios_LoadFromTheirOwnEpisodeFolder_AsPlayableLevels()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Problems, Is.Empty);
            Assert.That(library.Playable.IsPlayable(NormalOne), Is.True);
            Assert.That(library.TryGet(NormalOne, out var scenario), Is.True);
            Assert.That(scenario.StartsFireEffect, Is.True);
            Assert.That(scenario.Shakes, Is.False);
        }

        [UnityTest]
        public IEnumerator FireNormal1_RingsTheFireBell_InsteadOfShaking()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            var student = c.Student;
            Assert.That(c.ActiveSetting.key, Is.EqualTo("classroom_v2"));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False, "a Fire Level never shakes");
            Assert.That(c.ActiveSetting.ActiveFire, Is.Not.Null, "Fire Normal 1 has its own Fire effect");
            var library = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);
            Assert.That(library.fireBell, Is.Not.Null, "the recorded Fire Bell ships in the audio library");
            Assert.That(library.fireBell.name, Is.EqualTo("sfx_fire_bell"));

            yield return WaitFor(() => AudioManager.FireBellRinging, "the Fire Bell to ring");
            Assert.That(c.ActiveSetting.ActiveFire.IsRinging, Is.True);
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(student.bubble.Line, Is.EqualTo(UIStrings.ReactionWhoa));
            Assert.That(c.actionBar.IsVisible, Is.False, "the Action Bar waits for the bell");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);

            Assert.That(Bag(c), Is.Not.Null, "the bag is on the chair");
            Assert.That(Teacher(c), Is.Not.Null, "the Teacher is in the classroom");

            yield return ReadyToChoose(c);
            Assert.That(c.actionBar.IsVisible, Is.True);
            Assert.That(AudioManager.FireBellRinging, Is.True, "the bell keeps ringing while the Learner chooses");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle));
            Assert.That(ButtonFor(c, "line_up").label.text, Is.EqualTo("Line up and walk out"));
            Assert.That(ButtonFor(c, "line_up").icon.sprite.name, Is.EqualTo("icon_fire_line_up"));
            Assert.That(ButtonFor(c, "bag").icon.sprite.name, Is.EqualTo("icon_fire_bag"));
            Assert.That(ButtonFor(c, "desk").icon.sprite.name, Is.EqualTo("icon_desk"));
        }

        [UnityTest]
        public IEnumerator FireNormal1_PauseStopsTheFireBell_AndResumeRingsIt()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            yield return ReadyToChoose(c);
            Assert.That(AudioManager.FireBellRinging, Is.True);

            c.pauseButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.True);
            Assert.That(AudioManager.FireBellRinging, Is.False, "Pause stops the Fire Bell");

            c.resumeButton.onClick.Invoke();
            Assert.That(c.IsPaused, Is.False);
            Assert.That(AudioManager.FireBellRinging, Is.True, "Resume rings it again");
        }

        [UnityTest]
        public IEnumerator FireNormal1_SafeChoice_LinesUpBehindTheTeacher_AndCompletes()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            var student = c.Student;
            yield return ReadyToChoose(c);
            var bag = Bag(c);
            var teacher = Teacher(c);
            var startX = c.ActiveSetting.StartX;

            Tap(c, "line_up");
            yield return WaitFor(() => !teacher.AtStart, "the Teacher to lead the line out");
            Assert.That(bag.AtStart, Is.True, "the Student leaves the bag on the chair");
            Assert.That(student.X, Is.LessThan(startX), "the Student walks toward the door");
            Assert.That(student.X, Is.GreaterThan(teacher.X), "the Student walks behind the Teacher");

            yield return FeedbackShown(c);
            Assert.That(AudioManager.FireBellRinging, Is.False, "the bell stops once the Student is out of danger");
            Assert.That(c.ActiveSetting.ActiveFire.IsRinging, Is.False);
            Assert.That(student.X, Is.LessThanOrEqualTo(60f), "the Student reached the door");
            Assert.That(bag.AtStart, Is.True);
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.SafeHeading));

            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(c.LastResult.Stars, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator FireNormal1_GetYourBag_StopsWithTheBag_AndTryAgainPutsItBack()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            var student = c.Student;
            yield return ReadyToChoose(c);
            var bag = Bag(c);
            var teacher = Teacher(c);

            Tap(c, "bag");
            yield return WaitFor(() => student.bubble.Line == UIStrings.ReactionWait, "the bag stop");
            Assert.That(bag.transform.IsChildOf(student.transform), Is.True, "the Student holds the bag");
            Assert.That(AudioManager.FireBellRinging, Is.True, "the bell rings on after an Unsafe Choice");

            yield return FeedbackShown(c);
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.UnsafeHeading));
            Assert.That(c.tryAgainButton.gameObject.activeSelf, Is.True);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(bag.AtStart, Is.True, "the bag is back on the chair");
            Assert.That(teacher.AtStart, Is.True);
            Assert.That(student.X, Is.EqualTo(c.ActiveSetting.StartX));
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle));
            Assert.That(ButtonFor(c, "bag").button.interactable, Is.False);
            Assert.That(AudioManager.FireBellRinging, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal1_DuckUnderTheDesk_StopsUnderTheDesk_AndTryAgainReturns()
        {
            yield return StartLevel(NormalOne);
            var c = Level();
            var student = c.Student;
            yield return ReadyToChoose(c);
            var desk = c.ActiveSetting.ActOutFor("desk");
            var teacher = Teacher(c);

            Tap(c, "desk");
            yield return WaitFor(() => student.bubble.Line == UIStrings.ReactionWait, "the desk stop", 15f);
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Crouch), "the Student stops crouched under the desk");
            Assert.That(student.X, Is.EqualTo(desk.StopX(c.ActiveSetting.StartX)));
            Assert.That(desk.FirstOverlay.activeSelf, Is.True);

            yield return FeedbackShown(c);
            Assert.That(c.feedbackText.text, Does.Contain("earthquakes"));
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(desk.FirstOverlay.activeSelf, Is.False);
            Assert.That(student.X, Is.EqualTo(c.ActiveSetting.StartX));
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle));
            Assert.That(teacher.AtStart, Is.True);
            Assert.That(Bag(c).AtStart, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal1_LeavingTheLevel_StopsTheFireBell()
        {
            yield return StartLevel(NormalOne);
            yield return WaitFor(() => AudioManager.FireBellRinging, "the Fire Bell to ring");
            GameScenes.ToMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == GameScenes.MainMenu, "the Main Menu");
            yield return Wait(0.2f);
            Assert.That(AudioManager.FireBellRinging, Is.False);
        }

        [UnityTest]
        public IEnumerator EarthquakeEasy1_StillShakes_AndRingsNoBell()
        {
            yield return StartLevel(EarthquakeEasyOne);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("classroom_v2"));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.True);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(Bag(c), Is.Null, "the Fire bag is not in the Earthquake classroom");
            Assert.That(Teacher(c), Is.Null);
            yield return ReadyToChoose(c);
            Assert.That(AudioManager.FireBellRinging, Is.False);
        }
    }
}
