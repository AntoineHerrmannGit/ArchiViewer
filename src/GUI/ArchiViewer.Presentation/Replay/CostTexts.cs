using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Textes affichés par le graphique et le lecteur : note d’une image, règle de lecture.</summary>
public static class CostTexts
{
    /// <summary>Rappel de la règle du moteur, sous le graphique.</summary>
    public const string Rule =
        "Le meilleur est celui qui a le moins de fautes graves (courbe du haut) ; à égalité, le coût le plus bas (courbe du bas).";

    /// <summary>Titre de la courbe du haut.</summary>
    public const string FaultsTitle = "Fautes graves (chevauchements, liens sous une forme)";

    /// <summary>Titre de la courbe du bas.</summary>
    public const string CostTitle = "Coût (0 : le plus bas de l’optimisation, 1 : le plus haut)";

    /// <summary>Note d’une image, en une ligne (« 1 faute grave, 3 croisements, coût 681 »).</summary>
    public static string Summary(LayoutCost cost)
    {
        ArgumentNullException.ThrowIfNull(cost);
        return $"{Count(cost.SeriousFaults, "faute grave", "fautes graves")}, " +
               $"{Count(cost.Crossings, "croisement", "croisements")}, coût {cost.Weighted:0}";
    }

    /// <summary>Détail d’une image, pour une info-bulle.</summary>
    public static string Detail(LayoutFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var cost = frame.Cost;
        return $"{frame.Stage} (itération {frame.Iteration})\n" +
               (cost.Superposed > 0 ? $"Liens superposés : {cost.Superposed} ; c" : "C") +
               $"hevauchements : {cost.Overlaps} ; liens sous une forme : {cost.EdgesThroughShapes}\n" +
               $"Croisements : {cost.Crossings} ; coût : {cost.Weighted:0}";
    }

    /// <summary>Nombre suivi du mot au singulier (0 ou 1) ou au pluriel.</summary>
    public static string Count(int count, string singular, string plural) =>
        $"{count} {(count <= 1 ? singular : plural)}";
}
