using System;
using System.IO;
using DisasterSafety.Core;
using DisasterSafety.Game;
using DisasterSafety.Game.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DisasterSafety.EditorTools
{
    /// <summary>
    /// Renders the Level scene's screens (the Student's Act-outs, Feedback, Pause, Level
    /// Completed) to PNG without entering Play mode, filled with authored Earthquake Scenarios.
    /// Runs as part of MenuScreenshots.Capture. For layout review only.
    /// </summary>
    public static class LevelScreenshots
    {
        public static void Capture(string dir)
        {
            EditorSceneManager.OpenScene(ProjectBuilder.LevelScenePath, OpenSceneMode.Single);
            var c = UnityEngine.Object.FindAnyObjectByType<LevelController>();
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            var cam = Camera.main;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;

            var scenarios = GameServices.LoadScenarios();
            var all = new[] { c.dimmer, c.feedbackPanel, c.completedPanel, c.pausePanel, c.actionBar.panel };

            void Shot(string name, params ScreenPanel[] show)
            {
                foreach (var p in all) p.gameObject.SetActive(Array.IndexOf(show, p) >= 0);
                foreach (var size in MenuScreenshots.Sizes)
                    MenuScreenshots.Render(cam, canvas, size, Path.Combine(dir, name + "-" + size.x + "x" + size.y + ".png"));
            }

            // Easy 1: Pause over the Action Bar, then Level Completed with the Display Name.
            var s = StartStudentLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Easy, 1), StudentKind.Boy);
            Shot("14-pause", c.actionBar.panel, c.dimmer, c.pausePanel);
            CompletedWithStudent(c, s, 2, UIStrings.LevelCompletedHeadline("Niño"));
            Shot("15-level-completed", c.dimmer, c.completedPanel);
            c.completedBubble.Hide();

            // Normal 5 (the beach): Level Completed opening Hard.
            var normal = StartStudentLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Normal, 5), StudentKind.Boy);
            var hardName = UIStrings.DifficultyName(Difficulty.Hard);
            c.openedText.text = UIStrings.Opened(hardName);
            c.openedRibbon.SetActive(true);
            CompletedWithStudent(c, normal, 3, LevelController.OpenedLine(hardName, Episode.Earthquake, Difficulty.Hard, scenarios.Playable));
            Shot("46-level-completed-hard-open", c.dimmer, c.completedPanel);
            c.completedBubble.Hide();
            c.openedRibbon.SetActive(false);

            CaptureHardCompletions(c, scenarios, Shot);

            CaptureStudentFlow(c, scenarios, Shot);
            CaptureCorridor(c, scenarios, Shot);
            CaptureClassroomAfter(c, scenarios, Shot);
            CaptureBedroom(c, scenarios, Shot);
            CaptureHome(c, scenarios, Shot);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Normal, 4, "n4", "building", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 2, "h2", "route_post", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Normal, 5, "n5", "watch", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 3, "h3", "shop_window", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 4, "h4", "run_push", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 5, "h5", "pull_up", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 6, "h6", "push_past_mom", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, Shot, Difficulty.Hard, 7, "h7", "rumor", StudentKind.Boy);

            // Fire comes last, so its cast never shows in an Earthquake shot.
            CaptureFireNormalOne(c, scenarios, Shot);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Normal, 2),
                "fire-n2", "run_smoke", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Normal, 3),
                "fire-n3", "go_home", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Easy, 1),
                "fire-e1", "light_it", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Easy, 2),
                "fire-e2", "play_candle", StudentKind.Girl);
            CaptureKitchen(c, scenarios, Shot);
            var outletLevel = new LevelId(Episode.Fire, Difficulty.Normal, 5);
            CaptureSharedSettingLevel(c, scenarios, Shot, outletLevel, "fire-n5", "water", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, outletLevel, "fire-n5-girl", "water", StudentKind.Girl);
            var bedroomHard = new LevelId(Episode.Fire, Difficulty.Hard, 1);
            CaptureSharedSettingLevel(c, scenarios, Shot, bedroomHard, "fire-h1", "run_standing", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, bedroomHard, "fire-h1-girl", "run_standing", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Hard, 2),
                "fire-h2", "open_door", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, new LevelId(Episode.Fire, Difficulty.Hard, 3),
                "fire-h3", "jump_window", StudentKind.Girl);
            var yardHard = new LevelId(Episode.Fire, Difficulty.Hard, 4);
            CaptureSharedSettingLevel(c, scenarios, Shot, yardHard, "fire-h4", "run_help", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, yardHard, "fire-h4-girl", "run_help", StudentKind.Girl);
            CaptureMallHard(c, scenarios, Shot);
            // Fire Hard 6 and 7 on the street (fire-h6-*, fire-h7-*), for the boy and the girl.
            var streetHard = new LevelId(Episode.Fire, Difficulty.Hard, 6);
            CaptureSharedSettingLevel(c, scenarios, Shot, streetHard, "fire-h6", "go_watch", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, streetHard, "fire-h6-girl", "go_watch", StudentKind.Girl);
            var streetAfterHard = new LevelId(Episode.Fire, Difficulty.Hard, 7);
            CaptureSharedSettingLevel(c, scenarios, Shot, streetAfterHard, "fire-h7", "hide_firefighter", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, streetAfterHard, "fire-h7-girl", "hide_firefighter", StudentKind.Girl);
            CaptureFireHardSevenCompleted(c, scenarios, Shot);

            // Typhoon comes after Fire, so its cast never shows in an Earthquake or Fire shot.
            CaptureTyphoonNormalOne(c, scenarios, Shot);

            // Typhoon Easy 1 and Easy 3 in the home (typhoon-e1-*, typhoon-e3-*): the still start with Dark Sky
            // and the TV, the Action Bar, each Safe ending and Unsafe stop, for the boy and the girl.
            var easyOne = new LevelId(Episode.Typhoon, Difficulty.Easy, 1);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyOne, "typhoon-e1", "cartoons", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyOne, "typhoon-e1-girl", "cartoons", StudentKind.Girl);
            var easyThree = new LevelId(Episode.Typhoon, Difficulty.Easy, 3);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyThree, "typhoon-e3", "play_flashlight", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyThree, "typhoon-e3-girl", "play_flashlight", StudentKind.Girl);

            // Typhoon Easy 2 in the yard (typhoon-e2-*): Dark Sky and light Wind, the pail pickup, Dad carrying the
            // chair, the Safe ending and the stop beside the ball, for the boy and the girl.
            var easyTwo = new LevelId(Episode.Typhoon, Difficulty.Easy, 2);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyTwo, "typhoon-e2", "play_ball", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, easyTwo, "typhoon-e2-girl", "play_ball", StudentKind.Girl);

            CaptureTyphoonNormalFive(c, scenarios, Shot);
            CaptureTyphoonNormalTwo(c, scenarios, Shot);
            CaptureTyphoonNormalFour(c, scenarios, Shot);
            CaptureTyphoonNormalThree(c, scenarios, Shot);

            // Typhoon Hard 1 on the storm street (typhoon-h1-*): the still start with light Rain and Dark Sky, the Tanod
            // in his megaphone pose and Mom with the Go Bag, the walk with Mom behind the Tanod, the Safe ending at the
            // route sign and the three stops, for the boy and the girl.
            var hardOne = new LevelId(Episode.Typhoon, Difficulty.Hard, 1);
            CaptureSharedSettingLevel(c, scenarios, Shot, hardOne, "typhoon-h1", "back_for_toy", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, hardOne, "typhoon-h1-girl", "back_for_toy", StudentKind.Girl);

            // Typhoon Hard 2 on the coast (typhoon-h2-*): the still start with the waves, the swaying palm and the radio
            // at Lola's house, the climb with Dad up the path, the Safe ending at the Evacuation Center sign and the
            // three stops on the road, for the boy and the girl.
            var hardTwo = new LevelId(Episode.Typhoon, Difficulty.Hard, 2);
            CaptureSharedSettingLevel(c, scenarios, Shot, hardTwo, "typhoon-h2", "watch_waves", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, Shot, hardTwo, "typhoon-h2-girl", "watch_waves", StudentKind.Girl);

            CaptureTyphoonHardThree(c, scenarios, Shot);
            CaptureTyphoonHardFour(c, scenarios, Shot);
            CaptureTyphoonHardFive(c, scenarios, Shot);
            CaptureTyphoonHardSix(c, scenarios, Shot);
            CaptureTyphoonHardSeven(c, scenarios, Shot);

            // Flood comes last, so its cast never shows in an earlier shot.
            CaptureFloodNormalTwo(c, scenarios, Shot);
            CaptureFloodEasyOne(c, scenarios, Shot);
            CaptureFloodNormalFive(c, scenarios, Shot);
            CaptureFloodHardOne(c, scenarios, Shot);
            CaptureFloodNormalFour(c, scenarios, Shot);
            CaptureFloodHardTwo(c, scenarios, Shot);
            CaptureFloodHardThree(c, scenarios, Shot);
            CaptureFloodHardFour(c, scenarios, Shot);
            CaptureFloodHardFiveAndSix(c, scenarios, Shot);
            CaptureFloodNormalOne(c, scenarios, Shot);
            CaptureFloodNormalThree(c, scenarios, Shot);
            CaptureFloodHardSeven(c, scenarios, Shot);
            CaptureFloodEasyTwoAndThree(c, scenarios, Shot);
        }

        // Flood Easy 2 on the street (flood-e2-*) and Flood Easy 3 in the yard (flood-e3-*): daylight Levels with no Rain,
        // no Dark Sky and no Floodwater, for the boy and the girl. Easy 2: the start with the wrapper in hand, the Action
        // Bar, the walk to the bin, the reach over the slot, the wrapper's top two rows in the slot, the Safe ending and the
        // canal stop. Easy 3: the start, the Action Bar, the crouch at the can, the can tipped, Dad kneeling with the tire
        // on its edge, the Safe ending and the Leave it stop.
        static void CaptureFloodEasyTwoAndThree(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            foreach (var (number, stopKey) in new[] { (2, "throw_canal"), (3, "leave_water") })
            {
                var level = new LevelId(Episode.Flood, Difficulty.Easy, number);
                foreach (var (kind, prefix) in new[]
                {
                    (StudentKind.Boy, "flood-e" + number), (StudentKind.Girl, "flood-e" + number + "-girl"),
                })
                {
                    StartStudentLevel(c, scenarios, level, kind);
                    c.ActiveSetting.student.ShowFrame(StudentPose.Idle, 0);
                    shot(prefix + "-start", Array.Empty<ScreenPanel>());
                    CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, stopKey, kind);
                }
            }
        }

        // Flood Normal 3 in the kitchen (flood-n3-*): the window Rain in and the surprised Student, the Action Bar, the reach
        // toward the jug and the cup, the Safe ending beside the counter, and the rain-drum and tap stops, then the tap stop
        // under its Feedback with its own heading, "Pick boiled water", for the boy and the girl. Nobody is shown drinking.
        static void CaptureFloodNormalThree(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Normal, 3);
            foreach (var (kind, prefix) in new[] { (StudentKind.Boy, "flood-n3"), (StudentKind.Girl, "flood-n3-girl") })
            {
                var s = StartStudentLevel(c, scenarios, level, kind);
                c.ActiveSetting.ActiveFlood.ShowAt(2f);
                c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "drink_drum", kind);

                // The tap stop under its Feedback. The Feedback panel's state is put back after the shot.
                var setting = c.ActiveSetting;
                var student = setting.student;
                var tap = Array.Find(s.choices, choice => choice.action == "drink_tap");
                var act = setting.ActOutFor("drink_tap");
                student.PlaceAt(act.StopX(setting.StartX), act.steps[0].y);
                student.Face(true);
                student.ShowFrame(act.stopPose, 0);
                setting.PositionReaction(act);
                student.bubble.Say(UIStrings.ReactionWait);
                var banner = c.feedbackBanner.sprite;
                var heading = c.feedbackHeading.text;
                var text = c.feedbackText.text;
                var tryAgain = c.tryAgainButton.gameObject.activeSelf;
                var finish = c.finishButton.gameObject.activeSelf;
                c.feedbackBanner.sprite = c.unsafeBanner;
                c.feedbackHeading.text = tap.heading;
                c.feedbackText.text = tap.feedback;
                c.tryAgainButton.gameObject.SetActive(true);
                c.finishButton.gameObject.SetActive(false);
                shot(prefix + "-tap-feedback", new[] { c.dimmer, c.feedbackPanel });
                c.feedbackBanner.sprite = banner;
                c.feedbackHeading.text = heading;
                c.feedbackText.text = text;
                c.tryAgainButton.gameObject.SetActive(tryAgain);
                c.finishButton.gameObject.SetActive(finish);
                student.bubble.Hide();
                student.PlaceAt(setting.StartX, setting.StartY);
                student.Face(false);
            }
        }

        // Flood Hard 7 on the street (flood-h7-*): an "after" Level with the leftover still Floodwater (its slipper in it)
        // and the mud on the road from the first frame, no Rain and no Dark Sky, and Mom at the front door. The start, the
        // Action Bar, the walk past the cart, standing with Mom, the Safe ending, and the See, mud and water stops, for the
        // boy and the girl.
        static void CaptureFloodHardSeven(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Hard, 7);
            foreach (var (kind, prefix) in new[] { (StudentKind.Boy, "flood-h7"), (StudentKind.Girl, "flood-h7-girl") })
            {
                StartStudentLevel(c, scenarios, level, kind);
                c.ActiveSetting.ActiveFlood.ShowAt(2f);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "see_flooded", kind);
            }
        }

        // Flood Normal 1 in the yard (flood-n1-*): heavy Rain, the Dark Sky and the still Floodwater with the ball in, the
        // surprised Student, the Action Bar, the call to Mom with the line, Mom walking in from the left, the Safe ending
        // beside her and the Wade and Splash stops on the grass, for the boy and the girl.
        static void CaptureFloodNormalOne(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Normal, 1);
            foreach (var (kind, prefix) in new[] { (StudentKind.Boy, "flood-n1"), (StudentKind.Girl, "flood-n1-girl") })
            {
                StartStudentLevel(c, scenarios, level, kind);
                c.ActiveSetting.ActiveFlood.ShowAt(2f);
                c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "wade_ball", kind);
            }
        }

        // Flood Hard 5 and Hard 6 in home_after (flood-h5-*, flood-h6-*): "after" Levels with the mud by the door from the
        // first frame, no Rain, no Dark Sky and no Floodwater. Hard 5: the start, the Action Bar, the crouch and lift, the
        // carry to Mom, the reach with the line, Mom holding the bread, the Safe ending, and the Eat, Wipe and Cat stops.
        // Hard 6: the start, the Action Bar, the walk to Mom, sitting beside her, the Safe ending, and the TV, Fan and Switch
        // stops, with the TV off throughout. For the boy and the girl.
        static void CaptureFloodHardFiveAndSix(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            foreach (var (number, stopKey) in new[] { (5, "eat_bread"), (6, "tv_on") })
            {
                var level = new LevelId(Episode.Flood, Difficulty.Hard, number);
                foreach (var (kind, prefix) in new[]
                {
                    (StudentKind.Boy, "flood-h" + number), (StudentKind.Girl, "flood-h" + number + "-girl"),
                })
                {
                    StartStudentLevel(c, scenarios, level, kind);
                    shot(prefix + "-start", Array.Empty<ScreenPanel>());
                    CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, stopKey, kind);
                }
            }
        }

        // Flood Hard 4 at the evacuation area (flood-h4-*): no Rain, no Dark Sky and no Floodwater, the surprised Student
        // on the slab with Mom sitting on the mat, the Action Bar, the wash at the basin with the dipper in hand, the call
        // to Mom, the Safe ending beside her and the stops for wiping on the shirt, playing on and letting the feet dry,
        // for the boy and the girl.
        static void CaptureFloodHardFour(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Hard, 4);
            foreach (var (kind, prefix) in new[] { (StudentKind.Boy, "flood-h4"), (StudentKind.Girl, "flood-h4-girl") })
            {
                StartStudentLevel(c, scenarios, level, kind);
                c.ActiveSetting.ActiveFlood.ShowAt(0f);
                c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "wipe_shirt", kind);
            }
        }

        // Flood Hard 3 on the creek (flood-h3-*): the creek runs at its full extent from the first frame, with no Rain and
        // no Dark Sky, the surprised Student on the dirt path with Mom up the path, the Action Bar, the walk home to Mom,
        // the Safe ending and the stops for swimming, fishing and throwing stones, for the boy and the girl.
        static void CaptureFloodHardThree(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Hard, 3);
            foreach (var (kind, prefix) in new[] { (StudentKind.Boy, "flood-h3"), (StudentKind.Girl, "flood-h3-girl") })
            {
                StartStudentLevel(c, scenarios, level, kind);
                c.ActiveSetting.ActiveFlood.ShowAt(0f);
                c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "swim_creek", kind);
            }
        }

        // Flood Hard 2 on the storm street (flood-h2-*): the Rain, the Dark Sky and the moving water with the flooded
        // bridge fading in, the surprised Student beside Dad, the Action Bar, the walk east with Dad, the Safe ending by
        // the route sign and the stops for crossing, the bridge and wading barefoot, for the boy and the girl.
        static void CaptureFloodHardTwo(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Hard, 2);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var flood = c.ActiveSetting.ActiveFlood;
            var student = c.ActiveSetting.student;
            flood.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("flood-h2-fade", Array.Empty<ScreenPanel>());
            flood.ShowAt(2f);
            student.ShowFrame(StudentPose.Surprised, 0);
            shot("flood-h2-start", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-h2", "cross_water", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-h2-girl", "cross_water", StudentKind.Girl);
        }

        // Flood Normal 4 in the schoolyard (flood-n4-*): the Rain, the Dark Sky and the moving water fading in, the
        // Teacher's Orange warning, the surprised Student, the Action Bar, the wait under the roof, the Safe ending at the
        // doorway and both stops before the flooded exit, for the boy and the girl.
        static void CaptureFloodNormalFour(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Normal, 4);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var flood = c.ActiveSetting.ActiveFlood;
            var student = c.ActiveSetting.student;
            flood.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("flood-n4-fade", Array.Empty<ScreenPanel>());
            flood.ShowAt(2f);
            flood.warner.bubble.Say(flood.warning);
            shot("flood-n4-warning", Array.Empty<ScreenPanel>());
            flood.warner.bubble.Hide();
            student.ShowFrame(StudentPose.Surprised, 0);
            shot("flood-n4-start", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n4", "cross_water", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n4-girl", "cross_water", StudentKind.Girl);
        }

        // Flood Hard 1 in the home (flood-h1-*): the still start with the TV's Red Rainfall Warning and the high water in
        // the window, the Action Bar, the Safe ending with Mom and Dad by the door, and the three stops.
        static void CaptureFloodHardOne(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Hard, 1);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-h1", "wait_for_water", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-h1-girl", "wait_for_water", StudentKind.Girl);
        }

        // Flood Easy 1 in the home (flood-e1-*): the still start with Rain in the window, the pick-up, the carry, the
        // reach to the high shelf, the Safe ending with the bag and workbook up, and the stop toward the sofa.
        static void CaptureFloodEasyOne(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Easy, 1);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-e1", "bag_floor", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-e1-girl", "bag_floor", StudentKind.Girl);
        }

        // Flood Normal 5 in the home (flood-n5-*): the Rain fading in, the surprised Student, the Action Bar, the bag going
        // up on the way to Mom, sitting beside her, the Safe ending and both stops before the closed door.
        static void CaptureFloodNormalFive(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Normal, 5);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var flood = c.ActiveSetting.ActiveFlood;
            flood.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("flood-n5-fade", Array.Empty<ScreenPanel>());
            flood.ShowAt(2f);
            c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
            shot("flood-n5-start", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n5", "go_riverbank", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n5-girl", "go_riverbank", StudentKind.Girl);
        }

        // Flood Normal 2 in the home (flood-n2-*): the seep spreading as it fades in, the surprised Student, the Action
        // Bar, the call to Dad, Dad at the switch box, the Safe ending and both stops, for the boy and the girl.
        static void CaptureFloodNormalTwo(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Flood, Difficulty.Normal, 2);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var flood = c.ActiveSetting.ActiveFlood;
            flood.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("flood-n2-fade", Array.Empty<ScreenPanel>());
            flood.ShowAt(2f);
            c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
            shot("flood-n2-start", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n2", "unplug_fan", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "flood-n2-girl", "unplug_fan", StudentKind.Girl);
        }

        // Typhoon Hard 6 on the storm street after the typhoon (typhoon-h6-*): the still start with the fallen wire, the
        // branch, the puddle, the stick, Dad and the Tanod, then the Action Bar, the step back from the wire, the call to
        // Dad, Dad's 911 call on his phone, the Safe ending and the three stops, for the boy and the girl.
        static void CaptureTyphoonHardSix(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Hard, 6);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h6", "poke_stick", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h6-girl", "poke_stick", StudentKind.Girl);
        }

        // Typhoon Hard 7 in the yard after the typhoon (typhoon-h7-*): the still start with the broken shed, the roof
        // sheet, the glass, the broom, Mom and Dad, then the Action Bar, the Student with Mom, Dad walking to the shed,
        // Dad kneeling to check it, the Safe ending and the three stops, for the boy and the girl.
        static void CaptureTyphoonHardSeven(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Hard, 7);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h7", "roof_sheet", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h7-girl", "roof_sheet", StudentKind.Girl);
        }

        // Typhoon Hard 5 in the evacuation area (typhoon-h5-*): the still start with the Dark Sky, Mom on the mat and the
        // leaving family, then the Action Bar, the Student sitting beside Mom, the Tanod halfway in, his all-clear through
        // the megaphone, the Safe ending and the three stops on the court, for the boy and the girl.
        static void CaptureTyphoonHardFive(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Hard, 5);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var tanod = Array.Find(c.ActiveSetting.ActiveTyphoon.GetComponentsInChildren<GrownUpActor>(true),
                g => g.kind == GrownUpKind.Tanod);

            // The Tanod is not one of the Level's Grown-ups, so put him out of sight again before each stop.
            void HideTanodAtStops(bool safe)
            {
                if (safe) return;
                tanod.PlaceAtStart();
                tanod.SetVisible(false);
            }
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h5", "follow_neighbors", StudentKind.Boy, HideTanodAtStops);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h5-girl", "follow_neighbors", StudentKind.Girl,
                HideTanodAtStops);
            HideTanodAtStops(false);
        }

        // Typhoon Hard 3 at night (typhoon-h3-*): the storm fading in at the night window with the shelf and Mom
        // sitting, then the Action Bar, the reach up to the shelf, the flashlight turned on, the carry to Mom on the
        // walk grip, the Safe ending beside Mom and the three stops, for the boy and the girl.
        static void CaptureTyphoonHardThree(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Hard, 3);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            c.ActiveSetting.ActiveTyphoon.layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-h3-fade", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h3", "light_candle", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h3-girl", "light_candle", StudentKind.Girl);
        }

        // Typhoon Hard 4 in the home (typhoon-h4-*): the storm fading in at the window with the radio playing and Mom
        // on the sofa, the full storm, then the Action Bar in the calm with the bike in the yard, the radio's line, the
        // storm coming back, the Safe ending by the radio in the storm and the three stops in the calm, for the boy and
        // the girl.
        static void CaptureTyphoonHardFour(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Hard, 4);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var layers = c.ActiveSetting.ActiveTyphoon.layers;
            layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-h4-fade", Array.Empty<ScreenPanel>());
            layers.ShowAt(2f);
            c.ActiveSetting.student.ShowFrame(StudentPose.Surprised, 0);
            shot("typhoon-h4-storm", Array.Empty<ScreenPanel>());
            c.ActiveSetting.student.ShowFrame(StudentPose.Idle, 0);
            layers.SetStorm(0.5f);
            shot("typhoon-h4-calming", Array.Empty<ScreenPanel>());

            // The Safe ending shows the storm back; the stops show the calm.
            void StormAtEnding(bool safe) => c.ActiveSetting.ActiveTyphoon.layers.SetStorm(safe ? 1f : 0f);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h4", "go_play", StudentKind.Boy, StormAtEnding);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-h4-girl", "go_play", StudentKind.Girl, StormAtEnding);
        }

        // Typhoon Normal 3 in the bedroom (typhoon-n3-*): the storm fading in at the closed window with no warning, both
        // rattle frames, then the Action Bar, the Safe ending beside Mom at the open bedroom door, and both stops short
        // of the window, for the boy and the girl.
        static void CaptureTyphoonNormalThree(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, 3);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var layers = c.ActiveSetting.ActiveTyphoon.layers;
            var mom = Array.Find(layers.transform.parent.GetComponentsInChildren<GrownUpActor>(true),
                g => g.kind == GrownUpKind.Mom);
            layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-n3-fade", Array.Empty<ScreenPanel>());
            // The rattle frames change every 0.12 seconds: 1.98 shows the first frame and 2.1 the second.
            layers.ShowAt(1.98f);
            shot("typhoon-n3-rattle-0", Array.Empty<ScreenPanel>());
            layers.ShowAt(2.1f);
            shot("typhoon-n3-rattle-1", Array.Empty<ScreenPanel>());

            // Mom is not one of the Level's Grown-ups, so hide her again before each stop.
            void HideMomAtStops(bool safe) { if (!safe) mom.SetVisible(false); }
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n3", "watch_window", StudentKind.Boy, HideMomAtStops);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n3-girl", "watch_window", StudentKind.Girl,
                HideMomAtStops);
        }

        // Typhoon Normal 2 in the home (typhoon-n2-*): the storm fading in at the window with SIGNAL NO. 2 on the TV
        // and the school bag in hand, the TV's warning bubble, then the Action Bar, the bag set down by the table, the
        // Student sitting at the table, the Safe ending writing in the module and both stops before the door, for the
        // boy and the girl.
        static void CaptureTyphoonNormalTwo(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, 2);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var student = c.ActiveSetting.student;
            var typhoon = c.ActiveSetting.ActiveTyphoon;

            typhoon.layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-n2-fade", Array.Empty<ScreenPanel>());
            typhoon.layers.ShowAt(2f);
            student.ShowFrame(StudentPose.Surprised, 0);
            typhoon.WarningBubble.Say(typhoon.warning);
            shot("typhoon-n2-warning", Array.Empty<ScreenPanel>());
            typhoon.WarningBubble.Hide();
            student.ShowFrame(StudentPose.Idle, 0);

            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n2", "walk_school", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n2-girl", "walk_school", StudentKind.Girl);
        }

        // Typhoon Normal 4 in the home (typhoon-n4-*): the storm fading in at the window over the mangoes on the grass
        // and the clothes on the line, with no warning, then the Action Bar, the Safe ending beside Mom and both stops
        // before the door, for the boy and the girl.
        static void CaptureTyphoonNormalFour(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, 4);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            c.ActiveSetting.ActiveTyphoon.layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-n4-fade", Array.Empty<ScreenPanel>());

            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n4", "pick_mangoes", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n4-girl", "pick_mangoes", StudentKind.Girl);
        }

        // Typhoon Normal 5 in the home (typhoon-n5-*): the storm fading in with the Tanod behind the wall, the Tanod
        // walking into the window, his megaphone warning, then the Action Bar, the call to Mom, the Go Bag pickup and
        // carry, the Safe ending and both stops, for the boy and the girl.
        static void CaptureTyphoonNormalFive(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, 5);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var student = c.ActiveSetting.student;
            var typhoon = c.ActiveSetting.ActiveTyphoon;
            var tanod = typhoon.warner;

            tanod.PlaceAt(typhoon.warnerFromX, tanod.startY);
            typhoon.layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-n5-fade", Array.Empty<ScreenPanel>());
            typhoon.layers.ShowAt(2f);
            // Halfway in: his front half shows through the glass, behind the mullion and the curtain.
            tanod.PlaceAt((typhoon.warnerFromX + tanod.startX) * 0.5f, tanod.startY);
            tanod.Face(false);
            tanod.Play(GrownUpPose.Walk);
            shot("typhoon-n5-tanod-walks", Array.Empty<ScreenPanel>());
            tanod.PlaceAtStart();
            student.ShowFrame(StudentPose.Surprised, 0);
            tanod.bubble.Say(typhoon.warning);
            shot("typhoon-n5-warning", Array.Empty<ScreenPanel>());
            tanod.bubble.Hide();
            student.ShowFrame(StudentPose.Idle, 0);

            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n5", "keep_playing", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n5-girl", "keep_playing", StudentKind.Girl);
        }

        // Fire Hard 7's Level Completed when it finishes Fire (fire-h7-completed-next-episode): Typhoon opens, and
        // Next Episode leads into it with the Typhoon emblem, because Typhoon has a Playable Level.
        static void CaptureFireHardSevenCompleted(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var progress = ProgressState.NewGame();
            for (var n = 1; n <= 6; n++) LevelCompletion.Record(progress, new LevelId(Episode.Fire, Difficulty.Hard, n), 3);
            var hardSeven = new LevelId(Episode.Fire, Difficulty.Hard, 7);
            var scenario = StartStudentLevel(c, scenarios, hardSeven, StudentKind.Boy);
            var result = LevelCompletion.Record(progress, hardSeven, 3, scenarios.Playable);
            var typhoon = UIStrings.EpisodeName(Episode.Typhoon);
            c.openedText.text = UIStrings.Opened(typhoon);
            c.openedRibbon.SetActive(result.Opened.Count > 0);
            c.SetCompletionNavigation(hardSeven, result.OffersNextEpisode, progress, scenarios.Playable);
            CompletedWithStudent(c, scenario, 3, LevelController.OpenedLine(typhoon, Episode.Typhoon, Difficulty.Easy, scenarios.Playable));
            shot("fire-h7-completed-next-episode", new[] { c.dimmer, c.completedPanel });
            c.nextEpisodeButton.gameObject.SetActive(false);
            c.completedBubble.Hide();
            c.openedRibbon.SetActive(false);
        }

        // Typhoon Normal 1 (typhoon-n1-*): the storm fading in at the window, the Teacher's warning, the Action
        // Bar, the Safe ending with Mom for the boy and the girl, both stops, the Feedback, Pause and Level
        // Completed. The layers show fixed frames from the same clock as the live Level.
        static void CaptureTyphoonNormalOne(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Typhoon, Difficulty.Normal, 1);
            var s = StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var setting = c.ActiveSetting;
            var student = setting.student;
            var typhoon = setting.ActiveTyphoon;
            var mom = Array.Find(typhoon.GetComponentsInChildren<GrownUpActor>(true), g => g.kind == GrownUpKind.Mom);

            typhoon.layers.ShowAt(TyphoonLayers.FadeSeconds * 0.5f);
            shot("typhoon-n1-fade", Array.Empty<ScreenPanel>());
            typhoon.layers.ShowAt(2f);
            student.ShowFrame(StudentPose.Surprised, 0);
            typhoon.warner.bubble.Say(typhoon.warning);
            shot("typhoon-n1-warning", Array.Empty<ScreenPanel>());
            typhoon.warner.bubble.Hide();
            student.ShowFrame(StudentPose.Idle, 0);

            // Mom is not one of the Level's Grown-ups, so hide her again before each stop.
            void HideMomAtStops(bool safe) { if (!safe) mom.SetVisible(false); }
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n1", "walk_home", StudentKind.Boy, HideMomAtStops);
            CaptureSharedSettingLevel(c, scenarios, shot, level, "typhoon-n1-girl", "walk_home", StudentKind.Girl, HideMomAtStops);
            shot("typhoon-n1-pause", new[] { c.actionBar.panel, c.dimmer, c.pausePanel });

            var gate = s.choices[ChoiceIndex(s, "wait_gate")];
            c.feedbackBanner.sprite = c.unsafeBanner;
            c.feedbackHeading.text = UIStrings.UnsafeHeading;
            c.feedbackText.text = gate.feedback;
            c.tryAgainButton.gameObject.SetActive(true);
            c.finishButton.gameObject.SetActive(false);
            shot("typhoon-n1-feedback", new[] { c.dimmer, c.feedbackPanel });

            CompletedWithStudent(c, s, 3, UIStrings.LevelCompletedHeadline("Niña"));
            shot("typhoon-n1-completed", new[] { c.dimmer, c.completedPanel });
            c.completedBubble.Hide();
        }

        // Fire Hard 5 in the mall food court (fire-h5-*): the Fire Bell ringing over light Smoke, then the
        // Choices, the stops and the Safe walk with Mom for the boy and the girl. The bell box shows its ringing
        // frame until the Safe ending, which is outside the mall.
        static void CaptureMallHard(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Fire, Difficulty.Hard, 5);
            StartStudentLevel(c, scenarios, level, StudentKind.Boy);
            var setting = c.ActiveSetting;
            var student = setting.student;
            var bell = setting.ActiveFire.bell;
            var bellImage = bell.GetComponent<UnityEngine.UI.Image>();
            setting.ActiveFire.layers.ShowAt(2f);

            bellImage.sprite = bell.frames[1];
            student.ShowFrame(StudentPose.Surprised, 0);
            setting.PositionReaction();
            student.bubble.Say(UIStrings.ReactionWhoa);
            shot("fire-h5-bell", Array.Empty<ScreenPanel>());
            student.bubble.Hide();
            student.ShowFrame(StudentPose.Idle, 0);

            foreach (var (prefix, kind) in new[] { ("fire-h5", StudentKind.Boy), ("fire-h5-girl", StudentKind.Girl) })
                CaptureSharedSettingLevel(c, scenarios, shot, level, prefix, "fire_elevator", kind,
                    safe => bellImage.sprite = bell.frames[safe ? 0 : 1]);
            bellImage.sprite = bell.frames[1];
            shot("fire-h5-pause", new[] { c.actionBar.panel, c.dimmer, c.pausePanel });
        }

        // Fire Easy 2's lit candle, the one prop whose pick-up and carry get their own shots.
        static bool IsCandle(GameObject target)
        {
            var prop = target.GetComponent<LevelProp>();
            return prop != null && prop.key == "candle";
        }

        static bool HoldsCandle(GrownUpActor who)
        {
            foreach (var prop in who.GetComponentsInChildren<LevelProp>())
                if (IsCandle(prop.gameObject)) return true;
            return false;
        }

        // Fire Easy 3 and Normal 4 in the kitchen (fire-e3-*, fire-n4-*): the Action Bar, the call to Mom,
        // the Student seeing the pan Flames, the lid on the pan, the Safe endings and every Unsafe stop, for both Students.
        static void CaptureKitchen(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var easy = new LevelId(Episode.Fire, Difficulty.Easy, 3);
            CaptureSharedSettingLevel(c, scenarios, shot, easy, "fire-e3", "move_pot", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, shot, easy, "fire-e3-boy", "move_pot", StudentKind.Boy);
            StartStudentLevel(c, scenarios, easy, StudentKind.Girl);
            var setting = c.ActiveSetting;
            var student = setting.student;
            student.Face(true);
            student.ShowFrame(StudentPose.Call, 0);
            setting.PositionReaction();
            student.bubble.Say(UIStrings.ActOutPot);
            shot("fire-e3-call", Array.Empty<ScreenPanel>());
            student.bubble.Hide();
            student.Face(false);

            var normal = new LevelId(Episode.Fire, Difficulty.Normal, 4);
            StartStudentLevel(c, scenarios, normal, StudentKind.Boy);
            setting = c.ActiveSetting;
            student = setting.student;
            var fire = setting.ActiveFire;
            fire.layers.ShowAt(2f);
            student.ShowFrame(StudentPose.Surprised, 0);
            setting.PositionReaction();
            student.bubble.Say(UIStrings.ReactionWhoa);
            shot("fire-n4-start", Array.Empty<ScreenPanel>());
            student.bubble.Hide();

            // Mom slides the lid over the pan: the pan Flames end under it.
            var lidStep = Array.Find(setting.ActOutFor("shout_out").steps, step => step.kind == ActOutStepKind.PropPlace);
            var lid = lidStep.target.GetComponent<LevelProp>();
            var flames = fire.layers.flames.GetComponent<LevelProp>();
            var lidStart = ((RectTransform)lid.transform).anchoredPosition;
            var cook = setting.ActiveGrownUps[0];
            cook.PlaceAt(295f, 20f);
            cook.Play(GrownUpPose.CoverPan);
            lid.Place(lidStep.place);
            flames.Hide();
            student.ShowFrame(StudentPose.Call, 0);
            setting.PositionReaction();
            student.bubble.Say(UIStrings.ShoutFire);
            shot("fire-n4-lid", Array.Empty<ScreenPanel>());
            student.bubble.Hide();
            lid.Place(lidStart);
            flames.Show();
            cook.PlaceAtStart();

            CaptureSharedSettingLevel(c, scenarios, shot, normal, "fire-n4", "water", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, normal, "fire-n4-girl", "carry_pan", StudentKind.Girl);
        }

        // Fire Normal 1 (fire-n1-*): the Fire Bell ringing, the Action Bar, the Safe ending at the door,
        // the bag stop and the desk stop, the desk Feedback, Pause and Level Completed.
        static void CaptureFireNormalOne(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var level = new LevelId(Episode.Fire, Difficulty.Normal, 1);
            var s = StartStudentLevel(c, scenarios, level, StudentKind.Girl);
            var setting = c.ActiveSetting;
            var student = setting.student;
            var bell = setting.ActiveFire.bell;
            var bellImage = bell.GetComponent<UnityEngine.UI.Image>();

            bellImage.sprite = bell.frames[1];
            student.ShowFrame(StudentPose.Surprised, 0);
            setting.PositionReaction();
            student.bubble.Say(UIStrings.ReactionWhoa);
            shot("fire-n1-bell", Array.Empty<ScreenPanel>());
            student.bubble.Hide();
            student.ShowFrame(StudentPose.Idle, 0);

            CaptureSharedSettingLevel(c, scenarios, shot, level, "fire-n1", "bag", StudentKind.Girl,
                safe => bellImage.sprite = bell.frames[safe ? 0 : 1]);
            bellImage.sprite = bell.frames[1];
            shot("fire-n1-pause", new[] { c.actionBar.panel, c.dimmer, c.pausePanel });

            var desk = s.choices[ChoiceIndex(s, "desk")];
            c.feedbackBanner.sprite = c.unsafeBanner;
            c.feedbackHeading.text = UIStrings.UnsafeHeading;
            c.feedbackText.text = desk.feedback;
            c.tryAgainButton.gameObject.SetActive(true);
            c.finishButton.gameObject.SetActive(false);
            shot("fire-n1-feedback", new[] { c.dimmer, c.feedbackPanel });

            bellImage.sprite = bell.frames[0];
            CompletedWithStudent(c, s, 3, UIStrings.LevelCompletedHeadline("Niña"));
            shot("fire-n1-completed", new[] { c.dimmer, c.completedPanel });
            c.completedBubble.Hide();
        }

        static void CaptureHardCompletions(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            LevelId Hard(int n) => new LevelId(Episode.Earthquake, Difficulty.Hard, n);
            void Finish(ProgressState progress, int number, string name, PlayableLevels entryContent = null)
            {
                var id = Hard(number);
                var scenario = StartStudentLevel(c, scenarios, id, StudentKind.Boy);
                var result = LevelCompletion.Record(progress, id, 3, scenarios.Playable);
                var openedFire = result.Opened.Count > 0;
                var line = UIStrings.LevelCompletedHeadline("Niño");
                if (openedFire)
                {
                    var fire = UIStrings.EpisodeName(Episode.Fire);
                    c.openedText.text = UIStrings.Opened(fire);
                    // The existing Earthquake capture exercises the upcoming-Episode message.
                    // The Fire Easy capture uses the installed content to exercise its playable counterpart.
                    line = LevelController.OpenedLine(fire, Episode.Fire, Difficulty.Easy, entryContent ?? PlayableLevels.None);
                }
                c.openedRibbon.SetActive(openedFire);
                c.SetCompletionNavigation(id, result.OffersNextEpisode, progress, scenarios.Playable);
                CompletedWithStudent(c, scenario, 3, line);
                shot(name, new[] { c.dimmer, c.completedPanel });
            }

            var progress = ProgressState.NewGame();
            progress.Open(Episode.Earthquake, Difficulty.Hard);
            Finish(progress, 7, "58-hard7-early");
            for (var n = 2; n <= 6; n++) LevelCompletion.Record(progress, Hard(n), 3);
            Finish(progress, 1, "58-hard1-opens-fire");
            Finish(progress, 7, "58-hard7-replay");

            progress = ProgressState.NewGame();
            for (var n = 1; n <= 6; n++) LevelCompletion.Record(progress, Hard(n), 3);
            Finish(progress, 7, "58-level-completed-fire-open");
            var fireEntry = ProgressState.NewGame();
            for (var n = 1; n <= 6; n++) LevelCompletion.Record(fireEntry, Hard(n), 3);
            Finish(fireEntry, 7, "fire-e1-episode-open", scenarios.Playable);
            c.nextEpisodeButton.gameObject.SetActive(false);

            // Normal 5 is the last Normal Level: finishing it opens Hard and offers "Next: Hard".
            progress = ProgressState.NewGame();
            for (var n = 1; n <= 3; n++) LevelCompletion.Record(progress, new LevelId(Episode.Earthquake, Difficulty.Easy, n), 3);
            for (var n = 1; n <= 4; n++) LevelCompletion.Record(progress, new LevelId(Episode.Earthquake, Difficulty.Normal, n), 3);
            var normalFive = new LevelId(Episode.Earthquake, Difficulty.Normal, 5);
            var lastNormal = StartStudentLevel(c, scenarios, normalFive, StudentKind.Girl);
            var hardOpened = LevelCompletion.Record(progress, normalFive, 3);
            c.openedText.text = UIStrings.Opened(UIStrings.DifficultyName(Difficulty.Hard));
            c.openedRibbon.SetActive(hardOpened.Opened.Count > 0);
            c.SetCompletionNavigation(normalFive, hardOpened.OffersNextEpisode, progress, scenarios.Playable);
            CompletedWithStudent(c, lastNormal, 3, UIStrings.LevelCompletedHeadline("Niño"));
            shot("58-normal5-next-hard", new[] { c.dimmer, c.completedPanel });
            c.nextDifficultyButton.gameObject.SetActive(false);
            c.completedBubble.Hide();
            c.openedRibbon.SetActive(false);
        }

        static void CaptureHome(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            CaptureSharedSettingLevel(c, scenarios, shot, Difficulty.Normal, 2, "n2", "hidden", StudentKind.Boy);
            CaptureSharedSettingLevel(c, scenarios, shot, Difficulty.Normal, 3, "n3", "glass", StudentKind.Girl);
            CaptureSharedSettingLevel(c, scenarios, shot, Difficulty.Hard, 1, "h1", "meet_home", StudentKind.Boy);
        }

        // Capture the cast at the start and the last visible state of the chosen Act-outs.
        static void CaptureSharedSettingLevel(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot,
            Difficulty difficulty, int number, string prefix, string stopKey, StudentKind kind) =>
            CaptureSharedSettingLevel(c, scenarios, shot, new LevelId(Episode.Earthquake, difficulty, number), prefix, stopKey, kind);

        // beforeOutcome runs before each ending shot with true for the Safe ending, e.g. to rest the Fire Bell.
        static void CaptureSharedSettingLevel(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot,
            LevelId level, string prefix, string stopKey, StudentKind kind, Action<bool> beforeOutcome = null)
        {
            var difficulty = level.Difficulty;
            var number = level.Number;
            var s = PrepareLevel(c, scenarios, level);
            c.ShowSetting(ScenarioSettings.ActionArtKey(s.setting));
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });

            var setting = c.ActiveSetting;
            setting.PrepareStudentStart(s.level, kind);
            var student = setting.student;
            student.bubble.Hide();
            void SetWobblers(bool shaking)
            {
                if (setting.shaker == null) return;
                foreach (var wobbler in setting.shaker.wobblers)
                    wobbler.GetComponent<UnityEngine.UI.Image>().sprite = wobbler.frames[shaking ? 1 : 0];
            }
            var props = setting.ActiveProps;
            var places = Array.ConvertAll(props, p => ((RectTransform)p.transform).anchoredPosition);
            var visibility = Array.ConvertAll(props, p => p.gameObject.activeSelf);
            var sparks = Array.Find(props, prop => prop.key == "sparks");
            var sleeve = Array.Find(props, prop => prop.key == "sleeve_flame");
            // Fire Hard 6's roof plume shows a fixed frame (6 of 24). Fire Hard 7's Firefighter walks over first.
            var plume = Array.Find(props, prop => prop.key == "street_roof_smoke");
            var arrival = setting.ActiveArrival;
            if (plume != null) plume.image.sprite = plume.GetComponent<SpriteAnimator>().frames[6];

            setting.ActiveFire?.layers?.ShowAt(2f);
            setting.ActiveTyphoon?.layers?.ShowAt(2f);
            setting.ActiveFlood?.ShowAt(2f);
            // Typhoon Hard 4: the Action Bar shows in the calm of the eye of the storm.
            if (setting.ActiveTyphoon != null && setting.ActiveTyphoon.calmAfterActionBar)
                setting.ActiveTyphoon.layers.SetStorm(0f);
            if (arrival != null)
            {
                arrival.PlaceAt((setting.ArrivalFromX + arrival.startX) * 0.5f, arrival.startY);
                arrival.Face(setting.ArrivalFromX > arrival.startX);
                arrival.Play(GrownUpPose.Walk);
                shot(prefix + "-arrives", Array.Empty<ScreenPanel>());
                arrival.PlaceAtStart();
            }
            if (sparks != null || sleeve != null || plume != null)
            {
                if (sparks != null) sparks.image.sprite = sparks.GetComponent<SpriteAnimator>().frames[1];
                student.ShowFrame(StudentPose.Surprised, 0);
                setting.PositionReaction();
                student.bubble.Say(UIStrings.ReactionWhoa);
                shot(prefix + "-start", Array.Empty<ScreenPanel>());
                student.bubble.Hide();
                student.ShowFrame(setting.StartPose, 0);
            }
            SetWobblers(s.Shakes);
            shot(prefix + "-actionbar", new[] { c.actionBar.panel });
            if (sparks != null || sleeve != null || plume != null || arrival != null)
            {
                c.captionBody.text = UIStrings.HintLine(s.hint.text);
                c.FitCaption();
                shot(prefix + "-hint", new[] { c.actionBar.panel });
                c.captionBody.text = s.intro.text;
                c.FitCaption();
            }
            if (level.Episode == Episode.Earthquake && difficulty == Difficulty.Hard && number == 4)
                shot("h4-pause", new[] { c.actionBar.panel, c.dimmer, c.pausePanel });

            // Flood Easy 1 and Normal 5 put the school bag up high. Typhoon Hard 1 has its own stay_home on the storm street.
            bool FloodBagUp(ActOut act) => level.Episode == Episode.Flood && (act.key == "bag_up" || act.key == "stay_home");

            void Outcome(string suffix, ActOut act, bool safe)
            {
                var facingLeft = false;
                var x = setting.StartX;
                var y = setting.StartY;
                var capturedDadEntry = false;
                var last = act.LastStep(!safe);
                for (var i = 0; i <= last; i++)
                {
                    var step = act.steps[i];
                    // The Hard 6 aisle crosses the front leg at x 260. Render the walk at that point.
                    const float tableLegX = 260f;
                    if (act.key == "go_bag" && step.kind == ActOutStepKind.Walk && x > tableLegX && step.x <= tableLegX)
                    {
                        var fraction = Mathf.InverseLerp(x, step.x, tableLegX);
                        student.PlaceAt(tableLegX, Mathf.Lerp(y, step.y, fraction));
                        student.Face(true);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot("h6-table-crossing", Array.Empty<ScreenPanel>());
                    }
                    if (step.pose == StudentPose.WalkLow && step.kind == ActOutStepKind.Walk)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, y);
                        student.ShowFrame(StudentPose.WalkLow, 1);
                        var teacher = step.grownUp;
                        teacher.PlaceAt((teacher.startX + step.grownUpDestination.x) * 0.5f, 0f);
                        teacher.Play(GrownUpPose.Walk);
                        shot(prefix + "-walk-low", Array.Empty<ScreenPanel>());
                    }
                    if (step.pose == StudentPose.Crawl && step.kind == ActOutStepKind.Walk && Mathf.Approximately(step.y, y))
                    {
                        student.PlaceAt((x + step.x) * 0.5f, y);
                        student.Face(step.x < x);
                        student.ShowFrame(StudentPose.Crawl, 1);
                        shot(prefix + "-crawl", Array.Empty<ScreenPanel>());
                    }
                    if (step.kind == ActOutStepKind.StopDropRoll)
                    {
                        foreach (var (frame, name) in new[] { (0, "stand"), (1, "drop"), (3, "roll") })
                        {
                            student.ShowRollFrame(frame, x, step.x);
                            shot(prefix + "-" + name, Array.Empty<ScreenPanel>());
                        }
                    }
                    if (sleeve != null && step.kind == ActOutStepKind.Run)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, y);
                        student.Face(step.x < x);
                        student.ShowFrame(StudentPose.Walk, 0);
                        shot(prefix + "-run", Array.Empty<ScreenPanel>());
                    }
                    if (sleeve != null && step.kind == ActOutStepKind.Pose && step.pose == StudentPose.ReachUp)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(step.pose, 0);
                        shot(prefix + "-raise-arms", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Normal 5: halfway to the door with the Go Bag, while Mom walks to meet the Student there.
                    if (act.key == "tell_tanod" && step.kind == ActOutStepKind.CarryTo)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Carry, 1);
                        var meets = step.grownUp;
                        meets.PlaceAt((meets.X + step.grownUpDestination.x) * 0.5f, step.grownUpDestination.y);
                        meets.Face(true);
                        meets.Play(GrownUpPose.Walk);
                        shot(prefix + "-carry", Array.Empty<ScreenPanel>());
                    }
                    // Flood Easy 1 and Normal 5: halfway to the shelf with the bag.
                    if (FloodBagUp(act) && step.kind == ActOutStepKind.CarryTo && step.x == 146f)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, (y + step.y) * 0.5f);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Carry, 1);
                        shot(prefix + "-carry", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 1: on the way to the route sign, the Student walking with Mom behind the Tanod, at
                    // Batch 7's mid-walk places (the Student at x 302 and Mom at 331).
                    if (act.key == "evac_route" && step.kind == ActOutStepKind.Walk && step.grownUp != null)
                    {
                        student.PlaceAt(302f, step.y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Walk, 1);
                        var withMom = step.grownUp;
                        withMom.PlaceAt(331f, step.grownUpDestination.y);
                        withMom.Face(false);
                        withMom.Play(GrownUpPose.Walk);
                        shot(prefix + "-walk", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 2: climbing the path with Dad, at Batch 8's climb point (the Student at (320,203)
                    // and Dad at (342,190)).
                    if (act.key == "evac_center" && step.kind == ActOutStepKind.Walk && step.grownUp != null && i == 1)
                    {
                        student.PlaceAt(step.x, step.y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Walk, 1);
                        var climbing = step.grownUp;
                        climbing.PlaceAt(step.grownUpDestination.x, step.grownUpDestination.y);
                        climbing.Face(false);
                        climbing.Play(GrownUpPose.Walk);
                        shot(prefix + "-walk", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 3: reaching up to the shelf, the flashlight turned on, and halfway to Mom carrying it
                    // on the walk grip.
                    if (act.key == "flashlight_on" && step.kind == ActOutStepKind.Pose &&
                        (step.pose == StudentPose.ReachUp || step.pose == StudentPose.Flashlight))
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(step.pose, 0);
                        shot(prefix + (step.pose == StudentPose.ReachUp ? "-reachup" : "-flashlight-on"), Array.Empty<ScreenPanel>());
                    }
                    if (act.key == "flashlight_on" && step.kind == ActOutStepKind.Walk && x == 267f && step.x < x)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, step.y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot(prefix + "-carry", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 4: the radio says its line in the calm, then the storm comes back over the window.
                    var thing = step.kind == ActOutStepKind.Say && step.grownUp == null && step.target != null
                        ? step.target.GetComponent<SpeechBubble>() : null;
                    if (thing != null)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Idle, 0);
                        thing.Say(step.line);
                        shot(prefix + "-radio", Array.Empty<ScreenPanel>());
                        thing.Hide();
                    }
                    // Typhoon Hard 6: halfway through the step back from the wire, before the walk on to Dad.
                    if (act.key == "tell_dad_wire" && step.kind == ActOutStepKind.Walk && i == 1)
                    {
                        student.PlaceAt(x, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot(prefix + "-step-back", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 6: "Dad, a wire!" by Dad, then Dad's 911 call on his phone.
                    if (step.kind == ActOutStepKind.Say && step.line == UIStrings.ActOutDadWire)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Call, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(prefix + "-call-dad", Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    if (act.key == "tell_dad_wire" && step.kind == ActOutStepKind.GrownUp &&
                        step.grownUpAction == GrownUpAction.Pose && step.grownUpPose == GrownUpPose.Phone)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Call, 0);
                        step.grownUp.Play(GrownUpPose.Phone);
                        shot(prefix + "-dad-phone", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 7: the Student with Mom, Dad halfway to (249,208), then Dad kneeling by the shed.
                    if (act.key == "stay_mom" && step.kind == ActOutStepKind.GrownUp && step.grownUpAction == GrownUpAction.Walk
                        && Mathf.Approximately(step.grownUp.X, step.grownUp.startX))
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Idle, 0);
                        shot(prefix + "-with-mom", Array.Empty<ScreenPanel>());
                        step.grownUp.PlaceAt((step.grownUp.X + step.x) * 0.5f, step.y);
                        step.grownUp.Face(false);
                        step.grownUp.Play(GrownUpPose.Walk);
                        shot(prefix + "-dad-walks", Array.Empty<ScreenPanel>());
                    }
                    if (act.key == "stay_mom" && step.kind == ActOutStepKind.GrownUp &&
                        step.grownUpAction == GrownUpAction.Pose && step.grownUpPose == GrownUpPose.Kneel)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Idle, 0);
                        step.grownUp.Play(GrownUpPose.Kneel);
                        shot(prefix + "-dad-checks", Array.Empty<ScreenPanel>());
                    }
                    // Flood Normal 2: the reach toward the plug and the crouch toward the water, on dry floor.
                    if ((act.key == "unplug_fan" || act.key == "wipe_water") && step.kind == ActOutStepKind.Pose)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(step.pose, 0);
                        shot(prefix + (act.key == "unplug_fan" ? "-reach" : "-crouch"), Array.Empty<ScreenPanel>());
                    }
                    // Flood Normal 3: the reach toward the covered jug and the cup on the counter, facing left. Nobody
                    // drinks: the jug and the cup stay where they are.
                    if (level.Episode == Episode.Flood && act.key == "drink_boiled" && step.kind == ActOutStepKind.Pose
                        && step.pose == StudentPose.Reach)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Reach, 0);
                        shot(prefix + "-reach", Array.Empty<ScreenPanel>());
                    }
                    // Flood Hard 4: pouring clean water over the feet at the basin, the stored dipper hidden in the hand.
                    if (level.Episode == Episode.Flood && act.key == "wash_feet" && step.kind == ActOutStepKind.Pose
                        && step.pose == StudentPose.Wash)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Wash, 0);
                        shot(prefix + "-wash", Array.Empty<ScreenPanel>());
                    }
                    // Flood Hard 5: crouching by the bread as it is lifted, then carrying it toward Mom at (339,232).
                    if (level.Episode == Episode.Flood && act.key == "give_bread" && step.kind == ActOutStepKind.Wait)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Crouch, 0);
                        shot(prefix + "-crouch", Array.Empty<ScreenPanel>());
                    }
                    if (level.Episode == Episode.Flood && act.key == "give_bread" && step.kind == ActOutStepKind.CarryTo
                        && step.x == 339f)
                    {
                        student.PlaceAt(step.x, step.y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Carry, 1);
                        shot(prefix + "-carry", Array.Empty<ScreenPanel>());
                    }
                    // Flood Hard 5: the reach to Mom with the line, then Mom holding the bread.
                    if (level.Episode == Episode.Flood && act.key == "give_bread" && step.kind == ActOutStepKind.Say)
                    {
                        student.PlaceAt(x, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Reach, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(prefix + "-call", Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    if (level.Episode == Episode.Flood && act.key == "give_bread" && step.kind == ActOutStepKind.PropPlace
                        && i == act.steps.Length - 4)
                    {
                        step.target.GetComponent<LevelProp>().Place(step.place);
                        student.PlaceAt(x, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Reach, 0);
                        shot(prefix + "-mom-holds", Array.Empty<ScreenPanel>());
                    }
                    // Flood Hard 7: walking past the cart on its left, at (181,190), then standing with Mom at the door
                    // before the ending.
                    if (level.Episode == Episode.Flood && act.key == "stay_home_mom" && step.kind == ActOutStepKind.Walk && i == 1)
                    {
                        student.PlaceAt(step.x, step.y);
                        student.Face(step.x < x);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot(prefix + "-walk-cart", Array.Empty<ScreenPanel>());
                    }
                    if (level.Episode == Episode.Flood && act.key == "stay_home_mom" && step.kind == ActOutStepKind.Pose
                        && step.pose == StudentPose.Idle)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Idle, 0);
                        shot(prefix + "-with-mom", Array.Empty<ScreenPanel>());
                    }
                    // Flood Hard 6: walking to Mom at (273,232).
                    if (level.Episode == Episode.Flood && act.key == "wait_electrician" && step.kind == ActOutStepKind.Walk && i == 0)
                    {
                        student.PlaceAt(step.x, step.y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot(prefix + "-walk", Array.Empty<ScreenPanel>());
                    }
                    // Flood Normal 4: the Student waits under the roof beside the Teacher, before turning to the front.
                    if (level.Episode == Episode.Flood && act.key == "wait_teacher" && step.kind == ActOutStepKind.Pose
                        && step.pose == StudentPose.Wait)
                    {
                        student.PlaceAt(x, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Wait, 0);
                        shot(prefix + "-under-roof", Array.Empty<ScreenPanel>());
                    }
                    if (step.kind == ActOutStepKind.StormReturns)
                    {
                        setting.ActiveTyphoon.layers.SetStorm(0.5f);
                        student.PlaceAt(x, y);
                        student.ShowFrame(StudentPose.Idle, 0);
                        shot(prefix + "-storm-returns", Array.Empty<ScreenPanel>());
                    }
                    // Flood Easy 2: halfway to (260,234) with the wrapper in hand.
                    if (level.Episode == Episode.Flood && act.key == "trash_bin" && step.kind == ActOutStepKind.Walk && i == 0)
                    {
                        student.PlaceAt((x + step.x) * 0.5f, (y + step.y) * 0.5f);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Walk, 1);
                        shot(prefix + "-walk", Array.Empty<ScreenPanel>());
                    }
                    // Flood Easy 2: the reach over the slot, the wrapper still in hand. Flood Easy 3: the crouch at the can,
                    // before it tips.
                    if (level.Episode == Episode.Flood && step.kind == ActOutStepKind.PropHide
                        && (act.key == "trash_bin" && step.target.name == "street_wrapper"
                            || act.key == "tip_water" && step.target.name == "yard_can_water"))
                    {
                        var reach = act.key == "trash_bin";
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(reach ? StudentPose.Reach : StudentPose.Crouch, 0);
                        shot(prefix + (reach ? "-reach" : "-crouch"), Array.Empty<ScreenPanel>());
                    }
                    if (step.Moves)
                    {
                        var carrying = step.kind == ActOutStepKind.Carry || step.kind == ActOutStepKind.CarryTo;
                        if (!carrying) facingLeft = false;
                        else if (step.x != x) facingLeft = step.x < x;
                        x = step.x;
                        if (step.kind != ActOutStepKind.Carry && step.kind != ActOutStepKind.StopDropRoll) y = step.y;
                    }
                    switch (step.kind)
                    {
                        case ActOutStepKind.Face:
                            facingLeft = step.faceLeft;
                            break;
                        case ActOutStepKind.StageActor:
                            step.Stage(student);
                            break;
                        case ActOutStepKind.Overlay:
                            step.target.SetActive(true);
                            break;
                        case ActOutStepKind.PropHide:
                            var hiddenProp = step.target.GetComponent<LevelProp>();
                            hiddenProp.Hide();
                            if (hiddenProp.key == "home_outlet_flames")
                                shot(prefix + "-flames-out", Array.Empty<ScreenPanel>());
                            if (hiddenProp.key == "home_fire_exit_door")
                                shot(prefix + "-door-closed", Array.Empty<ScreenPanel>());
                            break;
                        case ActOutStepKind.PropShow:
                            var shownProp = step.target.GetComponent<LevelProp>();
                            shownProp.Show();
                            // Typhoon Normal 2: crouching by the table as the school bag goes down on the floor.
                            if (act.key == "do_module" && shownProp.key == "typhoon_school_bag_floor")
                            {
                                student.PlaceAt(x, y);
                                student.Face(facingLeft);
                                student.ShowFrame(StudentPose.Crouch, 0);
                                shot(prefix + "-bag-down", Array.Empty<ScreenPanel>());
                            }
                            if (shownProp.key == "home_extinguisher_discharge")
                                shot(prefix + "-dad-extinguishes", Array.Empty<ScreenPanel>());
                            // Flood Easy 2: the wrapper's top two rows in the slot as it leaves the hand. Flood Easy 3: the can
                            // tipped by the crouching Student, then the tire on its edge by kneeling Dad.
                            if (level.Episode == Episode.Flood && (shownProp.key == "street_wrapper_slot"
                                || shownProp.key == "yard_can_tipped" || shownProp.key == "yard_tire_tipped"))
                            {
                                student.PlaceAt(x, y);
                                student.Face(false);
                                student.ShowFrame(shownProp.key == "street_wrapper_slot" ? StudentPose.Reach
                                    : shownProp.key == "yard_can_tipped" ? StudentPose.Crouch : StudentPose.Idle, 0);
                                shot(prefix + (shownProp.key == "street_wrapper_slot" ? "-release"
                                    : shownProp.key == "yard_can_tipped" ? "-can-tipped" : "-dad-tips"), Array.Empty<ScreenPanel>());
                            }
                            break;
                        case ActOutStepKind.PropPickUp:
                            step.target.GetComponent<LevelProp>().PickUp(step.PropHolder(student));
                            if (IsCandle(step.target)) shot(prefix + "-candle-pickup", Array.Empty<ScreenPanel>());
                            // Typhoon Easy 3, Easy 2 and Normal 5: crouching where the flashlight, the pail or the Go
                            // Bag lay, as it is picked up. Flood Easy 1 and Normal 5: crouching by the school bag.
                            if (act.key == "flashlight_bag" || act.key == "bring_inside" || act.key == "tell_tanod"
                                || FloodBagUp(act) && step.target.name == "flood_school_bag")
                            {
                                student.PlaceAt(x, y);
                                student.Face(facingLeft);
                                student.ShowFrame(StudentPose.Crouch, 0);
                                shot(prefix + "-pickup", Array.Empty<ScreenPanel>());
                            }
                            break;
                        case ActOutStepKind.PropPlace:
                            step.target.GetComponent<LevelProp>().Place(step.place);
                            // Flood Easy 1 and Normal 5: the bag and the workbook go onto the shelf in the frame the
                            // reach starts, so the reach-up shot shows them up.
                            if (FloodBagUp(act) && step.target.name == "flood_workbook")
                            {
                                student.PlaceAt(x, y);
                                student.Face(false);
                                student.ShowFrame(StudentPose.ReachUp, 0);
                                shot(prefix + "-reachup", Array.Empty<ScreenPanel>());
                            }
                            break;
                        case ActOutStepKind.Walk when step.grownUp != null:
                        case ActOutStepKind.CarryTo when step.grownUp != null:
                            step.grownUp.PlaceAt(step.grownUpDestination.x, step.grownUpDestination.y);
                            step.grownUp.Face(false);
                            step.grownUp.Play(GrownUpPose.Idle);
                            if (sparks != null && step.grownUp.kind == GrownUpKind.Mom)
                            {
                                student.PlaceAt(x, y);
                                student.Face(true);
                                student.ShowFrame(StudentPose.Walk, 0);
                                step.grownUp.Face(true);
                                step.grownUp.Play(GrownUpPose.Walk);
                                shot(prefix + "-door-exit", Array.Empty<ScreenPanel>());
                                step.grownUp.Face(false);
                                step.grownUp.Play(GrownUpPose.Idle);
                            }
                            break;
                        case ActOutStepKind.GrownUp when step.grownUpAction == GrownUpAction.Carry:
                            var carrier = step.grownUp;
                            carrier.Face(carrier.CarryFacesLeft(step.x));
                            carrier.Play(carrier.CarryPose);
                            // Typhoon Easy 2: Dad halfway to the house with the chair, the pail already set down.
                            if (act.key == "bring_inside")
                            {
                                carrier.PlaceAt((carrier.X + step.x) * 0.5f, step.y);
                                student.PlaceAt(x, y);
                                student.Face(facingLeft);
                                student.ShowFrame(StudentPose.Idle, 0);
                                shot(prefix + "-dad-carry", Array.Empty<ScreenPanel>());
                            }
                            // Show the candle walk halfway along its level leg, across the room.
                            if (HoldsCandle(carrier) && Mathf.Approximately(carrier.Y, step.y))
                            {
                                carrier.PlaceAt((carrier.X + step.x) * 0.5f, step.y);
                                shot(prefix + "-candle-carry", Array.Empty<ScreenPanel>());
                            }
                            carrier.PlaceAt(step.x, step.y);
                            break;
                        case ActOutStepKind.GrownUp when step.grownUpAction == GrownUpAction.Walk:
                            step.grownUp.PlaceAt(step.x, step.y);
                            step.grownUp.Face(false);
                            step.grownUp.Play(GrownUpPose.Idle);
                            if (sparks != null && step.grownUp.kind == GrownUpKind.Dad && !capturedDadEntry)
                            {
                                capturedDadEntry = true;
                                student.PlaceAt(x, y);
                                student.Face(facingLeft);
                                student.ShowFrame(StudentPose.Idle, 0);
                                shot(prefix + "-dad-arrives", Array.Empty<ScreenPanel>());
                            }
                            break;
                        case ActOutStepKind.GrownUp when step.grownUpAction == GrownUpAction.Turn:
                            step.grownUp.Face(step.faceLeft);
                            break;
                        case ActOutStepKind.GrownUp when step.grownUpAction == GrownUpAction.Pose:
                            step.grownUp.Play(step.grownUpPose);
                            if (step.grownUpPose == GrownUpPose.Phone && act.key != "tell_dad_wire")
                            {
                                student.ShowFrame(StudentPose.Idle, 0);
                                shot(prefix + (step.grownUp.kind == GrownUpKind.Dad ? "-dad-calls" : "-mom-calls"),
                                    Array.Empty<ScreenPanel>());
                            }
                            // Flood Normal 2: Dad at the switch box, the fan still running.
                            if (step.grownUpPose == GrownUpPose.TurnOffSwitch)
                            {
                                student.PlaceAt(x, y);
                                student.Face(facingLeft);
                                student.ShowFrame(StudentPose.Idle, 0);
                                shot(prefix + "-dad-switch", Array.Empty<ScreenPanel>());
                            }
                            if (step.grownUpPose == GrownUpPose.Kneel && step.grownUp.kind == GrownUpKind.Firefighter)
                            {
                                student.PlaceAt(x, y);
                                student.Face(true);
                                student.ShowFrame(StudentPose.Idle, 0);
                                shot(prefix + "-firefighter-kneels", Array.Empty<ScreenPanel>());
                            }
                            break;
                    }

                    if (step.kind == ActOutStepKind.GrownUp && step.grownUpAction == GrownUpAction.Pose &&
                        step.grownUpPose == GrownUpPose.OfferFlashlight)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Reach, 0);
                        shot(prefix + "-handoff", Array.Empty<ScreenPanel>());
                    }

                    if (step.kind == ActOutStepKind.Say && step.line == UIStrings.ActOutExitSign)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Idle, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(prefix + "-exit-sign", Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    if (step.kind == ActOutStepKind.Say &&
                        (step.line == UIStrings.ActOutHot || step.line == UIStrings.ActOutHelpHere))
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(step.line == UIStrings.ActOutHot ? StudentPose.FeelDoor : StudentPose.Signal, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(prefix + (step.line == UIStrings.ActOutHot ? "-hot" : "-signal"), Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    if (step.kind == ActOutStepKind.Say &&
                        (step.line == UIStrings.ActOutSparks || step.line == UIStrings.ActOutCall911
                         || step.line == UIStrings.ActOutTellMomTyphoon || step.line == UIStrings.ActOutTellMomTanod
                         || step.line == UIStrings.ActOutDadWater || step.line == UIStrings.ActOutMomFeetWet
                         || level.Episode == Episode.Flood && step.line == UIStrings.ActOutMomMyBall
                         || (act.key == "call_adult" && step.line == UIStrings.ActOutHelp)))
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Call, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(step.line == UIStrings.ActOutHelp ? "h5-doorway-call" : prefix + "-call", Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    if (step.kind == ActOutStepKind.Say && step.line == UIStrings.ActOutWeAreHere)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(StudentPose.Idle, 0);
                        setting.PositionReaction();
                        student.bubble.Say(step.line);
                        shot(prefix + "-greet", Array.Empty<ScreenPanel>());
                        student.bubble.Hide();
                    }
                    // A Grown-up's line in its own bubble: Dad's call and his "stay here", the Firefighter's wave.
                    if (step.kind == ActOutStepKind.Say && step.grownUp != null)
                    {
                        student.PlaceAt(x, y);
                        student.Face(facingLeft);
                        student.ShowFrame(step.grownUp.kind == GrownUpKind.Dad ? StudentPose.Call
                            : step.grownUp.kind == GrownUpKind.Tanod ? StudentPose.Sit : StudentPose.Idle, 0);
                        step.grownUp.bubble.Say(step.line);
                        var name = step.line == UIStrings.ActOutDadCallsFire ? "-dad-call-line"
                            : step.line == UIStrings.ActOutDadStayHere ? "-dad-stay-line"
                            : step.grownUp.kind == GrownUpKind.Tanod ? "-all-clear" : "-firefighter-line";
                        shot(prefix + name, Array.Empty<ScreenPanel>());
                        step.grownUp.bubble.Hide();
                    }
                    if (act.key == "call_adult" && step.kind == ActOutStepKind.GrownUp &&
                        step.grownUpAction == GrownUpAction.Walk && !capturedDadEntry)
                    {
                        capturedDadEntry = true;
                        step.grownUp.Play(GrownUpPose.Walk);
                        shot("h5-dad-entry", Array.Empty<ScreenPanel>());
                    }

                    // Flood Normal 1: Mom walks in from the left, halfway from (20,226) to (89,226), while the Student waits
                    // facing her after the call. The step above has already put her at (89,226), so she stands idle there
                    // again after the shot.
                    if (level.Episode == Episode.Flood && act.key == "leave_ball" && step.kind == ActOutStepKind.GrownUp
                        && step.grownUpAction == GrownUpAction.Walk && step.x == 89f)
                    {
                        student.PlaceAt(x, y);
                        student.Face(true);
                        student.ShowFrame(StudentPose.Idle, 0);
                        step.grownUp.PlaceAt((act.steps[i - 1].x + step.x) * 0.5f, step.y);
                        step.grownUp.Face(false);
                        step.grownUp.Play(GrownUpPose.Walk);
                        shot(prefix + "-mom-walks", Array.Empty<ScreenPanel>());
                        step.grownUp.PlaceAt(step.x, step.y);
                        step.grownUp.Play(GrownUpPose.Idle);
                    }

                    // Typhoon Normal 1: the Student sits at the desk and waits, then Mom comes in at the door. Typhoon
                    // Normal 2: the Student sits at the table before writing in the module. Flood Normal 5: the Student
                    // sits beside Mom once the bag is up.
                    if ((act.key == "stay_teacher" || act.key == "do_module" || act.key == "wait_tanod"
                         || FloodBagUp(act) || level.Episode == Episode.Flood && act.key == "wait_electrician")
                        && step.kind == ActOutStepKind.Pose
                        && step.pose == StudentPose.Sit)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Sit, 0);
                        shot(prefix + "-sit", Array.Empty<ScreenPanel>());
                    }
                    // Typhoon Hard 5: the Tanod halfway in from the open side, while the Student sits beside Mom.
                    if (act.key == "wait_tanod" && step.kind == ActOutStepKind.GrownUp &&
                        step.grownUpAction == GrownUpAction.Walk)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Sit, 0);
                        step.grownUp.PlaceAt((step.grownUp.X + step.x) * 0.5f, step.y);
                        step.grownUp.Face(true);
                        step.grownUp.Play(GrownUpPose.Walk);
                        shot(prefix + "-tanod-walks", Array.Empty<ScreenPanel>());
                    }
                    if (act.key == "stay_teacher" && step.kind == ActOutStepKind.GrownUp &&
                        step.grownUpAction == GrownUpAction.Walk)
                    {
                        step.grownUp.PlaceAt((step.grownUp.startX + step.x) * 0.5f, step.y);
                        step.grownUp.Play(GrownUpPose.Walk);
                        shot(prefix + "-mom-arrives", Array.Empty<ScreenPanel>());
                        step.grownUp.PlaceAt(step.x, step.y);
                        step.grownUp.Play(GrownUpPose.Idle);
                    }

                    // Hard 2's first step ends at the threshold exit. Its third ends at the shared turn.
                    if (safe && s.SafeChoice.action == "route_field" && (i == 0 || i == 2))
                    {
                        bool atCorner = i == 2;
                        student.PlaceAt(x, y);
                        student.Face(atCorner);
                        student.ShowFrame(atCorner ? StudentPose.Walk : StudentPose.Idle, 0);
                        if (atCorner)
                        {
                            step.grownUp.Face(true);
                            step.grownUp.Play(GrownUpPose.Walk);
                        }
                        shot(atCorner ? "h2-clear-corner" : "h2-door-exit", Array.Empty<ScreenPanel>());
                    }

                    // Hard 4's seventh step, (352, 230), is the first point on the pavement outside the exit,
                    // before the parking. The steps are the four stair points, then (305, 221), (317, 233) and it.
                    if (safe && s.SafeChoice.action == "stairs" && i == 6)
                    {
                        student.PlaceAt(x, y);
                        student.Face(false);
                        student.ShowFrame(StudentPose.Walk, 0);
                        shot("h4-exit", Array.Empty<ScreenPanel>());
                    }
                }

                student.PlaceAt(x, y);
                student.Face(facingLeft);
                student.ShowFrame(safe ? act.EndPose : act.stopPose, 0);
                setting.PositionReaction(act);
                var safeLine = s.phase == ScenarioPhases.Before ? UIStrings.ReactionReady : UIStrings.ReactionSafe;
                student.bubble.Say(safe ? safeLine : UIStrings.ReactionWait);
                SetWobblers(!safe && s.Shakes);
                beforeOutcome?.Invoke(safe);
                shot(prefix + suffix, Array.Empty<ScreenPanel>());

                if (act.FirstOverlay != null) act.FirstOverlay.SetActive(false);
                for (var i = 0; i < props.Length; i++)
                {
                    props[i].Place(places[i]);
                    if (!visibility[i]) props[i].Hide();
                }
                foreach (var grownUp in setting.ActiveGrownUps)
                {
                    grownUp.SetVisible(true);
                    grownUp.PlaceAtStart();
                }
                student.SetVisible(true);
                student.bubble.Hide();
            }

            Outcome("-safe", setting.ActOutFor(s.SafeChoice.action), true);
            Outcome(sparks != null ? "-water-stop" : sleeve != null ? "-run-stop"
                : s.SafeChoice.action == "evac_center" ? "-watch-stop"
                : s.SafeChoice.action == "flashlight_on" ? "-candle-stop"
                : s.SafeChoice.action == "listen_radio" ? "-play-stop"
                : s.SafeChoice.action == "wait_tanod" ? "-neighbors-stop"
                : s.SafeChoice.action == "tell_dad_wire" ? "-stick-stop"
                : s.SafeChoice.action == "stay_mom" ? "-sheet-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "wash_feet" ? "-shirt-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "give_bread" ? "-eat-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "wait_electrician" ? "-tv-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "leave_ball" ? "-wade-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "drink_boiled" ? "-drum-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "stay_home_mom" ? "-see-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "trash_bin" ? "-canal-stop"
                : level.Episode == Episode.Flood && s.SafeChoice.action == "tip_water" ? "-leave-stop" : "-stop",
                setting.ActOutFor(stopKey), false);
            if (sparks != null)
                Outcome("-pull-plugs-stop", setting.ActOutFor("pull_plugs"), false);
            if (s.SafeChoice.action == "call_adult")
                Outcome("-wait-stop", setting.ActOutFor("wait_for_mom"), false);
            if (s.SafeChoice.action == "stay_class")
                Outcome("-door-stop", setting.ActOutFor("back_bag"), false);
            if (s.SafeChoice.action == "stay_low")
                Outcome("-door-stop", setting.ActOutFor("hide_cr"), false);
            if (s.SafeChoice.action == "stay_teacher")
                Outcome("-gate-stop", setting.ActOutFor("wait_gate"), false);
            if (s.SafeChoice.action == "tell_tanod")
                Outcome("-window-stop", setting.ActOutFor("see_tanod"), false);
            if (s.SafeChoice.action == "do_module")
                Outcome("-rain-stop", setting.ActOutFor("play_rain"), false);
            if (s.SafeChoice.action == "tell_dad_water")
                Outcome("-wipe-stop", setting.ActOutFor("wipe_water"), false);
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "stay_home")
                Outcome("-bridge-stop", setting.ActOutFor("go_bridge"), false);
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "wait_teacher")
                Outcome("-wade-stop", setting.ActOutFor("shoes_off"), false);
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "high_road")
            {
                Outcome("-cross-stop", setting.ActOutFor("cross_water"), false);
                Outcome("-bridge-stop", setting.ActOutFor("flooded_bridge"), false);
                Outcome("-barefoot-stop", setting.ActOutFor("wade_barefoot"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "walk_home")
            {
                Outcome("-swim-stop", setting.ActOutFor("swim_creek"), false);
                Outcome("-fish-stop", setting.ActOutFor("fish_edge"), false);
                Outcome("-stones-stop", setting.ActOutFor("throw_stones"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "wash_feet")
            {
                Outcome("-play-stop", setting.ActOutFor("keep_playing"), false);
                Outcome("-dry-stop", setting.ActOutFor("let_dry"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "give_bread")
            {
                Outcome("-wipe-stop", setting.ActOutFor("wipe_bread"), false);
                Outcome("-cat-stop", setting.ActOutFor("feed_cat"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "wait_electrician")
            {
                Outcome("-fan-stop", setting.ActOutFor("plug_fan"), false);
                Outcome("-switch-stop", setting.ActOutFor("flip_switch"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "leave_ball")
                Outcome("-splash-stop", setting.ActOutFor("splash_water"), false);
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "drink_boiled")
                Outcome("-tap-stop", setting.ActOutFor("drink_tap"), false);
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "stay_home_mom")
            {
                Outcome("-mud-stop", setting.ActOutFor("play_mud"), false);
                Outcome("-water-stop", setting.ActOutFor("pick_things"), false);
            }
            if (level.Episode == Episode.Flood && s.SafeChoice.action == "leave_now")
            {
                Outcome("-toy-stop", setting.ActOutFor("back_for_toy"), false);
                Outcome("-game-stop", setting.ActOutFor("finish_game"), false);
            }
            if (s.SafeChoice.action == "stay_inside")
                Outcome("-clothes-stop", setting.ActOutFor("bring_clothes"), false);
            if (s.SafeChoice.action == "living_room")
                Outcome("-latch-stop", setting.ActOutFor("open_window"), false);
            if (s.SafeChoice.action == "evac_route")
            {
                Outcome("-ahead-stop", setting.ActOutFor("run_ahead"), false);
                Outcome("-stay-stop", setting.ActOutFor("stay_home"), false);
            }
            if (s.SafeChoice.action == "flashlight_on")
            {
                Outcome("-lights-stop", setting.ActOutFor("check_lights"), false);
                Outcome("-phone-stop", setting.ActOutFor("phone_games"), false);
            }
            if (s.SafeChoice.action == "listen_radio")
            {
                Outcome("-bike-stop", setting.ActOutFor("get_bike"), false);
                Outcome("-friend-stop", setting.ActOutFor("visit_friend"), false);
            }
            if (s.SafeChoice.action == "tell_dad_wire")
            {
                Outcome("-branch-stop", setting.ActOutFor("move_branch"), false);
                Outcome("-puddle-stop", setting.ActOutFor("puddle"), false);
            }
            if (s.SafeChoice.action == "stay_mom")
            {
                Outcome("-shed-stop", setting.ActOutFor("enter_shed"), false);
                Outcome("-glass-stop", setting.ActOutFor("sweep_glass"), false);
            }
            if (s.SafeChoice.action == "wait_tanod")
            {
                Outcome("-play-stop", setting.ActOutFor("run_play"), false);
                Outcome("-friend-stop", setting.ActOutFor("find_friend"), false);
            }
            if (s.SafeChoice.action == "evac_center")
            {
                Outcome("-swim-stop", setting.ActOutFor("swim"), false);
                Outcome("-shells-stop", setting.ActOutFor("shells"), false);
            }
            if (s.SafeChoice.action == "feel_door")
            {
                Outcome("-closet-stop", setting.ActOutFor("hide_closet"), false);
                Outcome("-bed-stop", setting.ActOutFor("wait_bed"), false);
            }
            if (s.SafeChoice.action == "block_signal")
            {
                Outcome("-door-stop", setting.ActOutFor("open_hot_door"), false);
                Outcome("-video-stop", setting.ActOutFor("take_video"), false);
            }
            if (s.SafeChoice.action == "crawl_low")
            {
                Outcome("-bed-stop", setting.ActOutFor("hide_bed"), false);
                Outcome("-toy-stop", setting.ActOutFor("get_toy"), false);
            }
            if (s.SafeChoice.action == "stop_drop_roll")
            {
                Outcome("-beat-hands-stop", setting.ActOutFor("beat_hands"), false);
                Outcome("-wave-arms-stop", setting.ActOutFor("wave_arms"), false);
            }
            if (s.SafeChoice.action == "line_up")
            {
                Outcome("-desk-stop", setting.ActOutFor("desk"), false);
                student.ShowFrame(StudentPose.Idle, 0);
                student.PlaceAt(setting.StartX, setting.StartY);
            }
            if (s.SafeChoice.action == "field")
                Outcome("-tree-stop", setting.ActOutFor("tree"), false);
            if (s.SafeChoice.action == "route_field")
            {
                Outcome("-tree-stop", setting.ActOutFor("route_tree"), false);
                Outcome("-later-stop", setting.ActOutFor("route_later"), false);
            }
            // Hard 7's court: the stop at the open side toward home, and the phone pose at the start.
            if (s.SafeChoice.action == "radio")
            {
                Outcome("-home-stop", setting.ActOutFor("go_home"), false);
                Outcome("-phone-stop", setting.ActOutFor("phone_all_day"), false);
            }
            // Fire Hard 5: the other two stops, then the walk down the stairs with Mom at the approved
            // mid-descent places, the Student at (179,190) and Mom one step ahead at (201,203).
            if (s.SafeChoice.action == "exit_stairs")
            {
                Outcome("-run-push-stop", setting.ActOutFor("fire_run_push"), false);
                Outcome("-toy-stop", setting.ActOutFor("back_toy"), false);
                var stairsView = Array.Find(props, prop => prop.key == "mall_fire_stairs");
                var mom = setting.ActiveGrownUps[0];
                stairsView.Show();
                const float floorY = 230f;
                student.PlaceAt(179f, floorY - 190f);
                student.Face(false);
                student.ShowFrame(StudentPose.Walk, 1);
                mom.PlaceAt(201f, floorY - 203f);
                mom.Face(false);
                mom.Play(GrownUpPose.Walk);
                shot(prefix + "-stairs", Array.Empty<ScreenPanel>());
                stairsView.Hide();
                mom.Play(GrownUpPose.Idle);
                mom.PlaceAtStart();
                student.PlaceAt(setting.StartX, setting.StartY);
                student.ShowFrame(StudentPose.Idle, 0);
            }
            // Fire Hard 6 and 7: the other two stops of each street Level.
            if (s.SafeChoice.action == "call_911")
            {
                Outcome("-film-stop", setting.ActOutFor("film_it"), false);
                Outcome("-run-inside-stop", setting.ActOutFor("run_inside"), false);
            }
            if (s.SafeChoice.action == "go_firefighter")
            {
                Outcome("-cat-stop", setting.ActOutFor("back_cat"), false);
                Outcome("-run-home-stop", setting.ActOutFor("run_home"), false);
            }
            if (s.SafeChoice.action == "stairs")
            {
                Outcome("-wall-stop", setting.ActOutFor("mall_wall"), false);
                Outcome("-elevator-stop", setting.ActOutFor("elevator"), false);

                // Try Again climbs back up the stairs facing left. The tread halfway up is at art row 210,
                // which is 20 art pixels above the floor line at row 230.
                student.PlaceAt(215f, 20f);
                student.Face(true);
                student.ShowFrame(StudentPose.Walk, 1);
                shot("h4-stair-return", Array.Empty<ScreenPanel>());
            }
            SetWobblers(false);
        }

        // Normal 1 in the bedroom (n1-*): the Action Bar, the box set down on the low shelf, and the stop
        // after the Student reaches up with the books.
        static void CaptureBedroom(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var s = PrepareLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Normal, 1));
            c.ShowSetting(ScenarioSettings.ActionArtKey(s.setting));
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });

            var setting = c.ActiveSetting;
            var student = setting.student;
            LevelProp Prop(string key) => Array.Find(setting.props, p => p.key == key);
            var box = Prop("box");
            var placed = Prop("box_placed");
            var books = Prop("books");
            // Shows Normal 1's own cast (the picture, the books and the boxes) and hides Fire Hard 1's.
            setting.PrepareStudentStart(s.level, StudentKind.Boy);
            student.bubble.Hide();

            void Stand(float x, StudentPose pose, bool faceLeft = false, int frame = 0)
            {
                student.PlaceAt(x);
                student.Face(faceLeft);
                student.ShowFrame(pose, frame);
            }

            Stand(setting.startX, setting.startPose);
            shot("n1-actionbar", new[] { c.actionBar.panel });

            var shelf = setting.ActOutFor(s.SafeChoice.action);
            box.gameObject.SetActive(false);
            placed.gameObject.SetActive(true);
            Stand(shelf.EndX(setting.startX), StudentPose.Idle);
            student.bubble.Say(UIStrings.ReactionReady);
            shot("n1-safe", Array.Empty<ScreenPanel>());
            placed.gameObject.SetActive(false);
            box.gameObject.SetActive(true);

            // An Unsafe stop that reaches up: the prop put where the Act-out puts it, the Student at the stop on
            // the given reach-up frame, with the Reaction when one is given. The prop goes back afterwards.
            void ReachUpStop(string name, LevelProp prop, string action, bool faceLeft, int frame, string reaction)
            {
                var actOut = setting.ActOutFor(action);
                var put = Array.Find(actOut.steps, step => step.kind == ActOutStepKind.PropPlace);
                var from = ((RectTransform)prop.transform).anchoredPosition;
                prop.Place(put.place);
                Stand(actOut.StopX(setting.startX), actOut.stopPose, faceLeft, frame);
                if (reaction != null) student.bubble.Say(reaction);
                shot(name, Array.Empty<ScreenPanel>());
                prop.Place(from);
                student.bubble.Hide();
            }
            ReachUpStop("n1-stop", books, "books_top", true, 0, UIStrings.ReactionWait);

            // The peak reach-up frame for both Students (C7): the picture held over the bed facing right
            // and the books held at the cabinet facing left (n1-picture-peak-*, n1-books-peak-*).
            foreach (var kind in new[] { StudentKind.Boy, StudentKind.Girl })
            {
                student.SetKind(kind);
                var suffix = "-" + kind.ToString().ToLowerInvariant();
                ReachUpStop("n1-picture-peak" + suffix, Prop("picture"), "picture", false, 1, null);
                ReachUpStop("n1-books-peak" + suffix, books, "books_top", true, 1, null);
            }
            student.SetKind(StudentKind.Boy);
        }

        // Easy 2 in the corridor (e2-*): the Action Bar, the last Safe step (cover at the inner wall) and
        // an Unsafe stop at the top of the stairs. The girl acts here, so both Students are seen in the shots.
        static void CaptureCorridor(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var s = PrepareLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Easy, 2));
            c.ShowSetting(ScenarioSettings.ActionArtKey(s.setting));
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });

            var setting = c.ActiveSetting;
            var student = setting.student;
            student.SetKind(StudentKind.Girl);
            student.bubble.Hide();

            void Stand(float x, StudentPose pose, bool faceLeft = false)
            {
                student.PlaceAt(x);
                student.Face(faceLeft);
                student.ShowFrame(pose, 0);
            }

            Stand(setting.startX, StudentPose.Idle);
            shot("e2-actionbar", new[] { c.actionBar.panel });

            var cover = setting.ActOutFor("cover");
            Stand(cover.EndX(setting.startX), cover.EndPose);
            student.bubble.Say(UIStrings.ReactionSafe);
            shot("e2-safe", new ScreenPanel[0]);

            var stairs = setting.ActOutFor("stairs");
            Stand(stairs.StopX(setting.startX), stairs.stopPose);
            student.bubble.Say(UIStrings.ReactionWait);
            shot("e2-stop", new ScreenPanel[0]);
            student.bubble.Hide();
        }

        // Easy 3 in the classroom after the shaking: the Action Bar, the exit and the stop under the desk.
        static void CaptureClassroomAfter(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var s = PrepareLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Easy, 3));
            c.ShowSetting(ScenarioSettings.ActionArtKey(s.setting));
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });

            var setting = c.ActiveSetting;
            var student = setting.student;
            var teacher = setting.grownUps[0];
            student.SetKind(StudentKind.Boy);
            student.PlaceAt(setting.startX, setting.startY);
            student.ShowFrame(setting.startPose, 0);
            student.bubble.Hide();
            teacher.PlaceAtStart();
            shot("e3-actionbar", new[] { c.actionBar.panel });

            var walk = setting.ActOutFor(s.SafeChoice.action);
            var exit = Array.Find(walk.steps, step => step.kind == ActOutStepKind.Walk && step.grownUp == teacher);
            teacher.PlaceAt(exit.grownUpDestination.x, exit.grownUpDestination.y);
            teacher.Play(GrownUpPose.Idle);
            student.PlaceAt(exit.x, exit.y);
            student.ShowFrame(walk.EndPose, 0);
            student.bubble.Say(UIStrings.ReactionSafe);
            shot("e3-safe", Array.Empty<ScreenPanel>());

            teacher.PlaceAtStart();
            var stay = setting.ActOutFor("stay");
            student.PlaceAt(stay.StopX(setting.startX), setting.startY);
            student.ShowFrame(stay.stopPose, 0);
            student.bubble.Say(UIStrings.ReactionWait);
            shot("e3-stop", Array.Empty<ScreenPanel>());
            student.bubble.Hide();

            var openedName = UIStrings.DifficultyName(Difficulty.Normal);
            c.openedText.text = UIStrings.Opened(openedName);
            c.openedRibbon.SetActive(true);
            Completed(c, s, 3);
            c.completedStudent.SetKind(StudentKind.Boy);
            c.completedStudent.ShowFrame(StudentPose.Happy, 0);
            c.completedBubble.Say(LevelController.OpenedLine(openedName, Episode.Earthquake, Difficulty.Normal, scenarios.Playable), -1f);
            shot("32-level-completed-normal-open", new[] { c.dimmer, c.completedPanel });
            c.completedBubble.Hide();
        }

        // Easy 1 in the Student flow (60-65, and the Feedback layout). Poses and spots come from the Setting group.
        static void CaptureStudentFlow(LevelController c, ScenarioLibrary scenarios, Action<string, ScreenPanel[]> shot)
        {
            var s = PrepareLevel(c, scenarios, new LevelId(Episode.Earthquake, Difficulty.Easy, 1));
            c.ShowSetting(ScenarioSettings.ActionArtKey(s.setting));
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });

            var setting = c.ActiveSetting;
            var student = setting.student;
            student.SetKind(StudentKind.Boy);
            student.bubble.Hide();
            foreach (var actOut in setting.actOuts)
                foreach (var step in actOut.steps)
                    if (step.kind == ActOutStepKind.Overlay && step.target != null) step.target.SetActive(false);

            void Stand(float x, StudentPose pose, bool faceLeft = false)
            {
                student.PlaceAt(x);
                student.Face(faceLeft);
                student.ShowFrame(pose, 0);
            }

            Stand(setting.startX, StudentPose.Idle);
            shot("60-pilot-start", new ScreenPanel[0]);

            Stand(setting.startX, StudentPose.Surprised);
            student.bubble.Say(UIStrings.ReactionWhoa);
            shot("61-pilot-shaking", new ScreenPanel[0]);

            Stand(setting.startX, StudentPose.Idle);
            student.bubble.Hide();
            shot("62-pilot-actionbar", new[] { c.actionBar.panel });

            var desk = setting.ActOutFor("desk");
            Stand(desk.EndX(setting.startX), desk.EndPose);
            desk.FirstOverlay.SetActive(true);
            student.bubble.Say(UIStrings.ReactionSafe);
            shot("63-pilot-duck", new ScreenPanel[0]);
            desk.FirstOverlay.SetActive(false);

            var door = setting.ActOutFor("door");
            Stand(door.StopX(setting.startX), door.stopPose);
            student.bubble.Say(UIStrings.ReactionWait);
            shot("64-pilot-wait", new ScreenPanel[0]);
            student.bubble.Hide();

            var unsafeChoice = s.choices[ChoiceIndex(s, "run")];
            c.feedbackBanner.sprite = c.unsafeBanner;
            c.feedbackHeading.text = string.IsNullOrEmpty(unsafeChoice.heading) ? UIStrings.UnsafeHeading : unsafeChoice.heading;
            c.feedbackText.text = unsafeChoice.feedback;
            c.tryAgainButton.gameObject.SetActive(true);
            c.finishButton.gameObject.SetActive(false);
            shot("67-pilot-feedback", new[] { c.dimmer, c.feedbackPanel });

            c.safeChoiceText.text = UIStrings.SafeChoiceLine(s.SafeChoice.label);
            c.lessonText.text = s.lesson.text;
            c.stars.ShowInstant(3);
            c.completedStudent.SetKind(StudentKind.Boy);
            c.completedStudent.ShowFrame(StudentPose.Happy, 0);
            c.completedBubble.Say(UIStrings.LevelCompletedHeadline("Niño"), -1f);
            shot("65-pilot-completed", new[] { c.dimmer, c.completedPanel });
            c.completedBubble.Hide();
        }

        static void Completed(LevelController c, Scenario scenario, int stars)
        {
            var safe = scenario.SafeChoice;
            c.safeChoiceText.text = UIStrings.SafeChoiceLine(safe.label);
            c.lessonText.text = scenario.lesson.text;
            c.stars.ShowInstant(stars);
        }

        static Scenario PrepareLevel(LevelController c, ScenarioLibrary scenarios, LevelId level)
        {
            if (!scenarios.TryGet(level, out var scenario))
                throw new InvalidOperationException($"Cannot capture Level screenshots. '{level.Key}' has no Playable Level.");
            c.ShowSetting(ScenarioSettings.ActionArtKey(scenario.setting));
            c.SetLevelLabels(level);
            return scenario;
        }

        // A Level at its start in the Student flow: the Caption, the Action Bar and the Student in place.
        static Scenario StartStudentLevel(LevelController c, ScenarioLibrary scenarios, LevelId level, StudentKind kind)
        {
            var s = PrepareLevel(c, scenarios, level);
            c.UseStudentLayout();
            c.captionGoal.text = s.goal.text;
            c.captionBody.text = s.intro.text;
            c.FitCaption();
            c.actionBar.Setup(s, _ => { });
            c.ActiveSetting.PrepareStudentStart(s.level, kind);
            c.ActiveSetting.student.bubble.Hide();
            return s;
        }

        // Level Completed in the Student flow: the happy Student and the cheer line in its bubble.
        static void CompletedWithStudent(LevelController c, Scenario scenario, int stars, string line)
        {
            Completed(c, scenario, stars);
            c.completedStudent.SetKind(StudentKind.Boy);
            c.completedStudent.ShowFrame(StudentPose.Happy, 0);
            c.completedBubble.Say(line, -1f);
        }

        static int ChoiceIndex(Scenario scenario, string id)
        {
            var index = Array.FindIndex(scenario.choices, choice => choice.id == id);
            if (index < 0)
                throw new InvalidOperationException($"Cannot capture Level screenshots. Scenario '{scenario.level}' is missing Choice '{id}'.");
            return index;
        }
    }
}
