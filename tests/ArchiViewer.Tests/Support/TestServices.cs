using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Support;

/// <summary>Services réels, composés comme dans l’application.</summary>
public static class TestServices
{
    public static ServiceProvider CreatePersistence() =>
        new ServiceCollection().AddArchiViewerPersistence().BuildServiceProvider();

    public static IDiagramSerializer Serializer { get; } = CreatePersistence().GetRequiredService<IDiagramSerializer>();

    public static string DemoPath => System.IO.Path.Combine(AppContext.BaseDirectory, "TestData", "Demo-Plateforme-Reservation.json");

    public static string NormalizeLineEndings(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);
}
