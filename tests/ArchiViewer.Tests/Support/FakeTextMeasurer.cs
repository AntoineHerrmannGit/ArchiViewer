using ArchiViewer.Editing.Text;

namespace ArchiViewer.Tests.Support;

/// <summary>Mesure simulée : 7 px par caractère, lignes de 19 px, retour à la ligne sur « \n ».</summary>
public sealed class FakeTextMeasurer : INodeTextMeasurer
{
    public List<(string Text, double Width)> Calls { get; } = [];

    public double MeasureHeight(string text, double width)
    {
        Calls.Add((text, width));
        var lines = text.Split('\n').Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length * 7 / width)));
        return lines * 19;
    }

    /// <summary>Zone de texte d’une note : 6 px par caractère, lignes de 16 px.</summary>
    public double MeasureBodyHeight(string text, double width)
    {
        Calls.Add((text, width));
        var lines = text.Split('\n').Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length * 6 / width)));
        return lines * 16;
    }
}
