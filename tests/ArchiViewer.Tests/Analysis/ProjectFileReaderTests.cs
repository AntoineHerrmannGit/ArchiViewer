using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Analysis.DotNet.Reading;

namespace ArchiViewer.Tests.Analysis;

public sealed class ProjectFileReaderTests
{
    [Fact]
    public void ProjetSdk_ReferencesDeProjetsEtDePaquets()
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("src/Appli/Appli.csproj", SolutionWorkspace.SdkProject("""
            <ProjectReference Include="..\Moteur\Moteur.csproj" />
            <ProjectReference Include="../Moteur/Moteur.csproj;..\Outils\Outils.csproj" />
            <PackageReference Include="Serilog" Version="4.0.0" />
            <PackageReference Include="Dapper"><Version>2.1.35</Version></PackageReference>
            <PackageReference Include="serilog" Version="9.9.9" />
            """));

        var project = new ProjectFileReader().Read(path);

        Assert.Equal("Microsoft.NET.Sdk", project.Sdk);
        Assert.Equal(["net10.0"], project.TargetFrameworks);
        Assert.Equal([workspace.PathOf("src/Moteur/Moteur.csproj"), workspace.PathOf("src/Outils/Outils.csproj")], project.ProjectReferences);
        Assert.Equal([new PackageReferenceModel("Dapper", "2.1.35"), new PackageReferenceModel("Serilog", "4.0.0")], project.PackageReferences);
        Assert.False(project.IsTestProject);
        Assert.Empty(project.Warnings);
    }

    [Fact]
    public void VersionsCentrales_LuesDansLeDirectoryPackagesPropsLePlusProche()
    {
        using var workspace = new SolutionWorkspace();
        workspace.Write("Directory.Packages.props", """
            <Project>
              <PropertyGroup><XunitVersion>2.9.3</XunitVersion></PropertyGroup>
              <ItemGroup>
                <PackageVersion Include="xunit" Version="$(XunitVersion)" />
                <PackageVersion Include="Polly" Version="8.5.0" />
              </ItemGroup>
            </Project>
            """);
        var path = workspace.Write("tests/Essais/Essais.csproj", SolutionWorkspace.SdkProject("""
            <PackageReference Include="xunit" />
            <PackageReference Include="Polly" VersionOverride="8.6.0" />
            <PackageReference Include="Inconnu" />
            """));

        var project = new ProjectFileReader().Read(path);

        Assert.Equal(
            [new PackageReferenceModel("Inconnu", null), new PackageReferenceModel("Polly", "8.6.0"), new PackageReferenceModel("xunit", "2.9.3")],
            project.PackageReferences);
        Assert.Equal(["Essais.csproj : version introuvable pour Inconnu"], project.Warnings.Select(warning => warning.ToString()));
    }

    [Fact]
    public void Proprietes_RemplaceesDepuisLeProjetEtLeDirectoryBuildProps()
    {
        using var workspace = new SolutionWorkspace();
        workspace.Write("Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <Cible>net8.0;net10.0</Cible>
                <Commun>$(MSBuildThisFileDirectory)commun\</Commun>
              </PropertyGroup>
            </Project>
            """);
        var path = workspace.Write("src/Appli/Appli.csproj", SolutionWorkspace.SdkProject(
            """
            <ProjectReference Include="$(Commun)Commun.csproj" />
            <ProjectReference Include="$(Absente)\X.csproj" />
            <PackageReference Include="Serilog" Version="$(SerilogVersion)" />
            <PackageReference Include="Dapper" Version="$(DapperVersion)" />
            """,
            "<TargetFrameworks>$(Cible)</TargetFrameworks><SerilogVersion>4.0.0</SerilogVersion>"));

        var project = new ProjectFileReader().Read(path);

        Assert.Equal(["net8.0", "net10.0"], project.TargetFrameworks);
        Assert.Equal([workspace.PathOf("commun/Commun.csproj")], project.ProjectReferences);
        Assert.Equal([new PackageReferenceModel("Dapper", null), new PackageReferenceModel("Serilog", "4.0.0")], project.PackageReferences);
        Assert.Equal(
            ["Appli.csproj : référence de projet non résolue : $(Absente)\\X.csproj",
             "Appli.csproj : version non résolue pour Dapper : $(DapperVersion)"],
            project.Warnings.Select(warning => warning.ToString()));
    }

    [Theory]
    [InlineData("<PackageReference Include=\"Microsoft.NET.Test.Sdk\" Version=\"17.14.1\" />", "")]
    [InlineData("", "<IsTestProject>true</IsTestProject>")]
    public void ProjetDeTests_ReconnuParSonPaquetOuSaPropriete(string items, string property)
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Essais.csproj", SolutionWorkspace.SdkProject(items, "<TargetFramework>net10.0</TargetFramework>" + property));
        Assert.True(new ProjectFileReader().Read(path).IsTestProject);
    }

    [Fact]
    public void AncienFormat_EspaceDeNomsVersionDuFrameworkEtPackagesConfig()
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Ancien/Ancien.csproj", """
            <?xml version="1.0" encoding="utf-8"?>
            <Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <PropertyGroup>
                <TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Commun\Commun.csproj">
                  <Project>{11111111-1111-1111-1111-111111111111}</Project>
                </ProjectReference>
              </ItemGroup>
            </Project>
            """);
        workspace.Write("Ancien/packages.config", """
            <?xml version="1.0" encoding="utf-8"?>
            <packages>
              <package id="Newtonsoft.Json" version="13.0.3" targetFramework="net472" />
              <package id="Antlr" version="3.5.0.2" targetFramework="net472" />
            </packages>
            """);

        var project = new ProjectFileReader().Read(path);

        Assert.Null(project.Sdk);
        Assert.Equal(["net472"], project.TargetFrameworks);
        Assert.Equal([workspace.PathOf("Commun/Commun.csproj")], project.ProjectReferences);
        Assert.Equal([new PackageReferenceModel("Antlr", "3.5.0.2"), new PackageReferenceModel("Newtonsoft.Json", "13.0.3")], project.PackageReferences);
    }

    [Theory]
    [InlineData("<Project><ItemGroup></Project>")]
    [InlineData("<Solution />")]
    public void ProjetInvalide_EstRefuse(string content)
    {
        using var workspace = new SolutionWorkspace();
        var path = workspace.Write("Faux.csproj", content);
        Assert.Throws<InvalidDataException>(() => new ProjectFileReader().Read(path));
    }
}
