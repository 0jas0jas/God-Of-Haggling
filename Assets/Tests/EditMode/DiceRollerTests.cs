using System;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class DiceRollerTests
    {
        [Test]
        public void Roll_ReturnsInjectedValue()
        {
            var dice = new DiceRoller(new FakeRandom().Ints(20, 1, 7));
            Assert.AreEqual(20, dice.Roll());
            Assert.AreEqual(1, dice.Roll());
            Assert.AreEqual(7, dice.Roll());
        }

        [Test]
        public void SeededRolls_StayWithin1To20_AndHitBothEnds()
        {
            var dice = new DiceRoller(new SystemRandom(1234));
            bool saw1 = false, saw20 = false;
            for (int i = 0; i < 5000; i++)
            {
                int r = dice.Roll();
                Assert.That(r, Is.InRange(1, 20));
                saw1 |= r == 1;
                saw20 |= r == 20;
            }
            Assert.IsTrue(saw1 && saw20);
        }

        [Test]
        public void SameSeed_GivesSameRolls()
        {
            var a = new DiceRoller(new SystemRandom(42));
            var b = new DiceRoller(new SystemRandom(42));
            for (int i = 0; i < 100; i++)
                Assert.AreEqual(a.Roll(), b.Roll());
        }

        [Test]
        public void TooFewSides_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DiceRoller(new FakeRandom(), 1));
        }
    }
}
