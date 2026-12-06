using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Normal 3 adds its Act-outs and its cast to the bedroom. These tests open the built Level scene and
    /// check that Earthquake Normal 1's and Fire Hard 1 to 3's bedroom Act-outs and starts stay as they were: the
    /// same keys in the same order, the same step kinds and the same step details (a hash of every field of every
    /// step, see ActOutFingerprint).
    /// </summary>
    public class BedroomActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        // The Earthquake and Fire bedroom Act-outs, in the order the builder adds them.
        static readonly string[] EarthquakeAndFireKeys =
        {
            "picture", "low_shelf", "books_top", "crawl_low", "hide_bed", "run_standing", "feel_door", "open_door",
            "hide_closet", "wait_bed", "block_signal", "jump_window", "open_hot_door", "take_video", "get_toy",
        };

        Scene scene;
        LevelSetting bedroom;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            bedroom = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "bedroom_v2");
            Assert.That(bedroom, Is.Not.Null, "the Level scene has the bedroom_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void Bedroom_KeepsTheEarthquakeAndFireActOutsFirst_ThenAddsTheTyphoonOnes()
        {
            var keys = bedroom.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarthquakeAndFireKeys.Length), Is.EqualTo(EarthquakeAndFireKeys));
            Assert.That(keys.Skip(EarthquakeAndFireKeys.Length),
                Is.EqualTo(new[] { "living_room", "watch_window", "open_window" }));
        }

        // Expected values were read from the Level scene built at commit 3cba04a, before Typhoon Normal 3.
        [TestCase("picture", "Walk Face Pose PropPickUp Carry Pose PropPlace Wait", "38be7f4ecebe5c9e")]
        [TestCase("low_shelf", "Walk Pose PropPickUp Carry PropHide PropShow Pose Pose Calm", "59b90af830c6958e")]
        [TestCase("books_top", "Walk Pose PropPickUp Carry Pose PropPlace Wait", "ff71d87d10ad927d")]
        [TestCase("crawl_low", "Walk Pose Walk Walk", "6fbec6d8e37cd24a")]
        [TestCase("hide_bed", "Walk Pose", "c4fd2e24dd9a2355")]
        [TestCase("run_standing", "Walk Run", "fc32e9678aa36ac1")]
        [TestCase("feel_door", "Walk Pose Walk Walk Pose Say Walk Walk Pose PropShow Wait PropShow StageActor StageActor Pose", "83fb6879d8a6cec5")]
        [TestCase("open_door", "Walk Pose Walk Walk Pose", "76b5eb69c642be9e")]
        [TestCase("hide_closet", "Walk Walk", "d7d00b51c3c4efaf")]
        [TestCase("wait_bed", "Pose", "a4e1aa8134753cf1")]
        [TestCase("block_signal", "Walk Pose PropPickUp Carry Pose PropHide PropShow Walk Pose PropHide Walk PropShow Pose Say PropShow StageActor StageActor GrownUp PropHide StageActor StageActor GrownUp GrownUp Pose", "5d789b392f093029")]
        [TestCase("jump_window", "Walk", "7b90598178dce461")]
        [TestCase("open_hot_door", "Walk Pose", "a19fa122b7b7d3f3")]
        [TestCase("take_video", "Pose", "5059e6a233591f87")]
        [TestCase("get_toy", "Walk Walk", "f29aee4a874cc96f")]
        public void EarthquakeAndFireBedroomActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = bedroom.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(expectedKinds), key + " step kinds");
            Assert.That(ActOutFingerprint.Hash(act), Is.EqualTo(expectedHash), key + " step details");
        }

        // Earthquake Normal 1 and Fire Hard 1 to 3 keep their starts, with no Typhoon effect.
        [TestCase("Earthquake/Normal/1", 306f, 0f, "picture bed books box box_placed", "")]
        [TestCase("Fire/Hard/1", 160f, 20f, "bed", "")]
        [TestCase("Fire/Hard/2", 160f, 20f,
            "bed bedroom_door_closed bedroom_blanket bedroom_blanket_gap bedroom_cloth bedroom_window_open bedroom_fire_yard",
            "Mom")]
        [TestCase("Fire/Hard/3", 290f, 0f,
            "bed bedroom_door_closed bedroom_blanket bedroom_blanket_gap bedroom_cloth bedroom_window_open bedroom_fire_yard",
            "Mom Firefighter")]
        public void EarthquakeAndFireBedroomLevels_KeepTheirStart(string level, float x, float y, string props, string grownUps)
        {
            var start = bedroom.levelStarts.Single(s => s.level == level);
            Assert.That(start.x, Is.EqualTo(x));
            Assert.That(start.y, Is.EqualTo(y));
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(props.Split(' ')));
            Assert.That((start.grownUps ?? new GrownUpActor[0]).Select(g => g.kind.ToString()),
                Is.EqualTo(grownUps.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)));
            Assert.That(start.typhoon, Is.Null);
        }
    }
}
