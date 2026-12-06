using DisasterSafety.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Game
{
    /// <summary>Scene names and the moves between them. Works from Boot and from tests that load scenes directly.</summary>
    public static class GameScenes
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Level = "Level";

        /// <summary>
        /// How fast game time runs while not paused. It is 1 in the game; a PlayMode test run with -playSpeed raises it
        /// so the Act-outs play faster. Every place that unpauses the game uses it in place of 1.
        /// </summary>
        public static float PlaySpeed { get; set; } = 1f;

        /// <summary>Opens the Level scene for this Level. Restart and Replay use it too.</summary>
        public static void PlayLevel(LevelId id)
        {
            Time.timeScale = PlaySpeed;
            GameServices.CurrentLevel = id;
            SceneManager.LoadScene(Level);
        }

        /// <summary>Back to the Main Menu, which repeats the Continue check as it opens.</summary>
        public static void ToMainMenu()
        {
            Time.timeScale = PlaySpeed;
            GameServices.MenuDestination = null;
            SceneManager.LoadScene(MainMenu);
        }

        public static void ToEpisodeSelect(Episode episode)
        {
            Time.timeScale = PlaySpeed;
            GameServices.MenuDestination = (episode, null);
            SceneManager.LoadScene(MainMenu);
        }

        /// <summary>Back to the Main Menu, opened straight on Level Selection for this Episode and Difficulty.</summary>
        public static void ToLevelSelect(Episode episode, Difficulty difficulty)
        {
            Time.timeScale = PlaySpeed;
            GameServices.MenuDestination = (episode, difficulty);
            SceneManager.LoadScene(MainMenu);
        }
    }
}
