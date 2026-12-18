namespace ArchiViewer.Layout.Physics.Recording;

/// <summary>Noms des étapes du moteur physique, affichés pendant la relecture d’une optimisation.</summary>
internal static class RecordedStages
{
    public const string Start = "Disposition de départ";
    public const string Relaxation = "Relaxation";
    public const string Overlaps = "Chevauchements supprimés";
    public const string Obstacles = "Formes écartées des liens";
    public const string Relocations = "Relocalisations";
    public const string Blocks = "Blocs retournés ou échangés";
    public const string Swaps = "Échanges sur les croisements";
    public const string Annealing = "Recuit";
    public const string BestOfStart = "Meilleure disposition du départ";
    public const string EndOfStart = "Fin du départ";
    public const string Found = "Disposition trouvée";
    public const string Retained = "Disposition retenue";
    public const string Unchanged = "Disposition actuelle gardée";
    public const string Clearance = "Liens écartés des formes";
    public const string LinkPull = "Forme rapprochée de ses voisines";
    public const string LinkPullMotion = "Forme tirée par ses liens";
    public const string LeafJump = "Forme à un seul lien replacée";
    public const string Result = "Résultat";

    /// <summary>Pas de relaxation entre deux images enregistrées.</summary>
    public const int RelaxationInterval = 25;
}
