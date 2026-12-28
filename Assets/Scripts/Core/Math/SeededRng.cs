namespace Overload.Core
{
    public struct SeededRng
    {
        uint state;
        public SeededRng(uint seed) { state = seed; }
        public uint Next()
        {
            unchecked
            {
                uint z = (state += 0x6D2B79F5u);
                z = (z ^ (z >> 15)) * (z | 1u);
                z ^= z + ((z ^ (z >> 7)) * (z | 61u));
                return z ^ (z >> 14);
            }
        }
        public float Value() => (Next() >> 8) / 16777216f;
    }
}
