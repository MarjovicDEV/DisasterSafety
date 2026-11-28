using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    /// <summary>The selected Level's Smoke and Flames share the scaled Level clock, including the entry fade.</summary>
    public sealed class FireLayers : MonoBehaviour
    {
        public CanvasGroup opacity;
        public Image band, bandRepeat, smoke, repeat, flames;
        public Sprite[] bandFrames, driftFrames, flameFrames;
        float elapsed;

        public bool HasLayers => smoke.gameObject.activeSelf || flames.gameObject.activeSelf;

        public void Select(bool showSmoke, RectTransform flameSource)
        {
            band.gameObject.SetActive(showSmoke);
            bandRepeat.gameObject.SetActive(showSmoke);
            smoke.gameObject.SetActive(showSmoke);
            repeat.gameObject.SetActive(showSmoke);
            flames.gameObject.SetActive(flameSource != null);
            if (flameSource != null) flames.rectTransform.position = flameSource.position;
            ShowAt(0f);
        }

        static void Tile(Image first, Image next, Sprite frame, int offset)
        {
            first.sprite = next.sprite = frame;
            float width = first.rectTransform.rect.width;
            float shift = offset % 480 * width / 480f;
            float y = first.rectTransform.anchoredPosition.y;
            first.rectTransform.anchoredPosition = new Vector2(-shift, y);
            next.rectTransform.anchoredPosition = new Vector2(width - shift, y);
        }

        void Update()
        {
            if (HasLayers && Time.deltaTime > 0f) ShowAt(elapsed + Time.deltaTime);
        }

        // The screenshot tool samples the same frames and displacement as the live Level.
        public void ShowAt(float seconds)
        {
            elapsed = seconds;
            opacity.alpha = Mathf.Clamp01(seconds / 1.5f);
            if (smoke.gameObject.activeSelf)
            {
                int frame = Mathf.FloorToInt(seconds / 0.08f);
                int bandFrame = Mathf.FloorToInt(seconds / 0.22f);
                // The three painted band frames already move eight pixels per frame.
                int bandShift = bandFrame / bandFrames.Length * 24;
                Tile(band, bandRepeat, bandFrames[bandFrame % bandFrames.Length], bandShift);
                Tile(smoke, repeat, driftFrames[frame % driftFrames.Length], frame * 2);
            }
            if (flames.gameObject.activeSelf)
                flames.sprite = flameFrames[Mathf.FloorToInt(seconds / 0.15f) % flameFrames.Length];
        }
    }
}
