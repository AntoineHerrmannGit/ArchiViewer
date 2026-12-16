using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Recording;

/// <summary>Image enregistrée pendant le calcul, avant d’être notée avec le tracé dessiné.</summary>
/// <param name="Iteration">Avancement de la piste, en itérations.</param>
/// <param name="Stage">Étape du calcul.</param>
/// <param name="Snapshot">Disposition du modèle.</param>
/// <param name="IsKey">Vrai si le nombre de fautes graves vient de changer (selon la note de la recherche).</param>
internal sealed record RecordedFrame(int Iteration, string Stage, LayoutSnapshot Snapshot, bool IsKey);
