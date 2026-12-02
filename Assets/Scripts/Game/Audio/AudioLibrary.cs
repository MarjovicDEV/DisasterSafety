using System;
using DisasterSafety.Core;
using UnityEngine;

namespace DisasterSafety.Game
{
    /// <summary>All clips in one asset at Resources/AudioLibrary, filled by the Editor build step.</summary>
    [CreateAssetMenu(menuName = "Disaster Safety/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "AudioLibrary";

        // Indexed by MusicTrack. Unused Episodes can leave their clips out of the build.
        public AudioClip[] music = Array.Empty<AudioClip>();
        public AudioClip click;
        public AudioClip back;
        public AudioClip open;
        public AudioClip confirm;
        public AudioClip locked;
        public AudioClip type;
        public AudioClip toggle;
        public AudioClip sparkle;
        public AudioClip soon;
        public AudioClip rumble;
        public AudioClip safe;
        public AudioClip unsafeChoice;
        public AudioClip star;
        public AudioClip opened;
        /// <summary>The Student's voice blip under a Reaction.</summary>
        public AudioClip blip;
        /// <summary>
        /// The Fire Bell: a recorded, human-made CC0 school alarm bell (sfx_fire_bell), which AudioManager loops.
        /// </summary>
        public AudioClip fireBell;
        /// <summary>
        /// The Typhoon loops: recorded, human-made CC0 light rain on a roof, heavy rain on a tin roof and wind
        /// gusts (sfx_rain_light, sfx_rain_heavy, sfx_wind), which AudioManager loops under the music.
        /// </summary>
        public AudioClip rainLight;
        public AudioClip rainHeavy;
        public AudioClip wind;

        public AudioClip Get(MusicTrack track) => (int)track < music.Length ? music[(int)track] : null;

        public AudioClip Get(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Click: return click;
                case Sfx.Back: return back;
                case Sfx.Open: return open;
                case Sfx.Confirm: return confirm;
                case Sfx.Locked: return locked;
                case Sfx.Type: return type;
                case Sfx.Toggle: return toggle;
                case Sfx.Sparkle: return sparkle;
                case Sfx.Soon: return soon;
                case Sfx.Rumble: return rumble;
                case Sfx.Safe: return safe;
                case Sfx.Unsafe: return unsafeChoice;
                case Sfx.Star: return star;
                case Sfx.Opened: return opened;
                case Sfx.Blip: return blip;
                default: return null;
            }
        }
    }
}
