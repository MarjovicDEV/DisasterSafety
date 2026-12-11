using System;
using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    public class LevelCompletionTests
    {
        static LevelId Easy(int n) => new LevelId(Episode.Earthquake, Difficulty.Easy, n);
        static LevelId Normal(int n) => new LevelId(Episode.Earthquake, Difficulty.Normal, n);
        static LevelId Hard(int n) => new LevelId(Episode.Earthquake, Difficulty.Hard, n);
        static LevelId FireHard(int n) => new LevelId(Episode.Fire, Difficulty.Hard, n);
        static LevelId TyphoonHard(int n) => new LevelId(Episode.Typhoon, Difficulty.Hard, n);
        static LevelId FloodHard(int n) => new LevelId(Episode.Flood, Difficulty.Hard, n);

        static PlayableLevels PlayableIn(params Episode[] episodes) =>
            new PlayableLevels(Curriculum.AllLevels().Where(id => episodes.Contains(id.Episode)).ToArray());

        // The build after Typhoon 01: every Earthquake and Fire Level, and Typhoon Normal 1.
        static readonly PlayableLevels Installed = new PlayableLevels(Curriculum.AllLevels()
            .Where(id => id.Episode == Episode.Earthquake || id.Episode == Episode.Fire)
            .Append(new LevelId(Episode.Typhoon, Difficulty.Normal, 1)).ToArray());

        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ds-completion-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void Complete_SavesStarsAndCompletionToDisk_BeforeReturning()
        {
            var saves = new SaveService(dir);
            var p = ProgressState.NewGame();
            p.SetDisplayName("Ana");

            var result = LevelCompletion.Complete(p, Easy(1), 2, saves, Installed);

            Assert.That(result.Stars, Is.EqualTo(2));
            var reloaded = saves.Load();
            Assert.That(reloaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(reloaded.Progress.IsCompleted(Easy(1)), Is.True);
            Assert.That(reloaded.Progress.StarsFor(Easy(1)), Is.EqualTo(2));
        }

        [Test]
        public void Replay_KeepsBestStars_AndReportsThem()
        {
            var p = ProgressState.NewGame();
            LevelCompletion.Record(p, Easy(1), 3);
            var replay = LevelCompletion.Record(p, Easy(1), 1);

            Assert.That(replay.Stars, Is.EqualTo(1), "this Attempt's Stars");
            Assert.That(replay.BestStars, Is.EqualTo(3));
            Assert.That(replay.FirstCompletion, Is.False);
            Assert.That(p.StarsFor(Easy(1)), Is.EqualTo(3));
        }

        [Test]
        public void FirstCompletion_IsReported()
        {
            var r = LevelCompletion.Record(ProgressState.NewGame(), Easy(1), 2);
            Assert.That(r.FirstCompletion, Is.True);
        }

        [Test]
        public void Completion_UpdatesLastPlayed()
        {
            var p = ProgressState.NewGame();
            LevelCompletion.Record(p, Easy(2), 1);
            Assert.That(p.TryGetLastPlayed(out var e, out var d), Is.True);
            Assert.That(e, Is.EqualTo(Episode.Earthquake));
            Assert.That(d, Is.EqualTo(Difficulty.Easy));
        }

        [Test]
        public void NoLocksInsideADifficulty_LevelTwoNeedsNothing()
        {
            // Every Level of an Open Difficulty may be started; completing Level 2 first is fine.
            var p = ProgressState.NewGame();
            var r = LevelCompletion.Record(p, Easy(2), 3);
            Assert.That(r.Opened, Is.Empty);
            Assert.That(p.IsCompleted(Easy(2)), Is.True);
            Assert.That(p.IsCompleted(Easy(1)), Is.False);
        }

        [Test]
        public void CompletingAllEasy_OpensNormal_OnlyOnTheLastOne()
        {
            var p = ProgressState.NewGame();
            Assert.That(LevelCompletion.Record(p, Easy(1), 3).Opened, Is.Empty);
            Assert.That(LevelCompletion.Record(p, Easy(3), 3).Opened, Is.Empty);
            Assert.That(p.IsOpen(Episode.Earthquake, Difficulty.Normal), Is.False);

            var last = LevelCompletion.Record(p, Easy(2), 1);
            Assert.That(last.DifficultyCompleted, Is.True);
            Assert.That(last.Opened, Is.EqualTo(new[] { "Earthquake/Normal" }));
            Assert.That(p.IsOpen(Episode.Earthquake, Difficulty.Normal), Is.True);
            Assert.That(p.IsOpen(Episode.Earthquake, Difficulty.Hard), Is.False);
        }

        [Test]
        public void ReplayingAfterEasyIsDone_OpensNothingNew()
        {
            var p = ProgressState.NewGame();
            for (var n = 1; n <= 3; n++) LevelCompletion.Record(p, Easy(n), 3);
            var again = LevelCompletion.Record(p, Easy(1), 3);
            Assert.That(again.Opened, Is.Empty);
        }

        [Test]
        public void CompletingAllNormal_OpensHard()
        {
            var p = ProgressState.NewGame();
            p.Open(Episode.Earthquake, Difficulty.Normal);
            CompletionResult r = null;
            for (var n = 1; n <= 5; n++) r = LevelCompletion.Record(p, Normal(n), 2);
            Assert.That(r.Opened, Is.EqualTo(new[] { "Earthquake/Hard" }));
            Assert.That(p.IsOpen(Episode.Earthquake, Difficulty.Hard), Is.True);
        }

        [Test]
        public void CompletingAllHard_CompletesTheEpisode_AndOpensTheNextEpisode()
        {
            var p = ProgressState.NewGame();
            p.Open(Episode.Earthquake, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++) r = LevelCompletion.Record(p, Hard(n), 2);
            Assert.That(r.EpisodeCompleted, Is.True);
            Assert.That(r.Opened, Is.EqualTo(new[] { "Fire/Easy" }));
            Assert.That(p.IsOpen(Episode.Fire, Difficulty.Easy), Is.True);
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(7)]
        public void EarthquakeHard_OffersNextEpisodeIntoFire_WhenFireOpensAndOnHardSevenReplay(int last)
        {
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Earthquake, Difficulty.Hard);
            for (var n = 7; n >= 1; n--)
                if (n != last)
                    Assert.That(LevelCompletion.Record(progress, Hard(n), 2, Installed).OffersNextEpisode, Is.False);

            var opening =LevelCompletion.Record(progress, Hard(last), 2, Installed);
            Assert.That(opening.Opened, Is.EqualTo(new[] { "Fire/Easy" }));
            Assert.That(opening.OffersNextEpisode, Is.True);
            for (var n = 1; n <= 7; n++)
            {
                var replay = LevelCompletion.Record(progress, Hard(n), 1, Installed);
                Assert.That(replay.Opened, Is.Empty);
                Assert.That(replay.OffersNextEpisode, Is.EqualTo(n == 7));
                Assert.That(replay.BestStars, Is.EqualTo(2));
            }
        }

        // Spec: one Next Episode rule for every Episode. After the last Hard Level, Next Episode shows when the
        // next Episode is Open and has a Playable Level. Typhoon Normal 1 is Playable, so Fire leads into Typhoon.
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(7)]
        public void FireHard_OffersNextEpisodeIntoTyphoon_WhenTyphoonOpensAndOnHardSevenReplay(int last)
        {
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Fire, Difficulty.Hard);
            for (var n = 7; n >= 1; n--)
                if (n != last)
                    Assert.That(LevelCompletion.Record(progress, FireHard(n), 3, Installed).OffersNextEpisode, Is.False,
                        "Fire Hard " + n + " before the other Hard Levels are completed");

            var opening =LevelCompletion.Record(progress, FireHard(last), 3, Installed);
            Assert.That(opening.EpisodeCompleted, Is.True);
            Assert.That(opening.Opened, Is.EqualTo(new[] { "Typhoon/Easy" }));
            Assert.That(opening.OffersNextEpisode, Is.True, "finishing Fire opens Typhoon, which has a Playable Level");
            for (var n = 1; n <= 7; n++)
                Assert.That(LevelCompletion.Record(progress, FireHard(n), 3, Installed).OffersNextEpisode, Is.EqualTo(n == 7),
                    "a replay of Fire Hard " + n);
        }

        [Test]
        public void FireHardSeven_OffersNoNextEpisode_WhileTyphoonHasNoPlayableLevel()
        {
            var noTyphoon = PlayableIn(Episode.Earthquake, Episode.Fire);
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Fire, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++)
            {
                r = LevelCompletion.Record(progress, FireHard(n), 3, noTyphoon);
                Assert.That(r.OffersNextEpisode, Is.False, "Fire Hard " + n);
            }
            Assert.That(r.Opened, Is.EqualTo(new[] { "Typhoon/Easy" }), "Typhoon still opens");
            Assert.That(LevelCompletion.Record(progress, FireHard(7), 3, noTyphoon).OffersNextEpisode, Is.False,
                "a replay of Fire Hard 7");
        }

        [Test]
        public void TyphoonHardSeven_OffersNoNextEpisode_WhileFloodHasNoPlayableLevel()
        {
            var noFlood = PlayableIn(Episode.Earthquake, Episode.Fire, Episode.Typhoon);
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Typhoon, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++)
            {
                r = LevelCompletion.Record(progress, TyphoonHard(n), 3, noFlood);
                Assert.That(r.OffersNextEpisode, Is.False, "Typhoon Hard " + n);
            }
            Assert.That(r.EpisodeCompleted, Is.True);
            Assert.That(r.Opened, Is.EqualTo(new[] { "Flood/Easy" }), "Flood still opens");
            Assert.That(LevelCompletion.Record(progress, TyphoonHard(7), 3, noFlood).OffersNextEpisode, Is.False,
                "a replay of Typhoon Hard 7");

            // The same rule leads on as soon as Flood has a Playable Level.
            var withFlood = new PlayableLevels(new LevelId(Episode.Flood, Difficulty.Easy, 1));
            Assert.That(LevelCompletion.Record(progress, TyphoonHard(7), 3, withFlood).OffersNextEpisode, Is.True,
                "a replay of Typhoon Hard 7 once Flood has a Playable Level");
        }

        // Typhoon Hard 7 leads into Flood once Flood has a Playable Level: here the Flood Scenarios installed now.
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(7)]
        public void TyphoonHard_OffersNextEpisodeIntoFlood_WhenFloodOpensAndOnHardSevenReplay(int last)
        {
            var installed = ScenarioFilesOnDisk().Playable;
            Assert.That(installed.AnyIn(Episode.Flood), Is.True, "Flood has a Playable Level");
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Typhoon, Difficulty.Hard);
            for (var n = 7; n >= 1; n--)
                if (n != last)
                    Assert.That(LevelCompletion.Record(progress, TyphoonHard(n), 3, installed).OffersNextEpisode, Is.False,
                        "Typhoon Hard " + n + " before the other Hard Levels are completed");

            var opening = LevelCompletion.Record(progress, TyphoonHard(last), 3, installed);
            Assert.That(opening.EpisodeCompleted, Is.True);
            Assert.That(opening.Opened, Is.EqualTo(new[] { "Flood/Easy" }));
            Assert.That(opening.OffersNextEpisode, Is.True, "finishing Typhoon opens Flood, which has a Playable Level");
            for (var n = 1; n <= 7; n++)
                Assert.That(LevelCompletion.Record(progress, TyphoonHard(n), 3, installed).OffersNextEpisode, Is.EqualTo(n == 7),
                    "a replay of Typhoon Hard " + n);
        }

        [Test]
        public void FloodHardSeven_OffersNoNextEpisode_WhileLandslideHasNoPlayableLevel()
        {
            var noLandslide = PlayableIn(Episode.Earthquake, Episode.Fire, Episode.Typhoon, Episode.Flood);
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Flood, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++)
            {
                r = LevelCompletion.Record(progress, FloodHard(n), 3, noLandslide);
                Assert.That(r.OffersNextEpisode, Is.False, "Flood Hard " + n);
            }
            Assert.That(r.EpisodeCompleted, Is.True);
            Assert.That(r.Opened, Is.EqualTo(new[] { "Landslide/Easy" }), "Landslide still opens");
            Assert.That(LevelCompletion.Record(progress, FloodHard(7), 3, noLandslide).OffersNextEpisode, Is.False,
                "a replay of Flood Hard 7");

            // The installed library has no Landslide Scenario either.
            var installed = ScenarioFilesOnDisk().Playable;
            Assert.That(installed.IsPlayable(FloodHard(7)), Is.True, "Flood Hard 7 is installed and Playable");
            Assert.That(installed.AnyIn(Episode.Landslide), Is.False, "Landslide has no Playable Level");
            Assert.That(LevelCompletion.Record(progress, FloodHard(7), 3, installed).OffersNextEpisode, Is.False,
                "a replay of Flood Hard 7 with the installed Scenarios");
        }

        static ScenarioLibrary ScenarioFilesOnDisk() => new ScenarioLibrary(Directory
            .GetFiles("Assets/Resources/Scenarios", "*.json", SearchOption.AllDirectories)
            .Select(path => Scenario.Parse(File.ReadAllText(path))));

        [Test]
        public void NextEpisode_IsNeverOfferedWithoutThePlayableLevels()
        {
            // Record without the Playable Levels updates the save the same way, and never offers Next Episode.
            var progress = ProgressState.NewGame();
            progress.Open(Episode.Earthquake, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++) r = LevelCompletion.Record(progress, Hard(n), 3);
            Assert.That(r.Opened, Is.EqualTo(new[] { "Fire/Easy" }));
            Assert.That(r.OffersNextEpisode, Is.False);
            Assert.That(LevelCompletion.Record(progress, Hard(7), 3).OffersNextEpisode, Is.False);
        }

        [Test]
        public void CompletingTheLastEpisode_OpensNothing()
        {
            var every = new PlayableLevels(Curriculum.AllLevels().ToArray());
            var p = ProgressState.NewGame();
            p.Open(Episode.Landslide, Difficulty.Hard);
            CompletionResult r = null;
            for (var n = 1; n <= 7; n++) r = LevelCompletion.Record(p, new LevelId(Episode.Landslide, Difficulty.Hard, n), 3, every);
            Assert.That(r.EpisodeCompleted, Is.True);
            Assert.That(r.Opened, Is.Empty);
            Assert.That(r.OffersNextEpisode, Is.False, "no Episode comes after Landslide");
            Assert.That(LevelCompletion.Record(p, r.Level, 3, every).OffersNextEpisode, Is.False);
        }

        [Test]
        public void AbandonedAttempt_SavesNothing()
        {
            var saves = new SaveService(dir);
            var p = ProgressState.NewGame();
            var a = new Attempt(TestScenarios.Classroom());
            a.StartChoosing();
            a.Choose(0);
            // The Learner quits here: nothing calls LevelCompletion.
            Assert.That(File.Exists(saves.SavePath), Is.False);
            Assert.That(p.HasSavedProgress, Is.False);
        }

        [Test]
        public void Complete_BeforeTheSafeChoice_IsRefused()
        {
            var saves = new SaveService(dir);
            var a = new Attempt(TestScenarios.Classroom());
            a.StartChoosing();
            Assert.Throws<InvalidOperationException>(() => LevelCompletion.Complete(ProgressState.NewGame(), Easy(1), a, saves, Installed));
            Assert.That(File.Exists(saves.SavePath), Is.False);
        }

        [Test]
        public void Complete_FromACompletedAttempt_UsesItsStars()
        {
            var saves = new SaveService(dir);
            var p = ProgressState.NewGame();
            var a = new Attempt(TestScenarios.Classroom());
            a.StartChoosing();
            a.Choose(0);
            a.TryAgain();
            a.Choose(TestScenarios.Safe);
            a.Complete();
            var r = LevelCompletion.Complete(p, Easy(1), a, saves, Installed);
            Assert.That(r.Stars, Is.EqualTo(2));
            Assert.That(saves.Load().Progress.StarsFor(Easy(1)), Is.EqualTo(2));
        }

        [Test]
        public void Next_IsTheFollowingLevelInTheSameDifficulty()
        {
            Assert.That(LevelCompletion.TryNext(Easy(1), out var next), Is.True);
            Assert.That(next, Is.EqualTo(Easy(2)));
            Assert.That(LevelCompletion.TryNext(Easy(3), out _), Is.False, "the last Easy Level has no Next");
        }

        static readonly PlayableLevels Earthquake = new PlayableLevels(
            Easy(1), Easy(2), Easy(3), Normal(1), Normal(2), Normal(3), Normal(4), Normal(5), Hard(1));

        [Test]
        public void LastLevelOfADifficulty_LeadsToTheNextDifficulty_OnlyWhenItIsOpenAndPlayable()
        {
            var p = ProgressState.NewGame();
            Assert.That(LevelCompletion.TryNextDifficulty(Easy(3), p, Earthquake, out _), Is.False, "Normal is not open yet");

            p.Open(Episode.Earthquake, Difficulty.Normal);
            Assert.That(LevelCompletion.TryNextDifficulty(Easy(3), p, Earthquake, out var next), Is.True);
            Assert.That(next, Is.EqualTo(Difficulty.Normal));
            Assert.That(LevelCompletion.TryNextDifficulty(Easy(2), p, Earthquake, out _), Is.False,
                "only the last Level of a Difficulty offers the next one; the others offer the Next Level");

            p.Open(Episode.Earthquake, Difficulty.Hard);
            Assert.That(LevelCompletion.TryNextDifficulty(Normal(5), p, Earthquake, out next), Is.True);
            Assert.That(next, Is.EqualTo(Difficulty.Hard));
            Assert.That(LevelCompletion.TryNextDifficulty(Normal(5), p, new PlayableLevels(Normal(5)), out _), Is.False,
                "a Difficulty with no Playable Level is not offered");
            Assert.That(LevelCompletion.TryNextDifficulty(Hard(7), p, Earthquake, out _), Is.False, "Hard is the last Difficulty");
        }
    }
}
