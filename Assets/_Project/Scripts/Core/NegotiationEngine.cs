using System;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// Resolves one haggle round from both picks, both rolls and the ask.
    /// Stateless and deterministic: no randomness happens here.
    /// </summary>
    public sealed class NegotiationEngine
    {
        private readonly HaggleRules _rules;
        private readonly CounterChart _chart;

        public NegotiationEngine(HaggleRules rules, CounterChart chart)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _chart = chart ?? throw new ArgumentNullException(nameof(chart));
        }

        /// <summary>greed = |listing − ask| / listing.</summary>
        public static double Greed(double listingPrice, double ask)
        {
            if (listingPrice <= 0) throw new ArgumentOutOfRangeException(nameof(listingPrice), "Listing price must be positive.");
            return Math.Abs(listingPrice - ask) / listingPrice;
        }

        public OfferResult Resolve(RoundInput input)
        {
            if (input.PlayerStats == null) throw new ArgumentNullException(nameof(input.PlayerStats));
            if (input.SellerStats == null) throw new ArgumentNullException(nameof(input.SellerStats));
            CheckRoll(input.PlayerRoll, nameof(input.PlayerRoll));
            CheckRoll(input.SellerRoll, nameof(input.SellerRoll));

            var r = new OfferResult
            {
                WasRolled = true,
                Ask = input.Ask,
                Greed = Greed(input.ListingPrice, input.Ask),
                PlayerVirtue = input.PlayerVirtue,
                SellerVirtue = input.SellerVirtue,
                PlayerRoll = input.PlayerRoll,
                SellerRoll = input.SellerRoll,
                PlayerCountered = _chart.Counters(input.PlayerVirtue, input.SellerVirtue),
                SellerCountered = _chart.Counters(input.SellerVirtue, input.PlayerVirtue),
            };

            // score = d20 + stat + counter bonus
            r.PlayerScore = input.PlayerRoll + input.PlayerStats.Get(input.PlayerVirtue) + (r.PlayerCountered ? _rules.CounterBonus : 0);
            r.SellerScore = input.SellerRoll + input.SellerStats.Get(input.SellerVirtue) + (r.SellerCountered ? _rules.CounterBonus : 0);
            r.Gap = Math.Abs(r.PlayerScore - r.SellerScore);

            int nat20 = _rules.DieSides;
            r.PlayerNatural20 = input.PlayerRoll == nat20;
            r.SellerNatural20 = input.SellerRoll == nat20;
            r.PlayerNatural1 = input.PlayerRoll == 1;
            r.SellerNatural1 = input.SellerRoll == 1;

            r.Winner = DecideWinner(r, out bool decidedByNatural, out bool critical);
            r.DecidedByNatural = decidedByNatural;
            r.CriticalHit = critical;

            // damage = gap × perPoint × (1 ∓ greed) [× Charisma] [× nat 20]
            double damage = 0;
            if (r.Winner == Side.Player)
                damage = r.Gap * _rules.DamagePerGapPoint * (1 - r.Greed);
            else if (r.Winner == Side.Seller)
                damage = r.Gap * _rules.DamagePerGapPoint * (1 + r.Greed);

            if (r.Winner != Side.None)
            {
                Virtue winningVirtue = r.Winner == Side.Player ? r.PlayerVirtue : r.SellerVirtue;
                if (winningVirtue == Virtue.Charisma)
                {
                    r.CharismaBonus = true;
                    damage *= _rules.CharismaWinMultiplier;
                }
                if (critical)
                    damage *= _rules.NaturalTwentyMultiplier;
            }

            r.Damage = Math.Max(0, damage);
            r.PlayerResolveAfter = input.PlayerResolve;
            r.SellerResolveAfter = input.SellerResolve;
            if (r.Winner == Side.Player)
                r.SellerResolveAfter = Math.Max(0, input.SellerResolve - r.Damage);
            else if (r.Winner == Side.Seller)
                r.PlayerResolveAfter = Math.Max(0, input.PlayerResolve - r.Damage);

            if (r.SellerResolveAfter <= 0)
                r.EndState = EndState.SellerConceded;
            else if (r.PlayerResolveAfter <= 0)
                r.EndState = EndState.PlayerConceded;
            else
                r.EndState = EndState.Continue;

            return r;
        }

        private static Side DecideWinner(OfferResult r, out bool decidedByNatural, out bool critical)
        {
            decidedByNatural = false;
            critical = false;

            bool bothNat20 = r.PlayerNatural20 && r.SellerNatural20;
            bool bothNat1 = r.PlayerNatural1 && r.SellerNatural1;

            if (!bothNat20 && !bothNat1)
            {
                // A natural 20 wins outright with ×2 damage; a natural 1 loses outright.
                if (r.PlayerNatural20) { decidedByNatural = true; critical = true; return Side.Player; }
                if (r.SellerNatural20) { decidedByNatural = true; critical = true; return Side.Seller; }
                if (r.PlayerNatural1) { decidedByNatural = true; return Side.Seller; }
                if (r.SellerNatural1) { decidedByNatural = true; return Side.Player; }
            }

            // Normal comparison (also used when both rolled a natural 20 or both a natural 1).
            if (r.PlayerScore > r.SellerScore) return Side.Player;
            if (r.SellerScore > r.PlayerScore) return Side.Seller;
            return Side.None;
        }

        private void CheckRoll(int roll, string name)
        {
            if (roll < 1 || roll > _rules.DieSides)
                throw new ArgumentOutOfRangeException(name, $"Roll {roll} is outside 1–{_rules.DieSides}.");
        }
    }
}
