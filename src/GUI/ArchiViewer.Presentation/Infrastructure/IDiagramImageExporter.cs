namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Export du diagramme affiché sous forme d’image (rendu par l’interface graphique).</summary>
public interface IDiagramImageExporter
{
    /// <summary>Nom du format, par exemple « PNG ».</summary>
    string FormatName { get; }

    string FileFilter { get; }

    string DefaultExtension { get; }

    /// <exception cref="InvalidOperationException">Le diagramme ne contient rien à exporter.</exception>
    void Export(string path);
}
