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
    /// Flood Normal 1 (the ball in the still Floodwater) adds its Act-outs and its own cast to the yard. These tests open the
    /// built Level scene and check that the Fire Hard 4, Typhoon Easy 2 and Typhoon Hard 7 Act-outs and starts stay as they
    /// were (see ActOutFingerprint), that Normal 1 follows the Flood Batch 3 normal-1 table in ArtSource/README-rollout.md,
    /// with the Reaction place the user chose on 2026-12-10, that the still Floodwater shows its two sheen frames at 400 ms
    /// with the floating ball, that every stop and walk keeps at least 24 art pixels from the water and the ball, and that
    /// every Reaction leaves Mom's head in view and stays clear of the Caption, the Hint and the Pause button.
    /// </summary>
    public class YardFloodActOutTests
    {
        const string LevelScene = "Assets/Scenes/Level.unity";
        const float Px = 4f;

        // Normal 1's one Act-out line (UIStrings.ActOutMomMyBall), approved on 2026-12-08.
        const string MomMyBall = "Mom, my ball!";

        // The Fire Hard 4, Typhoon Easy 2 and Typhoon Hard 7 Act-outs, in the order the builder adds them.
        static readonly string[] EarlierKeys =
        {
            "run_help", "stop_drop_roll", "beat_hands", "wave_arms",
            "bring_inside", "play_ball",
            "stay_mom", "roof_sheet", "enter_shed", "sweep_glass",
        };

        static readonly string[] NormalOneKeys = { "leave_ball", "wade_ball", "splash_water" };

        // Flood Batch 3's normal-1 table, as the centre x of the feet and the foot row. A foot row r is the height 230 - r
        // above the floor line. Mom's feet are on row 226; she starts off-screen at x -18 and walks in through x 20.
        const float StartX = 135f, Row = 231f, CallX = 117f, WadeX = 186f, SplashX = 163f;
        const float MomStartX = -18f, MomViaX = 20f, MomEndX = 89f, MomRow = 226f;

        // The ball and its ripple float on the water at (309,208), 16 x 11, two frames at 400 ms.
        static readonly Rect BallRect = new Rect(309f, 208f, 16f, 11f);

        // Batch 3's 67 x 26 Happy Reaction at (84,150) covered Mom's head at the ending, so every Normal 1 bubble sits at
        // the same offset from the Student, right of Mom's head: (104,150) at x 117 (user, 2026-12-10).
        static readonly Rect SafeReaction = new Rect(104f, 150f, 67f, 26f);
        static readonly Rect WadeReaction = new Rect(173f, 150f, 67f, 26f);
        static readonly Rect SplashReaction = new Rect(150f, 150f, 67f, 26f);

        // The Caption, the Hint button and the Pause button in art pixels on a 2400 x 1080 screen, where the top 54 rows are
        // cropped (ticket 12's rectangles), and on a 1920 x 1080 screen, where all three sit higher (Caption to row 63, Hint
        // rows 72 to 92, Pause to row 33).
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

        LevelStart NormalOne()
        {
            var start = yard.levelStarts.SingleOrDefault(s => s.level == "Flood/Normal/1");
            Assert.That(start, Is.Not.Null, "Flood Normal 1 starts in the yard");
            return start;
        }

        [Test]
        public void Yard_KeepsTheFireAndTyphoonActOutsFirst_ThenAddsFloodNormal1s()
        {
            var keys = yard.actOuts.Select(a => a.key).ToArray();
            Assert.That(keys.Take(EarlierKeys.Length), Is.EqualTo(EarlierKeys));
            // Flood Easy 3 adds its own two keys after Normal 1's (YardFloodEasyActOutTests).
            Assert.That(keys.Skip(EarlierKeys.Length).Take(NormalOneKeys.Length), Is.EqualTo(NormalOneKeys));
            Assert.That(keys.Skip(EarlierKeys.Length + NormalOneKeys.Length), Is.EqualTo(new[] { "leave_water", "tip_water" }));
            Assert.That(yard.shaker, Is.Null, "the yard never shakes");
        }

        // Expected values were read from the Level scene built at commit c39596b, before Flood Normal 1.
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
        public void FireAndTyphoonYardActOut_IsUnchanged(string key, string expectedKinds, string expectedHash)
        {
            var act = yard.ActOutFor(key);
            Assert.That(act, Is.Not.Null, key);
            var actual = ActOutFingerprint.Kinds(act) + " / " + ActOutFingerprint.Hash(act);
            Assert.That(actual, Is.EqualTo(expectedKinds + " / " + expectedHash), key + " step kinds / step details: " + actual);
        }

        // Fire Hard 4, Typhoon Easy 2 and Typhoon Hard 7 keep their casts, places, props and Grown-ups, and none shows the
        // Flood. Expected values were read from the Level scene built at commit c39596b.
        [Test]
        public void Yard_KeepsTheFireAndTyphoonStarts_WithoutTheFlood()
        {
            var described = yard.levelStarts.Where(s => !s.level.StartsWith("Flood/")).Select(Describe).ToArray();
            Assert.That(described, Is.EqualTo(new[]
            {
                "Fire/Hard/4 181 0 Surprised False Fire Hard 4 Cast | yard_siga sleeve_flame |  | (0.00, 8.00) (0.00, 0.00) False"
                + " | None False False",
                "Typhoon/Easy/2 180 0 Idle False Typhoon Easy 2 Cast"
                + " | typhoon_yard_rope typhoon_yard_ball typhoon_yard_chair typhoon_yard_pail | Dad 403 17 Kneel False"
                + " | (48.00, 8.00) (0.00, 0.00) False | None True True",
                "Typhoon/Hard/7 154 0 Idle False Typhoon Hard 7 Cast"
                + " | typhoon_yard_shed typhoon_yard_broom typhoon_yard_roof_sheet typhoon_yard_glass"
                + " | Mom 94 5 Idle False Dad 191 22 Idle False | (0.00, 80.00) (268.00, 104.00) False | None False False",
            }), string.Join(" || ", described));
            foreach (var start in yard.levelStarts.Where(s => !s.level.StartsWith("Flood/")))
            {
                Assert.That(start.flood, Is.Null, start.level);
                Assert.That(start.floodwater, Is.EqualTo(Floodwater.None), start.level);
                Assert.That(start.cast.GetComponentsInChildren<FloodLayers>(true), Is.Empty, start.level + " has no Floodwater");
                Assert.That(start.props.Any(p => p.transform.parent.name.StartsWith("Flood")), Is.False, start.level);
                Assert.That(start.grownUps.Any(g => g.transform.parent.name.StartsWith("Flood")), Is.False,
                    start.level + " has no Flood Mom");
            }
        }

        static string Describe(LevelStart s) =>
            s.level + " " + s.x + " " + s.y + " " + s.pose + " " + s.facingLeft + " " + s.cast.name
            + " | " + string.Join(" ", s.props.Select(p => p.key))
            + " | " + string.Join(" ", s.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft))
            + " | " + s.reactionPosition + " " + s.reactionSize + " " + s.mirrorReactionAtRightEdge
            + " | " + s.rain + " " + s.wind + " " + s.darkSky;

        // Flood Normal 1 (design N1): its own cast, inactive until the Level starts, with the Flood effect (heavy Rain, the
        // yard's Dark Sky and the still Floodwater with the floating ball) and its own Mom off-screen left. The Student
        // starts idle at (135,231) facing right.
        [Test]
        public void FloodNormal1_HasItsOwnCast_WithTheStillFloodwaterTheBallAndMom()
        {
            var start = NormalOne();
            Assert.That(start.cast, Is.Not.Null);
            Assert.That(start.cast.name, Is.EqualTo("Flood Normal 1 Cast"));
            Assert.That(start.cast.activeSelf, Is.False, "the Flood cast is inactive until its Level starts");
            foreach (var other in yard.levelStarts.Where(s => s != start))
                Assert.That(start.cast, Is.Not.SameAs(other.cast), "the Flood cast is its own cast");
            Assert.That((start.x, start.y, start.pose, start.facingLeft),
                Is.EqualTo((StartX, Height(Row), StudentPose.Idle, false)), "the Student starts at (135,231) facing right");
            Assert.That(start.flood, Is.Not.Null, "Normal 1 starts the Flood effect");
            Assert.That(start.flood.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(start.typhoon, Is.Null);
            Assert.That(start.fire, Is.Null);
            Assert.That(start.arrival, Is.Null, "Mom walks in only in the Safe Act-out");
            Assert.That(start.rain + " " + start.wind + " " + start.darkSky, Is.EqualTo("Heavy False True"),
                "heavy Rain and the Dark Sky, no Wind");
            Assert.That(start.floodwater, Is.EqualTo(Floodwater.Still));
            Assert.That(start.props ?? new LevelProp[0], Is.Empty, "the ball is not a prop: Try Again leaves it as it is");
            Assert.That(start.flood.warner, Is.Null, "no warning: the Caption tells the situation");

            var water = start.flood.water;
            Assert.That(water, Is.Not.Null);
            Assert.That(water.still, Is.Not.Null, "the still Floodwater");
            Assert.That(water.seep == null && water.moving == null, Is.True, "only the still form");
            Assert.That(water.stillFrames.Select(f => f.name), Is.EqualTo(new[] { "flood_yard_0", "flood_yard_1" }));
            Assert.That(ArtRect(water.still.rectTransform), Is.EqualTo(new Rect(0f, 0f, 480f, 270f)), "full-size at (0,0)");
            Assert.That(water.fullFromStart, Is.False, "the still Floodwater fades in");

            var ball = water.GetComponentsInChildren<SpriteAnimator>(true).SingleOrDefault();
            Assert.That(ball, Is.Not.Null, "the ball floats in the Flood layers, so it fades in with the water");
            Assert.That(ball.name, Is.EqualTo("Ball"));
            Assert.That(ball.frames.Select(f => f.name), Is.EqualTo(new[] { "flood_ball_0", "flood_ball_1" }));
            Assert.That(ball.framesPerSecond, Is.EqualTo(1f / 0.4f).Within(0.001f), "400 ms frames");
            Assert.That(ball.randomStart, Is.False, "the ball does not start on a random frame");
            Assert.That(ArtRect((RectTransform)ball.transform), Is.EqualTo(BallRect), "the ball at (309,208)");
            Assert.That(ball.transform.GetSiblingIndex(), Is.GreaterThan(water.still.transform.GetSiblingIndex()),
                "the ball is drawn over the water");

            var sky = start.flood.sky;
            Assert.That(sky, Is.Not.Null);
            Assert.That(sky.transform.IsChildOf(start.cast.transform), Is.True);
            Assert.That(sky.darkSky.sprite.name, Is.EqualTo("typhoon_dark_sky_yard"), "the yard's own Dark Sky");
            Assert.That(sky.heavyRainFrames.Select(f => f.name),
                Is.EqualTo(new[] { "typhoon_rain_heavy_0", "typhoon_rain_heavy_1", "typhoon_rain_heavy_2" }));
            Assert.That(sky.rain, Is.Not.Null);
            Assert.That(sky.sway ?? new TyphoonSway[0], Is.Empty, "no Wind: nothing sways");
            Assert.That(sky.leaves ?? new Image[0], Is.Empty, "no Wind: no leaves");
            Assert.That(sky.window, Is.Null, "the yard has no window view");

            Assert.That(start.grownUps.Select(g => g.kind + " " + g.startX + " " + g.startY + " " + g.startPose + " " + g.startFacingLeft),
                Is.EqualTo(new[] { "Mom " + MomStartX + " " + Height(MomRow) + " Idle False" }),
                "Mom starts at (-18,226) facing right");
            var mom = start.grownUps[0];
            Assert.That(mom.transform.IsChildOf(start.cast.transform), Is.True, "Mom is in the Flood cast");
            Assert.That(MomStartX + 18f, Is.LessThanOrEqualTo(0f), "Mom's 36-pixel frame starts wholly off-screen left");
            foreach (var other in yard.levelStarts.Where(s => s != start))
                Assert.That(other.grownUps.Contains(mom), Is.False, "Flood's Mom is not shared with " + other.level);
            Assert.That(start.reactionSize, Is.EqualTo(new Vector2(67f, 26f) * Px), "Batch 3's 67 x 26 bubble");
        }

        // The still form (design F3, Flood Batch 3): two full-size sheen frames at 400 ms that follow the layer clock, so Pause
        // stops them. Selecting it shows only the still water.
        [Test]
        public void StillFloodwater_ShowsTwoSheenFrames_At400Ms()
        {
            Assert.That(FloodLayers.StillFrameSeconds, Is.EqualTo(0.4f));
            var root = new GameObject("Flood Layers Test", typeof(RectTransform));
            try
            {
                var layers = root.AddComponent<FloodLayers>();
                layers.opacity = root.AddComponent<CanvasGroup>();
                layers.stillFrames = new[] { "flood_yard_0", "flood_yard_1" }
                    .Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level/v2/" + n + ".png")).ToArray();
                Assert.That(layers.stillFrames.All(f => f != null), Is.True, "the flood_yard frames are imported as sprites");
                layers.still = new GameObject("Still", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                layers.still.transform.SetParent(root.transform);
                layers.moving = new GameObject("Moving", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                layers.moving.transform.SetParent(root.transform);

                layers.Select(Floodwater.Still);
                Assert.That(layers.still.gameObject.activeSelf && !layers.moving.gameObject.activeSelf, Is.True);
                Assert.That(layers.HasLayers, Is.True);
                foreach (var (seconds, frame) in new[] { (0f, 0), (0.39f, 0), (0.41f, 1), (0.79f, 1), (0.81f, 0), (1.21f, 1) })
                {
                    layers.ShowAt(seconds);
                    Assert.That(layers.StillFrame, Is.EqualTo(frame), seconds + " s");
                    Assert.That(layers.still.sprite.name, Is.EqualTo("flood_yard_" + frame), seconds + " s");
                }
                layers.ShowAt(FloodLayers.FadeSeconds * 0.5f);
                Assert.That(layers.opacity.alpha, Is.EqualTo(0.5f).Within(0.001f), "the still water fades in");

                layers.Select(Floodwater.Moving);
                Assert.That(layers.still.gameObject.activeSelf, Is.False, "the moving form hides the still water");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // The Flood Batch 3 normal-1 table: the Safe turn away and call, Mom walking in from off-screen left through (20,226)
        // to (89,226), and the ending beside her facing right; the Wade reach on the grass; and the Splash run-start (a fast
        // walk, as StudentPose has no Run) to a still Wait stop on the grass (user, 2026-12-10).
        [Test]
        public void FloodNormal1_ActOuts_FollowTheBatch3Table()
        {
            var start = NormalOne();
            var mom = start.grownUps.Single();

            var safe = yard.ActOutFor("leave_ball");
            Assert.That(safe, Is.Not.Null, "leave_ball");
            Assert.That(ActOutFingerprint.Kinds(safe), Is.EqualTo("Walk Face Pose Say Pose GrownUp GrownUp Wait Face Pose"));
            Assert.That((safe.steps[0].x, safe.steps[0].y), Is.EqualTo((CallX, Height(Row))), "turn away from the water");
            Assert.That(safe.steps[1].faceLeft, Is.True, "the call faces left, toward Mom");
            Assert.That(safe.steps[2].pose, Is.EqualTo(StudentPose.Call));
            Assert.That(safe.steps[3].line, Is.EqualTo(MomMyBall), "the Student says the line in the call");
            Assert.That(safe.steps[3].grownUp, Is.Null);
            Assert.That(safe.steps[4].pose, Is.EqualTo(StudentPose.Idle));
            var walks = safe.steps.Where(s => s.kind == ActOutStepKind.GrownUp).ToArray();
            Assert.That(walks.All(s => s.grownUp == mom && s.grownUpAction == GrownUpAction.Walk), Is.True, "Mom walks in");
            Assert.That(walks.Select(s => (s.x, s.y)), Is.EqualTo(new[] { (MomViaX, Height(MomRow)), (MomEndX, Height(MomRow)) }),
                "Mom walks in from the left through (20,226) to (89,226)");
            Assert.That(safe.steps[8].faceLeft, Is.False, "the ending faces right");
            Assert.That(safe.EndPose, Is.EqualTo(StudentPose.Happy));
            Assert.That(safe.stopAfter, Is.LessThan(0), "the Safe Act-out plays to its end");
            Assert.That(safe.placeReaction, Is.False, "the Happy Reaction uses the Level's place");

            foreach (var (key, kind, x, pose) in new[]
            {
                ("wade_ball", ActOutStepKind.Walk, WadeX, StudentPose.Reach),
                ("splash_water", ActOutStepKind.FastWalk, SplashX, StudentPose.Wait),
            })
            {
                var act = yard.ActOutFor(key);
                Assert.That(act, Is.Not.Null, key);
                Assert.That(ActOutFingerprint.Kinds(act), Is.EqualTo(kind + " Face Pose"), key);
                Assert.That((act.steps[0].x, act.steps[0].y), Is.EqualTo((x, Height(Row))), key + " stops on the grass");
                Assert.That(act.steps[1].faceLeft, Is.False, key + " faces the water");
                Assert.That(act.steps[2].pose, Is.EqualTo(pose), key);
                Assert.That((act.stopAfter, act.stopPose), Is.EqualTo((2, pose)), key);
                Assert.That(act.placeReaction, Is.False, key + " shows the Reaction at the Level's place");
                Assert.That(act.steps.Any(s => s.kind == ActOutStepKind.GrownUp || s.grownUp != null), Is.False,
                    key + ": Mom stays off-screen");
            }
            foreach (var key in NormalOneKeys)
                Assert.That(yard.ActOutFor(key).steps.Any(s => s.target != null), Is.False, key + " touches nothing");
        }

        // Nobody stands in the water and no hand reaches the water or the ball: at every stop and pose, in every frame, and
        // at every point of every walk, each opaque pixel of the boy and the girl keeps at least 24 art pixels from every
        // opaque pixel of flood_yard (both frames) and flood_ball (both frames). Batch 3 measured 42.2 for Wade and 57.9 for
        // Splash; measured here over both frames of every pose, the Wade reach (34.0) is the smallest gap, then the walks (35.2).
        [Test]
        public void FloodNormal1_EveryStopAndWalk_Keeps24PixelsFromTheWaterAndTheBall()
        {
            var water = Opaque("Level/v2/flood_yard_0").pixels.Concat(Opaque("Level/v2/flood_yard_1").pixels).ToArray();
            var ball = Opaque("Level/v2/flood_ball_0").pixels.Concat(Opaque("Level/v2/flood_ball_1").pixels)
                .Select(p => p + BallRect.position).ToArray();
            var things = new Dictionary<string, Vector2[]> { { "the water", LeftEdge(water) }, { "the ball", LeftEdge(ball) } };
            var least = float.MaxValue;
            foreach (var kind in new[] { "Student/boy", "Student/girl" })
            {
                var stops = new List<(string sprite, float x, bool left)>();
                foreach (var f in new[] { 0, 1 })
                {
                    stops.Add((kind + "_idle_" + f, StartX, false));
                    stops.Add((kind + "_call_" + f, CallX, true));
                    stops.Add((kind + "_idle_" + f, CallX, true));
                    stops.Add((kind + "_happy_" + f, CallX, false));
                    stops.Add((kind + "_reach_" + f, WadeX, false));
                    stops.Add((kind + "_wait_" + f, SplashX, false));
                }
                foreach (var f in new[] { 0, 1, 2, 3 })
                {
                    for (var x = CallX; x <= StartX; x++) stops.Add((kind + "_walk_" + f, x, true));
                    for (var x = StartX; x <= WadeX; x++) stops.Add((kind + "_walk_" + f, x, false));
                }
                foreach (var (sprite, x, left) in stops)
                {
                    var (size, pixels) = Opaque(sprite);
                    var placed = Place(pixels, size, x, Row, left);
                    foreach (var thing in things)
                    {
                        Assert.That(placed.Max(p => p.x), Is.LessThan(thing.Value.Min(p => p.x)), "everyone stays left of " + thing.Key);
                        var gap = Gap(RightEdge(placed), thing.Value);
                        least = Mathf.Min(least, gap);
                        Assert.That(gap, Is.GreaterThanOrEqualTo(24f), sprite + " at " + x + " is " + gap + " pixels from " + thing.Key);
                    }
                }
            }
            TestContext.WriteLine("Least gap to the water or the ball: " + least);
        }

        // Every Normal 1 bubble (the call line, the Happy Reaction and the Wade and Splash Reactions) leaves Mom's head in view
        // at the ending (the top 20 rows of mom_idle's opaque pixels at (89,226)), keeps the ball in view, stays below the
        // 2400 x 1080 crop and clear of the Caption, the Hint and the Pause button at 2400 x 1080 and 1920 x 1080, and sits
        // above the Student's frame.
        [Test]
        public void FloodNormal1_Reactions_LeaveMomsHeadInView_AndClearTheCaptionHintAndPause()
        {
            var start = NormalOne();
            Assert.That(ReactionAt(start, null, CallX), Is.EqualTo(SafeReaction), "the call line");
            Assert.That(ReactionAt(start, yard.ActOutFor("leave_ball"), CallX), Is.EqualTo(SafeReaction), "the Happy Reaction");
            Assert.That(ReactionAt(start, yard.ActOutFor("wade_ball"), WadeX), Is.EqualTo(WadeReaction), "the Wade Reaction");
            Assert.That(ReactionAt(start, yard.ActOutFor("splash_water"), SplashX), Is.EqualTo(SplashReaction), "the Splash Reaction");

            var head = HeadPixels("GrownUp/mom_idle_0", MomEndX, MomRow).Concat(HeadPixels("GrownUp/mom_idle_1", MomEndX, MomRow)).ToArray();
            foreach (var (name, reaction) in new[]
            {
                ("leave_ball", SafeReaction), ("wade_ball", WadeReaction), ("splash_water", SplashReaction),
            })
            {
                foreach (var p in head)
                    Assert.That(reaction.Contains(p + new Vector2(0.5f, 0.5f)), Is.False,
                        name + ": the bubble " + reaction + " covers Mom's head at " + p);
                Assert.That(reaction.Overlaps(BallRect), Is.False, name + " keeps the ball in view");
                Assert.That(reaction.yMin, Is.GreaterThanOrEqualTo(54f), name + " stays below the 2400 x 1080 crop");
                Assert.That(reaction.xMin >= 0f && reaction.xMax <= 480f, Is.True, name + " stays on screen");
                foreach (var ui in new[] { Caption2400, Hint2400, Pause2400, Caption1920, Hint1920, Pause1920 })
                    Assert.That(reaction.Overlaps(ui), Is.False, name + ": the bubble " + reaction + " covers " + ui);
                Assert.That(reaction.yMax, Is.LessThanOrEqualTo(Row - 50f), name + ": the bubble is above the Student's frame");
            }
            Assert.That(head.Min(p => p.y), Is.GreaterThanOrEqualTo(54f), "Mom's head is below the crop");
        }

        // A Reaction is centred on the Student's x plus position.x, and its bottom sits position.y rows above the top of the
        // 50-row Student frame. An Act-out with placeReaction uses its own place.
        static Rect ReactionAt(LevelStart start, ActOut act, float x)
        {
            var position = (act != null && act.placeReaction ? act.reactionPosition : start.reactionPosition) / Px;
            var size = start.reactionSize / Px;
            return new Rect(x + position.x - size.x * 0.5f, Row - 50f - position.y - size.y, size.x, size.y);
        }

        // An image's rectangle in art pixels from the upper left of the 480 x 270 scene.
        static Rect ArtRect(RectTransform r)
        {
            var size = r.sizeDelta / Px;
            var left = r.anchoredPosition.x / Px - r.pivot.x * size.x;
            var top = 270f - (r.anchoredPosition.y / Px + (1f - r.pivot.y) * size.y);
            return new Rect(left, top, size.x, size.y);
        }

        // The opaque pixels of Mom's head (the top 20 rows of her opaque pixels) at the place, facing right.
        static IEnumerable<Vector2> HeadPixels(string sprite, float x, float row)
        {
            var (size, all) = Opaque(sprite);
            var top = all.Min(p => p.y);
            return Place(all.Where(p => p.y < top + 20f), size, x, row, false);
        }

        static Vector2[] Place(IEnumerable<Vector2> pixels, Vector2 size, float x, float row, bool left) =>
            pixels.Select(p => new Vector2(x - size.x * 0.5f + (left ? size.x - 1f - p.x : p.x), row - size.y + p.y))
                .ToArray();

        // Everyone stays left of the water and the ball, so the nearest pair of pixels is always between the rightmost
        // actor pixel of a row and the leftmost water or ball pixel of a row.
        static Vector2[] LeftEdge(IEnumerable<Vector2> pixels) =>
            pixels.GroupBy(p => p.y).Select(row => new Vector2(row.Min(p => p.x), row.Key)).ToArray();

        static Vector2[] RightEdge(IEnumerable<Vector2> pixels) =>
            pixels.GroupBy(p => p.y).Select(row => new Vector2(row.Max(p => p.x), row.Key)).ToArray();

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
