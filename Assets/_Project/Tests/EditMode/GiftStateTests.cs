using NUnit.Framework;
using UnityEngine;

namespace SnowGame.Tests
{
    public sealed class GiftStateTests
    {
        private readonly object mouse = new object();
        private readonly object hero = new object();
        private readonly Vector3Int start = new Vector3Int(3, 4, 0);
        private readonly Vector3Int hit = new Vector3Int(7, 5, 0);

        [Test]
        public void ABoxCanOnlyBeTakenAtItsCellAndByOneCarrier()
        {
            var box = new GiftState(start);
            Assert.IsFalse(box.TryLift(mouse, hit, false));
            Assert.IsTrue(box.TryLift(mouse, start, false));
            Assert.IsFalse(box.TryLift(hero, start, true));
            Assert.IsFalse(box.TryDrop(hero, hit));
        }

        [Test]
        public void DeathLeavesTheSameBoxAtTheImpactCellForRescue()
        {
            var box = new GiftState(start);
            box.TryLift(mouse, start, false);
            Assert.IsTrue(box.TryDrop(mouse, hit));
            Assert.AreEqual(GiftLocation.Dropped, box.Location);
            Assert.AreEqual(hit, box.Cell);
            Assert.IsFalse(box.TryLift(hero, start, true));
            Assert.IsTrue(box.TryLift(hero, hit, true));
            Assert.IsFalse(box.TrySteal(hero, start));
            Assert.IsTrue(box.TryReturn(hero, start));
            Assert.AreEqual(GiftLocation.Waiting, box.Location);
        }

        [Test]
        public void AnotherMouseCanStealADropOnlyOnce()
        {
            var nextMouse = new object();
            var box = new GiftState(start);
            box.TryLift(mouse, start, false);
            box.TryDrop(mouse, hit);
            Assert.IsTrue(box.TryLift(nextMouse, hit, false));
            Assert.IsFalse(box.TrySteal(mouse, start));
            Assert.IsTrue(box.TrySteal(nextMouse, start));
            Assert.IsFalse(box.TrySteal(nextMouse, start));
            Assert.IsFalse(box.TryLift(hero, start, true));
            Assert.IsFalse(box.TryLift(mouse, start, false));
        }
    }
}
