using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Flood Hard 7 (stay home after the flood) adds its Act-outs and its own cast to the Fire street (bg_street). These
    /// tests open the built Level scene and check that the Fire Hard 6 Act-outs and start stay as they were (see
    /// ActOutFingerprint), that Hard 7 follows the Flood Batch 6 hard-7 table in ArtSource/README-rollout.md with the mud
    /// and water stops the user moved to row 240 on 2026-12-11, that the leftover still Floodwater shows its two frames at
    /// 400 ms at (281,149), that every stop and walk keeps 24 art pixels from the water (and its slipper) and clear of the
    /// mud, and that every Reaction stays clear of Mom's head and of the Caption, the Hint and the Pause button at
    /// 1920 x 1080 and 2400 x 1080 (user, 2026-12-11).
    /// </summary>
    public class StreetFloodAfterActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Fire Hard 6 Act-outs, in the order the builder adds them.
        static readonly string[] FireKeys = { "go_watch", "film_it", "run_inside", "call_911" };

        static readonly string[] HardSevenKeys = { "stay_home_mom", "see_flooded", "play_mud", "pick_things" };

        // Flood Batch 6's hard-7 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line. The table's mud stop (300,224) and water stop (313,216) moved to row 240 (user,
        // 2026-12-11): at (313,216) the reach hand was drawn over the mud, and the upright walk into (300,224) came within
        // 10.8 pixels of the water.
        const float StartX = 212f, StartRow = 233f;
        const float TowardX = 183f, TowardRow = 213f, CartX = 181f, CartRow = 190f, DoorX = 177f, DoorRow = 188f;
        const float SeeX = 244f, SeeRow = 233f, MudX = 300f, MudRow = 240f, WaterX = 313f, WaterRow = 240f;
        const float MomX = 201f, MomRow = 183f;

        // The leftover still Floodwater (65 x 17, two frames at 400 ms, one small slipper floating in it) and the mud.
        static readonly Rect WaterRect = new Rect(281f, 149f, 65f, 17f);
        static readonly Rect MudRect = new Rect(279f, 177f, 98f, 12f);

        // The 67 x 26 bubble at the places the user chose on 2026-12-11: the Safe ending left of the Student's head, the
        // See stop centred 5 rows above the Student (the Level's place), and the mud and water stops right of the Student.
        static readonly Rect SafeReaction = new Rect(93f, 117f, 67f, 26f);
        static readonly Rect SeeReaction = new Rect(211f, 152f, 67f, 26f);
        static readonly Rect MudReaction = new Rect(319f, 206f, 67f, 26f);
        static readonly Rect WaterReaction = new Rect(332f, 190f, 67f, 26f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped, and on a 1920 x 1080 screen (as in KitchenFloodActOutTests).
        static readonly Rect Caption2400 = Rect.MinMaxRect(99f, 0f, 381f, 117f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(210f, 118f, 270f, 140f);
        static readonly Rect Pause2400 = Rect.MinMaxRect(445f, 0f, 473f, 85f);
        static readonly Rect Caption1920 = Rect.MinMaxRect(99f, 0f, 381f, 65f);
        static readonly Rect Hint1920 = Rect.MinMaxRect(210f, 72f, 270f, 92f);
        static readonly Rect Pause1920 = Rect.MinMaxRect(445f, 0f, 473f, 35f);

        Scene scene;
        LevelSetting street;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            street = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "street_v2");
            Assert.That(street, Is.Not.Null, "the Level scene has the street_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static float Height(float row) => 230f - row;

        LevelStart HardSeven()
        {
            var start = street.levelStarts.SingleOrDefault(s => s.level == "Flood/Hard/7");
            Assert.That(start, Is.Not.Null, "Flood Hard 7 starts on the street");
            return start;
        }

        [Test]
        public void Street_KeepsTheFireActOutsFirst_ThenAddsFloodHard7s()
        {
            var keys = street.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(FireKeys.Length), Is.EqualTo(FireKeys));
            // Flood Easy 2 adds its own two keys after Hard 7's (StreetFloodEasyActOutTests).
            Assert.That(keys.Skip(FireKeys.Length).Take(HardSevenKeys.Length), Is.EqualTo(HardSevenKeys));
            Assert.That(keys.Skip(FireKeys.Length + HardSevenKeys.Length), Is.EqualTo(new[] { "trash_bin", "throw_canal" }));
            Assert.That(street.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/6", "Flood/Hard/7", "Flood/Easy/2" }));
            Assert.That(street.shaker, Is.Null, "the street never shakes");
        }

        // Expected values were read from the Level scene built at commit ba976fb, before Flood Hard 7.
        [TestCase("go_watch", "Walk", "5e27bc42a22e02c4")]
        [TestCase("film_it", "Walk Pose", "637b35e952900300")]
        [TestCase("run_inside", "Run", "2abcc0e68916b0e0")]
        [TestCase("call_911", "Walk Face Pose Say GrownUp GrownUp Say Calm Say Pose", "6a09c6523ad4b03f")]
        public void FireStreetActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = street.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Fire Hard 6 keeps its cast, place, props, Grown-up and Fire effect, and shows no Flood. Expected values were read
        // from the Level scene built at commit ba976fb.
        [Test]
        public void Street_KeepsTheFireStart_WithoutTheFlood()
        {
            var described = street.levelStarts.Where(s => !s.level.StartsWith("Flood/")).Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Fire/Hard/6 168 -3 Idle False Fire Hard 6 Cast | street_roof_smoke | Dad 126 -4 Idle True"
                + " | (88.00, 8.00) (0.00, 0.00) False | None False False False 0",
            }), string.Join(" || ", described));
            foreach (var start in street.levelStarts.Where(s => !s.level.StartsWith("Flood/")))
            {
                Assert.That(start.fire, Is.Not.Null, start.level + " still starts the Fire effect");
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, start.level + " has no Flood effect");
                Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, start.level + " has no Floodwater");
                Assert.That(start.props.Any(p => p.transform.parent.name.StartsWith("Flood")), Is.False, start.level);
                Assert.That(start.grownUps.Any(g => g.transform.IsChildOf(HardSeven().cast.transform)), Is.False,
                    start.level + " shares no Grown-up with Flood Hard 7");
            }
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge
            + " | " + s.rain + " " + s.wind + " " + s.darkSky + " " + s.smoke + " " + s.captionShift;

        // Flood Hard 7 ("after", design H7): its own cast, inactive until the Level starts, with the mud as a prop, the
        // leftover still Floodwater in a Flood effect with no Rain and no Dark Sky, and Flood's own Mom at the front door
        // (201,183) facing right. The Student starts idle at (212,233) facing right.
        [Test]
        public void FloodHard7_HasItsOwnCast_WithTheMudTheLeftoverWaterAndMom()
        {
            var start = HardSeven();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Hard 7 Cast"));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in street.levelStarts.Where(s => s != start))
            {
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "the Flood cast is its own cast");
                Assert.That(start.cast.transform.IsChildOf(other.cast.transform), Is.False, "the Flood cast is not inside " + other.level);
                Assert.That(other.cast.transform.IsChildOf(start.cast.transform), Is.False);
            }
            foreach (var any in street.levelStarts)
                Assert.That(street.student.transform.IsChildOf(any.cast.transform), Is.False,
                    "the Student shows in every street Level, so no cast holds it");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts at (212,233) facing right");
            Assert.That(start.fire, Is.Null);
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.arrival, Is.Null);
            Assert.That(start.captionShift, Is.EqualTo(0f));
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"),
                "no Rain, no Wind and no Dark Sky");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.Still), "the leftover still Floodwater");
            Assert.That(start.flood, Is.Not.Null, "the leftover water is in a Flood effect");
            Assert.That(start.flood.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(start.flood.sky, Is.Null, "no Rain or Dark Sky layers");
            Assert.That(start.flood.warner, Is.Null, "no warning: the Caption tells the situation");
            var water = start.flood.water;
            Assert.That(water, Is.Not.Null);
            Assert.That(water.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(water.seep == null && water.moving == null, Is.True, "only the still form");
            Assert.That(water.still, Is.Not.Null);
            Assert.That(water.stillFrames.Select(f => f.name), Is.EqualTo(new[] { "flood_street_leftover_0", "flood_street_leftover_1" }));
            Assert.That(ArtRect(water.still.rectTransform), Is.EqualTo(WaterRect), "the leftover water at (281,149), 65 x 17");

            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "street_mud" }), "the mud is a prop");
            var mud = start.props[0];
            Assert.That(mud.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(mud.image.sprite.name, Is.EqualTo("street_mud"));
            Assert.That(ArtRect((RectTransform)mud.transform), Is.EqualTo(MudRect), "the mud at (279,177), 98 x 12");

            Assert.That(start.grownUps.Length, Is.EqualTo(1), "only Mom");
            var mom = start.grownUps[0];
            Assert.That(mom.kind, Is.EqualTo(GrownUpKind.Mom));
            Assert.That(mom.transform.IsChildOf(start.cast.transform), Is.True, "Flood has its own Mom");
            Assert.That((mom.startX, mom.startY, mom.startPose, mom.startFacingLeft),
                Is.EqualTo((MomX, Height(MomRow), GrownUpPose.Idle, false)), "Mom at the front door (201,183), facing right");
            Assert.That(mom.frames.idle.Select(f => f.name), Is.EqualTo(new[] { "mom_idle_0", "mom_idle_1" }));
            foreach (var other in street.levelStarts.Where(s => s != start))
            {
                Assert.That(other.grownUps.Contains(mom), Is.False, other.level + " shares no Grown-up with Flood Hard 7");
                Assert.That(other.props.Contains(mud), Is.False, other.level + " shows no mud");
            }

            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(67f, 26f) * Px), "Batch 6's 67 x 26 bubble");
            Assert.That(start.reactionPosition, Is.EqualTo(new Vector2(0.5f, 5f) * Px), "centred 5 rows above the Student");
        }

        // The leftover water (Flood Batch 6): two frames at 400 ms on the layer clock. An "after" Level shows it at full
        // opacity from the first frame (FloodEffect.StartStill), with no fade-in.
        [Test]
        public void FloodHard7_LeftoverWater_ShowsTwoFrames_At400Ms_AtFullFromTheStart()
        {
            var water = HardSeven().flood.water;
            Assert.That(FloodLayers.StillFrameSeconds, Is.EqualTo(0.4f));
            water.Select(Floodwater.Still);
            Assert.That(water.still.gameObject.activeSelf, Is.True, "the still water shows");
            Assert.That(water.HasLayers, Is.True);
            foreach (var (seconds, frame) in new[] { (0f, 0), (0.39f, 0), (0.41f, 1), (0.79f, 1), (0.81f, 0), (1.21f, 1) })
            {
                water.ShowAt(seconds);
                Assert.That(water.still.sprite.name, Is.EqualTo("flood_street_leftover_" + frame), seconds + " s");
            }
            water.ShowAt(0f);
            water.ShowWithoutFade();
            Assert.That(water.opacity.alpha, Is.EqualTo(1f), "an \"after\" Level shows the water at full from the start");
            water.Select(Floodwater.None);
            Assert.That(water.HasLayers, Is.False);
        }

        // The Flood Batch 6 hard-7 table: the Safe walk toward home (183,213), past the cart on its left (181,190), to Mom at
        // the door (177,188), where the Student turns to face right, stands, then is happy. Each walk faces the way it goes.
        // The See stop waits at (244,233); the mud stop crouches and the water stop reaches at row 240 (user, 2026-12-11),
        // all facing right. Nobody touches anything and there is no Act-out line.
        [Test]
        public void FloodHard7_ActOuts_FollowTheBatch6Table()
        {
            var safe = street.ActOutFor("stay_home_mom");
            Assert.That(safe, Is.Not.Null, "stay_home_mom");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Walk Face Pose Pose"));
            Assert.That((safe.steps[0].x, safe.steps[0].y), Is.EqualTo((TowardX, Height(TowardRow))), "walk toward home");
            Assert.That((safe.steps[1].x, safe.steps[1].y), Is.EqualTo((CartX, Height(CartRow))), "pass the cart on its left");
            Assert.That((safe.steps[2].x, safe.steps[2].y), Is.EqualTo((DoorX, Height(DoorRow))), "join Mom at the door");
            Assert.That(safe.steps[3].faceLeft, Is.False, "the Student faces right beside Mom");
            Assert.That(safe.steps[4].pose, Is.EqualTo(StudentPose.Idle), "stands with Mom");
            Assert.That(safe.steps[4].seconds, Is.GreaterThan(0f), "stands a moment before the ending");
            Assert.That(safe.steps[5].pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");
            Assert.That(safe.placeReaction, Is.True, "the Happy Reaction has its own place, left of the head");

            foreach (var (key, x, row, pose, ownPlace) in new[]
            {
                ("see_flooded", SeeX, SeeRow, StudentPose.Wait, false),
                ("play_mud", MudX, MudRow, StudentPose.Crouch, true),
                ("pick_things", WaterX, WaterRow, StudentPose.Reach, true),
            })
            {
                var act = street.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(row))), key + " stop");
                Assert.That(act.steps[1].faceLeft, Is.False, key + " faces right");
                Assert.That(act.steps[2].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, pose)), key);
                Assert.That(act.placeReaction, Is.EqualTo(ownPlace), key + " Reaction place");
            }
            foreach (var key in HardSevenKeys)
            {
                var act = street.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(act.steps.Any(s => s.target != null || s.grownUp != null), Is.False, key + " touches nothing");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + ": Hard 7 has no Act-out line");
            }
        }

        // Every stop and every walk stays on the pavement: over both frames of every pose (all four walk frames, facing the
        // way each walk goes, at every art pixel along it), the boy's and the girl's opaque pixels keep at least 24 art
        // pixels from every opaque pixel of both frames of the leftover water (which holds the slipper), and at least 2
        // (one clear pixel) from the mud. So no hand touches the water, the slipper or the mud.
        [Test]
        public void FloodHard7_StopsAndWalks_KeepClearOfTheLeftoverWaterAndTheMud()
        {
            var water = Opaque("Level/v2/flood_street_leftover_0").pixels.Concat(Opaque("Level/v2/flood_street_leftover_1").pixels)
                .Distinct().Select(p => p + WaterRect.position).ToArray();
            var mud = Opaque("Level/v2/street_mud").pixels.Select(p => p + MudRect.position).ToArray();
            var stops = new[]
            {
                ("start", "idle", StartX, StartRow), ("door", "idle", DoorX, DoorRow), ("ending", "happy", DoorX, DoorRow),
                ("see", "wait", SeeX, SeeRow), ("mud", "crouch", MudX, MudRow), ("water", "reach", WaterX, WaterRow),
            };
            var walks = new[]
            {
                ("safe walk", new[] { new Vector2(StartX, StartRow), new Vector2(TowardX, TowardRow), new Vector2(CartX, CartRow), new Vector2(DoorX, DoorRow) }),
                ("see walk", new[] { new Vector2(StartX, StartRow), new Vector2(SeeX, SeeRow) }),
                ("mud walk", new[] { new Vector2(StartX, StartRow), new Vector2(MudX, MudRow) }),
                ("water walk", new[] { new Vector2(StartX, StartRow), new Vector2(WaterX, WaterRow) }),
            };
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                foreach (var (name, pose, x, row) in stops)
                foreach (var f in new[] { 0, 1 })
                {
                    var placed = Place(Opaque(kind + "_" + pose + "_" + f), x, row, false);
                    var toWater = Gap(placed, water);
                    var toMud = Gap(placed, mud);
                    TestContext.WriteLine(kind + " " + name + " " + pose + " " + f + ": water " + toWater + ", mud " + toMud);
                    Assert.That(toWater, Is.GreaterThanOrEqualTo(24f), kind + " " + name + " is " + toWater + " pixels from the water");
                    Assert.That(toMud, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " touches the mud");
                }
                foreach (var (name, points) in walks)
                {
                    var leastWater = float.MaxValue;
                    var leastMud = float.MaxValue;
                    for (var i = 1; i < points.Length; i++)
                    {
                        var from = points[i - 1];
                        var to = points[i];
                        var steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y)));
                        for (var s = 0; s <= steps; s++)
                        {
                            var at = Vector2.Lerp(from, to, steps == 0 ? 1f : (float)s / steps);
                            for (var f = 0; f < 4; f++)
                            {
                                var placed = Place(Opaque(kind + "_walk_" + f), at.x, at.y, to.x < from.x);
                                leastWater = Mathf.Min(leastWater, Gap(placed, water));
                                leastMud = Mathf.Min(leastMud, Gap(placed, mud));
                            }
                        }
                    }
                    TestContext.WriteLine(kind + " " + name + ": water " + leastWater + ", mud " + leastMud);
                    Assert.That(leastWater, Is.GreaterThanOrEqualTo(24f), kind + " " + name + " comes " + leastWater + " pixels from the water");
                    Assert.That(leastMud, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " touches the mud");
                }
            }
        }

        // Every Hard 7 Reaction (the Happy one at the ending and the three Unsafe ones) stays on screen and below the
        // 2400 x 1080 crop, clear of the Caption, the Hint and the Pause button at 2400 x 1080 and 1920 x 1080, clear of
        // Mom's head and of the Student's frame, and leaves the leftover water and the mud in view.
        [Test]
        public void FloodHard7_Reactions_ClearMomsHead_TheCaptionHintAndPause_AndTheWaterAndMud()
        {
            var start = HardSeven();
            Assert.That(ReactionAt(start, street.ActOutFor("stay_home_mom"), DoorX, DoorRow), Is.EqualTo(SafeReaction), "the Happy Reaction");
            Assert.That(ReactionAt(start, street.ActOutFor("see_flooded"), SeeX, SeeRow), Is.EqualTo(SeeReaction), "the See Reaction");
            Assert.That(ReactionAt(start, street.ActOutFor("play_mud"), MudX, MudRow), Is.EqualTo(MudReaction), "the mud Reaction");
            Assert.That(ReactionAt(start, street.ActOutFor("pick_things"), WaterX, WaterRow), Is.EqualTo(WaterReaction), "the water Reaction");

            // Mom's head: the opaque pixels of the top 20 rows of both mom_idle frames at the door.
            var momPixels = Place(Opaque("GrownUp/mom_idle_0"), MomX, MomRow, false)
                .Concat(Place(Opaque("GrownUp/mom_idle_1"), MomX, MomRow, false)).ToArray();
            var top = momPixels.Min(p => p.y);
            var head = momPixels.Where(p => p.y < top + 20f).ToArray();
            var momHead = Rect.MinMaxRect(head.Min(p => p.x), head.Min(p => p.y), head.Max(p => p.x) + 1f, head.Max(p => p.y) + 1f);
            Assert.That(momHead, Is.EqualTo(Rect.MinMaxRect(189f, 121f, 213f, 141f)), "Mom's head at the door");
            // The opaque boxes of the leftover water (both frames) and of the mud.
            var waterBox = Rect.MinMaxRect(288f, 150f, 342f, 165f);
            var mudBox = Rect.MinMaxRect(280f, 179f, 376f, 188f);

            foreach (var (name, reaction, x, row) in new[]
            {
                ("stay_home_mom", SafeReaction, DoorX, DoorRow), ("see_flooded", SeeReaction, SeeX, SeeRow),
                ("play_mud", MudReaction, MudX, MudRow), ("pick_things", WaterReaction, WaterX, WaterRow),
            })
            {
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                foreach (var ui in new[] { Caption2400, Hint2400, Pause2400, Caption1920, Hint1920, Pause1920 })
                    Assert.That(reaction.Overlaps(ui), Is.False, name + ": the bubble " + reaction + " covers " + ui);
                foreach (var thing in new[] { momHead, waterBox, mudBox })
                    Assert.That(reaction.Overlaps(thing), Is.False, name + ": the bubble " + reaction + " covers " + thing);
                var frame = new Rect(x - 16f, row - 50f, 32f, 50f);
                Assert.That(reaction.Overlaps(frame), Is.False, name + ": the bubble covers the Student's frame " + frame);
            }
        }

        // A Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows above the top of the
        // 50-row Student frame. An Act-out with placeReaction uses its own place.
        static Rect ReactionAt(LevelStart start, ActOut act, float x, float row)
        {
            var position = (act != null && act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            var size = (start.reactionSize == Vector2.zero ? new Vector2(340f, 104f) : start.reactionSize) / Px;
            return new Rect(x + position.x - size.x * 0.5f, row - 50f - position.y - size.y, size.x, size.y);
        }

        // An image's rectangle in art pixels from the upper left of the 480 x 270 scene.
        static Rect ArtRect(RectTransform r)
        {
            var size = r.sizeDelta / Px;
            var left = r.anchoredPosition.x / Px - r.pivot.x * size.x;
            var top = 270f - (r.anchoredPosition.y / Px + (1f - r.pivot.y) * size.y);
            return new Rect(left, top, size.x, size.y);
        }

        static Vector2[] Place((Vector2 size, Vector2[] pixels) sprite, float x, float row, bool left) =>
            sprite.pixels.Select(p => new Vector2(
                x - sprite.size.x * 0.5f + (left ? sprite.size.x - 1f - p.x : p.x), row - sprite.size.y + p.y)).ToArray();

        static float Gap(Vector2[] a, Vector2[] b)
        {
            var least = float.MaxValue;
            foreach (var p in a)
            foreach (var q in b)
                least = Mathf.Min(least, (p - q).sqrMagnitude);
            return Mathf.Sqrt(least);
        }

        static (Vector2 size, Vector2[] pixels) Opaque(string sprite)
        {
            if (Sprites.TryGetValue(sprite, out var cached)) return cached;
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/" + sprite + ".png")), Is.True, sprite);
            var all = new List<Vector2>();
            for (var py = 0; py < texture.height; py++)
            for (var px = 0; px < texture.width; px++)
                if (texture.GetPixel(px, texture.height - 1 - py).a > 0f) all.Add(new Vector2(px, py));
            cached = (new Vector2(texture.width, texture.height), all.ToArray());
            Object.DestroyImmediate(texture);
            Sprites[sprite] = cached;
            return cached;
        }

        static readonly Dictionary<string, (Vector2 size, Vector2[] pixels)> Sprites =
            new Dictionary<string, (Vector2 size, Vector2[] pixels)>();
    }
}
