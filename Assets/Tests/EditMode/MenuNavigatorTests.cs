using System.IO;
using System.Linq;
using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    public class MenuNavigatorTests
    {
        sealed class FakeState : IMenuState
        {
            public bool HasDisplayName { get; set; }
            public bool HasStudent { get; set; }
            public bool CanContinue { get; set; }
            public (Episode, Difficulty) ContinueDestination { get; set; } = (Episode.Earthquake, Difficulty.Easy);
            /// <summary>Every Earthquake Difficulty and Fire Easy open, as after finishing Earthquake Hard.</summary>
            public bool EarthquakeDone { get; set; }
            /// <summary>Typhoon and all its Difficulties open, as in a save that has reached Typhoon Hard.</summary>
            public bool TyphoonOpen { get; set; }
            /// <summary>Flood and all its Difficulties open, as in a save that has reached Flood Hard.</summary>
            public bool FloodOpen { get; set; }
            public bool IsOpen(Episode e) =>
                e == Episode.Earthquake || (EarthquakeDone && e == Episode.Fire) || (TyphoonOpen && e == Episode.Typhoon)
                || (FloodOpen && e == Episode.Flood);
            public bool IsOpen(Episode e, Difficulty d) =>
                (e == Episode.Earthquake && (EarthquakeDone || d == Difficulty.Easy))
                || (EarthquakeDone && e == Episode.Fire && d == Difficulty.Easy)
                || (TyphoonOpen && e == Episode.Typhoon)
                || (FloodOpen && e == Episode.Flood);
        }

        FakeState state;
        MenuNavigator nav;

        [SetUp]
        public void SetUp()
        {
            state = new FakeState();
            nav = new MenuNavigator(state);
        }

        [Test]
        public void StartsOnMainMenu() => Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));

        [Test]
        public void EpisodeShortcut_OpensTheNoticeboardForAnOpenEpisodeAndBackReturnsToMain()
        {
            Assert.That(nav.OpenEpisodeSelect(Episode.Fire), Is.False);
            state.EarthquakeDone = true;
            Assert.That(nav.OpenEpisodeSelect(Episode.Fire), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.EpisodeSelect));
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard));
            Assert.That(nav.SelectedEpisode, Is.EqualTo(Episode.Fire));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Play_WithoutName_AsksForName()
        {
            nav.Play();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.NameEntry));
            nav.NameSaved();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.StudentPick));
            nav.StudentPicked();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.EpisodeSelect));
        }

        [Test]
        public void OfferStudentPick_NameWithoutStudent_ShowsPickerAndPickReturnsToMain()
        {
            state.HasDisplayName = true;
            Assert.That(nav.OfferStudentPick(), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.StudentPick));
            nav.StudentPicked();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void OfferStudentPick_WithStudentOrWithoutName_DoesNothing()
        {
            Assert.That(nav.OfferStudentPick(), Is.False, "no Display Name yet");
            state.HasDisplayName = true;
            state.HasStudent = true;
            Assert.That(nav.OfferStudentPick(), Is.False, "already picked");
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Back_FromStudentPick_GoesToMain()
        {
            state.HasDisplayName = true;
            nav.OfferStudentPick();
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Play_WithName_GoesToEpisodes()
        {
            state.HasDisplayName = true;
            nav.Play();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.EpisodeSelect));
        }

        [Test]
        public void Selection_WalksEpisodeDifficultyLevel_AndBackReturnsStepByStep()
        {
            state.HasDisplayName = true;
            nav.Play();
            Assert.That(nav.SelectEpisode(Episode.Earthquake), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.DifficultySelect));
            Assert.That(nav.SelectDifficulty(Difficulty.Easy), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.LevelSelect));
            Assert.That(nav.SelectedEpisode, Is.EqualTo(Episode.Earthquake));
            Assert.That(nav.SelectedDifficulty, Is.EqualTo(Difficulty.Easy));

            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.DifficultySelect));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.EpisodeSelect));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void LockedChoices_AreRefused()
        {
            state.HasDisplayName = true;
            nav.Play();
            Assert.That(nav.SelectEpisode(Episode.Fire), Is.False);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.EpisodeSelect));
            nav.SelectEpisode(Episode.Earthquake);
            Assert.That(nav.SelectDifficulty(Difficulty.Hard), Is.False);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.DifficultySelect));
        }

        [TestCase(MenuScreen.Settings)]
        [TestCase(MenuScreen.HowToPlay)]
        [TestCase(MenuScreen.NameEntry)]
        public void Back_FromMainMenuPanels_ReturnsToMain(MenuScreen panel)
        {
            if (panel == MenuScreen.Settings) nav.OpenSettings();
            if (panel == MenuScreen.HowToPlay) nav.OpenHowToPlay();
            if (panel == MenuScreen.NameEntry) nav.Play();
            Assert.That(nav.Current, Is.EqualTo(panel));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Back_OnMain_AsksToExit_AndBackAgainCancels()
        {
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.ExitConfirm));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void ExitConfirm_YesQuits_NoReturns()
        {
            nav.RequestExit();
            nav.CancelExit();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
            nav.RequestExit();
            Assert.That(nav.ConfirmExit(), Is.True);
        }

        [Test]
        public void Continue_WhenNotAllowed_StaysOnMain()
        {
            Assert.That(nav.Continue(), Is.False);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Continue_WhenAllowed_OpensLevelSelectForLastPlayed()
        {
            state.CanContinue = true;
            state.ContinueDestination = (Episode.Earthquake, Difficulty.Easy);
            Assert.That(nav.Continue(), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.LevelSelect));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.DifficultySelect));
        }

        [Test]
        public void OpenLevelSelect_FromLevelCompleted_ShowsThatEpisodeAndDifficulty()
        {
            Assert.That(nav.OpenLevelSelect(Episode.Earthquake, Difficulty.Easy), Is.True);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.LevelSelect));
            Assert.That(nav.SelectedEpisode, Is.EqualTo(Episode.Earthquake));
            Assert.That(nav.SelectedDifficulty, Is.EqualTo(Difficulty.Easy));
            nav.Back();
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.DifficultySelect));
        }

        [Test]
        public void OpenLevelSelect_ForALockedDifficulty_StaysOnMain()
        {
            Assert.That(nav.OpenLevelSelect(Episode.Earthquake, Difficulty.Hard), Is.False);
            Assert.That(nav.Current, Is.EqualTo(MenuScreen.Main));
        }

        [Test]
        public void Changed_ReportsEveryMove()
        {
            MenuScreen from = MenuScreen.Main, to = MenuScreen.Main;
            nav.Changed += (a, b) => { from = a; to = b; };
            nav.OpenSettings();
            Assert.That(from, Is.EqualTo(MenuScreen.Main));
            Assert.That(to, Is.EqualTo(MenuScreen.Settings));
        }

        // Backgrounds (C3, C4) ------------------------------------------------------------

        [Test]
        public void Background_MainMenuAndItsDialogs_ShowTheSchoolGate()
        {
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate));
            nav.OpenSettings();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "Settings");
            nav.Back();
            nav.OpenHowToPlay();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "How to Play");
            nav.Back();
            nav.RequestExit();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "Exit");
            nav.CancelExit();
            nav.Play();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "name entry");
            nav.NameSaved();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "Student picker");
        }

        [Test]
        public void Background_FreshSave_EarthquakeEasyWalkAndBack()
        {
            state.HasDisplayName = true;
            nav.Play();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard), "Episode selection");

            Assert.That(nav.SelectEpisode(Episode.Fire), Is.False, "Fire is locked on a fresh save");
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard), "a locked card keeps the noticeboard");

            nav.SelectEpisode(Episode.Earthquake);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround), "Earthquake Difficulty selection");
            Assert.That(nav.SelectDifficulty(Difficulty.Hard), Is.False, "Hard is locked on a fresh save");
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround), "a locked card keeps the drill ground");

            nav.SelectDifficulty(Difficulty.Easy);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Classroom), "Earthquake Easy Level selection");

            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround), "Back to Difficulty selection");
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard), "Back to Episode selection");
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.SchoolGate), "Back to the Main Menu");
        }

        [TestCase(Difficulty.Easy, MenuBackground.Classroom)]
        [TestCase(Difficulty.Normal, MenuBackground.Schoolyard)]
        [TestCase(Difficulty.Hard, MenuBackground.CoveredCourt)]
        public void Background_EarthquakeLevelSelection_MatchesTheDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            state.HasDisplayName = true;
            state.EarthquakeDone = true;
            nav.Play();
            nav.SelectEpisode(Episode.Earthquake);
            Assert.That(nav.SelectDifficulty(difficulty), Is.True);
            Assert.That(nav.Background, Is.EqualTo(expected));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround));
        }

        [Test]
        public void Background_ExistingSave_OpensFireWithTheStationAndTheLivingRoom()
        {
            state.HasDisplayName = true;
            state.EarthquakeDone = true;
            nav.Play();
            Assert.That(nav.SelectEpisode(Episode.Fire), Is.True, "Fire is open after Earthquake Hard");
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.FireStation), "Fire Difficulty selection");
            Assert.That(nav.SelectDifficulty(Difficulty.Easy), Is.True);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.FireHome), "Fire Easy Level selection");

            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.FireStation));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard));

            // Choosing Earthquake after Fire swaps the Episode background.
            nav.SelectEpisode(Episode.Earthquake);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround));
        }

        [TestCase(Difficulty.Easy, MenuBackground.FireHome)]
        [TestCase(Difficulty.Normal, MenuBackground.FireCorridor)]
        [TestCase(Difficulty.Hard, MenuBackground.FireStreet)]
        public void Background_FireLevelSelection_MatchesTheDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            Assert.That(MenuBackgrounds.For(MenuScreen.LevelSelect, Episode.Fire, difficulty), Is.EqualTo(expected));
            Assert.That(MenuBackgrounds.For(MenuScreen.DifficultySelect, Episode.Fire, difficulty),
                Is.EqualTo(MenuBackground.FireStation), "Fire Difficulty selection keeps the fire station");
        }

        [Test]
        public void Background_ExistingSave_OpensTyphoonWithTheBarangayHallAndTheGoBagDoorway()
        {
            state.HasDisplayName = true;
            state.EarthquakeDone = true;
            state.TyphoonOpen = true;
            nav.Play();
            Assert.That(nav.SelectEpisode(Episode.Typhoon), Is.True, "Typhoon is open after Fire Hard");
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.BarangayHall), "Typhoon Difficulty selection");
            Assert.That(nav.SelectDifficulty(Difficulty.Easy), Is.True);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.GoBagDoorway), "Typhoon Easy Level selection");

            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.BarangayHall));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard));

            // Choosing Fire after Typhoon swaps the Episode background.
            nav.SelectEpisode(Episode.Fire);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.FireStation));
        }

        [TestCase(Difficulty.Easy, MenuBackground.GoBagDoorway)]
        [TestCase(Difficulty.Normal, MenuBackground.RainyWindows)]
        [TestCase(Difficulty.Hard, MenuBackground.EvacuationGym)]
        public void Background_TyphoonLevelSelection_MatchesTheDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            Assert.That(MenuBackgrounds.For(MenuScreen.LevelSelect, Episode.Typhoon, difficulty), Is.EqualTo(expected));
            Assert.That(MenuBackgrounds.For(MenuScreen.DifficultySelect, Episode.Typhoon, difficulty),
                Is.EqualTo(MenuBackground.BarangayHall), "Typhoon Difficulty selection keeps the barangay hall");
        }

        [TestCase(Difficulty.Easy, MenuBackground.GoBagDoorway)]
        [TestCase(Difficulty.Normal, MenuBackground.RainyWindows)]
        [TestCase(Difficulty.Hard, MenuBackground.EvacuationGym)]
        public void Background_ReturnFromATyphoonLevel_ShowsThatDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            state.TyphoonOpen = true;
            Assert.That(nav.OpenLevelSelect(Episode.Typhoon, difficulty), Is.True);
            Assert.That(nav.Background, Is.EqualTo(expected));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.BarangayHall));
        }

        // Flood (art Batch 7): the creek bridge on Difficulty selection, and on Level selection the home's
        // front step with the rain boots on Easy, the school gate with the flooded road on Normal and the raised
        // road to the Evacuation Center on Hard.
        [Test]
        public void Background_ExistingSave_OpensFloodWithTheCreekBridgeAndTheRainBootsStep()
        {
            state.HasDisplayName = true;
            state.EarthquakeDone = true;
            state.TyphoonOpen = true;
            state.FloodOpen = true;
            nav.Play();
            Assert.That(nav.SelectEpisode(Episode.Flood), Is.True, "Flood is open after Typhoon Hard");
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.CreekBridge), "Flood Difficulty selection");
            Assert.That(nav.SelectDifficulty(Difficulty.Easy), Is.True);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.RainBootsStep), "Flood Easy Level selection");

            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.CreekBridge));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Noticeboard));

            // Choosing Typhoon after Flood swaps the Episode background.
            nav.SelectEpisode(Episode.Typhoon);
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.BarangayHall));
        }

        [TestCase(Difficulty.Easy, MenuBackground.RainBootsStep)]
        [TestCase(Difficulty.Normal, MenuBackground.FloodedSchoolGate)]
        [TestCase(Difficulty.Hard, MenuBackground.RaisedRoad)]
        public void Background_FloodLevelSelection_MatchesTheDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            Assert.That(MenuBackgrounds.For(MenuScreen.LevelSelect, Episode.Flood, difficulty), Is.EqualTo(expected));
            Assert.That(MenuBackgrounds.For(MenuScreen.DifficultySelect, Episode.Flood, difficulty),
                Is.EqualTo(MenuBackground.CreekBridge), "Flood Difficulty selection keeps the creek bridge");
        }

        [TestCase(Difficulty.Easy, MenuBackground.RainBootsStep)]
        [TestCase(Difficulty.Normal, MenuBackground.FloodedSchoolGate)]
        [TestCase(Difficulty.Hard, MenuBackground.RaisedRoad)]
        public void Background_ReturnFromAFloodLevel_ShowsThatDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            state.FloodOpen = true;
            Assert.That(nav.OpenLevelSelect(Episode.Flood, difficulty), Is.True);
            Assert.That(nav.Background, Is.EqualTo(expected));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.CreekBridge));
        }

        // Landslide has no Episode or Difficulty backgrounds in the game yet.
        [TestCase(Episode.Landslide)]
        public void Background_EpisodesAfterFlood_KeepTheNoticeboard(Episode episode)
        {
            foreach (var difficulty in Curriculum.Difficulties)
            {
                Assert.That(MenuBackgrounds.For(MenuScreen.DifficultySelect, episode, difficulty),
                    Is.EqualTo(MenuBackground.Noticeboard), episode + " Difficulty selection");
                Assert.That(MenuBackgrounds.For(MenuScreen.LevelSelect, episode, difficulty),
                    Is.EqualTo(MenuBackground.Noticeboard), episode + " " + difficulty + " Level selection");
            }
        }

        // Level selection turns Start on only for a Level in the installed Scenario library (GameServices.Content).
        // So each Typhoon Scenario is listed as Playable as soon as it passes ScenarioRules, and not before.
        [Test]
        public void TyphoonLevels_AreListedAsPlayable_AsSoonAsTheirScenariosPassTheRules()
        {
            var paths = Directory.GetFiles("Assets/Resources/Scenarios/Typhoon", "*.json", SearchOption.AllDirectories)
                .OrderBy(path => path).ToList();
            Assert.That(paths, Is.Not.Empty, "Typhoon has Scenario files");
            var scenarios = paths.Select(path => Scenario.Parse(File.ReadAllText(path))).ToList();
            Assert.That(scenarios, Has.None.Null, "every Typhoon Scenario file is readable");
            var library = new ScenarioLibrary(scenarios);
            Assert.That(library.Problems, Is.Empty, "every Typhoon Scenario passes ScenarioRules");

            var listed = Curriculum.AllLevels().Where(id => id.Episode == Episode.Typhoon)
                .Where(library.Playable.IsPlayable).Select(id => id.Key).ToList();
            Assert.That(listed, Is.EquivalentTo(scenarios.Select(s => s.level)), "one Playable Typhoon Level per Scenario file");
            Assert.That(listed, Does.Contain(new LevelId(Episode.Typhoon, Difficulty.Normal, 1).Key), "Typhoon Normal 1");

            var broken = Scenario.Parse(File.ReadAllText(paths[0]));
            broken.choices = broken.choices.Take(broken.choices.Length - 1).ToArray();
            var withBroken = new ScenarioLibrary(new[] { broken });
            Assert.That(withBroken.Problems, Is.Not.Empty, "one Choice short breaks ScenarioRules");
            Assert.That(withBroken.Playable.AnyIn(Episode.Typhoon), Is.False, "a Typhoon Scenario that breaks a rule is not listed");
        }

        // Each installed Flood Scenario is listed as Playable in Level selection.
        [Test]
        public void FloodLevels_AreListedAsPlayable_AsSoonAsTheirScenariosPassTheRules()
        {
            var paths = Directory.GetFiles("Assets/Resources/Scenarios/Flood", "*.json", SearchOption.AllDirectories)
                .OrderBy(path => path).ToList();
            Assert.That(paths, Is.Not.Empty, "Flood has Scenario files");
            var scenarios = paths.Select(path => Scenario.Parse(File.ReadAllText(path))).ToList();
            Assert.That(scenarios, Has.None.Null, "every Flood Scenario file is readable");
            var library = new ScenarioLibrary(scenarios);
            Assert.That(library.Problems, Is.Empty, "every Flood Scenario passes ScenarioRules");

            var listed = Curriculum.AllLevels().Where(id => id.Episode == Episode.Flood)
                .Where(library.Playable.IsPlayable).Select(id => id.Key).ToList();
            Assert.That(listed, Is.EquivalentTo(scenarios.Select(s => s.level)), "one Playable Flood Level per Scenario file");
            Assert.That(listed, Does.Contain(new LevelId(Episode.Flood, Difficulty.Normal, 2).Key), "Flood Normal 2");
        }

        [TestCase(Difficulty.Easy, MenuBackground.Classroom)]
        [TestCase(Difficulty.Normal, MenuBackground.Schoolyard)]
        [TestCase(Difficulty.Hard, MenuBackground.CoveredCourt)]
        public void Background_EarthquakeLevelSelection_StaysTheSame(Difficulty difficulty, MenuBackground expected)
        {
            Assert.That(MenuBackgrounds.For(MenuScreen.LevelSelect, Episode.Earthquake, difficulty), Is.EqualTo(expected));
            Assert.That(MenuBackgrounds.For(MenuScreen.DifficultySelect, Episode.Earthquake, difficulty),
                Is.EqualTo(MenuBackground.DrillGround));
        }

        [TestCase(Difficulty.Easy, MenuBackground.Classroom)]
        [TestCase(Difficulty.Normal, MenuBackground.Schoolyard)]
        [TestCase(Difficulty.Hard, MenuBackground.CoveredCourt)]
        public void Background_ReturnFromALevel_ShowsThatDifficulty(Difficulty difficulty, MenuBackground expected)
        {
            state.EarthquakeDone = true;
            Assert.That(nav.OpenLevelSelect(Episode.Earthquake, difficulty), Is.True);
            Assert.That(nav.Background, Is.EqualTo(expected));
            nav.Back();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.DrillGround));
        }

        [Test]
        public void Background_Continue_ShowsTheLastPlayedDifficulty()
        {
            state.EarthquakeDone = true;
            state.CanContinue = true;
            state.ContinueDestination = (Episode.Earthquake, Difficulty.Normal);
            nav.Continue();
            Assert.That(nav.Background, Is.EqualTo(MenuBackground.Schoolyard));
        }
    }
}
