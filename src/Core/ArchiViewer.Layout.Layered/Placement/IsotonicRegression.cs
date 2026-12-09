namespace ArchiViewer.Layout.Layered.Placement;

/// <summary>
/// Régression isotone pondérée (algorithme « pool adjacent violators ») : la suite croissante la plus proche, au sens
/// des moindres carrés pondérés, d’une suite de valeurs.
/// </summary>
internal static class IsotonicRegression
{
    public static double[] Fit(IReadOnlyList<double> values, IReadOnlyList<double> weights)
    {
        var means = new List<double>();
        var totals = new List<double>();
        var sizes = new List<int>();
        for (var index = 0; index < values.Count; index++)
        {
            means.Add(values[index]);
            totals.Add(weights[index]);
            sizes.Add(1);
            while (means.Count > 1 && means[^2] > means[^1])
            {
                var weight = totals[^2] + totals[^1];
                var mean = (means[^2] * totals[^2] + means[^1] * totals[^1]) / weight;
                var size = sizes[^2] + sizes[^1];
                means.RemoveAt(means.Count - 1);
                totals.RemoveAt(totals.Count - 1);
                sizes.RemoveAt(sizes.Count - 1);
                (means[^1], totals[^1], sizes[^1]) = (mean, weight, size);
            }
        }

        var result = new double[values.Count];
        var position = 0;
        for (var block = 0; block < means.Count; block++)
        {
            for (var count = 0; count < sizes[block]; count++)
                result[position++] = means[block];
        }
        return result;
    }
}
