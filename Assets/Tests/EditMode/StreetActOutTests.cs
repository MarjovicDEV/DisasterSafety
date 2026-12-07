using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Hard 1 adds the storm street (street_storm), the Fire barangay street redrawn for the storm, as a
    /// Setting of its own. These tests open the built Level scene and check that Fire Hard 6 on the street and Fire
    /// Hard 7 on street_after keep their Act-outs and starts: the same keys in the same order, the same step kinds
    /// and the same step details (a hash of every field of every step, see ActOutFingerprint).
    /// </summary>
    public class StreetActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        Scene scene;
        LevelSetting street;
        LevelSetting streetAfter;
        LevelSetting streetStorm;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            var settings = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true)).ToList();
            street = settings.FirstOrDefault(setting => setting.key == "street_v2");
            streetAfter = settings.FirstOrDefault(setting => setting.key == "street_after_v2");
            streetStorm = settings.FirstOrDefault(setting => setting.key == "street_storm_v2");
            Assert.That(street, Is.Not.Null, "the Level scene has the street_v2 Setting");
            Assert.That(streetAfter, Is.Not.Null, "the Level scene has the street_after_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void FireStreets_KeepTheirActOutKeys()
        {
            Assert.That(street.actOuts.Select(a => a.key), Is.EqualTo(new[] { "go_watch", "film_it", "run_inside", "call_911" }));
            Assert.That(streetAfter.actOuts.Select(a => a.key),
                Is.EqualTo(new[] { "hide_firefighter", "back_cat", "run_home", "go_firefighter" }));
        }

        // Expected values were read from the Level scene built at commit 01b560a, before Typhoon Hard 1.
        [TestCase("street_v2", "go_watch", "Walk", "5e27bc42a22e02c4")]
        [TestCase("street_v2", "film_it", "Walk Pose", "637b35e952900300")]
        [TestCase("street_v2", "run_inside", "Run", "2abcc0e68916b0e0")]
        [TestCase("street_v2", "call_911", "Walk Face Pose Say GrownUp GrownUp Say Calm Say Pose", "6a09c6523ad4b03f")]
        [TestCase("street_after_v2", "go_firefighter", "Say GrownUp Say GrownUp Walk GrownUp GrownUp Face Calm Pose", "1a556e62cbb23c9c")]
        [TestCase("street_after_v2", "hide_firefighter", "Walk", "9cee48508880af5b")]
        [TestCase("street_after_v2", "back_cat", "Walk", "929e2969bf1cb5bf")]
        [TestCase("street_after_v2", "run_home", "Run", "173f7cb887572876")]
        public void FireStreetActOut_IsUnchanged(string setting, string key, string expectedKinds, string expectedHash)
        {
            var act = (setting == "street_v2" ? street : streetAfter).ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(expectedKinds), key + " step kinds");
            Assert.That(ActOutFingerprint.Hash(act), Is.EqualTo(expectedHash), key + " step details");
        }

        // Fire Hard 6 and Hard 7 keep their starts, with no Typhoon effect.
        [TestCase("street_v2", "Fire/Hard/6", "168 -3 street_roof_smoke", "Dad")]
        [TestCase("street_after_v2", "Fire/Hard/7", "191 0 street_cat,street_hiding_box", "Mom,Firefighter")]
        public void FireStreetLevels_KeepTheirStart(string setting, string level, string expectedStart, string grownUps)
        {
            var start = (setting == "street_v2" ? street : streetAfter).levelStarts.Single(s => s.level == level);
            Assert.That(start.x + " " + start.y + " " + string.Join(",", start.props.Select(p => p.key)),
                Is.EqualTo(expectedStart));
            Assert.That(string.Join(",", (start.grownUps ?? new GrownUpActor[0]).Select(g => g.kind.ToString())),
                Is.EqualTo(grownUps));
            Assert.That(start.typhoon, Is.Null);
        }

        // The storm street is its own Setting: Typhoon Hard 1 plays there, never on the Fire street.
        [Test]
        public void StreetStorm_IsItsOwnSetting_WithTyphoonHard1()
        {
            Assert.That(streetStorm, Is.Not.Null, "the Level scene has the street_storm_v2 Setting");
            Assert.That(streetStorm.levelStarts.Select(s => s.level), Does.Contain("Typhoon/Hard/1"));
            Assert.That(streetStorm.actOuts.Select(a => a.key),
                Is.EqualTo(new[] { "evac_route", "back_for_toy", "creek_shortcut", "stay_home" }));
            Assert.That(street.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/6" }));
            Assert.That(streetAfter.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/7" }));
        }
    }
}
