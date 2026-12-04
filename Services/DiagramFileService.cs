using Models;
using Models.Shapes;
using System.IO;

namespace ArchiViewer.Services;

internal sealed class DiagramFileService
{
    public DiagramDocument Load(string path) =>
        DiagramSerializer.Deserialize(File.ReadAllText(path));

    public string Save(string path, DiagramDocument document)
    {
        var json = DiagramSerializer.Serialize(document);
        File.WriteAllText(path, json);
        return json;
    }

    public void ExportJson(string path, DiagramDocument document) =>
        File.WriteAllText(path, DiagramSerializer.Serialize(document));

    public void ExportDot(string path, DiagramDocument document) =>
        File.WriteAllText(path, DotExporter.Export(document));
}
