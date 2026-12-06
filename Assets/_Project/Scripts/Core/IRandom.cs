using System;

namespace GodOfHaggling.Core
{
    /// <summary>Randomness source, injected so tests can force rolls.</summary>
    public interface IRandom
    {
        /// <summary>Integer in [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);

        /// <summary>Double in [0, 1).</summary>
        double NextDouble();
    }

    /// <summary><see cref="IRandom"/> backed by <see cref="System.Random"/>.</summary>
    public sealed class SystemRandom : IRandom
    {
        private readonly Random _random;

        public SystemRandom() : this(new Random()) { }
        public SystemRandom(int seed) : this(new Random(seed)) { }
        public SystemRandom(Random random) { _random = random ?? throw new ArgumentNullException(nameof(random)); }

        public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
        public double NextDouble() => _random.NextDouble();
    }
}
