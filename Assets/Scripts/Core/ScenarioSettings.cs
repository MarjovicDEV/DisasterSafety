using System;
using System.Collections.Generic;
using System.Linq;

namespace DisasterSafety.Core
{
    /// <summary>The supported Settings and their shaking capabilities.</summary>
    public static class ScenarioSettings
    {
        public const string Classroom = "classroom";
        public const string Corridor = "corridor";
        public const string ClassroomAfter = "classroom_after";
        public const string Bedroom = "bedroom";
        public const string HomeNight = "home_night";
        public const string Kitchen = "kitchen";
        public const string Yard = "yard";
        public const string Home = "home";
        public const string Schoolyard = "schoolyard";
        public const string Beach = "beach";
        public const string MallA = "mall_a";
        public const string MallB = "mall_b";
        public const string HomeAfter = "home_after";
        public const string EvacuationArea = "evacuation_area";
        public const string Street = "street";
        public const string StreetAfter = "street_after";
        public const string StreetStorm = "street_storm";
        public const string Coast = "coast";
        public const string Creek = "creek";

        public static IReadOnlyList<string> All { get; } =
            Array.AsReadOnly(new[]
            {
                Classroom, Corridor, ClassroomAfter, Bedroom, Home, HomeNight, Kitchen, Schoolyard, Beach,
                MallA, MallB, HomeAfter, EvacuationArea, Yard, Street, StreetAfter, StreetStorm, Coast,
                Creek,
            });

        public static bool IsKnown(string key) => All.Contains(key);

        /// <summary>The art group the Student's flow uses for a Setting, e.g. "classroom" becomes "classroom_v2".</summary>
        public static string ActionArtKey(string setting) => setting + "_v2";

        /// <summary>The action keys (one Act-out each) a Scenario with actions may name in a Setting.</summary>
        public static IReadOnlyList<string> ActionSpots(string setting)
        {
            switch (setting)
            {
                case Classroom: return ClassroomSpots;
                case Corridor: return CorridorSpots;
                case ClassroomAfter: return ClassroomAfterSpots;
                case Bedroom: return BedroomSpots;
                case Home: return HomeSpots;
                case HomeNight: return HomeNightSpots;
                case Kitchen: return KitchenSpots;
                case Yard: return YardSpots;
                case Schoolyard: return SchoolyardSpots;
                case Beach: return BeachSpots;
                case MallA: return MallASpots;
                case MallB: return MallBSpots;
                case HomeAfter: return HomeAfterSpots;
                case EvacuationArea: return EvacuationAreaSpots;
                case Street: return StreetSpots;
                case StreetAfter: return StreetAfterSpots;
                case StreetStorm: return StreetStormSpots;
                case Coast: return CoastSpots;
                case Creek: return CreekSpots;
                default: return System.Array.Empty<string>();
            }
        }

        public static bool HasActionSpot(string setting, string action) => ActionSpots(setting).Contains(action);

        // Earthquake Easy 1 uses door and desk. Fire Normal 1 reuses desk and adds line_up and bag.
        // Typhoon Normal 1 adds walk_home, stay_teacher and wait_gate.
        static readonly string[] ClassroomSpots = { "door", "desk", "line_up", "bag", "walk_home", "stay_teacher", "wait_gate" };
        static readonly string[] CorridorSpots = { "cover", "stairs", "stay_low", "run_smoke", "hide_cr" };
        static readonly string[] ClassroomAfterSpots = { "stay", "walk" };
        // Earthquake Normal 1 uses picture, low_shelf and books_top. Fire Hard 1 adds hide_bed, crawl_low,
        // run_standing and get_toy, Hard 2 adds open_door, feel_door, hide_closet and wait_bed, and Hard 3 adds
        // jump_window, block_signal, open_hot_door and take_video (its door is opened from beside it). Typhoon
        // Normal 3 adds living_room, watch_window and open_window.
        static readonly string[] BedroomSpots =
        {
            "picture", "low_shelf", "books_top",
            "hide_bed", "crawl_low", "run_standing", "get_toy",
            "open_door", "feel_door", "hide_closet", "wait_bed",
            "jump_window", "block_signal", "open_hot_door", "take_video",
            "living_room", "watch_window", "open_window",
        };

