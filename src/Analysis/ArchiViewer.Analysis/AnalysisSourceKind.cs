namespace ArchiViewer.Analysis;

/// <summary>Nature de la source d’une analyse.</summary>
public enum AnalysisSourceKind
{
    /// <summary>Un fichier (solution .sln, CMakeLists.txt…), reconnu par son extension ou son nom.</summary>
    File,

    /// <summary>Un dossier (projet Python sans fichier central…).</summary>
    Folder
}
