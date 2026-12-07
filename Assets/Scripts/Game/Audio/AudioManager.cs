using System.Collections;
using DisasterSafety.Core;
using UnityEngine;
using DisasterSafety.Game.UI;
using UnityEngine.SceneManagement;

namespace DisasterSafety.Game
{
    public enum Sfx
    {
        Click,
        Back,
        Open,
        Confirm,
        Locked,
        Type,
        Toggle,
        Sparkle,
        Soon,
        Rumble,
        Safe,
        Unsafe,
        Star,
        Opened,
        /// <summary>The Student's short voice blip under a Reaction or an Act-out line.</summary>
        Blip
    }

    /// <summary>Plays the menu and Level music and the UI sounds, following the Settings switches.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const float MusicVolume = 0.42f;
        const float SfxVolume = 0.8f;
        /// <summary>The share of the music volume left while the ground shakes.</summary>
        const float DuckedShare = 0.35f;
        /// <summary>The share of the Fire Bell volume left once it rings on quietly under the music.</summary>
        const float BellQuietShare = 0.3f;

        enum MusicMode { Menu, Gameplay, Completed }

        static AudioManager instance;

        AudioLibrary library;
        AudioPreferences preferences;
        MusicMode mode;
        int menuTrack;
        AudioSource music;
        AudioSource effects;
        AudioSource pitched;
        Coroutine fade;
        float duckUntil;
        bool ducked;
        bool swapping;
        AudioSource bell;
        bool bellOn;
        bool bellPaused;
        float bellQuietAt;
        AudioSource rain;
        AudioSource wind;
        bool weatherOn;
        bool weatherPaused;
        bool weatherQuiet;
        bool heavyRain;
        float weatherStartedAt;
        float weatherFadeSeconds;
        float weatherLevel = 1f;

        // The Typhoon loops' share of the sound volume, and the share left in a "before" or "after" Level.
        const float HeavyRainShare = 0.8f;
        const float LightRainShare = 0.6f;
        const float WindShare = 0.6f;
        const float WeatherQuietShare = 0.5f;

        public static void EnsureExists()
        {
            if (instance != null)
            {
                instance.BindPreferences();
                return;
            }
            GameServices.Initialize();
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
            instance.Setup();
        }

        /// <summary>True while the Fire Bell rings: started, not paused, and not stopped. For tests.</summary>
        public static bool FireBellRinging => instance != null && instance.bellOn && !instance.bellPaused;

        /// <summary>True while a rain loop plays: started, not paused, and not stopped. For tests.</summary>
        public static bool RainLoopPlaying => instance != null && instance.WeatherAudible && instance.rain.clip != null;

        /// <summary>True while the wind loop plays: started, not paused, and not stopped. For tests.</summary>
        public static bool WindLoopPlaying => instance != null && instance.WeatherAudible && instance.wind.clip != null;

        /// <summary>True while the rain or wind loop plays quietly, as in a "before" or "after" Level. For tests.</summary>
        public static bool WeatherQuiet => instance != null && instance.weatherOn && instance.weatherQuiet;

        /// <summary>
        /// How loud the rain and wind loops are, from 1 (the full storm) to 0 (silent), as the calm of Typhoon Hard 4
        /// fades them out and back in. Their volume follows it, and at 0 they stop until it rises again.
        /// </summary>
        public static float WeatherLevel => instance != null ? instance.weatherLevel : 1f;

        bool WeatherAudible => weatherOn && !weatherPaused && weatherLevel > 0f;

        /// <summary>True while the heavy rain on a tin roof plays; the music is ducked under it.</summary>
        public static bool HeavyRainPlaying => RainLoopPlaying && instance.heavyRain;

        /// <summary>
        /// Starts the Typhoon loops under the music (design T11): light rain or heavy rain on a tin roof, and wind
        /// with gusts. They fade in over fadeSeconds with the Rain and Wind layers. A "before" or "after" Level
        /// plays them quietly. The music ducks under heavy rain, as under the rumble, until StopWeather.
        /// </summary>
        public static void StartWeather(TyphoonRain rainKind, bool windOn, float fadeSeconds, bool quiet = false)
        {
            EnsureExists();
            var m = instance;
            m.rain.clip = rainKind == TyphoonRain.Heavy ? m.library?.rainHeavy : rainKind == TyphoonRain.Light ? m.library?.rainLight : null;
            m.wind.clip = windOn ? m.library?.wind : null;
            m.weatherOn = m.rain.clip != null || m.wind.clip != null;
            m.weatherPaused = false;
            m.weatherQuiet = quiet;
            m.weatherStartedAt = Time.unscaledTime;
            m.weatherFadeSeconds = fadeSeconds;
            m.weatherLevel = 1f;
            m.heavyRain = rainKind == TyphoonRain.Heavy && m.rain.clip != null;
            m.ApplyWeatherVolume();
            foreach (var source in new[] { m.rain, m.wind })
            {
                source.Stop();
                if (source.clip != null) source.Play();
            }
            m.ApplyPreferences();
        }

