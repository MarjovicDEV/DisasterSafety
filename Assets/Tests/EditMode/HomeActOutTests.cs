using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Easy 1 and Easy 3 add their Act-outs to the living room (home). These tests open the built Level
    /// scene and check that the Earthquake and Fire home Act-outs stay as they were: the same keys in the same
    /// order, the same step kinds, and the same step details (a hash of every field of every step).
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
                Is.EqualTo(new[] { "tell_news", "cartoons", "flashlight_bag", "play_flashlight" }));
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
        public void HomeActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = home.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(Kinds(act) + " / " + Hash(act), Is.EqualTo(expectedKinds + " / " + expectedHash),
                key + " step kinds / step details");
        }

        static string Kinds(ActOut act) => string.Join(" ", act.steps.Select(step => step.kind.ToString()));

        static string Hash(ActOut act)
        {
            var text = new StringBuilder();
            text.Append(act.key).Append('|').Append(act.stopAfter).Append('|').Append(act.stopPose)
                .Append('|').Append(act.placeReaction).Append('|').Append(Num(act.reactionPosition.x))
                .Append(',').Append(Num(act.reactionPosition.y)).Append('\n');
            foreach (var step in act.steps)
            {
                text.Append(step.kind).Append('|').Append(Num(step.x)).Append('|').Append(Num(step.y))
                    .Append('|').Append(step.pose).Append('|').Append(Num(step.seconds)).Append('|').Append(step.line)
                    .Append('|').Append(step.target != null ? step.target.name : "")
                    .Append('|').Append(Num(step.place.x)).Append(',').Append(Num(step.place.y))
                    .Append('|').Append(step.grownUp != null ? step.grownUp.kind.ToString() : "")
                    .Append('|').Append(Num(step.grownUpDestination.x)).Append(',').Append(Num(step.grownUpDestination.y))
                    .Append('|').Append(step.grownUpAction).Append('|').Append(step.grownUpPose)
                    .Append('|').Append(step.faceLeft).Append('|').Append(step.showActor).Append('\n');
            }
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
                return BitConverter.ToString(bytes, 0, 8).Replace("-", "").ToLowerInvariant();
            }
        }

        static string Num(float value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
