using System.Collections;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>
    /// What starts a Flood "during" Level instead of a shake (design F3). The Level's Rain, Dark Sky and Floodwater fade
    /// in over about 1.5 seconds with the rain loop under the music. Flood has no Wind, no lightning and no thunder.
    /// Pause stops the layers and the loop, and Resume continues them (LevelController). Try Again leaves the Floodwater
    /// at its full extent. A "before" or "after" Level shows its layers still, with a quiet loop, from the start.
    /// </summary>
    public sealed class FloodEffect : MonoBehaviour
    {
        [Tooltip("The Rain, the Dark Sky and the window view, as in a Typhoon Level but without Wind.")]
        public TyphoonLayers sky;
        public FloodLayers water;

        TyphoonRain rain;

        /// <summary>Chooses the selected Level's layers. Called when the Level's start entry is placed.</summary>
        public void Select(TyphoonRain rainKind, bool darkSky, Floodwater floodwater)
        {
            rain = rainKind;
            sky?.Select(rainKind, wind: false, darkSky);
            water?.Select(floodwater);
        }

        /// <summary>The layers and the rain loop fade in. The Floodwater is at its full extent when this returns.</summary>
        public IEnumerator Begin()
        {
            AudioManager.StartWeather(rain, false, TyphoonLayers.FadeSeconds);
            if (sky != null && sky.HasLayers) yield return new WaitUntil(() => sky.opacity.alpha >= 1f);
            if (water != null && water.HasLayers) yield return new WaitUntil(() => water.opacity.alpha >= 1f);
        }

        /// <summary>A "before" or "after" Level: the layers show at once and the rain loop plays quietly.</summary>
        public void StartStill()
        {
            sky?.ShowWithoutFade();
            water?.ShowWithoutFade();
            AudioManager.StartWeather(rain, false, 0f, quiet: true);
        }

        /// <summary>Shows every layer as it is this many seconds into the Level, for the screenshot tool.</summary>
        public void ShowAt(float seconds)
        {
            sky?.ShowAt(seconds);
            water?.ShowAt(seconds);
        }

        // Leaving the Level never leaves the rain playing.
        void OnDisable() => AudioManager.StopWeather();
    }
}
