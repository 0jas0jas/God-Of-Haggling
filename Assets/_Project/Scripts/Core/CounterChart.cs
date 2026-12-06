using System;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// Which virtue counters which. Stored as data: cell [a, b] is +1 when a counters b
    /// (a gets the counter bonus), -1 when b counters a, and 0 when neutral.
    /// The chart must be consistent: [a, b] == -[b, a], and the diagonal is 0.
    /// </summary>
    public sealed class CounterChart
    {
        private readonly int[,] _cells;

        /// <summary>The v1.1 chart agreed by the team (rows = player, columns = seller).</summary>
        public static CounterChart Default { get; } = new CounterChart(new[,]
        {
            //            Dec  Int  Ins  Cha  Per
            /* Dec */ {   0,  +1,  -1,  +1,   0 },
            /* Int */ {  -1,   0,  +1,  +1,   0 },
            /* Ins */ {  +1,  -1,   0,  +1,   0 },
            /* Cha */ {  -1,  -1,  -1,   0,  +1 },
            /* Per */ {   0,   0,   0,  -1,   0 },
        });

        /// <param name="cells">5×5 matrix in <see cref="Virtue"/> order.</param>
        public CounterChart(int[,] cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.GetLength(0) != VirtueList.Count || cells.GetLength(1) != VirtueList.Count)
                throw new ArgumentException($"Counter chart must be {VirtueList.Count}×{VirtueList.Count}.", nameof(cells));

            _cells = (int[,])cells.Clone();

            if (!IsConsistent(_cells, out string problem))
                throw new ArgumentException("Counter chart is inconsistent: " + problem, nameof(cells));
        }

        /// <summary>+1 if <paramref name="a"/> counters <paramref name="b"/>, -1 if the reverse, 0 if neutral.</summary>
        public int Cell(Virtue a, Virtue b) => _cells[(int)a, (int)b];

        /// <summary>True if <paramref name="attacker"/> gets the counter bonus against <paramref name="defender"/>.</summary>
        public bool Counters(Virtue attacker, Virtue defender) => Cell(attacker, defender) > 0;

        public static bool IsConsistent(int[,] cells, out string problem)
        {
            int n = cells.GetLength(0);
            for (int a = 0; a < n; a++)
            {
                for (int b = 0; b < n; b++)
                {
                    int v = cells[a, b];
                    if (v < -1 || v > 1)
                    {
                        problem = $"[{(Virtue)a}, {(Virtue)b}] = {v}; cells must be -1, 0 or +1.";
                        return false;
                    }
                    if (a == b && v != 0)
                    {
                        problem = $"{(Virtue)a} cannot counter itself.";
                        return false;
                    }
                    if (v != -cells[b, a])
                    {
                        problem = $"[{(Virtue)a}, {(Virtue)b}] = {v} but [{(Virtue)b}, {(Virtue)a}] = {cells[b, a]}.";
                        return false;
                    }
                }
            }
            problem = null;
            return true;
        }
    }
}
