using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DisasterSafety.Game.UI;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// A short fingerprint of an Act-out, so a test can check that an Act-out a new Level shares its Setting with
    /// stays as it was: the step kinds in order, and a hash of every field of every step.
    /// </summary>
    public static class ActOutFingerprint
    {
        public static string Kinds(ActOut act) => string.Join(" ", act.steps.Select(step => step.kind.ToString()));

        public static string Hash(ActOut act)
        {
            var text = new StringBuilder();
            text.Append(act.key).Append('|').Append(act.stopAfter).Append('|').Append(act.stopPose)
                .Append('|').Append(act.placeReaction).Append('|').Append(Num(act.reactionPosition.x))
                .Append(',').Append(Num(act.reactionPosition.y)).Append('\n');
            foreach (var step in act.steps)
            {
                text.Append(step.kind).Append('|').Append(Num(step.x)).Append('|').Append(Num(step.y))
                    .Append('|').Append(step.pose).Append('|').Append(Num(step.seconds)).Append('|').Append(step.line)
                    .Append('|').Append(step.target != null ? step.target.name : "")
                    .Append('|').Append(Num(step.place.x)).Append(',').Append(Num(step.place.y))
                    .Append('|').Append(step.grownUp != null ? step.grownUp.kind.ToString() : "")
                    .Append('|').Append(Num(step.grownUpDestination.x)).Append(',').Append(Num(step.grownUpDestination.y))
                    .Append('|').Append(step.grownUpAction).Append('|').Append(step.grownUpPose)
                    .Append('|').Append(step.faceLeft).Append('|').Append(step.showActor).Append('\n');
            }
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
                return BitConverter.ToString(bytes, 0, 8).Replace("-", "").ToLowerInvariant();
            }
        }

        static string Num(float value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
