using System;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Tests
{
    public class ScenarioTests
    {
        [Test]
        public void EasyLevel_AcceptsTwoChoices()
        {
            var scenario = TestScenarios.Classroom();
            Assert.That(ScenarioRules.Problems(scenario), Is.Empty);
        }

        [Test]
        public void ValidScenario_HasNoProblems()
        {
            Assert.That(ScenarioRules.Problems(TestScenarios.Classroom()), Is.Empty);
        }

        [Test]
        public void UnknownSetting_IsAProblem()
        {
            var s = TestScenarios.Classroom();
            s.setting = "gym";
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Setting 'gym' has no scene art."));
        }

        [TestCase(ScenarioSettings.Classroom, true)]
        [TestCase(ScenarioSettings.Corridor, true)]
        [TestCase(ScenarioSettings.Home, true)]
        [TestCase(ScenarioSettings.Schoolyard, true)]
        [TestCase(ScenarioSettings.MallA, true)]
        [TestCase(ScenarioSettings.MallB, false)]
        [TestCase(ScenarioSettings.HomeAfter, false)]
        [TestCase(ScenarioSettings.EvacuationArea, false)]
        [TestCase(ScenarioSettings.ClassroomAfter, false)]
        [TestCase(ScenarioSettings.Bedroom, false)]
        [TestCase(ScenarioSettings.Beach, false)]
        [TestCase("street_storm", false)]
        [TestCase("coast", false)]
        [TestCase("creek", false)]
        public void CanShake_OnlyForSettingsWithAShaker(string setting, bool shakes)
        {
            Assert.That(ScenarioSettings.CanShake(setting), Is.EqualTo(shakes));
        }

        [Test]
        public void UnknownPhase_IsAProblem()
        {
            var s = TestScenarios.Classroom();
            s.phase = "later";
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Phase 'later' must be before, during or after."));
        }

        [Test]
        public void DuringScenario_WithStillSetting_IsAProblem()
        {
            var s = TestScenarios.Classroom();
            s.phase = ScenarioPhases.During;
            s.setting = ScenarioSettings.ClassroomAfter;
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Setting 'classroom_after' cannot shake for a during Scenario."));
        }

        [Test]
        public void ScenarioWithoutActions_IsAProblem()
        {
            var s = TestScenarios.Classroom();
            foreach (var c in s.choices) c.action = string.Empty;
            Assert.That(s.UsesActions, Is.False);
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Choice 'run' needs an action."));
        }

        [Test]
        public void ScenarioWithAnActionOnEveryChoice_IsValid()
        {
            var s = TestScenarios.Classroom();
            Assert.That(s.UsesActions, Is.True);
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [Test]
        public void OneChoiceWithoutAnAction_IsAProblem()
        {
            var s = TestScenarios.Classroom();
            s.choices[0].action = string.Empty;
            Assert.That(s.UsesActions, Is.False);
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Choice 'run' needs an action."));
        }

        [Test]
        public void Choice_NeedsAnIcon()
        {
            var s = TestScenarios.Classroom();
            s.choices[1].icon = " ";
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Choice 'desk' needs an icon."));
        }

        [Test]
        public void Action_MustBeAnActionSpotOfTheSetting()
        {
            var s = TestScenarios.Classroom();
            s.choices[1].action = "roof";
            Assert.That(ScenarioRules.Problems(s), Has.Some.Contains("action 'roof'"));

            var corridor = TestScenarios.Classroom();
            corridor.setting = ScenarioSettings.Corridor;
            Assert.That(ScenarioRules.Problems(corridor), Has.Some.Contains("is not an action spot in Setting 'corridor'"));
        }

        [TestCase("before", false)]
        [TestCase("during", true)]
        [TestCase("after", false)]
        public void OnlyDuringScenariosShake(string phase, bool shakes)
        {
            var s = TestScenarios.Classroom();
            s.phase = phase;
            Assert.That(s.Shakes, Is.EqualTo(shakes));
            Assert.That(s.StartsFireEffect, Is.False, "an Earthquake Scenario never starts the Fire effect");
            Assert.That(s.StartsTyphoonEffect, Is.False, "an Earthquake Scenario never starts the Typhoon effect");
            Assert.That(s.StartsFloodEffect, Is.False, "an Earthquake Scenario never starts the Flood effect");
        }

        [TestCase("before", false)]
        [TestCase("during", true)]
        [TestCase("after", false)]
        public void TyphoonDuringScenario_StartsTheTyphoonEffect_AndNeverShakes(string phase, bool typhoon)
        {
            var s = TestScenarios.Classroom("Typhoon/Normal/1");
            s.phase = phase;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFireEffect, Is.False);
            Assert.That(s.StartsTyphoonEffect, Is.EqualTo(typhoon));
            Assert.That(s.StartsFloodEffect, Is.False);
        }

        [TestCase("before", false)]
        [TestCase("during", true)]
        [TestCase("after", false)]
        public void FloodDuringScenario_StartsTheFloodEffect_AndNeverShakes(string phase, bool flood)
        {
            var s = TestScenarios.Classroom("Flood/Normal/2");
            s.phase = phase;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFireEffect, Is.False);
            Assert.That(s.StartsTyphoonEffect, Is.False);
            Assert.That(s.StartsFloodEffect, Is.EqualTo(flood));
        }

        // Flood Hard 3 (design H3): the creek is a known Setting that cannot shake, and a Flood "during" Scenario there
        // starts the Flood effect, so it is not a problem that the creek has no shaker.
        [Test]
        public void FloodDuringScenario_OnTheCreek_StartsTheFloodEffect_AndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown("creek"), Is.True);
            Assert.That(ScenarioSettings.CanShake("creek"), Is.False);
            var s = TestScenarios.Classroom("Flood/Hard/3");
            s.phase = ScenarioPhases.During;
            s.setting = "creek";
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect, Is.False);
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
        }

        // Flood Hard 4 (design H4): the Student's feet got wet on the way to the evacuation area. The evacuation area is a
        // known Setting that cannot shake, and a Flood "during" Scenario there starts the Flood effect (with no layer to fade
        // in), so it is not a problem that the evacuation area has no shaker.
        [Test]
        public void FloodDuringScenario_OnTheEvacuationArea_StartsTheFloodEffect_AndNeverShakes()
        {
            Assert.That(ScenarioSettings.IsKnown(ScenarioSettings.EvacuationArea), Is.True);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.EvacuationArea), Is.False);
            var s = TestScenarios.Classroom("Flood/Hard/4");
            s.phase = ScenarioPhases.During;
            s.setting = ScenarioSettings.EvacuationArea;
            foreach (var choice in s.choices) choice.action = "wash_feet";
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect, Is.False);
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"),
                "wash_feet is an evacuation_area action key");
        }

        // Flood Normal 1 (design N1): the ball in the still Floodwater in the yard. The yard is a known Setting that cannot
        // shake, and a Flood "during" Scenario there starts the Flood effect, not the Typhoon or Fire effect.
        [TestCase("leave_ball")]
        [TestCase("wade_ball")]
        [TestCase("splash_water")]
        public void FloodDuringScenario_OnTheYard_StartsTheFloodEffect_AndNeverShakes(string action)
        {
            Assert.That(ScenarioSettings.IsKnown(ScenarioSettings.Yard), Is.True);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.Yard), Is.False);
            var s = TestScenarios.Classroom("Flood/Normal/1");
            s.phase = ScenarioPhases.During;
            s.setting = ScenarioSettings.Yard;
            foreach (var choice in s.choices) choice.action = action;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect, Is.False);
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"), action + " is a yard action key");
        }

        // Flood Normal 3 (design N3): boiled water in the kitchen. The kitchen is a known Setting that cannot shake, and a
        // Flood "during" Scenario there starts the Flood effect, not the Typhoon or Fire effect.
        [TestCase("drink_drum")]
        [TestCase("drink_tap")]
        [TestCase("drink_boiled")]
        public void FloodDuringScenario_OnTheKitchen_StartsTheFloodEffect_AndNeverShakes(string action)
        {
            Assert.That(ScenarioSettings.IsKnown(ScenarioSettings.Kitchen), Is.True);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.Kitchen), Is.False);
            var s = TestScenarios.Classroom("Flood/Normal/3");
            s.phase = ScenarioPhases.During;
            s.setting = ScenarioSettings.Kitchen;
            foreach (var choice in s.choices) choice.action = action;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect || s.StartsFireEffect, Is.False);
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"), action + " is a kitchen action key");
        }

        // Flood Hard 5 and Hard 6 (designs H5 and H6): after the flood, at home. home_after is a known Setting that cannot
        // shake, and a Flood "after" Scenario starts still: no shake and no Flood effect, so nothing fades in.
        [TestCase("Flood/Hard/5", "give_bread")]
        [TestCase("Flood/Hard/6", "wait_electrician")]
        public void FloodAfterScenario_OnHomeAfter_StartsStill_AndNeverShakes(string level, string action)
        {
            Assert.That(ScenarioSettings.IsKnown(ScenarioSettings.HomeAfter), Is.True);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.HomeAfter), Is.False);
            var s = TestScenarios.Classroom(level);
            s.phase = ScenarioPhases.After;
            s.setting = ScenarioSettings.HomeAfter;
            foreach (var choice in s.choices) choice.action = action;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False, "it starts still");
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"),
                action + " is a home_after action key");
        }

        // Flood Hard 7 (design H7): after the flood, on the street (bg_street, user choice on 2026-12-11). The street is a
        // known Setting that cannot shake, and street_after still cannot either. A Flood "after" Scenario starts still: no
        // shake, no Flood effect fading in, so no Rain and no Dark Sky; the leftover water and the mud show from the first
        // frame (StreetFloodAfterActOutTests and FloodLevelPlayTests).
        [TestCase("stay_home_mom")]
        [TestCase("see_flooded")]
        [TestCase("play_mud")]
        [TestCase("pick_things")]
        public void FloodAfterScenario_OnTheStreet_StartsStill_AndNeverShakes(string action)
        {
            Assert.That(ScenarioSettings.IsKnown(ScenarioSettings.Street), Is.True);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.Street), Is.False);
            Assert.That(ScenarioSettings.CanShake(ScenarioSettings.StreetAfter), Is.False);
            var s = TestScenarios.Classroom("Flood/Hard/7");
            s.phase = ScenarioPhases.After;
            s.setting = ScenarioSettings.Street;
            foreach (var choice in s.choices) choice.action = action;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False, "it starts still");
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"),
                action + " is a street action key");
        }

        // Flood Easy 2 (design E2, "before", the wrapper by the canal) on the street and Flood Easy 3 (design E3, "after",
        // rainwater in a can and a tire) in the yard. Neither has Rain, a Dark Sky or Floodwater, so neither has a Flood
        // effect: both start still, with the Action Bar after 1 second, and neither Setting can shake.
        [TestCase("Flood/Easy/2", ScenarioPhases.Before, ScenarioSettings.Street, "trash_bin")]
        [TestCase("Flood/Easy/2", ScenarioPhases.Before, ScenarioSettings.Street, "throw_canal")]
        [TestCase("Flood/Easy/3", ScenarioPhases.After, ScenarioSettings.Yard, "leave_water")]
        [TestCase("Flood/Easy/3", ScenarioPhases.After, ScenarioSettings.Yard, "tip_water")]
        public void FloodEasyScenario_OnTheStreetAndTheYard_StartsStill_AndNeverShakes(
            string level, string phase, string setting, string action)
        {
            Assert.That(ScenarioSettings.IsKnown(setting), Is.True);
            Assert.That(ScenarioSettings.CanShake(setting), Is.False, setting + " never shakes");
            var s = TestScenarios.Classroom(level);
            s.phase = phase;
            s.setting = setting;
            foreach (var choice in s.choices) choice.action = action;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFloodEffect || s.StartsTyphoonEffect || s.StartsFireEffect, Is.False, "it starts still");
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("cannot shake"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("has no scene art"));
            Assert.That(ScenarioRules.Problems(s), Has.None.Contains("is not an action spot"),
                action + " is a " + setting + " action key");
        }

        [Test]
        public void FireDuringScenario_StartsTheFireEffect_NotTheTyphoonEffect()
        {
            var s = TestScenarios.Classroom("Fire/Normal/1");
            Assert.That(s.StartsFireEffect, Is.True);
            Assert.That(s.StartsTyphoonEffect, Is.False);
            Assert.That(s.StartsFloodEffect, Is.False);
        }

        [TestCase("before", false)]
        [TestCase("during", true)]
        [TestCase("after", false)]
        public void FireDuringScenario_StartsTheFireEffect_AndNeverShakes(string phase, bool fire)
        {
            var s = TestScenarios.Classroom("Fire/Normal/1");
            s.phase = phase;
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFireEffect, Is.EqualTo(fire));
        }

        [TestCase("Flood/Normal/1")]
        [TestCase("Landslide/Normal/1")]
        [TestCase("Nowhere/Normal/1")]
        public void OtherEpisodes_NeitherShakeNorStartTheFireOrTyphoonEffect(string level)
        {
            var s = TestScenarios.Classroom(level);
            Assert.That(s.Shakes, Is.False);
            Assert.That(s.StartsFireEffect, Is.False);
            Assert.That(s.StartsTyphoonEffect, Is.False);
        }

        // ADR 0005: a Typhoon Safe Choice never lights or holds a candle or matches, never tapes, covers or
        // opens a window, and never goes outside before an all-clear.
        [TestCase("label", "Light a candle")]
        [TestCase("label", "Hold the matches")]
        [TestCase("label", "Tape the window")]
        [TestCase("label", "Cover the window with cloth")]
        [TestCase("label", "Open the window")]
        [TestCase("label", "Go outside to check")]
        [TestCase("label", "Go out to play")]
        [TestCase("label", "Go home now")]
        [TestCase("icon", "icon_typhoon_candle")]
        [TestCase("icon", "icon_typhoon_open_window")]
        [TestCase("action", "tape_window")]
        [TestCase("action", "go_outside")]
        public void TyphoonSafeChoice_BreakingADR0005_IsAProblem(string field, string value)
        {
            var s = TestScenarios.Classroom("Typhoon/Easy/1");
            var safe = s.choices[TestScenarios.Safe];
            if (field == "label") safe.label = value;
            else if (field == "icon") safe.icon = value;
            else safe.action = value;
            Assert.That(ScenarioRules.Problems(s), Does.Contain(
                "Choice 'desk': a Typhoon Safe Choice never uses a candle or matches, tapes, covers or opens a window, " +
                "or goes outside before an all-clear (ADR 0005)."));
        }

        [Test]
        public void TyphoonUnsafeChoice_MayOpenTheWindow_AndSafeChoicesMayBringThingsInside()
        {
            var s = TestScenarios.Classroom("Typhoon/Easy/1");
            s.choices[0].label = "Open the window";
            s.choices[0].icon = "icon_typhoon_open_window";
            s.choices[TestScenarios.Safe].label = "Help bring light things inside";
            s.choices[TestScenarios.Safe].feedback = "Keep the window closed. A candle can start a fire.";
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [TestCase("goal", "Signal No. 4 is up.")]
        [TestCase("intro", "Wind Signal No. 5 is up!")]
        [TestCase("hint", "At signal 4, stay inside.")]
        [TestCase("feedback", "Signal No. 5 brings the strongest wind.")]
        [TestCase("label", "Wait for Signal No. 4")]
        public void TyphoonText_NamingSignal4Or5_IsAProblem(string field, string text)
        {
            var s = TestScenarios.Classroom("Typhoon/Easy/1");
            if (field == "goal") s.goal.text = text;
            else if (field == "intro") s.intro.text = text;
            else if (field == "hint") s.hint.text = text;
            else if (field == "feedback") s.choices[0].feedback = text;
            else s.choices[0].label = text;
            Assert.That(ScenarioRules.Problems(s), Does.Contain("Typhoon text never names Signal No. 4 or Signal No. 5 (ADR 0005)."));
        }

        [Test]
        public void TyphoonText_MayNameSignals1To3_AndOtherEpisodesAreNotChecked()
        {
            var typhoon = TestScenarios.Classroom("Typhoon/Easy/1");
            typhoon.intro.text = "Wind Signal No. 2 is up. Classes stop at 3 or 4 pm.";
            Assert.That(ScenarioRules.Problems(typhoon), Is.Empty);

            var earthquake = TestScenarios.Classroom();
            earthquake.choices[TestScenarios.Safe].label = "Open the window";
            Assert.That(ScenarioRules.Problems(earthquake), Is.Empty);
        }

        const string FloodSafeProblem = "Choice 'desk': a Flood Safe Choice never wades, swims, crosses water, splashes, " +
                                        "unplugs or plugs in anything, flips a switch or turns on the TV.";
        const string FloodTextProblem = "Flood text never names the Barangay Tanod, a radio warning, a Wind Signal or Storm Surge.";

        [TestCase("label", "Wade to the gate")]
        [TestCase("label", "Try wading home")]
        [TestCase("label", "Swim to the ball")]
        [TestCase("label", "Cross the water")]
        [TestCase("label", "Splash in the water")]
        [TestCase("label", "Walk through the water")]
        [TestCase("label", "Run across the floodwater")]
        [TestCase("label", "Go into the brown water")]
        [TestCase("label", "Play in the flood water")]
        [TestCase("action", "walk_through_water")]
        [TestCase("label", "Unplug the fan")]
        [TestCase("label", "Plug in the fan")]
        [TestCase("label", "Flip the switch")]
        [TestCase("label", "Turn off the main switch")]
        [TestCase("label", "Turn on the TV")]
        [TestCase("label", "Turn the TV on")]
        [TestCase("icon", "icon_flood_unplug")]
        [TestCase("icon", "icon_flood_cross_water")]
        [TestCase("action", "wade_ball")]
        [TestCase("action", "turn_on_tv")]
        public void FloodSafeChoice_InTheWaterOrAtThePower_IsAProblem(string field, string value)
        {
            var s = TestScenarios.Classroom("Flood/Easy/1");
            var safe = s.choices[TestScenarios.Safe];
            if (field == "label") safe.label = value;
            else if (field == "icon") safe.icon = value;
            else safe.action = value;
            Assert.That(ScenarioRules.Problems(s), Does.Contain(FloodSafeProblem));
        }

        [Test]
        public void FloodUnsafeChoice_MayUnplug_AndSafeFeedbackMayNameTheSwitch()
        {
            var s = TestScenarios.Classroom("Flood/Easy/1");
            s.choices[0].label = "Unplug the fan";
            s.choices[0].icon = "icon_flood_unplug";
            s.choices[TestScenarios.Safe].label = "Step back and tell Dad";
            s.choices[TestScenarios.Safe].feedback = "You told Dad. He turned off the main switch.";
            Assert.That(ScenarioRules.Problems(s), Is.Empty);

            var fire = TestScenarios.Classroom("Fire/Easy/1");
            fire.choices[TestScenarios.Safe].label = "Cross the road";
            Assert.That(ScenarioRules.Problems(fire), Is.Empty, "other Episodes are not checked");
        }

        [TestCase("Step back from the water")]
        [TestCase("Drink from the boiled-water jug")]
        [TestCase("Stay inside, away from the water")]
        public void FloodSafeChoice_AwayFromTheWater_IsNotAProblem(string label)
        {
            var s = TestScenarios.Classroom("Flood/Easy/1");
            s.choices[TestScenarios.Safe].label = label;
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [TestCase("goal", "Listen to the Barangay Tanod.")]
        [TestCase("intro", "The radio says a flood is coming.")]
        [TestCase("hint", "Wind Signal No. 1 is up.")]
        [TestCase("lesson", "A Storm Surge is dangerous.")]
        [TestCase("label", "Wait for the tanod")]
        [TestCase("heading", "Signal No. 2")]
        [TestCase("feedback", "The radio warning was right.")]
        public void FloodText_NamingATyphoonWarning_IsAProblem(string field, string text)
        {
            var s = TestScenarios.Classroom("Flood/Easy/1");
            if (field == "goal") s.goal.text = text;
            else if (field == "intro") s.intro.text = text;
            else if (field == "hint") s.hint.text = text;
            else if (field == "lesson") s.lesson.text = text;
            else if (field == "label") s.choices[0].label = text;
            else if (field == "heading") s.choices[0].heading = text;
            else s.choices[0].feedback = text;
            Assert.That(ScenarioRules.Problems(s), Does.Contain(FloodTextProblem));
        }

        [Test]
        public void FireDuringScenario_InASettingThatCannotShake_IsValid()
        {
            var s = TestScenarios.Classroom("Fire/Easy/1");
            s.setting = ScenarioSettings.Bedroom;
            foreach (var c in s.choices) c.action = "picture";
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        // ADR 0004: the Student never uses a fire extinguisher, never takes an elevator, and never puts water on a fire.
        [TestCase("label", "Use the fire extinguisher")]
        [TestCase("label", "Take the elevator")]
        [TestCase("label", "Throw water on it")]
        [TestCase("icon", "icon_fire_water")]
        [TestCase("icon", "icon_elevator")]
        [TestCase("action", "extinguisher")]
        public void FireSafeChoice_WithAnExtinguisherElevatorOrWater_IsAProblem(string field, string value)
        {
            var s = TestScenarios.Classroom("Fire/Easy/1");
            var safe = s.choices[TestScenarios.Safe];
            if (field == "label") safe.label = value;
            else if (field == "icon") safe.icon = value;
            else safe.action = value;
            Assert.That(ScenarioRules.Problems(s),
                Does.Contain("Choice 'desk': a Fire Safe Choice never uses an extinguisher, an elevator or water (ADR 0004)."));
        }

        [Test]
        public void FireUnsafeChoice_MayOfferWater_AndSafeFeedbackMayMentionCoolWater()
        {
            var s = TestScenarios.Classroom("Fire/Easy/1");
            s.choices[0].label = "Throw water on it";
            s.choices[0].icon = "icon_fire_water";
            s.choices[TestScenarios.Safe].feedback = "Cool the burn with cool water and tell an adult.";
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [Test]
        public void EarthquakeSafeChoice_IsNotCheckedByTheFireRule()
        {
            var s = TestScenarios.Classroom();
            s.choices[TestScenarios.Safe].label = "Take the stairs, not the elevator";
            Assert.That(ScenarioRules.Problems(s), Is.Empty);
        }

        [Test]
        public void ExactlyOneSafeChoice_IsRequired()
        {
            var none = TestScenarios.Classroom();
            none.choices[1].safe = false;
            Assert.That(ScenarioRules.Problems(none), Has.Some.Contains("Safe Choice"));

            var two = TestScenarios.Classroom();
            two.choices[0].safe = true;
            Assert.That(ScenarioRules.Problems(two), Has.Some.Contains("Safe Choice"));
        }

        [TestCase(Difficulty.Easy, 2)]
        [TestCase(Difficulty.Normal, 3)]
        [TestCase(Difficulty.Hard, 4)]
        public void EveryEpisode_RequiresTheExactChoiceCount(Difficulty difficulty, int expected)
        {
            foreach (var episode in Curriculum.Episodes)
            for (var count = 1; count <= 5; count++)
            {
                var level = new LevelId(episode, difficulty, 1);
                var problems = ScenarioRules.Problems(TestScenarios.WithChoices(level.Key, count));
                if (count == expected) Assert.That(problems, Is.Empty, level.Key);
                else Assert.That(problems, Does.Contain(difficulty + " requires " + expected + " Choices."), level.Key);
            }
        }

        [Test]
        public void EveryChoice_NeedsFeedbackAndASource()
        {
            var s = TestScenarios.Classroom();
            s.choices[0].feedback = " ";
            s.choices[1].sources = new string[0];
            var problems = ScenarioRules.Problems(s);
            Assert.That(problems, Has.Some.Matches<string>(p => p.Contains("run") && p.Contains("Feedback")));
            Assert.That(problems, Has.Some.Matches<string>(p => p.Contains("desk") && p.Contains("source")));
        }

        [Test]
        public void GoalHintAndLesson_NeedSources()
        {
            var s = TestScenarios.Classroom();
            s.hint.sources = null;
            s.lesson.sources = new[] { "not an id" };
            var problems = ScenarioRules.Problems(s);
            Assert.That(problems, Has.Some.Contains("Hint"));
            Assert.That(problems, Has.Some.Contains("lesson"));
        }

        [Test]
        public void LevelOutsideTheCurriculum_IsAProblem()
        {
            var s = TestScenarios.Classroom("Earthquake/Easy/4");
            Assert.That(ScenarioRules.Problems(s), Has.Some.Contains("Level"));
        }

        [Test]
        public void ChoiceIds_MustBeUnique()
        {
            var s = TestScenarios.Classroom();
            s.choices[1].id = "run";
            Assert.That(ScenarioRules.Problems(s), Has.Some.Contains("unique"));
        }

        [Test]
        public void Parse_ReadsJson()
        {
            const string json = "{\"level\":\"Earthquake/Easy/1\",\"goal\":{\"text\":\"G\",\"sources\":[\"EQ-01\"]}," +
                                "\"choices\":[{\"id\":\"a\",\"label\":\"A\",\"safe\":true,\"feedback\":\"F\",\"sources\":[\"EQ-02\"]}]}";
            var s = Scenario.Parse(json);
            Assert.That(s.level, Is.EqualTo("Earthquake/Easy/1"));
            Assert.That(s.goal.text, Is.EqualTo("G"));
            Assert.That(s.choices, Has.Length.EqualTo(1));
            Assert.That(s.choices[0].safe, Is.True);
            Assert.That(s.TryGetLevel(out var id), Is.True);
            Assert.That(id, Is.EqualTo(new LevelId(Episode.Earthquake, Difficulty.Easy, 1)));
        }

        [Test]
        public void Parse_BrokenJson_ReturnsNull()
        {
            Assert.That(Scenario.Parse("{ nope"), Is.Null);
            Assert.That(Scenario.Parse(""), Is.Null);
        }

        [Test]
        public void SafeChoice_IsFound()
        {
            var s = TestScenarios.Classroom();
            Assert.That(s.SafeChoiceIndex, Is.EqualTo(TestScenarios.Safe));
            Assert.That(s.SafeChoice.id, Is.EqualTo("desk"));
        }

        [Test]
        public void Library_OnlyValidScenariosArePlayable()
        {
            var good = TestScenarios.Classroom();
            var bad = TestScenarios.Classroom("Earthquake/Easy/2");
            bad.choices[1].safe = false;
            var library = new ScenarioLibrary(new[] { good, bad });

            Assert.That(library.Playable.IsPlayable(new LevelId(Episode.Earthquake, Difficulty.Easy, 1)), Is.True);
            Assert.That(library.Playable.IsPlayable(new LevelId(Episode.Earthquake, Difficulty.Easy, 2)), Is.False);
            Assert.That(library.Problems, Has.Some.Contains("Earthquake/Easy/2"));
            Assert.That(library.TryGet(new LevelId(Episode.Earthquake, Difficulty.Easy, 1), out var found), Is.True);
            Assert.That(found, Is.SameAs(good));
        }

        [Test]
        public void Library_DuplicateLevel_KeepsTheFirstAndReportsIt()
        {
            var a = TestScenarios.Classroom();
            var b = TestScenarios.Classroom();
            var library = new ScenarioLibrary(new[] { a, b });
            Assert.That(library.TryGet(new LevelId(Episode.Earthquake, Difficulty.Easy, 1), out var found), Is.True);
            Assert.That(found, Is.SameAs(a));
            Assert.That(library.Problems, Has.Some.Contains("more than once"));
        }

        [Test]
        public void ContinueRule_BecomesTrue_AfterTheFirstCompletedLevel_WithLibraryContent()
        {
            var content = new ScenarioLibrary(new[] { TestScenarios.Classroom() }).Playable;
            var p = ProgressState.NewGame();
            Assert.That(ContinueRule.CanContinue(p, content), Is.False);
            LevelCompletion.Record(p, new LevelId(Episode.Earthquake, Difficulty.Easy, 1), 3);
            Assert.That(ContinueRule.CanContinue(p, content), Is.True);
        }

        // The final check of the Earthquake rollout (ticket 14): every Earthquake Level uses the Student
        // flow, and its Setting has a v2 LevelSetting in the Level scene that ProjectBuilder builds.
        static readonly string[] EarthquakeLevels =
        {
            "Earthquake/Easy/1", "Earthquake/Easy/2", "Earthquake/Easy/3",
            "Earthquake/Normal/1", "Earthquake/Normal/2", "Earthquake/Normal/3", "Earthquake/Normal/4", "Earthquake/Normal/5",
            "Earthquake/Hard/1", "Earthquake/Hard/2", "Earthquake/Hard/3", "Earthquake/Hard/4",
            "Earthquake/Hard/5", "Earthquake/Hard/6", "Earthquake/Hard/7",
        };

        [Test]
        public void EveryEarthquakeLevel_UsesTheStudentFlow_WithAV2Setting()
        {
            // LevelSetting lives in DisasterSafety.Game, which this test assembly does not reference.
            var settingType = Type.GetType("DisasterSafety.Game.UI.LevelSetting, DisasterSafety.Game");
            Assert.That(settingType, Is.Not.Null);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level.unity", OpenSceneMode.Additive);
            try
            {
                var keys = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(settingType, true))
                    .Select(setting => (string)settingType.GetField("key").GetValue(setting))
                    .ToArray();
                foreach (var level in EarthquakeLevels)
                {
                    var path = Path.Combine("Assets/Resources/Scenarios", level + ".json");
                    Assert.That(File.Exists(path), Is.True, level + " has a Scenario file");
                    var s = Scenario.Parse(File.ReadAllText(path));
                    Assert.That(s.UsesActions, Is.True, level + " uses the Student flow");
                    var key = ScenarioSettings.ActionArtKey(s.setting);
                    Assert.That(key, Does.EndWith("_v2"));
                    Assert.That(keys, Does.Contain(key), level + ": the Level scene has no v2 Setting '" + key + "'");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
