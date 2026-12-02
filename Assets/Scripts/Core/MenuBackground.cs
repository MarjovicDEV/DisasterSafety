namespace DisasterSafety.Core
{
    /// <summary>
    /// The picture behind a menu screen (C3, C4). The Main Menu shows the school gate and
    /// Episode selection shows a noticeboard. DrillGround, FireStation and BarangayHall are Episode
    /// backgrounds; Classroom, Schoolyard and CoveredCourt are Earthquake's Difficulty backgrounds,
    /// FireHome, FireCorridor and FireStreet are Fire's (F9), and GoBagDoorway, RainyWindows and
    /// EvacuationGym are Typhoon's (T7). New backgrounds go at the end: the order is the sprite order.
    /// </summary>
    public enum MenuBackground
    {
        SchoolGate,
        Noticeboard,
        DrillGround,
        FireStation,
        Classroom,
        Schoolyard,
        CoveredCourt,
        FireHome,
        FireCorridor,
        FireStreet,
        BarangayHall,
        GoBagDoorway,
        RainyWindows,
        EvacuationGym
    }

    public static class MenuBackgrounds
    {
        /// <summary>
        /// The background for a screen and the current Episode and Difficulty. The Main Menu and its
        /// dialogs show the school gate. Fire's Level selection shows the living room on Easy, the school
        /// corridor with the Fire Bell box on Normal and the barangay street at dusk on Hard. Typhoon's
        /// Difficulty selection shows the barangay hall under Signal No. 2, and its Level selection shows the
        /// home doorway with the packed Go Bag on Easy, the classroom windows in the rain on Normal and the
        /// school gym used as an Evacuation Center on Hard. Episodes with no art of their own show the noticeboard.
        /// </summary>
        public static MenuBackground For(MenuScreen screen, Episode episode, Difficulty difficulty)
        {
            switch (screen)
            {
                case MenuScreen.EpisodeSelect:
                    return MenuBackground.Noticeboard;
                case MenuScreen.DifficultySelect:
                    switch (episode)
                    {
                        case Episode.Earthquake: return MenuBackground.DrillGround;
                        case Episode.Fire: return MenuBackground.FireStation;
                        case Episode.Typhoon: return MenuBackground.BarangayHall;
                        default: return MenuBackground.Noticeboard;
                    }
                case MenuScreen.LevelSelect:
                    switch (episode)
                    {
                        case Episode.Earthquake:
                            return ByDifficulty(difficulty, MenuBackground.Classroom, MenuBackground.Schoolyard,
                                MenuBackground.CoveredCourt);
                        case Episode.Fire:
                            return ByDifficulty(difficulty, MenuBackground.FireHome, MenuBackground.FireCorridor,
                                MenuBackground.FireStreet);
                        case Episode.Typhoon:
                            return ByDifficulty(difficulty, MenuBackground.GoBagDoorway, MenuBackground.RainyWindows,
                                MenuBackground.EvacuationGym);
                        default:
                            return MenuBackground.Noticeboard;
                    }
                default:
                    return MenuBackground.SchoolGate;
            }
        }

        static MenuBackground ByDifficulty(Difficulty difficulty, MenuBackground easy, MenuBackground normal,
            MenuBackground hard) =>
            difficulty == Difficulty.Easy ? easy : difficulty == Difficulty.Normal ? normal : hard;
    }
}