        // Fire Easy 2 uses tell_mom and play_candle. Typhoon Hard 3 adds flashlight_on, light_candle, check_lights and
        // phone_games: the power is out at night in the storm.
        static readonly string[] HomeNightSpots =
        {
            "tell_mom", "play_candle",
            "flashlight_on", "light_candle", "check_lights", "phone_games",
        };
        // Fire Easy 3 uses call_mom and move_pot. Fire Normal 4 uses shout_out, water and carry_pan. Flood Normal 3 (design N3,
        // boiled water) adds drink_drum, drink_tap and drink_boiled last, in the order of its Choices; Fire Normal 4's water
        // throws water on the pan Flames, so it is not reused.
        static readonly string[] KitchenSpots =
        {
            "call_mom", "move_pot", "shout_out", "water", "carry_pan",
            "drink_drum", "drink_tap", "drink_boiled",
        };
        // Fire Hard 4 uses the first four keys. Typhoon Easy 2 adds bring_inside and play_ball. Typhoon Hard 7 (design
        // H7, the broken shed) adds its own four after them. Flood Normal 1 (the ball in the still Floodwater) adds
        // leave_ball, wade_ball and splash_water; Typhoon Easy 2's play_ball is a different Act-out, so it is not reused.
        static readonly string[] YardSpots =
        {
            "run_help", "stop_drop_roll", "beat_hands", "wave_arms",
            "bring_inside", "play_ball",
            "stay_mom", "roof_sheet", "enter_shed", "sweep_glass",
            "leave_ball", "wade_ball", "splash_water",
            // Flood Easy 3 (design E3, rainwater in a can and a tire, after the rain) adds its own two keys last.
            "leave_water", "tip_water",
        };
        // Typhoon Easy 1 adds tell_news and cartoons, and Easy 3 adds flashlight_bag and play_flashlight. Fire
        // Easy 1's tell_mom is a different Act-out (around the lighter), so it is not reused. Typhoon Normal 5 adds
        // tell_tanod, keep_playing and see_tanod; Earthquake Normal 2's toys packs the toy, so it is not reused.
        // Typhoon Normal 2 adds walk_school, play_rain and do_module, and Normal 4 adds pick_mangoes,
        // bring_clothes and stay_inside. Hard 4, the eye of the storm, adds go_play, get_bike, listen_radio and
        // visit_friend. Flood Normal 2 adds unplug_fan, tell_dad_water and wipe_water; Fire's tell_dad goes outside, so it
        // is not reused.
        // Flood Easy 1 adds bag_floor and bag_up, and Normal 5 adds go_riverbank, stay_home and go_bridge. Flood Hard 1 adds
        // wait_for_water, back_for_toy, leave_now and finish_game; Typhoon Hard 1's back_for_toy is on street_storm.
        static readonly string[] HomeSpots =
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
        };

        // Flood Normal 4 adds wait_teacher, cross_water and shoes_off. Typhoon Normal 1's stay_teacher is in the classroom,
        // so it is not reused.
        static readonly string[] SchoolyardSpots =
        {
            "tree", "field", "building",
            "route_post", "route_tree", "route_field", "route_later",
            "stay_class", "go_home", "back_bag",
            "wait_teacher", "cross_water", "shoes_off",
        };

        static readonly string[] BeachSpots = { "watch", "high_ground", "wait" };

        // Earthquake Hard 3 uses run_exit, elevator, shop_window and table. Fire Hard 5 starts at x 229 and stops
        // elsewhere, so it adds fire_elevator, exit_stairs, fire_run_push and back_toy.
        static readonly string[] MallASpots =
        {
            "run_exit", "elevator", "shop_window", "table",
            "fire_elevator", "exit_stairs", "fire_run_push", "back_toy",
        };

