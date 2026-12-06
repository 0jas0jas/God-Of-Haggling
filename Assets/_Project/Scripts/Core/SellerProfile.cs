using System;

namespace GodOfHaggling.Core
{
    /// <summary>
    /// The numbers that drive a seller in a haggle. The SellerPersonality
    /// ScriptableObject (milestone 3) holds one of these.
    /// </summary>
    [Serializable]
    public class SellerProfile
    {
        /// <summary>Starting Resolve (HP).</summary>
        public double Resolve = 60;

        public VirtueStats Stats = new VirtueStats();

        /// <summary>Largest opening discount (0–1) allowed before the seller blocks.</summary>
        public double InsultThreshold = 0.6;

        /// <summary>Chance (0–1) the seller counters the player's most-played virtue.</summary>
        public double Predictability;
    }
}
