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
    /// Flood Hard 5 (wet bread) and Hard 6 (power after the flood) add their Act-outs and their own casts to the living room
    /// after the disaster (home_after). These tests open the built Level scene and check that the Earthquake Hard 5 and
    /// Hard 6 Act-outs and starts stay as they were (see ActOutFingerprint), that both Flood Levels follow the Flood Batch 6
    /// tables in ArtSource/README-rollout.md ("### hard-5" and "### hard-6"), with the places the user chose on 2026-12-10
    /// where a Batch 6 place failed a check, that Mom stays put, that the bread is carried and handed over at Batch 6's
    /// offsets, that no hand reaches the TV, the outlet, the fan or the switch box, and that every Reaction leaves Mom's head
    /// in view and stays clear of the Caption, the Hint and the Pause button.
    /// </summary>
    public class HomeAfterFloodActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // Hard 5's one Act-out line (UIStrings.ActOutMomBreadWet), approved on 2026-12-09.
        const string MomBreadWet = "Mom, the bread got wet.";

        // The Earthquake Hard 5 and Hard 6 Act-outs, in the order the builder adds them.
        static readonly string[] EarlierKeys =
        {
            "call_adult", "pull_up", "wait_for_mom", "leave", "go_bag", "no_go_bag", "toys", "push_past_mom",
        };

        static readonly string[] HardFiveKeys = { "eat_bread", "wipe_bread", "give_bread", "feed_cat" };
        static readonly string[] HardSixKeys = { "tv_on", "plug_fan", "flip_switch", "wait_electrician" };

        // Flood Batch 6's hard-5 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line.
        const float H5StartX = 354f, H5StartRow = 233f, CrouchX = 374f, CrouchRow = 232f, CarryX = 339f, CarryRow = 232f;
        const float ReachX = 302f, ReachRow = 232f, H5EndX = 305f, H5EndRow = 232f;
        const float EatX = 377f, EatRow = 233f, WipeX = 364f, WipeRow = 232f, CatStopX = 115f, CatStopRow = 235f;
        const float H5MomX = 280f, H5MomRow = 230f;

        // The bread (20 x 13): on the floor at (380,221); carried at (-21,-32) from the feet facing left and (-2,-32) facing
        // right; handed over at (-24,-32); held by Mom at (286,204); lifted while crouching at (+5,-12).
        static readonly Rect BreadStart = new Rect(380f, 221f, 20f, 13f);
        static readonly Vector2 CarryLeft = new Vector2(-21f, -32f), CarryRight = new Vector2(-2f, -32f);
        static readonly Vector2 Handoff = new Vector2(-24f, -32f), Lift = new Vector2(5f, -12f);
        static readonly Vector2 MomHolds = new Vector2(286f, 204f);
        static readonly Rect MudRect = new Rect(0f, 184f, 105f, 33f);
        static readonly Rect CatRect = new Rect(34f, 190f, 21f, 17f);

        // Flood Batch 6's hard-6 table. The Switch stop is at x 193, not Batch 6's 177, where the reach-up overlapped the
        // switch box: it leaves an 8-pixel gap (user, 2026-12-10).
        const float H6StartX = 236f, H6StartRow = 233f, WalkX = 273f, WalkRow = 232f, SitX = 338f, SitRow = 223f;
        const float H6EndX = 340f, H6EndRow = 227f;
        const float TvStopX = 136f, TvStopRow = 229f, FanStopX = 125f, FanStopRow = 236f, SwitchStopX = 193f, SwitchStopRow = 231f;
        const float H6MomX = 314f, H6MomRow = 220f;

        // The power things: the switch box (22 x 29), the low outlet (24 x 26) and the fan held on its first frame (22 x 40),
        // as in Flood Normal 2, and the TV painted into bg_home_after, its dark screen and frame over columns 88 to 141 and
        // rows 93 to 125. The TV has no other state here: it stays off.
        static readonly Rect SwitchBoxRect = new Rect(148f, 161f, 22f, 29f);
        static readonly Rect OutletRect = new Rect(72f, 188f, 24f, 26f);
        static readonly Rect FanRect = new Rect(89f, 173f, 22f, 40f);
        static readonly Rect TvRect = Rect.MinMaxRect(88f, 93f, 142f, 126f);

        // Hard 5's bubble is 96 x 26, not Batch 6's 67 x 26, so "Mom, the bread got wet." fits in two lines. Every Hard 5
        // bubble beside Mom starts at column 295, just right of her head (user, 2026-12-10): the line at the reach and the
        // Happy Reaction at the ending, both on rows 151 to 176.
        static readonly Rect H5Line = new Rect(295f, 151f, 96f, 26f);
        static readonly Rect H5Happy = new Rect(295f, 151f, 96f, 26f);
        // Hard 6 keeps Batch 6's 67 x 26 Happy Reaction at (307,146). Its Unsafe Reactions leave the switch box and the fan
        // in view (user, 2026-12-10): the TV and Fan bubbles on rows 134 to 159, the Switch bubble from column 172.
        static readonly Rect H6Happy = new Rect(307f, 146f, 67f, 26f);
        static readonly Rect H6TvReaction = new Rect(102.5f, 134f, 67f, 26f);
        static readonly Rect H6FanReaction = new Rect(91.5f, 134f, 67f, 26f);
        static readonly Rect H6SwitchReaction = new Rect(172f, 150f, 67f, 26f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped. In the flood-h5 and flood-h6 shots (ticket 12 evidence) the Caption's white panel covers columns 136 to
        // 344 down to row 110 and its border reaches row 115; the Hint covers columns 212 to 267, rows 120 to 134; the Pause
        // button covers columns 446 to 471, rows 62 to 83. The rectangles hold these with room to spare (the Caption and
        // Hint ones are ticket 11's, which are wider). At 1920 x 1080 all three sit higher (Caption to row 63, Hint rows 74
        // to 90, Pause to row 33).
        static readonly Rect Caption2400 = Rect.MinMaxRect(99f, 0f, 381f, 117f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(210f, 118f, 270f, 140f);
        static readonly Rect Pause2400 = Rect.MinMaxRect(445f, 0f, 473f, 85f);

        Scene scene;
        LevelSetting home;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            home = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "home_after_v2");
            Assert.That(home, Is.Not.Null, "the Level scene has the home_after_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static float Height(float row) => 230f - row;

        LevelStart Start(string level) => home.levelStarts.SingleOrDefault(s => s.level == level);

        [Test]
        public void HomeAfter_KeepsTheEarthquakeActOutsFirst_ThenAddsFloodHard5And6s()
        {
            var keys = home.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarlierKeys.Length), Is.EqualTo(EarlierKeys));
            Assert.That(keys.Skip(EarlierKeys.Length), Is.EqualTo(HardFiveKeys.Concat(HardSixKeys)));
            Assert.That(home.shaker, Is.Null, "home_after never shakes");
        }

        // Expected values were read from the Level scene built at commit 6913670, before Flood Hard 5 and Hard 6.
        [TestCase("call_adult", "Walk Pose Say Walk Walk Face Pose Say GrownUp GrownUp GrownUp GrownUp", "89fd0b0a909df322")]
        [TestCase("pull_up", "Walk Pose Wait", "ea4330047eadc188")]
        [TestCase("wait_for_mom", "Walk Pose", "7e69c9faeec0c572")]
        [TestCase("leave", "Walk Walk", "6c153dea4000049b")]
        [TestCase("go_bag", "Walk Walk Walk Pose PropPickUp CarryTo CarryTo Pose", "611d5ac0870d7fdd")]
        [TestCase("no_go_bag", "Walk Walk Walk", "5cacc830d556c461")]
        [TestCase("toys", "Run Run", "3824c22ba910855e")]
        [TestCase("push_past_mom", "Walk Walk Walk Pose PropPickUp CarryTo", "cadd980ca8992c65")]
        public void EarthquakeActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = home.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Earthquake Hard 5 and Hard 6 keep their casts, places, props and Grown-ups, and neither shows the Flood. No Typhoon
        // Level uses home_after. Expected values were read from the Level scene built at commit 6913670.
        [Test]
        public void HomeAfter_KeepsTheEarthquakeStarts_WithoutTheFlood()
        {
            var described = home.levelStarts.Where(s => !s.level.StartsWith("Flood/")).Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Earthquake/Hard/5 286 0 Idle False Hard 5 Cast |  | Mom 322 -3 HurtSit True Dad -24 -8 Idle False"
                + " | (124.00, 56.00) (0.00, 0.00) False",
                "Earthquake/Hard/6 286 0 Idle False Hard 6 Cast | bag_closed pen note | Mom 38 15 Idle False"
                + " | (220.00, 8.00) (0.00, 0.00) True",
            }), string.Join(" || ", described));
            foreach (var start in home.levelStarts.Where(s => !s.level.StartsWith("Flood/")))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.shownOnlyHere ?? new GameObject[0], Is.Empty, start.level);
                Assert.That(start.props.Any(p => p.key.StartsWith("home_after_mud") || p.key.StartsWith("home_after_bread")
                                                 || p.key == "street_cat"),
                    Is.False, start.level + " shows no mud, bread or cat");
                Assert.That(start.grownUps.Any(g => g.transform.parent.name.StartsWith("Flood")), Is.False,
                    start.level + " has no Flood Mom");
            }
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge;

        // Flood Hard 5 (design H5): its own cast, inactive until the Level starts, with the mud by the door from the first
        // frame, the cat in the doorway (street_cat) and Mom standing at (280,230) facing right. The bread lies on the floor
        // by the cabinet in a front layer shown only in this Level, so it is drawn over the Student and Mom when it is
        // lifted, handed over and held. No Rain, no Dark Sky, no Floodwater and no Flood effect.
        [Test]
        public void FloodHard5_HasItsOwnCast_WithTheMudTheCatMomAndTheBread_AndNoFloodLayer()
        {
            var start = Start("Flood/Hard/5");
            Assert.That(start, Is.Not.Null, "Flood Hard 5 starts in home_after");
            AssertStillFloodStart(start, "Flood Hard 5 Cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((H5StartX, Height(H5StartRow), StudentPose.Idle, false)), "the Student starts at (354,233) facing right");
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "home_after_mud", "street_cat", "home_after_bread" }));
            Assert.That(ArtRect(PropOf(start, "home_after_mud").image.rectTransform), Is.EqualTo(MudRect), "the mud at (0,184)");
            Assert.That(ArtRect(PropOf(start, "street_cat").image.rectTransform), Is.EqualTo(CatRect), "the cat at (34,190)");
            Assert.That(ArtRect(PropOf(start, "home_after_bread").image.rectTransform), Is.EqualTo(BreadStart), "the bread at (380,221)");
            Assert.That(start.props.Select(p => p.image.sprite.name), Is.EqualTo(new[] { "home_after_mud", "street_cat", "home_after_bread" }));
            Assert.That(start.props.All(p => p.gameObject.activeSelf), Is.True, "the mud, the cat and the bread show at the start");
            Assert.That(PropOf(start, "home_after_mud").transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(PropOf(start, "street_cat").transform.IsChildOf(start.cast.transform), Is.True);

            var front = start.shownOnlyHere.SingleOrDefault();
            Assert.That(front, Is.Not.Null, "the bread's front layer shows only in Hard 5");
            Assert.That(front.name, Is.EqualTo("Flood Hard 5 Front"));
            Assert.That(front.activeSelf, Is.False, "the front layer is inactive until Hard 5 starts");
            Assert.That(PropOf(start, "home_after_bread").transform.parent, Is.SameAs(front.transform));
            Assert.That(front.transform.GetSiblingIndex(), Is.GreaterThan(home.student.transform.GetSiblingIndex()),
                "the bread is drawn over the Student");

            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Mom 280 0 Idle False" }), "mom_idle at (280,230) facing right");
            Assert.That(start.grownUps[0].transform.IsChildOf(start.cast.transform), Is.True, "Mom is in the Hard 5 cast");
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(96f, 26f) * Px), "the 96 x 26 bubble fits the line in two lines");
        }

        // Flood Hard 6 (design H6): its own cast, inactive until the Level starts, with the mud by the door from the first
        // frame, the switch box, the low outlet and the fan held still on its first frame (the power is off), and Mom sitting
        // at (314,220) facing right. The TV painted into the room stays dark: no TV picture is added.
        [Test]
        public void FloodHard6_HasItsOwnCast_WithTheMudThePowerThingsOffAndMom_AndNoFloodLayer()
        {
            var start = Start("Flood/Hard/6");
            Assert.That(start, Is.Not.Null, "Flood Hard 6 starts in home_after");
            AssertStillFloodStart(start, "Flood Hard 6 Cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((H6StartX, Height(H6StartRow), StudentPose.Idle, false)), "the Student starts at (236,233) facing right");
            Assert.That(start.props.Select(p => p.key),
                Is.EqualTo(new[] { "home_after_mud", "home_switch_box", "home_outlet_low", "home_fan_off" }));
            Assert.That(start.props.Select(p => p.image.sprite.name),
                Is.EqualTo(new[] { "home_after_mud", "home_switch_box", "home_outlet_low", "home_fan_0" }), "every power thing is off");
            Assert.That(start.props.Select(p => ArtRect(p.image.rectTransform)),
                Is.EqualTo(new[] { MudRect, SwitchBoxRect, OutletRect, FanRect }));
            Assert.That(start.props.All(p => p.gameObject.activeSelf && p.transform.IsChildOf(start.cast.transform)), Is.True);
            Assert.That(start.props.Any(p => p.GetComponent<SpriteAnimator>() != null), Is.False, "nothing runs: the fan is still");
            Assert.That(start.cast.GetComponentsInChildren<SpriteAnimator>(true), Is.Empty, "nothing in the cast animates");
            Assert.That(start.cast.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .Where(i => i.sprite != null && i.sprite.name.StartsWith("home_tv")), Is.Empty, "no TV picture: the TV stays off");
            Assert.That(start.shownOnlyHere ?? new GameObject[0], Is.Empty);
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Mom 314 10 Sit False" }), "mom_sit at (314,220) facing right");
            Assert.That(start.grownUps[0].transform.IsChildOf(start.cast.transform), Is.True, "Mom is in the Hard 6 cast");
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(67f, 26f) * Px), "Batch 6's 67 x 26 bubble");
        }

        void AssertStillFloodStart(LevelStart start, string castName)
        {
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo(castName));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in home.levelStarts.Where(s => s != start))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), castName + " is its own cast");
            Assert.That(start.flood, Is.Null, "an \"after\" Level starts no Flood effect");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.arrival, Is.Null, "no Grown-up walks over before the Choices");
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"),
                "no Rain, no Wind, no Dark Sky");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), "no Floodwater");
            Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, "no Flood effect in the cast");
            Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, "no Flood layer in the cast");
            Assert.That(start.cast.GetComponentsInChildren<TyphoonLayers>(true), Is.Empty, "no Typhoon layer in the cast");
        }

        static LevelProp PropOf(LevelStart start, string key)
        {
            var prop = start.props.SingleOrDefault(p => p.key == key);
            Assert.That(prop, Is.Not.Null, start.level + " has the prop " + key);
            return prop;
        }

        // The Flood Batch 6 hard-5 table: the Safe crouch by the bread, the lift, the carry to Mom, the reach and the line,
        // Mom holding the bread and the ending beside her; and three Unsafe stops. "Eat it" stops with the bread in hand and
        // "Wipe it and eat it" stops before wiping: nothing is eaten or wiped. Mom stays at her start on every branch.
        [Test]
        public void FloodHard5_ActOuts_FollowTheBatch6Table()
        {
            var start = Start("Flood/Hard/5");
            Assert.That(start, Is.Not.Null, "Flood Hard 5 starts in home_after");
            var bread = PropOf(start, "home_after_bread").gameObject;
            var safe = home.ActOutFor("give_bread");
            Assert.That(safe, Is.Not.Null, "give_bread");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo(
                "Walk Pose PropPlace Wait Face PropPickUp CarryTo CarryTo PropPlace Pose Say PropPlace Walk Face Pose"));
            Assert.That(safe.steps.Where(s => s.Moves).Select(s => (s.kind, s.x, s.y)), Is.EqualTo(new[]
            {
                (ActOutStepKind.Walk, CrouchX, Height(CrouchRow)), (ActOutStepKind.CarryTo, CarryX, Height(CarryRow)),
                (ActOutStepKind.CarryTo, ReachX, Height(ReachRow)), (ActOutStepKind.Walk, H5EndX, Height(H5EndRow)),
            }), "crouch by the bread, carry it to Mom, reach, then step back for the ending");
            Assert.That(safe.steps[1].pose, Is.EqualTo(StudentPose.Crouch));
            Assert.That(PlacedAt(safe.steps[2], bread), Is.EqualTo(new Vector2(CrouchX, CrouchRow) + Lift), "the lift while crouching");
            Assert.That(safe.steps[4].faceLeft, Is.True, "the carry faces Mom");
            Assert.That(safe.steps[5].target, Is.SameAs(bread));
            Assert.That(PlacedAt(safe.steps[8], bread), Is.EqualTo(new Vector2(ReachX, ReachRow) + Handoff), "the handoff");
            Assert.That(safe.steps[9].pose, Is.EqualTo(StudentPose.Reach));
            Assert.That(PlacedAt(safe.steps[11], bread), Is.EqualTo(MomHolds), "Mom holds the bread");
            Assert.That(safe.steps[13].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");
            Assert.That(safe.placeReaction, Is.True);

            var eat = home.ActOutFor("eat_bread");
            Assert.That(eat, Is.Not.Null, "eat_bread");
            Assert.That(ActOutFingerprint.Kinds(eat), Is.EqualTo("Walk Pose PropPlace Wait PropPlace CarryTo"));
            Assert.That((eat.steps[0].x, eat.steps[0].y), Is.EqualTo((CrouchX, Height(CrouchRow))));
            Assert.That(PlacedAt(eat.steps[2], bread), Is.EqualTo(new Vector2(CrouchX, CrouchRow) + Lift));
            Assert.That(PlacedAt(eat.steps[4], bread), Is.EqualTo(new Vector2(EatX, EatRow) + CarryRight),
                "the bread in hand at the Eat stop, facing right");
            Assert.That((eat.steps[5].x, eat.steps[5].y), Is.EqualTo((EatX, Height(EatRow))));
            Assert.That((eat.stopAfter, eat.stopPose), Is.EqualTo((eat.steps.Length - 1, StudentPose.Carry)));

            var wipe = home.ActOutFor("wipe_bread");
            Assert.That(wipe, Is.Not.Null, "wipe_bread");
            Assert.That(ActOutFingerprint.Kinds(wipe), Is.EqualTo("Walk Pose PropPlace"));
            Assert.That((wipe.steps[0].x, wipe.steps[0].y), Is.EqualTo((WipeX, Height(WipeRow))));
            Assert.That(wipe.steps[1].pose, Is.EqualTo(StudentPose.Crouch));
            Assert.That(PlacedAt(wipe.steps[2], bread), Is.EqualTo(new Vector2(WipeX, WipeRow) + Lift), "the lift, before wiping");
            Assert.That((wipe.stopAfter, wipe.stopPose), Is.EqualTo((wipe.steps.Length - 1, StudentPose.Crouch)));

            var cat = home.ActOutFor("feed_cat");
            Assert.That(cat, Is.Not.Null, "feed_cat");
            Assert.That(ActOutFingerprint.Kinds(cat), Is.EqualTo("Walk Pose PropPlace Wait Face PropPickUp CarryTo"));
            Assert.That((cat.steps[0].x, cat.steps[0].y), Is.EqualTo((CrouchX, Height(CrouchRow))));
            Assert.That(PlacedAt(cat.steps[2], bread), Is.EqualTo(new Vector2(CrouchX, CrouchRow) + Lift));
            Assert.That(cat.steps[4].faceLeft, Is.True);
            Assert.That((cat.steps[6].x, cat.steps[6].y), Is.EqualTo((CatStopX, Height(CatStopRow))), "the Cat stop inside the room");
            Assert.That((cat.stopAfter, cat.stopPose), Is.EqualTo((cat.steps.Length - 1, StudentPose.Carry)));

            foreach (var key in new[] { "eat_bread", "wipe_bread", "feed_cat" })
                Assert.That(home.ActOutFor(key).placeReaction, Is.False, key + " shows the Reaction at the Level's place");
            foreach (var key in HardFiveKeys)
                Assert.That(home.ActOutFor(key).steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    key + ": Mom stays at her start");
        }

        // No Hard 5 Act-out shows eating: no pose is named for eating, every pose is one of the crouch, carry, reach and happy
        // poses, and the only line is the one to Mom, which does not name eating.
        [Test]
        public void FloodHard5_NoActOut_ShowsOrNamesEating()
        {
            Assert.That(System.Enum.GetNames(typeof(StudentPose)).Any(n => n.Contains("Eat") || n.Contains("Bite")), Is.False,
                "there is no eating pose");
            var allowed = new[] { StudentPose.Crouch, StudentPose.Carry, StudentPose.Reach, StudentPose.Happy };
            foreach (var key in HardFiveKeys)
            {
                var act = home.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                foreach (var step in act.steps.Where(s => s.kind == ActOutStepKind.Pose))
                    Assert.That(allowed, Does.Contain(step.pose), key + " plays " + step.pose);
                foreach (var step in act.steps.Where(s => s.kind == ActOutStepKind.Say))
                    Assert.That(step.line, Does.Not.Match(@"(?i)\b(eat|eats|eating|ate|eaten|bite|bites|chew|chews)\b"), key + ": " + step.line);
                if (act.stopAfter >= 0)
                    Assert.That(allowed, Does.Contain(act.stopPose), key + " stops in " + act.stopPose);
            }
            var says = HardFiveKeys.SelectMany(k => home.ActOutFor(k).steps).Where(s => s.kind == ActOutStepKind.Say).ToList();
            Assert.That(says.Select(s => (s.grownUp != null ? s.grownUp.kind.ToString() : "Student") + ": " + s.line),
                Is.EqualTo(new[] { "Student: " + MomBreadWet }), "one line, in the Safe Act-out");
            var safe = home.ActOutFor("give_bread");
            var say = System.Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Say);
            Assert.That(safe.steps[say - 1].pose, Is.EqualTo(StudentPose.Reach), "the line is said in the reach");
        }

        // The Flood Batch 6 hard-6 table: the Safe walk to Mom, sitting beside her and the ending; three Unsafe stops, each
        // reaching left short of the thing. Mom never moves, and nothing in the room is touched or turned on.
        [Test]
        public void FloodHard6_ActOuts_FollowTheBatch6Table()
        {
            var h6 = Start("Flood/Hard/6");
            Assert.That(h6, Is.Not.Null, "Flood Hard 6 starts in home_after");
            var safe = home.ActOutFor("wait_electrician");
            Assert.That(safe, Is.Not.Null, "wait_electrician");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Pose Walk Face Pose"));
            Assert.That(safe.steps.Where(s => s.Moves).Select(s => (s.x, s.y)), Is.EqualTo(new[]
            {
                (WalkX, Height(WalkRow)), (SitX, Height(SitRow)), (H6EndX, Height(H6EndRow)),
            }), "walk to Mom, sit beside her, stand for the ending");
            Assert.That(safe.steps[2].pose, Is.EqualTo(StudentPose.Sit));
            Assert.That(safe.steps[2].seconds, Is.GreaterThan(0f), "the Student waits sitting beside Mom");
            Assert.That(safe.steps[4].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0));
            Assert.That(safe.placeReaction, Is.False, "the Happy Reaction uses the Level's place");

            foreach (var (key, x, row, pose, reaction) in new[]
            {
                ("tv_on", TvStopX, TvStopRow, StudentPose.Reach, H6TvReaction),
                ("plug_fan", FanStopX, FanStopRow, StudentPose.Reach, H6FanReaction),
                ("flip_switch", SwitchStopX, SwitchStopRow, StudentPose.ReachUp, H6SwitchReaction),
            })
            {
                var act = home.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(row))), key + " stops at its place");
                Assert.That(act.steps[1].faceLeft, Is.True, key + " faces left");
                Assert.That(act.steps[2].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, pose)), key);
                Assert.That(act.placeReaction, Is.True, key + " has its own Reaction place");
                Assert.That(ReactionAt(h6, act, x, row), Is.EqualTo(reaction), key);
            }
            foreach (var key in HardSixKeys)
            {
                var act = home.ActOutFor(key);
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    key + ": Mom stays at her start");
                Assert.That(act.steps.Any(s => s.target != null), Is.False, key + " leaves every power thing as it is");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + " has no line");
            }
        }

        // The bread follows the feet while carried facing left at (-21,-32), through the bread's hold offset in the Student's
        // mirrored body. The one carry facing right (the Eat stop) puts the bread at its place, (-2,-32) from the stop
        // (FloodHard5_ActOuts_FollowTheBatch6Table).
        [Test]
        public void FloodHard5_TheCarriedBread_FollowsTheFeet_AtBatch6sOffset()
        {
            var start = Start("Flood/Hard/5");
            Assert.That(start, Is.Not.Null);
            var bread = PropOf(start, "home_after_bread");
            var group = (RectTransform)home.transform;
            var student = Object.Instantiate(home.student.gameObject, group).GetComponent<StudentActor>();
            var held = Object.Instantiate(bread.gameObject, group).GetComponent<LevelProp>();
            try
            {
                foreach (var (x, row) in new[] { (CarryX, CarryRow), (ReachX, ReachRow), (CatStopX, CatStopRow) })
                {
                    student.PlaceAt(x, Height(row));
                    student.Face(true);
                    held.PickUp(student.Hands);
                    var rect = WorldArtRect(group, held.image.rectTransform);
                    Assert.That(rect.position, Is.EqualTo(new Vector2(x, row) + CarryLeft),
                        "carried facing left at " + x + "," + row);
                    Assert.That(rect.size, Is.EqualTo(BreadStart.size));
                }
            }
            finally
            {
                Object.DestroyImmediate(held.gameObject);
                Object.DestroyImmediate(student.gameObject);
            }
        }

        // Hard 5 and Hard 6 have no Floodwater, so there is no 24-pixel water gap. Instead no hand reaches the TV, the outlet,
        // the fan or the switch box in Hard 6: at each stop and pose every opaque pixel of the boy and the girl, in both
        // frames, keeps at least 4 pixels from every power thing, and 8 from the switch box at the Switch stop.
        [Test]
        public void FloodHard6_NoHandReaches_TheTvTheOutletTheFanOrTheSwitchBox()
        {
            var things = new Dictionary<string, Vector2[]>
            {
                { "the TV", RectPixels(TvRect) },
                { "the outlet", PropPixels("Level/v2/home_outlet_low", OutletRect) },
                { "the fan", PropPixels("Level/v2/home_fan_0", FanRect) },
                { "the switch box", PropPixels("Level/v2/home_switch_box", SwitchBoxRect) },
            };
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1 })
            foreach (var (pose, x, row, left) in new[]
            {
                ("reach", TvStopX, TvStopRow, true), ("reach", FanStopX, FanStopRow, true),
                ("reachup", SwitchStopX, SwitchStopRow, true), ("idle", H6StartX, H6StartRow, false),
                ("sit", SitX, SitRow, false), ("happy", H6EndX, H6EndRow, false),
            })
            {
                var sprite = kind + "_" + pose + "_" + f;
                var (size, pixels) = Opaque(sprite);
                var placed = Place(pixels, size, x, row, left);
                foreach (var thing in things)
                {
                    var gap = Gap(placed, thing.Value);
                    var least = pose == "reachup" && thing.Key == "the switch box" ? 8f : 4f;
                    Assert.That(gap, Is.GreaterThanOrEqualTo(least),
                        sprite + " at " + x + "," + row + " is " + gap + " pixels from " + thing.Key);
                }
            }
            var flip = home.ActOutFor("flip_switch");
            Assert.That(flip, Is.Not.Null);
            Assert.That(flip.steps[0].x, Is.EqualTo(SwitchStopX), "the Switch stop is at x 193");
        }

        // The Cat stop carries the bread inside the room and stops well short of the cat in the doorway: the Student and the
        // bread keep at least 24 pixels from the cat.
        [Test]
        public void FloodHard5_TheCatStop_StaysWellShortOfTheCat()
        {
            var cat = PropPixels("Level/v2/street_cat", CatRect);
            var bread = RectPixels(new Rect(new Vector2(CatStopX, CatStopRow) + CarryLeft, BreadStart.size));
            Assert.That(Gap(bread, cat), Is.GreaterThanOrEqualTo(24f), "the bread stays short of the cat");
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1, 2, 3 })
            {
                var sprite = kind + "_carry_" + f;
                var (size, pixels) = Opaque(sprite);
                var gap = Gap(Place(pixels, size, CatStopX, CatStopRow, true), cat);
                Assert.That(gap, Is.GreaterThanOrEqualTo(24f), sprite + " is " + gap + " pixels from the cat");
            }
            var feed = home.ActOutFor("feed_cat");
            Assert.That(feed, Is.Not.Null);
            Assert.That(feed.steps.Last().x, Is.EqualTo(CatStopX), "the Cat stop is at x 115");
        }

        // Every Hard 5 bubble leaves Mom's head in view (the top 20 rows of mom_idle's opaque pixels at (280,230)), and every
        // Hard 6 bubble leaves Mom's head (mom_sit at (314,220)) and the power things in view. All stay below the 2400 x 1080
        // crop and clear of the Caption, the Hint and the Pause button there, and above the Student's frame.
        [Test]
        public void FloodHard5And6_Reactions_LeaveMomsHeadInView_AndClearTheCaptionHintAndPause()
        {
            var h5 = Start("Flood/Hard/5");
            var h6 = Start("Flood/Hard/6");
            Assert.That(h5, Is.Not.Null);
            Assert.That(h6, Is.Not.Null);
            Assert.That(ReactionAt(h5, home.ActOutFor("give_bread"), H5EndX, H5EndRow), Is.EqualTo(H5Happy), "the Hard 5 Happy Reaction");
            Assert.That(ReactionAt(h5, null, ReachX, ReachRow), Is.EqualTo(H5Line), "the line at the reach");
            Assert.That(ReactionAt(h6, home.ActOutFor("wait_electrician"), H6EndX, H6EndRow), Is.EqualTo(H6Happy),
                "the Hard 6 Happy Reaction");

            var momFive = HeadPixels("GrownUp/mom_idle_0", H5MomX, H5MomRow).Concat(HeadPixels("GrownUp/mom_idle_1", H5MomX, H5MomRow)).ToArray();
            var momSix = HeadPixels("GrownUp/mom_sit_0", H6MomX, H6MomRow).Concat(HeadPixels("GrownUp/mom_sit_1", H6MomX, H6MomRow)).ToArray();
            var power = new[] { TvRect, SwitchBoxRect, OutletRect, FanRect };
            foreach (var (name, start, act, x, row) in new[]
            {
                ("give_bread line", h5, (ActOut)null, ReachX, ReachRow),
                ("give_bread", h5, home.ActOutFor("give_bread"), H5EndX, H5EndRow),
                ("eat_bread", h5, home.ActOutFor("eat_bread"), EatX, EatRow),
                ("wipe_bread", h5, home.ActOutFor("wipe_bread"), WipeX, WipeRow),
                ("feed_cat", h5, home.ActOutFor("feed_cat"), CatStopX, CatStopRow),
                ("wait_electrician", h6, home.ActOutFor("wait_electrician"), H6EndX, H6EndRow),
                ("tv_on", h6, home.ActOutFor("tv_on"), TvStopX, TvStopRow),
                ("plug_fan", h6, home.ActOutFor("plug_fan"), FanStopX, FanStopRow),
                ("flip_switch", h6, home.ActOutFor("flip_switch"), SwitchStopX, SwitchStopRow),
            })
            {
                var reaction = ReactionAt(start, act, x, row);
                foreach (var p in start == h5 ? momFive : momSix)
                    Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False,
                        name + ": the bubble " + reaction + " covers Mom's head at " + p);
                if (start == h6)
                    foreach (var thing in power)
                        Assert.That(reaction.Overlaps(thing), Is.False, name + ": the bubble " + reaction + " covers " + thing);
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                Assert.That(reaction.Overlaps(Caption2400) || reaction.Overlaps(Hint2400) || reaction.Overlaps(Pause2400), Is.False,
                    name + ": the bubble " + reaction + " is clear of the Caption, the Hint and the Pause button at 2400 x 1080");
                Assert.That(reaction.yMax, Is.LessThanOrEqualTo(row - 50f), name + ": the bubble is above the Student's frame");
            }
            Assert.That(momFive.Concat(momSix).Min(p => p.y), Is.GreaterThanOrEqualTo(54f), "Mom's head is below the crop");
        }

        // A Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows above the top of the
        // 50-row Student frame. An Act-out with placeReaction uses its own place.
        static Rect ReactionAt(LevelStart start, ActOut act, float x, float row)
        {
            var position = (act != null && act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            var size = start.reactionSize / Px;
            return new Rect(x + position.x - size.x * 0.5f, row - 50f - position.y - size.y, size.x, size.y);
        }

        // Where a PropPlace step puts the prop's upper left, in art pixels: the step's place is the bottom-left corner in UI
        // units in the prop's start parent, which fills the Setting.
        static Vector2 PlacedAt(ActOutStep step, GameObject prop)
        {
            Assert.That(step.kind, Is.EqualTo(ActOutStepKind.PropPlace));
            Assert.That(step.target, Is.SameAs(prop));
            var height = ((RectTransform)prop.transform).sizeDelta.y / Px;
            return new Vector2(step.place.x / Px, 270f - step.place.y / Px - height);
        }

        // An image's rectangle in art pixels from the upper left of the 480 x 270 scene.
        static Rect ArtRect(RectTransform r)
        {
            var size = r.sizeDelta / Px;
            var left = r.anchoredPosition.x / Px - r.pivot.x * size.x;
            var top = 270f - (r.anchoredPosition.y / Px + (1f - r.pivot.y) * size.y);
            return new Rect(left, top, size.x, size.y);
        }

        // The same for an image anywhere under the Setting, such as a prop in the Student's mirrored hands, from its corners.
        static Rect WorldArtRect(RectTransform group, RectTransform r)
        {
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            var local = corners.Select(c => (Vector2)group.InverseTransformPoint(c) - group.rect.min).ToArray();
            var xMin = local.Min(c => c.x) / Px;
            var xMax = local.Max(c => c.x) / Px;
            var yMax = local.Max(c => c.y) / Px;
            var yMin = local.Min(c => c.y) / Px;
            return new Rect(Mathf.Round(xMin * 100f) / 100f, Mathf.Round((270f - yMax) * 100f) / 100f,
                Mathf.Round((xMax - xMin) * 100f) / 100f, Mathf.Round((yMax - yMin) * 100f) / 100f);
        }

        // The opaque pixels of Mom's head (the top 20 rows of her opaque pixels) at her start, facing right.
        static IEnumerable<Vector2> HeadPixels(string sprite, float x, float row)
        {
            var (size, all) = Opaque(sprite);
            var top = all.Min(p => p.y);
            return Place(all.Where(p => p.y < top + 20f), size, x, row, false);
        }

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float row, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), row - size.y + p.y))
                .ToArray();

        static Vector2[] PropPixels(string sprite, Rect at)
        {
            var (size, pixels) = Opaque(sprite);
            Assert.That(size, Is.EqualTo(at.size), sprite + " is " + at.size);
            return pixels.Select(p => p + at.position).ToArray();
        }

        static Vector2[] RectPixels(Rect r)
        {
            var all = new List<Vector2>();
            for (var y = r.yMin; y < r.yMax; y++)
            for (var x = r.xMin; x < r.xMax; x++)
                all.Add(new Vector2(x, y));
            return all.ToArray();
        }

        static float Gap(Vector2[] a, Vector2[] b)
        {
            var least = float.MaxValue;
            foreach (var p in a)
            foreach (var q in b)
                least = Mathf.Min(least, Vector2.Distance(p, q));
            return least;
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
