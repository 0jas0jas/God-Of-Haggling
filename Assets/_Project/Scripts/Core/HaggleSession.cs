using System;
using System.Collections.Generic;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// One haggle from opening offer to settlement: holds the current ask, both Resolve
    /// values, round history and state. The UI calls <see cref="PlayRound"/> on lock-in.
    /// </summary>
    public sealed class HaggleSession
    {
        private readonly HaggleRules _rules;
        private readonly SellerProfile _seller;
        private readonly VirtueStats _playerStats;
        private readonly NegotiationEngine _engine;
        private readonly SellerAI _sellerAI;
        private readonly DiceRoller _dice;
        private readonly List<OfferResult> _history = new List<OfferResult>();
        private readonly List<Virtue> _playerPicks = new List<Virtue>();

        public HaggleSession(
            HaggleRules rules,
            CounterChart chart,
            VirtueStats playerStats,
            SellerProfile seller,
            double listingPrice,
            IRandom random,
            TradeDirection direction = TradeDirection.Buying)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (chart == null) throw new ArgumentNullException(nameof(chart));
            _playerStats = playerStats ?? throw new ArgumentNullException(nameof(playerStats));
            _seller = seller ?? throw new ArgumentNullException(nameof(seller));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (listingPrice <= 0) throw new ArgumentOutOfRangeException(nameof(listingPrice), "Listing price must be positive.");
            if (seller.Stats == null) throw new ArgumentException("Seller has no stats.", nameof(seller));
            if (seller.Resolve <= 0) throw new ArgumentOutOfRangeException(nameof(seller), "Seller Resolve must be positive.");

            playerStats.Validate(rules.MinVirtueStat, rules.MaxVirtueStat, "Player");
            seller.Stats.Validate(rules.MinVirtueStat, rules.MaxVirtueStat, "Seller");

            ListingPrice = listingPrice;
            Direction = direction;
            PlayerResolve = rules.PlayerStartingResolve;
            SellerResolve = seller.Resolve;

            _engine = new NegotiationEngine(rules, chart);
            _sellerAI = new SellerAI(random, chart);
            _dice = new DiceRoller(random, rules.DieSides);
        }

        public double ListingPrice { get; }
        public TradeDirection Direction { get; }

        /// <summary>The ask from the last locked-in round; null before the first.</summary>
        public double? CurrentAsk { get; private set; }

        public double PlayerResolve { get; private set; }
        public double SellerResolve { get; private set; }
        public EndState State { get; private set; } = EndState.Continue;
        public FinalOutcome Outcome { get; private set; } = FinalOutcome.None;

        /// <summary>Price paid once settled by a deal or paying listing; otherwise null.</summary>
        public double? FinalPrice { get; private set; }

        public IReadOnlyList<OfferResult> History => _history;
        public IReadOnlyList<Virtue> PlayerPicks => _playerPicks;

        /// <summary>True while the player still has to choose pay or walk.</summary>
        public bool AwaitingPlayerChoice => State == EndState.PlayerConceded && Outcome == FinalOutcome.None;

        /// <summary>
        /// Checks an ask against the ask rule: positive, on the right side of the listing
        /// price, and (after the first round) only moving up when buying / down when selling.
        /// </summary>
        public bool IsValidAsk(double ask, out string reason)
        {
            if (double.IsNaN(ask) || double.IsInfinity(ask) || ask < 0)
            {
                reason = "Ask must be a number of at least 0.";
                return false;
            }

            if (Direction == TradeDirection.Buying && ask > ListingPrice)
            {
                reason = $"When buying, the ask can't be above the listing price ({ListingPrice}).";
                return false;
            }
            if (Direction == TradeDirection.Selling && ask < ListingPrice)
            {
                reason = $"When selling, the ask can't be below the listing price ({ListingPrice}).";
                return false;
            }

            if (CurrentAsk.HasValue)
            {
                if (Direction == TradeDirection.Buying && ask < CurrentAsk.Value)
                {
                    reason = $"When buying, the ask can only go up (currently {CurrentAsk.Value}).";
                    return false;
                }
                if (Direction == TradeDirection.Selling && ask > CurrentAsk.Value)
                {
                    reason = $"When selling, the ask can only go down (currently {CurrentAsk.Value}).";
                    return false;
                }
            }

            reason = null;
            return true;
        }

        /// <summary>
        /// Locks in the player's virtue and ask, lets the seller pick, rolls both d20s and
        /// resolves the round. The first offer is blocked if its discount is above the
        /// seller's insult threshold.
        /// </summary>
        /// <exception cref="InvalidOperationException">The haggle is already over.</exception>
        /// <exception cref="ArgumentException">The ask breaks the ask rule.</exception>
        public OfferResult PlayRound(Virtue playerVirtue, double ask)
        {
            if (State != EndState.Continue)
                throw new InvalidOperationException($"The haggle is over ({State}).");
            if (!IsValidAsk(ask, out string reason))
                throw new ArgumentException(reason, nameof(ask));

            int round = _history.Count + 1;
            double greed = NegotiationEngine.Greed(ListingPrice, ask);

            if (round == 1 && greed > _seller.InsultThreshold)
            {
                var blocked = new OfferResult
                {
                    Round = round,
                    WasRolled = false,
                    Ask = ask,
                    Greed = greed,
                    PlayerVirtue = playerVirtue,
                    Winner = Side.None,
                    PlayerResolveAfter = PlayerResolve,
                    SellerResolveAfter = SellerResolve,
                    EndState = EndState.Blocked,
                };
                CurrentAsk = ask;
                _history.Add(blocked);
                State = EndState.Blocked;
                Outcome = FinalOutcome.Blocked;
                return blocked;
            }

            // The seller picks before seeing this round's pick.
            Virtue sellerVirtue = _sellerAI.Pick(_seller, _playerPicks);
            int playerRoll = _dice.Roll();
            int sellerRoll = _dice.Roll();

            OfferResult result = _engine.Resolve(new RoundInput
            {
                PlayerVirtue = playerVirtue,
                SellerVirtue = sellerVirtue,
                PlayerRoll = playerRoll,
                SellerRoll = sellerRoll,
                Ask = ask,
                ListingPrice = ListingPrice,
                PlayerStats = _playerStats,
                SellerStats = _seller.Stats,
                PlayerResolve = PlayerResolve,
                SellerResolve = SellerResolve,
            });
            result.Round = round;

            CurrentAsk = ask;
            _playerPicks.Add(playerVirtue);
            _history.Add(result);
            PlayerResolve = result.PlayerResolveAfter;
            SellerResolve = result.SellerResolveAfter;
            State = result.EndState;

            if (State == EndState.SellerConceded)
            {
                Outcome = FinalOutcome.Deal;
                FinalPrice = ask;
            }

            return result;
        }

        /// <summary>After the player concedes: pay the listing price.</summary>
        public void PayListing()
        {
            RequirePlayerChoice();
            Outcome = FinalOutcome.PaidListing;
            FinalPrice = ListingPrice;
        }

        /// <summary>After the player concedes: walk away without buying.</summary>
        public void WalkAway()
        {
            RequirePlayerChoice();
            Outcome = FinalOutcome.WalkedAway;
            FinalPrice = null;
        }

        private void RequirePlayerChoice()
        {
            if (!AwaitingPlayerChoice)
                throw new InvalidOperationException("Pay or walk is only available after the player concedes.");
        }
    }
}
