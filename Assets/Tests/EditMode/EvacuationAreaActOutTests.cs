using System;
using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Hard 5 adds its Act-outs and its cast to the evacuation area (evacuation_area). These tests open the built
    /// Level scene and check that Earthquake Hard 7 keeps its Act-outs and start: the same keys in the same order, the
    /// same step kinds and the same step details (a hash of every field of every step, see ActOutFingerprint). They also
    /// check the Hard 5 start and that the Tanod gives the all-clear only in the Safe Act-out, after the Student sits.
    /// </summary>
    public class EvacuationAreaActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        static readonly string[] Hard5Unsafe = { "follow_neighbors", "run_play", "find_friend" };

        Scene scene;
        LevelSetting area;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            area = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "evacuation_area_v2");
            Assert.That(area, Is.Not.Null, "the Level scene has the evacuation_area_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void EvacuationArea_KeepsTheEarthquakeActOutsFirst_ThenAddsTheTyphoonOnes()
        {
            Assert.That(area.actOuts.Select(a => a.key), Is.EqualTo(new[]
            {
                "radio", "go_home", "rumor", "phone_all_day",
                "follow_neighbors", "wait_tanod", "run_play", "find_friend",
                // Flood Hard 4's own Act-outs come last (EvacuationAreaFloodActOutTests).
                "wipe_shirt", "wash_feet", "keep_playing", "let_dry",
            }));
        }

        // Expected values were read from the Level scene built at commit 35a86e9, before Typhoon Hard 5.
        [TestCase("radio", "Walk Pose PropHide PropShow Wait", "4831aaa3a7d33ad5")]
        [TestCase("go_home", "Walk", "6bad7905a0e017ac")]
        [TestCase("rumor", "Walk Face Pose Say", "7c38738b6bc9a433")]
        [TestCase("phone_all_day", "Pose", "e28e0e3d49024fdd")]
        public void EarthquakeActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = area.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash),
                key + " step kinds / step details");
        }

        // Earthquake Hard 7 keeps its own start (x 228 on the floor line), Mom sitting on the mat and the radio, with no
        // Typhoon layers.
        [Test]
        public void EarthquakeHard7_KeepsItsStart_Mom_AndTheRadio()
        {
            var start = Array.Find(area.levelStarts, s => s.level == "Earthquake/Hard/7");
            Assert.That(start, Is.Not.Null);
            var y = start.y != 0f ? start.y : area.startY;
            Assert.That(start.x + " " + y + " " + start.pose, Is.EqualTo("228 0 Idle"));
            Assert.That(start.typhoon, Is.Null, "no Typhoon layers in Earthquake Hard 7");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 118 -6 Sit" }));
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "radio", "radio_on" }));
        }

        // Typhoon Hard 5 (design H5, Typhoon Batch 10): its own cast and start, with the Dark Sky and no Rain or Wind, Mom
        // sitting on the mat at (132,236), the leaving family at (279,148) and the Tanod waiting out of sight at his start.
        [Test]
        public void TyphoonHard5_HasItsOwnCast_WithTheDarkSky_MomSitting_TheFamilyAndTheTanod()
        {
            var start = Array.Find(area.levelStarts, s => s.level == "Typhoon/Hard/5");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 5 starts in evacuation_area");
            var quake = Array.Find(area.levelStarts, s => s.level == "Earthquake/Hard/7");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast, Is.Not.SameAs(quake.cast), "each Level has its own cast");
            var y = start.y != 0f ? start.y : area.startY;
            Assert.That(start.x + " " + y, Is.EqualTo("185 -6"), "the Student starts on the mat at (185,236)");
            Assert.That(start.typhoon, Is.Not.Null);
            Assert.That(start.darkSky, Is.True);
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.None));
            Assert.That(start.wind, Is.False);
            Assert.That(start.typhoon.layers.darkSky, Is.Not.Null);
            Assert.That(start.typhoon.layers.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_evacuation_area"));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 132 -6 Sit" }));
            Assert.That(start.props.Select(p => p.key), Does.Contain("typhoon_leaving_family"));
            var tanod = start.cast.GetComponentsInChildren<GrownUpActor>(true).SingleOrDefault(g => g.kind == GrownUpKind.Tanod);
            Assert.That(tanod, Is.Not.Null, "the Tanod is in the Hard 5 cast");
            Assert.That(tanod.startX + " " + tanod.startY, Is.EqualTo("442 12"), "he walks in from (442,218)");
            Assert.That(tanod.bubble, Is.Not.Null, "he speaks in his own bubble");
            Assert.That(start.grownUps, Has.No.Member(tanod), "he is not on the court at the start");
        }

        // The all-clear is the Tanod's line, said once in the Safe Act-out after the Student sits by Mom. He never
        // appears in an Unsafe Act-out.
        [Test]
        public void TyphoonHard5_TheTanodSaysTheAllClear_OnlyInWaitTanod_AfterTheStudentSits()
        {
            var safe = area.ActOutFor("wait_tanod");
            Assert.That(safe, Is.Not.Null, "wait_tanod");
            var sit = Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Pose && s.pose == StudentPose.Sit);
            Assert.That(sit, Is.GreaterThanOrEqualTo(0), "the Student sits by Mom");
            var firstTanod = Array.FindIndex(safe.steps, s => s.grownUp != null && s.grownUp.kind == GrownUpKind.Tanod);
            Assert.That(firstTanod, Is.GreaterThan(sit), "the Tanod comes in only after the Student sits");
            var says = safe.steps.Where(s => s.kind == ActOutStepKind.Say).ToList();
            Assert.That(says.Select(s => (s.grownUp != null ? s.grownUp.kind.ToString() : "") + ": " + s.line),
                Is.EqualTo(new[] { "Tanod: It is safe to go home now." }));
            Assert.That(Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Say), Is.GreaterThan(sit));

            foreach (var key in Hard5Unsafe)
            {
                var act = area.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(act.stopAfter, Is.GreaterThanOrEqualTo(0), key + " stops");
                foreach (var step in act.steps)
                {
                    Assert.That(step.grownUp == null || step.grownUp.kind != GrownUpKind.Tanod, Is.True,
                        key + ": the Tanod stays out of an Unsafe Act-out");
                    Assert.That(step.kind, Is.Not.EqualTo(ActOutStepKind.Say), key + ": no line");
                }
            }
        }
    }
}
