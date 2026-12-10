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
    /// Flood Hard 3 plays on the creek (creek_v2), a Setting of its own. These tests open the built Level scene and check
    /// that the creek follows the Flood Batch 4 table in ArtSource/README-rollout.md ("## Flood Batch 4 — Provincial
    /// creek"), that Mom stays put, that nobody stands in the creek or touches the stones, and that the Happy Reaction
    /// leaves Mom's head in view.
    /// </summary>
    public class CreekActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The dry dirt path slopes, so every step has its own foot row; a foot row r is the height 230 - r above the
        // floor line.
        const float StartX = 177f, StartRow = 227f;
        const float Walk1X = 212f, Walk1Row = 218f, Walk2X = 279f, Walk2Row = 204f, EndX = 332f, EndRow = 188f;
        const float SwimX = 109f, SwimRow = 222f, FishX = 144f, FishRow = 217f, StonesX = 84f, StonesRow = 232f;
        const float MomX = 352f, MomRow = 180f;

        // The creek water's top left (Flood Batch 4) and the stones' rectangle: top left (56,223), 21 x 9.
        static readonly Vector2Int WaterAt = new Vector2Int(0, 99);
        static readonly Rect StonesRect = new Rect(56f, 223f, 21f, 9f);

        // The Caption and the Hint button in art pixels on a 2400 x 1080 screen, where the top 54 rows are cropped, measured
        // in the flood-h3 shots (ticket 09 evidence). They reach lower than on 1920 x 1080 (Caption to row 65, Hint rows 73
        // to 90). The Hint rectangle includes its 2-pixel outline.
        static readonly Rect Caption2400 = Rect.MinMaxRect(134f, 0f, 347f, 115f);
        static readonly Rect Hint2400 = Rect.MinMaxRect(211f, 118f, 270f, 138f);

        Scene scene;
        LevelSetting creek;
        LevelSetting[] settings;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            settings = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true)).ToArray();
            creek = settings.FirstOrDefault(setting => setting.key == "creek_v2");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static float Height(float row) => 230f - row;

        [Test]
        public void Creek_IsItsOwnSetting_WithFloodHard3()
        {
            Assert.That(creek, Is.Not.Null, "the Level scene has the creek_v2 Setting");
            Assert.That(creek.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Flood/Hard/3" }));
            Assert.That(creek.actOuts.Select(a => a.key),
                Is.EqualTo(new[] { "swim_creek", "fish_edge", "throw_stones", "walk_home" }));
            Assert.That(creek.shaker, Is.Null, "the creek never shakes");
            Assert.That(creek.artAnchorY, Is.EqualTo(0f), "bottom-anchored: a wide screen crops only sky");
            Assert.That(creek.GetComponentsInChildren<Image>(true).Any(i => i.sprite != null && i.sprite.name == "bg_creek"),
                Is.True, "bg_creek, with the bridge painted in");
        }

        // Flood Hard 3 (design H3): the rain has stopped, so no Rain and no Dark Sky. The creek's moving water runs at its
        // full extent from the first frame, the stones lie on the bank, and Mom waits on the path, facing left.
        [Test]
        public void FloodHard3_HasItsOwnCast_WithTheCreekWaterTheStonesAndMom()
        {
            Assert.That(creek, Is.Not.Null);
            var start = creek.levelStarts.Single();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Hard 3 Cast"));
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(StartRow), StudentPose.Idle, false)), "the Student starts at (177,227) facing right");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.flood, Is.Not.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"),
                "the rain has stopped: no Rain, no Wind, no Dark Sky");
            Assert.That(start.flood.sky, Is.Null, "no Rain or Dark Sky layer");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.Moving));
            var water = start.flood.water;
            Assert.That(water, Is.Not.Null);
            Assert.That(water.moving, Is.Not.Null);
            Assert.That(water.movingFrames.Select(f => f.name),
                Is.EqualTo(new[] { "creek_water_0", "creek_water_1", "creek_water_2", "creek_water_3" }));
            Assert.That(ArtRect(water.moving.rectTransform), Is.EqualTo(new Rect(0f, 99f, 386f, 83f)), "the water at (0,99)");
            Assert.That(water.fullFromStart, Is.True, "the creek runs at its full extent from the first frame");
            Assert.That(water.seep, Is.Null);
            Assert.That(start.flood.warner, Is.Null, "Hard 3 has no warning bubble");

            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[] { "creek_stones" }));
            Assert.That(ArtRect(start.props[0].image.rectTransform),
                Is.EqualTo(StonesRect), "the stones at (56,223)");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Mom 352 50 Idle True" }), "mom_idle at (352,180) facing left");
            Assert.That(start.grownUps[0].frames.idle.Select(f => f.name), Is.EqualTo(new[] { "mom_idle_0", "mom_idle_1" }));
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(268f, 104f)), "the 67 x 26 Reaction");
        }

        // Only the creek's water runs from the first frame; every other moving water and door seep still fades in.
        [Test]
        public void OtherFloodwater_StillFadesIn()
        {
            foreach (var setting in settings.Where(s => s.key != "creek_v2"))
            foreach (var layers in setting.GetComponentsInChildren<FloodLayers>(true))
                Assert.That(layers.fullFromStart, Is.False, setting.key + " " + layers.transform.parent.name);
        }

        // The Flood Batch 4 table: the Safe walk up the sloping path to Mom, and three Unsafe stops on dry ground. Mom
        // stays at her start on every branch.
        [Test]
        public void FloodHard3_ActOuts_FollowTheBatch4Table()
        {
            Assert.That(creek, Is.Not.Null);
            var safe = creek.ActOutFor("walk_home");
            Assert.That(safe, Is.Not.Null, "walk_home");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Walk Face Pose"));
            Assert.That(safe.steps.Take(3).Select(s => (s.x, s.y)), Is.EqualTo(new[]
            {
                (Walk1X, Height(Walk1Row)), (Walk2X, Height(Walk2Row)), (EndX, Height(EndRow)),
            }), "turn toward home, follow the upper path, join Mom");
            Assert.That(safe.steps[3].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");

            foreach (var (key, x, row, pose) in new[]
            {
                ("swim_creek", SwimX, SwimRow, StudentPose.Wait),
                ("fish_edge", FishX, FishRow, StudentPose.Crouch),
                ("throw_stones", StonesX, StonesRow, StudentPose.Reach),
            })
            {
                var act = creek.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(row))), key + " stops on dry ground");
                Assert.That(act.steps[1].faceLeft, Is.True, key + " faces the creek");
                Assert.That(act.steps[2].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, pose)), key);
            }
            foreach (var act in creek.actOuts)
            {
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    act.key + ": Mom stays at her start");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, act.key + " has no Act-out line");
            }
        }

        // The Happy Reaction at the ending (67 x 26) leaves Mom's head in view: its rectangle does not cross the opaque
        // pixels of the top 20 rows of mom_idle at (352,180) facing left. It stays below the 2400 x 1080 crop.
        [Test]
        public void FloodHard3_HappyReaction_LeavesMomsHeadInView()
        {
            var reaction = ReactionAt(creek?.ActOutFor("walk_home"), EndX, EndRow);
            foreach (var p in HeadPixels("GrownUp/mom_idle_0").Concat(HeadPixels("GrownUp/mom_idle_1")))
                Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False,
                    "the Reaction " + reaction + " covers Mom's head at " + p);
            Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), "the Reaction stays below the 2400 x 1080 crop");
            Assert.That(reaction.Overlaps(Caption2400) || reaction.Overlaps(Hint2400), Is.False,
                "the Reaction " + reaction + " is clear of the Caption and the Hint at 2400 x 1080");
            Assert.That(reaction.xMax, Is.LessThanOrEqualTo(EndX - 16f), "the Reaction is clear of the Student's frame");
        }

        // The Unsafe Reactions leave the stones and Mom's head in view, and stay below the 2400 x 1080 crop. Nothing that
        // matters is above row 54: Mom's head, the stones and the Student at every stop are all lower.
        [Test]
        public void FloodHard3_UnsafeReactions_LeaveTheStonesAndMomInView_AndNothingIsAboveRow54()
        {
            foreach (var (key, x, row) in new[] { ("swim_creek", SwimX, SwimRow), ("fish_edge", FishX, FishRow), ("throw_stones", StonesX, StonesRow) })
            {
                var reaction = ReactionAt(creek?.ActOutFor(key), x, row);
                Assert.That(reaction.Overlaps(StonesRect), Is.False, key + ": the Reaction " + reaction + " covers the stones");
                foreach (var p in HeadPixels("GrownUp/mom_idle_0"))
                    Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False, key + " covers Mom's head");
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), key + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.Overlaps(Caption2400) || reaction.Overlaps(Hint2400), Is.False,
                    key + ": the Reaction " + reaction + " is clear of the Caption and the Hint at 2400 x 1080");
                Assert.That(row - 50f, Is.GreaterThanOrEqualTo(54f), key + ": the Student is below the crop");
            }
            Assert.That(HeadPixels("GrownUp/mom_idle_0").Min(p => p.y), Is.GreaterThanOrEqualTo(54f), "Mom's head is below the crop");
            Assert.That(Mathf.Min(EndRow, Walk2Row, Walk1Row, StartRow) - 50f, Is.GreaterThanOrEqualTo(54f));
        }

        // Nobody stands in water: every actor at every stop and along every walk is at least 24 art pixels from the nearest
        // creek water pixel (the Floodwater palette of ArtSource/scripts/flood_fx.lua, which creek_v2.lua draws with) in
        // every frame, offset to (0,99).
        [Test]
        public void FloodHard3_EveryActor_IsAtLeast24PixelsFromTheWater_InEveryFrame()
        {
            var feet = new List<(string at, Vector2[] pixels)>();
            void Stop(string sprite, float x, float row, bool left) =>
                feet.Add((sprite + " at " + x + "," + row + (left ? " left" : ""), FeetPixels(sprite, x, row, left)));
            void Walk(string prefix, float fromX, float fromRow, float toX, float toRow)
            {
                var n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(toX - fromX), Mathf.Abs(toRow - fromRow), 1f));
                for (var i = 0; i <= n; i++)
                for (var f = 0; f < 4; f++)
                    Stop(prefix + "_walk_" + f, Mathf.Round(Mathf.Lerp(fromX, toX, i / (float)n)),
                        Mathf.Round(Mathf.Lerp(fromRow, toRow, i / (float)n)), toX < fromX);
            }

            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                foreach (var f in new[] { 0, 1 })
                {
                    Stop(kind + "_idle_" + f, StartX, StartRow, false);
                    Stop(kind + "_surprised_" + f, StartX, StartRow, false);
                    Stop(kind + "_idle_" + f, EndX, EndRow, false);
                    Stop(kind + "_happy_" + f, EndX, EndRow, false);
                    Stop(kind + "_wait_" + f, SwimX, SwimRow, true);
                    Stop(kind + "_crouch_" + f, FishX, FishRow, true);
                    Stop(kind + "_reach_" + f, StonesX, StonesRow, true);
                }
                Walk(kind, StartX, StartRow, Walk1X, Walk1Row);
                Walk(kind, Walk1X, Walk1Row, Walk2X, Walk2Row);
                Walk(kind, Walk2X, Walk2Row, EndX, EndRow);
                Walk(kind, StartX, StartRow, SwimX, SwimRow);
                Walk(kind, StartX, StartRow, FishX, FishRow);
                Walk(kind, StartX, StartRow, StonesX, StonesRow);
            }
            foreach (var f in new[] { 0, 1 })
                Stop("GrownUp/mom_idle_" + f, MomX, MomRow, true);

            for (var frame = 0; frame < 4; frame++)
            {
                var water = WaterGrid("Level/v2/creek_water_" + frame);
                Assert.That(water.Count, Is.GreaterThan(0), "frame " + frame + " shows the creek");
                foreach (var (at, pixels) in feet)
                foreach (var p in pixels)
                    Assert.That(NearWater(water, p, 24f), Is.False, "frame " + frame + ": " + at);
            }
        }

        // The stones reach stops before picking a stone up: no pixel of the Student, the reaching hand or the shoes, is on
        // the stones' rectangle, for the boy and the girl. Batch 4's x 82 put the boy's left shoe on the small stone.
        [Test]
        public void FloodHard3_StonesReach_KeepsTheHandAndFeetOffTheStones()
        {
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            foreach (var f in new[] { 0, 1 })
            {
                var sprite = kind + "_reach_" + f;
                var (size, pixels) = Opaque(sprite);
                foreach (var p in Place(pixels, size, StonesX, StonesRow, true))
                    Assert.That(StonesRect.Contains(p + new Vector2(0.5f, 0.5f)), Is.False, sprite + " touches the stones at " + p);
            }
        }

        // As in Flood Hard 2: a Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows
        // above the top of the 50-row Student frame. An Act-out with placeReaction uses its own place.
        Rect ReactionAt(ActOut act, float x, float row)
        {
            Assert.That(creek, Is.Not.Null, "the Level scene has the creek_v2 Setting");
            Assert.That(act, Is.Not.Null);
            var start = creek.levelStarts.Single();
            var position = (act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            return new Rect(x + position.x - 33.5f, row - 50f - position.y - 26f, 67f, 26f);
        }

        // An image's rectangle in art pixels from the upper left of the 480 x 270 scene.
        static Rect ArtRect(RectTransform r)
        {
            var size = r.sizeDelta / Px;
            var left = r.anchoredPosition.x / Px - r.pivot.x * size.x;
            var top = 270f - (r.anchoredPosition.y / Px + (1f - r.pivot.y) * size.y);
            return new Rect(left, top, size.x, size.y);
        }

        // The Floodwater palette of ArtSource/scripts/flood_fx.lua (WATER: light, mid, dark and sheen), which
        // ArtSource/scripts/creek_v2.lua uses for every creek_water frame.
        static readonly Color32[] FloodPalette =
        {
            new Color32(0xa8, 0x91, 0x6a, 255), new Color32(0x8c, 0x74, 0x52, 255),
            new Color32(0x66, 0x52, 0x3c, 255), new Color32(0xb7, 0xc6, 0xcc, 255),
        };

        // Water pixels of a creek frame, in art pixels from the upper left of the scene.
        static HashSet<Vector2Int> WaterGrid(string sprite)
        {
            var texture = Load(sprite);
            var water = new HashSet<Vector2Int>();
            for (var y = 0; y < texture.height; y++)
            for (var x = 0; x < texture.width; x++)
            {
                Color32 c = texture.GetPixel(x, texture.height - 1 - y);
                if (c.a > 0 && FloodPalette.Any(w => w.r == c.r && w.g == c.g && w.b == c.b))
                    water.Add(new Vector2Int(x + WaterAt.x, y + WaterAt.y));
            }
            Object.DestroyImmediate(texture);
            return water;
        }

        static bool NearWater(HashSet<Vector2Int> water, Vector2 p, float distance)
        {
            var r = Mathf.CeilToInt(distance);
            for (var dy = -r; dy <= r; dy++)
            for (var dx = -r; dx <= r; dx++)
                if (new Vector2(dx, dy).magnitude < distance && water.Contains(new Vector2Int((int)p.x + dx, (int)p.y + dy)))
                    return true;
            return false;
        }

        // The lowest three rows of opaque pixels, in art pixels from the upper left of the scene.
        static Vector2[] FeetPixels(string sprite, float x, float row, bool left)
        {
            var (size, all) = Opaque(sprite);
            var lowest = all.Max(p => p.y);
            return Place(all.Where(p => p.y > lowest - 3f), size, x, row, left);
        }

        // The opaque pixels of the top 20 rows of Mom (her head) at her start, facing left.
        static IEnumerable<Vector2> HeadPixels(string sprite)
        {
            var (size, all) = Opaque(sprite);
            return Place(all.Where(p => p.y < 20f), size, MomX, MomRow, true);
        }

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float row, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), row - size.y + p.y))
                .ToArray();

        static (Vector2 size, Vector2[] pixels) Opaque(string sprite)
        {
            if (Sprites.TryGetValue(sprite, out var cached)) return cached;
            var texture = Load(sprite);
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

        static Texture2D Load(string sprite)
        {
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/" + sprite + ".png")), Is.True, sprite);
            return texture;
        }
    }
}
