using System.Collections;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>
    /// What starts a Typhoon "during" Level instead of a shake (design T3, T4). The Level's Rain, Wind and Dark
    /// Sky fade in over about 1.5 seconds with the rain and wind loops under the music, then the warning is said
    /// in a speech bubble with the voice blip (the Teacher, the radio, the TV or the Barangay Tanod). There is
    /// no lightning and no thunder. Pause stops the layers and the loops, and Resume continues them
    /// (LevelController). A "before" or "after" Level shows its layers still, with quiet loops, from the start.
    /// </summary>
    public sealed class TyphoonEffect : MonoBehaviour
    {
        public TyphoonLayers layers;
        [Tooltip("Who says the warning in a speech bubble, or empty when a thing says it or the Caption tells the situation.")]
        public GrownUpActor warner;
        [Tooltip("The speech bubble of a thing that says the warning when no Grown-up does, such as the TV.")]
        public SpeechBubble warningBubble;
        [Tooltip("The warning line, from UIStrings.")]
        public string warning;
        [Tooltip("How long the warning bubble shows before the Student is surprised.")]
        public float warningSeconds = 2.5f;
        [Tooltip("The warner walks in from warnerFromX to its start place, once the layers are in, before the warning.")]
        public bool warnerWalksIn;
        [Tooltip("Where the warner starts its walk: the centre x in art pixels, at its start height.")]
        public float warnerFromX;

        TyphoonRain rain;
        bool wind;

        /// <summary>The bubble the warning shows in: the warner's, or the TV's. Null when the Caption tells the situation.</summary>
        public SpeechBubble WarningBubble => warner != null ? warner.bubble : warningBubble;

        public TyphoonRain Rain => rain;
        public bool Wind => wind;

        /// <summary>Chooses the selected Level's layers. Called when the Level's start entry is placed.</summary>
        public void Select(TyphoonRain rainKind, bool windOn, bool darkSky)
        {
            rain = rainKind;
            wind = windOn;
            layers?.Select(rainKind, windOn, darkSky);
        }

        /// <summary>The layers and the loops fade in, then the warning bubble shows. It is still showing when this returns.</summary>
        public IEnumerator Begin()
        {
            var walksIn = warner != null && warnerWalksIn;
            // The Barangay Tanod waits out of sight, behind the wall beside the window, while the storm fades in.
            if (walksIn) warner.PlaceAt(warnerFromX, warner.startY);
            AudioManager.StartWeather(rain, wind, TyphoonLayers.FadeSeconds);
            if (layers != null && layers.HasLayers)
                yield return new WaitUntil(() => layers.opacity.alpha >= 1f);
            if (walksIn)
            {
                yield return warner.WalkTo(warner.startX, warner.startY);
                warner.PlaceAtStart();
            }
            if (WarningBubble != null && !string.IsNullOrEmpty(warning))
            {
                if (warner != null) warner.Say(warning, warningSeconds);
                else
                {
                    // A thing such as the TV says the warning in its own bubble, with the same voice blip.
                    warningBubble.Say(warning, warningSeconds);
                    AudioManager.PlayBlip(1f);
                }
                yield return new WaitForSeconds(warningSeconds * 0.6f);
            }
        }

        /// <summary>A "before" or "after" Level: the layers show at once and the loops play quietly.</summary>
        public void StartStill()
        {
            layers?.ShowWithoutFade();
            AudioManager.StartWeather(rain, wind, 0f, quiet: true);
        }

        // Leaving the Level never leaves the rain and wind playing.
        void OnDisable() => AudioManager.StopWeather();
    }
}
