using System;

namespace GodOfHaggling.Core
{
    /// <summary>Rolls the haggle die (a d20 by default).</summary>
    public sealed class DiceRoller
    {
        private readonly IRandom _random;
        private readonly int _sides;

        public DiceRoller(IRandom random, int sides = 20)
        {
            if (sides < 2) throw new ArgumentOutOfRangeException(nameof(sides));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _sides = sides;
        }

        public int Sides => _sides;

        /// <summary>A roll in [1, Sides].</summary>
        public int Roll()
        {
            int roll = _random.Next(1, _sides + 1);
            if (roll < 1 || roll > _sides)
                throw new InvalidOperationException($"Random source returned {roll}, outside 1–{_sides}.");
            return roll;
        }
    }
}
