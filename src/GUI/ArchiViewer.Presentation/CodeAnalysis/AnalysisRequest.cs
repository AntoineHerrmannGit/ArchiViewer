using ArchiViewer.Analysis;

namespace ArchiViewer.Presentation.CodeAnalysis;

/// <summary>Analyse demandée par le dialogue.</summary>
public sealed record AnalysisRequest(ICodeAnalyzer Analyzer, string SourcePath, IReadOnlyDictionary<string, string> Options, bool Optimize);
