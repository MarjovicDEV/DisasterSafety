using System.Collections.Generic;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// Checks the whole Fire Episode before the Fire APK: all fifteen Levels are Playable, in Curriculum
    /// order, and Level Completed leads from Easy 1 to Hard 7 with no gap. At the end, Next Episode leads
    /// into Typhoon, because Typhoon has a Playable Level.
    /// </summary>
    public class FireEpisodeTests
    {
        const string ScenarioFolder = "Assets/Resources/Scenarios";
        const string FireFolder = ScenarioFolder + "/Fire";
        static readonly LevelId FireHardSeven = new LevelId(Episode.Fire, Difficulty.Hard, 7);

        static IEnumerable<string> FireFiles() =>
            Directory.GetFiles(FireFolder, "*.json", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        // Every Scenario file in the build, as Level Completed sees them.
        static ScenarioLibrary InstalledLibrary() => new ScenarioLibrary(
            Directory.GetFiles(ScenarioFolder, "*.json", SearchOption.AllDirectories).OrderBy(p => p).Select(Load).ToList());

        static Scenario Load(string path)
        {
            var s = Scenario.Parse(File.ReadAllText(path));
            Assert.That(s, Is.Not.Null, path + " is not valid JSON");
            return s;
        }

        static ScenarioLibrary FireLibrary() => new ScenarioLibrary(FireFiles().Select(Load).ToList());

        // Easy 1 to 3, Normal 1 to 5, Hard 1 to 7.
        static List<LevelId> ExpectedFireLevels()
        {
            var levels = new List<LevelId>();
            foreach (var (difficulty, count) in new[] { (Difficulty.Easy, 3), (Difficulty.Normal, 5), (Difficulty.Hard, 7) })
                for (var n = 1; n <= count; n++) levels.Add(new LevelId(Episode.Fire, difficulty, n));
            return levels;
        }

        [Test]
        public void Fire_HasExactlyFifteenPlayableLevels_InCurriculumOrder()
        {
            var library = FireLibrary();
            Assert.That(library.Problems, Is.Empty, "a Fire Scenario that breaks ScenarioRules is left out of the Playable Levels");

            var expected = ExpectedFireLevels();
            var curriculum = Curriculum.AllLevels().Where(id => id.Episode == Episode.Fire).ToList();
            Assert.That(curriculum, Is.EqualTo(expected), "Curriculum order for Fire");

            var playable = curriculum.Where(library.Playable.IsPlayable).ToList();
            Assert.That(playable, Is.EqualTo(expected), "every Fire Level is Playable");

            var authored = FireFiles().Select(Load).Select(s => s.level).ToList();
            Assert.That(authored, Is.EquivalentTo(expected.Select(id => id.Key)), "one Scenario file per Fire Level, and no extra");
        }

        [TestCaseSource(nameof(FireFiles))]
        public void EveryFireScenario_PassesScenarioRules(string path)
        {
            Assert.That(ScenarioRules.Problems(Load(path)), Is.Empty, path);
        }

        [Test]
        public void LevelCompleted_WalksFireFromEasyOneToHardSeven_WithNoGap_ThenNextEpisodeLeadsIntoTyphoon()
        {
            var content = InstalledLibrary().Playable;
            Assert.That(content.IsPlayable(new LevelId(Episode.Typhoon, Difficulty.Normal, 1)), Is.True,
                "Typhoon Normal 1 is a Playable Level");
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Fire, Difficulty.Easy);

            var walked = new List<LevelId>();
            var at = new LevelId(Episode.Fire, Difficulty.Easy, 1);
            for (var guard = 0; guard < 20; guard++)
            {
                walked.Add(at);
                var result = LevelCompletion.Record(progress, at, 3, content);
                var last = at.Equals(FireHardSeven);
                Assert.That(result.OffersNextEpisode, Is.EqualTo(last),
                    at + (last ? " finishes Fire and offers Next Episode into Typhoon" : " offers no Next Episode"));

                if (LevelCompletion.TryNext(at, out var next))
                {
                    Assert.That(content.IsPlayable(next), Is.True, "Next from " + at + " is Playable");
                    at = next;
                    continue;
                }
                if (LevelCompletion.TryNextDifficulty(at, progress, content, out var difficulty))
                {
                    at = new LevelId(Episode.Fire, difficulty, 1);
                    Assert.That(content.IsPlayable(at), Is.True, "Next Difficulty starts at a Playable " + at);
                    continue;
                }
                break;
            }

            Assert.That(walked, Is.EqualTo(ExpectedFireLevels()), "Level Completed walks every Fire Level in order");
            Assert.That(walked.Last(), Is.EqualTo(FireHardSeven), "the walk ends at Fire Hard 7");
            Assert.That(progress.IsOpen(Episode.Typhoon, Difficulty.Easy), Is.True, "finishing Fire opens Typhoon");
            Assert.That(LevelCompletion.Record(progress, walked.Last(), 3, content).OffersNextEpisode, Is.True,
                "a replay of Fire Hard 7 offers Next Episode into Typhoon");
        }
    }
}
