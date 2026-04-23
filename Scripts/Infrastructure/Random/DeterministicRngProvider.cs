using System;
using FeltHat.Spirecraft.Scripts.Application.Ports;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Random
{
    /// <summary>
    /// Deterministic RNG wrapper used by policies and offer generation.
    /// </summary>
    public sealed class DeterministicRngProvider : IRngProvider
    {
        private System.Random _random;

        public DeterministicRngProvider(int seed)
        {
            _random = new System.Random(seed);
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }

        public double NextDouble()
        {
            return _random.NextDouble();
        }

        public void Reseed(int seed)
        {
            _random = new System.Random(seed);
        }

        public static int ComposeSeed(uint runSeed, int bucketKey, int sequenceIndex, int salt = 0)
        {
            unchecked
            {
                int seed = (int)runSeed;
                seed = (seed * 397) ^ (bucketKey + 31);
                seed = (seed * 397) ^ (sequenceIndex + 131);
                seed = (seed * 397) ^ salt;
                return seed;
            }
        }
    }
}
