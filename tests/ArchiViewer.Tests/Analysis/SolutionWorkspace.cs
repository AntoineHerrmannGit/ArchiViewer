using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Analysis;

/// <summary>Arborescence de solution écrite dans un dossier temporaire.</summary>
public sealed class SolutionWorkspace : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    public string Root => _directory.Path;

    /// <summary>Écrit un fichier (chemin relatif, séparateurs « / ») et renvoie son chemin complet.</summary>
    public string Write(string relativePath, string content)
    {
        var path = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public string PathOf(string relativePath) => Path.GetFullPath(Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar)));

    /// <summary>Projet SDK minimal.</summary>
    public static string SdkProject(string itemGroups = "", string properties = "<TargetFramework>net10.0</TargetFramework>") => $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            {properties}
          </PropertyGroup>
          <ItemGroup>
            {itemGroups}
          </ItemGroup>
        </Project>
        """;

    /// <summary>Dossier racine du dépôt ArchiViewer (celui qui contient ArchiViewer.slnx).</summary>
    public static string RepositoryRoot
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "ArchiViewer.slnx")))
                    return directory.FullName;
            }
            throw new InvalidOperationException("Dépôt ArchiViewer introuvable.");
        }
    }

    public void Dispose() => _directory.Dispose();
}
