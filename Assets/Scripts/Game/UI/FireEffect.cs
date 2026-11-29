using System.Collections;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>What starts a Fire "during" Level (design F5).</summary>
    public enum FireStart
    {
        /// <summary>The Fire Bell rings (school and mall).</summary>
        Bell,
        /// <summary>A Grown-up shouts "Fire!" in a speech bubble (home).</summary>
        Shout,
        /// <summary>The Student sees the Flames: nothing rings and nobody shouts.</summary>
        SeenFlames,
        /// <summary>The Student sees the Smoke at home: nothing rings and nobody shouts.</summary>
        SeenSmoke,
    }

    /// <summary>
    /// What starts a Fire "during" Level instead of a shake (see CONTEXT.md, Fire Bell). The Fire Bell on the
    /// wall rings loudly, with the music ducked, while the Student is surprised. Then it rings on quietly under
    /// the music until the Safe Act-out reaches its out-of-danger step (the Calm step). Pause stops the bell,
    /// and Resume rings it again (LevelController). At home there is no bell: a Grown-up shouts "Fire!" in a
    /// speech bubble instead (design F5), and nothing rings. Or the Student sees the Flames alone (F5): then
    /// nothing rings and nobody shouts, and the Student's surprise starts the Level.
    /// </summary>
    public sealed class FireEffect : MonoBehaviour
    {
        [Tooltip("The Fire Bell box on the wall. Its frames move only while it rings.")]
        public SpriteAnimator bell;
        [Tooltip("How long the bell rings loudly, with the music ducked, before the Action Bar slides up.")]
        public float alarmSeconds = 2.5f;

        public FireLayers layers;
        [Tooltip("What starts the Level: the Fire Bell (school, mall), a Grown-up's shout or the Student seeing the Flames (home).")]
        public FireStart start = FireStart.Bell;
        [Tooltip("The Grown-up who shouts \"Fire!\" when the start is Shout. Empty otherwise.")]
        public GrownUpActor shouter;

        /// <summary>True when a Grown-up's shout, not the Fire Bell, starts this Fire effect.</summary>
        public bool Shouts => start == FireStart.Shout && shouter != null;

        public bool IsRinging { get; private set; }

        /// <summary>
        /// Starts the Fire effect. The bell is ringing, or the shout is showing, when this returns. When the
        /// Student sees the Flames, nothing rings and nobody shouts.
        /// </summary>
        public IEnumerator Begin()
        {
            if (layers != null && layers.HasLayers)
                yield return new WaitUntil(() => layers.opacity.alpha >= 1f);
            switch (start)
            {
                case FireStart.Shout when shouter != null:
                    shouter.Say(UIStrings.ShoutFire, alarmSeconds);
                    break;
                case FireStart.Shout:
                    Debug.LogError("Fire effect '" + name + "' starts with a shout but has no shouter.");
                    break;
                case FireStart.Bell:
                    Ring();
                    AudioManager.DuckMusic(alarmSeconds);
                    break;
            }
        }

        public void Ring()
        {
            IsRinging = true;
            if (bell != null) bell.enabled = true;
            AudioManager.StartFireBell(alarmSeconds);
        }

        /// <summary>The Student is out of danger: the bell stops and rests on its first frame.</summary>
        public void Calm()
        {
            if (!IsRinging) return;
            IsRinging = false;
            if (bell != null) bell.Rest();
            AudioManager.StopFireBell();
        }

        // Leaving the Level never leaves the bell ringing.
        void OnDisable() => Calm();
    }
}
