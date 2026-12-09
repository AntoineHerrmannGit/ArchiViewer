namespace ArchiViewer.Analysis.DotNet.Model;

/// <summary>Référence à un paquet NuGet.</summary>
/// <param name="Id">Identifiant du paquet, tel qu’écrit dans le projet.</param>
/// <param name="Version">Version (directe, <c>VersionOverride</c> ou version centrale), ou null si inconnue.</param>
public sealed record PackageReferenceModel(string Id, string? Version);
