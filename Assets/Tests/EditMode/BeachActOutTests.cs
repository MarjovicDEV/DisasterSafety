using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Hard 2 adds the coast (coast), a seaside road in a Storm Surge, as a Setting of its own beside the
    /// Earthquake beach. These tests open the built Level scene and check that Earthquake Normal 5 on the beach keeps
    /// its Act-outs and start: the same keys in the same order, the same step kinds and the same step details (a hash
    /// of every field of every step, see ActOutFingerprint), with no Typhoon cast.
    /// </summary>
    public class BeachActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        Scene scene;
        LevelSetting beach;
        LevelSetting coast;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            var settings = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true)).ToList();
            beach = settings.FirstOrDefault(setting => setting.key == "beach_v2");
            coast = settings.FirstOrDefault(setting => setting.key == "coast_v2");
            Assert.That(beach, Is.Not.Null, "the Level scene has the beach_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void Beach_KeepsItsActOutKeys()
        {
            Assert.That(beach.actOuts.Select(a => a.key), Is.EqualTo(new[] { "watch", "high_ground", "wait" }));
        }

        // Expected values were read from the Level scene built at commit c7d9e7d, before Typhoon Hard 2.
        [TestCase("watch", "Walk Walk Walk Face Pose Wait", "dd4fed20d8816c48")]
        [TestCase("high_ground", "Face FastWalk FastWalk FastWalk FastWalk FastWalk Pose", "781aad98aafa25ab")]
        [TestCase("wait", "Walk Pose Wait", "0e358106be01779d")]
        public void BeachActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = beach.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(expectedKinds), key + " step kinds");
            Assert.That(ActOutFingerprint.Hash(act), Is.EqualTo(expectedHash), key + " step details");
        }

        // Earthquake Normal 5 keeps the beach's own start, with no Level starts, no Grown-ups and no Typhoon layers.
        [Test]
        public void Beach_KeepsItsStart_WithNoTyphoonCast()
        {
            Assert.That(beach.startX + " " + beach.startY + " " + beach.startPose, Is.EqualTo("260 0 Idle"));
            Assert.That(beach.levelStarts, Is.Empty);
            Assert.That(beach.grownUps, Is.Empty);
            Assert.That(beach.GetComponentsInChildren<TyphoonLayers>(true), Is.Empty);
            Assert.That(beach.GetComponentsInChildren<GrownUpActor>(true), Is.Empty);
        }

        // The coast is its own Setting: Typhoon Hard 2 plays there, never on the beach.
        [Test]
        public void Coast_IsItsOwnSetting_WithTyphoonHard2()
        {
            Assert.That(coast, Is.Not.Null, "the Level scene has the coast_v2 Setting");
            Assert.That(coast.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Typhoon/Hard/2" }));
            Assert.That(coast.actOuts.Select(a => a.key),
                Is.EqualTo(new[] { "evac_center", "watch_waves", "swim", "shells" }));
            Assert.That(coast.shaker, Is.Null, "the coast never shakes");
        }
    }
}
