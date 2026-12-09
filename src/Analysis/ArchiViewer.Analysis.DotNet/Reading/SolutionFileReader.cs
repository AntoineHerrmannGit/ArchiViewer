using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Projet déclaré par un fichier de solution.</summary>
/// <param name="Name">Nom du projet dans la solution.</param>
/// <param name="ProjectPath">Chemin complet du fichier de projet.</param>
/// <param name="SolutionFolder">Dossier de solution (« Core/Outils »), ou null à la racine.</param>
public sealed record SolutionEntry(string Name, string ProjectPath, string? SolutionFolder);

/// <summary>Contenu utile d’un fichier de solution.</summary>
/// <param name="Projects">Projets MSBuild pris en charge, dans l’ordre du fichier.</param>
/// <param name="IgnoredEntries">Entrées ignorées (type de projet non pris en charge), par leur chemin.</param>
public sealed record SolutionFile(IReadOnlyList<SolutionEntry> Projects, IReadOnlyList<string> IgnoredEntries);

/// <summary>
/// Lecture d’un fichier de solution : ancien format texte (.sln) ou format XML (.slnx). Seuls les projets .csproj,
/// .vbproj et .fsproj sont retenus ; les dossiers de solution donnent le dossier de chaque projet.
/// </summary>
public static class SolutionFileReader
{
    public const string UnsupportedExtensionMessage = "Seuls les fichiers de solution .sln et .slnx sont pris en charge.";

    /// <summary>Type des dossiers de solution dans un fichier .sln.</summary>
    private const string SolutionFolderType = "2150E333-8FDC-42A3-9474-1A3956D46DE8";

    private static readonly string[] SupportedProjectExtensions = [".csproj", ".vbproj", ".fsproj"];

    /// <exception cref="InvalidDataException">Extension non prise en charge ou contenu illisible.</exception>
    /// <exception cref="IOException">Le fichier ne peut pas être lu.</exception>
    public static SolutionFile Read(string solutionPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(solutionPath);
        var fullPath = Path.GetFullPath(solutionPath);
        var content = File.ReadAllText(fullPath);
        return Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".sln" => ParseSln(content, fullPath),
            ".slnx" => ParseSlnx(content, fullPath),
            _ => throw new InvalidDataException(UnsupportedExtensionMessage)
        };
    }

    /// <summary>Format texte : lignes <c>Project("{type}") = "nom", "chemin", "{id}"</c> et section NestedProjects.</summary>
    public static SolutionFile ParseSln(string content, string solutionPath)
    {
        var directory = Path.GetDirectoryName(solutionPath) ?? string.Empty;
        var declared = new List<(string Type, string Name, string Path, string Id)>();
        var parents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var inNestedProjects = false;

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.Trim();
            if (ProjectLine.Match(line) is { Success: true } project)
            {
                declared.Add((project.Groups["type"].Value, project.Groups["name"].Value,
                              project.Groups["path"].Value, project.Groups["id"].Value));
            }
            else if (line.StartsWith("GlobalSection(NestedProjects)", StringComparison.OrdinalIgnoreCase))
            {
                inNestedProjects = true;
            }
            else if (inNestedProjects && line.StartsWith("EndGlobalSection", StringComparison.OrdinalIgnoreCase))
            {
                inNestedProjects = false;
            }
            else if (inNestedProjects && NestingLine.Match(line) is { Success: true } nesting)
            {
                parents[nesting.Groups["child"].Value] = nesting.Groups["parent"].Value;
            }
        }

        if (declared.Count == 0 && !content.Contains("Microsoft Visual Studio Solution File", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Le fichier ne ressemble pas à une solution Visual Studio (.sln).");

        var folderNames = declared
            .Where(entry => entry.Type.Equals(SolutionFolderType, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(entry => entry.Id, entry => entry.Name, StringComparer.OrdinalIgnoreCase);

        string? FolderOf(string id)
        {
            var names = new List<string>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (parents.TryGetValue(id, out var parent) && visited.Add(parent) && folderNames.TryGetValue(parent, out var name))
            {
                names.Insert(0, name);
                id = parent;
            }
            return names.Count == 0 ? null : string.Join('/', names);
        }

        var projects = new List<SolutionEntry>();
        var ignored = new List<string>();
        foreach (var entry in declared)
        {
            if (folderNames.ContainsKey(entry.Id))
                continue;

            if (IsSupportedProject(entry.Path))
                projects.Add(new SolutionEntry(entry.Name, Resolve(directory, entry.Path), FolderOf(entry.Id)));
            else
                ignored.Add(entry.Path);
        }

        return new SolutionFile(projects, ignored);
    }

    /// <summary>Format XML : éléments <c>Folder Name="/A/B/"</c> contenant des <c>Project Path="…"</c>.</summary>
    public static SolutionFile ParseSlnx(string content, string solutionPath)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(content);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"Le fichier de solution n’est pas un XML valide : {exception.Message}", exception);
        }

        if (document.Root is not { } root || root.Name.LocalName != "Solution")
            throw new InvalidDataException("Le fichier ne ressemble pas à une solution XML (.slnx) : élément <Solution> attendu.");

        var directory = Path.GetDirectoryName(solutionPath) ?? string.Empty;
        var projects = new List<SolutionEntry>();
        var ignored = new List<string>();
        foreach (var element in root.Descendants().Where(element => element.Name.LocalName == "Project"))
        {
            if (element.Attribute("Path")?.Value is not { Length: > 0 } path)
                continue;

            if (!IsSupportedProject(path))
            {
                ignored.Add(path);
                continue;
            }

            var folder = element.Ancestors().FirstOrDefault(ancestor => ancestor.Name.LocalName == "Folder")
                ?.Attribute("Name")?.Value.Trim('/');
            var name = element.Attribute("DisplayName")?.Value is { Length: > 0 } displayName
                ? displayName
                : Path.GetFileNameWithoutExtension(NormalizeSeparators(path));
            projects.Add(new SolutionEntry(name, Resolve(directory, path), string.IsNullOrEmpty(folder) ? null : folder));
        }

        return new SolutionFile(projects, ignored);
    }

    public static bool IsSupportedProject(string path) =>
        SupportedProjectExtensions.Contains(Path.GetExtension(NormalizeSeparators(path)), StringComparer.OrdinalIgnoreCase);

    /// <summary>Chemin complet d’un chemin relatif écrit dans un fichier MSBuild (séparateurs « \ » ou « / »).</summary>
    public static string Resolve(string baseDirectory, string relativePath) =>
        Path.GetFullPath(Path.Combine(baseDirectory, NormalizeSeparators(relativePath)));

    private static string NormalizeSeparators(string path) =>
        path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

    private static readonly Regex ProjectLine = new(
        """^Project\("\{(?<type>[^}]+)\}"\)\s*=\s*"(?<name>[^"]*)"\s*,\s*"(?<path>[^"]*)"\s*,\s*"\{(?<id>[^}]+)\}"\s*$""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex NestingLine = new(
        @"^\{(?<child>[^}]+)\}\s*=\s*\{(?<parent>[^}]+)\}$", RegexOptions.CultureInvariant);
}
