using System;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class NegotiationEngineTests
    {
        private const double Tol = 1e-9;
        private HaggleRules _rules;
        private NegotiationEngine _engine;

        [SetUp]
        public void SetUp()
        {
            _rules = new HaggleRules();
            _engine = new NegotiationEngine(_rules, CounterChart.Default);
        }

        private static VirtueStats Zero() => new VirtueStats();

        /// <summary>Persuasion vs Persuasion is neutral, so no counter bonus by default.</summary>
        private RoundInput Input(int playerRoll, int sellerRoll,
            Virtue pv = Virtue.Persuasion, Virtue sv = Virtue.Persuasion,
            double ask = 100, double listing = 100,
            VirtueStats ps = null, VirtueStats ss = null,
            double playerResolve = 100, double sellerResolve = 100)
        {
            return new RoundInput
            {
                PlayerVirtue = pv, SellerVirtue = sv,
                PlayerRoll = playerRoll, SellerRoll = sellerRoll,
                Ask = ask, ListingPrice = listing,
                PlayerStats = ps ?? Zero(), SellerStats = ss ?? Zero(),
                PlayerResolve = playerResolve, SellerResolve = sellerResolve,
            };
        }

        // ---- Greed ----

        [Test]
        public void Greed_IsDiscountFraction()
        {
            Assert.AreEqual(0.3, NegotiationEngine.Greed(100, 70), Tol);
            Assert.AreEqual(0.0, NegotiationEngine.Greed(100, 100), Tol);
            Assert.AreEqual(0.25, NegotiationEngine.Greed(80, 60), Tol);
        }

        [Test]
        public void Greed_RejectsNonPositiveListing()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NegotiationEngine.Greed(0, 10));
        }

        // ---- Score ----

        [Test]
        public void Score_IsRollPlusStat()
        {
            var ps = new VirtueStats { Persuasion = 3 };
            var ss = new VirtueStats { Persuasion = 1 };
            var r = _engine.Resolve(Input(10, 12, ps: ps, ss: ss));
            Assert.AreEqual(13, r.PlayerScore);
            Assert.AreEqual(13, r.SellerScore);
        }

        [Test]
        public void Score_AddsCounterBonus_ToTheCounteringSideOnly()
        {
            // Insight counters Deception.
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Insight, sv: Virtue.Deception));
            Assert.IsTrue(r.PlayerCountered);
            Assert.IsFalse(r.SellerCountered);
            Assert.AreEqual(15, r.PlayerScore);
            Assert.AreEqual(10, r.SellerScore);
        }

        [Test]
        public void Score_SellerCanGetCounterBonus()
        {
            // Seller Charisma counters player Persuasion.
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Persuasion, sv: Virtue.Charisma));
            Assert.IsTrue(r.SellerCountered);
            Assert.AreEqual(15, r.SellerScore);
        }

        [Test]
        public void Score_UsesStatOfPickedVirtueOnly()
        {
            var ps = new VirtueStats { Deception = 5, Persuasion = 0 };
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Persuasion, ps: ps));
            Assert.AreEqual(10, r.PlayerScore);
        }

        // ---- Damage ----

        [Test]
        public void PlayerWin_DamagesSeller_GapTimes4TimesOneMinusGreed()
        {
            // gap 5, greed 0.3 → 5 × 4 × 0.7 = 14
            var r = _engine.Resolve(Input(15, 10, ask: 70, listing: 100));
            Assert.AreEqual(Side.Player, r.Winner);
            Assert.AreEqual(5, r.Gap);
            Assert.AreEqual(14, r.Damage, Tol);
            Assert.AreEqual(86, r.SellerResolveAfter, Tol);
            Assert.AreEqual(100, r.PlayerResolveAfter, Tol);
        }

        [Test]
        public void SellerWin_DamagesPlayer_GapTimes4TimesOnePlusGreed()
        {
            // gap 5, greed 0.3 → 5 × 4 × 1.3 = 26
            var r = _engine.Resolve(Input(10, 15, ask: 70, listing: 100));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.AreEqual(26, r.Damage, Tol);
            Assert.AreEqual(74, r.PlayerResolveAfter, Tol);
            Assert.AreEqual(100, r.SellerResolveAfter, Tol);
        }

        [Test]
        public void Tie_DealsNoDamage()
        {
            var r = _engine.Resolve(Input(12, 12, ask: 70));
            Assert.AreEqual(Side.None, r.Winner);
            Assert.AreEqual(0, r.Damage, Tol);
            Assert.AreEqual(100, r.PlayerResolveAfter, Tol);
            Assert.AreEqual(100, r.SellerResolveAfter, Tol);
            Assert.AreEqual(EndState.Continue, r.EndState);
        }

        [Test]
        public void WinningCharisma_DealsOneAndAHalfTimes()
        {
            // Player Charisma vs seller Persuasion: player counters (+5).
            // 10+5 vs 10 → gap 5, greed 0 → 20 × 1.5 = 30
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Charisma, sv: Virtue.Persuasion));
            Assert.AreEqual(Side.Player, r.Winner);
            Assert.IsTrue(r.CharismaBonus);
            Assert.AreEqual(30, r.Damage, Tol);
        }

        [Test]
        public void LosingCharisma_GetsNoBonus()
        {
            // Player Charisma vs seller Insight: seller counters (+5). 10 vs 15 → seller wins, gap 5.
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Charisma, sv: Virtue.Insight));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsFalse(r.CharismaBonus);
            Assert.AreEqual(20, r.Damage, Tol);
        }

        [Test]
        public void SellerWinningWithCharisma_AlsoGetsBonus()
        {
            // Seller Charisma counters player Persuasion. 10 vs 15 → gap 5 → 20 × 1.5 = 30
            var r = _engine.Resolve(Input(10, 10, pv: Virtue.Persuasion, sv: Virtue.Charisma));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsTrue(r.CharismaBonus);
            Assert.AreEqual(30, r.Damage, Tol);
        }

        // ---- Natural 20 / natural 1 ----

        [Test]
        public void PlayerNatural20_WinsEvenWhenOutscored_WithDoubleDamage()
        {
            // Player 20 + 0 vs seller 18 + 5 (stat) + 5 (counter) = 28 → seller scores higher.
            var ss = new VirtueStats { Charisma = 5 };
            var r = _engine.Resolve(Input(20, 18, pv: Virtue.Persuasion, sv: Virtue.Charisma, ss: ss));
            Assert.AreEqual(20, r.PlayerScore);
            Assert.AreEqual(28, r.SellerScore);
            Assert.AreEqual(Side.Player, r.Winner);
            Assert.IsTrue(r.PlayerNatural20);
            Assert.IsTrue(r.DecidedByNatural);
            Assert.IsTrue(r.CriticalHit);
            // gap 8 × 4 × 1 × 2 = 64
            Assert.AreEqual(64, r.Damage, Tol);
        }

        [Test]
        public void SellerNatural20_WinsWithDoubleDamage()
        {
            // 15 vs 20 → gap 5, greed 0.3 → 5 × 4 × 1.3 × 2 = 52
            var r = _engine.Resolve(Input(15, 20, ask: 70));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsTrue(r.CriticalHit);
            Assert.AreEqual(52, r.Damage, Tol);
        }

        [Test]
        public void Natural20WithCharisma_StacksBothMultipliers()
        {
            // Player Charisma counters seller Persuasion: 25 vs 10 → gap 15 × 4 × 1.5 × 2 = 180
            var r = _engine.Resolve(Input(20, 10, pv: Virtue.Charisma, sv: Virtue.Persuasion, sellerResolve: 500));
            Assert.AreEqual(180, r.Damage, Tol);
        }

        [Test]
        public void PlayerNatural1_LosesEvenWhenOutscoring_NormalDamage()
        {
            // Player 1 + 5 (stat) + 5 (counter, Insight vs Deception) = 11 vs seller 2 → player scores higher.
            var ps = new VirtueStats { Insight = 5 };
            var r = _engine.Resolve(Input(1, 2, pv: Virtue.Insight, sv: Virtue.Deception, ps: ps));
            Assert.AreEqual(11, r.PlayerScore);
            Assert.AreEqual(2, r.SellerScore);
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsTrue(r.DecidedByNatural);
            Assert.IsFalse(r.CriticalHit);
            // gap 9 × 4 × 1 = 36
            Assert.AreEqual(36, r.Damage, Tol);
        }

        [Test]
        public void SellerNatural1_LosesTheRound()
        {
            var ss = new VirtueStats { Persuasion = 5 };
            var r = _engine.Resolve(Input(2, 1, ss: ss));
            Assert.AreEqual(Side.Player, r.Winner);
            Assert.IsFalse(r.CriticalHit);
        }

        [Test]
        public void Natural20AgainstNatural1_TheNatural20Wins_WithDoubleDamage()
        {
            var r = _engine.Resolve(Input(1, 20));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsTrue(r.CriticalHit);
            Assert.AreEqual(19 * 4 * 2, r.Damage, Tol);
        }

        [Test]
        public void BothNatural20_IsNormalComparison_NoDoubleDamage()
        {
            var ps = new VirtueStats { Persuasion = 2 };
            var r = _engine.Resolve(Input(20, 20, ps: ps));
            Assert.AreEqual(Side.Player, r.Winner);
            Assert.IsFalse(r.DecidedByNatural);
            Assert.IsFalse(r.CriticalHit);
            Assert.AreEqual(2 * 4, r.Damage, Tol);
        }

        [Test]
        public void BothNatural20_EqualScores_IsATie()
        {
            var r = _engine.Resolve(Input(20, 20));
            Assert.AreEqual(Side.None, r.Winner);
            Assert.AreEqual(0, r.Damage, Tol);
        }

        [Test]
        public void BothNatural1_IsNormalComparison()
        {
            var ss = new VirtueStats { Persuasion = 3 };
            var r = _engine.Resolve(Input(1, 1, ss: ss));
            Assert.AreEqual(Side.Seller, r.Winner);
            Assert.IsFalse(r.DecidedByNatural);
            Assert.AreEqual(3 * 4, r.Damage, Tol);
        }

        // ---- End state ----

        [Test]
        public void SellerResolveHittingZero_IsSellerConceded()
        {
            var r = _engine.Resolve(Input(20, 2, sellerResolve: 10));
            Assert.AreEqual(0, r.SellerResolveAfter, Tol);
            Assert.AreEqual(EndState.SellerConceded, r.EndState);
        }

        [Test]
        public void PlayerResolveHittingZero_IsPlayerConceded()
        {
            var r = _engine.Resolve(Input(2, 20, playerResolve: 10));
            Assert.AreEqual(0, r.PlayerResolveAfter, Tol);
            Assert.AreEqual(EndState.PlayerConceded, r.EndState);
        }

        [Test]
        public void ResolveExactlyZero_Concedes()
        {
            // gap 5 × 4 = 20 against 20 Resolve.
            var r = _engine.Resolve(Input(15, 10, sellerResolve: 20));
            Assert.AreEqual(EndState.SellerConceded, r.EndState);
        }

        // ---- Tunables ----

        [Test]
        public void TunedRules_ChangeTheNumbers()
        {
            var rules = new HaggleRules { CounterBonus = 3, DamagePerGapPoint = 2, CharismaWinMultiplier = 3 };
            var engine = new NegotiationEngine(rules, CounterChart.Default);
            // Charisma counters Persuasion: 10+3 vs 10 → gap 3 × 2 × 3 = 18
            var r = engine.Resolve(Input(10, 10, pv: Virtue.Charisma, sv: Virtue.Persuasion));
            Assert.AreEqual(13, r.PlayerScore);
            Assert.AreEqual(18, r.Damage, Tol);
        }

        [Test]
        public void OutOfRangeRoll_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _engine.Resolve(Input(0, 10)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _engine.Resolve(Input(10, 21)));
        }
    }
}
