using System;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class HaggleSessionTests
    {
        private const double Tol = 1e-9;

        // With all-zero stats the weighted pick has total weight 5; int 4 → Persuasion.
        private const int PickPersuasion = 4;

        private static SellerProfile TierOneSeller() => new SellerProfile
        {
            Resolve = 60,
            Stats = new VirtueStats(),
            InsultThreshold = 0.6,
            Predictability = 0,
        };

        private static HaggleSession NewSession(IRandom random, SellerProfile seller = null,
            TradeDirection direction = TradeDirection.Buying, double listing = 100)
        {
            return new HaggleSession(new HaggleRules(), CounterChart.Default, new VirtueStats(),
                seller ?? TierOneSeller(), listing, random, direction);
        }

        [Test]
        public void NewSession_StartsWithConfiguredResolve()
        {
            var s = NewSession(new FakeRandom());
            Assert.AreEqual(100, s.PlayerResolve, Tol);
            Assert.AreEqual(60, s.SellerResolve, Tol);
            Assert.AreEqual(EndState.Continue, s.State);
            Assert.IsNull(s.CurrentAsk);
        }

        // ---- Blocking ----

        [Test]
        public void InsultingOpeningAsk_IsBlocked_WithoutRolling()
        {
            var random = new FakeRandom(); // empty: any roll would throw
            var s = NewSession(random);
            var r = s.PlayRound(Virtue.Charisma, 30); // discount 0.7 > 0.6

            Assert.AreEqual(EndState.Blocked, r.EndState);
            Assert.IsFalse(r.WasRolled);
            Assert.AreEqual(EndState.Blocked, s.State);
            Assert.AreEqual(FinalOutcome.Blocked, s.Outcome);
            Assert.IsNull(s.FinalPrice);
            Assert.Throws<InvalidOperationException>(() => s.PlayRound(Virtue.Charisma, 90));
        }

        [Test]
        public void OpeningAskAtExactlyTheThreshold_IsNotBlocked()
        {
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 10, 10));
            var r = s.PlayRound(Virtue.Persuasion, 40); // discount 0.6 == threshold
            Assert.IsTrue(r.WasRolled);
            Assert.AreEqual(EndState.Continue, s.State);
        }

        [Test]
        public void BlockingUsesTheSellersThreshold()
        {
            var seller = TierOneSeller();
            seller.InsultThreshold = 0.3; // tier 3
            var s = NewSession(new FakeRandom(), seller);
            Assert.AreEqual(EndState.Blocked, s.PlayRound(Virtue.Insight, 65).EndState);
        }

        // ---- Ask rule ----

        [Test]
        public void Buying_AskCanOnlyGoUp()
        {
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 10, 10, PickPersuasion, 10, 10, PickPersuasion, 10, 10));
            s.PlayRound(Virtue.Persuasion, 60);

            Assert.IsFalse(s.IsValidAsk(55, out _));
            Assert.Throws<ArgumentException>(() => s.PlayRound(Virtue.Persuasion, 55));
            Assert.AreEqual(1, s.History.Count, "A rejected ask must not play a round.");
            Assert.AreEqual(60, s.CurrentAsk.Value, Tol);

            s.PlayRound(Virtue.Persuasion, 60); // staying put is allowed
            s.PlayRound(Virtue.Persuasion, 75);
            Assert.AreEqual(75, s.CurrentAsk.Value, Tol);
        }

        [Test]
        public void Buying_AskAboveListing_IsRejected()
        {
            var s = NewSession(new FakeRandom());
            Assert.IsFalse(s.IsValidAsk(101, out string reason));
            Assert.IsNotNull(reason);
            Assert.Throws<ArgumentException>(() => s.PlayRound(Virtue.Insight, 101));
        }

        [Test]
        public void NegativeOrNaNAsk_IsRejected()
        {
            var s = NewSession(new FakeRandom());
            Assert.IsFalse(s.IsValidAsk(-1, out _));
            Assert.IsFalse(s.IsValidAsk(double.NaN, out _));
        }

        [Test]
        public void Selling_AskCanOnlyGoDown()
        {
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 10, 10), direction: TradeDirection.Selling);
            Assert.IsFalse(s.IsValidAsk(90, out _), "Selling below listing");
            s.PlayRound(Virtue.Persuasion, 150);
            Assert.IsFalse(s.IsValidAsk(160, out _));
            Assert.IsTrue(s.IsValidAsk(140, out _));
        }

        // ---- Seller concedes → deal ----

        [Test]
        public void SellerResolveHittingZero_MakesADealAtCurrentAsk()
        {
            // Nat 20 vs 1, gap 19 × 4 × (1 − 0.2) × 2 = 121.6 > 60
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 20, 1));
            var r = s.PlayRound(Virtue.Persuasion, 80);

            Assert.AreEqual(EndState.SellerConceded, r.EndState);
            Assert.AreEqual(EndState.SellerConceded, s.State);
            Assert.AreEqual(FinalOutcome.Deal, s.Outcome);
            Assert.AreEqual(80, s.FinalPrice.Value, Tol);
            Assert.AreEqual(0, s.SellerResolve, Tol);
            Assert.IsFalse(s.AwaitingPlayerChoice);
            Assert.Throws<InvalidOperationException>(() => s.PayListing());
            Assert.Throws<InvalidOperationException>(() => s.PlayRound(Virtue.Persuasion, 90));
        }

        // ---- Player concedes → pay or walk ----

        [Test]
        public void PlayerConceding_ThenPaying_PaysListing()
        {
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 1, 20));
            s.PlayRound(Virtue.Persuasion, 80);

            Assert.AreEqual(EndState.PlayerConceded, s.State);
            Assert.IsTrue(s.AwaitingPlayerChoice);
            Assert.AreEqual(FinalOutcome.None, s.Outcome);

            s.PayListing();
            Assert.AreEqual(FinalOutcome.PaidListing, s.Outcome);
            Assert.AreEqual(100, s.FinalPrice.Value, Tol);
            Assert.IsFalse(s.AwaitingPlayerChoice);
            Assert.Throws<InvalidOperationException>(() => s.WalkAway());
        }

        [Test]
        public void PlayerConceding_ThenWalking_BuysNothing()
        {
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 1, 20));
            s.PlayRound(Virtue.Persuasion, 80);
            s.WalkAway();
            Assert.AreEqual(FinalOutcome.WalkedAway, s.Outcome);
            Assert.IsNull(s.FinalPrice);
        }

        [Test]
        public void PayOrWalk_BeforeConceding_IsRejected()
        {
            var s = NewSession(new FakeRandom());
            Assert.Throws<InvalidOperationException>(() => s.PayListing());
            Assert.Throws<InvalidOperationException>(() => s.WalkAway());
        }

        // ---- Rounds and history ----

        [Test]
        public void Rounds_CarryResolveAndHistory()
        {
            // Round 1: 15 vs 10, greed 0.4 → seller loses 5 × 4 × 0.6 = 12.
            // Round 2: 10 vs 13, greed 0.3 → player loses 3 × 4 × 1.3 = 15.6.
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 15, 10, PickPersuasion, 10, 13));
            var r1 = s.PlayRound(Virtue.Persuasion, 60);
            var r2 = s.PlayRound(Virtue.Persuasion, 70);

            Assert.AreEqual(1, r1.Round);
            Assert.AreEqual(2, r2.Round);
            Assert.AreEqual(48, s.SellerResolve, Tol);
            Assert.AreEqual(84.4, s.PlayerResolve, Tol);
            Assert.AreEqual(2, s.History.Count);
            CollectionAssert.AreEqual(new[] { Virtue.Persuasion, Virtue.Persuasion }, s.PlayerPicks);
        }

        [Test]
        public void SellerAI_SeesOnlyEarlierRounds()
        {
            var seller = TierOneSeller();
            seller.Predictability = 1;
            // Round 1: no history → weighted pick (int). Round 2: counters round-1 Deception → Insight.
            var s = NewSession(new FakeRandom().Ints(PickPersuasion, 10, 10, 10, 10).Doubles(0), seller);
            var r1 = s.PlayRound(Virtue.Deception, 60);
            var r2 = s.PlayRound(Virtue.Charisma, 60);
            Assert.AreEqual(Virtue.Persuasion, r1.SellerVirtue);
            Assert.AreEqual(Virtue.Insight, r2.SellerVirtue);
        }

        [Test]
        public void SeededHaggle_AlwaysReachesAnEndState()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var s = NewSession(new SystemRandom(seed));
                double ask = 50;
                int rounds = 0;
                while (s.State == EndState.Continue && rounds < 500)
                {
                    s.PlayRound(VirtueList.All[rounds % 5], ask);
                    ask = Math.Min(100, ask + 2);
                    rounds++;
                }
                Assert.AreNotEqual(EndState.Continue, s.State, $"seed {seed}");
            }
        }

        // ---- Validation ----

        [Test]
        public void StatsOutsideZeroToFive_AreRejected()
        {
            var bad = new VirtueStats { Charisma = 6 };
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new HaggleSession(new HaggleRules(), CounterChart.Default, bad, TierOneSeller(), 100, new FakeRandom()));

            var seller = TierOneSeller();
            seller.Stats = new VirtueStats { Insight = -1 };
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession(new FakeRandom(), seller));
        }

        [Test]
        public void NonPositiveListing_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession(new FakeRandom(), listing: 0));
        }
    }
}
