using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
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
            Assert.That(keys.Skip(FireKeys.Length), Is.EqualTo(new[] { "bring_inside", "play_ball" }));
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
