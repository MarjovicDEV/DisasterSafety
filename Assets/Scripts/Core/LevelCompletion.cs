using System;
using System.Collections.Generic;

namespace DisasterSafety.Core
{
    /// <summary>What finishing a Level changed in the Learner record.</summary>
    public sealed class CompletionResult
    {
        public LevelId Level;
        /// <summary>Stars earned in this Attempt.</summary>
        public int Stars;
        /// <summary>Best Stars ever earned for this Level (what the save keeps).</summary>
        public int BestStars;
        public bool FirstCompletion;
        /// <summary>Every Level of this Difficulty is now a Completed Level.</summary>
        public bool DifficultyCompleted;
        /// <summary>The Episode's Hard Levels are all completed, which finishes the Episode; a Safety Reminder belongs here.</summary>
        public bool EpisodeCompleted;
        /// <summary>Show Next Episode on Level Completed in place of the next Level.</summary>
        public bool OffersNextEpisode;
        /// <summary>What this completion opened, e.g. "Earthquake/Normal" or "Fire/Easy".</summary>
        public List<string> Opened = new List<string>();
    }

    /// <summary>
    /// Records a Completed Level, applies the unlock rules, and saves, in that order, so the
    /// save file already holds the result when Level Completed appears. There are no locks
    /// inside a Difficulty: completing all Easy Levels opens Normal, all Normal opens Hard, and
    /// all Hard completes the Episode and opens the next one. Next Episode is one rule for every
    /// Episode: after the last Hard Level, it shows when the next Episode is Open and has a Playable Level.
    /// </summary>
    public static class LevelCompletion
    {
        /// <summary>Records and saves a Completed Attempt. Throws if the Attempt is not completed.</summary>
        public static CompletionResult Complete(ProgressState progress, LevelId id, Attempt attempt, SaveService saves,
            PlayableLevels content)
        {
            if (attempt == null) throw new ArgumentNullException(nameof(attempt));
            if (attempt.Phase != AttemptPhase.Completed)
                throw new InvalidOperationException("Only a Completed Attempt can be recorded.");
            return Complete(progress, id, attempt.Stars, saves, content);
        }

        public static CompletionResult Complete(ProgressState progress, LevelId id, int stars, SaveService saves,
            PlayableLevels content)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            var result = Record(progress, id, stars, content);
            saves.Save(progress);
            return result;
        }

        /// <summary>
        /// Updates the Learner record without saving, with no Playable Levels to lead into, so it never
        /// offers Next Episode. Setup that completes the Levels before the one under test uses it.
        /// </summary>
        public static CompletionResult Record(ProgressState progress, LevelId id, int stars) =>
            Record(progress, id, stars, PlayableLevels.None);

        /// <summary>
        /// Updates the Learner record without saving. After the last Hard Level, Next Episode shows when the
        /// next Episode is Open and has a Playable Level: on the completion that opens that Episode, and on
        /// later completions of Hard 7.
        /// </summary>
        public static CompletionResult Record(ProgressState progress, LevelId id, int stars, PlayableLevels content)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (content == null) throw new ArgumentNullException(nameof(content));
            stars = Math.Max(StarRule.MinStars, Math.Min(ProgressState.MaxStars, stars));

            var result = new CompletionResult
            {
                Level = id,
                Stars = stars,
                FirstCompletion = !progress.IsCompleted(id),
            };
            progress.RecordCompletion(id, stars);
            result.BestStars = progress.StarsFor(id);

            result.DifficultyCompleted = AllCompleted(progress, id.Episode, id.Difficulty);
            var hasNextEpisode = Curriculum.TryNextEpisode(id.Episode, out var nextEpisode);
            var canOfferNextEpisode = id.Difficulty == Difficulty.Hard && hasNextEpisode && content.AnyIn(nextEpisode);
            result.OffersNextEpisode = canOfferNextEpisode && !result.FirstCompletion
                && id.Number == Curriculum.LevelCount(Difficulty.Hard) && progress.IsOpen(nextEpisode);
            if (!result.DifficultyCompleted) return result;

            if (id.Difficulty == Difficulty.Easy) OpenIfNew(progress, result, id.Episode, Difficulty.Normal);
            else if (id.Difficulty == Difficulty.Normal) OpenIfNew(progress, result, id.Episode, Difficulty.Hard);
            else
            {
                result.EpisodeCompleted = true;
                if (hasNextEpisode)
                {
                    OpenIfNew(progress, result, nextEpisode, Difficulty.Easy);
                    if (canOfferNextEpisode && result.Opened.Count > 0) result.OffersNextEpisode = true;
                }
            }
            return result;
        }

        /// <summary>The following Level in the same Difficulty, if there is one.</summary>
        public static bool TryNext(LevelId id, out LevelId next)
        {
            next = default;
            if (id.Number >= Curriculum.LevelCount(id.Difficulty)) return false;
            next = new LevelId(id.Episode, id.Difficulty, id.Number + 1);
            return true;
        }

        /// <summary>
        /// After the last Level of a Difficulty, the next Difficulty of the same Episode, if it is Open and
        /// has a Playable Level. Hard is the last Difficulty, so it never has one.
        /// </summary>
        public static bool TryNextDifficulty(LevelId completed, ProgressState progress, PlayableLevels content, out Difficulty next)
        {
            next = default;
            if (completed.Number < Curriculum.LevelCount(completed.Difficulty)) return false;
            var index = -1;
            for (var i = 0; i < Curriculum.Difficulties.Count; i++)
                if (Curriculum.Difficulties[i] == completed.Difficulty) index = i;
            if (index < 0 || index + 1 >= Curriculum.Difficulties.Count) return false;
            next = Curriculum.Difficulties[index + 1];
            return progress.IsOpen(completed.Episode, next) && content.AnyIn(completed.Episode, next);
        }

        static bool AllCompleted(ProgressState progress, Episode e, Difficulty d)
        {
            for (var n = 1; n <= Curriculum.LevelCount(d); n++)
                if (!progress.IsCompleted(new LevelId(e, d, n))) return false;
            return true;
        }

        static void OpenIfNew(ProgressState progress, CompletionResult result, Episode e, Difficulty d)
        {
            if (progress.IsOpen(e, d)) return;
            progress.Open(e, d);
            result.Opened.Add(Curriculum.Key(e, d));
        }
    }
}
