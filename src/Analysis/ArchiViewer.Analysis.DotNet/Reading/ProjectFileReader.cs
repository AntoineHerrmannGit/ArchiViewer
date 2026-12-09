using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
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

/// <summary>
/// Lecture directe du XML d’un projet MSBuild, sans évaluation par MSBuild :
/// <list type="bullet">
/// <item>les conditions sont ignorées : tous les éléments sont retenus, et la dernière définition d’une propriété
/// l’emporte ;</item>
/// <item>les propriétés <c>$(Nom)</c> sont remplacées à partir du projet, du <c>Directory.Build.props</c> le plus
/// proche et de quelques propriétés prédéfinies (<c>MSBuildProjectDirectory</c>, <c>SolutionDir</c>…) ;</item>
/// <item>une version de paquet absente est cherchée dans le <c>Directory.Packages.props</c> le plus proche (gestion
/// centrale des versions) ; un ancien projet sans <c>PackageReference</c> lit son <c>packages.config</c>.</item>
/// </list>
/// Les fichiers communs (<c>Directory.*.props</c>) sont lus une fois par lecteur.
/// </summary>
public sealed class ProjectFileReader(string? solutionDirectory = null)
{
    public const string BuildPropsFileName = "Directory.Build.props";
    public const string PackagesPropsFileName = "Directory.Packages.props";
    public const string PackagesConfigFileName = "packages.config";

    private const int MaximumExpansionDepth = 16;
    private static readonly Regex PropertyReference = new(@"\$\((?<name>[A-Za-z_][A-Za-z0-9_.\-]*)\)", RegexOptions.CultureInvariant);
    private static readonly string[] TestPackages = ["Microsoft.NET.Test.Sdk"];

    private readonly Dictionary<string, string?> _nearestFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SharedFile?> _sharedFiles = new(StringComparer.OrdinalIgnoreCase);

    /// <exception cref="IOException">Le fichier ne peut pas être lu.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    /// <exception cref="InvalidDataException">Le fichier n’est pas un projet MSBuild en XML.</exception>
    public ProjectFile Read(string projectPath)
    {
        var fullPath = Path.GetFullPath(projectPath);
        var root = LoadProject(fullPath);
        var directory = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var warnings = new List<AnalysisWarning>();

        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["MSBuildProjectDirectory"] = directory,
            ["MSBuildThisFileDirectory"] = directory + Path.DirectorySeparatorChar,
            ["MSBuildProjectName"] = Path.GetFileNameWithoutExtension(fullPath),
            ["MSBuildProjectFile"] = Path.GetFileName(fullPath),
            ["MSBuildProjectFullPath"] = fullPath,
        };
        if (solutionDirectory is not null)
            properties["SolutionDir"] = solutionDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (FindShared(directory, BuildPropsFileName, warnings) is { } buildProps)
        {
            foreach (var (name, value) in buildProps.Properties)
                properties[name] = value;
        }
        foreach (var (name, value) in ReadProperties(root))
            properties[name] = value;

        string Expand(string text) => ExpandProperties(text, properties);

        var projectReferences = new List<string>();
        foreach (var include in Items(root, "ProjectReference").SelectMany(element => SplitInclude(element, Expand)))
        {
            if (include.Contains("$(", StringComparison.Ordinal))
            {
                warnings.Add(new AnalysisWarning(fullPath, $"référence de projet non résolue : {include}"));
                continue;
            }

            var referencePath = SolutionFileReader.Resolve(directory, include);
            if (!projectReferences.Contains(referencePath, StringComparer.OrdinalIgnoreCase))
                projectReferences.Add(referencePath);
        }

        var packages = ReadPackageReferences(root, directory, fullPath, Expand, warnings);
        var targetFrameworks = ReadTargetFrameworks(properties, Expand);
        var isTestProject =
            (properties.TryGetValue("IsTestProject", out var testProperty) &&
             string.Equals(Expand(testProperty).Trim(), "true", StringComparison.OrdinalIgnoreCase)) ||
            packages.Any(package => TestPackages.Contains(package.Id, StringComparer.OrdinalIgnoreCase));

