using System;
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
    /// Typhoon Hard 1 adds the storm street (street_storm), the Fire barangay street redrawn for the storm, as a
    /// Setting of its own. These tests open the built Level scene and check that Fire Hard 6 on the street and Fire
    /// Hard 7 on street_after keep their Act-outs and starts: the same keys in the same order, the same step kinds
    /// and the same step details (a hash of every field of every step, see ActOutFingerprint).
    /// </summary>
    public class StreetActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";

        Scene scene;
        LevelSetting street;
        LevelSetting streetAfter;
        LevelSetting streetStorm;

        [OneTimeSetUp]
        public void OpenLevelScene()
        {
            scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Additive);
            var settings = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LevelSetting>(true)).ToList();
            street = settings.FirstOrDefault(setting => setting.key == "street_v2");
            streetAfter = settings.FirstOrDefault(setting => setting.key == "street_after_v2");
            streetStorm = settings.FirstOrDefault(setting => setting.key == "street_storm_v2");
            Assert.That(street, Is.Not.Null, "the Level scene has the street_v2 Setting");
            Assert.That(streetAfter, Is.Not.Null, "the Level scene has the street_after_v2 Setting");
        }

        [OneTimeTearDown]
        public void CloseLevelScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void FireStreets_KeepTheirActOutKeys()
        {
            // Flood Hard 7 adds its own four street Act-outs after Fire Hard 6's (StreetFloodAfterActOutTests).
            Assert.That(street.actOuts.Select(a => a.key).Take(4), Is.EqualTo(new[] { "go_watch", "film_it", "run_inside", "call_911" }));
            Assert.That(streetAfter.actOuts.Select(a => a.key),
                Is.EqualTo(new[] { "hide_firefighter", "back_cat", "run_home", "go_firefighter" }));
        }

        // Expected values were read from the Level scene built at commit 01b560a, before Typhoon Hard 1.
        [TestCase("street_v2", "go_watch", "Walk", "5e27bc42a22e02c4")]
        [TestCase("street_v2", "film_it", "Walk Pose", "637b35e952900300")]
        [TestCase("street_v2", "run_inside", "Run", "2abcc0e68916b0e0")]
        [TestCase("street_v2", "call_911", "Walk Face Pose Say GrownUp GrownUp Say Calm Say Pose", "6a09c6523ad4b03f")]
        [TestCase("street_after_v2", "go_firefighter", "Say GrownUp Say GrownUp Walk GrownUp GrownUp Face Calm Pose", "1a556e62cbb23c9c")]
        [TestCase("street_after_v2", "hide_firefighter", "Walk", "9cee48508880af5b")]
        [TestCase("street_after_v2", "back_cat", "Walk", "929e2969bf1cb5bf")]
        [TestCase("street_after_v2", "run_home", "Run", "173f7cb887572876")]
        public void FireStreetActOut_IsUnchanged(string setting, string key, string expectedKinds, string expectedHash)
        {
            var act = (setting == "street_v2" ? street : streetAfter).ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(expectedKinds), key + " step kinds");
            Assert.That(ActOutFingerprint.Hash(act), Is.EqualTo(expectedHash), key + " step details");
        }

        // Fire Hard 6 and Hard 7 keep their starts, with no Typhoon effect.
        [TestCase("street_v2", "Fire/Hard/6", "168 -3 street_roof_smoke", "Dad")]
        [TestCase("street_after_v2", "Fire/Hard/7", "191 0 street_cat,street_hiding_box", "Mom,Firefighter")]
        public void FireStreetLevels_KeepTheirStart(string setting, string level, string expectedStart, string grownUps)
        {
            var start = (setting == "street_v2" ? street : streetAfter).levelStarts.Single(s => s.level == level);
            Assert.That(start.x + " " + start.y + " " + string.Join(",", start.props.Select(p => p.key)),
                Is.EqualTo(expectedStart));
            Assert.That(string.Join(",", (start.grownUps ?? new GrownUpActor[0]).Select(g => g.kind.ToString())),
                Is.EqualTo(grownUps));
            Assert.That(start.typhoon, Is.Null);
        }

        // The storm street is its own Setting: Typhoon Hard 1 and Hard 6 play there, never on the Fire street. Hard 1's
        // Act-outs come first, and Hard 6's four come after them. Flood Hard 2 adds its start and four Act-outs last.
        [Test]
        public void StreetStorm_IsItsOwnSetting_WithTyphoonHard1ThenHard6_ThenFloodHard2()
        {
            Assert.That(streetStorm, Is.Not.Null, "the Level scene has the street_storm_v2 Setting");
            Assert.That(streetStorm.levelStarts.Select(s => s.level),
                Is.EqualTo(new[] { "Typhoon/Hard/1", "Typhoon/Hard/6", "Flood/Hard/2" }));
            Assert.That(streetStorm.actOuts.Select(a => a.key), Is.EqualTo(new[]
            {
                "evac_route", "back_for_toy", "run_ahead", "stay_home",
                "poke_stick", "move_branch", "puddle", "tell_dad_wire",
                "high_road", "cross_water", "flooded_bridge", "wade_barefoot",
            }));
            Assert.That(street.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/6", "Flood/Hard/7", "Flood/Easy/2" }));
            Assert.That(streetAfter.levelStarts.Select(s => s.level), Is.EqualTo(new[] { "Fire/Hard/7" }));
        }

        // Expected values were read from the Level scene built at commit ec6209e, before Typhoon Hard 6.
        [TestCase("evac_route", "GrownUp Walk Face Pose", "ed43d755ab192b2e")]
        [TestCase("back_for_toy", "Walk", "a1923766f45c0a66")]
        [TestCase("run_ahead", "Run", "1002616dcd52e4df")]
        [TestCase("stay_home", "Walk", "1a632dd27bb90d15")]
        public void TyphoonHard1ActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = streetStorm.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act),
                Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details");
        }

        // Typhoon Hard 1 keeps its start: x 210 on row 232, light Rain and the Dark Sky, Mom with the Go Bag and the Tanod.
        [Test]
        public void TyphoonHard1_KeepsItsStart()
        {
            var start = streetStorm.levelStarts.Single(s => s.level == "Typhoon/Hard/1");
            Assert.That(start.x + " " + start.y + " " + start.pose, Is.EqualTo("210 -2 Idle"));
            Assert.That(start.typhoon, Is.Not.Null);
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("Light False True"));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Mom 246 4 Idle", "Tanod 407 12 Megaphone" }));
            Assert.That(start.props, Is.Empty);
        }

        // Typhoon Hard 6 (design H6, Typhoon Batch 7): an "after" Level in still air with its own cast. No Rain, no Wind
        // and no Dark Sky: Batch 7 says Hard 6 uses the still background after the Rain, and its sheet shows the plain sky
        // with the tree still. The wire, the branch on it, the puddle and the stick lie where Batch 7 puts them. Dad stands
        // at (72,224) and the Tanod at (435,219).
        [Test]
        public void TyphoonHard6_HasItsOwnCast_InStillAir_WithTheWireBranchPuddleStick_DadAndTheTanod()
        {
            var start = streetStorm.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/6");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 6 starts on street_storm");
            var hard1 = streetStorm.levelStarts.Single(s => s.level == "Typhoon/Hard/1");
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Typhoon Hard 6 Cast"));
            Assert.That(start.cast, Is.Not.SameAs(hard1.cast), "each Level has its own cast");
            Assert.That(start.x + " " + start.y + " " + start.pose, Is.EqualTo("128 -2 Idle"), "the Student starts at (128,232)");
            Assert.That(start.typhoon, Is.Not.Null, "an \"after\" Typhoon Level starts still (StartStill)");
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("None False False"));
            Assert.That(start.typhoon.layers == null || !start.typhoon.layers.HasLayers, Is.True, "no layer to show");
            Assert.That(start.props.Select(p => p.key), Is.EqualTo(new[]
            {
                "typhoon_street_wire", "typhoon_street_branch", "typhoon_street_puddle", "typhoon_street_stick",
            }));
            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose),
                Is.EqualTo(new[] { "Dad 72 6 Idle", "Tanod 435 11 Idle" }));
            var dad = start.grownUps.Single(g => g.kind == GrownUpKind.Dad);
            Assert.That(dad.frames.phone.Select(f => f.name), Is.EqualTo(new[] { "dad_phone_0", "dad_phone_1" }));
            Assert.That(start.reactionSize, Is.EqualTo(new UnityEngine.Vector2(268f, 104f)), "the 67 x 26 Reaction");
        }

        // The Safe Act-out: the Student steps back and walks to Dad, calls "Dad, a wire!", and only then does Dad play his
        // phone pose (the 911 call). He says nothing. No other Act-out uses the phone.
        [Test]
        public void TyphoonHard6_DadsPhone_OnlyInTellDadWire_AfterTheStudentsLine()
        {
            var safe = streetStorm.ActOutFor("tell_dad_wire");
            Assert.That(safe, Is.Not.Null, "tell_dad_wire");
            var walks = safe.steps.Where(s => s.kind == ActOutStepKind.Walk).Select(s => s.x + " " + s.y);
            Assert.That(walks, Is.EqualTo(new[] { "123 -2", "99 -2" }), "steps back to 123, then walks to Dad at 99");
            var say = Array.FindIndex(safe.steps, s => s.kind == ActOutStepKind.Say && s.grownUp == null);
            Assert.That(say, Is.GreaterThanOrEqualTo(0));
            Assert.That(safe.steps[say].line, Is.EqualTo("Dad, a wire!"));
            var phone = Array.FindIndex(safe.steps, IsDadPhone);
            Assert.That(phone, Is.GreaterThan(say), "Dad calls after the Student's line");
            Assert.That(safe.steps[phone].seconds, Is.GreaterThanOrEqualTo(1.5f), "long enough to read as a call");
            Assert.That(safe.steps.Any(s => s.kind == ActOutStepKind.Say && s.grownUp != null), Is.False, "Dad says nothing");
            foreach (var act in streetStorm.actOuts.Where(a => a.key != "tell_dad_wire"))
                Assert.That(act.steps.Any(IsDadPhone), Is.False, act.key + ": no phone call");
        }

        // ------------------------------------------------------------------------------------------------------------
        // Clearances on occupied art pixels, as Typhoon Batch 7 and Batch 10 measure them. Art pixels from the upper left.

        /// <summary>The opaque pixels of a PNG under Assets/Art, placed with their top-left at (left, top).</summary>
        internal static List<Vector2Int> Opaque(string art, int left, int top, bool mirror = false)
        {
            var texture = new Texture2D(2, 2);
            Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/Art/" + art + ".png")), Is.True, art);
            var pixels = new List<Vector2Int>();
            for (var y = 0; y < texture.height; y++)
                for (var x = 0; x < texture.width; x++)
                    if (texture.GetPixel(x, y).a > 0.5f)
                        pixels.Add(new Vector2Int(left + (mirror ? texture.width - 1 - x : x), top + texture.height - 1 - y));
            UnityEngine.Object.DestroyImmediate(texture);
            return pixels;
        }

        /// <summary>The smallest distance between two sets of pixels, between their pixel centres.</summary>
        internal static float Distance(List<Vector2Int> a, List<Vector2Int> b)
        {
            var best = float.MaxValue;
            foreach (var p in a)
                foreach (var q in b)
                {
                    var d = (p - q).sqrMagnitude;
                    if (d < best) best = d;
                }
            return Mathf.Sqrt(best);
        }

        /// <summary>The Student's frames an Act-out can show while it walks, stops and reacts, both ways round.</summary>
        internal static IEnumerable<(string art, bool mirror)> StudentFrames()
        {
            foreach (var kind in new[] { "boy", "girl" })
                foreach (var pose in new[] { "idle_0", "idle_1", "walk_0", "walk_1", "walk_2", "walk_3", "wait_0", "wait_1",
                             "crouch_0", "crouch_1", "call_0", "call_1", "happy_0", "happy_1" })
                    foreach (var mirror in new[] { false, true })
                        yield return ("Student/" + kind + "_" + pose, mirror);
        }

        static List<List<Vector2Int>> studentFrames;

        /// <summary>
        /// The least distance from every Student frame swept over each whole art pixel between fromX and toX (feet centre on
        /// row feetY, the 32 x 50 frame) to the hazard's opaque pixels. A distance field over the swept area keeps it quick.
        /// </summary>
        internal static float SweptClearance(float fromX, float toX, int feetY, List<Vector2Int> hazard)
        {
            studentFrames ??= StudentFrames().Select(f => Opaque(f.art, 0, 0, f.mirror)).ToList();
            var lo = Mathf.RoundToInt(Mathf.Min(fromX, toX));
            var hi = Mathf.RoundToInt(Mathf.Max(fromX, toX));
            int left = lo - 16, top = feetY - 50, width = hi - lo + 32, height = 50;
            var field = new float[width, height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var cell = new Vector2Int(left + x, top + y);
                    var best = int.MaxValue;
                    foreach (var q in hazard) best = Mathf.Min(best, (cell - q).sqrMagnitude);
                    field[x, y] = best;
                }
            var least = float.MaxValue;
            for (var feet = lo; feet <= hi; feet++)
                foreach (var frame in studentFrames)
                    foreach (var p in frame)
                        least = Mathf.Min(least, field[p.x + feet - 16 - left, p.y]);
            return Mathf.Sqrt(least);
        }

        /// <summary>A prop's top-left in art pixels: props sit bottom-left in the 1920 x 1080 cast, 4 units a pixel.</summary>
        internal static Vector2Int PropTopLeft(LevelProp prop)
        {
            var r = (RectTransform)prop.transform;
            return new Vector2Int(Mathf.RoundToInt(r.anchoredPosition.x / 4f),
                Mathf.RoundToInt((1080f - r.anchoredPosition.y) / 4f - r.sizeDelta.y / 4f));
        }

        List<Vector2Int> Hard6Prop(string key, string art)
        {
            var start = streetStorm.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/6");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 6 starts on street_storm");
            var prop = start.props.SingleOrDefault(p => p.key == key);
            Assert.That(prop, Is.Not.Null, key);
            var at = PropTopLeft(prop);
            return Opaque("Level/v2/" + art, at.x, at.y);
        }

        // Batch 7's places: the wire at (289,63), the branch at (300,202), the puddle at (214,222) and the stick at (142,225).
        [Test]
        public void TyphoonHard6_PropsLieWhereBatch7PutsThem()
        {
            var start = streetStorm.levelStarts.SingleOrDefault(s => s.level == "Typhoon/Hard/6");
            Assert.That(start, Is.Not.Null, "Typhoon Hard 6 starts on street_storm");
            Assert.That(start.props.Select(p => p.key + " " + PropTopLeft(p)), Is.EqualTo(new[]
            {
                "typhoon_street_wire (289, 63)", "typhoon_street_branch (300, 202)", "typhoon_street_puddle (214, 222)",
                "typhoon_street_stick (142, 225)",
            }));
        }

        // Batch 7: the puddle's nearest edge is 46.0 art pixels from the wire (both ripple frames), so water near the wire
        // never reaches it on screen. The ticket asks for at least 40.
        [Test]
        public void TyphoonHard6_ThePuddleLies46PixelsFromTheWire()
        {
            var wire = Hard6Prop("typhoon_street_wire", "street_storm_wire");
            foreach (var frame in new[] { "street_storm_puddle_0", "street_storm_puddle_1" })
            {
                var puddle = Hard6Prop("typhoon_street_puddle", frame);
                var gap = Distance(puddle, wire);
                Assert.That(gap, Is.GreaterThanOrEqualTo(40f), frame);
                Assert.That(gap, Is.EqualTo(46f).Within(0.05f), frame + ": Batch 7's 46.0");
            }
        }

        // Batch 7: the closest clearance from the whole swept Student frame to the wire, the branch and the puddle is 42.0
        // art pixels, over every pose of every Act-out of Hard 6 for the boy and the girl, both ways round.
        [Test]
        public void TyphoonHard6_EveryActOutKeepsTheStudent42PixelsFromTheWireBranchAndPuddle()
        {
            var hazards = new[]
            {
                ("the wire", Hard6Prop("typhoon_street_wire", "street_storm_wire")),
                ("the branch", Hard6Prop("typhoon_street_branch", "street_storm_branch")),
                ("the puddle", Hard6Prop("typhoon_street_puddle", "street_storm_puddle_0")
                    .Concat(Hard6Prop("typhoon_street_puddle", "street_storm_puddle_1")).ToList()),
            };
            var least = float.MaxValue;
            foreach (var (from, to) in new[] { (128f, 139f), (128f, 158f), (128f, 154f), (128f, 99f) })
                foreach (var (name, hazard) in hazards)
                {
                    var gap = SweptClearance(from, to, 232, hazard);
                    Assert.That(gap, Is.GreaterThanOrEqualTo(40f), from + " to " + to + ", " + name);
                    least = Mathf.Min(least, gap);
                }
            Assert.That(least, Is.GreaterThanOrEqualTo(42f), "Batch 7's closest clearance, 42.0");
        }

        // Ticket 14: the stick shows in full beside the Student at the start, so the Learner sees it before "Poke it with a
        // stick" shows in the Action Bar. The Student stands in its idle frames there, the boy or the girl.
        [TestCase("boy")]
        [TestCase("girl")]
        public void TyphoonHard6_TheStudentsStartDoesNotCoverTheStick(string kind)
        {
            var stick = Hard6Prop("typhoon_street_stick", "street_storm_stick");
            var start = streetStorm.levelStarts.Single(s => s.level == "Typhoon/Hard/6");
            int left = Mathf.RoundToInt(start.x) - 16, top = 230 - Mathf.RoundToInt(start.y) - 50;
            foreach (var pose in new[] { "idle_0", "idle_1" })
                foreach (var mirror in new[] { false, true })
                    Assert.That(Distance(Opaque("Student/" + kind + "_" + pose, left, top, mirror), stick),
                        Is.GreaterThanOrEqualTo(4f), pose + ", mirrored " + mirror + ": the Student's start and the stick");
        }

        static bool IsDadPhone(ActOutStep s) =>
            s.kind == ActOutStepKind.GrownUp && s.grownUp != null && s.grownUp.kind == GrownUpKind.Dad
            && s.grownUpAction == GrownUpAction.Pose && s.grownUpPose == GrownUpPose.Phone;

        // ADR 0005: no Unsafe Act-out reaches the wire, the branch, the stick or the puddle. They only walk on the Student's
        // row and stop short; nothing picks up, moves or hides a prop, and no Grown-up acts. The stick stop crouches.
        [TestCase("poke_stick", 139f, "Walk Face Pose")]
        [TestCase("move_branch", 158f, "Walk")]
        [TestCase("puddle", 154f, "Walk")]
        public void TyphoonHard6_UnsafeActOuts_StopShort_AndTouchNoProp(string key, float stopX, string kinds)
        {
            var act = streetStorm.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(kinds), key);
            Assert.That(act.stopAfter, Is.EqualTo(act.steps.Length - 1), key + " stops after its last step");
            var walk = act.steps.Single(s => s.kind == ActOutStepKind.Walk);
            Assert.That(walk.x + " " + walk.y, Is.EqualTo(stopX + " -2"), key + " stops on the Student's row");
            foreach (var step in act.steps)
            {
                Assert.That(step.target, Is.Null, key + ": no prop is touched");
                Assert.That(step.grownUp, Is.Null, key + ": no Grown-up acts");
                Assert.That(step.kind, Is.Not.EqualTo(ActOutStepKind.Say), key + ": no line");
            }
            if (key == "poke_stick")
            {
                Assert.That(act.steps[2].pose, Is.EqualTo(StudentPose.Crouch), "crouches by the stick");
                Assert.That(act.stopPose, Is.EqualTo(StudentPose.Crouch), "and stays crouched, never picking it up");
            }
        }
    }
}
