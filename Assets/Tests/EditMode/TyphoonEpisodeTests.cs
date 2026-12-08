using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Checks the whole Typhoon Episode before the Typhoon APK: all fifteen Levels are Playable, in
    /// Curriculum order, and Level Completed leads from Easy 1 to Hard 7 with no gap. Only
    /// Hard 7 offers Next Episode, because Flood has a Playable Level. ScenarioContentTests runs ScenarioRules on every
    /// file, and LevelCompletionTests checks the Hard 7 replay.
    /// </summary>
    public class TyphoonEpisodeTests
    {
        const string ScenarioFolder = "Assets/Resources/Scenarios";
        const string TyphoonFolder = ScenarioFolder + "/Typhoon";
        static readonly LevelId TyphoonHardSeven = new LevelId(Episode.Typhoon, Difficulty.Hard, 7);

        static IEnumerable<string> TyphoonFiles() =>
            Directory.GetFiles(TyphoonFolder, "*.json", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p);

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
        static List<LevelId> ExpectedTyphoonLevels()
        {
            var levels = new List<LevelId>();
            foreach (var (difficulty, count) in new[] { (Difficulty.Easy, 3), (Difficulty.Normal, 5), (Difficulty.Hard, 7) })
                for (var n = 1; n <= count; n++) levels.Add(new LevelId(Episode.Typhoon, difficulty, n));
            return levels;
        }

        [Test]
        public void Typhoon_HasExactlyFifteenPlayableLevels_InCurriculumOrder()
        {
            var library = new ScenarioLibrary(TyphoonFiles().Select(Load).ToList());
            Assert.That(library.Problems, Is.Empty, "a Typhoon Scenario that breaks ScenarioRules is left out of the Playable Levels");

            var expected = ExpectedTyphoonLevels();
            var curriculum = Curriculum.AllLevels().Where(id => id.Episode == Episode.Typhoon).ToList();
            Assert.That(curriculum, Is.EqualTo(expected), "Curriculum order for Typhoon");

            var playable = curriculum.Where(library.Playable.IsPlayable).ToList();
            Assert.That(playable, Is.EqualTo(expected), "every Typhoon Level is Playable");

            var authored = TyphoonFiles().Select(Load).Select(s => s.level).ToList();
            Assert.That(authored, Is.EquivalentTo(expected.Select(id => id.Key)), "one Scenario file per Typhoon Level, and no extra");
        }

        [Test]
        public void LevelCompleted_WalksTyphoonFromEasyOneToHardSeven_WithNoGap_AndOnlyHardSevenOffersNextEpisode()
        {
            var content = InstalledLibrary().Playable;
            Assert.That(content.IsPlayable(new LevelId(Episode.Flood, Difficulty.Normal, 2)), Is.True,
                "Flood Normal 2 is a Playable Level");
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Typhoon, Difficulty.Easy);

            var walked = new List<LevelId>();
            var at = new LevelId(Episode.Typhoon, Difficulty.Easy, 1);
            for (var guard = 0; guard < 20; guard++)
            {
                walked.Add(at);
                var result = LevelCompletion.Record(progress, at, 3, content);
                Assert.That(result.OffersNextEpisode, Is.EqualTo(at.Equals(TyphoonHardSeven)), at + ": Next Episode");

                if (LevelCompletion.TryNext(at, out var next))
                {
                    Assert.That(content.IsPlayable(next), Is.True, "Next from " + at + " is Playable");
                    at = next;
                    continue;
                }
                if (LevelCompletion.TryNextDifficulty(at, progress, content, out var difficulty))
                {
                    at = new LevelId(Episode.Typhoon, difficulty, 1);
                    Assert.That(content.IsPlayable(at), Is.True, "Next Difficulty starts at a Playable " + at);
                    continue;
                }
                break;
            }

            Assert.That(walked, Is.EqualTo(ExpectedTyphoonLevels()), "Level Completed walks every Typhoon Level in order");
            Assert.That(walked.Last(), Is.EqualTo(TyphoonHardSeven), "the walk ends at Typhoon Hard 7");
        }
    }
}
