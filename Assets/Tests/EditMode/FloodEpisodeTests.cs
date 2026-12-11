using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Checks the whole Flood Episode before the Flood APK: all fifteen Levels are Playable, in Curriculum order, with one
    /// Scenario file each. ScenarioContentTests checks the text of every Level, and LevelCompletionTests checks Level
    /// Completed.
    /// </summary>
    public class FloodEpisodeTests
    {
        const string FloodFolder = "Assets/Resources/Scenarios/Flood";

        static IEnumerable<string> FloodFiles() =>
            Directory.GetFiles(FloodFolder, "*.json", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        static Scenario Load(string path)
        {
            var s = Scenario.Parse(File.ReadAllText(path));
            Assert.That(s, Is.Not.Null, path + " is not valid JSON");
            return s;
        }

        // Easy 1 to 3, Normal 1 to 5, Hard 1 to 7.
        static List<LevelId> ExpectedFloodLevels()
        {
            var levels = new List<LevelId>();
            foreach (var (difficulty, count) in new[] { (Difficulty.Easy, 3), (Difficulty.Normal, 5), (Difficulty.Hard, 7) })
                for (var n = 1; n <= count; n++) levels.Add(new LevelId(Episode.Flood, difficulty, n));
            return levels;
        }

        [Test]
        public void Flood_HasExactlyFifteenPlayableLevels_InCurriculumOrder()
        {
            var library = new ScenarioLibrary(FloodFiles().Select(Load).ToList());
            Assert.That(library.Problems, Is.Empty, "a Flood Scenario that breaks ScenarioRules is left out of the Playable Levels");

            var expected = ExpectedFloodLevels();
            var curriculum = Curriculum.AllLevels().Where(id => id.Episode == Episode.Flood).ToList();
            Assert.That(curriculum, Is.EqualTo(expected), "Curriculum order for Flood");

            var playable = curriculum.Where(library.Playable.IsPlayable).ToList();
            Assert.That(playable, Is.EqualTo(expected), "every Flood Level is Playable");

            var authored = FloodFiles().Select(Load).Select(s => s.level).ToList();
            Assert.That(authored, Is.EquivalentTo(expected.Select(id => id.Key)), "one Scenario file per Flood Level, and no extra");
        }
    }
}
