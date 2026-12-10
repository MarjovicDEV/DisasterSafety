using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    /// <summary>
    /// Which Floodwater a Flood Level shows: none, the seep under the closed front door, the moving water outdoors, or
    /// the still water over the low part of the yard (design F3).
    /// </summary>
    public enum Floodwater
    {
        None,
        DoorSeep,
        Moving,
        Still,
    }

    /// <summary>
    /// The selected Level's Floodwater (see CONTEXT.md). The door seep spreads through its three steps while it fades
    /// in, then stays at step 3 and shimmers. The moving water, such as on the road past the schoolyard gate, shows at
    /// its full extent while it fades in, and its ripple lines run with the current on their own frames. The creek after
    /// the rain (fullFromStart) shows at full opacity from the first frame instead. The still water, such as over the low
    /// part of the yard, also shows at its full extent while it fades in, with a slow sheen on its own frames. All follow
    /// the scaled Level clock, so Pause stops them.
    /// </summary>
    public sealed class FloodLayers : MonoBehaviour
    {
        public const float FadeSeconds = TyphoonLayers.FadeSeconds;
        public const int SeepSteps = 3;
        const float SeepFrameSeconds = 0.3f;
        /// <summary>How long each frame of the moving water shows (Flood Batch 3: four frames at 180 ms).</summary>
        public const float MovingFrameSeconds = 0.18f;
        /// <summary>How long each sheen frame of the still water shows (Flood Batch 3: two frames at 400 ms).</summary>
        public const float StillFrameSeconds = 0.4f;

        public CanvasGroup opacity;
        [Tooltip("The seep under the closed front door, or empty.")]
        public Image seep;
        [Tooltip("Every shimmer frame of step 1, then of step 2, then of step 3.")]
        public Sprite[] seepFrames;
        [Tooltip("The moving water outdoors, or empty.")]
        public Image moving;
        [Tooltip("The full-size frames of the moving water, whose ripple lines run with the current.")]
        public Sprite[] movingFrames;
        [Tooltip("The still water outdoors, or empty.")]
        public Image still;
        [Tooltip("The full-size frames of the still water, whose sheen shifts slowly.")]
        public Sprite[] stillFrames;
        [Tooltip("The water shows at its full extent from the first frame of a \"during\" Level instead of fading in, as the creek after the rain (Flood Hard 3), whose channel is never empty.")]
        public bool fullFromStart;

        float elapsed;

        /// <summary>The layer clock in seconds since the Level started. It stands still while the Level is paused.</summary>
        public float Elapsed => elapsed;

        /// <summary>How far the door seep has spread, from 1 to 3.</summary>
        public int SeepStep => Mathf.Min(SeepSteps, 1 + Mathf.FloorToInt(elapsed / (FadeSeconds / SeepSteps)));

        /// <summary>The frame of the moving water that shows now.</summary>
        public int MovingFrame =>
            movingFrames == null || movingFrames.Length == 0 ? 0 : Mathf.FloorToInt(elapsed / MovingFrameSeconds) % movingFrames.Length;

        /// <summary>The sheen frame of the still water that shows now.</summary>
        public int StillFrame =>
            stillFrames == null || stillFrames.Length == 0 ? 0 : Mathf.FloorToInt(elapsed / StillFrameSeconds) % stillFrames.Length;

        public bool HasLayers => Shown(seep) || Shown(moving) || Shown(still);

        static bool Shown(Image image) => image != null && image.gameObject.activeSelf;

        public void Select(Floodwater water)
        {
            if (seep != null) seep.gameObject.SetActive(water == Floodwater.DoorSeep);
            if (moving != null) moving.gameObject.SetActive(water == Floodwater.Moving);
            if (still != null) still.gameObject.SetActive(water == Floodwater.Still);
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
            if (opacity != null) opacity.alpha = fullFromStart ? 1f : Mathf.Clamp01(seconds / FadeSeconds);
            if (Shown(seep))
            {
                var shimmer = seepFrames.Length / SeepSteps;
                seep.sprite = seepFrames[(SeepStep - 1) * shimmer + Mathf.FloorToInt(seconds / SeepFrameSeconds) % shimmer];
            }
            if (Shown(moving) && movingFrames != null && movingFrames.Length > 0) moving.sprite = movingFrames[MovingFrame];
            if (Shown(still) && stillFrames != null && stillFrames.Length > 0) still.sprite = stillFrames[StillFrame];
        }
    }
}
