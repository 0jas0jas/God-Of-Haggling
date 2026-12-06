using System;
using System.Collections.Generic;
using GodOfHaggling.Core;

namespace GodOfHaggling.Tests.EditMode
{
    /// <summary>Scripted randomness: returns queued values in order and fails if it runs out.</summary>
    public sealed class FakeRandom : IRandom
    {
        private readonly Queue<int> _ints = new Queue<int>();
        private readonly Queue<double> _doubles = new Queue<double>();

        public FakeRandom Ints(params int[] values) { foreach (int v in values) _ints.Enqueue(v); return this; }
        public FakeRandom Doubles(params double[] values) { foreach (double v in values) _doubles.Enqueue(v); return this; }

        public int IntsLeft => _ints.Count;
        public int DoublesLeft => _doubles.Count;

        public int Next(int minInclusive, int maxExclusive)
        {
            if (_ints.Count == 0) throw new InvalidOperationException("FakeRandom ran out of ints.");
            int v = _ints.Dequeue();
            if (v < minInclusive || v >= maxExclusive)
                throw new InvalidOperationException($"Scripted {v} is outside [{minInclusive}, {maxExclusive}).");
            return v;
        }

        public double NextDouble()
        {
            if (_doubles.Count == 0) throw new InvalidOperationException("FakeRandom ran out of doubles.");
            return _doubles.Dequeue();
        }
    }
}
