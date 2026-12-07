using DisasterSafety.Core;
using NUnit.Framework;

namespace DisasterSafety.Tests
{
    /// <summary>
    /// The calm step of Typhoon Hard 4, the eye of the storm (design H4 and the specification): after the Action Bar
    /// shows, the Rain, the Wind and their loops fade out over 1.5 seconds of game time, and in the Safe Act-out they
    /// fade back in. Try Again returns to the calm. Pause passes no game time, so nothing changes while paused.
    /// </summary>
    public class StormCalmTests
    {
        [Test]
        public void StartsInTheFullStorm_WithTheLoopsPlaying()
        {
            var calm = new StormCalm();
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Storm));
            Assert.That(calm.Storm, Is.EqualTo(1f));
            Assert.That(calm.LoopsPlay, Is.True);
            Assert.That(calm.WindOn, Is.True);
        }

        [Test]
        public void TheStorm_StaysFull_UntilTheCalmBegins()
        {
            var calm = new StormCalm();
            calm.Advance(5f);
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Storm));
            Assert.That(calm.Storm, Is.EqualTo(1f));
        }

        [Test]
        public void TheCalm_FadesTheStormOut_OverOneAndAHalfSeconds_ThenTheLoopsStop()
        {
            var calm = new StormCalm();
            calm.BeginCalm();
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Calming));
            calm.Advance(0.75f);
            Assert.That(calm.Storm, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(calm.LoopsPlay, Is.True, "the loops fade with the layers");
            Assert.That(calm.WindOn, Is.False, "the Wind is off during the calm step");
            calm.Advance(0.75f);
            Assert.That(calm.Storm, Is.EqualTo(0f));
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Calm));
            Assert.That(calm.LoopsPlay, Is.False, "the loops are silent in the calm");
            Assert.That(StormCalm.FadeSeconds, Is.EqualTo(1.5f));
        }

        [Test]
        public void NoGameTime_WhilePaused_ChangesNothing()
        {
            var calm = new StormCalm();
            calm.BeginCalm();
            calm.Advance(0.3f);
            var storm = calm.Storm;
            calm.Advance(0f);
            calm.Advance(-1f);
            Assert.That(calm.Storm, Is.EqualTo(storm));
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Calming));
        }

        [Test]
        public void TheStormReturns_FadingBackIn_ThenTheFullStormPlaysOn()
        {
            var calm = new StormCalm();
            calm.BeginCalm();
            calm.Advance(2f);
            calm.BeginReturn();
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Returning));
            Assert.That(calm.WindOn, Is.True, "the Wind comes back with the storm");
            calm.Advance(0.75f);
            Assert.That(calm.Storm, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(calm.LoopsPlay, Is.True);
            calm.Advance(1f);
            Assert.That(calm.Storm, Is.EqualTo(1f));
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Storm));
        }

        // The Learner may choose the Safe Choice before the calm has finished fading in: the storm turns back from where it is.
        [Test]
        public void TheStormReturns_FromWhereTheCalmHadGot()
        {
            var calm = new StormCalm();
            calm.BeginCalm();
            calm.Advance(0.3f);
            calm.BeginReturn();
            calm.Advance(0.15f);
            Assert.That(calm.Storm, Is.EqualTo(0.9f).Within(1e-5f));
        }

        [Test]
        public void TheStorm_CannotReturn_BeforeTheCalmBegins()
        {
            var calm = new StormCalm();
            calm.BeginReturn();
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Storm));
            Assert.That(calm.Storm, Is.EqualTo(1f));
        }

        // Try Again shows the Action Bar again, so the scene goes back to the calm, not to the storm.
        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(3f)]
        public void TryAgain_ReturnsToTheCalm(float returnSeconds)
        {
            var calm = new StormCalm();
            calm.BeginCalm();
            calm.Advance(2f);
            calm.BeginReturn();
            calm.Advance(returnSeconds);
            calm.ResetToCalm();
            Assert.That(calm.Phase, Is.EqualTo(StormCalmPhase.Calm));
            Assert.That(calm.Storm, Is.EqualTo(0f));
            Assert.That(calm.LoopsPlay, Is.False);
            Assert.That(calm.WindOn, Is.False);
        }
    }
}
