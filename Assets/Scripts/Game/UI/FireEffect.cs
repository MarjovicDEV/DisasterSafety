using System.Collections;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>
    /// What starts a Fire "during" Level instead of a shake (see CONTEXT.md, Fire Bell). The Fire Bell on the
    /// wall rings loudly, with the music ducked, while the Student is surprised. Then it rings on quietly under
    /// the music until the Safe Act-out reaches its out-of-danger step (the Calm step). Pause stops the bell,
    /// and Resume rings it again (LevelController).
    /// </summary>
    public sealed class FireEffect : MonoBehaviour
    {
        [Tooltip("The Fire Bell box on the wall. Its frames move only while it rings.")]
        public SpriteAnimator bell;
        [Tooltip("How long the bell rings loudly, with the music ducked, before the Action Bar slides up.")]
        public float alarmSeconds = 2.5f;

        public FireLayers layers;

        public bool IsRinging { get; private set; }

        /// <summary>Starts the Fire effect. The bell is ringing when this returns.</summary>
        public IEnumerator Begin()
        {
            if (layers != null && layers.HasLayers)
                yield return new WaitUntil(() => layers.opacity.alpha >= 1f);
            Ring();
            AudioManager.DuckMusic(alarmSeconds);
            yield break;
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
