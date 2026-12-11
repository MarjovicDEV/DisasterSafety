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
    /// Flood Easy 3 (rainwater in a can and a tire, "after") adds its Act-outs, its own cast with Flood's own Dad, and a
    /// front layer with the can and the tire to the yard. These tests open the built Level scene and check that the
    /// thirteen earlier yard Act-outs and the four earlier starts stay as they were (see ActOutFingerprint), that Easy 3
    /// follows the Flood Batch 5 easy-3 table in ArtSource/README-rollout.md (with the stand and ending at (228,232) and
    /// the can and tire drawn in front, user, 2026-12-11), that no Unsafe stop and no stand touches the rainwater, and that
    /// every Reaction stays clear of Dad's head, the Student's frame and the Caption, the Hint and the Pause button at
    /// 1920 x 1080 and 2400 x 1080.
    /// </summary>
    public class YardFloodEasyActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Fire Hard 4, Typhoon Easy 2, Typhoon Hard 7 and Flood Normal 1 Act-outs, in the order the builder adds them.
        static readonly string[] EarlierKeys =
        {
            "run_help", "stop_drop_roll", "beat_hands", "wave_arms",
            "bring_inside", "play_ball",
            "stay_mom", "roof_sheet", "enter_shed", "sweep_glass",
            "leave_ball", "wade_ball", "splash_water",
        };

        static readonly string[] EasyThreeKeys = { "leave_water", "tip_water" };

        // Flood Batch 5's easy-3 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line. Batch 5's stand and ending (208,232) put the feet on the tipped can and its spill, so they
        // are at (228,232) (user, 2026-12-11).
        const float StartX = 142f, StartRow = 233f, ToCanX = 174f, CrouchX = 187f, StandX = 228f, WaitX = 235f, Row = 232f;
        const float DadX = 291f, DadRow = 232f;

        // The upright can (12 x 14) and the tipped can (25 x 13), the full tire (31 x 17) and the tire on its edge (41 x 30).
        static readonly Rect CanFullRect = new Rect(193f, 220f, 12f, 14f);
        static readonly Rect CanTippedRect = new Rect(193f, 222f, 25f, 13f);
        static readonly Rect TireFullRect = new Rect(302f, 217f, 31f, 17f);
        static readonly Rect TireTippedRect = new Rect(302f, 203f, 41f, 30f);

        // The 67 x 26 bubble centred 5 rows above the Student: at the ending (228,232) its top left is (195,151), and at
        // the Leave it stop (235,232) it is (202,151).
        static readonly Rect SafeReaction = new Rect(195f, 151f, 67f, 26f);
        static readonly Rect LeaveReaction = new Rect(202f, 151f, 67f, 26f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped, and on a 1920 x 1080 screen (as in YardFloodActOutTests).
        static readonly Rect Caption2400 = Rect.MinMaxRect(99f, 0f, 381f, 117f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(210f, 118f, 270f, 140f);
        static readonly Rect Pause2400 = Rect.MinMaxRect(445f, 0f, 473f, 85f);
        static readonly Rect Caption1920 = Rect.MinMaxRect(99f, 0f, 381f, 65f);
        static readonly Rect Hint1920 = Rect.MinMaxRect(210f, 72f, 270f, 92f);
        static readonly Rect Pause1920 = Rect.MinMaxRect(445f, 0f, 473f, 35f);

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

        static float Height(float row) => 230f - row;

        LevelStart EasyThree()
        {
            var start = yard.levelStarts.SingleOrDefault(s => s.level == "Flood/Easy/3");
            Assert.That(start, Is.Not.Null, "Flood Easy 3 starts in the yard");
            return start;
        }

        LevelProp Prop(string key)
        {
            var prop = EasyThree().props.SingleOrDefault(p => p.key == key);
            Assert.That(prop, Is.Not.Null, key + " is a Flood Easy 3 prop");
            return prop;
        }

        GrownUpActor Dad() => EasyThree().grownUps.Single();

        [Test]
        public void Yard_KeepsTheEarlierActOutsFirst_ThenAddsFloodEasy3s()
        {
            var keys = yard.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarlierKeys.Length), Is.EqualTo(EarlierKeys));
            Assert.That(keys.Skip(EarlierKeys.Length), Is.EqualTo(EasyThreeKeys));
            Assert.That(yard.levelStarts.Select(s => s.level),
                Is.EqualTo(new[] { "Fire/Hard/4", "Typhoon/Easy/2", "Typhoon/Hard/7", "Flood/Normal/1", "Flood/Easy/3" }));
            Assert.That(yard.shaker, Is.Null, "the yard never shakes");
        }

        // Expected values were read from the Level scene built at commit 6a55747, before Flood Easy 3.
        [TestCase("run_help", "Run", "2b2cf106137ddb82")]
        [TestCase("stop_drop_roll", "StopDropRoll Pose", "299833d6ce2664f6")]
        [TestCase("beat_hands", "Pose", "930c70e25ebd0902")]
        [TestCase("wave_arms", "Pose", "10b4497645ce768d")]
        [TestCase("bring_inside", "Walk Pose PropPickUp Carry Pose PropPlace Pose GrownUp GrownUp PropHide GrownUp PropPlace GrownUp Pose", "b8993f8f16c2d8fa")]
        [TestCase("play_ball", "Walk", "3346508a57f4491d")]
        [TestCase("stay_mom", "Walk Face GrownUp GrownUp GrownUp Pose", "b6d4b5fd603a6c8e")]
        [TestCase("roof_sheet", "Walk", "0d603d92d983a48a")]
        [TestCase("enter_shed", "Walk", "185c271f2fc597be")]
        [TestCase("sweep_glass", "Walk", "4a4bd569a5c25b5f")]
        [TestCase("leave_ball", "Walk Face Pose Say Pose GrownUp GrownUp Wait Face Pose", "05840f7eac7f7c86")]
        [TestCase("wade_ball", "Walk Face Pose", "6447bfb13809966a")]
        [TestCase("splash_water", "FastWalk Face Pose", "f1c1879edd8227e6")]
        public void EarlierYardActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = yard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Fire Hard 4, Typhoon Easy 2, Typhoon Hard 7 and Flood Normal 1 keep their casts, places, props and Grown-ups.
        // Expected values were read from the Level scene built at commit 6a55747.
        [Test]
        public void Yard_KeepsTheEarlierStarts()
        {
            var described = yard.levelStarts.Where(s => s.level != "Flood/Easy/3").Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Fire/Hard/4 181 0 Surprised False Fire Hard 4 Cast | yard_siga sleeve_flame |  | (0.00, 8.00) (0.00, 0.00) False"
                + " | None False False None | sleeve_flame",
                "Typhoon/Easy/2 180 0 Idle False Typhoon Easy 2 Cast"
                + " | typhoon_yard_rope typhoon_yard_ball typhoon_yard_chair typhoon_yard_pail | Dad 403 17 Kneel False"
                + " | (48.00, 8.00) (0.00, 0.00) False | None True True None | ",
                "Typhoon/Hard/7 154 0 Idle False Typhoon Hard 7 Cast"
                + " | typhoon_yard_shed typhoon_yard_broom typhoon_yard_roof_sheet typhoon_yard_glass"
                + " | Mom 94 5 Idle False Dad 191 22 Idle False | (0.00, 80.00) (268.00, 104.00) False | None False False None | ",
                "Flood/Normal/1 135 -1 Idle False Flood Normal 1 Cast |  | Mom -18 4 Idle False"
                + " | (82.00, 20.00) (268.00, 104.00) False | Heavy False True Still | ",
            }), string.Join(" || ", described));
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge
            + " | " + s.rain + " " + s.wind + " " + s.darkSky + " " + s.floodwater
            + " | " + string.Join(" ", (s.shownOnlyHere ?? new GameObject[0]).Select(g => g.name));

        // Flood Easy 3 ("after", design E3): its own cast, inactive until the Level starts, with Flood's own Dad at
        // (291,232) facing right, and a front layer shown only in Easy 3 with the full can and the full tire (and their
        // drained states hidden), drawn after the Student so the Student passes behind the can. No Flood effect, no Rain,
        // no Dark Sky and no Floodwater. The Student starts idle at (142,233) facing right.
        [Test]
        public void FloodEasy3_HasItsOwnCast_WithDad_AndTheCanAndTireInFront()
        {
            var start = EasyThree();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Easy 3 Cast"));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in yard.levelStarts.Where(s => s != start))
            {
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "the Flood Easy 3 cast is its own cast");
                Assert.That(start.cast.transform.IsChildOf(other.cast.transform), Is.False, "not inside " + other.level);
            }
            Assert.That(start.cast.transform.GetSiblingIndex(), Is.LessThan(yard.student.transform.GetSiblingIndex()));
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts idle at (142,233) facing right");
            Assert.That(start.flood, Is.Null, "no Flood effect");
            Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty);
            Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, "no Floodwater");
            Assert.That(start.fire, Is.Null);
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.arrival, Is.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky + " " + start.floodwater,
                Is.EqualTo("None False False None"), "daylight, Rain off");

            var dad = Dad();
            Assert.That(dad.kind, Is.EqualTo(GrownUpKind.Dad));
            Assert.That(dad.transform.IsChildOf(start.cast.transform), Is.True, "Flood has its own Dad");
            Assert.That((dad.startX, dad.startY, dad.startPose, dad.startFacingLeft),
                Is.EqualTo((DadX, Height(DadRow), GrownUpPose.Idle, false)), "Dad at (291,232), standing, facing right");
            Assert.That(dad.frames.idle.Select(f => f.name), Is.EqualTo(new[] { "dad_idle_0", "dad_idle_1" }));
            Assert.That(dad.frames.kneel.Select(f => f.name), Is.EqualTo(new[] { "dad_kneel_0", "dad_kneel_1" }));
            foreach (var other in yard.levelStarts.Where(s => s != start))
                Assert.That(other.grownUps.Contains(dad), Is.False, other.level + " shares no Grown-up with Flood Easy 3");

            Assert.That(start.props.Select(p => p.key),
                Is.EqualTo(new[] { "yard_can_water", "yard_can_tipped", "yard_tire_water", "yard_tire_tipped" }));
            var front = Prop("yard_can_water").transform.parent;
            Assert.That(front.name, Is.EqualTo("Flood Easy 3 Front"));
            Assert.That(front.gameObject.activeSelf, Is.False, "built hidden, so no other yard Level shows it");
            Assert.That(start.shownOnlyHere, Does.Contain(front.gameObject), "it shows only in Flood Easy 3");
            Assert.That(front.parent, Is.SameAs(yard.student.transform.parent));
            Assert.That(front.GetSiblingIndex(), Is.GreaterThan(yard.student.transform.GetSiblingIndex()),
                "the can and the tire are drawn in front of the Student");
            foreach (var (key, rect, visible) in new[]
            {
                ("yard_can_water", CanFullRect, true), ("yard_can_tipped", CanTippedRect, false),
                ("yard_tire_water", TireFullRect, true), ("yard_tire_tipped", TireTippedRect, false),
            })
            {
                var prop = Prop(key);
                Assert.That(prop.transform.parent, Is.SameAs(front), key + " is in the front layer");
                Assert.That(prop.image.sprite.name, Is.EqualTo(key), key);
                Assert.That(ArtRect((RectTransform)prop.transform), Is.EqualTo(rect), key);
                Assert.That(prop.gameObject.activeSelf, Is.EqualTo(visible), key + (visible ? " shows" : " is hidden") + " at the start");
            }
            foreach (var other in yard.levelStarts.Where(s => s != start))
            {
                Assert.That(other.props.Intersect(start.props), Is.Empty, other.level + " shares no Flood Easy 3 prop");
                Assert.That(other.shownOnlyHere ?? new GameObject[0], Has.No.Member(front.gameObject), other.level);
            }

            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(67f, 26f) * Px), "Batch 5's 67 x 26 bubble");
            Assert.That(start.reactionPosition, Is.EqualTo(new Vector2(0.5f, 5f) * Px), "centred 5 rows above the Student");
        }

        // The Batch 5 easy-3 table, with the stand at (228,232). Safe: walk to (174,232), to (187,232) beside the can, face
        // right and crouch, the can tips, walk to (228,232), face right and stand while Dad kneels before the tire turns
        // on its edge, then the Student is happy. Leave it: walk past the full can to (235,232), face right and wait. There
        // is no Act-out line.
        [Test]
        public void FloodEasy3_ActOuts_FollowTheBatch5Table()
        {
            var safe = yard.ActOutFor("tip_water");
            Assert.That(safe, Is.Not.Null, "tip_water");
            Assert.That(ActOutFingerprint.Kinds(safe),
                Is.EqualTo("Walk Walk Face Pose PropHide PropShow Wait Walk Face Pose GrownUp PropHide PropShow Wait Pose"));
            Assert.That((safe.steps[0].x, safe.steps[0].y), Is.EqualTo((ToCanX, Height(Row))), "walk to the can");
            Assert.That((safe.steps[1].x, safe.steps[1].y), Is.EqualTo((CrouchX, Height(Row))), "beside the can");
            Assert.That(safe.steps[2].faceLeft, Is.False);
            Assert.That((safe.steps[3].pose, safe.steps[3].seconds > 0f), Is.EqualTo((StudentPose.Crouch, true)));
            Assert.That(safe.steps[4].target, Is.SameAs(Prop("yard_can_water").gameObject), "the full can goes");
            Assert.That(safe.steps[5].target, Is.SameAs(Prop("yard_can_tipped").gameObject), "the tipped can shows");
            Assert.That((safe.steps[7].x, safe.steps[7].y), Is.EqualTo((StandX, Height(Row))), "the stand at (228,232)");
            Assert.That(safe.steps[8].faceLeft, Is.False);
            Assert.That(safe.steps[9].pose, Is.EqualTo(StudentPose.Idle));
            Assert.That(safe.steps[10].grownUp, Is.SameAs(Dad()));
            Assert.That((safe.steps[10].grownUpAction, safe.steps[10].grownUpPose), Is.EqualTo((GrownUpAction.Pose, GrownUpPose.Kneel)),
                "Dad kneels before the tire changes");
            Assert.That(safe.steps[11].target, Is.SameAs(Prop("yard_tire_water").gameObject));
            Assert.That(safe.steps[12].target, Is.SameAs(Prop("yard_tire_tipped").gameObject), "the tire on its edge");
            Assert.That(safe.steps[14].pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0));
            Assert.That(safe.placeReaction, Is.False, "the Level's place");
            Assert.That(safe.steps.Count(s => s.kind == ActOutStepKind.GrownUp), Is.EqualTo(1), "Dad kneels in place, never walks");

            var leave = yard.ActOutFor("leave_water");
            Assert.That(leave, Is.Not.Null, "leave_water");
            Assert.That(ActOutFingerprint.Kinds(leave), Is.EqualTo("Walk Face Pose"));
            Assert.That((leave.steps[0].x, leave.steps[0].y), Is.EqualTo((WaitX, Height(Row))), "past the full can");
            Assert.That(leave.steps[1].faceLeft, Is.False);
            Assert.That(leave.steps[2].pose, Is.EqualTo(StudentPose.Wait));
            Assert.That((leave.stopAfter, leave.stopPose), Is.EqualTo((2, StudentPose.Wait)));
            Assert.That(leave.placeReaction, Is.False);
            Assert.That(leave.steps.Any(s => s.target != null || s.grownUp != null), Is.False, "Leave it touches nothing");

            foreach (var key in EasyThreeKeys)
                Assert.That(yard.ActOutFor(key).steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + ": no Act-out line");
        }

        // The start, the stand, the ending and the Leave it stop keep at least 2 art pixels (one clear pixel) from every
        // opaque pixel of the can and the tire in the state they are in there, and from Dad: the Student never stands in
        // the rainwater or its spill. Only the Safe crouch's palm meets the can, as it tips.
        [Test]
        public void FloodEasy3_Stops_KeepClearOfTheCanTheTireAndDad()
        {
            var canFull = Placed("Level/v2/yard_can_water", CanFullRect);
            var canTipped = Placed("Level/v2/yard_can_tipped", CanTippedRect);
            var tireFull = Placed("Level/v2/yard_tire_water", TireFullRect);
            var tireTipped = Placed("Level/v2/yard_tire_tipped", TireTippedRect);
            var dad = Place(Opaque("GrownUp/dad_idle_0"), DadX, DadRow, false)
                .Concat(Place(Opaque("GrownUp/dad_kneel_1"), DadX, DadRow, false)).ToArray();
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                foreach (var (name, pose, x, things) in new[]
                {
                    ("start", "idle", StartX, canFull.Concat(tireFull).ToArray()),
                    ("stand", "idle", StandX, canTipped.Concat(tireTipped).ToArray()),
                    ("ending", "happy", StandX, canTipped.Concat(tireTipped).ToArray()),
                    ("leave", "wait", WaitX, canFull.Concat(tireFull).ToArray()),
                })
                foreach (var f in new[] { 0, 1 })
                {
                    var row = name == "start" ? StartRow : Row;
                    var placed = Place(Opaque(kind + "_" + pose + "_" + f), x, row, false);
                    var gap = Gap(placed, things);
                    var toDad = Gap(placed, dad);
                    TestContext.WriteLine(kind + " " + name + " " + f + ": can and tire " + gap + ", Dad " + toDad);
                    Assert.That(gap, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " " + f + " touches the can or the tire");
                    Assert.That(toDad, Is.GreaterThanOrEqualTo(2f), kind + " " + name + " " + f + " touches Dad");
                }
            }
        }

        // The Happy Reaction at the ending and the Leave it Reaction stay on screen and below the 2400 x 1080 crop, clear of
        // the Caption, the Hint and the Pause button at 2400 x 1080 and 1920 x 1080, of Dad's head (standing and kneeling),
        // and of the Student's frame.
        [Test]
        public void FloodEasy3_Reactions_ClearDadsHead_TheCaptionHintAndPause_AndTheStudent()
        {
            var start = EasyThree();
            Assert.That(ReactionAt(start, yard.ActOutFor("tip_water"), StandX, Row), Is.EqualTo(SafeReaction), "the Happy Reaction");
            Assert.That(ReactionAt(start, yard.ActOutFor("leave_water"), WaitX, Row), Is.EqualTo(LeaveReaction), "the Leave it Reaction");

            var dadPixels = Place(Opaque("GrownUp/dad_idle_0"), DadX, DadRow, false)
                .Concat(Place(Opaque("GrownUp/dad_idle_1"), DadX, DadRow, false))
                .Concat(Place(Opaque("GrownUp/dad_kneel_0"), DadX, DadRow, false))
                .Concat(Place(Opaque("GrownUp/dad_kneel_1"), DadX, DadRow, false)).ToArray();
            var top = dadPixels.Min(p => p.y);
            var head = dadPixels.Where(p => p.y < top + 20f).ToArray();
            var dadHead = Rect.MinMaxRect(head.Min(p => p.x), head.Min(p => p.y), head.Max(p => p.x) + 1f, head.Max(p => p.y) + 1f);
            TestContext.WriteLine("Dad's head " + dadHead);

            foreach (var (name, reaction, x) in new[] { ("tip_water", SafeReaction, StandX), ("leave_water", LeaveReaction, WaitX) })
            {
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                foreach (var ui in new[] { Caption2400, Hint2400, Pause2400, Caption1920, Hint1920, Pause1920 })
                    Assert.That(reaction.Overlaps(ui), Is.False, name + ": the bubble " + reaction + " covers " + ui);
                Assert.That(reaction.Overlaps(dadHead), Is.False, name + ": the bubble " + reaction + " covers Dad's head " + dadHead);
                var frame = new Rect(x - 16f, Row - 50f, 32f, 50f);
                Assert.That(reaction.Overlaps(frame), Is.False, name + ": the bubble covers the Student's frame " + frame);
            }
        }

        // Every Easy 3 place is at row 234 or above, so the feet show whole at 2400 x 1080 (art rows about 24 to 236).
        [Test]
        public void FloodEasy3_EveryPlace_ShowsWholeAt2400()
        {
            foreach (var row in new[] { StartRow, Row, DadRow })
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

        static Vector2[] Placed(string sprite, Rect rect) => Opaque(sprite).pixels.Select(p => p + rect.position).ToArray();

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
