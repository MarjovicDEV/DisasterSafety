using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    /// <summary>
    /// People drawn as one prop who walk across a Setting on their own, such as the leaving family of Typhoon Hard 5.
    /// From the moment the cast shows, the prop plays its walk frames and moves right by distance at speed, in whole art
    /// pixels, then stands on its first frame. When something else moves it (Try Again puts it back at its start), it
    /// stops; once it is back at its start, it walks again. It follows Time.timeScale, so Pause stops it.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class PropWalk : MonoBehaviour
    {
        public Sprite[] frames;
        public float framesPerSecond = 1f / 0.14f;
        [Tooltip("How far it walks to the right, in UI units.")]
        public float distance;
        [Tooltip("How fast it walks, in UI units a second.")]
        public float speed;
        [Tooltip("UI units in one art pixel: it moves in whole art pixels.")]
        public float unitsPerPixel = 4f;

        RectTransform rect;
        Image image;
        Vector2 home;
        Vector2 lastPlaced;
        bool hasHome;
        bool walking;
        float walked;
        float time;

        /// <summary>True while it walks toward the end of its walk.</summary>
        public bool IsWalking => walking;

        void OnEnable()
        {
            if (!hasHome)
            {
                rect = (RectTransform)transform;
                image = GetComponent<Image>();
                home = rect.anchoredPosition;
                hasHome = true;
            }
            Begin();
        }

        void Begin()
        {
            walked = 0f;
            time = 0f;
            walking = distance > 0f;
            Place(home);
            ShowFrame(0);
        }

        void Update()
        {
            if (rect.anchoredPosition != lastPlaced)
            {
                // Something else moved it, such as Try Again putting it back. It walks again from its start.
                walking = false;
                if (rect.anchoredPosition != home) return;
                Begin();
            }
            if (!walking) return;
            walked = Mathf.Min(distance, walked + speed * Time.deltaTime);
            time += Time.deltaTime;
            var step = Mathf.Floor(walked / unitsPerPixel) * unitsPerPixel;
            Place(home + new Vector2(step, 0f));
            if (walked >= distance)
            {
                walking = false;
                ShowFrame(0);
                return;
            }
            if (frames != null && frames.Length > 0) ShowFrame(Mathf.FloorToInt(time * framesPerSecond) % frames.Length);
        }

        void Place(Vector2 position)
        {
            rect.anchoredPosition = position;
            lastPlaced = position;
        }

        void ShowFrame(int index)
        {
            if (frames == null || frames.Length == 0) return;
            if (image.sprite != frames[index]) image.sprite = frames[index];
        }
    }
}
