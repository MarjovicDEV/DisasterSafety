using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Flood Normal 4 adds its Act-outs and its own cast to the schoolyard. These tests open the built Level scene and
    /// check that the Earthquake and Fire schoolyard Act-outs stay as they were (the same keys in the same order, the
    /// same step kinds and the same step details, see ActOutFingerprint), that Normal 4 follows the Flood Batch 3 table
    /// in ArtSource/README-rollout.md ("### normal-4"), and that nobody stands in the moving water.
    /// </summary>
    public class SchoolyardActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        // The Earthquake and Fire schoolyard Act-outs, in the order the builder adds them.
        static readonly string[] EarthquakeAndFireKeys =
        {
            "stay_class", "go_home", "back_bag", "tree", "field", "building",
            "route_post", "route_tree", "route_field", "route_later",
        };

        // A foot row r in the art is the height 230 - r above the floor line.
        const float StartRow = 230f - 238f, SafeWalkRow = 230f - 232f, DoorwayRow = 230f - 221f, WadeRow = 230f - 236f;
        const float StartX = 273f, SafeWalkX = 246f, DoorwayX = 231f, CrossX = 151f, WadeX = 173f;
        const float TeacherX = 211f, TeacherY = 230f - 220f;

        Scene scene;
        LevelSetting schoolyard;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            schoolyard = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true))
                .FirstOrDefault(setting => setting.key == "schoolyard_v2");
            Assert.That(schoolyard, Is.Not.Null, "the Level scene has the schoolyard_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void Schoolyard_KeepsTheEarthquakeAndFireActOutsFirst_ThenAddsFloodNormal4s()
        {
            var keys = schoolyard.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarthquakeAndFireKeys.Length), Is.EqualTo(EarthquakeAndFireKeys));
            Assert.That(keys.Skip(EarthquakeAndFireKeys.Length), Is.EqualTo(new[] { "wait_teacher", "cross_water", "shoes_off" }));
        }

        // Expected values were read from the Level scene built at commit ab1a101, before Flood Normal 4.
        [TestCase("stay_class", "Walk GrownUp Pose", "f20448f1281efa8d")]
        [TestCase("go_home", "Walk Walk", "f3adbe05543dc7c0")]
        [TestCase("back_bag", "Walk", "67a0d547372416c0")]
        [TestCase("tree", "Walk Walk", "daba6167473b8354")]
        [TestCase("field", "Walk Face Pose Pose Calm", "587948a54d4b0ada")]
        [TestCase("building", "Run", "f7de4872709683ad")]
        [TestCase("route_post", "Walk Walk", "246f8c61e58b8002")]
        [TestCase("route_tree", "Walk", "cd308c1c8ccb479f")]
        [TestCase("route_field", "GrownUp Walk Walk Walk GrownUp", "588bfe471f3b97a2")]
        [TestCase("route_later", "Walk", "be0c060e2b52794a")]
        public void SchoolyardActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = schoolyard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash),
                key + " step kinds / step details");
        }

        // The Earthquake and Fire schoolyard starts keep their casts, places and Grown-ups.
        [Test]
        public void Schoolyard_KeepsTheEarthquakeAndFireStarts()
        {
            Assert.That(schoolyard.levelStarts.Select(s => s.level + " " + s.x + " " + s.y + " " + s.cast.name), Is.EqualTo(new[]
            {
                "Fire/Normal/3 270 0 Fire Normal 3 Cast",
                "Earthquake/Normal/4 190 0 Normal 4 Cast",
                "Earthquake/Hard/2 306 0 Hard 2 Cast",
                "Flood/Normal/4 273 -8 Flood Normal 4 Cast",
            }));
            foreach (var start in schoolyard.levelStarts.Where(s => s.level != "Flood/Normal/4"))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.facingLeft, Is.False, start.level + " starts facing right");
            }
        }

        // Flood Normal 4 (design N4): heavy Rain, the schoolyard Dark Sky and the moving Floodwater on the road past the
        // gate. The Teacher stands at the doorway and says the Orange warning in her bubble (TY-14, F4).
        [Test]
        public void FloodNormal4_HasItsOwnCast_WithTheMovingWaterTheDarkSkyAndTheTeacher()
        {
            var start = schoolyard.levelStarts.SingleOrDefault(s => s.level == "Flood/Normal/4");
            Assert.That(start, Is.Not.Null, "Flood Normal 4 starts in the schoolyard");
            Assert.That(start.cast, Is.Not.Null);
            foreach (var other in schoolyard.levelStarts.Where(s => s.level != "Flood/Normal/4"))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "Normal 4 has its own cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft), Is.EqualTo((StartX, StartRow, StudentPose.Idle, true)),
                "the Student starts at (273,238) facing left, toward the gate");
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.flood, Is.Not.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("Heavy False True"), "Flood has no Wind");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.Moving));
            Assert.That(start.flood.sky, Is.Not.Null);
            Assert.That(start.flood.sky.darkSky, Is.Not.Null);
            Assert.That(start.flood.sky.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_schoolyard"));
            Assert.That(start.flood.sky.rain, Is.Not.Null, "the Rain covers the view");
            Assert.That(start.flood.water, Is.Not.Null);
            Assert.That(start.flood.water.moving, Is.Not.Null);
            Assert.That(start.flood.water.movingFrames.Select(f => f.name), Is.EqualTo(new[]
                { "flood_schoolyard_0", "flood_schoolyard_1", "flood_schoolyard_2", "flood_schoolyard_3" }));
            Assert.That(FloodLayers.MovingFrameSeconds, Is.EqualTo(0.18f), "four frames at 180 ms");
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Teacher 211 10 Idle False" }), "teacher_idle at (211,220) facing right");
            var teacher = start.grownUps[0];
            Assert.That(start.flood.warner, Is.SameAs(teacher), "the Teacher says the warning");
            Assert.That(teacher.bubble, Is.Not.Null, "the Teacher has a speech bubble");
            Assert.That(start.flood.warning, Is.EqualTo(UIStrings.WarningTeacherOrange));
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(268f, 104f)), "the 67 x 26 Reaction");
            Assert.That(start.reactionPosition, Is.EqualTo(new Vector2(2f, 20f)), "the Happy Reaction's top left at (198,140)");
            foreach (var other in schoolyard.levelStarts.Where(s => s.level != "Flood/Normal/4"))
                Assert.That(other.cast.GetComponentsInChildren<FloodEffect>(true), Is.Empty, other.level + " has no Floodwater");
        }

        // The Flood Batch 3 table, normal-4: the Safe walk to the doorway, the two Unsafe stops before the flooded exit.
        [Test]
        public void FloodNormal4_ActOuts_FollowTheBatch3Table()
        {
            var safe = schoolyard.ActOutFor("wait_teacher");
            Assert.That(safe, Is.Not.Null, "wait_teacher");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Walk Pose Face Pose"));
            Assert.That(safe.steps.Take(2).Select(s => (s.x, s.y)), Is.EqualTo(new[] { (SafeWalkX, SafeWalkRow), (DoorwayX, DoorwayRow) }),
                "walk toward the Teacher, then up under the roof at the doorway");
            Assert.That(safe.steps[2].pose, Is.EqualTo(StudentPose.Wait), "wait under the roof");
            Assert.That(safe.steps[3].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.steps.Any(s => s.kind == ActOutStepKind.GrownUp), Is.False, "the Teacher stays at the doorway");

            var cross = schoolyard.ActOutFor("cross_water");
            Assert.That(cross, Is.Not.Null, "cross_water");
            Assert.That(ActOutFingerprint.Kinds(cross), Is.EqualTo("Walk Face Pose"));
            Assert.That((cross.steps[0].x, cross.steps[0].y), Is.EqualTo((CrossX, StartRow)), "stop before the flooded exit");
            Assert.That(cross.steps[1].faceLeft, Is.True);
            Assert.That(cross.steps[2].pose, Is.EqualTo(StudentPose.Wait));
            Assert.That((cross.stopAfter, cross.stopPose), Is.EqualTo((2, StudentPose.Wait)));

            var wade = schoolyard.ActOutFor("shoes_off");
            Assert.That(wade, Is.Not.Null, "shoes_off");
            Assert.That(ActOutFingerprint.Kinds(wade), Is.EqualTo("Walk Face Pose"));
            Assert.That((wade.steps[0].x, wade.steps[0].y), Is.EqualTo((WadeX, WadeRow)), "stop to reach for the shoes");
            Assert.That(wade.steps[1].faceLeft, Is.True);
            Assert.That(wade.steps[2].pose, Is.EqualTo(StudentPose.Crouch), "the reach for the shoes, never bare feet in water");
            Assert.That((wade.stopAfter, wade.stopPose), Is.EqualTo((2, StudentPose.Crouch)));
            Assert.That(wade.steps[0].x, Is.Not.EqualTo(cross.steps[0].x), "the two stops are at different x");
            foreach (var act in new[] { cross, wade })
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp), Is.False, act.key + ": the Teacher stays");
        }

        // Nobody stands in water: every actor at every stop and along every walk is at least 24 art pixels from the nearest
        // Floodwater pixel (the Floodwater palette in ArtSource/scripts/flood_fx.lua) in every frame of the moving water.
        [Test]
        public void FloodNormal4_EveryActor_IsAtLeast24PixelsFromTheWater_InEveryFrame()
        {
            var feet = new List<(string at, Vector2[] pixels)>();
            void Stop(string sprite, float x, float y, bool left) =>
                feet.Add((sprite + " at " + x + "," + y + (left ? " left" : ""), FeetPixels(sprite, x, y, left)));
            void Walk(string kind, float fromX, float fromY, float toX, float toY)
            {
                var n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(toX - fromX), Mathf.Abs(toY - fromY), 1f));
                for (var i = 0; i <= n; i++)
                for (var f = 0; f < 4; f++)
                    Stop(kind + "_walk_" + f, Mathf.Round(Mathf.Lerp(fromX, toX, i / (float)n)),
                        Mathf.Round(Mathf.Lerp(fromY, toY, i / (float)n)), toX < fromX);
            }

            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                foreach (var f in new[] { 0, 1 })
                {
                    Stop(kind + "_idle_" + f, StartX, StartRow, true);
                    Stop(kind + "_surprised_" + f, StartX, StartRow, true);
                    Stop(kind + "_wait_" + f, DoorwayX, DoorwayRow, true);
                    Stop(kind + "_happy_" + f, DoorwayX, DoorwayRow, false);
                    Stop(kind + "_wait_" + f, CrossX, StartRow, true);
                    Stop(kind + "_crouch_" + f, WadeX, WadeRow, true);
                }
                Walk(kind, StartX, StartRow, SafeWalkX, SafeWalkRow);
                Walk(kind, SafeWalkX, SafeWalkRow, DoorwayX, DoorwayRow);
                Walk(kind, StartX, StartRow, CrossX, StartRow);
                Walk(kind, StartX, StartRow, WadeX, WadeRow);
            }
            foreach (var f in new[] { 0, 1 })
                Stop("GrownUp/teacher_idle_" + f, TeacherX, TeacherY, false);

            for (var frame = 0; frame < 4; frame++)
            {
                var water = WaterGrid("Level/v2/flood_schoolyard_" + frame);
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
            if (!SpriteFeet.TryGetValue(sprite, out var cached))
            {
                var texture = Load(sprite);
                var all = new List<Vector2>();
                for (var py = 0; py < texture.height; py++)
                for (var px = 0; px < texture.width; px++)
                    if (texture.GetPixel(px, texture.height - 1 - py).a > 0f) all.Add(new Vector2(px, py));
                var lowest = all.Max(p => p.y);
                cached = (new Vector2(texture.width, texture.height), all.Where(p => p.y > lowest - 3f).ToArray());
                Object.DestroyImmediate(texture);
                SpriteFeet[sprite] = cached;
            }
            var (size, feet) = cached;
            return feet
                .Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), 230f - y - size.y + p.y))
                .ToArray();
        }

        static readonly Dictionary<string, (Vector2 size, Vector2[] feet)> SpriteFeet =
            new Dictionary<string, (Vector2 size, Vector2[] feet)>();

        static Texture2D Load(string sprite)
        {
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/" + sprite + ".png")), Is.True, sprite);
            return texture;
        }
    }
}