        public static void StopWeather()
        {
            if (instance == null || !instance.weatherOn) return;
            instance.weatherOn = false;
            instance.weatherLevel = 1f;
            instance.weatherPaused = false;
            instance.heavyRain = false;
            instance.rain.Stop();
            instance.wind.Stop();
            instance.rain.clip = instance.wind.clip = null;
            instance.ApplyPreferences();
        }

        /// <summary>Pause stops the rain and wind; Resume continues them.</summary>
        public static void PauseWeather(bool paused)
        {
            if (instance == null || !instance.weatherOn) return;
            instance.weatherPaused = paused;
            // In the full calm the loops stay silent on Resume, until the storm comes back.
            if (paused) instance.PauseWeatherSources(true);
            else if (instance.weatherLevel > 0f) instance.PauseWeatherSources(false);
        }

        /// <summary>
        /// Sets how loud the rain and wind loops are (see WeatherLevel). At 0 they stop; above 0 they play again,
        /// unless the Level is paused. The music is ducked under the heavy rain only while the rain is heard.
        /// </summary>
        public static void SetWeatherLevel(float level)
        {
            if (instance == null) return;
            var m = instance;
            level = Mathf.Clamp01(level);
            if (level == m.weatherLevel) return;
            var wasSilent = m.weatherLevel <= 0f;
            m.weatherLevel = level;
            if (!m.weatherOn) return;
            m.ApplyWeatherVolume();
            var silent = level <= 0f;
            if (silent == wasSilent) return;
            if (!m.weatherPaused) m.PauseWeatherSources(silent);
            m.ApplyPreferences();
        }

        void PauseWeatherSources(bool paused)
        {
            foreach (var source in new[] { rain, wind })
            {
                if (paused) source.Pause();
                else source.UnPause();
            }
        }

