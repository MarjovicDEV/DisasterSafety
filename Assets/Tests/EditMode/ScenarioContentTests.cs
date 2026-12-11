using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Checks the authored Scenario files the game ships, so a content mistake fails a test
    /// instead of reaching a Learner. Every safety line must cite a finding in the research notes.
    /// </summary>
    public class ScenarioContentTests
    {
        const string ScenarioFolder = "Assets/Resources/Scenarios";
        const string ResearchFolder = "docs/research";
        const string FontScript = "ArtSource/scripts/font.lua";
        const int MaxWordsPerSentence = 12;

        static IEnumerable<string> Files() =>
            Directory.Exists(ScenarioFolder)
                ? Directory.GetFiles(ScenarioFolder, "*.json", SearchOption.AllDirectories)
                : Enumerable.Empty<string>();

        static Scenario Load(string path)
        {
            var s = Scenario.Parse(File.ReadAllText(path));
            Assert.That(s, Is.Not.Null, path + " is not valid JSON");
            return s;
        }

        static IEnumerable<string> AllText(Scenario s)
        {
            yield return s.goal?.text;
            yield return s.intro?.text;
            yield return s.hint?.text;
            yield return s.lesson?.text;
            foreach (var c in s.choices ?? new ScenarioChoice[0])
            {
                yield return c.label;
                yield return c.heading;
                yield return c.feedback;
            }
        }

        static IEnumerable<string> AllSources(Scenario s)
        {
            var lines = new[] { s.goal, s.hint, s.lesson, s.intro }.Where(l => l?.sources != null).SelectMany(l => l.sources);
            var choices = (s.choices ?? new ScenarioChoice[0]).Where(c => c.sources != null).SelectMany(c => c.sources);
            return lines.Concat(choices);
        }

        [Test]
        public void EasyLevels_AllExist()
        {
            var levels = Files().Select(Load).Select(s => s.level).ToList();
            Assert.That(levels, Is.SupersetOf(new[] { "Earthquake/Easy/1", "Earthquake/Easy/2", "Earthquake/Easy/3" }));
        }

        [Test]
        public void NormalLevels_AllExist()
        {
            var levels = Files().Select(Load).Select(s => s.level).ToList();
            Assert.That(levels, Is.SupersetOf(new[]
            {
                "Earthquake/Normal/1", "Earthquake/Normal/2", "Earthquake/Normal/3",
                "Earthquake/Normal/4", "Earthquake/Normal/5",
            }));
        }

        [Test]
        public void HardLevels_AllExist()
        {
            var levels = Files().Select(Load).Select(s => s.level).ToList();
            Assert.That(levels, Is.SupersetOf(new[]
            {
                "Earthquake/Hard/1", "Earthquake/Hard/2", "Earthquake/Hard/3", "Earthquake/Hard/4",
                "Earthquake/Hard/5", "Earthquake/Hard/6", "Earthquake/Hard/7",
            }));
        }

        [TestCase("Easy/1", "run desk", "Find something strong to hide under.", "EQ-10")]
        [TestCase("Easy/2", "cover stairs", "There is no desk here. What can cover your head?", "EQ-47 EQ-48")]
        [TestCase("Easy/3", "stay walk", "Follow your teacher, one step at a time.", "EQ-35 EQ-36")]
        [TestCase("Hard/1", "own_way meeting_place meet_home phone_numbers", "Where will your family meet after it shakes?", "EQ-64")]
        [TestCase("Hard/2", "route_post route_tree route_field route_later", "Which way has nothing that can fall?", "EQ-56")]
        [TestCase("Hard/3", "run_exit elevator shop_window table", "Is there a strong table near you?", "EQ-75")]
        [TestCase("Hard/4", "stairs elevator run_push mall_wall", "What is the safe way down after an earthquake?", "EQ-92")]
        [TestCase("Hard/5", "pull_up call_adult wait_for_mom leave", "Who can help them the right way?", "EQ-90")]
        [TestCase("Hard/6", "no_go_bag toys push_past_mom go_bag", "What did your family pack for 3 days?", "EQ-68 EQ-93")]
        [TestCase("Hard/7", "go_home radio rumor phone", "Where can you get true news?", "EQ-95")]
        [TestCase("Normal/1", "picture low_shelf books_top", "Heavy things can fall. Where are they safest?", "EQ-61")]
        [TestCase("Normal/2", "hidden go_bag toys", "Think of what you need for 3 days.", "EQ-68")]
        [TestCase("Normal/3", "glass sofa table", "Is there something strong to hide under?", "EQ-75")]
        [TestCase("Normal/4", "tree field building", "Where is there nothing that can fall on you?", "EQ-80 EQ-81")]
        [TestCase("Normal/5", "watch high_ground wait", "The water can come back fast. Where can it not reach?", "EQ-86 EQ-87")]
        public void EarthquakeChoicesAndHint_MatchTheApprovedLevel(string level, string ids, string hint, string sources)
        {
            var scenario = Load(Path.Combine(ScenarioFolder, "Earthquake", level + ".json"));
            Assert.That(scenario.choices.Select(choice => choice.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(scenario.choices.Count(choice => choice.safe), Is.EqualTo(1));
            Assert.That(scenario.hint.text, Is.EqualTo(hint));
            Assert.That(scenario.hint.sources, Is.EqualTo(sources.Split(' ')));
        }

        [TestCase("Easy/1", "run", "icon_door", "door", "EQ-16 EQ-19 EQ-20 EQ-35")]
        [TestCase("Easy/1", "desk", "icon_desk", "desk", "EQ-10 EQ-11 EQ-13")]
        [TestCase("Easy/2", "cover", "icon_cover", "cover", "EQ-47 EQ-48 EQ-49")]
        [TestCase("Easy/2", "stairs", "icon_stairs", "stairs", "EQ-77 EQ-18")]
        public void ClassroomAndCorridorChoices_KeepTheirIconActionAndFeedbackSources(
            string level, string id, string icon, string action, string sources)
        {
            var scenario = Load(Path.Combine(ScenarioFolder, "Earthquake", level + ".json"));
            var choice = scenario.choices.Single(row => row.id == id);
            Assert.That(choice.icon, Is.EqualTo(icon));
            Assert.That(choice.action, Is.EqualTo(action));
            Assert.That(choice.sources, Is.EqualTo(sources.Split(' ')));
        }

        [Test]
        public void FireLevels_LoadFromTheFireFolder()
        {
            var levels = Files().Select(Load).Select(s => s.level).ToList();
            Assert.That(levels, Does.Contain("Fire/Normal/1"));
            Assert.That(File.Exists(Path.Combine(ScenarioFolder, "Fire/Normal/1.json")), Is.True);
        }

        // Earthquake Normal 1 uses picture, low_shelf and books_top. Fire Hard 1, 2 and 3 add their bedroom spots.
        // Hard 3 opens the door from beside it, so its key is open_hot_door: one key names one Act-out. Typhoon
        // Normal 3 adds living_room, watch_window and open_window; Fire's open_door and jump_window are other Act-outs.
        [Test]
        public void Bedroom_KeepsItsEarthquakeAndFireSpotsAndAddsTyphoonNormal3()
        {
            Assert.That(ScenarioSettings.ActionSpots("bedroom"), Is.EqualTo(new[]
            {
                "picture", "low_shelf", "books_top", "hide_bed", "crawl_low", "run_standing", "get_toy",
                "open_door", "feel_door", "hide_closet", "wait_bed",
                "jump_window", "block_signal", "open_hot_door", "take_video",
                "living_room", "watch_window", "open_window",
            }));
            Assert.That(ScenarioSettings.CanShake("bedroom"), Is.False);
        }

        // Fire Easy 2 uses tell_mom and play_candle. Typhoon Hard 3 (design H3, the power out in the storm) adds its own
        // four keys after them: one key names one Act-out.
        [Test]
        public void HomeNight_IsAKnownSettingWithFireEasy2AndTyphoonHard3SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("home_night"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("home_night"), Is.EqualTo("home_night_v2"));
            Assert.That(ScenarioSettings.ActionSpots("home_night"), Is.EqualTo(new[]
            {
                "tell_mom", "play_candle",
                "flashlight_on", "light_candle", "check_lights", "phone_games",
            }));
            Assert.That(ScenarioSettings.CanShake("home_night"), Is.False);
        }

        // Fire Easy 3 and Normal 4 keep their five keys first, and Flood Normal 3 adds its own three after them, in the
        // order of its Choices: one key names one Act-out.
        [Test]
        public void Kitchen_IsAKnownSettingWithFireAndFloodNormal3SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("kitchen"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("kitchen"), Is.EqualTo("kitchen_v2"));
            Assert.That(ScenarioSettings.ActionSpots("kitchen"), Is.EqualTo(new[]
            {
                "call_mom", "move_pot", "shout_out", "water", "carry_pan",
                "drink_drum", "drink_tap", "drink_boiled",
            }));
            Assert.That(ScenarioSettings.CanShake("kitchen"), Is.False);
        }

        // Fire Hard 4 keeps its four keys, Typhoon Easy 2 adds its own two, and Typhoon Hard 7 its own four after them;
        // Flood Normal 1 and Flood Easy 3 follow: one key names one Act-out.
        [Test]
        public void Yard_IsAKnownSettingWithFireHard4TyphoonEasy2Hard7AndFloodNormal1SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("yard"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("yard"), Is.EqualTo("yard_v2"));
            // Flood Normal 1 adds its own three keys last; Typhoon Easy 2's play_ball is a different Act-out.
            Assert.That(ScenarioSettings.ActionSpots("yard"), Is.EqualTo(new[]
            {
                "run_help", "stop_drop_roll", "beat_hands", "wave_arms",
                "bring_inside", "play_ball",
                "stay_mom", "roof_sheet", "enter_shed", "sweep_glass",
                "leave_ball", "wade_ball", "splash_water",
                // Flood Easy 3 adds its own two keys last.
                "leave_water", "tip_water",
            }));
            Assert.That(ScenarioSettings.CanShake("yard"), Is.False);
        }

        // Fire Hard 6: the neighbor's house burns across the road. The street never shakes. Flood Hard 7 adds its own
        // four keys after Fire Hard 6's, and Flood Easy 2 its own two after them (Street_KeepsTheFireKeys_ThenAddsFloodHard7s).
        [Test]
        public void Street_IsAKnownSettingWithItsSpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("street"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("street"), Is.EqualTo("street_v2"));
            Assert.That(ScenarioSettings.ActionSpots("street").Take(4),
                Is.EquivalentTo(new[] { "call_911", "go_watch", "film_it", "run_inside" }));
            Assert.That(ScenarioSettings.ActionSpots("street").Count, Is.EqualTo(10), "Fire Hard 6, Flood Hard 7 and Flood Easy 2");
            Assert.That(ScenarioSettings.CanShake("street"), Is.False);
        }

        // Fire Hard 7: the Student's own street after the fire, with the fire truck parked.
        [Test]
        public void StreetAfter_IsAKnownSettingWithItsSpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("street_after"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("street_after"), Is.EqualTo("street_after_v2"));
            Assert.That(ScenarioSettings.ActionSpots("street_after"),
                Is.EquivalentTo(new[] { "go_firefighter", "hide_firefighter", "back_cat", "run_home" }));
            Assert.That(ScenarioSettings.CanShake("street_after"), Is.False);
        }

        // Typhoon Hard 1 (design H1): the Fire street redrawn for the storm, with the shutters closed, no food vendor,
        // an evacuation route sign. It has its own keys and never shakes. Typhoon Hard 6 (design
        // H6, the fallen wire) adds its own four after Hard 1's. Flood Hard 2's keys come after them
        // (StreetStorm_KeepsTheTyphoonKeys_ThenAddsFloodHard2s).
        [Test]
        public void StreetStorm_IsAKnownSettingWithTyphoonHard1AndHard6SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("street_storm"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("street_storm"), Is.EqualTo("street_storm_v2"));
            Assert.That(ScenarioSettings.ActionSpots("street_storm").Take(8), Is.EqualTo(new[]
            {
                "evac_route", "back_for_toy", "run_ahead", "stay_home",
                "poke_stick", "move_branch", "puddle", "tell_dad_wire",
            }));
            Assert.That(ScenarioSettings.CanShake("street_storm"), Is.False);
        }

        // Typhoon Hard 2 (design H2): a seaside road in a Storm Surge, with the waves behind a sea wall, steps down to
        // the sand, Lola's house and a path up to the Evacuation Center sign. It is a Setting of its own beside the
        // Earthquake beach, with its own keys, and it never shakes.
        [Test]
        public void Coast_IsAKnownSettingWithTyphoonHard2SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("coast"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("coast"), Is.EqualTo("coast_v2"));
            Assert.That(ScenarioSettings.ActionSpots("coast"),
                Is.EqualTo(new[] { "evac_center", "watch_waves", "swim", "shells" }));
            Assert.That(ScenarioSettings.CanShake("coast"), Is.False);
            Assert.That(ScenarioSettings.ActionSpots("beach"), Is.EqualTo(new[] { "watch", "high_ground", "wait" }),
                "the Earthquake beach keeps its own keys");
        }

        // Flood Hard 3 (design H3): a high, fast creek after the rain, with a grassy bank, stones and a path home. It is a
        // Setting of its own (design F6), with its own four keys in the order of its Choices, and it never shakes.
        [Test]
        public void Creek_IsAKnownSettingWithFloodHard3SpotsAndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("creek"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("creek"), Is.EqualTo("creek_v2"));
            Assert.That(ScenarioSettings.ActionSpots("creek"),
                Is.EqualTo(new[] { "swim_creek", "fish_edge", "throw_stones", "walk_home" }));
            Assert.That(ScenarioSettings.CanShake("creek"), Is.False);
        }

        // The Fire Level list the researcher approved on 2026-11-27 (design F7, Normal 1).
        [TestCase("Easy/1", "home", "before", "tell_mom light_it", "tell_mom")]
        [TestCase("Easy/2", "home_night", "before", "tell_mom play_candle", "tell_mom")]
        [TestCase("Easy/3", "kitchen", "before", "call_mom move_pot", "call_mom")]
        [TestCase("Normal/1", "classroom", "during", "desk line_up bag", "line_up")]
        [TestCase("Normal/2", "corridor", "during", "run_smoke stay_low hide_cr", "stay_low")]
        [TestCase("Normal/3", "schoolyard", "after", "stay_class go_home back_bag", "stay_class")]
        [TestCase("Normal/4", "kitchen", "during", "water shout_out carry_pan", "shout_out")]
        [TestCase("Normal/5", "home", "during", "water tell_dad pull_plugs", "tell_dad")]
        [TestCase("Hard/1", "bedroom", "during", "hide_bed crawl_low run_standing get_toy", "crawl_low")]
        [TestCase("Hard/2", "bedroom", "during", "open_door feel_door hide_closet wait_bed", "feel_door")]
        [TestCase("Hard/3", "bedroom", "during", "jump_window block_signal open_hot_door take_video", "block_signal")]
        [TestCase("Hard/4", "yard", "during", "run_help stop_drop_roll beat_hands wave_arms", "stop_drop_roll")]
        [TestCase("Hard/5", "mall_a", "during", "fire_elevator fire_run_push exit_stairs back_toy", "exit_stairs")]
        [TestCase("Hard/6", "street", "during", "go_watch film_it run_inside call_911", "call_911")]
        [TestCase("Hard/7", "street_after", "after", "hide_firefighter back_cat go_firefighter run_home", "go_firefighter")]
        public void FireChoices_MatchTheApprovedLevel(string level, string setting, string phase, string ids, string safe)
        {
            var s = Load(Path.Combine(ScenarioFolder, "Fire", level + ".json"));
            Assert.That(s.setting, Is.EqualTo(setting));
            Assert.That(s.phase, Is.EqualTo(phase));
            Assert.That(s.choices.Select(choice => choice.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(s.choices.Single(choice => choice.safe).id, Is.EqualTo(safe));
            Assert.That(s.choices.Select(choice => choice.action), Is.SubsetOf(ScenarioSettings.ActionSpots(s.setting)));
        }

        [TestCase("Easy/1", "tell_mom", "Tell Mom about it", "icon_fire_tell_mom", "tell_mom", "FI-56 FI-57")]
        [TestCase("Easy/1", "light_it", "Try to light it", "icon_fire_lighter", "light_it", "FI-57 FI-59")]
        [TestCase("Easy/2", "tell_mom", "Tell Mom to move it", "icon_fire_tell_mom", "tell_mom", "FI-60 FI-61 FI-62")]
        [TestCase("Easy/2", "play_candle", "Play with the candle", "icon_fire_candle", "play_candle", "FI-58 FI-60")]
        [TestCase("Easy/3", "call_mom", "Call Mom", "icon_fire_call_mom", "call_mom", "FI-49 FI-50")]
        [TestCase("Easy/3", "move_pot", "Move the pot yourself", "icon_fire_move_pot", "move_pot", "FI-49")]
        [TestCase("Normal/4", "water", "Throw water on it", "icon_fire_water", "water", "FI-51")]
        [TestCase("Normal/4", "shout_out", "Shout \"Fire!\" and go out with Mom", "icon_fire_shout", "shout_out",
            "FI-12 FI-23 FI-51 FI-52")]
        [TestCase("Normal/4", "carry_pan", "Carry the pan outside", "icon_fire_carry_pan", "carry_pan", "FI-51 FI-52")]
        [TestCase("Normal/5", "water", "Pour water on it", "icon_fire_water", "water", "FI-55")]
        [TestCase("Normal/5", "tell_dad", "Tell Dad and go outside", "icon_fire_tell_dad", "tell_dad", "FI-07 FI-12 FI-65 FI-77")]
        [TestCase("Normal/5", "pull_plugs", "Pull the plugs", "icon_fire_pull_plugs", "pull_plugs", "FI-55 FI-07")]
        [TestCase("Hard/1", "hide_bed", "Hide under the bed", "icon_fire_hide_bed", "hide_bed", "FI-71 FI-18")]
        [TestCase("Hard/1", "crawl_low", "Crawl low and get out", "icon_fire_crawl", "crawl_low", "FI-17 FI-18 FI-08")]
        [TestCase("Hard/1", "run_standing", "Run standing up", "icon_fire_run_standing", "run_standing", "FI-17 FI-18")]
        [TestCase("Hard/1", "get_toy", "Get your toy", "icon_fire_toy", "get_toy", "FI-09 FI-08")]
        [TestCase("Hard/2", "open_door", "Open the door", "icon_fire_open_door", "open_door", "FI-21")]
        [TestCase("Hard/2", "feel_door", "Feel the door first", "icon_fire_feel_door", "feel_door", "FI-21 FI-22 FI-34 FI-13")]
        [TestCase("Hard/2", "hide_closet", "Hide in the closet", "icon_fire_closet", "hide_closet", "FI-71 FI-34")]
        [TestCase("Hard/2", "wait_bed", "Wait in bed", "icon_fire_wait_bed", "wait_bed", "FI-07 FI-18")]
        [TestCase("Hard/3", "jump_window", "Jump from the window", "icon_fire_jump", "jump_window", "FI-75 FI-24")]
        [TestCase("Hard/3", "block_signal", "Block the gap and signal at the window", "icon_fire_signal", "block_signal",
            "FI-24 FI-77")]
        [TestCase("Hard/3", "open_hot_door", "Open the door", "icon_fire_open_door", "open_hot_door", "FI-21")]
        [TestCase("Hard/3", "take_video", "Take a video", "icon_fire_video", "take_video", "FI-75 FI-24")]
        [TestCase("Hard/4", "run_help", "Run for help", "icon_fire_run_help", "run_help", "FI-26 FI-25")]
        [TestCase("Hard/4", "stop_drop_roll", "Stop, Drop, and Roll", "icon_fire_stop_drop_roll", "stop_drop_roll", "FI-25 FI-28 FI-29")]
        [TestCase("Hard/4", "beat_hands", "Beat it with your hands", "icon_fire_beat_hands", "beat_hands", "FI-25")]
        [TestCase("Hard/4", "wave_arms", "Wave your arms", "icon_fire_wave_arms", "wave_arms", "FI-26 FI-25")]
        [TestCase("Hard/5", "fire_elevator", "Take the elevator", "icon_elevator", "fire_elevator", "FI-68")]
        [TestCase("Hard/5", "exit_stairs", "Follow the EXIT sign to the stairs with Mom", "icon_fire_exit_stairs", "exit_stairs",
            "FI-69 FI-66 FI-68 FI-67")]
        [TestCase("Hard/5", "fire_run_push", "Run and push", "icon_run_push", "fire_run_push", "FI-43 FI-44")]
        [TestCase("Hard/5", "back_toy", "Go back for the toy", "icon_fire_toy", "back_toy", "FI-09 FI-10 FI-08")]
        [TestCase("Hard/6", "go_watch", "Go near to watch", "icon_fire_watch", "go_watch", "FI-16 FI-75")]
        [TestCase("Hard/6", "film_it", "Film it", "icon_fire_film", "film_it", "FI-75 FI-77")]
        [TestCase("Hard/6", "run_inside", "Run inside to help", "icon_fire_run_inside", "run_inside", "FI-11")]
        [TestCase("Hard/6", "call_911", "Tell an adult to call 911", "icon_fire_call_911", "call_911", "FI-77 FI-78 FI-11")]
        [TestCase("Hard/7", "hide_firefighter", "Hide from the Firefighter", "icon_fire_hide_firefighter", "hide_firefighter",
            "FI-71 FI-72")]
        [TestCase("Hard/7", "go_firefighter", "Go to the Firefighter", "icon_fire_go_firefighter", "go_firefighter",
            "FI-72 FI-73")]
        [TestCase("Hard/7", "back_cat", "Go back in for the cat", "icon_fire_cat", "back_cat", "FI-08 FI-09 FI-11")]
        [TestCase("Hard/7", "run_home", "Run back home", "icon_fire_run_home", "run_home", "FI-08")]
        [TestCase("Normal/1", "desk", "Duck under the desk", "icon_desk", "desk", "FI-48 FI-42")]
        [TestCase("Normal/1", "line_up", "Line up and walk out", "icon_fire_line_up", "line_up", "FI-10 FI-42 FI-43 FI-44")]
        [TestCase("Normal/1", "bag", "Get your bag", "icon_fire_bag", "bag", "FI-10")]
        [TestCase("Normal/3", "stay_class", "Stay with your class", "icon_fire_stay_class", "stay_class", "FI-42")]
        [TestCase("Normal/3", "go_home", "Go home", "icon_go_home", "go_home", "FI-45 FI-42")]
        [TestCase("Normal/3", "back_bag", "Go back for your bag", "icon_fire_bag", "back_bag", "FI-10 FI-42")]
        public void FireChoices_KeepTheirLabelIconActionAndSources(
            string level, string id, string label, string icon, string action, string sources)
        {
            var choice = Load(Path.Combine(ScenarioFolder, "Fire", level + ".json")).choices.Single(row => row.id == id);
            Assert.That(choice.label, Is.EqualTo(label));
            Assert.That(choice.icon, Is.EqualTo(icon));
            Assert.That(choice.action, Is.EqualTo(action));
            Assert.That(choice.sources, Is.EqualTo(sources.Split(' ')));
        }

        [Test]
        public void TyphoonLevels_LoadFromTheTyphoonFolder()
        {
            var levels = Files().Select(Load).Select(s => s.level).ToList();
            Assert.That(levels, Is.SupersetOf(new[]
            {
                "Typhoon/Easy/1", "Typhoon/Easy/2", "Typhoon/Easy/3",
                "Typhoon/Normal/1", "Typhoon/Normal/2", "Typhoon/Normal/3", "Typhoon/Normal/4", "Typhoon/Normal/5",
                "Typhoon/Hard/1", "Typhoon/Hard/2", "Typhoon/Hard/3", "Typhoon/Hard/4", "Typhoon/Hard/5",
                "Typhoon/Hard/6", "Typhoon/Hard/7",
            }));
            foreach (var level in new[]
            {
                "Easy/1", "Easy/2", "Easy/3", "Normal/1", "Normal/2", "Normal/3", "Normal/4", "Normal/5",
                "Hard/1", "Hard/2", "Hard/3", "Hard/4", "Hard/5", "Hard/6", "Hard/7",
            })
                Assert.That(File.Exists(Path.Combine(ScenarioFolder, "Typhoon", level + ".json")), Is.True, level);
        }

        // Earthquake Normal 2, Normal 3 and Hard 1 and Fire Easy 1 and Normal 5 keep their keys. Typhoon Easy 1
        // and Easy 3 add their own four, Normal 5, Normal 2 and Normal 4 their own three each, and Hard 4 its own
        // four: one key names one Act-out, so Fire's tell_mom and Earthquake's toys are not reused. Flood Normal 2
        // adds three, Easy 1 two, Normal 5 three and Hard 1 four.
        [Test]
        public void Home_KeepsItsEarthquakeFireAndTyphoonSpots_AndAddsFloodNormal2_Easy1_Normal5AndHard1()
        {
            Assert.That(ScenarioSettings.ActionSpots("home"), Is.EqualTo(new[]
            {
                "hidden", "go_bag", "toys",
                "glass", "sofa", "table",
                "own_way", "meeting_place", "meet_home", "phone_numbers", "tell_mom", "light_it",
                "water", "tell_dad", "pull_plugs",
                "tell_news", "cartoons", "flashlight_bag", "play_flashlight",
                "tell_tanod", "keep_playing", "see_tanod",
                "walk_school", "play_rain", "do_module", "pick_mangoes", "bring_clothes", "stay_inside",
                "go_play", "get_bike", "listen_radio", "visit_friend",
                "unplug_fan", "tell_dad_water", "wipe_water",
                "bag_floor", "bag_up",
                "go_riverbank", "stay_home", "go_bridge",
                "wait_for_water", "back_for_toy", "leave_now", "finish_game",
            }));
            Assert.That(ScenarioSettings.CanShake("home"), Is.True, "Earthquake still shakes the home");
        }

        // Earthquake Easy 1 uses door and desk, Fire Normal 1 adds line_up and bag, and Typhoon Normal 1 adds
        // its own three keys: one key names one Act-out.
        [Test]
        public void Classroom_KeepsItsSpotsAndAddsTyphoonNormal1()
        {
            Assert.That(ScenarioSettings.ActionSpots("classroom"), Is.EquivalentTo(new[]
            {
                "door", "desk", "line_up", "bag", "walk_home", "stay_teacher", "wait_gate",
            }));
            Assert.That(ScenarioSettings.CanShake("classroom"), Is.True);
        }

        // The Typhoon Level list the researcher approved on 2026-11-27 (design N1), with the wording approved on 2026-12-02.
        // Easy 1 to Easy 3: design E1 to E3, with the wording approved on 2026-12-05.
        [TestCase("Easy/1", "home", "before", "cartoons tell_news", "tell_news")]
        [TestCase("Easy/2", "yard", "before", "bring_inside play_ball", "bring_inside")]
        [TestCase("Easy/3", "home", "before", "play_flashlight flashlight_bag", "flashlight_bag")]
        [TestCase("Normal/1", "classroom", "during", "walk_home stay_teacher wait_gate", "stay_teacher")]
        [TestCase("Normal/2", "home", "during", "walk_school play_rain do_module", "do_module")]
        [TestCase("Normal/3", "bedroom", "during", "living_room watch_window open_window", "living_room")]
        [TestCase("Normal/4", "home", "during", "pick_mangoes bring_clothes stay_inside", "stay_inside")]
        [TestCase("Normal/5", "home", "during", "tell_tanod keep_playing see_tanod", "tell_tanod")]
        // Hard 1: design H1, with the Hard wording approved on 2026-12-07.
        [TestCase("Hard/1", "street_storm", "before", "back_for_toy evac_route run_ahead stay_home", "evac_route")]
        // Hard 2: design H2, with the Hard wording approved on 2026-12-07.
        [TestCase("Hard/2", "coast", "before", "watch_waves swim shells evac_center", "evac_center")]
        // Hard 3 and Hard 4: design H3 and H4, with the Hard wording approved on 2026-12-07.
        [TestCase("Hard/3", "home_night", "during", "flashlight_on light_candle check_lights phone_games", "flashlight_on")]
        [TestCase("Hard/4", "home", "during", "go_play get_bike listen_radio visit_friend", "listen_radio")]
        // Hard 5: design H5, with the Hard wording approved on 2026-12-07. The draft's order wins over the ticket's.
        [TestCase("Hard/5", "evacuation_area", "after", "follow_neighbors wait_tanod run_play find_friend", "wait_tanod")]
        // Hard 6 and Hard 7: design H6 and H7, with the Hard wording approved on 2026-12-07. The draft's order wins over the
        // ticket's: Hard 6's Safe Choice is in slot 4 and Hard 7's in slot 1.
        [TestCase("Hard/6", "street_storm", "after", "poke_stick move_branch puddle tell_dad_wire", "tell_dad_wire")]
        [TestCase("Hard/7", "yard", "after", "stay_mom roof_sheet enter_shed sweep_glass", "stay_mom")]
        public void TyphoonChoices_MatchTheApprovedLevel(string level, string setting, string phase, string ids, string safe)
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon", level + ".json"));
            Assert.That(s.setting, Is.EqualTo(setting));
            Assert.That(s.phase, Is.EqualTo(phase));
            Assert.That(s.choices.Select(choice => choice.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(s.choices.Single(choice => choice.safe).id, Is.EqualTo(safe));
            Assert.That(s.choices.Select(choice => choice.action), Is.SubsetOf(ScenarioSettings.ActionSpots(s.setting)));
        }

        [TestCase("Easy/1", "cartoons", "Change to cartoons", "icon_typhoon_cartoons", "cartoons",
            "Your family needs the typhoon news to get ready. Tell Mom first.", "TY-22 TY-31")]
        [TestCase("Easy/1", "tell_news", "Tell Mom the news", "icon_typhoon_tell_news", "tell_news",
            "Now Mom knows. Your family can listen for updates and get ready.", "TY-22 TY-31 TY-35")]
        [TestCase("Easy/2", "bring_inside", "Help bring light things inside", "icon_typhoon_bring_inside", "bring_inside",
            "The light things are safe inside. Dad ties down the big things.", "TY-28 TY-29")]
        [TestCase("Easy/2", "play_ball", "Keep playing with the ball", "icon_typhoon_play_ball", "play_ball",
            "Strong wind can throw a ball or a pail. Help bring them inside.", "TY-03 TY-28")]
        [TestCase("Easy/3", "play_flashlight", "Play with the flashlight", "icon_typhoon_play_flashlight", "play_flashlight",
            "The flashlight is for when the power goes out. Put it in the Go Bag.", "TY-23 TY-27")]
        [TestCase("Easy/3", "flashlight_bag", "Put the flashlight in the Go Bag", "icon_typhoon_flashlight_bag", "flashlight_bag",
            "The Go Bag is ready. The flashlight helps when the power goes out.", "TY-23 TY-24 TY-27")]
        [TestCase("Normal/1", "walk_home", "Walk home alone", "icon_typhoon_walk_home", "walk_home",
            "Do not walk home alone in a storm. Wait at school with your teacher.", "TY-13 TY-36")]
        [TestCase("Normal/1", "stay_teacher", "Stay with the Teacher until Mom comes", "icon_typhoon_stay_teacher", "stay_teacher",
            "The school keeps you safe. Your family comes when travel is safe.", "TY-13 TY-36")]
        [TestCase("Normal/1", "wait_gate", "Wait outside at the gate", "icon_typhoon_wait_gate", "wait_gate",
            "Stay indoors during the storm. Wait inside with your teacher.", "TY-32 TY-36")]
        [TestCase("Normal/5", "tell_tanod", "Tell Mom and bring the Go Bag", "icon_typhoon_tell_tanod", "tell_tanod",
            "Tell a Grown-up right away. Keep the Go Bag ready to go.", "TY-20 TY-24 TY-51")]
        [TestCase("Normal/5", "keep_playing", "Keep playing", "icon_typhoon_keep_playing", "keep_playing",
            "The megaphone warns your family. Tell Mom at once.", "TY-19 TY-20")]
        [TestCase("Normal/5", "see_tanod", "Go out to see the Tanod", "icon_typhoon_see_tanod", "see_tanod",
            "Stay indoors in the storm. Tell Mom what the Tanod said.", "TY-32 TY-20")]
        [TestCase("Normal/2", "walk_school", "Walk to school anyway", "icon_typhoon_walk_school", "walk_school",
            "There are no classes for your grade at Signal No. 2.", "TY-12 TY-16")]
        [TestCase("Normal/2", "play_rain", "Go out to play in the rain", "icon_typhoon_play_rain", "play_rain",
            "Strong wind can throw things. Stay indoors during the storm.", "TY-03 TY-32")]
        [TestCase("Normal/2", "do_module", "Stay home and do your module", "icon_typhoon_module", "do_module",
            "No classes at Signal No. 2. Stay indoors and do your module.", "TY-12 TY-15 TY-32")]
        [TestCase("Normal/3", "living_room", "Go to the living room with Mom", "icon_typhoon_living_room", "living_room",
            "The living room is away from the window. Stay there with Mom.", "TY-33 TY-32")]
        [TestCase("Normal/3", "watch_window", "Watch the storm at the window", "icon_typhoon_watch_window", "watch_window",
            "Strong wind can break the glass. Stay away from windows.", "TY-04 TY-05 TY-33")]
        [TestCase("Normal/3", "open_window", "Open the window", "icon_typhoon_open_window", "open_window",
            "Keep windows closed in a storm. Stay away from them.", "TY-38 TY-33")]
        [TestCase("Normal/4", "pick_mangoes", "Pick up the mangoes", "icon_typhoon_pick_mangoes", "pick_mangoes",
            "Fruit and branches can fall in strong wind. Stay inside.", "TY-46")]
        [TestCase("Normal/4", "bring_clothes", "Bring in the clothes", "icon_typhoon_bring_clothes", "bring_clothes",
            "Strong wind can throw things at you. The clothes can wait.", "TY-03 TY-46")]
        [TestCase("Normal/4", "stay_inside", "Stay inside with Mom", "icon_typhoon_stay_inside", "stay_inside",
            "Inside, you are safe from flying things. Wait with Mom.", "TY-32 TY-46")]
        [TestCase("Hard/1", "back_for_toy", "Run back for your toy", "icon_typhoon_back_for_toy", "back_for_toy",
            "Go right away with your family. Do not go back for things.", "TY-51")]
        [TestCase("Hard/1", "evac_route", "Walk with Mom on the evacuation route", "icon_typhoon_evac_route", "evac_route",
            "You left right away with your family, on the set route.", "TY-51 TY-52")]
        [TestCase("Hard/1", "run_ahead", "Run ahead without Mom", "icon_typhoon_run_ahead", "run_ahead",
            "Stay with your family. Go together on the evacuation route.", "TY-51 TY-52")]
        [TestCase("Hard/1", "stay_home", "Stay home, our house is strong", "icon_typhoon_stay_home", "stay_home",
            "The barangay moves families before the storm comes. Go when they say.", "TY-21 TY-53")]
        [TestCase("Hard/2", "watch_waves", "Watch the big waves", "icon_watch_waves", "watch_waves",
            "The sea can rise fast in a Storm Surge. Stay away from the shore.", "TY-10 TY-34")]
        [TestCase("Hard/2", "swim", "Swim before the storm", "icon_typhoon_swim", "swim",
            "Do not swim or play at the sea before a storm. Go with Dad to high ground.", "TY-34 TY-50")]
        [TestCase("Hard/2", "shells", "Pick up shells on the sand", "icon_typhoon_shells", "shells",
            "Stay off the sand when a Storm Surge is coming. Go with Dad.", "TY-34 TY-50")]
        [TestCase("Hard/2", "evac_center", "Go up to the Evacuation Center with Dad", "icon_high_ground", "evac_center",
            "You moved away from the coast to high ground with Dad.", "TY-50 TY-51")]
        [TestCase("Hard/3", "flashlight_on", "Turn on the flashlight and stay with Mom", "icon_typhoon_flashlight_on",
            "flashlight_on", "A flashlight gives light with no fire. Stay close to Mom.", "TY-39 TY-27")]
        [TestCase("Hard/3", "light_candle", "Light a candle", "icon_typhoon_light_candle", "light_candle",
            "A candle flame can start a fire. Use a flashlight instead.", "TY-39")]
        [TestCase("Hard/3", "check_lights", "Go out to check the lights", "icon_typhoon_check_lights", "check_lights",
            "Stay indoors in the storm. Wires may be down outside.", "TY-32 TY-40 TY-44")]
        [TestCase("Hard/3", "phone_games", "Play games on the phone", "icon_typhoon_phone_games", "phone_games",
            "Save the phone battery. The power may be out for a long time.", "TY-25 TY-40")]
        [TestCase("Hard/4", "go_play", "Go out to play", "icon_typhoon_go_play", "go_play",
            "The strong wind can come back in minutes. Stay inside.", "TY-37 TY-32")]
        [TestCase("Hard/4", "get_bike", "Get your bike from the yard", "icon_typhoon_get_bike", "get_bike",
            "The other side of the storm can come back fast. Stay inside.", "TY-37 TY-46")]
        [TestCase("Hard/4", "listen_radio", "Stay inside and listen to the radio", "icon_radio", "listen_radio",
            "The eye of the storm is not the end. The radio keeps you updated.", "TY-37 TY-35")]
        [TestCase("Hard/4", "visit_friend", "Visit your friend next door", "icon_typhoon_visit_friend", "visit_friend",
            "The storm can come back while you are outside. Stay in.", "TY-37 TY-32")]
        [TestCase("Hard/5", "follow_neighbors", "Go home with the neighbors", "icon_go_home", "follow_neighbors",
            "Wait for the officials to say it is safe. Then go home.", "TY-55")]
        [TestCase("Hard/5", "wait_tanod", "Wait for the Tanod to say it is safe", "icon_typhoon_wait_tanod", "wait_tanod",
            "The officials checked that it is safe. Now your family can go home.", "TY-55 TY-18")]
        [TestCase("Hard/5", "run_play", "Run out to play", "icon_typhoon_run_play", "run_play",
            "The storm can leave fallen wires outside. Wait for the all-clear.", "TY-55 TY-56")]
        [TestCase("Hard/5", "find_friend", "Look for your friend alone", "icon_typhoon_find_friend", "find_friend",
            "Stay with your family at the Evacuation Center. Ask a Grown-up to help.", "TY-54")]
        [TestCase("Hard/6", "poke_stick", "Poke it with a stick", "icon_typhoon_poke_stick", "poke_stick",
            "A fallen wire can shock you through a stick. Stay far away.", "TY-44")]
        [TestCase("Hard/6", "move_branch", "Move the branch off the wire", "icon_typhoon_move_branch", "move_branch",
            "Anything that touches the wire can shock you. Stay far away.", "TY-44")]
        [TestCase("Hard/6", "puddle", "Walk through the puddle by it", "icon_typhoon_puddle", "puddle",
            "Water near a fallen wire can carry electricity. Stay out of it.", "TY-45")]
        [TestCase("Hard/6", "tell_dad_wire", "Stay away and tell Dad", "icon_typhoon_tell_dad_wire", "tell_dad_wire",
            "You stayed far away and told Dad. He called 911 for help.", "TY-44 TY-65")]
        [TestCase("Hard/7", "stay_mom", "Stay with Mom while Dad checks", "icon_typhoon_stay_mom", "stay_mom",
            "Dad checks the shed first. You are safe with Mom.", "TY-57 TY-59")]
        [TestCase("Hard/7", "roof_sheet", "Pick up the roof sheet", "icon_typhoon_roof_sheet", "roof_sheet",
            "Children do not do cleanup work. Let Dad do it.", "TY-59")]
        [TestCase("Hard/7", "enter_shed", "Go into the broken shed", "icon_typhoon_enter_shed", "enter_shed",
            "A broken building must be checked first. Stay out of it.", "TY-57")]
        [TestCase("Hard/7", "sweep_glass", "Sweep up the broken glass", "icon_typhoon_sweep_glass", "sweep_glass",
            "Children do not clean up after a storm. Stay with Mom.", "TY-59")]
        public void TyphoonChoices_KeepTheirApprovedWordingIconActionAndSources(
            string level, string id, string label, string icon, string action, string feedback, string sources)
        {
            var choice = Load(Path.Combine(ScenarioFolder, "Typhoon", level + ".json")).choices.Single(row => row.id == id);
            Assert.That(choice.label, Is.EqualTo(label));
            Assert.That(choice.icon, Is.EqualTo(icon));
            Assert.That(choice.action, Is.EqualTo(action));
            Assert.That(choice.feedback, Is.EqualTo(feedback));
            Assert.That(choice.sources, Is.EqualTo(sources.Split(' ')));
        }

        [Test]
        public void TyphoonNormal1_KeepsItsApprovedCaptionHintAndLesson()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Normal/1.json"));
            Assert.That(s.StartsTyphoonEffect, Is.True);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo("Stay safe at school when classes stop for a typhoon."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-12", "TY-13" }));
            Assert.That(s.intro.text, Is.EqualTo("Wind Signal No. 2 is up. What will you do?"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-12" }));
            Assert.That(s.hint.text, Is.EqualTo("The school keeps you safe until travel is safe."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-13", "TY-36" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("When classes stop in a storm, stay with your teacher. Wait until your family comes for you."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-13", "TY-36" }));
        }

        // Normal 5: the Barangay Tanod calls through a megaphone outside, in the storm (design N5).
        [Test]
        public void TyphoonNormal5_KeepsItsApprovedCaptionHintAndLesson()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Normal/5.json"));
            Assert.That(s.StartsTyphoonEffect, Is.True);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo("Listen when the barangay gives a warning."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-19", "TY-20" }));
            Assert.That(s.intro.text, Is.EqualTo("A Barangay Tanod calls through a megaphone outside!"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-20" }));
            Assert.That(s.hint.text, Is.EqualTo("The Tanod's warning is for your family too."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-19", "TY-20" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("The megaphone is the barangay's warning. Tell your family and get the Go Bag."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-19", "TY-20", "TY-24", "TY-51" }));
        }

        // Normal 2: the TV shows SIGNAL NO. 2 and the Student is in uniform with the school bag (design N2). Normal 4:
        // the mangoes lie in the windy yard and the clothes are still on the line (design N4). Their intro is a story
        // line with no finding, as approved on 2026-12-02. Normal 3: the wind is loud and the bedroom window rattles
        // (design N3); its intro is a story line too.
        [TestCase("Normal/2", "Stay safe at home when there are no classes.", "TY-12 TY-32",
            "The TV says Signal No. 2. You are in your uniform.", "TY-16",
            "At Signal No. 2, your grade has no classes at school.", "TY-12",
            "At Signal No. 2, Grades 3 to 6 have no classes at school. Stay indoors and learn at home.", "TY-12 TY-32")]
        [TestCase("Normal/3", "Stay away from windows in a strong wind.", "TY-33",
            "The wind is loud. The window rattles!", "",
            "Go to a room away from the window glass.", "TY-33",
            "Strong wind can break windows. Stay in an inside room with your family.", "TY-04 TY-33")]
        [TestCase("Normal/4", "Stay indoors while the strong wind blows.", "TY-32 TY-46",
            "Mangoes are falling in the yard. The clothes are still out!", "",
            "Strong wind can make things fly. Stay inside.", "TY-46 TY-32",
            "Strong wind makes things fly and branches fall. Stay inside until the storm is over.", "TY-46 TY-32")]
        public void TyphoonNormal2To4_KeepTheirApprovedCaptionHintAndLesson(string level, string goal, string goalSources,
            string intro, string introSources, string hint, string hintSources, string lesson, string lessonSources)
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon", level + ".json"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsTyphoonEffect, Is.True);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo(goal));
            Assert.That(s.goal.sources, Is.EqualTo(goalSources.Split(' ')));
            Assert.That(s.intro.text, Is.EqualTo(intro));
            Assert.That(s.intro.sources ?? new string[0], Is.EqualTo(introSources.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)));
            Assert.That(s.hint.text, Is.EqualTo(hint));
            Assert.That(s.hint.sources, Is.EqualTo(hintSources.Split(' ')));
            Assert.That(s.lesson.text, Is.EqualTo(lesson));
            Assert.That(s.lesson.sources, Is.EqualTo(lessonSources.Split(' ')));
        }

        // A "before" Level starts still: no shake, no fade-in and no warning. The TV screen shows the signal.
        [TestCase("Easy/1", "Listen to the news before a typhoon.", "TY-22 TY-35",
            "The TV says Wind Signal No. 1. A typhoon is coming!", "TY-01 TY-22",
            "Your family needs the news to get ready.", "TY-22 TY-31",
            "Tell your family when the news warns of a typhoon. Keep listening for updates.", "TY-22 TY-35")]
        [TestCase("Easy/2", "Help get the yard ready before the typhoon.", "TY-28",
            "Dad ties things down. A pail, a ball and a chair are out.", "",
            "Strong wind can throw light things left outside.", "TY-03 TY-28",
            "Bring light things inside before a typhoon. Strong wind can throw them.", "TY-03 TY-28")]
        [TestCase("Easy/3", "Get the Go Bag ready before the typhoon.", "TY-23 TY-24",
            "Mom is packing the Go Bag. The flashlight is on the floor.", "",
            "What will you need when the power goes out?", "TY-27",
            "Keep a flashlight in the Go Bag. You need it when the power goes out.", "TY-03 TY-23 TY-27")]
        public void TyphoonEasy_KeepsItsApprovedCaptionHintAndLesson(string level, string goal, string goalSources,
            string intro, string introSources, string hint, string hintSources, string lesson, string lessonSources)
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon", level + ".json"));
            Assert.That(s.phase, Is.EqualTo("before"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "a \"before\" Level starts still");
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo(goal));
            Assert.That(s.goal.sources, Is.EqualTo(goalSources.Split(' ')));
            Assert.That(s.intro.text, Is.EqualTo(intro));
            Assert.That(s.intro.sources ?? new string[0], Is.EqualTo(introSources.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)));
            Assert.That(s.hint.text, Is.EqualTo(hint));
            Assert.That(s.hint.sources, Is.EqualTo(hintSources.Split(' ')));
            Assert.That(s.lesson.text, Is.EqualTo(lesson));
            Assert.That(s.lesson.sources, Is.EqualTo(lessonSources.Split(' ')));
        }

        // Hard 1 is a "before" Level (design H1): it starts still with light Rain and Dark Sky, and the Caption tells
        // what the Tanod says, with no warning bubble. Every Hard Level offers four Choices (ADR 0002).
        [Test]
        public void TyphoonHard1_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/1.json"));
            Assert.That(s.phase, Is.EqualTo("before"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "a \"before\" Level starts still");
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.goal.text, Is.EqualTo("Go right away when the barangay says to evacuate."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-51", "TY-53" }));
            Assert.That(s.intro.text, Is.EqualTo("The Tanod says families near the creek must evacuate now."));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-19", "TY-21", "TY-53" }));
            Assert.That(s.hint.text, Is.EqualTo("Leave right away with your family, the safe way."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-51", "TY-52" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "When the barangay says go, leave at once with your family. Follow the evacuation route, and never take shortcuts."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-51", "TY-52", "TY-53" }));
        }

        // Hard 2 is a "before" Level (design H2): it starts still with light Rain, Wind and Dark Sky, and the Caption
        // tells what the radio says, with no warning bubble. Lola is named only. Every Hard Level offers four Choices.
        [Test]
        public void TyphoonHard2_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/2.json"));
            Assert.That(s.phase, Is.EqualTo("before"));
            Assert.That(s.setting, Is.EqualTo("coast"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "a \"before\" Level starts still");
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[3].safe, Is.True, "the Safe Choice is in slot 4");
            Assert.That(s.goal.text, Is.EqualTo("Move away from the sea when a Storm Surge is coming."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-10", "TY-50" }));
            Assert.That(s.intro.text, Is.EqualTo("You are visiting Lola by the sea. The radio warns of a Storm Surge!"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-10", "TY-35" }));
            Assert.That(s.hint.text, Is.EqualTo("In a Storm Surge, the sea rises over low coasts."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-10" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "A Storm Surge floods low coasts. Go to high ground with your family, away from the sea."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-10", "TY-50", "TY-51" }));
        }

        // Hard 3 is a "during" Level (design H3): the power is out in the storm at night. Heavy Rain and Wind fade in at
        // the window, with no warning bubble: the Caption tells the situation. The Safe Choice is in slot 1.
        [Test]
        public void TyphoonHard3_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/3.json"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.setting, Is.EqualTo("home_night"));
            Assert.That(s.StartsTyphoonEffect, Is.True, "a \"during\" Level fades the storm in");
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.goal.text, Is.EqualTo("Use a flashlight, not a candle, when the power goes out."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-39" }));
            Assert.That(s.intro.text, Is.EqualTo("The power is out in the storm. It is dark!"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-40" }));
            Assert.That(s.hint.text, Is.EqualTo("Choose a light that cannot start a fire."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-39" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "Use a flashlight when the power is out. Candles can start fires. Stay with your family."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-39", "TY-27", "TY-40" }));
        }

        // Hard 4 is a "during" Level (design H4): the storm fades in with no warning bubble, then the calm of the eye of
        // the storm. The radio's bubble says "Stay inside." only in the Safe Act-out (UIStrings.WarningRadioStayInside).
        // The Safe Choice is in slot 3.
        [Test]
        public void TyphoonHard4_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/4.json"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.setting, Is.EqualTo("home"));
            Assert.That(s.StartsTyphoonEffect, Is.True, "a \"during\" Level fades the storm in");
            Assert.That(s.Shakes, Is.False, "the home shakes only in an Earthquake");
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[2].safe, Is.True, "the Safe Choice is in slot 3");
            Assert.That(s.goal.text, Is.EqualTo("Stay inside when the wind stops in the eye of the storm."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-37" }));
            Assert.That(s.intro.text, Is.EqualTo("The wind suddenly stops. The sky looks lighter!"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-37" }));
            Assert.That(s.hint.text, Is.EqualTo("The calm may not be the end of the storm."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-37" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "When the wind stops, the storm can come back in minutes. Stay inside and listen to the radio."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-37", "TY-35" }));
        }

        // Hard 5 is an "after" Level (design H5): the rain has stopped, and the Dark Sky shows still from the first frame
        // with no Rain and no Wind. The Tanod's megaphone bubble says the all-clear only in the Safe Act-out
        // (UIStrings.WarningTanodAllClear). The Safe Choice is in slot 2, as in the approved draft.
        [Test]
        public void TyphoonHard5_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/5.json"));
            Assert.That(s.phase, Is.EqualTo("after"));
            Assert.That(s.setting, Is.EqualTo("evacuation_area"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "an \"after\" Level shows its layers still");
            Assert.That(s.Shakes, Is.False, "the evacuation area never shakes in a Typhoon");
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[1].safe, Is.True, "the Safe Choice is in slot 2");
            Assert.That(s.goal.text, Is.EqualTo("Wait at the Evacuation Center until it is safe to go home."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-55" }));
            Assert.That(s.intro.text, Is.EqualTo("The rain has stopped. Some neighbors start to leave."));
            Assert.That(s.intro.sources ?? System.Array.Empty<string>(), Is.Empty, "a story line, with no finding");
            Assert.That(s.hint.text, Is.EqualTo("Only the officials know when it is safe to go home."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-55", "TY-18" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "Go home only when officials say it is safe. Stay with your family until then."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-55", "TY-54" }));
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        // Hard 6 is an "after" Level (design H6) on the storm street: the wire lies on the road with the branch on it, near
        // the puddle. Nothing shakes and no Rain or Wind starts. The Student's line to Dad is UIStrings.ActOutDadWire, and
        // Dad's 911 call is shown by his phone pose. The Safe Choice is in slot 4, as in the approved draft.
        [Test]
        public void TyphoonHard6_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/6.json"));
            Assert.That(s.phase, Is.EqualTo("after"));
            Assert.That(s.setting, Is.EqualTo("street_storm"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "an \"after\" Level shows its layers still");
            Assert.That(s.Shakes, Is.False, "the storm street never shakes");
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[3].safe, Is.True, "the Safe Choice is in slot 4");
            Assert.That(s.goal.text, Is.EqualTo("Stay away from fallen wires after a typhoon."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-44", "TY-56" }));
            Assert.That(s.intro.text, Is.EqualTo("After the typhoon, a wire lies on the road near a puddle."));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-56" }));
            Assert.That(s.hint.text, Is.EqualTo("A fallen wire can still carry electricity."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-44", "TY-56" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "Stay far from fallen wires and the water near them. Tell a Grown-up, who calls 911."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-44", "TY-45", "TY-65" }));
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        // Hard 7 is an "after" Level (design H7) in the yard: the shed is broken, and the roof sheet and the glass lie on
        // the grass. Dad checks the shed. The Safe Choice is in slot 1, as in the approved draft.
        [Test]
        public void TyphoonHard7_KeepsItsApprovedCaptionHintAndLesson_AndFourChoices()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/7.json"));
            Assert.That(s.phase, Is.EqualTo("after"));
            Assert.That(s.setting, Is.EqualTo("yard"));
            Assert.That(s.StartsTyphoonEffect, Is.False, "an \"after\" Level shows its layers still");
            Assert.That(s.Shakes, Is.False, "the yard never shakes");
            Assert.That(s.choices.Length, Is.EqualTo(4));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.goal.text, Is.EqualTo("Let Grown-ups check the damage after a typhoon."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "TY-57", "TY-59" }));
            Assert.That(s.intro.text, Is.EqualTo("The shed is broken. Glass lies on the grass."));
            Assert.That(s.intro.sources ?? System.Array.Empty<string>(), Is.Empty, "a story line, with no finding");
            Assert.That(s.hint.text, Is.EqualTo("Cleanup after a storm is work for Grown-ups."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-59" }));
            Assert.That(s.lesson.text, Is.EqualTo(
                "Children do not do cleanup work. Stay with your family while Grown-ups check the damage."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-59", "TY-57" }));
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        // TY-65: the hotline is 911. No Typhoon Scenario and no Typhoon line in UIStrings names any other number of three
        // or more digits, such as another hotline.
        static readonly string[] TyphoonStrings =
        {
            "TyphoonSoundCredit", "WarningClassesSuspended", "ActOutTellMomTyphoon", "WarningTanodCreek", "ActOutTellMomTanod",
            "WarningRadioStayInside", "WarningTanodAllClear", "ActOutDadWire",
        };

        [Test]
        public void TyphoonText_NamesNoHotlineBut911()
        {
            var checkedLevels = 0;
            foreach (var path in Files())
            {
                var scenario = Load(path);
                if (!scenario.TryGetLevel(out var level) || level.Episode != Episode.Typhoon) continue;
                checkedLevels++;
                foreach (var text in AllText(scenario).Where(t => t != null))
                    foreach (Match number in Regex.Matches(text, @"\d{3,}"))
                        Assert.That(number.Value, Is.EqualTo("911"), path + ": " + text);
            }
            Assert.That(checkedLevels, Is.GreaterThanOrEqualTo(15), "every Typhoon Scenario was read");
            foreach (var name in TyphoonStrings)
            {
                var value = Strings()?.GetField(name)?.GetRawConstantValue() as string;
                Assert.That(value, Is.Not.Null, name);
                foreach (Match number in Regex.Matches(value, @"\d{3,}"))
                    Assert.That(number.Value, Is.EqualTo("911"), name + ": " + value);
            }
            var hard6 = Load(Path.Combine(ScenarioFolder, "Typhoon/Hard/6.json"));
            Assert.That(hard6.lesson.text, Does.Contain("911"), "Hard 6 names the hotline");
        }

        // Every Typhoon Hard Level offers four Choices (ADR 0002), with one Safe Choice.
        [Test]
        public void TyphoonHardLevels_OfferFourChoices()
        {
            var hard = Files().Select(Load).Where(s => s.level.StartsWith("Typhoon/Hard/")).ToList();
            Assert.That(hard, Is.Not.Empty);
            foreach (var s in hard)
            {
                Assert.That(s.choices.Length, Is.EqualTo(4), s.level);
                Assert.That(s.choices.Count(choice => choice.safe), Is.EqualTo(1), s.level);
            }
        }

        // The warning bubble of Typhoon Normal 1 and Normal 2: the Teacher, and in Normal 2 the TV, says it with the
        // voice blip (TY-12, TY-16: suspensions are announced on TV). Act-out lines
        // follow the Reaction rule: no judging words and no Stars.
        [TestCase("WarningClassesSuspended", "Signal No. 2. Classes are suspended.")]
        [TestCase("ActOutTellMomTyphoon", "Mom, a typhoon!")]
        // Normal 5: the Barangay Tanod's megaphone warning (TY-19, TY-20) and the Student's line to Mom.
        [TestCase("WarningTanodCreek", "Families near the creek, get ready!")]
        [TestCase("ActOutTellMomTanod", "Mom, the Tanod!")]
        // Hard 4: the radio says it in its own bubble, in the Safe Act-out only (TY-37, TY-35).
        [TestCase("WarningRadioStayInside", "Stay inside.")]
        // Hard 5: the Tanod's all-clear through the megaphone, in the Safe Act-out only (TY-55, TY-18).
        [TestCase("WarningTanodAllClear", "It is safe to go home now.")]
        // Hard 6: the Student's line to Dad, which follows the Reaction rule (no judging words, no Stars).
        [TestCase("ActOutDadWire", "Dad, a wire!")]
        public void TyphoonWarnings_MatchTheApprovedWording(string name, string line)
        {
            var value = Strings()?.GetField(name)?.GetRawConstantValue() as string;
            Assert.That(value, Is.EqualTo(line), name);
            foreach (var sentence in Regex.Split(value, @"(?<=[.!?])\s+"))
                Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                    Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
            Assert.That(ScenarioRules.NamesForbiddenTyphoonSignal(value), Is.False);
        }

        // A line said in a speech bubble is drawn in the pixel font, so it uses only the font's characters.
        [TestCase("WarningClassesSuspended")]
        [TestCase("WarningTanodCreek")]
        [TestCase("WarningRadioStayInside")]
        [TestCase("WarningTanodAllClear")]
        [TestCase("ActOutDadWire")]
        public void TyphoonWarnings_UseOnlyPixelFontCharacters(string name)
        {
            var value = Strings()?.GetField(name)?.GetRawConstantValue() as string;
            Assert.That(value, Is.Not.Null, name);
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var ch in value)
                Assert.That(glyphs, Does.Contain(ch), name + ": '" + ch + "'");
        }

        // TY-38 used to be labelled "- TY-38 (windows):", which the finding pattern below never found.
        [Test]
        public void TY38_IsAFindingInTheTyphoonResearch()
        {
            var notes = File.ReadAllText(Path.Combine(ResearchFolder, "typhoon-safety.md"));
            Assert.That(Regex.IsMatch(notes, @"^- TY-38: \(windows\) Taping windows does not protect them\.", RegexOptions.Multiline),
                Is.True);
        }

        [Test]
        public void TyphoonText_NeverSaysDrop()
        {
            foreach (var path in Files())
            {
                var scenario = Load(path);
                if (!scenario.TryGetLevel(out var level) || level.Episode != Episode.Typhoon) continue;
                foreach (var text in AllText(scenario).Where(t => t != null))
                    Assert.That(text, Does.Not.Match(@"(?i)\bdrops?\b"), path);
            }
        }

        // Flood Normal 2 (design N2, the water under the door): the drafted text.
        [Test]
        public void FloodNormal2_LoadsFromTheFloodFolder_WithItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/2.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Normal/2"));
            Assert.That(s.setting, Is.EqualTo("home"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "unplug_fan", "tell_dad_water", "wipe_water" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("tell_dad_water"));
            Assert.That(s.goal.text, Is.EqualTo("Keep away from water and plugs."));
            Assert.That(s.intro.text, Is.EqualTo("Water is coming in under the door. The fan is plugged in!"));
            Assert.That(s.hint.text, Is.EqualTo("Whose job is it to turn off the power?"));
            Assert.That(s.lesson.text, Is.EqualTo("When water comes in, keep away from plugs. A Grown-up turns off the power."));
            foreach (var line in new[] { s.goal, s.hint, s.lesson })
                Assert.That(line.sources, Is.EqualTo(new[] { "FL-09", "TY-43" }), line.text);
        }

        [TestCase("unplug_fan", "Unplug the fan", "icon_flood_unplug",
            "Do not touch a plug near water. Let Dad turn off the power.", "TY-43 FL-09")]
        [TestCase("tell_dad_water", "Step back and tell Dad", "icon_fire_tell_dad",
            "You stepped back and told Dad. He turned off the main switch.", "FL-09 TY-43")]
        [TestCase("wipe_water", "Wipe up the water", "icon_flood_wipe",
            "Keep away from the water near the fan. Tell Dad first.", "TY-43 FL-09")]
        public void FloodNormal2Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources)
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/2.json");
            Assert.That(File.Exists(path), Is.True, path);
            var choice = Load(path).choices.Single(row => row.id == id);
            Assert.That(choice.label, Is.EqualTo(label));
            Assert.That(choice.icon, Is.EqualTo(icon));
            Assert.That(choice.action, Is.EqualTo(id));
            Assert.That(choice.feedback, Is.EqualTo(feedback));
            Assert.That(choice.sources, Is.EqualTo(sources.Split(' ')));
        }

        // Flood Easy 1 (design E1, the school bag up high) and Normal 5 (design N5, friends call to see the river): the
        // drafted text (Easy text in the ticket 03 evidence, Normal text approved on 2026-12-08).
        [TestCase("Flood/Easy/1", "before", "bag_floor bag_up", "bag_up",
            "Keep your things above the water.", "It rained all day. Mom is moving things up high.",
            "Where can the water not reach your bag?", "Before a flood, put your things up high, above the water.",
            "FL-04", "FL-04")]
        [TestCase("Flood/Normal/5", "during", "go_riverbank stay_home go_bridge", "stay_home",
            "Stay away from the river in heavy rain.", "Your friends call, \"Let's see the big river!\"",
            "Rivers can flood suddenly. Where is it safe?", "Rivers can flood suddenly. Stay away from rivers and bridges.",
            "FL-12", "FL-12 FL-11")]
        public void FloodHomeLevels_LoadFromTheFloodFolder_WithTheirCaptionHintAndLesson(string level, string phase,
            string ids, string safe, string goal, string intro, string hint, string lesson, string goalSource,
            string lessonSources)
        {
            var path = Path.Combine(ScenarioFolder, level + ".json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo(level));
            Assert.That(s.setting, Is.EqualTo("home"));
            Assert.That(s.phase, Is.EqualTo(phase));
            Assert.That(s.StartsFloodEffect, Is.EqualTo(phase == "during"));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(s.SafeChoice.id, Is.EqualTo(safe));
            Assert.That(s.goal.text, Is.EqualTo(goal));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { goalSource }));
            Assert.That(s.intro.text, Is.EqualTo(intro));
            Assert.That(s.hint.text, Is.EqualTo(hint));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { goalSource }));
            Assert.That(s.lesson.text, Is.EqualTo(lesson));
            Assert.That(s.lesson.sources, Is.EqualTo(lessonSources.Split(' ')));
        }

        [TestCase("Flood/Easy/1", "bag_floor", "Leave it on the floor", "icon_flood_bag_floor",
            "Water can wet things on the floor. Put your bag up high.", "FL-04")]
        [TestCase("Flood/Easy/1", "bag_up", "Put your bag up high", "icon_flood_bag_up",
            "Your bag and workbook are up high, away from the water.", "FL-04")]
        [TestCase("Flood/Normal/5", "go_riverbank", "Go to the riverbank", "icon_flood_riverbank",
            "The river can flood suddenly. Stay away from the riverbank.", "FL-12")]
        [TestCase("Flood/Normal/5", "stay_home", "Stay home", "icon_typhoon_stay_home",
            "You stayed away from the river. Wait at home with Mom.", "FL-12")]
        [TestCase("Flood/Normal/5", "go_bridge", "Go to the bridge", "icon_flood_bridge",
            "Water can cover a bridge. Stay away from it.", "FL-11 FL-12")]
        public void FloodChoices_KeepTheirWordingIconActionAndSources(
            string level, string id, string label, string icon, string feedback, string sources)
        {
            var path = Path.Combine(ScenarioFolder, level + ".json");
            Assert.That(File.Exists(path), Is.True, path);
            var choice = Load(path).choices.Single(row => row.id == id);
            Assert.That(choice.label, Is.EqualTo(label));
            Assert.That(choice.icon, Is.EqualTo(icon));
            Assert.That(choice.action, Is.EqualTo(id));
            Assert.That(choice.feedback, Is.EqualTo(feedback));
            Assert.That(choice.sources, Is.EqualTo(sources.Split(' ')));
        }

        // Flood Hard 1 (design H1, the Red Rainfall Warning on the TV): the Hard text approved on 2026-12-09 (ticket 05
        // evidence). A "before" Level with four Choices; the Caption tells what the TV says, so no warning bubble plays.
        [Test]
        public void FloodHard1_LoadsFromTheFloodFolder_WithFourChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/1.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Hard/1"));
            Assert.That(s.setting, Is.EqualTo("home"));
            Assert.That(s.phase, Is.EqualTo("before"));
            Assert.That(s.StartsFloodEffect || s.StartsTyphoonEffect || s.Shakes, Is.False, "a \"before\" Level starts still");
            Assert.That(s.choices.Select(c => c.id),
                Is.EqualTo(new[] { "wait_for_water", "back_for_toy", "leave_now", "finish_game" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("leave_now"));
            Assert.That(s.goal.text, Is.EqualTo("Leave early when the TV says to evacuate."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-08", "TY-09" }));
            Assert.That(s.intro.text, Is.EqualTo("The TV says Red Rainfall Warning: evacuate! The water is still low."));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "TY-09", "FL-08" }));
            Assert.That(s.hint.text, Is.EqualTo("Go before the water cuts the way."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-08" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("At a Red Rainfall Warning, leave at once with your family. Go before the water cuts the way."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "TY-09", "TY-51", "FL-08" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [TestCase("wait_for_water", "Wait until the water comes in", "icon_flood_wait_water",
            "Do not wait for the water. Leave before it cuts the way.", "FL-08")]
        [TestCase("back_for_toy", "Go back for your toy", "icon_toy_car",
            "Leave your toy. Go right away with your family.", "TY-51")]
        [TestCase("leave_now", "Leave now with Mom, Dad and the Go Bag", "icon_flood_leave_now",
            "You left early with your family and the Go Bag.", "FL-08 TY-51")]
        [TestCase("finish_game", "Finish your game", "icon_phone_all_day",
            "A game can wait. Leave with your family right away.", "TY-51")]
        public void FloodHard1Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/1", id, label, icon, feedback, sources);

        // Flood Normal 4 (design N4, the moving Floodwater at the schoolyard gate): the Normal text approved on 2026-12-08
        // (ticket 01 evidence, "Normal 4: schoolyard, during"). A "during" Level with three Choices and the Safe Choice in
        // slot 1. The Teacher's Orange warning is the only warning bubble in Flood (F4).
        [Test]
        public void FloodNormal4_LoadsFromTheFloodFolder_WithThreeChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/4.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Normal/4"));
            Assert.That(s.setting, Is.EqualTo("schoolyard"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "wait_teacher", "cross_water", "shoes_off" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("wait_teacher"));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.goal.text, Is.EqualTo("Stay safe when water covers the road."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-11" }));
            Assert.That(s.intro.text, Is.EqualTo("Water is running over the road past the gate."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("The road is under moving water. Where is it dry?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-11" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("Never cross moving water. Stay with your teacher until the way is safe."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-11", "TY-14" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        [TestCase("wait_teacher", "Wait with the Teacher under the roof", "icon_flood_stay_teacher",
            "Your school keeps you safe. Wait until the way is safe.", "TY-14")]
        [TestCase("cross_water", "Cross the water", "icon_flood_cross_water",
            "Do not cross moving water. It can knock you down.", "FL-11 TY-48")]
        [TestCase("shoes_off", "Take off your shoes and wade", "icon_flood_shoes_off",
            "Wading is not safe, even without shoes. Stay out of the water.", "FL-10 FL-11")]
        public void FloodNormal4Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Normal/4", id, label, icon, feedback, sources);

        // Flood Hard 2 (design H2, the moving Floodwater on the storm street's low road): the Hard text approved on
        // 2026-12-09 (ticket 05 evidence, "Hard 2: street_storm, during"). A "during" Level with four Choices and the Safe
        // Choice in slot 1. It has no warning bubble and no Act-out lines.
        [Test]
        public void FloodHard2_LoadsFromTheFloodFolder_WithFourChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/2.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Hard/2"));
            Assert.That(s.setting, Is.EqualTo("street_storm"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "high_road", "cross_water", "flooded_bridge", "wade_barefoot" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("high_road"));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.goal.text, Is.EqualTo("Never cross moving floodwater."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-11", "TY-48" }));
            Assert.That(s.intro.text, Is.EqualTo("On the evacuation route, the low road is under moving water."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("Moving water can knock you down. Which way is dry?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "TY-48", "FL-11" }));
            Assert.That(s.lesson.text, Is.EqualTo("Never cross moving water, flooded roads or bridges. Take the high road."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-11", "TY-52" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        [TestCase("high_road", "Take the high road with Dad", "icon_flood_high_road",
            "You and Dad took the high road, away from the water.", "FL-11 TY-52")]
        [TestCase("cross_water", "Cross the water", "icon_flood_cross_water",
            "Moving water can knock you down. Never cross it.", "TY-48 FL-11")]
        [TestCase("flooded_bridge", "Walk on the flooded bridge", "icon_flood_flooded_bridge",
            "Keep off bridges under water. Take the high road.", "FL-11")]
        [TestCase("wade_barefoot", "Wade barefoot", "icon_flood_wade_barefoot",
            "Children stay out of floodwater, with shoes or without.", "FL-10 FL-11")]
        public void FloodHard2Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/2", id, label, icon, feedback, sources);

        // Hard 2 adds its own four street_storm keys after the Typhoon Hard 1 and Hard 6 ones, which stay in their places.
        // Keys belong to one Setting, so the street's cross_water is its own Act-out beside the schoolyard's.
        [Test]
        public void StreetStorm_KeepsTheTyphoonKeys_ThenAddsFloodHard2s()
        {
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.StreetStorm), Is.EqualTo(new[]
            {
                "evac_route", "back_for_toy", "run_ahead", "stay_home",
                "poke_stick", "move_branch", "puddle", "tell_dad_wire",
                "high_road", "cross_water", "flooded_bridge", "wade_barefoot",
            }));
            Assert.That(ScenarioSettings.HasActionSpot(ScenarioSettings.StreetStorm, "cross_water"), Is.True);
            Assert.That(ScenarioSettings.HasActionSpot(ScenarioSettings.Schoolyard, "cross_water"), Is.True);
        }

        // Flood Hard 3 (design H3, GAP, the high creek after the rain): the Hard text approved on 2026-12-09 (ticket 05
        // evidence, "Hard 3: creek, during"). A "during" Level with four Choices and the Safe Choice in slot 4. It has no
        // warning bubble and no Act-out lines.
        [Test]
        public void FloodHard3_LoadsFromTheFloodFolder_WithFourChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/3.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Hard/3"));
            Assert.That(s.setting, Is.EqualTo("creek"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "swim_creek", "fish_edge", "throw_stones", "walk_home" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("walk_home"));
            Assert.That(s.choices[3].safe, Is.True, "the Safe Choice is in slot 4");
            Assert.That(s.goal.text, Is.EqualTo("Stay away from a high, fast creek."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-12" }));
            Assert.That(s.intro.text, Is.EqualTo("The rain stopped. The creek is still high and fast."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("A high, fast creek is not for playing. Where is safe?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-12" }));
            Assert.That(s.lesson.text, Is.EqualTo("Stay away from swollen creeks and rivers. Go home on a safe path."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-12" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        [TestCase("swim_creek", "Swim in the creek", "icon_flood_swim",
            "Do not swim in a high, fast creek. Stay away.", "FL-12")]
        [TestCase("fish_edge", "Fish at the edge", "icon_flood_fish",
            "Keep away from the edge of a high creek.", "FL-12")]
        [TestCase("throw_stones", "Throw stones from the bank", "icon_flood_throw_stones",
            "Keep away from the bank. Walk home on the path.", "FL-12")]
        [TestCase("walk_home", "Walk home, away from the creek", "icon_flood_walk_home",
            "You walked home on the path, away from the creek.", "FL-12")]
        public void FloodHard3Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/3", id, label, icon, feedback, sources);

        // The GAP row of Hard 3: no source says the creek keeps rising after the rain stops, so no line says it rises.
        // Every line that states safety cites FL-12.
        [Test]
        public void FloodHard3_NeverSaysTheCreekRises_AndCitesFL12()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/3.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text }
                .Concat(s.choices.SelectMany(c => new[] { c.label, c.feedback }));
            // "Keep away" is the approved advice; "keeps" would say the creek keeps rising.
            var rising = new System.Text.RegularExpressions.Regex(@"(?i)\b(rise|rises|risen|rising|rose|keeps)\b");
            foreach (var line in lines)
                Assert.That(rising.IsMatch(line), Is.False, "says the creek rises: " + line);
            foreach (var cited in new[] { s.goal, s.hint, s.lesson })
                Assert.That(cited.sources, Does.Contain("FL-12"), cited.text);
            foreach (var choice in s.choices)
                Assert.That(choice.sources, Does.Contain("FL-12"), choice.id);
        }

        // Flood Hard 4 (design H4, GAP, washing feet at the evacuation area): the Hard text approved on 2026-12-09 (ticket 05
        // evidence, "Hard 4: evacuation_area, during"). A "during" Level with four Choices and the Safe Choice in slot 2.
        // It has no warning bubble; its one Act-out line is in UIStrings.
        [Test]
        public void FloodHard4_LoadsFromTheFloodFolder_WithFourChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/4.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Hard/4"));
            Assert.That(s.setting, Is.EqualTo("evacuation_area"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "wipe_shirt", "wash_feet", "keep_playing", "let_dry" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("wash_feet"));
            Assert.That(s.choices[1].safe, Is.True, "the Safe Choice is in slot 2");
            Assert.That(s.goal.text, Is.EqualTo("Wash skin that touched floodwater."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-18" }));
            Assert.That(s.intro.text, Is.EqualTo("Your feet got wet in floodwater on the way here."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("Floodwater is dirty. What can wash it off?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-18", "TY-49" }));
            Assert.That(s.lesson.text, Is.EqualTo("Wash skin that touched floodwater with clean water. Then tell a Grown-up."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-18" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
        }

        // Batch 6 has no keep_playing icon, so Hard 4 reuses Typhoon's toy car, as Batch 6 plans for Flood Hard 7 (user, 2026-12-10).
        [TestCase("wipe_shirt", "Wipe them on your shirt", "icon_flood_wipe_shirt",
            "A shirt does not wash floodwater off. Use clean water.", "FL-18")]
        [TestCase("wash_feet", "Wash with clean water and tell Mom", "icon_flood_wash_feet",
            "You washed your feet with clean water and told Mom.", "FL-18")]
        [TestCase("keep_playing", "Keep playing", "icon_typhoon_keep_playing",
            "Wash your feet with clean water first. Then tell Mom.", "FL-18")]
        [TestCase("let_dry", "Let them dry", "icon_flood_let_dry",
            "Drying does not wash floodwater off. Use clean water.", "FL-18")]
        public void FloodHard4Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/4", id, label, icon, feedback, sources);

        // The GAP row of Hard 4: FL-18 says to wash with clean water and tell a Grown-up, and nothing more, so no line
        // names soap, a doctor or medicine. Every line that states safety cites FL-18, and so does the Act-out line.
        [Test]
        public void FloodHard4_NamesNoSoapDoctorOrMedicine_AndCitesFL18()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/4.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            var actOutLine = Strings()?.GetField("ActOutMomFeetWet")?.GetRawConstantValue() as string;
            Assert.That(actOutLine, Is.EqualTo("Mom, my feet got wet."), "the Safe Act-out line, said to Mom");
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text, actOutLine }
                .Concat(s.choices.SelectMany(c => new[] { c.label, c.feedback }));
            var gap = new Regex(@"(?i)\b(soaps?|doctors?|medicines?)\b");
            Assert.That(gap.IsMatch("Wash with soap."), Is.True, "the check finds soap");
            foreach (var line in lines)
                Assert.That(gap.IsMatch(line), Is.False, "names soap, a doctor or medicine: " + line);
            foreach (var cited in new[] { s.goal, s.hint, s.lesson })
                Assert.That(cited.sources, Does.Contain("FL-18"), cited.text);
            foreach (var choice in s.choices)
                Assert.That(choice.sources, Does.Contain("FL-18"), choice.id);
            var source = File.ReadAllLines("Assets/Scripts/Game/UIStrings.cs").SingleOrDefault(l => l.Contains("ActOutMomFeetWet ="));
            Assert.That(source, Does.Match(@"//.*\bFL-18\b"), "the Act-out line cites FL-18 in a comment");
        }

        // The Act-out line follows the Flood text rules: at most 12 words a sentence, the pixel font's characters only,
        // never "drop", and no Tanod, radio, Wind Signal or Storm Surge.
        [Test]
        public void FloodHard4ActOutLine_FollowsTheFloodTextRules()
        {
            var value = Strings()?.GetField("ActOutMomFeetWet")?.GetRawConstantValue() as string;
            Assert.That(value, Is.EqualTo("Mom, my feet got wet."));
            foreach (var sentence in Regex.Split(value, @"(?<=[.!?])\s+"))
                Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                    Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
            Assert.That(ScenarioRules.NamesForbiddenInFlood(value), Is.False);
            Assert.That(value, Does.Not.Match(@"(?i)\bdrops?\b"));
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var ch in value)
                Assert.That(glyphs, Does.Contain(ch), "'" + ch + "'");
        }

        // Flood Hard 5 (design H5, wet bread) and Hard 6 (design H6, power after the flood): the Hard text approved on
        // 2026-12-09 (ticket 05 evidence, "Hard 5: home_after, after" and "Hard 6: home_after, after"). Both are "after"
        // Levels in home_after with four Choices: they start still, never shake and start no Flood effect.
        [TestCase("Flood/Hard/5", "eat_bread wipe_bread give_bread feed_cat", "give_bread", 2,
            "Do not eat food that floodwater touched.", "FL-14",
            "The water reached the low cupboard. The bread got wet.",
            "Floodwater touched the bread. Who should check it?", "FL-14",
            "Do not eat food floodwater touched until a Grown-up checks it.", "FL-14")]
        [TestCase("Flood/Hard/6", "tv_on plug_fan flip_switch wait_electrician", "wait_electrician", 3,
            "Keep the power off until it is checked.", "FL-15",
            "The power is off and the floor is wet. You want TV.",
            "Who must check the power after a flood?", "FL-15",
            "After a flood, keep the power off until an electrician checks it.", "FL-15")]
        public void FloodHard5And6_LoadFromTheFloodFolder_InHomeAfter_WithTheirCaptionHintAndLesson(
            string level, string ids, string safeId, int safeSlot, string goal, string goalSources, string intro,
            string hint, string hintSources, string lesson, string lessonSources)
        {
            var path = Path.Combine(ScenarioFolder, level + ".json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo(level));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.HomeAfter));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes || s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False,
                "an \"after\" Level starts still");
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(s.SafeChoice.id, Is.EqualTo(safeId));
            Assert.That(s.choices[safeSlot].safe, Is.True, "the Safe Choice is in slot " + (safeSlot + 1));
            Assert.That(s.goal.text, Is.EqualTo(goal));
            Assert.That(s.goal.sources, Is.EqualTo(goalSources.Split(' ')));
            Assert.That(s.intro.text, Is.EqualTo(intro));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo(hint));
            Assert.That(s.hint.sources, Is.EqualTo(hintSources.Split(' ')));
            Assert.That(s.lesson.text, Is.EqualTo(lesson));
            Assert.That(s.lesson.sources, Is.EqualTo(lessonSources.Split(' ')));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
            {
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png.meta"), Is.True, icon + " is imported");
            }
        }

        // The draft names the icons "(Batch 8)", but Flood Batch 6 already drew them (Assets/Art/UI).
        [TestCase("eat_bread", "Eat it", "icon_flood_eat_bread",
            "Floodwater touched this bread. Do not eat it. Give it to Mom.", "FL-14")]
        [TestCase("wipe_bread", "Wipe it and eat it", "icon_flood_wipe_bread",
            "Wiping does not make it clean. Give it to Mom.", "FL-14")]
        [TestCase("give_bread", "Give it to Mom", "icon_flood_give_bread",
            "You did not eat it. Mom will check the food.", "FL-14")]
        [TestCase("feed_cat", "Feed it to the cat", "icon_flood_feed_cat",
            "Do not share food floodwater touched. Give it to Mom.", "FL-14")]
        public void FloodHard5Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/5", id, label, icon, feedback, sources);

        [TestCase("tv_on", "Turn on the TV", "icon_flood_turn_on_tv",
            "Do not use the TV yet. An electrician must check it first.", "FL-15")]
        [TestCase("plug_fan", "Plug in the fan", "icon_flood_plug_fan",
            "Do not plug anything in yet. Wait for the electrician.", "FL-15")]
        [TestCase("flip_switch", "Flip the switch box", "icon_flood_switch_box",
            "The switch box is a Grown-up's job. Wait for the electrician.", "FL-15 TY-43")]
        [TestCase("wait_electrician", "Wait for the electrician's check", "icon_flood_wait_check",
            "You waited with Mom. The electrician checks the power first.", "FL-15")]
        public void FloodHard6Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/6", id, label, icon, feedback, sources);

        // Hard 5's one Act-out line, said to Mom in the reach as the Student hands over the bread, cites FL-14 in a comment.
        // It follows the Flood text rules: at most 12 words a sentence, the pixel font's characters only, never "drop",
        // and no Tanod, radio, Wind Signal or Storm Surge. Hard 6 has no Act-out line.
        [Test]
        public void FloodHard5ActOutLine_FollowsTheFloodTextRules_AndCitesFL14()
        {
            var value = Strings()?.GetField("ActOutMomBreadWet")?.GetRawConstantValue() as string;
            Assert.That(value, Is.EqualTo("Mom, the bread got wet."));
            foreach (var sentence in Regex.Split(value, @"(?<=[.!?])\s+"))
                Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                    Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
            Assert.That(ScenarioRules.NamesForbiddenInFlood(value), Is.False);
            Assert.That(value, Does.Not.Match(@"(?i)\bdrops?\b"));
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var ch in value)
                Assert.That(glyphs, Does.Contain(ch), "'" + ch + "'");
            var source = File.ReadAllLines("Assets/Scripts/Game/UIStrings.cs").SingleOrDefault(l => l.Contains("ActOutMomBreadWet ="));
            Assert.That(source, Does.Match(@"//.*\bFL-14\b"), "the Act-out line cites FL-14 in a comment");
        }

        // Hard 5 never shows or names eating the bread as something the Student does: the Act-out line does not name it,
        // and outside the two Unsafe Choice labels ("Eat it", "Wipe it and eat it") every line names eating only to say
        // not to ("Do not eat", "did not eat"). The Act-outs themselves are checked in HomeAfterFloodActOutTests.
        [Test]
        public void FloodHard5_NeverShowsOrNamesEatingTheBread_ExceptToSayNotTo()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/5.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            var eat = new Regex(@"(?i)\b(eat|eats|eating|ate|eaten|bite|bites|chew|chews)\b");
            var notEat = new Regex(@"(?i)\b(do not|did not|not|never)\s+eat\b");
            Assert.That(eat.IsMatch("You ate it."), Is.True, "the check finds eating");
            Assert.That(notEat.IsMatch("Do not eat it."), Is.True, "the check finds a line saying not to eat");
            var actOutLine = Strings()?.GetField("ActOutMomBreadWet")?.GetRawConstantValue() as string;
            Assert.That(actOutLine, Is.EqualTo("Mom, the bread got wet."));
            Assert.That(eat.IsMatch(actOutLine), Is.False, "the Act-out line names eating: " + actOutLine);
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text }
                .Concat(s.choices.Select(c => c.feedback))
                .Concat(s.choices.Where(c => c.safe).Select(c => c.label));
            foreach (var line in lines)
                Assert.That(eat.Matches(line).Count, Is.EqualTo(notEat.Matches(line).Count),
                    "names eating other than to say not to: " + line);
            Assert.That(s.choices.Where(c => eat.IsMatch(c.label)).Select(c => c.id), Is.EqualTo(new[] { "eat_bread", "wipe_bread" }),
                "only the two Unsafe Choices are labelled with eating");
            foreach (var choice in s.choices)
                Assert.That(choice.sources, Does.Contain("FL-14"), choice.id);
        }

        // Hard 6 cites FL-15 on every line, and flip_switch's Feedback also cites TY-43. The Safe Choice waits: its label
        // names no plug, switch or turning on.
        [Test]
        public void FloodHard6_CitesFL15OnEveryLine_AndTY43ForTheSwitchBox()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/6.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            foreach (var cited in new[] { s.goal, s.hint, s.lesson })
                Assert.That(cited.sources, Does.Contain("FL-15"), cited.text);
            foreach (var choice in s.choices)
                Assert.That(choice.sources, Does.Contain("FL-15"), choice.id);
            Assert.That(s.choices.Single(c => c.id == "flip_switch").sources, Does.Contain("TY-43"));
            Assert.That(s.SafeChoice.label, Does.Not.Match(@"(?i)\b(plug|flip|switch|turn on)\b"));
        }

        // Flood Hard 7 (design H7, stay home after the flood): the Hard text approved on 2026-12-09 (ticket 05 evidence,
        // "Hard 7: street_after, after"). It plays on the street (bg_street), not street_after, because bg_street_after
        // shows fire damage and a fire engine (Flood Batch 6, user choice on 2026-12-11). An "after" Level with four
        // Choices and the Safe Choice in slot 1: it starts still and never shakes. The Intro is story, and the friends in it
        // are not drawn. Every line follows the Flood text rules: at most 12 words a sentence, the pixel font's characters
        // only, never "drop", and no Tanod, radio, Wind Signal or Storm Surge.
        [Test]
        public void FloodHard7_LoadsFromTheFloodFolder_OnTheStreet_WithItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Hard/7.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Hard/7"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Street));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes || s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False,
                "an \"after\" Level starts still");
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "stay_home_mom", "see_flooded", "play_mud", "pick_things" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("stay_home_mom"));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.choices.Count(c => c.safe), Is.EqualTo(1));
            Assert.That(s.goal.text, Is.EqualTo("Stay away from flooded places."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-17" }));
            Assert.That(s.intro.text, Is.EqualTo("The water went down. Friends want to see the flooded part of town."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("Flooded places are not for visiting. Where should you stay?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-17" }));
            Assert.That(s.lesson.text, Is.EqualTo("After a flood, stay out of flooded places. Let helpers do their work."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-17" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
            {
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png.meta"), Is.True, icon + " is imported");
            }

            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text }
                .Concat(s.choices.Select(c => c.label)).Concat(s.choices.Select(c => c.feedback));
            foreach (var line in lines)
            {
                foreach (var sentence in Regex.Split(line, @"(?<=[.!?])\s+"))
                    Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                        Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
                Assert.That(ScenarioRules.NamesForbiddenInFlood(line), Is.False, line);
                Assert.That(line, Does.Not.Match(@"(?i)\bdrops?\b"), line);
                foreach (var ch in line)
                    Assert.That(glyphs, Does.Contain(ch), line + ": '" + ch + "'");
            }
        }

        // The draft names the icons "(Batch 8)", but Flood Batch 6 already drew them (Assets/Art/UI). The four Batch 6 Flood
        // icons are used; icon_typhoon_keep_playing is not (user choice on 2026-12-11). Each id is also its action key.
        [TestCase("stay_home_mom", "Stay home with Mom", "icon_flood_stay_mom",
            "You stayed home with Mom, away from the flooded places.", "FL-17")]
        [TestCase("see_flooded", "Go see the flooded street", "icon_flood_see_street",
            "Do not go to flooded places. You may get in the helpers' way.", "FL-17")]
        [TestCase("play_mud", "Play in the mud", "icon_flood_play_mud",
            "Stay out of what the flood left. Stay home with Mom.", "FL-17 FL-10")]
        [TestCase("pick_things", "Pick things out of the water", "icon_flood_pick_water",
            "Children stay out of floodwater. Leave things in it.", "FL-10")]
        public void FloodHard7Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Hard/7", id, label, icon, feedback, sources);

        // Fire Hard 6 keeps its four street keys first. Flood Hard 7 adds its own four, in the order of its Choices, and
        // Flood Easy 2 its own two last. Keys belong to one Setting, so stay_home_mom is the street's own Act-out, not the
        // storm street's stay_home. The street still cannot shake.
        [Test]
        public void Street_KeepsTheFireKeys_ThenAddsFloodHard7s()
        {
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.Street), Is.EqualTo(new[]
            {
                "call_911", "go_watch", "film_it", "run_inside",
                "stay_home_mom", "see_flooded", "play_mud", "pick_things",
                "trash_bin", "throw_canal",
            }));
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.Street), Is.False);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.StreetAfter), Is.False);
        }

        // Flood Easy 2 (design E2, the wrapper by the canal, "before", on the street) and Flood Easy 3 (design E3, rainwater
        // in a can and a tire, "after", in the yard): the Easy text approved with "Approve all" on 2026-12-09 (ticket 03
        // evidence, "Easy 2: street, before" and "Easy 3: yard, after"). Two Choices each; neither starts a Flood effect,
        // so both start still. The Intro is story. Every line follows the Flood text rules: at most 12 words a sentence, the
        // pixel font's characters only, never "drop", and no Tanod, radio, Wind Signal or Storm Surge.
        [TestCase("Flood/Easy/2", "street", "before", "trash_bin throw_canal", 0,
            "Keep the canal clear of garbage.", "FL-05", "You finished your snack beside the canal.",
            "Where does a wrapper belong?", "FL-05",
            "Garbage can block a canal. Put it in the trash bin.", "FL-05")]
        [TestCase("Flood/Easy/3", "yard", "after", "leave_water tip_water", 1,
            "Stop mosquitoes after the rain.", "FL-19 TY-60", "The rain stopped. A can and an old tire hold rainwater.",
            "Mosquitoes breed in still water. What can you do?", "FL-19 TY-60",
            "Empty things that hold rainwater, so mosquitoes cannot breed.", "TY-60 FL-19")]
        public void FloodEasy2And3_LoadFromTheFloodFolder_WithTwoChoices_AndTheirCaptionHintAndLesson(string level,
            string setting, string phase, string ids, int safeSlot, string goal, string goalSources, string intro,
            string hint, string hintSources, string lesson, string lessonSources)
        {
            var path = Path.Combine(ScenarioFolder, level + ".json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo(level));
            Assert.That(s.setting, Is.EqualTo(setting));
            Assert.That(s.phase, Is.EqualTo(phase));
            Assert.That(s.Shakes || s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False,
                "it starts still");
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids.Split(' ')));
            Assert.That(s.choices.Count(c => c.safe), Is.EqualTo(1));
            Assert.That(s.choices[safeSlot].safe, Is.True, "the Safe Choice is in slot " + (safeSlot + 1));
            Assert.That(s.goal.text, Is.EqualTo(goal));
            Assert.That(s.goal.sources, Is.EqualTo(goalSources.Split(' ')));
            Assert.That(s.intro.text, Is.EqualTo(intro));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo(hint));
            Assert.That(s.hint.sources, Is.EqualTo(hintSources.Split(' ')));
            Assert.That(s.lesson.text, Is.EqualTo(lesson));
            Assert.That(s.lesson.sources, Is.EqualTo(lessonSources.Split(' ')));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            foreach (var icon in s.choices.Select(c => c.icon))
            {
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png.meta"), Is.True, icon + " is imported");
            }

            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text }
                .Concat(s.choices.Select(c => c.label)).Concat(s.choices.Select(c => c.feedback));
            foreach (var line in lines)
            {
                foreach (var sentence in Regex.Split(line, @"(?<=[.!?])\s+"))
                    Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                        Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
                Assert.That(ScenarioRules.NamesForbiddenInFlood(line), Is.False, line);
                Assert.That(line, Does.Not.Match(@"(?i)\bdrops?\b"), line);
                foreach (var ch in line)
                    Assert.That(glyphs, Does.Contain(ch), line + ": '" + ch + "'");
            }
        }

        // The draft names the icons "(Batch 8)", but Flood Batch 5 drew them (Assets/Art/UI). Each id is also its action
        // key. "Throw it in the canal" replaced the design's "Drop it in the canal", because Flood text never says "drop".
        [TestCase("Flood/Easy/2", "trash_bin", "Put it in the trash bin", "icon_flood_trash_bin",
            "The wrapper is in the bin. The canal stays clear.", "FL-05")]
        [TestCase("Flood/Easy/2", "throw_canal", "Throw it in the canal", "icon_flood_canal",
            "A wrapper can block the canal. Put it in the trash bin.", "FL-05")]
        [TestCase("Flood/Easy/3", "leave_water", "Leave it", "icon_flood_leave_water",
            "Mosquitoes breed in still water. Tip out the rainwater.", "FL-19 TY-60")]
        [TestCase("Flood/Easy/3", "tip_water", "Tip out the water", "icon_flood_tip_water",
            "You tipped out the water. Mosquitoes cannot breed there now.", "TY-60 FL-19")]
        public void FloodEasy2And3Choices_KeepTheirWordingIconActionAndSources(
            string level, string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources(level, id, label, icon, feedback, sources);

        // Normal 4 adds its own three schoolyard action keys after the Earthquake and Fire ones, which stay as they were.
        [Test]
        public void Schoolyard_KeepsTheEarthquakeAndFireKeys_ThenAddsFloodNormal4s()
        {
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.Schoolyard), Is.EqualTo(new[]
            {
                "tree", "field", "building",
                "route_post", "route_tree", "route_field", "route_later",
                "stay_class", "go_home", "back_bag",
                "wait_teacher", "cross_water", "shoes_off",
            }));
        }

        // The Teacher's Orange warning in Normal 4 (TY-14): the only warning bubble in Flood (F4). It cites its finding in a
        // comment on its UIStrings line, and is said in the pixel font.
        [Test]
        public void FloodNormal4Warning_IsTheApprovedUIStringsLine_WithItsFinding()
        {
            var value = Strings()?.GetField("WarningTeacherOrange")?.GetRawConstantValue() as string;
            Assert.That(value, Is.EqualTo("Orange warning. Wait here with me."));
            foreach (var sentence in Regex.Split(value, @"(?<=[.!?])\s+"))
                Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                    Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
            Assert.That(ScenarioRules.NamesForbiddenInFlood(value), Is.False);
            Assert.That(value, Does.Not.Match(@"(?i)\bdrops?\b"));
            var line = File.ReadAllLines("Assets/Scripts/Game/UIStrings.cs")
                .SingleOrDefault(l => l.Contains("WarningTeacherOrange ="));
            Assert.That(line, Does.Match(@"//.*\bTY-14\b"), "the line cites TY-14 in a comment");
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var ch in value)
                Assert.That(glyphs, Does.Contain(ch), "'" + ch + "'");
        }

        // Flood Normal 1 (design N1, the ball in the still Floodwater in the yard): the Normal text approved on 2026-12-08
        // (ticket 01 evidence, "Normal 1: yard, during"). A "during" Level with three Choices and the Safe Choice in slot 1.
        // Every safety line cites FL-10, and the Intro is story.
        [Test]
        public void FloodNormal1_LoadsFromTheFloodFolder_WithThreeChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/1.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Normal/1"));
            Assert.That(s.setting, Is.EqualTo("yard"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "leave_ball", "wade_ball", "splash_water" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("leave_ball"));
            Assert.That(s.choices[0].safe, Is.True, "the Safe Choice is in slot 1");
            Assert.That(s.goal.text, Is.EqualTo("Stay out of the floodwater."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FL-10" }));
            Assert.That(s.intro.text, Is.EqualTo("Your ball floated into the floodwater! What will you do?"));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("Floodwater is not for children. Who should know about the ball?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FL-10" }));
            Assert.That(s.lesson.text, Is.EqualTo("Floodwater is not a place to play. Children should stay out of it."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FL-10" }));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            foreach (var icon in s.choices.Select(c => c.icon))
            {
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png.meta"), Is.True, icon + " is imported");
            }
        }

        // The Safe Choice reuses Fire's icon_fire_tell_mom (Flood Batch 3). Each id is also its yard action key.
        [TestCase("leave_ball", "Leave it and tell Mom", "icon_fire_tell_mom",
            "You stayed out of the floodwater. The ball can wait.", "FL-10")]
        [TestCase("wade_ball", "Wade in for the ball", "icon_flood_wade_ball",
            "Children should not wade in floodwater. Leave the ball and tell Mom.", "FL-10")]
        [TestCase("splash_water", "Splash in the water", "icon_flood_splash",
            "Do not play in floodwater. Stay on dry ground.", "FL-10")]
        public void FloodNormal1Choices_KeepTheirWordingIconActionAndSources(
            string id, string label, string icon, string feedback, string sources) =>
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Normal/1", id, label, icon, feedback, sources);

        // The Student's call to Mom in Normal 1's Safe Act-out (FL-10): the approved Act-out line, which cites FL-10 in a
        // comment on its UIStrings line and follows the Flood text rules.
        [Test]
        public void FloodNormal1ActOutLine_IsTheApprovedUIStringsLine_WithItsFinding()
        {
            var value = Strings()?.GetField("ActOutMomMyBall")?.GetRawConstantValue() as string;
            Assert.That(value, Is.EqualTo("Mom, my ball!"));
            foreach (var sentence in Regex.Split(value, @"(?<=[.!?])\s+"))
                Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                    Is.LessThanOrEqualTo(MaxWordsPerSentence), sentence);
            Assert.That(ScenarioRules.NamesForbiddenInFlood(value), Is.False);
            Assert.That(value, Does.Not.Match(@"(?i)\bdrops?\b"));
            var line = File.ReadAllLines("Assets/Scripts/Game/UIStrings.cs")
                .SingleOrDefault(l => l.Contains("ActOutMomMyBall ="));
            Assert.That(line, Does.Match(@"//.*\bFL-10\b"), "the line cites FL-10 in a comment");
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var ch in value)
                Assert.That(glyphs, Does.Contain(ch), "'" + ch + "'");
        }

        // Flood Normal 3 (design N3, boiled water in the kitchen): the Normal text approved on 2026-12-08 (ticket 01 evidence,
        // "Normal 3: kitchen, during"). A "during" Level with three Choices in the draft's order and the Safe Choice in slot 3.
        // Every safety line cites FL-13 and TY-58, and the Intro is story. It has no Act-out line.
        [Test]
        public void FloodNormal3_LoadsFromTheFloodFolder_WithThreeChoices_AndItsCaptionHintAndLesson()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/3.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            Assert.That(s.level, Is.EqualTo("Flood/Normal/3"));
            Assert.That(s.setting, Is.EqualTo("kitchen"));
            Assert.That(s.phase, Is.EqualTo("during"));
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect || s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "drink_drum", "drink_tap", "drink_boiled" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("drink_boiled"));
            Assert.That(s.choices.Select(c => c.safe), Is.EqualTo(new[] { false, false, true }), "the Safe Choice is in slot 3");
            Assert.That(s.goal.text, Is.EqualTo("Drink safe water during a flood."));
            Assert.That(s.intro.text, Is.EqualTo("It is raining hard. You are thirsty."));
            Assert.That(s.intro.sources ?? new string[0], Is.Empty, "the Intro is story");
            Assert.That(s.hint.text, Is.EqualTo("What makes water safe to drink?"));
            Assert.That(s.lesson.text, Is.EqualTo("During a flood, drink only clean or boiled water."));
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
            foreach (var text in AllText(s).Where(t => !string.IsNullOrEmpty(t)))
            {
                Assert.That(ScenarioRules.NamesForbiddenInFlood(text), Is.False, text);
                Assert.That(text, Does.Not.Match(@"(?i)\bdrops?\b"), text);
            }
            foreach (var icon in s.choices.Select(c => c.icon))
            {
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png.meta"), Is.True, icon + " is imported");
            }
        }

        // Each id is also its kitchen action key. The tap Choice's heading is "Pick boiled water", not "Not safe": the approved
        // text does not say tap water is unsafe during the flood, so the heading must not say it either (the draft's GAP note). The other two keep the usual headings.
        [TestCase("drink_drum", "Drink from the rain drum", "icon_flood_rain_drum", "",
            "The water in the drum is not boiled. Drink boiled water.", "FL-13 TY-58")]
        [TestCase("drink_tap", "Drink from the tap", "icon_flood_tap", "Pick boiled water",
            "The jug has boiled water. Boiled water is safe to drink.", "FL-13 TY-58")]
        [TestCase("drink_boiled", "Drink from the boiled-water jug", "icon_flood_boiled_water", "",
            "The water in the jug was boiled. It is safe to drink.", "FL-13 TY-58")]
        public void FloodNormal3Choices_KeepTheirWordingIconActionHeadingAndSources(
            string id, string label, string icon, string heading, string feedback, string sources)
        {
            FloodChoices_KeepTheirWordingIconActionAndSources("Flood/Normal/3", id, label, icon, feedback, sources);
            var choice = Load(Path.Combine(ScenarioFolder, "Flood/Normal/3.json")).choices.Single(row => row.id == id);
            Assert.That(choice.heading ?? "", Is.EqualTo(heading), id + " heading");
        }

        // The GAP row: no Normal 3 line says that tap water is unsafe, and the tap Choice never shows the "Not safe" heading.
        [Test]
        public void FloodNormal3_NoLineSaysTapWaterIsUnsafe()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/3.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            foreach (var text in AllText(s).Where(t => !string.IsNullOrEmpty(t)))
            {
                if (!Regex.IsMatch(text, @"(?i)\btap\b")) continue;
                Assert.That(text, Does.Not.Match(@"(?i)\b(not safe|unsafe|dirty|not clean|bad|sick)\b"), text);
            }
            var tap = s.choices.Single(c => c.id == "drink_tap");
            Assert.That(tap.heading, Is.Not.Null.And.Not.Empty, "the tap Choice has its own heading");
            Assert.That(tap.heading, Does.Not.Match(@"(?i)not safe|unsafe"));
            Assert.That(tap.feedback, Does.Not.Match(@"(?i)\btap\b"), "the tap Feedback speaks of boiled water only");
        }

        // Every water line of Normal 3 (the Goal, the Hint, the Lesson and each Feedback) cites FL-13 and TY-58, and nothing
        // else.
        [Test]
        public void FloodNormal3_EveryWaterLine_CitesOnlyFL13AndTY58()
        {
            var path = Path.Combine(ScenarioFolder, "Flood/Normal/3.json");
            Assert.That(File.Exists(path), Is.True, path);
            var s = Load(path);
            var expected = new[] { "FL-13", "TY-58" };
            Assert.That(s.goal.sources, Is.EquivalentTo(expected), "the Goal");
            Assert.That(s.hint.sources, Is.EquivalentTo(expected), "the Hint");
            Assert.That(s.lesson.sources, Is.EquivalentTo(expected), "the Lesson");
            foreach (var c in s.choices)
                Assert.That(c.sources, Is.EquivalentTo(expected), c.id);
            Assert.That(AllSources(s).Distinct(), Is.EquivalentTo(expected));
        }

        // The Flood text in UIStrings follows the same rules as the Scenario files.
        [TestCase("ActOutDadWater", "Dad, water!")]
        [TestCase("ActOutMomMyBall", "Mom, my ball!")]
        public void FloodLines_MatchTheDraft_AndNameNoTyphoonWarning(string name, string line)
        {
            var strings = System.Type.GetType("DisasterSafety.Game.UIStrings, DisasterSafety.Game");
            Assert.That(strings?.GetField(name)?.GetValue(null), Is.EqualTo(line));
            Assert.That(ScenarioRules.NamesForbiddenInFlood(line), Is.False);
            Assert.That(ScenarioRules.NamesForbiddenInFlood("The Tanod says: " + line), Is.True, "the check finds a Tanod");
        }

        [Test]
        public void FloodText_NeverSaysDrop()
        {
            var checkedFiles = 0;
            foreach (var path in Files())
            {
                var scenario = Load(path);
                if (!scenario.TryGetLevel(out var level) || level.Episode != Episode.Flood) continue;
                checkedFiles++;
                foreach (var text in AllText(scenario).Where(t => t != null))
                    Assert.That(text, Does.Not.Match(@"(?i)\bdrops?\b"), path);
            }
            Assert.That(checkedFiles, Is.GreaterThan(0), "no Flood Scenario file");
        }

        [Test]
        public void EveryEpisode_CitesItsOwnResearch()
        {
            foreach (var path in Files())
            {
                var s = Load(path);
                Assert.That(s.TryGetLevel(out var level), Is.True, path);
                // Flood also cites the Typhoon findings it shares, such as TY-43 for plugs near water.
                var prefix = level.Episode == Episode.Fire ? "FI-" : level.Episode == Episode.Earthquake ? "EQ-"
                    : level.Episode == Episode.Typhoon ? "TY-" : level.Episode == Episode.Flood ? "(FL|TY)-" : null;
                Assert.That(prefix, Is.Not.Null, path + ": no research notes for " + level.Episode);
                foreach (var id in AllSources(s))
                    Assert.That(id, Does.Match("^" + prefix), path);
            }
        }

        [Test]
        public void EveryChoiceIcon_HasArt()
        {
            foreach (var path in Files())
            {
                var s = Load(path);
                foreach (var choice in s.choices)
                {
                    var icon = "Assets/Art/UI/" + choice.icon + ".png";
                    Assert.That(File.Exists(icon), Is.True, path + ": missing " + icon);
                }
            }
        }

        [Test]
        public void AllEarthquakeLevels_UseTheStudentFlow()
        {
            var levels = Files().Select(Load).Where(s => s.UsesActions && s.level.StartsWith("Earthquake/"))
                .Select(s => s.level).OrderBy(l => l).ToList();
            Assert.That(levels, Is.EqualTo(new[]
            {
                "Earthquake/Easy/1", "Earthquake/Easy/2", "Earthquake/Easy/3", "Earthquake/Hard/1", "Earthquake/Hard/2",
                "Earthquake/Hard/3", "Earthquake/Hard/4", "Earthquake/Hard/5", "Earthquake/Hard/6",
                "Earthquake/Hard/7",
                "Earthquake/Normal/1", "Earthquake/Normal/2", "Earthquake/Normal/3", "Earthquake/Normal/4",
                "Earthquake/Normal/5",
            }));
        }

        [Test]
        public void EasyLevel2_UsesTheStudentFlow_InTheCorridor_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Easy/2.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Corridor));
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.Corridor),
                Is.EquivalentTo(new[] { "cover", "stairs", "stay_low", "run_smoke", "hide_cr" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(new[] { "cover", "stairs" }));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_cover", "icon_stairs" }));
            // The rollout changes no Scenario text (docs/specs/earthquake-rollout.md, Data).
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Duck and cover your head",
                "Run to the stairs",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Duck down low. Cover your head with your arms or a book.",
                "Do not run while it shakes. Stay where you are and cover your head.",
            }));
        }

        [Test]
        public void EasyLevel3_UsesTheStudentFlow_InTheClassroomAfter_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Easy/3.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.ClassroomAfter));
            Assert.That(ScenarioSettings.ActionSpots(s.setting), Is.EquivalentTo(new[] { "stay", "walk" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(new[] { "stay", "walk" }));
            Assert.That(s.choices.Select(c => c.icon), Is.EqualTo(new[] { "icon_stay", "icon_teacher_walk" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("walk"));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Stay under the desk",
                "Walk out with your teacher",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[] { "Time to go", "" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "The shaking stopped. Now leave the classroom with your teacher.",
                "Walk out with your class. Follow your teacher to the evacuation area.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-19", "EQ-34", "EQ-35" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-34", "EQ-35", "EQ-37" }));
        }

        [Test]
        public void NormalLevel1_UsesTheStudentFlow_InTheBedroom_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Normal/1.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.Before));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Bedroom));
            Assert.That(ScenarioSettings.CanShake(s.setting), Is.False);
            // Fire Hard 1 to 3 share the bedroom and add their own spots (Bedroom_KeepsItsEarthquakeAndFireSpotsAndAddsTyphoonNormal3).
            Assert.That(ScenarioSettings.ActionSpots(s.setting),
                Is.SupersetOf(new[] { "picture", "low_shelf", "books_top" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(new[] { "picture", "low_shelf", "books_top" }));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_picture", "icon_low_shelf", "icon_books" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("low_shelf"));
            // The rollout changes no Scenario text (docs/specs/earthquake-rollout.md, Data).
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Hang a big picture over the bed",
                "Put heavy things on a low shelf",
                "Put books on top of the tall cabinet",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "A heavy picture can fall on your bed. Hang it somewhere else.",
                "Keep heavy things on low shelves, not high ones.",
                "Things up high can fall when it shakes. Keep them low.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-62" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-61" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-61", "EQ-31" }));
        }

        [Test]
        public void NormalLevel2_UsesTheStudentFlow_InTheHome_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Normal/2.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Home));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.Before));
            Assert.That(s.Shakes, Is.False);
            Assert.That(ScenarioSettings.ActionSpots(s.setting), Is.SupersetOf(new[]
            {
                "hidden", "go_bag", "toys",
                "glass", "sofa", "table",
                "own_way", "meeting_place", "meet_home", "phone_numbers", "tell_mom", "light_it",
            }));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "hidden", "go_bag", "toys" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_bag_hidden", "icon_go_bag", "icon_snack_toy" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("go_bag"));
            Assert.That(s.goal.text, Is.EqualTo("Get your go bag ready."));
            Assert.That(s.intro.text, Is.EqualTo("Your family is packing a go bag. Let's help!"));
            Assert.That(s.hint.text, Is.EqualTo("Think of what you need for 3 days."));
            Assert.That(s.lesson.text, Is.EqualTo("Pack a go bag before an earthquake. It should last 3 days and be easy to reach."));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Hide it under the boxes",
                "Pack water, food, a flashlight and a whistle",
                "Pack only snacks and toys",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[] { "", "", "Not ready yet" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Keep your go bag in a place that is easy to find.",
                "These help your family for 3 days. Keep the bag easy to reach.",
                "A go bag needs water, food and a light for 3 days.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-68" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-68", "EQ-69" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-68", "EQ-69" }));
        }

        [Test]
        public void NormalLevel3_UsesTheStudentFlow_InTheHome_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Normal/3.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Home));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.During));
            Assert.That(s.Shakes, Is.True);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "glass", "sofa", "table" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_glass_cabinet", "icon_sofa", "icon_strong_table" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("table"));
            Assert.That(s.goal.text, Is.EqualTo("Stay safe when the ground shakes at home."));
            Assert.That(s.intro.text, Is.EqualTo("You are in the living room. The ground is shaking!"));
            Assert.That(s.hint.text, Is.EqualTo("Is there something strong to hide under?"));
            Assert.That(s.lesson.text, Is.EqualTo("At home, Duck, Cover, and Hold under a strong table. Stay away from glass."));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Stand by the glass cabinet",
                "Lie down beside the sofa",
                "Duck under the strong table",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[] { "", "", "" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Glass and shelves can fall and break. Stay away from them.",
                "Lying beside furniture is not the safe way. Get under a strong table.",
                "Duck, Cover, and Hold under the table. Stay until the shaking stops.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-76" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-79", "EQ-75" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-74", "EQ-75", "EQ-13" }));
        }

        [Test]
        public void HardLevel1_UsesTheStudentFlow_InTheHome_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/1.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Home));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.Before));
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "own_way", "meeting_place", "meet_home", "phone_numbers" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_own_way", "icon_meet_park", "icon_meet_house", "icon_phone_numbers" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("meeting_place"));
            Assert.That(s.goal.text, Is.EqualTo("Make a family plan for earthquakes."));
            Assert.That(s.intro.text, Is.EqualTo("Your family is making an earthquake plan. Join in!"));
            Assert.That(s.hint.text, Is.EqualTo("Where will your family meet after it shakes?"));
            Assert.That(s.lesson.text, Is.EqualTo("Plan with your family. Agree on a meeting place and know a family number."));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Each of us finds our own way",
                "Agree on a meeting place",
                "Plan to meet back at home",
                "Keep numbers only in the phone",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[] { "Not ready yet", "", "", "Not ready yet" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Agree on one place to meet. Then you can find each other.",
                "Good plan. Also remember one family phone number.",
                "Your house may be damaged. Meet at an open place.",
                "Phones can be lost. Remember or write down a family number.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-64", "EQ-65" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-64", "EQ-67" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-94", "EQ-55" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-67" }));
        }

        [Test]
        public void NormalLevel4_UsesTheStudentFlow_InTheSchoolyard_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Normal/4.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.level, Is.EqualTo("Earthquake/Normal/4"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Schoolyard));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.During));
            Assert.That(s.Shakes, Is.True);
            Assert.That(s.choices.Select(choice => choice.action), Is.SubsetOf(ScenarioSettings.ActionSpots(s.setting)));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "tree", "field", "building" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_tree", "icon_field", "icon_building" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("field"));
            Assert.That(s.goal.text, Is.EqualTo("Stay safe when it shakes outside."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-80" }));
            Assert.That(s.intro.text, Is.EqualTo("It is recess. You are outside when the ground shakes!"));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text, Is.EqualTo("Where is there nothing that can fall on you?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-80", "EQ-81" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("Outside? Move to an open area, away from trees, posts and buildings."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-80", "EQ-81" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Hide under the big tree",
                "Go to the open field",
                "Run back into the building",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "",
                "",
                "Not safe yet",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Stay away from trees when the ground shakes.",
                "Move to an open area. Stay away from trees, posts and buildings.",
                "Stay away from buildings while it shakes. Go to an open area.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-81" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-80", "EQ-81" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-81", "EQ-80" }));
        }

        [Test]
        public void NormalLevel5_UsesTheStudentFlow_OnTheBeach_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Normal/5.json"));
            Assert.That(s.UsesActions, Is.True, "Normal 5 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Normal/5"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Beach));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes, Is.False);
            Assert.That(ScenarioSettings.ActionSpots(s.setting), Is.EqualTo(new[] { "watch", "high_ground", "wait" }));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "watch", "high_ground", "wait" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_watch_waves", "icon_high_ground", "icon_wait_beach" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("high_ground"));
            Assert.That(s.goal.text, Is.EqualTo("Stay safe near the sea after a strong earthquake."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-84" }));
            Assert.That(s.intro.text, Is.EqualTo("You are at the beach. The shaking stopped. The sea is going out!"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "EQ-85" }));
            Assert.That(s.hint.text, Is.EqualTo("The water can come back fast. Where can it not reach?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-86", "EQ-87" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("Near the sea, a strong earthquake can bring a tsunami. Go to high ground and stay until the all clear."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-84", "EQ-86", "EQ-89" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Stay and watch the waves",
                "Go to high ground right away",
                "Wait on the beach for news",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[] { "", "", "" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Never stay to watch for a tsunami. Go to high ground.",
                "A strong earthquake near the sea can bring a tsunami. Move to high ground now.",
                "Do not stay in low places by the sea. A warning may not come in time.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-88" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-84", "EQ-86" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-87" }));
        }

        [Test]
        public void HardLevel2_UsesTheStudentFlow_InTheSchoolyard_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/2.json"));
            Assert.That(s.UsesActions, Is.True);
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/2"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.Schoolyard));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.Before));
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices.Select(choice => choice.action), Is.SubsetOf(ScenarioSettings.ActionSpots(s.setting)));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "route_post", "route_tree", "route_field", "route_later" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(s.choices.Select(c => c.id)));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_route_post", "icon_route_tree", "icon_route_field", "icon_route_later" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("route_field"));
            Assert.That(s.goal.text, Is.EqualTo("Know your way out of school."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-53", "EQ-54" }));
            Assert.That(s.intro.text, Is.EqualTo("Your class is learning the evacuation route today."));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text, Is.EqualTo("Which way has nothing that can fall?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-56" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("Know your school exits. Learn the safe route to the evacuation area."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-53", "EQ-54" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Take the path by the post",
                "Walk the path under the tree",
                "Take the route across the field",
                "Find the way when it happens",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "",
                "",
                "",
                "Not ready yet",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Posts can fall when it shakes. Pick a route away from them.",
                "Trees can fall too. Choose a route in the open.",
                "This route goes to the evacuation area. Nothing can fall on it.",
                "Learn the route now, in drills. Then you will know it.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-56", "EQ-81" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-81", "EQ-56" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-54", "EQ-56" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-53", "EQ-71" }));
        }

        // Earthquake Hard 3 uses run_exit, elevator, shop_window and table. Fire Hard 5 starts one pixel left of
        // the Earthquake start and stops elsewhere, so it adds its own keys: one key names one Act-out.
        [Test]
        public void MallA_KeepsItsEarthquakeSpotsAndAddsFireHard5()
        {
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.MallA), Is.EqualTo(new[]
            {
                "run_exit", "elevator", "shop_window", "table",
                "fire_elevator", "exit_stairs", "fire_run_push", "back_toy",
            }));
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.MallB),
                Is.EqualTo(new[] { "stairs", "elevator", "run_push", "mall_wall" }));
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.MallA), Is.True, "Earthquake Hard 3 still shakes");
        }

        // The wording the researcher reviews for Fire Hard 5 (design H5, F7).
        [Test]
        public void FireHard5_KeepsItsWordingAndSources()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Fire/Hard/5.json"));
            Assert.That(s.level, Is.EqualTo("Fire/Hard/5"));
            Assert.That(s.StartsFireEffect, Is.True);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo("Get out of the mall safely with Mom."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FI-67" }));
            Assert.That(s.intro.text, Is.EqualTo("The fire bell is ringing in the mall! What will you do?"));
            Assert.That(s.intro.sources, Is.EqualTo(new[] { "FI-67" }));
            Assert.That(s.hint.text, Is.EqualTo("Look for the EXIT sign. Stay with Mom."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FI-66", "FI-69" }));
            Assert.That(s.lesson.text, Is.EqualTo("When the fire bell rings, get out and stay out. " +
                "Follow the EXIT signs with your family. Take the stairs, not the elevator. Walk quickly. Do not run."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FI-67", "FI-69", "FI-68", "FI-43" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Never take the elevator in a fire. Use the stairs.",
                "Do not run or push. Walk quickly and stay calm with Mom.",
                "You followed the EXIT sign with Mom and took the stairs. Once you are out, stay out.",
                "Leave the toy. Never go back for things in a fire.",
            }));
        }

        // The wording the researcher reviews for Fire Hard 6 (design H6, F7).
        [Test]
        public void FireHard6_KeepsItsWordingAndSources()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Fire/Hard/6.json"));
            Assert.That(s.level, Is.EqualTo("Fire/Hard/6"));
            Assert.That(s.StartsFireEffect, Is.True);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo("Stay back and get an adult to call 911."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FI-77", "FI-11" }));
            Assert.That(s.intro.text, Is.EqualTo("A neighbor's house is on fire! What will you do?"));
            Assert.That(s.intro.sources, Is.Empty);
            Assert.That(s.hint.text, Is.EqualTo("Stay far from the fire. Who can get help?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FI-16", "FI-77" }));
            Assert.That(s.lesson.text, Is.EqualTo("Fire grows very fast. Stay far away from a burning house. " +
                "Only firefighters go inside. Tell an adult to call 911. Say what is burning and where."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FI-16", "FI-11", "FI-77", "FI-78" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Do not go near to watch. Fire grows very fast.",
                "Do not stop to film a fire. Get an adult to call 911.",
                "Never go into a burning house. Only firefighters go inside.",
                "You stayed back and told Dad to call 911. He said what was burning and where.",
            }));
            Assert.That(s.choices[3].safe, Is.True, "Hard 6's Safe Choice is in slot 4");
        }

        // The wording the researcher reviews for Fire Hard 7 (design H7, F7).
        [Test]
        public void FireHard7_KeepsItsWordingAndSources()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Fire/Hard/7.json"));
            Assert.That(s.level, Is.EqualTo("Fire/Hard/7"));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.StartsFireEffect, Is.False, "the fire is out");
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.goal.text, Is.EqualTo("Go to the friendly Firefighter."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "FI-72", "FI-73" }));
            Assert.That(s.intro.text, Is.EqualTo("The fire is out. A Firefighter walks over. What will you do?"));
            Assert.That(s.intro.sources, Is.Empty);
            Assert.That(s.hint.text, Is.EqualTo("Firefighters are there to help you. Do not hide."));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "FI-72", "FI-71" }));
            Assert.That(s.lesson.text, Is.EqualTo("Firefighters are there to help you. Their gear may look strange. " +
                "Do not be afraid. Never hide from a firefighter. Never go back in for pets or things."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "FI-72", "FI-73", "FI-71", "FI-08", "FI-09" }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Never hide from a firefighter. Firefighters are there to help you.",
                "Never go back in for pets. Tell a firefighter about the cat.",
                "You went to the Firefighter with Mom. Firefighters are there to help.",
                "Do not go back home. Get out and stay out.",
            }));
            Assert.That(s.choices[2].safe, Is.True, "Hard 7's Safe Choice is in slot 3, so Hard moves it between slots");
        }

        static System.Type Strings() => System.Type.GetType("DisasterSafety.Game.UIStrings, DisasterSafety.Game");

        static readonly string[] StreetActOutLines =
        {
            "ActOutCall911", "ActOutDadCallsFire", "ActOutDadStayHere", "ActOutWeAreHere", "ActOutFirefighterComeWithMe",
        };

        // The Act-out lines of the street Levels, said by the Student, Dad and the Firefighter.
        [TestCase("ActOutCall911", "Dad, please call 911!")]
        [TestCase("ActOutDadCallsFire", "A house is on fire in Barangay Baluan!")]
        [TestCase("ActOutDadStayHere", "Stay here with me.")]
        [TestCase("ActOutWeAreHere", "Hello! We are here!")]
        [TestCase("ActOutFirefighterComeWithMe", "Hi! Come with me.")]
        public void FireStreet_ActOutLines_MatchTheApprovedWording(string name, string line)
        {
            Assert.That(Strings()?.GetField(name)?.GetRawConstantValue(), Is.EqualTo(line), name);
        }

        // Every sentence of the street Levels and their Act-out lines has at most 12 words.
        [TestCase("Fire/Hard/6.json")]
        [TestCase("Fire/Hard/7.json")]
        public void FireStreetLevels_KeepEverySentenceShort(string file)
        {
            var s = Load(Path.Combine(ScenarioFolder, file));
            var lines = new[] { s.goal.text, s.intro.text, s.hint.text, s.lesson.text }
                .Concat(s.choices.Select(c => c.label)).Concat(s.choices.Select(c => c.feedback))
                .Concat(StreetActOutLines.Select(name => (string)Strings().GetField(name).GetRawConstantValue()));
            foreach (var line in lines)
                foreach (var sentence in System.Text.RegularExpressions.Regex.Split(line, @"(?<=[.!?])\s+"))
                    Assert.That(sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length,
                        Is.LessThanOrEqualTo(12), sentence);
        }

        [Test]
        public void HardLevel3_UsesTheStudentFlow_InTheMallFoodCourt_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/3.json"));
            Assert.That(s.UsesActions, Is.True, "Hard 3 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/3"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.MallA));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.During));
            Assert.That(s.Shakes, Is.True);
            var ids = new[] { "run_exit", "elevator", "shop_window", "table" };
            Assert.That(ScenarioSettings.ActionSpots(s.setting), Is.SupersetOf(ids));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_door", "icon_elevator", "icon_shop_window", "icon_strong_table" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("table"));
            Assert.That(s.goal.text,
                Is.EqualTo("Stay safe when it shakes at the mall."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-16" }));
            Assert.That(s.intro.text,
                Is.EqualTo("You are at the mall food court. The ground is shaking!"));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text,
                Is.EqualTo("Is there a strong table near you?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-75" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("In the mall, Duck, Cover, and Hold. Stay away from glass and elevators."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-74", "EQ-76", "EQ-78" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Run to the mall exit",
                "Ride the elevator down",
                "Stand by the glass shop window",
                "Duck under the food court table",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "Not safe yet",
                "",
                "",
                "",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Do not run while it shakes. Take cover where you are.",
                "Never use the elevator in an earthquake. Take cover first.",
                "Glass can break and fall. Stay away from shop windows.",
                "Duck, Cover, and Hold. Stay until the shaking stops.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-77", "EQ-16", "EQ-74" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-78" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-14", "EQ-76" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-74", "EQ-75", "EQ-13" }));
        }

        [Test]
        public void HardLevel4_UsesTheStudentFlow_OnTheWayOutOfTheMall_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/4.json"));
            Assert.That(s.UsesActions, Is.True, "Hard 4 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/4"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.MallB));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes, Is.False);
            var ids = new[] { "stairs", "elevator", "run_push", "mall_wall" };
            Assert.That(ScenarioSettings.ActionSpots(s.setting), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_stairs", "icon_elevator", "icon_run_push", "icon_mall_wall" }));
            Assert.That(s.SafeChoice.id, Is.EqualTo("stairs"));
            Assert.That(s.goal.text,
                Is.EqualTo("Leave the mall safely after the shaking."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-92" }));
            Assert.That(s.intro.text,
                Is.EqualTo("The shaking stopped. Everyone is leaving the mall."));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text,
                Is.EqualTo("What is the safe way down after an earthquake?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-92" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("After the shaking, use the stairs and walk out. Wait in an open area."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-92", "EQ-38" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Take the stairs to the assembly area",
                "Take the elevator down",
                "Run and push to get out",
                "Wait by the mall wall outside",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "",
                "",
                "Not safe yet",
                "Not safe yet",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Walk, do not run. Go to the open parking area.",
                "Do not use elevators after an earthquake. Use the stairs.",
                "Walk fast, but do not run or push.",
                "Things can fall from the building. Move to the open area.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-92", "EQ-36", "EQ-38" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-92" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-92", "EQ-36" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-94", "EQ-81" }));
        }

        [Test]
        public void HardLevel5_OffersWaitingBesideMomAndCallingForHelp()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/5.json"));
            Assert.That(s.UsesActions, Is.True, "Hard 5 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/5"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.HomeAfter));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.choices[2].id, Is.EqualTo("wait_for_mom"));
            var ids = new[] { "pull_up", "call_adult", "wait_for_mom", "leave" };
            Assert.That(ScenarioSettings.ActionSpots(s.setting),
                Is.EqualTo(new[]
                {
                    "pull_up", "call_adult", "wait_for_mom", "leave",
                    "no_go_bag", "toys", "push_past_mom", "go_bag",
                    // Flood Hard 5 and Hard 6 add their own keys last (HomeAfter_KeepsTheEarthquakeKeys_ThenAddsFloodHard5And6s).
                    "eat_bread", "wipe_bread", "give_bread", "feed_cat",
                    "tv_on", "plug_fan", "flip_switch", "wait_electrician",
                }));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(ids));
            Assert.That(s.SafeChoice.id, Is.EqualTo("call_adult"));
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_pull_up", "icon_call_adult", "icon_wait_for_mom", "icon_door" }));
            Assert.That(s.goal.text, Is.EqualTo("Help when someone is hurt after an earthquake."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-90" }));
            Assert.That(s.intro.text, Is.EqualTo("The shaking stopped. Someone in your family hurt their leg."));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text, Is.EqualTo("Who can help them the right way?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-90" }));
            Assert.That(s.lesson.text, Is.EqualTo("After the shaking, check yourself and others. Get help for anyone who is hurt."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-90" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Pull them up to walk",
                "Call a grown-up for help",
                "Wait for Mom to get up.",
                "Leave them and go outside",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "Not safe yet",
                "",
                "",
                "",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Do not move them. Keep them still and get help.",
                "Good. Keep them still and get help from an adult.",
                "Keep Mom still and get help.",
                "Stay and call for help. They need an adult.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-90" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-90", "EQ-72" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-90" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-90" }));
        }

        [Test]
        public void HomeAfter_ActOutLines_MatchTheSpec()
        {
            var strings = System.Type.GetType("DisasterSafety.Game.UIStrings, DisasterSafety.Game");
            Assert.That(strings, Is.Not.Null);
            Assert.That(strings.GetField("ActOutStayStill")?.GetRawConstantValue(),
                Is.EqualTo("Stay still, Mom."), "the Act-out line by Mom matches the spec");
            Assert.That(strings.GetField("ActOutHelp")?.GetRawConstantValue(), Is.EqualTo("Help!"));
        }

        [Test]
        public void HardLevel6_OffersWalkingOutWithTheGoBag()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/6.json"));
            Assert.That(s.UsesActions, Is.True, "Hard 6 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/6"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.HomeAfter));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes, Is.False);
            var ids = new[] { "no_go_bag", "toys", "push_past_mom", "go_bag" };
            Assert.That(ScenarioSettings.ActionSpots(s.setting),
                Is.EqualTo(new[]
                {
                    "pull_up", "call_adult", "wait_for_mom", "leave",
                    "no_go_bag", "toys", "push_past_mom", "go_bag",
                    // Flood Hard 5 and Hard 6 add their own keys last (HomeAfter_KeepsTheEarthquakeKeys_ThenAddsFloodHard5And6s).
                    "eat_bread", "wipe_bread", "give_bread", "feed_cat",
                    "tv_on", "plug_fan", "flip_switch", "wait_electrician",
                }));
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(ids));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(ids));
            Assert.That(s.SafeChoice.id, Is.EqualTo("go_bag"));
            Assert.That(s.choices.Select(c => c.icon), Is.Unique);
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_no_go_bag", "icon_toy_car", "icon_push_past_mom", "icon_go_bag" }));
            Assert.That(s.goal.text, Is.EqualTo("Leave home safely after the earthquake."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-92" }));
            Assert.That(s.intro.text, Is.EqualTo("Your family must leave the house. What do you bring?"));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text, Is.EqualTo("What did your family pack for 3 days?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-68", "EQ-93" }));
            Assert.That(s.lesson.text, Is.EqualTo("Bring your go bag and walk out. Expect aftershocks."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-93", "EQ-92", "EQ-42" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Leave without the go bag",
                "Run back in for your toys",
                "Push past Mom at the door.",
                "Grab the go bag and walk out",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "Not ready yet",
                "Not safe yet",
                "Not ready yet",
                "",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Your go bag has what you need. Bring it with you.",
                "Do not go back in. Aftershocks can come. Walk out now.",
                "Walk out. Do not run or push.",
                "Your family left a note. Bring your go bag and walk out.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-93", "EQ-68" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-43", "EQ-42", "EQ-92" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-92" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-93", "EQ-92" }));
        }

        [Test]
        public void HardLevel7_UsesTheStudentFlow_InTheEvacuationArea_WithItsTextUnchanged()
        {
            var s = Load(Path.Combine(ScenarioFolder, "Earthquake/Hard/7.json"));
            Assert.That(s.UsesActions, Is.True, "Hard 7 uses the Student flow");
            Assert.That(s.level, Is.EqualTo("Earthquake/Hard/7"));
            Assert.That(s.setting, Is.EqualTo(ScenarioSettings.EvacuationArea));
            Assert.That(s.phase, Is.EqualTo(ScenarioPhases.After));
            Assert.That(s.Shakes, Is.False);
            var actions = new[] { "go_home", "radio", "rumor", "phone_all_day" };
            Assert.That(ScenarioSettings.ActionSpots(s.setting).Take(4), Is.EqualTo(actions), "Hard 7's keys come first");
            Assert.That(s.choices.Select(c => c.id), Is.EqualTo(new[] { "go_home", "radio", "rumor", "phone" }));
            Assert.That(s.choices.Select(c => c.action), Is.EqualTo(actions));
            Assert.That(s.SafeChoice.id, Is.EqualTo("radio"));
            Assert.That(s.choices.Select(c => c.icon),
                Is.EqualTo(new[] { "icon_go_home", "icon_radio", "icon_rumor", "icon_phone_all_day" }));
            foreach (var icon in s.choices.Select(c => c.icon))
                Assert.That(File.Exists("Assets/Art/UI/" + icon + ".png"), Is.True, icon + " has art");
            Assert.That(s.goal.text, Is.EqualTo("Stay safe at the evacuation area."));
            Assert.That(s.goal.sources, Is.EqualTo(new[] { "EQ-54" }));
            Assert.That(s.intro.text, Is.EqualTo("You are at the evacuation area. Your family is here!"));
            Assert.That(s.intro.sources, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(s.hint.text, Is.EqualTo("Where can you get true news?"));
            Assert.That(s.hint.sources, Is.EqualTo(new[] { "EQ-95" }));
            Assert.That(s.lesson.text,
                Is.EqualTo("Stay with your family. Listen to trusted news and do not go back inside."));
            Assert.That(s.lesson.sources, Is.EqualTo(new[] { "EQ-64", "EQ-95", "EQ-94" }));
            Assert.That(s.choices.Select(c => c.label), Is.EqualTo(new[]
            {
                "Go home now to get things",
                "Listen to the radio for news",
                "Share news you heard from others",
                "Call friends on the phone all day",
            }));
            Assert.That(s.choices.Select(c => c.heading ?? ""), Is.EqualTo(new[]
            {
                "Not safe yet",
                "",
                "",
                "Not ready yet",
            }));
            Assert.That(s.choices.Select(c => c.feedback), Is.EqualTo(new[]
            {
                "Do not go back into a damaged house. Wait until it is safe.",
                "Listen to official news. Wait until it is safe.",
                "Get news from trusted sources. Do not spread rumors.",
                "Use the phone only when you need it.",
            }));
            Assert.That(s.choices[0].sources, Is.EqualTo(new[] { "EQ-94", "EQ-43" }));
            Assert.That(s.choices[1].sources, Is.EqualTo(new[] { "EQ-95", "EQ-94" }));
            Assert.That(s.choices[2].sources, Is.EqualTo(new[] { "EQ-95" }));
            Assert.That(s.choices[3].sources, Is.EqualTo(new[] { "EQ-95" }));
        }

        // Earthquake Hard 5 and Hard 6 keep their eight home_after keys first. Flood Hard 5 (wet bread) and Hard 6 (power
        // after the flood) add their own eight last, in the order of their Choices. home_after still cannot shake.
        [Test]
        public void HomeAfter_KeepsTheEarthquakeKeys_ThenAddsFloodHard5And6s()
        {
            Assert.That(ScenarioSettings.ActionSpots(ScenarioSettings.HomeAfter), Is.EqualTo(new[]
            {
                "pull_up", "call_adult", "wait_for_mom", "leave",
                "no_go_bag", "toys", "push_past_mom", "go_bag",
                "eat_bread", "wipe_bread", "give_bread", "feed_cat",
                "tv_on", "plug_fan", "flip_switch", "wait_electrician",
            }));
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.HomeAfter), Is.False);
        }

        // Earthquake Hard 7 keeps its four keys first, and Typhoon Hard 5 adds its own four after them: one key names one
        // Act-out, so Earthquake's go_home is not reused for "Go home with the neighbors". Flood Hard 4 adds its own four
        // last, in the order of its Choices. Keys belong to one Setting, so this keep_playing is the evacuation area's own
        // Act-out, beside Typhoon Normal 5's in the home.
        [Test]
        public void EvacuationArea_KeepsEarthquakeHard7SpotsAndAddsTyphoonHard5_AndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("evacuation_area"), Is.True);
            Assert.That(ScenarioSettings.ActionArtKey("evacuation_area"), Is.EqualTo("evacuation_area_v2"));
            Assert.That(ScenarioSettings.ActionSpots("evacuation_area"), Is.EqualTo(new[]
            {
                "go_home", "radio", "rumor", "phone_all_day",
                "follow_neighbors", "wait_tanod", "run_play", "find_friend",
                "wipe_shirt", "wash_feet", "keep_playing", "let_dry",
            }));
            Assert.That(ScenarioSettings.HasActionSpot(ScenarioSettings.Home, "keep_playing"), Is.True,
                "Typhoon Normal 5 keeps its own keep_playing in the home");
            Assert.That(ScenarioSettings.CanShake("evacuation_area"), Is.False);
        }

        [Test]
        public void EvacuationArea_ActOutLine_MatchesTheSpec()
        {
            var strings = System.Type.GetType("DisasterSafety.Game.UIStrings, DisasterSafety.Game");
            Assert.That(strings, Is.Not.Null);
            Assert.That(strings.GetField("ActOutDidYouHear")?.GetRawConstantValue(), Is.EqualTo("Did you hear...?"),
                "the rumor Act-out line matches spec item 7");
        }

        [Test]
        public void EverySetting_HasArt()
        {
            foreach (var path in Files())
            {
                var background = "Assets/Art/Level/v2/bg_" + Load(path).setting + ".png";
                Assert.That(File.Exists(background), Is.True, path + ": missing " + background);
            }
        }

        [Test]
        public void EveryScenario_PassesTheScenarioRules()
        {
            foreach (var path in Files())
                Assert.That(ScenarioRules.Problems(Load(path)), Is.Empty, path);
        }

        [Test]
        public void EveryScenario_IsStoredUnderItsOwnLevelPath()
        {
            foreach (var path in Files())
            {
                var s = Load(path);
                var expected = Path.Combine(ScenarioFolder, s.level + ".json").Replace('\\', '/');
                Assert.That(path.Replace('\\', '/'), Is.EqualTo(expected));
            }
        }

        [Test]
        public void EverySource_IsAFindingInTheResearchNotes()
        {
            var notes = string.Join("\n", Directory.GetFiles(ResearchFolder, "*.md").Select(File.ReadAllText));
            var known = new HashSet<string>(Regex.Matches(notes, @"^- ([A-Z]{2}-\d{2}):", RegexOptions.Multiline)
                .Cast<Match>().Select(m => m.Groups[1].Value));
            Assert.That(known, Is.Not.Empty, "no findings found in " + ResearchFolder);

            foreach (var path in Files())
            foreach (var id in AllSources(Load(path)))
                Assert.That(known, Does.Contain(id), path + " cites an unknown finding");
        }

        [Test]
        public void EveryCharacter_IsInThePixelFont()
        {
            // A Lua-escaped glyph such as def("\"", ...) is the character after the backslash.
            var glyphs = new HashSet<char>(Regex.Matches(File.ReadAllText(FontScript), "def\\(\"(\\\\.|[^\"\\\\])\"")
                .Cast<Match>().Select(m => m.Groups[1].Value[m.Groups[1].Value.Length - 1]));
            foreach (var path in Files())
            foreach (var text in AllText(Load(path)).Where(t => t != null))
            foreach (var ch in text)
                Assert.That(glyphs, Does.Contain(ch), path + ": '" + ch + "' in \"" + text + "\"");
        }

        [Test]
        public void Sentences_StayShortForYoungReaders()
        {
            foreach (var path in Files())
            foreach (var text in AllText(Load(path)).Where(t => !string.IsNullOrWhiteSpace(t)))
            foreach (var sentence in Regex.Split(text, @"(?<=[.!?])\s+"))
            {
                var words = sentence.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
                Assert.That(words, Is.LessThanOrEqualTo(MaxWordsPerSentence), path + ": \"" + sentence + "\"");
            }
        }

        [Test]
        public void SafetyWording_IsDuckCoverAndHold()
        {
            foreach (var path in Files())
            {
                var scenario = Load(path);
                if (!scenario.TryGetLevel(out var level) || level.Episode != Episode.Earthquake) continue;
                foreach (var text in AllText(scenario).Where(t => t != null))
                {
                    // The slogan is "Duck, Cover, and Hold". "Hold on to it" alone is PHIVOLCS wording (EQ-11).
                    Assert.That(text, Does.Not.Match(@"(?i)\bdrop\b"), path);
                    Assert.That(text, Does.Not.Match(@"(?i)cover,? and hold on"), path);
                }
            }
        }
    }
}
