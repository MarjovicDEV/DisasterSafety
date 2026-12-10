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
    /// Flood Hard 2 adds its Act-outs and its own cast to the storm street (street_storm). These tests open the built
    /// Level scene and check that the Typhoon Hard 1 and Hard 6 Act-outs stay as they were (the same keys in the same
    /// order, the same step kinds and the same step details, see ActOutFingerprint), that Hard 2 follows the Flood Batch 3
    /// table in ArtSource/README-rollout.md ("### hard-2" in the Flood Batch 3 section), that nobody stands in the moving
    /// water or on the flooded bridge, and that the Happy Reaction leaves Dad's head in view.
    /// </summary>
    public class StreetStormFloodActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // The Typhoon street_storm Act-outs, in the order the builder adds them.
        static readonly string[] TyphoonKeys =
        {
            "evac_route", "back_for_toy", "run_ahead", "stay_home",
            "poke_stick", "move_branch", "puddle", "tell_dad_wire",
        };

        // A foot row r in the art is the height 230 - r above the floor line. Student rows, then Dad's row 225.
        const float StartRow = 230f - 234f, CrossRow = 230f - 229f, BridgeRow = 230f - 228f, BarefootRow = 230f - 231f;
        const float StartX = 209f, WalkX = 291f, EndX = 377f, CrossX = 175f, BridgeX = 123f, BarefootX = 152f;
        const float DadRow = 230f - 225f, DadStartX = 237f, DadWalkX = 323f, DadEndX = 407f;

        // The flooded bridge's rectangle (Flood Batch 3): top left (96,158), 60 x 24.
        static readonly RectInt BridgeRect = new RectInt(96, 158, 60, 24);

        Scene scene;
        LevelSetting streetStorm;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            streetStorm = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "street_storm_v2");
            Assert.That(streetStorm, Is.Not.Null, "the Level scene has the street_storm_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void StreetStorm_KeepsTheTyphoonActOutsFirst_ThenAddsFloodHard2s()
        {
            var keys = streetStorm.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(TyphoonKeys.Length), Is.EqualTo(TyphoonKeys));
            Assert.That(keys.Skip(TyphoonKeys.Length),
                Is.EqualTo(new[] { "high_road", "cross_water", "flooded_bridge", "wade_barefoot" }));
        }

        // Expected values were read from the Level scene built at commit 71e3b12, before Flood Hard 2.
        [TestCase("evac_route", "GrownUp Walk Face Pose", "ed43d755ab192b2e")]
        [TestCase("back_for_toy", "Walk", "a1923766f45c0a66")]
        [TestCase("run_ahead", "Run", "1002616dcd52e4df")]
        [TestCase("stay_home", "Walk", "1a632dd27bb90d15")]
        [TestCase("poke_stick", "Walk Face Pose", "54eb30b5bd0d5a13")]
        [TestCase("move_branch", "Walk", "526a54804cff21da")]
        [TestCase("puddle", "Walk", "2fbcbbf0fc367a2e")]
        [TestCase("tell_dad_wire", "Walk Walk Face Pose Say GrownUp Pose", "eb5ac5ee6901a68a")]
        public void TyphoonStreetStormActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = streetStorm.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details");
        }

        // Typhoon Hard 1 and Hard 6 keep their casts and places, and neither shows the Flood.
        [Test]
        public void StreetStorm_KeepsTheTyphoonStarts_WithoutTheFlood()
        {
            Assert.That(streetStorm.levelStarts.Where(s => s.level.StartsWith("Typhoon/"))
                    .Select(s => s.level + " " + s.x + " " + s.y + " " + s.cast.name),
                Is.EqualTo(new[] { "Typhoon/Hard/1 210 -2 Typhoon Hard 1 Cast", "Typhoon/Hard/6 128 -2 Typhoon Hard 6 Cast" }));
            foreach (var start in streetStorm.levelStarts.Where(s => s.level.StartsWith("Typhoon/")))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.facingLeft, Is.False, start.level + " starts facing right");
                Assert.That(start.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, start.level + " has no Floodwater");
            }
        }

        // Flood Hard 2 (design H2): heavy Rain, the street's Dark Sky and the moving Floodwater on the low road, with the
        // flooded bridge over it. Dad stands beside the Student. No one says a warning: the Caption tells the situation.
        [Test]
        public void FloodHard2_HasItsOwnCast_WithTheMovingWaterTheBridgeTheDarkSkyAndDad()
        {
            var start = streetStorm.levelStarts.SingleOrDefault(s => s.level == "Flood/Hard/2");
            Assert.That(start, Is.Not.Null, "Flood Hard 2 starts on street_storm");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Hard 2 Cast"));
            foreach (var other in streetStorm.levelStarts.Where(s => s.level != "Flood/Hard/2"))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "Hard 2 has its own cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft), Is.EqualTo((StartX, StartRow, StudentPose.Idle, false)),
                "the Student starts at (209,234) facing right");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.flood, Is.Not.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("Heavy False True"), "Flood has no Wind");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.Moving));
            Assert.That(start.flood.sky, Is.Not.Null);
            Assert.That(start.flood.sky.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_street_storm"));
            Assert.That(start.flood.sky.rain, Is.Not.Null, "the Rain covers the view");
            Assert.That(start.flood.water, Is.Not.Null);
            Assert.That(start.flood.water.moving, Is.Not.Null);
            Assert.That(start.flood.water.movingFrames.Select(f => f.name), Is.EqualTo(new[]
                { "flood_street_storm_0", "flood_street_storm_1", "flood_street_storm_2", "flood_street_storm_3" }));
            var bridge = start.flood.water.GetComponentsInChildren<Image>(true)
                .SingleOrDefault(i => i.sprite != null && i.sprite.name == "street_storm_bridge");
            Assert.That(bridge, Is.Not.Null, "the flooded bridge comes in with the water, over it");
            Assert.That(bridge.transform.GetSiblingIndex(), Is.GreaterThan(start.flood.water.moving.transform.GetSiblingIndex()),
                "the bridge is drawn over the moving water");
            Assert.That(start.flood.warner, Is.Null, "Hard 2 has no warning bubble");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Dad 237 5 Idle False" }), "dad_idle at (237,225) facing right");
            Assert.That(start.grownUps[0].frames.walk.Select(f => f.name),
                Is.EqualTo(new[] { "dad_walk_0", "dad_walk_1", "dad_walk_2", "dad_walk_3" }));
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(268f, 104f)), "the 67 x 26 Reaction");
            Assert.That(start.props ?? new LevelProp[0], Is.Empty);
        }

        // The Flood Batch 3 table, hard-2: the Safe walk east with Dad to the route sign, and three Unsafe stops on the
        // near pavement. Dad stays at his start on every Unsafe branch.
        [Test]
        public void FloodHard2_ActOuts_FollowTheBatch3Table()
        {
            var start = streetStorm.levelStarts.Single(s => s.level == "Flood/Hard/2");
            var dad = start.grownUps[0];

            var safe = streetStorm.ActOutFor("high_road");
            Assert.That(safe, Is.Not.Null, "high_road");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Face Pose"));
            Assert.That(safe.steps.Take(2).Select(s => (s.x, s.y)), Is.EqualTo(new[] { (WalkX, StartRow), (EndX, StartRow) }),
                "walk east, then on to the route sign");
            Assert.That(safe.steps.Take(2).Select(s => s.grownUp), Is.EqualTo(new[] { dad, dad }), "Dad walks with the Student");
            Assert.That(safe.steps.Take(2).Select(s => s.grownUpDestination),
                Is.EqualTo(new[] { new Vector2(DadWalkX, DadRow), new Vector2(DadEndX, DadRow) }));
            Assert.That(safe.steps[2].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");

            foreach (var (key, x, row, pose) in new[]
            {
                ("cross_water", CrossX, CrossRow, StudentPose.Wait),
                ("flooded_bridge", BridgeX, BridgeRow, StudentPose.Reach),
                ("wade_barefoot", BarefootX, BarefootRow, StudentPose.Crouch),
            })
            {
                var act = streetStorm.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo("Walk Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, row)), key + " stops on the near pavement");
                Assert.That(act.steps[1].faceLeft, Is.True, key + " faces the water");
                Assert.That(act.steps[2].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, pose)), key);
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    key + ": Dad stays at his start");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, key + " has no Act-out line");
            }
            Assert.That(safe.steps.Any(s => s.kind == ActOutStepKind.Say), Is.False, "Hard 2 has no Act-out line");
        }

        // The Happy Reaction at the ending (67 x 26) leaves Dad's head in view: its rectangle does not cross the opaque
        // pixels of the top 20 rows of dad_idle at (407,225).
        [Test]
        public void FloodHard2_HappyReaction_LeavesDadsHeadInView()
        {
            var start = streetStorm.levelStarts.Single(s => s.level == "Flood/Hard/2");
            var position = start.reactionPosition / Px;
            // As in Flood Normal 4: the Reaction is centred on the Student's x plus position.x, and its bottom sits
            // position.y rows above the top of the 50-row Student frame.
            var left = EndX + position.x - 33.5f;
            var top = 234f - 50f - position.y - 26f;
            var reaction = new Rect(left, top, 67f, 26f);
            var head = HeadPixels("GrownUp/dad_idle_0", DadEndX, 225f).Concat(HeadPixels("GrownUp/dad_idle_1", DadEndX, 225f));
            foreach (var p in head)
                Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False,
                    "the Reaction " + reaction + " covers Dad's head at " + p);
            Assert.That(top, Is.GreaterThanOrEqualTo(54f), "the Reaction stays below the 2400 x 1080 crop");
        }

        // At the bridge stop the Reaction rises above the bridge, so the thing the Choice is about stays in view.
        [Test]
        public void FloodHard2_BridgeStopReaction_LeavesTheBridgeInView()
        {
            var act = streetStorm.ActOutFor("flooded_bridge");
            Assert.That(act.placeReaction, Is.True);
            var position = act.reactionPosition / Px;
            var reaction = new Rect(BridgeX + position.x - 33.5f, 228f - 50f - position.y - 26f, 67f, 26f);
            Assert.That(reaction.Overlaps(new Rect(BridgeRect.x, BridgeRect.y, BridgeRect.width, BridgeRect.height)), Is.False,
                "the Reaction " + reaction + " covers the bridge");
            Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), "the Reaction stays below the 2400 x 1080 crop");
        }

        // Nobody stands in water: every actor at every stop and along every walk is at least 24 art pixels from the nearest
        // Floodwater pixel (the Floodwater palette in ArtSource/scripts/flood_fx.lua) in every frame of the moving water,
        // and no foot is on the flooded bridge.
        [Test]
        public void FloodHard2_EveryActor_IsAtLeast24PixelsFromTheWater_AndOffTheBridge_InEveryFrame()
        {
            var feet = new List<(string at, Vector2[] pixels)>();
            void Stop(string sprite, float x, float y, bool left) =>
                feet.Add((sprite + " at " + x + "," + y + (left ? " left" : ""), FeetPixels(sprite, x, y, left)));
            void Walk(string prefix, float fromX, float fromY, float toX, float toY)
            {
                var n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(toX - fromX), Mathf.Abs(toY - fromY), 1f));
                for (var i = 0; i <= n; i++)
                for (var f = 0; f < 4; f++)
                    Stop(prefix + "_walk_" + f, Mathf.Round(Mathf.Lerp(fromX, toX, i / (float)n)),
                        Mathf.Round(Mathf.Lerp(fromY, toY, i / (float)n)), toX < fromX);
            }

            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                foreach (var f in new[] { 0, 1 })
                {
                    Stop(kind + "_idle_" + f, StartX, StartRow, false);
                    Stop(kind + "_surprised_" + f, StartX, StartRow, false);
                    Stop(kind + "_happy_" + f, EndX, StartRow, false);
                    Stop(kind + "_wait_" + f, CrossX, CrossRow, true);
                    Stop(kind + "_reach_" + f, BridgeX, BridgeRow, true);
                    Stop(kind + "_crouch_" + f, BarefootX, BarefootRow, true);
                }
                Walk(kind, StartX, StartRow, WalkX, StartRow);
                Walk(kind, WalkX, StartRow, EndX, StartRow);
                Walk(kind, StartX, StartRow, CrossX, CrossRow);
                Walk(kind, StartX, StartRow, BridgeX, BridgeRow);
                Walk(kind, StartX, StartRow, BarefootX, BarefootRow);
            }
            foreach (var f in new[] { 0, 1 })
            {
                Stop("GrownUp/dad_idle_" + f, DadStartX, DadRow, false);
                Stop("GrownUp/dad_idle_" + f, DadEndX, DadRow, false);
            }
            Walk("GrownUp/dad", DadStartX, DadRow, DadWalkX, DadRow);
            Walk("GrownUp/dad", DadWalkX, DadRow, DadEndX, DadRow);

            foreach (var (at, pixels) in feet)
            foreach (var p in pixels)
                Assert.That(BridgeRect.Contains(new Vector2Int((int)p.x, (int)p.y)), Is.False, "on the bridge: " + at);

            for (var frame = 0; frame < 4; frame++)
            {
                var water = WaterGrid("Level/v2/flood_street_storm_" + frame);
                Assert.That(water.Cast<bool>().Any(w => w), Is.True, "frame " + frame + " shows Floodwater");
                foreach (var (at, pixels) in feet)
                foreach (var p in pixels)
                    Assert.That(NearWater(water, p, 24f), Is.False, "frame " + frame + ": " + at);
            }
        }

        // The Floodwater palette of ArtSource/scripts/flood_fx.lua: a8916a, 8c7452, 66523c and b7c6cc.
        static readonly Color32[] FloodPalette =
        {
            new Color32(0xa8, 0x91, 0x6a, 255), new Color32(0x8c, 0x74, 0x52, 255),
            new Color32(0x66, 0x52, 0x3c, 255), new Color32(0xb7, 0xc6, 0xcc, 255),
        };

        // Water pixels of a full-size overlay, [x, y] from the upper left.
        static bool[,] WaterGrid(string sprite)
        {
            var texture = Load(sprite);
            var grid = new bool[texture.width, texture.height];
            for (var y = 0; y < texture.height; y++)
            for (var x = 0; x < texture.width; x++)
            {
                Color32 c = texture.GetPixel(x, texture.height - 1 - y);
                grid[x, y] = c.a > 0 && FloodPalette.Any(w => w.r == c.r && w.g == c.g && w.b == c.b);
            }
            Object.DestroyImmediate(texture);
            return grid;
        }

        // Whether a water pixel lies closer than the distance.
        static bool NearWater(bool[,] water, Vector2 p, float distance)
        {
            var r = Mathf.CeilToInt(distance);
            for (var dy = -r; dy <= r; dy++)
            for (var dx = -r; dx <= r; dx++)
            {
                int x = (int)p.x + dx, y = (int)p.y + dy;
                if (x < 0 || y < 0 || x >= water.GetLength(0) || y >= water.GetLength(1) || !water[x, y]) continue;
                if (new Vector2(dx, dy).magnitude < distance) return true;
            }
            return false;
        }

        // The lowest three rows of opaque pixels, in art pixels from the upper left of the scene.
        static Vector2[] FeetPixels(string sprite, float x, float y, bool left)
        {
            var (size, all) = Opaque(sprite);
            var lowest = all.Max(p => p.y);
            return Place(all.Where(p => p.y > lowest - 3f), size, x, 230f - y, left);
        }

        // The opaque pixels of the top 20 rows (the head), in art pixels from the upper left of the scene.
        static IEnumerable<Vector2> HeadPixels(string sprite, float x, float feetRow)
        {
            var (size, all) = Opaque(sprite);
            return Place(all.Where(p => p.y < 20f), size, x, feetRow, false);
        }

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float feetRow, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), feetRow - size.y + p.y))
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
