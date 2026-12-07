namespace DisasterSafety.Core
{
    /// <summary>Where the calm step of Typhoon Hard 4 is: the full storm, fading out, the calm, or the storm fading back in.</summary>
    public enum StormCalmPhase
    {
        Storm,
        Calming,
        Calm,
        Returning,
    }

    /// <summary>
    /// The calm step of Typhoon Hard 4, the eye of the storm (design H4). After the Action Bar shows, the Rain, the
    /// Wind and their loops fade out over FadeSeconds of game time; in the Safe Act-out they fade back in from where
    /// they are. Try Again returns to the calm. Pause passes no game time, so nothing changes while paused.
    /// </summary>
    public sealed class StormCalm
    {
        public const float FadeSeconds = 1.5f;

        StormCalmPhase phase = StormCalmPhase.Storm;
        float storm = 1f;

        public StormCalmPhase Phase => phase;

        /// <summary>How much of the storm shows and sounds, from 1 (the full storm) to 0 (the calm).</summary>
        public float Storm => storm;

        /// <summary>The rain and wind loops play while any of the storm is left.</summary>
        public bool LoopsPlay => storm > 0f;

        /// <summary>The Wind is off while the storm fades out and in the calm, and comes back with the storm.</summary>
        public bool WindOn => phase == StormCalmPhase.Storm || phase == StormCalmPhase.Returning;

        public void BeginCalm()
        {
            if (phase == StormCalmPhase.Storm) phase = StormCalmPhase.Calming;
        }

        public void BeginReturn()
        {
            if (phase == StormCalmPhase.Calming || phase == StormCalmPhase.Calm) phase = StormCalmPhase.Returning;
        }

        public void ResetToCalm()
        {
            phase = StormCalmPhase.Calm;
            storm = 0f;
        }

        public void Advance(float seconds)
        {
            if (seconds <= 0f) return;
            var step = seconds / FadeSeconds;
            if (phase == StormCalmPhase.Calming)
            {
                storm -= step;
                if (storm <= 0f)
                {
                    storm = 0f;
                    phase = StormCalmPhase.Calm;
                }
            }
            else if (phase == StormCalmPhase.Returning)
            {
                storm += step;
                if (storm >= 1f)
                {
                    storm = 1f;
                    phase = StormCalmPhase.Storm;
                }
            }
        }
    }
}
