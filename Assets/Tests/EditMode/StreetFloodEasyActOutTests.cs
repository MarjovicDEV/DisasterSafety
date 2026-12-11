using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Flood Easy 2 (the wrapper by the canal, "before") adds its Act-outs and its own cast to the Fire street (bg_street),
    /// beside the Fire Hard 6 and Flood Hard 7 casts. These tests open the built Level scene and check that the eight earlier
    /// street Act-outs and both earlier starts stay as they were (see ActOutFingerprint), that Easy 2 follows the Flood
    /// Batch 5 easy-2 table in ArtSource/README-rollout.md (with the idle start and the Reaction place the user chose on
    /// 2026-12-11), that the wrapper follows the Student's hand in every frame, that no Student frame and no wrapper frame
    /// touches the canal grate, and that every Reaction stays clear of the vendor's head, the Student's frame and the
    /// Caption, the Hint and the Pause button at 1920 x 1080 and 2400 x 1080.
    /// </summary>
    public class StreetFloodEasyActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Fire Hard 6 and Flood Hard 7 Act-outs, in the order the builder adds them.
        static readonly string[] EarlierKeys =
        {
            "go_watch", "film_it", "run_inside", "call_911",
            "stay_home_mom", "see_flooded", "play_mud", "pick_things",
        };

        static readonly string[] EasyTwoKeys = { "trash_bin", "throw_canal" };

        // Flood Batch 5's easy-2 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line. The table's start pose is walk; the Student starts idle instead, with the wrapper held, so
        // it does not walk on the spot (user, 2026-12-11).
        const float StartX = 203f, StartRow = 233f, BinWalkX = 260f, BinWalkRow = 234f;
        const float ReachX = 299f, ReachRow = 232f, CanalX = 151f, CanalRow = 216f;

        // The dry canal grate (51 x 13), the covered bin (38 x 35) and the wrapper (8 x 6). At the release only the
        // wrapper's top two rows show, in the bin slot at (312,204).
        static readonly Rect GrateRect = new Rect(92f, 188f, 51f, 13f);
        static readonly Rect BinRect = new Rect(304f, 199f, 38f, 35f);
        static readonly Rect SlotRect = new Rect(312f, 204f, 8f, 6f);

        // The wrapper's top left from the Student sprite's top left, facing right, in each frame (Batch 5; the idle offset
        // is the user's, 2026-12-11). The girl's are the boy's plus 3 on y.
        static readonly Dictionary<StudentPose, Vector2[]> BoyOffsets = new Dictionary<StudentPose, Vector2[]>
        {
            [StudentPose.Idle] = new[] { new Vector2(23f, 31f), new Vector2(23f, 31f) },
            [StudentPose.Walk] = new[] { new Vector2(8f, 32f), new Vector2(13f, 31f), new Vector2(18f, 32f), new Vector2(13f, 31f) },
            [StudentPose.Reach] = new[] { new Vector2(25f, 22f), new Vector2(26f, 21f) },
            [StudentPose.Crouch] = new[] { new Vector2(23f, 42f), new Vector2(23f, 43f) },
        };

        // The girl's hand is 3 rows lower than the boy's in the idle, walk and reach frames, and on the same row in the crouch
        // frames, so her crouch offsets are the boy's (user, 2026-12-11).
        static Vector2[] Offsets(string kind, StudentPose pose) =>
            BoyOffsets[pose].Select(o => kind == "girl" ? o + new Vector2(0f, GirlDrop(pose)) : o).ToArray();

        static float GirlDrop(StudentPose pose) => pose == StudentPose.Crouch ? 0f : 3f;

        // The 67 x 26 bubble: the Safe ending's at (291,151), right of the vendor's head (Batch 5's (266,151) covered it,
        // user, 2026-12-11), and the canal stop's at the Level's place, centred 5 rows above the Student.
        static readonly Rect SafeReaction = new Rect(291f, 151f, 67f, 26f);
        static readonly Rect CanalReaction = new Rect(118f, 135f, 67f, 26f);

        // The vendor's head (hat and face), painted into bg_street.
        static readonly Rect VendorHead = Rect.MinMaxRect(263f, 150f, 289f, 170f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped, and on a 1920 x 1080 screen (as in StreetFloodAfterActOutTests).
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

        LevelStart EasyTwo()
        {
            var start = street.levelStarts.SingleOrDefault(s => s.level == "Flood/Easy/2");
            Assert.That(start, Is.Not.Null, "Flood Easy 2 starts on the street");
            return start;
        }

        LevelProp Prop(string key)
        {
            var prop = EasyTwo().props.SingleOrDefault(p => p.key == key);
            Assert.That(prop, Is.Not.Null, key + " is a Flood Easy 2 prop");
            return prop;
        }

        [Test]
        public void Street_KeepsTheEarlierActOutsFirst_ThenAddsFloodEasy2s()
        {
            var keys = street.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarlierKeys.Length), Is.EqualTo(EarlierKeys));
            Assert.That(keys.Skip(EarlierKeys.Length), Is.EqualTo(EasyTwoKeys));
            Assert.That(street.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/6", "Flood/Hard/7", "Flood/Easy/2" }));
            Assert.That(street.shaker, Is.Null, "the street never shakes");
        }

        // Expected values were read from the Level scene built at commit 6a55747, before Flood Easy 2.
        [TestCase("go_watch", "Walk", "5e27bc42a22e02c4")]
        [TestCase("film_it", "Walk Pose", "637b35e952900300")]
        [TestCase("run_inside", "Run", "2abcc0e68916b0e0")]
        [TestCase("call_911", "Walk Face Pose Say GrownUp GrownUp Say Calm Say Pose", "6a09c6523ad4b03f")]
        [TestCase("stay_home_mom", "Walk Walk Walk Face Pose Pose", "9ffd798c15ca31b7")]
        [TestCase("see_flooded", "Walk Face Pose", "2eba0eba07497159")]
        [TestCase("play_mud", "Walk Face Pose", "cdb1932869be90c8")]
        [TestCase("pick_things", "Walk Face Pose", "907ff1200004e574")]
        public void EarlierStreetActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = street.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Fire Hard 6 and Flood Hard 7 keep their casts, places, props and Grown-ups. Expected values were read from the
        // Level scene built at commit 6a55747.
        [Test]
        public void Street_KeepsTheFireHard6AndFloodHard7Starts()
        {
            var described = street.levelStarts.Where(s => s.level != "Flood/Easy/2").Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Fire/Hard/6 168 -3 Idle False Fire Hard 6 Cast | street_roof_smoke | Dad 126 -4 Idle True"
                + " | (88.00, 8.00) (0.00, 0.00) False | None False False False 0 | ",
                "Flood/Hard/7 212 -3 Idle False Flood Hard 7 Cast | street_mud | Mom 201 47 Idle False"
                + " | (2.00, 20.00) (268.00, 104.00) False | None False False False 0 | ",
            }), string.Join(" || ", described));
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge
            + " | " + s.rain + " " + s.wind + " " + s.darkSky + " " + s.smoke + " " + s.captionShift
            + " | " + string.Join(" ", (s.shownOnlyHere ?? new GameObject[0]).Select(g => g.name));

        // Flood Easy 2 ("before", design E2): its own cast, inactive until the Level starts, with the dry grate and the
        // covered bin, and the wrapper in the bin slot hidden. No Flood effect, no Rain, no Dark Sky, no Floodwater and no
        // Grown-up. The Student starts idle at (203,233) facing right, holding the wrapper, which is built in the shared
        // Student's hand and shows only in Easy 2.
        [Test]
        public void FloodEasy2_HasItsOwnCast_WithTheGrateTheBinAndTheWrapper()
        {
            var start = EasyTwo();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Easy 2 Cast"));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in street.levelStarts.Where(s => s != start))
            {
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "the Flood Easy 2 cast is its own cast");
                Assert.That(start.cast.transform.IsChildOf(other.cast.transform), Is.False, "not inside " + other.level);
                Assert.That(other.cast.transform.IsChildOf(start.cast.transform), Is.False);
            }
            // Drawn after the other two casts and before the Student, so their drawing order is unchanged.
            var casts = street.levelStarts.Select(s => s.cast.transform.GetSiblingIndex()).ToArray();
            Assert.That(casts, Is.Ordered.Ascending, "Fire Hard 6, Flood Hard 7, then Flood Easy 2");
            Assert.That(start.cast.transform.parent, Is.SameAs(street.student.transform.parent));
            Assert.That(start.cast.transform.GetSiblingIndex(), Is.LessThan(street.student.transform.GetSiblingIndex()));

            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts idle at (203,233) facing right");
            Assert.That(start.flood, Is.Null, "no Flood effect");
            Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty);
            Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, "no Floodwater");
            Assert.That(start.fire, Is.Null);
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.arrival, Is.Null);
            Assert.That(start.captionShift, Is.EqualTo(0f));
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky + " " + start.floodwater,
                Is.EqualTo("None False False None"), "daylight, Rain off");
            Assert.That(start.grownUps, Is.Empty, "no Grown-up");

            Assert.That(start.props.Select(p => p.key),
                Is.EqualTo(new[] { "street_canal_grate", "street_trash_bin", "street_wrapper", "street_wrapper_slot" }));
            foreach (var (key, sprite, rect) in new[]
            {
                ("street_canal_grate", "street_canal_grate", GrateRect), ("street_trash_bin", "street_trash_bin", BinRect),
                ("street_wrapper_slot", "street_wrapper", SlotRect),
            })
            {
                var prop = Prop(key);
                Assert.That(prop.transform.IsChildOf(start.cast.transform), Is.True, key + " is in the cast");
                Assert.That(prop.image.sprite.name, Is.EqualTo(sprite), key);
                Assert.That(ArtRect((RectTransform)prop.transform), Is.EqualTo(rect), key);
            }
            Assert.That(Prop("street_canal_grate").gameObject.activeSelf && Prop("street_trash_bin").gameObject.activeSelf, Is.True);

            // The wrapper in the slot shows only its top two rows: the picture filled from the top to 2/6. It starts hidden.
            var slot = Prop("street_wrapper_slot");
            Assert.That(slot.gameObject.activeSelf, Is.False, "the wrapper is not in the slot at the start");
            Assert.That(slot.image.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(slot.image.fillMethod, Is.EqualTo(Image.FillMethod.Vertical));
            Assert.That(slot.image.fillOrigin, Is.EqualTo((int)Image.OriginVertical.Top));
            Assert.That(slot.image.fillAmount, Is.EqualTo(2f / 6f).Within(1e-4f), "the top two of six rows");
            Assert.That(slot.transform.GetSiblingIndex(), Is.GreaterThan(Prop("street_trash_bin").transform.GetSiblingIndex()),
                "drawn over the bin");

            var wrapper = Prop("street_wrapper");
            Assert.That(wrapper.image.sprite.name, Is.EqualTo("street_wrapper"));
            Assert.That(wrapper.transform.parent, Is.SameAs(street.student.Hands), "the wrapper starts in the Student's hand");
            Assert.That(wrapper.gameObject.activeSelf, Is.False, "built hidden, so no other street Level shows it");
            Assert.That(start.shownOnlyHere, Does.Contain(wrapper.gameObject), "it shows only in Flood Easy 2");
            Assert.That(((RectTransform)wrapper.transform).sizeDelta, Is.EqualTo(new Vector2(8f, 6f) * Px));
            foreach (var other in street.levelStarts.Where(s => s != start))
            {
                Assert.That(other.props.Intersect(start.props), Is.Empty, other.level + " shares no Flood Easy 2 prop");
                Assert.That(other.shownOnlyHere ?? new GameObject[0], Has.No.Member(wrapper.gameObject), other.level);
            }

            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(67f, 26f) * Px), "Batch 5's 67 x 26 bubble");
            Assert.That(start.reactionPosition, Is.EqualTo(new Vector2(0.5f, 5f) * Px), "centred 5 rows above the Student");
        }

        // The wrapper follows the Student's hand in each idle, walk, reach and crouch frame, for the boy and the girl. Its
        // grip is its top left, so the hand points are the Batch 5 offsets.
        [TestCase("boy", StudentPose.Idle)]
        [TestCase("boy", StudentPose.Walk)]
        [TestCase("boy", StudentPose.Reach)]
        [TestCase("boy", StudentPose.Crouch)]
        [TestCase("girl", StudentPose.Idle)]
        [TestCase("girl", StudentPose.Walk)]
        [TestCase("girl", StudentPose.Reach)]
        [TestCase("girl", StudentPose.Crouch)]
        public void FloodEasy2_WrapperFollowsTheHand_InEveryFrame(string kind, StudentPose pose)
        {
            var wrapper = Prop("street_wrapper");
            Assert.That(wrapper.grip, Is.EqualTo(Vector2.zero), "the grip is the wrapper's top left");
            Assert.That(wrapper.HasWalkGrips, Is.False, "the wrapper uses its pose hands, not the walk grips");
            var hands = (wrapper.poseHands ?? new PoseHands[0]).SingleOrDefault(h => h.pose == pose);
            Assert.That(hands, Is.Not.Null, pose + " has hands");
            var list = kind == "girl" && hands.girl.Length > 0 ? hands.girl : hands.boy;
            Assert.That(list, Is.EqualTo(Offsets(kind, pose)), kind + " " + pose);
        }

        // Placing the wrapper on the hand: top left at the offset, facing right. The body mirrors when the Student faces
        // left, so the whole composite mirrors with it.
        [Test]
        public void FloodEasy2_WrapperOnTheHand_SitsAtTheOffset_AndMirrorsWithTheBody()
        {
            var wrapper = Prop("street_wrapper");
            var rect = (RectTransform)wrapper.transform;
            var saved = rect.anchoredPosition;
            try
            {
                foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
                foreach (var pose in BoyOffsets.Keys)
                {
                    var expected = Offsets(kind == StudentKind.Girl ? "girl" : "boy", pose);
                    for (var f = 0; f < expected.Length; f++)
                    {
                        wrapper.FollowHand(kind, pose, f, 50f, Px);
                        var topLeft = new Vector2(rect.anchoredPosition.x / Px, 50f - (rect.anchoredPosition.y / Px + 6f));
                        Assert.That(topLeft, Is.EqualTo(expected[f]), kind + " " + pose + " " + f);
                    }
                }
                Assert.That(rect.pivot, Is.EqualTo(Vector2.zero));
                Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero), "placed from the body's lower left, which mirrors");
            }
            finally
            {
                rect.anchoredPosition = saved;
            }
        }

        // The Batch 5 easy-2 table. Safe: walk to (260,234), then to the bin slot (299,232), face right, reach, the wrapper
        // leaves the hand and shows its top two rows in the slot, then hides, and the Student is happy. Canal: walk to
        // (151,216), face left and crouch, the wrapper still in hand. Nothing goes into the canal, and there is no line.
        [Test]
        public void FloodEasy2_ActOuts_FollowTheBatch5Table()
        {
            var wrapper = Prop("street_wrapper").gameObject;
            var slot = Prop("street_wrapper_slot").gameObject;
            var safe = street.ActOutFor("trash_bin");
            Assert.That(safe, Is.Not.Null, "trash_bin");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Face Pose PropHide PropShow Wait PropHide Pose"));
            Assert.That((safe.steps[0].x, safe.steps[0].y), Is.EqualTo((BinWalkX, Height(BinWalkRow))), "walk to the bin");
            Assert.That((safe.steps[1].x, safe.steps[1].y), Is.EqualTo((ReachX, Height(ReachRow))), "to the bin slot");
            Assert.That(safe.steps[2].faceLeft, Is.False);
            Assert.That(safe.steps[3].pose, Is.EqualTo(StudentPose.Reach));
            Assert.That(safe.steps[3].seconds, Is.GreaterThan(0f), "reaches a moment before letting go");
            Assert.That(safe.steps[4].target, Is.SameAs(wrapper), "the wrapper leaves the hand");
            Assert.That(safe.steps[5].target, Is.SameAs(slot), "its top two rows show in the slot");
            Assert.That(safe.steps[6].seconds, Is.GreaterThan(0f));
            Assert.That(safe.steps[7].target, Is.SameAs(slot), "then it is gone into the bin");
            Assert.That(safe.steps[8].pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0));
            Assert.That(safe.placeReaction, Is.True, "the Happy Reaction sits right of the vendor's head");

            var canal = street.ActOutFor("throw_canal");
            Assert.That(canal, Is.Not.Null, "throw_canal");
            Assert.That(ActOutFingerprint.Kinds(canal), Is.EqualTo("Walk Face Pose"));
            Assert.That((canal.steps[0].x, canal.steps[0].y), Is.EqualTo((CanalX, Height(CanalRow))), "the canal stop");
            Assert.That(canal.steps[1].faceLeft, Is.True, "faces the canal, left");
            Assert.That(canal.steps[2].pose, Is.EqualTo(StudentPose.Crouch));
            Assert.That((canal.stopAfter, canal.stopPose), Is.EqualTo((2, StudentPose.Crouch)));
            Assert.That(canal.placeReaction, Is.False, "the Level's place");
            Assert.That(canal.steps.Any(s => s.target != null || s.grownUp != null), Is.False, "the wrapper stays in hand");

            foreach (var key in EasyTwoKeys)
                Assert.That(street.ActOutFor(key).steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + ": no Act-out line");
        }

        // Nothing touches the canal grate. Every Student stands on the near pavement, at least 8 rows in front of the
        // grate's bottom opaque row (199), so the crouching head drawn over the grate's right end at the canal stop (rows 187 to
        // 197) is in front of it, not on it. In every stop and every walk frame (at every art pixel along each walk, facing
        // the way it goes), the wrapper and every Student pixel below the grate's bottom row (the hands, the knees and the
        // feet) keep at least 2 art pixels from the grate's opaque pixels. The wrapper's top two rows at the release sit
        // inside the bin.
        [Test]
        public void FloodEasy2_NoHandAndNoWrapperFrame_TouchesTheCanalGrate()
        {
            var grate = Opaque("Level/v2/street_canal_grate").pixels.Select(p => p + GrateRect.position).ToArray();
            var grateBottom = grate.Max(p => p.y);
            Assert.That(grateBottom, Is.EqualTo(199f), "the grate's bottom opaque row");
            var wrapper = Opaque("Level/v2/street_wrapper");
            foreach (var row in new[] { StartRow, BinWalkRow, ReachRow, CanalRow })
                Assert.That(row - 1f, Is.GreaterThanOrEqualTo(grateBottom + 8f), "every foot row is on the near pavement");

            (float wrapperGap, float lowGap) Gaps(string kind, StudentPose pose, int f, float x, float row, bool left, bool holding)
            {
                var body = Composite(kind, pose, f, x, row, left).Where(p => p.y > grateBottom).ToArray();
                var lowGap = body.Length == 0 ? float.MaxValue : Gap(body, grate);
                var wrapperGap = holding ? Gap(Held(kind, pose, f, x, row, left, wrapper), grate) : float.MaxValue;
                return (wrapperGap, lowGap);
            }

            foreach (var kind in new[] { "boy", "girl" })
            {
                var stops = new[]
                {
                    ("start", StudentPose.Idle, StartX, StartRow, false, true),
                    ("reach", StudentPose.Reach, ReachX, ReachRow, false, true),
                    ("ending", StudentPose.Happy, ReachX, ReachRow, false, false),
                    ("canal", StudentPose.Crouch, CanalX, CanalRow, true, true),
                };
                foreach (var (name, pose, x, row, left, holding) in stops)
                foreach (var f in new[] { 0, 1 })
                {
                    var (toWrapper, toLow) = Gaps(kind, pose, f, x, row, left, holding);
                    TestContext.WriteLine(kind + " " + name + " " + f + ": wrapper " + toWrapper + ", hands and feet " + toLow);
                    Assert.That(toWrapper, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " " + f + ": the wrapper touches the grate");
                    Assert.That(toLow, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " " + f + ": a hand or a foot touches the grate");
                }
                foreach (var (name, points) in new[]
                {
                    ("safe walk", new[] { new Vector2(StartX, StartRow), new Vector2(BinWalkX, BinWalkRow), new Vector2(ReachX, ReachRow) }),
                    ("canal walk", new[] { new Vector2(StartX, StartRow), new Vector2(CanalX, CanalRow) }),
                })
                {
                    var leastWrapper = float.MaxValue;
                    var leastLow = float.MaxValue;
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
                                var (toWrapper, toLow) = Gaps(kind, StudentPose.Walk, f, at.x, at.y, to.x < from.x, true);
                                leastWrapper = Mathf.Min(leastWrapper, toWrapper);
                                leastLow = Mathf.Min(leastLow, toLow);
                            }
                        }
                    }
                    TestContext.WriteLine(kind + " " + name + ": wrapper " + leastWrapper + ", hands and feet " + leastLow);
                    Assert.That(leastWrapper, Is.GreaterThanOrEqualTo(2f), kind + " " + name + ": the wrapper touches the grate");
                    Assert.That(leastLow, Is.GreaterThanOrEqualTo(2f), kind + " " + name + ": a hand or a foot touches the grate");
                }
            }
            var inSlot = wrapper.pixels.Where(p => p.y < 2f).Select(p => p + SlotRect.position).ToArray();
            Assert.That(inSlot, Is.Not.Empty);
            Assert.That(inSlot.All(p => BinRect.Contains(p)), Is.True, "the top two rows show over the bin");
        }

        // The Happy Reaction at the ending and the canal stop's Reaction stay on screen and below the 2400 x 1080 crop,
        // clear of the Caption, the Hint and the Pause button at 2400 x 1080 and 1920 x 1080, of the vendor's head, of the
        // grate and the bin, and of the Student's frame.
        [Test]
        public void FloodEasy2_Reactions_ClearTheVendorTheCaptionHintAndPause_AndTheStudent()
        {
            var start = EasyTwo();
            Assert.That(ReactionAt(start, street.ActOutFor("trash_bin"), ReachX, ReachRow), Is.EqualTo(SafeReaction), "the Happy Reaction");
            Assert.That(ReactionAt(start, street.ActOutFor("throw_canal"), CanalX, CanalRow), Is.EqualTo(CanalReaction), "the canal Reaction");
            foreach (var (name, reaction, x, row) in new[]
            {
                ("trash_bin", SafeReaction, ReachX, ReachRow), ("throw_canal", CanalReaction, CanalX, CanalRow),
            })
            {
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                foreach (var ui in new[] { Caption2400, Hint2400, Pause2400, Caption1920, Hint1920, Pause1920 })
                    Assert.That(reaction.Overlaps(ui), Is.False, name + ": the bubble " + reaction + " covers " + ui);
                foreach (var thing in new[] { VendorHead, GrateRect, BinRect })
                    Assert.That(reaction.Overlaps(thing), Is.False, name + ": the bubble " + reaction + " covers " + thing);
                var frame = new Rect(x - 16f, row - 50f, 32f, 50f);
                Assert.That(reaction.Overlaps(frame), Is.False, name + ": the bubble covers the Student's frame " + frame);
            }
        }

        // Every Easy 2 place is at row 234 or above, so the feet show whole at 2400 x 1080 (art rows about 24 to 236).
        [Test]
        public void FloodEasy2_EveryPlace_ShowsWholeAt2400()
        {
            foreach (var row in new[] { StartRow, BinWalkRow, ReachRow, CanalRow })
                Assert.That(row, Is.LessThanOrEqualTo(234f));
        }

        // A Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows above the top of the
        // 50-row Student frame. An Act-out with placeReaction uses its own place.
        static Rect ReactionAt(LevelStart start, ActOut act, float x, float row)
        {
            var position = (act != null && act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            var size = (start.reactionSize == Vector2.zero ? new Vector2(340f, 104f) : start.reactionSize) / Px;
            return new Rect(x + position.x - size.x * 0.5f, row - 50f - position.y - size.y, size.x, size.y);
        }

        // A Student frame's pixels, mirrored when facing left, placed with its feet at (x, row). Held() places the wrapper.
        static Vector2[] Composite(string kind, StudentPose pose, int f, float x, float row, bool left)
        {
            var name = pose.ToString().ToLowerInvariant();
            var sprite = Opaque("Student/" + kind + "_" + name + "_" + f);
            return sprite.pixels.Select(p => new Vector2(
                x - sprite.size.x * 0.5f + (left ? sprite.size.x - 1f - p.x : p.x), row - sprite.size.y + p.y)).ToArray();
        }

        // Only the wrapper's pixels, at its offset in the frame, mirrored with the frame when facing left.
        static Vector2[] Held(string kind, StudentPose pose, int f, float x, float row, bool left,
            (Vector2 size, Vector2[] pixels) held)
        {
            var offsets = Offsets(kind, pose);
            var offset = offsets[f % offsets.Length];
            return held.pixels.Select(p => p + offset).Select(p => new Vector2(
                x - 16f + (left ? 31f - p.x : p.x), row - 50f + p.y)).ToArray();
        }

        // An image's rectangle in art pixels from the upper left of the 480 x 270 scene.
        static Rect ArtRect(RectTransform r)
        {
            var size = r.sizeDelta / Px;
            var left = r.anchoredPosition.x / Px - r.pivot.x * size.x;
            var top = 270f - (r.anchoredPosition.y / Px + (1f - r.pivot.y) * size.y);
            return new Rect(left, top, size.x, size.y);
        }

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
