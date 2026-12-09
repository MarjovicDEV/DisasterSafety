using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DisasterSafety.Core;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using NUnit.Framework.Constraints;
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
        static readonly LevelId OutletNormal = new LevelId(Episode.Fire, Difficulty.Normal, 5);
        static readonly LevelId YardHard = new LevelId(Episode.Fire, Difficulty.Hard, 4);
        static readonly LevelId EarthquakeEasyOne = new LevelId(Episode.Earthquake, Difficulty.Easy, 1);

        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ds-fire-tests-" + Guid.NewGuid().ToString("N"));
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
        public IEnumerator FireEasy2_OpensDuringABrownoutWithoutFireEffects()
        {
            var id = new LevelId(Episode.Fire, Difficulty.Easy, 2);
            Assert.That(GameServices.LoadScenarios().Playable.IsPlayable(id), Is.True, "Fire Easy 2 must be playable");
            yield return StartLevel(id);
            var c = Level();
            Assert.That(c.Attempt.Scenario.setting, Is.EqualTo("home_night"));
            Assert.That(c.Attempt.Scenario.Shakes, Is.False);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(AudioManager.FireBellRinging, Is.False);
            yield return ActionBarShown(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator FireEasy1_LeavesTheLighterOnTheFloorAndReportsIt() =>
            PlayFireHome(1, StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireEasy2_BoyReceivesFlashlight() => PlayFireHome(2, StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireEasy2_GirlReceivesFlashlight() => PlayFireHome(2, StudentKind.Girl);

        IEnumerator PlayFireHome(int number, StudentKind kind)
        {
            var id = new LevelId(Episode.Fire, Difficulty.Easy, number);
            yield return StartLevel(id);
            var c = Level();
            bool night = number == 2;
            c.ActiveSetting.PrepareStudentStart(id.Key, kind);
            Assert.That(c.ActiveSetting.key, Is.EqualTo(night ? "home_night_v2" : "home_v2"));
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True);
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return Wait(0.65f);
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return WaitFor(() => c.actionBar.IsVisible, "before Level Action Bar", 0.85f);
            Assert.That(SmokeShown(c) || FlamesShown(c) || AudioManager.FireBellRinging, Is.False);
            var mom = c.ActiveSetting.ActiveGrownUps;
            Assert.That(mom, Has.Length.EqualTo(1));
            Assert.That(mom[0].CurrentSprite.name, Does.StartWith("mom_"));
            var prop = c.ActiveSetting.ActiveProps[0];
            var rect = (RectTransform)prop.transform;
            var start = rect.anchoredPosition;
            Tap(c, night ? "play_candle" : "light_it");
            yield return FeedbackShown(c);
            Assert.That(c.Student.X, Is.EqualTo(night ? 216f : 219f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(start));
            Assert.That(mom[0].AtStart, Is.True);
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(prop.AtStart, Is.True);
            Assert.That(c.Student.X, Is.EqualTo(night ? 147f : 237f));
            Tap(c, "tell_mom");
            yield return WaitFor(() => c.Student.bubble.Line ==
                (night ? "Mom, the candle is near the curtain!" : "Mom, a lighter!"), "report to Mom");
            if (night)
            {
                var carrier = mom[0];
                yield return WaitFor(() => prop.transform.IsChildOf(carrier.body.transform), "Mom picks up the candle");
                yield return WaitFor(() => carrier.IsWalking && carrier.X < 248f, "Mom carries the candle past the table edge");
                Assert.That(carrier.Y, Is.EqualTo(-6f), "Mom's feet are on the floor in front of the table legs.");
                Assert.That(carrier.Pose, Is.EqualTo(GrownUpPose.CarryCandle));
                Assert.That(prop.transform.parent, Is.EqualTo(carrier.body.transform));
                var carryFrame = carrier.CurrentSprite;
                yield return WaitFor(() => carrier.IsWalking && carrier.Pose == GrownUpPose.CarryCandle &&
                    carrier.CurrentSprite != carryFrame, "Mom changes stride while carrying the candle");
                yield return WaitFor(() => carrier.CurrentSprite.name == "mom_reach_1", "flashlight handoff");
            }
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!");
            Assert.That(rect.anchoredPosition, Is.EqualTo(night ? new Vector2(796f, 248f) : start));
            if (night)
                Assert.That(c.Student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ?
                    "girl_flashlight_" : "boy_flashlight_"));
            yield return FeedbackShown(c);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal3_OpensAtTheSchoolyardAfterTheDrill()
        {
            var id = new LevelId(Episode.Fire, Difficulty.Normal, 3);
            Assert.That(GameServices.LoadScenarios().Playable.IsPlayable(id), Is.True, "Fire Normal 3 must be playable");
            yield return StartLevel(id);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("schoolyard_v2"));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(AudioManager.FireBellRinging, Is.False);
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return Wait(0.65f);
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return WaitFor(() => c.actionBar.IsVisible, "Action Bar after one second", 0.85f);
        }

        [UnityTest]
        public IEnumerator FireNormal2_OpensInTheCorridorWithThreeChoices()
        {
            var level = new LevelId(Episode.Fire, Difficulty.Normal, 2);
            var library = GameServices.LoadScenarios();
            Assert.That(library.Playable.IsPlayable(level), Is.True, "Fire Normal 2 must be playable");
            yield return StartLevel(level);
            var controller = Level();
            Assert.That(controller.ActiveSetting.key, Is.EqualTo("corridor_v2"));
            yield return ReadyToChoose(controller);
            Assert.That(controller.Attempt.Scenario.choices, Has.Length.EqualTo(3));
        }

        // Every Fire layer in the Level scene, inactive Settings and casts included.
        static FireLayers[] AllFireLayers() =>
            UnityEngine.Object.FindObjectsByType<FireLayers>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // Smoke or Flames count as shown only when their layer object is live in the scene.
        static bool SmokeShown(LevelController c) =>
            Array.Exists(AllFireLayers(), layers => layers.smoke.gameObject.activeInHierarchy);

        static bool FlamesShown(LevelController c) =>
            Array.Exists(AllFireLayers(), layers => layers.flames.gameObject.activeInHierarchy);

        [UnityTest]
        public IEnumerator FireLayers_ShowOnlyInTheLevelsThatNameThem()
        {
            var earthquakeCorridor = new LevelId(Episode.Earthquake, Difficulty.Easy, 2);
            yield return StartLevel(earthquakeCorridor);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("corridor_v2"));
            Assert.That(AllFireLayers(), Is.Not.Empty, "the Level scene holds the Fire Normal 2 layers");
            yield return Wait(2f);
            Assert.That(SmokeShown(c), Is.False, "Earthquake Easy 2 shares the corridor without Smoke");
            Assert.That(FlamesShown(c), Is.False);

            yield return StartLevel(NormalOne);
            c = Level();
            yield return ReadyToChoose(c);
            Assert.That(SmokeShown(c), Is.False, "Fire Normal 1 is a drill without Smoke");
            Assert.That(FlamesShown(c), Is.False);

            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 2));
            c = Level();
            yield return ReadyToChoose(c);
            Assert.That(SmokeShown(c), Is.True, "Fire Normal 2 names Smoke");
            Assert.That(FlamesShown(c), Is.False, "Fire Normal 2 names no Flames");

            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 3));
            c = Level();
            yield return ReadyToChoose(c);
            Assert.That(SmokeShown(c), Is.False, "the class is outside after the drill");
            Assert.That(FlamesShown(c), Is.False);

            yield return StartLevel(KitchenEasy);
            c = Level();
            yield return ReadyToChoose(c);
            Assert.That(SmokeShown(c), Is.False, "Fire Easy 3 is before any fire");
            Assert.That(FlamesShown(c), Is.False);

            yield return StartLevel(KitchenNormal);
            c = Level();
            yield return ReadyToChoose(c);
            Assert.That(SmokeShown(c), Is.False, "Fire Normal 4 names no Smoke");
            Assert.That(FlamesShown(c), Is.True, "Fire Normal 4 names the pan Flames");

            foreach (var home in new[]
            {
                new LevelId(Episode.Earthquake, Difficulty.Normal, 2),
                new LevelId(Episode.Earthquake, Difficulty.Normal, 3),
                new LevelId(Episode.Earthquake, Difficulty.Hard, 1),
                new LevelId(Episode.Fire, Difficulty.Easy, 1),
            })
            {
                yield return StartLevel(home);
                c = Level();
                yield return ReadyToChoose(c);
                Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"), home.Key);
                Assert.That(SmokeShown(c) || FlamesShown(c), Is.False, home.Key);
                Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(),
                    prop => prop.key == "home_outlet" || prop.key == "sparks"), Is.False, home.Key);
                Assert.That(Array.Exists(c.ActiveSetting.GetComponentsInChildren<GrownUpActor>(),
                    who => who.kind == GrownUpKind.Dad), Is.False, home.Key);
            }
        }

        [UnityTest]
        public IEnumerator FireNormal2_SmokeFadesBeforeTheBell_AndPauses()
        {
            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 2));
            var c = Level();
            var layers = c.ActiveSetting.ActiveFire.layers;
            yield return WaitFor(() => layers.opacity.alpha > 0f, "visible Smoke");
            Assert.That(layers.opacity.alpha, Is.LessThan(1f));
            Assert.That(AudioManager.FireBellRinging, Is.False);
            Assert.That(c.actionBar.IsVisible, Is.False);
            Assert.That(layers.flames.gameObject.activeSelf, Is.False);
            c.pauseButton.onClick.Invoke();
            var position = layers.smoke.rectTransform.anchoredPosition;
            var alpha = layers.opacity.alpha;
            yield return Wait(0.35f);
            Assert.That(layers.smoke.rectTransform.anchoredPosition, Is.EqualTo(position));
            Assert.That(layers.opacity.alpha, Is.EqualTo(alpha));
            c.resumeButton.onClick.Invoke();
            yield return WaitFor(() => AudioManager.FireBellRinging, "bell after Smoke");
            Assert.That(layers.opacity.alpha, Is.EqualTo(1f));
            Assert.That(layers.smoke.rectTransform.anchoredPosition, Is.Not.EqualTo(position));
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return ReadyToChoose(c);
        }

        [UnityTest]
        public IEnumerator FireLayers_FlamesAtANamedPoint_PauseAndResume()
        {
            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 2));
            var c = Level();
            yield return ReadyToChoose(c);
            var setting = c.ActiveSetting;
            var start = Array.Find(setting.levelStarts, entry => entry.level == c.Level.Key);
            // Exercise a Flames-only start using the same serialized layers as a later Fire Level.
            start.smoke = false;
            var source = (RectTransform)new GameObject("Test flame source", typeof(RectTransform)).transform;
            source.SetParent(setting.transform, false);
            source.anchoredPosition = new Vector2(160f, 72f);
            start.flamesAt = source;
            setting.PrepareStudentStart(start.level, StudentKind.Boy);
            var layers = start.fire.layers;
            Assert.That(layers.smoke.gameObject.activeSelf, Is.False);
            Assert.That(layers.flames.gameObject.activeSelf, Is.True);
            Assert.That(Vector3.Distance(layers.flames.rectTransform.position, start.flamesAt.position),
                Is.LessThan(0.001f), "the base of the Flames is at the named point");
            yield return WaitFor(() => layers.flames.sprite.name == "flames_small_1", "second Flames frame");
            c.pauseButton.onClick.Invoke();
            var frame = layers.flames.sprite;
            yield return Wait(0.35f);
            Assert.That(layers.flames.sprite, Is.EqualTo(frame));
            c.resumeButton.onClick.Invoke();
            yield return WaitFor(() => layers.flames.sprite != frame, "Flames to resume");
        }

        [UnityTest]
        public IEnumerator FireNormal3_ClassmatesNeverLookLikeTheStudent()
        {
            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 3));
            var c = Level();
            foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
            {
                c.ActiveSetting.PrepareStudentStart("Fire/Normal/3", kind);
                var own = kind == StudentKind.Girl ? "girl_" : "boy_";
                var shown = 0;
                foreach (var image in c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>())
                {
                    if (!image.name.StartsWith("Classmate")) continue;
                    shown++;
                    Assert.That(image.sprite.name, Does.Not.StartWith(own), image.name + " twins the " + kind + " Student");
                }
                Assert.That(shown, Is.GreaterThan(0), "a classmate stands in the line with the " + kind + " Student");
            }
        }

        [UnityTest]
        public IEnumerator FireNormal3_ReturnsFromBothStops_AndCompletesAtHeadcount()
        {
            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 3));
            var c = Level();
            yield return ReadyToChoose(c);
            foreach (var action in new[] { "go_home", "back_bag" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Student.X, Is.EqualTo(action == "go_home" ? 396f : 217f));
                Assert.That(c.Student.Y, Is.EqualTo(action == "go_home" ? -12f : -18f),
                    "the bag stop is on the path in front of the steps, not on the doorstep");
                Assert.That(Teacher(c).AtStart, Is.True);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(270f));
                Assert.That(c.Student.Y, Is.Zero);
            }
            Tap(c, "stay_class");
            yield return WaitFor(() => Teacher(c).CurrentSprite.name.StartsWith("teacher_count_"), "headcount");
            Assert.That(c.Student.X, Is.EqualTo(152f));
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "safe Reaction");
            yield return FeedbackShown(c);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal2_UnsafeStopsReset_ThenStudentWalksLowBehindTeacher()
        {
            yield return StartLevel(new LevelId(Episode.Fire, Difficulty.Normal, 2));
            var c = Level();
            yield return ReadyToChoose(c);
            foreach (var action in new[] { "run_smoke", "hide_cr" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Student.X, Is.EqualTo(action == "hide_cr" ? 95f : 340f));
                if (action == "run_smoke")
                    Assert.That(c.Student.X, Is.GreaterThan(Teacher(c).X), "the run goes past the Teacher toward the exit");
                Assert.That(c.Student.Y, Is.Zero);
                Assert.That(Teacher(c).AtStart, Is.True);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(c.ActiveSetting.StartX));
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle));
            }
            Tap(c, "stay_low");
            yield return WaitFor(() => c.Student.Pose == StudentPose.WalkLow, "handkerchief at the nose");
            Assert.That(c.Student.CurrentSprite.name, Does.Contain("_walk_low_"));
            Assert.That(c.Student.X, Is.LessThan(Teacher(c).X));
            yield return FeedbackShown(c);
            Assert.That(c.Student.X, Is.EqualTo(361f));
            Assert.That(Teacher(c).X, Is.EqualTo(402f));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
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

            var openDoor = c.ActiveSetting.ActOutFor("line_up").FirstOverlay;
            Assert.That(openDoor, Is.Not.Null, "the classroom has an open-door view");
            Assert.That(openDoor.activeInHierarchy, Is.False, "the door starts closed");
            Tap(c, "line_up");
            yield return WaitFor(() => !teacher.AtStart, "the Teacher to lead the line out");
            Assert.That(openDoor.activeInHierarchy, Is.True, "the door opens before the class walks out");
            Assert.That(bag.AtStart, Is.True, "the Student leaves the bag on the chair");
            Assert.That(student.X, Is.LessThan(startX), "the Student walks toward the door");
            Assert.That(student.X, Is.GreaterThan(teacher.X), "the Student walks behind the Teacher");

            yield return FeedbackShown(c);
            Assert.That(AudioManager.FireBellRinging, Is.False, "the bell stops once the Student is out of danger");
            Assert.That(c.ActiveSetting.ActiveFire.IsRinging, Is.False);
            Assert.That(student.X, Is.LessThanOrEqualTo(60f), "the Student reached the door");
            Assert.That(openDoor.activeInHierarchy, Is.True, "the doorway stays open while the class exits");
            Assert.That(bag.AtStart, Is.True);
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.SafeHeading));

            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(c.LastResult.Stars, Is.EqualTo(3));
            Assert.That(c.nextButton.gameObject.activeSelf, Is.True, "Normal 2 follows Normal 1");
            c.nextButton.onClick.Invoke();
            yield return WaitFor(() => Level()?.Level.Key == "Fire/Normal/2", "Fire Normal 2 to open");
        }

        [UnityTest]
        public IEnumerator FireNormal1_GetYourBag_TryAgainAndAReplay_PutTheBagBackInTheSamePlace()
        {
            var places = new System.Collections.Generic.List<Vector3>();
            for (var play = 0; play < 2; play++)
            {
                yield return StartLevel(NormalOne);
                var c = Level();
                yield return ReadyToChoose(c);
                places.Add(Bag(c).transform.localPosition);
                Tap(c, "bag");
                yield return FeedbackShown(c);
                Assert.That(Bag(c).AtStart, Is.False, "play " + play + ": the Student holds the bag");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(Bag(c).AtStart, Is.True, "play " + play + ": Try Again puts the bag back");
                places.Add(Bag(c).transform.localPosition);
            }
            Assert.That(places, Is.All.EqualTo(places[0]), "every start and Try Again has the bag in the same place");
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

        // Fire Easy 3 and Normal 4 share the kitchen. The stove's left side is at x 308; the Student
        // never goes past StoveSafeX, in any Choice.
        static readonly LevelId KitchenEasy = new LevelId(Episode.Fire, Difficulty.Easy, 3);
        static readonly LevelId KitchenNormal = new LevelId(Episode.Fire, Difficulty.Normal, 4);
        const float StoveSafeX = 250f;
        const float KitchenStartX = 176f;

        static LevelProp Prop(LevelController c, string key) =>
            Array.Find(c.ActiveSetting.ActiveProps, prop => prop != null && prop.key == key);

        static GrownUpActor Mom(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Mom);

        static FireLayers PanFlames(LevelController c) => c.ActiveSetting.ActiveFire?.layers;

        // Follows an actor's x so a test can check how far it steps in either direction.
        sealed class FurthestX
        {
            public float Value = float.MinValue;
            public float Minimum = float.MaxValue;
        }

        static IEnumerator TrackFurthestX(PoseActor actor, FurthestX furthest)
        {
            while (actor != null)
            {
                furthest.Value = Mathf.Max(furthest.Value, actor.X);
                furthest.Minimum = Mathf.Min(furthest.Minimum, actor.X);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FireNormal5_SeesOnlyTheOutletSparksAndFlamesBeforeChoosing()
        {
            yield return StartOutletNormal();
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("home_v2"));
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            var fire = c.ActiveSetting.ActiveFire;
            Assert.That(fire, Is.Not.Null);
            Assert.That(fire.start, Is.EqualTo(FireStart.SeenFlames));
            Assert.That(fire.bell, Is.Null);
            Assert.That(SmokeShown(c), Is.False);

            var outlet = Prop(c, "home_outlet");
            var sparks = Prop(c, "sparks");
            Assert.That(outlet, Is.Not.Null);
            Assert.That(sparks, Is.Not.Null);
            Assert.That(outlet.gameObject.activeInHierarchy && sparks.gameObject.activeInHierarchy, Is.True);
            var outletRect = (RectTransform)outlet.transform;
            var flame = fire.layers.flames;
            Assert.That(flame.gameObject.activeInHierarchy, Is.True);
            Assert.That(flame.sprite.name, Does.StartWith("flames_small_"));
            var flameBase = outletRect.InverseTransformPoint(flame.rectTransform.position);
            Assert.That(flameBase.x, Is.InRange(outletRect.rect.xMin, outletRect.rect.xMax));
            Assert.That(flameBase.y, Is.InRange(outletRect.rect.yMin, outletRect.rect.yMax));
            var sparksCentre = outletRect.InverseTransformPoint(sparks.image.rectTransform.TransformPoint(sparks.image.rectTransform.rect.center));
            Assert.That(sparksCentre.x, Is.InRange(outletRect.rect.xMin, outletRect.rect.xMax));
            Assert.That(Mathf.Abs(sparksCentre.y - outletRect.rect.yMax), Is.LessThanOrEqualTo(24f));
            Assert.That(Array.FindAll(AllFireLayers(), layers => layers.flames.gameObject.activeInHierarchy), Has.Length.EqualTo(1));

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWhoa, "the Student to see the fire");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return ReadyToChoose(c);
            Assert.That(c.Attempt.Scenario.choices, Has.Length.EqualTo(3));
            Assert.That(ButtonFor(c, "water").label.text, Is.EqualTo("Pour water\non it"));
            Assert.That(AudioManager.FireBellRinging || c.ActiveSetting.shaker.IsShaking, Is.False);
        }

        [UnityTest]
        public IEnumerator FireNormal5_Boy_UnsafeStopsReset_ThenMomEvacuatesAndDadPutsOutTheFlames() => PlayOutletNormal(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireNormal5_Girl_UnsafeStopsReset_ThenMomEvacuatesAndDadPutsOutTheFlames() => PlayOutletNormal(StudentKind.Girl);

        IEnumerator PlayOutletNormal(StudentKind kind)
        {
            yield return StartOutletNormal();
            var c = Level();
            c.ActiveSetting.PrepareStudentStart(OutletNormal.Key, kind);
            yield return ReadyToChoose(c);
            var start = c.Student.X;
            var dad = Array.Find(c.ActiveSetting.ActiveGrownUps, who => who.kind == GrownUpKind.Dad);
            var mom = Mom(c);
            var outlet = Prop(c, "home_outlet");
            var sparks = Prop(c, "sparks");
            var flames = c.ActiveSetting.ActiveFire.layers.flames;
            var extinguisher = Prop(c, "home_extinguisher");
            Assert.That(dad, Is.Not.Null);
            Assert.That(mom, Is.Not.Null);
            Assert.That(dad.X, Is.LessThan(0f));
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_"));
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_"));
            Assert.That(outlet, Is.Not.Null);
            Assert.That(sparks, Is.Not.Null);
            Assert.That(extinguisher, Is.Not.Null);
            Assert.That(extinguisher.gameObject.activeInHierarchy, Is.False, "the extinguisher is staged only for Dad's response");

            var studentFurthest = new FurthestX();
            var dadFurthest = new FurthestX();
            var trackStudent = c.StartCoroutine(TrackFurthestX(c.Student, studentFurthest));
            var trackDad = c.StartCoroutine(TrackFurthestX(dad, dadFurthest));
            var dadStart = dad.X;
            foreach (var action in new[] { "water", "pull_plugs" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Student.X, Is.GreaterThan(start).And.LessThan(174f), action + " stops before the table and outlet");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Wait), action);
                Assert.That(dad.AtStart && mom.AtStart, Is.True, action);
                Assert.That(outlet.AtStart && sparks.AtStart && flames.gameObject.activeInHierarchy, Is.True, action);
                Assert.That(extinguisher.gameObject.activeInHierarchy, Is.False, "the Student never handles the extinguisher");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(start));
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle));
                Assert.That(dad.AtStart && mom.AtStart && outlet.AtStart && sparks.AtStart, Is.True);
                Assert.That(outlet.gameObject.activeInHierarchy && sparks.gameObject.activeInHierarchy &&
                    flames.gameObject.activeInHierarchy, Is.True);
            }
            Assert.That(dadFurthest.Value, Is.EqualTo(dadStart), "Dad stays outside during both Unsafe Choices and Try Again");
            Assert.That(dadFurthest.Minimum, Is.EqualTo(dadStart), "Dad does not move farther offstage either");
            Assert.That(ButtonFor(c, "tell_dad").label.text.Replace('\n', ' '), Is.EqualTo("Tell Dad and go outside"));
            var yard = Prop(c, "home_fire_yard");
            var door = Prop(c, "home_fire_exit_door");
            var discharge = Prop(c, "home_extinguisher_discharge");
            Assert.That(yard, Is.Not.Null);
            Assert.That(door, Is.Not.Null);
            Assert.That(discharge, Is.Not.Null);
            Assert.That(yard.gameObject.activeInHierarchy || discharge.gameObject.activeInHierarchy, Is.False);

            Tap(c, "tell_dad");
            yield return WaitFor(() => c.Student.bubble.Line == "Dad, sparks!", "the call to Dad");
            Assert.That(c.Student.X, Is.LessThan(start), "the Student steps back before calling");
            Assert.That(dad.AtStart, Is.True, "Dad comes in after the call");
            yield return WaitFor(() => c.Student.IsWalking, "Mom to lead the Student to the door");
            Assert.That(!mom.AtStart && dad.AtStart, Is.True, "the Student leaves with Mom before Dad goes inside");
            yield return WaitFor(() => yard.gameObject.activeInHierarchy &&
                mom.CurrentSprite.name.StartsWith("mom_fire_call_"), "Mom to call 911 outside");
            Assert.That(c.Student.body.gameObject.activeInHierarchy && mom.body.gameObject.activeInHierarchy, Is.True);
            Assert.That(dad.body.gameObject.activeInHierarchy || discharge.gameObject.activeInHierarchy, Is.False);
            Assert.That(flames.gameObject.activeInHierarchy, Is.True, "the Flames remain during evacuation");
            yield return WaitFor(() => discharge.gameObject.activeInHierarchy, "Dad to use the extinguisher");
            Assert.That(yard.gameObject.activeInHierarchy, Is.False);
            Assert.That(door.gameObject.activeInHierarchy, Is.True, "Dad's way out is open");
            Assert.That(c.Student.body.gameObject.activeInHierarchy || mom.body.gameObject.activeInHierarchy, Is.False,
                "the Student and Mom are already outside");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_extinguisher_"));
            Assert.That(extinguisher.transform.parent, Is.EqualTo(dad.body.transform));
            Assert.That(flames.gameObject.activeInHierarchy, Is.True, "the burst starts with the Flames still visible");
            yield return WaitFor(() => !flames.gameObject.activeInHierarchy, "the small Flames to go out");
            Assert.That(sparks.gameObject.activeInHierarchy, Is.True, "the outlet stays energized");
            Assert.That(yard.gameObject.activeInHierarchy, Is.False, "Dad is still on his way out");
            yield return WaitFor(() => !door.gameObject.activeInHierarchy, "Dad to close the front door behind him");
            Assert.That(dad.body.gameObject.activeInHierarchy || yard.gameObject.activeInHierarchy, Is.False);
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(yard.gameObject.activeInHierarchy, Is.True, "the Level ends outside");
            Assert.That(c.Student.body.gameObject.activeInHierarchy && dad.body.gameObject.activeInHierarchy &&
                mom.body.gameObject.activeInHierarchy, Is.True, "Dad has joined the family outside");
            Assert.That(!flames.gameObject.activeInHierarchy && !discharge.gameObject.activeInHierarchy, Is.True);
            Assert.That(outlet.AtStart && sparks.AtStart, Is.True, "nobody touches the wiring");
            Assert.That(studentFurthest.Value, Is.LessThan(174f), "the Student never reaches the table or outlet");
            c.StopCoroutine(trackStudent);
            c.StopCoroutine(trackDad);
            Assert.That(AudioManager.FireBellRinging || c.ActiveSetting.shaker.IsShaking, Is.False);

            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"));
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_"));
            Assert.That(mom.CurrentSprite.name, Does.StartWith("mom_"));
            yield return FeedbackShown(c);
            Assert.That(c.feedbackText.text, Is.EqualTo("You warned Dad and went outside with Mom. Mom called 911. " +
                "Dad used an extinguisher made for electrical fires."));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal5_PauseStopsSparksOutletAndFlames_AndResumeRestartsThem()
        {
            yield return StartOutletNormal();
            var c = Level();
            yield return ReadyToChoose(c);
            var sparks = Prop(c, "sparks").image;
            var outlet = Prop(c, "home_outlet").image;
            var flames = c.ActiveSetting.ActiveFire.layers.flames;
            c.pauseButton.onClick.Invoke();
            var sparksFrame = sparks.sprite;
            var outletFrame = outlet.sprite;
            var flameFrame = flames.sprite;
            yield return Wait(0.35f);
            Assert.That(sparks.sprite, Is.SameAs(sparksFrame));
            Assert.That(outlet.sprite, Is.SameAs(outletFrame));
            Assert.That(flames.sprite, Is.SameAs(flameFrame));
            c.resumeButton.onClick.Invoke();
            yield return WaitFor(() => sparks.sprite != sparksFrame, "sparks to resume");
            yield return WaitFor(() => outlet.sprite != outletFrame, "outlet animation to resume");
            yield return WaitFor(() => flames.sprite != flameFrame, "Flames to resume");
        }

        IEnumerator StartOutletNormal()
        {
            var asset = Resources.Load<TextAsset>("Scenarios/" + OutletNormal.Key);
            Assert.That(asset, Is.Not.Null, "Fire Normal 5 has Scenario content");
            var library = new ScenarioLibrary(new[] { Scenario.Parse(asset.text) });
            Assert.That(library.Playable.IsPlayable(OutletNormal), Is.True,
                "Fire Normal 5 must be playable: " + string.Join("; ", library.Problems));
            yield return StartLevel(OutletNormal);
        }

        [UnityTest]
        public IEnumerator FireEasy3_OpensInTheKitchenWithoutFireEffects()
        {
            Assert.That(GameServices.LoadScenarios().Playable.IsPlayable(KitchenEasy), Is.True, "Fire Easy 3 must be playable");
            yield return StartLevel(KitchenEasy);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("kitchen_v2"));
            Assert.That(c.ActiveSetting.shaker == null || !c.ActiveSetting.shaker.IsShaking, Is.True, "the kitchen never shakes");
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null);
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return Wait(0.65f);
            Assert.That(c.actionBar.IsVisible, Is.False);
            Assert.That(AudioManager.FireBellRinging, Is.False);
            yield return WaitFor(() => c.actionBar.IsVisible, "Action Bar after one second", 0.85f);
            Assert.That(SmokeShown(c) || FlamesShown(c) || AudioManager.FireBellRinging, Is.False);
            Assert.That(c.Attempt.Scenario.choices, Has.Length.EqualTo(2));
            Assert.That(c.Student.X, Is.EqualTo(KitchenStartX));
            Assert.That(Mom(c), Is.Not.Null, "Mom is in the Level");
            Assert.That(Mom(c).X, Is.LessThan(0f), "Mom starts outside the screen door");
            Assert.That(Prop(c, "kitchen_pot"), Is.Not.Null, "the pot is on the stove");
            Assert.That(Prop(c, "kitchen_burner"), Is.Not.Null, "the burner is lit");
            Assert.That(Prop(c, "kitchen_burner").gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal4_OpensWithPanFlames_WithoutMomOrTheBell()
        {
            Assert.That(GameServices.LoadScenarios().Playable.IsPlayable(KitchenNormal), Is.True, "Fire Normal 4 must be playable");
            yield return StartLevel(KitchenNormal);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("kitchen_v2"));
            Assert.That(c.ActiveSetting.ActiveFire, Is.Not.Null, "Fire Normal 4 has its own Fire effect");
            var layers = PanFlames(c);
            Assert.That(layers, Is.Not.Null);
            Assert.That(layers.flames.gameObject.activeInHierarchy, Is.True);
            Assert.That(layers.smoke.gameObject.activeInHierarchy, Is.False);
            Assert.That(layers.flames.sprite.name, Does.StartWith("flames_pan_"), "the Flames are the pan Flames");
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null);
            Assert.That(mom.X, Is.LessThan(0f), "Mom starts outside the screen door");
            Assert.That(c.ActiveSetting.ActiveFire.start, Is.EqualTo(FireStart.SeenFlames), "the Student sees the Flames");
            Assert.That(c.ActiveSetting.ActiveFire.Shouts, Is.False, "nobody shouts before the Learner chooses");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWhoa, "the Student to see the Flames");
            Assert.That(AudioManager.FireBellRinging, Is.False, "a home Fire Level rings no Fire Bell");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(c.actionBar.IsVisible, Is.False, "the Action Bar waits for the Student's surprise");
            Assert.That(mom.X, Is.LessThan(0f), "Mom stays outside until the Student shouts");
            yield return ReadyToChoose(c);
            Assert.That(c.actionBar.IsVisible, Is.True);
            Assert.That(AudioManager.FireBellRinging, Is.False);
            Assert.That(c.Attempt.Scenario.choices, Has.Length.EqualTo(3));
            Assert.That(ButtonFor(c, "shout_out").label.text, Is.EqualTo("Shout \"Fire!\" and go out with Mom"));
        }

        [UnityTest]
        public IEnumerator FireEasy3_Boy_StopsBeforeTheStove_ThenCallsMom() => PlayKitchenEasy(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireEasy3_Girl_StopsBeforeTheStove_ThenCallsMom() => PlayKitchenEasy(StudentKind.Girl);

        IEnumerator PlayKitchenEasy(StudentKind kind)
        {
            yield return StartLevel(KitchenEasy);
            var c = Level();
            c.ActiveSetting.PrepareStudentStart(KitchenEasy.Key, kind);
            yield return ReadyToChoose(c);
            var furthest = new FurthestX();
            c.StartCoroutine(TrackFurthestX(c.Student, furthest));
            var mom = Mom(c);
            var pot = Prop(c, "kitchen_pot");
            var burner = Prop(c, "kitchen_burner");
            Assert.That(mom != null && pot != null && burner != null, Is.True, "Mom, the pot and the burner are in the kitchen");

            Tap(c, "move_pot");
            yield return FeedbackShown(c);
            Assert.That(c.Student.X, Is.GreaterThan(KitchenStartX).And.LessThanOrEqualTo(StoveSafeX),
                "the Student stops before the stove");
            Assert.That(pot.AtStart && burner.AtStart && mom.AtStart, Is.True, "nobody touches the stove");
            c.tryAgainButton.onClick.Invoke();
            yield return ActionBarShown(c);
            Assert.That(c.Student.X, Is.EqualTo(KitchenStartX));
            Assert.That(pot.AtStart && burner.AtStart && mom.AtStart, Is.True);

            Tap(c, "call_mom");
            yield return WaitFor(() => c.Student.bubble.Line == "Mom, the pot!", "the call to Mom");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Call));
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionReady, "All ready!", 15f);
            Assert.That(mom.X, Is.EqualTo(295f), "Mom ends at the stove");
            Assert.That(burner.gameObject.activeSelf, Is.False, "Mom turned the heat down");
            Assert.That(pot.AtStart, Is.True, "the pot stays on the stove");
            Assert.That(c.Student.X, Is.EqualTo(KitchenStartX), "the Student calls from where it stands");
            Assert.That(furthest.Value, Is.LessThanOrEqualTo(StoveSafeX));
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"));
            yield return FeedbackShown(c);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal4_Boy_UnsafeStopsReset_ThenGoesOutWithMom() => PlayKitchenNormal(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireNormal4_Girl_UnsafeStopsReset_ThenGoesOutWithMom() => PlayKitchenNormal(StudentKind.Girl);

        IEnumerator PlayKitchenNormal(StudentKind kind)
        {
            yield return StartLevel(KitchenNormal);
            var c = Level();
            c.ActiveSetting.PrepareStudentStart(KitchenNormal.Key, kind);
            yield return ReadyToChoose(c);
            var furthest = new FurthestX();
            c.StartCoroutine(TrackFurthestX(c.Student, furthest));
            var mom = Mom(c);
            var lid = Prop(c, "kitchen_lid");
            var pan = Prop(c, "kitchen_pan");
            var burner = Prop(c, "kitchen_burner");
            var cup = Prop(c, "kitchen_cup");
            Assert.That(lid != null && pan != null && burner != null && cup != null, Is.True,
                "the lid, the pan, the burner and the cup are props");
            var flames = PanFlames(c).flames;
            var momFurthest = new FurthestX();
            var trackMom = c.StartCoroutine(TrackFurthestX(mom, momFurthest));

            foreach (var action in new[] { "water", "carry_pan" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(c.Student.X, Is.GreaterThan(80f).And.LessThanOrEqualTo(StoveSafeX),
                    action + " stops before the stove");
                Assert.That(mom.X, Is.LessThan(0f), action + ": Mom stays outside");
                Assert.That(lid.AtStart && pan.AtStart && burner.AtStart && mom.AtStart, Is.True, action);
                Assert.That(flames.gameObject.activeInHierarchy, Is.True, "the Flames stay in the pan");
                if (action == "water")
                    Assert.That(cup.transform.IsChildOf(c.Student.transform), Is.True, "the Student holds the cup");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(KitchenStartX));
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle));
                Assert.That(lid.AtStart && pan.AtStart && burner.AtStart && mom.AtStart && cup.AtStart, Is.True);
                Assert.That(flames.gameObject.activeInHierarchy, Is.True);
            }
            c.StopCoroutine(trackMom);
            Assert.That(momFurthest.Value, Is.LessThan(0f), "Mom never comes in during an Unsafe Choice or Try Again");

            Tap(c, "shout_out");
            yield return WaitFor(() => c.Student.bubble.Line == "Fire!", "the Student to shout Fire!");
            Assert.That(mom.X, Is.LessThan(0f), "Mom comes in only after the shout");
            yield return WaitFor(() => mom.X > 0f, "Mom to come in through the screen door");
            yield return WaitFor(() => lid.transform.IsChildOf(mom.transform), "Mom picks up the lid", 10f);
            yield return WaitFor(() => mom.CurrentSprite.name == "mom_lid_0", "Mom covers the pan", 10f);
            Assert.That(flames.gameObject.activeInHierarchy, Is.False, "the lid ends the Flames");
            Assert.That(((RectTransform)lid.transform).anchoredPosition, Is.EqualTo(new Vector2(1252f, 396f)),
                "the lid sits on the pan");
            yield return WaitFor(() => mom.CurrentSprite.name == "mom_lid_1", "Mom turns off the stove", 10f);
            Assert.That(burner.gameObject.activeSelf, Is.False, "the stove is off");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionSafe, "I'm safe!", 15f);
            Assert.That(c.Student.X, Is.EqualTo(59f), "the Student is at the screen door");
            Assert.That(mom.X, Is.EqualTo(41f), "Mom is at the screen door");
            Assert.That(pan.AtStart, Is.True, "nobody moves the pan");
            Assert.That(furthest.Value, Is.LessThanOrEqualTo(StoveSafeX));
            Assert.That(AudioManager.FireBellRinging, Is.False);
            yield return FeedbackShown(c);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireNormal4_PauseStopsThePanFlames_AndResumeRestartsThem()
        {
            yield return StartLevel(KitchenNormal);
            var c = Level();
            yield return ReadyToChoose(c);
            var layers = PanFlames(c);
            Assert.That(layers, Is.Not.Null, "Fire Normal 4 has pan Flames");
            var first = layers.flames.sprite;
            yield return WaitFor(() => layers.flames.sprite != first, "the pan Flames to flicker");
            c.pauseButton.onClick.Invoke();
            var frame = layers.flames.sprite;
            yield return Wait(0.35f);
            Assert.That(layers.flames.sprite, Is.EqualTo(frame));
            c.resumeButton.onClick.Invoke();
            yield return WaitFor(() => layers.flames.sprite != frame, "Flames to resume");
        }

        [UnityTest]
        public IEnumerator Kitchen_NoGrownUpTwinsTheStudent()
        {
            foreach (var level in new[] { KitchenEasy, KitchenNormal })
            {
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("kitchen_v2"), level.Key);
                foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
                {
                    c.ActiveSetting.PrepareStudentStart(level.Key, kind);
                    var own = kind == StudentKind.Girl ? "girl_" : "boy_";
                    var studentBody = c.Student.body;
                    foreach (var image in c.ActiveSetting.GetComponentsInChildren<UnityEngine.UI.Image>())
                    {
                        if (image == studentBody || image.sprite == null) continue;
                        Assert.That(image.sprite.name, Does.Not.StartWith(own), image.name + " twins the " + kind + " Student");
                    }
                    Assert.That(Mom(c).CurrentSprite.name, Does.StartWith("mom_"));
                }
            }
        }

        // Fire Hard 1: the bedroom at night with Smoke (design H1, F11).
        static readonly LevelId BedroomHard = new LevelId(Episode.Fire, Difficulty.Hard, 1);
        static readonly LevelId EarthquakeBedroom = new LevelId(Episode.Earthquake, Difficulty.Normal, 1);
        // The left edge of the bedroom door frame, in art pixels (ArtSource/README-rollout.md, Fire Batch 7).
        const float BedroomDoorLeft = 319f;
        // The bed spans art x 104 to 216 (bedroom_bed at x 104, 112 pixels wide).
        const float BedLeft = 104f, BedRight = 216f;
        // The toy stands with its left edge at art x 287.
        const float ToyLeft = 287f;

        static bool NightShown() =>
            Array.Exists(UnityEngine.Object.FindObjectsByType<NightLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                night => night.gameObject.activeInHierarchy);

        static bool PropShown(LevelController c, string key) =>
            Array.Exists(c.ActiveSetting.GetComponentsInChildren<LevelProp>(), prop => prop.key == key);

        // The lowest edge of the Smoke, in world units: the bottom of the band and of the drifting layer.
        static float SmokeBottom(FireLayers layers)
        {
            var corners = new Vector3[4];
            var bottom = float.MaxValue;
            foreach (var image in new[] { layers.band, layers.smoke })
            {
                image.rectTransform.GetWorldCorners(corners);
                bottom = Mathf.Min(bottom, corners[0].y);
            }
            return bottom;
        }

        // The top of the Student's whole 32x50 frame, in world units. The head is never above it.
        static float StudentTop(LevelController c)
        {
            var corners = new Vector3[4];
            c.Student.body.rectTransform.GetWorldCorners(corners);
            return Mathf.Max(corners[1].y, corners[2].y);
        }

        sealed class CrawlWatch
        {
            public int Frames;
            public float HighestTop = float.MinValue;
            public float SmokeBottom = float.MaxValue;
            public readonly System.Collections.Generic.HashSet<string> Sprites = new System.Collections.Generic.HashSet<string>();
        }

        // Samples every frame of the crawl until the Feedback shows.
        static IEnumerator WatchCrawl(LevelController c, CrawlWatch watch)
        {
            var layers = c.ActiveSetting.ActiveFire.layers;
            while (c != null && !c.feedbackPanel.IsVisible)
            {
                if (c.Student.Pose == StudentPose.Crawl)
                {
                    watch.Frames++;
                    watch.HighestTop = Mathf.Max(watch.HighestTop, StudentTop(c));
                    watch.SmokeBottom = Mathf.Min(watch.SmokeBottom, SmokeBottom(layers));
                    watch.Sprites.Add(c.Student.CurrentSprite.name);
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FireHard1_OpensInTheBedroomAtNightWithSmokeAndFourChoices()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Playable.IsPlayable(BedroomHard), Is.True, "Fire Hard 1 must be playable");
            yield return StartLevel(BedroomHard);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("bedroom_v2"));
            var fire = c.ActiveSetting.ActiveFire;
            Assert.That(fire, Is.Not.Null, "Fire Hard 1 has a Fire effect");
            Assert.That(fire.start, Is.EqualTo(FireStart.SeenSmoke), "the Student sees the Smoke at home (F5)");
            Assert.That(NightShown(), Is.True, "Fire Hard 1 is at night");
            Assert.That(SmokeShown(c), Is.True, "Fire Hard 1 names Smoke");
            Assert.That(FlamesShown(c), Is.False, "Fire Hard 1 shows no Flames");
            foreach (var key in new[] { "picture", "books", "box" })
                Assert.That(PropShown(c, key), Is.False, key + " belongs to Earthquake Normal 1");
            Assert.That(PropShown(c, "bed"), Is.True);
            Assert.That(c.Student.Y, Is.GreaterThan(0f), "the Student starts on the bed");
            Assert.That(c.Student.X, Is.InRange(BedLeft, BedRight));
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWhoa, "the Student to see the Smoke");
            Assert.That(AudioManager.FireBellRinging, Is.False, "no Fire Bell at home");
            yield return ReadyToChoose(c);
            Assert.That(c.Attempt.Scenario.choices, Has.Length.EqualTo(4));
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit), "the Student sits up in bed");
        }

        [UnityTest]
        public IEnumerator FireHard1_NightAndSmokeStayOutOfEarthquakeNormal1()
        {
            yield return StartLevel(EarthquakeBedroom);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo("bedroom_v2"));
            yield return ReadyToChoose(c);
            Assert.That(NightShown(), Is.False);
            Assert.That(SmokeShown(c) || FlamesShown(c), Is.False);
            foreach (var key in new[] { "picture", "bed", "books", "box" })
                Assert.That(PropShown(c, key), Is.True, key);
            Assert.That(c.Student.X, Is.EqualTo(306f));
            Assert.That(c.Student.Y, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FireHard1_Boy_UnsafeStopsReset_ThenCrawlsLowUnderTheSmokeAndOut() => PlayBedroomHard(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireHard1_Girl_UnsafeStopsReset_ThenCrawlsLowUnderTheSmokeAndOut() => PlayBedroomHard(StudentKind.Girl);

        IEnumerator PlayBedroomHard(StudentKind kind)
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(kind);
            yield return StartLevel(BedroomHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var startX = c.ActiveSetting.StartX;
            var startY = c.ActiveSetting.StartY;
            var layers = c.ActiveSetting.ActiveFire.layers;

            foreach (var action in new[] { "hide_bed", "run_standing", "get_toy" })
            {
                var furthest = new FurthestX();
                var track = c.StartCoroutine(TrackFurthestX(c.Student, furthest));
                Tap(c, action);
                yield return FeedbackShown(c);
                c.StopCoroutine(track);
                Assert.That(c.Student.Y, Is.Zero, action + " stops on the floor");
                Assert.That(furthest.Value, Is.LessThan(BedroomDoorLeft - 16f), action + " stays clear of the door");
                Assert.That(StudentTop(c), Is.LessThan(SmokeBottom(layers)), action + " stays below the Smoke");
                if (action == "hide_bed")
                {
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Crouch), "the Student stops beside the bed, not under it");
                    Assert.That(c.Student.X, Is.InRange(BedLeft, BedRight));
                }
                if (action == "get_toy")
                    Assert.That(furthest.Value + 16f, Is.LessThan(ToyLeft), "the Student stops before reaching the toy");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(startX), action);
                Assert.That(c.Student.Y, Is.EqualTo(startY), action + ": back on the bed");
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit), action);
            }

            var watch = new CrawlWatch();
            var crawl = c.StartCoroutine(WatchCrawl(c, watch));
            Tap(c, "crawl_low");
            yield return FeedbackShown(c);
            c.StopCoroutine(crawl);
            Assert.That(watch.Frames, Is.GreaterThan(30), "the Student crawls to the door");
            Assert.That(watch.HighestTop, Is.LessThan(watch.SmokeBottom), "the head stays below the Smoke for the whole crawl");
            Assert.That(watch.Sprites, Has.Count.EqualTo(4), "all four crawl frames play");
            var own = kind == StudentKind.Girl ? "girl_crawl_" : "boy_crawl_";
            foreach (var sprite in watch.Sprites) Assert.That(sprite, Does.StartWith(own));
            Assert.That(c.Student.X, Is.GreaterThan(BedroomDoorLeft), "the Student reaches the open door");
            Assert.That(c.Student.Y, Is.GreaterThan(0f), "the Student goes out through the doorway");
            Assert.That(StudentTop(c), Is.LessThan(SmokeBottom(layers)));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        // Fire Hard 2 and 3 share the bedroom at night with Smoke and a closed door (design H2, H3).
        static readonly LevelId DoorHard = new LevelId(Episode.Fire, Difficulty.Hard, 2);
        static readonly LevelId TrappedHard = new LevelId(Episode.Fire, Difficulty.Hard, 3);
        // The bedroom window opening, in art pixels (ArtSource/README-rollout.md, Fire Batch 7).
        const float WindowLeft = 48f, WindowRight = 118f;
        // The closet spans art x 236 to 282.
        const float ClosetLeft = 236f, ClosetRight = 282f;

        static GrownUpActor Firefighter(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Firefighter);

        static bool Shown(LevelProp prop) => prop != null && prop.gameObject.activeInHierarchy;

        static bool ShownActor(PoseActor actor) => actor != null && actor.body.gameObject.activeInHierarchy;

        [UnityTest]
        public IEnumerator FireHard2And3_OpenInTheBedroomAtNightWithSmokeAndAClosedDoor()
        {
            var library = GameServices.LoadScenarios();
            foreach (var level in new[] { DoorHard, TrappedHard })
            {
                Assert.That(library.Playable.IsPlayable(level), Is.True, level.Key + " must be playable");
                yield return StartLevel(level);
                var c = Level();
                Assert.That(c.ActiveSetting.key, Is.EqualTo("bedroom_v2"), level.Key);
                Assert.That(c.ActiveSetting.ActiveFire.start, Is.EqualTo(FireStart.SeenSmoke), level.Key);
                Assert.That(NightShown(), Is.True, level.Key);
                Assert.That(SmokeShown(c), Is.True, level.Key);
                Assert.That(FlamesShown(c), Is.False, level.Key);
                Assert.That(Shown(Prop(c, "bedroom_door_closed")), Is.True, level.Key + ": the door is closed");
                Assert.That(Shown(Prop(c, "bedroom_window_open")), Is.False, level.Key);
                Assert.That(Shown(Prop(c, "bedroom_fire_yard")), Is.False, level.Key);
                Assert.That(ShownActor(Mom(c)) && Mom(c).X > 0f, Is.False, level.Key + ": Mom is outside");
                foreach (var key in new[] { "picture", "books", "box" })
                    Assert.That(PropShown(c, key), Is.False, level.Key + " hides " + key);
                yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWhoa, "the Student to see the Smoke");
                yield return ReadyToChoose(c);
                Assert.That(c.Attempt.Scenario.choices, Has.Length.EqualTo(4), level.Key);
            }
            var hard3 = Level();
            Assert.That(Firefighter(hard3), Is.Not.Null, "Hard 3 has the Firefighter");
            Assert.That(Firefighter(hard3).frames.wave, Has.Length.EqualTo(2));
            Assert.That(Firefighter(hard3).frames.kneel, Has.Length.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator FireHard2_Boy_UnsafeStopsReset_ThenFeelsTheHotDoorAndLeavesByTheWindow()
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(StudentKind.Boy);
            yield return StartLevel(DoorHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var startX = c.ActiveSetting.StartX;
            var startY = c.ActiveSetting.StartY;
            Assert.That(startY, Is.GreaterThan(0f), "the Student starts on the bed");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit));
            var layers = c.ActiveSetting.ActiveFire.layers;

            foreach (var action in new[] { "open_door", "hide_closet", "wait_bed" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(StudentTop(c), Is.LessThan(SmokeBottom(layers)), action + " stays below the Smoke");
                Assert.That(Shown(Prop(c, "bedroom_door_closed")), Is.True, action + ": the door never opens");
                if (action == "open_door")
                {
                    Assert.That(c.Student.X, Is.LessThan(BedroomDoorLeft), "the Student stops at the door, before opening it");
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Reach));
                }
                if (action == "hide_closet")
                {
                    Assert.That(c.Student.X, Is.InRange(ClosetLeft, ClosetRight), "the Student stops at the closet door");
                    Assert.That(c.Student.Pose, Is.Not.EqualTo(StudentPose.Crouch));
                }
                if (action == "wait_bed")
                {
                    Assert.That(c.Student.X, Is.EqualTo(startX));
                    Assert.That(c.Student.Y, Is.EqualTo(startY));
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit));
                }
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(startX), action);
                Assert.That(c.Student.Y, Is.EqualTo(startY), action);
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Sit), action);
            }

            var watch = new CrawlWatch();
            var crawl = c.StartCoroutine(WatchCrawl(c, watch));
            Tap(c, "feel_door");
            yield return WaitFor(() => c.Student.Pose == StudentPose.FeelDoor, "the back of the hand on the door");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith("boy_feel_door_"));
            Assert.That(c.Student.X, Is.LessThan(BedroomDoorLeft));
            Assert.That(c.Student.FacingLeft, Is.False, "the Student faces the door");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutHot, "the Student to feel the heat");
            Assert.That(Shown(Prop(c, "bedroom_door_closed")), Is.True, "the hot door stays closed");
            yield return WaitFor(() => Shown(Prop(c, "bedroom_window_open")), "the window to open");
            Assert.That(c.Student.X, Is.InRange(WindowLeft, WindowRight), "the Student opens the window");
            yield return FeedbackShown(c);
            c.StopCoroutine(crawl);
            Assert.That(watch.Frames, Is.GreaterThan(30));
            Assert.That(watch.HighestTop, Is.LessThan(watch.SmokeBottom), "the crawls stay below the Smoke");
            Assert.That(Shown(Prop(c, "bedroom_fire_yard")), Is.True, "the Student is outside in the yard");
            Assert.That(ShownActor(Mom(c)), Is.True, "Mom waits at the Meeting Place");
            Assert.That(Mathf.Abs(Mom(c).X - c.Student.X), Is.LessThan(60f), "the Student is with Mom");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator FireHard3_Girl_UnsafeStopsReset_ThenBlocksTheGapSignalsAndTheFirefighterComes()
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(StudentKind.Girl);
            yield return StartLevel(TrappedHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var startX = c.ActiveSetting.StartX;
            var layers = c.ActiveSetting.ActiveFire.layers;
            var firefighter = Firefighter(c);
            Assert.That(ShownActor(firefighter) && firefighter.Y >= 70f, Is.False, "no Firefighter at the window yet");
            Assert.That(Shown(Prop(c, "bedroom_blanket")), Is.True);
            Assert.That(Shown(Prop(c, "bedroom_cloth")), Is.True);
            Assert.That(Shown(Prop(c, "bedroom_blanket_gap")), Is.False);

            foreach (var action in new[] { "jump_window", "open_hot_door", "take_video" })
            {
                Tap(c, action);
                yield return FeedbackShown(c);
                Assert.That(StudentTop(c), Is.LessThan(SmokeBottom(layers)), action + " stays below the Smoke");
                Assert.That(Shown(Prop(c, "bedroom_door_closed")), Is.True, action + ": the door never opens");
                Assert.That(Shown(Prop(c, "bedroom_window_open")), Is.False, action + ": the window stays shut");
                if (action == "jump_window")
                {
                    Assert.That(c.Student.X, Is.InRange(WindowLeft, WindowRight), "the Student stops below the sill");
                    Assert.That(c.Student.Y, Is.LessThan(20f), "the Student never climbs up");
                }
                if (action == "open_hot_door")
                {
                    Assert.That(c.Student.X, Is.LessThan(BedroomDoorLeft));
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Reach));
                }
                if (action == "take_video")
                {
                    Assert.That(c.Student.X, Is.EqualTo(startX));
                    Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Phone));
                }
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(c.Student.X, Is.EqualTo(startX), action);
                Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Idle), action);
            }

            Tap(c, "block_signal");
            yield return WaitFor(() => Shown(Prop(c, "bedroom_blanket_gap")), "the blanket in the gap under the door");
            Assert.That(Shown(Prop(c, "bedroom_blanket")), Is.False, "the blanket left the bed");
            Assert.That(Shown(Prop(c, "bedroom_door_closed")), Is.True);
            yield return WaitFor(() => c.Student.Pose == StudentPose.Signal, "the cloth waving at the window");
            Assert.That(c.Student.CurrentSprite.name, Does.StartWith("girl_signal_"));
            Assert.That(c.Student.X, Is.InRange(WindowLeft, WindowRight));
            Assert.That(Shown(Prop(c, "bedroom_window_open")), Is.True);
            Assert.That(Shown(Prop(c, "bedroom_cloth")), Is.False, "the Student holds the cloth");
            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ActOutHelpHere, "the call for help");
            yield return WaitFor(() => Mom(c).Pose == GrownUpPose.Phone && ShownActor(Mom(c)), "Mom calling 911 outside");
            Assert.That(Shown(Prop(c, "bedroom_fire_yard")), Is.True, "Mom is outside in the yard");
            yield return FeedbackShown(c);
            Assert.That(Shown(Prop(c, "bedroom_fire_yard")), Is.False, "back in the bedroom");
            Assert.That(ShownActor(firefighter), Is.True, "the Firefighter reaches the window");
            Assert.That(firefighter.X, Is.InRange(WindowLeft, WindowRight));
            Assert.That(firefighter.Pose, Is.EqualTo(GrownUpPose.Wave));
            Assert.That(firefighter.CurrentSprite.name, Does.StartWith("firefighter_wave_"));
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Happy));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
        }
        [UnityTest]
        public IEnumerator FireHard4_Boy_ResetsUnsafeStopsThenStopsDropsAndRolls() => PlayYard(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireHard4_Girl_ResetsUnsafeStopsThenStopsDropsAndRolls() => PlayYard(StudentKind.Girl);

        IEnumerator PlayYard(StudentKind kind)
        {
            Assert.That(GameServices.LoadScenarios().Playable.IsPlayable(YardHard), Is.True,
                "Fire Hard 4 must be playable");
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(kind);
            yield return StartLevel(YardHard);
            var c = Level();
            var student = c.Student;
            Assert.That(c.ActiveSetting.key, Is.EqualTo("yard_v2"));
            Assert.That(c.Attempt.Scenario.Shakes, Is.False);
            Assert.That(c.ActiveSetting.shaker, Is.Null);
            Assert.That(SmokeShown(c), Is.False);
            Assert.That(AudioManager.FireBellRinging, Is.False);
            Assert.That(c.ActiveSetting.ActiveGrownUps, Is.Empty);
            var siga = Prop(c, "yard_siga");
            var sleeve = Prop(c, "sleeve_flame");
            Assert.That(Shown(siga), Is.True);
            Assert.That(Shown(sleeve), Is.True);
            Assert.That(sleeve.transform.parent, Is.EqualTo(student.body.transform));
            var sleeveRect = (RectTransform)sleeve.transform;
            var size = sleeveRect.sizeDelta;
            var place = sleeveRect.anchoredPosition;
            Assert.That(size, Is.EqualTo(new Vector2(6f, 8f) * student.unitsPerPixel));
            Assert.That(place, Is.EqualTo(new Vector2(1f, -23f) * student.unitsPerPixel));
            yield return WaitFor(() => student.Pose == StudentPose.Surprised && student.bubble.Line == "Whoa!",
                "the Student's opening Reaction");
            Assert.That(c.actionBar.IsVisible, Is.False);
            yield return ReadyToChoose(c);
            Assert.That(c.Attempt.Scenario.choices.Length, Is.EqualTo(4));
            Assert.That(student.X, Is.EqualTo(181f));
            Assert.That(AudioManager.FireBellRinging, Is.False);

            foreach (var (choice, stopX, pose) in new[]
            {
                ("run_help", 211f, StudentPose.Surprised),
                ("beat_hands", 181f, StudentPose.Pack),
                ("wave_arms", 181f, StudentPose.Surprised),
            })
            {
                var furthest = new FurthestX { Value = student.X };
                var track = c.StartCoroutine(TrackFurthestX(student, furthest));
                Tap(c, choice);
                for (var seconds = 0f; !c.feedbackPanel.IsVisible && seconds < 8f; seconds += Time.unscaledDeltaTime)
                {
                    Assert.That(student.X, Is.GreaterThanOrEqualTo(181f), choice);
                    Assert.That(Shown(sleeve), Is.True, choice);
                    Assert.That(sleeveRect.sizeDelta, Is.EqualTo(size), choice);
                    yield return null;
                }
                yield return FeedbackShown(c);
                c.StopCoroutine(track);
                Assert.That(furthest.Value, Is.EqualTo(stopX).Within(0.01f), choice);
                Assert.That(student.Pose, Is.EqualTo(pose), choice);
                Assert.That(sleeveRect.anchoredPosition, Is.EqualTo(place), choice);
                c.tryAgainButton.onClick.Invoke();
                if (choice == "run_help")
                {
                    yield return WaitFor(() => student.IsWalking && student.FacingLeft, "the walk back from the run stop");
                    Assert.That(Shown(sleeve), Is.True);
                    Assert.That(sleeveRect.anchoredPosition, Is.EqualTo(new Vector2(8f, -23f) * student.unitsPerPixel));
                }
                yield return ActionBarShown(c);
                Assert.That(student.X, Is.EqualTo(181f), choice);
                Assert.That(Shown(sleeve) && sleeve.AtStart && Shown(siga), Is.True, choice);
                Assert.That(sleeveRect.anchoredPosition, Is.EqualTo(place), choice);
            }

            var frames = new List<string>();
            var expectedX = new[] { 181f, 181f, 181f, 196f, 211f, 226f };
            var prefix = (kind == StudentKind.Boy ? "boy" : "girl") + "_stop_drop_roll_";
            Tap(c, "stop_drop_roll");
            var elapsed = 0f;
            while (!c.feedbackPanel.IsVisible && elapsed < 8f)
            {
                var sprite = student.CurrentSprite.name;
                if (sprite.StartsWith(prefix, StringComparison.Ordinal) && !frames.Contains(sprite))
                {
                    var frame = frames.Count;
                    Assert.That(frame, Is.LessThan(expectedX.Length));
                    Assert.That(sprite, Is.EqualTo(prefix + frame));
                    Assert.That(student.X, Is.EqualTo(expectedX[frame]));
                    if (frame == 0)
                    {
                        Assert.That(Shown(sleeve), Is.True);
                        Assert.That(sleeveRect.anchoredPosition, Is.EqualTo(new Vector2(9f, -21f) * student.unitsPerPixel));
                    }
                    frames.Add(sprite);
                }
                if (frames.Count >= 2) Assert.That(Shown(sleeve), Is.False);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(frames.Count, Is.EqualTo(6));
            yield return FeedbackShown(c);
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(student.X, Is.EqualTo(226f));
            Assert.That(Shown(sleeve), Is.False);
            Assert.That(Shown(siga), Is.True);
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(GameServices.Progress.IsCompleted(YardHard), Is.True);
        }

        [UnityTest]
        public IEnumerator FireHard4_YardCastIsHiddenInOtherLevels()
        {
            foreach (var level in new[] { EarthquakeEasyOne, OutletNormal, new LevelId(Episode.Fire, Difficulty.Hard, 3) })
            {
                yield return StartLevel(level);
                var yard = Array.Find(Level().settings, setting => setting.key == "yard_v2");
                Assert.That(yard, Is.Not.Null);
                Assert.That(yard.gameObject.activeInHierarchy, Is.False, level.Key);
                Assert.That(yard.GetComponentsInChildren<LevelProp>(), Is.Empty, level.Key);
            }
        }

        // Fire Hard 5 plays in the mall food court (mall_a) and cuts to the stairs (bg_mall_b) in the Safe
        // Act-out (design H5). Placements are in ArtSource/README-rollout.md (Fire Batch 9).
        static readonly LevelId MallHard = new LevelId(Episode.Fire, Difficulty.Hard, 5);
        static readonly LevelId EarthquakeMallA = new LevelId(Episode.Earthquake, Difficulty.Hard, 3);
        static readonly LevelId EarthquakeMallB = new LevelId(Episode.Earthquake, Difficulty.Hard, 4);
        const float MallStartX = 229f, MallMomX = 253f;
        // The elevator call button is at about art x 376 and the doors start at about x 390.
        const float MallElevatorButtonX = 376f;
        // The toy-shop window starts at about art x 278; the toy on its shelf starts at x 317.
        const float MallShopWindowLeft = 278f;
        // The mall frontage in bg_mall_b ends at x 373; the Meeting Place is out in the parking.
        const float MallFrontageRight = 373f, MeetingPlaceX = 430f, MeetingPlaceMomX = 404f;
        // The upper landing in bg_mall_b is 52 art pixels above the ground-floor line.
        const float MallLandingY = 52f;

        static readonly string[] MallFireProps = { "mall_exit_sign", "mall_toy_shop_toy", "mall_fire_stairs" };

        [UnityTest]
        public IEnumerator FireHard5_RingsTheFireBellInTheFoodCourt_WithLightSmokeMomTheExitSignAndTheToy()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Playable.IsPlayable(MallHard), Is.True, "Fire Hard 5 must be playable");
            yield return StartLevel(MallHard);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo(ScenarioSettings.ActionArtKey(ScenarioSettings.MallA)));
            Assert.That(c.Attempt.Scenario.Shakes, Is.False, "a Fire Level never shakes");
            Assert.That(c.Attempt.Scenario.StartsFireEffect, Is.True);
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            var fire = c.ActiveSetting.ActiveFire;
            Assert.That(fire, Is.Not.Null, "Fire Hard 5 has its own Fire effect");
            Assert.That(fire.start, Is.EqualTo(FireStart.Bell), "the mall uses the Fire Bell (F5)");
            Assert.That(fire.bell, Is.Not.Null);
            Assert.That(fire.bell.frames, Has.Length.EqualTo(2));
            Assert.That(fire.bell.frames[0].name, Is.EqualTo("fire_bell_0"));
            Assert.That(SmokeShown(c), Is.True, "Fire Hard 5 names light Smoke");
            Assert.That(FlamesShown(c), Is.False, "Fire Hard 5 shows no Flames");
            Assert.That(fire.layers.smoke.color.a, Is.EqualTo(0.5f).Within(0.001f), "the mall Smoke is light");
            Assert.That(fire.layers.band.color.a, Is.EqualTo(0.175f).Within(0.001f), "half the band opacity");

            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, "Mom is in the food court");
            Assert.That(mom.X, Is.EqualTo(MallMomX));
            Assert.That(ShownActor(mom), Is.True);
            Assert.That(c.Student.X, Is.EqualTo(MallStartX));
            Assert.That(c.Student.Y, Is.Zero);
            Assert.That(Shown(Prop(c, "mall_exit_sign")), Is.True, "the EXIT sign is above the doorway");
            Assert.That(Shown(Prop(c, "mall_toy_shop_toy")), Is.True, "the toy is on the toy-shop shelf");
            Assert.That(Shown(Prop(c, "mall_fire_stairs")), Is.False, "the stairs show only in the Safe Act-out");
            var plainWall = c.ActiveSetting.transform.Find("Shaking/Fire Hard 5 Cast/Wall Without Food Court Sign");
            Assert.That(plainWall != null && plainWall.gameObject.activeInHierarchy, Is.True,
                "the food-court sign is covered, as on the approved sheet");

            yield return WaitFor(() => AudioManager.FireBellRinging, "the Fire Bell to ring");
            Assert.That(fire.IsRinging, Is.True);
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(c.actionBar.IsVisible, Is.False, "the Action Bar waits for the bell");
            yield return ReadyToChoose(c);
            Assert.That(AudioManager.FireBellRinging, Is.True, "the bell keeps ringing while the Learner chooses");
            Assert.That(c.ActiveSetting.shaker.IsShaking, Is.False);
            var choices = c.Attempt.Scenario.choices;
            Assert.That(choices, Has.Length.EqualTo(4));
            Assert.That(choices[0].safe, Is.False, "the Safe Choice is not first");
            Assert.That(ButtonFor(c, "exit_stairs").label.text.Replace('\n', ' '),
                Is.EqualTo("Follow the EXIT sign to the stairs with Mom"));
            Assert.That(ButtonFor(c, "exit_stairs").icon.sprite.name, Is.EqualTo("icon_fire_exit_stairs"));
            Assert.That(ButtonFor(c, "fire_elevator").icon.sprite.name, Is.EqualTo("icon_elevator"));
            Assert.That(ButtonFor(c, "fire_run_push").icon.sprite.name, Is.EqualTo("icon_run_push"));
            Assert.That(ButtonFor(c, "back_toy").icon.sprite.name, Is.EqualTo("icon_fire_toy"));
        }

        [UnityTest]
        public IEnumerator FireHard5_Boy_UnsafeStopsReset_ThenFollowsTheExitSignDownTheStairsWithMom() => PlayMallHard(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireHard5_Girl_UnsafeStopsReset_ThenFollowsTheExitSignDownTheStairsWithMom() => PlayMallHard(StudentKind.Girl);

        sealed class StairsWatch
        {
            public bool SawLanding, SawMidStairs, Ran, BellStoppedInside;
            public float WidestGap;
        }

        // Samples the Safe Act-out after the cut to the stairs, until the Feedback shows.
        static IEnumerator WatchStairs(LevelController c, LevelProp view, GrownUpActor mom, StairsWatch watch)
        {
            var lastX = c.Student.X;
            float windowDistance = 0f, windowSeconds = 0f;
            while (c != null && !c.feedbackPanel.IsVisible)
            {
                // A run moves at RunSpeed; a walk with Mom never goes faster than a quick walk. The speed is averaged
                // over 0.3 seconds so frame timing does not count as a run. A jump of more than 20 art pixels in
                // one frame is the cut to the stairs, so it starts a new window.
                var step = Mathf.Abs(c.Student.X - lastX);
                lastX = c.Student.X;
                if (step > 20f) windowDistance = windowSeconds = 0f;
                else
                {
                    windowDistance += step;
                    windowSeconds += Time.deltaTime;
                }
                if (windowSeconds >= 0.3f)
                {
                    if (windowDistance / windowSeconds > PoseActor.FastWalkSpeed + 5f) watch.Ran = true;
                    windowDistance = windowSeconds = 0f;
                }
                if (Shown(view))
                {
                    var y = c.Student.Y;
                    if (y >= MallLandingY - 1f) watch.SawLanding = true;
                    if (y > 1f && y < MallLandingY - 1f) watch.SawMidStairs = true;
                    if (c.Student.X < MallFrontageRight && !AudioManager.FireBellRinging) watch.BellStoppedInside = true;
                    if (c.Student.IsWalking) watch.WidestGap = Mathf.Max(watch.WidestGap, Mathf.Abs(mom.X - c.Student.X));
                }
                yield return null;
            }
        }

        IEnumerator PlayMallHard(StudentKind kind)
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(kind);
            yield return StartLevel(MallHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var student = c.Student;
            var mom = Mom(c);
            var layers = c.ActiveSetting.ActiveFire.layers;
            var view = Prop(c, "mall_fire_stairs");
            var sign = Prop(c, "mall_exit_sign");
            var toy = Prop(c, "mall_toy_shop_toy");
            Assert.That(mom, Is.Not.Null);
            Assert.That(view, Is.Not.Null, "the Safe Act-out cuts to the stairs");
            Assert.That(student.X, Is.EqualTo(MallStartX));

            foreach (var (action, stopX) in new[]
            {
                ("fire_elevator", 340f),
                ("fire_run_push", 120f),
                ("back_toy", 272f),
            })
            {
                var furthest = new FurthestX();
                var track = c.StartCoroutine(TrackFurthestX(student, furthest));
                Tap(c, action);
                yield return FeedbackShown(c);
                c.StopCoroutine(track);
                Assert.That(student.X, Is.EqualTo(stopX).Within(0.01f), action);
                Assert.That(student.Pose, Is.EqualTo(StudentPose.Wait), action + " stops and waits");
                Assert.That(StudentTop(c), Is.LessThan(SmokeBottom(layers)), action + " stays below the Smoke");
                Assert.That(furthest.Value, Is.LessThan(MallElevatorButtonX), action + " never reaches the elevator");
                if (action == "back_toy")
                    Assert.That(furthest.Value, Is.LessThan(MallShopWindowLeft), "the Student stops before the toy shop");
                Assert.That(mom.AtStart && toy.AtStart && sign.AtStart, Is.True, action);
                Assert.That(Shown(view), Is.False, action);
                Assert.That(FlamesShown(c), Is.False, action);
                Assert.That(AudioManager.FireBellRinging, Is.True, action + ": the bell rings on");
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(student.X, Is.EqualTo(MallStartX), action);
                Assert.That(student.Y, Is.Zero, action);
                Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle), action);
                Assert.That(mom.AtStart && mom.X == MallMomX, Is.True, action + ": Mom is back at the start");
                Assert.That(Shown(toy) && Shown(sign), Is.True, action);
            }

            var safe = c.ActiveSetting.ActOutFor("exit_stairs");
            Assert.That(Array.Exists(safe.steps, step => step.kind == ActOutStepKind.Run), Is.False,
                "the Safe Act-out has no run step");
            var watch = new StairsWatch();
            var stairs = c.StartCoroutine(WatchStairs(c, view, mom, watch));
            Tap(c, "exit_stairs");
            yield return WaitFor(() => student.bubble.Line == UIStrings.ActOutExitSign, "the Student to see the EXIT sign");
            yield return WaitFor(() => !mom.AtStart, "Mom to walk with the Student");
            Assert.That(student.X, Is.LessThan(MallStartX), "the Student walks toward the EXIT sign");
            Assert.That(Shown(view), Is.False);
            yield return WaitFor(() => Shown(view), "the cut to the stairs", 15f);
            Assert.That(AudioManager.FireBellRinging, Is.True, "the bell still rings on the stairs");
            yield return FeedbackShown(c);
            c.StopCoroutine(stairs);
            Assert.That(watch.Ran, Is.False, "the Student walks quickly and never runs");
            Assert.That(watch.SawLanding && watch.SawMidStairs, Is.True, "the Student goes down the stairs");
            Assert.That(watch.WidestGap, Is.LessThan(60f), "the Student stays with Mom");
            Assert.That(watch.BellStoppedInside, Is.False, "the bell stops only once they are out");
            Assert.That(AudioManager.FireBellRinging, Is.False, "the bell stops at the Meeting Place");
            Assert.That(c.ActiveSetting.ActiveFire.IsRinging, Is.False);
            Assert.That(Shown(view), Is.True, "the Level ends outside the mall");
            Assert.That(student.X, Is.EqualTo(MeetingPlaceX));
            Assert.That(student.Y, Is.Zero);
            Assert.That(mom.X, Is.EqualTo(MeetingPlaceMomX));
            Assert.That(ShownActor(mom) && ShownActor(student), Is.True, "the Student is with Mom at the Meeting Place");
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"));
            Assert.That(FlamesShown(c), Is.False);
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.SafeHeading));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(GameServices.Progress.IsCompleted(MallHard), Is.True);
        }

        [UnityTest]
        public IEnumerator FireHard5_MallCastStaysOutOfEarthquakeHard3And4()
        {
            foreach (var level in new[] { EarthquakeMallA, EarthquakeMallB })
            {
                yield return StartLevel(level);
                var c = Level();
                yield return ReadyToChoose(c);
                Assert.That(SmokeShown(c) || FlamesShown(c), Is.False, level.Key);
                Assert.That(AudioManager.FireBellRinging, Is.False, level.Key);
                Assert.That(c.ActiveSetting.ActiveFire, Is.Null, level.Key);
                foreach (var prop in UnityEngine.Object.FindObjectsByType<LevelProp>(FindObjectsSortMode.None))
                    Assert.That(MallFireProps, Has.No.Member(prop.key), level.Key + " shows " + prop.key);
                foreach (var grownUp in UnityEngine.Object.FindObjectsByType<GrownUpActor>(FindObjectsSortMode.None))
                    Assert.That(ShownActor(grownUp), Is.False, level.Key + " shows " + grownUp.kind);
                var mallA = Array.Find(c.settings, setting => setting.key == ScenarioSettings.ActionArtKey(ScenarioSettings.MallA));
                Assert.That(mallA, Is.Not.Null);
                Assert.That(Array.Exists(mallA.GetComponentsInChildren<FireEffect>(true),
                    effect => effect.bell != null && effect.bell.enabled), Is.False, level.Key + ": the Fire Bell box rests");
            }
        }

        // Fire Hard 6 plays on the barangay street: the neighbor's house burns across the road (design H6).
        // Fire Hard 7 plays on the Student's own street after the fire, with the fire truck parked (design H7).
        // Placements are in ArtSource/README-rollout.md (Fire Batch 10).
        static readonly LevelId StreetHard = new LevelId(Episode.Fire, Difficulty.Hard, 6);
        static readonly LevelId StreetAfterHard = new LevelId(Episode.Fire, Difficulty.Hard, 7);
        // Rows: the Student starts on row 233 and Dad stands on row 234, below the floor line at row 230.
        const float StreetStartX = 168f, StreetStartY = -3f, StreetCallX = 150f, DadX = 126f, DadY = -4f;
        // The burning house and its roof plume start at art x 279. Every stop stays left of it, on the near pavement.
        const float BurningHouseLeft = 279f;
        const float StreetAfterStartX = 191f, StreetMomX = 166f;
        const float FirefighterX = 265f, FirefighterY = 1f, FirefighterEnterX = 305f;
        const float MeetingPlaceStudentX = 347f, StreetMeetingMomX = 372f, FirefighterKneelX = 320f;
        // The hiding box is 43 art pixels wide at x 14; the Student's frame is 32 wide.
        const float HidingBoxRight = 57f, StudentHalfWidth = 16f;
        // The home's wall ends at about art x 105; its fence runs to x 145.
        const float HomeWallRight = 105f;

        static readonly string[] StreetProps = { "street_roof_smoke", "street_cat", "street_hiding_box" };

        static GrownUpActor Dad(LevelController c) =>
            Array.Find(c.ActiveSetting.ActiveGrownUps, who => who != null && who.kind == GrownUpKind.Dad);

        // The bottom of the roof plume, in world units.
        static float PlumeBottom(LevelProp plume)
        {
            var corners = new Vector3[4];
            ((RectTransform)plume.transform).GetWorldCorners(corners);
            return corners[0].y;
        }

        [UnityTest]
        public IEnumerator FireHard6_SeesTheNeighborsWindowFlamesAndRoofPlume_WithDadInPlace()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Playable.IsPlayable(StreetHard), Is.True,
                "Fire Hard 6 must be playable: " + string.Join("; ", library.Problems));
            yield return StartLevel(StreetHard);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo(ScenarioSettings.ActionArtKey(ScenarioSettings.Street)));
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the street never shakes");
            Assert.That(c.Attempt.Scenario.Shakes, Is.False);
            Assert.That(c.Attempt.Scenario.StartsFireEffect, Is.True);
            var fire = c.ActiveSetting.ActiveFire;
            Assert.That(fire, Is.Not.Null, "Fire Hard 6 has its own Fire effect");
            Assert.That(fire.start, Is.EqualTo(FireStart.SeenFlames), "the Student sees the Flames first (decision 1)");
            Assert.That(fire.bell, Is.Null, "no Fire Bell on the street");
            Assert.That(fire.Shouts, Is.False);
            Assert.That(SmokeShown(c), Is.False, "only the distant roof plume, no Smoke band (decision 2)");
            Assert.That(FlamesShown(c), Is.True, "the neighbor's window shows Flames");
            Assert.That(fire.layers.flames.sprite.name, Does.StartWith("flames_pan_"));
            var plume = Prop(c, "street_roof_smoke");
            Assert.That(Shown(plume), Is.True, "the roof plume rises over the neighbor's house");
            Assert.That(plume.GetComponent<SpriteAnimator>().frames, Has.Length.EqualTo(24));
            Assert.That(plume.GetComponent<SpriteAnimator>().frames[0].name, Is.EqualTo("street_roof_smoke_0"));
            Assert.That(Prop(c, "street_cat"), Is.Null, "the cat is in Hard 7 only");

            var dad = Dad(c);
            Assert.That(dad, Is.Not.Null, "Dad is on the street");
            Assert.That(ShownActor(dad), Is.True);
            Assert.That(dad.X, Is.EqualTo(DadX));
            Assert.That(dad.Y, Is.EqualTo(DadY));
            Assert.That(dad.FacingLeft, Is.True, "Dad faces his gate and has not seen the fire");
            Assert.That(dad.frames.phone, Has.Length.EqualTo(2));
            Assert.That(dad.frames.phone[0].name, Is.EqualTo("dad_phone_0"));
            Assert.That(Firefighter(c), Is.Null, "no Firefighter in Hard 6");
            Assert.That(c.Student.X, Is.EqualTo(StreetStartX));
            Assert.That(c.Student.Y, Is.EqualTo(StreetStartY));

            yield return WaitFor(() => c.Student.bubble.Line == UIStrings.ReactionWhoa, "the Student to say \"Whoa!\"");
            Assert.That(c.Student.Pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(c.actionBar.IsVisible, Is.False, "the Action Bar waits for the Student to see the fire");
            Assert.That(AudioManager.FireBellRinging, Is.False, "no Fire Bell on the street");
            yield return ReadyToChoose(c);
            var choices = c.Attempt.Scenario.choices;
            Assert.That(choices, Has.Length.EqualTo(4));
            Assert.That(choices[0].safe, Is.False, "the Safe Choice is not first");
            Assert.That(ButtonFor(c, "call_911").icon.sprite.name, Is.EqualTo("icon_fire_call_911"));
            Assert.That(ButtonFor(c, "go_watch").icon.sprite.name, Is.EqualTo("icon_fire_watch"));
            Assert.That(ButtonFor(c, "film_it").icon.sprite.name, Is.EqualTo("icon_fire_film"));
            Assert.That(ButtonFor(c, "run_inside").icon.sprite.name, Is.EqualTo("icon_fire_run_inside"));
        }

        [UnityTest]
        public IEnumerator FireHard6_PauseStopsTheWindowFlamesAndRoofPlume_AndResumeRestartsThem()
        {
            yield return StartLevel(StreetHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var plume = Prop(c, "street_roof_smoke").image;
            var flames = c.ActiveSetting.ActiveFire.layers.flames;
            c.pauseButton.onClick.Invoke();
            var plumeFrame = plume.sprite;
            var flameFrame = flames.sprite;
            yield return Wait(0.35f);
            Assert.That(plume.sprite, Is.SameAs(plumeFrame), "Pause stops the plume");
            Assert.That(flames.sprite, Is.SameAs(flameFrame), "Pause stops the Flames");
            c.resumeButton.onClick.Invoke();
            yield return WaitFor(() => plume.sprite != plumeFrame, "the plume to loop again");
            yield return WaitFor(() => flames.sprite != flameFrame, "the Flames to resume");
        }

        [UnityTest]
        public IEnumerator FireHard6_Boy_UnsafeStopsStayClear_ThenTellsDadToCall911() => PlayStreetHard(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireHard6_Girl_UnsafeStopsStayClear_ThenTellsDadToCall911() => PlayStreetHard(StudentKind.Girl);

        IEnumerator PlayStreetHard(StudentKind kind)
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(kind);
            yield return StartLevel(StreetHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var student = c.Student;
            var dad = Dad(c);
            var plume = Prop(c, "street_roof_smoke");
            Assert.That(dad, Is.Not.Null);

            foreach (var (action, stopX, stopPose) in new[]
            {
                ("go_watch", 236f, StudentPose.Wait),
                ("film_it", 204f, StudentPose.Phone),
                ("run_inside", 258f, StudentPose.Wait),
            })
            {
                var furthest = new FurthestX();
                var track = c.StartCoroutine(TrackFurthestX(student, furthest));
                Tap(c, action);
                yield return FeedbackShown(c);
                c.StopCoroutine(track);
                Assert.That(student.X, Is.EqualTo(stopX).Within(0.01f), action);
                Assert.That(student.Y, Is.EqualTo(StreetStartY), action + " stays on the near pavement");
                Assert.That(student.Pose, Is.EqualTo(stopPose), action);
                Assert.That(furthest.Value, Is.LessThan(BurningHouseLeft), action + " stays clear of the burning house");
                Assert.That(StudentTop(c), Is.LessThan(PlumeBottom(plume)), action + " stays below the plume");
                Assert.That(dad.AtStart && plume.AtStart, Is.True, action + ": Dad and the plume stay put");
                Assert.That(FlamesShown(c), Is.True, action);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(student.X, Is.EqualTo(StreetStartX), action);
                Assert.That(student.Y, Is.EqualTo(StreetStartY), action);
                Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle), action);
                Assert.That(dad.AtStart && dad.X == DadX && dad.FacingLeft, Is.True, action + ": Dad is back at the start");
                Assert.That(Shown(plume), Is.True, action);
            }

            var safe = c.ActiveSetting.ActOutFor("call_911");
            Assert.That(Array.Exists(safe.steps, step => step.kind == ActOutStepKind.Run), Is.False,
                "the Safe Act-out has no run step");
            var furthestSafe = new FurthestX();
            var trackSafe = c.StartCoroutine(TrackFurthestX(student, furthestSafe));
            Tap(c, "call_911");
            yield return WaitFor(() => student.bubble.Line == UIStrings.ActOutCall911, "the Student to ask Dad to call 911");
            Assert.That(student.X, Is.EqualTo(StreetCallX), "the Student steps back first");
            Assert.That(student.FacingLeft, Is.True, "the Student faces Dad");
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Call));
            yield return WaitFor(() => dad.Pose == GrownUpPose.Phone, "Dad to call 911");
            Assert.That(dad.FacingLeft, Is.False, "Dad turns to the Student");
            Assert.That(dad.CurrentSprite.name, Does.StartWith("dad_phone_"));
            yield return WaitFor(() => dad.bubble.Line == UIStrings.ActOutDadCallsFire, "Dad to say the emergency and where");
            yield return WaitFor(() => dad.bubble.Line == UIStrings.ActOutDadStayHere, "Dad to keep the Student back");
            yield return FeedbackShown(c);
            c.StopCoroutine(trackSafe);
            Assert.That(furthestSafe.Value, Is.LessThanOrEqualTo(StreetStartX), "the Student never steps toward the fire");
            Assert.That(student.X, Is.EqualTo(StreetCallX));
            Assert.That(dad.X, Is.EqualTo(DadX), "Dad calls from where he stands");
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"));
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.SafeHeading));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(GameServices.Progress.IsCompleted(StreetHard), Is.True);
        }

        [UnityTest]
        public IEnumerator FireHard7_FirefighterWalksOverBeforeTheChoices_AndTheFireIsOut()
        {
            var library = GameServices.LoadScenarios();
            Assert.That(library.Playable.IsPlayable(StreetAfterHard), Is.True,
                "Fire Hard 7 must be playable: " + string.Join("; ", library.Problems));
            yield return StartLevel(StreetAfterHard);
            var c = Level();
            Assert.That(c.ActiveSetting.key, Is.EqualTo(ScenarioSettings.ActionArtKey(ScenarioSettings.StreetAfter)));
            Assert.That(c.ActiveSetting.shaker, Is.Null, "the street never shakes");
            Assert.That(c.Attempt.Scenario.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(c.Attempt.Scenario.StartsFireEffect, Is.False);
            Assert.That(c.ActiveSetting.ActiveFire, Is.Null, "no bell and no shout: the fire is out");
            Assert.That(SmokeShown(c) || FlamesShown(c), Is.False, "no Smoke or Flames after the fire");

            var firefighter = Firefighter(c);
            Assert.That(firefighter, Is.Not.Null, "the Firefighter walks over");
            Assert.That(ShownActor(firefighter), Is.True);
            Assert.That(firefighter.CurrentSprite.name, Does.StartWith("firefighter_"));
            var mom = Mom(c);
            Assert.That(mom, Is.Not.Null, "Mom is with the Student (design H7)");
            Assert.That(mom.X, Is.EqualTo(StreetMomX));
            Assert.That(Dad(c), Is.Null, "Dad is in Hard 6 only");
            Assert.That(c.Student.X, Is.EqualTo(StreetAfterStartX));
            Assert.That(c.Student.Y, Is.Zero);
            Assert.That(Shown(Prop(c, "street_cat")), Is.True, "the cat sits by the home");
            Assert.That(Shown(Prop(c, "street_hiding_box")), Is.True, "the hiding box is by the home's wall");
            Assert.That(Prop(c, "street_roof_smoke"), Is.Null, "the fire is out");

            yield return WaitFor(() => firefighter.IsWalking, "the Firefighter to walk over");
            // In a faster run (-playSpeed) the short walk can end within one long frame, so he may already be at his spot.
            // The first frames after a cold scene load can run past 0.25 s each at speed 1 too: the 40 px walk then ends in
            // two frames, while IsWalking is still true. Facing left and ending at his spot still show that he walked over.
            Assert.That(firefighter.X, Is.GreaterThanOrEqualTo(FirefighterX), "the Firefighter walks over toward the family");
            Assert.That(firefighter.X, Is.LessThanOrEqualTo(FirefighterEnterX));
            Assert.That(firefighter.FacingLeft, Is.True, "the Firefighter walks toward the family");
            Assert.That(c.actionBar.IsVisible, Is.False, "the Action Bar waits for the Firefighter");
            yield return ReadyToChoose(c);
            Assert.That(firefighter.X, Is.EqualTo(FirefighterX));
            Assert.That(firefighter.Y, Is.EqualTo(FirefighterY));
            Assert.That(firefighter.AtStart, Is.True);
            Assert.That(firefighter.FacingLeft, Is.True, "the Firefighter faces the family");
            Assert.That(AudioManager.FireBellRinging, Is.False);
            var choices = c.Attempt.Scenario.choices;
            Assert.That(choices, Has.Length.EqualTo(4));
            Assert.That(choices[0].safe, Is.False, "the Safe Choice is not first");
            Assert.That(ButtonFor(c, "go_firefighter").icon.sprite.name, Is.EqualTo("icon_fire_go_firefighter"));
            Assert.That(ButtonFor(c, "hide_firefighter").icon.sprite.name, Is.EqualTo("icon_fire_hide_firefighter"));
            Assert.That(ButtonFor(c, "back_cat").icon.sprite.name, Is.EqualTo("icon_fire_cat"));
            Assert.That(ButtonFor(c, "run_home").icon.sprite.name, Is.EqualTo("icon_fire_run_home"));
        }

        [UnityTest]
        public IEnumerator FireHard7_Boy_UnsafeStopsReset_ThenGoesToTheFirefighter() => PlayStreetAfterHard(StudentKind.Boy);

        [UnityTest]
        public IEnumerator FireHard7_Girl_UnsafeStopsReset_ThenGoesToTheFirefighter() => PlayStreetAfterHard(StudentKind.Girl);

        sealed class SafeWalkWatch
        {
            public bool Ran, SawWave;
        }

        // A walk never goes faster than a quick walk. The speed is averaged over 0.3 seconds; a jump of more
        // than 20 art pixels in one frame is a cut, so it starts a new window.
        static IEnumerator WatchWalk(LevelController c, GrownUpActor firefighter, SafeWalkWatch watch)
        {
            var lastX = c.Student.X;
            float windowDistance = 0f, windowSeconds = 0f;
            while (c != null && !c.feedbackPanel.IsVisible)
            {
                var step = Mathf.Abs(c.Student.X - lastX);
                lastX = c.Student.X;
                if (step > 20f) windowDistance = windowSeconds = 0f;
                else
                {
                    windowDistance += step;
                    windowSeconds += Time.deltaTime;
                }
                if (windowSeconds >= 0.3f)
                {
                    if (windowDistance / windowSeconds > PoseActor.FastWalkSpeed + 5f) watch.Ran = true;
                    windowDistance = windowSeconds = 0f;
                }
                if (firefighter.Pose == GrownUpPose.Wave) watch.SawWave = true;
                yield return null;
            }
        }

        IEnumerator PlayStreetAfterHard(StudentKind kind)
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetStudent(kind);
            // Hard 1 to 6 are Completed Levels, so completing Hard 7 completes Fire and opens Typhoon.
            for (var n = 1; n <= 6; n++)
                LevelCompletion.Record(GameServices.Progress, new LevelId(Episode.Fire, Difficulty.Hard, n), 3);
            yield return StartLevel(StreetAfterHard);
            var c = Level();
            yield return ReadyToChoose(c);
            var student = c.Student;
            var mom = Mom(c);
            var firefighter = Firefighter(c);
            var cat = Prop(c, "street_cat");
            var box = Prop(c, "street_hiding_box");
            Assert.That(mom, Is.Not.Null);
            Assert.That(firefighter, Is.Not.Null);

            foreach (var (action, stopX, stopY) in new[]
            {
                ("hide_firefighter", 78f, 0f),
                ("back_cat", 132f, 0f),
                ("run_home", 140f, -20f),
            })
            {
                var furthest = new FurthestX();
                var track = c.StartCoroutine(TrackFurthestX(student, furthest));
                Tap(c, action);
                yield return FeedbackShown(c);
                c.StopCoroutine(track);
                Assert.That(student.X, Is.EqualTo(stopX).Within(0.01f), action);
                Assert.That(student.Y, Is.EqualTo(stopY), action);
                Assert.That(student.Pose, Is.EqualTo(StudentPose.Wait), action);
                Assert.That(furthest.Value, Is.LessThanOrEqualTo(StreetAfterStartX), action + " never goes to the Firefighter");
                Assert.That(furthest.Minimum - StudentHalfWidth, Is.GreaterThan(HidingBoxRight),
                    action + " stops before getting behind the box");
                if (action != "hide_firefighter")
                    Assert.That(furthest.Minimum - StudentHalfWidth, Is.GreaterThan(HomeWallRight),
                        action + " stops well before the house");
                Assert.That(mom.AtStart && firefighter.AtStart && cat.AtStart && box.AtStart, Is.True, action);
                c.tryAgainButton.onClick.Invoke();
                yield return ActionBarShown(c);
                Assert.That(student.X, Is.EqualTo(StreetAfterStartX), action);
                Assert.That(student.Y, Is.Zero, action);
                Assert.That(student.Pose, Is.EqualTo(StudentPose.Idle), action);
                Assert.That(mom.AtStart && mom.X == StreetMomX, Is.True, action + ": Mom is back at the start");
                Assert.That(firefighter.AtStart && firefighter.X == FirefighterX && firefighter.FacingLeft, Is.True,
                    action + ": the Firefighter is back at the start");
                Assert.That(Shown(cat) && Shown(box), Is.True, action);
            }

            var safe = c.ActiveSetting.ActOutFor("go_firefighter");
            Assert.That(Array.Exists(safe.steps, step => step.kind == ActOutStepKind.Run), Is.False,
                "the Safe Act-out has no run step");
            var watch = new SafeWalkWatch();
            var walk = c.StartCoroutine(WatchWalk(c, firefighter, watch));
            Tap(c, "go_firefighter");
            yield return WaitFor(() => student.bubble.Line == UIStrings.ActOutWeAreHere, "the Student to greet the Firefighter");
            yield return WaitFor(() => firefighter.bubble.Line == UIStrings.ActOutFirefighterComeWithMe,
                "the Firefighter to say \"Hi! Come with me.\"");
            yield return WaitFor(() => firefighter.Pose == GrownUpPose.Kneel, "the Firefighter to kneel", 15f);
            yield return FeedbackShown(c);
            c.StopCoroutine(walk);
            Assert.That(watch.Ran, Is.False, "the family walks and never runs");
            Assert.That(watch.SawWave, Is.True, "the Firefighter waves the family over");
            Assert.That(student.X, Is.EqualTo(MeetingPlaceStudentX), "the Student is at the Meeting Place sign");
            Assert.That(student.Y, Is.Zero);
            Assert.That(mom.X, Is.EqualTo(StreetMeetingMomX), "Mom is with the Student");
            Assert.That(firefighter.X, Is.EqualTo(FirefighterKneelX));
            Assert.That(firefighter.Pose, Is.EqualTo(GrownUpPose.Kneel), "the Firefighter kneels to the Student's height");
            Assert.That(firefighter.FacingLeft, Is.False, "the Firefighter faces the Student");
            Assert.That(student.Pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"));
            Assert.That(c.feedbackHeading.text, Is.EqualTo(UIStrings.SafeHeading));
            c.finishButton.onClick.Invoke();
            Assert.That(c.completedPanel.IsVisible, Is.True);
            Assert.That(GameServices.Progress.IsCompleted(StreetAfterHard), Is.True);
            Assert.That(c.LastResult.Opened, Does.Contain("Typhoon/Easy"), "finishing Fire opens Typhoon");
            var nextEpisode = c.nextEpisodeButton;
            Assert.That(nextEpisode.gameObject.activeSelf, Is.True,
                "Fire Hard 7 offers Next Episode, because Typhoon has a Playable Level");
            Assert.That(c.nextButton.gameObject.activeSelf, Is.False, "Next Episode takes the Next slot");
            Assert.That(Array.Exists(nextEpisode.GetComponentsInChildren<UnityEngine.UI.Image>(),
                image => image.sprite != null && image.sprite.name == "episode_typhoon"), Is.True,
                "Next Episode shows the Typhoon emblem");

            var levelScene = SceneManager.GetActiveScene();
            nextEpisode.onClick.Invoke();
            yield return NewActiveScene(GameScenes.MainMenu, levelScene);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            yield return WaitFor(() => menu.episodePanel.IsVisible, "Episode selection");
            var typhoon = Array.Find(menu.episodeCards, card => card.episode == Episode.Typhoon);
            Assert.That(typhoon.gameObject.activeInHierarchy && !typhoon.lockBadge.activeSelf, Is.True, "Typhoon is open");
            typhoon.button.onClick.Invoke();
            yield return Wait(0.5f);
            Assert.That(menu.difficultyHeader.text, Is.EqualTo("Typhoon"));
            Assert.That(menu.world.Current, Is.EqualTo(MenuBackground.BarangayHall), "Typhoon Difficulty selection");
        }

        [UnityTest]
        public IEnumerator FireHard6And7_StreetCastStaysOutOfEveryEarthquakeLevel()
        {
            var library = GameServices.LoadScenarios();
            foreach (var (difficulty, count) in new[] { (Difficulty.Easy, 3), (Difficulty.Normal, 5), (Difficulty.Hard, 7) })
                for (var n = 1; n <= count; n++)
                {
                    var level = new LevelId(Episode.Earthquake, difficulty, n);
                    if (!library.Playable.IsPlayable(level)) continue;
                    yield return StartLevel(level);
                    var c = Level();
                    yield return ReadyToChoose(c);
                    foreach (var setting in c.settings)
                        if (setting.key == ScenarioSettings.ActionArtKey(ScenarioSettings.Street)
                            || setting.key == ScenarioSettings.ActionArtKey(ScenarioSettings.StreetAfter))
                            Assert.That(setting.gameObject.activeInHierarchy, Is.False, level.Key + " shows " + setting.key);
                    foreach (var prop in UnityEngine.Object.FindObjectsByType<LevelProp>(FindObjectsSortMode.None))
                        Assert.That(StreetProps, Has.No.Member(prop.key), level.Key + " shows " + prop.key);
                    foreach (var grownUp in UnityEngine.Object.FindObjectsByType<GrownUpActor>(FindObjectsSortMode.None))
                    {
                        if (!ShownActor(grownUp)) continue;
                        Assert.That(grownUp.kind, Is.Not.EqualTo(GrownUpKind.Firefighter), level.Key + " shows the Firefighter");
                        Assert.That(grownUp.CurrentSprite.name, Does.Not.StartWith("dad_phone_"), level.Key);
                    }
                }
        }

        // Ticket 13: the whole Fire Episode before the APK.

        static IEnumerator NewActiveScene(string name, Scene previous)
        {
            for (var i = 0; i < 600; i++)
            {
                var active = SceneManager.GetActiveScene();
                if (active.name == name && active.handle != previous.handle) yield break;
                yield return null;
            }
            Assert.Fail("timed out waiting for the " + name + " scene");
        }

        [UnityTest]
        public IEnumerator FireLevelSelection_ListsEveryLevel_OnItsOwnDifficultyBackground()
        {
            GameServices.Initialize(dir);
            GameServices.Progress.SetDisplayName("Ana");
            GameServices.Progress.SetStudent(StudentKind.Boy);
            GameServices.Progress.Open(Episode.Earthquake, Difficulty.Hard);
            foreach (var d in Curriculum.Difficulties) GameServices.Progress.Open(Episode.Fire, d);
            GameServices.SaveProgress();
            var previous = SceneManager.GetActiveScene();
            SceneManager.LoadScene(GameScenes.Boot);
            yield return NewActiveScene(GameScenes.MainMenu, previous);
            yield return Wait(0.5f);
            var c = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();

            c.playButton.onClick.Invoke();
            yield return Wait(0.5f);
            c.episodeCards[1].button.onClick.Invoke();
            yield return Wait(0.5f);
            Assert.That(c.difficultyPanel.IsVisible, Is.True, "Fire Difficulty selection");

            var backgrounds = new[]
            {
                (MenuBackground.FireHome, "bg_menu_fire_easy"),
                (MenuBackground.FireCorridor, "bg_menu_fire_normal"),
                (MenuBackground.FireStreet, "bg_menu_fire_hard"),
            };
            for (var i = 0; i < Curriculum.Difficulties.Count; i++)
            {
                var difficulty = Curriculum.Difficulties[i];
                var what = "Fire " + difficulty + " Level selection";
                c.difficultyCards[i].button.onClick.Invoke();
                yield return Wait(0.5f);
                Assert.That(c.levelPanel.IsVisible, Is.True, what);
                Assert.That(c.world.Current, Is.EqualTo(backgrounds[i].Item1), what);
                Assert.That(c.world.background.sprite.name, Is.EqualTo(backgrounds[i].Item2), what);

                var count = Curriculum.LevelCount(difficulty);
                var shown = Array.FindAll(c.levelSlots, slot => slot.gameObject.activeInHierarchy);
                Assert.That(shown, Has.Length.EqualTo(count), what + " shows one slot per Level");
                for (var n = 1; n <= count; n++)
                {
                    Assert.That(shown[n - 1].Number, Is.EqualTo(n), what + " slot " + n);
                    shown[n - 1].button.onClick.Invoke();
                    yield return null;
                    Assert.That(c.startButton.interactable, Is.True, "Fire " + difficulty + " " + n + " can be started");
                }

                c.levelBack.onClick.Invoke();
                yield return Wait(0.5f);
            }
        }

        // Starts every Level of one Fire Difficulty for the boy and then the girl, and waits for the
        // Action Bar. Any logged error fails the test.
        IEnumerator EveryLevelReachesTheActionBar(Difficulty difficulty)
        {
            GameServices.Initialize(dir);
            foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
            {
                GameServices.Progress.SetStudent(kind);
                for (var n = 1; n <= Curriculum.LevelCount(difficulty); n++)
                {
                    var id = new LevelId(Episode.Fire, difficulty, n);
                    yield return StartLevel(id);
                    var c = Level();
                    yield return ActionBarShown(c);
                    Assert.That(c.Attempt.Phase, Is.EqualTo(AttemptPhase.Choosing), id + " " + kind);
                    Assert.That(c.Student.CurrentSprite.name, Does.StartWith(kind == StudentKind.Girl ? "girl_" : "boy_"),
                        id + " shows the chosen Student");
                }
            }
        }

        [UnityTest]
        public IEnumerator FireEasy_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Easy);

        [UnityTest]
        public IEnumerator FireNormal_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Normal);

        [UnityTest]
        public IEnumerator FireHard_EveryLevel_ReachesTheActionBar_ForTheBoyAndTheGirl() =>
            EveryLevelReachesTheActionBar(Difficulty.Hard);
    }
}
