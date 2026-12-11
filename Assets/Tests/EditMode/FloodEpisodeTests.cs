using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Checks the whole Flood Episode before the Flood APK: all fifteen Levels are Playable, in Curriculum order, with one
    /// Scenario file each, and Level Completed leads from Easy 1 to Hard 7 with no gap. Only Hard 7 may offer Next
    /// Episode, and it offers none while Landslide has no Playable Level. ScenarioContentTests checks the text of every
    /// Level, and LevelCompletionTests checks the Hard 7 replay.
    /// </summary>
    public class FloodEpisodeTests
    {
        const string ScenarioFolder = "Assets/Resources/Scenarios";
        const string FloodFolder = ScenarioFolder + "/Flood";
        static readonly LevelId FloodHardSeven = new LevelId(Episode.Flood, Difficulty.Hard, 7);

        static IEnumerable<string> FloodFiles() =>
            Directory.GetFiles(FloodFolder, "*.json", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        // Every Scenario file in the build, as Level Completed sees them.
        static ScenarioLibrary InstalledLibrary() => new ScenarioLibrary(
            Directory.GetFiles(ScenarioFolder, "*.json", SearchOption.AllDirectories).OrderBy(p => p).Select(Load).ToList());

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

        [Test]
        public void LevelCompleted_WalksFloodFromEasyOneToHardSeven_WithNoGap_AndOnlyHardSevenOffersNextEpisode()
        {
            var content = InstalledLibrary().Playable;
            var landslidePlayable = content.AnyIn(Episode.Landslide);
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Flood, Difficulty.Easy);

            var walked = new List<LevelId>();
            var at = new LevelId(Episode.Flood, Difficulty.Easy, 1);
            for (var guard = 0; guard < 20; guard++)
            {
                walked.Add(at);
                var result = LevelCompletion.Record(progress, at, 3, content);
                Assert.That(result.OffersNextEpisode, Is.EqualTo(at.Equals(FloodHardSeven) && landslidePlayable), at + ": Next Episode");

                if (LevelCompletion.TryNext(at, out var next))
                {
                    Assert.That(content.IsPlayable(next), Is.True, "Next from " + at + " is Playable");
                    at = next;
                    continue;
                }
                if (LevelCompletion.TryNextDifficulty(at, progress, content, out var difficulty))
                {
                    at = new LevelId(Episode.Flood, difficulty, 1);
                    Assert.That(content.IsPlayable(at), Is.True, "Next Difficulty starts at a Playable " + at);
                    continue;
                }
                break;
            }

            Assert.That(walked, Is.EqualTo(ExpectedFloodLevels()), "Level Completed walks every Flood Level in order");
            Assert.That(walked.Last(), Is.EqualTo(FloodHardSeven), "the walk ends at Flood Hard 7");
        }
    }
}
