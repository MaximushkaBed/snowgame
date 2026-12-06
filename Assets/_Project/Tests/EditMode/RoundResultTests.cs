using NUnit.Framework;

namespace SnowGame.Tests
{
    public class RoundResultTests
    {
        [TestCase(6, 0, 3)]
        [TestCase(6, 1, 2)]
        [TestCase(6, 3, 2)]
        [TestCase(6, 5, 1)]
        [TestCase(6, 6, 0)]
        [TestCase(5, 2, 2)]
        [TestCase(5, 3, 1)]
        [TestCase(1, 0, 3)]
        [TestCase(1, 1, 0)]
        [TestCase(0, 0, 0)]
        public void OnlyGiftsStillInTheRoomDecideTheResult(int total, int stolen, int stars)
        {
            var result = new RoundResult(total, stolen);
            Assert.That(result.PlayerWon, Is.EqualTo(total > stolen));
            Assert.That(result.Stars, Is.EqualTo(stars));
            Assert.That(result.SavedGifts, Is.EqualTo(total - stolen));
        }
    }
}
