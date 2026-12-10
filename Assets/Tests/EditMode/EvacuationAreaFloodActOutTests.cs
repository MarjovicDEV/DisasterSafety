using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Flood Hard 4 adds its Act-outs and its own cast to the evacuation area (evacuation_area). These tests open the built
    /// Level scene and check that the Earthquake Hard 7 and Typhoon Hard 5 Act-outs and starts stay as they were (the same
    /// keys in the same order, the same step kinds and the same step details, see ActOutFingerprint), that Hard 4 follows
    /// the Flood Batch 6 table in ArtSource/README-rollout.md ("### hard-4" in the Flood Batch 6 section), that Mom stays
    /// put, that only the Safe wash reaches the basin, and that the Happy Reaction leaves Mom's head in view.
    /// </summary>
    public class EvacuationAreaFloodActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Student's one Act-out line in Hard 4 (UIStrings.ActOutMomFeetWet), approved on 2026-12-09.
        const string MomFeetWet = "Mom, my feet got wet.";

        // The Earthquake Hard 7 and Typhoon Hard 5 Act-outs, in the order the builder adds them.
        static readonly string[] EarlierKeys =
        {
            "radio", "go_home", "rumor", "phone_all_day",
            "follow_neighbors", "wait_tanod", "run_play", "find_friend",
        };

        // Flood Batch 6's hard-4 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line.
        const float StartX = 224f, StartRow = 232f;
        const float BasinWalkX = 267f, WashX = 278f, WashRow = 231f, BackX = 189f, CallX = 145f, CallRow = 235f;
        const float ShirtX = 235f, ShirtRow = 232f, PlayX = 357f, PlayRow = 232f, DryX = 205f, DryRow = 237f;
        const float MomX = 118f, MomRow = 236f;

        // The basin (36 x 16 at (293,216)) and the stored dipper (12 x 8 at (298,213)).
        static readonly Rect BasinRect = new Rect(293f, 216f, 36f, 16f);
        static readonly Rect DipperRect = new Rect(298f, 213f, 12f, 8f);

        // The Happy Reaction: Batch 6's rows 154 to 179, but 96 columns wide, so "Mom, my feet got wet." fits the same
        // bubble in two lines (user, 2026-12-10). Centred on the Student at x 145: top left (97,154).
        static readonly Rect HappyReaction = new Rect(97f, 154f, 96f, 26f);

        // The Caption and the Hint button in art pixels on a 2400 x 1080 screen, where the top 54 rows are cropped,
        // measured in the flood-h4 shots (ticket 11 evidence): the Caption reaches row 115 over columns 100 to 347, and the
        // Hint covers columns 211 to 268, rows 119 to 138. They reach lower than on 1920 x 1080 (Caption to row 68, Hint
        // rows 73 to 94). Each rectangle has a 1-pixel margin.
        static readonly Rect Caption2400 = Rect.MinMaxRect(99f, 0f, 349f, 117f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(210f, 118f, 270f, 140f);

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

        static float Height(float row) => 230f - row;

        LevelStart FloodStart() => area.levelStarts.SingleOrDefault(s => s.level == "Flood/Hard/4");

        [Test]
        public void EvacuationArea_KeepsTheEarthquakeAndTyphoonActOutsFirst_ThenAddsFloodHard4s()
        {
            var keys = area.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarlierKeys.Length), Is.EqualTo(EarlierKeys));
            Assert.That(keys.Skip(EarlierKeys.Length), Is.EqualTo(new[] { "wipe_shirt", "wash_feet", "keep_playing", "let_dry" }));
            Assert.That(area.shaker, Is.Null, "the evacuation area never shakes");
        }

        // Expected values were read from the Level scene built at commit 74c92dd, before Flood Hard 4.
        [TestCase("radio", "Walk Pose PropHide PropShow Wait", "4831aaa3a7d33ad5")]
        [TestCase("go_home", "Walk", "6bad7905a0e017ac")]
        [TestCase("rumor", "Walk Face Pose Say", "7c38738b6bc9a433")]
        [TestCase("phone_all_day", "Pose", "e28e0e3d49024fdd")]
        [TestCase("follow_neighbors", "Walk", "48484431e53496d5")]
        [TestCase("wait_tanod", "Walk Pose StageActor GrownUp GrownUp Say Wait", "7e3d5cb676ccd1fd")]
        [TestCase("run_play", "Run Face", "fe1aaf83bae763d9")]
        [TestCase("find_friend", "Walk", "8b7455a0a71e8415")]
        public void EarthquakeAndTyphoonActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = area.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details");
        }

        // Earthquake Hard 7 and Typhoon Hard 5 keep their casts, places, props and Grown-ups, and neither shows the Flood.
        // Expected values were read from the Level scene built at commit 74c92dd, before Flood Hard 4.
        [Test]
        public void EvacuationArea_KeepsTheEarthquakeAndTyphoonStarts_WithoutTheFlood()
        {
            Assert.That(area.levelStarts.Where(s => s.level != "Flood/Hard/4").Select(Describe), Is.EqualTo(new[]
            {
                "Earthquake/Hard/7 228 0 Idle False Earthquake Hard 7 Cast | radio radio_on | Mom 118 -6 Sit False"
                + " | (0.00, 8.00) (0.00, 0.00) None False False",
                "Typhoon/Hard/5 185 -6 Idle False Typhoon Hard 5 Cast | typhoon_leaving_family | Mom 132 -6 Sit False"
                + " | (0.00, 64.00) (268.00, 104.00) None False True",
            }));
            foreach (var start in area.levelStarts.Where(s => s.level != "Flood/Hard/4"))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, start.level + " has no Flood effect");
                Assert.That(start.props.Any(p => p.key.StartsWith("evacuation_area_basin") || p.key.StartsWith("evacuation_area_dipper")),
                    Is.False, start.level + " shows no basin or dipper");
            }
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.rain + " " + s.wind + " " + s.darkSky;

        // Flood Hard 4 (design H4): its own cast, with no Rain, no Dark Sky and no Floodwater. Its Flood effect has no
        // layer, so the Student is surprised and the Action Bar slides up. Mom sits on the mat at (118,236) facing right,
        // and the basin and the stored dipper stand at the court's edge.
        [Test]
        public void FloodHard4_HasItsOwnCast_WithMomTheBasinAndTheDipper_AndNoFloodLayer()
        {
            var start = FloodStart();
            Assert.That(start, Is.Not.Null, "Flood Hard 4 starts in evacuation_area");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Hard 4 Cast"));
            foreach (var other in area.levelStarts.Where(s => s != start))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "Hard 4 has its own cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts at (224,232) facing right");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.flood, Is.Not.Null, "a Flood \"during\" Level starts the Flood effect");
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"),
                "no Rain, no Wind, no Dark Sky");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), "no Floodwater");
            Assert.That(start.flood.sky, Is.Null, "no Rain or Dark Sky layer");
            Assert.That(start.flood.water, Is.Null, "no Floodwater layer");
            Assert.That(start.flood.warner, Is.Null, "no warning bubble");
            Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, "no Flood layer in the cast");
            Assert.That(start.cast.GetComponentsInChildren<TyphoonLayers>(true), Is.Empty, "no Typhoon layer in the cast");

            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "evacuation_area_basin", "evacuation_area_dipper" }));
            Assert.That(ArtRect(start.props[0].image.rectTransform), Is.EqualTo(BasinRect), "the basin at (293,216)");
            Assert.That(ArtRect(start.props[1].image.rectTransform), Is.EqualTo(DipperRect), "the stored dipper at (298,213)");
            Assert.That(start.props.Select(p => p.image.sprite.name),
                Is.EqualTo(new[] { "evacuation_area_basin", "evacuation_area_dipper" }));
            Assert.That(start.props.All(p => p.gameObject.activeSelf), Is.True, "the basin and the dipper show at the start");

            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Mom 118 -6 Sit False" }), "mom_sit at (118,236) facing right");
            Assert.That(start.grownUps[0].transform.IsChildOf(start.cast.transform), Is.True, "Mom is in the Hard 4 cast");
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(96f, 26f) * Px), "the 96 x 26 bubble fits the line in two lines");
        }

        // The new wash pose: two frames for the boy and the girl, 300 ms each, as in Batch 6's file inventory.
        [Test]
        public void TheStudent_HasTheWashPose_ForTheBoyAndTheGirl()
        {
            var student = area.student;
            Assert.That(student, Is.Not.Null);
            Assert.That(student.boy.For(StudentPose.Wash)?.Select(f => f.name), Is.EqualTo(new[] { "boy_wash_0", "boy_wash_1" }));
            Assert.That(student.girl.For(StudentPose.Wash)?.Select(f => f.name), Is.EqualTo(new[] { "girl_wash_0", "girl_wash_1" }));
            foreach (var f in student.boy.For(StudentPose.Wash).Concat(student.girl.For(StudentPose.Wash)))
                Assert.That(f.rect.size, Is.EqualTo(new Vector2(32f, 50f)), f.name + " is 32 x 50");
            var seconds = (float[])typeof(StudentActor).GetField("FrameSeconds", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            Assert.That(seconds.Length, Is.GreaterThan((int)StudentPose.Wash), "every pose has a frame time");
            Assert.That(seconds[(int)StudentPose.Wash], Is.EqualTo(0.3f), "the wash loops at 300 ms a frame");
        }

        // The Flood Batch 6 table: the Safe walk to the basin, the wash, the walk to Mom, the call and the ending beside
        // her; and three Unsafe stops. Mom stays at her start on every branch.
        [Test]
        public void FloodHard4_ActOuts_FollowTheBatch6Table()
        {
            var safe = area.ActOutFor("wash_feet");
            Assert.That(safe, Is.Not.Null, "wash_feet");
            Assert.That(ActOutFingerprint.Kinds(safe),
                Is.EqualTo("Walk Walk PropHide Pose PropShow Walk Walk Face Pose Say Face Pose"));
            Assert.That(safe.steps.Where(s => s.kind == ActOutStepKind.Walk).Select(s => (s.x, s.y)), Is.EqualTo(new[]
            {
                (BasinWalkX, Height(WashRow)), (WashX, Height(WashRow)), (BackX, Height(CallRow)), (CallX, Height(CallRow)),
            }), "walk to the basin, wash, walk back to Mom on the mat");
            Assert.That(safe.steps[3].pose, Is.EqualTo(StudentPose.Wash));
            Assert.That(safe.steps[3].seconds, Is.GreaterThanOrEqualTo(0.6f), "the wash plays both frames at least once");
            Assert.That(safe.steps[7].faceLeft, Is.True, "the call faces Mom");
            Assert.That(safe.steps[8].pose, Is.EqualTo(StudentPose.Call));
            Assert.That(safe.steps[10].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");

            // The Play stop walks to (357,232) and waits there (user, 2026-12-10): a walk stop pose would walk on the spot.
            foreach (var (key, x, row, kinds, pose) in new[]
            {
                ("wipe_shirt", ShirtX, ShirtRow, "Walk Pose", StudentPose.Crouch),
                ("keep_playing", PlayX, PlayRow, "Walk", StudentPose.Wait),
                ("let_dry", DryX, DryRow, "Walk Pose", StudentPose.Sit),
            })
            {
                var act = area.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(kinds), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(row))), key + " stops at its Batch 6 place");
                if (act.steps.Length > 1) Assert.That(act.steps[1].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((act.steps.Length - 1, pose)), key);
                Assert.That(act.placeReaction, Is.False, key + " shows the Reaction over the Student");
            }
            foreach (var key in new[] { "wipe_shirt", "wash_feet", "keep_playing", "let_dry" })
            {
                var act = area.ActOutFor(key);
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    key + ": Mom stays at her start");
            }
        }

        // The Student holds the dipper while washing: the stored dipper hides just before the wash and shows again just after.
        // No Unsafe Act-out touches the basin or the dipper.
        [Test]
        public void FloodHard4_TheDipperHides_OnlyDuringTheWash()
        {
            var start = FloodStart();
            Assert.That(start, Is.Not.Null);
            var dipper = start.props.SingleOrDefault(p => p.key == "evacuation_area_dipper");
            Assert.That(dipper, Is.Not.Null);
            var safe = area.ActOutFor("wash_feet");
            Assert.That(safe, Is.Not.Null);
            var wash = System.Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Pose && s.pose == StudentPose.Wash);
            Assert.That(wash, Is.GreaterThan(0));
            Assert.That(safe.steps[wash - 1].kind + " " + safe.steps[wash - 1].target?.name, Is.EqualTo("PropHide " + dipper.name));
            Assert.That(safe.steps[wash + 1].kind + " " + safe.steps[wash + 1].target?.name, Is.EqualTo("PropShow " + dipper.name));
            Assert.That(safe.steps.Count(s => s.target != null), Is.EqualTo(2), "only the dipper hides and shows");
            foreach (var key in new[] { "wipe_shirt", "keep_playing", "let_dry" })
                Assert.That(area.ActOutFor(key).steps.Any(s => s.target != null), Is.False, key + " leaves the props alone");
        }

        // One Act-out line, in the Safe Act-out only: the Student calls to Mom once beside her, in the call pose.
        [Test]
        public void FloodHard4_HasOneActOutLine_InTheSafeActOutOnly()
        {
            var safe = area.ActOutFor("wash_feet");
            Assert.That(safe, Is.Not.Null);
            var says = safe.steps.Where(s => s.kind == ActOutStepKind.Say).ToList();
            Assert.That(says.Select(s => (s.grownUp != null ? s.grownUp.kind.ToString() : "Student") + ": " + s.line),
                Is.EqualTo(new[] { "Student: " + MomFeetWet }));
            var say = System.Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Say);
            Assert.That(safe.steps[say - 1].pose, Is.EqualTo(StudentPose.Call), "the line is said in the call pose");
            Assert.That(say, Is.GreaterThan(System.Array.FindIndex(safe.steps, s => s.pose == StudentPose.Wash)),
                "the Student tells Mom after washing");
            foreach (var key in new[] { "wipe_shirt", "keep_playing", "let_dry" })
                Assert.That(area.ActOutFor(key).steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + " has no line");
        }

        // The Happy Reaction at the ending is at (97,154), 96 x 26. It leaves Mom's head in view (the top 20 rows of
        // mom_sit's opaque pixels at (118,236) facing right), stays clear of the Caption and the Hint at 2400 x 1080 and
        // below the crop, and above the Student's frame.
        [Test]
        public void FloodHard4_HappyReaction_LeavesMomsHeadInView()
        {
            var reaction = ReactionAt(area.ActOutFor("wash_feet"), CallX, CallRow);
            Assert.That(reaction, Is.EqualTo(HappyReaction), "the Happy Reaction on Batch 6's rows");
            foreach (var p in HeadPixels("GrownUp/mom_sit_0").Concat(HeadPixels("GrownUp/mom_sit_1")))
                Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False,
                    "the Reaction " + reaction + " covers Mom's head at " + p);
            Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), "the Reaction stays below the 2400 x 1080 crop");
            Assert.That(reaction.Overlaps(Caption2400) || reaction.Overlaps(Hint2400), Is.False,
                "the Reaction " + reaction + " is clear of the Caption and the Hint at 2400 x 1080");
            Assert.That(reaction.yMax, Is.LessThanOrEqualTo(CallRow - 50f), "the Reaction is above the Student's frame");
        }

        // The Unsafe Reactions and the Act-out line's bubble leave Mom's head, the basin and the dipper in view and stay
        // clear of the Caption and the Hint at 2400 x 1080. Nothing that matters is above row 54.
        [Test]
        public void FloodHard4_UnsafeReactionsAndTheCallBubble_LeaveMomTheBasinAndTheDipperInView_AndNothingIsAboveRow54()
        {
            foreach (var (key, x, row) in new[]
            {
                ("wipe_shirt", ShirtX, ShirtRow), ("keep_playing", PlayX, PlayRow), ("let_dry", DryX, DryRow),
                // "Mom, my feet got wet." shows in the start's bubble place, over the Student beside Mom.
                ("call", CallX, CallRow),
            })
            {
                var reaction = ReactionAt(key == "call" ? null : area.ActOutFor(key), x, row);
                Assert.That(reaction.Overlaps(BasinRect) || reaction.Overlaps(DipperRect), Is.False,
                    key + ": the bubble " + reaction + " covers the basin or the dipper");
                foreach (var p in HeadPixels("GrownUp/mom_sit_0"))
                    Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False, key + " covers Mom's head");
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), key + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.Overlaps(Caption2400) || reaction.Overlaps(Hint2400), Is.False,
                    key + ": the bubble " + reaction + " is clear of the Caption and the Hint at 2400 x 1080");
                Assert.That(row - 50f, Is.GreaterThanOrEqualTo(54f), key + ": the Student is below the crop");
            }
            Assert.That(HeadPixels("GrownUp/mom_sit_0").Min(p => p.y), Is.GreaterThanOrEqualTo(54f), "Mom's head is below the crop");
            Assert.That(Mathf.Min(BasinRect.yMin, DipperRect.yMin), Is.GreaterThanOrEqualTo(54f));
            Assert.That(Mathf.Min(StartRow, WashRow, CallRow, ShirtRow, PlayRow, DryRow) - 50f, Is.GreaterThanOrEqualTo(54f));
        }

        // Hard 4 has no Floodwater, so there is no 24-pixel water gap to measure. Instead no hand reaches the basin except in
        // the Safe wash: at every Unsafe stop and every start or ending pose no opaque pixel of the Student is on the basin
        // or the dipper, for the boy and the girl. The wash stands beside the basin with its feet on the slab.
        [Test]
        public void FloodHard4_OnlyTheSafeWash_ReachesTheBasin()
        {
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1 })
            {
                foreach (var (sprite, x, row, left) in new[]
                {
                    (kind + "_idle_" + f, StartX, StartRow, false), (kind + "_surprised_" + f, StartX, StartRow, false),
                    (kind + "_crouch_" + f, ShirtX, ShirtRow, false), (kind + "_wait_" + f, PlayX, PlayRow, false),
                    (kind + "_sit_" + f, DryX, DryRow, false), (kind + "_call_" + f, CallX, CallRow, true),
                    (kind + "_happy_" + f, CallX, CallRow, false), (kind + "_walk_" + f, BasinWalkX, WashRow, false),
                })
                {
                    var (size, pixels) = Opaque(sprite);
                    foreach (var p in Place(pixels, size, x, row, left))
                    {
                        var at = p + new Vector2(0.5f, 0.5f);
                        Assert.That(BasinRect.Contains(at) || DipperRect.Contains(at), Is.False,
                            sprite + " at " + x + "," + row + " touches the basin or the dipper at " + p);
                    }
                }
                var washSprite = kind + "_wash_" + f;
                var (washSize, wash) = Opaque(washSprite);
                var placed = Place(wash, washSize, WashX, WashRow, false);
                Assert.That(placed.Max(p => p.y), Is.EqualTo(WashRow - 1f), washSprite + " stands on the slab");
                Assert.That(placed.Any(p => p.y >= BasinRect.yMax), Is.False, washSprite + " stays above the basin's base");
            }
        }

        // As in Flood Hard 2 and 3: a Reaction is centred on the Student's x plus position.x, and its bottom sits position.y
        // rows above the top of the 50-row Student frame. An Act-out with placeReaction uses its own place.
        Rect ReactionAt(ActOut act, float x, float row)
        {
            var start = FloodStart();
            Assert.That(start, Is.Not.Null, "Flood Hard 4 starts in evacuation_area");
            var position = (act != null && act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            var size = start.reactionSize / Px;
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

        // The opaque pixels of Mom's head (the top 20 rows of her opaque pixels) at her start, facing right. mom_sit has
        // 17 empty rows above her head, so the rows are counted from her first opaque row.
        static IEnumerable<Vector2> HeadPixels(string sprite)
        {
            var (size, all) = Opaque(sprite);
            var top = all.Min(p => p.y);
            return Place(all.Where(p => p.y < top + 20f), size, MomX, MomRow, false);
        }

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float row, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), row - size.y + p.y))
                .ToArray();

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