        static readonly string[] MallBSpots = { "stairs", "elevator", "run_push", "mall_wall" };

        // Earthquake Hard 5 and Hard 6 use the first eight. Flood Hard 5 (design H5, wet bread) and Hard 6 (design H6, power
        // after the flood) add their own keys last, in the order of their Choices: one key names one Act-out.
        static readonly string[] HomeAfterSpots =
        {
            "pull_up", "call_adult", "wait_for_mom", "leave",
            "no_go_bag", "toys", "push_past_mom", "go_bag",
            "eat_bread", "wipe_bread", "give_bread", "feed_cat",
            "tv_on", "plug_fan", "flip_switch", "wait_electrician",
        };

        // Earthquake Hard 7 uses the first four. Typhoon Hard 5 (design H5, waiting for the all-clear) adds its own four
        // after them: one key names one Act-out, so Earthquake's go_home is not reused. Flood Hard 4 (design H4, washing
        // feet that touched floodwater) adds wipe_shirt, wash_feet, keep_playing and let_dry last, in the order of its
        // Choices. Keys belong to one Setting, so this keep_playing is the evacuation area's own Act-out, not Typhoon
        // Normal 5's in the home.
        static readonly string[] EvacuationAreaSpots =
        {
            "go_home", "radio", "rumor", "phone_all_day",
            "follow_neighbors", "wait_tanod", "run_play", "find_friend",
            "wipe_shirt", "wash_feet", "keep_playing", "let_dry",
        };

        // Fire Hard 6: the neighbor's house burns across the road. Flood Hard 7 (design H7, after the flood, on bg_street
        // because bg_street_after shows fire damage) adds stay_home_mom, see_flooded, play_mud and pick_things last. Keys
        // belong to one Setting, so stay_home_mom is the street's own Act-out, not the storm street's stay_home.
        static readonly string[] StreetSpots =
        {
            "call_911", "go_watch", "film_it", "run_inside",
            "stay_home_mom", "see_flooded", "play_mud", "pick_things",
            // Flood Easy 2 (design E2, the wrapper by the canal, before the rain) adds its own two keys last.
            "trash_bin", "throw_canal",
        };
        // Fire Hard 7: the Student's own street after the fire.
        static readonly string[] StreetAfterSpots = { "go_firefighter", "hide_firefighter", "back_cat", "run_home" };
        // Typhoon Hard 1: the Fire street redrawn for the storm, with the evacuation route sign.
        // Typhoon Hard 6 (design H6, the fallen wire) adds its own four after them. Flood Hard 2 (the moving water on the
        // low road) adds high_road, cross_water, flooded_bridge and wade_barefoot last. Keys belong to one Setting, so
        // this cross_water is the street's own Act-out, not Flood Normal 4's in the schoolyard.
        static readonly string[] StreetStormSpots =
        {
            "evac_route", "back_for_toy", "run_ahead", "stay_home",
            "poke_stick", "move_branch", "puddle", "tell_dad_wire",
            "high_road", "cross_water", "flooded_bridge", "wade_barefoot",
        };
        // Typhoon Hard 2: a seaside road in a Storm Surge, a Setting of its own beside the Earthquake beach.
        static readonly string[] CoastSpots = { "evac_center", "watch_waves", "swim", "shells" };
        // Flood Hard 3 (design H3): a high, fast creek after the rain, a Setting of its own. Its keys follow the order of
        // its Choices. Typhoon Normal 1's walk_home is in the classroom, so this walk_home is the creek's own Act-out.
        static readonly string[] CreekSpots = { "swim_creek", "fish_edge", "throw_stones", "walk_home" };

        public static bool CanShake(string key) =>
            key == Classroom || key == Corridor || key == Home || key == Schoolyard || key == MallA;
    }
}
