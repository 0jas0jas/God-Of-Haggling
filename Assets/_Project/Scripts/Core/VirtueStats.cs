using System;

namespace GodOfHaggling.Core
{
    /// <summary>A side's stat (0–5 by default) for each of the five virtues.</summary>
    [Serializable]
    public class VirtueStats
    {
        public int Deception;
        public int Intimidation;
        public int Insight;
        public int Charisma;
        public int Persuasion;

        public VirtueStats() { }

        public VirtueStats(int deception, int intimidation, int insight, int charisma, int persuasion)
        {
            Deception = deception;
            Intimidation = intimidation;
            Insight = insight;
            Charisma = charisma;
            Persuasion = persuasion;
        }

        public int Get(Virtue virtue)
        {
            switch (virtue)
            {
                case Virtue.Deception: return Deception;
                case Virtue.Intimidation: return Intimidation;
                case Virtue.Insight: return Insight;
                case Virtue.Charisma: return Charisma;
                case Virtue.Persuasion: return Persuasion;
                default: throw new ArgumentOutOfRangeException(nameof(virtue), virtue, null);
            }
        }

        public int Total => Deception + Intimidation + Insight + Charisma + Persuasion;

        /// <summary>Throws if any stat is outside [min, max].</summary>
        public void Validate(int min, int max, string owner)
        {
            foreach (Virtue v in VirtueList.All)
            {
                int value = Get(v);
                if (value < min || value > max)
                    throw new ArgumentOutOfRangeException(owner,
                        $"{owner} stat {v} = {value} is outside {min}–{max}.");
            }
        }
    }

    public static class VirtueList
    {
        public static readonly Virtue[] All =
        {
            Virtue.Deception, Virtue.Intimidation, Virtue.Insight, Virtue.Charisma, Virtue.Persuasion
        };

        public const int Count = 5;
    }
}
