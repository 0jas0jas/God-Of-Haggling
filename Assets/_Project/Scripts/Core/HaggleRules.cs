using System;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// Every tunable number of the v1.1 haggle rules, in one place.
    /// The HaggleTuning ScriptableObject (milestone 3) holds one of these.
    /// </summary>
    [Serializable]
    public class HaggleRules
    {
        /// <summary>Player's Resolve at the start of a haggle.</summary>
        public double PlayerStartingResolve = 100;

        /// <summary>Score bonus when your virtue counters the other side's.</summary>
        public int CounterBonus = 5;

        /// <summary>Damage per point of score gap, before greed and multipliers.</summary>
        public double DamagePerGapPoint = 4;

        /// <summary>Damage multiplier when the round winner picked Charisma.</summary>
        public double CharismaWinMultiplier = 1.5;

        /// <summary>Damage multiplier when the round was won by a natural 20.</summary>
        public double NaturalTwentyMultiplier = 2;

        /// <summary>Faces on the die. A roll equal to this is a "natural 20".</summary>
        public int DieSides = 20;

        public int MinVirtueStat = 0;
        public int MaxVirtueStat = 5;
    }
}
