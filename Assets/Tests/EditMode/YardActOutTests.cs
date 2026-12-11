using System;
using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Easy 2 adds its Act-outs and its cast to the yard. These tests open the built Level scene and check
    /// that Fire Hard 4's yard Act-outs and start stay as they were: the same keys in the same order, the same step
    /// kinds and the same step details (a hash of every field of every step, see ActOutFingerprint).
    /// </summary>
    public class YardActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        static readonly string[] FireKeys = { "run_help", "stop_drop_roll", "beat_hands", "wave_arms" };

        Scene scene;
        LevelSetting yard;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            yard = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "yard_v2");
            Assert.That(yard, Is.Not.Null, "the Level scene has the yard_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void Yard_KeepsTheFireActOutsFirst_ThenAddsTheTyphoonOnes()
        {
            var keys = yard.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(FireKeys.Length), Is.EqualTo(FireKeys));
            Assert.That(keys.Skip(FireKeys.Length), Is.EqualTo(new[]
            {
                "bring_inside", "play_ball",
                "stay_mom", "roof_sheet", "enter_shed", "sweep_glass",
                "leave_ball", "wade_ball", "splash_water",
                "leave_water", "tip_water",
            }));
        }

        // Expected values were read from the Level scene built at commit 0f79009, before Typhoon Easy 2.
        [TestCase("run_help", "Run", "2b2cf106137ddb82")]
        [TestCase("stop_drop_roll", "StopDropRoll Pose", "299833d6ce2664f6")]
        [TestCase("beat_hands", "Pose", "930c70e25ebd0902")]
        [TestCase("wave_arms", "Pose", "10b4497645ce768d")]
        public void FireYardActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = yard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details");
        }

        // Expected values were read from the Level scene built at commit ec6209e, before Typhoon Hard 7.
        [TestCase("bring_inside", "Walk Pose PropPickUp Carry Pose PropPlace Pose GrownUp GrownUp PropHide GrownUp PropPlace GrownUp Pose", "b8993f8f16c2d8fa")]
        [TestCase("play_ball", "Walk", "3346508a57f4491d")]
        public void TyphoonEasy2ActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = yard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details");
        }

        // Typhoon Easy 2 still starts at x 180 with the Dark Sky and light Wind, the rope, ball, chair and pail, and Dad
        // kneeling by the drum.
        [Test]
        public void TyphoonEasy2_KeepsItsStart()
        {
            var start = yard.levelStarts.Single(s => s.level == "Typhoon/Easy/2");
            Assert.That(start.x + " " + start.y + " " + start.pose, Is.EqualTo("180 0 Idle"));
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None True True"));
            Assert.That(start.props.Select(p => p.key),
                Is.EqualTo(new[] { "typhoon_yard_rope", "typhoon_yard_ball", "typhoon_yard_chair", "typhoon_yard_pail" }));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Dad 403 17 Kneel" }));
        }

        // Typhoon Hard 7 (design H7, Typhoon Batch 10): an "after" Level in still air with its own cast. No Rain, no Wind
        // and no Dark Sky: the Batch 10 sheet shows the yard's plain sky. The broken shed, the roof sheet, the glass and the
        // broom lie where Batch 10 puts them. Mom stands at (94,225) and Dad at (191,208).
        [Test]
        public void TyphoonHard7_HasItsOwnCast_InStillAir_WithTheShedSheetGlassBroom_MomAndDad()
        {
            var start = yard.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/7");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 7 starts in the yard");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Typhoon Hard 7 Cast"));
            foreach (var other in yard.levelStarts.Where(s => s.level != "Typhoon/Hard/7"))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "each Level has its own cast");
            Assert.That(start.x + " " + start.y + " " + start.pose, Is.EqualTo("154 0 Idle"), "the Student starts at (154,230)");
            Assert.That(start.typhoon, Is.Not.Null, "an \"after\" Typhoon Level starts still (StartStill)");
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"));
            Assert.That(start.typhoon.layers == null || !start.typhoon.layers.HasLayers, Is.True, "no layer to show");
            Assert.That(start.fire, Is.Null);
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[]
            {
                "typhoon_yard_shed", "typhoon_yard_broom", "typhoon_yard_roof_sheet", "typhoon_yard_glass",
            }));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 94 5 Idle", "Dad 191 22 Idle" }));
            Assert.That(start.reactionSize, Is.EqualTo(new UnityEngine.Vector2(268f, 104f)), "the 67 x 26 Reaction");
        }

        // The Safe Act-out: the Student walks to Mom at (123,230). Only then does Dad walk from (191,208) through (249,208)
        // to (309,208) and kneel by the shed. Dad walks and kneels in no other Act-out of Hard 7, and Mom never moves.
        [Test]
        public void TyphoonHard7_DadWalksAndKneels_OnlyInStayMom_AfterTheStudentReachesMom()
        {
            var safe = yard.ActOutFor("stay_mom");
            Assert.That(safe, Is.Not.Null, "stay_mom");
            var reachMom = Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Walk && s.grownUp == null);
            Assert.That(reachMom, Is.EqualTo(0));
            Assert.That(safe.steps[reachMom].x + " " + safe.steps[reachMom].y, Is.EqualTo("123 0"));
            var dadSteps = safe.steps.Where(IsDad).Select(s => s.grownUpAction + " " + s.x + " " + s.y +
                (s.grownUpAction == GrownUpAction.Pose ? " " + s.grownUpPose : "")).ToArray();
            Assert.That(dadSteps, Is.EqualTo(new[] { "Walk 249 22", "Walk 309 22", "Pose 0 0 Kneel" }));
            Assert.That(Array.FindIndex(safe.steps, IsDad), Is.GreaterThan(reachMom), "Dad goes after the Student is with Mom");
            Assert.That(safe.steps.Any(s => s.grownUp != null && s.grownUp.kind == GrownUpKind.Mom), Is.False, "Mom stays");
            Assert.That(safe.steps.Any(s => s.target != null), Is.False, "nothing is picked up or moved");
            foreach (var key in Hard7Unsafe)
                Assert.That(yard.ActOutFor(key).steps.Any(IsDad), Is.False, key + ": Dad stays");
        }

        // Batch 10's places: the broken shed at (321,125), the broom leaning at the house edge at (0,170), the roof sheet at
        // (281,213) and the glass at (303,231).
        [Test]
        public void TyphoonHard7_PropsLieWhereBatch10PutsThem()
        {
            var start = yard.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/7");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 7 starts in the yard");
            Assert.That(start.props.Select(p => p.key + " " + StreetActOutTests.PropTopLeft(p)), Is.EqualTo(new[]
            {
                "typhoon_yard_shed (321, 125)", "typhoon_yard_broom (0, 170)", "typhoon_yard_roof_sheet (281, 213)",
                "typhoon_yard_glass (303, 231)",
            }));
        }

        // Batch 10 measures the least clearance over the whole swept Student frame: the shed 87.0, the roof sheet 42.0 and
        // the glass 64.2 art pixels. Every Act-out of Hard 7 keeps at least 40 from each, for the boy and the girl.
        [TestCase("typhoon_yard_shed", "yard_shed_broken")]
        [TestCase("typhoon_yard_roof_sheet", "yard_roof_sheet")]
        [TestCase("typhoon_yard_glass", "yard_glass")]
        public void TyphoonHard7_EveryActOutKeepsTheStudent40PixelsFrom(string key, string art)
        {
            var start = yard.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/7");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 7 starts in the yard");
            var prop = start.props.SingleOrDefault(p => p.key == key);
            Assert.That(prop, Is.Not.Null, key);
            var at = StreetActOutTests.PropTopLeft(prop);
            var hazard = StreetActOutTests.Opaque("Level/v2/" + art, at.x, at.y);
            var least = float.MaxValue;
            foreach (var (from, to) in new[] { (154f, 123f), (154f, 222f), (154f, 225f), (154f, 62f) })
            {
                var gap = StreetActOutTests.SweptClearance(from, to, 230, hazard);
                Assert.That(gap, Is.GreaterThanOrEqualTo(40f), from + " to " + to);
                least = Mathf.Min(least, gap);
            }
            TestContext.WriteLine(key + " least clearance " + least.ToString("0.0"));
        }

        static readonly string[] Hard7Unsafe = { "roof_sheet", "enter_shed", "sweep_glass" };

        static bool IsDad(ActOutStep s) => s.kind == ActOutStepKind.GrownUp && s.grownUp != null && s.grownUp.kind == GrownUpKind.Dad;

        // ADR 0005: no Unsafe Act-out reaches the roof sheet, the shed, the glass or the broom. Each walks on the Student's
        // row and stops; nothing is picked up, moved or hidden, and no Grown-up acts.
        [TestCase("roof_sheet", 222f)]
        [TestCase("enter_shed", 225f)]
        [TestCase("sweep_glass", 62f)]
        public void TyphoonHard7_UnsafeActOuts_StopShort_AndTouchNoProp(string key, float stopX)
        {
            var act = yard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk"), key);
            Assert.That(act.stopAfter, Is.EqualTo(0), key);
            Assert.That(act.steps[0].x + " " + act.steps[0].y, Is.EqualTo(stopX + " 0"), key + " stops on row 230");
            Assert.That(act.steps[0].target, Is.Null, key + ": no prop is touched");
            Assert.That(act.steps[0].grownUp, Is.Null, key + ": no Grown-up acts");
        }

        // Ticket 15: in the roof sheet stop, the Student and Dad both read clearly. The Student waits there facing right,
        // Dad stands in his idle frames, and no pixel of one lies within 4 art pixels of the other.
        [TestCase("boy")]
        [TestCase("girl")]
        public void TyphoonHard7_TheRoofSheetStopIsClearOfDad(string kind)
        {
            var dad = yard.levelStarts.Single(s => s.level == "Typhoon/Hard/7").grownUps.Single(g => g.kind == GrownUpKind.Dad);
            var stop = yard.ActOutFor("roof_sheet").steps[0];
            int dadLeft = Mathf.RoundToInt(dad.startX) - 18, dadTop = 230 - Mathf.RoundToInt(dad.startY) - 62;
            int left = Mathf.RoundToInt(stop.x) - 16, top = 230 - Mathf.RoundToInt(stop.y) - 50;
            foreach (var pose in new[] { "wait_0", "wait_1" })
                foreach (var dadPose in new[] { "dad_idle_0", "dad_idle_1" })
                    Assert.That(StreetActOutTests.Distance(
                            StreetActOutTests.Opaque("Student/" + kind + "_" + pose, left, top),
                            StreetActOutTests.Opaque("GrownUp/" + dadPose, dadLeft, dadTop)),
                        Is.GreaterThanOrEqualTo(4f), pose + " and " + dadPose + ": the Student's stop and Dad");
        }

        // Fire Hard 4 still starts at x 181, surprised, with the siga and the sleeve flame and the Fire effect.
        [Test]
        public void FireHard4_KeepsItsStart()
        {
            var start = yard.levelStarts.Single(s => s.level == "Fire/Hard/4");
            Assert.That(start.x, Is.EqualTo(181f));
            Assert.That(start.pose, Is.EqualTo(StudentPose.Surprised));
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "yard_siga", "sleeve_flame" }));
            Assert.That(start.grownUps, Is.Empty);
            Assert.That(start.fire, Is.Not.Null);
            Assert.That(start.typhoon, Is.Null);
        }
    }
}
