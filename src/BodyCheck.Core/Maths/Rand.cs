namespace BodyCheck.Core.Maths;

/// <summary>
/// A deterministic pseudo-random number generator. Equal seeds give equal sequences on every run and on every .NET
/// version. It exists because <see cref="string.GetHashCode()"/> changes from run to run, and a seeded
/// <see cref="System.Random"/> isn't promised to keep its sequences across .NET versions. Seed it with a string that
/// names the thing being randomised, such as a room and a tile, so each thing gets its own sequence.
/// </summary>
public sealed class Rand
{
    /// <summary>
    /// Hashes <paramref name="s"/> with 64-bit FNV-1a, over its UTF-16 code units. Equal strings give equal hashes.
    /// The hash is part of every sequence seeded from a string, so changing it changes all of them.
    /// </summary>
    public static ulong Fnv1a(string s)
    {
        ulong hash = 14695981039346656037;
        foreach (char c in s)
        {
            hash = (hash ^ c) * 1099511628211;
        }
        return hash;
    }

    /// <summary>
    /// Applies the finalizer, the mix step, of SplitMix64 to <paramref name="x"/>, scrambling its bits into a 64-bit
    /// value. It isn't the full SplitMix64 generator, which adds a constant on every step, so its output isn't the
    /// standard SplitMix64 sequence. Nearby inputs give unrelated outputs, so this suits hashing. Zero maps to zero.
    /// </summary>
    public static ulong SplitMix64(ulong x)
    {
        x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9;
        x = (x ^ (x >> 27)) * 0x94D049BB133111EB;
        return x ^ (x >> 31);
    }

    private ulong _current;

    /// <summary>Starts a sequence from <paramref name="seed"/>. Equal seeds give equal sequences.</summary>
    public Rand(string seed)
    {
        _current = Fnv1a(seed);
    }

    /// <summary>Returns the next 64-bit value in the sequence, and advances it.</summary>
    public ulong NextUlong() => _current = SplitMix64(_current);

    /// <summary>
    /// Returns the next value in the sequence, from 0 up to 1. Rounding to float can make it exactly 1, but rarely.
    /// </summary>
    public float NextFloat() => NextUlong() / 18446744073709551616.0f;
}
