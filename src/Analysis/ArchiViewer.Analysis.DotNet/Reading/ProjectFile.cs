using ArchiViewer.Analysis.DotNet.Model;

namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Contenu utile d’un fichier de projet.</summary>
public sealed record ProjectFile(
    string? Sdk,
    IReadOnlyList<string> TargetFrameworks,
    bool IsTestProject,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<PackageReferenceModel> PackageReferences,
    IReadOnlyList<AnalysisWarning> Warnings);
