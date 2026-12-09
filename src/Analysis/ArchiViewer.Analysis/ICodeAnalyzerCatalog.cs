namespace ArchiViewer.Analysis;

/// <summary>Langages d’analyse disponibles.</summary>
public interface ICodeAnalyzerCatalog
{
    /// <summary>Dans l’ordre d’enregistrement.</summary>
    IReadOnlyList<ICodeAnalyzer> Analyzers { get; }

    ICodeAnalyzer? Find(string? id);

    /// <summary>Premier langage qui accepte cette source (extension ou nom du fichier, ou dossier existant).</summary>
    ICodeAnalyzer? FindForSource(string? path);
}
