using System;

namespace TileExplorer.Boosters
{
    /// <summary>
    /// Abstraction over pseudo-random integer generation so shuffle behavior is unit-testable.
    /// </summary>
    public interface IRandomProvider
    {
        int NextInt(int minInclusive, int maxExclusive);
    }

    public sealed class SeededRandomProvider : IRandomProvider
    {
        private readonly Random random;

        public SeededRandomProvider(int seed)
        {
            random = new Random(seed);
        }

        public SeededRandomProvider()
        {
            random = new Random();
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return random.Next(minInclusive, maxExclusive);
        }
    }
}
