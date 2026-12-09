namespace ArchiViewer.Layout;

/// <summary>Moteurs de mise en page disponibles.</summary>
public interface ILayoutEngineCatalog
{
    IReadOnlyList<ILayoutEngine> Engines { get; }

    /// <summary>Moteur utilisé par la commande « Optimiser le diagramme », ou null s’il n’y en a aucun.</summary>
    ILayoutEngine? Default { get; }
}
