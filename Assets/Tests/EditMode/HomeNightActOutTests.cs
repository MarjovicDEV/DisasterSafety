using System;
using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Hard 3 adds its Act-outs and its cast to the living room at night (home_night). These tests open the
    /// built Level scene and check that Fire Easy 2 keeps its Act-outs and start: the same keys in the same order, the
    /// same step kinds and the same step details (a hash of every field of every step, see ActOutFingerprint). They also
    /// check the ADR 0005 limit of Hard 3: no Act-out ever picks up, places or shows the unlit candle or the matches.
    /// </summary>
    public class HomeNightActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        Scene scene;
        LevelSetting night;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            night = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "home_night_v2");
            Assert.That(night, Is.Not.Null, "the Level scene has the home_night_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void HomeNight_KeepsTheFireActOutsFirst_ThenAddsTheTyphoonOnes()
        {
            Assert.That(night.actOuts.Select(a => a.key), Is.EqualTo(new[]
            {
                "tell_mom", "play_candle",
                "flashlight_on", "light_candle", "check_lights", "phone_games",
            }));
        }

        // Expected values were read from the Level scene built at commit c0fd79c, before Typhoon Hard 3.
        [TestCase("tell_mom", "Pose Say GrownUp GrownUp PropPickUp Wait GrownUp GrownUp GrownUp PropPlace GrownUp GrownUp Walk Pose GrownUp GrownUp Pose", "ed222e9291d0580b")]
        [TestCase("play_candle", "Walk", "f57c1222b9e2888b")]
        public void FireActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = night.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash),
                key + " step kinds / step details");
        }

        // Fire Easy 2 keeps its own start (x 147, 7 art pixels below the floor line), Mom and the lit candle.
        [Test]
        public void FireEasy2_KeepsItsStart_Mom_AndTheCandle()
        {
            var start = Array.Find(night.levelStarts, s => s.level == "Fire/Easy/2");
            Assert.That(start, Is.Not.Null);
            var y = start.y != 0f ? start.y : night.startY;
            Assert.That(start.x + " " + y + " " + start.pose, Is.EqualTo("147 -7 Idle"));
            Assert.That(start.typhoon, Is.Null, "no Typhoon layers in Fire Easy 2");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY),
                Is.EqualTo(new[] { "Mom 264 -3" }));
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "candle" }));
        }

        // Typhoon Hard 3 (design H3, Typhoon Batch 9): its own cast, start and Grown-up, beside Fire Easy 2.
        [Test]
        public void TyphoonHard3_HasItsOwnCast_WithMomSittingAndTheShelf()
        {
            var start = Array.Find(night.levelStarts, s => s.level == "Typhoon/Hard/3");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 3 starts in home_night");
            var fire = Array.Find(night.levelStarts, s => s.level == "Fire/Easy/2");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast, Is.Not.SameAs(fire.cast), "each Level has its own cast");
            var y = start.y != 0f ? start.y : night.startY;
            Assert.That(start.x + " " + y, Is.EqualTo("176 0"), "the Student starts on the walk line at (176,230)");
            Assert.That(start.typhoon, Is.Not.Null);
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(start.wind, Is.True);
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 123 5 Sit" }));
            Assert.That(start.props.Select(p => p.key), Is.SupersetOf(new[]
            {
                "typhoon_night_shelf", "typhoon_night_flashlight", "typhoon_night_candle_unlit", "typhoon_night_matches",
            }));
        }

        // ADR 0005: the candle stays unlit, and no hand ever holds the candle or the matches.
        [Test]
        public void TyphoonHard3_NeverMovesOrLightsTheCandleOrTheMatches()
        {
            foreach (var key in new[] { "flashlight_on", "light_candle", "check_lights", "phone_games" })
            {
                var act = night.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                foreach (var step in act.steps)
                {
                    var target = step.target != null ? step.target.name : "";
                    Assert.That(target, Does.Not.Contain("candle").And.Not.Contain("matches"),
                        key + ": a " + step.kind + " step");
                }
            }
            var start = Array.Find(night.levelStarts, s => s.level == "Typhoon/Hard/3");
            Assert.That(start, Is.Not.Null);
            foreach (var image in start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                var sprite = image.sprite != null ? image.sprite.name : "";
                Assert.That(sprite == "home_night_candle_unlit" || !sprite.StartsWith("home_night_candle"), Is.True,
                    "no lit candle in the Hard 3 cast: " + image.name);
            }
        }
    }
}
