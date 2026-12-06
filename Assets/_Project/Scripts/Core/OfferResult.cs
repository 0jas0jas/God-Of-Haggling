namespace GodOfHaggling.Core
{
    /// <summary>Everything the engine needs to resolve one round. Pure data.</summary>
    public struct RoundInput
    {
        public Virtue PlayerVirtue;
        public Virtue SellerVirtue;
        public int PlayerRoll;
        public int SellerRoll;
        public double Ask;
        public double ListingPrice;
        public VirtueStats PlayerStats;
        public VirtueStats SellerStats;
        public double PlayerResolve;
        public double SellerResolve;
    }

    /// <summary>The outcome of one locked-in offer.</summary>
    public sealed class OfferResult
    {
        /// <summary>1-based round number (set by <see cref="HaggleSession"/>).</summary>
        public int Round { get; internal set; }

        /// <summary>False when the offer was blocked before any dice were rolled.</summary>
        public bool WasRolled { get; internal set; }

        public double Ask { get; internal set; }
        public double Greed { get; internal set; }

        public Virtue PlayerVirtue { get; internal set; }
        public Virtue SellerVirtue { get; internal set; }

        public int PlayerRoll { get; internal set; }
        public int SellerRoll { get; internal set; }

        public bool PlayerCountered { get; internal set; }
        public bool SellerCountered { get; internal set; }

        public int PlayerScore { get; internal set; }
        public int SellerScore { get; internal set; }

        /// <summary>|playerScore − sellerScore|.</summary>
        public int Gap { get; internal set; }

        public bool PlayerNatural20 { get; internal set; }
        public bool SellerNatural20 { get; internal set; }
        public bool PlayerNatural1 { get; internal set; }
        public bool SellerNatural1 { get; internal set; }

        /// <summary>True when a natural 20 or natural 1 decided the round instead of the scores.</summary>
        public bool DecidedByNatural { get; internal set; }

        /// <summary>True when the ×2 natural-20 damage applied.</summary>
        public bool CriticalHit { get; internal set; }

        /// <summary>True when the Charisma ×1.5 damage applied.</summary>
        public bool CharismaBonus { get; internal set; }

        /// <summary>Round winner; <see cref="Side.None"/> on a tie or a block.</summary>
        public Side Winner { get; internal set; }

        /// <summary>Resolve lost by the round loser (0 on a tie).</summary>
        public double Damage { get; internal set; }

        public double PlayerResolveAfter { get; internal set; }
        public double SellerResolveAfter { get; internal set; }

        public EndState EndState { get; internal set; }
    }
}
