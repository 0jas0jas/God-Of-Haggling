namespace GodOfHaggling.Core
{
    /// <summary>Which side of the haggle something belongs to.</summary>
    public enum Side
    {
        None,
        Player,
        Seller
    }

    /// <summary>What the engine reports after each locked-in offer.</summary>
    public enum EndState
    {
        Continue,
        SellerConceded,
        PlayerConceded,
        Blocked
    }

    /// <summary>
    /// Buying: the player's ask may only go up between rounds.
    /// Selling: it may only go down.
    /// </summary>
    public enum TradeDirection
    {
        Buying,
        Selling
    }

    /// <summary>How a finished haggle was settled.</summary>
    public enum FinalOutcome
    {
        /// <summary>Still haggling, or waiting for the player's pay/walk choice.</summary>
        None,
        /// <summary>Seller conceded: deal at the player's current ask.</summary>
        Deal,
        /// <summary>Player conceded and paid the listing price.</summary>
        PaidListing,
        /// <summary>Player conceded and walked away.</summary>
        WalkedAway,
        /// <summary>Opening ask was an insult; the seller blocked the player.</summary>
        Blocked
    }
}
