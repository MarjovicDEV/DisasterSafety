using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Easy 1, Easy 3, Normal 5, Normal 2, Normal 4 and Hard 4 add their Act-outs to the living room (home).
    /// These tests open the built Level scene and check that the Earthquake, Fire and earlier Typhoon home Act-outs
    /// stay as they were: the same keys in the same order, the same step kinds, and the same step details (a hash
    /// of every field of every step).
    /// </summary>
    public class HomeActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        // The Earthquake and Fire home Act-outs, in the order the builder adds them.
        static readonly string[] EarthquakeAndFireKeys =
        {
            "tell_mom", "light_it", "tell_dad", "water", "pull_plugs", "hidden", "go_bag", "toys", "glass", "sofa",
            "table", "own_way", "meeting_place", "meet_home", "phone_numbers",
        };

        Scene scene;
        LevelSetting home;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            home = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "home_v2");
            Assert.That(home, Is.Not.Null, "the Level scene has the home_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void Home_KeepsTheEarthquakeAndFireActOutsFirst_ThenAddsTheTyphoonOnes()
        {
            var keys = home.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarthquakeAndFireKeys.Length), Is.EqualTo(EarthquakeAndFireKeys));
            Assert.That(keys.Skip(EarthquakeAndFireKeys.Length),
                Is.EqualTo(new[]
                {
                    "tell_news", "cartoons", "flashlight_bag", "play_flashlight",
                    "tell_tanod", "keep_playing", "see_tanod",
                    "walk_school", "play_rain", "do_module", "pick_mangoes", "bring_clothes", "stay_inside",
                    "go_play", "get_bike", "listen_radio", "visit_friend",
                }));
        }

        // Expected values were read from the Level scene built at commit a59e44b, before Typhoon Easy 1 and 3.
        [TestCase("tell_mom", "Walk Walk Face Pose Say GrownUp Pose", "90b6bc50796803a2")]
        [TestCase("light_it", "Walk Face", "767ea556df312631")]
        [TestCase("tell_dad", "Walk Face Pose Say Face Pose PropShow Walk StageActor Walk PropShow StageActor StageActor StageActor GrownUp PropHide StageActor StageActor StageActor PropShow GrownUp PropPickUp GrownUp GrownUp PropShow Wait PropHide Wait PropHide PropPlace GrownUp StageActor PropHide Wait PropShow StageActor StageActor StageActor GrownUp Pose", "ae1f526ab9db4973")]
        [TestCase("water", "Walk", "55c712f9d8f4f844")]
        [TestCase("pull_plugs", "Walk Pose", "a23b33ba20485c68")]
        [TestCase("hidden", "Walk PropPickUp Carry Pose PropPlace Wait", "1311cb5e03b61d0d")]
        [TestCase("go_bag", "Walk Pose PropHide Pose PropHide Pose PropHide Pose PropHide PropHide PropShow Wait PropPickUp Carry Pose PropPlace Wait Pose GrownUp", "9492789aacb692c9")]
        [TestCase("toys", "Walk Pose PropPickUp Carry Pose Wait", "c41b6aee59e049a8")]
        [TestCase("glass", "Walk", "fb5c162fc35bc226")]
        [TestCase("sofa", "Walk Face Pose Wait", "1d1abb64d2e8cf95")]
        [TestCase("table", "Walk Overlay Crouch Face Pose Calm", "61373937d1726826")]
        [TestCase("own_way", "Walk", "8c96c73e21f15a66")]
        [TestCase("meeting_place", "Walk Pose PropPickUp Carry Pose PropPlace Wait GrownUp", "5bb74a07a396201c")]
        [TestCase("meet_home", "Walk Pose PropPickUp Carry Pose PropPlace Wait", "a14744c6c6fd18d5")]
        [TestCase("phone_numbers", "Pose Wait", "98bbc9f98707a6b7")]
        // The Typhoon Easy and Normal home Act-outs, read from the Level scene built at commit c0fd79c, before Hard 4.
        [TestCase("tell_news", "Walk Face Pose Say GrownUp GrownUp PropHide PropShow Wait Pose", "60a1c162d4c94577")]
        [TestCase("cartoons", "Walk Face Pose", "a2c17055d61c99dd")]
        [TestCase("flashlight_bag", "Walk Pose PropPickUp Carry Pose PropHide PropHide PropShow Wait GrownUp Pose", "062e51ec3ba6e1d2")]
        [TestCase("play_flashlight", "Walk Pose PropPickUp PropHide Pose", "e18e220b4119115c")]
        [TestCase("tell_tanod", "Walk Face Pose Say Walk Pose PropPickUp CarryTo Pose PropPlace Wait Pose", "e87365783a0b2751")]
        [TestCase("keep_playing", "Walk Pose", "a04dfda3b21c8971")]
        [TestCase("see_tanod", "Walk Face", "28866aee8cd6ca86")]
        [TestCase("walk_school", "Carry Face", "40bfc03fa22bfceb")]
        [TestCase("play_rain", "Walk Face", "5f15a8fd3e4b0c2e")]
        [TestCase("do_module", "Walk Pose PropHide PropShow Wait Walk PropShow PropHide PropShow StageActor Pose Pose PropHide PropShow PropHide StageActor Walk Pose", "a3284d2fa9f87278")]
        [TestCase("pick_mangoes", "Walk Face", "5eb1b55b360c03f4")]
        [TestCase("bring_clothes", "Walk Face Pose", "c4f19c206c756a32")]
        [TestCase("stay_inside", "Walk Pose Pose", "489f639e02b5189c")]
        public void HomeActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = home.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash),
                key + " step kinds / step details");
        }

        // Typhoon Hard 4 (design H4, Typhoon Batch 9): its own cast with the calm step, the playing radio and Mom on the
        // sofa. The calm is a field of the Level's Typhoon effect, not a rule keyed on the Level's name.
        [Test]
        public void TyphoonHard4_HasItsOwnCast_WithTheCalmStepTheRadioAndMom()
        {
            var start = System.Array.Find(home.levelStarts, s => s.level == "Typhoon/Hard/4");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 4 starts in home");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.x, Is.EqualTo(166f));
            Assert.That(start.typhoon, Is.Not.Null);
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(start.wind, Is.True);
            Assert.That(start.darkSky, Is.True);
            Assert.That(start.typhoon.calmAfterActionBar, Is.True, "the calm step follows the Action Bar");
            Assert.That(start.typhoon.layers.calmWindow, Is.Not.Null, "the calm glass with the bike under the storm glass");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 314 10 Sit" }));
            Assert.That(start.props.Select(p => p.key), Does.Contain("typhoon_radio_on"));
            foreach (var other in home.levelStarts.Where(s => s.typhoon != null && s.level != "Typhoon/Hard/4"))
                Assert.That(other.typhoon.calmAfterActionBar, Is.False, other.level + " has no calm step");
        }
    }
}
