using ArchiViewer.Analysis.DotNet.Model;

namespace ArchiViewer.Analysis.DotNet.Reading;

/// <inheritdoc />
public sealed class SolutionAnalyzer : ISolutionAnalyzer
{
    public SolutionModel Analyze(string solutionPath, CancellationToken cancellation = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(solutionPath);
        var fullPath = Path.GetFullPath(solutionPath);
        var solution = SolutionFileReader.Read(fullPath);
        var solutionDirectory = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var reader = new ProjectFileReader(solutionDirectory);

        var warnings = solution.IgnoredEntries
            .Select(entry => new AnalysisWarning(fullPath, $"projet ignoré (type non pris en charge) : {entry}"))
            .ToList();

        var projects = new List<ProjectModel>();
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Queue<(string Path, string? Name, string? Folder, bool InSolution)>();
        foreach (var entry in solution.Projects)
        {
            if (known.Add(entry.ProjectPath))
                pending.Enqueue((entry.ProjectPath, entry.Name, entry.SolutionFolder, true));
        }

        while (pending.TryDequeue(out var next))
        {
            cancellation.ThrowIfCancellationRequested();
            var project = ReadProject(reader, next.Path, next.Name, next.Folder, next.InSolution, warnings);
            projects.Add(project);

            foreach (var reference in project.ProjectReferences)
            {
                if (known.Add(reference))
                    pending.Enqueue((reference, null, null, false));
            }
        }

        return new SolutionModel(Path.GetFileNameWithoutExtension(fullPath), fullPath, projects, warnings);
    }

    private static ProjectModel ReadProject(
        ProjectFileReader reader, string path, string? name, string? folder, bool inSolution, List<AnalysisWarning> warnings)
    {
        name ??= Path.GetFileNameWithoutExtension(path);
        if (!SolutionFileReader.IsSupportedProject(path))
        {
            warnings.Add(new AnalysisWarning(path, "référence vers un type de projet non pris en charge"));
            return Unloaded();
        }

        if (!File.Exists(path))
        {
            warnings.Add(new AnalysisWarning(path, "projet introuvable"));
            return Unloaded();
        }

        try
        {
            var file = reader.Read(path);
            warnings.AddRange(file.Warnings);
            return new ProjectModel(name, path, folder, inSolution, IsLoaded: true, file.Sdk, file.TargetFrameworks,
                file.IsTestProject, file.ProjectReferences, file.PackageReferences);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            warnings.Add(new AnalysisWarning(path, exception.Message));
            return Unloaded();
        }

        ProjectModel Unloaded() =>
            new(name, path, folder, inSolution, IsLoaded: false, Sdk: null, TargetFrameworks: [], IsTestProject: false,
                ProjectReferences: [], PackageReferences: []);
    }
}
