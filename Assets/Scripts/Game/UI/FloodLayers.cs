using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    /// <summary>Which Floodwater a Flood Level shows: none, or the seep under the closed front door (design F3).</summary>
    public enum Floodwater
    {
        None,
        DoorSeep,
    }

    /// <summary>
    /// The selected Level's Floodwater (see CONTEXT.md). The door seep spreads through its three steps while it fades
    /// in, then stays at step 3 and shimmers. It follows the scaled Level clock, so Pause stops it.
    /// </summary>
    public sealed class FloodLayers : MonoBehaviour
    {
        public const float FadeSeconds = TyphoonLayers.FadeSeconds;
        public const int SeepSteps = 3;
        const float SeepFrameSeconds = 0.3f;

        public CanvasGroup opacity;
        [Tooltip("The seep under the closed front door, or empty.")]
        public Image seep;
        [Tooltip("Every shimmer frame of step 1, then of step 2, then of step 3.")]
        public Sprite[] seepFrames;

        float elapsed;

        /// <summary>The layer clock in seconds since the Level started. It stands still while the Level is paused.</summary>
        public float Elapsed => elapsed;

        /// <summary>How far the door seep has spread, from 1 to 3.</summary>
        public int SeepStep => Mathf.Min(SeepSteps, 1 + Mathf.FloorToInt(elapsed / (FadeSeconds / SeepSteps)));

        public bool HasLayers => seep != null && seep.gameObject.activeSelf;

        public void Select(Floodwater water)
        {
            if (seep != null) seep.gameObject.SetActive(water == Floodwater.DoorSeep);
            ShowAt(0f);
        }

        /// <summary>"Before" and "after" Levels show their Floodwater from the first frame, with no fade-in.</summary>
        public void ShowWithoutFade() => ShowAt(Mathf.Max(elapsed, FadeSeconds));

        void Update()
        {
            if (HasLayers && Time.deltaTime > 0f) ShowAt(elapsed + Time.deltaTime);
        }

        // The screenshot tool samples the same frames and fade as the live Level.
        public void ShowAt(float seconds)
        {
            elapsed = seconds;
            if (opacity != null) opacity.alpha = Mathf.Clamp01(seconds / FadeSeconds);
            if (!HasLayers) return;
            var shimmer = seepFrames.Length / SeepSteps;
            seep.sprite = seepFrames[(SeepStep - 1) * shimmer + Mathf.FloorToInt(seconds / SeepFrameSeconds) % shimmer];
        }
    }
}
