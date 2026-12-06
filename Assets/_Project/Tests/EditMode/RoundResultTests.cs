using NUnit.Framework;

namespace SnowGame.Tests
{
    public class RoundResultTests
    {
        [TestCase(0, 60, false)]
        [TestCase(1, 61, true)]
        [TestCase(20, 80, true)]
        public void EachRemainingSnowballAddsOnePoint(int snow, int score, bool won)
        {
            var result = new RoundResult(0, 60, 6, 3, snow);
            Assert.That(result.PlayerScore, Is.EqualTo(score));
            Assert.That(result.PlayerWon, Is.EqualTo(won));
        }

        [TestCase(0, 60, 6, 3, 60, false, 0)]   // Tie after the gift bonus.
        [TestCase(1, 60, 6, 3, 61, true, 2)]    // Exactly half saved.
        [TestCase(0, 0, 6, 0, 120, true, 3)]    // Every gift saved.
        [TestCase(0, 21, 6, 5, 20, false, 0)]   // A saved gift on a loss.
        [TestCase(0, 0, 6, 5, 20, true, 1)]     // One gift left.
        [TestCase(10, 0, 6, 6, 10, false, 0)]    // Losing every gift ends the defence.
        [TestCase(0, 0, 5, 3, 40, true, 1)]     // Below half of an odd pile.
        [TestCase(0, 0, 5, 2, 60, true, 2)]     // Above half of an odd pile.
        public void ScoresRoundAtFinish(int player, int king, int total, int stolen,
            int expectedScore, bool expectedWin, int expectedStars)
        {
            var result = new RoundResult(player, king, total, stolen);

            Assert.That(result.PlayerScore, Is.EqualTo(expectedScore));
            Assert.That(result.KingScore, Is.EqualTo(king));
            Assert.That(result.PlayerWon, Is.EqualTo(expectedWin));
            Assert.That(result.Stars, Is.EqualTo(expectedStars));
            Assert.That(result.TotalGifts, Is.EqualTo(total));
            Assert.That(result.SavedGifts, Is.EqualTo(total - stolen));
        }
    }
}
