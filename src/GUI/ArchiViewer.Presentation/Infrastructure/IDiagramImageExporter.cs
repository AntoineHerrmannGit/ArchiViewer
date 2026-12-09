namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Export du diagramme affiché sous forme d’image (rendu par l’interface graphique).</summary>
public interface IDiagramImageExporter
{
    /// <summary>Nom du format, par exemple « PNG ».</summary>
    string FormatName { get; }

    string FileFilter { get; }

    string DefaultExtension { get; }

    /// <summary>Exporte le diagramme de ce canevas (il doit être affiché dans un onglet).</summary>
    /// <exception cref="InvalidOperationException">Le diagramme ne contient rien à exporter.</exception>
    void Export(Diagram.DiagramViewModel diagram, string path);
}
