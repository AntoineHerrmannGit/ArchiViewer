namespace ArchiViewer.Layout.Recording;

/// <summary>Rôle d’une piste dans le déroulement d’une optimisation.</summary>
public enum LayoutTrackKind
{
    /// <summary>Un départ de la recherche ; les départs sont calculés côte à côte.</summary>
    Start,

    /// <summary>Un affinage, repris depuis la fin d’une autre piste.</summary>
    Refinement,

    /// <summary>La finition de la disposition retenue, jusqu’au résultat.</summary>
    Finish,
}
