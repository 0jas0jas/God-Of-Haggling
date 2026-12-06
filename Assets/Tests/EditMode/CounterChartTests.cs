using System;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class CounterChartTests
    {
        [Test]
        public void DefaultChart_IsConsistent_IfABeatsBThenBLosesToA()
        {
            foreach (Virtue a in VirtueList.All)
            foreach (Virtue b in VirtueList.All)
            {
                Assert.AreEqual(-CounterChart.Default.Cell(b, a), CounterChart.Default.Cell(a, b), $"{a} vs {b}");
                Assert.IsFalse(CounterChart.Default.Counters(a, b) && CounterChart.Default.Counters(b, a), $"{a} and {b} both counter each other");
            }
        }

        [Test]
        public void DefaultChart_NoVirtueCountersItself()
        {
            foreach (Virtue v in VirtueList.All)
                Assert.IsFalse(CounterChart.Default.Counters(v, v), v.ToString());
        }

        // Every W in the v1.1 table (row counters column).
        [TestCase(Virtue.Deception, Virtue.Intimidation)]
        [TestCase(Virtue.Deception, Virtue.Charisma)]
        [TestCase(Virtue.Intimidation, Virtue.Insight)]
        [TestCase(Virtue.Intimidation, Virtue.Charisma)]
        [TestCase(Virtue.Insight, Virtue.Deception)]
        [TestCase(Virtue.Insight, Virtue.Charisma)]
        [TestCase(Virtue.Charisma, Virtue.Persuasion)]
        public void DefaultChart_MatchesTable(Virtue attacker, Virtue defender)
        {
            Assert.IsTrue(CounterChart.Default.Counters(attacker, defender));
            Assert.IsFalse(CounterChart.Default.Counters(defender, attacker));
        }

        [Test]
        public void DefaultChart_HasExactlySevenCounters()
        {
            int count = 0;
            foreach (Virtue a in VirtueList.All)
            foreach (Virtue b in VirtueList.All)
                if (CounterChart.Default.Counters(a, b)) count++;
            Assert.AreEqual(7, count);
        }

        [Test]
        public void InconsistentChart_IsRejected()
        {
            var cells = new int[5, 5];
            cells[0, 1] = 1; // Deception counters Intimidation...
            cells[1, 0] = 1; // ...and Intimidation counters Deception.
            Assert.Throws<ArgumentException>(() => new CounterChart(cells));
        }

        [Test]
        public void SelfCounter_IsRejected()
        {
            var cells = new int[5, 5];
            cells[2, 2] = 1;
            Assert.Throws<ArgumentException>(() => new CounterChart(cells));
        }

        [Test]
        public void WrongSize_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new CounterChart(new int[4, 4]));
        }
    }
}
