using System.Collections.Generic;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class SellerAITests
    {
        private static SellerProfile Seller(double predictability, VirtueStats stats = null) =>
            new SellerProfile { Resolve = 60, Stats = stats ?? new VirtueStats(), Predictability = predictability };

        // ---- Weighted pick: weight = 1 + stat ----

        [TestCase(0, Virtue.Deception)]
        [TestCase(1, Virtue.Intimidation)]
        [TestCase(3, Virtue.Intimidation)]
        [TestCase(4, Virtue.Insight)]
        [TestCase(5, Virtue.Charisma)]
        [TestCase(6, Virtue.Charisma)]
        [TestCase(7, Virtue.Persuasion)]
        public void WeightedPick_MapsRollToVirtueByWeight(int roll, Virtue expected)
        {
            // Weights 1, 3, 1, 2, 1 → total 8.
            var stats = new VirtueStats { Intimidation = 2, Charisma = 1 };
            var ai = new SellerAI(new FakeRandom().Ints(roll), CounterChart.Default);
            Assert.AreEqual(expected, ai.WeightedPick(stats));
        }

        [Test]
        public void WeightedPick_FrequenciesMatchWeights()
        {
            var stats = new VirtueStats(5, 0, 2, 1, 0); // weights 6, 1, 3, 2, 1 → total 13
            var ai = new SellerAI(new SystemRandom(7), CounterChart.Default);
            var counts = new int[5];
            const int n = 130000;
            for (int i = 0; i < n; i++) counts[(int)ai.WeightedPick(stats)]++;

            double[] expected = { 6 / 13.0, 1 / 13.0, 3 / 13.0, 2 / 13.0, 1 / 13.0 };
            for (int v = 0; v < 5; v++)
                Assert.AreEqual(expected[v], counts[v] / (double)n, 0.01, ((Virtue)v).ToString());
        }

        // ---- Predictability ----

        [Test]
        public void ZeroPredictability_NeverReadsHistory_AlwaysWeighted()
        {
            var random = new FakeRandom().Ints(0); // no doubles: drawing one would throw
            var ai = new SellerAI(random, CounterChart.Default);
            var pick = ai.Pick(Seller(0), new List<Virtue> { Virtue.Deception, Virtue.Deception });
            Assert.AreEqual(Virtue.Deception, pick);
            Assert.AreEqual(0, random.DoublesLeft);
        }

        [Test]
        public void FullPredictability_CountersMostPlayedVirtue()
        {
            // Most played: Deception. Only Insight counters Deception.
            var random = new FakeRandom().Doubles(0.99);
            var ai = new SellerAI(random, CounterChart.Default);
            var pick = ai.Pick(Seller(1), new List<Virtue> { Virtue.Deception, Virtue.Charisma, Virtue.Deception });
            Assert.AreEqual(Virtue.Insight, pick);
            Assert.AreEqual(0, random.IntsLeft);
        }

        [Test]
        public void Predictability_RollBelowChance_Counters()
        {
            var ai = new SellerAI(new FakeRandom().Doubles(0.49), CounterChart.Default);
            Assert.AreEqual(Virtue.Charisma, ai.Pick(Seller(0.5), new List<Virtue> { Virtue.Persuasion }));
        }

        [Test]
        public void Predictability_RollAtOrAboveChance_FallsBackToWeighted()
        {
            var ai = new SellerAI(new FakeRandom().Doubles(0.5).Ints(0), CounterChart.Default);
            Assert.AreEqual(Virtue.Deception, ai.Pick(Seller(0.5), new List<Virtue> { Virtue.Persuasion }));
        }

        [Test]
        public void NoHistory_UsesWeightedPickEvenWhenFullyPredictable()
        {
            var random = new FakeRandom().Ints(4);
            var ai = new SellerAI(random, CounterChart.Default);
            Assert.AreEqual(Virtue.Persuasion, ai.Pick(Seller(1), new List<Virtue>()));
        }

        [Test]
        public void SeveralCounters_PicksHighestSellerStat()
        {
            // Charisma is countered by Deception, Intimidation and Insight.
            var stats = new VirtueStats { Deception = 1, Intimidation = 4, Insight = 2 };
            var ai = new SellerAI(new FakeRandom().Doubles(0), CounterChart.Default);
            Assert.AreEqual(Virtue.Intimidation, ai.Pick(Seller(1, stats), new List<Virtue> { Virtue.Charisma }));
        }

        [Test]
        public void SeveralCounters_StatTie_PicksFirstInVirtueOrder()
        {
            var stats = new VirtueStats { Deception = 3, Intimidation = 3, Insight = 3 };
            var ai = new SellerAI(new FakeRandom().Doubles(0), CounterChart.Default);
            Assert.AreEqual(Virtue.Deception, ai.Pick(Seller(1, stats), new List<Virtue> { Virtue.Charisma }));
        }

        [Test]
        public void MostPlayed_TieGoesToMostRecent()
        {
            var history = new List<Virtue> { Virtue.Insight, Virtue.Deception, Virtue.Deception, Virtue.Insight };
            Assert.AreEqual(Virtue.Insight, SellerAI.MostPlayed(history));
            history.Add(Virtue.Deception);
            Assert.AreEqual(Virtue.Deception, SellerAI.MostPlayed(history));
        }

        [Test]
        public void Predictability_FrequencyMatchesChance()
        {
            // Uniform stats, player always played Persuasion (countered only by Charisma).
            // P(Charisma) = p + (1 − p) × 1/5 = 0.25 + 0.75 × 0.2 = 0.4
            var ai = new SellerAI(new SystemRandom(99), CounterChart.Default);
            var seller = Seller(0.25);
            var history = new List<Virtue> { Virtue.Persuasion };
            int charisma = 0;
            const int n = 100000;
            for (int i = 0; i < n; i++)
                if (ai.Pick(seller, history) == Virtue.Charisma) charisma++;
            Assert.AreEqual(0.4, charisma / (double)n, 0.01);
        }
    }
}
