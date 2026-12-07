using System;
using System.Collections.Generic;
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

    /// <summary>A thing that sways in the Wind on its own frames, in its place: a tree, or the clothes on a line.</summary>
    [Serializable]
    public sealed class TyphoonSway
    {
        public Image image;
        public Sprite[] frames;
        [Tooltip("Seconds per frame, or 0 for the usual sway speed. The bedroom window rattles faster.")]
        public float frameSeconds;
    }

    /// <summary>
    /// The selected Level's Rain, Wind and Dark Sky layers (see CONTEXT.md). Outdoors the Rain streaks cover the
    /// scene, the Dark Sky tints the sky, and in the Wind the trees and the clothes sway in their places while
    /// small leaves blow across the top band only. Indoors the storm shows only in the window view, as rain on the
    /// glass, grey panes and small leaves blowing past the top of the window. Nothing heavier than a leaf moves.
    /// All of it shares the scaled Level clock, so Pause stops it, and a "during" Level fades it in over 1.5 seconds.
    /// </summary>
    public sealed class TyphoonLayers : MonoBehaviour
    {
        public const float FadeSeconds = 1.5f;
        const float RainFrameSeconds = 0.12f;
        const float WindowFrameSeconds = 0.18f;
        const float SwayFrameSeconds = 0.2f;
        const float LeafFrameSeconds = 0.18f;
        // Art pixels per second as a leaf blows left, the way the rain slants.
        const float LeafSpeed = 36f;
        // A leaf fades in and out over this many art pixels at each end of its band.
        const float LeafFade = 8f;
        // UI units per art pixel: the layers cover the 1920 x 1080 cast of 480 x 270 art.
        const float UnitsPerPixel = 4f;
        const float ArtHeight = 270f;

        public CanvasGroup opacity;
        [Tooltip("Outdoor Rain over the whole scene, or empty indoors.")]
        public Image rain;
        public Sprite[] lightRainFrames, heavyRainFrames;
        [Tooltip("Outdoor Dark Sky tint, or empty indoors.")]
        public Image darkSky;
        [Tooltip("Indoor window view in the storm: rain on the glass, grey panes and swaying trees.")]
        public Image window;
        public Sprite[] windowFrames;
        [Tooltip("Outdoor Wind: the trees and the clothes that sway in their places.")]
        public TyphoonSway[] sway = new TyphoonSway[0];
        [Tooltip("Outdoor Wind: the small leaves that blow across the top band.")]
        public Image[] leaves = new Image[0];
        public Sprite[] leafFrames;
        [Tooltip("Where the leaves blow, in art pixels from the upper left. The whole leaf stays inside it.")]
        public Rect leafBand;

        [Tooltip("Typhoon Hard 4's calm glass, under the storm window, with the bike in the yard. Empty elsewhere.")]
        public Image calmWindow;

        Sprite[] rainFrames;
        float elapsed;
        float storm = 1f;

        /// <summary>
        /// How much of the storm glass shows over the calm glass, from 1 (the storm) to 0 (the calm of the eye of
        /// the storm). It is 1 in every Level without the calm step.
        /// </summary>
        public float Storm => storm;

        /// <summary>The layer clock in seconds since the Level started. It stands still while the Level is paused.</summary>
        public float Elapsed => elapsed;

        public bool HasLayers => Shown(rain) || Shown(darkSky) || Shown(window) || SwayShown || LeavesShown;

        bool SwayShown => sway != null && sway.Length > 0 && Shown(sway[0].image);

        bool LeavesShown => leaves != null && leaves.Length > 0 && Shown(leaves[0]);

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
            foreach (var thing in sway ?? new TyphoonSway[0])
                Show(thing.image, wind && thing.frames != null && thing.frames.Length > 0);
            foreach (var leaf in leaves ?? new Image[0])
                Show(leaf, wind && leafFrames != null && leafFrames.Length > 0);
            SetStorm(1f);
            ShowAt(0f);
        }

        /// <summary>Blends the storm window over the calm glass: 1 shows the storm, 0 the calm (design H4).</summary>
        public void SetStorm(float value)
        {
            storm = Mathf.Clamp01(value);
            if (window == null) return;
            var color = window.color;
            color.a = storm;
            window.color = color;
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
            foreach (var thing in sway ?? new TyphoonSway[0])
                if (Shown(thing.image))
                    thing.image.sprite = thing.frames[Mathf.FloorToInt(
                        seconds / (thing.frameSeconds > 0f ? thing.frameSeconds : SwayFrameSeconds)) % thing.frames.Length];
            for (var i = 0; leaves != null && i < leaves.Length; i++)
                if (Shown(leaves[i])) PlaceLeaf(i, seconds);
        }

        // The leaves blow left across the band, spaced evenly, bobbing up and down inside it and fading at its ends.
        void PlaceLeaf(int index, float seconds)
        {
            var leaf = leaves[index];
            var size = leaf.rectTransform.sizeDelta / UnitsPerPixel;
            var travel = Mathf.Max(1f, leafBand.width - size.x);
            var rise = Mathf.Max(0f, leafBand.height - size.y);
            var along = Mathf.Repeat(seconds * LeafSpeed + travel * index / leaves.Length, travel);
            var x = Mathf.Round(leafBand.xMax - size.x - along);
            var y = Mathf.Round(leafBand.yMin + rise * 0.5f * (1f + Mathf.Sin(seconds * 3f + index * 2.1f)));
            leaf.rectTransform.anchoredPosition = new Vector2(x * UnitsPerPixel, (ArtHeight - y - size.y) * UnitsPerPixel);
            leaf.sprite = leafFrames[(Mathf.FloorToInt(seconds / LeafFrameSeconds) + index) % leafFrames.Length];
            var color = leaf.color;
            color.a = Mathf.Clamp01(Mathf.Min(along, travel - along) / LeafFade);
            leaf.color = color;
        }

        /// <summary>Where each shown leaf is, in art pixels from the upper left of the art.</summary>
        public IEnumerable<Rect> LeafArtRects()
        {
            foreach (var leaf in leaves ?? new Image[0])
            {
                if (!Shown(leaf)) continue;
                var r = leaf.rectTransform;
                var size = r.sizeDelta / UnitsPerPixel;
                yield return new Rect(r.anchoredPosition.x / UnitsPerPixel,
                    ArtHeight - r.anchoredPosition.y / UnitsPerPixel - size.y, size.x, size.y);
            }
        }
    }
}
