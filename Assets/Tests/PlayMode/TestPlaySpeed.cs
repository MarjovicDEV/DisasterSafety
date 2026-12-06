using System;
using System.Globalization;
using DisasterSafety.Game;
using UnityEngine;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// The game-time speed for a PlayMode run: 1, unless the run passes <c>-playSpeed N</c> (1 to 10). A faster run is
    /// for quick checks while fixing. A change is done only after a full run at speed 1, because some tests count
    /// real seconds and the UI fades always run in real time.
    /// </summary>
    static class TestPlaySpeed
    {
        static float? value;

        public static float Value => value ??= FromCommandLine(Environment.GetCommandLineArgs());

        /// <summary>Sets the game to run at <see cref="Value"/>, also after a scene load or a Resume.</summary>
        public static void Apply()
        {
            GameScenes.PlaySpeed = Value;
            Time.timeScale = Value;
        }

        /// <summary>Puts the game back to normal speed.</summary>
        public static void Reset()
        {
            GameScenes.PlaySpeed = 1f;
            Time.timeScale = 1f;
        }

        static float FromCommandLine(string[] args)
        {
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == "-playSpeed" && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var speed))
                    return Mathf.Clamp(speed, 1f, 10f);
            return 1f;
        }
    }
}
