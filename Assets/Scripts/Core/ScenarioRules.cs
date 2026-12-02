using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DisasterSafety.Core
{
    /// <summary>
    /// What every authored Scenario must satisfy before its Level counts as a Playable Level:
    /// a Level inside the Curriculum, the required Choice count for its Difficulty, exactly one Safe Choice, an icon, an action
    /// spot and Feedback for every Choice, a cited source for every safety line, and a known Setting and Phase.
    /// </summary>
    public static class ScenarioRules
    {
        static int ChoiceCount(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => 2,
            Difficulty.Normal => 3,
            Difficulty.Hard => 4,
            _ => throw new System.ArgumentOutOfRangeException(nameof(difficulty))
        };

        static readonly Regex SourceId = new Regex(@"^[A-Z]{2}-\d{2}$");

        // ADR 0004: the Student never uses a fire extinguisher, never takes an elevator, never puts water on a fire.
        static readonly Regex FireNeverSafe = new Regex(@"(?i)\b(extinguishers?|elevators?|water)\b");

        // ADR 0005: a Typhoon Safe Choice never lights or holds a candle or matches, never tapes, covers or opens a
        // window, and never goes outside (or home) before officials or the radio say it is safe.
        static readonly Regex TyphoonNeverSafe = new Regex(
            @"(?i)\b(candles?|match(es)?|matchbox|tap(e|es|ed|ing))\b|\b(cover(s|ed|ing)?|open(s|ed|ing)?)\b.*\bwindows?\b" +
            @"|\boutside\b|\bgo(es|ing)? (out|home)\b");

        // ADR 0005: only Wind Signals 1, 2 and 3 appear in the game.
        static readonly Regex TyphoonForbiddenSignal = new Regex(@"(?i)\bsignal\s+(no\.?\s*)?[45]\b");

        /// <summary>True when the text names Wind Signal No. 4 or No. 5, which never appear in the game (ADR 0005).</summary>
        public static bool NamesForbiddenTyphoonSignal(string text) => text != null && TyphoonForbiddenSignal.IsMatch(text);

        public static List<string> Problems(Scenario s)
        {
            var problems = new List<string>();
            if (s == null)
            {
                problems.Add("Scenario is missing.");
                return problems;
            }

            var validLevel = s.TryGetLevel(out var level);
            if (!validLevel) problems.Add("Level '" + s.level + "' is not in the Curriculum.");
            if (!ScenarioSettings.IsKnown(s.setting)) problems.Add("Setting '" + s.setting + "' has no scene art.");
            if (!ScenarioPhases.IsKnown(s.phase)) problems.Add("Phase '" + s.phase + "' must be before, during or after.");
            if (s.Shakes && !ScenarioSettings.CanShake(s.setting))
                problems.Add("Setting '" + s.setting + "' cannot shake for a during Scenario.");

            CheckLine(problems, s.goal, "goal", needsSource: true);
            CheckLine(problems, s.intro, "intro", needsSource: false);
            CheckLine(problems, s.hint, "Hint", needsSource: true);
            CheckLine(problems, s.lesson, "lesson", needsSource: true);

            var count = s.choices?.Length ?? 0;
            if (validLevel && count != ChoiceCount(level.Difficulty))
                problems.Add(level.Difficulty + " requires " + ChoiceCount(level.Difficulty) + " Choices.");

            var safe = 0;
            var ids = new HashSet<string>();
            for (var i = 0; i < count; i++)
            {
                var c = s.choices[i];
                if (c == null)
                {
                    problems.Add("Choice " + (i + 1) + " is empty.");
                    continue;
                }
                var name = string.IsNullOrWhiteSpace(c.id) ? "Choice " + (i + 1) : "Choice '" + c.id + "'";
                if (string.IsNullOrWhiteSpace(c.id)) problems.Add(name + " needs an id.");
                else if (!ids.Add(c.id)) problems.Add(name + ": Choice ids must be unique.");
                if (string.IsNullOrWhiteSpace(c.label)) problems.Add(name + " needs a label.");
                if (string.IsNullOrWhiteSpace(c.icon)) problems.Add(name + " needs an icon.");
                if (string.IsNullOrWhiteSpace(c.action)) problems.Add(name + " needs an action.");
                else if (!ScenarioSettings.HasActionSpot(s.setting, c.action))
                    problems.Add(name + ": action '" + c.action + "' is not an action spot in Setting '" + s.setting + "'.");
                if (string.IsNullOrWhiteSpace(c.feedback)) problems.Add(name + " needs Feedback.");
                if (!HasSources(c.sources)) problems.Add(name + " needs a source for its Feedback.");
                if (c.safe) safe++;
                if (c.safe && validLevel && level.Episode == Episode.Fire && UsesFireNeverSafe(c))
                    problems.Add(name + ": a Fire Safe Choice never uses an extinguisher, an elevator or water (ADR 0004).");
                if (c.safe && validLevel && level.Episode == Episode.Typhoon && UsesTyphoonNeverSafe(c))
                    problems.Add(name + ": a Typhoon Safe Choice never uses a candle or matches, tapes, covers or opens a window, " +
                                 "or goes outside before an all-clear (ADR 0005).");
            }
            if (validLevel && level.Episode == Episode.Typhoon && NamesForbiddenSignal(s))
                problems.Add("Typhoon text never names Signal No. 4 or Signal No. 5 (ADR 0005).");
            if (safe != 1) problems.Add("A Scenario needs exactly one Safe Choice, not " + safe + ".");
            return problems;
        }

        // The label, the icon and the action name what the Student does. Feedback may still say "cool water" (FI-28).
        static bool UsesFireNeverSafe(ScenarioChoice c)
        {
            foreach (var text in new[] { c.label, c.icon, c.action })
                if (text != null && FireNeverSafe.IsMatch(text.Replace('_', ' '))) return true;
            return false;
        }

        // The label, the icon and the action name what the Student does. Feedback may still say "keep the window closed".
        static bool UsesTyphoonNeverSafe(ScenarioChoice c)
        {
            foreach (var text in new[] { c.label, c.icon, c.action })
                if (text != null && TyphoonNeverSafe.IsMatch(text.Replace('_', ' '))) return true;
            return false;
        }

        static bool NamesForbiddenSignal(Scenario s)
        {
            foreach (var line in new[] { s.goal, s.intro, s.hint, s.lesson })
                if (NamesForbiddenTyphoonSignal(line?.text)) return true;
            foreach (var c in s.choices ?? new ScenarioChoice[0])
                if (c != null && (NamesForbiddenTyphoonSignal(c.label) || NamesForbiddenTyphoonSignal(c.heading)
                                  || NamesForbiddenTyphoonSignal(c.feedback))) return true;
            return false;
        }

        static void CheckLine(List<string> problems, TextLine line, string name, bool needsSource)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.text))
            {
                problems.Add("The " + name + " needs text.");
                return;
            }
            if (needsSource && !HasSources(line.sources)) problems.Add("The " + name + " needs a source.");
            else if (line.sources != null)
                foreach (var id in line.sources)
                    if (id == null || !SourceId.IsMatch(id)) problems.Add("The " + name + " has a bad source id '" + id + "'.");
        }

        static bool HasSources(string[] sources)
        {
            if (sources == null || sources.Length == 0) return false;
            foreach (var id in sources)
                if (id == null || !SourceId.IsMatch(id)) return false;
            return true;
        }
    }
}
