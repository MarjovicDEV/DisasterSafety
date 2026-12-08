using System;
using UnityEngine;

namespace DisasterSafety.Core
{
    /// <summary>
    /// The situation one Level presents. This class is also the JSON shape of
    /// Resources/Scenarios/&lt;Episode&gt;/&lt;Difficulty&gt;/&lt;n&gt;.json, so field names are the file format.
    /// </summary>
    [Serializable]
    public sealed class Scenario
    {
        /// <summary>LevelId key, e.g. "Earthquake/Easy/1".</summary>
        public string level;
        /// <summary>"before", "during" or "after".</summary>
        public string phase;
        /// <summary>Art key for the scene picture, e.g. "classroom".</summary>
        public string setting;
        public TextLine goal;
        /// <summary>The opening line shown in the Caption. A story line, so it may have no source.</summary>
        public TextLine intro;
        public TextLine hint;
        /// <summary>The short explanation shown on Level Completed.</summary>
        public TextLine lesson;
        public ScenarioChoice[] choices;

        /// <summary>Returns null when the text is not a readable Scenario.</summary>
        public static Scenario Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonUtility.FromJson<Scenario>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>True for an Earthquake "during" Scenario: the scene shakes when the Level opens.</summary>
        public bool Shakes => phase == ScenarioPhases.During && IsEpisode(Episode.Earthquake);

        /// <summary>True for a Fire "during" Scenario: the Fire effect starts instead of a shake.</summary>
        public bool StartsFireEffect => phase == ScenarioPhases.During && IsEpisode(Episode.Fire);

        /// <summary>True for a Typhoon "during" Scenario: Rain, Wind and Dark Sky fade in instead of a shake.</summary>
        public bool StartsTyphoonEffect => phase == ScenarioPhases.During && IsEpisode(Episode.Typhoon);

        /// <summary>True for a Flood "during" Scenario: Rain, Dark Sky and Floodwater fade in instead of a shake.</summary>
        public bool StartsFloodEffect => phase == ScenarioPhases.During && IsEpisode(Episode.Flood);

        bool IsEpisode(Episode episode) => TryGetLevel(out var id) && id.Episode == episode;

        public bool TryGetLevel(out LevelId id) => LevelId.TryParse(level, out id);

        public int SafeChoiceIndex
        {
            get
            {
                if (choices == null) return -1;
                for (var i = 0; i < choices.Length; i++)
                    if (choices[i] != null && choices[i].safe) return i;
                return -1;
            }
        }

        public ScenarioChoice SafeChoice => SafeChoiceIndex >= 0 ? choices[SafeChoiceIndex] : null;

        /// <summary>True when every Choice has an action: the Student acts it out (Action Bar and Caption).</summary>
        public bool UsesActions => ChoicesWithAction > 0 && ChoicesWithAction == choices.Length;

        /// <summary>How many Choices name an action spot. ScenarioRules requires an action on every Choice.</summary>
        public int ChoicesWithAction
        {
            get
            {
                if (choices == null) return 0;
                var n = 0;
                foreach (var c in choices)
                    if (c != null && !string.IsNullOrWhiteSpace(c.action)) n++;
                return n;
            }
        }
    }

    /// <summary>One sentence or two, with the research findings it comes from (e.g. "EQ-10").</summary>
    [Serializable]
    public sealed class TextLine
    {
        public string text;
        public string[] sources;
    }

    /// <summary>One action the Learner can pick.</summary>
    [Serializable]
    public sealed class ScenarioChoice
    {
        public string id;
        public string label;
        /// <summary>Optional Action Bar line break after this many words. Zero uses automatic wrapping.</summary>
        public int labelBreakAfterWords;
        /// <summary>Art key of the 16x16 Action Bar icon, e.g. "icon_desk".</summary>
        public string icon;
        /// <summary>Key of the action spot in the Setting the Student acts out, e.g. "desk".</summary>
        public string action;
        public bool safe;
        /// <summary>Optional Feedback heading, e.g. "Not safe yet". Empty uses "Safe!" or "Not safe".</summary>
        public string heading;
        public string feedback;
        public string[] sources;
    }
}
