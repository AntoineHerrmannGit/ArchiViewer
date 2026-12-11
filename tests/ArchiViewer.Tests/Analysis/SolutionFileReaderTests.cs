using ArchiViewer.Analysis.DotNet.Reading;

namespace ArchiViewer.Tests.Analysis;

public sealed class SolutionFileReaderTests
{
    private const string Sln = """

        Microsoft Visual Studio Solution File, Format Version 12.00
        # Visual Studio Version 17
        Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "Core", "Core", "{AAAAAAAA-0000-0000-0000-000000000001}"
        EndProject
        Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "Outils", "Outils", "{AAAAAAAA-0000-0000-0000-000000000002}"
        EndProject
        Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "Moteur", "src\Moteur\Moteur.csproj", "{BBBBBBBB-0000-0000-0000-000000000001}"
        EndProject
        Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "Appli", "src\Appli\Appli.csproj", "{BBBBBBBB-0000-0000-0000-000000000002}"
        EndProject
        Project("{00D1A9C2-B5F0-4AF3-8072-F6C62B433612}") = "Base", "db\Base.sqlproj", "{BBBBBBBB-0000-0000-0000-000000000003}"
        EndProject
        Global
        	GlobalSection(NestedProjects) = preSolution
        		{AAAAAAAA-0000-0000-0000-000000000002} = {AAAAAAAA-0000-0000-0000-000000000001}
        		{BBBBBBBB-0000-0000-0000-000000000001} = {AAAAAAAA-0000-0000-0000-000000000002}
        	EndGlobalSection
        EndGlobal
        """;

    [Fact]
    public void Sln_ProjetsDossiersImbriquesEtEntreesIgnorees()
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Exemple.sln", Sln.Replace("\n", "\r\n", StringComparison.Ordinal));

        var solution = SolutionFileReader.Read(path);

        Assert.Equal(
            [("Moteur", workspace.PathOf("src/Moteur/Moteur.csproj"), "Core/Outils"),
             ("Appli", workspace.PathOf("src/Appli/Appli.csproj"), (string?)null)],
            solution.Projects.Select(project => (project.Name, project.ProjectPath, project.SolutionFolder)));
        Assert.Equal(["db\\Base.sqlproj"], solution.IgnoredEntries);
    }

    [Fact]
    public void Slnx_DossiersNomsEtProjetsALaRacine()
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Exemple.slnx", """
            <Solution>
              <Folder Name="/Core/" >
                <Project Path="src/Moteur/Moteur.csproj" />
              </Folder>
              <Folder Name="/Core/Outils/">
                <Project Path="src\Outils\Outils.fsproj" DisplayName="Boîte à outils" />
                <Project Path="web/Site.esproj" />
              </Folder>
              <Project Path="src/Appli/Appli.vbproj" />
            </Solution>
            """);

        var solution = SolutionFileReader.Read(path);

        Assert.Equal(
            [("Moteur", workspace.PathOf("src/Moteur/Moteur.csproj"), "Core"),
             ("Boîte à outils", workspace.PathOf("src/Outils/Outils.fsproj"), "Core/Outils"),
             ("Appli", workspace.PathOf("src/Appli/Appli.vbproj"), (string?)null)],
            solution.Projects.Select(project => (project.Name, project.ProjectPath, project.SolutionFolder)));
        Assert.Equal(["web/Site.esproj"], solution.IgnoredEntries);
    }

    [Fact]
    public void ExtensionNonPriseEnCharge_EstRefusee()
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Exemple.txt", Sln);
        var error = Assert.Throws<InvalidDataException>(() => SolutionFileReader.Read(path));
        Assert.Equal("Seuls les fichiers de solution .sln et .slnx sont pris en charge.", error.Message);
    }

    [Theory]
    [InlineData("Exemple.slnx", "<Solution><Project Path=\"a.csproj\"></Solution>")]
    [InlineData("Exemple.slnx", "<Project />")]
    [InlineData("Exemple.sln", "ceci n’est pas une solution")]
    public void ContenuInvalide_EstRefuse(string name, string content)
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write(name, content);
        Assert.Throws<InvalidDataException>(() => SolutionFileReader.Read(path));
    }

    [Fact]
    public void SolutionDuDepot_ToutesLesEntreesSontDesProjetsCSharp()
    {
        var solution = SolutionFileReader.Read(Path.Combine(SolutionWorkspace.RepositoryRoot, "ArchiViewer.slnx"));

        Assert.Empty(solution.IgnoredEntries);
        Assert.Contains(solution.Projects, project => project is { Name: "ArchiViewer.Domain", SolutionFolder: "Domain" });
        Assert.Contains(solution.Projects, project => project is { Name: "ArchiViewer.Analysis.DotNet", SolutionFolder: "Analysis" });
        Assert.All(solution.Projects, project => Assert.True(File.Exists(project.ProjectPath)));
    }
}
