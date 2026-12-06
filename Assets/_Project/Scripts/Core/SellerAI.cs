using System;
using System.Collections.Generic;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// Picks the seller's virtue. With probability <see cref="SellerProfile.Predictability"/>
    /// it counters the player's most-played virtue so far; otherwise it picks at random,
    /// weighting each virtue by 1 + the seller's stat.
    /// </summary>
    public sealed class SellerAI
    {
        private readonly IRandom _random;
        private readonly CounterChart _chart;

        public SellerAI(IRandom random, CounterChart chart)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _chart = chart ?? throw new ArgumentNullException(nameof(chart));
        }

        /// <param name="playerHistory">The player's picks in earlier rounds, oldest first.</param>
        public Virtue Pick(SellerProfile seller, IReadOnlyList<Virtue> playerHistory)
        {
            if (seller == null) throw new ArgumentNullException(nameof(seller));

            // The predictability roll only happens once there is a history to read.
            if (playerHistory != null && playerHistory.Count > 0 && seller.Predictability > 0
                && _random.NextDouble() < seller.Predictability)
            {
                Virtue target = MostPlayed(playerHistory);
                if (TryPickCounter(seller.Stats, target, out Virtue counter))
                    return counter;
            }

            return WeightedPick(seller.Stats);
        }

        /// <summary>
        /// The player's most-played virtue. Ties go to the one played most recently.
        /// </summary>
        public static Virtue MostPlayed(IReadOnlyList<Virtue> history)
        {
            if (history == null || history.Count == 0) throw new ArgumentException("History is empty.", nameof(history));

            var counts = new int[VirtueList.Count];
            var lastSeen = new int[VirtueList.Count];
            for (int i = 0; i < history.Count; i++)
            {
                counts[(int)history[i]]++;
                lastSeen[(int)history[i]] = i;
            }

            int best = (int)history[0];
            for (int v = 0; v < VirtueList.Count; v++)
            {
                if (counts[v] > counts[best] || (counts[v] == counts[best] && counts[v] > 0 && lastSeen[v] > lastSeen[best]))
                    best = v;
            }
            return (Virtue)best;
        }

        /// <summary>
        /// A virtue that counters <paramref name="target"/>. If several do, the one with the
        /// highest seller stat; remaining ties go to the first in <see cref="Virtue"/> order.
        /// </summary>
        public bool TryPickCounter(VirtueStats stats, Virtue target, out Virtue counter)
        {
            counter = default;
            bool found = false;
            foreach (Virtue v in VirtueList.All)
            {
                if (!_chart.Counters(v, target)) continue;
                if (!found || stats.Get(v) > stats.Get(counter))
                {
                    counter = v;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Random pick, each virtue weighted 1 + stat.</summary>
        public Virtue WeightedPick(VirtueStats stats)
        {
            int total = 0;
            foreach (Virtue v in VirtueList.All)
                total += 1 + Math.Max(0, stats.Get(v));

            int roll = _random.Next(0, total);
            foreach (Virtue v in VirtueList.All)
            {
                roll -= 1 + Math.Max(0, stats.Get(v));
                if (roll < 0) return v;
            }
            throw new InvalidOperationException($"Random source returned a value outside 0–{total - 1}.");
        }
    }
}
