namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Contenu utile d’un fichier partagé (Directory.Build.props, Directory.Packages.props) : propriétés et versions centralisées.</summary>
internal sealed record SharedFile(IReadOnlyDictionary<string, string> Properties, IReadOnlyDictionary<string, string> PackageVersions);
