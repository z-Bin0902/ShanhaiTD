using System;

namespace ShanhaiTD.Core
{
    /// <summary>
    /// Small deterministic PRNG whose algorithm is owned by the game rather than the runtime.
    /// </summary>
    public sealed class SeededRandom
    {
        private const uint ZeroSeedFallback = 0x6D2B79F5u;
        private uint _state;

        public SeededRandom(uint seed)
        {
            InitialSeed = seed;
            _state = seed == 0 ? ZeroSeedFallback : seed;
        }

        public uint InitialSeed { get; }

        public uint State => _state;

        public uint NextUInt()
        {
            var value = _state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _state = value;
            return value;
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            var bound = (uint)maxExclusive;
            var threshold = unchecked(0u - bound) % bound;
            uint value;
            do
            {
                value = NextUInt();
            }
            while (value < threshold);

            return (int)(value % bound);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            var range = (long)maxExclusive - minInclusive;
            if (range > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Range must fit in a positive Int32.");
            }

            return minInclusive + NextInt((int)range);
        }

        public float NextFloat01() => (NextUInt() >> 8) * (1f / 16777216f);
    }
}
