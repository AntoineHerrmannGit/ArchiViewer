using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Analysis.DotNet.Reading;

namespace ArchiViewer.Tests.Analysis;

public sealed class SolutionAnalyzerTests
{
    private static readonly SolutionAnalyzer Analyzer = new();

    [Fact]
    public void ProjetsHorsSolution_LusDeProcheEnProche_ProjetsAbsentsSignales()
    {
        using var workspace = new SolutionWorkspace();
        var solutionPath = workspace.Write("depot/Exemple.slnx", """
            <Solution>
              <Folder Name="/Applis/">
                <Project Path="Appli/Appli.csproj" />
              </Folder>
              <Project Path="Absent/Absent.csproj" />
              <Project Path="Base/Base.sqlproj" />
            </Solution>
            """);
        workspace.Write("depot/Appli/Appli.csproj", SolutionWorkspace.SdkProject("""<ProjectReference Include="..\..\Partage\Commun\Commun.csproj" />"""));
        workspace.Write("Partage/Commun/Commun.csproj", SolutionWorkspace.SdkProject("""<ProjectReference Include="..\Fantome\Fantome.csproj" />"""));

        var solution = Analyzer.Analyze(solutionPath);

        Assert.Equal("Exemple", solution.Name);
        Assert.Equal(
            [("Appli", "Applis", true, true), ("Absent", null, true, false), ("Commun", null, false, true), ("Fantome", null, false, false)],
            solution.Projects.Select(project => (project.Name, project.SolutionFolder, project.IsInSolution, project.IsLoaded)));
        Assert.Equal(
            ["Exemple.slnx : projet ignoré (type non pris en charge) : Base/Base.sqlproj",
             "Absent.csproj : projet introuvable",
             "Fantome.csproj : projet introuvable"],
            solution.Warnings.Select(warning => warning.ToString()));
    }

    [Fact]
    public void ProjetIllisible_DevientUnAvertissement()
    {
        using var workspace = new SolutionWorkspace();
        var solutionPath = workspace.Write("Exemple.slnx", """<Solution><Project Path="Casse/Casse.csproj" /></Solution>""");
        workspace.Write("Casse/Casse.csproj", "<Project><ItemGroup></Project>");

        var solution = Analyzer.Analyze(solutionPath);

        var project = Assert.Single(solution.Projects);
        Assert.False(project.IsLoaded);
        Assert.StartsWith("Casse.csproj : le projet n’est pas un XML valide : ", Assert.Single(solution.Warnings).ToString());
    }

    [Fact]
    public void Annulation_InterromptLAnalyse()
    {
        using var workspace = new SolutionWorkspace();
        var solutionPath = workspace.Write("Exemple.slnx", """<Solution><Project Path="A/A.csproj" /></Solution>""");
        workspace.Write("A/A.csproj", SolutionWorkspace.SdkProject());

        Assert.Throws<OperationCanceledException>(() => Analyzer.Analyze(solutionPath, new CancellationToken(canceled: true)));
    }

    [Fact]
    public void SolutionAbsente_LeveUneErreurDeLecture()
    {
        using var workspace = new SolutionWorkspace();
        Assert.ThrowsAny<IOException>(() => Analyzer.Analyze(workspace.PathOf("Absente.sln")));
    }

    [Fact]
    public void SolutionDuDepot_ReferencesEtVersionsCentrales()
    {
        var solution = Analyzer.Analyze(Path.Combine(SolutionWorkspace.RepositoryRoot, "ArchiViewer.slnx"));
        ProjectModel Project(string name) => Assert.Single(solution.Projects, project => project.Name == name);
        string NameOf(string path) => solution.FindProject(path)!.Name;

        Assert.Empty(solution.Warnings);
        Assert.All(solution.Projects, project => Assert.True(project.IsInSolution && project.IsLoaded));
        Assert.Equal(["net10.0"], Project("ArchiViewer.Domain").TargetFrameworks);
        Assert.Empty(Project("ArchiViewer.Domain").ProjectReferences);
        Assert.Equal(["ArchiViewer.Domain", "ArchiViewer.Analysis"], Project("ArchiViewer.Analysis.DotNet").ProjectReferences.Select(NameOf));
        Assert.Contains(new PackageReferenceModel("CommunityToolkit.Mvvm", "8.4.0"), Project("ArchiViewer.Presentation").PackageReferences);
        Assert.True(Project("ArchiViewer.Tests").IsTestProject);
        Assert.Equal(["ArchiViewer.Tests"], solution.Projects.Where(project => project.IsTestProject).Select(project => project.Name));
    }
}
