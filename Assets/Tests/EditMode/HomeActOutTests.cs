using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Typhoon Easy 1, Easy 3, Normal 5, Normal 2, Normal 4 and Hard 4 and Flood Normal 2, Easy 1, Normal 5 and Hard 1 add
    /// their Act-outs to the living room (home).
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
        public void Home_KeepsTheEarthquakeAndFireActOutsFirst_ThenAddsTheTyphoonAndFloodOnes()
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
                    "unplug_fan", "tell_dad_water", "wipe_water",
                    "bag_floor", "bag_up", "go_riverbank", "stay_home", "go_bridge",
                    "wait_for_water", "back_for_toy", "leave_now", "finish_game",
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

        // Flood Normal 2 (design N2, Flood Batch 1 in ArtSource/README-rollout.md): the seep under the closed door.
        // A foot row r in the art is the height 230 - r.
        const float WalkLine = 230f - 232f;

        [Test]
        public void FloodNormal2_HasItsOwnCast_WithTheSeepTheFanDadAndMom()
        {
            var start = System.Array.Find(home.levelStarts, s => s.level == "Flood/Normal/2");
            Assert.That(start, Is.Not.Null, "Flood Normal 2 starts in home");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That((start.x, start.y), Is.EqualTo((214f, WalkLine)));
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.flood, Is.Not.Null);
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.DoorSeep));
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(start.darkSky, Is.True);
            Assert.That(start.wind, Is.False, "Flood has no Wind");
            Assert.That(start.flood.sky.windowFrames.Select(f => f.name), Is.EqualTo(new[]
                { "home_window_flood_0", "home_window_flood_1", "home_window_flood_2", "home_window_flood_3" }));
            Assert.That(start.flood.water.seepFrames.Select(f => f.name), Is.EqualTo(new[]
            {
                "home_flood_seep_1_0", "home_flood_seep_1_1", "home_flood_seep_2_0", "home_flood_seep_2_1",
                "home_flood_seep_3_0", "home_flood_seep_3_1",
            }));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EquivalentTo(new[] { "Dad 530 -2 Idle", "Mom 314 10 Sit" }));
            Assert.That(start.props.Select(p => p.key + " " + p.gameObject.activeSelf),
                Is.EqualTo(new[] { "home_fan True", "home_fan_off False" }));
        }

        [Test]
        public void FloodNormal2_ActOuts_FollowTheBatch1Table()
        {
            var unplug = home.ActOutFor("unplug_fan");
            Assert.That(unplug, Is.Not.Null, "unplug_fan");
            Assert.That(ActOutFingerprint.Kinds(unplug), Is.EqualTo("Walk Face Pose"));
            Assert.That((unplug.steps[0].x, unplug.steps[0].y), Is.EqualTo((162f, WalkLine)));
            Assert.That(unplug.steps[1].faceLeft, Is.True);
            Assert.That(unplug.steps[2].pose, Is.EqualTo(StudentPose.Reach));

            var wipe = home.ActOutFor("wipe_water");
            Assert.That(wipe, Is.Not.Null, "wipe_water");
            Assert.That(ActOutFingerprint.Kinds(wipe), Is.EqualTo("Walk Face Pose"));
            Assert.That((wipe.steps[0].x, wipe.steps[0].y), Is.EqualTo((140f, WalkLine)));
            Assert.That(wipe.steps[1].faceLeft, Is.True);
            Assert.That(wipe.steps[2].pose, Is.EqualTo(StudentPose.Crouch));

            var tell = home.ActOutFor("tell_dad_water");
            Assert.That(tell, Is.Not.Null, "tell_dad_water");
            Assert.That((tell.steps[0].kind, tell.steps[0].x, tell.steps[0].y), Is.EqualTo((ActOutStepKind.Walk, 402f, WalkLine)));
            var dad = tell.steps.Where(s => s.kind == ActOutStepKind.GrownUp).ToArray();
            Assert.That(dad.All(s => s.grownUp.kind == GrownUpKind.Dad), Is.True, "only Dad acts");
            Assert.That(dad.Where(s => s.grownUpAction == GrownUpAction.Walk).Select(s => (s.x, s.y)),
                Is.EqualTo(new[] { (458f, 0f), (250f, 4f), (144f, 9f) }));
            var flip = System.Array.FindIndex(tell.steps, s => s.grownUpPose == GrownUpPose.TurnOffSwitch);
            Assert.That(flip, Is.GreaterThan(0), "Dad turns off the main switch");
            var stops = System.Array.FindIndex(tell.steps, s => s.kind == ActOutStepKind.PropHide);
            Assert.That(stops, Is.GreaterThan(flip), "the fan stops after Dad's switch step");
            Assert.That(tell.EndPose, Is.EqualTo(StudentPose.Happy));
        }

        // Nobody stands in water: every stop is at least 24 art pixels from the nearest water pixel of the widest seep.
        [Test]
        public void FloodNormal2_EveryStop_IsAtLeast24PixelsFromTheWater()
        {
            var feet = new List<(string at, Vector2[] pixels)>();
            void Stop(string sprite, float x, float y, bool left) =>
                feet.Add((sprite + " at " + x, FeetPixels(sprite, x, y, left)));

            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                Stop(kind + "_idle_0", 214f, WalkLine, false);
                foreach (var key in new[] { "unplug_fan", "wipe_water" })
                {
                    var act = home.ActOutFor(key);
                    Assert.That(act, Is.Not.Null, key);
                    foreach (var pose in new[] { "walk", "wait", key == "wipe_water" ? "crouch" : "reach" })
                        Stop(kind + "_" + pose + "_0", act.steps[0].x, act.steps[0].y, true);
                }
            }
            foreach (var step in home.ActOutFor("tell_dad_water").steps.Where(s => s.kind == ActOutStepKind.GrownUp
                         && s.grownUpAction == GrownUpAction.Walk))
            foreach (var sprite in new[] { "dad_walk_0", "dad_idle_0", "dad_switch_0", "dad_switch_1" })
                Stop("GrownUp/" + sprite, step.x, step.y, sprite == "dad_walk_0");

            var water = Pixels("Level/v2/home_flood_seep_3_0").Concat(Pixels("Level/v2/home_flood_seep_3_1"))
                .Select(p => p + new Vector2(0f, 208f)).Distinct().ToArray();
            Assert.That(water, Is.Not.Empty);
            foreach (var (at, pixels) in feet)
                Assert.That(pixels.Min(f => water.Min(w => Vector2.Distance(f, w))), Is.GreaterThanOrEqualTo(24f), at);
        }

        // Flood Easy 1 and Normal 5 (designs E1 and N5, Flood Batch 2 in ArtSource/README-rollout.md): Rain in the window,
        // no Floodwater, and the school bag with its workbook on the floor. The bag goes up to the high shelf.
        static readonly (float x, float y) BagPickUp = (118f, WalkLine), BagCarry = (146f, 230f - 222f),
            BagReach = (162f, 230f - 208f);

        // A home prop's place in UI units (bottom-left in the Setting), for a top-left art place of a sprite h tall.
        static Vector2 Place(int artX, int artY, int artHeight) =>
            new Vector2(artX * 4f, 1080f - artY * 4f - artHeight * 4f);

        LevelStart FloodStart(string level)
        {
            var start = System.Array.Find(home.levelStarts, s => s.level == level);
            Assert.That(start, Is.Not.Null, level + " starts in home");
            Assert.That(start.cast, Is.Not.Null, level);
            Assert.That(start.typhoon, Is.Null, level);
            Assert.That(start.flood, Is.Not.Null, level);
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), level + " has no Floodwater");
            Assert.That(start.flood.water, Is.Null, level + " has no Floodwater layer");
            Assert.That(start.wind, Is.False, "Flood has no Wind");
            Assert.That(start.darkSky, Is.True, level);
            Assert.That(start.flood.sky.windowFrames.Select(f => f.name), Is.EqualTo(new[]
                { "home_window_storm_0", "home_window_storm_1", "home_window_storm_2", "home_window_storm_3" }), level);
            Assert.That(start.props.Select(p => p.key + " " + p.gameObject.activeSelf),
                Is.EqualTo(new[] { "flood_workbook True", "flood_school_bag True" }), level);
            var workbook = start.props[0].transform;
            var bag = start.props[1].transform;
            Assert.That(workbook.parent, Is.EqualTo(bag.parent), level);
            Assert.That(workbook.GetSiblingIndex(), Is.LessThan(bag.GetSiblingIndex()), level + ": the workbook peeks out behind the bag");
            Assert.That(((RectTransform)bag).anchoredPosition, Is.EqualTo(Place(120, 209, 23)), level + ": the bag on the floor");
            Assert.That(((RectTransform)workbook).anchoredPosition, Is.EqualTo(Place(124, 206, 7)), level);
            Assert.That(start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.sprite != null
                && i.sprite.name == "home_shelf_high"), Is.True, level + " shows the high shelf");
            return start;
        }

        // The Safe steps that pick up the bag and its workbook, carry them to the shelf and put them up.
        static void AssertBagGoesUpHigh(ActOut act, string level)
        {
            var pick = System.Array.FindIndex(act.steps, s => s.kind == ActOutStepKind.Walk
                && (s.x, s.y) == BagPickUp);
            Assert.That(pick, Is.GreaterThanOrEqualTo(0), level + ": walks to the bag");
            var rest = act.steps.Skip(pick + 1).ToArray();
            Assert.That(rest[0].kind, Is.EqualTo(ActOutStepKind.Face), level);
            Assert.That(rest[0].faceLeft, Is.False, level + ": faces the bag");
            Assert.That(rest[1].pose, Is.EqualTo(StudentPose.Crouch), level);
            Assert.That(rest.Skip(2).Take(2).Select(s => s.kind + " " + s.target.name), Is.EqualTo(new[]
                { "PropPickUp flood_workbook", "PropPickUp flood_school_bag" }), level);
            Assert.That(rest.Skip(4).Take(2).Select(s => (s.kind, s.x, s.y)), Is.EqualTo(new[]
            {
                (ActOutStepKind.CarryTo, BagCarry.x, BagCarry.y), (ActOutStepKind.CarryTo, BagReach.x, BagReach.y),
            }), level);
            Assert.That(rest[6].pose, Is.EqualTo(StudentPose.ReachUp), level);
            Assert.That(rest.Skip(7).Take(2).Select(s => s.kind + " " + s.target.name + " " + s.place), Is.EqualTo(new[]
            {
                "PropPlace flood_school_bag " + Place(166, 141, 23), "PropPlace flood_workbook " + Place(170, 138, 7),
            }), level + ": the bag and the workbook on the shelf");
        }

        [Test]
        public void FloodEasy1_HasItsOwnCast_WithRainTheBagOnTheFloorAndMomAtTheCabinet()
        {
            var start = FloodStart("Flood/Easy/1");
            Assert.That((start.x, start.y), Is.EqualTo((92f, WalkLine)));
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Light), "it has rained all day");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 372 16 Reach" }), "Mom puts a box up at the cabinet");
            Assert.That(start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.sprite != null
                && i.sprite.name == "bedroom_box"), Is.True, "Mom's box");
        }

        [Test]
        public void FloodEasy1_ActOuts_FollowTheBatch2Table()
        {
            var up = home.ActOutFor("bag_up");
            Assert.That(up, Is.Not.Null, "bag_up");
            AssertBagGoesUpHigh(up, "Easy 1");
            var mom = up.steps.Where(s => s.kind == ActOutStepKind.GrownUp).ToArray();
            Assert.That(mom.Select(s => s.grownUp.kind + " " + s.grownUpAction + " " + s.grownUpPose),
                Is.EqualTo(new[] { "Mom Pose Happy" }), "Mom only cheers at the ending");
            var placed = System.Array.FindLastIndex(up.steps, s => s.kind == ActOutStepKind.PropPlace);
            Assert.That(System.Array.IndexOf(up.steps, mom[0]), Is.GreaterThan(placed), "Mom cheers once the bag is up");
            Assert.That(up.EndPose, Is.EqualTo(StudentPose.Happy));

            var floor = home.ActOutFor("bag_floor");
            Assert.That(floor, Is.Not.Null, "bag_floor");
            Assert.That(ActOutFingerprint.Kinds(floor), Is.EqualTo("Walk Face"));
            Assert.That((floor.steps[0].x, floor.steps[0].y), Is.EqualTo((285f, WalkLine)), "past the bag, toward the sofa");
            Assert.That(floor.steps[1].faceLeft, Is.False);
            Assert.That(floor.stopAfter, Is.EqualTo(1));
        }

        [Test]
        public void FloodNormal5_HasItsOwnCast_WithRainTheBagTheToyAndMomByTheSofa()
        {
            var start = FloodStart("Flood/Normal/5");
            Assert.That((start.x, start.y), Is.EqualTo((188f, WalkLine)));
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 314 10 Sit" }));
            Assert.That(start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.sprite != null
                && i.sprite.name == "home_toy"), Is.True, "the toy on the floor");
        }

        [Test]
        public void FloodNormal5_ActOuts_FollowTheBatch2Table()
        {
            var stay = home.ActOutFor("stay_home");
            Assert.That(stay, Is.Not.Null, "stay_home");
            AssertBagGoesUpHigh(stay, "Normal 5");
            var walks = stay.steps.Where(s => s.kind == ActOutStepKind.Walk).Select(s => (s.x, s.y)).ToArray();
            Assert.That(walks.Skip(1), Is.EqualTo(new[] { (259f, WalkLine), (340f, 230f - 222f), (341f, 230f - 223f) }),
                "then on to Mom, and up for the ending");
            var sit = System.Array.FindIndex(stay.steps, s => s.kind == ActOutStepKind.Pose && s.pose == StudentPose.Sit);
            Assert.That(sit, Is.GreaterThan(System.Array.FindLastIndex(stay.steps, s => s.kind == ActOutStepKind.PropPlace)),
                "sits beside Mom after the bag is up");
            Assert.That(stay.steps.Any(s => s.kind == ActOutStepKind.GrownUp), Is.False, "Mom stays by the sofa");
            Assert.That(stay.EndPose, Is.EqualTo(StudentPose.Happy));

            // Both stops face the closed front door, at different x, inside the room: the door ends at art x 72.
            var stops = new List<float>();
            foreach (var key in new[] { "go_riverbank", "go_bridge" })
            {
                var act = home.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face"), key);
                Assert.That(act.steps[0].y, Is.EqualTo(WalkLine), key);
                Assert.That(act.steps[1].faceLeft, Is.True, key);
                Assert.That(act.stopAfter, Is.EqualTo(1), key);
                Assert.That(act.steps[0].x, Is.GreaterThan(72f + 2f), key + " stops before the door");
                stops.Add(act.steps[0].x);
            }
            Assert.That(stops, Is.EqualTo(new[] { 76f, 108f }));
        }

        // Flood Hard 1 (design H1, Flood Batch 2 in ArtSource/README-rollout.md): a "before" Level. The TV shows the Red
        // Rainfall Warning, heavy Rain and the high window flood view show in the window, and the bag and workbook are
        // already on the high shelf. Dad and Mom with the Go Bag wait by the front door and do not walk.
        const float HardOneRow = 230f - 225f;

        [Test]
        public void FloodHard1_HasItsOwnCast_WithTheTvWarningTheHighWaterAndMomAndDadByTheDoor()
        {
            var start = System.Array.Find(home.levelStarts, s => s.level == "Flood/Hard/1");
            Assert.That(start, Is.Not.Null, "Flood Hard 1 starts in home");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That((start.x, start.y), Is.EqualTo((246f, WalkLine)));
            Assert.That(start.pose, Is.EqualTo(StudentPose.Idle), "a \"before\" Level starts still");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.flood, Is.Not.Null);
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), "the water stays outside, in the window");
            Assert.That(start.flood.water, Is.Null);
            Assert.That(start.rain, Is.EqualTo(TyphoonRain.Heavy));
            Assert.That(start.darkSky, Is.True);
            Assert.That(start.wind, Is.False, "Flood has no Wind");
            Assert.That(start.captionShift, Is.EqualTo(112f), "the Caption moves 28 art pixels right, clear of the TV");
            Assert.That(start.flood.sky.windowFrames.Select(f => f.name), Is.EqualTo(new[]
            {
                "home_window_flood_high_0", "home_window_flood_high_1", "home_window_flood_high_2",
                "home_window_flood_high_3",
            }));
            var sprites = start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .Where(i => i.sprite != null).Select(i => i.sprite.name).ToArray();
            foreach (var art in new[] { "home_tv_rainfall_red", "home_shelf_high", "classroom_bag", "home_workbook", "home_toy" })
                Assert.That(sprites, Does.Contain(art), art);
            var tv = start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .First(i => i.sprite != null && i.sprite.name == "home_tv_rainfall_red");
            Assert.That(tv.gameObject.activeSelf, Is.True, "the TV shows the warning from the first frame");
            Assert.That(start.props.Select(p => p.key + " " + p.gameObject.activeSelf), Is.EqualTo(new[] { "flood_phone True" }));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EquivalentTo(new[] { "Dad 36 15 Idle False", "Mom 61 12 Idle True" }));
            var mom = start.grownUps.Single(g => g.kind == GrownUpKind.Mom);
            Assert.That(mom.frames.walk.Select(f => f.name), Is.EqualTo(new[]
                { "mom_walk_gobag_0", "mom_walk_gobag_1", "mom_walk_gobag_2", "mom_walk_gobag_3" }), "Mom has the Go Bag");
            Assert.That(mom.frames.idle.Select(f => f.name), Is.EqualTo(new[] { "mom_walk_gobag_1" }));
        }

        [Test]
        public void FloodHard1_ActOuts_FollowTheBatch2Table()
        {
            var leave = home.ActOutFor("leave_now");
            Assert.That(leave, Is.Not.Null, "leave_now");
            Assert.That(ActOutFingerprint.Kinds(leave), Is.EqualTo("Walk Walk Face Pose"));
            Assert.That(leave.steps.Take(2).Select(s => (s.x, s.y)), Is.EqualTo(new[] { (154f, WalkLine), (83f, HardOneRow) }),
                "to the front door, then up beside Mom and Dad");
            Assert.That(leave.steps[2].faceLeft, Is.False);
            Assert.That(leave.steps.Any(s => s.kind == ActOutStepKind.GrownUp), Is.False, "Mom and Dad wait at the door");
            Assert.That(leave.placeReaction && leave.reactionPosition.x > 0f, Is.True, "\"All ready!\" clears Mom and Dad");
            Assert.That(leave.EndPose, Is.EqualTo(StudentPose.Happy));

            var wait = home.ActOutFor("wait_for_water");
            Assert.That(wait, Is.Not.Null, "wait_for_water");
            Assert.That(ActOutFingerprint.Kinds(wait), Is.EqualTo("Walk Face Pose"));
            Assert.That((wait.steps[0].x, wait.steps[0].y), Is.EqualTo((324f, HardOneRow)), "on the floor by the sofa");
            Assert.That(wait.steps[2].pose, Is.EqualTo(StudentPose.Sit));
            Assert.That((wait.stopAfter, wait.stopPose), Is.EqualTo((2, StudentPose.Sit)));

            var toy = home.ActOutFor("back_for_toy");
            Assert.That(toy, Is.Not.Null, "back_for_toy");
            Assert.That(ActOutFingerprint.Kinds(toy), Is.EqualTo("Walk Face Pose"));
            Assert.That((toy.steps[0].x, toy.steps[0].y), Is.EqualTo((389f, WalkLine)), "beside the toy");
            Assert.That(toy.steps[1].faceLeft, Is.False);
            Assert.That(toy.steps[2].pose, Is.EqualTo(StudentPose.Crouch));
            Assert.That((toy.stopAfter, toy.stopPose), Is.EqualTo((2, StudentPose.Crouch)));

            var game = home.ActOutFor("finish_game");
            Assert.That(game, Is.Not.Null, "finish_game");
            Assert.That(ActOutFingerprint.Kinds(game), Is.EqualTo("Walk Face PropHide Pose"));
            Assert.That((game.steps[0].x, game.steps[0].y), Is.EqualTo((432f, WalkLine)), "at the phone");
            Assert.That(game.steps[2].target.name, Is.EqualTo("flood_phone"), "the phone leaves the floor for the hands");
            Assert.That(game.steps[3].pose, Is.EqualTo(StudentPose.Phone));
            Assert.That((game.stopAfter, game.stopPose), Is.EqualTo((3, StudentPose.Phone)));

            // The Unsafe stops stay on the right of the room, away from the TV (art x 90 to 139) and the front door.
            foreach (var act in new[] { wait, toy, game })
                Assert.That(act.steps[0].x, Is.GreaterThan(246f), act.key + " walks away from the TV and the door");
        }

        // Nobody stands in water: every actor at every stop is at least 24 art pixels from the nearest Floodwater pixel
        // of the high window flood view (the Floodwater palette in ArtSource/scripts/flood_fx.lua).
        [Test]
        public void FloodHard1_EveryActor_IsAtLeast24PixelsFromTheWater()
        {
            var feet = new List<(string at, Vector2[] pixels)>();
            void Stop(string sprite, float x, float y, bool left) =>
                feet.Add((sprite + " at " + x + "," + y, FeetPixels(sprite, x, y, left)));

            Assert.That(home.ActOutFor("leave_now"), Is.Not.Null, "leave_now");
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                Stop(kind + "_idle_0", 246f, WalkLine, false);
                foreach (var step in home.ActOutFor("leave_now").steps.Where(s => s.kind == ActOutStepKind.Walk))
                foreach (var pose in new[] { "walk", "idle", "happy" })
                    Stop(kind + "_" + pose + "_0", step.x, step.y, step.x == 154f);
                foreach (var (key, pose) in new[] { ("wait_for_water", "sit"), ("back_for_toy", "crouch"), ("finish_game", "phone") })
                {
                    var act = home.ActOutFor(key);
                    Assert.That(act, Is.Not.Null, key);
                    foreach (var p in new[] { "walk", "wait", pose })
                        Stop(kind + "_" + p + "_0", act.steps[0].x, act.steps[0].y, false);
                }
            }
            Stop("GrownUp/dad_idle_0", 36f, 15f, false);
            Stop("GrownUp/mom_walk_gobag_1", 61f, 12f, true);

            var water = Enumerable.Range(0, 4).SelectMany(f => WaterPixels("Level/v2/home_window_flood_high_" + f))
                .Select(p => p + new Vector2(304f, 72f)).Distinct().ToArray();
            Assert.That(water, Is.Not.Empty, "the high window view shows Floodwater");
            foreach (var (at, pixels) in feet)
                Assert.That(pixels.Min(f => water.Min(w => Vector2.Distance(f, w))), Is.GreaterThanOrEqualTo(24f), at);
        }

        // The Floodwater palette of ArtSource/scripts/flood_fx.lua.
        static readonly Color32[] FloodPalette =
        {
            new Color32(0xa8, 0x91, 0x6a, 255), new Color32(0x8c, 0x74, 0x52, 255),
            new Color32(0x66, 0x52, 0x3c, 255), new Color32(0xb7, 0xc6, 0xcc, 255),
        };

        static List<Vector2> WaterPixels(string sprite)
        {
            var texture = Load(sprite);
            var found = new List<Vector2>();
            for (var y = 0; y < texture.height; y++)
            for (var x = 0; x < texture.width; x++)
            {
                Color32 c = texture.GetPixel(x, texture.height - 1 - y);
                if (FloodPalette.Any(w => w.r == c.r && w.g == c.g && w.b == c.b && c.a > 0)) found.Add(new Vector2(x, y));
            }
            Object.DestroyImmediate(texture);
            return found;
        }

        // The lowest three rows of opaque pixels, in art pixels from the upper left of the scene.
        static Vector2[] FeetPixels(string sprite, float x, float y, bool left)
        {
            var size = Size(sprite);
            var all = Pixels(sprite).ToArray();
            var lowest = all.Max(p => p.y);
            return all.Where(p => p.y > lowest - 3f)
                .Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), 230f - y - size.y + p.y))
                .ToArray();
        }

        static Vector2 Size(string sprite)
        {
            var texture = Load(sprite);
            var size = new Vector2(texture.width, texture.height);
            Object.DestroyImmediate(texture);
            return size;
        }

        // The opaque pixels of a sprite file, from its upper left.
        static List<Vector2> Pixels(string sprite)
        {
            var texture = Load(sprite);
            var found = new List<Vector2>();
            for (var y = 0; y < texture.height; y++)
            for (var x = 0; x < texture.width; x++)
                if (texture.GetPixel(x, texture.height - 1 - y).a > 0f) found.Add(new Vector2(x, y));
            Object.DestroyImmediate(texture);
            return found;
        }

        static Texture2D Load(string sprite)
        {
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/" + sprite + ".png")), Is.True, sprite);
            return texture;
        }
    }
}
