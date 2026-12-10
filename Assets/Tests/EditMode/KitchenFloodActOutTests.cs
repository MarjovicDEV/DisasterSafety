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
    /// Flood Normal 3 (boiled water) adds its Act-outs and its own cast to the Fire kitchen. These tests open the built Level
    /// scene and check that the Fire Easy 3 and Fire Normal 4 Act-outs and starts stay as they were (see ActOutFingerprint),
    /// that Normal 3 follows the Flood Batch 2 normal-3 table in ArtSource/README-rollout.md with the rain-drum stop the user
    /// moved to (128,221) on 2026-12-10, that the kitchen window Rain shows its four frames at 180 ms, that no reach touches
    /// the rain drum, the tap or the sink, and that every Reaction stays clear of the Caption, the Hint and the Pause button
    /// and leaves the jug, the cup, the tap and the drum in view (user, 2026-12-10).
    /// </summary>
    public class KitchenFloodActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Fire Easy 3 and Fire Normal 4 Act-outs, in the order the builder adds them.
        static readonly string[] FireKeys = { "call_mom", "move_pot", "shout_out", "water", "carry_pan" };

        static readonly string[] NormalThreeKeys = { "drink_drum", "drink_tap", "drink_boiled" };

        // Flood Batch 2's normal-3 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line. The table's rain-drum stop (112,221) put the reach hand on the drum, so it stops at
        // (128,221) instead (user, 2026-12-10).
        const float StartX = 243f, StartRow = 232f;
        const float CounterX = 381f, JugX = 455f, ReachRow = 209f, HappyRow = 211f;
        const float DrumX = 128f, DrumRow = 221f, TapX = 187f, TapRow = 216f;

        // The props (top left and size in art pixels): the covered jug and the cup on the counter, the rain drum by the
        // screen door.
        static readonly Rect JugRect = new Rect(422f, 145f, 15f, 18f);
        static readonly Rect CupRect = new Rect(437f, 151f, 11f, 12f);
        static readonly Rect DrumRect = new Rect(85f, 180f, 24f, 32f);
        // The kitchen window Rain: 90 x 55 at (117,72), four frames at 180 ms.
        static readonly Rect WindowRect = new Rect(117f, 72f, 90f, 55f);
        // The tap and the sink basin in bg_kitchen, as boxes that hold their pixels.
        static readonly RectInt TapBox = new RectInt(138, 145, 19, 18);
        static readonly RectInt SinkBox = new RectInt(130, 162, 62, 6);

        // The default 85 x 26 bubble at the places the user chose on 2026-12-10: the Safe ending 30.5 left and 16 up from
        // the Student, the drum stop 30.5 left and 8 up, the tap stop 20.5 right and level with the top of the frame.
        static readonly Rect SafeReaction = new Rect(382f, 119f, 85f, 26f);
        static readonly Rect DrumReaction = new Rect(55f, 137f, 85f, 26f);
        static readonly Rect TapReaction = new Rect(165f, 140f, 85f, 26f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped, and on a 1920 x 1080 screen (as in YardFloodActOutTests).
        static readonly Rect Caption2400 = Rect.MinMaxRect(99f, 0f, 381f, 117f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(210f, 118f, 270f, 140f);
        static readonly Rect Pause2400 = Rect.MinMaxRect(445f, 0f, 473f, 85f);
        static readonly Rect Caption1920 = Rect.MinMaxRect(99f, 0f, 381f, 65f);
        static readonly Rect Hint1920 = Rect.MinMaxRect(210f, 72f, 270f, 92f);
        static readonly Rect Pause1920 = Rect.MinMaxRect(445f, 0f, 473f, 35f);

        Scene scene;
        LevelSetting kitchen;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            kitchen = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "kitchen_v2");
            Assert.That(kitchen, Is.Not.Null, "the Level scene has the kitchen_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static float Height(float row) => 230f - row;

        LevelStart NormalThree()
        {
            var start = kitchen.levelStarts.SingleOrDefault(s => s.level == "Flood/Normal/3");
            Assert.That(start, Is.Not.Null, "Flood Normal 3 starts in the kitchen");
            return start;
        }

        [Test]
        public void Kitchen_KeepsTheFireActOutsFirst_ThenAddsFloodNormal3s()
        {
            var keys = kitchen.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(FireKeys.Length), Is.EqualTo(FireKeys));
            Assert.That(keys.Skip(FireKeys.Length), Is.EqualTo(NormalThreeKeys));
            Assert.That(kitchen.shaker, Is.Null, "the kitchen never shakes");
        }

        // Expected values were read from the Level scene built at commit c44ae29, before Flood Normal 3.
        [TestCase("call_mom", "Face Pose Say GrownUp GrownUp PropHide Wait GrownUp Face Pose", "c7d2823d86db2089")]
        [TestCase("move_pot", "Walk", "8b4d7a377460dc04")]
        [TestCase("shout_out", "Face Pose Say GrownUp Face Pose GrownUp PropPickUp GrownUp GrownUp PropPlace PropHide Wait GrownUp PropHide Wait GrownUp Walk Pose", "374f09bbe5e814fc")]
        [TestCase("water", "Walk Pose PropPickUp Carry", "b3d00ce62c8c314a")]
        [TestCase("carry_pan", "Walk", "75c519b1c858c753")]
        public void FireKitchenActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = kitchen.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Fire Easy 3 and Fire Normal 4 keep their casts, places, props and Grown-ups, and neither shows the Flood. Expected
        // values were read from the Level scene built at commit c44ae29.
        [Test]
        public void Kitchen_KeepsTheFireStarts_WithoutTheFlood()
        {
            var described = kitchen.levelStarts.Where(s => !s.level.StartsWith("Flood/")).Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Fire/Easy/3 176 0 Idle False Fire Easy 3 Cast | kitchen_pot kitchen_burner | Mom -20 20 Idle False"
                + " | (0.00, 8.00) (0.00, 0.00) False | None False False 0",
                "Fire/Normal/4 176 0 Idle False Fire Normal 4 Cast | kitchen_pan kitchen_burner pan_flames kitchen_lid kitchen_cup"
                + " | Mom -20 20 Idle False | (-140.00, 8.00) (0.00, 0.00) False | None False False 0",
            }), string.Join(" || ", described));
            foreach (var start in kitchen.levelStarts.Where(s => !s.level.StartsWith("Flood/")))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, start.level + " has no Flood effect");
                Assert.That(start.cast.GetComponentsInChildren<TyphoonLayers>(true), Is.Empty, start.level + " has no window Rain");
                Assert.That(start.props.Any(p => p.transform.parent.name.StartsWith("Flood")), Is.False, start.level);
            }
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge
            + " | " + s.rain + " " + s.wind + " " + s.darkSky + " " + s.captionShift;

        // Flood Normal 3 (design N3): its own cast, inactive until the Level starts, with the Flood effect (heavy Rain in the
        // kitchen window only, no Dark Sky and no Floodwater), the covered jug and the cup on the counter as props, and the
        // rain drum by the screen door. No Grown-up. The Student starts idle at (243,232) facing right.
        [Test]
        public void FloodNormal3_HasItsOwnCast_WithTheWindowRainTheJugTheCupAndTheDrum()
        {
            var start = NormalThree();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Normal 3 Cast"));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in kitchen.levelStarts.Where(s => s != start))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "the Flood cast is its own cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts at (243,232) facing right");
            Assert.That(start.flood, Is.Not.Null, "Normal 3 starts the Flood effect");
            Assert.That(start.flood.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.arrival, Is.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("Heavy False False"),
                "heavy Rain in the window, no Wind and no Dark Sky");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), "no Floodwater in the kitchen");
            Assert.That(start.flood.water, Is.Null, "no Floodwater layers");
            Assert.That(start.flood.warner, Is.Null, "no warning: the Caption tells the situation");
            Assert.That(start.grownUps ?? new GrownUpActor[0], Is.Empty, "the Student is alone in the kitchen");
            Assert.That(start.captionShift, Is.EqualTo(0f));

            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "flood_kitchen_jug", "flood_kitchen_cup" }),
                "the jug and the cup are props, so Try Again returns them to their start");
            var jug = start.props[0];
            var cup = start.props[1];
            Assert.That(jug.transform.IsChildOf(start.cast.transform) && cup.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(jug.image.sprite.name, Is.EqualTo("kitchen_jug"));
            Assert.That(cup.image.sprite.name, Is.EqualTo("kitchen_cup"));
            Assert.That(ArtRect((RectTransform)jug.transform), Is.EqualTo(JugRect), "the jug at (422,145)");
            Assert.That(ArtRect((RectTransform)cup.transform), Is.EqualTo(CupRect), "the cup at (437,151)");
            var drum = start.cast.GetComponentsInChildren<Image>(true)
                .SingleOrDefault(i => i.sprite != null && i.sprite.name == "kitchen_rain_drum");
            Assert.That(drum, Is.Not.Null, "the rain drum is in the Flood cast");
            Assert.That(ArtRect(drum.rectTransform), Is.EqualTo(DrumRect), "the drum at (85,180)");
            foreach (var other in kitchen.levelStarts.Where(s => s != start))
            {
                Assert.That(other.props.Contains(jug) || other.props.Contains(cup), Is.False, other.level + " shares no Flood prop");
                Assert.That(drum.transform.IsChildOf(other.cast.transform), Is.False, other.level + " has no rain drum");
            }

            var sky = start.flood.sky;
            Assert.That(sky, Is.Not.Null);
            Assert.That(sky.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(sky.rain, Is.Null, "indoors, the Rain shows only in the window");
            Assert.That(sky.darkSky, Is.Null, "no Dark Sky");
            Assert.That(sky.sway ?? new TyphoonSway[0], Is.Empty, "no Wind: nothing sways");
            Assert.That(sky.leaves ?? new Image[0], Is.Empty, "no Wind: no leaves");
            Assert.That(sky.window, Is.Not.Null, "the kitchen window Rain");
            Assert.That(sky.windowFrames.Select(f => f.name), Is.EqualTo(new[]
            {
                "kitchen_window_rain_0", "kitchen_window_rain_1", "kitchen_window_rain_2", "kitchen_window_rain_3",
            }));
            Assert.That(ArtRect(sky.window.rectTransform), Is.EqualTo(WindowRect), "the window Rain at (117,72), 90 x 55");
            Assert.That(start.reactionSize, Is.EqualTo(Vector2.zero), "the default 85 x 26 bubble");
        }

        // The window Rain (Flood Batch 2): four frames at 180 ms on the layer clock, fading in over 1.5 seconds.
        [Test]
        public void FloodNormal3_WindowRain_ShowsFourFrames_At180Ms_AndFadesIn()
        {
            var sky = NormalThree().flood.sky;
            Assert.That(sky, Is.Not.Null);
            sky.Select(TyphoonRain.Heavy, wind: false, showDarkSky: false);
            Assert.That(sky.window.gameObject.activeSelf, Is.True, "heavy Rain shows the window view");
            Assert.That(sky.HasLayers, Is.True);
            foreach (var (seconds, frame) in new[] { (0f, 0), (0.17f, 0), (0.19f, 1), (0.37f, 2), (0.55f, 3), (0.73f, 0), (0.91f, 1) })
            {
                sky.ShowAt(seconds);
                Assert.That(sky.window.sprite.name, Is.EqualTo("kitchen_window_rain_" + frame), seconds + " s");
            }
            sky.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            Assert.That(sky.opacity.alpha, Is.EqualTo(0.5f).Within(0.001f), "the window Rain fades in");
            Assert.That(TyphoonLayers.FadeSeconds, Is.EqualTo(1.5f));
        }

        // The Flood Batch 2 normal-3 table: the Safe walk to the counter, the reach toward the jug and the cup facing left,
        // and the ending at (455,211) facing right; the rain-drum and tap reaches facing left. Nobody drinks: no step picks
        // up the jug or the cup, and no Unsafe step touches anything.
        [Test]
        public void FloodNormal3_ActOuts_FollowTheBatch2Table()
        {
            var safe = kitchen.ActOutFor("drink_boiled");
            Assert.That(safe, Is.Not.Null, "drink_boiled");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Face Pose StageActor Pose"));
            Assert.That((safe.steps[0].x, safe.steps[0].y), Is.EqualTo((CounterX, Height(StartRow))), "walk to the counter");
            Assert.That((safe.steps[1].x, safe.steps[1].y), Is.EqualTo((JugX, Height(ReachRow))), "up to the jug");
            Assert.That(safe.steps[2].faceLeft, Is.True, "the reach faces the jug and the cup");
            Assert.That(safe.steps[3].pose, Is.EqualTo(StudentPose.Reach));
            Assert.That(safe.steps[3].seconds, Is.GreaterThan(0f), "the reach holds before the ending");
            Assert.That((safe.steps[4].x, safe.steps[4].y, safe.steps[4].grownUp == null, safe.steps[4].showActor),
                Is.EqualTo((JugX, Height(HappyRow), true, true)), "the ending at (455,211), facing right");
            Assert.That(safe.steps[5].pose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");
            Assert.That(safe.placeReaction, Is.False, "the Happy Reaction uses the Level's place");

            foreach (var (key, x, row) in new[] { ("drink_drum", DrumX, DrumRow), ("drink_tap", TapX, TapRow) })
            {
                var act = kitchen.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(row))), key + " stop");
                Assert.That(act.steps[1].faceLeft, Is.True, key + " faces left");
                Assert.That(act.steps[2].pose, Is.EqualTo(StudentPose.Reach), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, StudentPose.Reach)), key);
                Assert.That(act.placeReaction, Is.True, key + " has its own Reaction place");
            }
            foreach (var key in NormalThreeKeys)
            {
                var act = kitchen.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(act.steps.Any(s => s.target != null || s.grownUp != null), Is.False, key + " touches nothing");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + ": Normal 3 has no Act-out line");
            }
        }

        // No hand touches the rain drum, the tap or the sink: over both frames of the boy's and the girl's reach, facing left,
        // every opaque pixel keeps at least 2 art pixels (one clear pixel) from every opaque pixel of kitchen_rain_drum and of
        // the tap and the sink basin in bg_kitchen, and the tap stop stays at least 24 pixels short of the tap.
        [Test]
        public void FloodNormal3_Reaches_TouchNeitherTheDrumNorTheTapNorTheSink()
        {
            var drum = Opaque("Level/v2/kitchen_rain_drum").pixels.Select(p => p + DrumRect.position).ToArray();
            var tap = BackgroundPixels(TapBox, new Color32(43, 33, 53, 255), new Color32(228, 224, 216, 255));
            var sink = BackgroundPixels(SinkBox, new Color32(184, 178, 168, 255), new Color32(94, 90, 84, 255));
            Assert.That(tap.Length, Is.GreaterThan(20), "the tap's pixels are found in bg_kitchen");
            Assert.That(sink.Length, Is.GreaterThan(40), "the sink's pixels are found in bg_kitchen");
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1 })
            {
                var (size, pixels) = Opaque(kind + "_reach_" + f);
                var atDrum = Place(pixels, size, DrumX, DrumRow, true);
                var atTap = Place(pixels, size, TapX, TapRow, true);
                var gaps = new[] { ("the drum", Gap(atDrum, drum)), ("the tap", Gap(atTap, tap)), ("the sink", Gap(atTap, sink)) };
                foreach (var (thing, gap) in gaps)
                {
                    TestContext.WriteLine(kind + " reach " + f + ": " + gap + " pixels from " + thing);
                    Assert.That(gap, Is.GreaterThanOrEqualTo(2f), kind + "_reach_" + f + " touches " + thing);
                }
                Assert.That(gaps[1].Item2, Is.GreaterThanOrEqualTo(24f), "the tap stop stays well short of the tap");
            }
        }

        // The jug and the cup stay on the counter: the Safe reach stops short of them (nobody drinks).
        [Test]
        public void FloodNormal3_SafeReach_StopsShortOfTheJugAndTheCup()
        {
            var jug = Opaque("Level/v2/kitchen_jug").pixels.Select(p => p + JugRect.position).ToArray();
            var cup = Opaque("Level/v2/kitchen_cup").pixels.Select(p => p + CupRect.position).ToArray();
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1 })
            {
                var (size, pixels) = Opaque(kind + "_reach_" + f);
                var placed = Place(pixels, size, JugX, ReachRow, true);
                TestContext.WriteLine(kind + " reach " + f + ": jug " + Gap(placed, jug) + ", cup " + Gap(placed, cup));
                Assert.That(Gap(placed, jug), Is.GreaterThanOrEqualTo(2f), kind + " reach " + f + " and the jug");
                Assert.That(Gap(placed, cup), Is.GreaterThanOrEqualTo(2f), kind + " reach " + f + " and the cup");
            }
        }

        // Every Normal 3 Reaction (the Happy one at the ending and the two Unsafe ones) stays on screen and below the
        // 2400 x 1080 crop, clear of the Caption, the Hint and the Pause button at 2400 x 1080 and 1920 x 1080, above the
        // Student's frame, and clear of the jug, the cup, the tap and the drum.
        [Test]
        public void FloodNormal3_Reactions_ClearTheCaptionHintAndPause_AndTheThingsInTheKitchen()
        {
            var start = NormalThree();
            Assert.That(ReactionAt(start, kitchen.ActOutFor("drink_boiled"), JugX, HappyRow), Is.EqualTo(SafeReaction),
                "the Happy Reaction");
            Assert.That(ReactionAt(start, kitchen.ActOutFor("drink_drum"), DrumX, DrumRow), Is.EqualTo(DrumReaction),
                "the drum Reaction");
            Assert.That(ReactionAt(start, kitchen.ActOutFor("drink_tap"), TapX, TapRow), Is.EqualTo(TapReaction),
                "the tap Reaction");
            // The tap's own pixels (x 140 to 153), not the wider box they are searched in.
            var tapPixels = BackgroundPixels(TapBox, new Color32(43, 33, 53, 255), new Color32(228, 224, 216, 255));
            var tap = Rect.MinMaxRect(tapPixels.Min(p => p.x), tapPixels.Min(p => p.y),
                tapPixels.Max(p => p.x) + 1f, tapPixels.Max(p => p.y) + 1f);
            Assert.That(tap.xMin, Is.EqualTo(140f), "the tap's left edge");
            foreach (var (name, reaction, row) in new[]
            {
                ("drink_boiled", SafeReaction, HappyRow), ("drink_drum", DrumReaction, DrumRow), ("drink_tap", TapReaction, TapRow),
            })
            {
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                foreach (var ui in new[] { Caption2400, Hint2400, Pause2400, Caption1920, Hint1920, Pause1920 })
                    Assert.That(reaction.Overlaps(ui), Is.False, name + ": the bubble " + reaction + " covers " + ui);
                foreach (var thing in new[] { JugRect, CupRect, DrumRect, tap })
                    Assert.That(reaction.Overlaps(thing), Is.False, name + ": the bubble " + reaction + " covers " + thing);
                Assert.That(reaction.yMax, Is.LessThanOrEqualTo(row - 50f), name + ": the bubble is above the Student's frame");
            }
        }

        // A Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows above the top of the
        // 50-row Student frame. An Act-out with placeReaction uses its own place. A zero reactionSize keeps the built
        // 340 x 104 bubble (85 x 26 art pixels).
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

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float row, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), row - size.y + p.y))
                .ToArray();

        static float Gap(Vector2[] a, Vector2[] b)
        {
            var least = float.MaxValue;
            foreach (var p in a)
            foreach (var q in b)
                least = Mathf.Min(least, Vector2.Distance(p, q));
            return least;
        }

        // The pixels of bg_kitchen inside the box that have one of the colours, in art pixels from the upper left.
        static Vector2[] BackgroundPixels(RectInt box, params Color32[] colours)
        {
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/Level/v2/bg_kitchen.png")), Is.True);
            var found = new List<Vector2>();
            for (var y = box.yMin; y < box.yMax; y++)
            for (var x = box.xMin; x < box.xMax; x++)
            {
                Color32 c = texture.GetPixel(x, texture.height - 1 - y);
                if (colours.Any(k => k.r == c.r && k.g == c.g && k.b == c.b)) found.Add(new Vector2(x, y));
            }
            Object.DestroyImmediate(texture);
            return found.ToArray();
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
