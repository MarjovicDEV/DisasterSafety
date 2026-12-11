using System.Collections.Generic;
using System.Linq;
using DisasterSafety.Core;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DisasterSafety.EditorTools
{
    /// <summary>
    /// The one reusable Level scene: it loads whichever Scenario GameServices.CurrentLevel names.
    /// Layout must fit 1920x1080 and wide phones (2400x1080 scales to about 2147x966 units).
    /// </summary>
    public static partial class ProjectBuilder
    {
        public const string LevelScenePath = "Assets/Scenes/Level.unity";

        static void BuildLevelScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera();
            Object.FindAnyObjectByType<Camera>().backgroundColor = new Color32(0xf6, 0xe6, 0xb8, 0xff);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            var root = (RectTransform)canvasGo.transform;

            var c = new GameObject("LevelController", typeof(LevelController)).GetComponent<LevelController>();

            var world = Rect("World", root);
            world.anchorMin = world.anchorMax = new Vector2(0.5f, 0.5f);
            world.pivot = new Vector2(0.5f, 0.5f);
            world.sizeDelta = new Vector2(1920f, 1080f);
            world.gameObject.AddComponent<EnvelopeScaler>();
            c.world = world;

            c.settings = new[]
            {
                BuildClassroomV2(world), BuildCorridorV2(world), BuildClassroomAfterV2(world),
                BuildBedroomV2(world), BuildHomeV2(world), BuildHomeNightV2(world), BuildKitchenV2(world),
                BuildSchoolyardV2(world), BuildBeachV2(world),
                BuildMallAV2(world), BuildMallBV2(world), BuildHomeAfterV2(world), BuildEvacuationAreaV2(world),
                BuildYardV2(world), BuildStreetV2(world), BuildStreetAfterV2(world), BuildStreetStormV2(world),
                BuildCoastV2(world), BuildCreekV2(world),
            };
            for (var i = 1; i < c.settings.Length; i++)
                c.settings[i].gameObject.SetActive(false);

            var ui = Stretch(Rect("SafeArea", root));
            ui.gameObject.AddComponent<SafeAreaFitter>();

            BuildLevelTopBar(ui, c);
            BuildCaption(ui, c);
            BuildActionBar(ui, c);
            BuildHintButton(ui, c);

            c.dimmer = Panel(Stretch(Rect("Dimmer", ui)), ScreenPanel.Style.Fade);
            Img(c.dimmer.transform, S("UI/solid"), new Color(Ink.r, Ink.g, Ink.b, 0.6f), raycast: true);
            BuildFeedback(ui, c);
            BuildLevelCompleted(ui, c);
            BuildPause(ui, c);

            var effects = Stretch(Rect("Effects", root));
            var juice = effects.gameObject.AddComponent<Juice>();
            juice.sparkle = S("UI/sparkle");
            juice.effectsLayer = effects;
            var confetti = effects.gameObject.AddComponent<Confetti>();
            confetti.piece = S("UI/solid");
            confetti.layer = effects;
            c.confetti = confetti;

            EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelScenePath);
        }

        static SpriteAnimator BuildLevelAnimation(RectTransform parent, string name, Sprite[] frames, int x, int y, float fps, bool onlyWhileShaking, float artScale = 1f)
        {
            var image = ArtImage(parent, name, frames[0], x, y, artScale);
            var animator = image.gameObject.AddComponent<SpriteAnimator>();
            animator.frames = frames;
            animator.framesPerSecond = fps;
            animator.randomStart = onlyWhileShaking;
            animator.enabled = !onlyWhileShaking;
            return animator;
        }

        // The Student flow's classroom: the v2 art, the Student, and the desk front drawn over a ducking Student.
        // Placements and spots are in ArtSource/README.md (v2 classroom and the Student).
        static LevelSetting BuildClassroomV2(RectTransform world)
        {
            var group = Stretch(Rect("Classroom V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Classroom);
            // On wide screens keep the floor, the Student and the Action Bar apart: crop the ceiling, not the floor.
            setting.artAnchorY = 0f;

            var background = S("Level/v2/bg_classroom");
            ArtImage(group, "Backing", background, 0, 0);
            var shaking = Stretch(Rect("Shaking", group));
            ArtImage(shaking, "Classroom V2", background, 0, 0);
            setting.shaker = shaking.gameObject.AddComponent<SceneShaker>();
            setting.shaker.target = shaking;
            setting.shaker.shakeSeconds = 2.5f;
            setting.shaker.wobblers = new[]
            {
                BuildLevelAnimation(shaking, "Ceiling Fan", Frames("Level/v2/fan", 2), 204, 0, 6f, onlyWhileShaking: true),
                BuildLevelAnimation(shaking, "Tall Cabinet", Frames("Level/v2/cabinet", 2), 424, 100, 5f, onlyWhileShaking: true),
            };

            // Fire Normal 1's cast: the Fire Bell on the wall, the Teacher by the door and the bag on the chair.
            // Placements are in ArtSource/README-rollout.md (fire_bell, classroom_bag). Earthquake Easy 1 hides it.
            var fireDrill = Stretch(Rect("Fire Normal 1 Cast", shaking));
            // The same classroom already has an open door and sunlit threshold in its after-shaking art.
            // Show only the left 116 art pixels, behind the cast and clear of the displaced furniture.
            var openDoor = ArtImage(fireDrill, "Open Classroom Door", S("Level/v2/bg_classroom_after"), 0, 0)
                .GetComponent<Image>();
            openDoor.type = Image.Type.Filled;
            openDoor.fillMethod = Image.FillMethod.Horizontal;
            openDoor.fillOrigin = (int)Image.OriginHorizontal.Left;
            openDoor.fillAmount = 116f / openDoor.sprite.rect.width;
            openDoor.gameObject.SetActive(false);
            var fireBell = BuildLevelAnimation(fireDrill, "Fire Bell", Frames("Level/v2/fire_bell", 2),
                104, 129, 1000f / 140f, onlyWhileShaking: true);
            fireBell.randomStart = false;
            var fire = fireDrill.gameObject.AddComponent<FireEffect>();
            fire.bell = fireBell;
            const float teacherX = 80f;
            var fireTeacher = BuildTeacher(fireDrill, teacherX);
            var bag = BuildProp(fireDrill, "classroom_bag", "Level/v2/classroom_bag", 284, 187,
                new Vector2(23f - 9f, 20f - 11.5f) * Px);
            fireDrill.gameObject.SetActive(false);

            // Typhoon Normal 1's cast: the storm in the window, the Teacher by her desk, and Mom, who comes in
            // with her umbrella at the end of the Safe Act-out. Placements are in ArtSource/README-rollout.md
            // (Typhoon Batch 2, window registration, and Batch 6, Normal 1). The door stays closed.
            var storm = Stretch(Rect("Typhoon Normal 1 Cast", shaking));
            var typhoon = storm.gameObject.AddComponent<TyphoonEffect>();
            typhoon.layers = BuildTyphoonLayers(storm, "Level/v2/classroom_window_storm", 341, 67);
            var stormTeacher = BuildTeacher(storm, 290f);
            stormTeacher.startY = 230f - 220f;
            stormTeacher.startPose = GrownUpPose.Idle;
            stormTeacher.startFacingLeft = true;
            stormTeacher.PlaceAtStart();
            stormTeacher.bubble = BuildGrownUpBubble(stormTeacher, 600f);
            typhoon.warner = stormTeacher;
            typhoon.warning = UIStrings.WarningClassesSuspended;
            // Mom is not one of the Level's Grown-ups, so she stays hidden at the start and after Try Again.
            var umbrellaMom = BuildMom(storm, 46f);
            umbrellaMom.frames.walk = Frames("GrownUp/mom_umbrella", 4);
            umbrellaMom.frames.idle = new[] { umbrellaMom.frames.walk[0] };
            umbrellaMom.startY = 230f - 214f;
            umbrellaMom.PlaceAtStart();
            umbrellaMom.SetVisible(false);
            storm.gameObject.SetActive(false);

            setting.student = BuildStudent(shaking, withBubble: true);
            var deskFront = ArtImage(shaking, "Desk Front", S("Level/v2/desk_front"), 198, 188);
            deskFront.gameObject.SetActive(false);
            // Typhoon Normal 1 sits the Student behind the desk and stands up again when Mom comes, so its
            // desk front is a prop that Try Again hides again. It draws over the Student.
            var stormDeskFront = BuildProp(shaking, "typhoon_desk_front", "Level/v2/desk_front", 198, 188,
                Vector2.zero, visible: false);

            setting.startX = 126f;
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Normal/1", x = 126f, cast = fireDrill.gameObject, fire = fire,
                    props = new[] { bag }, grownUps = new[] { fireTeacher },
                },
                new LevelStart
                {
                    level = "Typhoon/Normal/1", x = 146f, cast = storm.gameObject, typhoon = typhoon,
                    rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    props = new[] { stormDeskFront }, grownUps = new[] { stormTeacher },
                },
            };
            setting.actOuts = new[]
            {
                // The Student stops on open floor before the door (x 46).
                new ActOut { key = "door", stopAfter = 0, steps = new[] { ActOutStep.Walk(94f) } },
                // The Safe Choice walks up beside the desk (184), crouches and shuffles in, then holds the
                // left front leg (x 200-206) with its reaching hand at 222, and the shaking calms.
                // Fire Normal 1 reuses it as an Unsafe Choice that stops crouched under the desk.
                new ActOut
                {
                    key = "desk", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(184f),
                        ActOutStep.Overlay(deskFront.gameObject),
                        ActOutStep.Crouch(222f),
                        ActOutStep.Pose(StudentPose.Hold),
                        ActOutStep.Calm(),
                    },
                },
                // Fire Normal 1's Safe Choice: leave the bag, line up behind the Teacher, and walk out of the
                // door with the Teacher in front, as in Earthquake Easy 3. Out of the door, the Fire Bell stops.
                new ActOut
                {
                    key = "line_up",
                    steps = new[]
                    {
                        ActOutStep.Walk(104f),
                        ActOutStep.GrownUpTurn(fireTeacher, left: true),
                        ActOutStep.Overlay(openDoor.gameObject),
                        ActOutStep.WalkWith(fireTeacher, 51f, 21f, new Vector2(36f, 35f)),
                        ActOutStep.Calm(),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Fire Normal 1's bag: walk to the chair and pick up the bag, then stop on open floor.
                new ActOut
                {
                    key = "bag", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(276f), ActOutStep.PropPickUp(bag.gameObject) },
                },
                // Typhoon Normal 1's Unsafe Choices stop inside the room, clear of the closed door (x 46).
                new ActOut { key = "walk_home", stopAfter = 0, steps = new[] { ActOutStep.Walk(114f) } },
                new ActOut
                {
                    key = "wait_gate", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(92f), ActOutStep.Face(left: true) },
                },
                // Typhoon Normal 1's Safe Choice: walk to the Teacher, sit at the desk and wait. Mom comes in at
                // the door with her umbrella; the Student stands up and meets her inside the room.
                new ActOut
                {
                    // The Reaction sits right of the Student, so it never covers Mom beside the door.
                    key = "stay_teacher", placeReaction = true, reactionPosition = new Vector2(200f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(270f),
                        ActOutStep.PropShow(stormDeskFront.gameObject),
                        ActOutStep.StageStudent(242f, 230f - 207f),
                        ActOutStep.Pose(StudentPose.Sit, 0.6f),
                        ActOutStep.StageActor(umbrellaMom, 46f, 230f - 214f),
                        ActOutStep.GrownUpWalk(umbrellaMom, 79f, 230f - 214f),
                        ActOutStep.PropHide(stormDeskFront.gameObject),
                        ActOutStep.StageStudent(242f, 0f),
                        ActOutStep.Walk(103f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            return setting;
        }

        // Easy 2's corridor in the v2 art: the hall window (left), the start spot by the
        // Grade 4 door, the plain inner wall (x 240-331) and the stairs going down (top step at x 404).
        // Placements and Act-out points are in ArtSource/README-rollout.md (corridor).
        static LevelSetting BuildCorridorV2(RectTransform world)
        {
            var group = Stretch(Rect("Corridor V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Corridor);
            // As in the classroom: on wide screens crop the ceiling, not the floor.
            setting.artAnchorY = 0f;

            var background = S("Level/v2/bg_corridor");
            ArtImage(group, "Backing", background, 0, 0);
            var shaking = Stretch(Rect("Shaking", group));
            ArtImage(shaking, "Corridor V2", background, 0, 0);
            setting.shaker = shaking.gameObject.AddComponent<SceneShaker>();
            setting.shaker.target = shaking;
            setting.shaker.shakeSeconds = 2.5f;
            setting.shaker.wobblers = new SpriteAnimator[0];

            var cast = Stretch(Rect("Fire Normal 2 Cast", shaking));
            ArtImage(cast, "Comfort Room Door", S("Level/v2/corridor_cr_door"), 22, 114);
            var fire = cast.gameObject.AddComponent<FireEffect>();
            fire.layers = BuildFireLayers(cast);
            var teacher = BuildTeacher(cast, 255f);
            teacher.startPose = GrownUpPose.Idle;
            cast.gameObject.SetActive(false);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Normal/2", x = 214f, cast = cast.gameObject, smoke = true,
                    fire = fire, grownUps = new[] { teacher },
                },
            };

            setting.student = BuildStudent(shaking, withBubble: true);
            setting.student.boy.walkLow = Frames("Student/boy_walk_low", 4);
            setting.student.girl.walkLow = Frames("Student/girl_walk_low", 4);
            setting.startX = 214f;
            setting.actOuts = new[]
            {
                // The Safe Choice: walk to the inner wall, away from the glass, crouch low,
                // then kneel and cover the head and neck with both arms, and hold until the shaking calms.
                new ActOut
                {
                    key = "cover",
                    steps = new[]
                    {
                        ActOutStep.Walk(270f),
                        ActOutStep.Crouch(286f),
                        ActOutStep.Pose(StudentPose.Cover, 1.5f),
                        ActOutStep.Calm(),
                    },
                },
                new ActOut { key = "hide_cr", stopAfter = 0, steps = new[] { ActOutStep.Walk(95f) } },
                // The Unsafe Choice: run upright past the Teacher toward the exit, and stop on the floor before the stairs.
                new ActOut { key = "run_smoke", stopAfter = 0, steps = new[] { ActOutStep.Run(340f) } },
                new ActOut
                {
                    key = "stay_low", placeReaction = true, reactionPosition = new Vector2(-96f, 8f),
                    steps = new[]
                    {
                        ActOutStep.WalkWith(teacher, 361f, 0f, new Vector2(402f, 0f), StudentPose.WalkLow),
                        ActOutStep.Calm(),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // The Unsafe Choice: run toward the stairs while it shakes, and stop at the top step (x 404).
                new ActOut { key = "stairs", stopAfter = 0, steps = new[] { ActOutStep.Run(394f) } },
            };
            return setting;
        }

        // The Flames default to the small Flames at one side. The kitchen passes the pan Flames instead.
        static FireLayers BuildFireLayers(RectTransform cast, string flames = "Level/v2/flames_small", int flameCount = 4)
        {
            var root = Stretch(Rect("Fire Layers", cast));
            var layers = root.gameObject.AddComponent<FireLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.bandFrames = Frames("Level/v2/smoke_band", 3);
            layers.driftFrames = Frames("Level/v2/smoke_drift", 24);
            layers.flameFrames = Frames(flames, flameCount);
            layers.band = ArtImage(root, "Upper Smoke", layers.bandFrames[0], 0, -20).GetComponent<Image>();
            layers.bandRepeat = ArtImage(root, "Upper Smoke Repeat", layers.bandFrames[0], 480, -20).GetComponent<Image>();
            layers.band.color = layers.bandRepeat.color = new Color(1f, 1f, 1f, 0.35f);
            layers.smoke = ArtImage(root, "Drifting Smoke", layers.driftFrames[0], 0, 0).GetComponent<Image>();
            layers.repeat = ArtImage(root, "Smoke Repeat", layers.driftFrames[0], 480, 0).GetComponent<Image>();
            layers.flames = ArtImage(root, "Flames", layers.flameFrames[0], 0, 0).GetComponent<Image>();
            layers.flames.rectTransform.pivot = new Vector2(0.5f, 0f);
            return layers;
        }

        // An indoor Setting shows the storm only in its window view (art x, y of the window's upper left). The
        // outdoor Rain and Dark Sky images come later; their Rain frames are already here for them.
        static TyphoonLayers BuildTyphoonLayers(RectTransform cast, string window, int windowX, int windowY) =>
            BuildTyphoonLayers(cast, Frames(window, 4), windowX, windowY, "Window Storm");

        // A still window view, such as the grey Dark Sky panes of a "before" Level, has one frame.
        static TyphoonLayers BuildTyphoonLayers(RectTransform cast, Sprite[] windowFrames, int windowX, int windowY,
            string windowName)
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.lightRainFrames = Frames("Level/v2/typhoon_rain_light", 3);
            layers.heavyRainFrames = Frames("Level/v2/typhoon_rain_heavy", 3);
            layers.windowFrames = windowFrames;
            layers.window = ArtImage(root, windowName, layers.windowFrames[0], windowX, windowY).GetComponent<Image>();
            return layers;
        }

        // The seep under the closed front door of the home: three steps of two shimmer frames.
        static FloodLayers BuildDoorSeep(RectTransform cast)
        {
            var root = Stretch(Rect("Flood Layers", cast));
            var layers = root.gameObject.AddComponent<FloodLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.seepFrames = Enumerable.Range(1, FloodLayers.SeepSteps)
                .SelectMany(step => Frames("Level/v2/home_flood_seep_" + step, 2)).ToArray();
            layers.seep = ArtImage(root, "Door Seep", layers.seepFrames[0], 0, 208).GetComponent<Image>();
            return layers;
        }

        static LevelSetting BuildClassroomAfterV2(RectTransform world)
        {
            var group = Stretch(Rect("Classroom After V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.ClassroomAfter);
            setting.artAnchorY = 0f;
            ArtImage(group, "Classroom After V2", S("Level/v2/bg_classroom_after"), 0, 0);

            var teacher = BuildTeacher(group, 77f);
            setting.grownUps = new[] { teacher };
            setting.student = BuildStudent(group, withBubble: true);
            // Keep the Student's Reaction clear of the Teacher while they stand near the doorway.
            var reaction = (RectTransform)setting.student.bubble.transform;
            reaction.anchoredPosition += new Vector2(44f * Px, 0f);
            ArtImage(group, "Desk Front", S("Level/v2/classroom_after_desk_front"), 198, 188);

            // Continue the Hold from Easy 1. Walk back to the same desk edge before crouching on Try Again.
            const float deskEdge = 182f;
            setting.startX = 222f;
            setting.startPose = StudentPose.Hold;
            setting.startCrouchFromX = deskEdge;
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "stay",
                    stopAfter = 1,
                    stopPose = StudentPose.Hold,
                    steps = new[]
                    {
                        ActOutStep.Pose(StudentPose.Hold, 0.45f),
                        ActOutStep.Crouch(220f, lookSeconds: 0.3f),
                    },
                },
                new ActOut
                {
                    key = "walk",
                    steps = new[]
                    {
                        ActOutStep.Crouch(deskEdge),
                        ActOutStep.Pose(StudentPose.Idle, 0.16f),
                        ActOutStep.Walk(113f),
                        ActOutStep.GrownUpTurn(teacher, left: true),
                        ActOutStep.WalkWith(teacher, 51f, 21f, new Vector2(36f, 35f)),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            return setting;
        }

        // A prop the Act-outs move, drawn at its art place (top-left, art pixels). holdOffset is where
        // its bottom-left corner sits in the Student's body while held, in UI units.
        static LevelProp BuildProp(RectTransform parent, string key, string sprite, int artX, int artY,
            Vector2 holdOffset, bool visible = true)
        {
            var r = ArtImage(parent, key, S(sprite), artX, artY);
            var prop = r.gameObject.AddComponent<LevelProp>();
            prop.key = key;
            prop.image = r.GetComponent<Image>();
            prop.holdOffset = holdOffset;
            r.gameObject.SetActive(visible);
            return prop;
        }

        // UI units (bottom-left of a prop in the Setting) for a top-left art place of a sprite h art pixels tall.
        static Vector2 PropPlace(int artX, int artY, int artHeight) =>
            new Vector2(artX * Px, 1080f - artY * Px - artHeight * Px);

        // Normal 1's bedroom in the v2 art (phase before, nothing shakes). Left to right: the picture
        // leaning under the window, the bed, the tall cabinet, the start spot
        // with the books beside it, the heavy box and the low shelf. Placements and Act-out points are in
        // ArtSource/README-rollout.md (Bedroom) and ArtSource/scripts/bedroom_v2.lua (M.LAYOUT).
        static LevelSetting BuildBedroomV2(RectTransform world)
        {
            var group = Stretch(Rect("Bedroom V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Bedroom);
            setting.artAnchorY = 0f;
            ArtImage(group, "Bedroom V2", S("Level/v2/bg_bedroom"), 0, 0);

            var bed = BuildProp(group, "bed", "Level/v2/bedroom_bed", 104, 194, Vector2.zero);

            // Earthquake Normal 1's cast. Held props sit centred on the carry pose's hands, about (23, 30)
            // in the 32x50 frame. No prop overlaps the bed, so drawing the picture after it changes nothing.
            var quake = Stretch(Rect("Earthquake Normal 1 Cast", group));
            var picture = BuildProp(quake, "picture", "Level/v2/bedroom_picture", 10, 183, new Vector2(20f, 22f));
            var books = BuildProp(quake, "books", "Level/v2/bedroom_books", 322, 201, new Vector2(60f, 56f));
            var box = BuildProp(quake, "box", "Level/v2/bedroom_box", 350, 196, new Vector2(44f, 46f));
            var placed = BuildProp(quake, "box_placed", "Level/v2/bedroom_box_placed", 397, 193, Vector2.zero, visible: false);
            setting.props = new[] { picture, bed, books, box, placed };
            quake.gameObject.SetActive(false);

            // Fire Hard 1's cast: the open door, the toy by the closet, the Night tint and the Smoke on top.
            // Placements are in ArtSource/README-rollout.md (Fire Batches 2, 7 and 10).
            var night = Stretch(Rect("Fire Hard 1 Cast", group));
            ArtImage(night, "Open Door", S("Level/v2/bedroom_door_1"), 319, 102);
            ArtImage(night, "Toy", S("Level/v2/bedroom_toy"), 287, 198);
            ArtImage(night, "Night", S("Level/v2/night_overlay"), 0, 0).gameObject.AddComponent<NightLayer>();
            var smoke = night.gameObject.AddComponent<FireEffect>();
            smoke.layers = BuildFireLayers(night);
            smoke.start = FireStart.SeenSmoke;
            night.gameObject.SetActive(false);

            // Fire Hard 2 and 3's cast: the closed door, the toy, the blanket, the cloth and the window that
            // opens, under the Night tint and the Smoke. The Firefighter comes up outside the window, clipped to
            // its opening (36x41 at (66,99)) and drawn over the Smoke so the face always shows. The yard covers
            // the room for the outdoor beats, with Mom at the Meeting Place; she waits off to the left until then.
            var trapped = Stretch(Rect("Fire Hard 2 and 3 Cast", group));
            var closedDoor = BuildProp(trapped, "bedroom_door_closed", "Level/v2/bedroom_door_0", 319, 102, Vector2.zero);
            ArtImage(trapped, "Toy", S("Level/v2/bedroom_toy"), 287, 198);
            // Held props sit centred on the carry pose's hands, about (23, 30) in the 32x50 frame.
            var blanket = BuildProp(trapped, "bedroom_blanket", "Level/v2/bedroom_blanket", 148, 191, new Vector2(7.5f, 12.5f) * Px);
            var gap = BuildProp(trapped, "bedroom_blanket_gap", "Level/v2/bedroom_blanket_gap", 320, 205, Vector2.zero, visible: false);
            var cloth = BuildProp(trapped, "bedroom_cloth", "Level/v2/bedroom_cloth", 394, 155, Vector2.zero);
            var windowOpen = BuildProp(trapped, "bedroom_window_open", "Level/v2/bedroom_window_open", 50, 57, Vector2.zero, visible: false);
            ArtImage(trapped, "Night", S("Level/v2/night_overlay"), 0, 0).gameObject.AddComponent<NightLayer>();
            var trappedSmoke = trapped.gameObject.AddComponent<FireEffect>();
            trappedSmoke.layers = BuildFireLayers(trapped);
            trappedSmoke.start = FireStart.SeenSmoke;
            var windowView = Stretch(Rect("Window Opening", trapped));
            windowView.gameObject.AddComponent<RectMask2D>().padding =
                new Vector4(66f * Px, (270f - 140f) * Px, (480f - 102f) * Px, 99f * Px);
            // Below the opening the Firefighter is hidden. At y 70 the helmet top is at the opening's top row.
            var firefighter = BuildFirefighter(windowView, 84f, 20f);
            var yard = BuildProp(trapped, "bedroom_fire_yard", "Level/v2/bg_yard", 0, 0, Vector2.zero, visible: false);
            // The same dark blue as the Night tint, without the bedroom's window and lamp glow.
            Img(Stretch(Rect("Night Outside", (RectTransform)yard.transform)), S("UI/solid"), new Color32(35, 44, 94, 169));
            var outsideMom = BuildMom(trapped, -40f);
            outsideMom.frames.phone = Frames("GrownUp/mom_fire_call", 2);
            trapped.gameObject.SetActive(false);

            // Typhoon Normal 3's cast ("during", heavy Rain, Wind and Dark Sky, no warning): the storm in the window,
            // and over it the closed window rattling in the Wind on its own frames, in its place. The bedroom door
            // (Fire's open frame) opens for the Safe exit, and Mom waits in the doorway. She is not one of the Level's
            // Grown-ups, so she stays hidden at the start and after Try Again. Placements are in
            // ArtSource/README-rollout.md (Typhoon Batch 2, window registration; Batch 6, Normal 3). The window
            // stays closed, and nothing moves through the air. The bedroom art has no door, so the closed door is a
            // prop too, as in Fire Hard 2 and 3.
            var storm = Stretch(Rect("Typhoon Normal 3 Cast", group));
            var stormTyphoon = storm.gameObject.AddComponent<TyphoonEffect>();
            var stormLayers = stormTyphoon.layers = BuildTyphoonLayers(storm, "Level/v2/bedroom_window_storm", 53, 59);
            var rattleFrames = Frames("Level/v2/bedroom_window_rattle", 2);
            stormLayers.sway = new[]
            {
                new TyphoonSway
                {
                    image = ArtImage((RectTransform)stormLayers.transform, "Window Rattle", rattleFrames[0], 48, 54)
                        .GetComponent<Image>(),
                    frames = rattleFrames,
                    frameSeconds = 0.12f,
                },
            };
            var stormDoorClosed = BuildProp(storm, "typhoon_bedroom_door_closed", "Level/v2/bedroom_door_0", 319, 102,
                Vector2.zero);
            var stormDoor = BuildProp(storm, "typhoon_bedroom_door_open", "Level/v2/bedroom_door_1", 319, 102,
                Vector2.zero, visible: false);
            var doorwayMom = BuildMom(storm, 363f);
            doorwayMom.startY = 230f - 211f;
            doorwayMom.PlaceAtStart();
            doorwayMom.SetVisible(false);
            storm.gameObject.SetActive(false);

            setting.student = BuildStudent(group, withBubble: true);
            setting.student.boy.crawl = Frames("Student/boy_crawl", 4);
            setting.student.girl.crawl = Frames("Student/girl_crawl", 4);
            setting.student.boy.feelDoor = Frames("Student/boy_feel_door", 2);
            setting.student.girl.feelDoor = Frames("Student/girl_feel_door", 2);
            setting.student.boy.signal = Frames("Student/boy_signal", 2);
            setting.student.girl.signal = Frames("Student/girl_signal", 2);
            setting.startX = 306f;
            setting.startPose = StudentPose.Idle;

            // The Student sits up on the mattress (top row about art y 205) in Fire Hard 1, and steps off its
            // front edge onto the floor line. The open door's threshold is art row 209, 21 above the floor line.
            const float onBedX = 160f, onBedY = 20f, offBedX = 172f;
            // Hard 2's door check is at (304,216) and its window at (86,221); Hard 3 signals at (86,215).
            const float doorCheckX = 304f, doorCheckY = 14f, windowX = 86f, crawlWindowY = 9f, signalY = 15f;
            const float trappedX = 290f, yardStudentX = 196f, yardMomX = 236f;
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Earthquake/Normal/1", x = 306f, cast = quake.gameObject,
                    props = new[] { picture, bed, books, box, placed },
                },
                new LevelStart
                {
                    level = "Fire/Hard/1", x = onBedX, y = onBedY, pose = StudentPose.Sit, cast = night.gameObject,
                    props = new[] { bed }, fire = smoke, smoke = true,
                },
                new LevelStart
                {
                    level = "Fire/Hard/2", x = onBedX, y = onBedY, pose = StudentPose.Sit, cast = trapped.gameObject,
                    props = new[] { bed, closedDoor, blanket, gap, cloth, windowOpen, yard },
                    grownUps = new[] { outsideMom }, fire = trappedSmoke, smoke = true,
                },
                // Hard 3 starts after the door was found hot: the Student stands back from it.
                new LevelStart
                {
                    level = "Fire/Hard/3", x = trappedX, cast = trapped.gameObject,
                    props = new[] { bed, closedDoor, blanket, gap, cloth, windowOpen, yard },
                    grownUps = new[] { outsideMom, firefighter }, fire = trappedSmoke, smoke = true,
                },
                new LevelStart
                {
                    // Left of the Student, so "I'm safe!" beside Mom in the doorway never covers her face.
                    level = "Typhoon/Normal/3", x = 290f, cast = storm.gameObject,
                    reactionPosition = new Vector2(-200f, 8f),
                    typhoon = stormTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    props = new[] { stormDoorClosed, stormDoor },
                },
            };

            // The reach-up palms are columns 22-25 and 27-30 of the frame: art x 146-154 at x 140 facing right,
            // and art x 257-265 at x 272 facing left. Both props are placed with their bottom row at art y 183,
            // which the fingertips touch on frame 1 and overlap by 1 pixel on frame 2.
            setting.actOuts = new[]
            {
                // Pick up the picture under the window, carry it to the bed and reach up toward the wall over it.
                new ActOut
                {
                    key = "picture",
                    stopAfter = 7,
                    stopPose = StudentPose.ReachUp,
                    steps = new[]
                    {
                        ActOutStep.Walk(34f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Reach, 0.3f),
                        ActOutStep.PropPickUp(picture.gameObject),
                        ActOutStep.Carry(140f),
                        ActOutStep.Pose(StudentPose.ReachUp),
                        ActOutStep.PropPlace(picture.gameObject, PropPlace(134, 155, 29)),
                        ActOutStep.Wait(0.4f),
                    },
                },
                // The Safe Choice: walk to the box, crouch and lift it, carry it to the low shelf, crouch and
                // set it down; the box shows in the shelf's lower left compartment.
                new ActOut
                {
                    key = "low_shelf",
                    steps = new[]
                    {
                        ActOutStep.Walk(343f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.35f),
                        ActOutStep.PropPickUp(box.gameObject),
                        ActOutStep.Carry(384f),
                        ActOutStep.PropHide(box.gameObject),
                        ActOutStep.PropShow(placed.gameObject),
                        ActOutStep.Pose(StudentPose.Crouch, 0.35f),
                        ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.Calm(),
                    },
                },
                // Pick up the books beside the start, carry them to the tall cabinet and reach up on tiptoe.
                new ActOut
                {
                    key = "books_top",
                    stopAfter = 6,
                    stopPose = StudentPose.ReachUp,
                    steps = new[]
                    {
                        ActOutStep.Walk(316f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.35f),
                        ActOutStep.PropPickUp(books.gameObject),
                        ActOutStep.Carry(272f),
                        ActOutStep.Pose(StudentPose.ReachUp),
                        ActOutStep.PropPlace(books.gameObject, PropPlace(251, 172, 12)),
                        ActOutStep.Wait(0.4f),
                    },
                },
                // Fire Hard 1's Safe Choice (FI-17, FI-18): step off the bed, get down, and crawl low under the
                // Smoke to the open door and out through the doorway. The crawl stays down on its last frame.
                new ActOut
                {
                    key = "crawl_low",
                    steps = new[]
                    {
                        ActOutStep.Walk(offBedX),
                        ActOutStep.Pose(StudentPose.Crouch, 0.3f),
                        ActOutStep.Crawl(330f),
                        ActOutStep.Crawl(348f, 21f),
                    },
                },
                // The Unsafe stops stay on the floor, clear of the bed, the toy and the door.
                // Hide: get off the bed and crouch at its front edge, before going under it.
                new ActOut
                {
                    key = "hide_bed", stopAfter = 1, stopPose = StudentPose.Crouch,
                    steps = new[] { ActOutStep.Walk(offBedX), ActOutStep.Pose(StudentPose.Crouch, 0.35f) },
                },
                // Run upright toward the door, and stop on open floor well before it.
                new ActOut
                {
                    key = "run_standing", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(offBedX), ActOutStep.Run(270f) },
                },
                // Fire Hard 2's Safe Choice (FI-21, FI-22, FI-34, FI-13): crawl to the closed door, feel it with the
                // back of the hand, find it hot, crawl to the window, open it, and join Mom at the Meeting Place.
                new ActOut
                {
                    key = "feel_door",
                    steps = new[]
                    {
                        ActOutStep.Walk(offBedX),
                        ActOutStep.Pose(StudentPose.Crouch, 0.3f),
                        ActOutStep.Crawl(290f),
                        ActOutStep.Crawl(doorCheckX, doorCheckY),
                        ActOutStep.Pose(StudentPose.FeelDoor, 0.6f),
                        ActOutStep.Say(UIStrings.ActOutHot, 1f),
                        ActOutStep.Crawl(250f),
                        ActOutStep.Crawl(windowX, crawlWindowY),
                        ActOutStep.Pose(StudentPose.ReachUp, 0.4f),
                        ActOutStep.PropShow(windowOpen.gameObject),
                        ActOutStep.Wait(0.4f),
                        ActOutStep.PropShow(yard.gameObject),
                        ActOutStep.StageStudent(yardStudentX, 0f),
                        ActOutStep.StageActor(outsideMom, yardMomX, 0f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Crawl to the door and reach for the handle, and stop before it opens.
                new ActOut
                {
                    key = "open_door", stopAfter = 4, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(offBedX), ActOutStep.Pose(StudentPose.Crouch, 0.3f), ActOutStep.Crawl(290f),
                        ActOutStep.Crawl(doorCheckX, doorCheckY), ActOutStep.Pose(StudentPose.Reach, 0.4f),
                    },
                },
                // Walk to the closet door (x 236 to 282, foot row 214) and stop there.
                new ActOut
                {
                    key = "hide_closet", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(offBedX), ActOutStep.Walk(259f, 12f) },
                },
                new ActOut
                {
                    key = "wait_bed", stopAfter = 0, stopPose = StudentPose.Sit,
                    steps = new[] { ActOutStep.Pose(StudentPose.Sit, 0.6f) },
                },
                // Fire Hard 3's Safe Choice (FI-24, FI-77): take the blanket from the bed and push it into the gap
                // under the hot door, take the cloth from the shelf, open the window and wave it, calling for help.
                // Outside, Mom calls 911. Back in the bedroom, the Firefighter comes up to the window and waves.
                new ActOut
                {
                    key = "block_signal",
                    steps = new[]
                    {
                        ActOutStep.Walk(186f),
                        ActOutStep.Pose(StudentPose.Reach, 0.3f),
                        ActOutStep.PropPickUp(blanket.gameObject),
                        ActOutStep.Carry(306f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.35f),
                        ActOutStep.PropHide(blanket.gameObject),
                        ActOutStep.PropShow(gap.gameObject),
                        ActOutStep.Walk(398f),
                        ActOutStep.Pose(StudentPose.ReachUp, 0.35f),
                        ActOutStep.PropHide(cloth.gameObject),
                        ActOutStep.Walk(windowX, signalY),
                        ActOutStep.PropShow(windowOpen.gameObject),
                        ActOutStep.Pose(StudentPose.Signal),
                        ActOutStep.Say(UIStrings.ActOutHelpHere, 1.4f),
                        ActOutStep.PropShow(yard.gameObject),
                        ActOutStep.HideActor(),
                        ActOutStep.StageActor(outsideMom, yardMomX, 0f),
                        ActOutStep.GrownUpPoseStep(outsideMom, GrownUpPose.Phone, 1.4f),
                        ActOutStep.PropHide(yard.gameObject),
                        ActOutStep.HideActor(outsideMom),
                        ActOutStep.StageStudent(windowX, signalY),
                        ActOutStep.GrownUpWalk(firefighter, 84f, 70f),
                        ActOutStep.GrownUpPoseStep(firefighter, GrownUpPose.Wave),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // The Unsafe stops stay on the floor: below the sill, at the door before it opens, and in place.
                new ActOut { key = "jump_window", stopAfter = 0, steps = new[] { ActOutStep.Walk(windowX, signalY) } },
                new ActOut
                {
                    key = "open_hot_door", stopAfter = 1, stopPose = StudentPose.Reach,
                    steps = new[] { ActOutStep.Walk(doorCheckX, doorCheckY), ActOutStep.Pose(StudentPose.Reach, 0.4f) },
                },
                new ActOut
                {
                    key = "take_video", stopAfter = 0, stopPose = StudentPose.Phone,
                    steps = new[] { ActOutStep.Pose(StudentPose.Phone, 0.5f) },
                },
                // Walk toward the toy by the closet, and stop reaching for it, before the hand gets there.
                new ActOut
                {
                    key = "get_toy", stopAfter = 1, stopPose = StudentPose.Reach,
                    steps = new[] { ActOutStep.Walk(offBedX), ActOutStep.Walk(258f) },
                },
                // Typhoon Normal 3's Safe Choice (design N3, TY-33): walk away from the window to the bedroom door,
                // which opens with Mom waiting in the doorway, and go out to her.
                new ActOut
                {
                    key = "living_room",
                    steps = new[]
                    {
                        ActOutStep.Walk(320f),
                        ActOutStep.PropHide(stormDoorClosed.gameObject),
                        ActOutStep.PropShow(stormDoor.gameObject),
                        ActOutStep.StageActor(doorwayMom, 363f, 230f - 211f),
                        ActOutStep.Wait(0.3f),
                        ActOutStep.Walk(349f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Typhoon Normal 3's Unsafe stops stay on clear floor with the window closed. Watch the storm stops at
                // the bed's end; Open the window walks on and reaches up toward the latch, well short of the window
                // (its frame ends at x 120).
                new ActOut { key = "watch_window", stopAfter = 0, steps = new[] { ActOutStep.Walk(225f) } },
                new ActOut
                {
                    key = "open_window", stopAfter = 1, stopPose = StudentPose.ReachUp,
                    steps = new[] { ActOutStep.Walk(143f), ActOutStep.Pose(StudentPose.ReachUp, 0.4f) },
                },
            };
            return setting;
        }

        static LevelSetting BuildHomeV2(RectTransform world)
        {
            var group = Stretch(Rect("Home V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Home);
            setting.artAnchorY = 0f;

            var background = S("Level/v2/bg_home");
            ArtImage(group, "Backing", background, 0, 0);
            var shaking = Stretch(Rect("Shaking", group));
            ArtImage(shaking, "Living Room", background, 0, 0);
            setting.shaker = shaking.gameObject.AddComponent<SceneShaker>();
            setting.shaker.target = shaking;
            setting.shaker.shakeSeconds = 2.5f;
            setting.shaker.wobblers = new[]
            {
                BuildLevelAnimation(shaking, "Hanging Lamp", Frames("Level/v2/home_lamp", 2),
                    384, 14, 6.25f, onlyWhileShaking: true),
            };

            var fireHome = Stretch(Rect("Fire Easy 1 Cast", shaking));
            var fireMom = BuildMom(fireHome, 156f);
            var lighter = BuildHomeProp(fireHome, "lighter", 196, 229, 6, 4);
            fireHome.gameObject.SetActive(false);
            var packing = Stretch(Rect("Normal 2 Cast", shaking));
            var mom = BuildMom(packing, 158f);
            var openBag = BuildHomeProp(packing, "bag_open", 302, 191, 22, 23);
            var closedBag = BuildHomeProp(packing, "bag_closed", 303, 191, 20, 23, visible: false);
            var toy = BuildHomeProp(packing, "toy", 325, 203, 15, 11);
            var water = BuildHomeProp(packing, "water", 341, 195, 8, 19);
            var can = BuildHomeProp(packing, "can", 350, 202, 9, 12);
            var flashlight = BuildHomeProp(packing, "flashlight", 360, 206, 12, 8);
            var whistle = BuildHomeProp(packing, "whistle", 373, 207, 11, 7);
            var snack = BuildHomeProp(packing, "snack", 346, 170, 9, 13);

            var meeting = Stretch(Rect("Hard 1 Cast", shaking));
            var meetingMom = BuildMom(meeting, 290f);
            var park = BuildHomeProp(meeting, "park_card", 213, 176, 16, 13);
            var house = BuildHomeProp(meeting, "house_card", 232, 176, 16, 13);

            // Fire Normal 5 uses its own cast. The yard covers the room during the outdoor beats.
            var outletCast = Stretch(Rect("Fire Normal 5 Cast", shaking));
            var outlet = BuildAnimatedProp(outletCast, "home_outlet", 271, 149, 3, 0.15f);
            var outletFire = outletCast.gameObject.AddComponent<FireEffect>();
            outletFire.start = FireStart.SeenFlames;
            outletFire.layers = BuildFireLayers(outletCast);
            var outletFlames = outletFire.layers.flames.gameObject.AddComponent<LevelProp>();
            outletFlames.key = "home_outlet_flames";
            outletFlames.image = outletFire.layers.flames;
            var flamesAt = Rect("Outlet Flames Base", outletCast);
            flamesAt.anchorMin = flamesAt.anchorMax = flamesAt.pivot = Vector2.zero;
            flamesAt.anchoredPosition = new Vector2(289f * Px, 1080f - 155f * Px);
            // Put the sparks on the right side of the outlet so their silhouette stays clear of the Flames.
            var sparks = BuildAnimatedProp(outletCast, "sparks", 291, 140, 3, 0.11f);
            var door = BuildProp(outletCast, "home_fire_exit_door", "Level/v2/home_fire_exit_door", 16, 107,
                Vector2.zero, visible: false);
            var extinguisher = BuildProp(outletCast, "home_extinguisher", "Level/v2/home_extinguisher", 146, 205,
                new Vector2(25f, 14f) * Px, visible: false);
            var discharge = BuildAnimatedProp(outletCast, "home_extinguisher_discharge", 247, 153, 2, 0.18f);
            discharge.gameObject.SetActive(false);
            var yard = BuildProp(outletCast, "home_fire_yard", "Level/v2/bg_yard", 0, 0, Vector2.zero, visible: false);
            var outletMom = BuildMom(outletCast, 72f);
            outletMom.startY = 4f;
            outletMom.frames.phone = Frames("GrownUp/mom_fire_call", 2);
            outletMom.PlaceAtStart();
            var outletDad = BuildDad(outletCast, -24f, 0f, Frames("GrownUp/dad_idle", 2));
            outletDad.frames.useExtinguisher = Frames("GrownUp/dad_extinguisher", 2);
            outletCast.gameObject.SetActive(false);

            // Typhoon Easy 1 and Easy 3 ("before", Dark Sky only): the grey window view and the TV reading
            // SIGNAL NO. 1 from the first frame, and Mom. Easy 1 has the radio on the table; Easy 3 has the open
            // Go Bag and the flashlight on the floor. Placements are in ArtSource/README-rollout.md (Typhoon
            // Batch 2, window registration, and Batch 5, Easy 1 and Easy 3 routes). Nothing moves through the air.
            var news = Stretch(Rect("Typhoon Easy 1 Cast", shaking));
            var newsTyphoon = BuildHomeDarkSky(news);
            var newsTv = BuildTyphoonTv(news);
            // The radio is two props, as at the Evacuation Area: off, and on with its two-frame sound waves.
            var newsRadio = BuildProp(news, "typhoon_radio", "Level/v2/evacuation_area_radio", 199, 151, Vector2.zero);
            var newsRadioOn = BuildProp(news, "typhoon_radio_on", "Level/v2/evacuation_area_radio_on_0", 199, 151,
                Vector2.zero, visible: false);
            var newsWaves = newsRadioOn.gameObject.AddComponent<SpriteAnimator>();
            newsWaves.frames = Frames("Level/v2/evacuation_area_radio_on", 2);
            newsWaves.framesPerSecond = 1000f / 260f;
            newsWaves.randomStart = false;
            // Mom stands left of the radio, so her reach (facing right) touches it.
            var newsMom = BuildStandingMom(news, 181f, 221f);
            news.gameObject.SetActive(false);

            var pack = Stretch(Rect("Typhoon Easy 3 Cast", shaking));
            var packTyphoon = BuildHomeDarkSky(pack);
            var packTv = BuildTyphoonTv(pack);
            // Mom packs the Go Bag: she faces left and reaches into the open bag from the first frame.
            var packMom = BuildStandingMom(pack, 273f, 219f);
            packMom.startPose = GrownUpPose.Reach;
            packMom.startFacingLeft = true;
            packMom.PlaceAtStart();
            var packBagOpen = BuildProp(pack, "typhoon_bag_open", "Level/v2/home_bag_open", 239, 207, Vector2.zero);
            var packBagClosed = BuildProp(pack, "typhoon_bag_closed", "Level/v2/home_bag_closed", 239, 207,
                Vector2.zero, visible: false);
            // Held at the Carry pose's hands, as the home props are (see BuildHomeProp).
            var packFlashlight = BuildProp(pack, "typhoon_flashlight", "Level/v2/home_flashlight", 167, 221,
                new Vector2(23f - 6f, 20f - 4f) * Px);
            pack.gameObject.SetActive(false);

            // Typhoon Normal 5 ("during", heavy Rain, Wind and Dark Sky): the storm in the window, where the
            // Barangay Tanod walks in from behind the wall and calls through his megaphone. Mom stands by the
            // board; the Go Bag lies by the table and the toy on the floor. Placements are in
            // ArtSource/README-rollout.md (Typhoon Batch 2, window registration; Batch 3, the Tanod's window walk;
            // Batch 6, Normal 5). The door and the window stay closed.
            var tanodCast = Stretch(Rect("Typhoon Normal 5 Cast", shaking));
            var tanodTyphoon = tanodCast.gameObject.AddComponent<TyphoonEffect>();
            tanodTyphoon.layers = BuildTyphoonLayers(tanodCast, "Level/v2/home_window_storm", 304, 72);
            var tanod = BuildTanodAtWindow(tanodCast);
            tanodTyphoon.warner = tanod;
            tanodTyphoon.warning = UIStrings.WarningTanodCreek;
            tanodTyphoon.warnerWalksIn = true;
            tanodTyphoon.warnerFromX = 284f;
            var tanodMom = BuildStandingMom(tanodCast, 130f, 219f);
            // The Go Bag and the toy are held at the Carry pose's hands, as the home props are (see BuildHomeProp).
            var goBag = BuildProp(tanodCast, "typhoon_go_bag", "Level/v2/home_bag_closed", 221, 202,
                new Vector2(23f - 10f, 20f - 11.5f) * Px);
            var floorToy = BuildProp(tanodCast, "typhoon_toy", "Level/v2/home_toy", 300, 218,
                new Vector2(23f - 7.5f, 20f - 5.5f) * Px);
            tanodCast.gameObject.SetActive(false);

            // Typhoon Normal 2 ("during", heavy Rain, Wind and Dark Sky): the storm in the window and the TV reading
            // SIGNAL NO. 2, which says the warning in a speech bubble. The module lies on the table, and the school
            // bag (Fire's classroom_bag) goes down on the floor by the table. The bag in the Student's hand, the
            // module in front of the seated Student and the table front are built with the Student below.
            // Placements are in ArtSource/README-rollout.md (Typhoon Batch 2, window registration; Batch 6,
            // Normal 2). The door stays closed.
            var schoolCast = Stretch(Rect("Typhoon Normal 2 Cast", shaking));
            var schoolTyphoon = schoolCast.gameObject.AddComponent<TyphoonEffect>();
            schoolTyphoon.layers = BuildTyphoonLayers(schoolCast, "Level/v2/home_window_storm", 304, 72);
            var signalTwoTv = BuildProp(schoolCast, "typhoon_tv_signal_2", "Level/v2/home_tv_signal_2", 90, 95,
                Vector2.zero);
            schoolTyphoon.warningBubble = BuildTvBubble(schoolCast);
            schoolTyphoon.warning = UIStrings.WarningClassesSuspended;
            var module = BuildProp(schoolCast, "typhoon_module", "Level/v2/home_module", 226, 178, Vector2.zero);
            var floorBag = BuildProp(schoolCast, "typhoon_school_bag_floor", "Level/v2/classroom_bag", 172, 215,
                Vector2.zero, visible: false);
            schoolCast.gameObject.SetActive(false);

            // Typhoon Normal 4 ("during", heavy Rain, Wind and Dark Sky, no warning): through the window the tree
            // sways, the mangoes lie still on the grass and the clothes sway on the line. Mom sits by the sofa.
            // The window inserts share the window origin (ArtSource/README-rollout.md, Typhoon Batch 2 and
            // Batch 6, Normal 4). Nothing moves through the air, and the door stays closed.
            var yardViewCast = Stretch(Rect("Typhoon Normal 4 Cast", shaking));
            var yardViewTyphoon = yardViewCast.gameObject.AddComponent<TyphoonEffect>();
            var yardViewLayers = yardViewTyphoon.layers =
                BuildTyphoonLayers(yardViewCast, "Level/v2/home_window_storm", 304, 72);
            ArtImage((RectTransform)yardViewLayers.transform, "Window Mangoes", S("Level/v2/home_window_mangoes"), 304, 72);
            var clothesFrames = Frames("Level/v2/home_window_clothes", 4);
            yardViewLayers.sway = new[]
            {
                new TyphoonSway
                {
                    image = ArtImage((RectTransform)yardViewLayers.transform, "Window Clothes", clothesFrames[0], 304, 72)
                        .GetComponent<Image>(),
                    frames = clothesFrames,
                },
            };
            var sittingMom = BuildMom(yardViewCast, 319f);
            sittingMom.startY = 230f - 215f;
            sittingMom.startPose = GrownUpPose.Sit;
            sittingMom.PlaceAtStart();
            yardViewCast.gameObject.SetActive(false);

            // Typhoon Hard 4 ("during", heavy Rain, Wind and Dark Sky, no warning): the eye of the storm. After the
            // Action Bar shows, the storm glass fades out over the calm glass with the bike in the yard, and in the
            // Safe Act-out the radio on the table says "Stay inside." and the storm fades back in. Mom sits on the
            // sofa. Placements are in ArtSource/README-rollout.md (Typhoon Batch 9, Hard 4). The door stays closed.
            var eyeCast = Stretch(Rect("Typhoon Hard 4 Cast", shaking));
            var eyeTyphoon = eyeCast.gameObject.AddComponent<TyphoonEffect>();
            eyeTyphoon.calmAfterActionBar = true;
            var eyeLayers = eyeTyphoon.layers = BuildTyphoonLayers(eyeCast, "Level/v2/home_window_storm", 304, 72);
            var eyeRoot = (RectTransform)eyeLayers.transform;
            eyeLayers.calmWindow = ArtImage(eyeRoot, "Window Calm", S("Level/v2/home_window_calm"), 304, 72).GetComponent<Image>();
            var windowBike = ArtImage(eyeRoot, "Window Bike", S("Level/v2/home_window_bike"), 304, 72);
            // The calm glass and the bike lie under the storm glass, which fades out over them.
            var stormGlass = eyeLayers.window.transform.GetSiblingIndex();
            eyeLayers.calmWindow.transform.SetSiblingIndex(stormGlass);
            windowBike.SetSiblingIndex(stormGlass + 1);
            var eyeRadio = BuildProp(eyeCast, "typhoon_radio_on", "Level/v2/evacuation_area_radio_on_0", 199, 151, Vector2.zero);
            var eyeWaves = eyeRadio.gameObject.AddComponent<SpriteAnimator>();
            eyeWaves.frames = Frames("Level/v2/evacuation_area_radio_on", 2);
            eyeWaves.framesPerSecond = 1000f / 260f;
            eyeWaves.randomStart = false;
            // The radio says its line in its own 67 x 26 bubble, up and to the left of it on the table: art x 139 to 205
            // and rows 122 to 147. It stays clear of the radio's sound waves, and of the Hint, which covers art x 211
            // to 267 down to row 127 at 2400 x 1080.
            var radioBubble = BuildSpeechBubble(eyeCast, 67f * Px, 26f * Px);
            radioBubble.name = "Radio Bubble";
            var rb = (RectTransform)radioBubble.transform;
            rb.anchorMin = rb.anchorMax = new Vector2(0f, 1f);
            rb.pivot = new Vector2(0.5f, 1f);
            rb.anchoredPosition = new Vector2(172f * Px, -122f * Px);
            radioBubble.Hide();
            var sofaMom = BuildMom(eyeCast, 314f);
            sofaMom.startY = 230f - 220f;
            sofaMom.startPose = GrownUpPose.Sit;
            sofaMom.PlaceAtStart();
            eyeCast.gameObject.SetActive(false);

            // Flood Normal 2 ("during", heavy Rain and Dark Sky, no Wind and no warning): the flooded yard in the window
            // and the seep under the closed front door, beside the plugged-in fan. Dad waits off-screen on the right and
            // turns off the main switch in the Safe Act-out. The fan is two props: running, and stopped on its first
            // frame. Placements are in ArtSource/README-rollout.md (Flood Batch 1). Every stop stays on dry floor.
            var seepCast = Stretch(Rect("Flood Normal 2 Cast", shaking));
            var seepFlood = seepCast.gameObject.AddComponent<FloodEffect>();
            seepFlood.sky = BuildTyphoonLayers(seepCast, "Level/v2/home_window_flood", 304, 72);
            ArtImage(seepCast, "Switch Box", S("Level/v2/home_switch_box"), 148, 161);
            seepFlood.water = BuildDoorSeep(seepCast);
            ArtImage(seepCast, "Low Outlet", S("Level/v2/home_outlet_low"), 72, 188);
            var fan = BuildAnimatedProp(seepCast, "home_fan", 89, 173, 2, 0.08f);
            var fanOff = BuildProp(seepCast, "home_fan_off", "Level/v2/home_fan_0", 89, 173, Vector2.zero, visible: false);
            var seepMom = BuildMom(seepCast, 314f);
            seepMom.startY = 230f - 220f;
            seepMom.startPose = GrownUpPose.Sit;
            seepMom.PlaceAtStart();
            var seepDad = BuildDad(seepCast, 530f, 230f - 232f, Frames("GrownUp/dad_idle", 2));
            seepDad.frames.turnOffSwitch = Frames("GrownUp/dad_switch", 2);
            seepCast.gameObject.SetActive(false);

            // Flood Easy 1 ("before", light Rain and Dark Sky in the window, no Floodwater): it has rained all day. Mom
            // puts a box up on the cabinet, and the school bag with its workbook lies on the floor by the high shelf.
            // Placements are in ArtSource/README-rollout.md (Flood Batch 2, easy-1). Mom only changes pose at the ending.
            var bagCast = Stretch(Rect("Flood Easy 1 Cast", shaking));
            var bagFlood = bagCast.gameObject.AddComponent<FloodEffect>();
            bagFlood.sky = BuildTyphoonLayers(bagCast, "Level/v2/home_window_storm", 304, 72);
            ArtImage(bagCast, "High Shelf", S("Level/v2/home_shelf_high"), 166, 163);
            var (bagWorkbook, schoolBag) = BuildFloodSchoolBag(bagCast);
            var boxMom = BuildStandingMom(bagCast, 372f, 214f);
            boxMom.startPose = GrownUpPose.Reach;
            boxMom.PlaceAtStart();
            // The box is drawn over Mom's hands, as she lifts it onto the cabinet.
            ArtImage(bagCast, "Mom's Box", S("Level/v2/bedroom_box"), 388, 171);
            bagCast.gameObject.SetActive(false);

            // Flood Normal 5 ("during", heavy Rain and Dark Sky in the window, no Floodwater and no warning): friends call
            // from outside. They are not drawn, and the front door stays closed. Mom sits on the floor in front of the
            // sofa; the school bag and its workbook lie on the floor and the toy by the sofa. Placements are in ArtSource/README-rollout.md (Flood
            // Batch 2, normal-5).
            var riverCast = Stretch(Rect("Flood Normal 5 Cast", shaking));
            var riverFlood = riverCast.gameObject.AddComponent<FloodEffect>();
            riverFlood.sky = BuildTyphoonLayers(riverCast, "Level/v2/home_window_storm", 304, 72);
            ArtImage(riverCast, "High Shelf", S("Level/v2/home_shelf_high"), 166, 163);
            ArtImage(riverCast, "Toy", S("Level/v2/home_toy"), 353, 218);
            var (riverWorkbook, riverBag) = BuildFloodSchoolBag(riverCast);
            var riverMom = BuildMom(riverCast, 314f);
            riverMom.startY = 230f - 220f;
            riverMom.startPose = GrownUpPose.Sit;
            riverMom.PlaceAtStart();
            riverCast.gameObject.SetActive(false);

            // Flood Hard 1 ("before", design H1, heavy Rain and Dark Sky over the high water in the window): the TV shows
            // the Red Rainfall Warning from the first frame and the Caption tells what it says, so no warning bubble
            // plays (F4). The school bag and its workbook are already on the high shelf. Dad and Mom with the Go Bag wait
            // by the front door and do not walk; the toy and the phone lie on the floor on the far side of the room.
            // Placements are in ArtSource/README-rollout.md (Flood Batch 2, hard-1).
            var warnCast = Stretch(Rect("Flood Hard 1 Cast", shaking));
            var warnFlood = warnCast.gameObject.AddComponent<FloodEffect>();
            warnFlood.sky = BuildTyphoonLayers(warnCast, "Level/v2/home_window_flood_high", 304, 72);
            ArtImage(warnCast, "Red Rainfall Warning", S("Level/v2/home_tv_rainfall_red"), 90, 95);
            ArtImage(warnCast, "High Shelf", S("Level/v2/home_shelf_high"), 166, 163);
            ArtImage(warnCast, "Workbook On The Shelf", S("Level/v2/home_workbook"), 170, 138);
            ArtImage(warnCast, "School Bag On The Shelf", S("Level/v2/classroom_bag"), 166, 141);
            ArtImage(warnCast, "Toy", S("Level/v2/home_toy"), 396, 217);
            // The phone leaves the floor when the Student plays the phone pose, which draws it in the hands.
            var warnPhone = BuildProp(warnCast, "flood_phone", "Level/v2/street_phone", 432, 218, Vector2.zero);
            var warnDad = BuildDad(warnCast, 36f, 230f - 215f, Frames("GrownUp/dad_idle", 2));
            // Mom faces Dad with the Go Bag on her back; her still frame is the second frame of her walk, as in Typhoon
            // Hard 1.
            var warnMom = BuildMom(warnCast, 61f);
            warnMom.frames.walk = Frames("GrownUp/mom_walk_gobag", 4);
            warnMom.frames.idle = new[] { warnMom.frames.walk[1] };
            warnMom.startY = 230f - 218f;
            warnMom.startFacingLeft = true;
            warnMom.PlaceAtStart();
            warnCast.gameObject.SetActive(false);

            setting.student = BuildStudent(shaking, withBubble: true);
            setting.student.boy.reachUp = Frames("Student/boy_home_reachup", 2);
            setting.student.girl.reachUp = Frames("Student/girl_home_reachup", 2);
            // Typhoon Easy 3's Unsafe stop: the lit flashlight with its short beam (Typhoon Batch 4).
            setting.student.boy.flashlight = Frames("Student/boy_flashlight", 2);
            setting.student.girl.flashlight = Frames("Student/girl_flashlight", 2);
            var tableFront = ArtImage(shaking, "Table Front", S("Level/v2/table_front"), 174, 188).gameObject;
            tableFront.SetActive(false);

            // Typhoon Normal 2's school bag starts in the Student's hand, held by its handle at the hip (Typhoon
            // Batch 6, Normal 2 placements). It sits on the shared Student, so it shows only in Normal 2. The table
            // front hides the seated Student's legs, and the module is drawn again in front of the seated Student;
            // both are props that Try Again hides again. All three draw over the Student.
            var heldBag = BuildProp(schoolCast, "typhoon_school_bag", "Level/v2/classroom_bag", 0, 0,
                new Vector2(15f, 1f) * Px);
            var held = (RectTransform)heldBag.transform;
            held.SetParent(setting.student.Hands, false);
            held.anchorMin = held.anchorMax = Vector2.zero;
            held.anchoredPosition = heldBag.holdOffset;
            heldBag.gameObject.SetActive(false);
            var schoolTableFront = BuildProp(shaking, "typhoon_table_front", "Level/v2/table_front", 174, 188,
                Vector2.zero, visible: false);
            var moduleFront = BuildProp(shaking, "typhoon_module_front", "Level/v2/home_module", 226, 178,
                Vector2.zero, visible: false);

            // Leave the board and boxes visible without raising the table Reaction into Hint.
            var raisedReaction = new Vector2(0f, 132f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Easy/1", x = 237f, cast = fireHome.gameObject,
                    reactionPosition = new Vector2(144f, 44f),
                    props = new[] { lighter }, grownUps = new[] { fireMom },
                },
                new LevelStart
                {
                    level = "Fire/Normal/5", x = 128f, cast = outletCast.gameObject,
                    reactionPosition = new Vector2(112f, 8f),
                    props = new[] { outlet, sparks, outletFlames, door, extinguisher, discharge, yard },
                    grownUps = new[] { outletDad, outletMom },
                    fire = outletFire, smoke = false, flamesAt = flamesAt,
                },
                new LevelStart
                {
                    level = "Earthquake/Normal/2", x = 281f, cast = packing.gameObject,
                    reactionPosition = raisedReaction,
                    props = new[] { openBag, closedBag, toy, water, can, flashlight, whistle, snack },
                    grownUps = new[] { mom },
                },
                new LevelStart { level = "Earthquake/Normal/3", x = 294f },
                new LevelStart
                {
                    level = "Earthquake/Hard/1", x = 154f, cast = meeting.gameObject,
                    reactionPosition = raisedReaction,
                    props = new[] { park, house }, grownUps = new[] { meetingMom },
                },
                new LevelStart
                {
                    // The bubbles sit left of the Student, so they never cover Mom's face or the radio.
                    level = "Typhoon/Easy/1", x = 144f, cast = news.gameObject,
                    reactionPosition = new Vector2(-150f, 8f),
                    typhoon = newsTyphoon, rain = TyphoonRain.None, wind = false, darkSky = true,
                    props = new[] { newsTv, newsRadio, newsRadioOn }, grownUps = new[] { newsMom },
                },
                new LevelStart
                {
                    // Left of the Student, so the "All ready!" bubble at the Go Bag never covers Mom's face.
                    level = "Typhoon/Easy/3", x = 141f, cast = pack.gameObject,
                    reactionPosition = new Vector2(-120f, 8f),
                    typhoon = packTyphoon, rain = TyphoonRain.None, wind = false, darkSky = true,
                    props = new[] { packTv, packFlashlight, packBagOpen, packBagClosed }, grownUps = new[] { packMom },
                },
                new LevelStart
                {
                    // Right of the Student, so "Mom, the Tanod!" and "I'm safe!" never cover Mom's face.
                    level = "Typhoon/Normal/5", x = 177f, cast = tanodCast.gameObject,
                    reactionPosition = new Vector2(150f, 8f),
                    typhoon = tanodTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    props = new[] { goBag, floorToy }, grownUps = new[] { tanodMom, tanod },
                },
                new LevelStart
                {
                    level = "Typhoon/Normal/2", x = 144f, cast = schoolCast.gameObject,
                    typhoon = schoolTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    props = new[] { signalTwoTv, heldBag, floorBag, module, moduleFront, schoolTableFront },
                    shownOnlyHere = new[] { heldBag.gameObject },
                },
                new LevelStart
                {
                    // Left of the Student, so "I'm safe!" beside Mom never covers her face.
                    level = "Typhoon/Normal/4", x = 165f, cast = yardViewCast.gameObject,
                    reactionPosition = new Vector2(-120f, 8f),
                    typhoon = yardViewTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    grownUps = new[] { sittingMom },
                },
                new LevelStart
                {
                    // The usual 67 x 26 Reaction, centred at (Student x, 151) on the walk line.
                    level = "Typhoon/Hard/4", x = 166f, cast = eyeCast.gameObject,
                    reactionPosition = new Vector2(0f, 64f), reactionSize = new Vector2(67f, 26f) * Px,
                    typhoon = eyeTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = true,
                    props = new[] { eyeRadio }, grownUps = new[] { sofaMom },
                },
                new LevelStart
                {
                    level = "Flood/Normal/2", x = 214f, y = 230f - 232f, cast = seepCast.gameObject,
                    flood = seepFlood, rain = TyphoonRain.Heavy, darkSky = true, floodwater = Floodwater.DoorSeep,
                    props = new[] { fan, fanOff }, grownUps = new[] { seepDad, seepMom },
                },
                new LevelStart
                {
                    // Left of the Student, so "All ready!" never covers the bag and the workbook on the shelf.
                    level = "Flood/Easy/1", x = 92f, y = 230f - 232f, cast = bagCast.gameObject,
                    reactionPosition = new Vector2(-150f, 8f),
                    flood = bagFlood, rain = TyphoonRain.Light, darkSky = true,
                    props = new[] { bagWorkbook, schoolBag }, grownUps = new[] { boxMom },
                },
                new LevelStart
                {
                    level = "Flood/Normal/5", x = 188f, y = 230f - 232f, cast = riverCast.gameObject,
                    flood = riverFlood, rain = TyphoonRain.Heavy, darkSky = true,
                    props = new[] { riverWorkbook, riverBag }, grownUps = new[] { riverMom },
                },
                new LevelStart
                {
                    // The Caption and the Hint move 112 UI units (28 art pixels at 1920 x 1080) right, so the Caption
                    // never covers the TV's "RAINFALL" and "WARNING" at 2400 x 1080 (Flood Batch 2, Caption centre x 268).
                    level = "Flood/Hard/1", x = 246f, y = 230f - 232f, cast = warnCast.gameObject, captionShift = 112f,
                    flood = warnFlood, rain = TyphoonRain.Heavy, darkSky = true,
                    props = new[] { warnPhone }, grownUps = new[] { warnDad, warnMom },
                },
            };
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "tell_mom",
                    steps = new[]
                    {
                        // Walk around the lighter on the foreground side and report it from clear floor.
                        ActOutStep.Walk(228f, -16f), ActOutStep.Walk(177f, -16f),
                        ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutLighter, 1.4f),
                        ActOutStep.GrownUpPoseStep(fireMom, GrownUpPose.Happy),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                new ActOut
                {
                    key = "light_it", steps = new[] { ActOutStep.Walk(219f), ActOutStep.Face(true) },
                },
                new ActOut
                {
                    // Lead with the evacuation. The Student stays outside while the view returns to Dad.
                    key = "tell_dad", placeReaction = true, reactionPosition = new Vector2(-152f, 16f),
                    steps = new[]
                    {
                        ActOutStep.Walk(104f, -5f), ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutSparks, 1.2f),
                        ActOutStep.Face(false), ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.PropShow(door.gameObject),
                        ActOutStep.WalkWith(outletMom, 83f, -2f, new Vector2(51f, 23f)),
                        ActOutStep.HideActor(outletMom), ActOutStep.Walk(48f, 22f),
                        ActOutStep.PropShow(yard.gameObject), ActOutStep.StageStudent(173f, -5f),
                        ActOutStep.StageActor(outletMom, 210f, -4f), ActOutStep.HideActor(outletDad),
                        ActOutStep.GrownUpPoseStep(outletMom, GrownUpPose.Phone, 1.4f),

                        ActOutStep.PropHide(yard.gameObject), ActOutStep.HideActor(), ActOutStep.HideActor(outletMom),
                        ActOutStep.StageActor(outletDad, 127f, -2f),
                        ActOutStep.PropShow(extinguisher.gameObject),
                        ActOutStep.GrownUpWalk(outletDad, 134f, -3f),
                        ActOutStep.GrownUpPickUp(outletDad, extinguisher.gameObject),
                        ActOutStep.GrownUpWalk(outletDad, 225f, -9f),
                        ActOutStep.GrownUpPoseStep(outletDad, GrownUpPose.UseExtinguisher),
                        ActOutStep.PropShow(discharge.gameObject), ActOutStep.Wait(0.54f),
                        ActOutStep.PropHide(outletFlames.gameObject), ActOutStep.Wait(0.18f),
                        ActOutStep.PropHide(discharge.gameObject),
                        ActOutStep.PropPlace(extinguisher.gameObject, PropPlace(231, 214, 26)),
                        ActOutStep.GrownUpWalk(outletDad, 54f, 22f),
                        // Dad leaves and closes the door before the family is shown together outside (FI-23).
                        ActOutStep.HideActor(outletDad), ActOutStep.PropHide(door.gameObject), ActOutStep.Wait(0.35f),

                        ActOutStep.PropShow(yard.gameObject), ActOutStep.StageStudent(173f, -5f),
                        ActOutStep.StageActor(outletMom, 210f, -4f), ActOutStep.StageActor(outletDad, 246f, -4f),
                        ActOutStep.GrownUpPoseStep(outletMom, GrownUpPose.Idle),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Both stops stay on clear floor before the table, well short of the cords.
                new ActOut { key = "water", stopAfter = 0, steps = new[] { ActOutStep.Walk(145f, -5f) } },
                new ActOut
                {
                    key = "pull_plugs", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(154f, -5f), ActOutStep.Pose(StudentPose.Reach, 0.4f) },
                },
                new ActOut
                {
                    key = "hidden", stopAfter = 5, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(308f),
                        ActOutStep.PropPickUp(openBag.gameObject),
                        ActOutStep.Carry(425f),
                        ActOutStep.Pose(StudentPose.Crouch),
                        ActOutStep.PropPlace(openBag.gameObject, PropPlace(437, 191, 23)),
                        ActOutStep.Wait(0.36f),
                    },
                },
                new ActOut
                {
                    key = "go_bag",
                    steps = new[]
                    {
                        ActOutStep.Walk(308f),
                        ActOutStep.Pose(StudentPose.Pack, 0.28f),
                        ActOutStep.PropHide(water.gameObject),
                        ActOutStep.Pose(StudentPose.Pack, 0.28f),
                        ActOutStep.PropHide(can.gameObject),
                        ActOutStep.Pose(StudentPose.Pack, 0.28f),
                        ActOutStep.PropHide(flashlight.gameObject),
                        ActOutStep.Pose(StudentPose.Pack, 0.28f),
                        ActOutStep.PropHide(whistle.gameObject),
                        ActOutStep.PropHide(openBag.gameObject),
                        ActOutStep.PropShow(closedBag.gameObject),
                        ActOutStep.Wait(0.22f),
                        ActOutStep.PropPickUp(closedBag.gameObject),
                        ActOutStep.Carry(108f),
                        ActOutStep.Pose(StudentPose.Crouch),
                        ActOutStep.PropPlace(closedBag.gameObject, PropPlace(73, 191, 23)),
                        ActOutStep.Wait(0.22f),
                        ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.GrownUpPoseStep(mom, GrownUpPose.Happy),
                    },
                },
                new ActOut
                {
                    key = "toys", stopAfter = 5, stopPose = StudentPose.Pack,
                    steps = new[]
                    {
                        ActOutStep.Walk(322f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPickUp(toy.gameObject),
                        ActOutStep.Carry(308f),
                        ActOutStep.Pose(StudentPose.Pack),
                        ActOutStep.Wait(0.36f),
                    },
                },

                new ActOut
                {
                    key = "glass", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(387f) },
                },
                new ActOut
                {
                    key = "sofa", stopAfter = 3, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(307f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Crouch),
                        ActOutStep.Wait(0.30f),
                    },
                },
                new ActOut
                {
                    key = "table",
                    steps = new[]
                    {
                        ActOutStep.Walk(282f),
                        ActOutStep.Overlay(tableFront),
                        ActOutStep.Crouch(240f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Hold, 0.65f),
                        ActOutStep.Calm(),
                    },
                },

                new ActOut
                {
                    key = "own_way", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(91f) },
                },
                new ActOut
                {
                    key = "meeting_place",
                    steps = new[]
                    {
                        ActOutStep.Walk(207f),
                        ActOutStep.Pose(StudentPose.Reach, 0.22f),
                        ActOutStep.PropPickUp(park.gameObject),
                        ActOutStep.Carry(136f),
                        ActOutStep.Pose(StudentPose.ReachUp),
                        ActOutStep.PropPlace(park.gameObject, PropPlace(109, 172, 13)),
                        ActOutStep.Wait(0.4f),
                        ActOutStep.GrownUpPoseStep(meetingMom, GrownUpPose.Happy),
                    },
                },
                new ActOut
                {
                    key = "meet_home", stopAfter = 6, stopPose = StudentPose.ReachUp,
                    steps = new[]
                    {
                        ActOutStep.Walk(226f),
                        ActOutStep.Pose(StudentPose.Reach, 0.22f),
                        ActOutStep.PropPickUp(house.gameObject),
                        ActOutStep.Carry(136f),
                        ActOutStep.Pose(StudentPose.ReachUp),
                        ActOutStep.PropPlace(house.gameObject, PropPlace(109, 172, 13)),
                        ActOutStep.Wait(0.4f),
                    },
                },
                new ActOut
                {
                    key = "phone_numbers", stopAfter = 1, stopPose = StudentPose.Phone,
                    steps = new[] { ActOutStep.Pose(StudentPose.Phone), ActOutStep.Wait(0.45f) },
                },

                // Typhoon Easy 1's Safe Choice: tell Mom the TV news; she is happy and turns the radio on.
                new ActOut
                {
                    key = "tell_news",
                    steps = new[]
                    {
                        ActOutStep.Walk(158f), ActOutStep.Face(false), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutTellMomTyphoon, 1.4f),
                        ActOutStep.GrownUpPoseStep(newsMom, GrownUpPose.Happy, 0.4f),
                        // Mom reaches to the radio and turns it on.
                        ActOutStep.GrownUpPoseStep(newsMom, GrownUpPose.Reach, 0.3f),
                        ActOutStep.PropHide(newsRadio.gameObject), ActOutStep.PropShow(newsRadioOn.gameObject),
                        ActOutStep.Wait(0.5f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Cartoons stops on clear floor in front of the TV, reaching toward it (Batch 5: x 109).
                new ActOut
                {
                    key = "cartoons", stopAfter = 2,
                    steps = new[] { ActOutStep.Walk(109f), ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Reach, 0.4f) },
                },
                // Typhoon Easy 3's Safe Choice: pick up the flashlight, carry it to the open Go Bag, pack it in,
                // and the bag closes.
                new ActOut
                {
                    key = "flashlight_bag",
                    steps = new[]
                    {
                        ActOutStep.Walk(161f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPickUp(packFlashlight.gameObject),
                        ActOutStep.Carry(233f),
                        ActOutStep.Pose(StudentPose.Pack, 0.28f),
                        ActOutStep.PropHide(packFlashlight.gameObject),
                        ActOutStep.PropHide(packBagOpen.gameObject),
                        ActOutStep.PropShow(packBagClosed.gameObject),
                        ActOutStep.Wait(0.22f),
                        // The bag is shut, so Mom stops packing and stands. She does not cheer.
                        ActOutStep.GrownUpPoseStep(packMom, GrownUpPose.Idle),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Play stops where the flashlight lay: the Student holds it lit (the flashlight pose has the
                // flashlight and its short beam), so the floor prop hides until Try Again puts it back.
                new ActOut
                {
                    key = "play_flashlight", stopAfter = 4, stopPose = StudentPose.Flashlight,
                    steps = new[]
                    {
                        ActOutStep.Walk(161f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPickUp(packFlashlight.gameObject),
                        ActOutStep.PropHide(packFlashlight.gameObject),
                        ActOutStep.Pose(StudentPose.Flashlight, 0.7f),
                    },
                },
                // Typhoon Normal 5's Safe Choice (design N5): the Tanod walks on past the window while the Student
                // walks to Mom and tells her. The Student picks up the Go Bag by the table and carries it to the
                // door, where Mom meets the Student, and sets it down at her feet.
                new ActOut
                {
                    key = "tell_tanod",
                    steps = new[]
                    {
                        ActOutStep.WalkWith(tanod, 155f, 0f, new Vector2(386f, tanod.startY)),
                        ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutTellMomTanod, 1.4f),
                        ActOutStep.Walk(215f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPickUp(goBag.gameObject),
                        ActOutStep.CarryWith(tanodMom, 98f, 0f, new Vector2(72f, tanodMom.startY)),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPlace(goBag.gameObject, PropPlace(60, 207, 23)),
                        ActOutStep.Wait(0.22f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Keep playing: the Student sits down on clear floor beside the toy and stops.
                new ActOut
                {
                    key = "keep_playing", stopAfter = 1, stopPose = StudentPose.Sit,
                    steps = new[] { ActOutStep.Walk(286f), ActOutStep.Pose(StudentPose.Sit, 0.5f) },
                },
                // Go out to see the Tanod: the Student walks toward the closed window and stops on clear floor
                // before the sofa, looking at the Tanod. The door is far behind, on the left.
                new ActOut
                {
                    key = "see_tanod", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(329f), ActOutStep.Face(false) },
                },
                // Typhoon Normal 2's Unsafe Choices stop on clear floor before the closed door (x 16 to 72), 31 pixels
                // apart. Walk to school carries the school bag toward the door.
                new ActOut
                {
                    key = "walk_school", stopAfter = 1,
                    steps = new[] { ActOutStep.Carry(95f), ActOutStep.Face(left: true) },
                },
                // Go out to play walks toward the door with the bag still in hand (design N2).
                new ActOut
                {
                    key = "play_rain", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(126f), ActOutStep.Face(left: true) },
                },
                // Typhoon Normal 2's Safe Choice (design N2): the Student sets the bag down by the table, goes round
                // to the far side, sits at the table behind its front and writes in the module, then stands up beside
                // the table and plays happy.
                new ActOut
                {
                    key = "do_module",
                    steps = new[]
                    {
                        ActOutStep.Walk(180f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropHide(heldBag.gameObject),
                        ActOutStep.PropShow(floorBag.gameObject),
                        ActOutStep.Wait(0.22f),
                        ActOutStep.Walk(282f),
                        ActOutStep.PropShow(schoolTableFront.gameObject),
                        ActOutStep.PropHide(module.gameObject),
                        ActOutStep.PropShow(moduleFront.gameObject),
                        ActOutStep.StageStudent(235f, 230f - 201f),
                        ActOutStep.Pose(StudentPose.Sit, 0.6f),
                        ActOutStep.Pose(StudentPose.Pack, 0.8f),
                        ActOutStep.PropHide(moduleFront.gameObject),
                        ActOutStep.PropShow(module.gameObject),
                        ActOutStep.PropHide(schoolTableFront.gameObject),
                        ActOutStep.StageStudent(235f, 0f),
                        ActOutStep.Walk(282f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Typhoon Normal 4's Unsafe Choices stop on clear floor before the closed door, 30 pixels apart. Pick up
                // the mangoes walks toward the door; Bring in the clothes also reaches toward the knob, short of it.
                new ActOut
                {
                    key = "pick_mangoes", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(120f), ActOutStep.Face(left: true) },
                },
                new ActOut
                {
                    key = "bring_clothes", stopAfter = 2, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(90f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach, 0.5f),
                    },
                },
                // Typhoon Normal 4's Safe Choice (design N4): the Student walks away from the door to Mom, sits
                // beside her, then stands up and plays happy.
                new ActOut
                {
                    key = "stay_inside",
                    steps = new[]
                    {
                        ActOutStep.Walk(292f), ActOutStep.Pose(StudentPose.Sit, 0.5f), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Typhoon Hard 4's Unsafe Choices play in the calm and stop on clear floor before the closed door: the
                // run-start to play and the bike face the door; the friend faces the window.
                new ActOut
                {
                    key = "go_play", stopAfter = 1,
                    steps = new[] { ActOutStep.Run(119f), ActOutStep.Face(left: true) },
                },
                new ActOut
                {
                    key = "get_bike", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(87f), ActOutStep.Face(left: true) },
                },
                // Typhoon Hard 4's Safe Choice (design H4): the Student walks to Mom by the radio, the radio says
                // "Stay inside.", the storm fades back in, and the Student sits and listens beside Mom. The Reaction
                // moves to (265,151), clear of the radio and Mom.
                new ActOut
                {
                    key = "listen_radio", placeReaction = true, reactionPosition = new Vector2(-17f * Px, 64f),
                    steps = new[]
                    {
                        ActOutStep.Walk(254f),
                        ActOutStep.ThingSay(radioBubble, UIStrings.WarningRadioStayInside, 1.6f),
                        ActOutStep.StormReturns(),
                        ActOutStep.Walk(282f),
                        ActOutStep.Pose(StudentPose.Sit, 1.5f),
                    },
                },
                new ActOut
                {
                    key = "visit_friend", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(146f), ActOutStep.Face(left: false) },
                },
                // Flood Normal 2's Unsafe Choices stop on dry floor, at least 24 pixels from the water. Nobody touches
                // the plug or the water.
                new ActOut
                {
                    key = "unplug_fan", stopAfter = 2,
                    steps = new[]
                    {
                        ActOutStep.Walk(162f, 230f - 232f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Reach, 0.4f),
                    },
                },
                // Flood Normal 2's Safe Choice (design N2): the Student steps back from the water and calls Dad, who walks
                // in and turns off the main switch. The fan stops.
                new ActOut
                {
                    key = "tell_dad_water",
                    steps = new[]
                    {
                        ActOutStep.Walk(402f, 230f - 232f), ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Call), ActOutStep.Say(UIStrings.ActOutDadWater, 1.4f),
                        ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.GrownUpWalk(seepDad, 458f, 230f - 230f),
                        ActOutStep.GrownUpWalk(seepDad, 250f, 230f - 226f),
                        ActOutStep.GrownUpWalk(seepDad, 144f, 230f - 221f),
                        ActOutStep.GrownUpPoseStep(seepDad, GrownUpPose.TurnOffSwitch, 0.8f),
                        ActOutStep.PropHide(fan.gameObject), ActOutStep.PropShow(fanOff.gameObject),
                        ActOutStep.Wait(0.4f), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                new ActOut
                {
                    // The Reaction sits to the right, so the fan stays in view.
                    key = "wipe_water", stopAfter = 2, placeReaction = true, reactionPosition = new Vector2(15f * Px, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(140f, 230f - 232f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                    },
                },
                // Flood Easy 1's Unsafe Choice: the Student walks past the bag toward the sofa and stops.
                new ActOut
                {
                    key = "bag_floor", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(285f, 230f - 232f), ActOutStep.Face(left: false) },
                },
                // Flood Easy 1's Safe Choice (design E1, FL-04): the Student puts the school bag and its workbook up on the
                // high shelf while Mom puts a box up. Mom cheers once the bag is up.
                new ActOut
                {
                    key = "bag_up",
                    steps = FloodBagUpHigh(schoolBag, bagWorkbook).Concat(new[]
                    {
                        ActOutStep.Wait(0.3f),
                        // Batch 2's ending stands two rows lower than the reach.
                        ActOutStep.Walk(162f, 230f - 210f),
                        ActOutStep.GrownUpPoseStep(boxMom, GrownUpPose.Happy, 0.3f),
                        ActOutStep.Pose(StudentPose.Happy),
                    }).ToArray(),
                },
                // Flood Normal 5's Unsafe Choices: the Student walks toward the closed front door and stops inside the
                // room, at two different x. The door never opens.
                new ActOut
                {
                    key = "go_riverbank", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(76f, 230f - 232f), ActOutStep.Face(left: true) },
                },
                // Flood Normal 5's Safe Choice (design N5, FL-12): the Student stays home. On the way to Mom the Student
                // puts the school bag and its workbook up on the high shelf (Flood Batch 2's route, FL-04), then sits
                // beside Mom in front of the sofa.
                new ActOut
                {
                    key = "stay_home",
                    steps = FloodBagUpHigh(riverBag, riverWorkbook).Concat(new[]
                    {
                        ActOutStep.Wait(0.3f),
                        ActOutStep.Walk(259f, 230f - 232f),
                        ActOutStep.Walk(340f, 230f - 222f),
                        ActOutStep.Pose(StudentPose.Sit, 0.6f),
                        ActOutStep.Walk(341f, 230f - 223f),
                        ActOutStep.Pose(StudentPose.Happy),
                    }).ToArray(),
                },
                new ActOut
                {
                    key = "go_bridge", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(108f, 230f - 232f), ActOutStep.Face(left: true) },
                },
                // Flood Hard 1's Unsafe Choices (Flood Batch 2, hard-1) stop on dry floor on the right of the room, away
                // from the TV, the door and every plug. Waiting sits on the floor by the sofa.
                new ActOut
                {
                    key = "wait_for_water", stopAfter = 2, stopPose = StudentPose.Sit,
                    steps = new[]
                    {
                        ActOutStep.Walk(324f, 230f - 225f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Sit, 0.4f),
                    },
                },
                // Going back for the toy crouches beside it and stops; the toy stays on the floor.
                new ActOut
                {
                    key = "back_for_toy", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(389f, 230f - 232f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                    },
                },
                // Flood Hard 1's Safe Choice (design H1, FL-08, TY-51): the Student walks to the front door and stands with
                // Mom, who has the Go Bag, and Dad. They do not walk; the ending faces the room.
                new ActOut
                {
                    // "All ready!" sits right of the Student, so it never covers Mom's and Dad's faces or the shelf.
                    key = "leave_now", placeReaction = true, reactionPosition = new Vector2(150f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(154f, 230f - 232f), ActOutStep.Walk(83f, 230f - 225f),
                        ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Finishing the game picks up the phone from the floor and plays the phone pose, then stops.
                new ActOut
                {
                    key = "finish_game", stopAfter = 3, stopPose = StudentPose.Phone,
                    steps = new[]
                    {
                        ActOutStep.Walk(432f, 230f - 232f), ActOutStep.Face(left: false), ActOutStep.PropHide(warnPhone.gameObject),
                        ActOutStep.Pose(StudentPose.Phone, 0.5f),
                    },
                },
            };
            return setting;
        }

        // The Dark Sky of a home "before" Level: the grey panes in the living room window, still from the start.
        static TyphoonEffect BuildHomeDarkSky(RectTransform cast)
        {
            var typhoon = cast.gameObject.AddComponent<TyphoonEffect>();
            typhoon.layers = BuildTyphoonLayers(cast, new[] { S("Level/v2/home_window_grey") }, 304, 72, "Window Grey");
            return typhoon;
        }

        // Flood's school bag (Fire's classroom_bag) with the workbook peeking out behind it, on the floor at (120,209), with
        // the workbook's top left at the bag's + (4,-3) (Flood Batch 2). Carried facing right, the bag's top left is at the
        // feet + (-2,-40): with the feet at (16,49) in the 32x50 frame, the bag sits at (14,9) and the workbook at (18,6).
        static (LevelProp workbook, LevelProp bag) BuildFloodSchoolBag(RectTransform cast)
        {
            var workbook = BuildProp(cast, "flood_workbook", "Level/v2/home_workbook", 124, 206,
                new Vector2(18f, 50f - 6f - 7f) * Px);
            var bag = BuildProp(cast, "flood_school_bag", "Level/v2/classroom_bag", 120, 209,
                new Vector2(14f, 50f - 9f - 23f) * Px);
            return (workbook, bag);
        }

        // Flood Easy 1 and Normal 5 (Flood Batch 2): walk to the school bag, crouch and pick it up with its workbook, carry
        // them to the high shelf and reach up to put them there. The workbook stays in view on the shelf.
        static ActOutStep[] FloodBagUpHigh(LevelProp bag, LevelProp workbook) => new[]
        {
            ActOutStep.Walk(118f, 230f - 232f), ActOutStep.Face(left: false),
            ActOutStep.Pose(StudentPose.Crouch, 0.22f),
            ActOutStep.PropPickUp(workbook.gameObject), ActOutStep.PropPickUp(bag.gameObject),
            ActOutStep.CarryTo(146f, 230f - 222f), ActOutStep.CarryTo(162f, 230f - 208f),
            ActOutStep.Pose(StudentPose.ReachUp),
            ActOutStep.PropPlace(bag.gameObject, PropPlace(166, 141, 23)),
            ActOutStep.PropPlace(workbook.gameObject, PropPlace(170, 138, 7)),
        };

        // Centres a held prop on the Carry pose's hands at (23, 30) in the 32x50 frame.
        static LevelProp BuildHomeProp(RectTransform parent, string key, int x, int y, int width, int height,
            bool visible = true)
        {
            var grip = new Vector2(23f - width / 2f, 20f - height / 2f) * Px;
            return BuildProp(parent, key, "Level/v2/home_" + key, x, y, grip, visible);
        }

        // The Firefighter: 36x62 frames registered at (18,61), the mask at the neck so the face shows
        // (ArtSource/README-rollout.md, Fire Batch 4).
        static GrownUpActor BuildFirefighter(RectTransform parent, float startX, float startY)
        {
            var r = Rect("Firefighter", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(36f * Px, 62f * Px);

            var firefighter = r.gameObject.AddComponent<GrownUpActor>();
            firefighter.kind = GrownUpKind.Firefighter;
            firefighter.unitsPerPixel = Px;
            firefighter.feetY = 1080f - 230f * Px;
            firefighter.startX = startX;
            firefighter.startY = startY;
            firefighter.frames = new GrownUpFrames
            {
                idle = Frames("GrownUp/firefighter_idle", 2),
                walk = Frames("GrownUp/firefighter_walk", 4),
                wave = Frames("GrownUp/firefighter_wave", 2),
                kneel = Frames("GrownUp/firefighter_kneel", 2),
            };
            firefighter.body = Img(Stretch(Rect("Body", r)), firefighter.frames.idle[0], Color.white);
            firefighter.PlaceAtStart();
            return firefighter;
        }

        // The Barangay Tanod: 36x62 frames registered at (18,61), facing right on his walk (ArtSource/README-rollout.md,
        // Typhoon Batch 3 and the corrected hand poses of Batch 10). His face is friendly and in view.
        static GrownUpActor BuildTanod(RectTransform parent, float startX, float startY)
        {
            var r = Rect("Barangay Tanod", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(36f * Px, 62f * Px);

            var tanod = r.gameObject.AddComponent<GrownUpActor>();
            tanod.kind = GrownUpKind.Tanod;
            tanod.unitsPerPixel = Px;
            tanod.feetY = 1080f - 230f * Px;
            tanod.startX = startX;
            tanod.startY = startY;
            tanod.frames = new GrownUpFrames
            {
                idle = Frames("GrownUp/tanod_idle", 2),
                walk = Frames("GrownUp/tanod_walk", 4),
                wave = Frames("GrownUp/tanod_wave", 2),
                megaphone = Frames("GrownUp/tanod_megaphone", 2),
            };
            tanod.body = Img(Stretch(Rect("Body", r)), tanod.frames.idle[0], Color.white);
            tanod.PlaceAtStart();
            return tanod;
        }

        // Typhoon Normal 5's Tanod, outside in the street behind the living room window: he shows only through the
        // glass (the Batch 2 glass mask at (304,72), with the mullion and the curtains in front of him), with his
        // feet on art row 135. He calls through the megaphone from the middle of the window (x 334); x 284 and 386
        // are behind the wall. His bubble sits under the window, clear of the Caption and the Hint at both sizes.
        static GrownUpActor BuildTanodAtWindow(RectTransform cast)
        {
            var glass = ArtImage(cast, "Tanod Window Glass", S("Level/v2/home_window_mask"), 304, 72);
            glass.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            // The street behind the glass spans the whole 480 x 270 art, so the Tanod uses the usual art places.
            var street = Rect("Street Behind The Window", glass);
            street.anchorMin = street.anchorMax = street.pivot = new Vector2(0f, 1f);
            street.sizeDelta = new Vector2(1920f, 1080f);
            street.anchoredPosition = new Vector2(-304f * Px, 72f * Px);

            var tanod = BuildTanod(street, 334f, 230f - 135f);
            tanod.startPose = GrownUpPose.Megaphone;
            tanod.PlaceAtStart();

            var bubble = BuildSpeechBubble(cast, 520f, 104f);
            var b = (RectTransform)bubble.transform;
            b.anchorMin = b.anchorMax = new Vector2(0f, 1f);
            b.pivot = new Vector2(0.5f, 1f);
            b.anchoredPosition = new Vector2(334f * Px, -141f * Px);
            bubble.Hide();
            tanod.bubble = bubble;
            return tanod;
        }

        // The TV reading SIGNAL NO. 1 in the Typhoon Easy 1 and Easy 3 casts.
        static LevelProp BuildTyphoonTv(RectTransform cast) =>
            BuildProp(cast, "typhoon_tv_signal_1", "Level/v2/home_tv_signal_1", 90, 95, Vector2.zero);

        // Typhoon Normal 2's TV says the warning in a speech bubble under the screen, between the TV and the board.
        // It stays clear of the Caption, which covers the art down to about row 100 at 2400 x 1080, and the Hint.
        static SpeechBubble BuildTvBubble(RectTransform cast)
        {
            var bubble = BuildSpeechBubble(cast, 480f, 104f);
            var b = (RectTransform)bubble.transform;
            b.anchorMin = b.anchorMax = new Vector2(0f, 1f);
            b.pivot = new Vector2(0.5f, 1f);
            b.anchoredPosition = new Vector2(115f * Px, -124f * Px);
            bubble.Hide();
            return bubble;
        }

        // Mom standing in the living room with her feet on art row footY, with a reach toward a prop beside her.
        static GrownUpActor BuildStandingMom(RectTransform cast, float x, float footY)
        {
            var mom = BuildMom(cast, x);
            mom.startY = 230f - footY;
            mom.frames.reach = new[] { S("GrownUp/mom_reach_0") };
            mom.PlaceAtStart();
            return mom;
        }

        static GrownUpActor BuildMom(RectTransform parent, float startX)
        {
            var r = Rect("Mom", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(36f * Px, 62f * Px);

            var mom = r.gameObject.AddComponent<GrownUpActor>();
            mom.kind = GrownUpKind.Mom;
            mom.unitsPerPixel = Px;
            mom.feetY = 1080f - 230f * Px;
            mom.startX = startX;
            mom.frames = new GrownUpFrames
            {
                idle = Frames("GrownUp/mom_idle", 2),
                happy = Frames("GrownUp/mom_happy", 2),
                walk = Frames("GrownUp/mom_walk", 4),
                sit = Frames("GrownUp/mom_sit", 2),
                hurtSit = Frames("GrownUp/mom_hurtsit", 2),
            };
            mom.body = Img(Stretch(Rect("Body", r)), mom.frames.idle[0], Color.white);
            mom.PlaceAtStart();
            return mom;
        }

        static LevelSetting BuildHomeNightV2(RectTransform world)
        {
            var group = Stretch(Rect("Home Night V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.HomeNight);
            setting.artAnchorY = 0f;
            ArtImage(group, "Living Room at Night", S("Level/v2/bg_home_night"), 0, 0);

            // Fire Easy 2: the curtain, the plate, Mom standing by the table and the lit candle near the curtain. They
            // keep their order, in a cast of their own, so Typhoon Hard 3 shows none of them.
            var fireCast = Stretch(Rect("Fire Easy 2 Cast", group));
            BuildLevelAnimation(fireCast, "Curtain", Frames("Level/v2/home_night_curtain", 2),
                292, 65, 1f / 0.42f, onlyWhileShaking: false);
            ArtImage(fireCast, "Plate", S("Level/v2/home_night_plate"), 193, 206);
            var mom = BuildMom(fireCast, 264f);
            mom.startY = -3f;
            mom.frames.reach = new[] { S("GrownUp/mom_reach_0") };
            mom.frames.offerFlashlight = new[] { S("GrownUp/mom_reach_1") };
            mom.frames.carryCandle = Frames("GrownUp/mom_candle_carry", 4);

            var loop = BuildLevelAnimation(fireCast, "Candle", Frames("Level/v2/home_night_candle", 2),
                289, 170, 1f / 0.24f, onlyWhileShaking: false);
            var candle = loop.gameObject.AddComponent<LevelProp>();
            candle.image = loop.GetComponent<Image>();
            candle.key = "candle";
            candle.holdOffset = new Vector2(30f, 28f) * Px;
            fireCast.gameObject.SetActive(false);

            // Typhoon Hard 3 ("during", heavy Rain and Wind at night): the power is out, and the storm shows only in
            // the night window. The shelf holds the flashlight, the unlit candle and the closed matchbox; Mom sits on
            // the floor. Only the flashlight ever leaves the shelf (ADR 0005). Placements are in
            // ArtSource/README-rollout.md (Typhoon Batch 9, Hard 3). Nothing moves through the air.
            var brownout = Stretch(Rect("Typhoon Hard 3 Cast", group));
            var brownoutTyphoon = brownout.gameObject.AddComponent<TyphoonEffect>();
            brownoutTyphoon.layers = BuildTyphoonLayers(brownout, "Level/v2/home_night_window_storm", 304, 72);
            var shelf = BuildProp(brownout, "typhoon_night_shelf", "Level/v2/home_night_shelf", 262, 170, Vector2.zero);
            // Picked up where it lies: the reach-up hand at (260,213) is on it, so it keeps its place on the pickup.
            // On the walk to Mom its grip (3,4) sits on the Student's hand in each walk frame (Typhoon Batch 4).
            var nightFlashlight = BuildProp(brownout, "typhoon_night_flashlight", "Level/v2/home_night_flashlight",
                264, 162, new Vector2(20f, 43f) * Px);
            nightFlashlight.grip = new Vector2(3f, 4f);
            nightFlashlight.boyWalkHands = new[] { new Vector2(9f, 32f), new Vector2(14f, 31f), new Vector2(19f, 32f), new Vector2(14f, 31f) };
            nightFlashlight.girlWalkHands = new[] { new Vector2(9f, 35f), new Vector2(14f, 34f), new Vector2(19f, 35f), new Vector2(14f, 34f) };
            var unlitCandle = BuildProp(brownout, "typhoon_night_candle_unlit", "Level/v2/home_night_candle_unlit",
                281, 156, Vector2.zero);
            var matches = BuildProp(brownout, "typhoon_night_matches", "Level/v2/home_night_matches", 296, 164, Vector2.zero);
            var floorMom = BuildMom(brownout, 123f);
            floorMom.startY = 230f - 225f;
            floorMom.startPose = GrownUpPose.Sit;
            floorMom.PlaceAtStart();
            brownout.gameObject.SetActive(false);

            setting.student = BuildStudent(group, withBubble: true);
            setting.student.boy.flashlight = Frames("Student/boy_flashlight", 2);
            setting.student.girl.flashlight = Frames("Student/girl_flashlight", 2);
            setting.student.boy.reachUp = Frames("Student/boy_home_reachup", 2);
            setting.student.girl.reachUp = Frames("Student/girl_home_reachup", 2);
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(520f, 126f);

            // Hard 3's flashlight rests on the floor beside the seated Student, drawn in front of the Student.
            var brownoutFront = Stretch(Rect("Typhoon Hard 3 Front", group));
            var restingFlashlight = BuildProp(brownoutFront, "typhoon_night_flashlight_resting",
                "Level/v2/home_night_flashlight", 155, 224, Vector2.zero, visible: false);
            brownoutFront.gameObject.SetActive(false);

            // The usual 67 x 26 Reaction, centred at (Student x, 151) on the walk line.
            var hardReactionSize = new Vector2(67f, 26f) * Px;
            var hardReaction = new Vector2(0f, 64f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Easy/2", x = 147f, y = -7f, cast = fireCast.gameObject,
                    grownUps = new[] { mom }, props = new[] { candle },
                    reactionPosition = new Vector2(-300f, 32f),
                },
                new LevelStart
                {
                    level = "Typhoon/Hard/3", x = 176f, cast = brownout.gameObject,
                    reactionPosition = hardReaction, reactionSize = hardReactionSize,
                    typhoon = brownoutTyphoon, rain = TyphoonRain.Heavy, wind = true, darkSky = false,
                    props = new[] { shelf, nightFlashlight, unlitCandle, matches, restingFlashlight },
                    grownUps = new[] { floorMom },
                    shownOnlyHere = new[] { brownoutFront.gameObject },
                },
            };
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "tell_mom",
                    steps = new[]
                    {
                        ActOutStep.Pose(StudentPose.Call), ActOutStep.Say(UIStrings.ActOutCandle, 2f),
                        ActOutStep.GrownUpWalk(mom, 277f, 20f),
                        ActOutStep.GrownUpPoseStep(mom, GrownUpPose.Reach, 0.35f),
                        ActOutStep.GrownUpPickUp(mom, candle.gameObject),
                        ActOutStep.Wait(0.12f),
                        ActOutStep.GrownUpCarry(mom, 258f, -6f),
                        ActOutStep.GrownUpCarry(mom, 187f, -6f),
                        ActOutStep.GrownUpPoseStep(mom, GrownUpPose.Reach, 0.16f),
                        ActOutStep.PropPlace(candle.gameObject, PropPlace(199, 196, 12)),
                        ActOutStep.GrownUpWalk(mom, 178f, -13f),
                        ActOutStep.GrownUpTurn(mom, left: true),
                        ActOutStep.Walk(151f, -5f), ActOutStep.Pose(StudentPose.Reach),
                        ActOutStep.GrownUpPoseStep(mom, GrownUpPose.OfferFlashlight, 0.65f),
                        ActOutStep.GrownUpPoseStep(mom, GrownUpPose.Idle),
                        ActOutStep.Pose(StudentPose.Flashlight),
                    },
                },
                new ActOut
                {
                    key = "play_candle", steps = new[] { ActOutStep.Walk(216f, -7f) },
                },
                // Typhoon Hard 3's Safe Choice (design H3, Typhoon Batch 9): the Student walks to the shelf, reaches up
                // for the flashlight, steps down and turns it on, carries it to Mom on the walk grips and sits beside
                // her, with the flashlight resting on the floor. The candle and the matches stay on the shelf.
                new ActOut
                {
                    key = "flashlight_on",
                    steps = new[]
                    {
                        ActOutStep.Walk(254f, 230f - 222f),
                        ActOutStep.Walk(260f, 230f - 213f),
                        ActOutStep.Pose(StudentPose.ReachUp, 0.35f),
                        ActOutStep.PropPickUp(nightFlashlight.gameObject),
                        ActOutStep.Walk(267f, 0f),
                        ActOutStep.PropHide(nightFlashlight.gameObject),
                        ActOutStep.Pose(StudentPose.Flashlight, 0.8f),
                        ActOutStep.PropPickUp(nightFlashlight.gameObject),
                        ActOutStep.Walk(201f, 0f),
                        ActOutStep.Walk(151f, 0f),
                        ActOutStep.PropHide(nightFlashlight.gameObject),
                        ActOutStep.PropShow(restingFlashlight.gameObject),
                        ActOutStep.Pose(StudentPose.Sit),
                    },
                },
                // Light a candle stops on clear floor left of every shelf item, and nobody touches the candle or the
                // matches. The Reaction moves to (213,151), so the shelf stays in view.
                new ActOut
                {
                    key = "light_candle", stopAfter = 0, placeReaction = true, reactionPosition = new Vector2(-22f * Px, 64f),
                    steps = new[] { ActOutStep.Walk(235f) },
                },
                // Check the lights stops before the closed door; play games plays the phone pose where the Student stands.
                new ActOut
                {
                    key = "check_lights", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(93f), ActOutStep.Face(left: true) },
                },
                new ActOut
                {
                    key = "phone_games", stopAfter = 1, stopPose = StudentPose.Phone,
                    steps = new[] { ActOutStep.Pose(StudentPose.Phone), ActOutStep.Wait(0.45f) },
                },
            };
            return setting;
        }

        // Fire Easy 3 and Normal 4's kitchen in the v2 art: the screen door on the left (x 25-85), the sink,
        // and the stove (left side at x 308, left knob at (310,189)). Nothing here shakes. Placements and
        // the exit spots are in ArtSource/README-rollout.md (Fire Batch 5). In the Fire Levels the Student never passes x 250,
        // and never touches the pot, the pan or the stove. Only Mom does, as an adult action (FI-49, FI-51).
        // Flood Normal 3 has no Flames, so its Safe Choice walks past the stove to the counter on the right.
        static LevelSetting BuildKitchenV2(RectTransform world)
        {
            var group = Stretch(Rect("Kitchen V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Kitchen);
            setting.artAnchorY = 0f;
            ArtImage(group, "Kitchen", S("Level/v2/bg_kitchen"), 0, 0);

            // Easy 3: the pot boils over on the lit burner while Mom is outside the screen door. The burner
            // is drawn over the pot so its flames show under the pot.
            var potCast = Stretch(Rect("Fire Easy 3 Cast", group));
            var pot = BuildAnimatedProp(potCast, "kitchen_pot", 311, 155, 2, 0.26f);
            var potBurner = BuildAnimatedProp(potCast, "kitchen_burner", 314, 170, 2, 0.18f);
            var outsideMom = BuildMom(potCast, -20f);
            outsideMom.startY = 20f;
            outsideMom.frames.turnOffStove = new[] { S("GrownUp/mom_lid_1") };
            outsideMom.PlaceAtStart();
            potCast.gameObject.SetActive(false);

            // Normal 4: the oil in Mom's pan catches fire while she is outside the screen door. The Student
            // sees the Flames: no Fire Bell and no shout start the Level. Mom comes in only after the Safe
            // Choice's shout. The pan Flames are the Fire layer's Flames, based on the pan rim; the lid draws
            // over them once it covers the pan.
            var panCast = Stretch(Rect("Fire Normal 4 Cast", group));
            var pan = BuildProp(panCast, "kitchen_pan", "Level/v2/kitchen_pan", 301, 166, Vector2.zero);
            var panBurner = BuildAnimatedProp(panCast, "kitchen_burner", 314, 170, 2, 0.18f);
            var fire = panCast.gameObject.AddComponent<FireEffect>();
            fire.start = FireStart.SeenFlames;
            fire.layers = BuildFireLayers(panCast, "Level/v2/flames_pan", 3);
            var panFlames = fire.layers.flames.gameObject.AddComponent<LevelProp>();
            panFlames.key = "pan_flames";
            panFlames.image = fire.layers.flames;
            // The pan Flames' base centre (8,9) sits on the pan rim: top-left (317,160), 16x10.
            var flamesAt = Rect("Pan Flames Base", panCast);
            flamesAt.anchorMin = flamesAt.anchorMax = flamesAt.pivot = Vector2.zero;
            flamesAt.anchoredPosition = new Vector2(325f * Px, 1080f - 170f * Px);
            // The lid's handle sits in Mom's reaching hand at (32,33) in her 36x62 frame.
            var lid = BuildProp(panCast, "kitchen_lid", "Level/v2/kitchen_pan_lid", 254, 154, new Vector2(20f, 25f) * Px);
            // The cup waits on the counter left of the sink, for the Unsafe "Throw water on it". The Student
            // holds it on the Carry pose's hands at (23, 30) in the 32x50 frame.
            var cup = BuildProp(panCast, "kitchen_cup", "Level/v2/kitchen_cup", 122, 150,
                new Vector2(23f - 11f / 2f, 20f - 12f / 2f) * Px);
            // Mom waits outside the screen door, off screen as in Easy 3.
            var cook = BuildMom(panCast, -20f);
            cook.startY = 20f;
            cook.frames.reach = new[] { S("GrownUp/mom_reach_0") };
            cook.frames.coverPan = new[] { S("GrownUp/mom_lid_0") };
            cook.frames.turnOffStove = new[] { S("GrownUp/mom_lid_1") };
            cook.PlaceAtStart();
            panCast.gameObject.SetActive(false);

            // Flood Normal 3 ("during", design N3, boiled water): heavy Rain fades in in the kitchen window only, with the
            // rain loop under the music. There is no Dark Sky, no Floodwater and no Grown-up; nothing shakes and nobody
            // speaks before the Choices. The covered jug and the cup wait on the counter and the rain drum stands by the
            // screen door. Placements are in ArtSource/README-rollout.md (Flood Batch 2, normal-3). Nobody is shown
            // drinking, and no hand touches the drum, the tap or the sink.
            var waterCast = Stretch(Rect("Flood Normal 3 Cast", group));
            var waterFlood = waterCast.gameObject.AddComponent<FloodEffect>();
            waterFlood.sky = BuildTyphoonLayers(waterCast, "Level/v2/kitchen_window_rain", 117, 72);
            ArtImage(waterCast, "Rain Drum", S("Level/v2/kitchen_rain_drum"), 85, 180);
            // The jug and the cup are props, so Try Again puts them back on the counter if anything moves them.
            var jug = BuildProp(waterCast, "flood_kitchen_jug", "Level/v2/kitchen_jug", 422, 145, Vector2.zero);
            var waterCup = BuildProp(waterCast, "flood_kitchen_cup", "Level/v2/kitchen_cup", 437, 151, Vector2.zero);
            waterCast.gameObject.SetActive(false);

            const float startX = 176f;
            setting.student = BuildStudent(group, withBubble: true);
            setting.startX = startX;
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Easy/3", x = startX, cast = potCast.gameObject,
                    props = new[] { pot, potBurner }, grownUps = new[] { outsideMom },
                },
                new LevelStart
                {
                    level = "Fire/Normal/4", x = startX, cast = panCast.gameObject, fire = fire,
                    smoke = false, flamesAt = flamesAt,
                    // Keep the Reaction left of the Student, clear of the stove and the pan Flames.
                    reactionPosition = new Vector2(-140f, 8f),
                    props = new[] { pan, panBurner, panFlames, lid, cup }, grownUps = new[] { cook },
                },
                new LevelStart
                {
                    // The Happy Reaction sits left of the Student at (382,119), above the jug and the cup and clear of the
                    // Caption and the Pause button (user, 2026-12-10).
                    level = "Flood/Normal/3", x = 243f, y = 230f - 232f, cast = waterCast.gameObject,
                    reactionPosition = new Vector2(-30.5f, 16f) * Px,
                    flood = waterFlood, rain = TyphoonRain.Heavy,
                    props = new[] { jug, waterCup },
                },
            };
            const float exitStudentX = 59f, exitStudentY = 17f, exitMomX = 41f, exitMomY = 20f;
            setting.actOuts = new[]
            {
                // Easy 3's Safe Choice: call Mom from where the Student stands, facing the screen door.
                // Mom comes in to the knob and turns the heat down.
                new ActOut
                {
                    key = "call_mom",
                    steps = new[]
                    {
                        ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutPot, 1.4f),
                        ActOutStep.GrownUpWalk(outsideMom, 295f, 20f),
                        ActOutStep.GrownUpPoseStep(outsideMom, GrownUpPose.TurnOffStove),
                        ActOutStep.PropHide(potBurner.gameObject),
                        ActOutStep.Wait(0.6f),
                        ActOutStep.GrownUpPoseStep(outsideMom, GrownUpPose.Idle),
                        ActOutStep.Face(false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Easy 3's Unsafe Choice: walk toward the pot and stop on the open floor before the stove.
                new ActOut { key = "move_pot", stopAfter = 0, steps = new[] { ActOutStep.Walk(244f) } },
                // Normal 4's Safe Choice: shout "Fire!" toward the screen door. Mom comes in, slides the lid
                // over the pan and turns off the stove, then leads the Student to the screen door.
                new ActOut
                {
                    // At the screen door Mom stands left of the Student: put "I'm safe!" on the right.
                    key = "shout_out", placeReaction = true, reactionPosition = new Vector2(190f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Face(true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ShoutFire, 1.2f),
                        ActOutStep.GrownUpWalk(cook, 258f, 20f),
                        ActOutStep.Face(false), ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.GrownUpPoseStep(cook, GrownUpPose.Reach, 0.35f),
                        ActOutStep.GrownUpPickUp(cook, lid.gameObject),
                        ActOutStep.GrownUpCarry(cook, 295f, 20f),
                        ActOutStep.GrownUpPoseStep(cook, GrownUpPose.CoverPan),
                        ActOutStep.PropPlace(lid.gameObject, PropPlace(313, 162, 9)),
                        ActOutStep.PropHide(panFlames.gameObject),
                        ActOutStep.Wait(0.6f),
                        ActOutStep.GrownUpPoseStep(cook, GrownUpPose.TurnOffStove),
                        ActOutStep.PropHide(panBurner.gameObject),
                        ActOutStep.Wait(0.6f),
                        ActOutStep.GrownUpWalk(cook, 120f, exitMomY),
                        ActOutStep.WalkWith(cook, exitStudentX, exitStudentY, new Vector2(exitMomX, exitMomY)),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Normal 4's Unsafe Choices stop on the open floor before the stove. For the water,
                // the Student takes the cup from the counter and carries it toward the pan.
                new ActOut
                {
                    key = "water", stopAfter = 3,
                    steps = new[]
                    {
                        ActOutStep.Walk(128f), ActOutStep.Pose(StudentPose.Reach, 0.4f),
                        ActOutStep.PropPickUp(cup.gameObject), ActOutStep.Carry(226f),
                    },
                },
                new ActOut { key = "carry_pan", stopAfter = 0, steps = new[] { ActOutStep.Walk(234f) } },

                // Flood Normal 3's Unsafe Choices (design N3, FL-13, TY-58) reach facing left and stop short: by the rain
                // drum beside the screen door at (128,221), where the hand stays clear of the drum and its dipper (the
                // table's (112,221) touched it; user, 2026-12-10), and in front of the sink at (187,216), well short of the
                // tap. Each Reaction leaves the drum and the tap in view and clears the Caption and the Hint (user,
                // 2026-12-10).
                new ActOut
                {
                    key = "drink_drum", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(-30.5f, 8f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(128f, 230f - 221f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach, 0.4f),
                    },
                },
                new ActOut
                {
                    key = "drink_tap", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(20.5f, 0f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(187f, 230f - 216f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach, 0.4f),
                    },
                },
                // Flood Normal 3's Safe Choice: the Student walks past the stove to the counter and reaches toward the
                // covered jug and the cup without taking them (nobody is shown drinking), then turns to the front, happy,
                // two rows lower at (455,211).
                new ActOut
                {
                    key = "drink_boiled",
                    steps = new[]
                    {
                        ActOutStep.Walk(381f, 230f - 232f), ActOutStep.Walk(455f, 230f - 209f),
                        ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach, 0.6f),
                        ActOutStep.StageStudent(455f, 230f - 211f), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            return setting;
        }

        static LevelSetting BuildYardV2(RectTransform world)
        {
            var group = Stretch(Rect("Yard V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Yard);
            setting.artAnchorY = 0f;

            // The yard and the Student are shared by every yard Level; each Level's cast sits between them, so Fire Hard 4
            // draws as it did: the yard, the siga, then the Student. Only Flood Easy 3's front layer is drawn after the
            // Student.
            ArtImage(group, "Yard", S("Level/v2/bg_yard"), 0, 0);
            var cast = Stretch(Rect("Fire Hard 4 Cast", group));
            var siga = BuildAnimatedProp(cast, "yard_siga", 94, 194, 4, 0.16f);
            var fire = cast.gameObject.AddComponent<FireEffect>();
            fire.start = FireStart.SeenFlames;
            fire.alarmSeconds = 1.2f;

            // Typhoon Easy 2 ("before", Dark Sky and light Wind from the first frame): the trees and the clothes
            // sway and small leaves blow across the top band. Dad kneels by the drum, tying it down; the pail, the
            // ball and the plastic chair are on the grass. Placements are in ArtSource/README-rollout.md (Typhoon
            // Batch 2, leaf bands, Batch 3, dad_carry, and Batch 5, Easy 2 route). Nothing else moves in the air.
            var typhoonCast = Stretch(Rect("Typhoon Easy 2 Cast", group));
            var typhoonEffect = typhoonCast.gameObject.AddComponent<TyphoonEffect>();
            typhoonEffect.layers = BuildYardTyphoonLayers(typhoonCast);
            var rope = BuildProp(typhoonCast, "typhoon_yard_rope", "Level/v2/yard_rope", 406, 158, Vector2.zero);
            var ball = BuildProp(typhoonCast, "typhoon_yard_ball", "Level/v2/yard_ball", 274, 221, Vector2.zero);
            var chair = BuildProp(typhoonCast, "typhoon_yard_chair", "Level/v2/yard_chair", 347, 205, Vector2.zero);
            // The pail's top-left sits at (17, 19) in the Student's carry frame, so its bottom-left is 19 rows up.
            var pail = BuildProp(typhoonCast, "typhoon_yard_pail", "Level/v2/yard_pail", 197, 216, new Vector2(17f, 19f) * Px);
            // Dad kneels facing the drum with his feet on row 213, 17 rows behind the Student's line.
            var dad = BuildDad(typhoonCast, 403f, 230f - 213f, Frames("GrownUp/dad_idle", 2));
            dad.frames.carry = Frames("GrownUp/dad_carry", 4);
            dad.startPose = GrownUpPose.Kneel;
            dad.PlaceAtStart();
            typhoonCast.gameObject.SetActive(false);

            // Typhoon Hard 7 ("after", design H7): the broken shed. The Batch 10 sheet shows the yard's plain sky, so the
            // Typhoon effect shows no layer: no Dark Sky, no Rain, no Wind and no leaves, and StartStill plays no loop.
            // The broken shed stands at (321,125), the roof sheet lies at (281,213) and the glass at (303,231) on the
            // grass, and the broom leans at the house edge at (0,170), away from the glass. Mom stands by the house at
            // (94,225). Dad starts at (191,208); in the Safe Act-out he walks through (249,208) to (309,208), above the
            // sheet and the glass, and kneels to check the shed. Placements are in Batch 10's placements.md (Hard 7),
            // which is later than Batch 2's placement-hard-7.png.
            var shedCast = Stretch(Rect("Typhoon Hard 7 Cast", group));
            var stillYard = shedCast.gameObject.AddComponent<TyphoonEffect>();
            var shed = BuildProp(shedCast, "typhoon_yard_shed", "Level/v2/yard_shed_broken", 321, 125, Vector2.zero);
            var broom = BuildProp(shedCast, "typhoon_yard_broom", "Level/v2/yard_broom", 0, 170, Vector2.zero);
            var roofSheet = BuildProp(shedCast, "typhoon_yard_roof_sheet", "Level/v2/yard_roof_sheet", 281, 213, Vector2.zero);
            var glass = BuildProp(shedCast, "typhoon_yard_glass", "Level/v2/yard_glass", 303, 231, Vector2.zero);
            var shedMom = BuildStandingMom(shedCast, 94f, 225f);
            var shedDad = BuildDad(shedCast, 191f, 230f - 208f, Frames("GrownUp/dad_idle", 2));
            shedDad.PlaceAtStart();
            shedCast.gameObject.SetActive(false);

            // Flood Normal 1 ("during", design N1): heavy Rain, the yard's Dark Sky and the still Floodwater over the low
            // part of the yard fade in, with the ball floating on the water. Nothing shakes and nobody speaks before the
            // Choices. Flood's own Mom waits off-screen left, her 36-pixel frame wholly past the edge, and walks in only in
            // the Safe Act-out. Placements are in ArtSource/README-rollout.md (Flood Batch 3, normal-1); every stop is on the
            // grass, at least 24 art pixels from the water and the ball.
            var ballCast = Stretch(Rect("Flood Normal 1 Cast", group));
            var ballFlood = ballCast.gameObject.AddComponent<FloodEffect>();
            ballFlood.water = BuildStillFloodwater(ballCast, "Level/v2/flood_yard");
            // The ball floats in the Flood layers, so it fades in with the water and stops on Pause with the Level clock.
            BuildLevelAnimation((RectTransform)ballFlood.water.transform, "Ball", Frames("Level/v2/flood_ball", 2), 309, 208,
                1f / FloodLayers.StillFrameSeconds, onlyWhileShaking: false);
            ballFlood.sky = BuildSchoolyardTyphoonLayers(ballCast, "Level/v2/typhoon_dark_sky_yard");
            var ballMom = BuildMom(ballCast, -18f);
            ballMom.startY = 230f - 226f;
            ballMom.PlaceAtStart();
            ballCast.gameObject.SetActive(false);

            // Flood Easy 3 ("after", design E3, FL-19, TY-60): the rain stopped, and a can and an old tire hold ordinary
            // rainwater (not Floodwater). Daylight, with no Rain, no Dark Sky, no Floodwater and no Flood effect, so the
            // Level starts still. Flood's own Dad stands at (291,232) facing right and kneels in place to tip the tire. The
            // can and the tire are in their own front layer (below). Placements are in ArtSource/README-rollout.md (Flood
            // Batch 5, easy-3).
            var rainwaterCast = Stretch(Rect("Flood Easy 3 Cast", group));
            var rainwaterDad = BuildDad(rainwaterCast, 291f, 230f - 232f, Frames("GrownUp/dad_idle", 2));
            rainwaterDad.PlaceAtStart();
            rainwaterCast.gameObject.SetActive(false);

            var student = setting.student = BuildStudent(group, withBubble: true);
            student.boy.stopDropRoll = Frames("Student/boy_stop_drop_roll", 6);
            student.girl.stopDropRoll = Frames("Student/girl_stop_drop_roll", 6);

            // Flood Easy 3's can (193,220; tipped at 193,222) and tire (302,217; on its edge at 302,203), each with its
            // tipped state hidden. The can's base is one row nearer than the Student's feet (row 232), so the layer is
            // drawn in front of the Student and the Student passes behind the can, never over its water (user,
            // 2026-12-11). It is drawn in front of Dad too. It shows only in Easy 3.
            var rainwaterFront = Stretch(Rect("Flood Easy 3 Front", group));
            var canFull = BuildProp(rainwaterFront, "yard_can_water", "Level/v2/yard_can_water", 193, 220, Vector2.zero);
            var canTipped = BuildProp(rainwaterFront, "yard_can_tipped", "Level/v2/yard_can_tipped", 193, 222, Vector2.zero, visible: false);
            var tireFull = BuildProp(rainwaterFront, "yard_tire_water", "Level/v2/yard_tire_water", 302, 217, Vector2.zero);
            var tireTipped = BuildProp(rainwaterFront, "yard_tire_tipped", "Level/v2/yard_tire_tipped", 302, 203, Vector2.zero, visible: false);
            rainwaterFront.gameObject.SetActive(false);

            // The sleeve flame sits on the shared Student's arm, so it is built hidden and shows only in Fire Hard 4.
            var sleeve = student.sleeveFlame = BuildSleeveFlame(student);
            sleeve.gameObject.SetActive(false);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Hard/4", cast = cast.gameObject, x = 181f, pose = StudentPose.Surprised,
                    props = new[] { siga, sleeve }, fire = fire, shownOnlyHere = new[] { sleeve.gameObject },
                },
                new LevelStart
                {
                    // Right of the Student's head, so "All ready!" stays on screen by the house and clear of Dad's face.
                    level = "Typhoon/Easy/2", cast = typhoonCast.gameObject, x = 180f, reactionPosition = new Vector2(48f, 8f),
                    typhoon = typhoonEffect, rain = TyphoonRain.None, wind = true, darkSky = true,
                    props = new[] { rope, ball, chair, pail }, grownUps = new[] { dad },
                },
                new LevelStart
                {
                    // The 67 x 26 Reaction centred at (Student x,147): Batch 10 gives row 152, but by Mom (x 123) and at
                    // the broom stop (x 62) that would cover the top of Mom's head (row 163). Row 147 keeps it clear.
                    level = "Typhoon/Hard/7", cast = shedCast.gameObject, x = 154f,
                    reactionPosition = new Vector2(0f, 80f), reactionSize = new Vector2(67f, 26f) * Px,
                    typhoon = stillYard, rain = TyphoonRain.None, wind = false, darkSky = false,
                    props = new[] { shed, broom, roofSheet, glass }, grownUps = new[] { shedMom, shedDad },
                },
                new LevelStart
                {
                    // Batch 3's 67 x 26 Reaction at (84,150) covered Mom's head at the ending, so every Normal 1 bubble sits
                    // right of her head: top left (104,150) at x 117 (user, 2026-12-10).
                    level = "Flood/Normal/1", cast = ballCast.gameObject, x = 135f, y = 230f - 231f,
                    reactionPosition = new Vector2(20.5f, 5f) * Px, reactionSize = new Vector2(67f, 26f) * Px,
                    flood = ballFlood, rain = TyphoonRain.Heavy, darkSky = true, floodwater = Floodwater.Still,
                    grownUps = new[] { ballMom },
                },
                new LevelStart
                {
                    // Batch 5's 67 x 26 Reaction, centred 5 rows above the Student: at the ending (228,232) and the Leave it
                    // stop (235,232) it stays left of Dad's head and below the Hint.
                    level = "Flood/Easy/3", cast = rainwaterCast.gameObject, x = 142f, y = 230f - 233f,
                    reactionPosition = new Vector2(0.5f, 5f) * Px, reactionSize = new Vector2(67f, 26f) * Px,
                    props = new[] { canFull, canTipped, tireFull, tireTipped }, grownUps = new[] { rainwaterDad },
                    shownOnlyHere = new[] { rainwaterFront.gameObject },
                },
            };
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "run_help", stopPose = StudentPose.Surprised,
                    steps = new[] { ActOutStep.Run(211f) },
                },
                new ActOut
                {
                    key = "stop_drop_roll",
                    steps = new[] { ActOutStep.StopDropRoll(226f), ActOutStep.Pose(StudentPose.Happy) },
                },
                new ActOut
                {
                    key = "beat_hands", stopPose = StudentPose.Pack,
                    steps = new[] { ActOutStep.Pose(StudentPose.Pack, 0.25f) },
                },
                new ActOut
                {
                    key = "wave_arms", stopPose = StudentPose.Surprised,
                    steps = new[] { ActOutStep.Pose(StudentPose.ReachUp, 0.2f) },
                },

                // Typhoon Easy 2's Safe Choice (design E2): pick up the pail, carry it to the house beyond the left
                // edge and set it down at the edge, left of the Student, where it stays in view. Then Dad stands,
                // lifts the chair and carries it in, well behind the Student. He stops at x 112, not Batch 5's 92,
                // so "All ready!" fits between the left edge and his face, and sets the chair down by the house.
                new ActOut
                {
                    key = "bring_inside",
                    steps = new[]
                    {
                        ActOutStep.Walk(191f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPickUp(pail.gameObject),
                        ActOutStep.Carry(42f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.22f),
                        ActOutStep.PropPlace(pail.gameObject, PropPlace(14, 216, 12)),
                        ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.GrownUpPoseStep(dad, GrownUpPose.Idle, 0.3f),
                        ActOutStep.GrownUpWalk(dad, 358f, 230f - 213f),
                        // The carry frames draw the chair in Dad's arms, so the chair on the grass hides.
                        ActOutStep.PropHide(chair.gameObject),
                        ActOutStep.GrownUpCarry(dad, 112f, 230f - 213f),
                        ActOutStep.PropPlace(chair.gameObject, PropPlace(78, 191, 22)),
                        ActOutStep.GrownUpPoseStep(dad, GrownUpPose.Idle, 0.3f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Keep playing stops beside the ball on clear grass, far from the drum and the house.
                new ActOut
                {
                    key = "play_ball", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(260f) },
                },

                // Typhoon Hard 7's Safe Choice (design H7, TY-57, TY-59): walk to Mom by the house at x 123 and stand
                // with her, watching. Only then does Dad walk through (249,208) to (309,208) and kneel to check the shed.
                new ActOut
                {
                    key = "stay_mom",
                    steps = new[]
                    {
                        ActOutStep.Walk(123f),
                        ActOutStep.Face(left: false),
                        ActOutStep.GrownUpWalk(shedDad, 249f, 230f - 208f),
                        ActOutStep.GrownUpWalk(shedDad, 309f, 230f - 208f),
                        ActOutStep.GrownUpPoseStep(shedDad, GrownUpPose.Kneel, 1.2f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Hard 7's Unsafe Choices (ADR 0005) stop on row 230 and touch nothing: the shed, the roof sheet, the
                // glass and the broom stay where they lie, and nobody goes into the shed. Batch 10 measures the least
                // clearance over the swept frame: the shed 87.0, the roof sheet 42.0 and the glass 64.2 art pixels.
                // Pick up the roof sheet stops at x 222, right of Dad and clear of him; its Reaction sits right of Dad at (245,156),
                // below the Hint (rows 119 to 139 at 2400 x 1080), so it covers neither his head nor the Student's.
                new ActOut
                {
                    key = "roof_sheet", stopAfter = 0,
                    placeReaction = true, reactionPosition = new Vector2(23f * Px, 44f),
                    steps = new[] { ActOutStep.Walk(222f) },
                },
                // Go into the broken shed stops at x 225, short of the shed door; the Reaction sits at (245,156) too.
                new ActOut
                {
                    key = "enter_shed", stopAfter = 0,
                    placeReaction = true, reactionPosition = new Vector2(20f * Px, 44f),
                    steps = new[] { ActOutStep.Walk(225f) },
                },
                // Sweep up the broken glass walks toward the broom, away from the glass, and stops at x 62.
                new ActOut
                {
                    key = "sweep_glass", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(62f) },
                },

                // Flood Normal 1's Safe Choice (design N1, FL-10): the Student turns away from the water and calls Mom, who
                // walks in from off-screen left through (20,226) to (89,226). The Student then turns to the front beside her.
                new ActOut
                {
                    key = "leave_ball",
                    steps = new[]
                    {
                        ActOutStep.Walk(117f, 230f - 231f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Call), ActOutStep.Say(UIStrings.ActOutMomMyBall, 1.4f),
                        ActOutStep.Pose(StudentPose.Idle),
                        ActOutStep.GrownUpWalk(ballMom, 20f, 230f - 226f),
                        ActOutStep.GrownUpWalk(ballMom, 89f, 230f - 226f),
                        ActOutStep.Wait(0.4f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Flood Normal 1's Unsafe Choices stop on the grass, at least 24 art pixels from the water, and no hand
                // reaches the water or the ball. Wade walks and reaches toward the ball. Splash starts to run (a fast walk,
                // as there is no Run pose) and stops still, waiting, not walking on the spot (user, 2026-12-10).
                new ActOut
                {
                    key = "wade_ball", stopAfter = 2, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(186f, 230f - 231f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Reach, 0.4f),
                    },
                },
                new ActOut
                {
                    key = "splash_water", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[]
                    {
                        ActOutStep.FastWalk(163f, 230f - 231f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Wait, 0.4f),
                    },
                },

                // Flood Easy 3's Unsafe Choice: walk past the full can (behind it) and wait at (235,232), facing right.
                // Nothing is touched, and the can and the tire stay full.
                new ActOut
                {
                    key = "leave_water", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[] { ActOutStep.Walk(235f, 230f - 232f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Wait, 0.4f) },
                },
                // Flood Easy 3's Safe Choice (design E3, TY-60, FL-19): walk to (174,232), then beside the can (187,232),
                // face right and crouch; the crouch palm meets the can's left side and the can tips away. Walk to
                // (228,232), not Batch 5's (208,232), where the feet covered the tipped can's spill (user, 2026-12-11), and
                // stand while Dad kneels in place before the tire turns on its edge. Then the Student is happy. No line.
                new ActOut
                {
                    key = "tip_water",
                    steps = new[]
                    {
                        ActOutStep.Walk(174f, 230f - 232f), ActOutStep.Walk(187f, 230f - 232f), ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                        ActOutStep.PropHide(canFull.gameObject), ActOutStep.PropShow(canTipped.gameObject), ActOutStep.Wait(0.4f),
                        ActOutStep.Walk(228f, 230f - 232f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Idle, 0.2f),
                        ActOutStep.GrownUpPoseStep(rainwaterDad, GrownUpPose.Kneel, 0.4f),
                        ActOutStep.PropHide(tireFull.gameObject), ActOutStep.PropShow(tireTipped.gameObject), ActOutStep.Wait(0.5f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            cast.gameObject.SetActive(false);
            return setting;
        }

        // The Typhoon layers of the yard: the Dark Sky tint, then the swaying tree and clothes drawn over it, and
        // the small leaves in the open sky right of the Caption, above the clothesline (x 368 to 440, y 66 to 78).
        // Batch 2's band (x 180 to 300, y 63 to 75) lay under the Caption at 2400 x 1080 and under the Hint at
        // 1920 x 1080, and a band over the fence (x 170 to 270, y 98 to 110) still lay under the Caption at
        // 2400 x 1080, so the user moved it here on 2026-12-05. It is clear of the Caption and the Pause button at
        // both sizes. Its bottom row 78 is 73 rows above Dad's frame (row 151) and further above the Student's.
        // The yard has no window view, so the window stays empty.
        static TyphoonLayers BuildYardTyphoonLayers(RectTransform cast)
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.lightRainFrames = Frames("Level/v2/typhoon_rain_light", 3);
            layers.heavyRainFrames = Frames("Level/v2/typhoon_rain_heavy", 3);
            layers.darkSky = ArtImage(root, "Dark Sky", S("Level/v2/typhoon_dark_sky_yard"), 0, 0).GetComponent<Image>();
            TyphoonSway Sway(string name, string frames, int x, int y)
            {
                var sway = new TyphoonSway { frames = Frames(frames, 4) };
                sway.image = ArtImage(root, name, sway.frames[0], x, y).GetComponent<Image>();
                return sway;
            }
            layers.sway = new[]
            {
                Sway("Tree Sway", "Level/v2/yard_tree_sway", 8, 18),
                Sway("Clothes Sway", "Level/v2/yard_clothes", 252, 86),
            };
            layers.leafFrames = Frames("Level/v2/typhoon_leaf", 4);
            layers.leafBand = new Rect(368f, 66f, 72f, 12f);
            layers.leaves = new Image[3];
            for (var i = 0; i < layers.leaves.Length; i++)
                layers.leaves[i] = ArtImage(root, "Leaf " + i, layers.leafFrames[0], 368, 66).GetComponent<Image>();
            return layers;
        }

        // Fire Hard 6 (design H6): the neighbor's house across the road shows Flames at its window and a roof
        // plume. Dad stands by his gate. Placements are in ArtSource/README-rollout.md (Fire Batch 10).
        // Flood Hard 7 shares the street with its own cast: the leftover still Floodwater and the mud on the road, and
        // Mom at the front door. Placements are in ArtSource/README-rollout.md (Flood Batch 6). Flood Easy 2 has its own
        // cast too: the dry canal grate and the covered bin, with the wrapper in the Student's hand (Flood Batch 5).
        static LevelSetting BuildStreetV2(RectTransform world)
        {
            var group = Stretch(Rect("Street V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Street);
            // On a wide screen, crop more from the sky than from the pavement, so the plume and the feet both read.
            setting.artAnchorY = 0.6f;

            // The street and the Student are shared by every street Level, so they sit outside the casts: the street behind
            // them and the Student in front, as when both were in Fire Hard 6's cast, so its drawing order is unchanged.
            ArtImage(group, "Street", S("Level/v2/bg_street"), 0, 0);
            var cast = Stretch(Rect("Fire Hard 6 Cast", group));
            var fire = cast.gameObject.AddComponent<FireEffect>();
            fire.start = FireStart.SeenFlames;
            fire.alarmSeconds = 1.2f;
            fire.layers = BuildFireLayers(cast, "Level/v2/flames_pan", 3);
            // The 16x10 window Flames start at (291,110), so their base is at (299,120).
            var flamesAt = Rect("Window Flames Base", cast);
            flamesAt.anchorMin = flamesAt.anchorMax = flamesAt.pivot = Vector2.zero;
            flamesAt.anchoredPosition = new Vector2(299f * Px, 1080f - 120f * Px);
            // The plume loops in place at its roof anchor, inside the Fire layers so it fades in with the Flames.
            var plume = BuildAnimatedProp((RectTransform)fire.layers.transform, "street_roof_smoke", 279, 17, 24, 0.08f);

            // Dad faces his gate and has not seen the fire. Row 234 is 4 art pixels below the floor line.
            var dad = BuildDad(cast, 126f, -4f, Frames("GrownUp/dad_idle", 2));
            dad.frames.phone = Frames("GrownUp/dad_phone", 2);
            dad.startFacingLeft = true;
            dad.PlaceAtStart();
            // Wide enough for the call line on two lines.
            dad.bubble = BuildGrownUpBubble(dad, 640f);

            // Flood Hard 7 ("after", design H7, FL-17, FL-10): the water went down. The mud (279,177) and the leftover still
            // Floodwater (281,149), with one small slipper floating in it, are on the road from the first frame. There is no
            // Rain and no Dark Sky: the Flood effect holds only the water, shown still at full (FloodEffect.StartStill), so
            // the Level starts still. Flood's own Mom stands at the front door (201,183) facing right and never moves. The
            // friends in the Caption are not drawn. Placements are in ArtSource/README-rollout.md (Flood Batch 6, hard-7).
            var afterCast = Stretch(Rect("Flood Hard 7 Cast", group));
            var streetMud = BuildProp(afterCast, "street_mud", "Level/v2/street_mud", 279, 177, Vector2.zero);
            var afterFlood = afterCast.gameObject.AddComponent<FloodEffect>();
            afterFlood.water = BuildStillFloodwater(afterCast, "Level/v2/flood_street_leftover", 281, 149);
            var afterMom = BuildMom(afterCast, 201f);
            afterMom.startY = 230f - 183f;
            afterMom.PlaceAtStart();
            afterCast.gameObject.SetActive(false);

            // Flood Easy 2 ("before", design E2, FL-05): the Student has finished a snack beside the canal and holds the
            // wrapper. Daylight, with no Rain, no Dark Sky, no Floodwater and no Flood effect, so the Level starts still. The
            // dry canal grate lies at (92,188) and the covered bin at (304,199). The wrapper drops into the bin slot: there
            // only its top two rows show, at (312,204), as a Filled image of the same picture (user, 2026-12-11), drawn over
            // the bin. Its cast is drawn after the other two casts, so their drawing order is unchanged. Placements are in
            // ArtSource/README-rollout.md (Flood Batch 5, easy-2).
            var canalCast = Stretch(Rect("Flood Easy 2 Cast", group));
            var grate = BuildProp(canalCast, "street_canal_grate", "Level/v2/street_canal_grate", 92, 188, Vector2.zero);
            var bin = BuildProp(canalCast, "street_trash_bin", "Level/v2/street_trash_bin", 304, 199, Vector2.zero);
            var wrapperInSlot = BuildProp(canalCast, "street_wrapper_slot", "Level/v2/street_wrapper", 312, 204, Vector2.zero,
                visible: false);
            wrapperInSlot.image.type = Image.Type.Filled;
            wrapperInSlot.image.fillMethod = Image.FillMethod.Vertical;
            wrapperInSlot.image.fillOrigin = (int)Image.OriginVertical.Top;
            wrapperInSlot.image.fillAmount = 2f / 6f;
            canalCast.gameObject.SetActive(false);

            setting.student = BuildStudent(group, withBubble: true);
            var wrapper = BuildHeldWrapper(setting.student);
            // Right of the Student's head, so the Reaction never covers Dad's face.
            var reaction = new Vector2(88f, 8f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Hard/6", cast = cast.gameObject, x = 168f, y = StreetY,
                    props = new[] { plume }, grownUps = new[] { dad },
                    fire = fire, smoke = false, flamesAt = flamesAt, reactionPosition = reaction,
                },
                new LevelStart
                {
                    // Batch 6's 67 x 26 Reaction, centred on the Student 5 rows above the frame: the See stop's place. The
                    // Safe ending and the mud and water stops have their own places (below).
                    level = "Flood/Hard/7", cast = afterCast.gameObject, x = 212f, y = 230f - 233f,
                    reactionPosition = new Vector2(0.5f, 5f) * Px, reactionSize = new Vector2(67f, 26f) * Px,
                    flood = afterFlood, rain = TyphoonRain.None, darkSky = false, floodwater = Floodwater.Still,
                    props = new[] { streetMud }, grownUps = new[] { afterMom },
                },
                new LevelStart
                {
                    // Batch 5's table starts in walk, which would walk on the spot, so the Student starts idle at (203,233)
                    // with the wrapper in hand (user, 2026-12-11). Batch 5's 67 x 26 Reaction, centred 5 rows above the
                    // Student: the canal stop's place. The Safe ending has its own place (below).
                    level = "Flood/Easy/2", cast = canalCast.gameObject, x = 203f, y = 230f - 233f,
                    reactionPosition = new Vector2(0.5f, 5f) * Px, reactionSize = new Vector2(67f, 26f) * Px,
                    props = new[] { grate, bin, wrapper, wrapperInSlot }, shownOnlyHere = new[] { wrapper.gameObject },
                },
            };
            // Every Fire Hard 6 Unsafe stop stays on the near pavement (row 233), left of the burning house and its
            // plume (x 279), well short of the road and the doorway across it. The Flood Hard 7 stops follow them.
            setting.actOuts = new[]
            {
                // The vendor's head is at about art x 265 to 285, so these two Reactions sit left of it.
                new ActOut
                {
                    key = "go_watch", stopAfter = 0, placeReaction = true, reactionPosition = new Vector2(-48f, 8f),
                    steps = new[] { ActOutStep.Walk(236f, StreetY) },
                },
                new ActOut
                {
                    key = "film_it", stopAfter = 1, stopPose = StudentPose.Phone,
                    steps = new[] { ActOutStep.Walk(204f, StreetY), ActOutStep.Pose(StudentPose.Phone, 0.4f) },
                },
                new ActOut
                {
                    key = "run_inside", stopAfter = 0, placeReaction = true, reactionPosition = new Vector2(-120f, 8f),
                    steps = new[] { ActOutStep.Run(258f, StreetY) },
                },
                // Fire Hard 6's Safe Choice (FI-11, FI-77, FI-78): step back from the fire, ask Dad to call 911,
                // and Dad calls, saying what is burning and where, then keeps the Student with him.
                new ActOut
                {
                    key = "call_911", placeReaction = true, reactionPosition = new Vector2(100f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(150f, StreetY), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutCall911, 1.4f),
                        ActOutStep.GrownUpTurn(dad, left: false),
                        ActOutStep.GrownUpPoseStep(dad, GrownUpPose.Phone),
                        ActOutStep.GrownUpSay(dad, UIStrings.ActOutDadCallsFire, 1.8f),
                        ActOutStep.Calm(),
                        ActOutStep.GrownUpSay(dad, UIStrings.ActOutDadStayHere, 1.2f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },

                // Flood Hard 7's Safe Choice (design H7, FL-17): walk toward home (183,213), pass the cart on its left
                // (181,190) and join Mom at the front door (177,188). Each walk faces the way it goes; at the door the
                // Student turns right, stands with Mom, then is happy. Batch 6's Reaction (144,107) covered Mom's head and the
                // 2400 x 1080 Caption and Hint, so it sits left of the Student's head, top left (93,117) (user, 2026-12-11).
                new ActOut
                {
                    key = "stay_home_mom", placeReaction = true, reactionPosition = new Vector2(-50.5f, -5f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(183f, 230f - 213f), ActOutStep.Walk(181f, 230f - 190f), ActOutStep.Walk(177f, 230f - 188f),
                        ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Idle, 0.4f), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Flood Hard 7's Unsafe Choices stop on the near pavement, at least 24 art pixels from the leftover water
                // (and its slipper) and clear of the mud, facing right; no hand touches either. See waits at (244,233). The
                // mud crouch and the water reach stop at row 240, not Batch 6's (300,224) and (313,216): there the reach hand
                // was drawn over the mud, and the upright walk into the mud stop came 10.8 pixels from the water (user,
                // 2026-12-11). Their Reactions sit right of the Student, below the water and the mud.
                new ActOut
                {
                    key = "see_flooded", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[] { ActOutStep.Walk(244f, 230f - 233f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Wait, 0.4f) },
                },
                new ActOut
                {
                    key = "play_mud", stopAfter = 2, stopPose = StudentPose.Crouch,
                    placeReaction = true, reactionPosition = new Vector2(52.5f, -42f) * Px,
                    steps = new[] { ActOutStep.Walk(300f, 230f - 240f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Crouch, 0.4f) },
                },
                new ActOut
                {
                    key = "pick_things", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(52.5f, -26f) * Px,
                    steps = new[] { ActOutStep.Walk(313f, 230f - 240f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Reach, 0.4f) },
                },

                // Flood Easy 2's Safe Choice (design E2, FL-05): carry the wrapper to (260,234), then to the bin slot
                // (299,232), face right and reach over it. The wrapper leaves the hand, its top two rows show in the slot,
                // and it is gone into the bin; then the Student is happy. Batch 5's Happy Reaction (266,151) covered the
                // vendor's head, so it sits right of the head, top left (291,151) (user, 2026-12-11).
                new ActOut
                {
                    key = "trash_bin", placeReaction = true, reactionPosition = new Vector2(25.5f, 5f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(260f, 230f - 234f), ActOutStep.Walk(299f, 230f - 232f), ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Reach, 0.4f),
                        ActOutStep.PropHide(wrapper.gameObject), ActOutStep.PropShow(wrapperInSlot.gameObject),
                        ActOutStep.Wait(0.25f), ActOutStep.PropHide(wrapperInSlot.gameObject),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Flood Easy 2's Unsafe Choice: walk toward the canal and crouch on the near pavement at (151,216), facing
                // left, with the wrapper still in hand. The wrapper never touches the grate, and nothing goes into the canal.
                new ActOut
                {
                    key = "throw_canal", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[] { ActOutStep.Walk(151f, 230f - 216f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Crouch, 0.4f) },
                },
            };
            cast.gameObject.SetActive(false);
            return setting;
        }

        // Typhoon Hard 1 (design H1): the Fire barangay street redrawn for the storm, with the shutters closed, no food
        // vendor, the evacuation route sign (379,93) pointing right. A
        // "before" Level: light Rain and Dark Sky show from the first frame and nothing shakes. The Barangay Tanod stands
        // in his megaphone pose with no bubble (the Caption tells what he says), and Mom holds the Go Bag. Placements
        // are in ArtSource/README-rollout.md (Typhoon Batch 7, Hard 1; Batch 3, the Tanod and mom_walk_gobag).
        // Typhoon Hard 6 (design H6) plays on the same street after the typhoon, with a cast of its own.
        static LevelSetting BuildStreetStormV2(RectTransform world)
        {
            var group = Stretch(Rect("Street Storm V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.StreetStorm);
            // Bottom-anchored: a wide screen keeps rows 54 to 269 and crops only sky.
            setting.artAnchorY = 0f;

            ArtImage(group, "Street Storm", S("Level/v2/bg_street_storm"), 0, 0);
            var cast = Stretch(Rect("Typhoon Hard 1 Cast", group));
            var typhoon = cast.gameObject.AddComponent<TyphoonEffect>();
            typhoon.layers = BuildStreetStormTyphoonLayers(cast);

            // Mom faces the Student with the Go Bag on her back; her still frame is the second frame of her walk, with her feet together.
            var mom = BuildMom(cast, 246f);
            mom.frames.walk = Frames("GrownUp/mom_walk_gobag", 4);
            mom.frames.idle = new[] { mom.frames.walk[1] };
            mom.startY = 230f - 226f;
            mom.startFacingLeft = true;
            mom.PlaceAtStart();
            var tanod = BuildTanod(cast, 407f, 230f - 218f);
            tanod.startPose = GrownUpPose.Megaphone;
            tanod.PlaceAtStart();
            cast.gameObject.SetActive(false);

            // Typhoon Hard 6 ("after", design H6): the fallen wire. Batch 7 says Hard 6 uses the still background after
            // the Rain, and its sheet shows the plain sky with the tree on its painted frame, so the Typhoon effect shows
            // no layer: no Dark Sky, no Rain, no Wind and no leaves, and StartStill plays no loop. The wire hangs from the
            // right-hand pole at (369,63) and lies across the road, with the branch over its grounded end. The puddle
            // ripples in place (two frames, 400 ms), 46 art pixels from the wire, and the stick lies on the Student's
            // side, clear of the Student's start at x 128. Dad stands at (72,224) with his phone pose for the 911 call, and the Tanod stands still at
            // (435,219), clear of the Caption, the Hint and Pause at both sizes. Placements are in
            // ArtSource/README-rollout.md (Typhoon Batch 7, Hard 6).
            var wireCast = Stretch(Rect("Typhoon Hard 6 Cast", group));
            var stillStreet = wireCast.gameObject.AddComponent<TyphoonEffect>();
            var wire = BuildProp(wireCast, "typhoon_street_wire", "Level/v2/street_storm_wire", 289, 63, Vector2.zero);
            var branch = BuildProp(wireCast, "typhoon_street_branch", "Level/v2/street_storm_branch", 300, 202, Vector2.zero);
            var puddle = BuildAnimatedProp(wireCast, "street_storm_puddle", 214, 222, 2, 0.4f);
            puddle.key = "typhoon_street_puddle";
            var stick = BuildProp(wireCast, "typhoon_street_stick", "Level/v2/street_storm_stick", 142, 225, Vector2.zero);
            var wireDad = BuildDad(wireCast, 72f, 230f - 224f, Frames("GrownUp/dad_idle", 2));
            wireDad.frames.phone = Frames("GrownUp/dad_phone", 2);
            wireDad.PlaceAtStart();
            var wireTanod = BuildTanod(wireCast, 435f, 230f - 219f);
            wireCast.gameObject.SetActive(false);

            // Flood Hard 2 ("during", design H2, heavy Rain, the Dark Sky and the moving Floodwater on the low road): the
            // Student and Dad are on the evacuation route, on the near pavement. The flooded bridge stands over the water
            // and comes in with it, so no bridge stands on a dry road before the fade. No one says a warning: the Caption
            // tells the situation. Placements are in ArtSource/README-rollout.md (Flood Batch 3, hard-2); every stop is on
            // the near pavement, at least 24 art pixels from the water, and off the bridge.
            var floodCast = Stretch(Rect("Flood Hard 2 Cast", group));
            var streetFlood = floodCast.gameObject.AddComponent<FloodEffect>();
            streetFlood.water = BuildMovingFloodwater(floodCast, "Level/v2/flood_street_storm");
            ArtImage((RectTransform)streetFlood.water.transform, "Flooded Bridge", S("Level/v2/street_storm_bridge"), 96, 158);
            streetFlood.sky = BuildStreetStormTyphoonLayers(floodCast);
            var floodDad = BuildDad(floodCast, 237f, FloodStreetDadY, Frames("GrownUp/dad_idle", 2));
            floodCast.gameObject.SetActive(false);

            // The Student is shared by both Levels and drawn over either cast.
            setting.student = BuildStudent(group, withBubble: true);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Typhoon/Hard/1", cast = cast.gameObject, x = 210f, y = StreetStormY,
                    typhoon = typhoon, rain = TyphoonRain.Light, wind = false, darkSky = true,
                    grownUps = new[] { mom, tanod },
                },
                new LevelStart
                {
                    // The 67 x 26 Reaction, and the Student's bubble, centred at (Student x,147): Batch 7 gives row 151,
                    // but there the bubble would cover the top of Dad's head (row 162) when the Student stands by him at
                    // x 99. Row 147 keeps it 2 rows above him, below the Caption and left of the Hint at 2400 x 1080.
                    level = "Typhoon/Hard/6", cast = wireCast.gameObject, x = 128f, y = StreetStormY,
                    reactionPosition = new Vector2(0f, 88f), reactionSize = new Vector2(67f, 26f) * Px,
                    typhoon = stillStreet, rain = TyphoonRain.None, wind = false, darkSky = false,
                    props = new[] { wire, branch, puddle, stick }, grownUps = new[] { wireDad, wireTanod },
                },
                new LevelStart
                {
                    // The 67 x 26 Reaction sits 19.5 art pixels left of the Student, with its bottom 5 rows above the
                    // Student's head. Batch 3's place, top left (344,153), would cover Dad's head (columns 395 to 418,
                    // from row 163) at the ending, so its top left is (324,153) there, 4 columns clear of Dad.
                    level = "Flood/Hard/2", cast = floodCast.gameObject, x = 209f, y = FloodStreetY,
                    reactionPosition = new Vector2(-19.5f * Px, 5f * Px), reactionSize = new Vector2(67f, 26f) * Px,
                    flood = streetFlood, rain = TyphoonRain.Heavy, darkSky = true, floodwater = Floodwater.Moving,
                    grownUps = new[] { floodDad },
                },
            };
            setting.actOuts = new[]
            {
                // Hard 1's Safe Choice (design H1, TY-51, TY-52): the Tanod leads on toward the route sign, and the
                // Student walks with Mom behind him. They finish at x 380, 404 and 442 on their own rows (Batch 7).
                new ActOut
                {
                    key = "evac_route",
                    steps = new[]
                    {
                        ActOutStep.GrownUpWalk(tanod, 442f, 230f - 218f),
                        ActOutStep.WalkWith(mom, 380f, StreetStormY, new Vector2(404f, 230f - 226f)),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // The Unsafe Choices stop on clear pavement on the Student's row:
                // the toy stop at x 87 and the stay-home stop at x 57, short of the house door. Run ahead leaves
                // Mom behind and stops at x 320, before the Tanod (TY-51).
                new ActOut
                {
                    key = "back_for_toy", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(87f, StreetStormY) },
                },
                new ActOut
                {
                    key = "run_ahead", stopAfter = 0,
                    steps = new[] { ActOutStep.Run(320f, StreetStormY) },
                },
                new ActOut
                {
                    key = "stay_home", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(57f, StreetStormY) },
                },

                // Typhoon Hard 6's Unsafe Choices (ADR 0005) stop on the Student's row and touch nothing: the wire, the
                // branch, the puddle and the stick stay where they lie. Every frame keeps at least 42 art pixels from the
                // wire, the branch and the puddle (Batch 7). Poke it with a stick walks toward the stick and crouches at
                // x 139, facing it, and never picks it up.
                new ActOut
                {
                    key = "poke_stick", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(139f, StreetStormY), ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Crouch, 0.3f),
                    },
                },
                // Move the branch off the wire stops at x 158, far from the branch.
                new ActOut
                {
                    key = "move_branch", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(158f, StreetStormY) },
                },
                // Walk through the puddle by it stops at x 154, before the puddle's edge (x 214).
                new ActOut
                {
                    key = "puddle", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(154f, StreetStormY) },
                },
                // Hard 6's Safe Choice (design H6, TY-44, TY-65): step back from the wire to x 123, walk to Dad at x 99
                // and call "Dad, a wire!". Then Dad holds his phone pose for the 911 call, long enough to read as a call
                // for help. He says nothing new.
                new ActOut
                {
                    key = "tell_dad_wire",
                    steps = new[]
                    {
                        ActOutStep.Walk(123f, StreetStormY),
                        ActOutStep.Walk(99f, StreetStormY),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutDadWire, 1.4f),
                        ActOutStep.GrownUpPoseStep(wireDad, GrownUpPose.Phone, 1.8f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },

                // Flood Hard 2's Safe Choice (design H2, FL-11, TY-52): the Student walks east with Dad along the near
                // pavement, away from the water, to the evacuation route sign. Dad walks beside the Student to x 323, then
                // x 407 on his own row, and stands in dad_idle facing right at the ending.
                new ActOut
                {
                    key = "high_road",
                    steps = new[]
                    {
                        ActOutStep.WalkWith(floodDad, 291f, FloodStreetY, new Vector2(323f, FloodStreetDadY)),
                        ActOutStep.WalkWith(floodDad, 377f, FloodStreetY, new Vector2(407f, FloodStreetDadY)),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Flood Hard 2's Unsafe Choices stop on the near pavement, at least 24 art pixels from the water, and Dad
                // waits at his start. Cross stops before the water's edge; Bridge stops on dry ground before the bridge,
                // never on its deck, with the reach toward it; Barefoot shows only the crouch to reach for the shoes.
                new ActOut
                {
                    key = "cross_water", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[]
                    {
                        ActOutStep.Walk(175f, 230f - 229f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Wait),
                    },
                },
                new ActOut
                {
                    // The Reaction rises 16 rows, to rows 131 to 156, so the bridge (rows 158 to 181) stays in view.
                    key = "flooded_bridge", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(-19.5f * Px, 21f * Px),
                    steps = new[]
                    {
                        ActOutStep.Walk(123f, 230f - 228f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach),
                    },
                },
                new ActOut
                {
                    key = "wade_barefoot", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(152f, 230f - 231f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                    },
                },
            };
            return setting;
        }

        // The Student's row on the storm street is 232, 2 art pixels below the floor line at row 230.
        const float StreetStormY = -2f;
        // In Flood Hard 2 the Student walks on row 234 and Dad on row 225 (Flood Batch 3), on the near pavement.
        const float FloodStreetY = 230f - 234f;
        const float FloodStreetDadY = 230f - 225f;

        // The Typhoon layers of the storm street: the Dark Sky tint, the swaying tree drawn over it, and the Rain over
        // the whole street, all behind the cast so the Rain never hides a person. The tree sways and the leaves blow
        // only in Wind, which Hard 1 does not have. Leaves stay in the band Batch 7 allows (x 12 to 115, y 57 to 66).
        static TyphoonLayers BuildStreetStormTyphoonLayers(RectTransform cast)
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.lightRainFrames = Frames("Level/v2/typhoon_rain_light", 3);
            layers.heavyRainFrames = Frames("Level/v2/typhoon_rain_heavy", 3);
            layers.darkSky = ArtImage(root, "Dark Sky", S("Level/v2/typhoon_dark_sky_street_storm"), 0, 0).GetComponent<Image>();
            var tree = new TyphoonSway { frames = Frames("Level/v2/street_storm_tree_sway", 4) };
            tree.image = ArtImage(root, "Tree Sway", tree.frames[0], 234, 106).GetComponent<Image>();
            layers.sway = new[] { tree };
            layers.leafFrames = Frames("Level/v2/typhoon_leaf", 4);
            layers.leafBand = new Rect(12f, 57f, 103f, 9f);
            layers.leaves = new Image[3];
            for (var i = 0; i < layers.leaves.Length; i++)
                layers.leaves[i] = ArtImage(root, "Leaf " + i, layers.leafFrames[0], 12, 57).GetComponent<Image>();
            layers.rain = ArtImage(root, "Rain", layers.lightRainFrames[0], 0, 0).GetComponent<Image>();
            return layers;
        }

        // Typhoon Hard 2 (design H2): a seaside road in a Storm Surge, with high, rough waves behind the sea wall,
        // steps down to the sand, Lola's house with the radio on its doorstep and a path up to the Evacuation Center
        // sign. It is a Setting of its own beside the Earthquake beach, and nothing shakes. A "before" Level: light
        // Rain, Wind and Dark Sky from the first frame. The light Rain and the overcast sky are painted into bg_coast,
        // so the coast draws no Rain or Dark Sky layer over them; the Wind moves the waves, the palm and the leaves.
        // The radio plays, and the Caption tells what it says, with no bubble. Lola is named only, and Dad is drawn.
        // Placements are in ArtSource/README-rollout.md (Typhoon Batch 8, Coast).
        static LevelSetting BuildCoastV2(RectTransform world)
        {
            var group = Stretch(Rect("Coast V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Coast);
            // Bottom-anchored: a wide screen keeps rows 54 to 269 and crops only sky.
            setting.artAnchorY = 0f;

            ArtImage(group, "Coast", S("Level/v2/bg_coast"), 0, 0);
            var cast = Stretch(Rect("Typhoon Hard 2 Cast", group));
            var typhoon = cast.gameObject.AddComponent<TyphoonEffect>();
            typhoon.layers = BuildCoastTyphoonLayers(cast);

            // The shells lie on the sand at the foot of the steps; nobody reaches them.
            var shells = BuildProp(cast, "coast_shells", "Level/v2/coast_shells", 125, 137, Vector2.zero);
            // The radio plays on Lola's doorstep, with its two-frame sound waves, as at the Evacuation Area.
            var radio = BuildProp(cast, "coast_radio_on", "Level/v2/evacuation_area_radio_on_0", 209, 150, Vector2.zero);
            var radioWaves = radio.gameObject.AddComponent<SpriteAnimator>();
            radioWaves.frames = Frames("Level/v2/evacuation_area_radio_on", 2);
            radioWaves.framesPerSecond = 1000f / 260f;
            radioWaves.randomStart = false;

            // Dad stands by the radio, right of the Student, on row 236.
            var dad = BuildDad(cast, 252f, 230f - 236f, Frames("GrownUp/dad_idle", 2));

            setting.student = BuildStudent(cast, withBubble: true);
            // The 67 x 26 Reaction of Batch 8.
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(268f, 104f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Typhoon/Hard/2", cast = cast.gameObject, x = 216f, y = 230f - 238f,
                    typhoon = typhoon, rain = TyphoonRain.Light, wind = true, darkSky = true,
                    props = new[] { shells, radio }, grownUps = new[] { dad },
                },
            };
            setting.actOuts = new[]
            {
                // Hard 2's Safe Choice (design H2, TY-50, TY-51): the Student turns onto the uphill path and climbs
                // with Dad, away from the sea, to the Evacuation Center sign (Batch 8). The Reaction is centred at
                // (320,124), clear of the sign at (365,68) to (442,92) and of the controls.
                new ActOut
                {
                    key = "evac_center", placeReaction = true, reactionPosition = new Vector2(-176f, -48f),
                    steps = new[]
                    {
                        ActOutStep.WalkWith(dad, 262f, 230f - 236f, new Vector2(281f, 230f - 222f)),
                        ActOutStep.WalkWith(dad, 320f, 230f - 203f, new Vector2(342f, 230f - 190f)),
                        ActOutStep.WalkWith(dad, 364f, 230f - 175f, new Vector2(390f, 230f - 159f)),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // The Unsafe Choices walk toward the sea and stop on the road, well back from the sea wall and above
                // the steps, while Dad stays by the radio: the watch stop at (91,235), the swim stop at the top of the
                // steps (157,222) and the shells stop at (123,222), crouched, 34 px apart from it. Nobody goes down
                // the steps, and every stop keeps the waves at least 50 px from the Student (Batch 8).
                new ActOut
                {
                    key = "watch_waves", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(91f, 230f - 235f) },
                },
                new ActOut
                {
                    key = "swim", stopAfter = 0,
                    steps = new[] { ActOutStep.Walk(157f, 230f - 222f) },
                },
                new ActOut
                {
                    key = "shells", stopAfter = 1, stopPose = StudentPose.Crouch,
                    steps = new[] { ActOutStep.Walk(123f, 230f - 222f), ActOutStep.Pose(StudentPose.Crouch, 0.6f) },
                },
            };
            cast.gameObject.SetActive(false);
            return setting;
        }

        // Flood Hard 3 (design H3, GAP): a high, fast creek in a provincial neighbourhood after the rain, with a grassy
        // bank, stones and a dry dirt path that slopes up to the houses. The bridge is painted into bg_creek, and the
        // water mask leaves it clear. It is a Setting of its own (design F6), and nothing shakes. A "during" Level, but the
        // rain has stopped: no Rain, no Dark Sky and no rain loop. The creek has run high all along, so its moving water
        // shows at its full extent from the first frame (FloodLayers.fullFromStart); a fade-in would show the channel
        // filling, as if the creek were rising, which no line may say. No one says a warning: the Caption tells the
        // situation. Placements are in ArtSource/README-rollout.md (Flood Batch 4); the path slopes, so every step has
        // its own foot row, and every stop is on dry ground at least 24 art pixels from the water.
        static LevelSetting BuildCreekV2(RectTransform world)
        {
            var group = Stretch(Rect("Creek V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Creek);
            // Bottom-anchored: a wide screen keeps rows 54 to 269 and crops only sky.
            setting.artAnchorY = 0f;

            ArtImage(group, "Creek", S("Level/v2/bg_creek"), 0, 0);
            var cast = Stretch(Rect("Flood Hard 3 Cast", group));
            var flood = cast.gameObject.AddComponent<FloodEffect>();
            flood.water = BuildMovingFloodwater(cast, "Level/v2/creek_water", 0, 99);
            flood.water.fullFromStart = true;

            // The stones lie on the bank below the Student's start; the reach stops before picking one up.
            var stones = BuildProp(cast, "creek_stones", "Level/v2/creek_stones", 56, 223, Vector2.zero);

            // Mom waits on the upper path, away from the creek, in mom_idle facing left. She never moves.
            var mom = BuildMom(cast, CreekMomX);
            mom.startY = 230f - 180f;
            mom.startFacingLeft = true;
            mom.PlaceAtStart();

            setting.student = BuildStudent(cast, withBubble: true);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    // The Unsafe Reactions sit centred over the Student, their bottom 5 rows above the Student's head.
                    level = "Flood/Hard/3", cast = cast.gameObject, x = 177f, y = 230f - 227f,
                    reactionPosition = new Vector2(0f, 5f * Px), reactionSize = new Vector2(67f, 26f) * Px,
                    flood = flood, rain = TyphoonRain.None, darkSky = false, floodwater = Floodwater.Moving,
                    props = new[] { stones }, grownUps = new[] { mom },
                },
            };
            setting.actOuts = new[]
            {
                // The Unsafe Choices walk toward the creek and stop on dry ground, well back from the bank, facing it,
                // while Mom waits on the path: Swim stops in wait at (109,222), Fish crouches at (144,217) and Stones
                // reaches at (84,232), before picking a stone up. Nobody reaches the bank or the water's edge. Batch 4
                // places the Stones stop at x 82, where the boy's left shoe touches the small stone at (76,229); at x 84
                // both Students stand 1 column clear of the stones (approved by the user on 2026-12-10).
                new ActOut
                {
                    key = "swim_creek", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[]
                    {
                        ActOutStep.Walk(109f, 230f - 222f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Wait),
                    },
                },
                new ActOut
                {
                    key = "fish_edge", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(144f, 230f - 217f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                    },
                },
                new ActOut
                {
                    key = "throw_stones", stopAfter = 2, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(84f, 230f - 232f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach),
                    },
                },
                // Flood Hard 3's Safe Choice (design H3, FL-12): the Student turns toward home, follows the upper path
                // away from the creek and joins Mom. The Reaction's Batch 4 place, top left (299,107), would cover Mom's
                // head (columns 337 to 366, from row 119) at the ending. Above the Student there is no room either: on a
                // 2400 x 1080 screen the Caption reaches row 114 and the Hint button rows 118 to 137 (columns 211 to 269).
                // So the Reaction sits left of the Student, top left (246,140): rows 140 to 165, columns 246 to 312,
                // clear of the Caption, the Hint, Mom and the Student's 32-column frame (from column 316).
                new ActOut
                {
                    key = "walk_home", placeReaction = true, reactionPosition = new Vector2(-52.5f * Px, -28f * Px),
                    steps = new[]
                    {
                        ActOutStep.Walk(212f, 230f - 218f),
                        ActOutStep.Walk(279f, 230f - 204f),
                        ActOutStep.Walk(332f, 230f - 188f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            cast.gameObject.SetActive(false);
            return setting;
        }

        // Mom's place on the creek's upper path (Flood Batch 4): the centre x of her feet.
        const float CreekMomX = 352f;

        // The Typhoon layers of the coast, all behind the cast: the waves loop behind the sea wall (180 ms), the palm
        // sways (200 ms) and the leaves blow in their band (x 12 to 115, y 55 to 57), only in Wind. Waves and palm are
        // opaque replacement frames over bg_coast. The light Rain and the overcast sky are painted into bg_coast.
        static TyphoonLayers BuildCoastTyphoonLayers(RectTransform cast)
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            var waves = new TyphoonSway { frames = Frames("Level/v2/coast_waves", 4), frameSeconds = 0.18f };
            waves.image = ArtImage(root, "Waves", waves.frames[0], 0, 85).GetComponent<Image>();
            var palm = new TyphoonSway { frames = Frames("Level/v2/coast_palm_sway", 4), frameSeconds = 0.2f };
            palm.image = ArtImage(root, "Palm Sway", palm.frames[0], 119, 36).GetComponent<Image>();
            layers.sway = new[] { waves, palm };
            layers.leafFrames = Frames("Level/v2/typhoon_leaf", 4);
            layers.leafBand = new Rect(12f, 55f, 103f, 3f);
            layers.leaves = new Image[3];
            for (var i = 0; i < layers.leaves.Length; i++)
                layers.leaves[i] = ArtImage(root, "Leaf " + i, layers.leafFrames[0], 12, 55).GetComponent<Image>();
            return layers;
        }

        // Rows on the street: the Student starts on row 233, 3 art pixels below the floor line at row 230.
        const float StreetY = -3f;

        // Fire Hard 7 (design H7): the Student's own street after the fire, which is out. The Firefighter walks
        // over from the front of the parked fire truck toward the family and waves. Mom stands on the Student's left.
        static LevelSetting BuildStreetAfterV2(RectTransform world)
        {
            var group = Stretch(Rect("Street After V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.StreetAfter);
            // Keep the pavement's front row (the run stop at row 250) on a wide screen; only sky is cropped.
            setting.artAnchorY = 0f;

            var cast = Stretch(Rect("Fire Hard 7 Cast", group));
            ArtImage(cast, "Street After", S("Level/v2/bg_street_after"), 0, 0);
            var cat = BuildProp(cast, "street_cat", "Level/v2/street_cat", 71, 183, Vector2.zero);
            // By the home's wall, away from the Firefighter, so hiding means walking away from him.
            var box = BuildProp(cast, "street_hiding_box", "Level/v2/street_hiding_box", 14, 196, Vector2.zero);
            var mom = BuildMom(cast, 166f);
            // Row 229 is one art pixel above the floor line.
            var firefighter = BuildFirefighter(cast, 265f, 1f);
            firefighter.startFacingLeft = true;
            firefighter.PlaceAtStart();
            firefighter.bubble = BuildGrownUpBubble(firefighter, 300f);

            setting.student = BuildStudent(cast, withBubble: true);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Hard/7", cast = cast.gameObject, x = 191f,
                    props = new[] { cat, box }, grownUps = new[] { mom, firefighter },
                    // Right of the Student's head, clear of Mom's face and the Firefighter's.
                    reactionPosition = new Vector2(96f, 8f),
                    arrival = firefighter, arrivalFromX = 305f,
                },
            };
            // The Unsafe stops go left, away from the Firefighter. The Reaction sits left of the Student there,
            // so it never covers Mom's face.
            var leftReaction = new Vector2(-80f, 8f);
            setting.actOuts = new[]
            {
                // Hide: stop on the pavement right of the box (x 14 to 57), before getting behind it.
                new ActOut
                {
                    key = "hide_firefighter", stopAfter = 0, placeReaction = true, reactionPosition = leftReaction,
                    steps = new[] { ActOutStep.Walk(78f) },
                },
                // Back for the cat: stop before the fence and the home (its wall ends at about x 105).
                new ActOut
                {
                    key = "back_cat", stopAfter = 0, placeReaction = true, reactionPosition = leftReaction,
                    steps = new[] { ActOutStep.Walk(132f) },
                },
                // Run back home: the front row (row 250), well clear of the home's wall.
                new ActOut
                {
                    key = "run_home", stopAfter = 0, placeReaction = true, reactionPosition = leftReaction,
                    steps = new[] { ActOutStep.Run(140f, -20f) },
                },
                // Fire Hard 7's Safe Choice (FI-71, FI-72, FI-73): the Student greets the Firefighter, who waves
                // and leads the family to the Meeting Place sign, then kneels to the Student's height. The
                // Reaction sits above the sign and Mom's head.
                new ActOut
                {
                    key = "go_firefighter", placeReaction = true, reactionPosition = new Vector2(0f, 56f),
                    steps = new[]
                    {
                        ActOutStep.Say(UIStrings.ActOutWeAreHere, 1.2f),
                        ActOutStep.GrownUpPoseStep(firefighter, GrownUpPose.Wave),
                        ActOutStep.GrownUpSay(firefighter, UIStrings.ActOutFirefighterComeWithMe, 1.4f),
                        ActOutStep.GrownUpWalk(firefighter, 320f, 1f),
                        ActOutStep.WalkWith(mom, 347f, 0f, new Vector2(372f, 0f)),
                        ActOutStep.GrownUpTurn(firefighter, left: false),
                        ActOutStep.GrownUpPoseStep(firefighter, GrownUpPose.Kneel, 0.4f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Calm(),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            cast.gameObject.SetActive(false);
            return setting;
        }

        static LevelProp BuildSleeveFlame(StudentActor student)
        {
            const string key = "sleeve_flame";
            var frames = Frames("Student/" + key, 3);
            var loop = BuildLevelAnimation(student.body.rectTransform, key, frames, 0, 0,
                1f / 0.15f, onlyWhileShaking: false);
            var rect = (RectTransform)loop.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            var prop = loop.gameObject.AddComponent<LevelProp>();
            prop.key = key;
            prop.image = loop.GetComponent<Image>();
            return prop;
        }

        // Flood Easy 2's wrapper (8 x 6), held in the shared Student's hand from the start, so it is built hidden and shows
        // only in Easy 2 (LevelStart.shownOnlyHere). Its grip is its top left, so each hand point is the wrapper's top left
        // in the 32 x 50 frame facing right; the body mirrors the whole composite when the Student faces left. Batch 5 gives
        // the walk, reach and crouch offsets; the idle offset (23,31) is the user's (2026-12-11). The girl's hand is 3 rows
        // lower in the idle, walk and reach frames, so those are the boy's plus 3 on y; her crouch hand is on the boy's row,
        // so the crouch offsets are the boy's (user, 2026-12-11).
        static LevelProp BuildHeldWrapper(StudentActor student)
        {
            var wrapper = BuildProp(student.body.rectTransform, "street_wrapper", "Level/v2/street_wrapper", 0, 0, Vector2.zero,
                visible: false);
            var rect = (RectTransform)wrapper.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(23f, 50f - 31f - 6f) * Px;
            wrapper.grip = Vector2.zero;
            PoseHands Hands(StudentPose pose, params Vector2[] boy) => new PoseHands
            {
                pose = pose, boy = boy,
                girl = boy.Select(hand => hand + new Vector2(0f, pose == StudentPose.Crouch ? 0f : 3f)).ToArray(),
            };
            wrapper.poseHands = new[]
            {
                Hands(StudentPose.Idle, new Vector2(23f, 31f), new Vector2(23f, 31f)),
                Hands(StudentPose.Walk, new Vector2(8f, 32f), new Vector2(13f, 31f), new Vector2(18f, 32f), new Vector2(13f, 31f)),
                Hands(StudentPose.Reach, new Vector2(25f, 22f), new Vector2(26f, 21f)),
                Hands(StudentPose.Crouch, new Vector2(23f, 42f), new Vector2(23f, 43f)),
            };
            return wrapper;
        }

        // A prop that loops its frames, such as the lit burner or the outlet sparks.
        static LevelProp BuildAnimatedProp(RectTransform parent, string key, int x, int y, int frames, float seconds)
        {
            var loop = BuildLevelAnimation(parent, key, Frames("Level/v2/" + key, frames), x, y, 1f / seconds,
                onlyWhileShaking: false);
            var prop = loop.gameObject.AddComponent<LevelProp>();
            prop.key = key;
            prop.image = loop.GetComponent<Image>();
            return prop;
        }

        // A Grown-up's speech bubble over the head, as the Student's, for a line such as the shout "Fire!".
        // No Level uses it since Normal 4's Mom left the stove; the home, yard and street Levels whose
        // FireStart is Shout will (spec, the Fire effect).
        static SpeechBubble BuildGrownUpBubble(GrownUpActor who, float width)
        {
            var bubble = BuildSpeechBubble((RectTransform)who.transform, width, 104f);
            var r = (RectTransform)bubble.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0f, 8f);
            bubble.Hide();
            return bubble;
        }

        static LevelSetting BuildSchoolyardV2(RectTransform world)
        {
            var group = Stretch(Rect("Schoolyard V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Schoolyard);
            setting.artAnchorY = 0f;
            setting.retraceActOutOnRetry = true;
            var background = S("Level/v2/bg_schoolyard");
            ArtImage(group, "Backing", background, 0, 0);
            var shaking = Stretch(Rect("Shaking", group));
            ArtImage(shaking, "Schoolyard", background, 0, 0);
            setting.shaker = shaking.gameObject.AddComponent<SceneShaker>();
            setting.shaker.target = shaking;
            setting.shaker.shakeSeconds = 2.5f;
            const float swayFramesPerSecond = 1000f / 160f;
            setting.shaker.wobblers = new[]
            {
                BuildLevelAnimation(shaking, "Tree Canopy", Frames("Level/v2/schoolyard_canopy", 2),
                    300, 83, swayFramesPerSecond, onlyWhileShaking: true),
                BuildLevelAnimation(shaking, "Electric Post", Frames("Level/v2/schoolyard_post", 2),
                    418, 95, swayFramesPerSecond, onlyWhileShaking: true),
            };

            const float floorY = 230f;
            var recess = Stretch(Rect("Normal 4 Cast", shaking));
            var drill = Stretch(Rect("Hard 2 Cast", shaking));
            var teacher = BuildTeacher(drill, 217f);
            var headcount = Stretch(Rect("Fire Normal 3 Cast", shaking));
            ArtImage(headcount, "School Gate", S("Background/gate_0"), 416, 176, 0.5f);
            // One classmate between the Teacher and the line spot, of the other kind than the Student.
            var classmateBoy = ArtImage(headcount, "Classmate Boy", S("Student/boy_idle_0"), 102, 180);
            var classmateGirl = ArtImage(headcount, "Classmate Girl", S("Student/girl_idle_0"), 102, 180);
            var countingTeacher = BuildTeacher(headcount, 50f);
            countingTeacher.startPose = GrownUpPose.Idle;
            countingTeacher.frames.count = Frames("GrownUp/teacher_count", 2);
            headcount.gameObject.SetActive(false);

            // Flood Normal 4 ("during", heavy Rain, Dark Sky and the moving Floodwater on the road past the gate): the
            // Teacher stands at the doorway under the roof and says the Orange warning once the layers are in (design N4,
            // F4). Nothing shakes. Placements are in ArtSource/README-rollout.md (Flood Batch 3, normal-4); every stop is
            // on the dry forecourt, at least 24 art pixels from the water.
            var gateCast = Stretch(Rect("Flood Normal 4 Cast", shaking));
            var gateFlood = gateCast.gameObject.AddComponent<FloodEffect>();
            gateFlood.water = BuildMovingFloodwater(gateCast, "Level/v2/flood_schoolyard");
            gateFlood.sky = BuildSchoolyardTyphoonLayers(gateCast);
            var gateTeacher = BuildTeacher(gateCast, 211f);
            gateTeacher.startY = floorY - 220f;
            gateTeacher.startPose = GrownUpPose.Idle;
            gateTeacher.PlaceAtStart();
            // Above the Teacher, the bubble would sit under the Hint at 2400 x 1080 (Hint rows to 138). It sits left of her
            // head instead, at art x 76 to 196 and rows 140 to 166: clear of the Caption, the Hint, the sign and the water.
            gateTeacher.bubble = BuildGrownUpBubble(gateTeacher, 480f);
            ((RectTransform)gateTeacher.bubble.transform).anchoredPosition = new Vector2((136f - gateTeacher.startX) * Px, -8f * Px);
            gateFlood.warner = gateTeacher;
            gateFlood.warning = UIStrings.WarningTeacherOrange;
            gateCast.gameObject.SetActive(false);

            setting.student = BuildStudent(shaking, withBubble: true);
            // Keep Reactions clear of the sign and Teacher, including at the post end of the yard.
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(268f, 104f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Normal/3", x = 270f, cast = headcount.gameObject,
                    grownUps = new[] { countingTeacher }, reactionPosition = new Vector2(96f, 8f),
                    classmateBoy = classmateBoy.gameObject, classmateGirl = classmateGirl.gameObject,
                },
                new LevelStart
                {
                    level = "Earthquake/Normal/4", x = 190f, cast = recess.gameObject,
                    reactionPosition = new Vector2(124f, 8f),
                },
                new LevelStart
                {
                    level = "Earthquake/Hard/2", x = 306f, cast = drill.gameObject,
                    reactionPosition = new Vector2(96f, 8f),
                    grownUps = new[] { teacher },
                },
                new LevelStart
                {
                    // The Student faces the gate. The 67 x 26 Reaction's top left is at (198,140) at the doorway ending.
                    level = "Flood/Normal/4", x = 273f, y = floorY - 238f, facingLeft = true, cast = gateCast.gameObject,
                    reactionPosition = new Vector2(0.5f * Px, 5f * Px), reactionSize = new Vector2(67f, 26f) * Px,
                    flood = gateFlood, rain = TyphoonRain.Heavy, darkSky = true, floodwater = Floodwater.Moving,
                    grownUps = new[] { gateTeacher },
                },
            };

            // A walk's y is art pixels above the floor line, so floorY - row puts the feet on art row `row`.
            // The bend follows the foreground in front of the tree's shade and stops short of the pole and its lines.
            var postPath = new[]
            {
                ActOutStep.Walk(336f, floorY - 244f),
                ActOutStep.Walk(393f, floorY - 244f),
            };
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "stay_class",
                    steps = new[]
                    {
                        ActOutStep.Walk(152f),
                        ActOutStep.GrownUpPoseStep(countingTeacher, GrownUpPose.Count, 1.4f),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                new ActOut
                {
                    key = "go_home", stopAfter = 1, placeReaction = true,
                    reactionPosition = new Vector2(-80f, 8f),
                    steps = new[] { ActOutStep.Walk(305f, -12f), ActOutStep.Walk(396f, -12f) },
                },
                new ActOut
                {
                    // Stop on the path in front of the steps, before the building door.
                    key = "back_bag", stopAfter = 0, steps = new[] { ActOutStep.Walk(217f, -18f) },
                },
                new ActOut
                {
                    key = "tree", stopAfter = 1,
                    steps = new[] { ActOutStep.Walk(287f), ActOutStep.Walk(320f, floorY - 199f) },
                },
                new ActOut
                {
                    key = "field", placeReaction = true, reactionPosition = new Vector2(124f, -76f),
                    steps = new[]
                    {
                        ActOutStep.Walk(30f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Crouch, 0.28f),
                        ActOutStep.Pose(StudentPose.Cover, 1f),
                        ActOutStep.Calm(),
                    },
                },
                new ActOut
                {
                    key = "building", stopAfter = 0, steps = new[] { ActOutStep.Run(207f, floorY - 236f) },
                },
                new ActOut
                {
                    key = "route_post", stopAfter = postPath.Length - 1, steps = postPath,
                },
                new ActOut
                {
                    key = "route_tree", stopAfter = 0, steps = new[] { ActOutStep.Walk(323f, floorY - 215f) },
                },
                new ActOut
                {
                    key = "route_field", placeReaction = true, reactionPosition = new Vector2(192f, 8f),
                    steps = new[]
                    {
                        ActOutStep.GrownUpWalk(teacher, 217f, floorY - 243f),
                        ActOutStep.Walk(251f, floorY - 243f),
                        ActOutStep.WalkWith(teacher, 94f, floorY - 243f, new Vector2(60f, floorY - 243f)),
                        ActOutStep.WalkWith(teacher, 84f, floorY - 210f, new Vector2(52f, floorY - 206f)),
                        ActOutStep.GrownUpPoseStep(teacher, GrownUpPose.Wave),
                    },
                },
                new ActOut
                {
                    key = "route_later", stopAfter = 0, steps = new[] { ActOutStep.Walk(260f) },
                },
                // Flood Normal 4's Safe Choice (design N4, TY-14): the Student walks to the Teacher at the doorway, waits
                // under the roof beside her, then turns to the front. The Teacher stays where she is.
                new ActOut
                {
                    key = "wait_teacher",
                    steps = new[]
                    {
                        ActOutStep.Walk(246f, floorY - 232f), ActOutStep.Walk(231f, floorY - 221f),
                        ActOutStep.Pose(StudentPose.Wait, 0.8f), ActOutStep.Face(left: false), ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Flood Normal 4's Unsafe Choices stop on the dry forecourt before the flooded exit, at least 24 art pixels
                // from the water. Nobody reaches the water's edge, and the Wade stop shows only the reach for the shoes.
                new ActOut
                {
                    key = "cross_water", stopAfter = 2, stopPose = StudentPose.Wait,
                    steps = new[]
                    {
                        ActOutStep.Walk(151f, floorY - 238f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Wait),
                    },
                },
                new ActOut
                {
                    // The Reaction sits 12 art pixels left of the Level's place, so it leaves the Teacher's head in view.
                    key = "shoes_off", stopAfter = 2, stopPose = StudentPose.Crouch,
                    placeReaction = true, reactionPosition = new Vector2(-12f * Px, 5f * Px),
                    steps = new[]
                    {
                        ActOutStep.Walk(173f, floorY - 236f), ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                    },
                },
            };
            return setting;
        }

        // The still Floodwater outdoors (design F3): two frames whose sheen shifts slowly, behind the cast, 400 ms each
        // (FloodLayers.StillFrameSeconds). The yard's (Flood Batch 3) are full-size at (0,0); the leftover water on the
        // street (Flood Batch 6, Hard 7) is 65 x 17 with its top left at (artX, artY).
        static FloodLayers BuildStillFloodwater(RectTransform cast, string frames, int artX = 0, int artY = 0)
        {
            var root = Stretch(Rect("Flood Layers", cast));
            var layers = root.gameObject.AddComponent<FloodLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.stillFrames = Frames(frames, 2);
            layers.still = ArtImage(root, "Still Water", layers.stillFrames[0], artX, artY).GetComponent<Image>();
            return layers;
        }

        // The moving Floodwater outdoors (design F3): frames whose ripple lines run with the current, behind the cast.
        // Flood Batch 3 draws full-size frames at (0,0); the creek's (Flood Batch 4) are 386 x 83 with their top left at
        // (artX, artY). Both draw four frames at 180 ms (FloodLayers.MovingFrameSeconds).
        static FloodLayers BuildMovingFloodwater(RectTransform cast, string frames, int artX = 0, int artY = 0)
        {
            var root = Stretch(Rect("Flood Layers", cast));
            var layers = root.gameObject.AddComponent<FloodLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.movingFrames = Frames(frames, 4);
            layers.moving = ArtImage(root, "Moving Water", layers.movingFrames[0], artX, artY).GetComponent<Image>();
            return layers;
        }

        // The Rain and Dark Sky of the schoolyard (Flood Normal 4): the Dark Sky tints only the open sky and its clouds
        // (typhoon_dark_sky_schoolyard, drawn for ticket 07), and the Rain covers the view behind the cast, so it never
        // hides a person. The schoolyard has no window view and no Wind. The yard in Flood Normal 1 uses the same layers
        // with its own Dark Sky (typhoon_dark_sky_yard), without the swaying tree, the clothes or the leaves of its Wind.
        static TyphoonLayers BuildSchoolyardTyphoonLayers(RectTransform cast, string darkSky = "Level/v2/typhoon_dark_sky_schoolyard")
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.lightRainFrames = Frames("Level/v2/typhoon_rain_light", 3);
            layers.heavyRainFrames = Frames("Level/v2/typhoon_rain_heavy", 3);
            layers.darkSky = ArtImage(root, "Dark Sky", S(darkSky), 0, 0).GetComponent<Image>();
            layers.rain = ArtImage(root, "Rain", layers.heavyRainFrames[0], 0, 0).GetComponent<Image>();
            return layers;
        }

        static LevelSetting BuildBeachV2(RectTransform world)
        {
            var group = Stretch(Rect("Beach V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.Beach);
            setting.captionGoalFont = f3;
            setting.artAnchorY = 0f;
            ArtImage(group, "Beach", S("Level/v2/bg_beach"), 0, 0);
            BuildLevelAnimation(group, "Water Line", Frames("Level/v2/beach_water", 2),
                0, 136, 1000f / 420f, onlyWhileShaking: false);

            setting.startX = 260f;
            setting.student = BuildStudent(group, withBubble: true);
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(268f, 104f);
            // The Act-out height is measured above the floor at art row 230.
            const float floorY = 230f;
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "watch", stopAfter = 5, stopPose = StudentPose.Wait,
                    steps = new[]
                    {
                        ActOutStep.Walk(201f, floorY - 247f),
                        ActOutStep.Walk(113f, floorY - 241f),
                        ActOutStep.Walk(72f, floorY - 216f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Wait),
                        ActOutStep.Wait(0.2f),
                    },
                },
                new ActOut
                {
                    key = "high_ground",
                    steps = new[]
                    {
                        ActOutStep.Face(left: false),
                        ActOutStep.FastWalk(295f),
                        ActOutStep.FastWalk(330f, floorY - 209f),
                        ActOutStep.FastWalk(342f, floorY - 178f),
                        ActOutStep.FastWalk(367f, floorY - 158f),
                        ActOutStep.FastWalk(386f, floorY - 151f),
                        ActOutStep.Pose(StudentPose.Idle),
                    },
                },
                new ActOut
                {
                    key = "wait", stopAfter = 2, stopPose = StudentPose.Sit,
                    steps = new[]
                    {
                        ActOutStep.Walk(200f, floorY - 219f),
                        ActOutStep.Pose(StudentPose.Sit),
                        ActOutStep.Wait(0.2f),
                    },
                },
            };
            return setting;
        }

        static LevelSetting BuildMallAV2(RectTransform world)
        {
            var group = Stretch(Rect("Mall Food Court V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.MallA);
            setting.captionGoalFont = f3;
            setting.artAnchorY = 0f;

            var background = S("Level/v2/bg_mall_a");
            ArtImage(group, "Backing", background, 0, 0);
            var shaking = Stretch(Rect("Shaking", group));
            ArtImage(shaking, "Food Court", background, 0, 0);
            setting.shaker = shaking.gameObject.AddComponent<SceneShaker>();
            setting.shaker.target = shaking;
            setting.shaker.shakeSeconds = 2.5f;
            setting.shaker.wobblers = new[]
            {
                BuildLevelAnimation(shaking, "Food Court Sign", Frames("Level/v2/mall_foodcourt_sign", 4),
                    118, 119, 1000f / 160f, onlyWhileShaking: true),
            };

            // Fire Hard 5's cast: the EXIT sign above the food-court doorway, the toy on the toy-shop shelf, the
            // Fire Bell, light Smoke at half the band opacity and Mom. The stairs view (bg_mall_b) covers the room
            // and the Smoke for the Safe walk out, as on the approved sheet, and Mom is drawn over it.
            // Placements are in ArtSource/README-rollout.md (Fire Batches 9 and 10). Earthquake Hard 3 hides it.
            var fireMall = Stretch(Rect("Fire Hard 5 Cast", shaking));
            // As on the approved sheet, the wall shows no hanging food-court sign (55x29 at (118,119)), so the
            // Fire Bell box reads on its own: the same wall from bg_mall_a covers the sign.
            var plainWall = Stretch(Rect("Wall Without Food Court Sign", fireMall));
            plainWall.gameObject.AddComponent<RectMask2D>().padding =
                new Vector4(118f * Px, (270f - 148f) * Px, (480f - 173f) * Px, 119f * Px);
            ArtImage(plainWall, "Food Court Wall", background, 0, 0);
            var exitSign = BuildProp(fireMall, "mall_exit_sign", "Level/v2/mall_exit_sign", 30, 110, Vector2.zero);
            var shopToy = BuildProp(fireMall, "mall_toy_shop_toy", "Level/v2/mall_toy_shop_toy", 317, 147, Vector2.zero);
            var mallBell = BuildLevelAnimation(fireMall, "Fire Bell", Frames("Level/v2/fire_bell", 2),
                158, 126, 1000f / 140f, onlyWhileShaking: true);
            mallBell.randomStart = false;
            var mallFire = fireMall.gameObject.AddComponent<FireEffect>();
            mallFire.bell = mallBell;
            mallFire.layers = BuildFireLayers(fireMall);
            mallFire.layers.band.color = mallFire.layers.bandRepeat.color = new Color(1f, 1f, 1f, 0.175f);
            mallFire.layers.smoke.color = mallFire.layers.repeat.color = new Color(1f, 1f, 1f, 0.5f);
            var stairsView = BuildProp(fireMall, "mall_fire_stairs", "Level/v2/bg_mall_b", 0, 0, Vector2.zero, visible: false);
            const float fireStartX = 229f, momStartX = 253f;
            var mallMom = BuildMom(fireMall, momStartX);
            fireMall.gameObject.SetActive(false);

            setting.startX = 230f;
            setting.student = BuildStudent(shaking, withBubble: true);
            var reaction = (RectTransform)setting.student.bubble.transform;
            reaction.sizeDelta = new Vector2(268f, 104f);
            // 30 art pixels left of centre, so the shop window stop leaves the glass in view.
            reaction.anchoredPosition = new Vector2(-120f, 8f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Fire/Hard/5", x = fireStartX, cast = fireMall.gameObject, fire = mallFire, smoke = true,
                    props = new[] { exitSign, shopToy, stairsView }, grownUps = new[] { mallMom },
                    reactionPosition = reaction.anchoredPosition,
                },
            };
            var tableFront = ArtImage(shaking, "Food Court Table Front", S("Level/v2/foodtable_front"), 106, 192).gameObject;
            tableFront.SetActive(false);
            // Subtract the foot row from the floor row to get the Act-out height.
            const float floorY = 230f;
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "run_exit", stopAfter = 2,
                    steps = new[]
                    {
                        ActOutStep.Run(214f, floorY - 247f),
                        // Stop on open floor left of the stool, short of the door.
                        ActOutStep.Run(66f, floorY - 247f),
                        ActOutStep.Face(left: true),
                    },
                },
                new ActOut
                {
                    key = "elevator", stopAfter = 2, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(363f),
                        ActOutStep.Pose(StudentPose.Reach),
                        ActOutStep.Wait(0.2f),
                    },
                },
                new ActOut
                {
                    key = "shop_window", stopAfter = 0, steps = new[] { ActOutStep.Walk(307f) },
                },
                new ActOut
                {
                    key = "table",
                    steps = new[]
                    {
                        ActOutStep.Walk(204f),
                        ActOutStep.Overlay(tableFront),
                        ActOutStep.Crouch(168f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Hold, 0.65f),
                        ActOutStep.Calm(),
                    },
                },
                // Fire Hard 5's Unsafe stops stay on open floor, below the Smoke, with Mom at her start.
                // The elevator walk stops short of the call button (x 376) and the doors (x 390).
                new ActOut { key = "fire_elevator", stopAfter = 0, steps = new[] { ActOutStep.Walk(340f) } },
                // The run takes the front floor past the table, as in Earthquake Hard 3, and stops short of the door.
                new ActOut
                {
                    key = "fire_run_push", stopAfter = 1,
                    steps = new[] { ActOutStep.Run(214f, floorY - 247f), ActOutStep.Run(120f, floorY - 247f) },
                },
                // Back for the toy: stop on open floor before the toy-shop window (x 278) and its shelf.
                new ActOut { key = "back_toy", stopAfter = 0, steps = new[] { ActOutStep.Walk(272f) } },
                // Fire Hard 5's Safe Choice (FI-66, FI-67, FI-68, FI-69): point out the EXIT sign, walk with Mom
                // along the front floor to the marked doorway, then down the mall stairs and out to the Meeting
                // Place in the parking. Mom leads one stair point ahead. The Fire Bell stops once they are out.
                new ActOut
                {
                    // Above Mom's head at the Meeting Place, so the Safe Reaction never covers her face.
                    key = "exit_stairs", placeReaction = true, reactionPosition = new Vector2(-120f, 56f),
                    steps = MallFireExit(mallMom, stairsView.gameObject, floorY),
                },
            };
            return setting;
        }

        // The mall_b stairs from the upper landing (row 178) to the ground floor (row 230), in art pixels
        // (ArtSource/scripts/mall_v2.lua). The route follows the tread noses. A point is needed only where the
        // slope changes. Earthquake Hard 4 and Fire Hard 5 walk the same points.
        static readonly Vector2[] MallStairs =
        {
            new Vector2(155f, 178f),
            new Vector2(191f, 196f),
            new Vector2(239f, 224f),
            new Vector2(251f, 230f),
        };

        // The Fire Hard 5 route starts at the mall_b landing start (129,178), goes down MallStairs, through the
        // open threshold and onto the pavement, as in BuildMallBV2. The Meeting Place is (430,230).
        static ActOutStep[] MallFireExit(GrownUpActor mom, GameObject stairsView, float floorY)
        {
            var route = new List<Vector2> { new Vector2(129f, 178f) };
            route.AddRange(MallStairs);
            route.AddRange(new[]
            {
                new Vector2(305f, 221f), new Vector2(317f, 233f), new Vector2(352f, floorY), new Vector2(376f, floorY),
            });
            var steps = new List<ActOutStep>
            {
                ActOutStep.Face(left: true),
                ActOutStep.Say(UIStrings.ActOutExitSign, 1.2f),
                // In front of the table, then up to the doorway under the EXIT sign.
                ActOutStep.WalkWith(mom, 214f, floorY - 247f, new Vector2(238f, floorY - 247f)),
                ActOutStep.WalkWith(mom, 66f, floorY - 247f, new Vector2(90f, floorY - 247f)),
                ActOutStep.WalkWith(mom, 56f, 0f, new Vector2(80f, floorY - 242f)),
                ActOutStep.PropShow(stairsView),
                ActOutStep.StageStudent(route[0].x, floorY - route[0].y),
                ActOutStep.StageActor(mom, route[1].x, floorY - route[1].y),
            };
            for (var i = 1; i + 1 < route.Count; i++)
                steps.Add(ActOutStep.WalkWith(mom, route[i].x, floorY - route[i].y,
                    new Vector2(route[i + 1].x, floorY - route[i + 1].y)));
            // Mom stops on the Student's left, so the assembly sign at x 452 stays in view.
            steps.Add(ActOutStep.WalkWith(mom, 430f, 0f, new Vector2(404f, 0f)));
            steps.Add(ActOutStep.Calm());
            steps.Add(ActOutStep.Pose(StudentPose.Happy));
            return steps.ToArray();
        }

        static LevelSetting BuildMallBV2(RectTransform world)
        {
            var group = Stretch(Rect("Mall Way Out V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.MallB);
            setting.captionGoalFont = f3;
            setting.artAnchorY = 0f;
            ArtImage(group, "Mall Way Out", S("Level/v2/bg_mall_b"), 0, 0);

            // The upper landing's foot row is 52 art pixels above the ground-floor line.
            const float floorY = 230f;
            const float landingY = 178f;
            setting.startX = 129f;
            setting.startY = floorY - landingY;
            setting.retraceActOutOnRetry = true;
            setting.student = BuildStudent(group, withBubble: true);
            var reaction = (RectTransform)setting.student.bubble.transform;
            reaction.sizeDelta = new Vector2(268f, 104f);
            reaction.anchoredPosition = new Vector2(-80f, 8f);

            var stairs = MallStairs;
            ActOutStep[] DownStairs(System.Func<float, float, ActOutStep> move) =>
                System.Array.ConvertAll(stairs, point => move(point.x, floorY - point.y));
            var outside = DownStairs(ActOutStep.Walk).Concat(new[]
            {
                // Cross the open threshold, then turn onto the pavement.
                ActOutStep.Walk(305f, floorY - 221f),
                ActOutStep.Walk(317f, floorY - 233f),
                ActOutStep.Walk(352f),
            });
            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "stairs",
                    // Out in the open parking, well clear of the mall frontage that ends at x 373.
                    steps = outside.Append(ActOutStep.Walk(430f)).ToArray(),
                },
                new ActOut
                {
                    key = "elevator", stopAfter = 3, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(96f, setting.startY),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Reach),
                        ActOutStep.Wait(0.2f),
                    },
                },
                new ActOut
                {
                    key = "run_push",
                    steps = DownStairs(ActOutStep.Run).Append(ActOutStep.Run(270f, floorY - 221f)).ToArray(),
                },
                new ActOut
                {
                    key = "mall_wall",
                    steps = outside.Append(ActOutStep.Walk(357f)).ToArray(),
                },
            };
            return setting;
        }

        static LevelSetting BuildHomeAfterV2(RectTransform world)
        {
            var group = Stretch(Rect("Home After V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.HomeAfter);
            setting.captionGoalFont = f3;
            setting.artAnchorY = 0f;
            ArtImage(group, "Living Room After the Earthquake", S("Level/v2/bg_home_after"), 0, 0);
            const float floorY = 230f;
            var injuredCast = Stretch(Rect("Hard 5 Cast", group));
            var injuredMom = BuildMom(injuredCast, 322f);
            injuredMom.startY = floorY - 233f;
            injuredMom.startPose = GrownUpPose.HurtSit;
            injuredMom.startFacingLeft = true;
            injuredMom.PlaceAtStart();

            // At x -24, even the edge of Dad's 36-pixel body is outside the frame.
            var dad = BuildDad(injuredCast, -24f, floorY - 238f);

            var leavingCast = Stretch(Rect("Hard 6 Cast", group));
            var leavingMom = BuildMom(leavingCast, 38f);
            leavingMom.startY = floorY - 215f;
            leavingMom.PlaceAtStart();
            var bag = BuildHomeProp(leavingCast, "bag_closed", 73, 191, 20, 23);
            var pen = BuildProp(leavingCast, "pen", "Level/v2/home_after_pen", 245, 181, Vector2.zero);
            var note = BuildProp(leavingCast, "note", "Level/v2/home_after_note", 232, 180, Vector2.zero);

            // Flood Hard 5 ("after", design H5, FL-14): the water reached the low cupboard and the bread got wet. The flood
            // left mud by the door, shown from the first frame; there is no Rain, no Dark Sky, no Floodwater and no Flood
            // effect, so the Level starts still. The cat (street_cat) sits in the doorway at (34,190), and Mom stands at
            // (280,230) facing right and never moves. The bread is in its own front layer (below). Placements are in
            // ArtSource/README-rollout.md (Flood Batch 6, hard-5).
            var breadCast = Stretch(Rect("Flood Hard 5 Cast", group));
            var breadMud = BuildProp(breadCast, "home_after_mud", "Level/v2/home_after_mud", 0, 184, Vector2.zero);
            var cat = BuildProp(breadCast, "street_cat", "Level/v2/street_cat", 34, 190, Vector2.zero);
            var breadMom = BuildMom(breadCast, 280f);
            breadMom.startY = floorY - 230f;
            breadMom.PlaceAtStart();
            breadCast.gameObject.SetActive(false);

            // Flood Hard 6 ("after", design H6, FL-15): the power is off and the floor is wet. The same mud from the first
            // frame; the switch box, the low outlet and the fan held still on its first frame, at Flood Normal 2's places.
            // The TV painted into the room stays dark: no TV picture is added. Mom sits at (314,220) facing right and never
            // moves. Placements are in ArtSource/README-rollout.md (Flood Batch 6, hard-6).
            var powerCast = Stretch(Rect("Flood Hard 6 Cast", group));
            var powerMud = BuildProp(powerCast, "home_after_mud", "Level/v2/home_after_mud", 0, 184, Vector2.zero);
            var switchBox = BuildProp(powerCast, "home_switch_box", "Level/v2/home_switch_box", 148, 161, Vector2.zero);
            var outlet = BuildProp(powerCast, "home_outlet_low", "Level/v2/home_outlet_low", 72, 188, Vector2.zero);
            var fanOff = BuildProp(powerCast, "home_fan_off", "Level/v2/home_fan_0", 89, 173, Vector2.zero);
            var powerMom = BuildMom(powerCast, 314f);
            powerMom.startY = floorY - 220f;
            powerMom.startPose = GrownUpPose.Sit;
            powerMom.PlaceAtStart();
            powerCast.gameObject.SetActive(false);

            setting.student = BuildStudent(group, withBubble: true);

            // Flood Hard 5's bread lies on the floor by the cabinet at (380,221). It is in a front layer, shown only in
            // Hard 5, so that when it is lifted, handed over and held (PropPlace) it is drawn over the Student and Mom, as
            // Batch 6 shows it. Carried facing left it follows the feet at (-21,-32): the hold offset is in the Student's
            // body, which mirrors at the feet, so (17,19) from the body's lower left lands the 20 x 13 bread at feet - 21
            // facing left. The one carry facing right (the Eat stop) places the bread at (-2,-32) instead.
            var breadFront = Stretch(Rect("Flood Hard 5 Front", group));
            var bread = BuildProp(breadFront, "home_after_bread", "Level/v2/home_after_bread", 380, 221,
                new Vector2(17f, 19f) * Px);
            breadFront.gameObject.SetActive(false);

            // Dad crosses the foreground while the Student stays in the doorway.
            injuredCast.SetAsLastSibling();
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(268f, 104f);
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Earthquake/Hard/5", x = 286f, cast = injuredCast.gameObject,
                    reactionPosition = new Vector2(124f, 56f),
                    grownUps = new[] { injuredMom, dad },
                },
                new LevelStart
                {
                    level = "Earthquake/Hard/6", x = 286f, cast = leavingCast.gameObject,
                    reactionPosition = new Vector2(220f, 8f),
                    mirrorReactionAtRightEdge = true,
                    props = new[] { bag, pen, note },
                    grownUps = new[] { leavingMom },
                },
                new LevelStart
                {
                    // The bubble is 96 x 26, not Batch 6's 67 x 26, so "Mom, the bread got wet." fits in two lines. It
                    // starts 41 columns right of the Student's centre, so at the reach (302,232) it starts at column 295,
                    // just right of Mom's head (columns 268 to 291), on rows 151 to 176 (user, 2026-12-10). The Unsafe
                    // Reactions use the same place: clear of Mom, the Caption and the Hint.
                    level = "Flood/Hard/5", x = 354f, y = floorY - 233f, cast = breadCast.gameObject,
                    reactionPosition = new Vector2(41f, 5f) * Px, reactionSize = new Vector2(96f, 26f) * Px,
                    shownOnlyHere = new[] { breadFront.gameObject },
                    props = new[] { breadMud, cat, bread },
                    grownUps = new[] { breadMom },
                },
                new LevelStart
                {
                    // Batch 6's 67 x 26 Reaction, centred on the Student 5 rows above the frame.
                    level = "Flood/Hard/6", x = 236f, y = floorY - 233f, cast = powerCast.gameObject,
                    reactionPosition = new Vector2(0.5f, 5f) * Px, reactionSize = new Vector2(67f, 26f) * Px,
                    props = new[] { powerMud, switchBox, outlet, fanOff },
                    grownUps = new[] { powerMom },
                },
            };
            // Walk below the table legs before turning toward the bag.
            var crossRoom = new[]
            {
                ActOutStep.Walk(282f, floorY - 236f),
                ActOutStep.Walk(162f, floorY - 236f),
            };
            // Flood Hard 5: Eat, Give and Cat start by crouching at (374,232) and lifting the bread to (+5,-12) from the feet.
            var liftBread = new[]
            {
                ActOutStep.Walk(374f, floorY - 232f),
                ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                ActOutStep.PropPlace(bread.gameObject, PropPlace(379, 220, 13)),
                ActOutStep.Wait(0.3f),
            };
            var pickUpBag = new[]
            {
                ActOutStep.Pose(StudentPose.Crouch, 0.2f),
                ActOutStep.PropPickUp(bag.gameObject),
            };

            setting.actOuts = new[]
            {
                new ActOut
                {
                    key = "call_adult", placeReaction = true, reactionPosition = new Vector2(204f, 56f),
                    steps = new[]
                    {
                        // Convert art rows measured from the top to height above the floor line.
                        ActOutStep.Walk(284f, floorY - 242f),
                        ActOutStep.Pose(StudentPose.Crouch),
                        ActOutStep.Say(UIStrings.ActOutStayStill),
                        ActOutStep.Walk(269f, floorY - 242f),
                        ActOutStep.Walk(56f, floorY - 212f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutHelp),
                        ActOutStep.GrownUpWalk(dad, 56f, floorY - 249f),
                        ActOutStep.GrownUpWalk(dad, 265f, floorY - 241f),
                        ActOutStep.GrownUpWalk(dad, 286f, floorY - 244f),
                        ActOutStep.GrownUpPoseStep(dad, GrownUpPose.Kneel, 0.4f),
                    },
                },
                new ActOut
                {
                    key = "pull_up", stopAfter = 2, stopPose = StudentPose.Reach,
                    steps = new[]
                    {
                        ActOutStep.Walk(284f, floorY - 234f),
                        ActOutStep.Pose(StudentPose.Reach),
                        ActOutStep.Wait(0.2f),
                    },
                },
                new ActOut
                {
                    key = "wait_for_mom", stopPose = StudentPose.Idle,
                    steps = new[]
                    {
                        ActOutStep.Walk(284f, floorY - 234f),
                        ActOutStep.Pose(StudentPose.Idle, 0.5f),
                    },
                },
                new ActOut
                {
                    key = "leave", stopAfter = 1,
                    steps = new[]
                    {
                        ActOutStep.Walk(269f, floorY - 242f),
                        ActOutStep.Walk(100f, floorY - 232f),
                    },
                },
                new ActOut
                {
                    key = "go_bag",
                    steps = crossRoom.Append(
                        ActOutStep.WalkWith(leavingMom, 106f, floorY - 225f, new Vector2(32f, floorY - 183f))
                    ).Concat(pickUpBag).Concat(new[]
                    {
                        ActOutStep.CarryWith(leavingMom, 56f, floorY - 212f, new Vector2(35f, floorY - 178f)),
                        ActOutStep.CarryWith(leavingMom, 56f, floorY - 206f, new Vector2(40f, floorY - 171f)),
                        ActOutStep.Pose(StudentPose.Carry),
                    }).ToArray(),
                },
                new ActOut
                {
                    key = "no_go_bag", stopAfter = 2,
                    steps = crossRoom.Append(ActOutStep.Walk(114f, floorY - 232f)).ToArray(),
                },
                new ActOut
                {
                    key = "toys", stopAfter = 1,
                    steps = new[]
                    {
                        ActOutStep.Run(363f, floorY - 241f),
                        ActOutStep.Run(441f, floorY - 235f),
                    },
                },
                new ActOut
                {
                    key = "push_past_mom", stopPose = StudentPose.Carry,
                    steps = crossRoom.Append(ActOutStep.Walk(106f, floorY - 225f)).Concat(pickUpBag)
                            .Append(ActOutStep.CarryTo(91f, floorY - 232f)).ToArray(),
                },
                // Flood Hard 5 (design H5, FL-14): each Choice crouches and lifts the bread to (+5,-12) from the feet, at
                // (374,232) or, for Wipe, at (364,232). Nobody eats or wipes the bread: "Eat it" stops holding it, and
                // "Wipe it and eat it" stops before wiping. Mom stands at (280,230) and never moves. Eat: carry to (377,233)
                // facing right, with the bread at (-2,-32) from the feet.
                new ActOut
                {
                    key = "eat_bread", stopAfter = 5, stopPose = StudentPose.Carry,
                    steps = liftBread.Concat(new[]
                    {
                        ActOutStep.PropPlace(bread.gameObject, PropPlace(375, 201, 13)),
                        ActOutStep.CarryTo(377f, floorY - 233f),
                    }).ToArray(),
                },
                // Wipe: crouch at (364,232) with the bread lifted, before any wiping.
                new ActOut
                {
                    key = "wipe_bread", stopAfter = 2, stopPose = StudentPose.Crouch,
                    steps = new[]
                    {
                        ActOutStep.Walk(364f, floorY - 232f),
                        ActOutStep.Pose(StudentPose.Crouch, 0.4f),
                        ActOutStep.PropPlace(bread.gameObject, PropPlace(369, 220, 13)),
                    },
                },
                // The Safe Choice: crouch and lift the bread, carry it left to Mom through (339,232), reach to her at
                // (302,232) with the bread at (-24,-32) and say the line, then Mom holds the bread at (286,204). The ending
                // steps back to (305,232) facing right, its Happy Reaction from column 295, right of Mom's head (rows 151 to
                // 176, user, 2026-12-10), clear of the Caption and the Hint on a 2400 x 1080 screen.
                new ActOut
                {
                    key = "give_bread",
                    placeReaction = true, reactionPosition = new Vector2(38f, 5f) * Px,
                    steps = liftBread.Concat(new[]
                    {
                        ActOutStep.Face(left: true),
                        ActOutStep.PropPickUp(bread.gameObject),
                        ActOutStep.CarryTo(339f, floorY - 232f),
                        ActOutStep.CarryTo(302f, floorY - 232f),
                        ActOutStep.PropPlace(bread.gameObject, PropPlace(278, 200, 13)),
                        ActOutStep.Pose(StudentPose.Reach),
                        ActOutStep.Say(UIStrings.ActOutMomBreadWet, 1.2f),
                        ActOutStep.PropPlace(bread.gameObject, PropPlace(286, 204, 13)),
                        ActOutStep.Walk(305f, floorY - 232f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    }).ToArray(),
                },
                // Cat: carry the bread left to (115,235), inside the room and well short of the cat in the doorway.
                new ActOut
                {
                    key = "feed_cat", stopAfter = 6, stopPose = StudentPose.Carry,
                    steps = liftBread.Concat(new[]
                    {
                        ActOutStep.Face(left: true),
                        ActOutStep.PropPickUp(bread.gameObject),
                        ActOutStep.CarryTo(115f, floorY - 235f),
                    }).ToArray(),
                },
                // Flood Hard 6 (design H6, FL-15): each Unsafe Choice walks left and reaches short of the thing; no hand
                // touches the TV, the outlet, the fan or the switch box, and nothing turns on. Mom sits at (314,220) and
                // never moves. The TV and Fan bubbles rise to rows 134 to 159, and the Switch bubble starts at column 172,
                // so the switch box and the fan stay in view (user, 2026-12-10). TV: reach at (136,229).
                new ActOut
                {
                    key = "tv_on", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(0f, 19f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(136f, floorY - 229f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach),
                    },
                },
                // Fan: reach at (125,236), short of the outlet and the fan's plug.
                new ActOut
                {
                    key = "plug_fan", stopAfter = 2, stopPose = StudentPose.Reach,
                    placeReaction = true, reactionPosition = new Vector2(0f, 26f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(125f, floorY - 236f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.Reach),
                    },
                },
                // Switch: reach up at (193,231). Batch 6's x 177 put the reach-up over the switch box; at 193 it keeps an
                // 8-pixel gap (user, 2026-12-10).
                new ActOut
                {
                    key = "flip_switch", stopAfter = 2, stopPose = StudentPose.ReachUp,
                    placeReaction = true, reactionPosition = new Vector2(12.5f, 5f) * Px,
                    steps = new[]
                    {
                        ActOutStep.Walk(193f, floorY - 231f), ActOutStep.Face(left: true), ActOutStep.Pose(StudentPose.ReachUp),
                    },
                },
                // The Safe Choice: walk to (273,232), sit beside Mom at (338,223) and wait, then stand for the ending at
                // (340,227) facing right, its Happy Reaction at Batch 6's (307,146), clear of Mom's head.
                new ActOut
                {
                    key = "wait_electrician",
                    steps = new[]
                    {
                        ActOutStep.Walk(273f, floorY - 232f),
                        ActOutStep.Walk(338f, floorY - 223f),
                        ActOutStep.Pose(StudentPose.Sit, 0.8f),
                        ActOutStep.Walk(340f, floorY - 227f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
            };
            return setting;
        }

        // Hard 7's evacuation area in the v2 art (phase after, nothing shakes): a later gathering at an
        // evacuation centre in an open-sided covered basketball court. Left to right: the sign and the
        // hoop, the family's mat with Mom sitting and the radio beside her, the tents at the back, the
        // Student's start on the court, the chatting neighbours and, through the open right side, the path
        // back to the houses. Placements and Act-out points are in ArtSource/README-rollout.md (Evacuation
        // area) and evacuation_area_v2.lua (M.LAYOUT).
        static LevelSetting BuildEvacuationAreaV2(RectTransform world)
        {
            var group = Stretch(Rect("Evacuation Area V2", world));
            var setting = group.gameObject.AddComponent<LevelSetting>();
            setting.key = ScenarioSettings.ActionArtKey(ScenarioSettings.EvacuationArea);
            setting.captionGoalFont = f3;
            setting.artAnchorY = 0f;
            ArtImage(group, "Evacuation Area", S("Level/v2/bg_evacuation_area"), 0, 0);
            const float floorY = 230f;

            // Earthquake Hard 7: the chatting neighbours, the radio and Mom sitting on the mat. They keep their order, in
            // a cast of their own, so Typhoon Hard 5 shows none of them.
            var quakeCast = Stretch(Rect("Earthquake Hard 7 Cast", group));
            BuildLevelAnimation(quakeCast, "Neighbours", Frames("Level/v2/evacuation_area_neighbours", 2),
                272, 164, 1000f / 600f, onlyWhileShaking: false);

            // The radio is two props: off, and on with its two-frame sound waves. The Act-out swaps them.
            var radio = BuildProp(quakeCast, "radio", "Level/v2/evacuation_area_radio", 136, 208, Vector2.zero);
            var radioOn = BuildProp(quakeCast, "radio_on", "Level/v2/evacuation_area_radio_on_0", 136, 208,
                Vector2.zero, visible: false);
            var waves = radioOn.gameObject.AddComponent<SpriteAnimator>();
            waves.frames = Frames("Level/v2/evacuation_area_radio_on", 2);
            waves.framesPerSecond = 1000f / 260f;
            waves.randomStart = false;

            var mom = BuildMom(quakeCast, 118f);
            mom.startY = floorY - 236f;
            mom.startPose = GrownUpPose.Sit;
            mom.PlaceAtStart();
            quakeCast.gameObject.SetActive(false);

            // Typhoon Hard 5 ("after", design H5): the rain has stopped. The Dark Sky mask covers only the sky, from the
            // first frame, with no Rain, no Wind and no leaves; the covered floor stays dry. Mom sits on the mat at
            // (132,236). The leaving family walks from (279,148) to (370,148) across the back of the court, 22 x 31
            // frames at 140 ms facing right, 2 art pixels a frame as in Batch 10's motion.gif. The Tanod waits out of
            // sight at (442,218) and walks in only in the Safe Act-out. Placements are in ArtSource/README-rollout.md
            // (Typhoon Batch 10).
            var afterCast = Stretch(Rect("Typhoon Hard 5 Cast", group));
            var afterTyphoon = afterCast.gameObject.AddComponent<TyphoonEffect>();
            afterTyphoon.layers = BuildEvacuationAreaTyphoonLayers(afterCast);
            var family = BuildProp(afterCast, "typhoon_leaving_family", "Level/v2/evacuation_area_leaving_0", 279, 148,
                Vector2.zero);
            var familyWalk = family.gameObject.AddComponent<PropWalk>();
            familyWalk.frames = Frames("Level/v2/evacuation_area_leaving", 4);
            familyWalk.framesPerSecond = 1f / 0.14f;
            familyWalk.unitsPerPixel = Px;
            familyWalk.distance = (370f - 279f) * Px;
            familyWalk.speed = 2f / 0.14f * Px;
            var matMom = BuildMom(afterCast, 132f);
            matMom.startY = floorY - 236f;
            matMom.startPose = GrownUpPose.Sit;
            matMom.PlaceAtStart();
            const float tanodY = floorY - 218f;
            var tanod = BuildTanod(afterCast, 442f, tanodY);
            tanod.SetVisible(false);
            // His bubble sits left of him at the all-clear, top centre (148,163), 130 x 26 art pixels: below the Hint
            // (x 212 to 268, down to row 139 at 2400 x 1080) and the Caption, under the tents' feet and above the heads
            // of Mom and the sitting Student. The Student's bubble is hidden while he speaks.
            var tanodBubble = BuildSpeechBubble(afterCast, 520f, 104f);
            var tb = (RectTransform)tanodBubble.transform;
            tb.anchorMin = tb.anchorMax = new Vector2(0f, 1f);
            tb.pivot = new Vector2(0.5f, 1f);
            tb.anchoredPosition = new Vector2(148f * Px, -163f * Px);
            tanodBubble.name = "Tanod Bubble";
            tanodBubble.Hide();
            tanod.bubble = tanodBubble;
            afterCast.gameObject.SetActive(false);

            // Flood Hard 4 ("during", design H4, FL-18): the Student's feet got wet in floodwater on the way here. The court is
            // dry: no Rain, no Dark Sky and no Floodwater, so the Flood effect has no layer to fade in, and the Student is
            // surprised before the Action Bar. The basin of clean water stands at (293,216) with the dipper stored on its rim
            // at (298,213); the Student holds the dipper while washing, so the stored one hides then. Mom sits on the mat at
            // (118,236) facing right and never moves. Placements are in ArtSource/README-rollout.md (Flood Batch 6, hard-4).
            var washCast = Stretch(Rect("Flood Hard 4 Cast", group));
            var washFlood = washCast.gameObject.AddComponent<FloodEffect>();
            var basin = BuildProp(washCast, "evacuation_area_basin", "Level/v2/evacuation_area_basin", 293, 216, Vector2.zero);
            var dipper = BuildProp(washCast, "evacuation_area_dipper", "Level/v2/evacuation_area_dipper", 298, 213, Vector2.zero);
            var washMom = BuildMom(washCast, 118f);
            washMom.startY = floorY - 236f;
            washMom.startPose = GrownUpPose.Sit;
            washMom.PlaceAtStart();
            washCast.gameObject.SetActive(false);

            setting.startX = 228f;
            setting.student = BuildStudent(group, withBubble: true);
            setting.student.boy.wash = Frames("Student/boy_wash", 2);
            setting.student.girl.wash = Frames("Student/girl_wash", 2);
            ((RectTransform)setting.student.bubble.transform).sizeDelta = new Vector2(268f, 104f);
            const float afterY = floorY - 236f;
            setting.levelStarts = new[]
            {
                new LevelStart
                {
                    level = "Earthquake/Hard/7", x = 228f, cast = quakeCast.gameObject,
                    props = new[] { radio, radioOn },
                    grownUps = new[] { mom },
                },
                new LevelStart
                {
                    // The usual 67 x 26 Reaction; each Hard 5 Act-out places it (placeReaction).
                    level = "Typhoon/Hard/5", x = 185f, y = afterY, cast = afterCast.gameObject,
                    reactionPosition = new Vector2(0f, 64f), reactionSize = new Vector2(67f, 26f) * Px,
                    typhoon = afterTyphoon, rain = TyphoonRain.None, wind = false, darkSky = true,
                    props = new[] { family },
                    grownUps = new[] { matMom },
                },
                new LevelStart
                {
                    // The Unsafe Reactions and the line to Mom sit centred over the Student, their bottom 5 rows above
                    // the Student's head, as on the creek. The bubble is 96 x 26, not Batch 6's 67 x 26: in 67 columns
                    // "Mom, my feet got wet." wraps to three lines and spills out of the top (user, 2026-12-10).
                    level = "Flood/Hard/4", x = 224f, y = floorY - 232f, cast = washCast.gameObject,
                    reactionPosition = new Vector2(0f, 5f * Px), reactionSize = new Vector2(96f, 26f) * Px,
                    flood = washFlood, rain = TyphoonRain.None, darkSky = false, floodwater = Floodwater.None,
                    props = new[] { basin, dipper },
                    grownUps = new[] { washMom },
                },
            };
            setting.actOuts = new[]
            {
                new ActOut
                {
                    // Mom has no reaching pose, so the radio turns on beside her once the Student sits.
                    // The Reaction sits 24 art pixels to the right, so the blue tent stays in view.
                    key = "radio",
                    placeReaction = true, reactionPosition = new Vector2(96f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(182f, floorY - 236f),
                        ActOutStep.Pose(StudentPose.Sit, 0.3f),
                        ActOutStep.PropHide(radio.gameObject),
                        ActOutStep.PropShow(radioOn.gameObject),
                        ActOutStep.Wait(0.8f),
                    },
                },
                new ActOut
                {
                    // The stop is inside the court paint at its open right side, well before the path (x 432).
                    // The Reaction sits 20 art pixels to the right, clear of the neighbours.
                    key = "go_home", stopAfter = 0,
                    placeReaction = true, reactionPosition = new Vector2(80f, 8f),
                    steps = new[] { ActOutStep.Walk(376f, floorY - 248f) },
                },
                new ActOut
                {
                    // The Reaction sits 18 art pixels to the left, so the neighbours stay in view.
                    key = "rumor", stopAfter = 3, stopPose = StudentPose.Call,
                    placeReaction = true, reactionPosition = new Vector2(-70f, 8f),
                    steps = new[]
                    {
                        ActOutStep.Walk(254f, floorY - 228f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutDidYouHear),
                    },
                },
                new ActOut
                {
                    key = "phone_all_day", stopAfter = 0, stopPose = StudentPose.Phone,
                    steps = new[] { ActOutStep.Pose(StudentPose.Phone, 0.8f) },
                },
                // Typhoon Hard 5's Unsafe Choices stop on clear court paint, short of every edge (the side lines at x 24
                // and 417). Following the neighbors stops at (388,229), with the Reaction left of the Student at
                // (337,194), clear of the orange tent, the family and the hoop pole.
                new ActOut
                {
                    key = "follow_neighbors", stopAfter = 0,
                    placeReaction = true, reactionPosition = new Vector2(-51f * Px, -112f),
                    steps = new[] { ActOutStep.Walk(388f, floorY - 229f) },
                },
                // Typhoon Hard 5's Safe Choice (design H5, TY-55, TY-18): the Student sits beside Mom at (164,236). Only
                // then does the Tanod walk in from (442,218) through (366,218) to (231,218) by the mat. He holds the megaphone
                // pose and gives the all-clear in his own bubble. The Reaction then shows at (164,177).
                new ActOut
                {
                    key = "wait_tanod",
                    placeReaction = true, reactionPosition = new Vector2(0f, -16f),
                    steps = new[]
                    {
                        ActOutStep.Walk(164f, afterY),
                        ActOutStep.Pose(StudentPose.Sit, 0.6f),
                        // One straight walk on his row passes (366,218), so he never stops there to face the front.
                        // The megaphone frames already point left, toward the family, so he does not turn.
                        ActOutStep.StageActor(tanod, 442f, tanodY),
                        ActOutStep.GrownUpWalk(tanod, 231f, tanodY),
                        ActOutStep.GrownUpPoseStep(tanod, GrownUpPose.Megaphone, 0.3f),
                        ActOutStep.GrownUpSay(tanod, UIStrings.WarningTanodAllClear, 2f),
                        ActOutStep.Wait(0.3f),
                    },
                },
                // Run out to play run-starts toward the open left side and stops at (75,226), inside the left line. The
                // Reaction sits at (83,147), right of the hoop.
                new ActOut
                {
                    key = "run_play", stopAfter = 1,
                    placeReaction = true, reactionPosition = new Vector2(8f * Px, 64f),
                    steps = new[] { ActOutStep.Run(75f, floorY - 226f), ActOutStep.Face(left: true) },
                },
                // Look for your friend walks off toward the gap between the tents and stops at (190,175) on the court,
                // inside the top line (row 164). Batch 10 placed it at (241,175) with the Reaction at (193,120), but at
                // 2400 x 1080 the Hint (x 212 to 268, rows 119 to 139) covered the Student's head there and the Caption
                // (down to row 115) covered the Reaction. The Reaction sits right of the Student at (241,156), below the Hint.
                new ActOut
                {
                    key = "find_friend", stopAfter = 0,
                    placeReaction = true, reactionPosition = new Vector2(51f * Px, -176f),
                    steps = new[] { ActOutStep.Walk(190f, floorY - 175f) },
                },
                // Flood Hard 4's Unsafe Choices stop on the dry slab, away from the basin, while Mom sits on the mat. No hand
                // touches the basin or the dipper. Wiping on the shirt crouches at (235,232).
                new ActOut
                {
                    key = "wipe_shirt", stopAfter = 1, stopPose = StudentPose.Crouch,
                    steps = new[] { ActOutStep.Walk(235f, floorY - 232f), ActOutStep.Pose(StudentPose.Crouch, 0.4f) },
                },
                // Flood Hard 4's Safe Choice (design H4, FL-18): the Student walks to the basin, takes the dipper and pours
                // clean water over the feet (the wash pose, two frames at 300 ms), puts the dipper back, then walks to Mom on
                // the mat and tells her. There is no soap or doctor line (the GAP row). The ending faces right beside Mom,
                // with the Happy Reaction on Batch 6's rows 154 to 179 but 96 columns wide (see the start), centred on the
                // Student at top left (97,154): clear of Mom's head (from row 191), of the Caption and the Hint on a
                // 2400 x 1080 screen, and above the Student's frame (from row 185).
                new ActOut
                {
                    key = "wash_feet",
                    placeReaction = true, reactionPosition = new Vector2(0f, 5f * Px),
                    steps = new[]
                    {
                        ActOutStep.Walk(267f, floorY - 231f),
                        ActOutStep.Walk(278f, floorY - 231f),
                        ActOutStep.PropHide(dipper.gameObject),
                        ActOutStep.Pose(StudentPose.Wash, 1.2f),
                        ActOutStep.PropShow(dipper.gameObject),
                        ActOutStep.Walk(189f, floorY - 235f),
                        ActOutStep.Walk(145f, floorY - 235f),
                        ActOutStep.Face(left: true),
                        ActOutStep.Pose(StudentPose.Call),
                        ActOutStep.Say(UIStrings.ActOutMomFeetWet, 1.2f),
                        ActOutStep.Face(left: false),
                        ActOutStep.Pose(StudentPose.Happy),
                    },
                },
                // Keep playing walks off toward the open court and waits at (357,232), well past the basin. Batch 6 lists the
                // walk pose there, but a stop pose keeps animating, so the Student waits instead (user, 2026-12-10).
                new ActOut
                {
                    key = "keep_playing", stopAfter = 0, stopPose = StudentPose.Wait,
                    steps = new[] { ActOutStep.Walk(357f, floorY - 232f) },
                },
                // Letting them dry sits alone at the mat's edge, (205,237).
                new ActOut
                {
                    key = "let_dry", stopAfter = 1, stopPose = StudentPose.Sit,
                    steps = new[] { ActOutStep.Walk(205f, floorY - 237f), ActOutStep.Pose(StudentPose.Sit, 0.3f) },
                },
            };
            return setting;
        }

        // The Typhoon layers of the evacuation area: only the Dark Sky mask at (0,0), over the sky above the roof. Hard 5
        // is "after", in still air, so there is no Rain, no swaying and no leaf.
        static TyphoonLayers BuildEvacuationAreaTyphoonLayers(RectTransform cast)
        {
            var root = Stretch(Rect("Typhoon Layers", cast));
            var layers = root.gameObject.AddComponent<TyphoonLayers>();
            layers.opacity = root.gameObject.AddComponent<CanvasGroup>();
            layers.opacity.blocksRaycasts = false;
            layers.opacity.interactable = false;
            layers.lightRainFrames = Frames("Level/v2/typhoon_rain_light", 3);
            layers.heavyRainFrames = Frames("Level/v2/typhoon_rain_heavy", 3);
            layers.darkSky = ArtImage(root, "Dark Sky", S("Level/v2/typhoon_dark_sky_evacuation_area"), 0, 0).GetComponent<Image>();
            layers.leaves = new Image[0];
            return layers;
        }

        static GrownUpActor BuildDad(RectTransform parent, float startX, float startY, Sprite[] idle = null)
        {
            var r = Rect("Dad", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(36f * Px, 62f * Px);

            var dad = r.gameObject.AddComponent<GrownUpActor>();
            dad.kind = GrownUpKind.Dad;
            dad.unitsPerPixel = Px;
            dad.feetY = 1080f - 230f * Px;
            dad.startX = startX;
            dad.startY = startY;
            dad.frames = new GrownUpFrames
            {
                idle = idle,
                walk = Frames("GrownUp/dad_walk", 4),
                kneel = Frames("GrownUp/dad_kneel", 2),
            };
            dad.body = Img(Stretch(Rect("Body", r)), dad.frames.For(GrownUpPose.Idle)[0], Color.white);
            dad.PlaceAtStart();
            return dad;
        }

        static GrownUpActor BuildTeacher(RectTransform parent, float startX)
        {
            var r = Rect("Teacher", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(36f * Px, 62f * Px);

            var teacher = r.gameObject.AddComponent<GrownUpActor>();
            teacher.kind = GrownUpKind.Teacher;
            teacher.unitsPerPixel = Px;
            teacher.feetY = 1080f - 230f * Px;
            teacher.startX = startX;
            teacher.startPose = GrownUpPose.Wave;
            teacher.frames = new GrownUpFrames
            {
                idle = Frames("GrownUp/teacher_idle", 2),
                wave = Frames("GrownUp/teacher_wave", 2),
                walk = Frames("GrownUp/teacher_walk", 4),
            };
            teacher.body = Img(Stretch(Rect("Body", r)), teacher.frames.wave[0], Color.white);
            teacher.PlaceAtStart();
            return teacher;
        }

        static StudentFrames StudentSet(string kind) => new StudentFrames
        {
            idle = Frames("Student/" + kind + "_idle", 2),
            surprised = Frames("Student/" + kind + "_surprised", 2),
            walk = Frames("Student/" + kind + "_walk", 4),
            duck = Frames("Student/" + kind + "_duck", 2),
            wait = Frames("Student/" + kind + "_wait", 2),
            happy = Frames("Student/" + kind + "_happy", 2),
            crouch = Frames("Student/" + kind + "_crouch", 2),
            hold = Frames("Student/" + kind + "_hold", 2),
            carry = Frames("Student/" + kind + "_carry", 4),
            reach = Frames("Student/" + kind + "_reach", 2),
            reachUp = Frames("Student/" + kind + "_reachup", 2),
            push = Frames("Student/" + kind + "_push", 2),
            call = Frames("Student/" + kind + "_call", 2),
            cover = Frames("Student/" + kind + "_cover", 2),
            pack = Frames("Student/" + kind + "_pack", 2),
            phone = Frames("Student/" + kind + "_phone", 2),
            sit = Frames("Student/" + kind + "_sit", 2),
            portrait = S("Student/" + kind + "_portrait"),
        };

        // The frame's bottom-left corner is the origin, so the feet stand on the floor line at y = 230 art pixels.
        static StudentActor BuildStudent(RectTransform parent, bool withBubble)
        {
            var r = Rect("Student", parent);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(32f * Px, 50f * Px);
            r.anchoredPosition = new Vector2(126f * Px, 1080f - 230f * Px);

            var actor = r.gameObject.AddComponent<StudentActor>();
            actor.boy = StudentSet("boy");
            actor.girl = StudentSet("girl");
            actor.feetY = 1080f - 230f * Px;
            actor.unitsPerPixel = Px;
            var body = Stretch(Rect("Body", r));
            actor.body = Img(body, actor.boy.idle[0], Color.white);

            if (withBubble)
            {
                var bubble = BuildSpeechBubble(r, 340f, 104f);
                var br = (RectTransform)bubble.transform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
                br.pivot = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2(0f, 8f);
                bubble.Hide();
                actor.bubble = bubble;
            }
            return actor;
        }

        static SpeechBubble BuildSpeechBubble(RectTransform parent, float w, float h)
        {
            var r = Rect("Speech Bubble", parent);
            r.sizeDelta = new Vector2(w, h);
            Img(r, S("UI/speech_bubble"), Color.white, sliced: true);
            var textR = Stretch(Rect("Text", r));
            textR.offsetMin = new Vector2(24f, 24f);
            textR.offsetMax = new Vector2(-24f, -12f);
            var label = Label(textR, string.Empty, f4, Ink, TextAnchor.MiddleCenter, shadow: false);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            var bubble = r.gameObject.AddComponent<SpeechBubble>();
            bubble.text = label;
            return bubble;
        }

        static void BuildCaption(RectTransform ui, LevelController c)
        {
            var cap = Rect("Caption", ui);
            cap.anchorMin = cap.anchorMax = new Vector2(0.5f, 1f);
            cap.pivot = new Vector2(0.5f, 1f);
            cap.sizeDelta = new Vector2(960f, 204f);
            cap.anchoredPosition = new Vector2(0f, -24f);
            Img(cap, S("UI/caption_banner"), Color.white, sliced: true);

            var goal = Rect("Goal", cap);
            goal.anchorMin = goal.anchorMax = new Vector2(0.5f, 1f);
            goal.pivot = new Vector2(0.5f, 1f);
            goal.sizeDelta = new Vector2(880f, 64f);
            goal.anchoredPosition = new Vector2(0f, -28f);
            c.captionGoal = Label(goal, string.Empty, f4, new Color32(0x2a, 0x3a, 0x72, 0xff), TextAnchor.MiddleCenter, shadow: false);
            c.captionGoal.horizontalOverflow = HorizontalWrapMode.Wrap;

            var body = Rect("Body", cap);
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 1f);
            body.pivot = new Vector2(0.5f, 1f);
            body.sizeDelta = new Vector2(880f, 96f);
            body.anchoredPosition = new Vector2(0f, -96f);
            c.captionBody = Label(body, string.Empty, f4, Ink, TextAnchor.UpperCenter, shadow: false);
            c.captionBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.captionBody.lineSpacing = 1f;

            c.caption = cap;
            cap.gameObject.SetActive(false);
        }

        static void BuildActionBar(RectTransform ui, LevelController c)
        {
            var holder = Stretch(Rect("Action Bar", ui));
            var bar = holder.gameObject.AddComponent<ActionBar>();
            bar.panel = Panel(holder, ScreenPanel.Style.Slide);
            var slide = Stretch(Rect("Slide", holder));
            bar.panel.content = slide;

            var row = Rect("Row", slide);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(1780f, 124f);
            row.anchoredPosition = new Vector2(0f, 12f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            bar.buttons = new ActionButton[4];
            for (var i = 0; i < 4; i++)
            {
                var b = Rect("Action " + (i + 1), row);
                b.sizeDelta = new Vector2(430f, 124f);
                var img = Img(b, S("UI/action_button"), Color.white, sliced: true, raycast: true);
                var button = b.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };

                var face = Stretch(Rect("Face", b));
                face.offsetMin = new Vector2(0f, 12f); // sit above the 3-pixel lip
                var h = face.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(20, 16, 8, 8);
                h.spacing = 16f;
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = h.childControlHeight = true;
                h.childForceExpandWidth = h.childForceExpandHeight = false;

                var ir = Rect("Icon", face);
                var iconImg = Img(ir, S("UI/icon_desk"), Color.white);
                var ile = ir.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = ile.preferredHeight = 16f * Px;

                var lr = Rect("Label", face);
                var label = Label(lr, string.Empty, f4, Ink, TextAnchor.MiddleLeft, shadow: false);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.lineSpacing = 0.9f;
                var lle = lr.gameObject.AddComponent<LayoutElement>();
                lle.flexibleWidth = 1f;
                lle.preferredWidth = 280f;

                var bounce = b.gameObject.AddComponent<PressBounce>();
                bounce.face = face;
                bounce.sound = Sfx.Click;

                var tried = Rect("Tried", b);
                tried.anchorMin = tried.anchorMax = new Vector2(1f, 1f);
                tried.pivot = new Vector2(1f, 1f);
                tried.sizeDelta = new Vector2(130f, 52f);
                tried.anchoredPosition = new Vector2(-8f, -8f);
                Img(tried, S("UI/button_gray"), Color.white, sliced: true);
                var triedText = Stretch(Rect("Text", tried));
                triedText.offsetMin = new Vector2(0f, 8f);
                Label(triedText, UIStrings.Tried, f3, Color.white, TextAnchor.MiddleCenter);
                tried.gameObject.SetActive(false);

                var action = b.gameObject.AddComponent<ActionButton>();
                action.button = button;
                action.icon = iconImg;
                action.label = label;
                action.triedMark = tried.gameObject;
                action.group = b.gameObject.AddComponent<CanvasGroup>();
                bar.buttons[i] = action;
            }

            // Every 16x16 Choice icon under Assets/Art/UI (the pilot's and each rollout slice's), matched by name.
            bar.icons = System.IO.Directory.GetFiles("Assets/Art/UI", "icon_*.png")
                .Select(path => S("UI/" + System.IO.Path.GetFileNameWithoutExtension(path)))
                .Where(sprite => sprite != null)
                .OrderBy(sprite => sprite.name, System.StringComparer.Ordinal)
                .ToArray();
            bar.smallFont = f3;
            // 430 wide, less the padding (20 + 16), the icon (64) and the spacing (16)
            bar.labelWidth = 430f - 20f - 16f - 16f * Px - 16f;
            c.actionBar = bar;
            holder.gameObject.SetActive(false);
        }

        static void BuildLevelTopBar(RectTransform ui, LevelController c)
        {
            // Level label chip, top left
            var chip = Rect("Level Label", ui);
            TopLeft(chip, 32f, -32f, 420f, 88f);
            Img(chip, S("UI/button_white"), Color.white, sliced: true);
            var chipText = Stretch(Rect("Text", chip));
            chipText.offsetMin = new Vector2(16f, 16f);
            chipText.offsetMax = new Vector2(-16f, 0f);
            c.levelLabel = Label(chipText, string.Empty, f3, Ink, TextAnchor.MiddleCenter, shadow: false);

            // Pause, top right
            c.pauseButton = MakeButton(ui, "Pause", "blue", null, null, S("Icons/icon_pause"), Sfx.Open);
            var pr = (RectTransform)c.pauseButton.transform;
            pr.anchorMin = pr.anchorMax = new Vector2(1f, 1f);
            pr.pivot = new Vector2(1f, 1f);
            pr.sizeDelta = new Vector2(128f, 128f);
            pr.anchoredPosition = new Vector2(-32f, -28f);
        }

        static void BuildHintButton(RectTransform ui, LevelController c)
        {
            c.hintButton = MakeButton(ui, "Hint", "yellow", UIStrings.Hint, f6, S("Icons/icon_hint"), Sfx.Click);
            var hr = (RectTransform)c.hintButton.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 0f);
            hr.pivot = new Vector2(1f, 0f);
            hr.sizeDelta = new Vector2(290f, 124f);
            hr.anchoredPosition = new Vector2(-250f, 400f);
            // Dark label on yellow reads better than white.
            var label = hr.GetComponentInChildren<Text>();
            label.color = Ink;
            Object.DestroyImmediate(label.GetComponent<Shadow>());
        }

        static void BuildFeedback(RectTransform ui, LevelController c)
        {
            var box = Dialog(ui, "Feedback", 1400f, 660f, out c.feedbackPanel);

            var banner = Rect("Banner", box);
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 1f);
            banner.pivot = new Vector2(0.5f, 1f);
            banner.sizeDelta = new Vector2(1320f, 124f);
            banner.anchoredPosition = new Vector2(0f, -32f);
            c.feedbackBanner = Img(banner, S("UI/button_green"), Color.white, sliced: true);
            c.safeBanner = S("UI/button_green");
            c.unsafeBanner = S("UI/button_orange");
            var headingR = Stretch(Rect("Heading", banner));
            headingR.offsetMin = new Vector2(0f, 16f);
            c.feedbackHeading = Label(headingR, UIStrings.SafeHeading, f8, Color.white, TextAnchor.MiddleCenter);

            var textR = Rect("Text", box);
            Centered(textR, 0f, -10f, 1200f, 290f);
            c.feedbackText = Label(textR, string.Empty, f4, Ink, TextAnchor.MiddleCenter, shadow: false);
            c.feedbackText.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.feedbackText.lineSpacing = 1.15f;

            c.tryAgainButton = DialogButton(box, "Try Again", "blue", UIStrings.TryAgain, S("Icons/icon_replay"), Sfx.Back, 0f, 460f);
            c.finishButton = DialogButton(box, "Finish", "green", UIStrings.Finish, S("Icons/icon_check"), Sfx.Confirm, 0f, 460f);
            ((RectTransform)c.tryAgainButton.transform).anchoredPosition = new Vector2(0f, 36f);
            ((RectTransform)c.finishButton.transform).anchoredPosition = new Vector2(0f, 36f);
        }

        static void BuildLevelCompleted(RectTransform ui, LevelController c)
        {
            var box = Dialog(ui, "Level Completed", 1560f, 860f, out c.completedPanel);

            var ribbon = Rect("Title", box);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.pivot = new Vector2(0.5f, 1f);
            ribbon.sizeDelta = new Vector2(900f, 124f);
            ribbon.anchoredPosition = new Vector2(0f, -24f);
            Img(ribbon, S("UI/button_teal"), Color.white, sliced: true);
            var tr = Stretch(Rect("Text", ribbon));
            tr.offsetMin = new Vector2(0f, 16f);
            Label(tr, UIStrings.LevelCompletedTitle, f6, Color.white, TextAnchor.MiddleCenter);

            // Big Stars, left of the cheer bubble
            var starOn = S("Icons/icon_star");
            var starOff = S("Icons/icon_starEmpty");
            var reveal = box.gameObject.AddComponent<StarReveal>();
            reveal.starOn = starOn;
            reveal.starOff = starOff;
            reveal.stars = new Image[3];
            for (var i = 0; i < 3; i++)
            {
                var sr = Rect("Star " + (i + 1), box);
                sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 1f);
                sr.pivot = new Vector2(0.5f, 0.5f);
                sr.sizeDelta = new Vector2(160f, 160f);
                sr.anchoredPosition = new Vector2(-560f + i * 190f, -300f + (i == 1 ? 24f : 0f));
                reveal.stars[i] = Img(sr, starOff, Color.white);
            }
            c.stars = reveal;

            var opened = Rect("Opened Ribbon", box);
            opened.anchorMin = opened.anchorMax = new Vector2(0.5f, 1f);
            opened.pivot = new Vector2(0.5f, 0.5f);
            opened.sizeDelta = new Vector2(520f, 80f);
            opened.anchoredPosition = new Vector2(-370f, -428f);
            Img(opened, S("UI/button_yellow"), Color.white, sliced: true);

            var hat = S("Icons/icon_hardhat");
            var hatR = Rect("Hard Hat", opened);
            Centered(hatR, -204f, 4f, hat.rect.width * Px, hat.rect.height * Px);
            Img(hatR, hat, Color.white);

            var openedLabel = Stretch(Rect("Text", opened));
            openedLabel.offsetMin = new Vector2(104f, 12f);
            openedLabel.offsetMax = new Vector2(-16f, 0f);
            c.openedText = Label(openedLabel, string.Empty, f4, Ink, TextAnchor.MiddleCenter, shadow: false);
            c.openedRibbon = opened.gameObject;
            c.openedRibbon.SetActive(false);

            // The happy Student, left of the Safe Choice, and the speech bubble that cheers with the Display Name.
            var studentHolder = Rect("Student Holder", box);
            studentHolder.anchorMin = studentHolder.anchorMax = new Vector2(0f, 1f);
            studentHolder.pivot = new Vector2(0f, 1f);
            studentHolder.sizeDelta = new Vector2(320f, 232f);
            studentHolder.anchoredPosition = new Vector2(70f, -476f);
            Img(studentHolder, S("UI/input_box"), Color.white, sliced: true);
            var happy = BuildStudent(studentHolder, withBubble: false);
            var happyRect = (RectTransform)happy.transform;
            happyRect.anchorMin = happyRect.anchorMax = new Vector2(0.5f, 0f);
            happyRect.anchoredPosition = new Vector2(0f, 14f);
            happy.unitsPerPixel = Px;
            c.completedStudent = happy;

            var cheer = BuildSpeechBubble(box, 620f, 150f);
            var cheerR = (RectTransform)cheer.transform;
            cheerR.anchorMin = cheerR.anchorMax = new Vector2(1f, 1f);
            cheerR.pivot = new Vector2(1f, 1f);
            cheerR.anchoredPosition = new Vector2(-80f, -250f);
            cheer.Hide();
            c.completedBubble = cheer;

            var choiceR = Rect("Safe Choice", box);
            choiceR.anchorMin = choiceR.anchorMax = new Vector2(0f, 1f);
            choiceR.pivot = new Vector2(0f, 1f);
            choiceR.sizeDelta = new Vector2(1080f, 64f);
            choiceR.anchoredPosition = new Vector2(420f, -486f);
            c.safeChoiceText = Label(choiceR, string.Empty, f4, new Color32(0x2a, 0x70, 0x34, 0xff), TextAnchor.MiddleLeft, shadow: false);

            var lessonR = Rect("Lesson", box);
            lessonR.anchorMin = lessonR.anchorMax = new Vector2(0f, 1f);
            lessonR.pivot = new Vector2(0f, 1f);
            lessonR.sizeDelta = new Vector2(1080f, 150f);
            lessonR.anchoredPosition = new Vector2(420f, -556f);
            c.lessonText = Label(lessonR, string.Empty, f4, Ink, TextAnchor.UpperLeft, shadow: false);
            c.lessonText.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.lessonText.lineSpacing = 1f;

            // Buttons in a row; a hidden Next leaves no gap.
            var row = Rect("Buttons", box);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(1480f, 124f);
            row.anchoredPosition = new Vector2(0f, 28f);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 28f;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;

            c.replayButton = RowButton(row, "Replay", "blue", UIStrings.Replay, "icon_replay", Sfx.Click);
            c.nextButton = RowButton(row, "Next", "green", UIStrings.NextLevel, "icon_play", Sfx.Confirm);
            c.nextEpisodeButton = MakeButton(row, "Next Episode", "green", UIStrings.NextEpisode, f4,
                S("Episodes/episode_fire"), Sfx.Confirm);
            ((RectTransform)c.nextEpisodeButton.transform).sizeDelta = new Vector2(396f, 124f);
            var emblem = c.nextEpisodeButton.GetComponentInChildren<LayoutElement>();
            emblem.preferredWidth = emblem.preferredHeight = 56f;
            // SetCompletionNavigation shows the emblem of the Episode that Next Episode leads into.
            c.nextEpisodeEmblem = emblem.GetComponent<Image>();
            c.episodeEmblems = EpisodeArt.Select(n => S("Episodes/episode_" + n)).ToArray();
            c.nextEpisodeButton.gameObject.SetActive(false);
            // Sized for the longest label, "Next: Normal"; SetCompletionNavigation writes the real one.
            c.nextDifficultyButton = MakeButton(row, "Next Difficulty", "green", UIStrings.NextDifficulty(Difficulty.Normal), f4,
                S("Icons/icon_play"), Sfx.Confirm);
            ((RectTransform)c.nextDifficultyButton.transform).sizeDelta = new Vector2(396f, 124f);
            c.nextDifficultyButton.gameObject.SetActive(false);
            c.levelsButton = RowButton(row, "Levels", "orange", UIStrings.LevelsButton, "icon_levels", Sfx.Back);
            c.menuButton = RowButton(row, "Menu", "teal", UIStrings.MainMenuButton, "icon_home", Sfx.Back);
            c.nextButton.gameObject.SetActive(false);
        }

        static Button RowButton(RectTransform row, string name, string color, string label, string icon, Sfx sfx)
        {
            var b = MakeButton(row, name, color, label, f6, S("Icons/" + icon), sfx);
            ((RectTransform)b.transform).sizeDelta = new Vector2(330f, 124f);
            return b;
        }

        static void BuildPause(RectTransform ui, LevelController c)
        {
            var box = Dialog(ui, "Pause", 1008f, 600f, out c.pausePanel);
            DialogTitle(box, UIStrings.PauseTitle, f8);
            var identifier = Rect("Level", box);
            Centered(identifier, 0f, 124f, 880f, 64f);
            c.pauseLevelLabel = Label(identifier, "", f4, Ink, TextAnchor.MiddleCenter, shadow: false);

            c.resumeButton = PauseButton(box, "Resume", "green", UIStrings.Resume, "icon_play", Sfx.Click, -228f, -16f);
            c.restartButton = PauseButton(box, "Restart", "orange", UIStrings.Restart, "icon_replay", Sfx.Click, 228f, -16f);
            c.pauseLevelsButton = PauseButton(box, "Levels", "blue", UIStrings.LevelsButton, "icon_levels", Sfx.Back, -228f, -172f);
            c.pauseMainMenuButton = PauseButton(box, "MainMenu", "teal", UIStrings.PauseMainMenu, "icon_home", Sfx.Back, 228f, -172f);
        }

        static Button PauseButton(RectTransform box, string name, string color, string label, string icon, Sfx sfx, float x, float y)
        {
            var b = MakeButton(box, name, color, label, f6, S("Icons/" + icon), sfx);
            Centered((RectTransform)b.transform, x, y, 424f, 124f);
            return b;
        }
    }
}
