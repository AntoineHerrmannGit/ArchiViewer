using ArchiViewer.Settings;
using ArchiViewer.Storage;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Settings;

public sealed class JsonUserSettingsStoreTests
{
    private static JsonUserSettingsStore Store(string path) => new(new AtomicFileStorage(), new UserSettingsLocation(path));

    [Fact]
    public void Load_SansFichier_RenvoieLesValeursParDefaut()
    {
        using var directory = new TemporaryDirectory();
        var settings = Store(directory.File("settings.json")).Load();
        Assert.Equal(new UserSettings(), settings);
        Assert.Equal(AppTheme.Light, settings.DefaultTheme);
        Assert.Equal("Segoe UI", settings.DiagramFontFamily);
        Assert.True(settings.ShowCanvasGrid);
    }

    [Fact]
    public void Save_CreeLeDossierEtEcritLeThemeEnTexte()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "ArchiViewer", "settings.json");
        var store = Store(path);
        var settings = new UserSettings { DefaultTheme = AppTheme.Dark, LastDocumentPath = @"C:\doc.json" };

        store.Save(settings);

        Assert.Contains("\"DefaultTheme\": \"Dark\"", File.ReadAllText(path));
        Assert.Equal(settings, store.Load());
    }

    [Fact]
    public void Load_AncienFichierDeParametres_EstCompatible()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("settings.json");
        File.WriteAllText(path, """
            {
              "DefaultTheme": "Dark",
              "ApplicationFontFamily": "Consolas",
              "DiagramFontFamily": "Segoe UI",
              "ShowCanvasGrid": false,
              "LastDocumentPath": null
            }
            """);

        var settings = Store(path).Load();
        Assert.Equal(AppTheme.Dark, settings.DefaultTheme);
        Assert.Equal("Consolas", settings.ApplicationFontFamily);
        Assert.False(settings.ShowCanvasGrid);
    }

    [Theory]
    [InlineData("{ \"DefaultTheme\": \"dark\" }")]
    [InlineData("{ \"DefaultTheme\": \"Blue\" }")]
    [InlineData("{ \"DefaultTheme\": 1 }")]
    [InlineData("{ \"DefaultTheme\": null }")]
    [InlineData("{ \"ApplicationFontFamily\": \" \" }")]
    [InlineData("{ \"DiagramFontFamily\": null }")]
    [InlineData("null")]
    [InlineData("pas du json")]
    public void Load_FichierInvalide_EstRefuse(string json)
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("settings.json");
        File.WriteAllText(path, json);
        Assert.Throws<InvalidDataException>(() => Store(path).Load());
    }

    [Fact]
    public void Save_OngletsEtDocumentsOuverts_RelusALIdentique()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("settings.json");
        var settings = new UserSettings
        {
            TabPlacement = DocumentTabPlacement.Left,
            OpenTabs =
            [
                RecentItem.ForDiagram(@"C:\a.json"),
                new RecentItem
                {
                    Kind = RecentItemKind.Analysis,
                    Path = @"C:\src\Solution.slnx",
                    AnalyzerId = "dotnet",
                    Options = new Dictionary<string, string> { ["tests"] = "True" },
                    SnapshotId = Guid.Parse("0b1c2d3e-4f50-6172-8394-a5b6c7d8e9f0")
                }
            ],
            ActiveTabIndex = 1,
            LastDocumentPath = @"C:\a.json"
        };

        Store(path).Save(settings);

        Assert.Contains("\"TabPlacement\": \"Left\"", File.ReadAllText(path));
        Assert.Equal(settings, Store(path).Load());
    }

    [Theory]
    [InlineData("{ \"TabPlacement\": \"left\" }")]
    [InlineData("{ \"TabPlacement\": 1 }")]
    [InlineData("{ \"OpenTabs\": null }")]
    [InlineData("{ \"OpenTabs\": [null] }")]
    [InlineData("{ \"OpenTabs\": [{ \"Kind\": \"Diagram\", \"Path\": \" \" }] }")]
    [InlineData("{ \"OpenTabs\": [{ \"Kind\": \"Analysis\", \"Path\": \"a.slnx\", \"AnalyzerId\": \"dotnet\" }] }")]
    public void Load_OngletsInvalides_SontRefuses(string json)
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("settings.json");
        File.WriteAllText(path, json);
        Assert.Throws<InvalidDataException>(() => Store(path).Load());
    }
}