        return new ProjectFile(ReadSdk(root), targetFrameworks, isTestProject, projectReferences, packages, warnings);
    }

    private IReadOnlyList<PackageReferenceModel> ReadPackageReferences(
        XElement root, string directory, string projectPath, Func<string, string> expand, List<AnalysisWarning> warnings)
    {
        var packages = new List<PackageReferenceModel>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        SharedFile? central = null;
        var centralLoaded = false;

        foreach (var element in Items(root, "PackageReference"))
        {
            foreach (var id in SplitInclude(element, expand))
            {
                if (!seen.Add(id))
                    continue;

                var version = Metadata(element, "VersionOverride") ?? Metadata(element, "Version");
                if (version is null)
                {
                    if (!centralLoaded)
                    {
                        central = FindShared(directory, PackagesPropsFileName, warnings);
                        centralLoaded = true;
                    }
                    version = central?.PackageVersions.GetValueOrDefault(id);
                }

                version = version is null ? null : expand(version).Trim();
                if (version is not null && version.Contains("$(", StringComparison.Ordinal))
                {
                    warnings.Add(new AnalysisWarning(projectPath, $"version non résolue pour {id} : {version}"));
                    version = null;
                }
                else if (string.IsNullOrEmpty(version))
                {
                    warnings.Add(new AnalysisWarning(projectPath, $"version introuvable pour {id}"));
                    version = null;
                }

                packages.Add(new PackageReferenceModel(id, version));
            }
        }

        if (packages.Count == 0 && ReadPackagesConfig(Path.Combine(directory, PackagesConfigFileName), warnings) is { } legacy)
            packages.AddRange(legacy);

        packages.Sort((first, second) => StringComparer.OrdinalIgnoreCase.Compare(first.Id, second.Id));
        return packages;
    }

    private static List<PackageReferenceModel>? ReadPackagesConfig(string path, List<AnalysisWarning> warnings)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            return XDocument.Load(path).Root?.Elements()
                .Where(element => element.Name.LocalName == "package" && element.Attribute("id") is not null)
                .Select(element => new PackageReferenceModel(element.Attribute("id")!.Value, element.Attribute("version")?.Value))
                .GroupBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
        }
        catch (Exception exception) when (exception is XmlException or IOException or UnauthorizedAccessException)
        {
            warnings.Add(new AnalysisWarning(path, $"fichier illisible : {exception.Message}"));
            return null;
        }
    }

    private static IReadOnlyList<string> ReadTargetFrameworks(Dictionary<string, string> properties, Func<string, string> expand)
    {
        if (properties.TryGetValue("TargetFrameworks", out var several) && expand(several) is { Length: > 0 } list)
            return Split(list);
        if (properties.TryGetValue("TargetFramework", out var single) && expand(single).Trim() is { Length: > 0 } framework)
            return [framework];

        // Ancien format : « v4.7.2 » devient « net472 ».
        if (properties.TryGetValue("TargetFrameworkVersion", out var legacy) && expand(legacy).Trim() is { Length: > 0 } version)
            return ["net" + version.TrimStart('v', 'V').Replace(".", string.Empty, StringComparison.Ordinal)];

        return [];
    }

    private static string? ReadSdk(XElement root)
    {
        if (root.Attribute("Sdk")?.Value is { Length: > 0 } sdk)
            return sdk.Trim();

        return root.Elements().FirstOrDefault(element => element.Name.LocalName == "Sdk")?.Attribute("Name")?.Value;
    }

    private static XElement LoadProject(string path)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(path);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"le projet n’est pas un XML valide : {exception.Message}", exception);
        }

        if (document.Root is not { } root || root.Name.LocalName != "Project")
            throw new InvalidDataException("le fichier n’est pas un projet MSBuild : élément <Project> attendu.");

        return root;
    }

    /// <summary>Fichier commun le plus proche en remontant les dossiers ; lu une seule fois.</summary>
    private SharedFile? FindShared(string directory, string fileName, List<AnalysisWarning> warnings)
    {
        var key = Path.Combine(directory, fileName);
        if (!_nearestFiles.TryGetValue(key, out var found))
        {
            found = null;
            for (var current = new DirectoryInfo(directory); current is not null; current = current.Parent)
            {
                var candidate = Path.Combine(current.FullName, fileName);
                if (File.Exists(candidate))
                {
                    found = candidate;
                    break;
                }
            }
            _nearestFiles[key] = found;
        }

        if (found is null)
            return null;

        if (!_sharedFiles.TryGetValue(found, out var shared))
        {
            shared = LoadShared(found, out var error);
            _sharedFiles[found] = shared;
            if (error is not null)
                warnings.Add(new AnalysisWarning(found, $"fichier illisible : {error}"));
        }

        return shared;
    }

    private static SharedFile? LoadShared(string path, out string? error)
    {
        error = null;
        XElement root;
        try
        {
            root = XDocument.Load(path).Root ?? throw new XmlException("document vide");
        }
        catch (Exception exception) when (exception is XmlException or IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
            return null;
        }

        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["MSBuildThisFileDirectory"] = directory + Path.DirectorySeparatorChar,
        };
        foreach (var (name, value) in ReadProperties(root))
            properties[name] = value;

        var versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in Items(root, "PackageVersion"))
        {
            var id = element.Attribute("Include")?.Value ?? element.Attribute("Update")?.Value;
            if (id is { Length: > 0 } && Metadata(element, "Version") is { } version)
                versions[id.Trim()] = ExpandProperties(version, properties);
        }

        // Les valeurs sont développées dans le contexte du fichier commun (son MSBuildThisFileDirectory) ;
        // les propriétés encore inconnues le seront dans celui du projet.
        var expanded = properties
            .Where(property => property.Key != "MSBuildThisFileDirectory")
            .ToDictionary(property => property.Key, property => ExpandProperties(property.Value, properties), StringComparer.OrdinalIgnoreCase);
        return new SharedFile(expanded, versions);
    }

    private static IEnumerable<KeyValuePair<string, string>> ReadProperties(XElement root) =>
        root.Elements()
            .Where(group => group.Name.LocalName == "PropertyGroup")
            .SelectMany(group => group.Elements())
            .Select(property => new KeyValuePair<string, string>(property.Name.LocalName, property.Value.Trim()));

    private static IEnumerable<XElement> Items(XElement root, string itemName) =>
        root.Elements()
            .Where(group => group.Name.LocalName == "ItemGroup")
            .SelectMany(group => group.Elements())
            .Where(item => item.Name.LocalName == itemName);

    /// <summary>Métadonnée en attribut ou en élément enfant.</summary>
    private static string? Metadata(XElement item, string name) =>
        item.Attribute(name)?.Value is { Length: > 0 } attribute
            ? attribute
            : item.Elements().FirstOrDefault(child => child.Name.LocalName == name)?.Value is { Length: > 0 } child ? child.Trim() : null;

    private static IEnumerable<string> SplitInclude(XElement item, Func<string, string> expand) =>
        item.Attribute("Include")?.Value is { Length: > 0 } include ? Split(expand(include)) : [];

    private static IReadOnlyList<string> Split(string list) =>
        list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Remplace les <c>$(Nom)</c> connus ; une propriété inconnue reste telle quelle.</summary>
    public static string ExpandProperties(string text, IReadOnlyDictionary<string, string> properties)
    {
        for (var depth = 0; depth < MaximumExpansionDepth && text.Contains("$(", StringComparison.Ordinal); depth++)
        {
            var expanded = PropertyReference.Replace(text, match =>
                properties.TryGetValue(match.Groups["name"].Value, out var value) ? value : match.Value);
            if (expanded == text)
                break;
            text = expanded;
        }

        return text;
    }

    private sealed record SharedFile(IReadOnlyDictionary<string, string> Properties, IReadOnlyDictionary<string, string> PackageVersions);
}
