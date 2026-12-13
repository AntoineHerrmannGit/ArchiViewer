namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Suite pseudo-aléatoire SplitMix64, écrite ici pour ne dépendre d’aucune implémentation de <see cref="Random"/> :
/// la même graine donne la même suite sur toutes les machines et toutes les versions de .NET.
/// </summary>
internal sealed class DeterministicRandom(ulong seed)
{
    private ulong _state = seed;

    /// <summary>État du générateur : le relire puis le réécrire rejoue la même suite de tirages.</summary>
    public ulong State
    {
        get => _state;
        set => _state = value;
    }

    public ulong NextUInt64()
    {
        unchecked
        {
            var z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>Nombre dans [0, 1[.</summary>
    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    /// <summary>Entier dans [0, <paramref name="count"/>[.</summary>
    public int Next(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        return (int)(NextUInt64() % (ulong)count);
    }

    /// <summary>Élément pris au hasard.</summary>
    public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];
}
