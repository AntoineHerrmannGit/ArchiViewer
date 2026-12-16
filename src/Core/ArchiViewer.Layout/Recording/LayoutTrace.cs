namespace ArchiViewer.Layout.Recording;

/// <summary>
/// Enregistrement d’une optimisation : ses pistes et le chemin qui mène au résultat. Il ne sert qu’à rejouer le
/// calcul ; il n’a aucun effet sur le résultat du moteur.
/// </summary>
/// <param name="Tracks">Pistes, dans l’ordre du moteur (les départs, puis les affinages, puis la finition).</param>
/// <param name="RetainedPath">
/// Pistes qui mènent au résultat, dans l’ordre : le départ retenu, l’affinage retenu, la finition. Sans départ quand
/// aucune disposition meilleure n’a été trouvée.
/// </param>
public sealed record LayoutTrace(IReadOnlyList<LayoutTrack> Tracks, IReadOnlyList<string> RetainedPath)
{
    /// <summary>Piste d’identifiant <paramref name="id"/>, ou null.</summary>
    public LayoutTrack? Find(string id) => Tracks.FirstOrDefault(track => track.Id == id);

    /// <summary>Vrai si la piste mène au résultat.</summary>
    public bool IsRetained(string id) => RetainedPath.Contains(id);

    /// <summary>Départ retenu, ou null.</summary>
    public LayoutTrack? RetainedStart =>
        RetainedPath.Select(Find).FirstOrDefault(track => track?.Kind == LayoutTrackKind.Start);
}
