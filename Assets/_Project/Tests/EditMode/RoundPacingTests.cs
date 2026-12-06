using NUnit.Framework;

namespace SnowGame.Tests
{
    public class RoundPacingTests
    {
        [Test]
        public void DefaultCurveMatchesAllTenRounds()
        {
            for (int round = 0; round < 10; round++)
            {
                var pacing = new RoundPacing(round, 90, 10, 1f, 0.1f);
                Assert.That(pacing.DurationSeconds, Is.EqualTo(90));
                Assert.That(pacing.WarningSeconds, Is.EqualTo(10));
                Assert.That(pacing.MouseSpeedMultiplier, Is.EqualTo((10 + round) / 10f).Within(0.00001f));
                Assert.That(pacing.FasterThanFirstRound, Is.EqualTo(round > 0));
            }
        }

        [Test]
        public void MouseGainAddsToTheConfiguredStartingSpeed()
        {
            var pacing = new RoundPacing(4, 45, 3, 0.75f, 0.25f);
            Assert.That(pacing.DurationSeconds, Is.EqualTo(45));
            Assert.That(pacing.WarningSeconds, Is.EqualTo(3));
            Assert.That(pacing.MouseSpeedMultiplier, Is.EqualTo(1.75f));
        }

        [Test]
        public void FlatDifficultyCurveKeepsTheSameSpeedAndHidesTheFasterMiceHint()
        {
            var pacing = new RoundPacing(9, 90, 10, 1.5f, 0f);
            Assert.That(pacing.MouseSpeedMultiplier, Is.EqualTo(1.5f));
            Assert.That(pacing.FasterThanFirstRound, Is.False);
        }

        [TestCase(10.01f, false)]
        [TestCase(10f, true)]
        [TestCase(0.1f, true)]
        [TestCase(0f, false)]
        public void WarningIsActiveOnlyInTheFinalSeconds(float remaining, bool expected)
        {
            var pacing = new RoundPacing(0, 90, 10, 1f, 0.1f);
            Assert.That(pacing.IsWarningActive(remaining), Is.EqualTo(expected));
        }

        [Test]
        public void ZeroDisablesTheWarningAndLongWarningsCoverTheEntireRound()
        {
            var silent = new RoundPacing(0, 5, 0, 1f, 0f);
            var shortRound = new RoundPacing(0, 5, 10, 1f, 0f);
            Assert.That(silent.IsWarningActive(1f), Is.False);
            Assert.That(shortRound.WarningSeconds, Is.EqualTo(5));
            Assert.That(shortRound.IsWarningActive(5f), Is.True);
        }
    }
}
