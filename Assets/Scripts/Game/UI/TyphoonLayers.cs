using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    /// <summary>How much Rain a Typhoon Level shows (design T3): none, light (sparse, thin) or heavy (dense).</summary>
    public enum TyphoonRain
    {
        None,
        Light,
        Heavy,
    }

    /// <summary>
    /// The selected Level's Rain, Wind and Dark Sky layers (see CONTEXT.md). Outdoors the Rain streaks cover the
    /// scene; indoors the storm shows only in the window view, as rain on the glass, grey panes and small leaves
    /// blowing past the top of the window. All of it shares the scaled Level clock, so Pause stops it, and a
    /// "during" Level fades it in over 1.5 seconds.
    /// </summary>
    public sealed class TyphoonLayers : MonoBehaviour
    {
        public const float FadeSeconds = 1.5f;
        const float RainFrameSeconds = 0.12f;
        const float WindowFrameSeconds = 0.18f;

        public CanvasGroup opacity;
        [Tooltip("Outdoor Rain over the whole scene, or empty indoors.")]
        public Image rain;
        public Sprite[] lightRainFrames, heavyRainFrames;
        [Tooltip("Outdoor Dark Sky tint, or empty indoors.")]
        public Image darkSky;
        [Tooltip("Indoor window view in the storm: rain on the glass, grey panes and swaying trees.")]
        public Image window;
        public Sprite[] windowFrames;

        Sprite[] rainFrames;
        float elapsed;

        /// <summary>The layer clock in seconds since the Level started. It stands still while the Level is paused.</summary>
        public float Elapsed => elapsed;

        public bool HasLayers => Shown(rain) || Shown(darkSky) || Shown(window);

        static bool Shown(Image image) => image != null && image.gameObject.activeSelf;

        static void Show(Image image, bool show)
        {
            if (image != null) image.gameObject.SetActive(show);
        }

        public void Select(TyphoonRain rainKind, bool wind, bool showDarkSky)
        {
            rainFrames = rainKind == TyphoonRain.Heavy ? heavyRainFrames : rainKind == TyphoonRain.Light ? lightRainFrames : null;
            Show(rain, rainFrames != null && rainFrames.Length > 0);
            Show(darkSky, showDarkSky);
            Show(window, (rainKind != TyphoonRain.None || wind || showDarkSky) && windowFrames != null && windowFrames.Length > 0);
            ShowAt(0f);
        }

        /// <summary>"Before" and "after" Levels show their layers from the first frame, with no fade-in.</summary>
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
            if (Shown(rain)) rain.sprite = rainFrames[Mathf.FloorToInt(seconds / RainFrameSeconds) % rainFrames.Length];
            if (Shown(window)) window.sprite = windowFrames[Mathf.FloorToInt(seconds / WindowFrameSeconds) % windowFrames.Length];
        }
    }
}