        void ApplyWeatherVolume()
        {
            var fade = weatherFadeSeconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - weatherStartedAt) / weatherFadeSeconds);
            var share = GameServices.Audio?.SoundOn != true ? 0f
                : SfxVolume * fade * weatherLevel * (weatherQuiet ? WeatherQuietShare : 1f);
            rain.volume = share * (heavyRain ? HeavyRainShare : LightRainShare);
            wind.volume = share * WindShare;
        }

        /// <summary>Rings the Fire Bell in a loop: loudly for loudSeconds, then quietly until StopFireBell.</summary>
        public static void StartFireBell(float loudSeconds)
        {
            EnsureExists();
            var m = instance;
            m.bellOn = true;
            m.bellPaused = false;
            m.bellQuietAt = Time.unscaledTime + loudSeconds;
            m.bell.clip = m.library != null ? m.library.fireBell : null;
            m.ApplyBellVolume();
            if (m.bell.clip != null) m.bell.Play();
        }

        public static void StopFireBell()
        {
            if (instance == null) return;
            instance.bellOn = false;
            instance.bellPaused = false;
            instance.bell.Stop();
        }

        /// <summary>Pause stops the Fire Bell; Resume rings it again.</summary>
        public static void PauseFireBell(bool paused)
        {
            if (instance == null || !instance.bellOn) return;
            instance.bellPaused = paused;
            if (paused) instance.bell.Pause();
            else instance.bell.UnPause();
        }

        void ApplyBellVolume()
        {
            var loud = Time.unscaledTime < bellQuietAt;
            bell.volume = GameServices.Audio?.SoundOn != true ? 0f : SfxVolume * (loud ? 1f : BellQuietShare);
        }

        /// <summary>The song playing now (or fading in), for tests.</summary>
        public static AudioClip CurrentMusic => instance != null ? instance.music.clip : null;

        public static void PlayCompletionMusic(Episode episode)
        {
            EnsureExists();
            var clip = instance.library?.Get(EpisodeMusic.ForCompletion(episode));
            instance.SelectMusic(clip, MusicMode.Completed);
        }

        public static void Play(Sfx sfx, float volume = 1f) => Play(sfx, volume, 1f);

        /// <summary>Plays a sound at a set pitch, e.g. a higher chime for each Star.</summary>
        public static void Play(Sfx sfx, float volume, float pitch)
        {
            EnsureExists();
            instance.PlayOneShot(sfx, volume, pitch);
        }

        /// <summary>How many voice blips actually played (sound on and the clip present), for tests.</summary>
        public static int BlipsPlayed { get; private set; }

        /// <summary>The Student's voice blip, quiet under the Safe and Unsafe sounds, at the speaker's pitch.</summary>
        public static void PlayBlip(float pitch)
        {
            EnsureExists();
            if (GameServices.Audio?.SoundOn != true || instance.library == null || instance.library.Get(Sfx.Blip) == null) return;
            BlipsPlayed++;
            instance.PlayOneShot(Sfx.Blip, 0.45f, pitch);
        }

        /// <summary>The blip for a Student: the girl's is pitched a little higher.</summary>
        public static void PlayBlip(DisasterSafety.Core.StudentKind kind) =>
            PlayBlip(kind == DisasterSafety.Core.StudentKind.Girl ? 1.25f : 1f);

        void Setup()
        {
            library = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.volume = 0f;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            pitched = gameObject.AddComponent<AudioSource>();
            pitched.playOnAwake = false;
            bell = gameObject.AddComponent<AudioSource>();
            bell.playOnAwake = false;
            bell.loop = true;
            rain = gameObject.AddComponent<AudioSource>();
            rain.playOnAwake = false;
            rain.loop = true;
            wind = gameObject.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.loop = true;

            SceneManager.activeSceneChanged += OnSceneChanged;
            BindPreferences();
            OnSceneChanged(default, SceneManager.GetActiveScene());
        }

        /// <summary>Lowers the music for a while (the earthquake rumble), then brings it back.</summary>
        public static void DuckMusic(float seconds)
        {
            EnsureExists();
            instance.duckUntil = Time.unscaledTime + seconds;
            instance.ducked = true;
            instance.ApplyPreferences();
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (preferences != null) preferences.Changed -= ApplyPreferences;
            if (instance == this) instance = null;
        }

        void BindPreferences()
        {
            if (preferences == GameServices.Audio) return;
            if (preferences != null) preferences.Changed -= ApplyPreferences;
            preferences = GameServices.Audio;
            if (preferences != null) preferences.Changed += ApplyPreferences;
            ApplyPreferences();
        }

        void OnSceneChanged(Scene from, Scene to)
        {
            BindPreferences();
            StopFireBell();
            StopWeather();
            if (library == null) return;

            if (to.name == GameScenes.Level)
                SelectMusic(library.Get(EpisodeMusic.ForLevel(GameServices.CurrentLevel)), MusicMode.Gameplay);
            else if (mode != MusicMode.Menu || music.clip == null)
                SelectMusic(MenuClip, MusicMode.Menu);
        }

        AudioClip MenuClip => library.Get(EpisodeMusic.MenuPlaylist[menuTrack]);

        void SelectMusic(AudioClip clip, MusicMode next)
        {
            if (next == mode && clip == music.clip && !swapping) return;
            var canFadeOut = mode != MusicMode.Completed && next != MusicMode.Completed
                && music.clip != null && clip != null;
            mode = next;
            duckUntil = 0f;
            ducked = false;
            if (fade != null) StopCoroutine(fade);

            if (canFadeOut)
            {
                swapping = true;
                fade = StartCoroutine(SwapMusic(clip));
            }
            else
            {
                swapping = false;
                // A completion cue belongs to its panel. Stop it immediately when leaving or replaying.
                music.volume = 0f;
                PlayMusic(clip);
                fade = StartCoroutine(FadeMusic(0.6f));
            }
        }

        IEnumerator SwapMusic(AudioClip clip)
        {
            yield return FadeMusic(0.4f, fadeOut: true);
            PlayMusic(clip);
            yield return FadeMusic(0.8f);
            swapping = false;
            fade = null;
        }

        void PlayMusic(AudioClip clip)
        {
            music.Stop();
            music.clip = clip;
            music.loop = mode == MusicMode.Gameplay;
            if (clip != null) music.Play();
        }

        float TargetVolume => GameServices.Audio?.MusicOn != true ? 0f
            : Time.unscaledTime < duckUntil || HeavyRainUnderMusic ? MusicVolume * DuckedShare : MusicVolume;

        // The music ducks under the heavy rain as it does under the rumble, while the rain is heard.
        bool HeavyRainUnderMusic => weatherOn && heavyRain && !weatherQuiet && weatherLevel > 0f;

        void ApplyPreferences()
        {
            if (swapping) return; // The swap reads the latest preference as it fades in.
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeMusic(0.6f));
        }

        void Update()
        {
            if (bellOn) ApplyBellVolume();
            if (weatherOn) ApplyWeatherVolume();
            if (ducked && Time.unscaledTime >= duckUntil)
            {
                ducked = false;
                ApplyPreferences();
            }

            if (mode == MusicMode.Menu && !swapping && music.clip != null && !music.isPlaying)
            {
                menuTrack = (menuTrack + 1) % EpisodeMusic.MenuPlaylist.Count;
                PlayMusic(MenuClip);
            }
        }

        IEnumerator FadeMusic(float seconds, bool fadeOut = false)
        {
            var start = music.volume;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                music.volume = Mathf.Lerp(start, fadeOut ? 0f : TargetVolume, t / seconds);
                yield return null;
            }
            music.volume = fadeOut ? 0f : TargetVolume;
        }

        void PlayOneShot(Sfx sfx, float volume, float pitch)
        {
            if (GameServices.Audio?.SoundOn != true || library == null) return;
            var clip = library.Get(sfx);
            if (clip == null) return;
            // PlayOneShot follows the source's pitch, so a pitched sound gets its own source.
            if (!Mathf.Approximately(pitch, 1f))
            {
                pitched.pitch = pitch;
                pitched.PlayOneShot(clip, SfxVolume * volume);
                return;
            }
            effects.pitch = sfx == Sfx.Type || sfx == Sfx.Click ? Random.Range(0.94f, 1.06f) : 1f;
            effects.PlayOneShot(clip, SfxVolume * volume);
        }
    }
}
