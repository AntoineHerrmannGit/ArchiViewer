using ArchiViewer.Settings;
using ArchiViewer.Storage;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Settings;

public sealed class RecentItemsTests
{
    private static RecentItem Analysis(string path, Guid? snapshot = null) => new()
    {
        Kind = RecentItemKind.Analysis,
        Path = path,
        AnalyzerId = "dotnet",
        Options = new Dictionary<string, string> { ["paquets"] = "tous" },
        SnapshotId = snapshot
    };

    [Fact]
    public void Push_PlaceEnTeteEtRemplaceLEntreeEquivalente()
    {
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        IReadOnlyList<RecentItem> items = [RecentItem.ForDiagram(@"C:\a.json"), Analysis(@"C:\s.slnx", first)];

        var (updated, evicted) = RecentItems.Push(items, Analysis(@"c:\S.slnx", second));

        Assert.Equal([RecentItemKind.Analysis, RecentItemKind.Diagram], updated.Select(item => item.Kind));
        Assert.Equal(second, updated[0].SnapshotId);
        Assert.Equal(first, Assert.Single(evicted).SnapshotId);
    }

    [Fact]
    public void Push_MemeEtatMemorise_NEvincePasLEntree()
    {
        var snapshot = Guid.NewGuid();
        var (_, evicted) = RecentItems.Push([Analysis(@"C:\s.slnx", snapshot)], Analysis(@"C:\s.slnx", snapshot));
        Assert.Empty(evicted);
    }

    [Fact]
    public void Push_AuPlusDixElements_LePlusAncienEstEvince()
    {
        IReadOnlyList<RecentItem> items = Enumerable.Range(1, 10).Select(index => RecentItem.ForDiagram($@"C:\{index}.json")).ToList();

        var (updated, evicted) = RecentItems.Push(items, RecentItem.ForDiagram(@"C:\nouveau.json"));

        Assert.Equal(10, updated.Count);
        Assert.Equal(@"C:\nouveau.json", updated[0].Path);
        Assert.Equal(@"C:\10.json", Assert.Single(evicted).Path);
    }

    [Fact]
    public void FichierEtAnalyseDuMemeChemin_SontDeuxEntrees()
    {
        var (updated, _) = RecentItems.Push([RecentItem.ForDiagram(@"C:\s.slnx")], Analysis(@"C:\s.slnx"));
        Assert.Equal(2, updated.Count);
        Assert.Empty(RecentItems.Remove(RecentItems.Remove(updated, Analysis(@"C:\S.SLNX")), RecentItem.ForDiagram(@"C:\s.slnx")));
    }

    [Fact]
    public void Parametres_RecentsEtPreferencesDAnalyse_RelusALIdentique()
    {
        using var directory = new TemporaryDirectory();
        var store = new JsonUserSettingsStore(new AtomicFileStorage(), new UserSettingsLocation(directory.File("settings.json")));
        var settings = new UserSettings
        {
            RecentItems = [Analysis(@"C:\s.slnx", Guid.NewGuid()), RecentItem.ForDiagram(@"C:\a.json")],
            LastAnalyzerId = "dotnet",
            OptimizeAfterAnalysis = false,
            AnalysisOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>
            {
                ["dotnet"] = new Dictionary<string, string> { ["paquets"] = "aucun", ["tests"] = "false" }
            }
        };

        store.Save(settings);

        Assert.Contains("\"Kind\": \"Analysis\"", File.ReadAllText(directory.File("settings.json")));
        Assert.Equal(settings, store.Load());
        Assert.NotEqual(settings, settings with { AnalysisOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>() });
    }

    [Theory]
    [InlineData("{ \"RecentItems\": null }")]
    [InlineData("{ \"RecentItems\": [ { \"Kind\": \"Diagram\", \"Path\": \" \" } ] }")]
    [InlineData("{ \"RecentItems\": [ { \"Kind\": \"Analysis\", \"Path\": \"C:\\\\s.slnx\" } ] }")]
    [InlineData("{ \"RecentItems\": [ { \"Kind\": 1, \"Path\": \"C:\\\\a.json\" } ] }")]
    [InlineData("{ \"AnalysisOptions\": { \"dotnet\": null } }")]
    public void Parametres_RecentsInvalides_SontRefuses(string json)
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(directory.File("settings.json"), json);
        var store = new JsonUserSettingsStore(new AtomicFileStorage(), new UserSettingsLocation(directory.File("settings.json")));
        Assert.Throws<InvalidDataException>(() => store.Load());
    }
}
